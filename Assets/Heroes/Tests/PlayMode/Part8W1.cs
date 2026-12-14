using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 8 W1 shots (review, not pass/fail): the mega charge ring with segments and cracks, the doubled brackets
    /// with the moves-left star, the piece-turn chip above the boss, and the brackets after a break.
    /// PNGs go to _run/fx/ as p8_w1_*.
    /// </summary>
    [Category("Part8")]
    public class Part8W1
    {
        static IEnumerator Plan(string kind, int slot, int timer)
        {
            var g = FxCapture.Game.Game; var b = g.boss;
            float t = 0;
            while (!Rules.CanSwap(g) && t < 5) { t += Time.deltaTime; yield return null; }
            b.Kind = kind; b.Target = slot; b.Timer = timer; b.Broken = false;
            if (kind == "piece") b.Pk = "spike";
        }

        [UnityTest]
        public IEnumerator MegaRing()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(40);
            var b = FxCapture.Game.Game.boss;
            if (b.MegaNeed <= 0) b.MegaNeed = 100;
            yield return Plan("mega", 2, 2); b.Mdmg = b.MegaNeed * 0.6;
            yield return FxCapture.Frames(70);
            FxCapture.Shot("p8_w1_mega_ring");
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator PieceChip()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(40);
            yield return Plan("piece", -1, 2);
            yield return FxCapture.Frames(30);
            FxCapture.Shot("p8_w1_piece_chip");
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator BreakDrop()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(40);
            var hg = FxCapture.Game; var b = hg.Game.boss;
            if (b.MegaNeed <= 0) b.MegaNeed = 100;
            yield return Plan("mega", 2, 1); b.Mdmg = b.MegaNeed * 0.99;
            yield return FxCapture.Frames(45);
            b.Broken = true;
            hg.Director.Boss.MegaBreak();
            yield return FxCapture.Frames(25);
            FxCapture.Shot("p8_w1_break_drop");
            Assert.Pass();
        }
    }
}
