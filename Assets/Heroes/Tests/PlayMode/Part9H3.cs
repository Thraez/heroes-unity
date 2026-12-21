using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 9 track H3 review shots: Thorne Mossback's Bark Ward payoff on the fast timeline. Release (roots
    /// running along the ledge, the slab cut from the painted ring over the board), the slab near the boss with the
    /// painted ring closing in, the hit 0.13 s after impact, about 0.1 s of effect clock after the hit-stop (the wedge and
    /// bark pieces on the boss, ring slammed, Thorne's ward locked), every card locked with the whole painted ring (arch included) at the peak of its pulse, and the after frame once the shot has ended. Run with -testCategory Part9;
    /// PNGs p9_h3_* go to _run/fx/, and the full-length ones as cut8_thorne-mossback_hit_*.
    /// </summary>
    [Category("Part9")]
    public class Part9H3
    {
        const int Slot = 2;

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static IEnumerator Cast(bool fast = true)
        {
            var team = new[] { 1, 1, 1, 1, 1 };   // pick 1 of Grove is Thorne, in the middle so the stagger runs both ways
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: team);
            CutsceneDirector.FastOverride = fast;
            yield return FxCapture.Frames(30);
            FxCapture.Game.Game.team[Slot].Sp = AbilitySets.VariantOf("Thorne Mossback", "shield").sp.Clone();   // a Lab ability since 21 Dec
            Assert.AreEqual("shield", FxCapture.Game.Game.team[Slot].Sp.Kind, "Thorne should be in slot " + Slot);
            yield return FxShowcase.Fire(Slot);
        }

        static IEnumerator Until(float t)
        {
            var d = FxCapture.Game.Director.Cine;
            int n = 0;
            while ((d.Shot == null || d.Shot.t < t) && n < 600) { n++; yield return null; }
            Assert.IsNotNull(d.Shot, "the cutscene ended before t " + t);
        }

        [UnityTest]
        public IEnumerator BarkWardHitShots()
        {
            yield return Cast(fast: false);
            yield return Abil2Kit.HitShots("thorne-mossback");
        }

        [UnityTest]
        public IEnumerator BarkWard()
        {
            yield return Cast();
            yield return Until(0.76f); FxCapture.Shot("p9_h3_release");
            yield return Until(0.86f); FxCapture.Shot("p9_h3_slab");
            yield return Until(1.03f); FxCapture.Shot("p9_h3_hit");
            // 1.06: the whole plate pulse is at its peak (last lock 0.96, rising for 0.1 s of its 0.25 s)
            yield return Until(1.06f); FxCapture.Shot("p9_h3_locked");
            var d = FxCapture.Game.Director.Cine;
            int n = 0;
            while (d.Shot != null && n < 300) { n++; yield return null; }
            yield return FxCapture.Frames(4);
            FxCapture.Shot("p9_h3_after");
            Assert.Pass();
        }
    }
}
