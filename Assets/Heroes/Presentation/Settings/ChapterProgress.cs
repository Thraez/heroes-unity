using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>What is saved of one chapter fight.</summary>
    public sealed class ChapterRecord
    {
        /// <summary>Best stars, 0 while it is not won. A win with the Easier button counts one.</summary>
        public int Stars;
        /// <summary>Fewest moves of a win without the Easier button, 0 for none.</summary>
        public int Moves;
        /// <summary>Won, but only with the Easier button so far.</summary>
        public bool Easier;
        /// <summary>Losses since the last win.</summary>
        public int Losses;
        /// <summary>Fights played to the end.</summary>
        public int Tries;
        public bool Won => Stars > 0;
    }

    /// <summary>What a finished chapter fight gave, for the results screen.</summary>
    public sealed class ChapterOutcome
    {
        public int Index, Stars, Losses;
        public bool Won, WithEasier, OfferEasier, Saved, NewStars, Last, NextOpen, JustFinished;
        /// <summary>It is the last fight of its chapter.</summary>
        public bool EndsChapter;
        /// <summary>Slugs of the heroes this win brought, by the fight or by its stars.</summary>
        public List<string> Joined = new List<string>();
        /// <summary>The win left a choice of heroes to make.</summary>
        public bool Choice;
    }

    /// <summary>
    /// The player's way through the journey (every chapter, as one list of fights), saved on this device under one key (heroes.chapter) as JSON: stars, best moves,
    /// "won on easier", losses in a row, the lines already shown, the heroes chosen, and the team picked for the later fights.
    /// The heroes the player has are worked out from that (Ownership), never saved. A save that cannot
    /// be read starts the chapter again and is kept aside under heroes.chapter.broken; a value out of range is put back in range.
    /// </summary>
    public sealed class ChapterProgress
    {
        public const string Pref = "heroes.chapter", PrefBroken = "heroes.chapter.broken";
        readonly string key, brokenKey; readonly Func<JourneyData> journey;
        readonly Dictionary<string, ChapterRecord> records = new Dictionary<string, ChapterRecord>(); readonly HashSet<string> shown = new HashSet<string>();
        readonly Dictionary<string, string> choices = new Dictionary<string, string>();
        int[] team = new int[5]; Owned owned;

        /// <param name="keyPrefix">Put in front of the keys. Tests use one so they leave the real save alone.</param>
        public ChapterProgress(Func<JourneyData> journey = null, string keyPrefix = "") { this.journey = journey ?? (() => JourneyData.I); key = keyPrefix + Pref; brokenKey = keyPrefix + PrefBroken; Load(); }

        /// <summary>The journey this progress is about.</summary>
        public JourneyData Journey => journey();
        public ChapterRecord Of(int i) { var f = Journey.Fights; return i >= 0 && i < f.Count && records.TryGetValue(f[i].id, out var r) ? r : new ChapterRecord(); }
        /// <summary>A fight is open once the one before it is won, over the whole journey. The first is always open.</summary>
        public bool Open(int i) => i >= 0 && i < Journey.Count && (i == 0 || Of(i - 1).Won || Of(i).Won);
        /// <summary>Whether this fight may start now: it is open and no choice of heroes waits. Every start of a journey fight asks here (HeroesApp).</summary>
        public bool CanStart(int i) => Open(i) && Owned.PendingFight < 0;
        /// <summary>The first fight not won yet; the last fight when all are.</summary>
        public int Next { get { int n = Journey.Count; for (int i = 0; i < n; i++) if (!Of(i).Won) return i; return Mathf.Max(0, n - 1); } }
        public bool Finished { get { int n = Journey.Count; for (int i = 0; i < n; i++) if (!Of(i).Won) return false; return n > 0; } }
        /// <summary>Whether a chapter (0 is the first) may be played: the one before it is won.</summary>
        public bool ChapterOpen(int chapter) => Open(Journey.Start(chapter));
        public bool Started => records.Count > 0;
        /// <summary>Stars over the whole journey.</summary>
        public int Stars { get { int n = 0, m = Journey.Count; for (int i = 0; i < m; i++) n += Of(i).Stars; return n; } }
        public int StarsOf(int chapter) { int n = 0, from = Journey.Start(chapter); for (int i = 0; i < Journey.chapters[chapter].fights.Count; i++) n += Of(from + i).Stars; return n; }
        /// <summary>The Easier button shows after ChapterData.easierAfter losses in a row on the same fight, until it is won.</summary>
        public bool OfferEasier(int i) => Of(i).Losses >= Mathf.Max(1, Journey.Chapter(i).easierAfter);
        /// <summary>A boss counts as beaten once a fight with it is won. Free play offers those.</summary>
        public bool Beaten(int boss) { var f = Journey.Fights; for (int i = 0; i < f.Count; i++) if (Of(i).Won && Array.Exists(f[i].bosses, b => b.boss == boss)) return true; return false; }

        /// <summary>The fewest moves of a journey win against exactly these bosses: 0 when it was won on easier only, below 0 when it was not won. Free play shows it; its own bests are kept apart (SettingsStore).</summary>
        public int JourneyMoves(params int[] bosses)
        {
            int best = -1; var f = Journey.Fights;
            for (int i = 0; i < f.Count; i++)
            {
                var r = Of(i); if (!r.Won || f[i].bosses.Length != bosses.Length || !Array.TrueForAll(f[i].bosses, b => Array.IndexOf(bosses, b.boss) >= 0)) continue;
                if (best <= 0) best = r.Moves; else if (r.Moves > 0) best = Mathf.Min(best, r.Moves);
            }
            return best;
        }

        // ---- the heroes ----

        /// <summary>The heroes the player has.</summary>
        public Owned Owned => owned ?? (owned = Ownership.Of(Journey, i => Of(i).Stars, id => choices.TryGetValue(id, out var s) ? s : null));
        /// <summary>What a fight not won yet will bring.</summary>
        public Bringing Brings(int i) => Ownership.Brings(Journey, i, n => Of(n).Stars, Owned);
        /// <summary>Where a hero the player does not have can be won: "Joins after fight 8". Empty when nowhere.</summary>
        public string WhereJoins(string slug) => Ownership.Where(Journey, slug, n => Of(n).Stars, Owned);
        /// <summary>The next hero that stars bring, or null.</summary>
        public StarStep NextStep => Ownership.NextStep(Journey, Stars, Owned);
        /// <summary>Stores the choice that waits. False when none does or this hero is not part of it.</summary>
        public bool Choose(string slug)
        {
            var o = Owned; if (o.PendingFight < 0 || Array.IndexOf(o.Pending, slug) < 0) return false;
            choices[Journey.Fights[o.PendingFight].id] = slug; owned = null; Save(); return true;
        }
        /// <summary>The won heroes whose "joins your team" page was not seen yet, in the order they came.</summary>
        public List<string> Unmet => Owned.Won.FindAll(s => !HasShown("met." + s));
        public void Meet(string slug) => MarkShown("met." + slug);

        /// <summary>The team of the fights that let the player pick: one hero per colour, always heroes the player has.</summary>
        public int[] Team
        {
            get => Ownership.Safe(team, Owned.Has);
            set { if (value == null || value.Length != 5) return; for (int c = 0; c < 5; c++) if (!Owned.Has(c, value[c])) return; team = (int[])value.Clone(); Save(); }
        }

        public bool HasShown(string line) => shown.Contains(line);
        public void MarkShown(string line) { if (shown.Add(line)) Save(); }

        /// <summary>Writes down a finished fight. save off (a test button was used): nothing is kept, and the outcome says so.</summary>
        public ChapterOutcome Record(int i, bool won, int stars, int moves, bool easier, bool save = true)
        {
            var o = new ChapterOutcome { Index = i, Won = won, WithEasier = easier, Saved = save, Stars = !won ? 0 : easier ? 1 : Mathf.Clamp(stars, 1, 3), Last = i == Journey.Count - 1, EndsChapter = Journey.EndsChapter(i) };
            if (save && i >= 0 && i < Journey.Count)
            {
                bool before = Finished; string id = Journey.Fights[i].id; var had = Owned; if (!records.TryGetValue(id, out var r)) records[id] = r = new ChapterRecord();
                r.Tries++;
                if (!won) r.Losses++;
                else
                {
                    r.Losses = 0; o.NewStars = r.Won && o.Stars > r.Stars;
                    if (easier) { if (!r.Won) { r.Easier = true; r.Stars = 1; } }
                    else { r.Easier = false; r.Stars = Mathf.Max(r.Stars, o.Stars); r.Moves = r.Moves == 0 ? moves : Mathf.Min(r.Moves, moves); }
                }
                owned = null; Save(); o.JustFinished = !before && Finished;
                foreach (var s in Owned.Won) if (!had.Has(s)) o.Joined.Add(s);
                o.Choice = Owned.PendingFight >= 0;
            }
            o.Losses = Of(i).Losses; o.OfferEasier = !won && OfferEasier(i); o.NextOpen = !o.Last && Open(i + 1);
            return o;
        }

        /// <summary>Back to the first fight: stars, losses, lines, the heroes won and the team are all forgotten.</summary>
        public void Reset() { Clear(); PlayerPrefs.DeleteKey(key); PlayerPrefs.DeleteKey(brokenKey); PlayerPrefs.Save(); }
        void Clear() { records.Clear(); shown.Clear(); choices.Clear(); team = new int[5]; owned = null; }

        // ---- save and load ----

        void Save()
        {
            var fights = new Dictionary<string, object>();
            foreach (var kv in records)
            {
                var r = kv.Value;
                fights[kv.Key] = new Dictionary<string, object> { ["stars"] = r.Stars, ["moves"] = r.Moves, ["easier"] = r.Easier, ["losses"] = r.Losses, ["tries"] = r.Tries };
            }
            var lines = new List<object>(); foreach (var s in shown) lines.Add(s);
            var t = new List<object>(); foreach (int p in team) t.Add(p);
            var picked = new Dictionary<string, object>(); foreach (var kv in choices) picked[kv.Key] = kv.Value;
            var sb = new StringBuilder(); MiniJson.Write(sb, new Dictionary<string, object> { ["fights"] = fights, ["shown"] = lines, ["team"] = t, ["choices"] = picked });
            PlayerPrefs.SetString(key, sb.ToString()); PlayerPrefs.Save();
        }

        /// <summary>Reads the save again. Anything missing or wrong is as if it had never been played; the rest is kept.</summary>
        public void Load()
        {
            Clear(); if (!PlayerPrefs.HasKey(key)) return;
            string raw = PlayerPrefs.GetString(key); object parsed = null; try { parsed = MiniJson.Parse(raw); } catch (Exception) { }
            if (!(parsed is Dictionary<string, object> all) || !(all.TryGetValue("fights", out var f) && f is Dictionary<string, object> fights))
            {
                PlayerPrefs.SetString(brokenKey, raw); PlayerPrefs.DeleteKey(key); PlayerPrefs.Save();
                Debug.LogWarning("[Heroes] The chapter save could not be read. It starts again; the old text is kept under " + brokenKey + "."); return;
            }
            foreach (var kv in fights)
            {
                if (!(kv.Value is Dictionary<string, object> o)) continue;
                int stars = Num(o, "stars", 3);
                records[kv.Key] = new ChapterRecord { Stars = stars, Moves = stars > 0 ? Num(o, "moves", 9999) : 0, Easier = stars > 0 && o.TryGetValue("easier", out var e) && e is bool eb && eb, Losses = Num(o, "losses", 9999), Tries = Num(o, "tries", 99999) };
            }
            if (all.TryGetValue("shown", out var s) && s is List<object> sl) foreach (var x in sl) if (x is string line) shown.Add(line);
            if (all.TryGetValue("team", out var tv) && tv is List<object> tl && tl.Count == 5)
            {
                var t = new int[5]; bool good = true; for (int i = 0; i < 5; i++) { if (tl[i] is double d) t[i] = (int)d; else good = false; }
                if (good) team = t;   // heroes the player does not have are changed as the team is read
            }
            if (all.TryGetValue("choices", out var cv) && cv is Dictionary<string, object> cd) foreach (var kv in cd) if (kv.Value is string who) choices[kv.Key] = who;
            owned = null;
        }

        static int Num(Dictionary<string, object> o, string k, int max) => o.TryGetValue(k, out var v) && v is double d && !double.IsNaN(d) ? (int)Math.Max(0, Math.Min(max, d)) : 0;
    }
}
