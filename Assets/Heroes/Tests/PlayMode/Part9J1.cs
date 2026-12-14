using System.Collections;
using Heroes.Logic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 9 J1 review shots (board juice): a match of five with its chips, outline and tag while the light gathers
    /// into the new prism; the prism slamming in as the refills land and squash; a failed swap bumping; a blast gem with
    /// its bands and afterglow; prism rays; the board clear. Every board is set by hand so each shot is the same every
    /// run. Run with -testCategory Part9; PNGs p9_j1_* go to _run/fx/. Frame numbers count from the frame the match fired.
    /// </summary>
    [Category("Part9")]
    public class Part9J1
    {
        /// <summary>
        /// A board with no line of three anywhere: colour (2 * row + column) mod 5. Row 3 reads 1 2 3 4 0 and cell 12
        /// (row 2, column 2) is colour 1; each test edits a few cells from here.
        /// </summary>
        static void Plain(Game g)
        {
            for (int j = 0; j < 25; j++)
            {
                g.gems[j] = (2 * (j / 5) + j % 5) % 5; g.sg[j] = 0; g.ice[j] = 0;
                if (g.piece != null) g.piece[j] = null;
            }
        }

        static IEnumerator Ready(string lab = "")
        {
            yield return FxCapture.Load(seed: 7, boss: 0, lab: lab);
            yield return FxCapture.Frames(30);
            var g = FxCapture.Game.Game;
            float t = 0;
            while (!Rules.CanSwap(g) && t < 6) { t += Time.deltaTime; yield return null; }
        }

        /// <summary>The hand-set board must hold no line before the swap, or it would resolve on its own.</summary>
        static void AssertStill(Game g) => Assert.AreEqual(0, Rules.FindGroups(g).Count, "the hand-set board already has a line");

        static IEnumerator WaitResolve(Game g)
        {
            float t = 0;
            while (g.res != null && g.res.Chain < 1 && t < 3) { t += Time.deltaTime; yield return null; }
        }

        static IEnumerator Shots(string prefix, params int[] frames)
        {
            int frame = 0;
            foreach (int f in frames)
            {
                while (frame < f) { yield return null; frame++; }
                FxCapture.Shot(prefix + "_f" + f.ToString("00"));
            }
        }

        /// <summary>
        /// Row 3 becomes 1 1 3 1 1; swapping cells 12 and 17 makes a line of five Tide gems, so a prism is born on cell 17
        /// (it stays there: nothing in column 2 falls) and every other column drops one cell. One loop from the match
        /// frame takes three shots. p9_j1_gather: the prism small at half its gather (scale 0.625 of 0.45 to 0.8, about
        /// 0.06 s in) with the motes halfway along. p9_j1_five_f04: pops at full size with chips, the outline and the "x3"
        /// tag. p9_j1_slam: the first frame the prism is above 1.05 (the slam from 1.45, about 0.12 s after its fall
        /// event), and p9_j1_slam2 two frames later while it is still big (about 1.15).
        /// </summary>
        [UnityTest]
        public IEnumerator FiveAndSlam()
        {
            yield return Ready();
            var hg = FxCapture.Game; var g = hg.Game;
            Plain(g); g.gems[16] = 1; g.gems[18] = 1; g.gems[19] = 1;
            AssertStill(g);
            yield return FxCapture.Frames(2);
            Assert.IsTrue(hg.TrySwap(12, 17), "swap refused");
            yield return WaitResolve(g);
            var board = hg.Director.Board;
            bool gather = false, five = false; int slam = -1;
            for (int frame = 0; frame < 60; frame++)
            {
                float s = board.Scale(17).x;
                if (!gather && s >= 0.62f && s < 1f) { FxCapture.Shot("p9_j1_gather"); gather = true; }
                if (!five && frame >= 4) { FxCapture.Shot("p9_j1_five_f04"); five = true; }
                if (slam < 0 && s > 1.05f) { FxCapture.Shot("p9_j1_slam"); slam = frame; }
                if (slam >= 0 && frame == slam + 2) { FxCapture.Shot("p9_j1_slam2"); break; }
                yield return null;
            }
            Assert.IsTrue(five, "no five-match frame");
            Assert.IsTrue(gather, "the prism never sat at half its gather (scale 0.62 to 1)");
            Assert.IsTrue(slam >= 0, "the prism never slammed in above scale 1.05");
            Assert.Pass();
        }

        /// <summary>
        /// Cells 0 and 1 do not make a line, so the rules refuse the swap. The game does not call SwapFail yet (it lives in
        /// HeroesGame.Input), so the test calls it as the game would. f05: the two gems bumped together, squashed, with a
        /// red glow between them.
        /// </summary>
        [UnityTest]
        public IEnumerator SwapFail()
        {
            yield return Ready();
            var hg = FxCapture.Game; var g = hg.Game;
            Plain(g);
            AssertStill(g);
            yield return FxCapture.Frames(2);
            Assert.IsFalse(hg.TrySwap(0, 1), "the swap should be refused");
            hg.Director.Board.SwapFail(0, 1);
            yield return Shots("p9_j1_swapfail", 5);
            Assert.Pass();
        }

        /// <summary>
        /// Row 3 becomes 0 1 3 1 0 with a special on cell 16; swapping 12 and 17 matches 16, 17, 18 and fires it. Cells 3,
        /// 5 and 21 turn Tide too, so a prism has six gems to reach besides its own line.
        /// </summary>
        static IEnumerator Special(string prefix, int sg, params int[] frames)
        {
            yield return Ready();
            var hg = FxCapture.Game; var g = hg.Game;
            Plain(g); g.gems[15] = 0; g.gems[16] = 1; g.gems[18] = 1; g.sg[16] = sg;
            g.gems[3] = 1; g.gems[5] = 1; g.gems[21] = 1;
            AssertStill(g);
            yield return FxCapture.Frames(2);
            Assert.IsTrue(hg.TrySwap(12, 17), "swap refused");
            yield return WaitResolve(g);
            yield return Shots(prefix, frames);
        }

        /// <summary>Blast gem on cell 16 (H1 holds 2 frames). f10: the beams most of the way out with the bands of light open, chips thrown from the origin.</summary>
        [UnityTest]
        public IEnumerator Blast() { yield return Special("p9_j1_blast", 1, 10); Assert.Pass(); }

        /// <summary>Prism on cell 16 (H2 holds about 4 frames). f15: every ray landed and still drawn from the prism to its Tide gem, rings on the gems hit.</summary>
        [UnityTest]
        public IEnumerator Prism() { yield return Special("p9_j1_prism", 2, 15); Assert.Pass(); }

        /// <summary>
        /// Two prisms on cells 12 and 17 swapped with the fusion switch on: the board clear. The hit-stop (H4, about 7
        /// frames) holds the start, then spokes rush in for about 5 frames; f19: every cell lit in the rainbow wave, the big
        /// ring and chunks thrown from the centre.
        /// </summary>
        [UnityTest]
        public IEnumerator BoardClear()
        {
            yield return Ready("fusion");
            var hg = FxCapture.Game; var g = hg.Game;
            Plain(g); g.sg[12] = 2; g.sg[17] = 2;
            AssertStill(g);
            yield return FxCapture.Frames(2);
            Assert.IsTrue(hg.TrySwap(12, 17), "fusion swap refused");
            yield return WaitResolve(g);
            yield return Shots("p9_j1_clear", 19);
            Assert.Pass();
        }
    }
}
