// Hero pieces (switch 'heropieces', off by default): each hero is also a gem of its colour on the board, marked in g.hpc.
// Rules.cs calls in here from small hooks; with the switch off g.hpc is null, nothing here runs and no random number is
// drawn. Design: docs/hero-piece-mode.md; what was built and where it differs: docs/hero-piece-mode-built.md.
// Every event is "hpiece" with an "op"; cells are where the gems stood before the step's "fall" event.
using System;
using System.Collections.Generic;
using static Heroes.Logic.Data;

namespace Heroes.Logic
{
    public static partial class Rules
    {
        // ---- read only, for the screens and the bot ----

        /// <summary>The slot of the hero whose piece sits in this cell, or -1 (always -1 with the switch off).</summary>
        public static int HeroAt(Game g, int j) => g.hpc != null && j >= 0 && j < g.hpc.Length ? g.hpc[j] : -1;
        /// <summary>The cell this hero's piece sits in, or -1 while it is off the board.</summary>
        public static int HeroCell(Game g, int slot) { if (g.hpc != null && slot >= 0) for (int j = 0; j < g.hpc.Length; j++) if (g.hpc[j] == slot) return j; return -1; }

        /// <summary>Whether this hero's piece power works now: the piece is on the board, its hero stands, and a passive one is
        /// not frozen. An on-match power "works" while it would fire if its piece were cleared.</summary>
        public static bool HeroPieceOn(Game g, int slot) => PowerCell(g, slot, null) >= 0;

        /// <summary>The cells a working passive power marks, for drawing: the four neighbours for Spring, the cells above the piece up to its
        /// hero's feet for Bark. Empty when the power is off or marks nothing.</summary>
        public static List<int> PieceAuraCells(Game g, int slot)
        {
            var o = new List<int>(); int j = PowerCell(g, slot, null); if (j < 0) return o;
            string key = PiecePowerOf(g.team[slot].Name).Key;
            if (key == "spring") o = Around(g, j);
            else if (key == "bark") for (int i = j - Gemc; i >= 0; i -= Gemc) o.Add(i);
            return o;
        }
        // The cells up, down, left and right of j.
        static List<int> Around(Game g, int j)
        {
            var o = new List<int>(4); int r = j / Gemc, c = j % Gemc;
            if (r > 0) o.Add(j - Gemc); if (r < g.GR - 1) o.Add(j + Gemc); if (c > 0) o.Add(j - 1); if (c < Gemc - 1) o.Add(j + 1);
            return o;
        }
        // A match touches a piece when one of its gems is next to it, or is it.
        static bool Touches(Group gr, int j) { foreach (int i in gr.Cells) if (i == j || GemAdj(i, j)) return true; return false; }

        /// <summary>Light Feet can be used now: Sola's piece works, its free step is not spent this move, and no Rush runs.</summary>
        public static bool FreeStepReady(Game g)
        {
            if (g.hpc == null || g.rush > 0 || g.hpStepMade == g.made) return false;
            for (int s = 0; s < g.team.Length; s++) if (PowerCell(g, s, "lightfeet") >= 0) return true;
            return false;
        }
        static bool LightFeetAt(Game g, int j) => g.hpc[j] >= 0 && PowerCell(g, g.hpc[j], "lightfeet") == j;

        // The cell slot's piece works from, or -1; with a key, only if it is that power.
        static int PowerCell(Game g, int slot, string key)
        {
            if (g.hpc == null || slot < 0 || g.team[slot].Hp <= 0) return -1;
            var p = PiecePowerOf(g.team[slot].Name); if (p == null || (key != null && p.Key != key)) return -1;
            int j = HeroCell(g, slot); return j >= 0 && !(p.Passive && g.ice[j] != 0) ? j : -1;
        }
        static GameEvent PowerEvent(Game g, int j, int slot, string key) { g.hpFires[slot]++; return Hp("power").Add("j", j).Add("slot", slot).Add("key", key); }

        static GameEvent Hp(string op) => E("hpiece").Add("op", op);
        static int HeroCellsOf(Game g, int c) { int n = 0; if (g.hpc != null) foreach (int s in g.hpc) if (s >= 0 && g.team[s].C == c) n++; return n; }

        // ---- start, places, clearing, coming back ----

        // Each piece starts in the top row of its own column. Heroes of one colour (Free picks) take the top two rows in turn,
        // so the faces alone are never a match. A benched hero has no piece.
        static void StartHeroPieces(Game g)
        {
            g.hpc = new int[g.gems.Length]; for (int j = 0; j < g.hpc.Length; j++) g.hpc[j] = -1;
            g.hpq = new List<int>(); g.hpFires = new int[5]; g.hpStepMade = -1; var seen = new int[5];
            foreach (var h in g.team) { if (h.Bench) continue; int j = seen[h.C]++ % 2 * Gemc + h.Slot; g.hpc[j] = h.Slot; g.gems[j] = h.C; }
        }
        static void Trade<T>(T[] x, int a, int b) { var t = x[a]; x[a] = x[b]; x[b] = t; }
        // Swap places: the heroes traded slots; their pieces stay where they are.
        static void SwapHeroSlots(Game g, int a, int b)
        {
            int To(int s) => s == a ? b : s == b ? a : s;
            for (int j = 0; j < g.hpc.Length; j++) g.hpc[j] = To(g.hpc[j]);
            for (int i = 0; i < g.hpq.Count; i++) g.hpq[i] = To(g.hpq[i]);
            Trade(g.hpFires, a, b);
        }
        // A special is never born on a hero cell: the next cleared cell of the group without one, or -1 (no special).
        static int OffHeroCell(Game g, List<int> cells, bool[] gone) { foreach (int j in cells) if (gone[j] && g.hpc[j] < 0) return j; return -1; }

