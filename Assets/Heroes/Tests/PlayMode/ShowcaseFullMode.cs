using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Full-mode cutscenes (fast effects off, the default): the director holds the rules 0.9 s before the cine runs and
    /// 0.3 s after the hit, so a cast lasts about 2.4 s on the cutscene clock. Casts Vessa's nuke and Wren's ban and writes
    /// _run/fx/full-kind-tMS.png at fixed points of that clock, and checks the rules really were held. Run alone with
    /// -testCategory Showcase. FxCapture runs at a fixed 60 fps.
    /// </summary>
    [Category("Showcase")]
    public class ShowcaseFullMode
    {
        static readonly int[] ShotsMs = { 300, 900, 1500, 2000, 2300 };

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static float ShotClock(CutsceneDirector d) => d.Shot != null ? d.Shot.clock : 0;

        static IEnumerator Cast(string kind, int slot)
        {
            var hg = FxCapture.Game; var g = hg.Game; var d = hg.Director.Cine;
            Assert.AreEqual(kind, g.team[slot].Sp.Kind, "wrong hero in slot " + slot);
            yield return FxShowcase.Fire(slot);

            int n = 0;
            while (g.cine == null && n < 120) { n++; yield return null; }
            Assert.IsNotNull(g.cine, kind + ": the cast never started a cine");
            var k = g.cine; double gt0 = g.t;
            Assert.AreEqual(Data.Cine, k.T, 1e-9, kind + ": the cine ran before the hold caught it");
            Assert.IsTrue(d.Holding, kind + ": full mode should hold the rules");

            // one loop: through the boss-beat wait and hold A the rules must stand still; shots land on the cutscene clock
            double heldB = -1; int next = 0; n = 0;
            while (next < ShotsMs.Length && n < 900)
            {
                if (d.InLeadIn)
                {
                    Assert.AreEqual(Data.Cine, k.T, 1e-9, kind + ": the cine timer moved during the lead-in");
                    Assert.AreEqual(gt0, g.t, 1e-9, kind + ": g.t moved during the lead-in");
                }
                int ms = ShotsMs[next];
                if (ShotClock(d) >= ms / 1000f)
                {
                    FxCapture.Shot("full-" + kind + "-t" + ms);
                    if (ms == 1500) Assert.Less(k.T, Data.Cine, kind + ": the rules should run between the lead-in and the hit");
                    if (ms == 2000) { Assert.IsTrue(k.Hit, kind + ": the hit should have landed by 2.0 s"); heldB = k.T; }
                    next++;
                    continue;
                }
                n++; yield return null;
            }
            Assert.AreEqual(ShotsMs.Length, next, kind + ": the cutscene clock stopped before every shot was taken");

            // hold B ended by 2.1 s, then the cine finishes on the rules' own clock
            n = 0;
            while (g.cine == k && n < 300) { n++; yield return null; }
            Assert.AreNotSame(k, g.cine, kind + ": the cine never ended (stuck hold)");
            // at 2.0 s hold B is running, so the cine timer still sits at the hit (0.3); unheld it would read about 0.1
            Assert.Greater(heldB, Data.CineHit - 0.05, kind + ": hold B should keep the cine timer at the hit until 2.1 s");
            yield return FxCapture.Frames(60);
        }

        [UnityTest, Category("Quick")]
        public IEnumerator NukeAndBan()
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 1, 1, 1, 1 });
            CutsceneDirector.FastOverride = false;
            yield return FxCapture.Frames(30);
            yield return Cast("nuke", 0);
            Abil2Kit.PinOld(4);   // on the new set since 15 Dec; the old kind stays playable
            yield return Cast("ban", 4);
            Assert.Pass();
        }
    }
}
