using System.Collections;
using Heroes.Presentation.Abilities;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 9 H4 review shots: Sola Brightstep's Quickstep (frenzy) payoff in fast mode, the short version. Run with
    /// -testCategory Part9; PNGs p9_h4_* go to _run/fx/.
    /// p9_h4_rays: the sun burst from her card at full length, ribbons crossing the board.
    /// p9_h4_hit: the painted clock slammed over the board, ribbons on the board edge, the glint wave, the frozen boss.
    /// p9_h4_rim: Rush running, the gold rim part unwound with its head star, spent hour marks, motes rising.
    /// p9_h4_rim_late: 0.75 s of Rush left, the whole rim coral at full alpha, the line at the top of its width pulse.
    /// p9_h4_end: the end beat as Rush runs out: the rim flares gold and opens out, a gold ring, rays from the corners.
    /// p9_h4_noart_hit: the same hit with no painted plates (a hero with no art), code shapes only.
    /// </summary>
    [Category("Part9")]
    public class Part9H4
    {
        const int Slot = 3, Pick = 1;   // Sola Brightstep, Sun pick 1

        static int[] Team() { var t = new[] { 1, 1, 1, 1, 1 }; t[Slot] = Pick; return t; }

        static IEnumerator Load()
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: Team());
            yield return FxCapture.Frames(30);
            Assert.AreEqual("frenzy", FxCapture.Game.Game.team[Slot].Sp.Kind);
        }

        static IEnumerator Until(System.Func<bool> ok, int max = 900)
        {
            for (int i = 0; i < max && !ok(); i++) yield return null;
        }

        [UnityTest]
        public IEnumerator Quickstep()
        {
            yield return Load();
            var g = FxCapture.Game.Game;
            yield return FxShowcase.Fire(Slot);
            yield return FxCapture.Frames(46); FxCapture.Shot("p9_h4_rays");
            yield return FxCapture.Frames(18); FxCapture.Shot("p9_h4_hit");
            Assert.IsTrue(FrenzySig.RimShowing, "the Rush rim should start at the hit");
            yield return Until(() => g.cine == null && g.rush > 0 && g.rush <= 4.2);
            FxCapture.Shot("p9_h4_rim");
            // 0.75 s left: the coral warning is on and its 4 Hz width pulse is at a peak (3 whole pulses since 1.5 s)
            yield return Until(() => g.rush <= 0.75);
            FxCapture.Shot("p9_h4_rim_late");
            yield return Until(() => g.rush <= 0);
            yield return FxCapture.Frames(6); FxCapture.Shot("p9_h4_end");
            yield return FxCapture.Frames(40);
            Assert.IsFalse(FrenzySig.RimShowing, "the Rush rim should be gone after Rush ends");
        }

        [UnityTest]
        public IEnumerator QuickstepNoArt()
        {
            yield return Load();
            // a name with no art library entry, so the shot has no painted plates and the code shapes must carry it
            FxCapture.Game.Game.team[Slot].Name = "Stand In";
            yield return FxShowcase.Fire(Slot);
            yield return FxCapture.Frames(64); FxCapture.Shot("p9_h4_noart_hit");
        }
    }
}
