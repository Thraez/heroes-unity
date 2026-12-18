using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;

namespace Heroes.Tests.EditMode
{
    /// <summary>Bug hunt 15 Dec, menus and game flow: the stepper that kept an old number, and launcher fights that wrote saved bests.</summary>
    public class HuntMenuTests
    {
        const string Prefix = "hunttest.";

        static SettingsStore NewStore() { var s = new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), Prefix); s.DeleteSaved(); return s.Load(); }

        [TearDown] public void TearDown() { new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), Prefix).DeleteSaved(); }

        // Volume 10, Reset to defaults shows 8, press minus: 7 (it gave 9, because the row stepped from the number it was built with).
        [Test]
        public void StepperStepsFromTheShownValueAfterASet()
        {
            var host = new GameObject("StepperHost", typeof(RectTransform));
            try
            {
                int saved = -1;
                var row = UiKit.StepperRow(host.transform, UiTheme.I, "soundvolume", "Sound volume", "", 0, 10, 10, v => saved = v);
                row.Set(8);                                   // what a refresh after Reset to defaults does
                row.minus.button.onClick.Invoke();
                Assert.AreEqual(7, saved);
                Assert.AreEqual(7, row.Current);
                row.Set(3);
                row.plus.button.onClick.Invoke();
                Assert.AreEqual(4, saved);
            }
            finally { Object.DestroyImmediate(host); }
        }

        static Game RealFight()
        {
            var bot = new HeroesBot { Boss = 0, Log = s => { } };
            return bot.Run(11, TeamPick.Picks(1, 1, 1, 1, 1), true).game;
        }

        [Test]
        public void LauncherFightLeavesBestsAndFeatsAlone()
        {
            var s = NewStore(); var g = RealFight();
            string key = s.BestKeyFor(g);
            var u = ResultsScreen.Tally(s, g, false, out var earned, out var fresh);
            Assert.IsNull(s.GetBest(key), "a launcher fight wrote a best");
            Assert.AreEqual(0, s.FeatCount, "a launcher fight wrote a feat");
            Assert.AreEqual(0, fresh.Count);
            Assert.IsFalse(u.NewScore || u.NewStars || u.NewMoves || u.NewHit || u.NewChain);
            Assert.IsNotNull(u.Best);
            // a reload of the saved values sees nothing either
            Assert.IsNull(new SettingsStore(s.Defaults, Prefix).Load().GetBest(key));
        }

        [Test]
        public void NormalFightStillRecordsBests()
        {
            var s = NewStore(); var g = RealFight();
            string key = s.BestKeyFor(g);
            var u = ResultsScreen.Tally(s, g, true, out var earned, out var fresh);
            Assert.IsNotNull(s.GetBest(key));
            Assert.IsTrue(u.NewHit || g.bestHit <= 0);
            Assert.AreEqual(fresh.Count, s.FeatCount);
        }

        // Finding 7: Riptide counts at most Data.RiptideCap Tide gems, and every text of it says so (0 is no cap).
        [Test]
        public void RiptideTextsSayTheCap()
        {
            int was = Data.RiptideCap;
            try
            {
                var sps = AbilitySets.Old.Concat(AbilitySets.Batch1).Where(e => e.sp.Kind == "nukex").Select(e => e.sp).ToList();
                Assert.AreEqual(2, sps.Count);
                foreach (int cap in new[] { 8, 5, 0 })
                {
                    Data.RiptideCap = cap;
                    foreach (var sp in sps)
                    {
                        var h = new HeroDef { Name = "Oska Deepfang", Sp = sp };
                        foreach (var text in new[] { Data.Words(sp.Text, sp), MenuText.Ability(h, null, null) })
                        {
                            if (cap > 0) StringAssert.Contains("up to " + cap, text, "cap " + cap);
                            else StringAssert.DoesNotContain("up to", text);
                            StringAssert.DoesNotContain("#", text);
                        }
                    }
                }
            }
            finally { Data.RiptideCap = was; }
        }

        // Finding 8: the saved result goes under the level and rank the fight was played at, not what the settings say now.
        [Test]
        public void ResultKeyUsesTheFightsLevelAndRank()
        {
            var s = NewStore();
            s.SetInt(HeroesSettings.Level, 1); s.SetInt(HeroesSettings.Rank, 0);
            var g = Rules.NewGame(new GameOptions { Seed = 3, Boss = 0, Mode = "moves", Lab = new Lab(), Team = TeamPick.Picks(1, 1, 1, 1, 1), Level = 5, Rank = 2 });
            StringAssert.EndsWith("|L5R2", s.BestKeyFor(g), "level and rank changed in the Lab mid-fight");
            // the daily fight is always level 1, rank 0, whatever the settings say
            s.SetInt(HeroesSettings.Level, 7); s.SetInt(HeroesSettings.Rank, 3);
            g = Rules.NewGame(new GameOptions { Seed = 3, Mode = "moves", Lab = new Lab(), Team = TeamPick.Picks(1, 1, 1, 1, 1), Level = 1, Rank = 0 });
            StringAssert.DoesNotContain("|L", s.BestKeyFor(g));
        }

        // Hero and blast combos follow the piece power, so the switch text names the powers, not only the heroes.
        [Test]
        public void HeroAndBlastCombosTextNamesThePowers()
        {
            var text = Data.LabSwitches.First(s => s.Key == "specialcombo").Text;
            StringAssert.Contains("Moth", text); StringAssert.Contains("piece power", text);
            StringAssert.DoesNotContain("Wren sends a second moth", text);
        }
    }
}
