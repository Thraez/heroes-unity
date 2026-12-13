using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Screenshots of The Cinder Swarm boss view (Data.Bosses index 3): idle, strike, sweep and Wildfire.</summary>
    [Category("Showcase")]
    public class ShowcaseCinder
    {
        [UnityTest]
        public IEnumerator BossCinder()
        {
            yield return FxCapture.Load(seed: 5, boss: 3);
            yield return FxCapture.Frames(40);
            FxCapture.Shot("cinder_idle");
            yield return FxShowcase.BossAttack("cinder_strike", "strike");
            yield return FxCapture.Frames(60);
            yield return FxShowcase.BossAttack("cinder_sweep", "sweep");
            yield return FxCapture.Frames(60);
            yield return FxShowcase.BossAttack("cinder_mega", "mega");
            Assert.Pass();
        }
    }
}
