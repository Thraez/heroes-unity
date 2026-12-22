// RulesTuning writes boosts, shapes, wants, rarities and team-up numbers into the global rules data. The code values are put
// back after every test.
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    public class RulesTuningTests
    {
        static RulesTuning FromCode() { var t = ScriptableObject.CreateInstance<RulesTuning>(); t.FillFromCode(); return t; }

        [TearDown] public void Restore() { RulesTuning.RestoreCodeDefaults(); RulesTuning.ClearCache(); }

        // Compared field by field, so a failure shows the number that moved. The old version played bot fights with every Lab
        // switch off, where most of these numbers are never used.
        [Test]
        public void AssetOnDiskMatchesTheCode()
        {
            RulesTuning.ClearCache();
            var t = RulesTuning.I;
            Assert.IsNotNull(t, "Resources/RulesTuning is missing (Heroes/Data/Build assets from code defaults)");
            var code = FromCode();
            try { Assert.AreEqual(JsonUtility.ToJson(code, true), JsonUtility.ToJson(t, true)); }
            finally { Object.DestroyImmediate(code); }
        }

        [Test]
        public void ChainRunAndChargeNumbersAreTunable()
        {
            var t = FromCode();
            try
            {
                int to = Data.ChainGrowTo; double late = Data.ChainLateGain, most = Data.ChainChargeMax, run = Data.RunDmg, daze = Data.BrkAb, shell = Data.ShellCharge;
                // an asset made before these fields existed keeps the field defaults, so those have to be the code values
                var old = ScriptableObject.CreateInstance<RulesTuning>();
                try { Assert.AreEqual(new[] { to, late, most, run, daze, shell }, new[] { old.chainGrowTo, old.chainLateGain, old.chainChargeMax, old.runDmg, old.dazePerCast, old.shellCharge }); }
                finally { Object.DestroyImmediate(old); }
                Assert.AreEqual(Data.RageAfter, t.rageAfter); Assert.AreEqual(Data.RageGrow, t.rageGrow);
                t.chainGrowTo = to + 2; t.chainLateGain = late + 0.1; t.chainChargeMax = most + 1; t.runDmg = run + 1; t.dazePerCast = daze + 0.1; t.shellCharge = shell + 1; t.ApplyToLogic();
                Assert.AreEqual(new[] { to + 2, late + 0.1, most + 1, run + 1, daze + 0.1, shell + 1 }, new[] { Data.ChainGrowTo, Data.ChainLateGain, Data.ChainChargeMax, Data.RunDmg, Data.BrkAb, Data.ShellCharge });
                RulesTuning.RestoreCodeDefaults();
                Assert.AreEqual(new[] { to, late, most, run, daze, shell }, new[] { Data.ChainGrowTo, Data.ChainLateGain, Data.ChainChargeMax, Data.RunDmg, Data.BrkAb, Data.ShellCharge });
            }
            finally { Object.DestroyImmediate(t); }
        }

        // The seven hero pieces that got a power last: an asset without these fields keeps the field defaults, so those have to
        // be the code values, and a tuned number reaches the rules and comes back.
        [Test]
        public void PiecePowerNumbersAreTunable()
        {
            var names = new[] { ("hearthBurn", "HearthBurn"), ("hookPull", "HookPull"), ("stoneHit", "StoneHit"), ("dittoMul", "DittoMul"), ("fangBite", "FangBite"), ("seedShield", "SeedShield") };
            var t = FromCode(); var old = ScriptableObject.CreateInstance<RulesTuning>();
            try
            {
                foreach (var (field, name) in names)
                {
                    var f = typeof(RulesTuning).GetField(field); var d = typeof(Data).GetField(name); double code = System.Convert.ToDouble(d.GetValue(null));
                    Assert.AreEqual(code, System.Convert.ToDouble(f.GetValue(old)), field + ": the field default is not the code value");
                    f.SetValue(t, System.Convert.ChangeType(code + 1, f.FieldType)); t.ApplyToLogic(); Assert.AreEqual(code + 1, System.Convert.ToDouble(d.GetValue(null)), name);
                    RulesTuning.RestoreCodeDefaults(); Assert.AreEqual(code, System.Convert.ToDouble(d.GetValue(null)), name);
                }
            }
            finally { Object.DestroyImmediate(t); Object.DestroyImmediate(old); }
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
