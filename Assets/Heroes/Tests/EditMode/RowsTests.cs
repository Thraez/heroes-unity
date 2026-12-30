using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using NUnit.Framework;

namespace Heroes.Tests
{
    /// <summary>Boards of another height (GameOptions.Rows, docs/board-sizes.md). Always five columns, one under each hero.</summary>
    public class RowsTests
    {
        const string On = "elements,teamup,break,pieces,fusion,heropieces,hpstart,combo,chaintaper,wounded,counter,roots,icewall,lure,curtain,names,fuselink,quickchain";
        static Game New(int rows, string lab = "") => Rules.NewGame(new GameOptions { Seed = 5, Boss = 0, Rows = rows, Lab = Lab.Parse(lab), Team = TeamPick.Picks(1, 1, 1, 1, 1) });

        [Test]
        public void ABoardIsFiveHighUnlessAskedAndStaysInBounds()
        {
            Assert.AreEqual(25, New(0).gems.Length); Assert.AreEqual(5, New(0).GR);
            foreach (int r in new[] { 4, 5, 6, 7 }) { var g = New(r); Assert.AreEqual(r, g.GR); Assert.AreEqual(5 * r, g.gems.Length); Assert.IsTrue(Rules.HasMove(g)); Assert.IsEmpty(Rules.FindGroups(g)); }
            Assert.AreEqual(6, New(0, "sixrows").GR); Assert.AreEqual(4, New(0, "fourrows").GR); Assert.AreEqual(5, New(5, "sixrows").GR, "a level's own height comes first");
            Assert.AreEqual(Data.RowsLeast, New(1).GR); Assert.AreEqual(Data.RowsMost, New(40).GR);
        }

        [Test]
        public void AMatchOnTheSixthRowFallsAndFillsFromTheTop()
        {
            var g = New(6);
            for (int j = 0; j < 30; j++) g.gems[j] = (j % 5 + 2 * (j / 5)) % 5;   // no two alike in reach
            Assert.IsEmpty(Rules.FindGroups(g));
            g.gems[25] = 0; g.gems[26] = 0; g.gems[27] = 1; g.gems[22] = 0; g.gems[28] = 3;   // the 0 above drops into the bottom row
            int above = g.gems[20]; Assert.IsTrue(Rules.SwapGems(g, 22, 27));
            for (int i = 0; i < 600 && !g.ev.Any(e => e.T == "match"); i++) Rules.Step(g, 1.0 / 60);
            CollectionAssert.AreEquivalent(new[] { 25, 26, 27 }, g.ev.First(e => e.T == "match").Ints("cells"));
            for (int i = 0; i < 600 && !Rules.CanSwap(g); i++) Rules.Step(g, 1.0 / 60);
            Assert.AreEqual(30, g.gems.Length); Assert.IsTrue(g.gems.All(k => k >= 0)); Assert.GreaterOrEqual(above, 0);
        }

        [Test]
        public void EveryBossCanBeFoughtOnEveryHeightAndReplays([Values(4, 6)] int rows, [Values(0, 1, 2, 3, 4)] int boss)
        {
            foreach (int pick in new[] { 0, 1 })
            {
                var r = new PlayerBot { Lab = Lab.Parse(On), Boss = boss, Rows = rows, Samples = 1 }.Run(77 + boss, TeamPick.Picks(pick, pick, pick, pick, pick), 40);
                Assert.AreEqual(rows, r.game.GR); Assert.Greater(r.made, 3); Assert.IsTrue(r.game.over || r.made >= 40, "it never got stuck");
            }
            var o = new GameOptions { Seed = 3, Boss = boss, Rows = rows, Lab = Lab.Parse(On), Team = TeamPick.Picks(1, 1, 1, 1, 1) };
            var back = PlayReplay.Options((Dictionary<string, object>)PlayJson.Parse(PlayJson.Line(new Dictionary<string, object> { ["options"] = PlayRecorder.OptionsJson(o, 3) })));
            Assert.AreEqual(rows, back.Rows, "a recorded fight replays on its own board");
        }
    }
}
