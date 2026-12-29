using System.Collections;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>The version for players on the real pages: no way into the Lab, no test tools, the rows a player needs in Settings, and Lab switches saved before that change nothing. Pictures: _run/fx/player-*.png.</summary>
    public class PlayerVersionFlow
    {
        [SetUp] public void Own() { HeroesApp.OpenForTests = false; }
        [TearDown] public void Clean() { PlayerVersion.ForceInTests = null; HeroesApp.OpenForTests = true; Time.captureFramerate = 0; SettingsStore.ClearSavedPlayerSettings(); }

        static IEnumerator Three(string name) { FxCapture.Shot(name); yield return ChapterShots.Shape(1080, 2700, name + "-narrow"); yield return ChapterShots.Shape(1500, 2400, name + "-wide"); }
        static string[] AllWords(HeroesApp app) => app.Frame.GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text).ToArray();

        static IEnumerator Open(System.Action<HeroesApp> got)
        {
            SettingsStore.ClearSavedPlayerSettings(); PlayerVersion.ForceInTests = false;
            // what a tester left on this phone
            var s = SettingsStore.I; foreach (var k in new[] { HeroesSettings.AllOpen, HeroesSettings.TestButtons, "freepick", "rallyless" }) s.SetBool(k, true); s.SetBool(HeroesSettings.Chapter, false); s.SetInt(HeroesSettings.Level, 50); s.SetString(HeroesSettings.AbilityKey("Thorne Mossback"), "livingwall"); s.SetString(HeroesSettings.Mode, "timed"); s.Team = Enumerable.Range(0, 5).Select(n => TeamPick.Pair(0, n % 4)).ToArray();   // Free picks: five of one colour
            PlayerVersion.ForceInTests = true; yield return FxCapture.Load();
            HeroesApp app = null; for (int i = 0; i < 60 && app == null; i++) { app = Object.FindFirstObjectByType<HeroesApp>(); yield return null; }
            app.Init(); yield return FxCapture.Frames(3); app.OpenHome(); yield return FxCapture.Frames(4); got(app);
        }

        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator NoLabAndNoTestTools()
        {
            HeroesApp app = null; yield return Open(a => app = a); Assert.IsTrue(app.ChapterPage.Visible, "the journey, though the switch was saved off");
            Assert.IsFalse(AllWords(app).Any(t => System.Text.RegularExpressions.Regex.IsMatch(t, @"\bLab\b")), string.Join("|", AllWords(app).Where(t => t.Contains("Lab")))); Assert.IsFalse(app.Frame.GetComponentsInChildren<Transform>(true).Any(t => t.name == "LabPanel" || t.name.StartsWith("Test-") || t.name.StartsWith("Preview")));
            app.OpenLab(); app.OpenLabAt("Testing"); Assert.IsFalse(app.Frame.GetComponentsInChildren<Transform>(true).Any(t => t.name == "LabPanel")); Assert.IsFalse(app.RunPreview(h => true));

            // Settings holds what stands in the Lab of the test build, and it works
            ChapterFlow.Press(app, "ChapterSettings"); yield return FxCapture.Frames(4); yield return Three("player-01-settings"); var words = AllWords(app); foreach (var k in PlayerVersion.Rows) CollectionAssert.Contains(words, app.Store.Defaults.Info(k).label); Assert.IsTrue(ChapterFlow.Has(app, "SharePlayLogs"));
            var row = app.Frame.GetComponentsInChildren<TMPro.TMP_Text>().First(t => t.text == app.Store.Defaults.Info(HeroesSettings.ReducedMotion).label).GetComponentInParent<UnityEngine.UI.Button>(); row.onClick.Invoke(); Assert.IsTrue(app.Store.GetBool(HeroesSettings.ReducedMotion)); app.Back(); yield return FxCapture.Frames(2);

            // heroes are won, not open, and offer no Lab choices
            app.OpenHeroes(); yield return FxCapture.Frames(3); Assert.IsFalse(app.HasHero(2, 1)); app.OpenHero(2, 1); yield return FxCapture.Frames(3); Assert.IsFalse(ChapterFlow.Has(app, "HeroChoices")); Assert.IsFalse(ChapterFlow.Has(app, "HeroTeam")); app.Back(); app.Back();

            // in a fight: the pause menu has neither the Lab nor the test buttons
            app.StartChapterFight(0, false); yield return FxCapture.Frames(10); app.OpenPause(); yield return FxCapture.Frames(4); yield return Three("player-02-pause"); Assert.IsFalse(app.RunCheat((FightCheat)0)); Assert.IsFalse(AllWords(app).Any(t => t.Contains("Lab and advanced")));
        }

        [UnityTest, Timeout(600000), Category("Menus")]
        public IEnumerator SavedLabSwitchesChangeNothing()
        {
            HeroesApp app = null; yield return Open(a => app = a); Assert.IsFalse(app.AllOpen); Assert.IsFalse(app.FreePickOn); ChapterShots.Win(app, 7); app.ChooseBoss("0"); yield return FxCapture.Frames(4); FxCapture.Shot("player-03-team"); app.OpenBossPreview(0); yield return FxCapture.Frames(3); app.CloseBossInfo();
            app.StartFightNow(); yield return FxCapture.Frames(6); var g = app.Host.Game; Assert.IsTrue(app.MidFight); Assert.AreEqual(1, g.level); Assert.AreEqual("moves", g.mode); Assert.IsFalse(g.lab.freepick); Assert.IsFalse(g.lab.rallyless);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, g.team.Select(h => h.C).OrderBy(c => c).ToArray(), "one hero of each colour"); foreach (var h in g.team) Assert.AreEqual(Data.Heroes[h.C][h.Pick].Sp.Kind, h.Sp.Kind);
        }
    }
}
