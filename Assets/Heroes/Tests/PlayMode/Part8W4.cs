using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 8, Cinder Swarm polish shots for review (not pass/fail): the strike telegraph unlocked and locked (no ember tether,
    /// only the shared aim line), and the Wildfire wind-up with the smaller painted sun. PNGs go to _run/fx/ as p8_w4_*.
    /// </summary>
    [Category("Part8")]
    public class Part8W4
    {
        static IEnumerator Plan(string kind, int slot, int timer)
        {
            var g = FxCapture.Game.Game; var b = g.boss;
            float t = 0;
            while (!Heroes.Logic.Rules.CanSwap(g) && t < 5) { t += Time.deltaTime; yield return null; }
            b.Kind = kind; b.Target = slot; b.Timer = timer; b.Broken = false;
        }

        [UnityTest]
        public IEnumerator StrikeWatchAndLock()
        {
            yield return FxCapture.Load(seed: 5, boss: 3);
            yield return FxCapture.Frames(40);
            yield return Plan("strike", 3, 3);   // Watch: faint card glow only, no line
            yield return FxCapture.Frames(40);
            FxCapture.Shot("p8_w4_watch");
            yield return Plan("strike", 3, 1);   // Lock: the aim line is the only line
            yield return FxCapture.Frames(45);
            FxCapture.Shot("p8_w4_lock");
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator WildfireWindup()
        {
            yield return FxCapture.Load(seed: 5, boss: 3);
            yield return FxCapture.Frames(40);
            var b = FxCapture.Game.Game.boss;
            if (b.MegaNeed <= 0) b.MegaNeed = 100;
            yield return Plan("mega", 2, 1); b.Mdmg = b.MegaNeed * 0.99;
            yield return FxCapture.Frames(45);
            FxCapture.Shot("p8_w4_windup_a");
            yield return FxCapture.Frames(8);
            FxCapture.Shot("p8_w4_windup_b");
            Assert.Pass();
        }
    }
}
