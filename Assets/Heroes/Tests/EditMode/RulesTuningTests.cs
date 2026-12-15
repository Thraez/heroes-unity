// RulesTuning writes boosts, shapes, wants, rarities and team-up numbers into the global rules data. Built from the code it
// must change nothing, so the parity fingerprints (FingerprintHashes in ParityTests.cs) still match; the code values are
// put back after every test.
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    public class RulesTuningTests
    {
        static string Fp(int? boss) => HeroesBot.FingerprintHash(boss);

        static RulesTuning FromCode() { var t = ScriptableObject.CreateInstance<RulesTuning>(); t.FillFromCode(); return t; }

        [TearDown] public void Restore() { RulesTuning.RestoreCodeDefaults(); RulesTuning.ClearCache(); }

        [Test]
        public void ParityHoldsWithDefaultTuningApplied()
        {
            var t = FromCode();
            try
            {
                Assert.Greater(t.ApplyToLogic(), 0);
                Assert.AreEqual(FingerprintHashes.RunOfThree, Fp(null));
                Assert.AreEqual(FingerprintHashes.HollowColossus, Fp(0));
                Assert.AreEqual(FingerprintHashes.RimeWarden, Fp(1));
                Assert.AreEqual(FingerprintHashes.VeilTyrant, Fp(2));
                Assert.AreEqual(FingerprintHashes.CinderSwarm, Fp(3));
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
            Assert.AreEqual(FingerprintHashes.RunOfThree, Fp(null));
            Assert.AreEqual(FingerprintHashes.HollowColossus, Fp(0));
        }

        [Test]
        public void TunedValuesReachRulesThenRestore()
        {
            var t = FromCode();
            try
            {
                double auto = Data.TeamupAuto, at = Data.BoostAt[0], step = Data.SpecialStepT; int cost = Data.Rar[0].Cost; var heal = Data.Shapes["square"].Heal;
                t.specialStep = step + 0.2;
                double bark = Data.BarkTake, mega = Data.BarkMegaTake, spring = Data.SpringHeal; t.barkTake = 0.25; t.barkMegaTake = 0.75; t.springHeal = 0.05;
                t.teamupAuto = auto + 0.5; t.boostAt[0] = 0.4; t.rarities[0].cost = cost + 1;
                foreach (var s in t.shapes) if (s.key == "square") s.heal = heal + 0.1;
                foreach (var b in t.boosts) if (b.key == "atk") b.name = "Tuned";
                t.ApplyToLogic();
                Assert.AreEqual(auto + 0.5, Data.TeamupAuto);
                Assert.AreEqual(0.25, Data.BarkTake); Assert.AreEqual(0.75, Data.BarkMegaTake); Assert.AreEqual(0.05, Data.SpringHeal);
                Assert.AreEqual(0.4, Data.BoostAt[0]);
                Assert.AreEqual(cost + 1, Data.Rar[0].Cost);
                Assert.AreEqual(heal + 0.1, Data.Shapes["square"].Heal);
                Assert.AreEqual("Tuned", Data.Boosts[0].Name);
                Assert.AreEqual(step + 0.2, Data.SpecialStepT, 1e-12, "the special step delay is tunable");
                RulesTuning.RestoreCodeDefaults();
                Assert.AreEqual(step, Data.SpecialStepT);
                Assert.AreEqual(bark, Data.BarkTake); Assert.AreEqual(mega, Data.BarkMegaTake); Assert.AreEqual(spring, Data.SpringHeal);
                Assert.AreEqual(auto, Data.TeamupAuto); Assert.AreEqual(at, Data.BoostAt[0]); Assert.AreEqual(cost, Data.Rar[0].Cost);
                Assert.AreEqual(heal, Data.Shapes["square"].Heal); Assert.AreEqual("Sharpen", Data.Boosts[0].Name);
            }
            finally { Object.DestroyImmediate(t); }
        }
    }
}
