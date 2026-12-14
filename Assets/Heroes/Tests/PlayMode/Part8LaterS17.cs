using System.Collections;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Part 8 polish S17: the boss info header shows the splash only, with no bust drawn on top. Shot: p8_later_s17_boss_info.</summary>
    [Category("Part8")]
    public class Part8LaterS17
    {
        [UnityTest]
        public IEnumerator BossInfoNoDoubleArt()
        {
            SettingsStore.ClearSavedPlayerSettings();
            yield return FxCapture.Load();
            HeroesApp app = null;
            for (int i = 0; i < 60 && app == null; i++) { app = Object.FindFirstObjectByType<HeroesApp>(); yield return null; }
            Assert.IsNotNull(app, "HeroesApp missing from Main scene");
            app.Init();
            yield return FxCapture.Frames(3);
            app.StartFightNow(); yield return FxCapture.Frames(30);
            app.OpenBossInfo(); yield return FxCapture.Frames(5);
            FxCapture.Shot("p8_later_s17_boss_info");
            app.CloseBossInfo(); yield return FxCapture.Frames(3);
        }
    }
}
