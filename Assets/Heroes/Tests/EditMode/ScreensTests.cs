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
        // Known dates and their daily fight, so everyone gets the same one whatever machine they play on.
        [TestCase(2026, 12, 13, 170446509, "0,1,2,2,1")]
        [TestCase(2026, 12, 14, 153668890, "2,0,2,0,0")]
        [TestCase(2025, 1, 1, 828344863, "2,1,0,1,1")]
        [TestCase(2027, 7, 4, 576686498, "1,2,1,0,1")]
        public void DailyFightForKnownDates(int y, int m, int d, int seed, string team)
        {
            var day = DailyFight.For(new DateTime(y, m, d));
            Assert.AreEqual(seed, day.Seed);
            Assert.AreEqual(team, string.Join(",", day.Team));
        }

        [Test]
        public void ResultsWaitForTheCheerAndATapSkipsIt()
        {
            var t = UnityEngine.ScriptableObject.CreateInstance<UiTheme>();
            Assert.IsFalse(HeroesApp.ResultsDue(1f, -1, true, t), "a lost fight waits its short time"); Assert.IsTrue(HeroesApp.ResultsDue(t.resultsDelay, -1, false, t));
            Assert.IsFalse(HeroesApp.ResultsDue(2f, 0, false, t), "the boss still falls"); Assert.IsFalse(HeroesApp.ResultsDue(2.5f, 1.7f, false, t)); Assert.IsTrue(HeroesApp.ResultsDue(2.5f, 1.8f, false, t));
            Assert.IsTrue(HeroesApp.ResultsDue(1f, t.resultsTap, true, t), "a tap"); Assert.IsFalse(HeroesApp.ResultsDue(1f, 0.4f, true, t), "the cheer has only begun");
            foreach (float since in new[] { 0.1f, 0.3f, 1f, 3f }) Assert.IsFalse(HeroesApp.ResultsDue(since, 0, true, t), "a tap never cuts off the kill");
            Assert.IsTrue(HeroesApp.ResultsDue(t.resultsCheer.y, 0, false, t), "never stuck"); UnityEngine.Object.DestroyImmediate(t);
        }

        [Test]
        public void ScreenStaysOnOnlyInAFight()
        {
            Assert.AreEqual(UnityEngine.SleepTimeout.NeverSleep, PhoneRules.Sleep(true));
            Assert.AreEqual(UnityEngine.SleepTimeout.SystemSetting, PhoneRules.Sleep(false));
        }

        // The whole design fits inside the safe area on every shape, at its largest size there. Parent units are screen pixels here.
        [TestCase(1080, 2400, 0, 0, 1f)]
        [TestCase(1080, 2340, 0, 0, 0.975f)]
        [TestCase(1440, 3200, 0, 0, 1.3333f)]
        [TestCase(1080, 1920, 0, 0, 0.8f)]
        [TestCase(1536, 2048, 0, 0, 0.8533f)]
        [TestCase(1080, 2520, 0, 0, 1f)]
        [TestCase(1080, 2400, 96, 48, 0.94f)]
        public void DesignFitsTheSafeArea(int w, int h, int cutout, int gestureBar, float scale)
        {
            var parent = new UnityEngine.Vector2(w, h);
            var safe = ScreenFit.Share(new UnityEngine.Rect(0, gestureBar, w, h - cutout - gestureBar), w, h);
            Assert.AreEqual(scale, ScreenFit.Fit(parent, safe, out _), 0.001f);
            var m = ScreenFit.Margins(parent, safe);   // left, bottom, right, top
            Assert.AreEqual(m.x, m.z, 0.01f, "centred sideways");
            Assert.GreaterOrEqual(m.x, -0.01f); Assert.GreaterOrEqual(m.y, gestureBar - 0.01f); Assert.GreaterOrEqual(m.w, cutout - 0.01f);
            Assert.AreEqual(h, m.y + m.w + 2400 * scale, 0.2f);
        }

        [Test]
        public void ABrokenSafeAreaCountsAsTheWholeScreen()
        {
            var all = new UnityEngine.Rect(0, 0, 1, 1);
            Assert.AreEqual(all, ScreenFit.Share(new UnityEngine.Rect(0, 0, 0, 0), 1080, 2400));
            Assert.AreEqual(all, ScreenFit.Share(new UnityEngine.Rect(0, 0, 1080, 2400), 0, 0));
        }

        [Test]
        public void TapWobbleGrowsWithScreenDensity()
        {
            Assert.AreEqual(10f, TouchGuard.Px(10, 0), 0.001f, "unknown density");
            Assert.AreEqual(10f, TouchGuard.Px(10, 96), 0.001f, "desktop");
            Assert.AreEqual(26.25f, TouchGuard.Px(10, 420), 0.001f, "phone");
        }

        // pointerPress is what the event system sets while a finger is down and clears when it lifts.
        [Test]
        public void ASecondFingerDoesNothingUntilItLifts()
        {
            var go = new UnityEngine.GameObject("press");
            try
            {
                var t = new TouchGuard();
                var a = new UnityEngine.EventSystems.PointerEventData(null); var b = new UnityEngine.EventSystems.PointerEventData(null);
                Assert.IsTrue(t.Down(a)); a.pointerPress = go;
                Assert.IsFalse(t.Down(b)); b.pointerPress = go;
                Assert.IsTrue(t.Counts(a)); Assert.IsFalse(t.Counts(b));
                t.Up(a); a.pointerPress = null;
                Assert.IsFalse(t.Counts(b), "still the same press, so still ignored");
                t.Up(b); b.pointerPress = null;
                Assert.IsTrue(t.Down(b)); Assert.IsTrue(t.Counts(b)); b.pointerPress = go;
                b.pointerPress = null;   // lifted without the card hearing of it (it was hidden meanwhile)
                Assert.IsTrue(t.Down(a), "a lost lift does not block the board");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void BackButtonGoesOneStepBack()
        {
            Assert.AreEqual(BackTo.Pause, BackButton.Next(BackFrom.Fight, false, true));
            Assert.AreEqual(BackTo.Fight, BackButton.Next(BackFrom.Pause, false, true));
            Assert.AreEqual(BackTo.CloseSettings, BackButton.Next(BackFrom.Settings, false, true));
            Assert.AreEqual(BackTo.CloseLab, BackButton.Next(BackFrom.Lab, false, false));
            Assert.AreEqual(BackTo.CloseBossInfo, BackButton.Next(BackFrom.BossInfo, false, true));
            Assert.AreEqual(BackTo.CloseDiscoveries, BackButton.Next(BackFrom.Discoveries, false, false), "the Discoveries page closes back to boss select");
            Assert.AreEqual(BackTo.CloseDiscoveries, BackButton.Next(BackFrom.Discoveries, false, true));
            foreach (var mid in new[] { false, true }) { Assert.AreEqual(BackTo.CloseHeroes, BackButton.Next(BackFrom.Heroes, false, mid, true)); Assert.AreEqual(BackTo.CloseHero, BackButton.Next(BackFrom.Hero, false, mid, true)); }
            Assert.AreEqual(BackTo.TeamPick, BackButton.Next(BackFrom.Results, false, false));
            Assert.AreEqual(BackTo.BossSelect, BackButton.Next(BackFrom.TeamPick, false, false));
            Assert.AreEqual(BackTo.Fight, BackButton.Next(BackFrom.TeamPick, false, true));
            Assert.AreEqual(BackTo.TeamPick, BackButton.Next(BackFrom.BossSelect, false, true));
            Assert.AreEqual(BackTo.AskQuit, BackButton.Next(BackFrom.BossSelect, false, false));
            foreach (BackFrom f in Enum.GetValues(typeof(BackFrom))) Assert.AreEqual(BackTo.CloseSheet, BackButton.Next(f, true, true), "an open sheet closes first, on " + f);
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
        public void ParPerBoss()
        {
            int[] solo = { 40, 38, 40, 39 };
            for (int b = 0; b < 4; b++)
            {
                var g = Rules.NewGame(new GameOptions { Seed = 5, Team = TeamPick.Picks(1, 1, 1, 1, 1), Boss = b, Lab = new Lab() });
                Assert.AreEqual(solo[b], g.par, "boss " + b);
            }
            var run = Rules.NewGame(new GameOptions { Seed = 5, Team = TeamPick.Picks(1, 1, 1, 1, 1), Boss = null, Lab = new Lab() });
            Assert.AreEqual(45 + 52 + 58, run.par);
        }

        [Test]
        public void StarsForAWin()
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
        public void DailyShareText()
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
            Assert.IsTrue(s.DefaultBool("heropieces"), "hero pieces are part of the base game"); Assert.IsTrue(SettingsPanel.Entries(s).Exists(i => i.key == "heropieces"), "and sit in the short panel");
            var rules = LabPanel.RulesOrder(list.FindAll(i => LabPanel.SectionOf(i) == LabPanel.Sections[0])).ConvertAll(i => i.key);
            Assert.AreEqual(list.FindAll(i => LabPanel.SectionOf(i) == LabPanel.Sections[0]).Count, rules.Count, "the order drops no switch");
            CollectionAssert.AreEqual(LabPanel.TryNow, rules.GetRange(0, LabPanel.TryNow.Length)); CollectionAssert.AreEqual(LabPanel.Later, rules.GetRange(rules.Count - LabPanel.Later.Length, LabPanel.Later.Length));
            var test = list.Find(i => i.key == HeroesSettings.TestButtons);
            Assert.IsNotNull(test, "the test buttons switch is missing"); Assert.AreEqual("Testing", LabPanel.SectionOf(test));
            Assert.IsFalse(test.defaultOn, "the pause menu stays clean until it is asked for");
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

        // ---- the test buttons (FightCheats): each one leaves a state the rules carry on from ----

        static Game CheatGame(string lab = "") => Rules.NewGame(new GameOptions { Seed = 7, Team = TeamPick.Picks(1, 1, 1, 1, 1), Boss = 0, Lab = Lab.Parse(lab) });
        static GameEvent Seen(Game g, string t) => g.ev.Find(e => e.T == t);

        [Test]
        public void CheatBossToOneHealthMakesTheNextHitWin()
        {
            var g = CheatGame();
            Assert.IsTrue(FightCheats.Apply(g, FightCheat.BossOneHealth)); Assert.AreEqual(1, g.boss.Hp); Assert.IsFalse(g.over);
            g.burns.Add(new Burn { Per = 5, Left = 1, C = 0, Slot = 0 }); g.pendTick = 1;   // the smallest real hit: one burn tick
            Rules.Step(g, 1.0 / 60);
            Assert.IsTrue(g.over); Assert.IsTrue(g.won);
        }

        [Test]
        public void CheatFillChargeQueuesEveryHero()
        {
            var g = CheatGame(); g.team[4].Hp = 0;
            Assert.IsTrue(FightCheats.Apply(g, FightCheat.FillCharge));
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, g.queue, "the fallen hero is left out");
            Rules.Step(g, 1.0 / 60);
            Assert.IsNotNull(g.cine, "the first hero starts its cast"); Assert.AreEqual(0, g.cine.Slot);
            FightCheats.Apply(g, FightCheat.FillCharge);
            Assert.AreEqual(4, g.queue.Count, "a second press queues the first hero again and no one twice");
        }

        [Test]
        public void CheatFillChargeHoldsTheBarsWithTapToFire()
        {
            var g = CheatGame("tapfire"); g.team[2].Hush = 3;
            FightCheats.Apply(g, FightCheat.FillCharge);
            Assert.AreEqual(0, g.queue.Count);
            for (int i = 0; i < 5; i++) { Assert.AreEqual(g.team[i].Need, g.team[i].Charge); Assert.IsTrue(Rules.CanFire(g, i), "hero " + i); }
            Assert.IsNotNull(Seen(g, "unhush")); Assert.IsNotNull(Seen(g, "ready"));
        }

        [Test]
        public void CheatHealRaisesTheFallenAndSkipsTheBench()
        {
            var g = Rules.NewGame(new GameOptions { Seed = 7, Team = TeamPick.Picks(1, 1, 1, 1, 1), Boss = 0, Contracts = new[] { "bench" } });
            g.team[1].Hp = 0; g.team[2].Hp = 1;
            FightCheats.Apply(g, FightCheat.HealTeam);
            Assert.AreEqual(0, g.team[0].Hp, "the benched hero stays out");
            for (int i = 1; i < 5; i++) Assert.AreEqual(g.team[i].Max, g.team[i].Hp);
            var e = Seen(g, "revive"); Assert.IsNotNull(e); Assert.AreEqual(1, e.Int("slot")); Assert.AreEqual(1, g.revives);
        }

        [Test]
        public void CheatDazeMakesTheBossWaitAndTakeMore()
        {
            var g = CheatGame(); int timer = g.boss.Timer;
            FightCheats.Apply(g, FightCheat.DazeBoss);
            Assert.AreEqual(timer + g.boss.D.Turns, g.boss.Timer); Assert.AreEqual(Data.BrkMoves + 1, g.vuln);
            var e = Seen(g, "break"); Assert.IsNotNull(e); Assert.IsFalse(e.Bool("mega"));
            FightCheats.Apply(g, FightCheat.MegaNext); FightCheats.Apply(g, FightCheat.DazeBoss);
            Assert.IsTrue(g.boss.Broken, "a daze during the mega warning cancels the mega");
        }

        [Test]
        public void CheatMegaNextAndTimerToOneBringTheMegaOnTheNextMove()
        {
            var g = CheatGame();
            FightCheats.Apply(g, FightCheat.MegaNext);
            Assert.AreEqual("mega", g.boss.Kind); Assert.AreEqual(g.boss.D.Mega.T, g.boss.Timer); Assert.IsFalse(g.boss.Broken);
            if (Rules.Aimed(g.boss)) Assert.AreEqual(0, g.boss.Target);
            FightCheats.Apply(g, FightCheat.TimerToOne);
            Assert.AreEqual(1, g.boss.Timer);
            g.pendTick = 1; Rules.Step(g, 1.0 / 60);
            var e = Seen(g, "bossatk"); Assert.IsNotNull(e, "the boss attacks when the move ends"); Assert.AreEqual("mega", e.Str("kind"));
            Assert.AreEqual(1, g.megaLanded);
        }

        [Test]
        public void CheatWinAndLoseEndTheFightLikeTheRules()
        {
            var g = CheatGame(); g.made = 4;
            Assert.IsTrue(FightCheats.Apply(g, FightCheat.Win));
            Assert.IsTrue(g.over); Assert.IsTrue(g.won); Assert.AreEqual(0, g.boss.Hp);
            Assert.AreEqual(3, g.stars, "no one fell and under par");
            Assert.AreEqual(Math.Floor(Data.ScoreBase / 4), g.score);
            Assert.IsTrue(Seen(g, "over").Bool("won"));
            Assert.IsFalse(FightCheats.Apply(g, FightCheat.Lose), "a finished fight takes no more test buttons");

            var l = CheatGame();
            Assert.IsTrue(FightCheats.Apply(l, FightCheat.Lose));
            Assert.IsTrue(l.over); Assert.IsFalse(l.won); Assert.AreEqual(0, l.stars); Assert.AreEqual(0, Rules.Living(l).Count);
            Assert.IsFalse(Seen(l, "over").Bool("won"));
            Assert.IsFalse(FightCheats.Apply(null, FightCheat.Win));
        }
    }
}
