using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 10 review shots: Orrin Stonevow's Bulwark (selfshield) payoff. Orrin (Sun pick 3) is patched onto slot 3,
    /// guard passive included, so both neighbours (slots 2 and 4) get the guard light. Shots are taken
    /// on the cutscene timeline (Shot.t: 0.9 is the hit), so a name means the same moment in the full and the fast
    /// cutscene. Run with -testCategory Part10; PNGs p10_selfshield_* go to _run/fx/.
    /// </summary>
    [Category("Part10")]
    public class Part10SelfShield
    {
        const int Slot = 3, Pick = 3;

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static IEnumerator Cast(bool fast)
        {
            var team = new[] { 1, 1, 1, 1, 1 };
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: team);
            CutsceneDirector.FastOverride = fast;
            yield return FxCapture.Frames(30);
            // NewGame clamps picks to 0..2, so Orrin is patched onto the slot's hero before firing
            var h = FxCapture.Game.Game.team[Slot]; var d = Data.Heroes[Slot][Pick]; var sp = Data.FormerOf(d.Name).Sp;   // Bulwark, his ability before Shield Bash, still a choice in the Lab
            Assert.AreEqual("selfshield", sp.Kind, "Sun pick 3 should be Orrin");
            h.Name = d.Name; h.Pick = Pick; h.R = d.R; h.Sp = sp.Clone(); h.Passive = d.Passive; Abil2Kit.RefreshRow();
            yield return FxShowcase.Fire(Slot);
        }

        /// <summary>Waits until the running cutscene reaches timeline second t, then saves the shot.</summary>
        static IEnumerator At(float t, string name)
        {
            var d = FxCapture.Game.Director.Cine;
            int n = 0;
            while ((d.Shot == null || d.Shot.t < t) && n < 900) { n++; yield return null; }
            Assert.IsNotNull(d.Shot, "the cutscene ended before " + name);
            FxCapture.Shot(name);
        }

        [UnityTest]
        public IEnumerator Full()
        {
            yield return Cast(false);
            // the painted glint on its way from the shield he holds to the boss
            yield return At(0.8f, "p10_selfshield_fall");
            // 0.02 s after the hit: the painted mark on the boss, the fan of sunlight opening behind him
            yield return At(0.92f, "p10_selfshield_slam");
            // the light running on to both neighbours
            yield return At(1.0f, "p10_selfshield_wall");
            // a gold edge round all three
            yield return At(1.12f, "p10_selfshield_redirect");
            // settled: the light is fading and the HUD outline carries the shield
            yield return At(1.33f, "p10_selfshield_settled");
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Fast()
        {
            // Fast effects: the same picture on the short cutscene
            yield return Cast(true);
            yield return At(1.03f, "p10_selfshield_fast_wall");
            yield return FxCapture.Frames(60);
            Assert.Pass();
        }
    }
}
