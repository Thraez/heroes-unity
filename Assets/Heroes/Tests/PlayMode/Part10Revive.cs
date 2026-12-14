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
    /// impact (FxCapture runs at 60 fps; the tier 1 hit-stop holds the first 2). Run with -testCategory Part10; PNGs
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
            // 0.64: the start of the lift, the lantern fully faded in (0.6 to 0.64) and most of the way up over Brann's card
            // (centre about y 680, foot just above the name), its additive halo lit
            yield return At(0.64f, "p10_revive_lift");
            // 0.76: the sweep half way (eased), the beam's foot and the light band over the middle card (x 540, Thorne),
            // which catches on this frame
            yield return At(0.76f, "p10_revive_sweep");
            // 0.875: Wren (x 940) caught at about 0.84, Thorne (x 540) at 0.76. Both coal glows are between pulses at about
            // 0.6 and 0.47 alpha (the 6 Hz pulse swings 0.8 down to 0.32, so no frame has both at a peak), Thorne's sparks
            // risen, Wren's just thrown; both coals flared under the glow, the beam still on near Wren
            yield return At(0.875f, "p10_revive_catch");
            yield return UntilImpact();
            // 22 frames (about 0.33 s of the effect clock after the 2 hit-stop frames): both glow columns at full height
            // (they grow in 0.25 s, the second 0.05 s later), embers streaming up, the amber edge glow on the living cards
            // 40 frames (about 0.63 s): columns still holding (they fade from 0.75 s), embers risen 300 px and more, the
            // heal glow near full, the heal motes risen, heal numbers on the living
            yield return Shots((22, "p10_revive_column"), (40, "p10_revive_rise"));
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
            yield return Shots((22, "p10_revive_fast_column"));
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
            yield return Shots((22, "p10_revive_alone"));
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }
    }
}
