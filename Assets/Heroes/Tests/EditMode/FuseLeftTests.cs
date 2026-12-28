using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    /// <summary>Lab switch "Two blasts leave one behind" (docs/iteration-plan.md, round 4 item 2).</summary>
    public class FuseLeftTests
    {
        /// <summary>A board with no match, two specials side by side on 11 and 12, and the fusion's own step played.</summary>
        static (Game g, List<GameEvent> ev) Fuse(string lab, int sa, int sb, System.Action<Game> also = null)
        {
            var g = Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Mode = "moves", Team = TeamPick.Picks(1, 1, 1, 1, 1), Lab = Lab.Parse("fusion,combo,heropieces,hpstart," + lab) });
            for (int j = 0; j < 25; j++) { g.gems[j] = (j % 5 + 2 * (j / 5)) % 5; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.hpc[j] = -1; }
            g.sg[11] = sa; g.sg[12] = sb; also?.Invoke(g); g.ev.Clear();
            Assert.IsTrue(Rules.SwapGems(g, 11, 12)); for (int i = 0; i < 10 && g.res.Chain == 0; i++) Rules.Step(g, 1 / 60.0);
            return (g, g.ev);
        }
        static int Blasts(Game g) => g.sg.Count(s => s == 1);

        [Test]
        public void TwoBlastsLeaveOneWhereTheSwapEnded()
        {
            var (g, ev) = Fuse("fuseleft", 1, 1); int colour = (11 % 5 + 2 * (11 / 5)) % 5;   // the gem that was moved onto 12
            Assert.AreEqual(12, ev.Single(e => e.T == "fuseleft").Int("j")); Assert.AreEqual(12, ev.Single(e => e.T == "born").Int("j"));
            Assert.AreEqual(1, Blasts(g)); int at = System.Array.IndexOf(g.sg, 1); Assert.AreEqual(2, at % 5, "it falls in its own column"); Assert.AreEqual(colour, g.gems[at]);
            Assert.AreEqual(3, ev.Single(e => e.T == "blast").Int("kind"), "the wide cross itself is the same");
        }

        [Test]
        public void OffAndTheOtherFusionsLeaveNothing()
        {
            Assert.AreEqual(0, Blasts(Fuse("", 1, 1).g)); Assert.IsFalse(Fuse("", 1, 1).ev.Any(e => e.T == "fuseleft"));
            Assert.IsFalse(Fuse("fuseleft", 1, 2).ev.Any(e => e.T == "fuseleft")); Assert.IsFalse(Fuse("fuseleft", 2, 2).ev.Any(e => e.T == "fuseleft"));
        }

        [Test]
        public void ItNeverSitsOnAHeroPiece()
        {
            // the piece starts on 11 and the swap carries it to 12, so the blast stays on 11
            var (g, ev) = Fuse("fuseleft", 1, 1, x => { x.gems[11] = x.team[3].C; x.hpc[11] = 3; if (Rules.FindGroups(x).Count > 0) Assert.Fail("a match on the test board"); });
            Assert.AreEqual(11, ev.Single(e => e.T == "fuseleft").Int("j")); for (int j = 0; j < 25; j++) Assert.IsFalse(g.sg[j] != 0 && g.hpc[j] >= 0);
        }

        [Test]
        public void TheCrossItselfDealsTheSame()
        {
            Assert.AreEqual(Fuse("", 1, 1).g.dealt, Fuse("fuseleft", 1, 1).g.dealt, 1e-9);
        }
    }
}
