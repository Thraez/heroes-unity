using System;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// The only way the menu screens talk to the fight. HeroesApp never touches HeroesGame directly, so the fight can change
    /// (or be faked in a test) without the screens noticing.
    /// </summary>
    public interface IFightHost
    {
        /// <summary>Start a fresh fight from these options (seed, team, boss, lab, contracts, level, rank, mode).</summary>
        void StartFight(GameOptions options);
        /// <summary>True while the rules are held (menus open). Set it to hold or release the fight.</summary>
        bool Paused { get; set; }
        /// <summary>True while a boost offer or a cutscene is on screen: the boss info must not open over it.</summary>
        bool Busy { get; }
        /// <summary>The running fight, or null before the first one.</summary>
        Game Game { get; }
        /// <summary>Raised once per fight when Game.over becomes true.</summary>
        event Action<Game> FightOver;
        /// <summary>Play the cutscene for an ability kind on a stand-in hero, without touching the rules (Lab Dev tool). False if it cannot.</summary>
        bool PreviewCutscene(string kind);
        /// <summary>Queue every cutscene one after another on the current fight (Lab Dev tool). False if it cannot.</summary>
        bool PreviewAllCutscenes();
        /// <summary>Play a boss attack beat (strike, sweep, open, piece) on the current boss view, without touching the rules. False if it cannot.</summary>
        bool PreviewBossAttack(string kind);
    }
}
