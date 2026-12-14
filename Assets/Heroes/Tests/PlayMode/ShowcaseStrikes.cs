using System.Collections;
using System.Reflection;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 7 track T4 shots for review (not pass/fail): a plain strike's impact frame, the target marker in Fire with its
    /// aim line and kind icon, and the Colossus mega with the background dimmed to 60 percent. Run with
    /// -testCategory Part7; PNGs go to _run/fx/ as strikes_*. Times in the names are seconds after the attack began.
    /// </summary>
    [Category("Part7")]
    public class ShowcaseStrikes
    {
        static readonly FieldInfo AttackLandField = typeof(HeroesFx).GetField("attackLand", BindingFlags.NonPublic | BindingFlags.Instance);
        static HeroesFx Dir => FxCapture.Game.Director;
        static float AttackLand => (float)AttackLandField.GetValue(Dir);
        static string Ms(float t) => Mathf.RoundToInt(t * 1000).ToString("000");

        static bool TryAnySwap(HeroesGame hg)
        {
            for (int a = 0; a < 25; a++)
            {
                if (a % 5 < 4 && hg.TrySwap(a, a + 1)) return true;
                if (a < 20 && hg.TrySwap(a, a + 5)) return true;
            }
            return false;
        }

        static IEnumerator Plan(string kind, int slot, int timer)
        {
            var g = FxCapture.Game.Game; var b = g.boss;
            float t = 0;
            while (!Rules.CanSwap(g) && t < 5) { t += Time.deltaTime; yield return null; }
            b.Kind = kind; b.Target = slot; b.Timer = timer; b.Broken = false;
        }

        static IEnumerator Fire(string prefix, float land, float[] times)
        {
            var hg = FxCapture.Game; var before = AttackLand;
            Assert.IsTrue(TryAnySwap(hg), "no swap");
            float t = 0;
            while (Mathf.Approximately(AttackLand, before) && t < 6) { t += Time.deltaTime; yield return null; }
            float start = AttackLand - land;
            foreach (var at in times)
            {
                int guard = 0;
                while (HeroesFx.Now < start + at && guard++ < 600) yield return null;
                FxCapture.Shot(prefix + "_t" + Ms(at));
            }
        }

        /// <summary>A plain Colossus strike: Fire marker and aim line at the start of the beat, the impact frame at the landing.</summary>
        [UnityTest]
        public IEnumerator StrikeImpact()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(40);
            yield return Plan("strike", 3, 1);
            yield return FxCapture.Frames(40);
            yield return Fire("strikes_fire", 0.34f, new[] { 0.06f, 0.341f, 0.36f });
            Assert.Pass();
        }

        /// <summary>The Colossus mega at its landing: the background is dimmed and the painted effect layer shows.</summary>
        [UnityTest]
        public IEnumerator ColossusMegaDim()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(40);
            var b = FxCapture.Game.Game.boss;
            if (b.MegaNeed <= 0) b.MegaNeed = 100;
            yield return Plan("mega", 2, 1);
            yield return FxCapture.Frames(30);
            yield return Fire("strikes_megadim", 0.5f, new[] { 0.52f, 0.75f });
            Assert.Pass();
        }
    }
}
