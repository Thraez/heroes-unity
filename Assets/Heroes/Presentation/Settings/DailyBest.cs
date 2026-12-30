using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>What the player reached in the fight of one day. The stars and the moves are each the best, so they can come from two wins.</summary>
    public sealed class DailyBest
    {
        /// <summary>Fights of that day played to the end.</summary>
        public int Tries;
        /// <summary>Best stars and fewest moves of a win, 0 while there is none.</summary>
        public int Stars, Moves;
        /// <summary>The least boss health left after a loss, in percent, 0 while there is no loss.</summary>
        public int Left;
        public bool Won => Stars > 0;
    }

    /// <summary>What a finished fight of the day gave, for the results screen.</summary>
    public sealed class DailyOutcome
    {
        public DayInfo Day; public bool Won, Saved; public int Moves, Left;
        /// <summary>The best of that day before this fight, and with it.</summary>
        public DailyBest Before, Best;
    }

    /// <summary>
    /// The best of the one day that was played last (PlayerPrefs, heroes.daily). Asked for any other day it knows nothing, so a
    /// new day starts clean by itself. It keeps no history and counts no days: a day missed leaves no mark. A clock that was turned
    /// back does not lose the newer day: a fight of an earlier one is not written down. The fight's fingerprint stands with the day,
    /// so a best from before an update that changed the fight is not one of this fight.
    /// </summary>
    public static class DailyStore
    {
        public const string Pref = "heroes.daily";

        /// <summary>The day of the last fight that was not written down, until one is. Only for this run of the app: the page then does not call that day unplayed.</summary>
        public static string Unsaved { get; private set; }

        /// <param name="k">What the day's fight is made with. Null: the tuning of the game.</param>
        public static DailyBest Of(DayInfo of, string keyPrefix = "", DailyTuning k = null)
        {
            var b = new DailyBest();
            if (!(Saved(keyPrefix) is Dictionary<string, object> o) || !(o.TryGetValue("day", out var d) && d is string day && day == of.Ds) || !(o.TryGetValue("recipe", out var r) && r is string recipe && recipe == Recipe(of, k))) return b;
            int Num(string k, int max) => o.TryGetValue(k, out var v) && v is double n && !double.IsNaN(n) ? (int)Math.Max(0, Math.Min(max, n)) : 0;
            b.Tries = Num("tries", 99999); b.Stars = Num("stars", 3); b.Moves = b.Won ? Num("moves", 9999) : 0; b.Left = Num("left", 100); return b;
        }

        static string Recipe(DayInfo day, DailyTuning k = null) => DailyRecipe.Fingerprint(day, k ?? Tuning<DailyTuning>.I);

        /// <summary>Whether a day at most two days later than this one is written down. Further ahead the clock was wrong then, and that must not hold back every day until it. A text that is no date holds nothing back.</summary>
        static bool NewerKept(string ds, string keyPrefix)
        {
            return Saved(keyPrefix) is Dictionary<string, object> o && o.TryGetValue("day", out var d) && d is string kept && Date(kept, out var a) && Date(ds, out var b) && a > b && (a - b).TotalDays <= 2;
        }
        static bool Date(string ds, out DateTime date) => DateTime.TryParseExact(ds, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
        static object Saved(string keyPrefix) { try { return MiniJson.Parse(PlayerPrefs.GetString(keyPrefix + Pref, "")); } catch (Exception) { return null; } }

        /// <summary>Writes down a finished fight under the day it was started on. Nothing is kept with save off (a test button was used), or when a later day is written down already.</summary>
        public static DailyOutcome Record(DayInfo day, Game g, bool save = true, string keyPrefix = "")
        {
            save = save && !NewerKept(day.Ds, keyPrefix); var was = Of(day, keyPrefix); var b = new DailyBest { Tries = was.Tries, Stars = was.Stars, Moves = was.Moves, Left = was.Left };
            var o = new DailyOutcome { Day = day, Won = g.won, Saved = save, Moves = g.made, Left = g.won ? 0 : LeftOf(g), Before = was, Best = b };
            Unsaved = save ? null : day.Ds; if (!save) return o;
            b.Tries++;
            if (g.won) { b.Stars = Math.Max(b.Stars, Math.Max(1, g.stars)); b.Moves = was.Won ? Math.Min(was.Moves, g.made) : g.made; }
            else b.Left = was.Left == 0 ? o.Left : Math.Min(was.Left, o.Left);
            var sb = new StringBuilder(); MiniJson.Write(sb, new Dictionary<string, object> { ["day"] = day.Ds, ["recipe"] = Recipe(day), ["tries"] = b.Tries, ["stars"] = b.Stars, ["moves"] = b.Moves, ["left"] = b.Left });
            PlayerPrefs.SetString(keyPrefix + Pref, sb.ToString()); PlayerPrefs.Save(); return o;
        }

        static int LeftOf(Game g) => Math.Max(1, (int)Math.Ceiling(100 * g.boss.Hp / g.boss.Max));
    }

    /// <summary>The words of today's fight: its page, the way in and the results say the same.</summary>
    public static class DailyWords
    {
        static string Moves(int n) => MenuText.Count(n) + (n == 1 ? " move" : " moves");

        /// <summary>"Tuesday 29 December".</summary>
        public static string Date(DayInfo day) => DateTime.ParseExact(day.Ds, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToString("dddd d MMMM", CultureInfo.InvariantCulture);

        /// <summary>"Won in 27 moves." or "Not won yet. Closest: 12% left." Empty while the day was not played.</summary>
        public static string Reached(DailyBest b) => b.Won ? "Won in " + Moves(b.Moves) + "." : b.Tries > 0 ? "Not won yet. Closest: " + b.Left + "% left." : "";

        /// <summary>The same with what to try next: "Won in 27 moves. Try for fewer."</summary>
        public static string Best(DailyBest b) => b.Won ? Reached(b) + " Try for fewer." : Reached(b);

        /// <summary>The line on the page of the day.</summary>
        public static string Page(DayInfo day, DailyBest b) => b.Tries > 0 ? Best(b) : DailyStore.Unsaved == day.Ds ? "Your last fight was not saved." : "Not played yet.";

        /// <summary>How a finished fight compares with the best of its day.</summary>
        public static string Compare(DailyOutcome o)
        {
            if (!o.Saved) return "This fight was not saved."; var was = o.Before;
            if (o.Won)
            {
                if (!was.Won) return "Your first win in this fight. Try for fewer moves.";
                int d = was.Moves - o.Moves;
                return d > 0 ? Moves(d) + " fewer than your best before." : d == 0 ? "As good as your best: " + Moves(was.Moves) + "." : "Your best is still " + Moves(was.Moves) + ".";
            }
            if (was.Won) return "Your best is still a win in " + Moves(was.Moves) + ".";
            return was.Tries == 0 ? "The board is the same on every try." : o.Left < was.Left ? "Your closest try so far." : "Your closest try left " + was.Left + "%.";
        }

        /// <summary>The line of today in the copied text. After a fight that was not saved "not won yet" could be untrue, so it is left out.</summary>
        public static string CopyLine(DailyOutcome o) => Data.Bosses[o.Day.Boss].Name + (o.Best.Won ? ", best of the day " + Moves(o.Best.Moves) + " " + FightText.StarGlyphs(o.Best.Stars) : o.Saved ? ", not won yet" : "");
    }
}
