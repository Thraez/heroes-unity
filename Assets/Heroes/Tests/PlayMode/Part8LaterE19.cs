using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Part 8 polish row E19: the burn and hex marks stay on the boss after the cutscene. Shots: p8_later_e19_*.</summary>
    [Category("Part8")]
    public class Part8LaterE19
    {
        [UnityTest]
        public IEnumerator PinnedMarks()
        {
            SettingsStore.ClearSavedPlayerSettings();
            yield return FxCapture.Load();
            HeroesApp app = null;
            for (int i = 0; i < 60 && app == null; i++) { app = Object.FindFirstObjectByType<HeroesApp>(); yield return null; }
            Assert.IsNotNull(app);
            app.Init(); yield return FxCapture.Frames(3);
            app.StartFightNow(); yield return FxCapture.Frames(60);
            var g = app.Host.Game;
            var game = Object.FindFirstObjectByType<HeroesGame>();
            var view = game != null ? game.Director.Boss.View : null;
            Assert.IsNotNull(view);
            g.burns.Add(new Burn { Per = 10, Left = 3, C = 0, Slot = 0 });
            view.PinMark("burn", 4); yield return FxCapture.Frames(40);
            FxCapture.Shot("p8_later_e19_burn");
            g.hex = 4;
            view.PinMark("hex", 5); yield return FxCapture.Frames(40);
            FxCapture.Shot("p8_later_e19_both");
            g.burns.Clear(); g.hex = 0; yield return FxCapture.Frames(60);
            FxCapture.Shot("p8_later_e19_gone");
            SettingsStore.ClearSavedPlayerSettings();
        }
    }
}
