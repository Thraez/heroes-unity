using System;
using System.Collections.Generic;
using NUnit.Framework;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;

namespace Heroes.Tests.EditMode
{
    public class ScreensTests
    {
        // Values computed by running dayInfo() from heroes.html in node for these dates.
        [TestCase(2026, 12, 13, 170446509, "0,1,2,2,1")]
        [TestCase(2026, 12, 14, 153668890, "2,0,2,0,0")]
        [TestCase(2025, 1, 1, 828344863, "2,1,0,1,1")]
        [TestCase(2027, 7, 4, 576686498, "1,2,1,0,1")]
        public void DayInfoMatchesTheHtml(int y, int m, int d, int seed, string team)
        {
            var day = DailyFight.For(new DateTime(y, m, d));
            Assert.AreEqual(seed, day.Seed);
            Assert.AreEqual(team, string.Join(",", day.Team));
        }

        [Test]
        public void DayInfoIsStableForADateAndDiffersAcrossDates()
        {
            var a = DailyFight.For(new DateTime(2026, 12, 13, 1, 0, 0));
            var b = DailyFight.For(new DateTime(2026, 12, 13, 23, 59, 0));
            Assert.AreEqual(a.Seed, b.Seed); CollectionAssert.AreEqual(a.Team, b.Team);
            var seeds = new HashSet<int>(); var teams = new HashSet<string>();
            for (int i = 0; i < 20; i++) { var x = DailyFight.For(new DateTime(2026, 12, 1).AddDays(i)); seeds.Add(x.Seed); teams.Add(string.Join(",", x.Team)); }
            Assert.AreEqual(20, seeds.Count); Assert.Greater(teams.Count, 5);
        }

        [Test]
        public void DailyTeamPowerIsTenToTwelve()
        {
            for (int i = 0; i < 40; i++)
            {
                var x = DailyFight.For(new DateTime(2026, 1, 1).AddDays(i)); int cost = DailyFight.Cost(x.Team);
                Assert.That(cost, Is.InRange(Data.Budget - 2, Data.Budget));
            }
        }

        [Test]
        public void ParValuesMatchTheHtml()
        {
            int[] solo = { 70, 62, 67, 55 };
            for (int b = 0; b < 4; b++)
            {
                var g = Rules.NewGame(new GameOptions { Seed = 5, Team = TeamPick.Picks(1, 1, 1, 1, 1), Boss = b, Lab = new Lab() });
                Assert.AreEqual(solo[b], g.par, "boss " + b);
            }
            var run = Rules.NewGame(new GameOptions { Seed = 5, Team = TeamPick.Picks(1, 1, 1, 1, 1), Boss = null, Lab = new Lab() });
            Assert.AreEqual(70 + 100 + 120, run.par);
        }

        [Test]
        public void StarsFollowTheHtmlRule()
        {
            // A real bot fight: 1 star for a win, +1 if no hero fell, +1 if moves <= par, none for a loss.
            var bot = new HeroesBot { Boss = 0, Log = s => { } };
            var r = bot.Run(11, TeamPick.Picks(1, 1, 1, 1, 1), true);
            int expect = r.won ? 1 + (r.fell ? 0 : 1) + (r.made <= r.game.par ? 1 : 0) : 0;
            Assert.AreEqual(expect, r.game.stars);
            Assert.AreEqual(r.won ? Math.Floor(Data.ScoreBase / Math.Max(1, r.made) * (1 + 0.25 * r.game.nCon)) : 0, r.game.score);
        }

        [Test]
        public void PauseSaysWhereTheFightIs()
        {
            var run = Rules.NewGame(new GameOptions { Seed = 1, Team = TeamPick.Picks(1, 1, 1, 1, 1) });
            Assert.AreEqual("Boss 1 of 3, no moves yet", PauseScreen.Where(run));
            run.made = 9; run.stage = 1; Assert.AreEqual("Boss 2 of 3, move 9", PauseScreen.Where(run));
            var one = Rules.NewGame(new GameOptions { Seed = 1, Team = TeamPick.Picks(1, 1, 1, 1, 1), Boss = 0 });
            one.made = 9; Assert.AreEqual("Move 9", PauseScreen.Where(one));
        }

        [Test]
        public void ResultsLines()
        {
            Assert.AreEqual("5 Dec", FightText.ShortDate(new DayInfo { Ds = "2026-12-05" }));
            Assert.AreEqual("Best with this team: score 1,851, 1 star, 54 moves, hit 992, chain 4", FightText.BestLine(new BestRecord { Score = 1851, Stars = 1, Moves = 54, Hit = 992, Chain = 4 }));
            Assert.AreEqual("Best with this team: hit 0, chain 0", FightText.BestLine(new BestRecord()), "a team that never won has no score, stars or moves to show");
            Assert.AreEqual("Vessa", FightText.FirstName("Vessa Coalheart")); Assert.AreEqual("Vessa", FightText.FirstName("Vessa"));
            var first = new System.Collections.Generic.HashSet<string>();
            foreach (var colour in Data.Heroes) foreach (var h in colour) Assert.IsTrue(first.Add(FightText.FirstName(h.Name)), "two heroes are called " + FightText.FirstName(h.Name));
        }

