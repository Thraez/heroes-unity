using System.Collections;
using NUnit.Framework;
using Heroes.Presentation;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 9 track H5 review shots: Wren Gloamweaver's Eclipse payoff (ban). Fast strip on the Colossus: the warning
    /// rings on the gems about to be banned, the moon covering the corona over a darkened boss panel, the hit (crescent
    /// cut, diamond ring, painted plate), the moths in flight, and the settled result (veiled gems with perched moths, the
    /// lit ban tag, the ribbon). Then the result in full mode, and the hit with the painted plate taken away to show the
    /// code-drawn effect on its own. Run with -testCategory Part9; PNGs p9_h5_* go to _run/fx/.
    /// </summary>
    [Category("Part9")]
    public class Part9H5
    {
        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static IEnumerator Load()
        {
            // team pick 1 in every colour puts Wren in the Dusk slot (4)
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 1, 1, 1, 1 });
            yield return FxCapture.Frames(30);
        }

        [UnityTest]
        public IEnumerator FastStrip()
        {
            yield return Load();
            Assert.AreEqual("ban", FxCapture.Game.Game.team[4].Sp.Kind, "Wren should be in slot 4");
            yield return FxShowcase.Fire(4);
            int frame = 0;
            var at = new[] { (44, "mark"), (51, "eclipse"), (56, "cut"), (61, "moths"), (70, "veil") };
            foreach (var (f, name) in at)
            {
                while (frame < f) { yield return null; frame++; }
                FxCapture.Shot("p9_h5_" + name);
            }
            yield return FxCapture.Frames(40);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator FullResult()
        {
            yield return Load();
            CutsceneDirector.FastOverride = false;
            yield return FxCapture.Frames(2);
            var d = FxCapture.Game.Director.Cine;
            yield return FxShowcase.Fire(4);
            int n = 0;
            bool eclipse = false;
            while (n < 600)
            {
                float clock = d.Shot != null ? d.Shot.clock : 0;
                if (!eclipse && clock >= 1.7f) { FxCapture.Shot("p9_h5_full_eclipse"); eclipse = true; }
                if (clock >= 2.3f) { FxCapture.Shot("p9_h5_full_veil"); break; }
                n++; yield return null;
            }
            Assert.Less(n, 600, "the full-mode cutscene clock never reached 2.3 s");
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator NoPlate()
        {
            yield return Load();
            var d = FxCapture.Game.Director.Cine;
            yield return FxShowcase.Fire(4);
            int frame = 0;
            while (frame < 56)
            {
                if (d.Shot != null) d.Shot.art = null;   // as for a hero with no painted plates: the code-drawn payoff alone
                yield return null; frame++;
            }
            FxCapture.Shot("p9_h5_noplate_cut");
            while (frame < 70) { yield return null; frame++; }
            FxCapture.Shot("p9_h5_noplate_veil");
            yield return FxCapture.Frames(40);
            Assert.Pass();
        }
    }
}
