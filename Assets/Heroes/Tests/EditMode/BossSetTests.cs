using System.Collections.Generic;
using NUnit.Framework;
using Heroes.Logic;
using Heroes.Presentation;

namespace Heroes.Tests
{
    /// <summary>The saved form of the picked bosses, and the fight options and best records that come from it.</summary>
    public class BossSetTests
    {
        const string Prefix = "bossset-test-";
        static SettingsStore Fresh() { var s = new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), Prefix); s.DeleteSaved(); return s.Load(); }

        [TearDown] public void Clean() { new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), Prefix).DeleteSaved(); }

        [Test]
        public void ValuesReadAndWrite()
        {
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, BossSet.Parse("run"));
            CollectionAssert.AreEqual(new[] { 0, 3 }, BossSet.Parse("3,0"));
            foreach (var bad in new[] { null, "", "4", "-1", "0,0", "a", "0," }) Assert.IsNull(BossSet.Parse(bad), bad);
            Assert.AreEqual("run", BossSet.Value(new[] { 2, 0, 1 }));
            Assert.AreEqual("0,1,2,3", BossSet.Value(new[] { 3, 2, 1, 0 }));
            Assert.AreEqual("2", BossSet.Value(new[] { 2 }));
            CollectionAssert.AreEqual(new[] { 1, 3 }, BossSet.Toggle(new[] { 3 }, 1));
            CollectionAssert.IsEmpty(BossSet.Toggle(new[] { 3 }, 3));
        }

        [Test]
        public void ASetIsSavedAndReachesTheFight()
        {
            var s = Fresh();
            Assert.IsTrue(s.SetString(HeroesSettings.Boss, "3,1")); Assert.IsFalse(s.SetString(HeroesSettings.Boss, "1,9"));
            var s2 = new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), Prefix).Load();
            Assert.AreEqual("1,3", s2.GetString(HeroesSettings.Boss));
            CollectionAssert.AreEqual(new[] { 1, 3 }, Rules.NewGame(s2.BuildOptions(1)).fights);
            s2.SetString(HeroesSettings.Boss, "2"); var o = s2.BuildOptions(1);
            Assert.AreEqual(2, o.Boss); Assert.IsNull(o.Bosses); Assert.IsTrue(Rules.NewGame(o).single);
            s2.SetString(HeroesSettings.Boss, "run"); o = s2.BuildOptions(1);
            Assert.IsNull(o.Boss); Assert.IsNull(o.Bosses);
        }

        [Test]
        public void EachSetKeepsItsOwnBest()
        {
            var s = Fresh(); var keys = new HashSet<string>();
            foreach (var v in new[] { "0", "run", "0,3", "0,1,2,3" }) { s.SetString(HeroesSettings.Boss, v); Assert.IsTrue(keys.Add(s.BestKeyFor(Rules.NewGame(s.BuildOptions(1)))), v); }
            s.SetString(HeroesSettings.Boss, "0,3");
            s.RecordFight(s.BestKeyFor(Rules.NewGame(s.BuildOptions(1))), true, 100, 2, 40, 10, 3);
            Assert.AreEqual(40, s.BestForSet(new[] { 0, 3 }).Moves);
            Assert.IsNull(s.BestForRun()); Assert.IsNull(s.BestForBoss(0)); Assert.IsNull(s.BestForSet(new[] { 0, 1, 2, 3 }));
        }
    }
}
