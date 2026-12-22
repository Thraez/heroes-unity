using System.Collections;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.VFX;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Round 1, bet 5: the Discoveries page empty, half found and all found, the menu with the link, and the ribbon in
    /// a fight. Shots go to _run/fx/disc-*.png; look at them.</summary>
    public class DiscoveriesShots
    {
        string savedPrefs;

        [SetUp] public void SetUp() { savedPrefs = PlayerPrefs.GetString(Discoveries.PrefsKey, ""); }

        [TearDown]
        public void TearDown()
        {
            if (savedPrefs.Length > 0) PlayerPrefs.SetString(Discoveries.PrefsKey, savedPrefs); else PlayerPrefs.DeleteKey(Discoveries.PrefsKey);
            Discoveries.Reload(); Discoveries.Stop(); SettingsStore.ClearSavedPlayerSettings();
        }

        static IEnumerator OpenApp(System.Action<HeroesApp> got)
        {
            SettingsStore.ClearSavedPlayerSettings();
            yield return FxCapture.Load();
            HeroesApp app = null;
            for (int i = 0; i < 60 && app == null; i++) { app = Object.FindFirstObjectByType<HeroesApp>(); yield return null; }
            Assert.IsNotNull(app, "HeroesApp missing from Main scene");
            app.Init(); yield return FxCapture.Frames(3); got(app);
        }

        static void Found(params string[] keys) { PlayerPrefs.SetString(Discoveries.PrefsKey, Discoveries.Serialise(keys)); Discoveries.Reload(); }

        static IEnumerator Page(HeroesApp app, string name)
        {
            app.OpenDiscoveries(); yield return FxCapture.Frames(4);
            foreach (var (at, tag) in new[] { (1f, "1"), (0.5f, "2"), (0f, "3") })
            {
                app.DiscoveriesPage.ScrollTo(at); yield return FxCapture.Frames(3); FxCapture.Shot("disc-" + name + "-" + tag);
            }
            app.CloseDiscoveries(); yield return FxCapture.Frames(2);
        }

        [UnityTest, Category("Menus")]
        public IEnumerator ThePageEmptyHalfFoundAndAllFound()
        {
            HeroesApp app = null; yield return OpenApp(a => app = a);
            app.Store.SetBool(HeroesSettings.Discoveries, true);
            Found(); yield return Page(app, "empty");
            var keys = Discoveries.All.Select(x => x.Key).ToArray();
            Found(keys.Where((k, i) => i % 2 == 0).ToArray()); yield return Page(app, "half");
            Found(keys); yield return Page(app, "all");
            Assert.AreEqual(keys.Length, Discoveries.FoundCount);
        }

        [UnityTest, Category("Menus")]
        public IEnumerator TheLinkOnTheMenuFollowsTheSetting()
        {
            HeroesApp app = null; yield return OpenApp(a => app = a);
            app.OpenBossSelect(); yield return FxCapture.Frames(3);
            Assert.IsFalse(app.BossSelect.LinkShown, "off by default: no link"); FxCapture.Shot("disc-menu-link-off");
            app.Store.SetBool(HeroesSettings.Discoveries, true); yield return FxCapture.Frames(4);
            Assert.IsTrue(app.BossSelect.LinkShown); FxCapture.Shot("disc-menu-link-on");
            app.Store.SetBool(HeroesSettings.Discoveries, false); yield return FxCapture.Frames(4);
            Assert.IsFalse(app.BossSelect.LinkShown, "off again: the link goes");
            app.OpenDiscoveries(); yield return FxCapture.Frames(2); Assert.IsFalse(app.DiscoveriesPage.Visible, "the page does not open with the setting off");
        }

        [UnityTest, Category("Menus")]
        public IEnumerator ATappedCardPlaysItsPictureAndTheSheetIsFreedOnClose()
        {
            HeroesApp app = null; yield return OpenApp(a => app = a);
            app.Store.SetBool(HeroesSettings.Discoveries, true); Found("fuse-blast-prism", "break-counter", "team-cast");
            string sheet = Discoveries.Entry("fuse-blast-prism").Art.Loop; FxArt.Free(sheet); Assert.IsFalse(FxArt.Loaded(sheet));
            app.OpenDiscoveries(); yield return FxCapture.Frames(4);
            Assert.IsFalse(app.DiscoveriesPage.PlayCard("team-finisher"), "an unfound card does not play");
            Assert.IsTrue(app.DiscoveriesPage.PlayCard("fuse-blast-prism")); Assert.IsTrue(FxArt.Loaded(sheet));
            float until = Time.realtimeSinceStartup + 0.35f; while (Time.realtimeSinceStartup < until) yield return null;
            FxCapture.Shot("disc-playing"); Assert.AreEqual(sheet, app.DiscoveriesPage.Loop.Sheet);
            app.CloseDiscoveries(); yield return FxCapture.Frames(3);
            Assert.IsFalse(FxArt.Loaded(sheet), "the sheet the page loaded goes when it closes");
        }

        [UnityTest, Category("Menus")]
        public IEnumerator UnderReducedMotionTheTappedCardShowsOneStillFrame()
        {
            HeroesApp app = null; yield return OpenApp(a => app = a);
            app.Store.SetBool(HeroesSettings.Discoveries, true); app.Store.SetBool(HeroesSettings.ReducedMotion, true); Found("fuse-blast-prism");
            app.OpenDiscoveries(); yield return FxCapture.Frames(4);
            Assert.IsTrue(app.DiscoveriesPage.PlayCard("fuse-blast-prism")); Assert.IsTrue(app.DiscoveriesPage.Loop.Still);
            yield return FxCapture.Frames(5); FxCapture.Shot("disc-playing-still");
            app.CloseDiscoveries();
        }

        [UnityTest, Category("Menus")]
        public IEnumerator TheRibbonShowsOnceForAboutTwoSecondsInARealFight()
        {
            HeroesApp app = null; yield return OpenApp(a => app = a);
            app.Store.SetBool(HeroesSettings.Discoveries, true); Found();
            UnityEngine.Random.InitState(11); app.StartFightNow(); yield return FxCapture.Frames(90);
            Assert.IsTrue(Discoveries.Listening, "a real fight is listened to");
            Discoveries.See(new GameEvent("fusion").Add("what", "Blast + prism").Add("a", 0).Add("b", 1));
            Discoveries.See(new GameEvent("fusion").Add("what", "Blast + prism").Add("a", 0).Add("b", 1));
            Discoveries.See(new GameEvent("fusion").Add("what", "Prism + prism").Add("a", 0).Add("b", 1));
            Assert.AreEqual(2, app.Ribbon.Waiting + (app.Ribbon.Showing != null ? 1 : 0), "found once each, queued one at a time");
            float t0 = Time.realtimeSinceStartup, shot = -1, firstEnd = -1;
            while (Time.realtimeSinceStartup < t0 + 8)
            {
                yield return null;
                if (shot < 0 && app.Ribbon.Visible && app.Ribbon.Age > 0.5f) { FxCapture.Shot("disc-ribbon"); shot = Time.realtimeSinceStartup - t0; Assert.AreEqual("Blast and prism", app.Ribbon.Showing); }
                if (shot >= 0 && firstEnd < 0 && app.Ribbon.Showing != "Blast and prism") firstEnd = Time.realtimeSinceStartup - t0;
            }
            Assert.GreaterOrEqual(shot, 0, "the ribbon showed"); Assert.Greater(firstEnd, 0, "the first ribbon left");
            Assert.IsNull(app.Ribbon.Showing, "both are done"); Assert.AreEqual(0, app.Ribbon.Waiting);
            Assert.AreEqual(2, Discoveries.FoundCount);
        }
    }
}
