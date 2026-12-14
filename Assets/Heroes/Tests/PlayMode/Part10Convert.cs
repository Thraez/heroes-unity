using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 10 review shots: Lio Briarshot's Overgrowth (convert) payoff. Lio is Grove pick 2 in slot 2 (the middle card).
    /// The full cutscene (Fast effects off) gives the arrow in flight, the landing with the lash to the boss, the wave
    /// part way out (near gems in bloom, far ones being wrapped), most flowers open, and the new Grove gems shown once the
    /// last flower has gone (before the next cascade); one more run with Fast effects on shows the same wave mid way. After the hit everything runs on
    /// the effect clock, so frames after the impact land on the same moment in both modes. Run with -testCategory Part10;
    /// PNGs p10_convert_* go to _run/fx/. FxCapture runs at 60 fps.
    /// </summary>
    [Category("Part10")]
    public class Part10Convert
    {
        const int Slot = 2;
        static CutsceneDirector Cine => FxCapture.Game.Director.Cine;

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static IEnumerator Setup(bool fast)
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 1, 2, 1, 1 });
            CutsceneDirector.FastOverride = fast;
            var g = FxCapture.Game.Game;
            Assert.AreEqual("convert", g.team[Slot].Sp.Kind, "Lio is not in slot " + Slot);
            yield return FxCapture.Frames(30);
        }

        static IEnumerator UntilT(float t)
        {
            int n = 0;
            while ((Cine.Shot == null || Cine.Shot.t < t) && n < 900) { n++; yield return null; }
            Assert.IsNotNull(Cine.Shot, "the convert shot ended before t " + t);
        }

        static IEnumerator UntilImpact()
        {
            int n = 0;
            while ((Cine.Shot == null || !Cine.Shot.impacted) && n < 900) { n++; yield return null; }
            Assert.IsNotNull(Cine.Shot, "the convert shot never reached its impact");
        }

        /// <summary>Frames counted from the impact frame.</summary>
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
            // the band is shutting (0.7) and the thorns are closing on the marked gems; the arrow is still climbing from
            // Lio's card (lob share about 0.4, near canvas (490, 1036)), its streak running back to the card
            yield return UntilT(0.75f);
            FxCapture.Shot("p10_convert_flight");
            yield return UntilImpact();
            // Hit-stop tier 2 holds the effect clock about 4 frames; the impact frame is gone after 2. The lash runs on real
            // time, full length by frame 3. At frame 3: arrow stuck, thorn ring sprung, lash up to the boss, boss thorns.
            // The wave (fitted inside 0.26 s) is then half way at frame 12 (effect age about 0.13 s): gems near the arrow
            // opening, gems further out being coiled. A flower starts 0.07 s after its vine arrives, is open at +0.12, holds
            // to +0.20 and is gone at +0.35. At frame 28 (age 0.40) the flowers reached between 0.13 and 0.21 s are open
            // and holding, the last ones (reached at 0.26) are just open and the first ones are nearly gone. The last
            // flower starts at 0.33, so at frame 45 (age 0.68, last bloom + 0.35) every flower is gone and the Grove gems
            // show, before the cascade (which had started by frame 56).
            yield return Shots((3, "p10_convert_land"), (12, "p10_convert_wave"), (28, "p10_convert_bloom"), (45, "p10_convert_after"));
            yield return FxCapture.Frames(60);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Fast()
        {
            yield return Setup(true);
            yield return FxShowcase.Fire(Slot);
            yield return UntilImpact();
            yield return Shots((12, "p10_convert_fast_wave"));
            yield return FxCapture.Frames(60);
            Assert.Pass();
        }
    }
}
