using System;
using System.Collections;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Heroes.Tests.PlayMode
{
    /// <summary>The first chapter through its real buttons: menu, path, fight, results, next, the Easier button, and the switch
    /// off. ChapterShots takes the pictures (_run/fx/chapter-*.png); look at them.</summary>
    public class ChapterFlow
    {
        [TearDown] public void Clean() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; SettingsStore.ClearSavedPlayerSettings(); }

        internal static IEnumerator Open(Action<HeroesApp> got, bool on = true)
        {
            SettingsStore.ClearSavedPlayerSettings(); yield return FxCapture.Load();
            HeroesApp app = null; for (int i = 0; i < 60 && app == null; i++) { app = UnityEngine.Object.FindFirstObjectByType<HeroesApp>(); yield return null; }
            Assert.IsNotNull(app); app.Init(); app.Store.SetBool(HeroesSettings.Chapter, on); yield return FxCapture.Frames(3); app.OpenBossSelect(); yield return FxCapture.Frames(3); got(app);
        }

        /// <summary>Presses the button with this name on the page on top. Fails when it is not there or cannot be used.</summary>
        internal static void Press(HeroesApp app, string name)
        {
            var b = app.Frame.GetComponentsInChildren<Button>().FirstOrDefault(x => x.name == name && x.IsInteractable()); Assert.IsNotNull(b, "no button " + name + " to press"); b.onClick.Invoke();
        }
        internal static bool Has(HeroesApp app, string name) => app.Frame.GetComponentsInChildren<Button>().Any(x => x.name == name);

        /// <summary>A boss box of the fight: there and seen, there but hidden under a line, or left out.</summary>
        static string Box(string name)
        {
            var t = FxCapture.Game.GetComponentsInChildren<RectTransform>(true).Concat(UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None)).First(x => x.name == name);
            var g = t.GetComponent<CanvasGroup>(); return !t.gameObject.activeInHierarchy ? "out" : g != null && g.alpha < 0.5f ? "hidden" : "seen";
        }

        /// <summary>Real swaps until the rules end the fight, with the boss or the team worn down from the second move.</summary>
        internal static IEnumerator PlayToTheEnd(HeroesApp app, bool win)
        {
            var hg = FxCapture.Game; var g = app.Host.Game; var rnd = new System.Random(5);
            for (int f = 0; f < 20000 && !g.over; f++)
            {
                yield return null; if (g.over || app.AnyMenuOpen || hg.Busy || BossStage.InFlight != null || !Rules.BoardFree(g) || !Rules.CanSwap(g)) continue;
                if (g.made >= 2 && g.vault != null) { var v = g.vault; if (!win) g.boss.Timer = 1; else { g.boss.Timer = 5; v.Got = v.Keys - 1; if (v.Area.Count > 2) v.Area.RemoveRange(2, v.Area.Count - 2); } }
                else if (g.made >= 2) { if (win) g.boss.Hp = Math.Min(g.boss.Hp, 20); else foreach (var h in g.team) { h.Hp = Math.Min(h.Hp, 1); h.Shield = 0; } }
                Soak.Move(hg, g, rnd);
            }
            Assert.IsTrue(g.over, "the fight did not end"); Assert.AreEqual(win, g.won);
        }

        /// <summary>The same, then the results page.</summary>
        internal static IEnumerator PlayOut(HeroesApp app, bool win)
        {
            yield return PlayToTheEnd(app, win);
            float until = Time.realtimeSinceStartup + 15; while (!app.AnyMenuOpen && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsTrue(app.AnyMenuOpen, "no results"); yield return FxCapture.Frames(3);
        }

        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator MenuPathFightResultsNext()
        {
            HeroesApp app = null; yield return Open(a => app = a); var c = ChapterData.I; var p = app.Progress;
            Press(app, "ChapterButton"); yield return FxCapture.Frames(3); Assert.IsTrue(app.ChapterPage.Visible); Assert.AreEqual(0, app.ChapterPage.Picked);
            Press(app, "Face4"); yield return FxCapture.Frames(2); Assert.AreEqual(4, app.ChapterPage.Picked); Assert.IsFalse(app.ChapterPage.FightButton.Interactable, "a later fight is not open yet");
            Press(app, "Face0"); yield return FxCapture.Frames(2); Press(app, "ChapterFight"); yield return FxCapture.Frames(5);
            var g = app.Host.Game; Assert.IsTrue(app.InChapterFight); Assert.IsFalse(app.AnyMenuOpen); Assert.AreEqual(c.fights[0].bosses[0].hp, g.boss.Max); Assert.IsTrue(g.lab.noblasts && g.lab.nocasts);
            for (int i = 0; i < 600 && !app.Coach.LessonShowing; i++) yield return null; Assert.IsTrue(app.Coach.LessonShowing, "the first fight says its line");
            Assert.IsFalse(app.Coach.Running, "the eight step tutorial is not on top");
            yield return FxCapture.Frames(3); Assert.AreEqual("out", Box("TraitBox"), "no trait in the first fight"); Assert.AreEqual("seen", Box("IntentBox"));

            yield return PlayOut(app, true); Assert.IsFalse(app.Coach.LessonShowing); Assert.IsTrue(p.Of(0).Won); Assert.IsTrue(p.HasShown("teach.matches"));
            foreach (var b in Data.Bosses) Assert.IsNull(app.Store.GetBest(app.Store.BestKeyFor(g)), "a chapter fight is no best");
            Press(app, "ResultsPrimary"); yield return FxCapture.Frames(5); Assert.AreEqual("blasts", app.ChapterFightOn?.id, "Next fight goes on to the second"); Assert.IsFalse(app.AnyMenuOpen);

            // two losses, then Easier; the win is noted and opens the next fight
            yield return PlayOut(app, false); Assert.IsFalse(Has(app, "ResultsEasier"), "one loss is not enough"); Press(app, "ResultsPrimary"); yield return FxCapture.Frames(5); Assert.AreEqual("blasts", app.ChapterFightOn?.id);
            yield return PlayOut(app, false); Assert.IsTrue(Has(app, "ResultsEasier")); Press(app, "ResultsEasier"); yield return FxCapture.Frames(5);
            Assert.AreEqual(Math.Round(c.fights[1].bosses[0].hp * 0.85), app.Host.Game.boss.Max);
            yield return PlayOut(app, true); Assert.IsTrue(p.Of(1).Easier); Assert.AreEqual(1, p.Of(1).Stars); Press(app, "ResultsChapter"); yield return FxCapture.Frames(3); Assert.AreEqual(2, app.ChapterPage.Picked);

            // a fight with a free team goes over the team screen, and picking there leaves the normal team alone
            for (int i = 1; i < 5; i++) p.Record(i, true, 2, 20, false); Assert.IsTrue(p.Choose("vessa-coalheart"));
            var normal = (int[])app.Store.Team.Select(t => t.Pick).ToArray(); app.OpenChapter(); yield return FxCapture.Frames(3); Assert.AreEqual(5, app.ChapterPage.Picked);
            Press(app, "ChapterFight"); yield return FxCapture.Frames(3); Assert.AreEqual("casts", app.ChapterPickFor?.id); app.TapHero(0, 2); Assert.AreEqual(0, p.Team[0], "Brann is not won yet"); app.TapHero(0, 1); Assert.AreEqual(1, p.Team[0]);
            app.Back(); yield return FxCapture.Frames(2); Assert.IsTrue(app.ChapterPage.Visible, "back goes to the path"); CollectionAssert.AreEqual(normal, app.Store.Team.Select(t => t.Pick).ToArray());
            Press(app, "ChapterFight"); app.StartFightNow(); yield return FxCapture.Frames(5); Assert.AreEqual("casts", app.ChapterFightOn?.id); Assert.AreEqual(1, app.Host.Game.team[0].Pick);
            app.OpenBossSelect(); app.StartFightNow(); yield return FxCapture.Frames(5); Assert.IsFalse(app.InChapterFight, "a normal fight is a normal fight again"); Assert.IsFalse(app.Host.Game.lab.nochill); Assert.IsNull(app.Host.Game.tweaks); Assert.AreEqual("seen", Box("TraitBox"));

            // the line of a later fight hides the boxes it would cut across, and they are back once it has gone
            p.Record(5, true, 2, 20, false); app.StartChapterFight(6, false); var hg = FxCapture.Game; var g7 = app.Host.Game; var rnd = new System.Random(3);
            yield return FxCapture.Frames(5); Assert.AreEqual("seen", Box("TraitBox")); int calm = 0;
            for (int f = 0; f < 15000 && !app.Coach.LessonShowing; f++)
            {
                yield return null; calm = app.Host.Busy || !app.Host.Settled ? 0 : calm + 1; if (calm < 110) continue;
                g7.boss.Hp = g7.boss.Max; foreach (var h in g7.team) h.Hp = h.Max; Soak.Move(hg, g7, rnd); calm = 0;
            }
            Assert.IsTrue(app.Coach.LessonShowing); yield return FxCapture.Frames(3); Assert.AreEqual("hidden", Box("TraitBox"));
            for (int f = 0; f < 900 && app.Coach.LessonShowing; f++) yield return null; yield return FxCapture.Frames(3); Assert.AreEqual("seen", Box("TraitBox")); Assert.AreEqual("seen", Box("IntentBox"));
        }

        static bool Says(HeroesApp app, string words) => app.Frame.GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text.Contains(words));

        /// <summary>The win is in the save while the killing ability still plays, and the results that come later still tell who joined.</summary>
        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator TheWinIsSavedAtTheKillingBlow()
        {
            HeroesApp app = null; yield return Open(a => app = a); ChapterShots.Win(app, 7); ChapterShots.Settle(app); int stars = app.Progress.Stars; bool told = false; app.Host.FightOver += _ => told = true;
            app.StartChapterFight(7, false); yield return FxCapture.Frames(5); var g = app.Host.Game;
            // an ability brings the boss down: its scene still runs when the rules are done
            for (int f = 0; f < 6000 && !(app.Host.Settled && Rules.BoardFree(g)); f++) yield return null; Assert.IsTrue(FightCheats.Apply(g, FightCheat.FillCharge)); g.boss.Hp = 1;
            for (int f = 0; f < 6000 && !g.over; f++) { if (g.lab.tapfire && Rules.BoardFree(g)) for (int s = 0; s < 5 && !Rules.FireHero(g, s); s++) { } yield return null; }
            Assert.IsTrue(g.won); yield return null;
            Assert.IsFalse(told, "setup: the ability still plays"); Assert.IsFalse(app.AnyMenuOpen);
            var saved = new ChapterProgress(); Assert.IsTrue(saved.Of(7).Won, "a game closed now keeps the win"); Assert.Greater(saved.Stars, stars); Assert.IsTrue(saved.Owned.Has("sola-brightstep")); Assert.AreEqual(1, saved.Of(7).Tries);
            float until = Time.realtimeSinceStartup + 15; while (!app.AnyMenuOpen && Time.realtimeSinceStartup < until) yield return null; yield return FxCapture.Frames(3);
            Assert.IsTrue(told); Assert.AreEqual(1, app.Progress.Of(7).Tries, "written down once"); Assert.IsTrue(Says(app, "Sola"), "the results tell who joined"); FxCapture.Shot("chapter-win-saved-early");
        }

        /// <summary>The same in Free play: the best is kept while the killing ability still plays, and the results that come later still call it new.</summary>
        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator AFreePlayBestIsSavedAtTheKillingBlow()
        {
            HeroesApp app = null; yield return Open(a => app = a, false); app.Store.SetBool("tapfire", true); app.StartFightNow(); yield return FxCapture.Frames(5); var g = app.Host.Game; Assert.IsFalse(app.InChapterFight); Assert.IsTrue(g.lab.tapfire);
            // the abilities bring down every boss of the fight, however many the menus have picked
            for (int f = 0; f < 20000 && !g.over; f++)
            {
                if (g.offer != null) Rules.PickBoost(g, 0);
                else if (app.Host.Settled && Rules.BoardFree(g)) { if (g.boss.Hp > 1) { FightCheats.Apply(g, FightCheat.FillCharge); g.boss.Hp = 1; } for (int s = 0; s < 5 && !Rules.FireHero(g, s); s++) { } }
                yield return null;
            }
            Assert.IsTrue(g.won); yield return null; Assert.IsFalse(app.AnyMenuOpen, "setup: the ability still plays");
            var best = new SettingsStore(null).Load().GetBest(app.Store.BestKeyFor(g)); Assert.IsNotNull(best, "a game closed now keeps the best"); Assert.AreEqual(g.stars, best.Stars);
            float until = Time.realtimeSinceStartup + 15; while (!app.AnyMenuOpen && Time.realtimeSinceStartup < until) yield return null; yield return FxCapture.Frames(3);
            Assert.IsTrue(Says(app, "New best") || Says(app, "NEW BEST") || Says(app, "new best"), "the results still call it new"); FxCapture.Shot("free-win-saved-early");
        }

        [UnityTest, Category("Menus"), Category("Quick")]
        public IEnumerator WithTheSwitchOffNothingIsThere()
        {
            HeroesApp app = null; yield return Open(a => app = a, false);
            Assert.IsFalse(Has(app, "ChapterButton")); app.OpenSettings(); yield return FxCapture.Frames(2); Assert.IsFalse(Has(app, "ResetChapter")); app.CloseSettings();
            app.StartFightNow(); yield return FxCapture.Frames(5); Assert.IsFalse(app.InChapterFight); Assert.IsNull(app.Host.Game.tweaks);
            app.OpenPause(); yield return FxCapture.Frames(2); app.OpenTeamPick(); yield return FxCapture.Frames(2); Assert.IsNull(app.ChapterPickFor);
        }

        [UnityTest, Category("Menus"), Category("Quick")]
        public IEnumerator ResetAsksTwice()
        {
            HeroesApp app = null; yield return Open(a => app = a); app.Progress.Record(0, true, 3, 9, false);
            app.OpenSettings(); yield return FxCapture.Frames(2); Press(app, "ResetChapter"); Assert.AreEqual(3, app.Progress.Stars, "one tap keeps the stars"); Press(app, "ResetChapter"); Assert.AreEqual(0, app.Progress.Stars);
        }

        /// <summary>Free picks save a team of pairs. The one-hero-per-colour team beside it is not the journey's.</summary>
        [UnityTest, Category("Menus"), Category("Quick")]
        public IEnumerator TheJourneysTeamPageLeavesTheOtherFreePlayTeamAlone()
        {
            HeroesApp app = null; yield return Open(a => app = a); ChapterShots.Win(app, 7); ChapterShots.Settle(app); app.OpenBossSelect(); app.OpenTeamPick(); app.Store.SetBool("freepick", false); yield return FxCapture.Frames(2);
            app.PickTeam = new[] { 0, 0, 0, 0, 0 }; app.Store.SetBool("freepick", true); app.TapHero(0, 0); yield return FxCapture.Frames(2); Assert.IsTrue(app.Store.Team[0].IsPair, "setup: pairs are saved"); var was = (int[])app.PickTeam.Clone();
            app.PlayChapter(7); yield return FxCapture.Frames(3); Assert.IsNotNull(app.ChapterPickFor); app.PickTeam = new[] { 1, 1, 1, 1, 1 }; app.OpenBossSelect(); app.Store.SetBool("freepick", false); yield return FxCapture.Frames(2);
            CollectionAssert.AreEqual(was, app.CurrentTeam().Select(t => t.Pick).ToArray());
        }

        /// <summary>Wounded heroes in the journey: a hero the boss fells stays, and the hint says once how to help, also long after the first fights.</summary>
        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator AFallenHeroIsWoundedAndTheHintSaysSoOnce()
        {
            var was = TutorialGate.Snapshot();
            try
            {
                HeroesApp app = null; yield return Open(a => app = a); ChapterShots.Win(app, 8); ChapterShots.Settle(app);
                foreach (var round in new[] { 0, 1 })
                {
                    TutorialGate.ForceInTests = TutorialGate.Done = true; TutorialGate.HintFights = 99; app.StartChapterFight(8, false); yield return FxCapture.Frames(5); var g = app.Host.Game; Assert.IsTrue(g.lab.wounded); var coach = UnityEngine.Object.FindFirstObjectByType<TutorialCoach>();
                    Time.captureFramerate = 30; var hg = FxCapture.Game; var rnd = new System.Random(5); bool said = false; int at = -1;
                    for (int f = 0; f < 9000 && !g.over && (at < 0 || f < at + 450) && !(said && round == 0); f++)
                    {
                        yield return null; if (at < 0 && g.fell) at = f; if (coach.HintShowing == TutorialCoach.HintText("wounded")) { if (!said) { yield return FxCapture.Frames(20); FxCapture.Shot("chapter-wounded"); } said = true; }
                        if (at >= 0 || hg.Busy || BossStage.InFlight != null || !Rules.BoardFree(g) || !Rules.CanSwap(g)) continue;
                        foreach (var h in g.team) { h.Hp = h.Slot == 0 ? 1 : h.Max; h.Shield = 0; } g.boss.Hp = g.boss.Max; Soak.Move(hg, g, rnd);
                    }
                    Assert.IsTrue(g.fell, "setup: a hero fell"); Assert.IsFalse(g.over); Assert.AreEqual(round == 0, said, "round " + round);
                    app.OpenBossSelect(); yield return FxCapture.Frames(5);
                }
            }
            finally { TutorialGate.ForceInTests = false; TutorialGate.Restore(was); }
        }

        /// <summary>A fight that was paused while the journey was reset can be won, but gives nothing to the new journey.</summary>
        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator AFightFromBeforeAResetWritesNothing()
        {
            HeroesApp app = null; yield return Open(a => app = a); ChapterShots.Win(app, 7); ChapterShots.Settle(app); app.StartChapterFight(7, false); yield return FxCapture.Frames(5); string line = "teach." + app.ChapterFightOn.id;
            app.OpenPause(); app.OpenSettings(); yield return FxCapture.Frames(2); Press(app, "ResetChapter"); Press(app, "ResetChapter"); app.CloseSettings(); app.Resume(); yield return FxCapture.Frames(3); Assert.IsTrue(app.MidFight);
            yield return PlayOut(app, true); FxCapture.Shot("chapter-reset-old-fight");
            foreach (var p in new[] { app.Progress, new ChapterProgress() }) { Assert.IsFalse(p.Started); Assert.AreEqual(0, p.Stars); Assert.IsEmpty(p.Owned.Won); Assert.IsFalse(p.HasShown(line)); Assert.IsFalse(p.Open(1)); }
            Press(app, "ResultsPrimary"); yield return FxCapture.Frames(3); Assert.IsTrue(app.ChapterPage.Visible, "that fight is closed: the path is the way on"); Assert.AreEqual(0, app.ChapterPage.Picked);
            app.StartChapterFight(0, false); yield return FxCapture.Frames(5); yield return PlayOut(app, true); Assert.IsTrue(app.Progress.Of(0).Won, "the next fight counts again");
        }
    }
}
