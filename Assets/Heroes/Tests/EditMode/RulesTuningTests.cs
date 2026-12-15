// RulesTuning writes boosts, shapes, wants, rarities and team-up numbers into the global rules data. Built from the code it
// must change nothing, so the parity fingerprints still match; the code values are put back after every test.
using System.Security.Cryptography;
using System.Text;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    public class RulesTuningTests
    {
        // Same as ParityTests.Fp (private there): md5 of the bot fingerprint.
        static string Fp(int? boss)
        {
            var sb = new StringBuilder();
            var bot = new HeroesBot { Boss = boss, Log = s => sb.Append(s).Append('\n') };
            bot.Fingerprint();
            using (var md5 = MD5.Create())
            {
                var h = md5.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                var o = new StringBuilder(); foreach (var b in h) o.Append(b.ToString("x2")); return o.ToString();
            }
        }

        static RulesTuning FromCode() { var t = ScriptableObject.CreateInstance<RulesTuning>(); t.FillFromCode(); return t; }

        [TearDown] public void Restore() { RulesTuning.RestoreCodeDefaults(); RulesTuning.ClearCache(); }

        [Test]
        public void ParityHoldsWithDefaultTuningApplied()
        {
            var t = FromCode();
            try
            {
                Assert.Greater(t.ApplyToLogic(), 0);
                Assert.AreEqual("e4c62290f93e2e2d7dbee073e1d00593", Fp(null));
                Assert.AreEqual("a645088fe76670ff0a914e940fb5300e", Fp(0));
                Assert.AreEqual("74c923b7f8a3c2361ed54f6e09d669fb", Fp(1));
                Assert.AreEqual("898b975b9074068e5c9a3675055683d7", Fp(2));
                Assert.AreEqual("43c3e7c8c8f6d9d7ca5b00a0afd3f19a", Fp(3));
            }
            finally { Object.DestroyImmediate(t); }
        }

        // The asset on disk (made by BuildAll) is meant to match the code; skipped until it exists.
        [Test]
        public void ParityHoldsWithResourcesAssetApplied()
        {
            RulesTuning.ClearCache();
            var t = RulesTuning.I;
            if (t == null) Assert.Ignore("Resources/RulesTuning.asset not built yet (Heroes/Data/Build assets from code defaults).");
            t.ApplyToLogic();
            Assert.AreEqual("e4c62290f93e2e2d7dbee073e1d00593", Fp(null));
            Assert.AreEqual("a645088fe76670ff0a914e940fb5300e", Fp(0));
        }

        [Test]
        public void TunedValuesReachRulesThenRestore()
        {
            var t = FromCode();
            try
            {
                double auto = Data.TeamupAuto, at = Data.BoostAt[0], step = Data.SpecialStepT; int cost = Data.Rar[0].Cost; var heal = Data.Shapes["square"].Heal;
                t.specialStep = step + 0.2;
                t.teamupAuto = auto + 0.5; t.boostAt[0] = 0.4; t.rarities[0].cost = cost + 1;
                foreach (var s in t.shapes) if (s.key == "square") s.heal = heal + 0.1;
                foreach (var b in t.boosts) if (b.key == "atk") b.name = "Tuned";
                t.ApplyToLogic();
                Assert.AreEqual(auto + 0.5, Data.TeamupAuto);
                Assert.AreEqual(0.4, Data.BoostAt[0]);
                Assert.AreEqual(cost + 1, Data.Rar[0].Cost);
                Assert.AreEqual(heal + 0.1, Data.Shapes["square"].Heal);
                Assert.AreEqual("Tuned", Data.Boosts[0].Name);
                Assert.AreEqual(step + 0.2, Data.SpecialStepT, 1e-12, "the special step delay is tunable");
                RulesTuning.RestoreCodeDefaults();
                Assert.AreEqual(step, Data.SpecialStepT);
                Assert.AreEqual(auto, Data.TeamupAuto); Assert.AreEqual(at, Data.BoostAt[0]); Assert.AreEqual(cost, Data.Rar[0].Cost);
                Assert.AreEqual(heal, Data.Shapes["square"].Heal); Assert.AreEqual("Sharpen", Data.Boosts[0].Name);
            }
            finally { Object.DestroyImmediate(t); }
        }
    }
}
