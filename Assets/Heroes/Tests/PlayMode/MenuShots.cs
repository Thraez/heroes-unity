using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Screenshots of every menu screen (into _run/fx/menu-*.png) and a click test that goes through the EventSystem.
    /// PlayModeSetup turns HeroesApp.AutoOpen off for the other tests; these tests call Init() themselves.</summary>
    public class MenuShots
    {
        /// <summary>HeroesApp picks a fight seed from UnityEngine.Random when the player starts one (HeroesGame.seed stays 0 for players).
        /// The tests fix the Random state instead, so the board and the boss's strike target are the same every run and the
        /// screenshot diff only shows real changes. The game's own seed logic is not touched.</summary>
        const int ShotSeed = 7;
        static void FixSeed() { Random.InitState(ShotSeed); }

        static IEnumerator OpenApp(System.Action<HeroesApp> got)
        {
            SettingsStore.ClearSavedPlayerSettings();
            FixSeed();
            yield return FxCapture.Load(ShotSeed);
            HeroesApp app = null;
            for (int i = 0; i < 60 && app == null; i++) { app = Object.FindFirstObjectByType<HeroesApp>(); yield return null; }
            Assert.IsNotNull(app, "HeroesApp missing from Main scene");
            FixSeed();
            app.Init();
            yield return FxCapture.Frames(3);
            got(app);
        }

        [UnityTest, Category("Menus")]
        public IEnumerator EveryMenuScreen()
        {
            HeroesApp app = null;
            yield return OpenApp(a => app = a);
            app.OpenBossSelect(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-1-boss-select");   // bosses have no art yet: the fallback look
            app.ChooseBoss("0"); yield return FxCapture.Frames(3); FxCapture.Shot("menu-2-team-pick");
            // Mirel Tidecall (Tide, pick 1) has painted art; the shot shows her splash behind the panel.
            app.InspectHero(1, 1); yield return FxCapture.Frames(3); FxCapture.Shot("menu-2b-team-pick-inspect");
            app.OpenSettings(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-3-settings");
            app.OpenLab(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-4-lab");
            app.CloseLab(); app.CloseSettings();
            FixSeed();   // StartFightNow draws its fight seed from UnityEngine.Random
            app.StartFightNow(); yield return FxCapture.Frames(90); FxCapture.Shot("menu-5-fight");
            app.OpenPause(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-6-pause");
            // OpenBossInfo does nothing while a menu is open, so close the pause menu first.
            app.Resume(); yield return FxCapture.Frames(3);
            Assert.IsFalse(app.AnyMenuOpen, "a menu is still open before boss info");
            app.OpenBossInfo(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-7-boss-info");
            app.CloseBossInfo(); yield return FxCapture.Frames(3);
            // End the fight by hand (the rules end it through a private method); the app opens results after Theme.resultsDelay.
            var g = app.Host.Game;
            g.won = true; g.over = true; g.endT = g.t; g.stars = 2; g.score = 1234;
            // The app times the delay in real seconds, and batchmode runs far above 60 fps, so wait real time, not frames.
            yield return new WaitForSecondsRealtime(app.Theme.resultsDelay + 0.5f); yield return FxCapture.Frames(3);
            Assert.IsTrue(app.AnyMenuOpen, "results did not open after the fight ended");
            FxCapture.Shot("menu-8-results");
            SettingsStore.ClearSavedPlayerSettings();
        }

        /// <summary>Send down, up and click to a button's GameObject the way the input module would.</summary>
        static void Click(GameObject go)
        {
            var es = EventSystem.current;
            Assert.IsNotNull(es, "no EventSystem");
            var ev = new PointerEventData(es) { button = PointerEventData.InputButton.Left, clickCount = 1, pointerPress = go, pointerEnter = go };
            ExecuteEvents.Execute(go, ev, ExecuteEvents.pointerEnterHandler);
            ExecuteEvents.Execute(go, ev, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(go, ev, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(go, ev, ExecuteEvents.pointerClickHandler);
        }

        [UnityTest, Category("Part7")]
        public IEnumerator BossSelectHasASettingsButton()
        {
            HeroesApp app = null;
            yield return OpenApp(a => app = a);
            app.OpenBossSelect(); yield return FxCapture.Frames(3);
            FxCapture.Shot("part7-menu-bossselect-settings");
            var bossSel = app.Frame.Find("BossSelect"); var settings = app.Frame.Find("SettingsPanel");
            Button btn = null;
            foreach (var tr in bossSel.GetComponentsInChildren<Transform>(false))
                if (tr.name == "SettingsRow") btn = tr.GetComponentInChildren<Button>(false);   // its first button is Settings
            Assert.IsNotNull(btn, "no Settings button on boss select");
            Click(btn.gameObject); yield return FxCapture.Frames(3);
            Assert.IsTrue(settings.gameObject.activeSelf, "Settings panel did not open from boss select");
            FxCapture.Shot("part7-menu-settings-from-bossselect");
            app.CloseSettings();
            SettingsStore.ClearSavedPlayerSettings();
        }

        [UnityTest, Category("Menus")]
        public IEnumerator ClickThroughEventSystemChangesScreen()
        {
            HeroesApp app = null;
            yield return OpenApp(a => app = a);
            var bossSel = app.Frame.Find("BossSelect"); var team = app.Frame.Find("TeamPick");
            Assert.IsNotNull(bossSel); Assert.IsNotNull(team);
            app.OpenBossSelect(); yield return FxCapture.Frames(3);
            Assert.IsTrue(bossSel.gameObject.activeSelf); Assert.IsFalse(team.gameObject.activeSelf);
            Assert.IsNotNull(EventSystem.current, "HeroesApp did not build an EventSystem");

            // The first button inside the boss list is the first boss.
            var first = bossSel.GetComponentInChildren<Button>(false);
            Assert.IsNotNull(first, "no button on the boss select screen");
            Click(first.gameObject);
            yield return FxCapture.Frames(3);

            Assert.IsFalse(bossSel.gameObject.activeSelf, "boss select should close after tapping a boss");
            Assert.IsTrue(team.gameObject.activeSelf, "team pick should open after tapping a boss");
            Assert.AreEqual("0", app.Store.GetString(HeroesSettings.Boss));
            SettingsStore.ClearSavedPlayerSettings();
        }
    }
}
