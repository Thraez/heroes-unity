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
        /// <summary>Start a quiet stand-in fight (default boss and team, nothing saved touched) so a Lab preview works from boss select. Does nothing if one is already up.</summary>
        void StartStandIn();
        /// <summary>Close the stand-in fight (the Lab closed or a real fight starts). Does nothing without one.</summary>
        void EndStandIn();
        /// <summary>True while a stand-in fight is up.</summary>
        bool StandIn { get; }
        /// <summary>True from a preview press until its cutscene or boss beat has finished.</summary>
        bool PreviewRunning { get; }

        // ---- the tutorial and hints (Screens/TutorialCoach.cs) ----
        /// <summary>Every rules event of the running fight, in order (not raised for a stand-in fight).</summary>
        event Action<GameEvent> FightEvent;
        /// <summary>A player swap the fight refused, with the message it showed (no match, iced gem, shell or lock).</summary>
        event Action<string> SwapRefused;
        /// <summary>A part of the fight screen, for a pointer to find on screen; null when it does not exist yet.</summary>
        UnityEngine.RectTransform PartRect(FightPart part, int index);
        /// <summary>Limit what the player may do. swap(a, b) and fire(slot) return false to refuse it quietly. Null lets everything through.</summary>
        void SetInputGate(Func<int, int, bool> swap, Func<int, bool> fire);
        /// <summary>True when the board is still and a swap would be taken: no cascade, cutscene, offer or boss beat.</summary>
        bool Settled { get; }
        /// <summary>True while a tutorial panel is up: the message line ("Break!" and the like) is hidden and its time stops, and it
        /// shows once this is false again. Only the message line waits; the rules never do.</summary>
        bool MessagesWait { get; set; }
        /// <summary>True while the message line has a toast up or queued (the tutorial lets it play out before the next step).</summary>
        bool MessageShowing { get; }
    }

    /// <summary>The parts of the fight screen a menu may point at.</summary>
    public enum FightPart { Cell, Hero, BossLine, BreakBar, Board, AbilityPanel }
}
