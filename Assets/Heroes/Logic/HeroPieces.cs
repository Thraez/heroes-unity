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

        /// <summary>This hero's piece power in this fight: the one picked for it, else the one in the data. Null for none.</summary>
        public static PiecePowerDef PowerOf(Hero h) => h == null ? null : h.Power ?? PiecePowerOf(h.Name);

        /// <summary>Whether this hero's piece power works now: the piece is on the board, its hero stands, and a passive one is
        /// not frozen. An on-match power "works" while it would fire if its piece were cleared.</summary>
        public static bool HeroPieceOn(Game g, int slot) => PowerCell(g, slot, null) >= 0;

        /// <summary>The cells a working passive power marks, for drawing: the four neighbours for Spring, Shade and Hearth, the piece's row and column for Temper, the gem on the
        /// right for Tide Pool, the cells above the piece up to its hero's feet for Bark, the other standing heroes' pieces in
        /// the row for Thread. Empty when the power is off or marks nothing.</summary>
        public static List<int> PieceAuraCells(Game g, int slot)
        {
            var o = new List<int>(); int j = PowerCell(g, slot, null); if (j < 0) return o;
            string key = PowerOf(g.team[slot]).Key;
            if (key == "spring" || key == "shade" || key == "hearth") o = Around(g, j);
            else if (key == "temper") { for (int b = 0; b < g.hpc.Length; b++) if (b != j && InLine(b, j)) o.Add(b); }
            else if (key == "tidepool") { int b = GlowCell(g, slot); if (b >= 0) o.Add(b); }
            else if (key == "bark" || (key == "cover" && !g.team[slot].CoverUsed)) for (int i = j - Gemc; i >= 0; i -= Gemc) o.Add(i);
            else if (key == "thread") for (int b = 0; b < g.hpc.Length; b++) if (b / Gemc == j / Gemc && HeroTouching(g, j, b)) o.Add(b);
            return o;
        }
        // The cells up, down, left and right of j.
        static List<int> Around(Game g, int j)
        {
            var o = new List<int>(4); int r = j / Gemc, c = j % Gemc;
            if (r > 0) o.Add(j - Gemc); if (r < g.GR - 1) o.Add(j + Gemc); if (c > 0) o.Add(j - 1); if (c < Gemc - 1) o.Add(j + 1);
            return o;
        }
        // A power may change this gem's colour: not a hero piece, a special or a gem under a boss piece.
        static bool Paintable(Game g, int j) => g.hpc[j] < 0 && g.sg[j] == 0 && g.piece[j] == null;
        // A match touches a piece when one of its gems is next to it, or is it.
        static bool Touches(Group gr, int j) { foreach (int i in gr.Cells) if (i == j || GemAdj(i, j)) return true; return false; }

        /// <summary>Cells a and b hold the pieces of two standing heroes that are side by side.</summary>
        public static bool HeroTouching(Game g, int a, int b)
        {
            if (a == b || HeroAt(g, a) < 0 || HeroAt(g, b) < 0 || g.team[g.hpc[a]].Hp <= 0 || g.team[g.hpc[b]].Hp <= 0) return false;
            return GemAdj(a, b) || (a / Gemc == b / Gemc && ThreadRow(g, a / Gemc) >= 0);
        }
        // The slot whose Thread works in this row, or -1.
        static int ThreadRow(Game g, int row) { for (int s = 0; s < g.team.Length; s++) { int j = PowerCell(g, s, "thread"); if (j >= 0 && j / Gemc == row) return s; } return -1; }

        /// <summary>Light Feet can be used now: Sola's piece works, its free step is not spent this move, and no Rush runs.</summary>
        public static bool FreeStepReady(Game g)
        {
            if (g.hpc == null || g.rush > 0 || g.hpStepMade == g.turn) return false;
            for (int s = 0; s < g.team.Length; s++) if (PowerCell(g, s, "lightfeet") >= 0) return true;
            return false;
        }
        static bool LightFeetAt(Game g, int j) => g.hpc[j] >= 0 && PowerCell(g, g.hpc[j], "lightfeet") == j;

        static int GlintMark(Game g) => g.stage * 100000 + g.boss.N;   // boss.N counts this boss's attacks

        // The cell slot's piece works from, or -1; with a key, only if it is that power.
        static int PowerCell(Game g, int slot, string key)
        {
            if (g.hpc == null || slot < 0 || g.team[slot].Hp <= 0) return -1;
            var p = PowerOf(g.team[slot]); if (p == null || (key != null && p.Key != key) || (p.Key == "glint" && g.hpGlint == GlintMark(g)) || (p.Key == "anvil" && g.hpAnvil == GlintMark(g)) || (p.Key == "shortfuse" && g.lab.bombonce && g.hpFuse == GlintMark(g))) return -1;
            int j = HeroCell(g, slot); return j >= 0 && !(p.Passive && g.ice[j] != 0) ? j : -1;
        }
        static GameEvent PowerEvent(Game g, int j, int slot, string key) { g.hpFires[slot]++; return Hp("power").Add("j", j).Add("slot", slot).Add("key", key); }

        static GameEvent Hp(string op) => E("hpiece").Add("op", op);
        static int HeroCellsOf(Game g, int c) { int n = 0; if (g.hpc != null) foreach (int s in g.hpc) if (s >= 0 && g.team[s].C == c) n++; return n; }

        // ---- start, places, clearing, coming back ----

        // A piece comes onto the board at the first rest after its hero's first cast (the owner's pick, 15 Dec). With the Lab
        // switch 'hpstart' all come before the first move, the way they come back later (ComeBack). A benched hero has no piece.
        static void StartHeroPieces(Game g)
        {
            g.hpc = new int[g.gems.Length]; for (int j = 0; j < g.hpc.Length; j++) g.hpc[j] = -1;
            g.hpq = new List<int>(); g.hpFires = new int[5]; g.hpStepMade = -1; g.hpMove = -1; g.hpTopMove = -1; g.hpGlint = -1; g.hpAnvil = -1; g.hpFuse = -1; g.hpPaid = new bool[5]; g.hpIn = new int[5]; g.hpDive = new int[5]; g.hpDiveMove = -1; g.hpLow = new bool[5]; g.hpLowMove = new[] { -1, -1, -1, -1, -1 };
            foreach (var h in g.team) if (!h.Bench) g.hpq.Add(h.Slot);
        }
        // Lab 'hpstart', once the board is dealt. The events are dropped: the view draws the first board as it is.
        static void PutHeroPieces(Game g)
        {
            int n = g.ev.Count; foreach (int s in g.hpq.ToArray()) if (ComeBack(g, s)) g.hpq.Remove(s);
            g.ev.RemoveRange(n, g.ev.Count - n);
        }
        /// <summary>This hero has not cast yet, so its piece has not come onto the board. Always false with Hero pieces off,
        /// or with the Lab switch 'hpstart'.</summary>
        public static bool HeroPieceHeld(Game g, int slot) => g.hpc != null && !g.lab.hpstart && slot >= 0 && g.team[slot].Fires == 0;
        // Lab 'hpcharge': this hero's bar fills from matches through its own piece and not from plain gems of its colour.
        // Not while the piece is still held back, or a hero with no piece could never cast and never get one.
        static bool PieceChargeOnly(Game g, Hero x) => g.hpc != null && g.lab.hpcharge && !HeroPieceHeld(g, x.Slot);
        static void Trade<T>(T[] x, int a, int b) { var t = x[a]; x[a] = x[b]; x[b] = t; }
        // Swap places: the heroes traded slots; their pieces stay where they are.
        static void SwapHeroSlots(Game g, int a, int b)
        {
            int To(int s) => s == a ? b : s == b ? a : s;
            int Bit(int m) => m & ~(1 << a | 1 << b) | (m >> a & 1) << b | (m >> b & 1) << a;
            for (int j = 0; j < g.hpc.Length; j++) g.hpc[j] = To(g.hpc[j]);
            for (int i = 0; i < g.hpq.Count; i++) g.hpq[i] = To(g.hpq[i]);
            if (g.boss != null && g.boss.PageOf != null) for (int i = 0; i < g.boss.PageOf.Count; i++) g.boss.PageOf[i] = To(g.boss.PageOf[i]);   // Lab 'names': whose name it is
            if (g.boss != null) { g.boss.Behind = Bit(g.boss.Behind); g.boss.Freed = Bit(g.boss.Freed); }   // Lab 'curtain': who is in the dark, and who was paid for coming out
            Trade(g.hpFires, a, b); Trade(g.hpPaid, a, b); Trade(g.hpIn, a, b); Trade(g.hpLow, a, b); Trade(g.hpLowMove, a, b);
            g.hpAmbush = Bit(g.hpAmbush);
        }
        // A special is never born on a hero cell: the next cleared cell of the group without one, or -1 (no special).
        static int OffHeroCell(Game g, List<int> cells, bool[] gone) { foreach (int j in cells) if (gone[j] && g.hpc[j] < 0) return j; return -1; }

        // ---- side by side ----

        /// <summary>Hero pieces that go off together: at least one of them is cleared, the rest touch a cleared one.</summary>
        public sealed class HeroTeam { public List<int> Cells = new List<int>(), Slots = new List<int>(); public int First = -1, Thread = -1, ThreadCell = -1; public bool Credit; }

        static bool OnMatch(Game g, int slot) { var p = PowerOf(g.team[slot]); return p != null && !p.Passive; }

        /// <summary>From the cleared cells (gone): every on-match piece touching a cleared hero piece is cleared with it, and so on;
        /// its cell is added to gone and to extra. Returns the groups of two or more. Passive pieces, and pieces without a
        /// power, stay on the board and count. A piece under a special waiting to go off counts but is not cleared.
        /// Scythe: the plain gems on the two diagonals through a cleared piece with that power are cleared too (cut), hero pieces
        /// among them; specials on them are set off (lit) and shells stay, as with a blast.</summary>
        public static List<HeroTeam> HeroTeams(Game g, bool[] gone, List<int> extra, List<int> cut = null, List<int> lit = null)
        {
            int n = gone.Length; var open = new List<int>();
            for (int j = 0; j < n; j++) if (gone[j] && g.hpc[j] >= 0 && g.team[g.hpc[j]].Hp > 0) open.Add(j);
            var starts = new List<int>(open);
            for (int i = 0; i < open.Count; i++)
            {
                if (PowerCell(g, g.hpc[open[i]], "scythe") == open[i])
                    for (int b = 0; b < n; b++)
                    {
                        if (gone[b] || g.prime[b] || Shelled(g, b) || Math.Abs(b / Gemc - open[i] / Gemc) != Math.Abs(b % Gemc - open[i] % Gemc)) continue;
                        if (g.sg[b] != 0) { if (lit != null && !lit.Contains(b)) lit.Add(b); continue; }
                        gone[b] = true; extra.Add(b); cut?.Add(b); if (g.hpc[b] >= 0 && g.team[g.hpc[b]].Hp > 0) { open.Add(b); starts.Add(b); }
                    }
                for (int b = 0; b < n; b++)
                    if (!gone[b] && g.sg[b] == 0 && HeroTouching(g, open[i], b) && OnMatch(g, g.hpc[b])) { gone[b] = true; extra.Add(b); open.Add(b); }
            }
            var o = new List<HeroTeam>(); var seen = new bool[n];
            foreach (int s in starts)
            {
                if (seen[s]) continue; seen[s] = true;
                var t = new HeroTeam { First = g.hpc[s] }; t.Cells.Add(s);
                for (int i = 0; i < t.Cells.Count; i++)
                    for (int b = 0; b < n; b++)
                    {
                        int a = t.Cells[i]; if (seen[b] || !(gone[a] || gone[b]) || !HeroTouching(g, a, b)) continue;
                        seen[b] = true; t.Cells.Add(b);
                        if (t.Thread < 0 && !GemAdj(a, b)) { t.Thread = ThreadRow(g, a / Gemc); t.ThreadCell = HeroCell(g, t.Thread); }   // only the thread joins them
                    }
                if (t.Cells.Count < 2) continue;
                foreach (int j in t.Cells) t.Slots.Add(g.hpc[j]);
                o.Add(t);
            }
            return o;
        }
        static List<HeroTeam> ChainHeroPieces(Game g, List<Group> groups, bool[] gone, List<int> extra)
        {
            var cut = new List<int>(); var lit = new List<int>(); var teams = HeroTeams(g, gone, extra, cut, lit); g.res.Cut = cut;
            foreach (int b in lit) { g.prime[b] = true; extra.Add(b); }   // paid now, like one a blast catches; it goes off on a later step
            if (lit.Count > 0) Ev(g, E("primed").Add("cells", lit).Add("ks", lit.ConvertAll(b => g.sg[b])));
            // With Swap credit the charge counts only when the swapped gem's match started the group.
            foreach (var t in teams)
                t.Credit = !g.lab.swapcredit || (g.res.Chain == 1 && groups.Exists(x => (x.Cells.Contains(g.res.A) || x.Cells.Contains(g.res.B)) && x.Cells.Exists(j => t.Cells.Contains(j))));
            return teams;
        }
        // Each hero in a group gains charge, once per hero per move; the first group of three or more in a move also lands one
        // joint hit for the summed attack. A move lasts until the next swap that starts a turn (g.turn).
        static void PayHeroTeams(Game g, List<HeroTeam> teams)
        {
            if (g.hpMove != g.turn) { g.hpMove = g.turn; g.hpJoint = false; Array.Clear(g.hpPaid, 0, g.hpPaid.Length); }
            foreach (var t in teams)
            {
                if (t.Thread >= 0) Ev(g, PowerEvent(g, t.ThreadCell, t.Thread, "thread"));
                bool paid = false, joint = t.Slots.Count >= 3 && !g.hpJoint;
                if (t.Credit) foreach (int s in t.Slots) if (!g.hpPaid[s]) { g.hpPaid[s] = paid = true; AddCharge(g, g.team[s], PieceTeamCharge); }
                if (!paid && !joint) continue;
                g.hpTeams++; Ev(g, Hp("team").Add("cells", t.Cells).Add("slots", t.Slots).Add("n", t.Slots.Count).Add("joint", joint));
                if (!joint) continue;
                g.hpJoint = true; g.hpJoints++; double sum = 0; foreach (int s in t.Slots) sum += g.team[s].Atk;
                HitBoss(g, sum * g.atkMul, g.team[t.First].C, true, t.First); if (g.over) return;
            }
        }

        static bool InLine(int a, int b) => a / Gemc == b / Gemc || a % Gemc == b % Gemc;
        // Temper: a blast in cell j, about to go off, has the piece in its row or column, so it would catch him, and becomes the three wide one a fusion makes.
        static bool Temper(Game g, int j)
        {
            for (int s = 0; s < g.team.Length; s++)
            {
                int h = PowerCell(g, s, "temper"); if (h < 0 || !InLine(h, j)) continue;
                Ev(g, PowerEvent(g, h, s, "temper").Add("at", j)); return true;
            }
            return false;
        }

        // Shade: what a match's damage is multiplied by. Two Shades on one match do not stack.
        static double Shade(Game g, Group gr)
        {
            for (int s = 0; s < g.team.Length; s++)
            {
                int j = PowerCell(g, s, "shade"); if (j < 0 || !Touches(gr, j)) continue;
                Ev(g, PowerEvent(g, j, s, "shade")); return ShadeMul;
            }
            return 1;
        }
        // Passive powers that answer a match, once per resolve step.
        static void HeroPassives(Game g, List<Group> groups)
        {
            for (int s = 0; s < g.team.Length; s++)
            {
                int j = PowerCell(g, s, "spring"); if (j < 0) continue;
                bool near = false; foreach (var gr in groups) if (Touches(gr, j)) { near = true; break; }
                if (!near) continue;
                HealLiving(g, SpringHeal); Ev(g, PowerEvent(g, j, s, "spring"));
            }
        }
        // Buoy (Mirel): looked at whenever gems have moved (a swap, a fall, Cast Net, High Tide). Coming to the bottom row from
        // above, or falling in there as a new gem, heals the standing once a move. A piece that comes back at rest on a gem
        // that already lies there has not reached it (ComeBack). Frozen or with her down it moves without healing.
        static void Buoys(Game g)
        {
            for (int s = 0; s < g.team.Length; s++)
            {
                int j = HeroCell(g, s); bool low = j >= 0 && j / Gemc == g.GR - 1, came = low && !g.hpLow[s]; g.hpLow[s] = low;
                if (!came || PowerCell(g, s, "buoy") < 0 || g.hpLowMove[s] == g.turn) continue;
                g.hpLowMove[s] = g.turn; HealLiving(g, KitTrials.Buoy(g.lab)); Ev(g, PowerEvent(g, j, s, "buoy"));
            }
        }

        // The hero pieces in this step's cleared cells leave the board and queue to come back; then their on-match powers fire,
        // unless the hero is down, and the groups are paid. It runs after the step's damage is paid and before the cells empty.
        static void ClearHeroPieces(Game g, bool[] gone, List<(int j, int k, int kind)> born, List<HeroTeam> teams, List<Group> groups, List<int> hit)
        {
            var caught = new List<(int j, int slot)>(); if (hit != null) foreach (int j in hit) if (gone[j] && g.hpc[j] >= 0 && g.team[g.hpc[j]].Hp > 0) caught.Add((j, g.hpc[j]));
            var fire = new List<(int j, int slot, string key)>();
            for (int j = 0; j < gone.Length; j++)
            {
                int s = g.hpc[j]; if (!gone[j] || s < 0) continue;
                g.hpc[j] = -1; g.hpq.Add(s); g.hpLow[s] = false; Ev(g, Hp("clear").Add("j", j).Add("slot", s));
                var p = PowerOf(g.team[s]); if (p != null && !p.Passive && g.team[s].Hp > 0) fire.Add((j, s, p.Key));
            }
            foreach (var (j, s, key) in fire)
            {
                if (key == "anvil") { if (g.hpAnvil == GlintMark(g)) continue; g.hpAnvil = GlintMark(g); born.Add((j, g.team[s].C, 1)); Ev(g, PowerEvent(g, j, s, key)); }
                else if (key == "seedpod") { if (!g.newSeeds.Contains(j) && !g.seeds.Contains(j)) g.newSeeds.Add(j); Ev(g, PowerEvent(g, j, s, key)); }
                else if (key == "fang") (g.res.Fangs ??= new List<(int, int)>()).Add((j, s));   // she bites after the fall
                else if (key == "shortfuse") { if (g.lab.bombonce) { if (g.hpFuse == GlintMark(g)) continue; g.hpFuse = GlintMark(g); } if (!g.fuses.Contains(j)) g.fuses.Add(j); Ev(g, PowerEvent(g, j, s, key)); }
                else if (key == "glint") { if (g.hpGlint == GlintMark(g)) continue; g.hpGlint = GlintMark(g); g.boss.Timer += GlintWait; Ev(g, PowerEvent(g, j, s, key)); }
                else if (key == "watering") { var h = g.team[j % Gemc]; if (h.Hp <= 0) continue; Ev(g, PowerEvent(g, j, s, key).Add("to", h.Slot)); AddCharge(g, h, WaterCharge); }
                else if (key == "scythe") { var cut = g.res.Cut ?? new List<int>(); Ev(g, PowerEvent(g, j, s, key).Add("cells", cut).Add("ks", cut.ConvertAll(b => g.gems[b]))); }
                else if (key == "ditto") { Ditto(g, j, s); if (g.over) return; }
                else if (key == "hook") Hook(g, gone, j, s);
                else if (key == "ambush") { AmbushLay(g, j, s); if (g.over) return; }
                else if (key == "moth") (g.res.Moths ??= new List<(int, int)>()).Add((j, s));   // it flies after the fall
                else if (key == "afterimage")
                {
                    // the spaces of her match, or only her own when no match took her; the gems there break after the fall
                    var mine = new List<int>(); foreach (var x in groups) if (x.Cells.Contains(j)) foreach (int b in x.Cells) if (!mine.Contains(b)) mine.Add(b);   // two matches only with Lab 'twocolour'
                    if (mine.Count == 0) mine.Add(j); (g.res.Afters ??= new List<(int, int, List<int>)>()).Add((j, s, mine));
                }
                else if (key == "graft")
                {
                    // the hero standing over his column picks the colour; with nobody standing there nothing grows
                    var h = g.team[j % Gemc]; if (h.Hp <= 0) continue;
                    var cells = new List<int>(); foreach (int b in Around(g, j)) if (!gone[b] && Paintable(g, b) && g.gems[b] != h.C) { g.gems[b] = h.C; cells.Add(b); }
                    if (cells.Count > 0) Ev(g, PowerEvent(g, j, s, key).Add("cells", cells).Add("to", h.Slot));
                }
                else if (key == "flare")
                {
                    var cells = new List<int>(); foreach (int b in Around(g, j)) if (!gone[b] && Paintable(g, b) && g.gems[b] != g.team[s].C) { g.gems[b] = g.team[s].C; cells.Add(b); }
                    Ev(g, PowerEvent(g, j, s, key).Add("cells", cells));
                }
            }
            foreach (var (j, s) in caught) { PieceCombo(g, gone, hit, j, s); if (g.over) return; }
            PayHeroTeams(g, teams);
        }
        /// <summary>Lab 'specialcombo', in a few words: what a piece with this power adds when a blast or a prism catches it.</summary>
        public static string ComboText(PiecePowerDef power)
        {
            switch (ComboOf(power))
            {
                case "burst": return "also breaks the plain gems around it after the gems land";
                case "heal": return "also heals standing heroes " + Pc(ComboHeal) + " for each gem it clears";
                case "shield": return "also gives the hero above each cleared gem " + Pc(ComboShield, false) + " shield";
                case "charge": return "also fills " + Pc(ComboCharge) + " of every standing hero's bar";
                case "moth": return "also sets off one more nearby blast";
                case "": return "";   // Temper: it already widens the blast that catches it
                default: return "also hits the boss for " + Pc(ComboHit, false) + "x attack";
            }
        }
        static string Pc(double v, bool share = true) => share ? (v * 100).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "%" : v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        // Which combo a piece has, by the power it has this fight (PowerOf), so a picked power brings its own combo. Powers with
        // none of their own (a picked Afterimage, Thread or Dive, and most defaults) hit the boss once. Temper has none:
        // it already changes the blast that catches it.
        static string ComboOf(PiecePowerDef power)
        {
            switch (power?.Key)
            {
                case "anvil": case "shortfuse": return "burst"; case "spring": case "buoy": return "heal"; case "bark": case "cover": return "shield"; case "lightfeet": return "charge";
                case "moth": return "moth"; case "temper": return ""; default: return "hit";
            }
        }
        // Lab 'specialcombo': a piece a blast or a prism caught, on top of what clearing it does. hit is what that blast broke.
        static void PieceCombo(Game g, bool[] gone, List<int> hit, int j, int s)
        {
            var h = g.team[s]; string key = ComboOf(PowerOf(h)); if (key == "") return;
            var broke = hit.FindAll(b => gone[b]); var e = Hp("combo").Add("j", j).Add("slot", s).Add("key", key).Add("n", broke.Count);
            switch (key)
            {
                case "burst": (g.res.Bursts ??= new List<(int, int)>()).Add((j, s)); break;   // after the fall, like an Afterimage
                case "heal": { double hf = g.con.Contains("halfheal") ? 0.5 : 1; foreach (var x in Living(g)) x.Hp = Math.Min(x.Max, x.Hp + x.Max * ComboHeal * broke.Count * hf); break; }   // not HealAll: that raises the fallen
                case "shield": { var per = new int[Gemc]; foreach (int b in broke) per[b % Gemc]++; foreach (var x in Living(g)) if (per[x.Slot] > 0) AddShield(x, "combo" + s, ComboShield * per[x.Slot]); break; }
                case "charge": foreach (var x in Living(g)) AddCharge(g, x, x.Need * ComboCharge); break;
                case "moth": (g.res.Moths ??= new List<(int, int)>()).Add((j, s)); break;
            }
            Ev(g, e); if (key == "hit") HitBoss(g, h.Atk * g.atkMul * ComboHit, h.C, true, s);
        }
        // Vessa's combo: once the gems have landed, the plain ones in the eight squares around where she was break, like an Afterimage.
        static void ComboBursts(Game g)
        {
            var l = g.res.Bursts; if (l == null) return; g.res.Bursts = null;
            foreach (var (j, s) in l)
            {
                var cells = new List<int>(); for (int b = 0; b < g.gems.Length; b++) if (Math.Abs(b / Gemc - j / Gemc) <= 1 && Math.Abs(b % Gemc - j % Gemc) <= 1 && Breakable(g, b)) cells.Add(b);
                if (cells.Count > 0) AddPop(g, new Pop { At = j, Kind = 7, K = g.team[s].C, Cells = cells, Plain = true });
            }
        }

        // Hook: the nearest plain gems of her colour (ties: the lower cell) change places with the plain gems beside the empty
        // cell. Gems already beside it stay, and every gem taken is on the board still, so nothing is made or lost.
        static void Hook(Game g, bool[] gone, int j, int s)
        {
            int c = g.team[s].C; var to = new List<int>(); var from = new List<int>(); var free = new List<int>();
            foreach (int b in Around(g, j)) if (!gone[b] && Paintable(g, b) && g.gems[b] != c) free.Add(b);
            int Far(int b) => Math.Abs(b / Gemc - j / Gemc) + Math.Abs(b % Gemc - j % Gemc);
            foreach (int t in free)
            {
                if (from.Count >= HookPull) break;
                int best = -1; for (int b = 0; b < gone.Length; b++) if (!gone[b] && b != j && !GemAdj(b, j) && g.gems[b] == c && Paintable(g, b) && (best < 0 || Far(b) < Far(best))) best = b;
                if (best < 0) break;
                g.gems[best] = g.gems[t]; g.gems[t] = c; from.Add(best); to.Add(t);
            }
            if (to.Count > 0) Ev(g, PowerEvent(g, j, s, "hook").Add("cells", to).Add("from", from));
        }

        // Moth: once the gems have landed, the blast gem nearest to where the piece was is set off and fires on the next step.
        // Blasts already waiting to go off are skipped, and so are shelled ones; prisms do not count. Equal distances go to the
        // first cell, top left first. With no blast left the moth misses: the event has no "to".
        static void FlyMoths(Game g)
        {
            var moths = g.res.Moths; if (moths == null) return; g.res.Moths = null;
            foreach (var (j, s) in moths)
            {
                int Far(int b) => Math.Abs(b / Gemc - j / Gemc) + Math.Abs(b % Gemc - j % Gemc);
                int best = -1; for (int b = 0; b < g.gems.Length; b++) if (g.sg[b] == 1 && !g.prime[b] && !Shelled(g, b) && (best < 0 || Far(b) < Far(best))) best = b;
                var e = PowerEvent(g, j, s, "moth"); if (best >= 0) { g.prime[best] = true; e.Add("to", best); }
                Ev(g, e);
            }
        }

        // Fang (Halda): once the gems have landed, the eel bites the boss and breaks the lowest Tide gem, the first from the left in
        // its row, like a blast would: a special there goes off. A gem in a shell, a waiting special and a hero piece are passed over.
        static void BiteFangs(Game g)
        {
            var l = g.res.Fangs; if (l == null) return; g.res.Fangs = null;
            foreach (var (j, s) in l)
            {
                var h = g.team[s]; int at = -1;
                for (int r = g.GR - 1; r >= 0 && at < 0; r--) for (int c = 0; c < Gemc && at < 0; c++) { int b = r * Gemc + c; if (g.gems[b] == h.C && !g.prime[b] && !Shelled(g, b) && HeroAt(g, b) < 0) at = b; }
                var e = PowerEvent(g, j, s, "fang"); if (at >= 0) { e.Add("to", at); AddPop(g, new Pop { At = at, Kind = 7, K = h.C, Cells = new List<int> { at }, Fang = true }); }
                Ev(g, e); HitBoss(g, h.Atk * g.atkMul * FangBite, h.C, false, s); if (g.over) return;
            }
        }
        // Seedpod (Linnea): a match through a ready seed opens it and shields the standing heroes of the match's colour. With nobody
        // of that colour standing the seed stays.
        static void SeedMatch(Game g, List<int> cells, int c, List<Hero> who, bool alive)
        {
            if (!alive || g.seeds.Count == 0) return;
            foreach (int j in g.seeds.ToArray())
            {
                if (!cells.Contains(j)) continue; g.seeds.Remove(j);
                foreach (var x in who) { AddShield(x, "seed", (x.ShSrc.Find(e => e.Key == "seed")?.Val ?? 0) + SeedShield); Ev(g, Hp("seed").Add("j", j).Add("slot", x.Slot).Add("c", c)); }
            }
        }

        // Afterimage: once the gems have landed, the plain ones in her spaces break in the next resolve step, paid like gems a
        // blast takes. Blasts, prisms, hero pieces and boss pieces stay. Her own piece is off the board by then, and the break
        // is not a match, so it cannot set itself off again.
        static void Afterimages(Game g)
        {
            var l = g.res.Afters; if (l == null) return; g.res.Afters = null;
            foreach (var (j, s, at) in l)
            {
                var cells = at.FindAll(b => Breakable(g, b)); if (cells.Count == 0) continue;
                Ev(g, PowerEvent(g, j, s, "afterimage").Add("cells", cells));
                AddPop(g, new Pop { At = j, Kind = 7, K = g.team[s].C, Cells = cells, Plain = true });
            }
        }
        static bool Breakable(Game g, int b) => Paintable(g, b) && !g.prime[b] && g.ice[b] == 0;

        // Ditto: the biggest match of this move so far, by the damage it did; a move lasts until the next counted swap.
        static void KeepTop(Game g, List<Hero> who, double mul, double did)
        {
            if (g.hpTopMove != g.turn) { g.hpTopMove = g.turn; g.hpTop = g.hpTopSeen = 0; }
            if (did <= g.hpTopSeen) return;
            double atk = 0; foreach (var x in who) atk += x.Atk;
            g.hpTopSeen = did; g.hpTop = atk / who.Count * g.atkMul * mul; g.hpTopC = who[0].C; g.hpTopSlot = who[0].Slot;
        }
        static void Ditto(Game g, int j, int s)
        {
            if (g.hpTopMove != g.turn || g.hpTop <= 0) return;
            Ev(g, PowerEvent(g, j, s, "ditto").Add("c", g.hpTopC).Add("by", g.hpTopSlot)); HitBoss(g, g.hpTop * DittoMul, g.hpTopC, true, g.hpTopSlot);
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
            if (free) { g.hpStepMade = g.turn; g.hpFires[g.hpc[j]]++; }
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

        // ---- falling ----

        // Stonefall: where each working piece with the power stands before the gems fall (-1: no such piece).
        static int[] Stones(Game g, string key) { var o = new int[g.team.Length]; for (int s = 0; s < o.Length; s++) o[s] = PowerCell(g, s, key); return o; }
        // Dive: the rows his piece has fallen this move add up over the chain. From DiveRows on it breaks DiveGems gems, once a
        // move: the ones straight under it, and beside it when there are too few. They break as a blast would break them, so a
        // blast under him goes off. With nothing he can break he has not dived yet and may still do it later in the move.
        static void Dive(Game g, int[] was)
        {
            if (g.hpDiveMove != g.turn) { g.hpDiveMove = g.turn; Array.Clear(g.hpDive, 0, g.hpDive.Length); }
            for (int s = 0; s < was.Length; s++)
            {
                int j = was[s] >= 0 ? HeroCell(g, s) : -1; if (j < 0 || g.hpDive[s] < 0) continue;
                int rows = j / Gemc - was[s] / Gemc; if (rows <= 0 || (g.hpDive[s] += rows) < DiveRows) continue;
                var cells = new List<int>(); void Try(int b) { if (cells.Count < DiveGems && !Shelled(g, b) && !g.prime[b]) cells.Add(b); }
                for (int b = j + Gemc; b < g.gems.Length; b += Gemc) Try(b);
                if (j % Gemc > 0) Try(j - 1); if (j % Gemc < Gemc - 1) Try(j + 1);
                if (cells.Count == 0) continue;
                int fell = g.hpDive[s]; g.hpDive[s] = -1;
                Ev(g, PowerEvent(g, j, s, "dive").Add("cells", cells).Add("rows", fell));
                AddPop(g, new Pop { At = j, Kind = 7, K = g.team[s].C, Cells = cells });
            }
        }
        // After the fall: one hit for every row the piece dropped. A piece drops at most four rows before it has to be cleared
        // and come back, or be swapped up again, so one stay on the board pays a limited sum.
        static void Stonefall(Game g, int[] was)
        {
            for (int s = 0; s < was.Length && !g.over; s++)
            {
                int j = was[s] >= 0 ? HeroCell(g, s) : -1, rows = j >= 0 ? j / Gemc - was[s] / Gemc : 0; if (rows <= 0) continue;
                Ev(g, PowerEvent(g, j, s, "stonefall").Add("rows", rows)); HitBoss(g, g.team[s].Atk * g.atkMul * StoneHit * rows, g.team[s].C, false, s);
            }
        }

        // ---- the end of a move ----

        // Hearth: no ice lands beside the piece.
        static bool Warm(Game g, int j)
        {
            if (g.hpc != null) for (int s = 0; s < g.team.Length; s++) { int h = PowerCell(g, s, "hearth"); if (h >= 0 && GemAdj(h, j)) return true; }
            return false;
        }
        // The board has settled after a counted move, pieces are back and ramps have counted it: the passive powers that work
        // once a move. Not in a Rush, whose swaps are free.
        static void HeroMoveEnd(Game g)
        {
            if (g.rush > 0) return;
            for (int s = 0; s < g.team.Length && !g.over; s++) Hearth(g, s);
        }
        static void Hearth(Game g, int s)
        {
            int j = PowerCell(g, s, "hearth"); if (j < 0) return;
            var hot = new List<int>(); var melt = new List<int>(); var h = g.team[s];
            foreach (int b in Around(g, j)) { if (g.gems[b] == h.C) hot.Add(b); if (g.ice[b] != 0) { g.ice[b] = 0; melt.Add(b); } }
            if (hot.Count + melt.Count == 0) return;
            Ev(g, PowerEvent(g, j, s, "hearth").Add("cells", hot).Add("melt", melt));
            if (hot.Count > 0) HitBoss(g, h.Atk * g.atkMul * HearthBurn * hot.Count, h.C, false, s);
        }

        // ---- at rest ----

        // The board has settled: queued pieces come back in order. A downed hero's piece stays away until the hero stands again.
        static void HeroPiecesAtRest(Game g)
        {
            g.hpRests++; bool wait = false;
            foreach (int s in g.hpq.ToArray()) if (g.team[s].Hp > 0 && !HeroPieceHeld(g, s)) { if (ComeBack(g, s)) g.hpq.Remove(s); else wait = true; }
            if (wait) g.hpWaits++; LookBehind(g);
        }
        // Tide Pool (rebuilt 18 Dec, the owner: "some kind of painted hover next to pell so it works, and so it is recognized for
        // matches as well"): the cell on the right of a working Pell piece is covered by a Tide glow. That cell counts as Tide and
        // only Tide in every match check (FindGroups), whatever gem lies under it, and it never refuses anything: a Tide link
        // the glow makes clears like any cascade link. It follows the piece, and is gone with the piece or the power. In the
        // right-hand column there is no cell to the right, so it does nothing. Lab 'twocolour' (28 Dec) lets it keep its own colour
        // beside Tide: see BothColours in KitTrials.cs.
        /// <summary>The cell Pell's glow covers (slot's Tide Pool works), or -1: no piece, power off, or the piece is in the last column.</summary>
        public static int GlowCell(Game g, int slot) { int j = PowerCell(g, slot, "tidepool"); return j >= 0 && (j + 1) % Gemc != 0 && j + 1 < g.gems.Length ? j + 1 : -1; }
        // The board as the match check sees it: the glow cells read as their hero's colour. Returns G itself when there is none.
        // hpc is where the hero pieces stand (a hypothetical swap passes its own); gems is the caller's array, never written to.
        static int[] TideGlow(Game g, int[] G, int[] gems, Piece[] piece, int[] hpc)
        {
            int[] o = G;
            for (int j = 0; j < hpc.Length && j < G.Length; j++)
            {
                int s = hpc[j]; if (s < 0 || s >= g.team.Length || g.team[s].Hp <= 0 || g.ice[j] != 0 || (j + 1) % Gemc == 0 || j + 1 >= G.Length) continue;
                var p = PowerOf(g.team[s]); if (p == null || p.Key != "tidepool" || G[j + 1] < 0) continue;   // shells and unknown gems keep their own
                if (o == gems) o = (int[])G.Clone(); o[j + 1] = g.team[s].C;
            }
            return o;
        }
        /// <summary>Where the hero pieces stand after gems a and b trade places, for FindGroups on a swap that is only tried.</summary>
        public static int[] SwappedHpc(int[] hpc, int a, int b) { var o = (int[])hpc.Clone(); o[a] = hpc[b]; o[b] = hpc[a]; return o; }
        // A piece comes back as one of the gems of its colour that already lie on the board, picked at random: the gem turns into
        // the piece where it is. No colour changes, so no match can start and no play is lost. With no such gem the piece falls
        // in as one of the next PieceWithin new gems (PieceDue), so nobody can plan on its place (the owner, 16 Dec: a piece that
        // always came back on top of its own column was too strong).
        static bool ComeBack(Game g, int slot)
        {
            if (g.hpIn[slot] > 0) return false;   // it is on its way down
            int c = g.team[slot].C; var cand = new List<int>(); bool kept = CurtainsUp(g) && (g.boss.Behind >> slot & 1) != 0;   // Lab 'curtain': on the side of the curtain where the hero was
            for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == c && g.sg[j] == 0 && !g.prime[j] && g.hpc[j] < 0 && g.ice[j] == 0 && g.piece[j] == null && BehindCurtain(g, j) == kept) cand.Add(j);
            // Pell's glow comes with her piece: she does not come back where her glow would line up Tide at rest (the board stays still; she waits for the next rest)
            if (cand.Count > 0 && PowerOf(g.team[slot])?.Key == "tidepool") { int all = cand.Count; cand.RemoveAll(j => { g.hpc[j] = slot; bool hit = FindGroups(g).Count > 0; g.hpc[j] = -1; return hit; }); if (cand.Count == 0 && all > 0) return false; }
            // nothing of its colour behind the curtain: a plain gem there takes it, so the hero can still be brought out
            for (int j = 0; kept && cand.Count == 0 && j < g.gems.Length; j++) if (BehindCurtain(g, j) && Paintable(g, j) && g.hpc[j] < 0 && !g.prime[j] && g.ice[j] == 0) { int was = g.gems[j]; g.gems[j] = c; if (FindGroups(g).Count == 0) cand.Add(j); else g.gems[j] = was; }
            if (cand.Count == 0) { g.hpIn[slot] = 1 + Pick(g, Math.Max(1, PieceWithin)); return false; }
            int at = cand[Pick(g, cand.Count)]; g.hpc[at] = slot; g.hpLow[slot] = at / Gemc == g.GR - 1; Ev(g, Hp("back").Add("j", at).Add("slot", slot).Add("fall", false));
            return true;
        }
        // Gravity asks this for every new gem: the slot of the hero whose piece this gem is, or -1. Two pieces due at once come
        // one after the other; a downed hero's piece waits where its count stands, and so does the piece of a banned colour
        // (the owner, 18 Dec: a ban stops that colour falling, hero pieces too).
        static int PieceDue(Game g)
        {
            int due = -1;
            foreach (int s in g.hpq)
            {
                if (g.hpIn[s] <= 0 || g.team[s].Hp <= 0 || (g.ban != null && g.team[s].C == g.ban.C)) continue;
                if (g.hpIn[s] > 1) g.hpIn[s]--; else if (due < 0) due = s;
            }
            if (due >= 0) { g.hpIn[due] = 0; g.hpq.Remove(due); }
            return due;
        }
        // Lab 'curtain': a hero matched behind a curtain falls straight back in behind it, unless
        // that colour is banned from falling (the hero stays queued, and still counts as hidden); every other piece waits for an open column.
        static int PieceDueIn(Game g, int col)
        {
            if (!BehindCurtain(g, col)) return PieceDue(g);
            foreach (int s in g.hpq) if ((g.boss.Behind >> s & 1) != 0 && g.team[s].Hp > 0 && !(g.ban != null && g.team[s].C == g.ban.C)) { g.hpIn[s] = 0; g.hpq.Remove(s); return s; }
            return -1;
        }
    }
}
