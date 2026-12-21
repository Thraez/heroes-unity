using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 10 review shots: Pell Shoreling's Siphon payoff. Shots before the hit wait on the cutscene timeline (Shot.t,
    /// 0.9 is the hit); shots after it count frames from the impact (FxCapture runs at 60 fps), since the ribbons run on
    /// real time and outlive the shot. The team is put at half health first so every card shows its heal number.
    /// Run with -testCategory Part10; PNGs p10_siphon_* go to _run/fx/.
    /// </summary>
    [Category("Part10")]
    public class Part10Siphon
    {
        const int Slot = 1;   // Tide column, pick 0 is Pell Shoreling

        static CutsceneDirector Cine => FxCapture.Game.Director.Cine;

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static IEnumerator Setup(bool fast)
        {
            CutsceneDirector.FastOverride = fast;
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 0, 1, 1, 1 });
            CutsceneDirector.FastOverride = fast;
            var g = FxCapture.Game.Game;
            g.team[Slot].Sp = AbilitySets.VariantOf("Pell Shoreling", "siphon").sp.Clone();   // a Lab ability since 21 Dec
            Assert.AreEqual("siphon", g.team[Slot].Sp.Kind, "Pell is not in slot " + Slot);
            foreach (var h in g.team) h.Hp = System.Math.Round(h.Max * 0.5);
            yield return FxCapture.Frames(30);
        }

        static IEnumerator UntilT(float t, string name)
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
            Assert.IsNotNull(Cine.Shot, "the siphon shot never reached its impact");
        }

        /// <summary>Frames since the impact.</summary>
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
        public IEnumerator Fast()
        {
            yield return Setup(true);
            yield return FxShowcase.Fire(Slot);
            // the band has gone: the reed pipe stands over Pell's card and the 48 px jet has just reached the boss chest
            // (its head arrives at jetArrive 0.83 and holds there until the hit), foam head on the boss
            yield return UntilT(0.85f, "p10_siphon_jet");
            yield return UntilImpact();
            // hit +8 frames (0.133 s): the water crown at full burst: the ring at 96% of its radius (252 px, about 13 px
            // thick, alpha 0.4), the drops 83% of the way out (124 to 248 px), the jet still whole; no ribbon yet (they leave
            // at 0.2 s). +31 (0.52 s): every ribbon spans boss's feet to card (Pell's landed at 0.44 and holds to 0.54, the
            // far right one is 99% of the way down). +46 (0.77 s): every ribbon has landed, heal numbers up on dark
            // backings, soft green glows inside the cards and life drops on them, the last ribbons pouring in.
            yield return Shots((8, "p10_siphon_hit"), (31, "p10_siphon_ribbons"), (46, "p10_siphon_heal"));
            yield return FxCapture.Frames(60);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Full()
        {
            // the same payoff on the full cutscene (fast effects off): ribbon times stretch by fullStretch (1.5)
            yield return Setup(false);
            yield return FxShowcase.Fire(Slot);
            yield return UntilT(0.85f, "p10_siphon_full_jet");
            yield return UntilImpact();
            // +46 (0.77 s): ribbons leave at 0.3 s and travel 0.36 s; Pell's landed at 0.66 and holds to 0.81, the far
            // right one is 98% of the way down
            yield return Shots((46, "p10_siphon_full_ribbons"));
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }
    }
}
