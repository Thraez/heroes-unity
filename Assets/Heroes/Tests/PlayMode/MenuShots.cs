using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Screenshots of every menu screen and the first seconds of a fight started from the menus, into _run/fx/menu-*.png.</summary>
    public class MenuShots
    {
        [UnityTest, Category("Menus")]
        public IEnumerator EveryMenuScreen()
        {
            SettingsStore.ClearSavedPlayerSettings();
            yield return FxCapture.Load();
            HeroesApp app = null;
            for (int i = 0; i < 60 && app == null; i++) { app = Object.FindFirstObjectByType<HeroesApp>(); yield return null; }
            Assert.IsNotNull(app, "HeroesApp missing from Main scene");
            app.Init();
            yield return FxCapture.Frames(3);
            app.OpenBossSelect(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-1-boss-select");
            app.ChooseBoss("0"); yield return FxCapture.Frames(3); FxCapture.Shot("menu-2-team-pick");
            app.OpenSettings(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-3-settings");
            app.OpenLab(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-4-lab");
            app.CloseLab(); app.CloseSettings();
            app.StartFightNow(); yield return FxCapture.Frames(90); FxCapture.Shot("menu-5-fight");
            app.OpenPause(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-6-pause");
            app.OpenBossInfo(); yield return FxCapture.Frames(3); FxCapture.Shot("menu-7-boss-info");
            SettingsStore.ClearSavedPlayerSettings();
        }
    }
}
