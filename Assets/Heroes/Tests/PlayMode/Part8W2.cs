using System.Collections;
using Heroes.Logic;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Part 8 W2 shots for review (not pass/fail): the Rime Warden frost cast ring, which must stay clear of the HUD.</summary>
    [Category("Part8")]
    public class Part8W2
    {
        static IEnumerator Frost(string name, int frames)
        {
            yield return FxCapture.Load(seed: 5, boss: 1);
            yield return FxCapture.Frames(40);
            var g = FxCapture.Game.Game; var b = g.boss;
            float t = 0;
            while (!Rules.CanSwap(g) && t < 5) { t += UnityEngine.Time.deltaTime; yield return null; }
            b.Kind = "frost"; b.Target = 2; b.Timer = 1; b.Broken = false;
            yield return FxCapture.Frames(frames);
            FxCapture.Shot(name);
            Assert.Pass();
        }

        [UnityTest] public IEnumerator FrostRing24() { yield return Frost("p8_w2_frost_f24", 24); }
        [UnityTest] public IEnumerator FrostRing30() { yield return Frost("p8_w2_frost_f30", 30); }
    }
}
