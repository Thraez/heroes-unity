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

        /// <summary>The ability s as these switches make it, or s itself when none of them touches it.</summary>
        public static SpDef Sp(SpDef s, Lab lab)
        {
            if (s == null || lab == null) return s;
            if (lab.rallyless && s.Kind == "rally") { s = s.Clone(); s.Pow = RallyLess; }
            return s;
        }
        /// <summary>The hero with its ability under these switches, or h itself when nothing changes.</summary>
        public static HeroDef Of(HeroDef h, Lab lab)
        {
            var s = h != null ? Sp(h.Sp, lab) : null; if (s == null || ReferenceEquals(s, h.Sp)) return h;
            h = h.Clone(); h.Sp = s; return h;
        }
    }
}
