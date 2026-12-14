using System;
using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 10 review shots: Ione Duskward's Night Cut payoff (lastx) on the Colossus. The team's health is set before she
    /// fires, since the size and number of cuts follow the share of health lost (miss). Fast effects (FxCapture.Load's
    /// default): at 45% health (miss 0.55, two cuts) the dusk and the silver crescents lying still just before the hit, the
    /// cuts open with violet light, and the light closing with the number readable; at full health (one cut, the smallest)
    /// and at 10% health (three cuts, the biggest) the open frame. Then the open frame in full mode at 45% health.
    /// Shots wait on the cutscene timeline, not frame counts. Run with -testCategory Part10; PNGs p10_lastx_* go to _run/fx/.
    /// </summary>
    [Category("Part10")]
    public class Part10Lastx
    {
        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static CineShot Shot => FxCapture.Game.Director.Cine.Shot;

        static IEnumerator Load(bool fast, double health)
        {
            // team pick 2 in Dusk puts Ione in slot 4
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 1, 1, 1, 2 });
            if (!fast) CutsceneDirector.FastOverride = false;
            yield return FxCapture.Frames(30);
            var g = FxCapture.Game.Game;
            Assert.AreEqual("lastx", g.team[4].Sp.Kind, "Ione should be in slot 4");
            // nobody downed, so miss is exactly 1 - health
            foreach (var h in g.team) h.Hp = Math.Max(1, h.Max * health);
            yield return FxCapture.Frames(2);
        }

        /// <summary>Waits (at most 6 s of frames) until <paramref name="ready"/> holds for the running lastx shot, then saves a PNG.</summary>
        static IEnumerator ShotWhen(string name, Func<CineShot, bool> ready)
        {
            for (int n = 0; n < 360; n++)
            {
                var s = Shot;
                if (s != null && s.kind == "lastx" && ready(s)) { FxCapture.Shot("p10_lastx_" + name); yield break; }
                yield return null;
            }
            Assert.Fail("p10_lastx_" + name + ": the shot never reached its moment");
        }

        // The impact frame covers the screen for up to 4 frames and the cut takes 0.07 to open, so at 0.12 after the hit
        // every cut is fully open and the rays (0.08 to grow, up to 0.04 late) are at full length; they fade from 0.18.
        static bool Open(CineShot s) => s.impacted && s.SinceImpact >= 0.12f;

        [UnityTest]
        public IEnumerator Hurt()
        {
            yield return Load(true, 0.45);
            yield return FxShowcase.Fire(4);
            // both cuts are drawn by 0.66 + 0.05 + 0.08 = 0.79; 0.84 is inside the still beat (the hit is at 0.9), with a
            // few frames of margin so the shot cannot be skipped
            yield return ShotWhen("still", s => !s.impacted && s.t >= 0.84f);
            yield return ShotWhen("open", Open);
            // closing (closeAt 0.22 to 0.42): the light at about 84% of its height, the rays about a third, the dusk
            // lifting, the big number up; before the end fade starts at timeline 1.26 (0.36 after the hit)
            yield return ShotWhen("settle", s => s.impacted && s.SinceImpact >= 0.34f);
            yield return FxCapture.Frames(60);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator FullHealth()
        {
            yield return Load(true, 1.0);
            yield return FxShowcase.Fire(4);
            yield return ShotWhen("fullhp_open", Open);
            yield return FxCapture.Frames(60);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator NearDeath()
        {
            yield return Load(true, 0.1);
            yield return FxShowcase.Fire(4);
            yield return ShotWhen("neardeath_open", Open);
            yield return FxCapture.Frames(60);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator FullMode()
        {
            yield return Load(false, 0.45);
            yield return FxShowcase.Fire(4);
            yield return ShotWhen("full_open", Open);
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }
    }
}
