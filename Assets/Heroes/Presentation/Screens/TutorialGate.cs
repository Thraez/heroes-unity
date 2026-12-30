using System.Collections.Generic;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Whether the first-fight tutorial and the hints may run, and what the player has already seen (PlayerPrefs, keys below).
    ///
    /// The switch is <see cref="On"/>: true only when the menus open on their own (HeroesApp.AutoOpen) outside batchmode, or
    /// when a test sets <see cref="ForceInTests"/>. PlayModeSetup turns AutoOpen off for every PlayMode test, so tests never
    /// meet the tutorial or a hint unless they ask for it. An explicit replay (the Lab button) always runs.
    /// </summary>
    public static class TutorialGate
    {
        public const string DoneKey = "Heroes.Tutorial.Done";
        public const string FightsKey = "Heroes.Tutorial.HintFights";
        public const string HintPrefix = "Heroes.Tutorial.Hint.";

        /// <summary>Every hint, in the order a player tends to meet them.</summary>
        public static readonly string[] HintIds = { "special", "blocked", "mega", "marks", "roots", "break", "down", "wounded" };

        /// <summary>Set by a test that wants the tutorial and hints; clear it in TearDown.</summary>
        public static bool ForceInTests;

        public static bool On => ForceInTests || (HeroesApp.AutoOpen && !Application.isBatchMode);

        /// <summary>True once the tutorial was finished or skipped.</summary>
        public static bool Done
        {
            get => PlayerPrefs.GetInt(DoneKey, 0) == 1;
            set { PlayerPrefs.SetInt(DoneKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>The first launch: the guided fight starts instead of boss select.</summary>
        public static bool ShouldRunFirstTime => On && !Done;

        /// <summary>Fights that have shown hints so far.</summary>
        public static int HintFights
        {
            get => PlayerPrefs.GetInt(FightsKey, 0);
            set { PlayerPrefs.SetInt(FightsKey, value); PlayerPrefs.Save(); }
        }

        public static bool HintSeen(string id) => PlayerPrefs.GetInt(HintPrefix + id, 0) == 1;
        public static void MarkHint(string id) { PlayerPrefs.SetInt(HintPrefix + id, 1); PlayerPrefs.Save(); }

        /// <summary>Back to a first launch: the tutorial runs again next time and every hint can show again.</summary>
        public static void ResetFirstRun()
        {
            foreach (var k in AllKeys()) PlayerPrefs.DeleteKey(k);
            PlayerPrefs.Save();
        }

        public static List<string> AllKeys()
        {
            var l = new List<string> { DoneKey, FightsKey };
            foreach (var h in HintIds) l.Add(HintPrefix + h);
            return l;
        }

        /// <summary>The saved values (null when not set), so a test can put the player's own state back after it.</summary>
        public static Dictionary<string, int?> Snapshot()
        {
            var d = new Dictionary<string, int?>();
            foreach (var k in AllKeys()) d[k] = PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k) : (int?)null;
            return d;
        }

        public static void Restore(Dictionary<string, int?> d)
        {
            if (d == null) return;
            foreach (var kv in d) { if (kv.Value.HasValue) PlayerPrefs.SetInt(kv.Key, kv.Value.Value); else PlayerPrefs.DeleteKey(kv.Key); }
            PlayerPrefs.Save();
        }
    }
}
