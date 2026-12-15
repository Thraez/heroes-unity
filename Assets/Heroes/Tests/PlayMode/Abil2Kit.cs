using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Shared steps of the Abilities2 capture tests (the second set of ability kinds, docs/abilities-new.md).
    /// Each test pins its kind on a copy of the hero's ability, so it passes whether or not the hero's data asset has
    /// been switched to the new kind yet. PNGs ab2_* go to _run/fx/. FxCapture runs at 60 fps.
    /// </summary>
    public static class Abil2Kit
    {
        public static CutsceneDirector Cine => FxCapture.Game.Director.Cine;

        /// <summary>Loads a fight, pins <paramref name="kind"/> (and, when given, pow) on the hero in <paramref name="slot"/> and sets the cutscene mode.</summary>
        public static IEnumerator Setup(string kind, int slot, int[] team, bool fast, int seed = 11, double pow = double.NaN, string lab = "tapfire")
        {
            yield return FxCapture.Load(seed: seed, boss: 0, lab: lab, team: team);
            CutsceneDirector.FastOverride = fast;
            Pin(slot, kind, pow);
            yield return FxCapture.Frames(30);
        }

        /// <summary>Gives the hero in a slot its own copy of its ability with this kind, leaving the shared data alone.</summary>
        public static void Pin(int slot, string kind, double pow = double.NaN)
        {
            var h = FxCapture.Game.Game.team[slot];
            h.Sp = h.Sp.Clone(); h.Sp.Kind = kind;
            if (!double.IsNaN(pow)) h.Sp.Pow = pow;
        }

        public static IEnumerator UntilT(float t)
        {
            int n = 0;
            while ((Cine.Shot == null || Cine.Shot.t < t) && n < 900) { n++; yield return null; }
            Assert.IsNotNull(Cine.Shot, "the shot ended before t " + t);
        }

        public static IEnumerator UntilImpact()
        {
            int n = 0;
            while ((Cine.Shot == null || !Cine.Shot.impacted) && n < 900) { n++; yield return null; }
            Assert.IsNotNull(Cine.Shot, "the shot never reached its impact");
        }

        /// <summary>After a full-length cast: the attack from its prop to the boss and after, at fixed story times, as
        /// cut8_slug_hit_045 and so on. The 0.90 shot waits for the hit itself and the one-frame impact flash to pass.</summary>
        public static IEnumerator HitShots(string slug)
        {
            Assert.AreEqual(false, CutsceneDirector.FastOverride, "these shots are for the full-length cutscene");
            foreach (int at in new[] { 45, 60, 76, 90, 105 })
            {
                yield return UntilT(at / 100f);
                Assert.IsTrue(Cine.Shot.full, slug + ": not the full-length cutscene");
                if (at == 90) { yield return UntilImpact(); yield return FxCapture.Frames(3); }
                FxCapture.Shot("cut8_" + slug + "_hit_" + at.ToString("000"));
            }
        }

        /// <summary>Frames counted from the frame this is called on (the impact frame, when called right after UntilImpact).</summary>
        public static IEnumerator Shots(params (int frame, string name)[] at)
        {
            int f = 0;
            foreach (var (frame, name) in at)
            {
                while (f < frame) { f++; yield return null; }
                FxCapture.Shot(name);
            }
        }
    }
}
