using System;
using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 10 review shots: Vey Duskling's Shade Mark (hex) payoff, on the Colossus. Fast effects (the default here): the
    /// crescent doodle fully drawn on the band, the doodle in flight with its tapering light trail, the brand at the stamp
    /// on the boss's chest (ink blot, knocked-off crescents, rune circle open, the lilac x1.5 chip), the brand held on the
    /// boss after the cutscene with its pip arc and the HUD tag clear below it (the cracked glass faded out), and the
    /// brand pulsing on a later hit with the x1.5 chip and number to its right. Then the stamp in full mode. Shots wait on
    /// the cutscene timeline, not frame counts. Run with -testCategory Part10; PNGs p10_hex_* go to _run/fx/.
    /// </summary>
    [Category("Part10")]
    public class Part10Hex
    {
        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static IEnumerator Load(bool fast)
        {
            // team pick 0 in Dusk puts Vey in slot 4
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 1, 1, 1, 0 });
            if (!fast) CutsceneDirector.FastOverride = false;
            yield return FxCapture.Frames(30);
            Assert.AreEqual("hex", FxCapture.Game.Game.team[4].Sp.Kind, "Vey should be in slot 4");
        }

        static CineShot Shot => FxCapture.Game.Director.Cine.Shot;

        /// <summary>Waits (at most 6 s of frames) until <paramref name="ready"/> holds for the running shot, then saves a PNG.</summary>
        static IEnumerator ShotWhen(string name, Func<CineShot, bool> ready)
        {
            for (int n = 0; n < 360; n++)
            {
                var s = Shot;
                if (s != null && ready(s)) { FxCapture.Shot("p10_hex_" + name); yield break; }
                yield return null;
            }
            Assert.Fail("p10_hex_" + name + ": the shot never reached its moment");
        }

        [UnityTest]
        public IEnumerator FastPayoff()
        {
            yield return Load(true);
            yield return FxShowcase.Fire(4);
            // the hand line finishes its sweep at 0.46 and the body has filled by 0.52; the band shuts from 0.6
            yield return ShotWhen("draw", s => s.t >= 0.53f);
            // flight runs 0.62 to 0.9: at 0.8 the doodle is past half way with a string of fading copies behind it
            yield return ShotWhen("flight", s => !s.impacted && s.t >= 0.8f);
            // stamp: the brand snaps to size in 0.12 s and the rune circle is open by 0.13 s of the effect clock; the hit-stop
            // holds that clock a few frames, so wait a little longer on the timeline. The glass lines are mostly faded by then
            // (0.2 s fade from the stamp)
            yield return ShotWhen("brand", s => s.SinceImpact >= 0.18f);

            // the shot ends at 1.35; the brand stays on the boss for as long as g.hex is above 0
            for (int n = 0; n < 240 && Shot != null; n++) yield return null;
            yield return FxCapture.Frames(30);
            var fx = FxCapture.Game.Director;
            Assert.Greater(fx.G.hex, 0, "the boss should still be hexed");
            FxCapture.Shot("p10_hex_held");

            // a later hit on the boss: the brand pulses with a rune flash; the number carries the x1.5 chip
            fx.Boss.View.Hit(180, false, 4);
            fx.Numbers.BossHit(180, 4, false, fx.BossCentre);
            yield return FxCapture.Frames(5);
            FxCapture.Shot("p10_hex_hit");
            yield return FxCapture.Frames(40);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator FullStamp()
        {
            yield return Load(false);
            yield return FxShowcase.Fire(4);
            // full mode stretches the timeline after the hit (0.15 of it is 0.35 s), so 0.08 is about 0.19 s after the stamp
            yield return ShotWhen("full_brand", s => s.SinceImpact >= 0.08f);
            yield return FxCapture.Frames(120);
            Assert.Pass();
        }
    }
}
