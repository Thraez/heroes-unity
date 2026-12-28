using System.Collections;
using System.Linq;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>The journey's heroes through the real buttons: the choice that cannot be dismissed, the page of a hero who joins,
    /// the greyed heroes on the team page and turning to chapter 2. Pictures go to _run/fx/journey-*.png; look at them.</summary>
    public class JourneyShots
    {
        [SetUp] public void Own() { HeroesApp.OpenForTests = false; }
        [TearDown] public void Clean() { HeroesApp.OpenForTests = true; MenuMotion.ForceInTests = false; Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; SettingsStore.ClearSavedPlayerSettings(); }

        static IEnumerator Three(string name) { FxCapture.Shot(name); yield return ChapterShots.Shape(1080, 2700, name + "-narrow"); yield return ChapterShots.Shape(1500, 2400, name + "-wide"); }

        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator AHeroIsWonChosenAndPicked()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); var p = app.Progress; ChapterShots.Win(app, 4);
            app.StartChapterFight(4, false); yield return FxCapture.Frames(5); yield return ChapterFlow.PlayOut(app, true); FxCapture.Shot("journey-01-results-choice"); Assert.AreEqual(4, p.Owned.PendingFight);

            // the way on goes over the choice, and nothing gets past it
            ChapterFlow.Press(app, "ResultsPrimary"); yield return FxCapture.Frames(4); Assert.IsTrue(app.ChoicePage.Visible); yield return Three("journey-02-choice");
            app.Back(); yield return FxCapture.Frames(2); Assert.IsTrue(app.ChoicePage.Visible, "Back does nothing here"); Assert.IsFalse(ChapterFlow.Has(app, "JoinLater"));
            app.StartChapterFight(3, false); yield return FxCapture.Frames(2); Assert.IsTrue(app.ChoicePage.Visible, "no journey fight starts while the choice waits"); Assert.IsFalse(app.MidFight);
            app.OpenHome(); yield return FxCapture.Frames(2); Assert.IsTrue(app.ChoicePage.Visible, "the first page asks too, as at the next start"); app.PlayChapter(5); yield return FxCapture.Frames(2);
            ChapterFlow.Press(app, "Choice1"); yield return FxCapture.Frames(3); yield return Three("journey-03-choice-picked"); Assert.AreEqual("thorne-mossback", app.ChoicePage.Picked); Assert.AreEqual(4, p.Owned.PendingFight, "a tap decides nothing");
            ChapterFlow.Press(app, "ChoiceConfirm"); yield return FxCapture.Frames(4); Assert.IsTrue(app.JoinPage.Visible); Assert.AreEqual("thorne-mossback", app.JoinPage.Hero); Assert.AreEqual(1, p.Team[2], "seated at the confirm"); Assert.IsFalse(ChapterFlow.Has(app, "JoinLater"), "a chosen hero has one button"); yield return Three("journey-04-join");
            ChapterFlow.Press(app, "JoinAdd"); yield return FxCapture.Frames(4); Assert.AreEqual(1, p.Team[2]); Assert.AreEqual(0, p.Unmet.Count); Assert.AreEqual("casts", app.ChapterPickFor?.id, "then on to the fight that was asked for"); Assert.AreEqual("Thorne takes Moss's place.", app.Seated);

            // the team page: greyed heroes say where they join and cannot be picked
            yield return Three("journey-05-team"); app.InspectHero(0, 1); yield return FxCapture.Frames(3); FxCapture.Shot("journey-06-team-ember"); Assert.IsFalse(ChapterFlow.Has(app, "Hero1"), "Vessa is not won: no button"); app.TapHero(0, 1); Assert.AreEqual(0, p.Team[0]);
        }

        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator ThePathShowsWhoJoins()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); var p = app.Progress; app.OpenChapter(); yield return FxCapture.Frames(4); yield return Three("journey-10-new");
            ChapterFlow.Press(app, "Face4"); yield return FxCapture.Frames(3); FxCapture.Shot("journey-11-choice-ahead");
            ChapterFlow.Press(app, "ChapterTab2"); yield return FxCapture.Frames(3); Assert.AreEqual(1, app.ChapterPage.Chapter); Assert.IsFalse(app.ChapterPage.FightButton.Interactable, "looked at, not played"); yield return Three("journey-12-locked");
            ChapterShots.Win(app, 7); app.OpenChapter(); yield return FxCapture.Frames(4); yield return Three("journey-13-halfway");

            // the last fight of chapter 1 goes on into chapter 2, over the hero it brings
            ChapterShots.Win(app, 9); app.StartChapterFight(9, false); yield return FxCapture.Frames(5); yield return ChapterFlow.PlayOut(app, true); FxCapture.Shot("journey-14-results-chapter-won");
            ChapterFlow.Press(app, "ResultsPrimary"); yield return FxCapture.Frames(4); Assert.AreEqual("mirel-tidecall", app.JoinPage.Hero); FxCapture.Shot("journey-15-join-mirel"); ChapterFlow.Press(app, "JoinLater"); yield return FxCapture.Frames(4); Assert.AreEqual(0, p.Team[1], "Later leaves the team alone"); Assert.IsNull(app.Seated);
            Assert.AreEqual("elements", app.ChapterPickFor?.id); app.OpenChapter(); yield return FxCapture.Frames(4); Assert.AreEqual(1, app.ChapterPage.Chapter); yield return Three("journey-16-chapter-2");
            ChapterShots.Win(app, 20); app.OpenChapter(); yield return FxCapture.Frames(4); FxCapture.Shot("journey-17-all-won");
        }

        /// <summary>Halda and Linnea, the last two star steps, join in the app like the others.</summary>
        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator TheLastStarStepsJoin()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); var p = app.Progress; for (int i = 0; i < 17; i++) { p.Record(i, true, 3, 12, false); ChapterShots.Settle(app); }
            Assert.AreEqual("halda-fathombell", p.NextStep.hero); app.OpenChapter(); yield return FxCapture.Frames(3); FxCapture.Shot("journey-20-halda-next");
            foreach (var (fight, stars, slug) in new[] { (17, 3, "halda-fathombell"), (18, 3, "linnea-firstbloom") })
            {
                p.Record(fight, true, stars, 12, false); app.OpenHome(); yield return FxCapture.Frames(3); var seen = "";
                for (int n = 0; n < 4 && app.JoinPage.Visible; n++) { seen += app.JoinPage.Hero + " "; if (app.JoinPage.Hero == slug) FxCapture.Shot("journey-21-" + slug); ChapterFlow.Press(app, "JoinAdd"); yield return FxCapture.Frames(3); }
                StringAssert.Contains(slug, seen); Assert.IsTrue(app.ChapterPage.Visible); Ownership.Find(slug, out int c, out int pick); Assert.AreEqual(pick, p.Team[c], slug);
            }
            Assert.IsNull(p.NextStep); app.PlayChapter(19); yield return FxCapture.Frames(3); app.StartFightNow(); yield return FxCapture.Frames(5); CollectionAssert.IsSubsetOf(new[] { "Halda Fathombell", "Linnea Firstbloom" }, app.Host.Game.team.Select(h => h.Name).ToArray());
        }

        /// <summary>The entrance as it moves, a picture every few frames.</summary>
        [UnityTest, Timeout(600000), Category("ChapterShots")]
        public IEnumerator TheEntranceMoves()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); ChapterShots.Win(app, 7); app.Progress.Record(7, true, 2, 12, false); app.OpenHome(); yield return FxCapture.Frames(3); Assert.AreEqual("sola-brightstep", app.JoinPage.Hero);
            foreach (float t in new[] { 0.15f, 0.4f, 0.7f, 0.9f, 1.05f, 1.3f, 1.6f }) { app.JoinPage.SeekForTest(t); yield return FxCapture.Frames(2); FxCapture.Shot("journey-30-enter-" + Mathf.RoundToInt(t * 100).ToString("000")); }
        }
    }
}
