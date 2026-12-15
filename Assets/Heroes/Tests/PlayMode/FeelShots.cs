using System.Collections;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Feel pass review shots of ordinary play: a swap and a refused swap, a 3 match, a 5 match, a three step cascade, a
    /// weak and a resisted element hit, the charge sweep with its ready burst, and the idle hint. Run with -testCategory
    /// Feel; PNGs feel_&lt;name&gt;_&lt;n&gt;.png go to _run/fx/. Frames count 60 fps frames from the event. The swaps
    /// are real (TrySwap); the matches and hits are fed straight to the director as the rules send them, so every shot is
    /// the same each run.
    /// </summary>
    [Category("Feel")]
    public class FeelShots
    {
        static HeroesFx Fx => FxCapture.Game.Director;

        static IEnumerator Shots(string name, params int[] frames)
        {
            int frame = 0, n = 0;
            foreach (int f in frames)
            {
                while (frame < f) { yield return null; frame++; }
                FxCapture.Shot("feel_" + name + "_" + (++n));
            }
        }

        /// <summary>The first adjacent pair whose swap makes a match, found on a copy of the gems (as Rules.CountPlays).</summary>
        static bool LegalSwap(Game g, bool wantMatch, out int a, out int b)
        {
            a = b = -1; var G = (int[])g.gems.Clone();
            for (int j = 0; j < G.Length; j++)
                for (int q = 0; q < 2; q++)
                {
                    int o = q == 0 ? j + 1 : j + 5;
                    if (o >= G.Length || (q == 0 && o % 5 == 0) || Rules.FixedCell(g, j) || Rules.FixedCell(g, o) || G[j] == G[o]) continue;
                    int t = G[j]; G[j] = G[o]; G[o] = t;
                    bool match = Rules.FindGroups(g, G, g.piece).Count > 0;
                    t = G[j]; G[j] = G[o]; G[o] = t;
                    if (match == wantMatch) { a = j; b = o; return true; }
                }
            return false;
        }

        /// <summary>A row of n cells (n up to 5) in row r, from column 0.</summary>
        static List<int> Row(int r, int n) { var l = new List<int>(); for (int c = 0; c < n; c++) l.Add(r * 5 + c); return l; }

        static void Match(List<int> cells, int slot, int chain)
        {
            var g = FxCapture.Game.Game; int c = g.team[slot].C;
            Fx.Play(new GameEvent("match").Add("cells", cells).Add("c", c).Add("slot", slot).Add("n", cells.Count).Add("sm", 1).Add("cm", 1.0).Add("chain", chain).Add("alive", true).Add("rev", false));
        }

        /// <summary>
        /// A real swap that matches. The rules resolve in the same frame, so the gem that makes the match pops at once;
        /// its partner slides with the overshoot and stretch (1, 2) and settles (3). Then a refused swap, feel_swapfail: the lunge (1) and the buzz back (2, 3).
        /// </summary>
        [UnityTest]
        public IEnumerator Swap()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            var g = FxCapture.Game.Game;
            Assert.IsTrue(LegalSwap(g, true, out int a, out int b), "no legal swap on the seed 7 board");
            Assert.IsTrue(FxCapture.Game.TrySwap(a, b), "the rules refused the legal swap");
            yield return Shots("swap", 3, 6, 10);
            yield return FxCapture.Frames(120);   // let the cascade settle
            if (LegalSwap(g, false, out a, out b))
            {
                Fx.Board.SwapFail(a, b);
                yield return Shots("swapfail", 4, 9, 14);
            }
            Assert.Pass();
        }

        /// <summary>A 3 match for slot 0: squash at its peak (1), the pop swelling with painted sparks and the small rings (2), the orbs on their way to the hero (3).</summary>
        [UnityTest]
        public IEnumerator Three()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            Match(Row(3, 3), 0, 1);
            Fx.Play(new GameEvent("bosshit").Add("d", 24.0).Add("c", FxCapture.Game.Game.team[0].C).Add("big", false).Add("slot", 0));
            yield return Shots("three", 2, 6, 14);
            Assert.Pass();
        }

        /// <summary>A 5 match for slot 2: the squash and white outline (1), the big burst under the short hold (2), the orbs gathering (3), the figure flare on landing (4), and the bolt hitting the boss (5).</summary>
        [UnityTest]
        public IEnumerator Five()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            Match(Row(2, 5), 2, 1);
            Fx.Play(new GameEvent("bosshit").Add("d", 64.0).Add("c", FxCapture.Game.Game.team[2].C).Add("big", false).Add("slot", 2));
            yield return Shots("five", 3, 8, 16, 24, 34);
            Assert.Pass();
        }

        /// <summary>
        /// Three cascade steps 0.33 s apart (the rules' resolve step), each with a fall of the gems above: chain 1 (1), chain
        /// 2 with its brighter pop, glow and counter punch (2), chain 3 (3), and the gems landing with their squash (4).
        /// </summary>
        [UnityTest]
        public IEnumerator Cascade()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            int n = 0;
            for (int step = 1; step <= 3; step++)
            {
                int row = 4 - (step - 1), slot = step - 1;
                Match(Row(row, 3), slot, step);
                if (step >= 2) Fx.Play(new GameEvent("chain").Add("n", step));
                // the gems above the matched cells drop one row
                var fall = new List<int>(); for (int j = 0; j < 25; j++) fall.Add(j / 5 <= row && j % 5 < 3 ? 1 : 0);
                Fx.Play(new GameEvent("fall").Add("fall", fall));
                yield return FxCapture.Frames(5);
                FxCapture.Shot("feel_cascade_" + (++n));
                yield return FxCapture.Frames(15);
            }
            yield return FxCapture.Frames(2);
            FxCapture.Shot("feel_cascade_" + (++n));
            Assert.Pass();
        }

        /// <summary>
        /// Elements on: a match by the hero whose colour beats the boss, its bolt lands and the number pops big and gold
        /// with WEAK under it (1 at the landing, 2 at the punch peak, 3 settled); then a resisted hit, small and grey (4).
        /// </summary>
        [UnityTest]
        public IEnumerator WeakHit()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            var g = FxCapture.Game.Game;
            g.lab.elements = true;   // display only: the director reads it when the hit arrives
            int el = g.boss.D.El, weak = -1, resist = -1;
            for (int s = 0; s < g.team.Length && s < 5; s++)
            {
                if (Data.ElMul(g.team[s].C, el) > 1.01) weak = s;
                else if (Data.ElMul(g.team[s].C, el) < 0.99) resist = s;
            }
            Assert.GreaterOrEqual(weak, 0, "no hero beats this boss");
            Match(Row(4, 3), weak, 1);
            Fx.Play(new GameEvent("bosshit").Add("d", 54.0).Add("c", g.team[weak].C).Add("big", false).Add("slot", weak));
            yield return Shots("weak", 32, 35, 44);
            if (resist >= 0)
            {
                yield return FxCapture.Frames(30);
                Match(Row(3, 3), resist, 1);
                Fx.Play(new GameEvent("bosshit").Add("d", 18.0).Add("c", g.team[resist].C).Add("big", false).Add("slot", resist));
                yield return Shots("resist", 36);
            }
            Assert.Pass();
        }

        /// <summary>Slot 1's charge jumps to full: the segments sweep up and tick (1), the glint runs the row (2), the ready burst (3).</summary>
        [UnityTest]
        public IEnumerator ChargeReady()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            var g = FxCapture.Game.Game; var h = g.team[1];
            h.Charge = h.Need;
            Fx.Play(new GameEvent("ready").Add("c", h.C).Add("slot", 1));
            yield return Shots("charge", 24, 36, 44);
            Assert.Pass();
        }

        /// <summary>No input for 5.5 s: the two gems of a legal move shimmer; four shots 20 frames apart cover a swell and its rest.</summary>
        [UnityTest]
        public IEnumerator IdleHint()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30 + 60 * 5 + 30);
            yield return Shots("hint", 1, 21, 41, 61);
            Assert.Pass();
        }
    }
}
