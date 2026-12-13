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
    /// Hollow Colossus attack beats for review (not pass/fail): target, warning, shot, impact. Run with
    /// -testCategory Showcase; PNGs go to _run/fx/ as colossus2_*. The attack start is read from the director's attackLand
    /// (private, by reflection) so the times in the names are seconds after the attack began, not frames after the swap.
    /// </summary>
    [Category("Showcase")]
    public class ShowcaseColossus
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

        /// <summary>Plans the next boss attack: kind, hero slot and timer (1 = it fires after the next move, so the telegraph is locked).</summary>
        static IEnumerator Plan(string kind, int slot, int timer)
        {
            var g = FxCapture.Game.Game; var b = g.boss;
            float t = 0;
            while (!Rules.CanSwap(g) && t < 5) { t += Time.deltaTime; yield return null; }
            b.Kind = kind; b.Target = slot; b.Timer = timer; b.Broken = false;
        }

        /// <summary>Makes a move so the planned attack fires, then shoots at the given seconds after the attack began.</summary>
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

        static IEnumerator Telegraph(string name, string kind, int slot, int frames = 40)
        {
            yield return Plan(kind, slot, 1);
            yield return FxCapture.Frames(frames);
            FxCapture.Shot(name);
        }

        [UnityTest]
        public IEnumerator Strike()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(40);
            yield return Telegraph("colossus2_strike_tele_unlocked", "strike", 3, 20);
            yield return Plan("strike", 3, 3);
            yield return FxCapture.Frames(30);
            FxCapture.Shot("colossus2_strike_glance");
            yield return Telegraph("colossus2_strike_tele", "strike", 3, 45);
            yield return Fire("colossus2_strike", 0.34f, new[] { 0.1f, 0.25f, 0.34f, 0.5f });
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Sweep()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(40);
            yield return Telegraph("colossus2_sweep_tele", "sweep", 2, 45);
            yield return Fire("colossus2_sweep", 0.38f, new[] { 0.2f, 0.38f, 0.6f });
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Mega()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(40);
            var b = FxCapture.Game.Game.boss;
            if (b.MegaNeed <= 0) b.MegaNeed = 100;
            // charge at about half, with a little break progress
            yield return Plan("mega", 2, 3); b.Mdmg = b.MegaNeed * 0.25;
            yield return FxCapture.Frames(60);
            FxCapture.Shot("colossus2_mega_half");
            // charged, with the break meter well along
            yield return Plan("mega", 2, 1); b.Mdmg = b.MegaNeed * 0.7;
            yield return FxCapture.Frames(60);
            FxCapture.Shot("colossus2_mega_full");
            yield return Fire("colossus2_mega", 0.5f, new[] { 0.2f, 0.35f, 0.5f, 0.7f });
            yield return FxCapture.Frames(60);
            // broken: the director's MegaBreak plus the view's reaction
            yield return Plan("mega", 2, 1); b.Mdmg = b.MegaNeed * 0.99;
            yield return FxCapture.Frames(45);
            b.Broken = true;
            Dir.Boss.MegaBreak();
            int frame = 0;
            foreach (int f in new[] { 4, 12, 30, 60 })
            {
                while (frame < f) { yield return null; frame++; }
                FxCapture.Shot("colossus2_megabreak_f" + f.ToString("00"));
            }
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Death()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(40);
            Dir.Boss.Die();
            int frame = 0;
            foreach (int f in new[] { 6, 15, 30, 45, 66 })
            {
                while (frame < f) { yield return null; frame++; }
                FxCapture.Shot("colossus2_die_f" + f.ToString("00"));
            }
            Assert.Pass();
        }
    }
}
