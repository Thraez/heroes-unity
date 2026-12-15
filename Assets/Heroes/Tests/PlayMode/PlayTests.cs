using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    [Category("Quick")]
    public class PlayTests
    {
        static bool TryAnySwap(HeroesGame hg)
        {
            for (int a = 0; a < 25; a++)
            {
                if (a % 5 < 4 && hg.TrySwap(a, a + 1)) return true;
                if (a < 20 && hg.TrySwap(a, a + 5)) return true;
            }
            return false;
        }

        [UnityTest]
        public IEnumerator SwapHitsBoss()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            HeroesGame hg = null;
            for (int i = 0; i < 120 && (hg == null || !hg.Started); i++) { yield return null; hg = Object.FindFirstObjectByType<HeroesGame>(); }
            Assert.IsNotNull(hg, "HeroesGame not in Main scene");
            Assert.IsTrue(hg.Started, "HeroesGame did not start");
            var g = hg.Game;
            double hp0 = g.boss.Hp;
            Assert.AreEqual(0, g.made);

            Assert.IsTrue(TryAnySwap(hg), "no legal swap found");
            Assert.AreEqual(1, g.made);

            float t = 0;
            while (g.boss.Hp >= hp0 && t < 5f) { t += Time.deltaTime; yield return null; }
            Assert.Less(g.boss.Hp, hp0, "boss hp did not drop within 5 s");
        }
    }
}
