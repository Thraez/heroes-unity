using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.Presentation.Bosses;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Painted Cinder Swarm beats for review (not pass/fail): idle over the tinted backdrop, a locked strike telegraph (tether
    /// and ring), the cutin band as the mega starts, and the break pose. Run with -testCategory Part7; PNGs go to _run/fx/ as
    /// part7_cinder_*. Same pattern as ShowcaseColossus.
    /// </summary>
    [Category("Part7")]
    public class ShowcasePaintedCinder
    {
        static HeroesFx Dir => FxCapture.Game.Director;

        static IEnumerator Plan(string kind, int slot, int timer)
        {
            var g = FxCapture.Game.Game; var b = g.boss;
            float t = 0;
            while (!Rules.CanSwap(g) && t < 5) { t += Time.deltaTime; yield return null; }
            b.Kind = kind; b.Target = slot; b.Timer = timer; b.Broken = false;
        }

        static void AssertPainted()
        {
            var v = Dir.Boss.View as CinderSwarm;
            Assert.IsNotNull(v, "boss 3 is not the Cinder Swarm");
            Assert.IsTrue(v.Painted, "painted art not found in HeroArtLibrary");
        }

        [UnityTest]
        public IEnumerator Idle()
        {
            yield return FxCapture.Load(seed: 5, boss: 3);
            AssertPainted();
            yield return FxCapture.Frames(60);
            FxCapture.Shot("part7_cinder_idle");
            Assert.Pass();
        }

        /// <summary>The code-built body still works with the art switched off.</summary>
        [UnityTest]
        public IEnumerator IdleCodeFallback()
        {
            CinderSwarm.UseArt = false;
            try
            {
                yield return FxCapture.Load(seed: 5, boss: 3);
                Assert.IsFalse(((CinderSwarm)Dir.Boss.View).Painted, "UseArt off still painted");
                yield return FxCapture.Frames(60);
                FxCapture.Shot("part7_cinder_idle_code");
            }
            finally { CinderSwarm.UseArt = true; }
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Telegraph()
        {
            yield return FxCapture.Load(seed: 5, boss: 3);
            yield return FxCapture.Frames(40);
            yield return Plan("strike", 3, 1);
            yield return FxCapture.Frames(45);
            FxCapture.Shot("part7_cinder_telegraph");
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator MegaAndBreak()
        {
            yield return FxCapture.Load(seed: 5, boss: 3);
            yield return FxCapture.Frames(40);
            var b = FxCapture.Game.Game.boss;
            if (b.MegaNeed <= 0) b.MegaNeed = 100;
            // the mega starts: the 0.6 s cutin band opens over the boss panel
            yield return Plan("mega", 2, 3); b.Mdmg = b.MegaNeed * 0.25;
            int cf = 0;
            while (cf < 10) { yield return null; cf++; }
            FxCapture.Shot("part7_cinder_mega_cutin");
            yield return FxCapture.Frames(60);
            yield return Plan("mega", 2, 1); b.Mdmg = b.MegaNeed * 0.99;
            yield return FxCapture.Frames(45);
            b.Broken = true;
            Dir.Boss.MegaBreak();
            yield return FxCapture.Frames(20);
            FxCapture.Shot("part7_cinder_break");
            Assert.Pass();
        }
    }
}
