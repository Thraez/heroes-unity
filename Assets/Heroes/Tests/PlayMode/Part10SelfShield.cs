using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 10 review shots: Orrin Stonevow's Bulwark (selfshield) payoff. Orrin (Sun pick 3) is patched onto slot 3,
    /// guard passive included, so both neighbours (slots 2 and 4) get guard links. Shots are taken
    /// on the cutscene timeline (Shot.t: 0.9 is the hit), so a name means the same moment in the full and the fast
    /// cutscene. Run with -testCategory Part10; PNGs p10_selfshield_* go to _run/fx/.
    /// </summary>
    [Category("Part10")]
    public class Part10SelfShield
    {
        const int Slot = 3, Pick = 3;

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static IEnumerator Cast(bool fast, bool noPlate)
        {
            var team = new[] { 1, 1, 1, 1, 1 };
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: team);
            CutsceneDirector.FastOverride = fast;
            yield return FxCapture.Frames(30);
            // NewGame clamps picks to 0..2, so Orrin is patched onto the slot's hero before firing
            var h = FxCapture.Game.Game.team[Slot]; var d = Data.Heroes[Slot][Pick];
            Assert.AreEqual("selfshield", d.Sp.Kind, "Sun pick 3 should be Orrin");
            h.Name = d.Name; h.Pick = Pick; h.R = d.R; h.Sp = d.Sp.Clone(); h.Passive = d.Passive;
            yield return FxShowcase.Fire(Slot);
            if (!noPlate) yield break;
            // a hero with no painted plates: a copy of the art entry without -char and -fx, swapped in before the release
            // (0.62) where the payoff reads them, so the shield and slabs fall back to the code-drawn faces and cracks
            var dir = FxCapture.Game.Director.Cine;
            int n = 0;
            while (dir.Shot == null && n < 120) { n++; yield return null; }
            Assert.IsNotNull(dir.Shot);
            var src = dir.Shot.art;
            if (src != null)
                dir.Shot.art = new HeroArtLibrary.Entry { slug = src.slug, bg = src.bg, figure = src.figure, cutin = src.cutin, splash = src.splash, bust = src.bust, broken = src.broken };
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
            yield return Cast(false, false);
            // the shield high over his card, falling, its shadow on the floor and its cracks warming
            yield return At(0.8f, "p10_selfshield_fall");
            // 0.05 s after the hit: shield landed, rim flared, cracks at the peak of their one slam pulse, his card mid
            // shake, the dust ring a sixth of the way through its spread (about 340 x 97 px at alpha 0.58, its bottom on
            // the letterbox top at y 175), dust rolling both ways, the inner slabs most of the way up, the boss in its
            // gold-fill bash
            yield return At(0.95f, "p10_selfshield_slam");
            // the hero frame: all four slabs up round the shield, cracks back at their 0.6 rest glow, both guard links
            // drawn with their chevrons. Camera zoom about 1.13 here, so the 177 x 212 shield reads about 200 x 240, centred near
            // shot y 2210
            yield return At(1.03f, "p10_selfshield_wall");
            // settled: the floor has sunk to canvas y 92, so the shield spans y 91 to 303 under his HUD shield label
            // (y 310 to 354) at alpha 0.35, the slabs stand inside his card bottom, the links run at y 532 to 550
            yield return At(1.17f, "p10_selfshield_settled");
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Fast()
        {
            // Fast effects: the same picture on the short cutscene
            yield return Cast(true, false);
            yield return At(1.03f, "p10_selfshield_fast_wall");
            yield return FxCapture.Frames(60);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator NoPlate()
        {
            // no painted plates: code-drawn shield face with its carved sun compass and cracks, code sand slabs
            yield return Cast(false, true);
            yield return At(1.03f, "p10_selfshield_noplate_wall");
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }
    }
}
