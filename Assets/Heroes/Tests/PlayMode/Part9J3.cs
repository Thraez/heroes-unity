using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 9, track J3 (HUD and menus feel), for review. Shots go to _run/fx/ as p9_j3_*, each at the frame its effect is
    /// biggest: the match pulse on three cards (sizes 3, 4 and 5), the ready rim snapping in with READY popping, the boss
    /// bar shaking with its fill flashing on a big hit and the warm lagging bars on two hurt cards, the pause screen coming in with
    /// Resume held down, and the results stars landing and then at rest. Menu motion is off in tests unless
    /// MenuMotion.ForceInTests is set, so the Menus shots stay finished; this test sets it and clears it in TearDown.
    /// </summary>
    [Category("Part9")]
    public class Part9J3
    {
        [TearDown] public void MotionOff() { MenuMotion.ForceInTests = false; SettingsStore.ClearSavedPlayerSettings(); }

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

        [UnityTest]
        public IEnumerator CardPulse()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            var hg = FxCapture.Game;
            hg.PulseCard(0, 3); hg.PulseCard(2, 4); hg.PulseCard(4, 5);
            // the pulse starts 0.33 s after the match and peaks 0.14 s later; the ring is a third of the way out then. The
            // white flare on the 5-match (0.12 s) is over by this frame, so the portraits show clean.
            var k = Tuning<HeroesGameHudTuning>.I;
            yield return FxCapture.Frames(Mathf.RoundToInt((k.matchPulseDelay + k.matchPulseTime * 0.5f) * 60f));
            FxCapture.Shot("p9_j3_card_pulse");
        }

        [UnityTest]
        public IEnumerator ReadyRim()
        {
            // tap-fire holds a full hero until it is tapped, so the ready look stays on screen
            yield return FxCapture.Load(seed: 7, boss: 0, lab: "tapfire");
            yield return FxCapture.Frames(30);
            var g = FxCapture.Game.Game;
            // card 1 ready a second ago (the rim at rest, breathing), card 3 just now (the rim closing in from wide, READY still big)
            g.team[1].Charge = g.team[1].Need;
            yield return FxCapture.Frames(60);
            g.team[3].Charge = g.team[3].Need;
            yield return FxCapture.Frames(3);
            FxCapture.Shot("p9_j3_ready_rim");
        }

        [UnityTest]
        public IEnumerator HitBars()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(30);
            var g = FxCapture.Game.Game;
            // two hurt cards first: by the shot (frame 12) their quick white flash (0.08 s) is gone and the warm lagging bar
            // still holds the lost part (it holds 0.3 s before it drains)
            g.team[0].Hp -= g.team[0].Max * 0.45;
            g.team[2].Hp -= g.team[2].Max * 0.3;
            yield return FxCapture.Frames(9);
            // then a big boss hit, 3 frames before the shot: the bar mid shake, the fill flash (0.2 s) still on under the text
            g.boss.Hp -= g.boss.Max * 0.14;
            yield return FxCapture.Frames(3);
            FxCapture.Shot("p9_j3_hit_bars");
        }

        [UnityTest]
        public IEnumerator PauseEntersWithPress()
        {
            HeroesApp app = null;
            yield return OpenApp(a => app = a);
            MenuMotion.ForceInTests = true;
            app.StartFightNow(); yield return FxCapture.Frames(40);
            app.OpenPause();
            var pause = app.Frame.Find("Pause");
            Assert.IsNotNull(pause, "no pause screen");
            var resume = pause.GetComponentInChildren<Button>(false);
            Assert.IsNotNull(resume, "no Resume button");
            var es = EventSystem.current; Assert.IsNotNull(es, "no EventSystem");
            var ev = new PointerEventData(es) { button = PointerEventData.InputButton.Left, pointerPress = resume.gameObject };
            ExecuteEvents.Execute(resume.gameObject, ev, ExecuteEvents.pointerDownHandler);
            yield return FxCapture.Frames(4);   // the panel faded in to about 70% and 55 px low, Resume sunk
            FxCapture.Shot("p9_j3_pause_enter");
            var press = resume.GetComponent<UiPress>();
            Assert.IsNotNull(press, "Resume has no press motion");
            Assert.Less(press.Scale, 0.99f, "Resume did not sink while held");
            ExecuteEvents.Execute(resume.gameObject, ev, ExecuteEvents.pointerUpHandler);
            yield return FxCapture.Frames(60);
            Assert.AreEqual(1f, resume.transform.localScale.x, 0.002f, "Resume did not settle back to full size");
            app.Resume();
        }

        [UnityTest]
        public IEnumerator ResultsStars()
        {
            HeroesApp app = null;
            yield return OpenApp(a => app = a);
            MenuMotion.ForceInTests = true;
            app.StartFightNow(); yield return FxCapture.Frames(60);
            var g = app.Host.Game;
            g.won = true; g.over = true; g.endT = g.t; g.stars = 2; g.score = 4321;
            // the app opens results after Theme.resultsDelay in real seconds; poll frames so the shots count from the opening
            float until = Time.realtimeSinceStartup + app.Theme.resultsDelay + 5f;
            while (!app.AnyMenuOpen && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsTrue(app.AnyMenuOpen, "results did not open after the fight ended");
            var k = Tuning<UiKitTuning>.I;
            // 0.70 s after the stars start: both won stars have landed (the stamp is 0.34 s, the second starts at 0.32 s) and
            // both ray bursts are out with their gold glow (rays 0.9 s from each landing: the first at about 0.57 of its life,
            // tips near 180 px out, the second at about 0.21, still bright); the score still counting (1.1 s from 0.3 s)
            const float AfterStarsStart = 0.70f;
            yield return FxCapture.Frames(Mathf.RoundToInt((k.starFirst + AfterStarsStart) * 60f));
            FxCapture.Shot("p9_j3_results_star");
            yield return FxCapture.Frames(150);
            FxCapture.Shot("p9_j3_results_done");
        }
    }
}
