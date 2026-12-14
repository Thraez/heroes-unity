using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 10 review shots: Brann Ashward's Rekindle (revive) payoff. Two heroes (slots 2 and 4) are put down and the
    /// rest at half health before the cast, so there are coals to catch and columns to rise, and heal numbers on the
    /// living. Pre-hit shots wait on the cutscene timeline (Shot.t, 0.9 is the hit), post-hit shots count frames from the
    /// impact (FxCapture runs at 60 fps; the hit-stop holds the first few). Run with -testCategory Part10; PNGs
    /// p10_revive_* go to _run/fx/.
    /// </summary>
    [Category("Part10")]
    public class Part10Revive
    {
        const int Slot = 0, Pick = 2;   // Ember column, pick 2 is Brann Ashward
        static CutsceneDirector Cine => FxCapture.Game.Director.Cine;

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static IEnumerator Setup(bool fast, bool anyDown = true)
        {
            var team = new[] { 1, 1, 1, 1, 1 }; team[Slot] = Pick;
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: team);
            if (!fast) CutsceneDirector.FastOverride = false;
            var g = FxCapture.Game.Game;
            Assert.AreEqual("revive", g.team[Slot].Sp.Kind, "Brann is not in slot " + Slot);
            foreach (var h in g.team) h.Hp = System.Math.Round(h.Max * 0.5);
            if (anyDown) { g.team[2].Hp = 0; g.team[4].Hp = 0; }
            yield return FxCapture.Frames(30);
        }

        static IEnumerator At(float t, string name)
        {
            int n = 0;
            while ((Cine.Shot == null || Cine.Shot.t < t) && n < 600) { n++; yield return null; }
            Assert.IsNotNull(Cine.Shot, "the cutscene ended before " + name);
            FxCapture.Shot(name);
        }

        static IEnumerator UntilImpact()
        {
            int n = 0;
            while ((Cine.Shot == null || !Cine.Shot.impacted) && n < 600) { n++; yield return null; }
            Assert.IsNotNull(Cine.Shot, "the revive shot never reached its impact");
        }

        static IEnumerator Shots(params (int frame, string name)[] at)
        {
            int f = 0;
            foreach (var (frame, name) in at)
            {
                while (f < frame) { f++; yield return null; }
                FxCapture.Shot(name);
            }
        }

        [UnityTest]
        public IEnumerator Full()
        {
            yield return Setup(false);
            yield return FxShowcase.Fire(Slot);
            // 0.74: the band has nearly closed, the lantern is lifted over Brann's card (y about 660 to 870), its beam and
            // the light band sit between cards 1 and 2 (x about 420), the coals on cards 2 and 4 still dim red
            yield return At(0.74f, "p10_revive_sweep");
            // 0.87: the light has passed both fallen cards (card 2 at about 0.76, card 4 at about 0.83), both coals flared orange with gold cracks
            yield return At(0.87f, "p10_revive_catch");
            yield return UntilImpact();
            // 14 frames: the columns on cards 2 and 4 at full height (they grow in 0.14 s, the second 0.05 s later), the
            // figures dark in the flames, embers streaming up, the amber edge glow on the three living cards
            // 28 frames: the figures risen and caught to glowing ember, the heal glow still full, heal numbers on the living
            yield return Shots((14, "p10_revive_column"), (28, "p10_revive_rise"));
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Fast()
        {
            // the short Fast effects cutscene: the same payoff on the same timeline
            yield return Setup(true);
            yield return FxShowcase.Fire(Slot);
            yield return UntilImpact();
            yield return Shots((14, "p10_revive_fast_column"));
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator NobodyDown()
        {
            // no one to raise: the column rises on Brann's own card (smaller), the others get the heal glow
            yield return Setup(true, anyDown: false);
            yield return FxShowcase.Fire(Slot);
            yield return UntilImpact();
            yield return Shots((14, "p10_revive_alone"));
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }
    }
}
