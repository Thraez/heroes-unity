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
    /// Painted Rime Warden shots for review (not pass/fail): idle over the dimmed backdrop, a locked lance telegraph, the
    /// 0.6 s cutin band as a mega starts, the kneeling break pose, and the code-built fallback. Run with -testCategory Part7;
    /// PNGs go to _run/fx/ as paintedrime_*.
    /// </summary>
    [Category("Part7")]
    public class ShowcasePaintedRime
    {
        const int RimeBoss = 1;
        static HeroesFx Dir => FxCapture.Game.Director;

        static void AssertPainted(bool want)
        {
            var v = Dir.Boss.View as RimeWarden;
            Assert.IsNotNull(v, "boss 1 is not the Rime Warden");
            Assert.AreEqual(want, v.Painted, want ? "painted art not found in HeroArtLibrary" : "UseArt off still painted");
        }

        static IEnumerator Plan(string kind, int slot, int timer)
        {
            var g = FxCapture.Game.Game; var b = g.boss;
            float t = 0;
            while (!Rules.CanSwap(g) && t < 5) { t += Time.deltaTime; yield return null; }
            b.Kind = kind; b.Target = slot; b.Timer = timer; b.Broken = false;
        }

        [UnityTest]
        public IEnumerator Idle()
        {
            yield return FxCapture.Load(seed: 5, boss: RimeBoss);
            AssertPainted(true);
            yield return FxCapture.Frames(60);
            FxCapture.Shot("paintedrime_idle");
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator IdleCodeFallback()
        {
            RimeWarden.UseArt = false;
            try
            {
                yield return FxCapture.Load(seed: 5, boss: RimeBoss);
                AssertPainted(false);
                yield return FxCapture.Frames(40);
                FxCapture.Shot("paintedrime_idle_code");
            }
            finally { RimeWarden.UseArt = true; }
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Telegraph()
        {
            yield return FxCapture.Load(seed: 5, boss: RimeBoss);
            yield return FxCapture.Frames(40);
            yield return Plan("strike", 3, 1);
            yield return FxCapture.Frames(45);
            FxCapture.Shot("paintedrime_telegraph");
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator MegaCutinAndBreak()
        {
            yield return FxCapture.Load(seed: 5, boss: RimeBoss);
            yield return FxCapture.Frames(40);
            var b = FxCapture.Game.Game.boss;
            if (b.MegaNeed <= 0) b.MegaNeed = 100;
            yield return Plan("mega", 2, 3); b.Mdmg = b.MegaNeed * 0.25;
            yield return FxCapture.Frames(12);
            FxCapture.Shot("paintedrime_mega_cutin");
            yield return FxCapture.Frames(60);
            yield return Plan("mega", 2, 1); b.Mdmg = b.MegaNeed * 0.99;
            yield return FxCapture.Frames(45);
            b.Broken = true;
            Dir.Boss.MegaBreak();
            yield return FxCapture.Frames(30);
            FxCapture.Shot("paintedrime_break");
            Assert.Pass();
        }
    }
}
