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
    /// ShowcaseCutin does). Quill has no painted plates, so every shot shows the code-drawn effect on its own.
    /// Fast effects: the quill in flight over the board, the ink circle closing round the chosen gem, the gem on its arc
    /// to the pocket (lift), the gem landed in the pocket beside Quill's card (pocket), the gem held there (held), and the
    /// drop back once the test places the stash. Full effects: the circle at the same moment. The payoff runs on the
    /// effect clock after the hit, so the later shots count 60 fps frames from the impact rather than cutscene time; the
    /// hit-stop holds that clock for about 3 frames, so effect time is about frames / 60 - 0.05. The circle closes at
    /// 0.40 s on that clock (dive 0.14 + draw 0.2 + flare 0.06), which is frame 27. Run with -testCategory Part10; PNGs
    /// p10_stash_* go to _run/fx/.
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
            var h = FxCapture.Game.Game.team[Slot]; var q = Data.Heroes[4][3]; var sp = Data.FormerOf(q.Name).Sp;   // Stash, his ability before Reread, still a choice in the Lab
            Assert.AreEqual("stash", sp.Kind);
            h.Name = q.Name; h.Pick = 3; h.R = q.R; h.Sp = sp.Clone(); Abil2Kit.RefreshRow();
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
            // the quill about two thirds of the way from the card to its wait point over the board (released at 0.62, there
            // at 0.9), its ink trail behind it
            yield return UntilT(0.8f);
            FxCapture.Shot("p10_stash_quill");
            yield return UntilImpact();
            // 22 frames (0.37 s) after the hit, about 0.32 s on the effect clock: the quill has dived (0.14) and nearly
            // closed the circle (0.2)
            yield return FxCapture.Frames(22);
            FxCapture.Shot("p10_stash_circle");
            // circle + 0.25 s (frame 27 + 15 = 42, effect 0.65): the gem a little past halfway along its 0.45 s arc to the
            // pocket, at about 0.8 of its board size; the quill just above the pocket starting its dip; the cell dimmed in
            // its dashed ring; the pocket open
            yield return FxCapture.Frames(20);
            FxCapture.Shot("p10_stash_lift");
            // circle + 0.6 s (frame 63, effect 1.0): the gem landed at 0.85 and sits in the pocket at 0.6 size, the squash
            // nearly settled, the quill faded at 0.9, STASHED rising over the pocket, the dashed ring still up
            yield return FxCapture.Frames(21);
            FxCapture.Shot("p10_stash_pocket");
            // circle + 1.5 s (frame 117, effect 1.9): the gem bobs in its violet glow in the pocket; the cell mark has gone
            yield return FxCapture.Frames(54);
            Assert.IsTrue(FxCapture.Game.Game.stash.HasValue, "the rules should hold the stash");
            FxCapture.Shot("p10_stash_held");
            // place the stash on the first plain cell the rules accept
            var g = FxCapture.Game.Game;
            bool placed = false;
            for (int n = 0; n < 300 && !placed; n++)
            {
                for (int k = 0; k < g.gems.Length && !placed; k++) placed = Rules.PlaceStash(g, (12 + k) % g.gems.Length);
                if (!placed) yield return null;
            }
            Assert.IsTrue(placed, "could not place the stash");
            // place + 0.15 s (9 frames): the gem about 40% down its 0.35 s arc into the cell, the pocket half closed
            yield return FxCapture.Frames(9);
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
