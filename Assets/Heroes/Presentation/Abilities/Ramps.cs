using System;
using Heroes.Logic;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The ramp abilities after their cast (surge, stoke, swell). Their storyboards end long before the ramp does, so the
    /// rules' <c>ramp</c> events (grow, end, lost) come here from HeroesFx and go to the kind's static handlers, which are
    /// not tied to any cutscene. The running count the player reads while a ramp is live is drawn from the rules' state
    /// each frame (<c>g.ramps</c>, <c>g.burns</c>), never added up from events, because a ramp or a burn can go without an
    /// event (a new boss clears them). The boss plate's status row shows it through <see cref="BurnTag"/> and
    /// <see cref="Tags"/>: one short line per live ramp, clear of the hero cards and the damage numbers.
    /// </summary>
    public static class Ramps
    {
        /// <summary>HeroesFx hands every <c>ramp</c> event here.</summary>
        public static void Play(HeroesFx fx, GameEvent e)
        {
            if (fx == null || e == null) return;
            string op = e.Str("op"), kind = e.Str("kind");
            switch (kind)
            {
                case "surge":
                    if (op == "grow") Surge.Grow(fx, e);
                    else if (op == "end") Surge.End(fx, e);
                    else if (op == "lost") Surge.Lost(fx, e);
                    break;
                case "stoke":
                    if (op == "grow") Stoke.Grow(fx, e);
                    break;
                case "wall": if (op == "grow") LivingWall.Grow(fx, e); break;
                case "doublestep": if (op == "step") DoubleStep.Step(fx, e); break;
                case "kiln":
                    if (op == "grow") KilnPressure.Grow(fx, e);
                    else if (op == "end") KilnPressure.End(fx, e);
                    break;
                case "countdown":
                    if (op == "grow") Countdown.Grow(fx, e);
                    else if (op == "end") Countdown.End(fx, e);
                    else if (op == "lost") Countdown.Lost(fx, e);
                    break;
                case "swell":
                    if (op == "grow") Swell.Grow(fx, e);
                    else if (op == "end") Swell.End(fx, e);
                    break;
            }
        }

        // Countdown: the attacks it holds. With Lab 'countswap' also the swap they are from, and no number before a swap was made.
        static string CountOf(Ramp r) => r.Per <= 0 ? " " + r.N + "x" : r.Kept > 0 ? " " + r.N + "x (swap " + r.Kept + ")" : r.Swaps > 0 ? " " + r.N + "x (the least)" : ", no swap kept yet";
        static string Moves(int n) => n + (n == 1 ? " move" : " moves");

        /// <summary>
        /// The status row's burn line: "Burning" for a plain burn, and for a stoked one the moves it still burns and the
        /// extra moves it has earned ("Burning 5 moves, +1"). Read from g.burns now.
        /// </summary>
        public static string BurnTag(Game g)
        {
            if (g == null || g.burns == null || g.burns.Count == 0) return "Burning";
            int left = 0, extra = 0; bool stoked = false;
            foreach (var b in g.burns)
            {
                if (b.Left > left) left = b.Left;
                if (b.Cap > 0 || b.Extra > 0) { stoked = true; if (b.Extra > extra) extra = b.Extra; }
            }
            if (!stoked || left <= 0) return "Burning";
            return "Burning " + Moves(left) + (extra > 0 ? ", +" + extra : "");
        }

        /// <summary>
        /// One line per live ramp, in the caster's colour: surge "Riptide 7/10, 2 moves" (gems counted, the cap, moves
        /// left), swell "Undertow 6/10" (gems counted). Read from g.ramps now.
        /// </summary>
        public static void Tags(Game g, Action<string, int> add)
        {
            if (g == null || g.ramps == null || add == null) return;
            // Dawn's Sunspot (Lab variant): the lit middle gem, moves left and delays left, in Sun's colour
            if (g.sun != null) add("Sunspot on the middle gem, " + Moves(Mathf.Max(0, g.sun.Left)) + ", " + g.sun.Uses + " left", 3);
            foreach (var r in g.ramps)
            {
                if (r == null || r.H == null) continue;
                string name = r.H.Sp != null && !string.IsNullOrEmpty(r.H.Sp.Name) ? r.H.Sp.Name : r.Kind == "surge" ? "Riptide" : "Undertow";
                string count = r.Cap > 0 && r.Cap < int.MaxValue ? r.N + "/" + r.Cap : r.N.ToString();
                if (r.Kind == "surge") add(name + " " + count + ", " + Moves(Mathf.Max(0, r.Left)), r.C);
                else if (r.Kind == "swell") add(name + " " + count, r.C);
                else if (r.Kind == "wall") add(name + ", " + Moves(Mathf.Max(0, r.Left)), r.C);
                else if (r.Kind == "doublestep") { if (r.H.Hp > 0) add(name + ": " + (r.N > 0 ? "free swap ready" : "next swap costs the move") + ", " + Moves(Mathf.Max(0, r.Left)), r.C); }
                else if (r.Kind == "countdown") add(name + CountOf(r) + ", " + Moves(Mathf.Max(0, r.Left)), r.C);
                else if (r.Kind == "kiln") add(name + " " + count + " blasts, " + Moves(Mathf.Max(0, r.Left)), r.C);
            }
            foreach (var h in g.team) if (h.Blooms > 0 && h.Hp > 0) add("Full Bloom, " + (g.lab.bloomown ? "your next " : "") + h.Blooms + (h.Blooms == 1 ? " match" : " matches"), h.C);
            foreach (var h in g.team) if (h.Shots > 0 && h.Hp > 0) add("Longshot, " + h.Shots + (h.Shots == 1 ? " match" : " matches"), h.C);
        }
    }
}
