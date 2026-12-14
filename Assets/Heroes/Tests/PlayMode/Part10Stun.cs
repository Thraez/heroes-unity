using System.Collections;
using Heroes.Presentation;
using Heroes.Presentation.Abilities;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 10 review shots: Dawn Kestrel's Glare (stun) payoff. Cutscene shots are taken on the timeline (Shot.t: 0.9 is
    /// the hit), so they land on the same moment in the fast and the full cutscene; the line shots wait for the HUD to
    /// show the next-attack line again after the cutscene. Run with -testCategory Part10; PNGs p10_stun_* go to _run/fx/.
    /// </summary>
    [Category("Part10")]
    public class Part10Stun
    {
        const int Slot = 3, Pick = 0;   // Sun column, pick 0 is Dawn Kestrel

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static CutsceneDirector Cine => FxCapture.Game.Director.Cine;

        static IEnumerator Setup(bool fast)
        {
            var team = new[] { 1, 1, 1, 1, 1 }; team[Slot] = Pick;
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: team);
            if (!fast) CutsceneDirector.FastOverride = false;
            var g = FxCapture.Game.Game;
            Assert.AreEqual("stun", g.team[Slot].Sp.Kind, "Dawn is not in slot " + Slot);
            yield return FxCapture.Frames(30);
        }

        /// <summary>Waits until the running cutscene reaches timeline second t, then saves the shot.</summary>
        static IEnumerator At(float t, string name)
        {
            int n = 0;
            while ((Cine.Shot == null || Cine.Shot.t < t) && n < 900) { n++; yield return null; }
            Assert.IsNotNull(Cine.Shot, "the cutscene ended before " + name);
            FxCapture.Shot(name);
        }

        /// <summary>Waits until the cutscene is over (the HUD puts the next-attack line back), then n more frames.</summary>
        static IEnumerator AfterCine(int frames)
        {
            int n = 0;
            while (Cine.Active && n < 900) { n++; yield return null; }
            yield return FxCapture.Frames(frames);
        }

        /// <summary>Waits until the line payoff (sweep and number pop) is at least age seconds old, or 10 s at most.
        /// No assert here, so the later shots are still taken; the test checks at its end.</summary>
        static IEnumerator LinePayoff(float age)
        {
            int n = 0;
            while (Stun.LinePayoffAge < age && n < 600) { n++; yield return null; }
        }

        [UnityTest]
        public IEnumerator Full()
        {
            yield return Setup(false);
            yield return FxShowcase.Fire(Slot);
            // the band has closed (0.7); the shield is up over her card, the beam is at full reach and widening, the
            // ray burst on the eyes is about two thirds grown
            yield return At(0.82f, "p10_stun_beam");
            // just after the hit: the burst flared on the eyes, gold rays out, the beam fading, the suns opening
            yield return At(0.95f, "p10_stun_hit");
            // the dazed ring at full size: two suns (one per move gained) and sparkles round the head, the +2 MOVES chip
            // beside the number, the number on its dark backing
            yield return At(1.12f, "p10_stun_dazed");
            // the +2 moves on the line itself: the chip has flown into the end of the next-attack line (it flies 0.38 s
            // once the line is back) and the payoff started. Shot 0.16 s into it: the gold glint just past the number,
            // over "moves" (a little over half way, InOutSine of 0.53), the gold number still held at 1.3 (it holds
            // from 0.06 to 0.18), glints at both text ends and the underline drawn out (it wipes in 0.22 s)
            yield return AfterCine(0);
            yield return LinePayoff(0.16f);
            float payoffAge = Stun.LinePayoffAge; string popped = Stun.LinePayoffNumber;
            FxCapture.Shot("p10_stun_line");
            Debug.Log("[Part10Stun] line payoff at " + payoffAge + " s, number popped: " + (popped ?? "(none)"));
            // two seconds on, no move made: the two suns still circle the head while the line reads the later attack
            yield return FxCapture.Frames(120);
            FxCapture.Shot("p10_stun_dazed_late");
            Assert.GreaterOrEqual(payoffAge, 0.16f, "the chip never landed on the next-attack line");
            Assert.IsNotNull(popped, "the next-attack line had no 'in N moves' to sweep and pop");
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Fast()
        {
            // Fast effects: the same beam on the short 1.2 s cutscene, at the moment it is at full reach
            yield return Setup(true);
            yield return FxShowcase.Fire(Slot);
            yield return At(0.8f, "p10_stun_fast_beam");
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }
    }
}
