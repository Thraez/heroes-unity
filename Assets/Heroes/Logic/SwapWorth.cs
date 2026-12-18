using System;
using System.Collections.Generic;
using System.Linq;

namespace Heroes.Logic
{
    /// <summary>
    /// What a swap would do, worked out on a copy of the fight so nothing in the real one moves. It only counts what a player
    /// could see coming: the match, the blasts and pieces it sets off, and the links that follow among gems already on the
    /// board. Gems that would fall in are unknown, so they are given colours that match nothing, and the copy draws from its
    /// own random numbers. The real swap often pays more, when new gems join in.
    /// </summary>
    public sealed class SwapWorth
    {
        /// <summary>False: the rules refuse the swap (no match there).</summary>
        public bool Ok;
        /// <summary>Damage to the boss from the swap itself. Abilities it fills are named in <see cref="Ready"/>, not counted.</summary>
        public double Damage;
        public int Links, Size, Mul;      // links of the chain; the biggest match of the first link and what it multiplies by
        public int Blasts, Prisms, Marks; // specials that go off; the boss's marked squares cleared (Lab 'counter')
        public int Makes;                 // the best special the swap makes: 0 none, 1 blast, 2 prism
        public string Fusion;
        public bool Wins, Breaks;         // it ends this boss; it breaks the boss's mega
        public List<int> Cells = new List<int>(), Pieces = new List<int>(), Ready = new List<int>();   // the first link's cells, as the board stands after the swap; slots of hero pieces matched; slots whose bar fills

        /// <summary>A gem already on the board that the first fall moves: from and to cells (as the board stands after the swap), its
        /// colour, its special (0 none, 1 blast, 2 prism) and the slot of the hero piece on it, or -1. New: the match makes this
        /// blast or prism; it is listed even when it stays in its cell.</summary>
        public struct Landing { public int From, To, C, Sg, Slot; public bool New; }
        /// <summary>Where the gems on the board come to lie after the first match (setting "Landing preview"). New gems are not in it.</summary>
        public List<Landing> Lands = new List<Landing>();
        bool fell; readonly List<int> made = new List<int>();   // cells where the link just played made a blast or a prism

        // The first fall only, read before the unknown gems get their stand-in colours.
        void Landed(Game o, IReadOnlyList<int> fall)
        {
            if (fell) return; fell = true; const int W = Data.Gemc;
            for (int j = 0; j < fall.Count; j++)
                if (fall[j] > 0 ? j / W >= fall[j % W] : made.Contains(j)) Lands.Add(new Landing { From = j - fall[j] * W, To = j, C = o.gems[j], Sg = o.sg[j], Slot = o.hpc != null ? o.hpc[j] : -1, New = made.Contains(j - fall[j] * W) });
        }

        public static SwapWorth Of(Game g, int a, int b)
        {
            var w = new SwapWorth();
            if (g == null || !Rules.CanSwap(g)) return w;
            var o = Bots.GameCopy.Of(g, new Rng(1));
            if (!Rules.SwapGems(o, a, b)) return w;
            w.Ok = true; o.ev.Clear();
            var full = g.team.Select(h => h.Hp > 0 && h.Charge >= h.Need).ToArray();
            var unseen = new bool[o.gems.Length];
            for (int guard = 0; guard < 400 && o.res != null && !o.over; guard++)
            {
                // the board would come to rest: stop before the move ends, so the boss's turn is never played
                if (!o.res.Fuse && (o.res.Pops == null || o.res.Pops.Count == 0) && !o.prime.Any(p => p) && Rules.FindGroups(o).Count == 0) break;
                o.res.T = 0; int link = o.res.Chain; Rules.Step(o, 0);
                // a full bar casts in the real fight; here it is only named, and the chain goes on
                foreach (int s in o.queue) if (!full[s] && !w.Ready.Contains(s)) w.Ready.Add(s);
                o.queue.Clear();
                bool next = false; w.made.Clear();
                foreach (var e in o.ev) next |= w.See(e, link == 0);
                var fall = o.ev.LastOrDefault(e => e.T == "fall"); o.ev.Clear();
                w.Links = Math.Max(w.Links, o.res != null ? o.res.Chain : w.Links);
                if (next) { w.Wins = true; break; }
                if (fall != null) w.Landed(o, fall.Ints("fall"));
                if (fall != null) Unseen(o, fall.Ints("fall"), ref unseen);
            }
            if (o.lab.combo && !o.over && !w.Wins && o.potLinks > 1)
            {
                // the combo's last hit; it lands as worked out (no hex or element on top), so it beats the boss when it is at least what is left
                double last = Math.Max(0, JsMath.Round(o.potBase * o.potMul) - o.potDealt);
                w.Damage += last; if (last > 0 && last >= o.boss.Hp) w.Wins = true;
            }
            if (o.over && o.won) w.Wins = true;
            for (int i = 0; i < o.team.Length; i++) { var h = o.team[i]; if (!full[i] && h.Hp > 0 && h.Charge >= h.Need && !w.Ready.Contains(i)) w.Ready.Add(i); }
            return w;
        }

        // Counts one event; true when this boss is beaten.
        bool See(GameEvent e, bool first)
        {
            switch (e.T)
            {
                case "bosshit": Damage += e.Num("d"); break;
                case "match":
                    if (!first) break;
                    if (e.Int("n") > Size) { Size = e.Int("n"); Mul = e.Int("sm"); }
                    Cells.AddRange(e.Ints("cells")); break;
                case "blast": if (e.Int("kind") == 2) Prisms++; else if (e.Int("kind") == 1 || e.Int("kind") == 3) Blasts++; break;
                case "born": made.Add(e.Int("j")); Makes = Math.Max(Makes, e.Int("kind")); break;
                case "fusion": Fusion = e.Str("what"); break;
                case "unmark": Marks += e.Ints("cells").Count; break;
                case "megabreak": Breaks = true; break;
                case "hpiece": if (e.Str("op") == "clear" && !Pieces.Contains(e.Int("slot"))) Pieces.Add(e.Int("slot")); break;
                case "nextboss": return true;
            }
            return false;
        }

        // Follows the gems nobody has seen yet as they fall, and colours them so that none of them is part of a match.
        static void Unseen(Game o, IReadOnlyList<int> fall, ref bool[] was)
        {
            const int W = Data.Gemc; var now = new bool[o.gems.Length];
            for (int j = 0; j < now.Length; j++) { int fresh = fall[j % W]; now[j] = j / W < fresh || (fall[j] > 0 && was[j - fall[j] * W]) || (fall[j] == 0 && was[j]); }
            was = now;
            for (int j = 0; j < now.Length; j++)
            {
                if (!now[j]) continue;
                if (o.hpc != null) o.hpc[j] = -1;   // which piece comes back is not known either
                for (int k = 0; k < 5; k++) { o.gems[j] = (j + k) % 5; if (!Rules.FindGroups(o).Any(x => x.Cells.Contains(j))) break; }
            }
        }
    }
}