        // Passive powers that answer a match, once per resolve step.
        static void HeroPassives(Game g, List<Group> groups)
        {
            for (int s = 0; s < g.team.Length; s++)
            {
                int j = PowerCell(g, s, "spring"); if (j < 0) continue;
                bool near = false; foreach (var gr in groups) if (Touches(gr, j)) { near = true; break; }
                if (!near) continue;
                // Not HealAll: with the Revive switch on that would raise fallen heroes.
                double hf = g.con.Contains("halfheal") ? 0.5 : 1;
                foreach (var x in Living(g)) x.Hp = Math.Min(x.Max, x.Hp + x.Max * SpringHeal * hf);
                Ev(g, PowerEvent(g, j, s, "spring"));
            }
        }

        // The hero pieces in this step's cleared cells leave the board and queue to come back; then their on-match powers fire,
        // unless the hero is down. It runs after the step's damage is paid and before the cells empty.
        static void ClearHeroPieces(Game g, bool[] gone, List<(int j, int k, int kind)> born)
        {
            var fire = new List<(int j, int slot, string key)>();
            for (int j = 0; j < gone.Length; j++)
            {
                int s = g.hpc[j]; if (!gone[j] || s < 0) continue;
                g.hpc[j] = -1; g.hpq.Add(s); Ev(g, Hp("clear").Add("j", j).Add("slot", s));
                var p = PiecePowerOf(g.team[s].Name); if (p != null && !p.Passive && g.team[s].Hp > 0) fire.Add((j, s, p.Key));
            }
            foreach (var (j, s, key) in fire)
            {
                if (key == "anvil") { born.Add((j, g.team[s].C, 1)); Ev(g, PowerEvent(g, j, s, key)); }
            }
        }

        // ---- moving ----

        // A hero piece may swap with a neighbour without a match; that costs the move. Refused in a Rush, whose swaps are free.
        static bool HeroStepOk(Game g, int a, int b) => g.hpc != null && !(g.rush > 0) && (g.hpc[a] >= 0 || g.hpc[b] >= 0);
        // Light Feet: Sola's own no-match swap is free once a move, so the move count must not rise for it.
        static bool FreeStep(Game g, int a, int b) => FreeStepReady(g) && (LightFeetAt(g, a) || LightFeetAt(g, b));
        // Raised after the swap: j is where the hero piece now sits: Sola for a free step, else of two the one moved from a to b.
        static void HeroStepEvent(Game g, int a, int b, bool free)
        {
            int j = g.hpc[b] >= 0 && !(free && !LightFeetAt(g, b)) ? b : a;
            if (free) { g.hpStepMade = g.made; g.hpFires[g.hpc[j]]++; }
            Ev(g, Hp("step").Add("j", j).Add("slot", g.hpc[j]).Add("free", free));
        }

        // ---- the boss ----

        // Bark: a hit on the hero over the piece's column is cut. Two Barks in one column do not stack.
        static double Bark(Game g, Hero h, double d, bool mega)
        {
            double take = mega ? BarkMegaTake : BarkTake; if (d <= 0 || take >= 1) return d;
            for (int s = 0; s < g.team.Length; s++)
            {
                int j = PowerCell(g, s, "bark"); if (j < 0 || j % Gemc != h.Slot) continue;
                g.hpFires[s]++; Ev(g, Hp("bark").Add("slot", h.Slot).Add("by", s));
                return d * take;
            }
            return d;
        }

        // ---- at rest ----

        // The board has settled: queued pieces come back in order. A downed hero's piece stays away until the hero stands again.
        static void HeroPiecesAtRest(Game g)
        {
            g.hpRests++; bool wait = false;
            foreach (int s in g.hpq.ToArray()) if (g.team[s].Hp > 0) { if (ComeBack(g, s)) g.hpq.Remove(s); else wait = true; }
            if (wait) g.hpWaits++;
        }
        // Into the top cell of its own column, else the next columns outwards, taking the place of a plain gem. Refused where it
        // would make a match, or leave fewer plays than MinPlays (or than the board had, if that is fewer).
        static bool ComeBack(Game g, int slot)
        {
            int c = g.team[slot].C, keep = CountPlays(g, MinPlays);
            for (int i = 0; i < 2 * Gemc; i++)
            {
                int j = slot + (i % 2 == 1 ? (i + 1) / 2 : -(i / 2));
                if (j < 0 || j >= Gemc || g.hpc[j] >= 0 || g.ice[j] != 0 || g.piece[j] != null || g.sg[j] != 0) continue;
                int old = g.gems[j]; g.gems[j] = c;
                if (FindGroups(g).Count > 0 || CountPlays(g, keep) < keep) { g.gems[j] = old; continue; }
                g.hpc[j] = slot; Ev(g, Hp("back").Add("j", j).Add("slot", slot).Add("old", old));
                return true;
            }
            return false;
        }
    }
}
