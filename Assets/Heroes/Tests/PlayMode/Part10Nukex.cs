using System.Collections;
using Heroes.Presentation;
using Heroes.Presentation.Abilities;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 10 review shots: Oska Deepfang's Riptide (nukex) payoff. Shots before the hit wait on the cutscene timeline
    /// (Shot.t, 0.9 is the hit), so they land on the same moment in fast and full mode; shots after it wait on the wave's
    /// front (NukexSig.FrontX) and the backwash landing (NukexSig.HealLanded), which run on the effect clock and real
    /// time. The team is put at half health so the heal numbers show. Run with -testCategory Part10; PNGs p10_nukex_*
    /// go to _run/fx/.
    /// </summary>
    [Category("Part10")]
    public class Part10Nukex
    {
        const int Slot = 1, Pick = 2;   // Tide column, pick 2 is Oska Deepfang

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static IEnumerator Setup(bool fast, bool flood)
        {
            var team = new[] { 1, 1, 1, 1, 1 }; team[Slot] = Pick;
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: team);
            if (!fast) CutsceneDirector.FastOverride = false;
            yield return FxCapture.Frames(30);
            var g = FxCapture.Game.Game;
            Abil2Kit.PinOld(Slot);   // on the new set since 15 Dec; the old kind stays playable
            Assert.AreEqual("nukex", g.team[Slot].Sp.Kind, "Oska is not in slot " + Slot);
            foreach (var h in g.team) h.Hp = System.Math.Round(h.Max * 0.5);
            if (flood)
            {
                // a flooded board with no line anywhere: Tide on every cell where row + column is even (13 gems, never
                // two side by side), the other cells from a plain pattern with Tide swapped out
                int tide = g.team[Slot].C;
                for (int j = 0; j < 25; j++)
                {
                    int r = j / 5, c = j % 5, other = (2 * r + c) % 5;
                    if (other == tide) other = (tide + 2) % 5;
                    g.gems[j] = (r + c) % 2 == 0 ? tide : other;
                    g.sg[j] = 0; g.ice[j] = 0;
                    if (g.piece != null) g.piece[j] = null;
                }
                yield return FxCapture.Frames(10);
            }
        }

        static CutsceneDirector Cine => FxCapture.Game.Director.Cine;

        /// <summary>Waits until the running cutscene reaches timeline second t, then saves the shot.</summary>
        static IEnumerator At(float t, string name)
        {
            int n = 0;
            while ((Cine.Shot == null || Cine.Shot.t < t) && n < 600) { n++; yield return null; }
            Assert.IsNotNull(Cine.Shot, "the cutscene ended before " + name);
            FxCapture.Shot(name);
        }

        /// <summary>Waits until the wave's front has passed canvas x, then saves the shot.</summary>
        static IEnumerator Front(float x, string name)
        {
            int n = 0;
            while (NukexSig.FrontX < x && n < 600) { n++; yield return null; }
            Assert.GreaterOrEqual(NukexSig.FrontX, x, "the wave never reached x " + x + " for " + name);
            FxCapture.Shot(name);
        }

        /// <summary>Waits for the backwash to land on the first card, then <paramref name="frames"/> more, then saves the shot.</summary>
        static IEnumerator Healed(int frames, string name)
        {
            int n = 0;
            while (!NukexSig.HealLanded && n < 600) { n++; yield return null; }
            Assert.IsTrue(NukexSig.HealLanded, "the backwash never reached the cards");
            yield return FxCapture.Frames(frames);
            FxCapture.Shot(name);
        }

        [UnityTest]
        public IEnumerator Fast()
        {
            yield return Setup(true, false);
            yield return FxShowcase.Fire(Slot);
            // the band has gone (it closes 0.6 to 0.7): fangs rising off the Tide gems and the first ones in flight
            yield return At(0.72f, "p10_nukex_throw");
            // the fangs closing on the lip of the hooked wave risen left of the boss (they land at 0.86 and become its claws)
            yield return At(0.85f, "p10_nukex_gather");
            // the front (the hook) just past the boss centre: the wave over the boss's left half, the claw tears grown
            // over it (they start as the front passes x 540 and grow over 0.1 s), spray and torn fangs flying
            yield return Front(720, "p10_nukex_tear");
            // the drops have landed on the cards: green water frames running round them, bubbles, the heal numbers up
            yield return Healed(14, "p10_nukex_heal");
            yield return FxCapture.Frames(60);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator FloodFull()
        {
            // 13 Tide gems on the full (fast effects off) cutscene: the biggest wave with all six claws
            yield return Setup(false, true);
            yield return FxShowcase.Fire(Slot);
            yield return At(0.87f, "p10_nukex_flood_gather");
            yield return Front(720, "p10_nukex_flood_tear");
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }
    }
}