        [Test]
        public void StarGlyphsAndResultText()
        {
            Assert.AreEqual("\u2605\u2605\u2606", FightText.StarGlyphs(2));
            Assert.AreEqual("\u2606\u2606\u2606", FightText.StarGlyphs(0));
            var g = Rules.NewGame(new GameOptions { Seed = 5, Team = TeamPick.Picks(1, 1, 1, 1, 1), Boss = 0, Lab = new Lab() });
            g.won = true; g.made = 42;
            Assert.AreEqual("The Hollow Colossus is down in 42 moves", FightText.Header(g));
            g.won = false;
            Assert.AreEqual("Your team fell to The Hollow Colossus", FightText.Header(g));
            Assert.AreEqual("1:05", FightText.MmSs(65.9));
            var run = Rules.NewGame(new GameOptions { Seed = 5, Team = TeamPick.Picks(1, 1, 1, 1, 1), Boss = null, Lab = new Lab() });
            run.won = true; run.made = 100; Assert.AreEqual("All three bosses down in 100 moves", FightText.Header(run));
            run.won = false; run.stage = 1; Assert.AreEqual("Your team fell to boss 2 of 3", FightText.Header(run));
        }

        [Test]
        public void DailyTextHasTheSameShapeAsTheHtml()
        {
            var g = Rules.NewGame(new GameOptions { Seed = 5, Team = TeamPick.Picks(1, 1, 1, 1, 1), Boss = null, Lab = new Lab() });
            g.won = true; g.made = 120; g.stars = 2; g.bestHit = 800; g.team[2].Hp = 0;
            var day = new DayInfo { Ds = "2026-12-13", Seed = 1, Team = new[] { 1, 1, 1, 1, 1 } };
            string t = FightText.DailyText(day, g, new[] { "boosts", "wants" });
            StringAssert.StartsWith("Heroes daily 2026-12-13: won in 120 moves, best hit 800, \u2605\u2605\u2606 (lab: boosts, wants)\n", t);
            StringAssert.EndsWith("\U0001F7E5\U0001F7E6\u2B1B\U0001F7E8\U0001F7EA", t);
        }

        [Test]
        public void EverySettingIsInExactlyOnePanel()
        {
            var s = HeroesSettings.CreateWithCodeDefaults();
            var shortList = SettingsPanel.Entries(s); var labList = LabPanel.Entries(s);
            foreach (var info in s.All())
            {
                int n = 0;
                foreach (var x in shortList) if (x.key == info.key) n++;
                foreach (var x in labList) if (x.key == info.key) n++;
                Assert.AreEqual(1, n, info.key);
            }
            Assert.AreEqual(s.All().Count, shortList.Count + labList.Count);
        }

        [Test]
        public void ShortPanelStaysShort()
        {
            var s = HeroesSettings.CreateWithCodeDefaults();
            Assert.LessOrEqual(SettingsPanel.Entries(s).Count, SettingsPanel.MaxRows);
            foreach (var i in SettingsPanel.Entries(s)) Assert.IsTrue(i.favourite || i.group == SettingGroup.Settings, i.key);
        }

        [Test]
        public void LabPanelHeadingsCoverEverySetting()
        {
            var s = HeroesSettings.CreateWithCodeDefaults();
            foreach (var i in LabPanel.Entries(s)) Assert.Contains(LabPanel.SectionOf(i), LabPanel.Sections);
        }

        [Test]
        public void LabHasAChipAndSomethingInItForEverySection()
        {
            var s = HeroesSettings.CreateWithCodeDefaults(); var list = LabPanel.Entries(s);
            Assert.AreEqual(LabPanel.Sections.Length + 2, LabPanel.Chips.Length, "one chip per setting section, then Tutorial and Previews");
            foreach (var sec in LabPanel.Sections) Assert.IsTrue(list.Exists(i => LabPanel.SectionOf(i) == sec), sec + " is empty");
            var pieces = list.Find(i => i.key == "heropieces");
            Assert.IsNotNull(pieces, "the hero pieces switch is missing"); Assert.AreEqual(LabPanel.Sections[0], LabPanel.SectionOf(pieces));
        }

        [Test]
        public void TutorialLinesUseTheWordsOfTheFightScreen()
        {
            // the asset on disk may still hold the lines from before the daze meter; what the game shows may not
            var k = Tuning<TutorialTuning>.I;
            StringAssert.Contains("daze meter", TutorialTuning.Now(k.breakText)); StringAssert.Contains("red ring", TutorialTuning.Now(k.lineText));
            StringAssert.Contains("dazed", TutorialCoach.HintText("break"));
            Assert.AreEqual("My own words", TutorialTuning.Now("My own words"));
            StringAssert.Contains("Ember", string.Format(k.heroNamedText, "Ember", "Vessa"));
        }

        [Test]
        public void WeakAndResistedColoursFollowTheRules()
        {
            // The Colossus is Grove: Ember beats Grove (x1.5), and Grove beats Tide, so Tide hits it x0.75.
            Assert.AreEqual("Ember", MenuText.Weak(Data.Bosses[0])); Assert.AreEqual("Tide", MenuText.Resists(Data.Bosses[0]));
            Assert.AreEqual("Dusk", MenuText.Weak(Data.Bosses[2])); Assert.AreEqual("", MenuText.Resists(Data.Bosses[2]), "Sun and Dusk beat each other");
        }
    }
}
