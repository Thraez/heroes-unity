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
        public static double TideHeal = 0.1;
        const string NetText = "Hits for #hitx, heals the team #pow% and sinks the Tide gems that can move to the bottom of their columns.";
        const string TideText = "Hits for #hitx, heals standing heroes #pow% and moves the bottom row to the top. Each match that makes right away heals #rest% more. A column with a frozen gem, a shell or a lock stays still.";

        /// <summary>Ambush: Oska's two bites, in attacks.</summary>
        public static double AmbushBite = 1, AmbushBig = 3;
        /// <summary>Lab 'oskabite': the two bites and his health (docs/hero-roster.md, "The ladder by bots"). One to three stays, so the
        /// second bite is still the point.</summary>
        public static double AmbushBiteMore = 3, AmbushBigMore = 9, OskaHp = 150;
        const string Oska = "Oska Deepfang";
        public static double Bite(Lab lab) => lab != null && lab.oskabite ? AmbushBiteMore : AmbushBite;
        public static double BigBite(Lab lab) => lab != null && lab.oskabite ? AmbushBigMore : AmbushBig;
        /// <summary>The match size on the player's next swap that brings the second bite.</summary>
        public static int AmbushMatch = 4;
        const string Pell = "Pell Shoreling";
        /// <summary>Pell's Tide Pool under Lab 'twocolour': the same power, by its new words.</summary>
        public static readonly PiecePowerDef TwoColour = new PiecePowerDef("tidepool", "Tide Pool", true, "The gem on my right (there is none in the right-hand column) wears a ring of water. It counts as Tide and as its own colour, and can finish a match of each at once.");

        /// <summary>Lab 'countswap': the share of the best whole swap Countdown repeats, and the least and the most it lands, both in
        /// Tamsin's own attacks. The texts say "a third".</summary>
        public static double CountShare = 1 / 3.0, CountLeast = 9, CountMost = 20;
        const string CountText = "Marks the boss for #moves{ move| moves}. Then a third of your best swap in that time lands again, with its whole chain and combo bonus: at least #hitx and at most #capx. Ability hits don't count. Goes off early if that would finish the boss.";
        const string BloomText = "Hits for #hitx. The next #pow{ match| matches} of three your own swaps make each leave a blast. Falling gems and abilities don't use them up.";
        const string Tamsin = "Tamsin Slowfuse";
        /// <summary>Tamsin's Short Fuse under Lab 'bombonce': the same power, by its new words.</summary>
        public static readonly PiecePowerDef BombOnce = new PiecePowerDef("shortfuse", "Short Fuse", false, "When I am cleared, I leave a fuse on my space that goes off as a blast with your next swap, once per boss attack.");

        /// <summary>Lab 'mirelbuoy': what Mirel's Buoy heals, and the hit of High Tide in attacks (docs/hero-roster.md, "The ladder by bots").</summary>
        public static double BuoyMore = 0.2, TideHit = 10;
        const string Mirel = "Mirel Tidecall";
        /// <summary>Mirel's Buoy under Lab 'mirelbuoy': the same power, by its new number.</summary>
        public static readonly PiecePowerDef StrongBuoy = new PiecePowerDef("buoy", "Buoy", true, "Once a move, when I reach the bottom row, I heal standing heroes 20% of their health.");
        public static double Buoy(Lab lab) => lab != null && lab.mirelbuoy ? BuoyMore : BuoyHeal;

        /// <summary>The power a hero's piece has under these switches, given the one picked for the fight (null: none picked, the
        /// default). Null when the default stays.</summary>
        public static PiecePowerDef Piece(string hero, PiecePowerDef pick, Lab lab) =>
            lab != null && lab.twocolour && hero == Pell && (pick == null || pick.Key == TwoColour.Key) ? TwoColour
            : lab != null && lab.bombonce && hero == Tamsin && (pick == null || pick.Key == BombOnce.Key) ? BombOnce
            : lab != null && lab.mirelbuoy && hero == Mirel && (pick == null || pick.Key == StrongBuoy.Key) ? StrongBuoy : pick;

        /// <summary>The ability s as these switches make it, or s itself when none of them touches it.</summary>
        public static SpDef Sp(SpDef s, Lab lab)
        {
            if (s == null || lab == null) return s;
            if (lab.rallyless && s.Kind == "rally") { s = s.Clone(); s.Pow = RallyLess; }
            // the extra healing for each match belongs to Mirel's wave, and Pell keeps his flat heal
            if (lab.tideheal && s.Kind == "castnet") { s = s.Clone(); s.Rest = 0; s.Text = NetText; }
            if (lab.tideheal && s.Kind == "hightide") { s = s.Clone(); s.Rest = TideHeal; s.Text = TideText; }
            if (lab.mirelbuoy && s.Kind == "hightide") { s = s.Clone(); s.Hit = TideHit; }
            // Pow is the share, and tells the menus which of the two rules it is
            if (lab.countswap && s.Kind == "countdown") { s = s.Clone(); s.Pow = CountShare; s.Hit = CountLeast; s.Cap = CountMost; s.Text = CountText; }
            // Rest 1 tells the menus that only own swaps count
            if (lab.bloomown && s.Kind == "blossom") { s = s.Clone(); s.Rest = 1; s.Text = BloomText; }
            return s;
        }
        /// <summary>The hero with its ability under these switches, or h itself when nothing changes.</summary>
        public static HeroDef Of(HeroDef h, Lab lab)
        {
            if (h == null || lab == null) return h;
            var s = Sp(h.Sp, lab); double hp = lab.oskabite && h.Name == Oska ? OskaHp : h.Hp;
            if (ReferenceEquals(s, h.Sp) && hp == h.Hp) return h;
            h = h.Clone(); h.Sp = s; h.Hp = hp; return h;
        }
    }

    public static partial class Rules
    {
        // Lab 'tideheal': the matches High Tide's turn made, given the ones that stood before it. One that stood before and only
        // came down with its columns is not the wave's doing (a cast can land in the middle of a chain). sank: the rows each
        // cell's gem came down, as TurnColumns gives it.
        static List<Group> MadeByTurn(Game g, List<Group> before, int[] sank)
        {
            var o = new List<Group>();
            foreach (var x in FindGroups(g))
            {
                var was = new HashSet<int>(); foreach (int j in x.Cells) was.Add(j - sank[j] * Gemc);
                if (!before.Exists(b => b.K == x.K && was.SetEquals(b.Cells))) o.Add(x);
            }
            return o;
        }

        // ---- Lab 'twocolour' (Pell). own: the board with the gem under her water in its own colour, wet: the same board with it
        // as Tide. The matches are every one of its own colour and every one of Tide, so that gem can be in one of each. In the
        // order the plain check finds them: by first cell, and its own colour before Tide on the same one. ----
        static List<Group> BothColours(Game g, int[] own, int[] wet)
        {
            int tide = -1; for (int j = 0; j < own.Length; j++) if (own[j] != wet[j]) { tide = wet[j]; break; }
            var o = GroupsIn(g, wet); if (tide < 0) return o;   // the gem under her water is Tide itself: nothing is different
            o.RemoveAll(x => x.K != tide); o.InsertRange(0, GroupsIn(g, own).FindAll(x => x.K != tide));
            return o.OrderBy(x => x.Cells[0]).ToList();   // OrderBy keeps the order of equals
        }
        // ---- Lab 'countswap' (Tamsin). One of the player's swaps has come to rest. whole is all its gem damage, falling gems and the
        // combo bonus included, before the boss's own multipliers (weak, hexed, dazed): the same hits the combo meter adds up, so
        // ability hits are not in it. by: the hero who hit last. Every count that ran before the swap keeps a third of it when that
        // is its best yet. The swap she was cast in is not one of them, as its move is not one of her three. ----
        static void CountSwap(Game g, double whole, int by)
        {
            bool kept = false;
            foreach (var r in g.ramps)
            {
                if (r.Kind != "countdown") continue;
                if (r.Late) { r.Late = false; continue; }
                r.Swaps++; double part = whole * r.Per; if (part <= r.Top) continue;
                double was = CountHit(g, r); r.Top = part; double now = CountHit(g, r); if (now <= was) continue;   // under the least, or already at the most
                kept = true; r.Kept = r.Swaps; r.N = (int)JsMath.Round(now / (r.H.Atk * g.atkMul));
                Ev(g, E("ramp").Add("op", "grow").Add("kind", "countdown").Add("c", r.C).Add("slot", r.H.Slot).Add("n", r.N).Add("add", 0).Add("from", by).Add("swap", r.Kept).Add("cap", r.Cap).Add("left", r.Left));
            }
            if (kept) KilnEarly(g);
        }

        // The cells of a match that no earlier match of the step had, for what counts gems and not matches. seen is the caller's.
        static List<int> Fresh(Game g, List<int> cells, HashSet<int> seen) => seen == null ? cells : cells.FindAll(seen.Add);

        // ---- Ambush (Oska). Every clearing of his piece while he stands bites once and leaves one shark waiting; a second
        // clearing bites again and the same shark goes on waiting. The player's next swap decides: a match of four or more in the
        // first step after it brings the big bite, anything else sends the shark away. ----

        /// <summary>Oska's shark waits for the player's next swap (this slot's; with two of him each has his own).</summary>
        public static bool AmbushWaits(Game g, int slot) => g != null && slot >= 0 && (g.hpAmbush & 1 << slot) != 0;

        static void AmbushLay(Game g, int j, int s)
        {
            bool fresh = !AmbushWaits(g, s); g.hpAmbush |= 1 << s;   // laid before the bite, so a bite that beats the boss takes it away again
            Ev(g, PowerEvent(g, j, s, "ambush").Add("laid", fresh)); HitBoss(g, g.team[s].Atk * g.atkMul * KitTrials.Bite(g.lab), g.team[s].C, false, s);
        }
        // The player's swap has made its first matches (groups, after Longshot) or none at all (null).
        static void AmbushSwap(Game g, List<Group> groups)
        {
            if (g.hpAmbush == 0) return;
            Group top = null; if (groups != null) foreach (var x in groups) if (x.Cells.Count >= KitTrials.AmbushMatch && (top == null || x.Cells.Count > top.Cells.Count)) top = x;
            for (int s = 0; s < g.team.Length && !g.over; s++)
            {
                if (!AmbushWaits(g, s)) continue;
                if (top == null) { AmbushGone(g, s, "swap"); continue; }
                g.hpAmbush &= ~(1 << s); g.hpFires[s]++;
                Ev(g, Hp("ambush").Add("what", "bite").Add("slot", s).Add("n", top.Cells.Count).Add("cells", new List<int>(top.Cells)));
                HitBoss(g, g.team[s].Atk * g.atkMul * KitTrials.BigBite(g.lab), g.team[s].C, true, s);
            }
        }
        // why: "swap" (the next swap made no match of four), "fell" (Oska fell) or "boss" (the next boss is here).
        static void AmbushGone(Game g, int s, string why)
        {
            if (!AmbushWaits(g, s)) return;
            g.hpAmbush &= ~(1 << s); Ev(g, Hp("ambush").Add("what", why).Add("slot", s));
        }
    }
}
