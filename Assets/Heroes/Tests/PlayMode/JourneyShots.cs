using System.Collections;
using System.Linq;
using Heroes.Logic;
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

        static string Label(HeroesApp app, string button) => app.Frame.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.name == button).GetComponentInChildren<TMPro.TMP_Text>().text;
        static IEnumerator Three(string name) { FxCapture.Shot(name); yield return ChapterShots.Shape(1080, 2700, name + "-narrow"); yield return ChapterShots.Shape(1500, 2400, name + "-wide"); }

        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator AHeroIsWonChosenAndPicked()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); var p = app.Progress; ChapterShots.Win(app, 4);
            app.StartChapterFight(4, false); yield return FxCapture.Frames(5); yield return ChapterFlow.PlayOut(app, true); yield return Three("journey-01-results-choice"); Assert.AreEqual(4, p.Owned.PendingFight); Assert.AreEqual("Choose a hero", Label(app, "ResultsPrimary"));

            // the way on goes over the choice, and nothing gets past it
            ChapterFlow.Press(app, "ResultsPrimary"); yield return FxCapture.Frames(4); Assert.IsTrue(app.ChoicePage.Visible); yield return Three("journey-02-choice");
            app.Back(); yield return FxCapture.Frames(2); Assert.IsTrue(app.ChoicePage.Visible, "Back does nothing here"); Assert.IsFalse(ChapterFlow.Has(app, "JoinLater"));
            app.StartChapterFight(3, false); yield return FxCapture.Frames(2); Assert.IsTrue(app.ChoicePage.Visible, "no journey fight starts while the choice waits"); Assert.IsFalse(app.MidFight);
            app.OpenHome(); yield return FxCapture.Frames(2); Assert.IsTrue(app.ChoicePage.Visible, "the first page asks too, as at the next start"); app.PlayChapter(5); yield return FxCapture.Frames(2);
            ChapterFlow.Press(app, "Choice1"); yield return FxCapture.Frames(3); yield return Three("journey-03-choice-picked"); foreach (int other in new[] { 0, 2 }) { ChapterFlow.Press(app, "Choice" + other); yield return FxCapture.Frames(3); yield return Three("journey-07-choice-picked-" + other); }
            ChapterFlow.Press(app, "Choice1"); yield return FxCapture.Frames(3); Assert.AreEqual("thorne-mossback", app.ChoicePage.Picked); Assert.AreEqual(4, p.Owned.PendingFight, "a tap decides nothing");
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

            // Free play offers what was won so far: the Warden is not beaten yet, and heroes to be won stand greyed on its team page too
            app.OpenBossSelect(); yield return FxCapture.Frames(4); yield return Three("journey-43-free-play-halfway");
            var words = app.Frame.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text).ToArray(); Assert.AreEqual(3, words.Count(t => t.StartsWith("Won in the journey in ")), "the three beaten bosses say so"); CollectionAssert.DoesNotContain(words, "Not beaten yet"); app.ChooseBoss("0"); yield return FxCapture.Frames(4); Assert.IsNull(app.ChapterPickFor); yield return Three("journey-44-free-play-team");
            app.TapHero(0, 2); Assert.AreNotEqual(2, app.PickTeam[0], "Brann is not won yet"); app.TapHero(0, 1); Assert.AreEqual(1, app.PickTeam[0], "Vessa is");

            // the last fight of chapter 1 goes on into chapter 2, over the hero it brings
            ChapterShots.Win(app, 9); app.StartChapterFight(9, false); yield return FxCapture.Frames(5); yield return ChapterFlow.PlayOut(app, true); yield return Three("journey-14-results-chapter-won"); Assert.AreEqual("Meet Mirel", Label(app, "ResultsPrimary"));
            ChapterFlow.Press(app, "ResultsPrimary"); yield return FxCapture.Frames(4); Assert.AreEqual("mirel-tidecall", app.JoinPage.Hero); yield return Three("journey-15-join-mirel"); ChapterFlow.Press(app, "JoinLater"); yield return FxCapture.Frames(4); Assert.AreEqual(0, p.Team[1], "Later leaves the team alone"); Assert.IsNull(app.Seated);
            Assert.AreEqual("elements", app.ChapterPickFor?.id); app.OpenChapter(); yield return FxCapture.Frames(4); Assert.AreEqual(1, app.ChapterPage.Chapter); yield return Three("journey-16-chapter-2");
            ChapterShots.Win(app, 20); app.OpenChapter(); yield return FxCapture.Frames(4); yield return Three("journey-17-all-won"); app.PickChapterFight(18); yield return FxCapture.Frames(3); FxCapture.Shot("journey-18-three-bosses"); app.PickChapterFight(9); yield return FxCapture.Frames(3); FxCapture.Shot("journey-19-two-bosses-hard");
        }

        /// <summary>The results' main button says what it opens: the hero of a star step, the next fight, or the path after the last one.</summary>
        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator TheResultsButtonSaysWhatItOpens()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); var p = app.Progress;
            for (int i = 0; i < 10; i++) { p.Record(i, true, i == 0 ? 2 : i == 9 ? 1 : 3, 12, false); ChapterShots.Settle(app); }
            Assert.AreEqual(27, p.Stars); Assert.AreEqual("brann-ashward", p.NextStep.hero); Assert.AreEqual(28, p.NextStep.stars);

            app.StartChapterFight(0, false); yield return FxCapture.Frames(5); yield return ChapterFlow.PlayOut(app, true); Assert.AreEqual(28, p.Stars); Assert.AreEqual("Meet Brann", Label(app, "ResultsPrimary")); FxCapture.Shot("journey-08-results-star-step");
            ChapterFlow.Press(app, "ResultsPrimary"); yield return FxCapture.Frames(4); Assert.IsTrue(app.JoinPage.Visible); Assert.AreEqual("brann-ashward", app.JoinPage.Hero); ChapterFlow.Press(app, "JoinLater"); yield return FxCapture.Frames(4);

            app.StartChapterFight(0, false); yield return FxCapture.Frames(5); yield return ChapterFlow.PlayOut(app, true); Assert.AreEqual("Next fight", Label(app, "ResultsPrimary"), "nobody new");
            ChapterFlow.Press(app, "ResultsPrimary"); yield return FxCapture.Frames(5); Assert.IsFalse(app.JoinPage.Visible); Assert.AreEqual("blasts", app.ChapterFightOn?.id);

            int end = app.Journey.Count - 1; for (int i = 10; i < end; i++) { p.Record(i, true, 3, 12, false); ChapterShots.Settle(app); }
            app.StartChapterFight(end, false); yield return FxCapture.Frames(5); yield return ChapterFlow.PlayOut(app, true); Assert.AreEqual("See the journey", Label(app, "ResultsPrimary")); FxCapture.Shot("journey-09-results-last");
            ChapterFlow.Press(app, "ResultsPrimary"); yield return FxCapture.Frames(4); Assert.IsTrue(app.ChapterPage.Visible);
        }

        /// <summary>Halda and Linnea, the last two star steps, join in the app like the others.</summary>
        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator TheLastStarStepsJoin()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); var p = app.Progress; for (int i = 0; i < 17; i++) { p.Record(i, true, 3, 12, false); ChapterShots.Settle(app); }
            Assert.AreEqual("halda-fathombell", p.NextStep.hero); app.OpenChapter(); yield return FxCapture.Frames(3); FxCapture.Shot("journey-20-halda-next");
            foreach (var (fight, stars, slug) in new[] { (17, 1, "halda-fathombell"), (18, 3, ""), (19, 1, "linnea-firstbloom") })
            {
                p.Record(fight, true, stars, 12, false); if (slug != "") Assert.AreEqual(app.Journey.starSteps.Find(s => s.hero == slug).stars, p.Stars, "at the step itself"); app.OpenHome(); yield return FxCapture.Frames(3); var seen = "";
                for (int n = 0; n < 4 && app.JoinPage.Visible; n++) { seen += app.JoinPage.Hero + " "; if (app.JoinPage.Hero == slug) FxCapture.Shot("journey-21-" + slug); ChapterFlow.Press(app, "JoinAdd"); yield return FxCapture.Frames(3); }
                if (slug == "") { StringAssert.DoesNotContain("linnea", seen, "55 stars are one too few"); continue; }
                StringAssert.Contains(slug, seen); Assert.IsTrue(app.ChapterPage.Visible); Ownership.Find(slug, out int c, out int pick); Assert.AreEqual(pick, p.Team[c], slug);
            }
            Assert.IsNull(p.NextStep); app.PlayChapter(19); yield return FxCapture.Frames(3); app.StartFightNow(); yield return FxCapture.Frames(5); CollectionAssert.IsSubsetOf(new[] { "Halda Fathombell", "Linnea Firstbloom" }, app.Host.Game.team.Select(h => h.Name).ToArray());
        }

        /// <summary>The first launch of this version through the app itself. A device that has played before: a save written the way the version
        /// before the journey wrote it, with stars, a best, a feat and a team. A new device: nothing saved.</summary>
        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator TheTwoStarts([Values] bool old)
        {
            SettingsStore.ClearSavedPlayerSettings(); var tutorial = TutorialGate.Snapshot(); TutorialGate.ResetFirstRun();
            try
            {
                if (old)
                {
                    TutorialGate.Done = true; PlayerPrefs.SetString(SettingsStore.PrefLab, "{\"elements\":true,\"combo\":true,\"chapter\":true,\"defaults\":3}"); PlayerPrefs.SetString(SettingsStore.PrefTeam, "[2,1,2,1,2]"); PlayerPrefs.SetString(SettingsStore.PrefBoss, "\"3\"");
                    PlayerPrefs.SetString(SettingsStore.PrefBest, "{\"b3|21212\":{\"score\":1234,\"stars\":2,\"moves\":31,\"hit\":456,\"chain\":5}}"); PlayerPrefs.SetString(SettingsStore.PrefFeats, "{\"" + Data.Heroes[0][1].Name + "\":true}");
                    PlayerPrefs.SetString(ChapterProgress.Pref, "{\"fights\":{\"matches\":{\"stars\":3,\"moves\":14,\"easier\":false,\"losses\":0,\"tries\":2},\"blasts\":{\"stars\":2,\"moves\":19,\"easier\":false,\"losses\":0,\"tries\":1}},\"shown\":[\"teach.matches\"],\"team\":[1,1,1,1,1]}");
                }
                JourneyStart.ForceInTests = true; yield return FxCapture.Load(); HeroesApp app = null; for (int i = 0; i < 60 && app == null; i++) { app = Object.FindFirstObjectByType<HeroesApp>(); yield return null; }
                app.Init(); yield return FxCapture.Frames(4); var p = app.Progress; Assert.IsTrue(app.ChapterPage.Visible, "the journey is the first page"); FxCapture.Shot(old ? "journey-40-old-device" : "journey-41-new-device");
                Assert.AreEqual(old, app.Store.GetBool(HeroesSettings.AllOpen)); Assert.AreEqual(old ? 5 : 0, p.Stars); Assert.AreEqual(old ? 2 : 0, p.Next); CollectionAssert.AreEqual(new int[5], p.Team, "the journey starts with the Commons on both");

                app.OpenBossSelect(); yield return FxCapture.Frames(3); if (!old) FxCapture.Shot("journey-42-new-free-play"); for (int b = 0; b < Data.MainBosses; b++) Assert.AreEqual(old, app.BossOpen(b), Data.Bosses[b].Name); Assert.IsFalse(app.BossOpen(Data.Folio), "only with its switch");
                for (int c = 0; c < 5; c++) for (int i = 0; i < Data.Offered(c); i++) { Assert.AreEqual(old || i == 0, app.Owns(c, i), Data.Heroes[c][i].Name); Assert.AreEqual(i == 0, p.Owned.Has(c, i), "not won: " + Data.Heroes[c][i].Name); }
                var disk = new SettingsStore(HeroesSettings.I).Load(); var best = disk.GetBest("b3|21212"); Assert.AreEqual(old, best != null);
                if (old)
                {
                    Assert.AreEqual(1234, best.Score); Assert.AreEqual(2, best.Stars); Assert.AreEqual(31, best.Moves); Assert.AreEqual(456, best.Hit); Assert.AreEqual(5, best.Chain); Assert.IsTrue(disk.HasFeat(Data.Heroes[0][1].Name));
                    CollectionAssert.AreEqual(new[] { 2, 1, 2, 1, 2 }, app.PickTeam); CollectionAssert.AreEqual(new[] { 2, 1, 2, 1, 2 }, disk.Team.Select(t => t.Pick)); CollectionAssert.AreEqual(new[] { 3 }, disk.Bosses); Assert.AreEqual(14, p.Of(0).Moves); Assert.IsTrue(p.HasShown("teach.matches"));
                }
                else CollectionAssert.AreEqual(new int[5], app.PickTeam);
            }
            finally { JourneyStart.ForceInTests = false; TutorialGate.Restore(tutorial); }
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
