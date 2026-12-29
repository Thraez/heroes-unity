using System;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// The game as players get it: no Lab, no test tools, and every switch that only the Lab changes stays on its default, even
    /// when the phone holds another value from a test build. Made by HeroesAndroidBuild.ApkPlayer, which passes HEROES_PLAYER to
    /// that build only. Everything asks On, so a test can look at this version without a build.
    /// </summary>
    public static class PlayerVersion
    {
        /// <summary>The scripting define of the build.</summary>
        public const string Define = "HEROES_PLAYER";
#if HEROES_PLAYER
        const bool Built = true;
#else
        const bool Built = false;
#endif
        /// <summary>Tests set it before the app is built, and put it back to null after.</summary>
        public static bool? ForceInTests;
        public static bool On => ForceInTests ?? Built;

        /// <summary>The rows of the Settings panel in this version, in their order. Most stand in the Lab in the test build.</summary>
        public static readonly string[] Rows =
        {
            HeroesSettings.Sound, HeroesSettings.SoundVolume, HeroesSettings.Music, HeroesSettings.MusicVolume, HeroesSettings.Vibration,
            HeroesSettings.ReducedMotion, HeroesSettings.FastFx, HeroesSettings.Gate, HeroesSettings.PlayLogs,
        };

        /// <summary>Whether a player can change this setting here: the rows above, and the boss and the contracts, which have their own pages. Any other keeps its default, also one that is added later.</summary>
        public static bool Offers(string key) => key == HeroesSettings.Boss || Array.IndexOf(Rows, key) >= 0 || Array.Exists(Data.Contracts, c => c.Key == key);
    }
}
