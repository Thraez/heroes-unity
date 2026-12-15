using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Helpers the capture tests share: fire a hero's ability, shoot a cutscene strip, shoot a boss attack. No tests here.
    /// Frames are fixed at 60 fps (FxCapture), so a frame count is an exact time.
    /// </summary>
    public static class FxShowcase
    {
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

        static bool TryAnySwap(HeroesGame hg)
        {
            for (int a = 0; a < 25; a++)
            {
                if (a % 5 < 4 && hg.TrySwap(a, a + 1)) return true;
                if (a < 20 && hg.TrySwap(a, a + 5)) return true;
            }
            return false;
        }

        /// <summary>Plans an attack of <paramref name="kind"/> for after the next move, makes a move and captures the attack: the lock, then the given frames
        /// after it starts (seven of them when none are given; pass one to three).</summary>
        public static IEnumerator BossAttack(string prefix, string kind, params int[] frames)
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
            foreach (int f in frames.Length > 0 ? frames : new[] { 6, 13, 18, 21, 24, 30, 45 })
            {
                while (frame < f) { yield return null; frame++; }
                FxCapture.Shot(prefix + "_f" + f.ToString("00"));
            }
        }
    }
}
