using System.Collections;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// The first-fight tutorial and the hints (category Tutorial). PlayModeSetup keeps HeroesApp.AutoOpen off, so the
    /// tutorial is off in every other test; these tests turn it on with TutorialGate.ForceInTests and put the player's own
    /// tutorial flags back afterwards.
    ///
    /// Shots go to _run/fx/: tut_01_swap ... one per step in order, tut_09_done (the closing line), tut_hint_&lt;id&gt; per
    /// hint, tut_skip_before and tut_skip_after.
    /// </summary>
    [Category("Tutorial")]
    public class TutorialShots
    {
        Dictionary<string, int?> saved;

        [SetUp] public void Keep() { saved = TutorialGate.Snapshot(); }

        [TearDown]
        public void Cleanup()
        {
            TutorialGate.ForceInTests = false;
            TutorialGate.Restore(saved);
            Time.captureFramerate = 0;
            CutsceneDirector.FastOverride = null;
            SettingsStore.ClearSavedPlayerSettings();
        }

        /// <summary>A first launch. The guided tutorial opens it only with the journey off (HeroesApp.FirstLaunch); with the journey on it is the journey's first fight.</summary>
        static IEnumerator OpenApp(bool force, System.Action<HeroesApp> got, bool journey = false)
        {
            SettingsStore.ClearSavedPlayerSettings();
            SettingsStore.I.SetBool(HeroesSettings.Chapter, journey);
            TutorialGate.ResetFirstRun();                 // a first launch
            TutorialGate.ForceInTests = force;
            yield return FxCapture.Load();
            HeroesApp app = null;
            for (int i = 0; i < 60 && app == null; i++) { app = Object.FindFirstObjectByType<HeroesApp>(); yield return null; }
            Assert.IsNotNull(app, "HeroesApp missing from the Main scene");
            app.Init();
            yield return FxCapture.Frames(3);
            got(app);
        }

        static void Click(GameObject go)
        {
            var es = EventSystem.current;
            Assert.IsNotNull(es, "no EventSystem");
            Assert.IsTrue(go.activeInHierarchy, go.name + " is not on screen");
            var ev = new PointerEventData(es) { button = PointerEventData.InputButton.Left, clickCount = 1, pointerPress = go, pointerEnter = go };
            ExecuteEvents.Execute(go, ev, ExecuteEvents.pointerEnterHandler);
            ExecuteEvents.Execute(go, ev, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(go, ev, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(go, ev, ExecuteEvents.pointerClickHandler);
        }

        static GameObject Find(HeroesApp app, string name)
        {
            foreach (var t in app.Frame.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t.gameObject;
            return null;
        }

        /// <summary>One plain matching swap, or the stash drop. True when the board took a move.</summary>
        static bool BotMove(HeroesGame hg, Game g)
        {
            if (g.stash != null) { for (int j = 0; j < g.gems.Length; j++) if (Rules.PlaceStash(g, j)) return true; return false; }
            return TutorialCoach.FindSwap(g, 3, out int a, out int b) && hg.TrySwap(a, b);
        }

        static bool Quiet(HeroesGame hg, Game g) => !hg.Busy && BossStage.InFlight == null && Rules.CanSwap(g) && g.offer == null;

        [UnityTest, Timeout(400000)]
        public IEnumerator WalkEveryStepThenWin()
        {
            HeroesApp app = null;
            yield return OpenApp(true, a => app = a);
            var coach = app.Coach; var hg = FxCapture.Game;
            Assert.IsNotNull(coach, "the app made no tutorial coach");
            Assert.IsTrue(coach.Running, "the first launch did not start the tutorial");
            Assert.IsFalse(app.AnyMenuOpen, "boss select opened over the tutorial fight");
            var g = app.Host.Game;
            Assert.IsNotNull(g, "no tutorial fight");
            Assert.IsTrue(g.single, "the tutorial fight should be one boss");
            Assert.AreEqual(Data.Bosses[Tuning<TutorialTuning>.I.boss].Name, g.boss.D.Name, "wrong tutorial boss");
            Assert.AreEqual("moves", g.mode);

            var seen = new List<string>();
            string lastKey = null, actedKey = null; int shot = 0, freeMoves = 0, frames = 0;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (coach.Running)
            {
                yield return null;
                if (++frames > 30000 || clock.Elapsed.TotalSeconds > 240) Assert.Fail("the tutorial did not end; on step " + coach.StepId);
                Assert.IsFalse(g.over, "the fight ended during the tutorial, on step " + coach.StepId);
                Assert.AreSame(g, app.Host.Game, "the tutorial fight was replaced");
                if (!coach.Showing) continue;
                string key = coach.StepNumber + ":" + coach.StepId;
                if (key != lastKey)
                {
                    lastKey = key;
                    Assert.LessOrEqual(coach.StepCount, 8, "more than 8 steps");
                    yield return FxCapture.Frames(40);   // let the hand get half way through its swipe and the ring breathe
                    if (!coach.Showing || coach.StepNumber + ":" + coach.StepId != key) continue;
                    shot++; seen.Add(coach.StepId);
                    Assert.IsTrue(coach.Overlay.SkipButton.activeInHierarchy, "no Skip button on step " + coach.StepId);
                    FxCapture.Shot("tut_" + shot.ToString("00") + "_" + coach.StepId);
                }
                if (coach.FreePlay)
                {
                    if (!Quiet(hg, g)) continue;
                    // play like a player; after three moves top up one bar (the three writes AddCharge makes, as Soak does) so the step ends soon
                    if (++freeMoves > 3)
                    {
                        foreach (var h in g.team) if (h.Hp > 0 && !h.Queued) { h.Charge = 0; h.Queued = true; g.queue.Add(h.Slot); break; }
                        yield return FxCapture.Frames(5);
                    }
                    else Assert.IsTrue(BotMove(hg, g), "free step: the bot found no move");
                    continue;
                }
                if (actedKey == key) continue;
                actedKey = key;
                if (coach.WantA >= 0)
                {
                    Assert.IsTrue(Rules.GemAdj(coach.WantA, coach.WantB), "the hand shows gems that are not neighbours");
                    // the gate refuses any other swap: a player swap elsewhere would be dropped (TrySwap is the rules call and goes round it)
                    Assert.IsTrue(hg.TrySwap(coach.WantA, coach.WantB), "the swap the step shows was not legal on step " + coach.StepId);
                }
                else if (coach.WantsFire) Assert.IsTrue(Rules.FireHero(g, coach.FireSlot), "could not fire the hero the step rings");
                else if (coach.WaitsTap) Click(coach.Overlay.NextButton);
            }

            Assert.IsTrue(TutorialGate.Done, "finishing the tutorial did not set the done flag");
            Assert.IsNull(hg.SwapGate, "the tutorial left a swap limit on");
            Assert.IsNull(hg.FireGate, "the tutorial left a tap limit on");
            foreach (var id in new[] { "swap", "hero", "line", "special", "down" }) Assert.Contains(id, seen, "step " + id + " never showed");
            Assert.IsTrue(seen.Contains("fill") || seen.Contains("cast"), "no step about the ability bar showed");
            Assert.IsFalse(g.over, "the fight should carry on after the tutorial");
            yield return FxCapture.Frames(10);
            Assert.AreEqual(Tuning<TutorialTuning>.I.doneText, coach.HintShowing, "no closing line");
            FxCapture.Shot("tut_09_done");

            // one shot per hint (the events that raise them are random in a real fight, so the test asks for each)
            Assert.IsTrue(coach.HintsOn, "the tutorial fight should show hints");
            foreach (var id in TutorialGate.HintIds)
            {
                bool natural = TutorialGate.HintSeen(id);
                // the mega hint says "the damage shown": plan a real mega for its shot, so the line shows that damage
                var bs = g.boss; string kind0 = bs.Kind; int target0 = bs.Target, timer0 = bs.Timer; double mdmg0 = bs.Mdmg; int need0 = bs.MegaNeed; bool broken0 = bs.Broken;
                if (id == "mega")
                {
                    int w = 0; while (!Quiet(hg, g) && w++ < 600) yield return null;
                    bs.Kind = "mega"; bs.Target = 0; bs.Timer = 3; bs.Broken = false;
                    if (bs.MegaNeed <= 0) bs.MegaNeed = 100;
                    bs.Mdmg = bs.MegaNeed * 0.3;
                }
                PlayerPrefs.DeleteKey(TutorialGate.HintPrefix + id);
                coach.Hint(id, again: true);
                string want = TutorialCoach.HintText(id);
                int n = 0; while (coach.HintShowing != want && n++ < 900) yield return null;
                Assert.AreEqual(want, coach.HintShowing, "hint " + id + " did not show");
                yield return FxCapture.Frames(15);
                FxCapture.Shot("tut_hint_" + id);
                if (id == "mega")
                {
                    bs.Kind = kind0; bs.Target = target0; bs.Timer = timer0; bs.Mdmg = mdmg0; bs.MegaNeed = need0; bs.Broken = broken0;
                }
                Assert.IsTrue(TutorialGate.HintSeen(id), "hint " + id + " was not remembered");
                if (natural) Debug.Log("[TutorialShots] hint " + id + " had already shown on its own");
            }
            // a hint shows once: asking again does nothing
            coach.Hint("special");
            yield return FxCapture.Frames(Mathf.CeilToInt(Tuning<TutorialTuning>.I.hintSeconds * 60) + 10);
            Assert.IsNull(coach.HintShowing, "a hint showed twice");

            // the fight goes on and can be won
            int made0 = g.made; frames = 0;
            while (!g.over)
            {
                yield return null;
                if (++frames > 30000) Assert.Fail("the fight did not end after the tutorial");
                if (g.offer != null) { Rules.PickBoost(g, 0); continue; }
                if (!Quiet(hg, g)) continue;
                if (g.made - made0 >= 3) g.boss.Hp = System.Math.Min(g.boss.Hp, 40);
                BotMove(hg, g);
            }
            Assert.Greater(g.made, made0, "no moves were made after the tutorial");
            Assert.IsTrue(g.won, "the fight after the tutorial was not won");
        }

        /// <summary>With the settings a new player has, the first launch goes straight into the journey's first fight with its own line, and the tutorial stays out of it.</summary>
        [UnityTest, Timeout(200000), Category("Quick")]
        public IEnumerator TheFirstLaunchIsTheJourneysFirstFight()
        {
            Assert.IsTrue(new SettingsStore(HeroesSettings.I, "heroes-test-none.").GetBool(HeroesSettings.Chapter), "the journey is on for a new player");
            HeroesApp app = null;
            yield return OpenApp(true, a => app = a, journey: true);
            Assert.IsTrue(app.InChapterFight, "the first launch did not start a journey fight");
            Assert.AreSame(app.Journey.Fights[0], app.ChapterFightOn);
            Assert.IsFalse(app.AnyMenuOpen, "a page opened over the first fight");
            Assert.IsFalse(app.Coach.Running, "the tutorial runs over the journey's first fight");
            Assert.IsTrue(TutorialGate.Done, "the next launch would be a first launch again");
        }

        [UnityTest, Timeout(200000), Category("Quick")]
        public IEnumerator SkipEndsTheTutorial()
        {
            HeroesApp app = null;
            yield return OpenApp(true, a => app = a);
            var coach = app.Coach; var hg = FxCapture.Game;
            int n = 0; while (!coach.Showing && n++ < 1200) yield return null;
            Assert.IsTrue(coach.Showing, "the first step never showed");
            yield return FxCapture.Frames(20);
            FxCapture.Shot("tut_skip_before");
            Click(coach.Overlay.SkipButton);
            yield return FxCapture.Frames(3);
            Assert.IsFalse(coach.Running, "Skip did not end the tutorial");
            Assert.IsTrue(TutorialGate.Done, "Skip did not set the done flag");
            Assert.IsFalse(coach.Overlay.Panel.gameObject.activeSelf, "the panel stayed up after Skip");
            Assert.IsNull(hg.SwapGate, "Skip left a swap limit on");
            var g = app.Host.Game; int made = g.made;
            n = 0; while (!Quiet(hg, g) && n++ < 600) yield return null;
            Assert.IsTrue(BotMove(hg, g), "no swap was taken after Skip");
            Assert.AreEqual(made + 1, g.made, "the fight did not take a move after Skip");
            yield return FxCapture.Frames(30);
            FxCapture.Shot("tut_skip_after");
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator OffInTestsUnlessAskedAndLabReplays()
        {
            HeroesApp app = null;
            yield return OpenApp(false, a => app = a);
            var coach = app.Coach;
            Assert.IsFalse(TutorialGate.On, "the tutorial switch is on under tests");
            Assert.IsFalse(coach.Running, "the tutorial started in a test that did not ask for it");
            Assert.IsTrue(app.AnyMenuOpen, "boss select should open when the tutorial is off");
            app.ChooseBoss("0"); yield return FxCapture.Frames(3);
            app.StartFightNow(); yield return FxCapture.Frames(5);
            Assert.IsFalse(coach.HintsOn, "hints are on in a test that did not ask for them");

            // the Lab: Reset first run clears the flag, Replay tutorial starts it (an explicit ask works with the switch off)
            TutorialGate.Done = true;
            app.OpenBossSelect(); app.OpenLab(); yield return FxCapture.Frames(3);
            var reset = Find(app, "ResetFirstRun"); var replay = Find(app, "ReplayTutorial");
            Assert.IsNotNull(reset, "no Reset first run button in the Lab");
            Assert.IsNotNull(replay, "no Replay tutorial button in the Lab");
            Click(reset); yield return FxCapture.Frames(2);
            Assert.IsFalse(TutorialGate.Done, "Reset first run did not clear the flag");
            Click(replay); yield return FxCapture.Frames(5);
            Assert.IsTrue(coach.Running, "Replay tutorial did not start the tutorial");
            Assert.IsFalse(app.AnyMenuOpen, "a menu stayed open over the replayed tutorial");
            int n = 0; while (!coach.Showing && n++ < 1200) yield return null;
            Assert.IsTrue(coach.Showing, "the replayed tutorial showed no step");
            coach.Skip();
            Assert.IsFalse(coach.Running);
        }
    }
}
