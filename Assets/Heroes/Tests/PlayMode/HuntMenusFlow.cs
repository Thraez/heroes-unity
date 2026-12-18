using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.Presentation.Audio;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Bug hunt 15 Dec, menus and game flow. Pass or fail, no shots.</summary>
    [Category("Hunt")]
    public class HuntMenusFlow
    {
        [TearDown]
        public void SoundOff()
        {
            if (!HeroesAudio.AllowInBatchmode) return;
            if (HeroesAudio.Instance != null) Object.DestroyImmediate(HeroesAudio.Instance.gameObject);
            HeroesAudio.AllowInBatchmode = false; HeroesAudio.IsPaused = null;
        }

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

        // Pause, Change team, Back to the fight: the menu loop must not play on over the fight.
        [UnityTest]
        public IEnumerator BackToTheFightBringsTheFightMusicBack()
        {
            HeroesAudio.AllowInBatchmode = true;   // without it batchmode has no sound director, so no wanted loop to read
            HeroesApp app = null; yield return OpenApp(a => app = a);
            app.StartFightNow(); yield return FxCapture.Frames(5);
            Assert.AreEqual(MusicId.Fight, HeroesAudio.WantedMusic, "setup: a running fight asks for the fight loop");
            app.OpenPause(); app.OpenTeamPick(); yield return FxCapture.Frames(2);
            Assert.AreEqual(MusicId.Menu, HeroesAudio.WantedMusic);
            app.BackToFight(); yield return FxCapture.Frames(2);
            Assert.AreEqual(MusicId.Fight, HeroesAudio.WantedMusic);
            SettingsStore.ClearSavedPlayerSettings();
        }

        // Pause and Resume with no menu trip: the loop that was playing (here the mega loop) must still be the one asked for.
        [UnityTest]
        public IEnumerator PlainResumeKeepsTheMegaLoop()
        {
            HeroesAudio.AllowInBatchmode = true;
            HeroesApp app = null; yield return OpenApp(a => app = a);
            app.StartFightNow(); yield return FxCapture.Frames(5);
            HeroesAudio.PlayMusic(MusicId.Mega);   // what the mega warning asks for, once, as it starts
            app.OpenPause(); yield return FxCapture.Frames(2);
            app.Resume(); yield return FxCapture.Frames(2);
            Assert.AreEqual(MusicId.Mega, HeroesAudio.WantedMusic, "resume swapped the mega loop for the fight loop");
            SettingsStore.ClearSavedPlayerSettings();
        }

        // A Lab preview from boss select starts a stand-in fight. Closing the Lab must not leave it looking like a real fight.
        [UnityTest, Category("Quick")]
        public IEnumerator ClosedStandInIsNotARealFight()
        {
            HeroesApp app = null; yield return OpenApp(a => app = a);
            app.StartFightNow(); yield return FxCapture.Frames(5);
            app.Host.Game.over = true; yield return FxCapture.Frames(3);   // an earlier real fight, finished
            Assert.IsFalse(app.MidFight);
            Assert.IsTrue(app.RunPreview(h => true));
            yield return FxCapture.Frames(5);
            Assert.IsTrue(app.Host.StandIn);
            app.CloseLab(); yield return FxCapture.Frames(2);
            Assert.IsFalse(app.Host.StandIn);
            Assert.IsFalse(app.MidFight, "the stand-in fight is taken for a real one (Restart, Back to the fight, pause button)");
            SettingsStore.ClearSavedPlayerSettings();
        }

        // A hero that cannot fire must not show the TAP ring.
        [UnityTest, Category("Quick")]
        public IEnumerator SilencedHeroShowsNoTapRing()
        {
            yield return FxCapture.Load(7, 0, "tapfire");
            var hg = FxCapture.Game; var g = hg.Game;
            while (!Rules.CanSwap(g)) yield return null;
            var h = g.team[0]; h.Charge = h.Need;
            yield return FxCapture.Frames(3);
            Assert.IsTrue(hg.HeroRect(0).Find("TapRing").gameObject.activeSelf, "setup: a ready hero with tap to fire shows the ring");
            h.Hush = 2; yield return FxCapture.Frames(3);
            Assert.IsFalse(hg.HeroRect(0).Find("TapRing").gameObject.activeSelf);
            Assert.IsFalse(hg.HeroFront(0).Find("Tap").gameObject.activeSelf);
        }

        // A restart in the middle of a boss attack must not hold the first move of the new fight behind the old attack's input gate.
        [UnityTest, Category("Quick")]
        public IEnumerator RestartClearsTheBossHitGate()
        {
            SettingsStore.ClearSavedPlayerSettings();
            SettingsStore.I.SetBool(HeroesSettings.Gate, true);
            yield return FxCapture.Load(7, 0, "");
            var hg = FxCapture.Game; var g = hg.Game;
            g.ev.Add(new GameEvent("bossatk").Add("kind", "strike").Add("sweep", false).Add("target", 0));
            yield return FxCapture.Frames(2);
            Assert.IsTrue(hg.InputHeld, "setup: the boss attack holds input");
            var o = new GameOptions { Seed = 9, Team = TeamPick.Picks(1, 1, 1, 1, 1), Mode = "moves", Lab = new Lab(), Contracts = new string[0], Boss = 0, Level = 1, Rank = 0 };
            hg.StartWith(o);
            Assert.IsFalse(hg.InputHeld, "the new fight starts behind the old attack's gate");
            SettingsStore.ClearSavedPlayerSettings();
        }

        // Bug hunt 3, finding 10: Restart this fight after a Fight Launcher fight plays the launcher's fight again, still
        // without saving bests, instead of a fight built from the menus.
        [UnityTest]
        public IEnumerator RestartKeepsTheLauncherFight()
        {
            SettingsStore.ClearSavedPlayerSettings();
            yield return FxCapture.Load();
            HeroesApp app = null;
            for (int i = 0; i < 60 && app == null; i++) { app = Object.FindFirstObjectByType<HeroesApp>(); yield return null; }
            Assert.IsNotNull(app, "HeroesApp missing from Main scene");
            HeroesApp.PendingOptions = new GameOptions { Seed = 4242, Team = TeamPick.Picks(0, 2, 0, 2, 0), Mode = "moves", Lab = Lab.Parse("combo"), Contracts = new[] { "bosshp" }, Boss = 3, Level = 4, Rank = 1 };
            app.Init();
            yield return FxCapture.Frames(3);
            Assert.AreEqual(4242, app.Host.Game.seed, "setup: the launcher fight runs");
            Assert.IsFalse(app.SavesResults, "setup: a launcher fight saves nothing");
            foreach (var again in new System.Action[] { app.RestartFight, app.FightAgain })
            {
                again();
                yield return FxCapture.Frames(2);
                var g = app.Host.Game;
                Assert.AreEqual(4242, g.seed); Assert.IsTrue(g.single); Assert.AreEqual(3, g.fights[0]);
                Assert.IsTrue(g.lab.combo); CollectionAssert.AreEqual(new[] { "bosshp" }, g.con); Assert.AreEqual(4, g.level); Assert.AreEqual(1, g.rank);
                Assert.IsFalse(app.SavesResults, "a restarted launcher fight saves bests");
            }
            // a fight started from the menus is a normal fight again
            app.StartFightNow(); yield return FxCapture.Frames(2);
            Assert.IsTrue(app.SavesResults);
            app.RestartFight(); yield return FxCapture.Frames(2);
            Assert.IsTrue(app.SavesResults); Assert.AreNotEqual(4242, app.Host.Game.seed);
            SettingsStore.ClearSavedPlayerSettings();
        }

        // Bug hunt 3, finding 12: with Bench your first hero and the Revive meter on, the benched hero shows no Rising meter
        // it can never fill.
        [UnityTest]
        public IEnumerator BenchedHeroShowsNoRisingMeter()
        {
            yield return FxCapture.Load(7, 0, "revive");
            var hg = FxCapture.Game;
            hg.StartWith(new GameOptions { Seed = 7, Team = TeamPick.Picks(1, 1, 1, 1, 1), Mode = "moves", Lab = Lab.Parse("revive"), Contracts = new[] { "bench" }, Boss = 0, Level = 1, Rank = 0 });
            var g = hg.Game; Assert.IsTrue(g.team[0].Bench, "setup: the first hero is benched");
            g.team[3].Hp = 0;   // a hero who fell: this one may rise
            yield return FxCapture.Frames(6);
            var texts = new System.Collections.Generic.List<string>();
            foreach (var t in Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None)) if (t.name == "HpT") texts.Add(t.text);
            Assert.AreEqual(1, texts.FindAll(s => s.Contains("Rising")).Count, "one Rising meter, the fallen hero's: " + string.Join(" | ", texts));
        }
    }
}
