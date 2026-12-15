using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 9 H2 review shots: Mirel Tidecall's Undertow (healx) payoff. Shots are taken on the cutscene timeline
    /// (Shot.t: 0.9 is the hit), so they land on the same moment in the fast and the full cutscene. The team is put at
    /// half health first so the heal numbers show as the wave reaches each card. Run with -testCategory Part9; PNGs
    /// p9_h2_* go to _run/fx/.
    /// </summary>
    [Category("Part9")]
    public class Part9H2
    {
        const int Slot = 1, Pick = 1;   // Tide column, pick 1 is Mirel Tidecall

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static IEnumerator Setup(bool fast, string rename = null)
        {
            var team = new[] { 1, 1, 1, 1, 1 }; team[Slot] = Pick;
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: team);
            if (!fast) CutsceneDirector.FastOverride = false;
            var g = FxCapture.Game.Game;
            Abil2Kit.PinOld(Slot);   // on the new set since 15 Dec; the old kind stays playable
            Assert.AreEqual("healx", g.team[Slot].Sp.Kind, "Mirel is not in slot " + Slot);
            // a hero name with no art: the band falls back to the sigil and the wave is the code-drawn one only
            if (rename != null) g.team[Slot].Name = rename;
            foreach (var h in g.team) h.Hp = System.Math.Round(h.Max * 0.5);
            yield return FxCapture.Frames(30);
        }

        /// <summary>Waits until the running cutscene reaches timeline second t, then saves the shot.</summary>
        static IEnumerator At(float t, string name)
        {
            var d = FxCapture.Game.Director.Cine;
            int n = 0;
            while ((d.Shot == null || d.Shot.t < t) && n < 600) { n++; yield return null; }
            Assert.IsNotNull(d.Shot, "the cutscene ended before " + name);
            FxCapture.Shot(name);
        }

        [UnityTest]
        public IEnumerator Fast()
        {
            yield return Setup(true);
            yield return FxShowcase.Fire(Slot);
            // teardrops up off every Tide gem, just as they leave: at 0.66 the cut-in band is closing (0.6 to 0.7), so the
            // board shows round it, and the droplets (Impact layer, above the band) are still near their gems
            yield return At(0.66f, "p9_h2_lift");
            yield return At(0.78f, "p9_h2_stream");      // droplets mid-arc to the cards, the crescent on its way to the boss
            yield return At(0.93f, "p9_h2_cut");         // the crescent cutting across the boss, drops falling
            yield return At(1.0f, "p9_h2_wave");         // the wave front mid row, the first cards filled blue
            yield return At(1.1f, "p9_h2_fill");         // every card filled, bubbles and heal numbers rising
            yield return FxCapture.Frames(60);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator NoPlateAndFull()
        {
            // the code-drawn wave alone, for a hero with no painted plates, on the full (fast effects off) cutscene
            yield return Setup(false, "Tide Stand-in");
            yield return FxShowcase.Fire(Slot);
            yield return At(1.0f, "p9_h2_noplate_full_wave");
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }
    }
}
