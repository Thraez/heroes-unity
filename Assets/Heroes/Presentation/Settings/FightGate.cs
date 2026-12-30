using System;
using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>Where a fight comes from. Only the first two are held to what the player has.</summary>
    public enum FightKind
    {
        /// <summary>A fight of the journey: only heroes won there.</summary>
        Journey,
        /// <summary>Free play: heroes won and bosses beaten, or everything with "Everything open".</summary>
        Free,
        /// <summary>The daily fight has its own team, a way to try a hero you do not have.</summary>
        Daily,
        /// <summary>The practice fight has its own team.</summary>
        Tutorial,
        /// <summary>The Editor's Fight Launcher is a tool.</summary>
        Launcher,
    }

    /// <summary>
    /// The one check every fight goes through just before it starts (HeroesApp.Begin), whatever built its options: the team
    /// screen, a saved team, Random team, Restart or a stale save. Greyed cards are only the polite part.
    /// </summary>
    public static class FightGate
    {
        /// <summary>The bosses of a fight's options, as places in Data.Bosses.</summary>
        public static int[] BossesOf(GameOptions o) => o.Boss.HasValue ? new[] { o.Boss.Value } : o.Bosses ?? Enumerable.Range(0, Data.Run).ToArray();

        /// <summary>Puts right a team or a boss set the player may not use. False: there is no boss left, so no fight can start.</summary>
        public static bool Check(GameOptions o, FightKind kind, Func<int, int, bool> owns, Func<int, bool> bossOpen)
        {
            if (kind != FightKind.Journey && kind != FightKind.Free) return true;
            if (o.Team != null && o.Team.Length > 0)
            {
                if (o.Team[0].IsPair)
                {
                    var was = o.Team.Select(t => new[] { t.C, t.Pick }).ToArray(); var now = Ownership.Safe(was, owns);
                    if (!was.Zip(now, (a, b) => a.SequenceEqual(b)).All(x => x)) o.Team = now.Select(t => TeamPick.Pair(t[0], t[1])).ToArray();
                }
                else
                {
                    var was = o.Team.Select(t => t.Pick).ToArray(); var now = Ownership.Safe(was, owns);
                    if (!was.SequenceEqual(now)) o.Team = TeamPick.Picks(now);
                }
            }
            if (kind == FightKind.Journey) return true;   // its bosses are the path's own
            var set = BossesOf(o);
            var open = set.Where(bossOpen).ToArray(); if (open.Length == set.Length) return true;
            if (open.Length == 0) open = Enumerable.Range(0, Data.Bosses.Length).Where(bossOpen).Take(1).ToArray();
            if (open.Length == 0) return false;
            o.Boss = open.Length == 1 ? (int?)open[0] : null; o.Bosses = open.Length == 1 ? null : open; return true;
        }
    }

    /// <summary>
    /// The first launch of a version with the journey, once per device. A device that has played before keeps everything open in
    /// Free play; a new one wins its heroes. Read before anything here writes Heroes.Tutorial.Done.
    /// </summary>
    public static class JourneyStart
    {
        public const string SeenPref = "heroes.journeyseen";
        /// <summary>Set by a test that wants the first launch looked at; PlayMode tests skip it.</summary>
        public static bool ForceInTests;
        public static bool Runs => ForceInTests || HeroesApp.AutoOpen;

        /// <param name="playedBefore">Null: read it from the key every played device has.</param>
        public static void Run(SettingsStore store, bool? playedBefore = null, string keyPrefix = "")
        {
            string key = keyPrefix + SeenPref; if (UnityEngine.PlayerPrefs.HasKey(key)) return;
            bool old = playedBefore ?? TutorialGate.Done;
            UnityEngine.PlayerPrefs.SetInt(key, 1); UnityEngine.PlayerPrefs.Save();
            if (old) store.SetBool(HeroesSettings.AllOpen, true);
        }
    }
}
