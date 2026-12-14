using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 8, track W7 (HUD and menus), for review. Shots go to _run/fx/ as p8_w7_*: the boss row with the shorter HP bar and the
    /// pill behind the boss line, a spike piece with its sawtooth frame, and a Lab preview played from boss select (the stand-in fight).
    /// </summary>
    [Category("Part8")]
    public class Part8W7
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

        [UnityTest]
        public IEnumerator BossRowAndSpike()
        {
            HeroesApp app = null;
            yield return OpenApp(a => app = a);
            app.StartFightNow(); yield return FxCapture.Frames(60);
            FxCapture.Shot("p8_w7_boss_row");
            var g = app.Host.Game;
            for (int j = 6; j < 9; j++) g.piece[j] = new Piece { K = "spike", N = 3 };
            g.piece[12] = new Piece { K = "lock", N = 1 };
            yield return FxCapture.Frames(5);
            FxCapture.Shot("p8_w7_spike_frame");
            SettingsStore.ClearSavedPlayerSettings();
        }

        [UnityTest]
        public IEnumerator LabPreviewFromBossSelect()
        {
            HeroesApp app = null;
            yield return OpenApp(a => app = a);
            app.OpenBossSelect(); app.OpenLab(); yield return FxCapture.Frames(3);
            Assert.IsFalse(app.MidFight);
            Assert.IsTrue(app.RunPreview(h => h.PreviewCutscene("nuke")));
            yield return FxCapture.Frames(30);
            Assert.IsTrue(app.Host.StandIn, "no stand-in fight");
            Assert.IsFalse(app.AnyMenuOpen, "menus should be hidden during the preview");
            yield return FxCapture.Frames(40); FxCapture.Shot("p8_w7_lab_preview");
            float t = 0;
            while (!app.AnyMenuOpen && t < 8) { t += 1f / 60f; yield return null; }
            Assert.IsTrue(app.AnyMenuOpen, "the Lab did not return after the preview");
            app.CloseLab();
            Assert.IsFalse(app.Host.StandIn);
            SettingsStore.ClearSavedPlayerSettings();
        }
    }
}
