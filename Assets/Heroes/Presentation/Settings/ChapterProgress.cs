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
    }

    /// <summary>
    /// The player's way through the chapter, saved on this device under one key (heroes.chapter) as JSON: stars, best moves,
    /// "won on easier", losses in a row, the lines already shown, and the team picked for the later fights. A save that cannot
    /// be read starts the chapter again and is kept aside under heroes.chapter.broken; a value out of range is put back in range.
    /// </summary>
    public sealed class ChapterProgress
    {
        public const string Pref = "heroes.chapter", PrefBroken = "heroes.chapter.broken";
        readonly string key, brokenKey; readonly Func<ChapterData> chapter;
        readonly Dictionary<string, ChapterRecord> records = new Dictionary<string, ChapterRecord>(); readonly HashSet<string> shown = new HashSet<string>();
        int[] team = { 1, 1, 1, 1, 1 };

        /// <param name="keyPrefix">Put in front of the keys. Tests use one so they leave the real save alone.</param>
        public ChapterProgress(Func<ChapterData> chapter = null, string keyPrefix = "") { this.chapter = chapter ?? (() => ChapterData.I); key = keyPrefix + Pref; brokenKey = keyPrefix + PrefBroken; Load(); }

        ChapterData C => chapter();
        public ChapterRecord Of(int i) => i >= 0 && i < C.fights.Count && records.TryGetValue(C.fights[i].id, out var r) ? r : new ChapterRecord();
        /// <summary>A fight is open once the one before it is won. The first is always open.</summary>
        public bool Open(int i) => i >= 0 && i < C.fights.Count && (i == 0 || Of(i - 1).Won || Of(i).Won);
        /// <summary>The first fight not won yet; the last fight when all are.</summary>
        public int Next { get { for (int i = 0; i < C.fights.Count; i++) if (!Of(i).Won) return i; return Mathf.Max(0, C.fights.Count - 1); } }
        public bool Finished { get { for (int i = 0; i < C.fights.Count; i++) if (!Of(i).Won) return false; return C.fights.Count > 0; } }
        public bool Started => records.Count > 0;
        public int Stars { get { int n = 0; for (int i = 0; i < C.fights.Count; i++) n += Of(i).Stars; return n; } }
        /// <summary>The Easier button shows after ChapterData.easierAfter losses in a row on the same fight, until it is won.</summary>
        public bool OfferEasier(int i) => Of(i).Losses >= Mathf.Max(1, C.easierAfter);

        /// <summary>The team of the fights that let the player pick: one hero per colour.</summary>
        public int[] Team { get => (int[])team.Clone(); set { if (!GoodTeam(value)) return; team = (int[])value.Clone(); Save(); } }
        static bool GoodTeam(int[] t) { if (t == null || t.Length != 5) return false; for (int c = 0; c < 5; c++) if (t[c] < 0 || t[c] >= Data.Heroes[c].Length) return false; return true; }

        public bool HasShown(string line) => shown.Contains(line);
        public void MarkShown(string line) { if (shown.Add(line)) Save(); }

        /// <summary>Writes down a finished fight. save off (a test button was used): nothing is kept, and the outcome says so.</summary>
        public ChapterOutcome Record(int i, bool won, int stars, int moves, bool easier, bool save = true)
        {
            var o = new ChapterOutcome { Index = i, Won = won, WithEasier = easier, Saved = save, Stars = !won ? 0 : easier ? 1 : Mathf.Clamp(stars, 1, 3), Last = i == C.fights.Count - 1 };
            if (save && i >= 0 && i < C.fights.Count)
            {
                bool before = Finished; string id = C.fights[i].id; if (!records.TryGetValue(id, out var r)) records[id] = r = new ChapterRecord();
                r.Tries++;
                if (!won) r.Losses++;
                else
                {
                    r.Losses = 0; o.NewStars = r.Won && o.Stars > r.Stars;
                    if (easier) { if (!r.Won) { r.Easier = true; r.Stars = 1; } }
                    else { r.Easier = false; r.Stars = Mathf.Max(r.Stars, o.Stars); r.Moves = r.Moves == 0 ? moves : Mathf.Min(r.Moves, moves); }
                }
                Save(); o.JustFinished = !before && Finished;
            }
            o.Losses = Of(i).Losses; o.OfferEasier = !won && OfferEasier(i); o.NextOpen = !o.Last && Open(i + 1);
            return o;
        }

        /// <summary>Back to the first fight: stars, losses, lines and team are all forgotten.</summary>
        public void Reset() { Clear(); PlayerPrefs.DeleteKey(key); PlayerPrefs.DeleteKey(brokenKey); PlayerPrefs.Save(); }
        void Clear() { records.Clear(); shown.Clear(); team = new[] { 1, 1, 1, 1, 1 }; }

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
            var sb = new StringBuilder(); MiniJson.Write(sb, new Dictionary<string, object> { ["fights"] = fights, ["shown"] = lines, ["team"] = t });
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
                if (good && GoodTeam(t)) team = t;
            }
        }

        static int Num(Dictionary<string, object> o, string k, int max) => o.TryGetValue(k, out var v) && v is double d && !double.IsNaN(d) ? (int)Math.Max(0, Math.Min(max, d)) : 0;
    }
}
