using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 9 H1 review shots: Vessa Coalheart's Kiln Burst payoff on the fast cutscene. The bolt with its heat sleeve and
    /// ember trail, the painted fireburst slammed over the boss (held by the hit-stop), the burst at full size, shards
    /// the boss lit orange (p9_h1_lit), the embers falling and cooling, and the same burst with no painted plate (a Lab preview
    /// with the art taken away). Run with -testCategory Part9; PNGs p9_h1_* go to _run/fx/. FxCapture runs at 60 fps.
    /// </summary>
    [Category("Part9")]
    public class Part9H1
    {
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
            Assert.AreEqual("nuke", g.team[0].Sp.Kind, "Vessa should be in slot 0");
            yield return FxShowcase.Fire(0);
            yield return UntilT(0.78f);
            FxCapture.Shot("p9_h1_bolt");
            yield return UntilImpact();
            // impact frame is 2 frames; the hit-stop then holds the plate at its slam size. Effect clock after the 3-frame
            // hit-stop: slam 1 frame, burst 7 (shockwave radius 293), shards 27 (0.45 s: still hot, the plate nearly gone,
            // most of them 150 to 260 px out). The boss lit orange comes on 0.3 s after
            // the hit and holds 0.5 s; at 36 frames (0.55 s) the plate (0.5 s) is gone and the orange is at full
            // strength. At 63 frames (1.0 s) every shard is in its last 0.5 s, dark coal with a glowing edge, most of
            // them fallen below the boss feet; the orange is fading (about 45% left).
            yield return Shots("p9_h1_", (4, "slam"), (10, "burst"), (30, "shards"), (36, "lit"), (63, "cool"));
            yield return FxCapture.Frames(90);

            // no painted plate: the code-drawn burst alone (heroes with this kind and no art)
            Assert.IsTrue(Cine.Preview("nuke"), "nuke preview did not start");
            Cine.Shot.art = null;
            yield return UntilImpact();
            yield return Shots("p9_h1_noplate_", (10, "burst"), (30, "shards"));
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }
    }
}
