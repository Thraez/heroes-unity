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
    /// Painted Veil Tyrant shots for review (not pass/fail), run with -testCategory Part7; PNGs go to _run/fx/ as
    /// part7_veil_*: idle over the tinted hall, a locked judgment telegraph, the cutin band as the mega starts, the break
    /// pose, and the code-built fallback with the art switched off.
    /// </summary>
    [Category("Part7")]
    public class ShowcasePaintedVeil
    {
        static HeroesFx Dir => FxCapture.Game.Director;

        static IEnumerator Plan(string kind, int slot, int timer)
        {
            var g = FxCapture.Game.Game; var b = g.boss;
            float t = 0;
            while (!Rules.CanSwap(g) && t < 5) { t += Time.deltaTime; yield return null; }
            b.Kind = kind; b.Target = slot; b.Timer = timer; b.Broken = false;
        }

        static void AssertPainted(bool want)
        {
            var v = Dir.Boss.View as VeilTyrant;
            Assert.IsNotNull(v, "boss 2 is not the Veil Tyrant");
            Assert.AreEqual(want, v.Painted, want ? "painted art not found in HeroArtLibrary" : "UseArt off still painted");
        }

        [UnityTest]
        public IEnumerator Idle()
        {
            yield return FxCapture.Load(seed: 5, boss: 2);
            AssertPainted(true);
            yield return FxCapture.Frames(60);
            FxCapture.Shot("part7_veil_idle");
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator IdleCodeFallback()
        {
            VeilTyrant.UseArt = false;
            try
            {
                yield return FxCapture.Load(seed: 5, boss: 2);
                AssertPainted(false);
                yield return FxCapture.Frames(40);
                FxCapture.Shot("part7_veil_idle_code");
            }
            finally { VeilTyrant.UseArt = true; }
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Telegraph()
        {
            yield return FxCapture.Load(seed: 5, boss: 2);
            yield return FxCapture.Frames(40);
            yield return Plan("strike", 4, 1);
            yield return FxCapture.Frames(45);
            FxCapture.Shot("part7_veil_telegraph");
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator MegaStartAndBreak()
        {
            yield return FxCapture.Load(seed: 5, boss: 2);
            yield return FxCapture.Frames(40);
            var b = FxCapture.Game.Game.boss;
            if (b.MegaNeed <= 0) b.MegaNeed = 100;
            yield return Plan("mega", 2, 3); b.Mdmg = b.MegaNeed * 0.25;
            int cf = 0;
            while (cf < 10) { yield return null; cf++; }
            FxCapture.Shot("part7_veil_mega_cutin");
            yield return Plan("mega", 2, 1); b.Mdmg = b.MegaNeed * 0.99;
            yield return FxCapture.Frames(45);
            b.Broken = true;
            Dir.Boss.MegaBreak();
            int frame = 0;
            while (frame < 20) { yield return null; frame++; }
            FxCapture.Shot("part7_veil_break");
            Assert.Pass();
        }
    }
}
