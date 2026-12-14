using System;
using System.Collections;
using NUnit.Framework;
using Heroes.Presentation;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 9 track H5 review shots: Wren Gloamweaver's Eclipse payoff (ban), on the Colossus. Fast mode: the warning
    /// rings on the gems about to be banned, the moon covering the corona over the darkened boss panel, the hit (crescent
    /// cut, diamond ring, painted plate), the moths in flight, and the settled result (veiled gems with perched moths, the
    /// lit ban tag, the ribbon). Then the eclipse and the result in full mode, and the hit and result with the painted
    /// plate taken away to show the code-drawn effect on its own. Shots wait on the cutscene timeline, not frame counts.
    /// Run with -testCategory Part9; PNGs p9_h5_* go to _run/fx/.
    /// </summary>
    [Category("Part9")]
    public class Part9H5
    {
        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static IEnumerator Load(bool fast)
        {
            // team pick 1 in every colour puts Wren in the Dusk slot (4)
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 1, 1, 1, 1 });
            if (!fast) CutsceneDirector.FastOverride = false;
            yield return FxCapture.Frames(30);
            Assert.AreEqual("ban", FxCapture.Game.Game.team[4].Sp.Kind, "Wren should be in slot 4");
        }

        static CineShot Shot => FxCapture.Game.Director.Cine.Shot;

        /// <summary>Waits (at most 6 s of frames) until <paramref name="ready"/> holds for the running shot, then saves a PNG.</summary>
        static IEnumerator ShotWhen(string name, Func<CineShot, bool> ready, Action<CineShot> each = null)
        {
            for (int n = 0; n < 360; n++)
            {
                var s = Shot;
                if (s != null) { each?.Invoke(s); if (ready(s)) { FxCapture.Shot("p9_h5_" + name); yield break; } }
                yield return null;
            }
            Assert.Fail("p9_h5_" + name + ": the shot never reached its moment");
        }

        [UnityTest]
        public IEnumerator FastStrip()
        {
            yield return Load(true);
            yield return FxShowcase.Fire(4);
            yield return ShotWhen("mark", s => s.t >= 0.8f);
            yield return ShotWhen("eclipse", s => s.t >= 0.87f);
            yield return ShotWhen("cut", s => s.SinceImpact >= 0.05f);
            yield return ShotWhen("moths", s => s.SinceImpact >= 0.09f);
            yield return ShotWhen("veil", s => s.SinceImpact >= 0.25f);
            yield return FxCapture.Frames(40);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator FullResult()
        {
            yield return Load(false);
            yield return FxShowcase.Fire(4);
            yield return ShotWhen("full_eclipse", s => !s.impacted && s.t >= 0.86f);
            yield return ShotWhen("full_veil", s => s.SinceImpact >= 0.25f);
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator NoPlate()
        {
            yield return Load(true);
            yield return FxShowcase.Fire(4);
            // as for a hero with no painted plates: the code-drawn payoff alone (the band and cut-in have already used the art)
            Action<CineShot> drop = s => { if (s.t >= 0.8f) s.art = null; };
            yield return ShotWhen("noplate_cut", s => s.SinceImpact >= 0.05f, drop);
            yield return ShotWhen("noplate_veil", s => s.SinceImpact >= 0.25f, drop);
            yield return FxCapture.Frames(40);
            Assert.Pass();
        }
    }
}
