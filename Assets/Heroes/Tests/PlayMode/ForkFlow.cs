using System.Collections;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Chapter 3 through its real buttons: a fork is chosen, lost, gone the other way, won, and the last fight has the
    /// player's own order. Pictures go to _run/fx/fork-*.png; look at them.</summary>
    public class ForkFlow
    {
        const int Fork1 = 21;
        [SetUp] public void Own() { HeroesApp.OpenForTests = false; }
        [TearDown] public void Clean() { HeroesApp.OpenForTests = true; Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; SettingsStore.ClearSavedPlayerSettings(); }

        static string Label(HeroesApp app, string button) => app.Frame.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.name == button).GetComponentInChildren<TMPro.TMP_Text>().text;
        static IEnumerator Three(string name) { FxCapture.Shot(name); yield return ChapterShots.Shape(1080, 2700, name + "-narrow"); yield return ChapterShots.Shape(1500, 2400, name + "-wide"); }

        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator AForkIsChosenLostAndGoneTheOtherWay()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); var p = app.Progress; ChapterShots.Win(app, 10); app.OpenChapter(); app.ChapterPage.Turn(2); yield return FxCapture.Frames(4); FxCapture.Shot("fork-00-locked"); app.PickChapterFight(Fork1); yield return FxCapture.Frames(3); Assert.IsFalse(app.ChapterPage.FightButton.Interactable); Assert.AreEqual("Locked", Label(app, "ChapterFight"));
            ChapterShots.Win(app, 20); app.OpenChapter(); yield return FxCapture.Frames(4); Assert.AreEqual(2, app.ChapterPage.Chapter, "chapter 2 is won: chapter 3 is open"); yield return Three("fork-01-chapter-3");

            // the results of the first step lead to the fork, and nobody is chosen for the player (won once before, so no star hero comes in between)
            p.Record(20, true, 3, 20, false); ChapterShots.Settle(app);
            app.StartChapterFight(20, false); yield return FxCapture.Frames(5); yield return ChapterFlow.PlayOut(app, true); yield return Three("fork-02-results-to-fork"); Assert.AreEqual("Choose a boss", Label(app, "ResultsPrimary"));
            ChapterFlow.Press(app, "ResultsPrimary"); yield return FxCapture.Frames(4); Assert.IsTrue(app.ChapterPage.Visible); Assert.AreEqual(Fork1, app.ChapterPage.Picked); Assert.AreEqual("Choose a boss", Label(app, "ChapterFight")); Assert.IsFalse(app.ChapterPage.FightButton.Interactable); yield return Three("fork-03-choose");
            app.PlayChapter(Fork1); yield return FxCapture.Frames(2); Assert.IsTrue(app.ChapterPage.Visible); app.StartChapterFight(Fork1, false); yield return FxCapture.Frames(2); Assert.IsFalse(app.MidFight, "no fight without a choice");

            // the card and the path both choose
            app.ChapterPage.SideButtons[1].onClick.Invoke(); yield return FxCapture.Frames(3); Assert.AreEqual(1, p.Side(Fork1)); Assert.IsTrue(app.ChapterPage.FightButton.Interactable); yield return Three("fork-04-chosen");
            ChapterFlow.Press(app, "Face21-0"); yield return FxCapture.Frames(3); Assert.AreEqual(0, p.Side(Fork1)); ChapterFlow.Press(app, "ChapterFight"); yield return FxCapture.Frames(4); Assert.AreEqual("fork1ice", app.ChapterPickFor?.id); Assert.IsTrue(app.SwitchOn("icewall")); yield return Three("fork-05-team");
            app.TapHero(0, 1); app.OpenBossPreview(1); yield return FxCapture.Frames(3); FxCapture.Shot("fork-06-boss"); app.CloseBossInfo(); app.StartFightNow(); yield return FxCapture.Frames(5); Assert.AreEqual("fork1ice", app.ChapterFightOn?.id); Assert.IsTrue(app.Host.Game.lab.icewall); Assert.IsFalse(app.Host.Game.lab.roots);

            // looking at the other side in the middle of a fight does not change whose fight it is
            app.OpenPause(); app.OpenChapter(); yield return FxCapture.Frames(2); app.PickChapterSide(Fork1, 1); app.Resume(); yield return FxCapture.Frames(2); Assert.AreEqual("fork1ice", app.ChapterFightOn?.id);
            yield return ChapterFlow.PlayOut(app, false); Assert.AreEqual(1, p.OfSide(Fork1, 0).Losses); Assert.AreEqual(0, p.OfSide(Fork1, 1).Losses); yield return Three("fork-07-lost"); ChapterFlow.Press(app, "ResultsPrimary"); yield return FxCapture.Frames(5); Assert.AreEqual("fork1ice", app.ChapterFightOn?.id, "try again is the same boss");
            yield return ChapterFlow.PlayOut(app, false); Assert.IsTrue(ChapterFlow.Has(app, "ResultsEasier")); FxCapture.Shot("fork-08-lost-twice"); ChapterFlow.Press(app, "ResultsOther"); yield return FxCapture.Frames(4); Assert.AreEqual("fork1fire", app.ChapterPickFor?.id); app.StartFightNow(); yield return FxCapture.Frames(5);
            Assert.AreEqual(3, app.Host.Game.fights[0]); yield return ChapterFlow.PlayOut(app, true); Assert.IsFalse(ChapterFlow.Has(app, "ResultsOther")); Assert.AreEqual(1, p.Way(Fork1)); Assert.IsTrue(p.Open(Fork1 + 1)); Assert.AreEqual("quiet", app.Journey.Fights[p.Next].id); yield return Three("fork-09-won");

            // the other way stays open and does not move the trail
            app.OpenChapter(Fork1); yield return FxCapture.Frames(3); app.PickChapterSide(Fork1, 0); yield return FxCapture.Frames(3); Assert.IsTrue(app.ChapterPage.FightButton.Interactable); yield return Three("fork-10-other-way-open");
        }

        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator TheLastFightIsThePlayersOwn()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); var p = app.Progress; ChapterShots.Win(app, 20);
            foreach (int side in new[] { 1, 0, 0, 1 }) { while (!app.Journey.Fights[p.Next].IsFork) p.Record(p.Next, true, 2, 30, false); p.Record(p.Next, true, 3, 31, false, true, side); } p.Record(28, true, 1, 40, false); ChapterShots.Settle(app); p.Record(Fork1, true, 1, 33, false, true, 0);
            app.OpenChapter(); yield return FxCapture.Frames(4); Assert.AreEqual(29, app.ChapterPage.Picked); yield return Three("fork-20-last"); app.PickChapterFight(25); yield return FxCapture.Frames(3); yield return Three("fork-21-won-fork"); app.PickChapterFight(23); yield return FxCapture.Frames(3); yield return Three("fork-25-stone-or-shadow");
            app.PlayChapter(29); yield return FxCapture.Frames(4); FxCapture.Shot("fork-22-last-team"); app.StartFightNow(); yield return FxCapture.Frames(5); CollectionAssert.AreEqual(new[] { 3, 0, 1, 2 }, app.Host.Game.fights); Assert.AreEqual(Data.Bosses[3].Name, app.Host.Game.boss.D.Name);
            yield return ChapterFlow.PlayOut(app, true); Assert.IsTrue(p.Finished); FxCapture.Shot("fork-23-journey-won"); ChapterFlow.Press(app, "ResultsPrimary"); yield return FxCapture.Frames(4); yield return Three("fork-24-all-won");
        }

        /// <summary>The three lines of chapter 3 come up in a fight, with their ring.</summary>
        [UnityTest, Timeout(900000), Category("ChapterShots")]
        public IEnumerator TheNewLinesShow()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); var hg = FxCapture.Game; string late = "";
            foreach (int n in new[] { 20, 22, 26 })
            {
                ChapterShots.Win(app, n); app.StartChapterFight(n, false); yield return FxCapture.Frames(40); var g = app.Host.Game; var rnd = new System.Random(3); int calm = 0;
                for (int f = 0; f < 15000 && !g.over && !app.Coach.LessonShowing && g.made < 45; f++)
                {
                    yield return null; calm = app.Host.Busy || !app.Host.Settled ? 0 : calm + 1; if (calm < 110 || hg.Busy || BossStage.InFlight != null || !Rules.BoardFree(g) || !Rules.CanSwap(g)) continue;
                    g.boss.Hp = System.Math.Max(g.boss.Hp, g.boss.Max * 0.5); foreach (var h in g.team) h.Hp = h.Max; Soak.Move(hg, g, rnd); calm = 0;
                }
                if (!app.Coach.LessonShowing) late += app.ChapterFightOn?.id + " "; yield return FxCapture.Frames(20); FxCapture.Shot("fork-3-" + app.Journey.Fights[n].id);
            }
            Assert.AreEqual("", late, "these fights never showed their line");
        }
    }
}
