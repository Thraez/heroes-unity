using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>Best result for one team and boss key. Zero means "not set", as the HTML treats a missing field.</summary>
    public sealed class BestRecord { public double Score, Hit; public int Stars, Moves, Chain; }
    /// <summary>The best win against a boss over all teams. The stars and the moves are each the team's best, so they can come from two fights.</summary>
    public sealed class BossBest { public int Stars, Moves; }
    /// <summary>The updated best plus which parts beat the old one.</summary>
    public sealed class BestUpdate { public BestRecord Best; public bool NewScore, NewStars, NewMoves, NewHit, NewChain; }

    /// <summary>
    /// The live setting values. Saved in PlayerPrefs under the HTML key names: heroes.lab (JSON: the Lab switch keys plus level
    /// and rank), heroes.gate, heroes.fastfx, heroes.best, heroes.feats, and for the Unity side heroes.contracts, heroes.boss,
    /// heroes.team, heroes.reducedmotion, heroes.mode, heroes.timedbutton, heroes.sound, heroes.vibration, heroes.soundvolume, heroes.music, heroes.musicvolume, heroes.abilities (the Lab's ability switch: setting key to variant id), heroes.testbuttons. A missing key falls back to HeroesSettings.
    /// Keys given to the getters and setters are the SettingInfo keys (gate, fastfx, shapes, level, boss, ...).
    /// </summary>
    public sealed class SettingsStore
    {
        public const string PrefLab = "heroes.lab", PrefGate = "heroes.gate", PrefFastFx = "heroes.fastfx", PrefBest = "heroes.best", PrefFeats = "heroes.feats",
            PrefContracts = "heroes.contracts", PrefBoss = "heroes.boss", PrefTeam = "heroes.team", PrefReducedMotion = "heroes.reducedmotion",
            PrefMode = "heroes.mode", PrefTimedButton = "heroes.timedbutton",
            PrefSound = "heroes.sound", PrefVibration = "heroes.vibration", PrefSoundVolume = "heroes.soundvolume", PrefMusic = "heroes.music", PrefMusicVolume = "heroes.musicvolume",
            PrefAbilities = "heroes.abilities", PrefTestButtons = "heroes.testbuttons", PrefPlayLogs = "heroes.playlogs";
        public static readonly string[] AllPrefKeys = { PrefLab, PrefGate, PrefFastFx, PrefBest, PrefFeats, PrefContracts, PrefBoss, PrefTeam, PrefReducedMotion, PrefMode, PrefTimedButton,
            PrefSound, PrefVibration, PrefSoundVolume, PrefMusic, PrefMusicVolume, PrefAbilities, PrefTestButtons, PrefPlayLogs, ChapterProgress.Pref, ChapterProgress.PrefBroken, DailyStore.Pref, JourneyStart.SeenPref };

        static SettingsStore instance;
        /// <summary>The shared store, loaded on first use.</summary>
        public static SettingsStore I => instance ?? (instance = new SettingsStore(HeroesSettings.I).Load());

        public readonly HeroesSettings Defaults;
        readonly string prefix;
        readonly Dictionary<string, bool> bools = new Dictionary<string, bool>();
        readonly Dictionary<string, int> ints = new Dictionary<string, int>();
        readonly Dictionary<string, string> strings = new Dictionary<string, string>();
        TeamPick[] team = TeamPick.Picks(1, 1, 1, 1, 1);
        Dictionary<string, BestRecord> bests = new Dictionary<string, BestRecord>();
        readonly HashSet<string> feats = new HashSet<string>();
        static FieldInfo[] labFields;

        /// <summary>Raised after a value changes, with the setting key. ResetToDefaults raises it for each key that changed.</summary>
        public event Action<string> Changed;

        /// <param name="keyPrefix">Put in front of every PlayerPrefs key. Tests use one so they leave the real saves alone.</param>
        public SettingsStore(HeroesSettings defaults, string keyPrefix = "") { Defaults = defaults ?? HeroesSettings.I; prefix = keyPrefix ?? ""; SetAllDefaults(); }

        /// <param name="seenOnly">In the player version only what a player can change there; what a test build saved stays (PlayerVersion).</param>
        void SetAllDefaults(bool seenOnly = false)
        {
            if (!seenOnly) { bools.Clear(); ints.Clear(); strings.Clear(); }
            foreach (var s in Defaults.All())
            {
                if (seenOnly && Fixed(s.key)) continue;
                if (s.kind == SettingKind.Toggle) bools[s.key] = s.defaultOn;
                else if (s.kind == SettingKind.Number) ints[s.key] = s.defaultNumber;
                else strings[s.key] = s.defaultChoice;
            }
            if (!(seenOnly && PlayerVersion.On && team.Length > 0 && team[0].IsPair)) team = TeamPick.Picks(1, 1, 1, 1, 1);   // a Free picks team shows only in a test build
        }

        // ---- typed access ----

        // The player version answers with the default for every setting it does not offer (PlayerVersion). What a test build saved
        // stays in memory and on the phone as it was: Save writes the Saved values, so going back to a test build finds them again (not a Free picks team: the first Free play fight saves the new team).
        public bool GetBool(string key) => Fixed(key) ? Defaults.DefaultBool(key) : SavedBool(key);
        public int GetInt(string key) => Fixed(key) ? Defaults.DefaultInt(key) : SavedInt(key);
        public string GetString(string key) => Fixed(key) ? Defaults.DefaultString(key) : SavedString(key);
        static bool Fixed(string key) => PlayerVersion.On && !PlayerVersion.Offers(key);
        bool SavedBool(string key) => bools.TryGetValue(key, out var v) ? v : Defaults.DefaultBool(key);
        int SavedInt(string key) => ints.TryGetValue(key, out var v) ? v : Defaults.DefaultInt(key);
        string SavedString(string key) => strings.TryGetValue(key, out var v) ? v : Defaults.DefaultString(key);

        /// <summary>Set a toggle and save. Returns false if the key is unknown, or if a third contract is refused (Data.ConMax).</summary>
        public bool SetBool(string key, bool value)
        {
            var info = Defaults.Info(key); if (info == null || info.kind != SettingKind.Toggle) return false;
            if (value && IsContract(key) && !GetBool(key) && ContractCount() >= Data.ConMax) return false;
            if (bools.TryGetValue(key, out var old) && old == value) return true;
            bools[key] = value; Save(); Changed?.Invoke(key); return true;
        }

        /// <summary>Set a number, clamped to the entry's min and max, and save.</summary>
        public bool SetInt(string key, int value)
        {
            var info = Defaults.Info(key); if (info == null || info.kind != SettingKind.Number) return false;
            value = Mathf.Clamp(value, info.min, info.max);
            if (ints.TryGetValue(key, out var old) && old == value) return true;
            ints[key] = value; Save(); Changed?.Invoke(key); return true;
        }

        /// <summary>Set a choice by its stored value and save. Returns false if the value is not one of the choices.</summary>
        public bool SetString(string key, string value)
        {
            var info = Defaults.Info(key); if (info == null || info.kind != SettingKind.Choice) return false;
            if (key == HeroesSettings.Boss) { var set = BossSet.Parse(value); if (set == null) return false; value = BossSet.Value(set); }   // any set of bosses, not only the listed choices
            else if (info.choices != null && Array.IndexOf(info.choices, value) < 0) return false;
            if (strings.TryGetValue(key, out var old) && old == value) return true;
            strings[key] = value; Save(); Changed?.Invoke(key); return true;
        }

        static bool IsContract(string key) { foreach (var c in Data.Contracts) if (c.Key == key) return true; return false; }
        int ContractCount() { int n = 0; foreach (var c in Data.Contracts) if (GetBool(c.Key)) n++; return n; }

        /// <summary>The chosen contract keys, in Data.Contracts order, at most Data.ConMax.</summary>
        public string[] Contracts()
        {
            var l = new List<string>();
            foreach (var c in Data.Contracts) if (GetBool(c.Key) && l.Count < Data.ConMax) l.Add(c.Key);
            return l.ToArray();
        }

        public TeamPick[] Team
        {
            get => (TeamPick[])team.Clone();
            set { if (value == null || value.Length == 0) return; team = (TeamPick[])value.Clone(); Save(); Changed?.Invoke("team"); }
        }

        /// <summary>Put every setting back to the HeroesSettings default and save. Bests and feats stay, and so does what the player version hides.</summary>
        public void ResetToDefaults()
        {
            var before = new Dictionary<string, string>(); foreach (var s in Defaults.All()) before[s.key] = Describe(s.key);
            var oldTeam = team;
            SetAllDefaults(true); Save();
            foreach (var s in Defaults.All()) if (before[s.key] != Describe(s.key)) Changed?.Invoke(s.key);
            if (!TeamEqual(oldTeam, team)) Changed?.Invoke("team");
        }

        /// <summary>
        /// Back to a fresh install: every saved key is deleted, so settings, team, bests and feats are all gone, in memory too.
        /// Raises Changed for each setting that changed, for "team" when it did, and last for "reset" so every screen redraws.
        /// The tutorial's own keys are TutorialGate's; HeroesApp.ResetEverything clears both.
        /// </summary>
        public void ResetAll()
        {
            var before = new Dictionary<string, string>(); foreach (var s in Defaults.All()) before[s.key] = Describe(s.key);
            var oldTeam = team;
            DeleteSaved(); Load();
            foreach (var s in Defaults.All()) if (before[s.key] != Describe(s.key)) Changed?.Invoke(s.key);
            if (!TeamEqual(oldTeam, team)) Changed?.Invoke("team");
            Changed?.Invoke("reset");
        }

        string Describe(string key) => (bools.TryGetValue(key, out var b) ? b.ToString() : "") + "|" + (ints.TryGetValue(key, out var i) ? i.ToString() : "") + "|" + (strings.TryGetValue(key, out var s) ? s : "");
        static bool TeamEqual(TeamPick[] a, TeamPick[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i].Pick != b[i].Pick || a[i].C != b[i].C || a[i].IsPair != b[i].IsPair) return false;
            return true;
        }

        /// <summary>The bosses of the next fight, in order, as places in Data.Bosses. Never empty.</summary>
        public int[] Bosses => BossSet.Parse(GetString(HeroesSettings.Boss)) ?? BossSet.Parse(BossSet.RunValue);

        /// <summary>The options for a new fight from the live values.</summary>
        public GameOptions BuildOptions(int seed)
        {
            var lab = new Lab();
            if (labFields == null) labFields = typeof(Lab).GetFields(BindingFlags.Public | BindingFlags.Instance);
            foreach (var f in labFields) if (f.FieldType == typeof(bool) && GetBool(f.Name)) f.SetValue(lab, true);
            var bosses = Bosses; bool run = BossSet.IsRun(bosses);   // the run needs neither field
            return new GameOptions
            {
                Seed = seed, Team = Team, Mode = GetString(HeroesSettings.Mode) ?? "moves", Lab = lab, Contracts = Contracts(),
                Boss = bosses.Length == 1 ? (int?)bosses[0] : null, Bosses = bosses.Length > 1 && !run ? bosses : null,
                Level = GetInt(HeroesSettings.Level), Rank = GetInt(HeroesSettings.Rank),
            };
        }

        // ---- save and load ----

        static string[] LabKeys() { var k = new string[Data.LabSwitches.Length]; for (int i = 0; i < k.Length; i++) k[i] = Data.LabSwitches[i].Key; return k; }

        static readonly string[] LookLabKeys =
        {
            HeroesSettings.Endings, HeroesSettings.LightNext, HeroesSettings.OneStar, HeroesSettings.HitBend,
            HeroesSettings.BriskCasts, HeroesSettings.SwapWorth,
            HeroesSettings.ReadableChains, HeroesSettings.Landing, HeroesSettings.BossBreak, HeroesSettings.Ladder, HeroesSettings.Leftovers,
            HeroesSettings.Discoveries, HeroesSettings.Chapter, HeroesSettings.AllOpen,
        };

        // A save holds every switch, so a new default never reached a player who had saved before. The save notes
        // how many of these rounds it has seen; each switch takes its new default once, in its round, and keeps whatever is
        // chosen after that. Rounds 1 and 2 are from 17 Dec, round 3 (Long chains charge less) from 18 Dec, round 4 (the journey) from 28 Dec, round 5 from
        // 30 Dec (Wounded heroes in place of the Revive meter, the boss rules, two switches for chains).
        const string DefaultsKey = "defaults"; const int DefaultsNow = 5;
        static readonly string[] fifth = { "wounded", "revive", "counter", "roots", "icewall", "lure", "curtain", HeroesSettings.FuseLink, "quickchain" };
        static int DefaultRound(string key) => key == HeroesSettings.BriskCasts ? 1 : key == HeroesSettings.PiecesFromStart ? 2 : key == HeroesSettings.ChainTaper ? 3 : key == HeroesSettings.Chapter ? 4 : Array.IndexOf(fifth, key) >= 0 ? 5 : 0;

        public void Save()
        {
            var lab = new Dictionary<string, object>();
            foreach (var k in LabKeys()) lab[k] = SavedBool(k);
            foreach (var k in LookLabKeys) lab[k] = SavedBool(k);
            lab["level"] = SavedInt(HeroesSettings.Level); lab["rank"] = SavedInt(HeroesSettings.Rank);
            lab[DefaultsKey] = DefaultsNow;
            Put(PrefLab, lab);
            Put(PrefGate, SavedBool(HeroesSettings.Gate)); Put(PrefFastFx, SavedBool(HeroesSettings.FastFx));
            Put(PrefReducedMotion, SavedBool(HeroesSettings.ReducedMotion)); Put(PrefTimedButton, SavedBool(HeroesSettings.TimedButton));
            Put(PrefTestButtons, SavedBool(HeroesSettings.TestButtons)); Put(PrefPlayLogs, SavedBool(HeroesSettings.PlayLogs));
            Put(PrefSound, SavedBool(HeroesSettings.Sound)); Put(PrefVibration, SavedBool(HeroesSettings.Vibration)); Put(PrefSoundVolume, SavedInt(HeroesSettings.SoundVolume));
            Put(PrefMusic, SavedBool(HeroesSettings.Music)); Put(PrefMusicVolume, SavedInt(HeroesSettings.MusicVolume));
            var con = new List<object>(); foreach (var c in Contracts()) con.Add(c);
            Put(PrefContracts, con);
            Put(PrefBoss, SavedString(HeroesSettings.Boss)); Put(PrefMode, SavedString(HeroesSettings.Mode));
            var ab = new Dictionary<string, object>();   // the Lab's ability switch: only heroes not on their own ability
            foreach (var k in HeroesSettings.AbilityKeys()) { var v = SavedString(k); if (!string.IsNullOrEmpty(v) && v != HeroesSettings.AbilityDefault) ab[k] = v; }
            Put(PrefAbilities, ab);
            var t = new List<object>();
            foreach (var p in team) t.Add(p.IsPair ? (object)new List<object> { p.C, p.Pick } : p.Pick);
            Put(PrefTeam, t);
            PlayerPrefs.Save();
        }

        void Put(string key, object v) { var sb = new StringBuilder(); MiniJson.Write(sb, v); PlayerPrefs.SetString(prefix + key, sb.ToString()); }
        object Get(string key) => PlayerPrefs.HasKey(prefix + key) ? MiniJson.Parse(PlayerPrefs.GetString(prefix + key)) : null;

        /// <summary>Read everything from PlayerPrefs; anything missing or unreadable keeps its default.</summary>
        public SettingsStore Load()
        {
            SetAllDefaults();
            if (Get(PrefLab) is Dictionary<string, object> lab)
            {
                double seen = lab.TryGetValue(DefaultsKey, out var dv) && dv is double round ? round : 0;
                foreach (var keys in new[] { LabKeys(), LookLabKeys })
                    foreach (var key in keys) if (seen >= DefaultRound(key) && lab.TryGetValue(key, out var saved) && saved is bool on) bools[key] = on;
                // HTML reads `LAB.level || 1`, so 0 or missing is the minimum; clamp like the input does.
                if (lab.TryGetValue("level", out var lv) && lv is double dl) ints[HeroesSettings.Level] = Clamp(HeroesSettings.Level, (int)Math.Round(dl));
                if (lab.TryGetValue("rank", out var rk) && rk is double dr) ints[HeroesSettings.Rank] = Clamp(HeroesSettings.Rank, (int)Math.Round(dr));
            }
            // HTML: only an explicit false turns the gate off, only an explicit true turns fast effects on.
            if (Get(PrefGate) is bool g) bools[HeroesSettings.Gate] = g;
            if (Get(PrefFastFx) is bool f) bools[HeroesSettings.FastFx] = f;
            if (Get(PrefReducedMotion) is bool rm) bools[HeroesSettings.ReducedMotion] = rm;
            if (Get(PrefTimedButton) is bool tb) bools[HeroesSettings.TimedButton] = tb;
            if (Get(PrefTestButtons) is bool tt) bools[HeroesSettings.TestButtons] = tt;
            if (Get(PrefPlayLogs) is bool pl) bools[HeroesSettings.PlayLogs] = pl;
            if (Get(PrefSound) is bool so) bools[HeroesSettings.Sound] = so;
            if (Get(PrefVibration) is bool vib) bools[HeroesSettings.Vibration] = vib;
            if (Get(PrefMusic) is bool mu) bools[HeroesSettings.Music] = mu;
            if (Get(PrefSoundVolume) is double sv) ints[HeroesSettings.SoundVolume] = Clamp(HeroesSettings.SoundVolume, (int)Math.Round(sv));
            if (Get(PrefMusicVolume) is double mv) ints[HeroesSettings.MusicVolume] = Clamp(HeroesSettings.MusicVolume, (int)Math.Round(mv));
            foreach (var c in Data.Contracts) bools[c.Key] = false;
            if (Get(PrefContracts) is List<object> con) { int n = 0; foreach (var o in con) if (o is string s && IsContract(s) && n++ < Data.ConMax) bools[s] = true; }
            if (Get(PrefBoss) is string bs && BossSet.Parse(bs) is int[] set) strings[HeroesSettings.Boss] = BossSet.Value(set);
            if (Get(PrefMode) is string ms && Array.IndexOf(Defaults.Info(HeroesSettings.Mode).choices ?? new string[0], ms) >= 0) strings[HeroesSettings.Mode] = ms;
            if (Get(PrefAbilities) is Dictionary<string, object> ab)
                foreach (var kv in ab)
                {
                    var info = kv.Key.StartsWith(HeroesSettings.AbilityPrefix, StringComparison.Ordinal) ? Defaults.Info(kv.Key) : null;
                    if (info != null && info.kind == SettingKind.Choice && kv.Value is string av && Array.IndexOf(info.choices ?? new string[0], av) >= 0) strings[kv.Key] = av;
                }
            if (Get(PrefTeam) is List<object> tl && tl.Count > 0)
            {
                var t = new List<TeamPick>();
                foreach (var o in tl)
                {
                    if (o is double d) t.Add(TeamPick.Of((int)d));
                    else if (o is List<object> pr && pr.Count == 2 && pr[0] is double c && pr[1] is double p) t.Add(TeamPick.Pair((int)c, (int)p));
                    else { t.Clear(); break; }
                }
                if (t.Count > 0) team = t.ToArray();
            }
            bests = new Dictionary<string, BestRecord>();
            if (Get(PrefBest) is Dictionary<string, object> all)
                foreach (var kv in all)
                {
                    if (!(kv.Value is Dictionary<string, object> o)) continue;
                    bests[kv.Key] = new BestRecord { Score = Num(o, "score"), Stars = (int)Num(o, "stars"), Moves = (int)Num(o, "moves"), Hit = Num(o, "hit"), Chain = (int)Num(o, "chain") };
                }
            feats.Clear();
            if (Get(PrefFeats) is Dictionary<string, object> fe) foreach (var kv in fe) if (kv.Value is bool fb && fb) feats.Add(kv.Key);
            return this;
        }

        int Clamp(string key, int v) { var i = Defaults.Info(key); return i == null ? v : Mathf.Clamp(v, i.min, i.max); }
        static double Num(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) && v is double d ? d : 0;

        /// <summary>Delete every Heroes key from PlayerPrefs (with this store's prefix). Does not touch the values held in memory.</summary>
        public void DeleteSaved() { foreach (var k in AllPrefKeys) PlayerPrefs.DeleteKey(prefix + k); PlayerPrefs.Save(); }
        /// <summary>Delete every Heroes key with no prefix and forget the shared store.</summary>
        public static void ClearSavedPlayerSettings() { foreach (var k in AllPrefKeys) PlayerPrefs.DeleteKey(k); PlayerPrefs.Save(); instance = null; }

        // ---- bests and feats, same JSON shapes as heroes.html ----

        /// <summary>The key heroes.html uses for a result: b0..b3 for one boss, run for the first three, s and the places for any other set (s03); |C and the sorted contracts; |picks; |L..R.. when level or rank is raised.</summary>
        public static string BestKey(bool single, int stage, IEnumerable<string> contracts, TeamPick[] team, bool freepick, int level, int rank, int[] fights = null)
        {
            var sb = new StringBuilder(single ? "b" + stage : fights == null || BossSet.IsRun(fights) ? "run" : "s" + string.Concat(fights));
            var con = new List<string>(contracts ?? new string[0]); con.Sort(StringComparer.Ordinal);
            if (con.Count > 0) sb.Append("|C").Append(string.Join("+", con));
            sb.Append('|');
            foreach (var p in team) { if (freepick) sb.Append(p.C); sb.Append(p.Pick); }
            if (level > 1 || rank > 0) sb.Append("|L").Append(Math.Max(level, 1)).Append('R').Append(rank);
            return sb.ToString();
        }

        /// <summary>The best key for a finished fight, at the level and rank it was played at (the daily is always 1 and 0, and
        /// the Lab can change the settings mid-fight), under the team in the order it started (Swap places moves heroes).</summary>
        public string BestKeyFor(Game g)
        {
            var team = new TeamPick[g.team.Length];
            foreach (var h in g.team) team[h.Start] = TeamPick.Pair(h.C, h.Pick);
            return BestKey(g.single, g.stage, g.con, team, g.lab.freepick, g.level, g.rank, g.fights);
        }

        public BestRecord GetBest(string key) => bests.TryGetValue(key, out var b) ? b : null;

        /// <summary>The best win against one boss (0 to 3) in a single fight, over every team, contract and level; null when it was never beaten.</summary>
        public BossBest BestForBoss(int boss) => BestOver("b" + boss.ToString(CultureInfo.InvariantCulture) + "|");
        /// <summary>The best win of the three-boss run, over every team, contract and level; null when it was never won.</summary>
        public BossBest BestForRun() => BestOver("run|");
        /// <summary>The best win against exactly this set of bosses in one fight.</summary>
        public BossBest BestForSet(int[] set) => set.Length == 1 ? BestForBoss(set[0]) : BossSet.IsRun(set) ? BestForRun() : BestOver("s" + string.Concat(set) + "|");

        // Most stars, then fewest moves among the records with that many. A record is also kept for a loss (its biggest hit),
        // so records without a star are skipped.
        BossBest BestOver(string start)
        {
            BossBest best = null;
            foreach (var kv in bests)
            {
                var b = kv.Value;
                if (b.Stars <= 0 || !kv.Key.StartsWith(start, StringComparison.Ordinal)) continue;
                bool fewer = b.Moves > 0 && best != null && (best.Moves == 0 || b.Moves < best.Moves);
                if (best == null || b.Stars > best.Stars || (b.Stars == best.Stars && fewer)) best = new BossBest { Stars = b.Stars, Moves = b.Moves };
            }
            return best;
        }

        /// <summary>Store a result like showRecords does: only a better value replaces the old one. Saves.</summary>
        public BestUpdate RecordFight(string key, bool won, double score, int stars, int moves, double bestHit, int maxChain)
        {
            var old = GetBest(key) ?? new BestRecord();
            var u = new BestUpdate
            {
                NewScore = won && score > old.Score, NewStars = won && stars > old.Stars, NewMoves = won && (old.Moves == 0 || moves < old.Moves),
                NewHit = bestHit > old.Hit, NewChain = maxChain > old.Chain,
            };
            var b = new BestRecord { Score = old.Score, Stars = old.Stars, Moves = old.Moves, Hit = old.Hit, Chain = old.Chain };
            if (u.NewScore) b.Score = score; if (u.NewStars) b.Stars = stars; if (u.NewMoves) b.Moves = moves; if (u.NewHit) b.Hit = bestHit; if (u.NewChain) b.Chain = maxChain;
            bests[key] = b; u.Best = b; SaveBests(); return u;
        }

        void SaveBests()
        {
            var all = new Dictionary<string, object>();
            foreach (var kv in bests)
            {
                var o = new Dictionary<string, object>(); var b = kv.Value;
                if (b.Score > 0) o["score"] = b.Score; if (b.Stars > 0) o["stars"] = b.Stars; if (b.Moves > 0) o["moves"] = b.Moves;
                o["hit"] = b.Hit; o["chain"] = b.Chain;
                all[kv.Key] = o;
            }
            Put(PrefBest, all); PlayerPrefs.Save();
        }

        public bool HasFeat(string heroName) => feats.Contains(heroName);
        public int FeatCount => feats.Count;

        /// <summary>Record feats from a win; returns the names that were new. Saves when any were earned.</summary>
        public List<string> AddFeats(IEnumerable<string> earned)
        {
            var fresh = new List<string>(); bool any = false;
            foreach (var n in earned) { any = true; if (feats.Add(n)) fresh.Add(n); }
            if (any)
            {
                var o = new Dictionary<string, object>(); foreach (var n in feats) o[n] = true;
                Put(PrefFeats, o); PlayerPrefs.Save();
            }
            return fresh;
        }
    }

    /// <summary>A small JSON reader and writer for the saved values: objects, arrays, numbers (as double), strings, true, false, null.</summary>
    internal static class MiniJson
    {
        public static object Parse(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            try { int i = 0; return Val(s, ref i); } catch (Exception) { return null; }
        }

        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Val(string s, ref int i)
        {
            Ws(s, ref i); char c = s[i];
            if (c == '{')
            {
                i++; var d = new Dictionary<string, object>(); Ws(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(s, ref i); var k = Str(s, ref i); Ws(s, ref i);
                    if (s[i++] != ':') throw new FormatException();
                    d[k] = Val(s, ref i); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return d; }
                    throw new FormatException();
                }
            }
            if (c == '[')
            {
                i++; var l = new List<object>(); Ws(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Val(s, ref i)); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return l; }
                    throw new FormatException();
                }
            }
            if (c == '"') return Str(s, ref i);
            if (string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int st = i; while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (st == i) throw new FormatException();
            return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
        }

        static string Str(string s, ref int i)
        {
            if (s[i] != '"') throw new FormatException();
            i++; var sb = new StringBuilder();
            while (s[i] != '"')
            {
                if (s[i] == '\\')
                {
                    i++;
                    switch (s[i]) { case 'n': sb.Append('\n'); break; case 't': sb.Append('\t'); break; case 'r': sb.Append('\r'); break; case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; break; default: sb.Append(s[i]); break; }
                    i++;
                }
                else sb.Append(s[i++]);
            }
            i++; return sb.ToString();
        }

        public static void Write(StringBuilder sb, object v)
        {
            switch (v)
            {
                case null: sb.Append("null"); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case int n: sb.Append(n.ToString(CultureInfo.InvariantCulture)); break;
                case double d: sb.Append(d.ToString("R", CultureInfo.InvariantCulture)); break;
                case string str:
                    sb.Append('"');
                    foreach (var ch in str) { if (ch == '"' || ch == '\\') sb.Append('\\').Append(ch); else if (ch == '\n') sb.Append("\\n"); else if (ch < ' ') sb.Append("\\u").Append(((int)ch).ToString("x4")); else sb.Append(ch); }
                    sb.Append('"'); break;
                case Dictionary<string, object> o:
                    sb.Append('{'); bool first = true;
                    foreach (var kv in o) { if (!first) sb.Append(','); first = false; Write(sb, kv.Key); sb.Append(':'); Write(sb, kv.Value); }
                    sb.Append('}'); break;
                case List<object> l:
                    sb.Append('['); for (int k = 0; k < l.Count; k++) { if (k > 0) sb.Append(','); Write(sb, l[k]); } sb.Append(']'); break;
                default: Write(sb, v.ToString()); break;
            }
        }
    }
}
