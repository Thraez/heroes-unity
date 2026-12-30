using System;
using System.Collections.Generic;
using System.Globalization;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>The fight of one date: its label (YYYY-MM-DD), the seed of its board, the boss and the team (one pick index per colour).</summary>
    public sealed class DayInfo
    {
        public string Ds; public int Seed, Boss; public int[] Team;
    }

    /// <summary>
    /// What a date's fight is. Only the date and DailyTuning decide it, so every phone gets the same one. No Unity in here: the
    /// bots compile this file too (Tools/journeybots).
    /// </summary>
    public static class DailyRecipe
    {
        // Two days in a row share neither the boss nor a hero. A day that looked back at the day before would have to look back
        // for ever, so every other day rolls freely and the days between avoid both neighbours.
        public static DayInfo For(DateTime date, DailyTuning k)
        {
            date = date.Date; var near = new List<DayInfo>();
            if (date.Ticks / TimeSpan.TicksPerDay % 2 != 0) { near.Add(Roll(date.AddDays(-1), near, k)); near.Add(Roll(date.AddDays(1), new List<DayInfo>(), k)); }
            return Roll(date, near, k);
        }

        /// <summary>A date as DayInfo.Ds has it.</summary>
        public static string DateOf(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        static DayInfo Roll(DateTime date, List<DayInfo> not, DailyTuning k)
        {
            string ds = DateOf(date); int seed = SeedOf(ds); var r = new Rng(seed ^ 0x5bd1e995);
            var bosses = Left(Data.Bosses.Length, b => not.Exists(d => d.Boss == b)); int boss = bosses[(int)(r.Next() * bosses.Count)];
            // every team these heroes can make, and of those the ones with a fair power; with none, the nearest to it
            var teams = new List<int[]> { new int[0] };
            for (int c = 0; c < 5; c++)
            {
                int colour = c; var next = new List<int[]>(); var picks = Left(Data.Offered(c), p => not.Exists(d => d.Team[colour] == p));
                foreach (var t in teams) foreach (int p in picks) { var u = new int[c + 1]; t.CopyTo(u, 0); u[c] = p; next.Add(u); }
                teams = next;
            }
            int Off(int[] t) { int cost = Cost(t); return Math.Max(0, Math.Max(k.powerLeast - cost, cost - k.powerMost)); }
            int best = int.MaxValue; foreach (var t in teams) best = Math.Min(best, Off(t));
            teams = teams.FindAll(t => Off(t) == best);
            return new DayInfo { Ds = ds, Seed = seed, Boss = boss, Team = teams[(int)(r.Next() * teams.Count)] };
        }

        // The places 0 to n - 1 without the ones to avoid; all of them when nothing would be left.
        static List<int> Left(int n, Predicate<int> avoid)
        {
            var l = new List<int>(); for (int i = 0; i < n; i++) if (!avoid(i)) l.Add(i);
            if (l.Count == 0) for (int i = 0; i < n; i++) l.Add(i);
            return l;
        }

        /// <summary>FNV-1a over the digits of YYYY-MM-DD.</summary>
        static int SeedOf(string ds) => (int)(Fnv(ds.Replace("-", "")) % 1000000000u) + 1;

        static uint Fnv(string s) { uint h = 2166136261u; foreach (char ch in s) { h ^= ch; h = unchecked(h * 16777619u); } return h; }

        /// <summary>
        /// A short mark of what the day's fight is: the boss, the five heroes, his health, how hard he hits and the rules it is fought with. An update can change
        /// them within a day, and then a best from before is a best in another fight (DailyStore). By name, since places in the lists move.
        /// </summary>
        public static string Fingerprint(DayInfo day, DailyTuning k)
        {
            var b = k.bosses[day.Boss]; var s = Data.Bosses[day.Boss].Name; for (int c = 0; c < day.Team.Length; c++) s += "|" + Data.Heroes[c][day.Team[c]].Name;
            return Fnv(s + "|" + b.hp.ToString("R", CultureInfo.InvariantCulture) + "|" + b.dmg.ToString("R", CultureInfo.InvariantCulture) + "|" + k.on + "|" + ChapterData.Asks[day.Boss].rule).ToString("x8", CultureInfo.InvariantCulture);
        }

        /// <summary>Team power of one pick per colour.</summary>
        public static int Cost(int[] picks) => Data.TeamCost(TeamPick.Picks(picks));

        /// <summary>The options of a day's fight. Nothing comes from the player's settings: the same fight for everyone.</summary>
        public static GameOptions Options(DayInfo day, DailyTuning k)
        {
            var b = k.bosses[day.Boss];
            return new GameOptions
            {
                Seed = day.Seed, Team = TeamPick.Picks(day.Team), Boss = day.Boss, Mode = "moves", Level = 1, Rank = 0, Contracts = new string[0],
                Lab = Lab.Parse(k.on + "," + ChapterData.Asks[day.Boss].rule), Tweaks = new[] { new BossTweak { Hp = b.hp, Dmg = b.dmg, Par = b.stars } },
            };
        }
    }
}
