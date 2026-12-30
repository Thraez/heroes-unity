using System;
using System.Collections;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Today's fight through its real buttons: the way in, the page, a fight, the results, midnight. Pictures go to _run/fx/daily-*.png; look at them.</summary>
    public class DailyFlow
    {
        [SetUp] public void Own() { HeroesApp.OpenForTests = false; DailyFight.Clock = () => new DateTime(2026, 12, 30, 21, 0, 0); }
        [TearDown] public void Clean() { DailyFight.Clock = null; PlayerVersion.ForceInTests = null; HeroesApp.OpenForTests = true; SettingsStore.ClearSavedPlayerSettings(); }

        static IEnumerator Three(string name) { FxCapture.Shot(name); yield return ChapterShots.Shape(1080, 2700, name + "-narrow"); yield return ChapterShots.Shape(1500, 2400, name + "-wide"); }
        static DailyBest Kept(string date) => DailyStore.Of(DailyFight.For(DateTime.Parse(date, System.Globalization.CultureInfo.InvariantCulture)));
        static string Words(MenuScreen page) => string.Join("|", page.Root.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text));
        static string Seen(HeroesApp app) => string.Join("|", app.Frame.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text));
        static string On(HeroesApp app, string button) => string.Join("|", app.Frame.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.name == button).GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text));
        static int Marks(HeroesApp app) => app.DailyPage.Root.GetComponentsInChildren<Transform>().Count(t => t.name == "NotYours");
        static IEnumerator Go(HeroesApp app, string button) { ChapterFlow.Press(app, button); yield return FxCapture.Frames(4); }

        [UnityTest, Timeout(900000), Category("Menus")]
        public IEnumerator FromTheJourneyThroughAWinAndMidnight()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); int first = app.Journey.Fights.FindIndex(f => f.freeTeam); Assert.AreEqual(5, first, "the sixth fight is the first with a team to pick");
            // a new player does not meet it before that
            Assert.IsFalse(ChapterFlow.Has(app, "FreeDaily")); ChapterShots.Win(app, first - 1); app.OpenChapter(); yield return FxCapture.Frames(4); Assert.IsFalse(app.DailyOpen); Assert.IsFalse(ChapterFlow.Has(app, "ChapterDaily")); FxCapture.Shot("daily-00-not-yet");
            ChapterShots.Win(app, first); app.OpenChapter(); yield return FxCapture.Frames(4); Assert.IsTrue(app.DailyOpen); yield return Three("daily-01-journey");

            yield return Go(app, "ChapterDaily"); Assert.IsTrue(app.DailyPage.Visible); yield return Three("daily-02-page-new");
            var day = app.DailyPage.Day; string page = Words(app.DailyPage); StringAssert.Contains("Wednesday 30 December", page); StringAssert.Contains(Data.Bosses[day.Boss].Name, page); StringAssert.Contains(ChapterData.Asks[day.Boss].ask, page); StringAssert.Contains("Not played yet.", page);
            for (int c = 0; c < 5; c++) { StringAssert.Contains(Data.Heroes[c][day.Team[c]].Name, page); StringAssert.Contains(Data.Heroes[c][day.Team[c]].Sp.Name, page); }
            int notMine = Enumerable.Range(0, 5).Count(c => !app.Progress.Owned.Has(c, day.Team[c])); Assert.Greater(notMine, 0); Assert.AreEqual(notMine, Marks(app));

            // a tap opens the hero's page, plain; back goes one step at a time
            yield return Go(app, HeroesScreen.CardName(1, day.Team[1])); Assert.IsTrue(app.HeroPage.Visible); Assert.IsFalse(ChapterFlow.Has(app, "HeroTeam")); Assert.IsFalse(ChapterFlow.Has(app, "HeroChoices")); FxCapture.Shot("daily-03-hero");
            app.Back(); yield return FxCapture.Frames(2); Assert.IsFalse(app.HeroPage.Visible); Assert.IsTrue(app.DailyPage.Visible); app.Back(); yield return FxCapture.Frames(2); Assert.IsFalse(app.DailyPage.Visible); Assert.IsTrue(app.ChapterPage.Visible);

            // the fight is the one on the page; the player's own team and the journey stay as they were
            var mine = (int[])app.PickTeam.Clone(); int stars = app.Progress.Stars, own = app.Progress.Owned.Won.Count; yield return Go(app, "ChapterDaily"); yield return Go(app, "DailyFight");
            var g = app.Host.Game; Assert.IsTrue(app.MidFight); Assert.IsTrue(g.single); Assert.AreEqual(Data.Bosses[day.Boss].Name, g.boss.D.Name); CollectionAssert.AreEqual(day.Team, g.team.OrderBy(h => h.C).Select(h => h.Pick)); CollectionAssert.AreEqual(mine, app.PickTeam); Assert.AreEqual(day.Seed, app.DailyOn.Seed);

            // from the pause menu to the page and back into the fight
            app.OpenPause(); yield return FxCapture.Frames(4); FxCapture.Shot("daily-04-pause"); app.OpenTeamPick(); yield return FxCapture.Frames(4); Assert.IsTrue(app.DailyPage.Visible, "its team cannot be changed"); StringAssert.Contains("Back to the fight", On(app, "DailyFight")); app.Back(); yield return FxCapture.Frames(3); Assert.IsFalse(app.AnyMenuOpen); Assert.AreSame(g, app.Host.Game);

            yield return ChapterFlow.PlayOut(app, false); yield return new WaitForSecondsRealtime(1.5f); yield return Three("daily-05-lost"); StringAssert.Contains("Today's fight, 30 Dec", Seen(app)); Assert.AreEqual(1, DailyStore.Of(day).Tries);
            yield return Go(app, "ResultsPrimary"); Assert.AreNotSame(g, app.Host.Game); yield return ChapterFlow.PlayOut(app, true); yield return new WaitForSecondsRealtime(2.5f); yield return Three("daily-06-won"); int moves = app.Host.Game.made;
            StringAssert.Contains("Your first win in this fight.", Seen(app)); Assert.AreEqual(moves, DailyStore.Of(day).Moves); Assert.AreEqual(stars, app.Progress.Stars, "no journey stars"); Assert.AreEqual(own, app.Progress.Owned.Won.Count, "no heroes");
            app.Back(); yield return FxCapture.Frames(4); Assert.IsTrue(app.DailyPage.Visible); StringAssert.Contains("Won in " + moves + " moves. Try for fewer.", Words(app.DailyPage)); yield return Three("daily-07-page-won");
            app.Back(); yield return FxCapture.Frames(4); Assert.IsTrue(app.ChapterPage.Visible); StringAssert.Contains("Won in " + moves + " moves.", On(app, "ChapterDaily")); yield return Three("daily-08-journey-won");
            app.OpenBossSelect(); yield return FxCapture.Frames(4); StringAssert.Contains("Won in " + moves + " moves. Try for fewer.", On(app, "FreeDaily")); yield return Three("daily-09-free-won");

            // a better win, then midnight passes on the results: they keep their day and lead to the new fight
            yield return Go(app, "FreeDaily"); yield return Go(app, "DailyFight"); Assert.IsTrue(app.MidFight); DailyFight.Clock = () => new DateTime(2026, 12, 31, 0, 0, 5); yield return FxCapture.Frames(4); Assert.IsTrue(app.MidFight, "the fight goes on");
            yield return ChapterFlow.PlayOut(app, true); yield return new WaitForSecondsRealtime(2.5f); yield return Three("daily-10-after-midnight"); StringAssert.Contains("The fight of 30 Dec", Seen(app)); Assert.AreEqual(3, Kept("2026-12-30").Tries, "it counts for the day it was started on"); Assert.AreEqual(0, Kept("2026-12-31").Tries);
            yield return Go(app, "ResultsPrimary"); Assert.IsTrue(app.DailyPage.Visible); Assert.AreEqual("2026-12-31", app.DailyPage.Day.Ds); StringAssert.Contains("Not played yet.", Words(app.DailyPage)); FxCapture.Shot("daily-11-next-day");
            // back to the page it was opened from; and midnight while the page is open
            app.Back(); yield return FxCapture.Frames(3); Assert.IsTrue(app.BossSelect.Visible); StringAssert.DoesNotContain("Won", On(app, "FreeDaily")); yield return Go(app, "FreeDaily");
            DailyFight.Clock = () => new DateTime(2027, 1, 1, 7, 0, 0); yield return FxCapture.Frames(4); Assert.AreEqual("2027-01-01", app.DailyPage.Day.Ds); StringAssert.Contains("Friday 1 January", Words(app.DailyPage)); app.Back(); yield return FxCapture.Frames(3); StringAssert.Contains(Data.Bosses[1].Name, On(app, "FreeDaily"));
        }

        // Bug hunt 6: pause led only back into the same fight, so a player who began a daily was stuck in it until it ended.
        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator PauseLeadsOutOfTheFightToThePageItCameFrom([Values(false, true)] bool free)
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); ChapterShots.Win(app, 6); if (free) app.OpenBossSelect(); else app.OpenChapter(); yield return FxCapture.Frames(4); string card = free ? "FreeDaily" : "ChapterDaily", way = free ? "Back to Free play" : "Back to the journey";
            for (int i = 0; i < 2; i++)
            {
                yield return Go(app, card); StringAssert.EndsWith("Fight", On(app, "DailyFight"), "no try is on and none was written down"); yield return Go(app, "DailyFight"); Assert.IsTrue(app.MidFight); var g = app.Host.Game;
                app.OpenPause(); yield return FxCapture.Frames(4); StringAssert.Contains(way, On(app, "LeaveDaily")); if (i == 0) yield return Three("daily-40-pause-" + (free ? "free" : "journey"));
                app.Back(); yield return FxCapture.Frames(2); Assert.IsTrue(app.MidFight, "the Back button on pause resumes"); Assert.IsFalse(app.AnyMenuOpen); Assert.AreSame(g, app.Host.Game);
                app.OpenPause(); yield return FxCapture.Frames(2); yield return Go(app, "LeaveDaily"); Assert.AreEqual(free, app.BossSelect.Visible); Assert.AreEqual(!free, app.ChapterPage.Visible); Assert.IsFalse(app.MidFight); Assert.IsNull(app.DailyOn);
                yield return FxCapture.Frames(30); Assert.AreEqual(0, Kept("2026-12-30").Tries); Assert.IsFalse(app.Frame.Find("Pause").gameObject.activeSelf);
            }
            // the journey's own fights keep their way out
            app.OpenChapter(); app.PlayChapter(0); yield return FxCapture.Frames(4); app.OpenPause(); yield return FxCapture.Frames(4); Assert.IsFalse(ChapterFlow.Has(app, "LeaveDaily")); FxCapture.Shot("daily-41-pause-chapter");
        }

        // Bug hunt 6: the button asked the clock twice, so a midnight in between started a fight the player had not seen.
        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator TheButtonStartsTheFightOnThePageAtMidnight()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); app.Store.SetBool(HeroesSettings.AllOpen, true); app.OpenBossSelect(); yield return FxCapture.Frames(4); yield return Go(app, "FreeDaily");
            var day = app.DailyPage.Day; DateTime late = new DateTime(2026, 12, 30, 23, 59, 59), next = new DateTime(2026, 12, 31); Assert.AreNotEqual(day.Boss, DailyFight.For(next).Boss);
            // midnight passed before the tap: the new fight is shown, and none starts
            DailyFight.Clock = () => next; ChapterFlow.Press(app, "DailyFight"); Assert.IsFalse(app.MidFight); Assert.IsTrue(app.DailyPage.Visible); Assert.AreEqual("2026-12-31", app.DailyPage.Day.Ds);
            yield return FxCapture.Frames(4); DailyFight.Clock = () => late; yield return FxCapture.Frames(4); Assert.AreEqual(day.Ds, app.DailyPage.Day.Ds);
            // midnight passes just after the first look at the clock
            int asked = 0; DailyFight.Clock = () => asked++ == 0 ? late : next; ChapterFlow.Press(app, "DailyFight"); Assert.IsTrue(app.MidFight); Assert.AreEqual(day.Ds, app.DailyOn.Ds); Assert.AreEqual(Data.Bosses[day.Boss].Name, app.Host.Game.boss.D.Name);
        }

        // Bug hunt 6: a fusion in today's fight opened a card of the Discoveries book of Free play.
        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator ItWritesNothingIntoDiscoveries()
        {
            string kept = PlayerPrefs.GetString(Discoveries.PrefsKey, ""); var was = Discoveries.Enabled;
            try
            {
                PlayerPrefs.DeleteKey(Discoveries.PrefsKey); Discoveries.Reload(); Discoveries.Enabled = () => true; var fused = new GameEvent("fusion").Add("what", "Blast + blast");
                HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); app.Store.SetBool(HeroesSettings.AllOpen, true); app.StartDaily(); yield return FxCapture.Frames(4); Assert.IsTrue(app.MidFight); Assert.IsFalse(Discoveries.Listening); Discoveries.See(fused); Assert.AreEqual(0, Discoveries.FoundCount);
                app.RestartFight(); yield return FxCapture.Frames(4); Assert.IsNotNull(app.DailyOn); Assert.IsFalse(Discoveries.Listening, "nor after Restart");
                app.OpenPause(); app.LeaveDaily(); app.StartFightNow(); yield return FxCapture.Frames(4); Assert.IsTrue(Discoveries.Listening, "Free play does"); Discoveries.See(fused); Assert.AreEqual(1, Discoveries.FoundCount);
            }
            finally { Discoveries.Stop(); Discoveries.Enabled = was; PlayerPrefs.SetString(Discoveries.PrefsKey, kept); Discoveries.Reload(); }
        }

        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator EveryBossAndEveryHeroFits()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); app.Store.SetBool(HeroesSettings.AllOpen, true); app.OpenBossSelect(); yield return FxCapture.Frames(4); yield return Three("daily-20-free-new");
            yield return Go(app, "FreeDaily"); Assert.AreEqual(0, Marks(app), "with everything open no hero is still to come");
            for (int i = 0; i < 8; i++)
            {
                var now = new DateTime(2027, 1, 2).AddDays(i); DailyFight.Clock = () => now; yield return FxCapture.Frames(4); FxCapture.Shot("daily-21-day" + i);
                foreach (var body in app.DailyPage.Root.GetComponentsInChildren<Transform>().Where(t => t.name == "Body")) { var b = new Vector3[4]; ((RectTransform)body).GetWorldCorners(b); float h = 0; foreach (RectTransform r in body) h += r.rect.height; Assert.LessOrEqual(h, ((RectTransform)body.parent).rect.height, "words higher than their card on " + now); }
                var foot = new Vector3[4]; ((RectTransform)app.DailyPage.Root.GetComponentsInChildren<Transform>().First(t => t.name == "DailyBack")).GetWorldCorners(foot); var frame = new Vector3[4]; app.Frame.GetWorldCorners(frame); Assert.GreaterOrEqual(foot[0].y, frame[0].y, "the page is too long");
            }
            for (int i = 0; i < 4; i++) { ChapterShots.Win(app, 20 + i * 5); app.OpenChapter(); yield return FxCapture.Frames(4); if (i == 3) yield return Three("daily-22-journey-late"); else FxCapture.Shot("daily-22-journey-" + i); }
        }

        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator InTheVersionForPlayers()
        {
            SettingsStore.ClearSavedPlayerSettings(); PlayerVersion.ForceInTests = false; var s = SettingsStore.I; foreach (var i in s.Defaults.All()) if (i.kind == SettingKind.Toggle && i.key != HeroesSettings.Sound) s.SetBool(i.key, !i.defaultOn);   // what a tester left behind
            PlayerVersion.ForceInTests = true; yield return FxCapture.Load(); HeroesApp app = null; for (int i = 0; i < 60 && app == null; i++) { app = UnityEngine.Object.FindFirstObjectByType<HeroesApp>(); yield return null; }
            app.Init(); yield return FxCapture.Frames(3); ChapterShots.Win(app, 6); app.OpenHome(); yield return FxCapture.Frames(4); yield return Go(app, "ChapterDaily"); FxCapture.Shot("daily-30-player"); Assert.Greater(Marks(app), 0);
            yield return Go(app, "DailyFight"); Assert.IsTrue(app.MidFight); var want = DailyRecipe.Options(app.DailyOn, Tuning<DailyTuning>.I).Lab; foreach (var f in typeof(Lab).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)) Assert.AreEqual(f.GetValue(want), f.GetValue(app.Host.Game.lab), f.Name);
            yield return ChapterFlow.PlayOut(app, true); Assert.IsTrue(Kept("2026-12-30").Won);

            // a boss the journey has not opened yet is still fought here; the best on his picture; midnight while the results are open
            DailyFight.Clock = () => new DateTime(2027, 1, 1, 23, 0, 0); app.OpenHome(); yield return FxCapture.Frames(4); Assert.IsFalse(app.BossOpen(1)); yield return Go(app, "ChapterDaily"); yield return Go(app, "DailyFight"); Assert.IsTrue(app.MidFight); Assert.AreEqual(Data.Bosses[1].Name, app.Host.Game.boss.D.Name);
            DailyFight.Clock = () => new DateTime(2027, 1, 2, 9, 0, 0); app.OpenDaily(); yield return FxCapture.Frames(4); StringAssert.EndsWith("Fight", On(app, "DailyFight")); yield return Go(app, "DailyFight"); Assert.AreEqual(Data.Bosses[2].Name, app.Host.Game.boss.D.Name); yield return ChapterFlow.PlayOut(app, true);
            DailyFight.Clock = () => new DateTime(2027, 1, 3, 0, 0, 1); yield return FxCapture.Frames(4); StringAssert.Contains("The fight of 2 Jan", Seen(app)); StringAssert.Contains("Today's fight", On(app, "ResultsPrimary")); Assert.AreEqual(1, Kept("2027-01-02").Tries, "written down once");
            DailyFight.Clock = () => new DateTime(2027, 1, 2, 9, 0, 0); yield return FxCapture.Frames(4); app.OpenDaily(); yield return FxCapture.Frames(4); FxCapture.Shot("daily-31-tyrant-won");

            // after a fight of the day Free play picks its own team again
            app.OpenBossSelect(); yield return FxCapture.Frames(3); yield return Go(app, "PickTeam"); Assert.IsFalse(app.DailyPage.Visible); Assert.IsTrue(app.Frame.Find("TeamPick").gameObject.activeSelf);
        }
    }
}
