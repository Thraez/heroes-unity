using System.Collections;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Screenshots of the fight screen layout B, heroes on stage (category ScreenB), into _run/fx/scrb_*.png: the default
    /// team at rest, a team of later heroes, the hero states one by one (ready, targeted, downed, silenced), a Rush, a boss
    /// hit, an ability mid-cast and the tutorial's first step. Look at them; the asserts only check the stage is wired.
    /// </summary>
    [Category("ScreenB")]
    public class ScreenBShots
    {
        [TearDown]
        public void Cleanup()
        {
            Time.captureFramerate = 0;
            CutsceneDirector.FastOverride = null;
            TutorialGate.ForceInTests = false;
            SettingsStore.ClearSavedPlayerSettings();
        }

        static IEnumerator Quiet(Game g)
        {
            for (int i = 0; i < 600 && !Rules.CanSwap(g); i++) yield return null;
        }

        [UnityTest]
        public IEnumerator IdleDefaultTeam()
        {
            yield return FxCapture.Load(7, 0);
            var hg = FxCapture.Game; var g = hg.Game;
            yield return Quiet(g); yield return FxCapture.Frames(60);
            FxCapture.Shot("scrb_01_idle");
            // every hero's body rect sits over its own board column, above the board
            for (int i = 0; i < 5; i++)
            {
                var body = hg.HeroRect(i); Assert.IsNotNull(body, "no body rect for hero " + i);
                var cell = hg.CellRect(20 + i);
                Vector3 bw = body.TransformPoint(body.rect.center), cw = cell.TransformPoint(cell.rect.center);
                Assert.AreEqual(cw.x, bw.x, 2f, "hero " + i + " is not over its column");
                Assert.Greater(bw.y, hg.CellRect(i).TransformPoint(Vector3.zero).y, "hero " + i + " is not above the board");
                Assert.AreEqual(HeroesFx.Card(i).x, FightLayout.Col(i), 0.01f);
            }
        }

        [UnityTest]
        public IEnumerator LaterHeroes()
        {
            // Brann, Pell, Lio, Garro, Ione: busts until their upper bodies land in the art library
            yield return FxCapture.Load(7, 1, "", new[] { 2, 0, 2, 2, 2 });
            var g = FxCapture.Game.Game;
            yield return Quiet(g); yield return FxCapture.Frames(60);
            FxCapture.Shot("scrb_02_later_team");
            yield return FxCapture.Load(9, 2, "", new[] { 0, 2, 0, 0, 3 });   // Pyra, Oska, Moss, Dawn, Quill
            yield return Quiet(FxCapture.Game.Game); yield return FxCapture.Frames(60);
            FxCapture.Shot("scrb_02b_later_team");
        }

        [UnityTest]
        public IEnumerator States()
        {
            yield return FxCapture.Load(7, 0, "tapfire");
            var hg = FxCapture.Game; var g = hg.Game;
            yield return Quiet(g);
            // ready: Thorne full, tap to fire on
            var t = g.team[2]; t.Charge = t.Need;
            yield return FxCapture.Frames(40);
            FxCapture.Shot("scrb_03_ready");
            bool readyRing = hg.HeroRect(2).Find("TapRing").gameObject.activeSelf; int barSlot = hg.AbilityBarSlot;
            // targeted: the next strike on Mirel in 2 moves
            g.boss.Kind = "strike"; g.boss.Timer = 2; g.boss.Target = 1;
            yield return FxCapture.Frames(20);
            FxCapture.Shot("scrb_04_targeted");
            bool targetRing = hg.HeroRect(1).Find("TargetRing").gameObject.activeSelf;
            // downed: Sola
            g.team[3].Hp = 0;
            yield return FxCapture.Frames(40);
            FxCapture.Shot("scrb_05_downed");
            // silenced: Wren, with a shield on Vessa and Wren partly charged
            g.team[4].Hush = 3; g.team[4].Charge = g.team[4].Need * 0.6; g.team[0].Shield = 40; g.team[0].Charge = 5;
            yield return FxCapture.Frames(30);
            FxCapture.Shot("scrb_06_silenced");
            // low health turns Vessa's bar red; nothing fires on its own
            int cines = g.cineN;
            g.team[0].Hp = g.team[0].Max * 0.2;
            yield return FxCapture.Frames(30);
            FxCapture.Shot("scrb_07_low_hp");
            // tap to fire off: the ready bubble says the ability fires on the next match
            g.lab.tapfire = false;
            yield return FxCapture.Frames(20);
            FxCapture.Shot("scrb_07b_ready_no_tapfire");
            Assert.IsTrue(readyRing, "a ready hero shows its ring");
            Assert.AreEqual(2, barSlot, "the ability bar shows the ready hero");
            Assert.IsTrue(targetRing, "the strike target shows its ring");
            Assert.AreEqual(cines, g.cineN, "something fired on its own");
        }

        [UnityTest]
        public IEnumerator RushRunning()
        {
            yield return FxCapture.Load(7, 0);
            var g = FxCapture.Game.Game;
            yield return Quiet(g);
            g.rush = 6; g.rushMax = 6; g.frozen = true; g.forge = false;
            yield return FxCapture.Frames(70);
            FxCapture.Shot("scrb_08_rush");
            Assert.IsFalse(FxCapture.Game.PlayRect.Find("RushBar").gameObject.activeSelf, "the boss plate owns the Rush box, so the bar under the heroes stays hidden");
            Assert.IsTrue(FxCapture.Game.PlayRect.Find("RushBorder").gameObject.activeSelf, "the board rim shows while a Rush runs");
        }

        [UnityTest]
        public IEnumerator BossHit()
        {
            // a plain hit on the figure first (the shove, flash and hp drop), then a real strike and a sweep through the rules
            yield return FxCapture.Load(7, 0);
            var hg = FxCapture.Game; var g = hg.Game;
            yield return Quiet(g); yield return FxCapture.Frames(20);
            g.team[1].Hp -= 45;
            hg.Director.CardHit(1, 2, hg.Director.BossCentre);
            yield return FxCapture.Frames(3);
            FxCapture.Shot("scrb_09_hit_a");
            yield return FxCapture.Frames(8);
            FxCapture.Shot("scrb_09_hit_b");
            foreach (var kind in new[] { "strike", "sweep" })
            {
                yield return Quiet(g); yield return FxCapture.Frames(30);
                g.boss.Kind = kind; g.boss.Timer = 1; g.boss.Target = 3;
                bool moved = TutorialCoach.FindSwap(g, 3, out int a, out int b) && hg.TrySwap(a, b);
                if (!moved) { Debug.Log("[ScreenB] no swap for the " + kind + " beat"); continue; }
                for (int i = 0; i < 8; i++) { yield return FxCapture.Frames(12); FxCapture.Shot("scrb_09_" + kind + "_" + i); }
            }
        }

        [UnityTest]
        public IEnumerator AbilityMidCast()
        {
            yield return FxCapture.Load(7, 0, "tapfire");
            var g = FxCapture.Game.Game;
            yield return Quiet(g);
            var h = g.team[2]; h.Charge = h.Need;
            yield return FxCapture.Frames(5);
            Assert.IsTrue(Rules.FireHero(g, 2), "Thorne could not fire");
            yield return FxCapture.Frames(30);
            FxCapture.Shot("scrb_10_cast_a");
            yield return FxCapture.Frames(30);
            FxCapture.Shot("scrb_10_cast_b");
            yield return FxCapture.Frames(40);
            FxCapture.Shot("scrb_10_cast_c");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TutorialFirstStep()
        {
            Dictionary<string, int?> saved = TutorialGate.Snapshot();
            try
            {
                SettingsStore.ClearSavedPlayerSettings();
                SettingsStore.I.SetBool(HeroesSettings.Chapter, false);   // with the journey on, a first launch is its first fight
                TutorialGate.ResetFirstRun();
                TutorialGate.ForceInTests = true;
                yield return FxCapture.Load();
                HeroesApp app = null;
                for (int i = 0; i < 60 && app == null; i++) { app = Object.FindFirstObjectByType<HeroesApp>(); yield return null; }
                Assert.IsNotNull(app, "HeroesApp missing from the Main scene");
                app.Init();
                for (int i = 0; i < 240 && (app.Coach == null || !app.Coach.Showing); i++) yield return null;
                yield return FxCapture.Frames(30);
                FxCapture.Shot("scrb_11_tutorial_first");
                Assert.IsTrue(app.Coach != null && app.Coach.Running, "the tutorial did not start");
            }
            finally { TutorialGate.ForceInTests = false; TutorialGate.Restore(saved); }
        }
    }
}
