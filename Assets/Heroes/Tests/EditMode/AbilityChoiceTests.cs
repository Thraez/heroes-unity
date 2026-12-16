using System.Collections.Generic;
using NUnit.Framework;
using Heroes.Logic;
using Heroes.Presentation;

namespace Heroes.Tests.EditMode
{
    /// <summary>The Lab's ability switch: settings per hero, the picks they make, and that a pick never writes the hero data.</summary>
    public class AbilityChoiceTests
    {
        const string Prefix = "test.abilities.";
        const string Lio = "Lio Briarshot";

        static SettingsStore NewStore() { var s = new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), Prefix); s.DeleteSaved(); return s.Load(); }

        [TearDown] public void TearDown() { new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), Prefix).DeleteSaved(); }

        [Test]
        public void NoChoiceMakesNoPicks()
        {
            var s = NewStore();
            Assert.AreEqual(0, AbilityChoices.Picks(s).Length);
            Assert.AreEqual(0, AbilityChoices.Picks(h => null).Length);
            Assert.AreEqual(0, AbilityChoices.Picks(h => HeroesSettings.AbilityDefault).Length);
        }

        [Test]
        public void LioFeedPicksFeedAndLeavesTheDataAlone()
        {
            var def = Data.Heroes[2][2]; Assert.AreEqual(Lio, def.Name);
            string kindWas = def.Sp.Kind; double needWas = def.Need;
            var s = NewStore();
            Assert.IsTrue(s.SetString(HeroesSettings.AbilityKey(Lio), "feed"));
            var picks = AbilityChoices.Picks(s);
            Assert.AreEqual(1, picks.Length); Assert.AreEqual(Lio, picks[0].Hero); Assert.AreEqual("feed", picks[0].Sp.Kind);

            var g = Rules.NewGame(new GameOptions { Seed = 1, Team = TeamPick.Picks(1, 1, 2, 1, 1), Mode = "moves", Boss = 0, Contracts = new string[0], Lab = new Lab(), Abilities = picks });
            Assert.AreEqual(Lio, g.team[2].Name); Assert.AreEqual("feed", g.team[2].Sp.Kind);
            Assert.AreEqual(kindWas, Data.Heroes[2][2].Sp.Kind); Assert.AreEqual(needWas, Data.Heroes[2][2].Need);
            Assert.AreNotEqual("feed", kindWas, "the default should not already be feed, or this test proves nothing");

            // the choice is saved and read back
            Assert.AreEqual("feed", new SettingsStore(s.Defaults, Prefix).Load().GetString(HeroesSettings.AbilityKey(Lio)));
        }

        [Test]
        public void UnknownIdFallsBackToTheDefault()
        {
            Assert.AreEqual(0, AbilityChoices.Picks(h => h == Lio ? "no-such-ability" : null).Length);
            var s = NewStore();
            Assert.IsFalse(s.SetString(HeroesSettings.AbilityKey(Lio), "no-such-ability"));
            Assert.AreEqual(HeroesSettings.AbilityDefault, s.GetString(HeroesSettings.AbilityKey(Lio)));
            Assert.AreEqual(0, AbilityChoices.Picks(s).Length);
        }

        [Test]
        public void EveryVariantHeroHasALabSettingOutsideTheShortPanel()
        {
            var settings = HeroesSettings.CreateWithCodeDefaults();
            // an asset saved before a variant was added must not hide it
            settings.settings.Add(new SettingInfo { key = HeroesSettings.AbilityKey(Lio), kind = SettingKind.Choice, choices = new[] { "default" }, choiceLabels = new[] { "old" } });
            Assert.AreEqual(1, settings.All().FindAll(x => x.key == HeroesSettings.AbilityKey(Lio)).Count); Assert.Contains("longshot", settings.All().Find(x => x.key == HeroesSettings.AbilityKey(Lio)).choices);
            var shortKeys = settings.ShortPanel().ConvertAll(x => x.key);
            var heroes = new List<string>(AbilitySets.VariantHeroes());
            Assert.Greater(heroes.Count, 0); Assert.Contains(Lio, heroes);
            foreach (var hero in heroes)
            {
                var key = HeroesSettings.AbilityKey(hero); var i = settings.Info(key);
                Assert.IsNotNull(i, "no setting for " + hero);
                Assert.AreEqual(SettingKind.Choice, i.kind, key); Assert.AreEqual(SettingGroup.Lab, i.group, key); Assert.IsFalse(i.favourite, key);
                Assert.AreEqual(HeroesSettings.AbilityDefault, i.defaultChoice, key);
                Assert.AreEqual(AbilitySets.Variants(hero).Length + 1, i.choices.Length, key);
                Assert.AreEqual(i.choices.Length, i.choiceLabels.Length, key);
                foreach (var v in AbilitySets.Variants(hero)) Assert.Contains(v.id, i.choices);
                Assert.IsFalse(shortKeys.Contains(key), key + " is in the short panel");
                Assert.AreEqual(LabPanel.Sections[6], LabPanel.SectionOf(i), key);
                Assert.AreEqual(hero, AbilityChoices.HeroOfKey(key));
                Assert.IsFalse(string.IsNullOrEmpty(AbilityChoices.Describe(hero, HeroesSettings.AbilityDefault)), hero);
                foreach (var v in AbilitySets.Variants(hero)) Assert.IsFalse(string.IsNullOrEmpty(AbilityChoices.Describe(hero, v.id)), hero + " " + v.id);
            }
        }
    }
}
