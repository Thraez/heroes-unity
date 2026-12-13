using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Keeps the menus closed for every PlayMode test in this namespace, so fight and effect tests see the bare fight.
    /// MenuShots calls HeroesApp.Init() itself.</summary>
    [SetUpFixture]
    public class PlayModeSetup
    {
        [OneTimeSetUp] public void MenusOff() { HeroesApp.AutoOpen = false; }
        [OneTimeTearDown] public void MenusOn() { HeroesApp.AutoOpen = true; }
    }
}
