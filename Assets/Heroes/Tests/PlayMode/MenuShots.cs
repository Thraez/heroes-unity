using System.Collections;
using Heroes.Logic;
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
        static IEnumerator OpenApp(System.Action<HeroesApp> got)
        {
            SettingsStore.ClearSavedPlayerSettings();
            yield return FxCapture.Load();
            HeroesApp app = null;
            for (int i = 0; i < 60 && app == null; i++) { app = Object.FindFirstObjectByType<HeroesApp>(); yield return null; }
            Assert.IsNotNull(app, "HeroesApp missing from Main scene");
            app.Init();
            yield return FxCapture.Frames(3);
            got(app);
        }

        /// <summary>Ends the running fight by hand (the rules end it through a private method) with numbers that agree with each
        /// other, so every block of the results screen has something to show. The app opens results after Theme.resultsDelay, after a win once the team has cheered.</summary>
        static IEnumerator EndFight(HeroesApp app, bool won)
        {
            var g = app.Host.Game;
            double[] hits = { 5200, 2100, 3400, 800, 1500 };
            for (int i = 0; i < g.team.Length; i++) app.Damage.See(new GameEvent("bosshit").Add("d", hits[i]).Add("slot", i));
            g.made = won ? g.par + 2 : 9; g.bestHit = 2450; g.maxChain = 4; g.specials = 6; g.fell = !won;
            g.stars = won ? 2 : 0; g.score = won ? 12340 : 4200;   // a win over par with nobody down is two stars
            if (!won) { foreach (var h in g.team) h.Hp = 0; g.boss.Hp = g.boss.Max * 0.3; }
            g.won = won; g.over = true; g.endT = g.t;
            // The app times the delay in real seconds, and batchmode runs far above 60 fps, so wait real time, not frames.
            float until = Time.realtimeSinceStartup + (won ? app.Theme.resultsCheer.y : app.Theme.resultsDelay) + 5f;
            while (!app.AnyMenuOpen && Time.realtimeSinceStartup < until) yield return null;
            yield return FxCapture.Frames(3);
            Assert.IsTrue(app.AnyMenuOpen, "results did not open after the fight ended");
        }

        [UnityTest, Category("Menus"), Category("Quick")]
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
            // The app picks the fight seed with UnityEngine.Random, so fix that state first: the same board every run.
            UnityEngine.Random.InitState(11);
            app.StartFightNow(); yield return FxCapture.Frames(90); FxCapture.Shot("menu-5-fight");
            app.OpenPause(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-6-pause");
            // OpenBossInfo does nothing while a menu is open, so close the pause menu first.
            app.Resume(); yield return FxCapture.Frames(3);
            Assert.IsFalse(app.AnyMenuOpen, "a menu is still open before boss info");
            app.OpenBossInfo(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-7-boss-info");
            app.CloseBossInfo(); yield return FxCapture.Frames(3);
            // End the fight by hand (the rules end it through a private method); the app opens results once the team has cheered.
            yield return EndFight(app, true);
            FxCapture.Shot("menu-8-results");
            SettingsStore.ClearSavedPlayerSettings();
        }

        /// <summary>The states the main walk does not reach: both sheets, Free picks, the longest hero cards, team pick in the
        /// middle of a fight, boss info before a fight, and a lost fight.</summary>
        [UnityTest, Category("Menus")]
        public IEnumerator MenuStatesTheMainWalkMisses()
        {
            HeroesApp app = null;
            yield return OpenApp(a => app = a);
            app.OpenBossSelect(); app.OpenBossPreview(2); yield return FxCapture.Frames(3); FxCapture.Shot("menu-7b-boss-info-before-fight");
            app.CloseBossInfo();
            app.ChooseBoss("run"); yield return FxCapture.Frames(3); FxCapture.Shot("menu-2c-team-pick-run");
            app.ChooseBoss("0");
            app.OpenTeamRules(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-2d-team-rules");
            app.OpenBossSelect(); app.OpenTeamPick(); app.OpenContracts(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-2e-contracts");
            app.OpenBossSelect(); app.OpenTeamPick();
            foreach (var key in new[] { "wants", "bonds", "elements" }) app.Store.SetBool(key, true);
            app.RefreshAll(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-2f-team-pick-long-cards");
            foreach (var key in new[] { "wants", "bonds", "elements" }) app.Store.SetBool(key, false);
            app.Store.SetBool("heropieces", true); app.RefreshAll(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-2i-team-pick-hero-pieces");
            app.OpenBossPreview(1); yield return FxCapture.Frames(3); FxCapture.Shot("menu-7c-boss-info-hero-pieces");
            yield return ScrollBossInfoToItsEnd(app); FxCapture.Shot("menu-7d-boss-info-hero-pieces-end"); app.CloseBossInfo();
            app.Store.SetBool("heropieces", false);
            app.Store.SetBool("freepick", true); app.RefreshAll(); app.TapSlot(1);
            yield return FxCapture.Frames(3); FxCapture.Shot("menu-2g-free-picks");
            app.Store.SetBool("freepick", false); app.RefreshAll();

            UnityEngine.Random.InitState(11);
            app.StartFightNow(); yield return FxCapture.Frames(30);
            app.OpenPause(); app.OpenTeamPick(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-2h-team-pick-mid-fight");
            app.Resume(); yield return FxCapture.Frames(3);
            yield return EndFight(app, false);
            FxCapture.Shot("menu-8b-results-loss");
            // The daily adds its date, its own lines and Copy result, so it is the tallest results screen.
            app.StartDaily(); yield return FxCapture.Frames(30);
            yield return EndFight(app, true); FxCapture.Shot("menu-8c-results-daily");
            SettingsStore.ClearSavedPlayerSettings();
        }

        /// <summary>The longest boss page must say there is more below, and its last line must clear the list's bottom edge once scrolled.</summary>
        static IEnumerator ScrollBossInfoToItsEnd(HeroesApp app)
        {
            var page = app.Frame.Find("BossInfo"); var scroll = page.GetComponentInChildren<ScrollRect>(); GameObject more = null;
            foreach (var t in page.GetComponentsInChildren<Transform>(true)) if (t.name == "More") more = t.gameObject;
            Assert.IsNotNull(more, "no More mark on the boss page");
            Assert.AreEqual(scroll.vertical, more.activeSelf, "the More mark shows exactly when the page is too long");
            scroll.verticalNormalizedPosition = 0; yield return FxCapture.Frames(3);
            Assert.IsFalse(more.activeSelf, "the More mark must go away at the end");
            var last = (RectTransform)scroll.content.GetChild(scroll.content.childCount - 1); var line = new Vector3[4]; var view = new Vector3[4];
            last.GetWorldCorners(line); scroll.viewport.GetWorldCorners(view);
            Assert.GreaterOrEqual(line[0].y, view[0].y - 0.01f, "the last line of the boss page is still cut off at the end of the scroll");
        }

        /// <summary>The Lab once per section chip. The last sections cannot reach the top of the list, so those shots differ little.</summary>
        [UnityTest, Category("Menus")]
        public IEnumerator EveryLabSection()
        {
            HeroesApp app = null;
            yield return OpenApp(a => app = a);
            app.OpenBossSelect();
            foreach (var name in LabPanel.Chips)
            {
                app.OpenLabAt(name); yield return FxCapture.Frames(3); FxCapture.Shot("menu-4-lab-" + name.ToLowerInvariant());
                if (name != "Abilities") continue;
                // the rest of the long abilities list, a screen at a time
                foreach (var s in Object.FindObjectsByType<ScrollRect>(FindObjectsSortMode.None))
                    if (s.vertical && s.content.rect.height > s.viewport.rect.height * 2f)
                        for (int k = 1; k <= 3; k++)
                        { s.content.anchoredPosition += new Vector2(0, s.viewport.rect.height * 0.9f); yield return FxCapture.Frames(3); FxCapture.Shot("menu-4-lab-abilities-" + k); }
            }
            app.CloseLab();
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
            var bossSel = app.Frame.Find("BossSelect"); var settings = app.Frame.Find("SettingsPanel");
            Button btn = null;
            foreach (var tr in bossSel.GetComponentsInChildren<Transform>(false))
                if (tr.name == "SettingsRow")   // Journey and Settings
                    foreach (var b in tr.GetComponentsInChildren<Button>(false)) { var t = b.GetComponentInChildren<TMPro.TMP_Text>(); if (t != null && t.text == "Settings") btn = b; }
            Assert.IsNotNull(btn, "no Settings button on boss select");
            Click(btn.gameObject); yield return FxCapture.Frames(3);
            Assert.IsTrue(settings.gameObject.activeSelf, "Settings panel did not open from boss select");
            app.CloseSettings();
            SettingsStore.ClearSavedPlayerSettings();
        }

        [UnityTest, Category("Menus"), Category("Quick")]
        public IEnumerator ClickThroughEventSystemChangesScreen()
        {
            HeroesApp app = null;
            yield return OpenApp(a => app = a);
            var bossSel = app.Frame.Find("BossSelect"); var team = app.Frame.Find("TeamPick");
            Assert.IsNotNull(bossSel); Assert.IsNotNull(team);
            app.OpenBossSelect(); yield return FxCapture.Frames(3);
            Assert.IsTrue(bossSel.gameObject.activeSelf); Assert.IsFalse(team.gameObject.activeSelf);
            Assert.IsNotNull(EventSystem.current, "HeroesApp did not build an EventSystem");

            // The first boss; the card of today's fight stands above the list.
            var first = System.Array.Find(bossSel.GetComponentsInChildren<Button>(false), b => b.name == "Boss0");
            Assert.IsNotNull(first, "no button on the boss select screen");
            // It starts on the first three; a tap takes the first one out, and the gold button goes on with the two left.
            Click(first.gameObject);
            yield return FxCapture.Frames(3);
            Assert.IsTrue(bossSel.gameObject.activeSelf, "a tap on a boss picks it and stays on the screen");
            Assert.AreEqual("1,2", app.Store.GetString(HeroesSettings.Boss));
            FxCapture.Shot("menu-1b-boss-select-two");
            Click(GameObject.Find("PickTeam"));
            yield return FxCapture.Frames(3);
            Assert.IsFalse(bossSel.gameObject.activeSelf, "boss select should close after the gold button");
            Assert.IsTrue(team.gameObject.activeSelf, "team pick should open after the gold button");
            FxCapture.Shot("menu-2j-team-pick-two");
            app.ChooseBoss("0,1,2,3"); yield return FxCapture.Frames(3); FxCapture.Shot("menu-2k-team-pick-four");
            app.OpenBossSelect(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-1c-boss-select-four");
            app.OpenTeamPick(); app.StartFightNow(); yield return FxCapture.Frames(30); FxCapture.Shot("menu-9-fight-four-bosses");
            SettingsStore.ClearSavedPlayerSettings();
        }
    }
}
