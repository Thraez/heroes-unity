using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 10 review shots: Moss Tender's Rally payoff (watering can, water arcs, +N numbers, bar fill). Shots before the
    /// hit are taken on the cutscene timeline (Shot.t: 0.9 is the hit), so they land on the same moment in the fast and the
    /// full cutscene. The other heroes start at 20%, 50%, 75% and 0% charge so each bar shows its 30% run from a different
    /// level and Sola's (75%) fills to ready. Run with -testCategory Part10; PNGs p10_rally_* go to _run/fx/.
    /// </summary>
    [Category("Part10")]
    public class Part10Rally
    {
        const int Slot = 2;   // Grove column; pick 0 is Moss Tender, in the middle so the streams fan both ways

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static IEnumerator Setup(bool fast)
        {
            var team = new[] { 1, 1, 0, 1, 1 };
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: team);
            if (!fast) CutsceneDirector.FastOverride = false;
            var g = FxCapture.Game.Game;
            Assert.AreEqual("rally", g.team[Slot].Sp.Kind, "Moss Tender is not in slot " + Slot);
            double[] share = { 0.2, 0.5, 0, 0.75, 0 };
            for (int i = 0; i < g.team.Length; i++) if (i != Slot) g.team[i].Charge = g.team[i].Need * share[i];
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
            // the band shut at 0.70: the shaded can tipped 35 degrees over her card, the first drops and their water arcs leaving the rose
            yield return At(0.72f, "p10_rally_can");
            // the full fan: all four water arcs in flight to the other cards, the first ones splashing on the card tops
            yield return At(0.84f, "p10_rally_pour");
            // the crown of lime drops and leaves on the boss, the last drops landing
            yield return At(1.0f, "p10_rally_splash");
            // about 0.25 s after the hit: each fill edge mid-run with its glow, the +N numbers rising over the portraits
            yield return new WaitForSecondsRealtime(0.15f);
            FxCapture.Shot("p10_rally_fill");
            // about 0.85 s after the hit: the glow and ribbons gone, every bar filled with its text on top, Sola's card framed gold
            yield return new WaitForSecondsRealtime(0.6f);
            FxCapture.Shot("p10_rally_filled");
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Full()
        {
            // the same pour on the full (fast effects off) cutscene, stretched but the same picture
            yield return Setup(false);
            yield return FxShowcase.Fire(Slot);
            yield return At(0.84f, "p10_rally_full_pour");
            yield return FxCapture.Frames(150);
            Assert.Pass();
        }
    }
}
