using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 8 track W6 shots, for review (not pass/fail): a boss piece placed (the mote flight, then settled), a shell
    /// cracking with its two halves, a spike boom framing the struck card, and the damage numbers (big hit, small hits,
    /// total and chain). Run with -testCategory Part8; PNGs go to _run/fx/ as p8_w6_*. Events are fed straight to the
    /// director, so the rules do not move.
    /// </summary>
    [Category("Part8")]
    public class Part8W6
    {
        static HeroesFx Dir => FxCapture.Game.Director;

        [UnityTest]
        public IEnumerator PlaceAndCrack()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(30);
            var g = Dir.G;
            g.piece[7] = new Piece { K = "shell", N = 3 };
            g.piece[12] = new Piece { K = "spike", N = 3 };
            Dir.Play(new GameEvent("piece").Add("op", "place").Add("k", "shell").Add("j", 7));
            yield return FxCapture.Frames(7);
            FxCapture.Shot("p8_w6_place_f07");
            yield return FxCapture.Frames(40);
            Dir.Play(new GameEvent("piece").Add("op", "crack").Add("k", "shell").Add("j", 7).Add("slot", 2));
            yield return FxCapture.Frames(8);
            FxCapture.Shot("p8_w6_crack_f08");
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator SpikeBoom()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(30);
            Dir.Play(new GameEvent("piece").Add("op", "boom").Add("k", "spike").Add("j", 12).Add("slot", 2));
            yield return FxCapture.Frames(9);
            FxCapture.Shot("p8_w6_boom_f09");
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Numbers()
        {
            yield return FxCapture.Load(seed: 5, boss: 1);
            yield return FxCapture.Frames(30);
            var n = Dir.Numbers;
            n.BossHit(32, 0, false, Dir.BossCentre);
            n.BossHit(26, 2, false, Dir.BossCentre);
            n.BossHit(14, 4, false, Dir.BossCentre);
            n.BossHit(1840, 1, true, Dir.BossCentre);
            n.Chain(3);
            yield return FxCapture.Frames(14);
            FxCapture.Shot("p8_w6_numbers_f14");
            Assert.Pass();
        }
    }
}
