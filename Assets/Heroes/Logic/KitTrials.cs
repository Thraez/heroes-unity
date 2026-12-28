// Kit changes being tried since 28 Dec (docs/hero-roster.md, "Kit changes to try"), each behind its own Lab switch and off by
// default. The hero data stays as it is: Rules.NewGame and the menus both ask here for a hero's kit under the switches, so
// what a page says and what a fight does cannot part. Asking twice gives the same answer, so a play log replays the same.
using System;
using System.Collections.Generic;
using System.Linq;
using static Heroes.Logic.Data;

namespace Heroes.Logic
{
    public static class KitTrials
    {
        /// <summary>Lab 'rallyless': the share of every other hero's bar Moss's Rally fills.</summary>
        public static double RallyLess = 0.2;

        /// <summary>Lab 'tideheal': what High Tide heals more for each match its turn makes, as a share of full health.</summary>
        public static double TideHeal = 0.03;
        const string NetText = "Hits for #hitx, heals the team #pow% and sinks the Tide gems that can move to the bottom of their columns.";
        const string TideText = "Hits for #hitx, heals standing heroes #pow% and moves the bottom row to the top. Each match that makes right away heals #rest% more. A column with a frozen gem, a shell or a lock stays still.";

        /// <summary>The ability s as these switches make it, or s itself when none of them touches it.</summary>
        public static SpDef Sp(SpDef s, Lab lab)
        {
            if (s == null || lab == null) return s;
            if (lab.rallyless && s.Kind == "rally") { s = s.Clone(); s.Pow = RallyLess; }
            // the extra healing for each match belongs to Mirel's wave, and Pell keeps his flat heal
            if (lab.tideheal && s.Kind == "castnet") { s = s.Clone(); s.Rest = 0; s.Text = NetText; }
            if (lab.tideheal && s.Kind == "hightide") { s = s.Clone(); s.Rest = TideHeal; s.Text = TideText; }
            return s;
        }
        /// <summary>The hero with its ability under these switches, or h itself when nothing changes.</summary>
        public static HeroDef Of(HeroDef h, Lab lab)
        {
            var s = h != null ? Sp(h.Sp, lab) : null; if (s == null || ReferenceEquals(s, h.Sp)) return h;
            h = h.Clone(); h.Sp = s; return h;
        }
    }

    public static partial class Rules
    {
        // Lab 'tideheal': the matches High Tide's turn made, given the ones that stood before it. One that stood before and only
        // came down with its columns is not the wave's doing (a cast can land in the middle of a chain). sank: the rows each
        // cell's gem came down, as TurnColumns gives it.
        static int MadeByTurn(Game g, List<Group> before, int[] sank)
        {
            int n = 0;
            foreach (var x in FindGroups(g))
            {
                var was = new HashSet<int>(); foreach (int j in x.Cells) was.Add(j - sank[j] * Gemc);
                if (!before.Exists(b => b.K == x.K && was.SetEquals(b.Cells))) n++;
            }
            return n;
        }
    }
}
