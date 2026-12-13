using System.Collections;
using Heroes.VFX;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Effect screenshots for review, not pass/fail checks. Run alone with -testCategory Showcase; files go to _run/fx/.
    /// </summary>
    [Category("Showcase")]
    public class FxShowcase
    {
        [UnityTest]
        public IEnumerator Smoke()
        {
            yield return FxCapture.Load();
            var c = new Color(1f, 0.42f, 0.29f); var g = new Color(1f, 0.7f, 0.42f);
            var at = new Vector2(540, 1100);
            Fx.Ring(FxLayer.Impact, at, g, 40, 420, 0.6f, 1.8f);
            Fx.Glow(FxLayer.Impact, at, c, 500, 0.6f, 2.5f, 0, 0.5f);
            Fx.Emit(FxLayer.Impact, at, Fx.Sparks(c, g));
            Fx.Emit(FxLayer.BoardFx, new Vector2(300, 900), Fx.Embers(c, g));
            Fx.SpeedLines(FxLayer.Impact, at, c, 22, 0.6f, 380, 1500, 1.6f);
            Fx.Bolt(FxLayer.Travel, new Vector2(140, 300), new Vector2(540, 2000), g, 0.5f, 110, 200);
            yield return FxCapture.Frames(9);
            FxCapture.Shot("smoke");
            Assert.Pass();
        }
    }
}
