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
        /// <summary>It is a special level: no fight comes after it.</summary>
        public bool Special;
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
        readonly Dictionary<string, string> choices = new Dictionary<string, string>(), ways = new Dictionary<string, string>();   // ways: the side first won at each fork
        readonly Dictionary<string, int> picks = new Dictionary<string, int>();   // the side tapped at a fork, not saved
        int[] team = new int[5]; Owned owned;

        /// <param name="keyPrefix">Put in front of the keys. Tests use one so they leave the real save alone.</param>
        public ChapterProgress(Func<JourneyData> journey = null, string keyPrefix = "") { this.journey = journey ?? (() => JourneyData.I); key = keyPrefix + Pref; brokenKey = keyPrefix + PrefBroken; Load(); }

        /// <summary>The journey this progress is about.</summary>
        public JourneyData Journey => journey();
        public ChapterRecord Of(int i)
        {
            var f = At(i); if (f == null) return new ChapterRecord(); if (!f.IsFork) return Saved(f.id);
            // a fork is one step: the best of its ways, so it counts three stars like any other
            var all = new ChapterRecord();
            foreach (var s in f.sides)
            {
                var r = Saved(s.id); all.Losses += r.Losses; all.Tries += r.Tries; if (!r.Won) continue;
                all.Easier = r.Easier && (!all.Won || all.Easier); all.Stars = Mathf.Max(all.Stars, r.Stars); if (r.Moves > 0) all.Moves = all.Moves == 0 ? r.Moves : Mathf.Min(all.Moves, r.Moves);
            }
            return all;
        }
        ChapterRecord Saved(string id) => records.TryGetValue(id, out var r) ? r : new ChapterRecord();
        /// <summary>A fight is open once the one before it is won, over the whole journey. The first is always open.</summary>
        public bool Open(int i) => Journey.IsSpecial(i) ? Of(i).Won || Of(Journey.Opener(i)).Won : i >= 0 && i < Journey.Count && (i == 0 || Of(i - 1).Won || Of(i).Won);
        /// <summary>Whether this fight may start now: it is open and no choice of heroes waits. Every start of a journey fight asks here (HeroesApp).</summary>
        public bool CanStart(int i) => Open(i) && Owned.PendingFight < 0 && !NeedsSide(i);

        // ---- the forks ----

        /// <summary>The way picked at a fork: the last one the player tapped, else the one they won first, else -1. Always -1 for a plain fight.</summary>
        public int Side(int i)
        {
            var f = At(i); if (f == null || !f.IsFork) return -1;
            return picks.TryGetValue(f.id, out int n) && n < f.sides.Count ? n : Way(i);
        }
        public void PickSide(int i, int side) { var f = At(i); if (f != null && f.IsFork && side >= 0 && side < f.sides.Count) picks[f.id] = side; }
        /// <summary>A fork whose boss the player has not chosen yet: no fight can start there.</summary>
        public bool NeedsSide(int i) { var f = At(i); return f != null && f.IsFork && Side(i) < 0; }
        /// <summary>The way first won at a fork, or -1. Saved: winning the other one later does not change it.</summary>
        public int Way(int i) { var f = At(i); return f != null && f.IsFork && ways.TryGetValue(f.id, out var id) ? f.sides.FindIndex(s => s.id == id && Saved(id).Won) : -1; }
        /// <summary>What is saved of one way of a fork.</summary>
        public ChapterRecord OfSide(int i, int side) { var f = At(i); return f != null && f.IsFork && side >= 0 && side < f.sides.Count ? Saved(f.sides[side].id) : new ChapterRecord(); }
        /// <summary>The fight as it is played: at a fork the side's own fight (side below 0: the picked one, or the step while none is).</summary>
        public ChapterFight Fight(int i, int side = -1) { var f = At(i); if (f == null) return f; if (!f.IsFork) return Journey.InWayOrder(i, Way); if (side < 0) side = Side(i); return side < 0 ? f : f.Side(side); }
        ChapterFight At(int i) => Journey.Step(i);
        /// <summary>The first fight not won yet; the last fight when all are.</summary>
        public int Next { get { int n = Journey.Count; for (int i = 0; i < n; i++) if (!Of(i).Won) return i; return Mathf.Max(0, n - 1); } }
        public bool Finished { get { int n = Journey.Count; for (int i = 0; i < n; i++) if (!Of(i).Won) return false; return n > 0; } }
        /// <summary>Whether a chapter (0 is the first) may be played: the one before it is won.</summary>
        public bool ChapterOpen(int chapter) => Open(Journey.FirstOf(chapter));
        public bool Started => records.Count > 0;
        /// <summary>Stars over the whole journey.</summary>
        public int Stars { get { int n = 0, m = Journey.Count; for (int i = 0; i < m; i++) n += Of(i).Stars; foreach (int i in Journey.Specials) n += Of(i).Stars; return n; } }
        public int StarsOf(int chapter) { int n = 0, from = Journey.FirstOf(chapter); for (int i = 0; i < Journey.chapters[chapter].fights.Count; i++) n += Of(from + i).Stars; foreach (int i in Journey.SpecialsOf(chapter)) n += Of(i).Stars; return n; }
        /// <summary>The stars a chapter has to give, its special level included.</summary>
        public int StarsIn(int chapter) => 3 * (Journey.chapters[chapter].fights.Count + System.Linq.Enumerable.Count(Journey.SpecialsOf(chapter)));
        /// <summary>The Easier button shows after ChapterData.easierAfter losses in a row on the same fight, until it is won.</summary>
        public bool OfferEasier(int i) => Of(i).Losses >= Mathf.Max(1, Journey.Chapter(i).easierAfter);
        /// <summary>A boss counts as beaten once a fight with it is won. Free play offers those.</summary>
        public bool Beaten(int boss) => Journey.Playable.Exists(p => Saved(p.fight.id).Won && Array.Exists(p.fight.bosses, b => b.boss == boss));

        /// <summary>The fewest moves of a journey win against exactly these bosses: 0 when it was won on easier only, below 0 when it was not won. Free play shows it; its own bests are kept apart (SettingsStore).</summary>
        public int JourneyMoves(params int[] bosses)
        {
            int best = -1;
            foreach (var (_, f) in Journey.Playable)
            {
                var r = Saved(f.id); if (!r.Won || f.bosses.Length != bosses.Length || !Array.TrueForAll(f.bosses, b => Array.IndexOf(bosses, b.boss) >= 0)) continue;
                if (best <= 0) best = r.Moves; else if (r.Moves > 0) best = Mathf.Min(best, r.Moves);
            }
            return best;
        }

        // ---- the heroes ----

        /// <summary>The heroes the player has.</summary>
        public Owned Owned => owned ?? (owned = Ownership.Of(Journey, i => Of(i).Stars, id => choices.TryGetValue(id, out var s) ? s : null));
        /// <summary>What a fight not won yet will bring.</summary>
        public Bringing Brings(int i) => Ownership.Brings(Journey, i, n => Of(n).Stars, Owned);
        /// <summary>How a hero the player does not have joins: "Win fight 8 of chapter 1", "28 stars, you have 14". Empty when nowhere.</summary>
        public string WhereJoins(string slug) => Ownership.Where(Journey, slug, n => Of(n).Stars, Owned);
        /// <summary>The heroes the next fights bring first: one, or the few of a choice. With none left on the path, the next one stars bring. Empty: all are won.</summary>
        public string[] NextToJoin { get { for (int i = 0; i < Journey.Count; i++) { var b = Brings(i); if (b.Heroes.Length > 0) return b.Heroes; } return NextStep != null ? new[] { NextStep.hero } : new string[0]; } }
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

        /// <param name="side">The way played, at a fork. Below 0: the picked one.</param>
        /// <summary>Writes down a finished fight. save off (a test button was used): nothing is kept, and the outcome says so.</summary>
        public ChapterOutcome Record(int i, bool won, int stars, int moves, bool easier, bool save = true, int side = -1)
        {
            var o = new ChapterOutcome { Index = i, Won = won, WithEasier = easier, Saved = save, Stars = !won ? 0 : easier ? 1 : Mathf.Clamp(stars, 1, 3), Last = i == Journey.Count - 1, EndsChapter = Journey.EndsChapter(i), Special = Journey.IsSpecial(i) };
            if (save && At(i) != null)
            {
                var step = At(i); if (step.IsFork && side < 0) side = Mathf.Max(0, Side(i));
                bool before = Finished; string id = step.IsFork ? step.sides[side].id : step.id; var had = Owned; if (!records.TryGetValue(id, out var r)) records[id] = r = new ChapterRecord();
                r.Tries++;
                if (!won) r.Losses++;
                else
                {
                    r.Losses = 0; if (step.IsFork) { if (Way(i) < 0) ways[step.id] = id; foreach (var s in step.sides) if (records.TryGetValue(s.id, out var other)) other.Losses = 0; }
                    o.NewStars = r.Won && o.Stars > r.Stars;
                    if (easier) { if (!r.Won) { r.Easier = true; r.Stars = 1; } }
                    else { r.Easier = false; r.Stars = Mathf.Max(r.Stars, o.Stars); r.Moves = r.Moves == 0 ? moves : Mathf.Min(r.Moves, moves); }
                }
                owned = null; Save(); o.JustFinished = !before && Finished;
                foreach (var s in Owned.Won) if (!had.Has(s)) o.Joined.Add(s);
                o.Choice = Owned.PendingFight >= 0;
            }
            o.Losses = Of(i).Losses; o.OfferEasier = !won && OfferEasier(i); o.NextOpen = !o.Last && !o.Special && Open(i + 1);
            return o;
        }

        /// <summary>Back to the first fight: stars, losses, lines, the heroes won and the team are all forgotten.</summary>
        public void Reset() { Clear(); PlayerPrefs.DeleteKey(key); PlayerPrefs.DeleteKey(brokenKey); PlayerPrefs.Save(); }
        void Clear() { records.Clear(); shown.Clear(); choices.Clear(); ways.Clear(); picks.Clear(); team = new int[5]; owned = null; }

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
            var picked = new Dictionary<string, object>(); foreach (var kv in choices) picked[kv.Key] = kv.Value; var way = new Dictionary<string, object>(); foreach (var kv in ways) way[kv.Key] = kv.Value;
            var sb = new StringBuilder(); MiniJson.Write(sb, new Dictionary<string, object> { ["fights"] = fights, ["shown"] = lines, ["team"] = t, ["choices"] = picked, ["ways"] = way });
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
            if (all.TryGetValue("ways", out var wv) && wv is Dictionary<string, object> wd) foreach (var kv in wd) if (kv.Value is string side) ways[kv.Key] = side;
            // a fork that was won but has no way, or one never won: the first side that was won stands in
            foreach (var step in Journey.Fights) if (step.IsFork && !step.sides.Exists(x => ways.TryGetValue(step.id, out var w) && w == x.id && Saved(x.id).Won)) { ways.Remove(step.id); var won = step.sides.Find(x => Saved(x.id).Won); if (won != null) ways[step.id] = won.id; }
            owned = null;
        }

        static int Num(Dictionary<string, object> o, string k, int max) => o.TryGetValue(k, out var v) && v is double d && !double.IsNaN(d) ? (int)Math.Max(0, Math.Min(max, d)) : 0;
    }
}
