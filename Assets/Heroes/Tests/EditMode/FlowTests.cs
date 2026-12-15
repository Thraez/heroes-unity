using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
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

        // The catalog on disk is meant to match the code defaults, so applying it must not move the parity hash. The hashes are
        // the ones recorded in ParityTests.cs (FingerprintHashes); re-record them there, not here.
        // ApplyToLogic writes into the global Data; the code defaults are put back afterwards for the other tests.
        [Test]
        public void ParityHoldsAfterCatalogApply()
        {
            HeroesCatalog.ClearCache();
            var cat = HeroesCatalog.I;
            Assert.IsNotNull(cat, "Resources/HeroesCatalog is missing");
            try
            {
                Assert.Greater(cat.ApplyToLogic(), 0);
                Assert.AreEqual(FingerprintHashes.RunOfThree, HeroesBot.FingerprintHash(null));
                Assert.AreEqual(FingerprintHashes.HollowColossus, HeroesBot.FingerprintHash(0));
            }
            finally
            {
                for (int c = 0; c < Data.Heroes.Length; c++)
                    for (int p = 0; p < Data.Heroes[c].Length; p++) CopyBack(HeroesCatalog.CodeHero(c, p), Data.Heroes[c][p]);
                for (int i = 0; i < Data.Bosses.Length; i++) CopyBack(HeroesCatalog.CodeBoss(i), Data.Bosses[i]);
                HeroesCatalog.ClearCache();
            }
        }

        // Field by field into the live object, so references the rules hold stay valid. Nested defs and arrays are copied, not shared.
        static void CopyBack(object src, object dst)
        {
            foreach (var f in src.GetType().GetFields())
            {
                var v = f.GetValue(src);
                if (v is System.Array a) f.SetValue(dst, a.Clone());
                else if (v != null && (v is SpDef || v is SoloDef || v is MegaDef))
                {
                    var cur = f.GetValue(dst);
                    if (cur == null) { cur = System.Activator.CreateInstance(v.GetType()); f.SetValue(dst, cur); }
                    CopyBack(v, cur);
                }
                else f.SetValue(dst, v);
            }
        }
    }
}
