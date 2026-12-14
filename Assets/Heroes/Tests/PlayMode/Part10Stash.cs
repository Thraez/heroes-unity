using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 10 review shots: Quill Marrow's Stash payoff (StashSig). Quill is Dusk pick 3, which Rules.NewGame clamps
    /// away, so the team loads Ione in the Dusk slot and the test puts Quill's name and ability on that hero (as
    /// ShowcaseKindsA does). Quill has no painted plates, so every shot shows the code-drawn effect on its own.
    /// Fast effects: the quill in flight to the boss, the ink circle closing round the chosen gem with the blot on the
    /// boss, the gem floating to the card, the gem held in its pocket, and the drop back once the test places the stash.
    /// Full effects: the circle at the same moment. The payoff runs on the effect clock after the hit, so the later shots
    /// count 60 fps frames from the impact rather than cutscene time. Run with -testCategory Part10; PNGs p10_stash_* go
    /// to _run/fx/.
    /// </summary>
    [Category("Part10")]
    public class Part10Stash
    {
        const int Slot = 4;

        static CutsceneDirector Cine => FxCapture.Game.Director.Cine;

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static IEnumerator Setup(bool fast)
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 1, 1, 1, 2 });
            if (!fast) CutsceneDirector.FastOverride = false;
            yield return FxCapture.Frames(30);
            var h = FxCapture.Game.Game.team[Slot]; var q = Data.Heroes[4][3];
            Assert.AreEqual("stash", q.Sp.Kind);
            h.Name = q.Name; h.Pick = 3; h.R = q.R; h.Sp = q.Sp.Clone();
        }

        static IEnumerator UntilT(float t)
        {
            int n = 0;
            while ((Cine.Shot == null || Cine.Shot.t < t) && n < 600) { n++; yield return null; }
            Assert.IsNotNull(Cine.Shot, "the stash shot ended before t " + t);
        }

        static IEnumerator UntilImpact()
        {
            int n = 0;
            while ((Cine.Shot == null || !Cine.Shot.impacted) && n < 600) { n++; yield return null; }
            Assert.IsNotNull(Cine.Shot, "the stash shot never reached its impact");
            Assert.IsTrue(Cine.Shot.special != null && Cine.Shot.special.Has("cell"), "no Dusk gem was stashed");
        }

        [UnityTest]
        public IEnumerator Fast()
        {
            yield return Setup(true);
            yield return FxShowcase.Fire(Slot);
            // the quill about two thirds of the way to the boss (released at 0.62, lands at 0.9), its ink trail behind it
            yield return UntilT(0.8f);
            FxCapture.Shot("p10_stash_quill");
            yield return UntilImpact();
            // 22 frames (0.37 s) after the hit, about 0.32 s on the effect clock after the hit-stop: the quill has dived
            // (0.14) and nearly closed the circle (0.2), and the ink blot on the boss is still at full size
            yield return FxCapture.Frames(22);
            FxCapture.Shot("p10_stash_circle");
            // 45 frames (0.75 s): the gem lifted at 0.42 + 0.1 and is about halfway along its 0.36 s flight to the card
            yield return FxCapture.Frames(23);
            FxCapture.Shot("p10_stash_flight");
            // 90 frames (1.5 s): landed at about 0.88, the pocket has opened and settled, STASHED has gone, the gem bobs
            yield return FxCapture.Frames(45);
            Assert.IsTrue(FxCapture.Game.Game.stash.HasValue, "the rules should hold the stash");
            FxCapture.Shot("p10_stash_held");
            // place the stash on the first plain cell the rules accept, then catch the gem halfway down (0.3 s drop)
            var g = FxCapture.Game.Game;
            bool placed = false;
            for (int n = 0; n < 300 && !placed; n++)
            {
                for (int k = 0; k < g.gems.Length && !placed; k++) placed = Rules.PlaceStash(g, (12 + k) % g.gems.Length);
                if (!placed) yield return null;
            }
            Assert.IsTrue(placed, "could not place the stash");
            yield return FxCapture.Frames(10);
            FxCapture.Shot("p10_stash_drop");
            yield return FxCapture.Frames(60);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Full()
        {
            // the full (fast effects off) cutscene: the payoff runs on the same effect clock after the hit
            yield return Setup(false);
            yield return FxShowcase.Fire(Slot);
            yield return UntilImpact();
            yield return FxCapture.Frames(22);
            FxCapture.Shot("p10_stash_full_circle");
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }
    }
}
