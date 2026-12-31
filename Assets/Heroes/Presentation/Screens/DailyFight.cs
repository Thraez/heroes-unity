using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>Today's fight by this phone's clock (the fight itself: Data/DailyRecipe.cs), and random teams.</summary>
    public static class DailyFight
    {
        /// <summary>The clock. A test sets its own and puts null back.</summary>
        public static Func<DateTime> Clock;
        public static DateTime Now => Clock != null ? Clock() : DateTime.Now;

        /// <summary>Today's fight, by the local date.</summary>
        public static DayInfo Today() { return For(Now); }

        /// <summary>The fight of a date, the same on every phone.</summary>
        public static DayInfo For(DateTime date) => DailyRecipe.For(date, Tuning<DailyTuning>.I);

        public static int Cost(int[] picks) => DailyRecipe.Cost(picks);

        /// <summary>A normal team: one pick per colour with team power 10 to 12, or near the most the player can reach with fewer heroes. owns: the heroes to draw from, null for all.</summary>
        public static int[] RandomTeam(Func<int, int, bool> owns = null)
        {
            var from = new List<int>[5]; int most = 0;
            for (int c = 0; c < 5; c++)
            {
                from[c] = new List<int>(); int top = 0;
                for (int p = 0; p < Data.Offered(c); p++) if (owns == null || owns(c, p)) { from[c].Add(p); top = Math.Max(top, Data.Rar[Data.Heroes[c][p].R].Cost); }
                if (from[c].Count == 0) from[c].Add(0); most += top;
            }
            int least = Math.Min(Data.Budget, most) - 2; int[] t;
            do { t = new int[5]; for (int i = 0; i < 5; i++) t[i] = from[i][UnityEngine.Random.Range(0, from[i].Count)]; }
            while (Cost(t) > Data.Budget || Cost(t) < least);
            return t;
        }

        /// <summary>A free-pick team: five different heroes out of all of them (or of those the player has), as (colour, pick) pairs.</summary>
        public static int[][] RandomFree(Func<int, int, bool> owns = null)
        {
            var all = new List<int[]>();
            for (int c = 0; c < Data.Heroes.Length; c++) for (int p = 0; p < Data.Offered(c); p++) if (owns == null || owns(c, p)) all.Add(new[] { c, p });
            for (int i = all.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); var tmp = all[i]; all[i] = all[j]; all[j] = tmp; }
            return all.GetRange(0, 5).ToArray();
        }
    }

    /// <summary>The text of the results screen and the copied daily line. Scores, stars and feats come from the rules (Game, Rules.FeatsEarned).</summary>
    public static class FightText
    {
        public static string Num(double v) { return v.ToString("0.####", CultureInfo.InvariantCulture); }

        public static string MmSs(double t) { int s = (int)Math.Floor(t); return (s / 60) + ":" + (s % 60).ToString("00", CultureInfo.InvariantCulture); }

        /// <summary>Stars for the clipboard text, always the real star glyphs.</summary>
        public static string StarGlyphs(int n) { return new string('\u2605', Math.Max(0, n)) + new string('\u2606', Math.Max(0, 3 - n)); }

        public static string Header(Game g)
        {
            if (g.vault != null) return g.won ? "The vault is open in " + g.made + " moves" : "The vault is shut";
            if (g.single) return g.won ? g.boss.D.Name + " is down in " + g.made + " moves" : "Your team fell to " + g.boss.D.Name;
            return g.won ? (g.fights.Length == 3 ? "All three" : g.fights.Length == 2 ? "Both" : "All four") + " bosses down in " + g.made + " moves" : "Your team fell to boss " + (g.stage + 1) + " of " + g.fights.Length;
        }

        public static string Summary(Game g)
        {
            if (g.won && g.vault != null) return g.vault.Turned + (g.vault.Turned == 1 ? " hourglass" : " hourglasses") + " turned. " + g.boss.Timer + (g.boss.Timer == 1 ? " move" : " moves") + " left.";
            if (g.won) return g.specials + (g.specials == 1 ? " ability" : " abilities") + " fired. " + Rules.Living(g).Count + " of 5 heroes standing. " + MmSs(g.t) + " on the clock.";
            if (g.vault != null) return g.vault.Got + " of " + g.vault.Keys + " locks were open after " + g.made + " moves.";
            int left = (int)Math.Ceiling(100 * g.boss.Hp / g.boss.Max);
            return g.boss.D.Name + " had " + left + "% left after " + g.made + " moves.";
        }

        /// <summary>The text to copy after a daily fight. last: a line of its own at the end, or null.</summary>
        public static string DailyText(DayInfo day, Game g, IEnumerable<string> labOn, string last = null)
        {
            var sb = new StringBuilder("Heroes daily ").Append(day.Ds).Append(": ");
            sb.Append(g.won ? "won in " + g.made + " moves" : "fell to " + (g.single ? g.boss.D.Name : "boss " + (g.stage + 1)) + " after " + g.made + " moves");
            sb.Append(", best hit ").Append(Num(g.bestHit)).Append(", ").Append(StarGlyphs(g.stars));
            var on = new List<string>(labOn ?? new string[0]);
            if (on.Count > 0) sb.Append(" (lab: ").Append(string.Join(", ", on)).Append(')');
            sb.Append('\n');
            string[] sq = { "\U0001F7E5", "\U0001F7E6", "\U0001F7E9", "\U0001F7E8", "\U0001F7EA" };
            foreach (var h in g.team) sb.Append(h.Hp > 0 ? sq[Mathf.Clamp(h.C, 0, 4)] : "\u2B1B");
            if (!string.IsNullOrEmpty(last)) sb.Append('\n').Append(last);
            return sb.ToString();
        }

        /// <summary>"2 contracts, +50%", shown beside the score when contracts were on, else empty.</summary>
        public static string ContractNote(Game g)
        {
            return g.nCon > 0 ? g.nCon + (g.nCon > 1 ? " contracts" : " contract") + ", +" + 25 * g.nCon + "%" : "";
        }

        /// <summary>"15 Dec" for a daily fight's date, or the stored text when it is not a date.</summary>
        public static string ShortDate(DayInfo day)
        {
            return DateTime.TryParseExact(day.Ds, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d.ToString("d MMM", CultureInfo.InvariantCulture) : day.Ds;
        }

        /// <summary>"Best with this team: score 1,851, 2 stars, 54 moves, hit 992, chain 4". Parts never reached are left out.</summary>
        public static string BestLine(BestRecord b)
        {
            return "Best with this team: " + (b.Score > 0 ? "score " + MenuText.Count(b.Score) + ", " : "") + (b.Stars > 0 ? b.Stars + (b.Stars == 1 ? " star, " : " stars, ") : "")
                + (b.Moves > 0 ? b.Moves + (b.Moves == 1 ? " move, " : " moves, ") : "") + "hit " + MenuText.Count(b.Hit) + ", chain " + b.Chain;
        }

        /// <summary>What a hero did for its feat, as a sentence: "Vessa fired Kiln Burst 3 times in a win". The three kinds follow Data.FeatTxt.</summary>
        public static string FeatLine(Hero h)
        {
            string name = FirstName(h.Name);
            switch (h.Pick % 3)
            {
                case 0: return name + " won without falling";
                case 1: return name + " fired " + h.Sp.Name + " 3 times in a win";
                default: return name + " landed the killing blow with " + h.Sp.Name;
            }
        }

        /// <summary>"Vessa" of "Vessa Coalheart". No two heroes share a first name.</summary>
        public static string FirstName(string name)
        {
            int i = string.IsNullOrEmpty(name) ? -1 : name.IndexOf(' '); return i > 0 ? name.Substring(0, i) : name;
        }
    }
}
