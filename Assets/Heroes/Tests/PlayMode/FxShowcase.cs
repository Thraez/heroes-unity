using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.VFX;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Effect screenshots for review, not pass/fail checks. Run alone with -testCategory Showcase; files go to _run/fx/.
    /// Frames are fixed at 60 fps (FxCapture), so a frame count is an exact time.
    /// </summary>
    [Category("Showcase")]
    public class FxShowcase
    {
        static void Kit()
        {
            var c = new Color(1f, 0.42f, 0.29f); var g = new Color(1f, 0.7f, 0.42f);
            var at = new Vector2(540, 1100);
            Fx.Ring(FxLayer.Impact, at, g, 40, 420, 0.6f, 1.8f);
            Fx.Glow(FxLayer.Impact, at, c, 500, 0.6f, 2.5f, 0, 0.5f);
            Fx.Emit(FxLayer.Impact, at, Fx.Sparks(c, g));
            Fx.Emit(FxLayer.BoardFx, new Vector2(300, 900), Fx.Embers(c, g));
            Fx.SpeedLines(FxLayer.Impact, at, c, 22, 0.6f, 380, 1500, 1.6f);
            Fx.Bolt(FxLayer.Travel, new Vector2(140, 300), new Vector2(540, 2000), g, 0.5f, 110, 200);
        }

        [UnityTest]
        public IEnumerator Tonemap()
        {
            yield return FxCapture.Load();
            foreach (var mode in new[] { 2, 1 })
            {
                FxStage.I.TonemapOverride(mode);
                Kit();
                yield return FxCapture.Frames(9);
                FxCapture.Shot(mode == 2 ? "tone_aces" : "tone_neutral");
                yield return FxCapture.Frames(60);
            }
            Assert.Pass();
        }

        /// <summary>Fires a hero's ability through the rules (tap-to-fire) and returns once the cine has started.</summary>
        public static IEnumerator Fire(int slot)
        {
            var g = FxCapture.Game.Game;
            float t = 0;
            while (!Rules.BoardFree(g) && t < 5) { t += Time.deltaTime; yield return null; }
            var h = g.team[slot]; h.Charge = h.Need;
            Assert.IsTrue(Rules.FireHero(g, slot), "could not fire slot " + slot);
        }

        /// <summary>Captures a cutscene at fixed timeline points; names are prefix_tNNN (ms).</summary>
        public static IEnumerator CineStrip(string prefix, int slot)
        {
            yield return Fire(slot);
            int frame = 0;
            int[] at = { 12, 24, 33, 42, 50, 55, 56, 57, 63, 75 };
            foreach (int f in at)
            {
                while (frame < f) { yield return null; frame++; }
                FxCapture.Shot(prefix + "_t" + (f * 1000 / 60).ToString("000"));
            }
        }

        [UnityTest]
        public IEnumerator NukeVessa()
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire");
            yield return FxCapture.Frames(30);
            yield return CineStrip("nuke", 0);
            Assert.Pass();
        }

        static bool TryAnySwap(HeroesGame hg)
        {
            for (int a = 0; a < 25; a++)
            {
                if (a % 5 < 4 && hg.TrySwap(a, a + 1)) return true;
                if (a < 20 && hg.TrySwap(a, a + 5)) return true;
            }
            return false;
        }

        /// <summary>Plans an attack of <paramref name="kind"/> for after the next move, makes a move and captures the attack.</summary>
        public static IEnumerator BossAttack(string prefix, string kind)
        {
            var hg = FxCapture.Game; var g = hg.Game; var b = g.boss;
            float t = 0;
            while (!Rules.CanSwap(g) && t < 5) { t += Time.deltaTime; yield return null; }
            b.Kind = kind; b.Timer = 1; b.Broken = false;
            yield return FxCapture.Frames(6);
            FxCapture.Shot(prefix + "_lock");
            int n0 = b.N;
            Assert.IsTrue(TryAnySwap(hg), "no swap");
            t = 0;
            while (b.N == n0 && t < 6) { t += Time.deltaTime; yield return null; }
            int frame = 0;
            foreach (int f in new[] { 6, 13, 18, 21, 24, 30, 45 })
            {
                while (frame < f) { yield return null; frame++; }
                FxCapture.Shot(prefix + "_f" + f.ToString("00"));
            }
        }

        [UnityTest]
        public IEnumerator BossColossus()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(40);
            FxCapture.Shot("colossus_idle");
            yield return BossAttack("colossus_strike", "strike");
            yield return FxCapture.Frames(60);
            yield return BossAttack("colossus_sweep", "sweep");
            yield return FxCapture.Frames(60);
            yield return BossAttack("colossus_mega", "mega");
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Smoke()
        {
            yield return FxCapture.Load();
            Kit();
            yield return FxCapture.Frames(9);
            FxCapture.Shot("smoke");
            Assert.Pass();
        }
    }
}
