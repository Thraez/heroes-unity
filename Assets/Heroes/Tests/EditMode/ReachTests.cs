using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    /// <summary>Which special gems reach for each other (switch fuselink): the pairs the rules would let you fuse, and no others.</summary>
    public class ReachTests
    {
        static Game Board(params int[] specials) => Board("fuselink,fusion", specials);
        static Game Board(string lab, int[] specials)
        {
            var g = Rules.NewGame(new GameOptions { Seed = 7, Team = TeamPick.Picks(new[] { 1, 1, 1, 1, 1 }), Boss = 0, Contracts = new string[0], Level = 1, Rank = 0, Mode = "moves", Lab = Lab.Parse(lab) });
            for (int j = 0; j < 25; j++) { g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; }
            for (int i = 0; i < specials.Length; i++) g.sg[specials[i]] = 1 + i % 2;
            return g;
        }

        static void Expect(Game g, params (int, int)[] want)
        {
            var got = new List<(int a, int b)> { (0, 0) };   // an old entry must not stay
            BoardFx.FindReaches(g, got);
            CollectionAssert.AreEqual(want, got);
            // each pair is a swap the rules take as a fusion
            foreach (var (a, b) in got) Assert.IsTrue(Rules.CanSwap(g) && Rules.GemAdj(a, b) && !Rules.FixedCell(g, a) && !Rules.FixedCell(g, b));
        }

        [Test] public void TouchingPairsReach() { Expect(Board(6, 7), (6, 7)); Expect(Board(6, 11), (6, 11)); Expect(Board(18, 19), (18, 19)); Expect(Board(19, 24), (19, 24)); }

        [Test] public void OthersDoNot()
        {
            Expect(Board(6));            // alone
            Expect(Board(6, 8));         // a gem between
            Expect(Board(6, 12));        // corner to corner
            Expect(Board(4, 5));         // the end of one row and the start of the next
        }

        [Test] public void ThreeInARowGiveTwoLinks() { Expect(Board(11, 12, 13), (11, 12), (12, 13)); Expect(Board(2, 7, 12), (2, 7), (7, 12)); }

        [Test] public void AGemThatCannotMoveDoesNotReach()
        {
            var g = Board(11, 12, 13); g.ice[11] = 1; Expect(g, (12, 13));
            foreach (var kind in new[] { "shell", "lock" }) { g = Board(11, 12, 13); g.piece[13] = new Piece { K = kind, N = 1 }; Expect(g, (11, 12)); }
        }

        [Test] public void APrimedSpecialDoesNotReach() { var g = Board(11, 12, 13); g.prime[12] = true; Expect(g); }

        [Test] public void NothingWithoutTheSwitches()
        {
            Expect(Board("fusion", new[] { 6, 7 })); Expect(Board("fuselink", new[] { 6, 7 })); Expect(Board("", new[] { 6, 7 }));
            Assert.DoesNotThrow(() => BoardFx.FindReaches(null, new List<(int a, int b)>()));
        }
    }
}
