using System;
using System.Linq;
using System.Reflection;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    /// <summary>Today's fight: what a date gives, that no setting changes it, and what is remembered of it.</summary>
    public class DailyTests
    {
        const string Pre = "test.daily.";
        [SetUp, TearDown] public void Clean() { DailyFight.Clock = null; PlayerPrefs.DeleteKey(Pre + DailyStore.Pref); new SettingsStore(HeroesSettings.I, Pre).DeleteSaved(); }

        static string Names(DayInfo d) => string.Join(" ", d.Team.Select((p, c) => FightText.FirstName(Data.Heroes[c][p].Name)));
        static string Same(DayInfo d) => d.Ds + "|" + d.Seed + "|" + d.Boss + "|" + string.Join(",", d.Team);

        // Three dates pinned, so everyone gets the same fight whatever phone they play on. A change to the heroes the game offers,
        // to DailyTuning or to the recipe changes these: then write the new ones here.
        [TestCase(2026, 12, 30, 422404984, 0, "Pyra Oska Moss Garro Quill")]
        [TestCase(2026, 12, 31, 405627365, 3, "Brann Mirel Lio Orrin Wren")]
        [TestCase(2027, 1, 1, 343007833, 1, "Pyra Pell Thorne Garro Ione")]
        public void KnownDates(int y, int m, int d, int seed, int boss, string team)
        {
            var day = DailyFight.For(new DateTime(y, m, d)); Assert.AreEqual(seed, day.Seed); Assert.AreEqual(boss, day.Boss); Assert.AreEqual(team, Names(day));
        }

        [Test]
        public void AnUpdateThatOnlyChangesTheRulesIsAnotherFight()
        {
            var day = DailyFight.For(new DateTime(2026, 12, 30)); var k = UnityEngine.Object.Instantiate(Tuning<DailyTuning>.I); string was = DailyRecipe.Fingerprint(day, k); k.on += ",shapes";
            Assert.AreNotEqual(was, DailyRecipe.Fingerprint(day, k)); UnityEngine.Object.DestroyImmediate(k);
        }

        [Test]
        public void ADateGivesOneFightAllDay()
        {
            var a = DailyFight.For(new DateTime(2026, 12, 13, 0, 0, 0)); Assert.AreEqual(Same(a), Same(DailyFight.For(new DateTime(2026, 12, 13, 23, 59, 59))));
            var k = Tuning<DailyTuning>.I; var g = Rules.NewGame(DailyRecipe.Options(a, k)); var h = Rules.NewGame(DailyRecipe.Options(a, k));
            CollectionAssert.AreEqual(g.gems, h.gems); Assert.AreEqual(g.boss.Max, h.boss.Max);
        }

        [Test]
        public void TwoDaysRunningShareNoBossAndNoHero()
        {
            var k = Tuning<DailyTuning>.I; var was = DailyFight.For(new DateTime(2026, 6, 1)); var seen = new System.Collections.Generic.HashSet<string>(); var bosses = new int[Data.Bosses.Length];
            for (int i = 1; i < 800; i++)
            {
                var d = DailyFight.For(new DateTime(2026, 6, 1).AddDays(i)); Assert.AreNotEqual(was.Boss, d.Boss, d.Ds);
                for (int c = 0; c < 5; c++) { Assert.AreNotEqual(was.Team[c], d.Team[c], d.Ds + " colour " + c); Assert.Less(d.Team[c], Data.Offered(c)); seen.Add(c + ":" + d.Team[c]); }
                Assert.That(DailyRecipe.Cost(d.Team), Is.InRange(k.powerLeast, k.powerMost), d.Ds); bosses[d.Boss]++; was = d;
            }
            Assert.AreEqual(Enumerable.Range(0, 5).Sum(c => Data.Offered(c)), seen.Count, "every hero has a day"); foreach (int n in bosses) Assert.Greater(n, 120);
        }

        [Test]
        public void NothingSavedChangesIt()
        {
            var go = new GameObject("App"); go.SetActive(false);
            try
            {
                var app = go.AddComponent<HeroesApp>(); var day = DailyFight.For(new DateTime(2026, 12, 30)); app.Store = new SettingsStore(HeroesSettings.I, Pre); var a = app.BuildOptions(day);
                foreach (var i in app.Store.Defaults.All()) if (i.kind == SettingKind.Toggle) app.Store.SetBool(i.key, !i.defaultOn); else if (i.kind == SettingKind.Number) app.Store.SetInt(i.key, i.defaultNumber + 1);
                app.Store.SetString(HeroesSettings.AbilityKey(Data.Heroes[2][1].Name), "living"); var b = app.BuildOptions(day);
                foreach (var f in typeof(Lab).GetFields(BindingFlags.Public | BindingFlags.Instance)) Assert.AreEqual(f.GetValue(a.Lab), f.GetValue(b.Lab), f.Name);
                Assert.AreEqual(a.Seed, b.Seed); Assert.AreEqual(1, b.Level); Assert.AreEqual(0, b.Rank); Assert.AreEqual("moves", b.Mode); Assert.AreEqual(day.Boss, b.Boss); Assert.IsEmpty(b.Contracts); Assert.IsTrue(b.Abilities == null || b.Abilities.Length == 0); Assert.IsTrue(b.Pieces == null || b.Pieces.Length == 0);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        /// <summary>The switches of the day are the ones the game has on by default, and the boss brings his own rule.</summary>
        [Test]
        public void ItPlaysByTheDefaultsAndTheBossesRule()
        {
            var k = Tuning<DailyTuning>.I; var plain = new SettingsStore(HeroesSettings.I, Pre).BuildOptions(1).Lab; Assert.AreEqual(Data.Bosses.Length, k.bosses.Length);
            for (int b = 0; b < Data.Bosses.Length; b++)
            {
                var o = DailyRecipe.Options(new DayInfo { Ds = "2026-12-30", Seed = 5, Boss = b, Team = new int[5] }, k);
                foreach (var f in typeof(Lab).GetFields(BindingFlags.Public | BindingFlags.Instance)) if (f.FieldType == typeof(bool)) Assert.AreEqual((bool)f.GetValue(plain) || f.Name == ChapterData.Asks[b].rule, f.GetValue(o.Lab), b + " " + f.Name);
                var g = Rules.NewGame(o); Assert.IsTrue(g.single); Assert.AreEqual(Data.Bosses[b].Name, g.boss.D.Name); Assert.AreEqual(k.bosses[b].hp, g.boss.Max, 1); Assert.AreEqual(k.bosses[b].stars, g.par);
                Assert.IsTrue(new[] { Rules.RootsOn(o.Lab, g.boss.D), Rules.WallOn(o.Lab, g.boss.D), Rules.CurtainOn(o.Lab, g.boss.D), Rules.LureOn(o.Lab, g.boss.D) }[b], "his rule is not on");
            }
        }

        static Game Over(DayInfo day, bool won, int moves, int stars, double left = 0)
        {
            var g = Rules.NewGame(DailyRecipe.Options(day, Tuning<DailyTuning>.I)); g.over = true; g.won = won; g.made = moves; g.stars = stars; g.boss.Hp = g.boss.Max * left; return g;
        }

        [Test]
        public void TheBestOfTheDayIsKeptAndTheNextDayStartsClean()
        {
            var day = DailyFight.For(new DateTime(2026, 12, 30)); var next = DailyFight.For(new DateTime(2026, 12, 31));
            Assert.AreEqual("", DailyWords.Best(DailyStore.Of(day, Pre)));
            DailyStore.Record(day, Over(day, false, 30, 0, 0.4), true, Pre); var o = DailyStore.Record(day, Over(day, false, 30, 0, 0.119), true, Pre); Assert.AreEqual("Your closest try so far.", DailyWords.Compare(o)); Assert.AreEqual("Not won yet. Closest: 12% left.", DailyWords.Best(o.Best));
            o = DailyStore.Record(day, Over(day, true, 30, 3), true, Pre); StringAssert.Contains("first win", DailyWords.Compare(o));
            o = DailyStore.Record(day, Over(day, true, 27, 2), true, Pre); Assert.AreEqual("3 moves fewer than your best before.", DailyWords.Compare(o)); Assert.AreEqual(3, o.Best.Stars, "a win with a fallen hero takes no star away"); Assert.AreEqual("Won in 27 moves. Try for fewer.", DailyWords.Best(DailyStore.Of(day, Pre)));
            Assert.AreEqual("As good as your best: 27 moves.", DailyWords.Compare(DailyStore.Record(day, Over(day, true, 27, 2), true, Pre))); Assert.AreEqual("Your best is still 27 moves.", DailyWords.Compare(DailyStore.Record(day, Over(day, true, 41, 1), true, Pre))); StringAssert.Contains("still a win in 27", DailyWords.Compare(DailyStore.Record(day, Over(day, false, 9, 0, 0.9), true, Pre)));
            o = DailyStore.Record(day, Over(day, true, 2, 3), false, Pre); Assert.AreEqual("This fight was not saved.", DailyWords.Compare(o)); StringAssert.Contains("best of the day 27 moves", DailyWords.CopyLine(o)); Assert.AreEqual(27, DailyStore.Of(day, Pre).Moves, "a test button was used");

            Assert.AreEqual(0, DailyStore.Of(next, Pre).Tries); DailyStore.Record(next, Over(next, true, 35, 3), true, Pre); Assert.AreEqual(35, DailyStore.Of(next, Pre).Moves); Assert.AreEqual(0, DailyStore.Of(day, Pre).Tries);
        }

        // Bug hunt 6: a phone set back a day wrote that day's fight over the best of the newer one.
        [Test]
        public void AClockTurnedBackLeavesTheNewerDayAlone()
        {
            var day = DailyFight.For(new DateTime(2026, 12, 31)); var before = DailyFight.For(new DateTime(2026, 12, 30));
            DailyStore.Record(day, Over(day, true, 27, 3), true, Pre); var o = DailyStore.Record(before, Over(before, true, 20, 3), true, Pre);
            Assert.AreEqual(27, DailyStore.Of(day, Pre).Moves); Assert.AreEqual(1, DailyStore.Of(day, Pre).Tries); Assert.AreEqual(0, DailyStore.Of(before, Pre).Tries);
            Assert.IsFalse(o.Saved); Assert.AreEqual("This fight was not saved.", DailyWords.Compare(o)); Assert.AreEqual(Data.Bosses[before.Boss].Name, DailyWords.CopyLine(o), "it was won, so not \"not won yet\""); Assert.AreEqual("Your last fight was not saved.", DailyWords.Page(before, DailyStore.Of(before, Pre))); StringAssert.StartsWith("Won in 27 moves.", DailyWords.Page(day, DailyStore.Of(day, Pre)));
            // a clock that once stood years ahead does not hold back the days until then
            var far = DailyFight.For(new DateTime(2030, 1, 1)); DailyStore.Record(far, Over(far, true, 27, 3), true, Pre); Assert.IsTrue(DailyStore.Record(before, Over(before, true, 20, 3), true, Pre).Saved); Assert.AreEqual(20, DailyStore.Of(before, Pre).Moves); Assert.AreEqual("Not played yet.", DailyWords.Page(DailyFight.For(new DateTime(2026, 12, 29)), new DailyBest()));
            // a text that is no date holds nothing back
            PlayerPrefs.SetString(Pre + DailyStore.Pref, "{\"day\":\"zzz\",\"tries\":1}"); Assert.IsTrue(DailyStore.Record(before, Over(before, true, 20, 3), true, Pre).Saved); Assert.AreEqual(20, DailyStore.Of(before, Pre).Moves);
        }

        // Bug hunt 6: an update that changes the day's fight kept the best of the old one, a win in a fight nobody can play any more.
        [Test]
        public void ABestCountsOnlyForTheFightItWasMadeIn()
        {
            var day = DailyFight.For(new DateTime(2026, 12, 30)); var k = Tuning<DailyTuning>.I; DailyStore.Record(day, Over(day, true, 27, 3), true, Pre); Assert.AreEqual(27, DailyStore.Of(day, Pre).Moves);
            DailyTuning Changed(Action<DailyBoss> how) { var t = UnityEngine.Object.Instantiate(k); how(t.bosses[day.Boss]); return t; }
            foreach (var t in new[] { Changed(b => b.hp += 1), Changed(b => b.dmg += 0.1) }) { Assert.AreEqual(0, DailyStore.Of(day, Pre, t).Tries); UnityEngine.Object.DestroyImmediate(t); }
            var stars = Changed(b => b.stars++); Assert.AreEqual(1, DailyStore.Of(day, Pre, stars).Tries, "the fight is the same"); UnityEngine.Object.DestroyImmediate(stars);
            var team = (int[])day.Team.Clone(); team[2] = (team[2] + 1) % Data.Offered(2); Assert.AreEqual(0, DailyStore.Of(new DayInfo { Ds = day.Ds, Seed = day.Seed, Boss = day.Boss, Team = team }, Pre).Tries, "another hero");
            Assert.AreEqual(0, DailyStore.Of(new DayInfo { Ds = day.Ds, Seed = day.Seed, Boss = (day.Boss + 1) % 4, Team = day.Team }, Pre).Tries, "another boss");
            // a save from before the fingerprint
            PlayerPrefs.SetString(Pre + DailyStore.Pref, "{\"day\":\"2026-12-30\",\"tries\":2,\"stars\":3,\"moves\":27,\"left\":0}"); Assert.AreEqual(0, DailyStore.Of(day, Pre).Tries); Assert.AreEqual(1, DailyStore.Record(day, Over(day, true, 30, 3), true, Pre).Best.Tries);
        }

        [Test]
        public void ABrokenSaveIsAnEmptyDay()
        {
            foreach (var bad in new[] { "", "{", "[]", "{\"day\":5}", "{\"day\":\"2026-12-30\",\"recipe\":\"" + DailyRecipe.Fingerprint(DailyFight.For(new DateTime(2026, 12, 30)), Tuning<DailyTuning>.I) + "\",\"stars\":\"x\",\"moves\":-4}" }) { PlayerPrefs.SetString(Pre + DailyStore.Pref, bad); var b = DailyStore.Of(DailyFight.For(new DateTime(2026, 12, 30)), Pre); Assert.IsFalse(b.Won, bad); Assert.AreEqual(0, b.Moves, bad); }
            CollectionAssert.Contains(SettingsStore.AllPrefKeys, DailyStore.Pref);
        }

        [Test]
        public void MidnightBringsTheNextFight()
        {
            DailyFight.Clock = () => new DateTime(2026, 12, 31, 23, 59, 59); var a = DailyFight.Today(); DailyFight.Clock = () => new DateTime(2027, 1, 1, 0, 0, 0); var b = DailyFight.Today();
            Assert.AreEqual("2026-12-31", a.Ds); Assert.AreEqual("2027-01-01", b.Ds); Assert.AreNotEqual(a.Boss, b.Boss); Assert.AreEqual("Friday 1 January", DailyWords.Date(b));
        }
    }
}
