using System.Collections;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.VFX;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 9 track J2 review shots (director, numbers, effect kit) and two small checks: hit-stop never stacks, and an
    /// aimed shake leans at 60%. Run with -testCategory Part9; PNGs p9_j2_* go to _run/fx/. Events are fed straight to
    /// the director (a match and its boss hit in one frame, as the rules send them), so every shot is the same each run.
    /// Frame numbers count 60 fps frames from the event.
    /// </summary>
    [Category("Part9")]
    public class Part9J2
    {
        static HeroesFx Fx => FxCapture.Game.Director;

        static IEnumerator Shots(string prefix, params int[] frames)
        {
            int frame = 0;
            foreach (int f in frames)
            {
                while (frame < f) { yield return null; frame++; }
                FxCapture.Shot(prefix + "_f" + f.ToString("00"));
            }
        }

        /// <summary>
        /// Card hits by weight near full shove (f04, the shove peaks at f03 and the crack is mostly grown): light on slot 0
        /// (no hit mark), normal with part shielded on slot 2 (half shove, hexagon number over the red one), heavy on slot 4
        /// (tilt and the dark zigzag crack under the hp bar). Normal and heavy hits show the hit mark at full strength (it
        /// holds for 0.09 s): a white flash on the portrait only and a 6 px red edge, so names and hp stay readable. Damage
        /// numbers sit with their baseline at play y 590 or a row higher; the bar loss reads -0.4 inside the card.
        /// </summary>
        [UnityTest]
        public IEnumerator CardHitsByWeight()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            var from = Fx.BossCentre;
            Fx.CardHitBlocked(0, 0, from, false); Fx.Numbers.HeroHitFull(0, 6, 0, 0, 0, false, false);
            Fx.CardHitBlocked(2, 1, from, true); Fx.Numbers.HeroHitFull(2, 18, 12, 0.4, 1, false, false);
            Fx.CardHitBlocked(4, 2, from, false); Fx.Numbers.HeroHitFull(4, 42, 0, 1.2, 2, false, false);
            yield return Shots("p9_j2_cards", 4);
            Assert.Pass();
        }

        /// <summary>
        /// Every hero number at full size (f18): a plain hit with its chevron, a full block (hexagon, 0, "blocked" above), a
        /// shielded hit, DOWN on a card that leans and drops into the down pose, and a bigger mega hit.
        /// </summary>
        [UnityTest]
        public IEnumerator HeroNumbersAndDownPose()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            var g = FxCapture.Game.Game; var from = Fx.BossCentre;
            g.team[3].Hp = 0;   // the shown bar follows, so the card falls into the down pose
            Fx.CardHitBlocked(0, 1, from, false); Fx.Numbers.HeroHitFull(0, 23, 0, 0, 1, false, false);
            Fx.CardHitBlocked(1, 1, from, true); Fx.Numbers.HeroHitFull(1, 0, 30, 0, 1, false, false);
            Fx.CardHitBlocked(2, 1, from, true); Fx.Numbers.HeroHitFull(2, 17, 40, 0, 1, false, false);
            Fx.CardHitBlocked(3, 2, from, false); Fx.Numbers.HeroHitFull(3, 55, 0, 0, 2, false, true);
            Fx.CardHitBlocked(4, 2, from, false); Fx.Numbers.HeroHitFull(4, 96, 0, 0, 2, true, false);
            yield return Shots("p9_j2_numbers", 18);
            Assert.Pass();
        }

        /// <summary>Chain 6: the counter at the left of the boss with CHAIN over it, its bump near the peak, clear of the trait box and the heroes' heads (f06).</summary>
        [UnityTest]
        public IEnumerator ChainBurst()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            Fx.Play(new GameEvent("chain").Add("n", 6));
            yield return Shots("p9_j2_chain", 6);
            Assert.Pass();
        }

        /// <summary>
        /// A fed chain of five links, 20 frames apart as the rules send them, each a match of 3 in its own colour and its hit.
        /// p9_j2_link3 is taken 10 frames into link 3 (only that link's gems, ring and word on the board, one shot in the air),
        /// p9_j2_link_end as the end stamp lands. Checks: the word and the rings of a link are gone 10 frames into the next,
        /// and the numbers make one running total.
        /// </summary>
        [UnityTest]
        public IEnumerator ChainReadsAsOneBeatALink()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            Fx.Numbers.NewRun();
            var sum = typeof(DamageNumbers).GetField("totalSum", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            for (int n = 1; n <= 5; n++)
            {
                int c = (n - 1) % 5, row = (n - 1) % 5 * 5;
                Fx.Play(new GameEvent("match").Add("c", c).Add("slot", c).Add("n", 3).Add("chain", n).Add("sm", n == 2 ? 2 : 1).Add("alive", true).Add("cells", new List<int> { row, row + 1, row + 2 }));
                Fx.Play(new GameEvent("bosshit").Add("d", 10.0 * n).Add("c", c).Add("slot", c).Add("big", false));
                if (n > 1) Fx.Play(new GameEvent("chain").Add("n", n));
                yield return FxCapture.Frames(10);
                if (n == 3)
                {
                    FxCapture.Shot("p9_j2_link3");
                    int words = 0; foreach (Transform t in FxStage.I.Layer(FxLayer.Numbers)) { var x = t.GetComponent<TMPro.TextMeshProUGUI>(); if (x != null && x.text == "x2") words++; }
                    Assert.AreEqual(0, words, "link 2's word is still up in link 3");
                }
                yield return FxCapture.Frames(10);
            }
            yield return FxCapture.Frames(18);
            FxCapture.Shot("p9_j2_link_end");
            Assert.AreEqual(150.0, (double)sum.GetValue(Fx.Numbers), 0.001, "the chain's hits make one total");
        }

        [UnityTest, Category("Quick")]
        public IEnumerator HitStopNeverStacksAndShakeLeans()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(10);
            var st = FxStage.I;
            // the longest stop wins and a shorter one does not add to it
            FxClock.HitStop(0.09f); FxClock.HitStop(0.033f); FxClock.HitStop(0.06f);
            Assert.That(FxClock.StopLeft, Is.EqualTo(0.09f).Within(0.001f));
            yield return FxCapture.Frames(8);
            Assert.IsFalse(FxClock.Stopped, "hit-stop ran past its longest tier");
            // an aimed shake leans along its push at the feel's share of the tier before it goes random
            if (!st.feel.reducedMotion)
            {
                st.Shake(4, Vector2.down);
                yield return null;
                float want = st.feel.shake[4] * st.feel.shakeLean;
                Assert.That(st.ShakeOffset.magnitude, Is.EqualTo(want).Within(st.feel.shake[4] * 0.1f), "lean amount");
                Assert.Less(st.ShakeOffset.y, 0f, "lean direction");
            }
        }
    }
}
