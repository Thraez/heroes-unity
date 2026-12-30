using System.Linq;
using System.Reflection;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests
{
    /// <summary>The version for players: what the Lab saved on the phone does not change play, and it is still there for a test build.</summary>
    public class PlayerVersionTests
    {
        const string Pre = "test.player.";
        SettingsStore lab;

        // A phone on which a tester moved every setting there is off its default.
        [SetUp]
        public void EverythingMoved()
        {
            PlayerVersion.ForceInTests = false; lab = new SettingsStore(HeroesSettings.I, Pre); lab.DeleteSaved();
            foreach (var i in lab.Defaults.All())
                if (i.kind == SettingKind.Toggle) lab.SetBool(i.key, !i.defaultOn); else if (i.kind == SettingKind.Number) lab.SetInt(i.key, i.defaultNumber == i.max ? i.min : i.max); else lab.SetString(i.key, i.choices.First(c => c != i.defaultChoice));
            lab.Team = Enumerable.Range(0, 5).Select(n => TeamPick.Pair(0, n % 4)).ToArray();
        }
        [TearDown] public void Clean() { PlayerVersion.ForceInTests = null; lab.DeleteSaved(); }

        static bool IsDefault(SettingsStore s, SettingInfo i) => i.kind == SettingKind.Toggle ? s.GetBool(i.key) == i.defaultOn : i.kind == SettingKind.Number ? s.GetInt(i.key) == i.defaultNumber : s.GetString(i.key) == i.defaultChoice;

        [Test]
        public void TheTestBuildIsTheOneWithoutTheDefine() { PlayerVersion.ForceInTests = null; Assert.IsFalse(PlayerVersion.On); }

        [Test]
        public void EverySettingIsOfferedOrOnItsDefault()
        {
            PlayerVersion.ForceInTests = true; var s = new SettingsStore(HeroesSettings.I, Pre).Load(); var rows = SettingsPanel.Entries(s.Defaults).Select(r => r.key).ToArray(); CollectionAssert.AreEqual(PlayerVersion.Rows, rows);
            foreach (var i in s.Defaults.All())
            {
                bool own = i.key == HeroesSettings.Boss || Data.Contracts.Any(c => c.Key == i.key);   // the boss page and the contracts sheet
                if (own) continue; Assert.AreEqual(!rows.Contains(i.key), IsDefault(s, i), i.key);
            }
            Assert.IsTrue(s.GetBool(HeroesSettings.Chapter), "the journey is the first page"); Assert.IsFalse(s.GetBool(HeroesSettings.AllOpen)); Assert.IsFalse(s.GetBool(HeroesSettings.TestButtons));
        }

        [Test]
        public void SavedLabSwitchesDoNotReachTheFight()
        {
            PlayerVersion.ForceInTests = true; var s = new SettingsStore(HeroesSettings.I, Pre).Load(); var fresh = new SettingsStore(HeroesSettings.I, Pre + "none.");
            var a = s.BuildOptions(1); var b = fresh.BuildOptions(1); foreach (var f in typeof(Lab).GetFields(BindingFlags.Public | BindingFlags.Instance)) Assert.AreEqual(f.GetValue(b.Lab), f.GetValue(a.Lab), f.Name);
            Assert.AreEqual(1, a.Level); Assert.AreEqual(0, a.Rank); Assert.AreEqual("moves", a.Mode); Assert.AreEqual(0, AbilityChoices.Picks(s).Length); Assert.AreEqual(0, AbilityChoices.Pieces(s).Length);
            foreach (var f in typeof(Lab).GetFields(BindingFlags.Public | BindingFlags.Instance)) if (f.FieldType == typeof(bool)) Assert.IsFalse((bool)f.GetValue(AbilityChoices.KitLab(s)) && !s.GetBool(f.Name), f.Name);
        }

        [Test]
        public void ATestBuildFindsItsSwitchesAgain()
        {
            PlayerVersion.ForceInTests = true; var s = new SettingsStore(HeroesSettings.I, Pre).Load(); bool sound = s.GetBool(HeroesSettings.Sound); s.SetBool(HeroesSettings.Sound, !sound);   // writes the whole save
            PlayerVersion.ForceInTests = false; var back = new SettingsStore(HeroesSettings.I, Pre).Load(); Assert.AreEqual(!sound, back.GetBool(HeroesSettings.Sound));
            foreach (var i in back.Defaults.All()) if (i.key != HeroesSettings.Sound && !Data.Contracts.Any(c => c.Key == i.key)) Assert.IsFalse(IsDefault(back, i), i.key);
        }

        // Bug hunt 6: Reset to defaults in the player version also wiped the Lab's choices, which nobody sees there.
        [Test]
        public void ResetToDefaultsLeavesWhatThePlayerCannotSee()
        {
            PlayerVersion.ForceInTests = true; var s = new SettingsStore(HeroesSettings.I, Pre).Load(); s.ResetToDefaults(); foreach (var i in s.Defaults.All()) Assert.IsTrue(IsDefault(s, i), i.key);
            PlayerVersion.ForceInTests = false; var back = new SettingsStore(HeroesSettings.I, Pre).Load();
            foreach (var i in back.Defaults.All()) Assert.AreEqual(PlayerVersion.Offers(i.key), IsDefault(back, i), i.key);
            Assert.IsTrue(back.Team[0].IsPair, "the Free picks team");
            back.ResetToDefaults(); foreach (var i in back.Defaults.All()) Assert.IsTrue(IsDefault(back, i), "in a test build it resets everything: " + i.key); Assert.IsFalse(back.Team[0].IsPair);
            PlayerVersion.ForceInTests = true; back.Team = TeamPick.Picks(0, 0, 0, 0, 0); back.ResetToDefaults(); Assert.AreEqual(1, back.Team[0].Pick, "a team the player picked is seen, so it goes back");
        }
    }
}
