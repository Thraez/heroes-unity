using System;
using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.Presentation.Abilities;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 10 review shots: Garro Sunhammer's Sunforge (forge) payoff, on the Colossus. Run with -testCategory Part10;
    /// PNGs p10_forge_* go to _run/fx/. Frames are fixed at 60 fps, and every payoff piece runs on real time, so a frame
    /// count after the impact is an exact age.
    /// p10_forge_drop (full): the sun-disc hammer halfway down its drop over the board, the smear above it, the frame glowing,
    /// short orange spark streaks falling and none below the frame line.
    /// p10_forge_strike (full, impact + 5 frames): the clang and star on the frame, the gold to orange sun rays at full
    /// length, the shock dome opening; the hammer has faded out (0.06 s) so no head shows.
    /// p10_forge_dome (full, impact + 14 frames): the dome near the board top, the heat running round the frame in white-gold.
    /// p10_forge_match (Rush): a match during the forge Rush: an orange glow, a star and sparks on every cleared cell over
    /// the shared match rings, the rim flared gold with its pale inner line and orange outer band.
    /// p10_forge_quench (Rush over + 18 frames): the dark rim fading, big pale steam puffs halfway up their rise, last
    /// sparks at the corners.
    /// p10_forge_fast_strike (fast effects, impact + 6 frames): the same strike in the short version.
    /// </summary>
    [Category("Part10")]
    public class Part10Forge
    {
        const int Slot = 3, Pick = 2;   // Garro Sunhammer, Sun pick 2

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static IEnumerator Load(bool fast)
        {
            var team = new[] { 1, 1, 1, 1, 1 }; team[Slot] = Pick;
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: team);
            CutsceneDirector.FastOverride = fast;
            yield return FxCapture.Frames(30);
            Assert.AreEqual("forge", FxCapture.Game.Game.team[Slot].Sp.Kind, "Garro should be in slot 3");
        }

        static CineShot Shot => FxCapture.Game.Director.Cine != null ? FxCapture.Game.Director.Cine.Shot : null;

        static IEnumerator Until(Func<bool> ok, string what, int max = 1200)
        {
            for (int i = 0; i < max; i++) { if (ok()) yield break; yield return null; }
            Assert.Fail("never reached: " + what);
        }

        /// <summary>Waits for the impact, then <paramref name="frames"/> more frames.</summary>
        static IEnumerator AfterImpact(int frames)
        {
            yield return Until(() => Shot != null && Shot.impacted, "the impact");
            yield return FxCapture.Frames(frames);
        }

        /// <summary>Makes the first legal swap on the board. Returns false when none was found.</summary>
        static bool AnySwap(Game g)
        {
            for (int a = 0; a < g.gems.Length; a++)
            {
                if (a % 5 < 4 && Rules.SwapGems(g, a, a + 1)) return true;
                if (a + 5 < g.gems.Length && Rules.SwapGems(g, a, a + 5)) return true;
            }
            return false;
        }

        [UnityTest]
        public IEnumerator Sunforge()
        {
            yield return Load(false);
            var g = FxCapture.Game.Game;
            yield return FxShowcase.Fire(Slot);
            // story t 0.84 is two thirds of the way down the InCubic drop (0.66 to 0.9): the hammer is over the lower board
            yield return Until(() => Shot != null && !Shot.impacted && Shot.t >= 0.84f, "the drop");
            FxCapture.Shot("p10_forge_drop");
            yield return AfterImpact(5); FxCapture.Shot("p10_forge_strike");
            yield return FxCapture.Frames(9); FxCapture.Shot("p10_forge_dome");
            Assert.IsTrue(ForgeSig.RimShowing, "the hot rim should start at the impact");

            // a match during the forge Rush, once the cutscene is over and the board is free
            yield return Until(() => g.cine == null && g.rush > 0 && Rules.CanSwap(g), "a free board during Rush");
            yield return FxCapture.Frames(20);
            yield return Until(() => Rules.CanSwap(g), "a free board for the swap");
            Assert.IsTrue(AnySwap(g), "no legal swap on the board");
            yield return Until(() => g.res == null || g.res.Chain >= 1, "the match step");
            // the star and glow peak early, the sparks are spread out by then
            yield return FxCapture.Frames(5); FxCapture.Shot("p10_forge_match");

            yield return Until(() => g.rush <= 0, "the end of Rush");
            // 0.3 s in: the puffs are at full alpha and about 115 px up their 150 px rise
            yield return FxCapture.Frames(18); FxCapture.Shot("p10_forge_quench");
            yield return FxCapture.Frames(60);
            Assert.IsFalse(ForgeSig.RimShowing, "the rim should be gone after Rush ends");
        }

        [UnityTest]
        public IEnumerator SunforgeFast()
        {
            yield return Load(true);
            yield return FxShowcase.Fire(Slot);
            yield return AfterImpact(6); FxCapture.Shot("p10_forge_fast_strike");
            yield return FxCapture.Frames(60);
            Assert.Pass();
        }
    }
}
