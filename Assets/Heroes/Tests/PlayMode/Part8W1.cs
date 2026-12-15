using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 8 W1 shots (review, not pass/fail): the piece-turn chip above the boss. The mega ring and the break
    /// are shot by ShowcaseColossus. PNGs go to _run/fx/ as p8_w1_*.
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
        public IEnumerator PieceChip()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(40);
            yield return Plan("piece", -1, 2);
            yield return FxCapture.Frames(30);
            FxCapture.Shot("p8_w1_piece_chip");
            Assert.Pass();
        }
    }
}
