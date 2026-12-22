using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Logic.Bots;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    /// <summary>Lab switch "Long chains speed up": the same fight, sooner.</summary>
    public class QuickChainTests
    {
        const string Full = "elements,teamup,break,pieces,fusion,heropieces,hpstart,combo,chaintaper,counter";

        static (double dealt, int made, bool won, int rng, double t, int longest) Fight(string lab, int seed)
        {
            var bot = new HeroesBot { Lab = Lab.Parse(lab), Boss = seed % 4, Log = _ => { } };
            var r = bot.Run(seed, new[] { TeamPick.Of(0), TeamPick.Of(0), TeamPick.Of(0), TeamPick.Of(1), TeamPick.Of(0) }, true);   // no Rush: its clock is real time
            return (r.dealt, r.made, r.won, r.game.rnd.State, r.t, r.chain);
        }

        [Test]
        public void EveryFightEndsTheSameOnlySooner()
        {
            int sooner = 0;
            for (int seed = 1; seed <= 24; seed++)
            {
                var a = Fight(Full, seed); var b = Fight(Full + ",quickchain", seed); var c = Fight(Full + ",fuselink", seed);
                Assert.AreEqual(a.dealt, b.dealt, 1e-9, "damage, seed " + seed); Assert.AreEqual(a.made, b.made, "moves, seed " + seed);
                Assert.AreEqual(a.won, b.won, "result, seed " + seed); Assert.AreEqual(a.rng, b.rng, "random state, seed " + seed);
                Assert.AreEqual(a.dealt, c.dealt, 1e-9, "fuselink damage, seed " + seed); Assert.AreEqual(a.rng, c.rng, "fuselink random state, seed " + seed);
                Assert.LessOrEqual(b.t, a.t + 1e-6); if (b.t < a.t - 0.05) sooner++;
            }
            Assert.Greater(sooner, 4, "few fights got shorter");   // this bot takes the biggest match, so only some of its fights reach four links
        }

        /// <summary>The wait after each link of one long chain: three at full length, then shorter down to the floor, the last at full length again.</summary>
        [Test]
        public void ThreeLinksKeepTheirPaceLaterOnesShortenAndTheLastWaitsInFull()
        {
            for (int seed = 1; seed < 400; seed++)
            {
                var g = Rules.NewGame(new GameOptions { Seed = seed, Boss = 0, Mode = "moves", Lab = Lab.Parse("fusion,combo,quickchain") });   // no hero pieces: their free steps make no match
                for (int move = 0; move < 30 && !g.over; move++)
                {
                    for (int i = 0; i < 2000 && !g.over && !Rules.CanSwap(g); i++) { Rules.Step(g, 1.0 / 60); g.ev.Clear(); }
                    if (g.over) break;
                    bool did = false; for (int j = 24; j >= 0 && !did; j--) { if (j % 5 != 4) did = Rules.SwapGems(g, j, j + 1); if (!did && j < 20) did = Rules.SwapGems(g, j, j + 5); }
                    if (!did) break;
                    var waits = new List<double>(); int links = 0;
                    for (int i = 0; i < 20000 && g.res != null && !g.over; i++) { Rules.Step(g, 1.0 / 60); g.ev.Clear(); if (g.res != null && g.res.Chain > links) { links = g.res.Chain; waits.Add(g.res.T); } }
                    if (waits.Count < 8 || g.over) continue;
                    for (int i = 0; i < waits.Count - 1; i++) Assert.AreEqual(Data.StepT * System.Math.Max(Data.QuickFloor, 1 - Data.QuickStep * System.Math.Max(0, i - 2)), waits[i], 1e-9, "wait after link " + (i + 1));
                    Assert.AreEqual(Data.StepT, waits[waits.Count - 1], 1e-9, "the last link"); return;
                }
            }
            Assert.Fail("no chain of eight found");
        }
    }
}
