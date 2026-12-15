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
        /// A five gem match for slot 2's colour: the hero coloured orbs gather (f07; the white glow there is BoardLook five-match light, J1), the gathered
        /// orb lands on the card with the portrait flare, six sparks inside the card and the hero coloured outline ring,
        /// and the bolt leaves for the boss (f23), the bolt's 60 px head is past the board's top edge with its 28 px trail
        /// (0.8 above the board, 0.5 over it) behind it (f30; it lands at f30.6), and the impact on the boss: the hero
        /// coloured glow near its peak and the 10 px ring about two thirds grown (f34, 0.057 s after landing).
        /// </summary>
        [UnityTest]
        public IEnumerator MatchOrbsToCardThenBoss()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            var g = FxCapture.Game.Game; int slot = 2, c = g.team[slot].C;
            var cells = new List<int>();
            for (int j = 0; j < 25 && cells.Count < 5; j++) if (g.gems[j] == c) cells.Add(j);
            for (int j = 0; j < 25 && cells.Count < 5; j++) if (!cells.Contains(j)) cells.Add(j);   // a thin board: pad to five
            Fx.Play(new GameEvent("match").Add("cells", cells).Add("c", c).Add("slot", slot).Add("n", 5).Add("sm", 2).Add("cm", 1.0).Add("chain", 1).Add("alive", true).Add("rev", false));
            Fx.Play(new GameEvent("bosshit").Add("d", 64.0).Add("c", c).Add("big", false).Add("slot", slot));
            yield return Shots("p9_j2_orbs", 7, 23, 30, 34);
            Assert.Pass();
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

        /// <summary>Chain 6: the counter pops in the board's top right with a 5 px dark edge, orange rays (alpha blended), glow and ring bursting behind it from x 820, clear of the boss panel and the screen edge (f06).</summary>
        [UnityTest]
        public IEnumerator ChainBurst()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            Fx.Play(new GameEvent("chain").Add("n", 6));
            yield return Shots("p9_j2_chain", 6);
            Assert.Pass();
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
