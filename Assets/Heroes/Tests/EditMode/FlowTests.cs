using Heroes.Logic;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    public class FlowTests
    {
        static GameOptions Opts(int level, int rank, string[] contracts, string mode)
        {
            return new GameOptions { Seed = 7, Team = TeamPick.Picks(new[] { 1, 1, 1, 1, 1 }), Boss = 0, Contracts = contracts, Level = level, Rank = rank, Mode = mode };
        }

        // The fight keeps the options it was started with: mode and contracts are stored, level and rank scale the heroes.
        [Test]
        public void OptionsReachTheGame()
        {
            var plain = Rules.NewGame(Opts(1, 0, new string[0], "moves"));
            var g = Rules.NewGame(Opts(3, 2, new[] { "bench" }, "timed"));
            Assert.AreEqual("timed", g.mode);
            Assert.AreEqual("moves", plain.mode);
            Assert.IsTrue(g.con.Contains("bench"));
            Assert.AreEqual(1, g.nCon);
            Assert.IsTrue(g.team[0].Bench);
            Assert.AreEqual(0, g.team[0].Hp, 0);
            Assert.Greater(g.team[1].Max, plain.team[1].Max);   // level 3 rank 2 is a 1.24x stat factor
        }
    }
}
