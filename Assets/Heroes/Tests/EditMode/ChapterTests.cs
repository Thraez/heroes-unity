// The first chapter: its data (Presentation/Data/ChapterData.cs), what is saved of it (Settings/ChapterProgress.cs) and the
// setting. Who joins and who may fight is in OwnershipTests.cs. The bots' numbers are in ChapterReport.cs.
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.EditMode
{
    public class ChapterTests
    {
        const string Pre = "test.chapter.";
        static ChapterData Asset => Resources.Load<ChapterData>("Chapter1");
        static ChapterProgress Fresh() { PlayerPrefs.DeleteKey(Pre + ChapterProgress.Pref); PlayerPrefs.DeleteKey(Pre + ChapterProgress.PrefBroken); return Again(); }
        static ChapterProgress Again() => new ChapterProgress(() => JourneyData.Of(Asset), Pre);
        [TearDown] public void Clean() { PlayerPrefs.DeleteKey(Pre + ChapterProgress.Pref); PlayerPrefs.DeleteKey(Pre + ChapterProgress.PrefBroken); }

        // ---------------------------------------------------------------- the data

        [Test]
        public void EveryFightStartsWithItsOwnNumbers()
        {
            var c = Asset; Assert.IsNotNull(c, "Resources/Chapter1.asset is missing: run Heroes, Data, Build assets"); Assert.AreEqual(10, c.fights.Count);
            Assert.AreEqual(10, c.fights.Select(f => f.id).Distinct().Count(), "two fights share a key");
            foreach (var f in c.fights)
            {
                var g = Rules.NewGame(c.Options(f, null, false, ChapterData.SeedOf(f, true)));
                var bosses = f.bosses.OrderBy(b => b.boss).ToArray();
                CollectionAssert.AreEqual(bosses.Select(b => b.boss), g.fights, f.id); Assert.AreEqual(bosses[0].hp, g.boss.Max, f.id); Assert.AreEqual(bosses[0].dmg, g.dmgMul, f.id);
                Assert.AreEqual(f.starMoves, g.par, f.id); Assert.AreEqual(1, g.level); Assert.AreEqual(0, g.rank);
                CollectionAssert.AreEqual(string.IsNullOrEmpty(f.contract) ? new string[0] : new[] { f.contract }, g.con);
                CollectionAssert.AreEquivalent(f.on.Concat(f.held), PlayRecorder.LabOn(g.lab).Select(x => x.ToString()), f.id + ": a switch the rules do not know");
                for (int i = 0; i < 50 && !Rules.CanSwap(g); i++) Rules.Step(g, 1.0 / 60);
                Assert.IsTrue(TutorialCoach.FindSwap(g, 3, out int a, out int b2) && Rules.SwapGems(g, a, b2), f.id + ": no swap to begin with");
            }
        }

        [Test]
        public void SwitchesAreOnlyEverAddedInThePlannedOrder()
        {
            var c = Asset; string[] on = { "combo", "wounded", "quickchain" }, held = { "noblasts", "noprisms", "nocasts", "nomega", "nochill" };
            // what each fight switches on, and what it stops holding back
            var plan = new (string id, string on, string open)[] { ("matches", "", ""), ("blasts", "", "noblasts"), ("prisms", "", "noprisms"), ("fusion", "fusion,fuselink", ""), ("pieces", "heropieces,hpstart", ""),
                ("casts", "chaintaper", "nocasts"), ("counter", "counter", "nomega"), ("roots", "roots", ""), ("icewall", "icewall", ""), ("last", "", "") };
            string[] L(string s) => s.Split(',').Where(x => x.Length > 0).ToArray();
            for (int i = 0; i < plan.Length; i++)
            {
                var f = c.fights[i]; Assert.AreEqual(plan[i].id, f.id); on = on.Concat(L(plan[i].on)).ToArray(); held = held.Except(L(plan[i].open)).ToArray();
                CollectionAssert.AreEquivalent(on, f.on, f.id); CollectionAssert.AreEquivalent(held, f.held, f.id);
                Assert.IsTrue(i == 0 || !c.fights[i - 1].freeTeam || f.freeTeam, "a free team stays free"); Assert.AreEqual(i == 9, f.hard, f.id); Assert.AreEqual(i < 5, f.hideTrait, f.id);
            }
        }

        static IEnumerable<ChapterFight> Both => JourneyData.I.Playable.Select(p => p.fight);

        [Test]
        public void TheSecondChapterAddsOneThingAtATimeToTheFirst()
        {
            var j = JourneyData.I; Assert.AreEqual(3, j.chapters.Count, "run Heroes, Data, Reset journey to code values"); var c = j.chapters[1]; Assert.AreEqual(10, c.fights.Count);
            string[] on = j.chapters[0].fights[9].on, held = j.chapters[0].fights[9].held; string[] L(string s) => s.Split(',').Where(x => x.Length > 0).ToArray();
            var plan = new (string id, string on, string open, string contract)[] { ("elements", "elements", "", ""), ("daze", "break", "", ""), ("chill", "", "nochill", ""), ("teamup", "teamup", "", ""), ("bosspieces", "pieces", "", ""),
                ("halfheal", "", "", "halfheal"), ("twocolours", "", "", ""), ("sooner", "", "", "sooner"), ("three", "", "", ""), ("four", "", "", "") };
            for (int i = 0; i < plan.Length; i++)
            {
                var f = c.fights[i]; Assert.AreEqual(plan[i].id, f.id); on = on.Concat(L(plan[i].on)).ToArray(); held = held.Except(L(plan[i].open)).ToArray();
                CollectionAssert.AreEquivalent(on, f.on, f.id); CollectionAssert.AreEquivalent(held, f.held, f.id); Assert.AreEqual(plan[i].contract, f.contract ?? "", f.id); Assert.IsTrue(f.freeTeam, f.id); Assert.IsFalse(f.hideTrait, f.id);
                Assert.AreEqual(i == 7 || i == 9, f.hard, f.id); CollectionAssert.AreEquivalent(f.on.Concat(f.held), PlayRecorder.LabOn(Rules.NewGame(c.Options(f, null, false, 7)).lab).Select(x => x.ToString()), f.id + ": a switch the rules do not know");
                foreach (var b in f.bosses) Assert.Greater(b.pattern.Length, Data.Bosses[b.boss].PieceAt, f.id + ": this boss would never leave a piece");
            }
        }

        [Test]
        public void NoFightUsesAnAttackTheChapterNeverShows()
        {
            foreach (var f in JourneyData.I.chapters.Take(2).SelectMany(c => c.fights)) foreach (var b in f.bosses) CollectionAssert.IsSubsetOf(b.pattern.Distinct(), new[] { "strike", "sweep" }, f.id);
        }

        [Test]
        public void TheLinesAreShortAndPlain()
        {
            foreach (var f in Both)
            {
                Assert.LessOrEqual(f.name.Length, 18, f.id); Assert.LessOrEqual(f.news.Length, 80, f.news); Assert.LessOrEqual((f.teach ?? "").Length, 56, f.teach);
                Assert.AreEqual(string.IsNullOrEmpty(f.teach), string.IsNullOrEmpty(f.point), f.id);
                foreach (var s in new[] { f.name, f.news, f.teach ?? "" }) Assert.IsFalse(s.Contains("\u2014") || s.Contains("\u2013"), s);
            }
        }

        /// <summary>The first board of a fight about a special gem has a swap that makes one, so it need not be waited for.</summary>
        [Test]
        public void TheFirstBoardCanMakeTheNewThing()
        {
            var c = Asset;
            foreach (var (id, size) in new[] { ("blasts", 4), ("prisms", 5), ("fusion", 4) })
            {
                var f = c.fights[c.IndexOf(id)]; Assert.Greater(f.firstSeed, 0, id);
                Assert.IsTrue(TutorialCoach.FindSwap(Rules.NewGame(c.Options(f, null, false, f.firstSeed)), size, out _, out _), id);
            }
        }

        [Test]
        public void OnlyTheFirstTryHasTheFixedBoard()
        {
            var f = new ChapterFight { firstSeed = 77, seedFrom = 5, seedTo = 9 };
            Assert.AreEqual(77, ChapterData.SeedOf(f, true)); for (int i = 0; i < 40; i++) Assert.That(ChapterData.SeedOf(f, false), Is.InRange(5, 9));
            f.firstSeed = 0; Assert.That(ChapterData.SeedOf(f, true), Is.InRange(5, 9));
        }

        [Test]
        public void AContractAndAFixedTeamReachTheFight()
        {
            var f = new ChapterFight { id = "x", contract = "sooner", team = new[] { 0, 2, 0, 2, 0 } }; var c = Asset;
            var g = Rules.NewGame(c.Options(f, TeamPick.Picks(1, 1, 1, 1, 1), false, 4));
            CollectionAssert.AreEqual(new[] { "sooner" }, g.con); CollectionAssert.AreEqual(f.team, g.team.Select(h => h.Pick), "a fixed team is not the player's");
            f.freeTeam = true; CollectionAssert.AreEqual(new[] { 1, 1, 1, 1, 1 }, Rules.NewGame(c.Options(f, TeamPick.Picks(1, 1, 1, 1, 1), false, 4)).team.Select(h => h.Pick));
        }

        [Test]
        public void EasierTakesFifteenPercentOffEveryBossAndNothingElse()
        {
            var c = Asset; Assert.AreEqual(2, c.easierAfter); Assert.AreEqual(0.15f, c.easierHealth); Assert.AreEqual("Easier: boss health -15%", ChapterScreen.EasierLabel(c));
            foreach (var f in c.fights)
            {
                var a = c.Options(f, null, false, 5); var b = c.Options(f, null, true, 5);
                for (int i = 0; i < a.Tweaks.Length; i++)
                {
                    Assert.AreEqual(System.Math.Round(a.Tweaks[i].Hp * 0.85), b.Tweaks[i].Hp, f.id); Assert.AreEqual(a.Tweaks[i].Dmg, b.Tweaks[i].Dmg);
                    Assert.AreEqual(a.Tweaks[i].Par, b.Tweaks[i].Par); CollectionAssert.AreEqual(a.Tweaks[i].Pat, b.Tweaks[i].Pat);
                }
                CollectionAssert.AreEqual(PlayRecorder.LabOn(a.Lab), PlayRecorder.LabOn(b.Lab));
            }
        }

        // ---------------------------------------------------------------- the save

        [Test]
        public void FightsOpenOneByOneAndTheBestIsKept()
        {
            var p = Fresh(); Assert.IsFalse(p.Started); Assert.AreEqual(0, p.Next); Assert.IsTrue(p.Open(0)); Assert.IsFalse(p.Open(1));
            var o = p.Record(0, true, 2, 21, false); Assert.IsTrue(o.NextOpen); Assert.AreEqual(2, o.Stars); Assert.AreEqual(1, p.Next);
            p.Record(0, true, 3, 15, false); p.Record(0, true, 1, 30, false); p.MarkShown("teach.matches"); p.Team = new[] { 0, 1, 2, 1, 0 };   // not won yet: refused
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0 }, p.Team);
            p = Again(); Assert.AreEqual(3, p.Of(0).Stars); Assert.AreEqual(15, p.Of(0).Moves); Assert.AreEqual(3, p.Of(0).Tries); Assert.IsTrue(p.Open(1)); Assert.IsFalse(p.Open(2));
            Assert.IsTrue(p.HasShown("teach.matches")); Assert.AreEqual(3, p.Stars);
            for (int i = 1; i < 10; i++) Assert.AreEqual(i == 9, p.Record(i, true, 1, 20, false).JustFinished);
            Assert.IsTrue(p.Finished); Assert.AreEqual(9, p.Next); Assert.IsFalse(p.Record(9, true, 3, 20, false).NextOpen);
        }

        [Test]
        public void EasierComesAfterTwoLossesAndIsNotedUntilARealWin()
        {
            var p = Fresh();
            Assert.IsFalse(p.Record(0, false, 0, 30, false).OfferEasier, "one loss is not enough"); var o = p.Record(0, false, 0, 30, false);
            Assert.IsTrue(o.OfferEasier); Assert.IsFalse(p.Open(1)); Assert.IsTrue(Again().OfferEasier(0), "the losses are saved");
            o = p.Record(0, true, 3, 12, true); Assert.AreEqual(1, o.Stars); Assert.IsTrue(o.WithEasier); Assert.IsTrue(o.NextOpen, "an easier win opens the next fight");
            Assert.IsTrue(Again().Of(0).Easier); Assert.AreEqual(1, p.Of(0).Stars); Assert.AreEqual(0, p.Of(0).Moves); Assert.IsFalse(p.OfferEasier(0));
            p.Record(0, true, 2, 25, false); Assert.IsFalse(p.Of(0).Easier); Assert.AreEqual(2, p.Of(0).Stars); Assert.AreEqual(25, p.Of(0).Moves);
            p.Record(0, true, 3, 9, true); Assert.IsFalse(p.Of(0).Easier, "a later easier win does not take the real one back"); Assert.AreEqual(2, p.Of(0).Stars);
        }

        [Test]
        public void AFightChangedByATestButtonSavesNothing()
        {
            var p = Fresh(); var o = p.Record(0, true, 3, 5, false, false); Assert.IsFalse(o.Saved); Assert.IsFalse(o.NextOpen); Assert.IsFalse(p.Started); Assert.IsFalse(PlayerPrefs.HasKey(Pre + ChapterProgress.Pref));
        }

        [TestCase("")] [TestCase("not json {{{")] [TestCase("[1,2,3]")] [TestCase("{\"fights\":5}")] [TestCase("{\"fights\":{\"matches\":{\"stars\":2")]
        public void ABrokenSaveStartsAgainAndIsKeptAside(string raw)
        {
            Fresh(); PlayerPrefs.SetString(Pre + ChapterProgress.Pref, raw); LogAssert.Expect(LogType.Warning, new Regex("chapter save could not be read"));
            var p = Again(); Assert.AreEqual(0, p.Next); Assert.AreEqual(0, p.Stars); Assert.AreEqual(raw, PlayerPrefs.GetString(Pre + ChapterProgress.PrefBroken));
            p.Record(0, true, 2, 20, false); Assert.AreEqual(2, Again().Of(0).Stars, "it saves again afterwards");
        }

        [Test]
        public void WrongValuesInASaveAreTakenBackIntoRange()
        {
            Fresh(); PlayerPrefs.SetString(Pre + ChapterProgress.Pref, "{\"fights\":{\"matches\":{\"stars\":99,\"moves\":-4,\"losses\":\"x\",\"easier\":3},\"blasts\":7,\"gone\":{\"stars\":3}},\"shown\":[1,\"a\"],\"team\":[9,0,0,0,0]}");
            var p = Again(); Assert.AreEqual(3, p.Of(0).Stars); Assert.AreEqual(0, p.Of(0).Moves); Assert.AreEqual(0, p.Of(0).Losses); Assert.IsFalse(p.Of(0).Easier);
            Assert.IsFalse(p.Of(1).Won); Assert.AreEqual(3, p.Stars, "a fight that is no longer there counts for nothing"); Assert.IsTrue(p.HasShown("a")); CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0 }, p.Team);
        }

        [Test]
        public void ResetForgetsEverything()
        {
            var p = Fresh(); p.Record(0, true, 3, 9, false); p.MarkShown("x"); for (int i = 1; i < 8; i++) p.Record(i, true, 1, 9, false); p.Choose("vessa-coalheart"); p.Team = new[] { 1, 0, 0, 1, 0 }; CollectionAssert.AreEqual(new[] { 1, 0, 0, 1, 0 }, p.Team); p.Reset();
            Assert.IsFalse(p.Started); Assert.IsFalse(p.HasShown("x")); CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0 }, p.Team); Assert.AreEqual(0, p.Owned.Won.Count, "the heroes go with the stars"); Assert.IsFalse(Again().Started);
            CollectionAssert.Contains(SettingsStore.AllPrefKeys, ChapterProgress.Pref, "the full reset takes the chapter with it");
        }

        // ---------------------------------------------------------------- the setting

        [Test]
        public void TheJourneyIsOnAndASwitchInTheLab()
        {
            foreach (var s in new[] { HeroesSettings.CreateWithCodeDefaults(), HeroesSettings.I })
            {
                var i = s.Info(HeroesSettings.Chapter); Assert.IsNotNull(i); Assert.IsTrue(i.defaultOn); Assert.IsFalse(s.Info(HeroesSettings.AllOpen).defaultOn); Assert.IsFalse(i.favourite); Assert.AreEqual(SettingGroup.Lab, i.group);
                Assert.IsTrue(LabPanel.Entries(s).Any(x => x.key == HeroesSettings.Chapter));
            }
            Assert.AreEqual(HeroesSettings.Chapter, LabPanel.TryNow[0]);
            var a = new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), Pre); a.DeleteSaved(); a.Load();
            try
            {
                Assert.IsTrue(a.GetBool(HeroesSettings.Chapter)); a.SetBool(HeroesSettings.Chapter, false); Assert.IsFalse(new SettingsStore(a.Defaults, Pre).Load().GetBool(HeroesSettings.Chapter));
                CollectionAssert.DoesNotContain(PlayRecorder.LabOn(a.BuildOptions(1).Lab), "chapter", "it is a menu setting, not a rule"); a.SetBool(HeroesSettings.AllOpen, true); Assert.IsTrue(new SettingsStore(a.Defaults, Pre).Load().GetBool(HeroesSettings.AllOpen));
                // a save from before the journey holds "chapter": false, because it held every switch: it takes the new default once
                PlayerPrefs.SetString(Pre + SettingsStore.PrefLab, "{\"chapter\":false,\"defaults\":3}"); Assert.IsTrue(new SettingsStore(a.Defaults, Pre).Load().GetBool(HeroesSettings.Chapter));
            }
            finally { a.DeleteSaved(); }
        }

        [Test]
        public void NoNormalFightHoldsAnythingBack()
        {
            var lab = new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), Pre + "none.").BuildOptions(1).Lab;
            Assert.IsFalse(lab.noblasts || lab.noprisms || lab.nocasts || lab.nomega || lab.nochill);
        }

        [Test]
        public void BackGoesOneStepFromThePath()
        {
            Assert.AreEqual(BackTo.AskQuit, BackButton.Next(BackFrom.Chapter, false, false), "the first page"); Assert.AreEqual(BackTo.Chapter, BackButton.Next(BackFrom.BossSelect, false, false, true)); Assert.AreEqual(BackTo.AskQuit, BackButton.Next(BackFrom.BossSelect, false, false)); Assert.AreEqual(BackTo.Fight, BackButton.Next(BackFrom.Chapter, false, true));
        }
    }
}
