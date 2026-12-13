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
    /// Board look screenshots for review (BoardLook): gem sprites, match pops, a cascade, blast and prism gems fired
    /// through real swaps, and frost crystals. Run with -testCategory Showcase; files go to _run/fx/. Frame numbers on
    /// match and blast shots count from the first resolve step (the frame the match fires), which is the frame after
    /// the swap.
    /// </summary>
    [Category("Showcase")]
    public class ShowcaseBoard
    {
        static IEnumerator WaitSwap(Game g)
        {
            float t = 0;
            while (!Rules.CanSwap(g) && t < 6) { t += Time.deltaTime; yield return null; }
        }

        /// <summary>Finds a legal swap without making it: tries each neighbour pair on a copy of the gems.</summary>
        static bool FindSwap(Game g, out int a, out int b, out List<int> group)
        {
            for (a = 0; a < 25; a++)
                foreach (int nb in new[] { a % 5 < 4 ? a + 1 : -1, a < 20 ? a + 5 : -1 })
                {
                    if (nb < 0 || Rules.FixedCell(g, a) || Rules.FixedCell(g, nb)) continue;
                    var G = (int[])g.gems.Clone(); int t = G[a]; G[a] = G[nb]; G[nb] = t;
                    var groups = Rules.FindGroups(g, G, g.piece);
                    foreach (var gr in groups)
                        if (gr.Cells.Contains(a) || gr.Cells.Contains(nb)) { b = nb; group = gr.Cells; return true; }
                }
            a = b = -1; group = null; return false;
        }

        /// <summary>Waits until the swap's first resolve step has run (the match has fired).</summary>
        static IEnumerator WaitResolve(Game g)
        {
            float t = 0;
            while (g.res != null && g.res.Chain < 1 && t < 3) { t += Time.deltaTime; yield return null; }
        }

        static IEnumerator Strip(string prefix, params int[] frames)
        {
            int frame = 0;
            foreach (int f in frames)
            {
                while (frame < f) { yield return null; frame++; }
                FxCapture.Shot(prefix + "_f" + f.ToString("00"));
            }
        }

        [UnityTest]
        public IEnumerator BoardGems()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(40);
            FxCapture.Shot("board_gems");
            // the special gems: two blast gems and two prisms on idle cells (nothing fires until they are matched)
            var g = FxCapture.Game.Game;
            g.sg[6] = 1; g.sg[13] = 1; g.sg[17] = 2; g.sg[3] = 2;
            yield return FxCapture.Frames(2);
            FxCapture.Shot("board_gems_special");
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator BoardMatch()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            var hg = FxCapture.Game; var g = hg.Game;
            yield return WaitSwap(g);
            Assert.IsTrue(FindSwap(g, out int a, out int b, out _), "no swap found");
            Assert.IsTrue(hg.TrySwap(a, b), "swap refused");
            yield return WaitResolve(g);
            yield return Strip("board_match", 3, 8, 14);

            // a cascade if the board gives one; otherwise a hand-built chain-3 match on the middle row
            float t = 0;
            while (g.res != null && g.res.Chain < 2 && t < 3) { t += Time.deltaTime; yield return null; }
            if (g.res == null || g.res.Chain < 2)
            {
                yield return FxCapture.Frames(30);
                var e = new GameEvent("match").Add("cells", new List<int> { 11, 12, 13 }).Add("c", 1).Add("slot", 1).Add("n", 3).Add("chain", 3).Add("alive", true);
                hg.Director.Board.Match(e);
            }
            yield return Strip("board_chain", 3, 8, 14);
            Assert.Pass();
        }

        /// <summary>Puts special sg on a cell of a legal swap's match (not a swapped cell), swaps, and captures the blast.</summary>
        static IEnumerator Special(string prefix, int sg)
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            var hg = FxCapture.Game; var g = hg.Game;
            yield return WaitSwap(g);
            Assert.IsTrue(FindSwap(g, out int a, out int b, out var group), "no swap found");
            int cell = -1; foreach (int j in group) if (j != a && j != b) { cell = j; break; }
            Assert.GreaterOrEqual(cell, 0, "no free cell in the match");
            g.sg[cell] = sg;
            yield return FxCapture.Frames(2);
            FxCapture.Shot(prefix + "_armed");
            Assert.IsTrue(hg.TrySwap(a, b), "swap refused");
            yield return WaitResolve(g);
            yield return Strip(prefix, 3, 8, 14);
        }

        [UnityTest]
        public IEnumerator BoardBlast()
        {
            yield return Special("board_blast", 1);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator BoardPrism()
        {
            yield return Special("board_prism", 2);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator BoardFrost()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            var hg = FxCapture.Game; var g = hg.Game;
            yield return WaitSwap(g);
            int[] cells = { 6, 8, 12, 16, 18 };
            for (int i = 0; i < cells.Length; i++)
            {
                int j = cells[i]; float land = 0.3f + 0.06f * i;
                g.ice[j] = 1; hg.Director.HideIce(j, land);   // the ice overlay appears when its crystal lands
                hg.Director.Board.FrostCrystal(j, land, null);
            }
            yield return Strip("board_frost", 10, 20, 30);
            Assert.Pass();
        }
    }
}
