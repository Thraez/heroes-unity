using System;
using System.Collections.Generic;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>The heroes a player has, worked out by Ownership.Of. Heroes are named by slug.</summary>
    public sealed class Owned
    {
        readonly HashSet<string> has = new HashSet<string>();
        /// <summary>The heroes won so far, without the starters: by fight first, then by stars.</summary>
        public readonly List<string> Won = new List<string>();
        /// <summary>The hero each fight (by its place in the journey) has brought.</summary>
        public readonly Dictionary<int, string> Brought = new Dictionary<int, string>();
        /// <summary>The first won fight whose choice was not made yet, or -1.</summary>
        public int PendingFight = -1;
        /// <summary>The heroes of that choice.</summary>
        public string[] Pending = new string[0];

        public bool Has(string slug) => slug != null && has.Contains(slug);
        public bool Has(int c, int i) => c >= 0 && c < Data.Heroes.Length && i >= 0 && i < Data.Heroes[c].Length && Has(HeroArtLibrary.Slug(Data.Heroes[c][i].Name));
        internal void Start(string slug) { has.Add(slug); }
        internal void Win(string slug) { if (has.Add(slug)) Won.Add(slug); }
    }

    /// <summary>What a fight not won yet will bring.</summary>
    public sealed class Bringing
    {
        /// <summary>The heroes it can be. Empty: none.</summary>
        public string[] Heroes = new string[0];
        /// <summary>The player picks one of them.</summary>
        public bool Choice;
    }

    /// <summary>
    /// Which heroes the player has. Worked out from the fights won, the stars and the stored choices, never saved, so nothing
    /// can be lost and an old save needs no change. Pure: the app, the tests and the bots' report all ask here. A hero who is
    /// still hidden (Data.NoFigureYet) is passed over wherever they are named.
    /// </summary>
    public static class Ownership
    {
        /// <summary>The colour and pick of a slug. False for a name nobody has.</summary>
        public static bool Find(string slug, out int c, out int i)
        {
            for (c = 0; c < Data.Heroes.Length; c++) for (i = 0; i < Data.Heroes[c].Length; i++) if (HeroArtLibrary.Slug(Data.Heroes[c][i].Name) == slug) return true;
            c = i = -1; return false;
        }
        public static HeroDef Def(string slug) => Find(slug, out int c, out int i) ? Data.Heroes[c][i] : null;
        public static bool Offered(string slug) => Find(slug, out int c, out int i) && i < Data.Offered(c);

        /// <param name="stars">Stars of a fight by its place in the journey, 0 while it is not won.</param>
        /// <param name="choice">The hero chosen after a fight, by the fight's id, or null.</param>
        public static Owned Of(JourneyData j, Func<int, int> stars, Func<string, string> choice)
        {
            var o = new Owned(); foreach (var s in j.starters) o.Start(s);
            var fights = j.Fights; int total = 0;
            for (int i = 0; i < fights.Count; i++)
            {
                int n = stars(i); total += n; if (n <= 0) continue;
                var left = Left(fights[i], o); if (left.Count == 0) continue;
                string who = left.Count == 1 ? left[0] : choice(fights[i].id);
                if (who != null && left.Contains(who)) { o.Win(who); o.Brought[i] = who; }
                else if (o.PendingFight < 0) { o.PendingFight = i; o.Pending = left.ToArray(); }
            }
            foreach (int i in j.Specials) total += stars(i);
            foreach (var s in j.starSteps) if (total >= s.stars && Offered(s.hero)) o.Win(s.hero);
            return o;
        }

        static List<string> Left(ChapterFight f, Owned o) { var l = new List<string>(); if (f.joins != null) foreach (var s in f.joins) if (Offered(s) && !o.Has(s) && !l.Contains(s)) l.Add(s); return l; }

        /// <summary>What a fight not won yet will bring. Fights before it that draw on the same heroes take theirs first.</summary>
        public static Bringing Brings(JourneyData j, int fight, Func<int, int> stars, Owned o)
        {
            var fights = j.Fights; var b = new Bringing(); if (fight < 0 || fight >= fights.Count || stars(fight) > 0) return b;
            var left = Left(fights[fight], o); int rest = left.Count;
            for (int i = 0; i < fight; i++) if (!o.Brought.ContainsKey(i) && fights[i].joins != null && Left(fights[i], o).Exists(left.Contains)) rest--;
            if (rest <= 0) return b;
            b.Heroes = left.ToArray(); b.Choice = rest > 1; return b;
        }

        /// <summary>How a hero not won yet joins, as a short line for the team page and the Heroes page. A "choice" where the player picks one of several.</summary>
        public static string Where(JourneyData j, string slug, Func<int, int> stars, Owned o)
        {
            for (int i = 0; i < j.Count; i++)
            {
                var b = Brings(j, i, stars, o); if (Array.IndexOf(b.Heroes, slug) < 0) continue;
                return (b.Choice ? "Choice after fight " : "Win fight ") + j.Number(i) + " of chapter " + (j.ChapterOf(i) + 1);
            }
            var s = j.starSteps.Find(x => x.hero == slug); if (s == null) return "";
            int have = 0; for (int i = 0; i < j.Count; i++) have += stars(i); foreach (int i in j.Specials) have += stars(i); return s.stars + " stars, you have " + have;
        }

        /// <summary>The next hero that stars bring, or null when there is none left.</summary>
        public static StarStep NextStep(JourneyData j, int total, Owned o)
        {
            StarStep best = null; foreach (var s in j.starSteps) if (s.stars > total && Offered(s.hero) && !o.Has(s.hero) && (best == null || s.stars < best.stars)) best = s;
            return best;
        }

        /// <summary>The team with every hero the player does not have changed for the first of that colour they do have.</summary>
        public static int[] Safe(int[] team, Func<int, int, bool> owns)
        {
            var t = new int[5];
            for (int c = 0; c < 5; c++) { t[c] = team != null && c < team.Length ? team[c] : 0; if (!owns(c, t[c])) t[c] = First(c, owns); }
            return t;
        }

        static int First(int c, Func<int, int, bool> owns) { for (int i = 0; i < Data.Offered(c); i++) if (owns(c, i)) return i; return 0; }

        /// <summary>The same for a team of any five: nobody comes twice.</summary>
        public static int[][] Safe(int[][] team, Func<int, int, bool> owns)
        {
            var t = new int[team.Length][]; bool In(int c, int i) { foreach (var x in t) if (x != null && x[0] == c && x[1] == i) return true; return false; }
            for (int s = 0; s < t.Length; s++) if (owns(team[s][0], team[s][1]) && !In(team[s][0], team[s][1])) t[s] = new[] { team[s][0], team[s][1] };
            for (int s = 0; s < t.Length; s++)
            {
                if (t[s] != null) continue;
                // the hero's own colour first, then the others in turn: five starters always fill five places
                for (int d = 0; d < 5 && t[s] == null; d++) { int c = (Math.Max(0, team[s][0]) + d) % 5; for (int i = 0; i < Data.Offered(c) && t[s] == null; i++) if (owns(c, i) && !In(c, i)) t[s] = new[] { c, i }; }
                if (t[s] == null) t[s] = new[] { s % 5, 0 };
            }
            return t;
        }
    }
}
