using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 9 H1 review shots: Vessa Coalheart's Kiln Burst payoff on the fast cutscene. The bolt with its heat sleeve and
    /// coal trail, the hooked contact mark over the painted fireburst (held by the hit-stop), the burst at full size, the
    /// heavy coals dropping (p9_h1_shards), the boss lit orange (p9_h1_lit), and the smoke thinning (p9_h1_cool).
    /// KilnBurstFull takes the full-length cutscene from the wind-up to the result (cut8_vessa-coalheart_hit_*). Run with -testCategory Part9; PNGs p9_h1_* go to _run/fx/. FxCapture runs at 60 fps.
    /// </summary>
    [Category("Part9")]
    public class Part9H1
    {
        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static CutsceneDirector Cine => FxCapture.Game.Director.Cine;

        static IEnumerator UntilT(float t)
        {
            int n = 0;
            while ((Cine.Shot == null || Cine.Shot.t < t) && n < 600) { n++; yield return null; }
        }

        static IEnumerator UntilImpact()
        {
            int n = 0;
            while ((Cine.Shot == null || !Cine.Shot.impacted) && n < 600) { n++; yield return null; }
            Assert.IsNotNull(Cine.Shot, "the nuke shot never reached its impact");
        }

        /// <summary>Frames since the impact (the shot may end on the fast clock while its payoff plays on).</summary>
        static IEnumerator Shots(string prefix, params (int frame, string name)[] at)
        {
            int f = 0;
            foreach (var (frame, name) in at)
            {
                while (f < frame) { f++; yield return null; }
                FxCapture.Shot(prefix + name);
            }
        }

        [UnityTest]
        public IEnumerator KilnBurst()
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 1, 1, 1, 1 });
            yield return FxCapture.Frames(30);
            var g = FxCapture.Game.Game;
            g.team[0].Sp = AbilitySets.VariantOf("Vessa Coalheart", "nuke").sp.Clone();   // a Lab ability since 21 Dec
            Assert.AreEqual("nuke", g.team[0].Sp.Kind, "Vessa should be in slot 0");
            yield return FxShowcase.Fire(0);
            yield return UntilT(0.78f);
            FxCapture.Shot("p9_h1_bolt");
            yield return UntilImpact();
            // the hit-stop (3 frames) holds the plate at its slam size with the contact mark over it. Effect clock after it:
            // slam 1 frame, burst 7 (shockwave radius 293), shards 27 (0.45 s: the mark is gone and the heavy coals are on
            // their way down). The boss lit orange comes on 0.3 s after the hit and holds 0.5 s; at 36 frames (0.55 s) the
            // plate (0.5 s) is gone and the orange is at full strength. At 63 frames (1.0 s) the coals are down, the smoke is
            // thin and the orange is fading (about 45% left).
            yield return Shots("p9_h1_", (4, "slam"), (10, "burst"), (30, "shards"), (36, "lit"), (63, "cool"));
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator KilnBurstFull()
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 1, 1, 1, 1 });
            CutsceneDirector.FastOverride = false;
            yield return FxCapture.Frames(30);
            FxCapture.Game.Game.team[0].Sp = AbilitySets.VariantOf("Vessa Coalheart", "nuke").sp.Clone();
            Assert.AreEqual("nuke", FxCapture.Game.Game.team[0].Sp.Kind, "Vessa should be in slot 0");
            yield return FxShowcase.Fire(0);
            yield return Abil2Kit.HitShots("vessa-coalheart");
        }
    }
}
