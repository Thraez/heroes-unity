using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Clips of the four kit changes being tried since 28 Dec (_run/clips/kit-*): each on a full board, and with Fast effects
    /// and Reduced motion. The boards are laid by hand.</summary>
    [Explicit("writes pictures; run with -testFilter KitClips"), Category("Clips")]
    public class KitClips
    {
        const int Fps = 30;
        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; SettingsStore.ClearSavedPlayerSettings(); }

        static void Lay(Game g, string[] rows, params (int slot, int cell)[] at)
        {
            for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; g.hpc[j] = -1; }
            g.hpq.Clear(); foreach (var (s, c) in at) { Assert.AreEqual(g.team[s].C, g.gems[c], "wrong colour at " + c); g.hpc[c] = s; }
            foreach (var h in g.team) if (Rules.HeroCell(g, h.Slot) < 0) { g.hpq.Add(h.Slot); g.hpIn[h.Slot] = 99; }
            Assert.AreEqual(0, Rules.FindGroups(g).Count, "the laid board starts with a match");
        }

        /// <summary>Films one clip: <paramref name="acts"/> run on their frames, and it ends after <paramref name="frames"/>.</summary>
        static IEnumerator Film(string clip, string lab, int[] team, Action<Game> set, int frames, bool fast, bool calm, params (int at, Action<HeroesGame> act)[] acts)
        {
            using var looks = new HitFeelPlay.Looks(null, false, calm); var store = SettingsStore.I; bool was = store.GetBool(HeroesSettings.FastFx); store.SetBool(HeroesSettings.FastFx, fast); HeroesGame hg = null; string log = ""; int n = 0;
            Action<GameEvent> see = e => { if (e.T == "swap" || e.T == "match" || e.T == "special" || e.T == "fall" || e.T == "ready" || (e.T == "hpiece" && (e.Str("op") == "ambush" || e.Str("op") == "power"))) log += " " + e.T + (e.T == "hpiece" ? ":" + (e.Str("what") ?? e.Str("key")) : "") + "@" + n; };
            try
            {
                yield return FxCapture.Load(seed: 11, boss: 0, lab: "heropieces,hpstart,elements,teamup,break,pieces,fusion,combo,chaintaper," + lab, team: team);
                hg = FxCapture.Game; Time.captureFramerate = Fps; CutsceneDirector.FastOverride = true; var g = hg.Game; for (int i = 0; i < 600 && !Rules.CanSwap(g); i++) yield return null;
                g.boss.Timer = 99; g.boss.Hp = g.boss.Max = 1e6; g.boss.BrkMax = 1e9; set(g); yield return FxCapture.Frames(12); hg.Seen += see;
                for (; n < frames; n++) { foreach (var (at, act) in acts) if (at == n) act(hg); FxCapture.ClipFrame(clip, n); yield return null; }
                Debug.Log("[Clip] " + clip + ":" + log);
            }
            finally { if (hg != null) hg.Seen -= see; store.SetBool(HeroesSettings.FastFx, was); }
        }
        static Action<HeroesGame> Swap(int a, int b) => hg => Assert.IsTrue(hg.TrySwap(a, b), "the swap was refused");

        // ---- Pell: one swap finishes Ember down the middle column and Tide along the middle row ----
        static readonly int[] PellTeam = { 1, 0, 0, 1, 1 }, MirelTeam = { 1, 1, 0, 1, 1 }, OskaTeam = { 1, 2, 0, 1, 1 };
        static readonly string[] Both = { "23434", "34023", "21104", "43042", "34323" };
        static IEnumerator Pool(string clip, bool fast, bool calm, string lab = "twocolour") => Film(clip, lab, PellTeam, g => Lay(g, Both, (1, 11), (2, 0), (3, 9), (4, 14)), 80, fast, calm, (20, Swap(12, 13)));
        [UnityTest, Timeout(600000)] public IEnumerator PoolBoth() { yield return Pool("kit-pool", false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator PoolOff() { yield return Pool("kit-pool-off", false, false, "wants"); }
        [UnityTest, Timeout(600000)] public IEnumerator PoolFast() { yield return Pool("kit-pool-fast", true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator PoolCalm() { yield return Pool("kit-pool-calm", false, true); }

        /// <summary>The ring over each colour, a special, a hero's gem and ice, one picture each.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator PoolLooks()
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "heropieces,hpstart,elements,pieces,fusion,twocolour", team: PellTeam); var g = FxCapture.Game.Game; for (int i = 0; i < 600 && !Rules.CanSwap(g); i++) yield return null;
            string[] rows = { "23434", "34023", "21304", "43042", "34323" };
            for (int c = 0; c < 8; c++)
            {
                Lay(g, rows, (1, 11), (2, 0), (3, 9), (4, 14)); int k = c < 5 ? c : c == 5 ? 3 : c == 6 ? 4 : 2; g.gems[12] = k; if (k == 0) g.gems[7] = 2; if (c == 5) g.sg[12] = 1; if (c == 6) { g.hpc[14] = -1; g.hpc[12] = 4; } if (c == 7) g.ice[12] = 3;
                g.res = null; yield return FxCapture.Frames(30); FxCapture.Shot("kit_pool_" + c);
            }
        }

        // ---- Mirel: the wave makes a match ----
        static readonly string[] Turns = { "01234", "34201", "10342", "23410", "01243" };
        static IEnumerator Wave(string clip, bool fast, bool calm) => Film(clip, "tideheal", MirelTeam, g => { Lay(g, Turns, (1, 18)); foreach (var h in g.team) h.Hp = Math.Round(h.Max * 0.4); }, 110, fast, calm, (4, hg => { hg.Game.team[1].Queued = true; hg.Game.queue.Add(1); }));
        [UnityTest, Timeout(600000)] public IEnumerator WaveHeals() { yield return Wave("kit-wave", false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator WaveFast() { yield return Wave("kit-wave-fast", true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator WaveCalm() { yield return Wave("kit-wave-calm", false, true); }

        // ---- Oska: his gem is cleared, the fin waits, then a match of four or of three ----
        static readonly string[] Clear = { "02134", "21403", "14123", "32040", "00312" }, Four = { "31234", "23401", "40123", "12040", "00301" }, Three = { "31234", "23401", "40123", "12040", "00312" };
        static IEnumerator Ambush(string clip, string[] next, bool fast, bool calm) => Film(clip, "ambush", OskaTeam, g => { Lay(g, Clear, (1, 10), (2, 1), (3, 3), (4, 4)); }, 205, fast, calm,
            (10, Swap(6, 11)), (120, hg => { var g = hg.Game; for (int i = 0; i < 3000 && !Rules.CanSwap(g); i++) { Rules.Step(g, 1 / 30.0); g.ev.Clear(); } g.hpAmbush = 2; Lay(g, next, (2, 2), (3, 3), (4, 4)); }), (145, Swap(17, 22)));
        [UnityTest, Timeout(600000)] public IEnumerator AmbushBites() { yield return Ambush("kit-ambush", Four, false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator AmbushLeaves() { yield return Ambush("kit-ambush-leaves", Three, false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator AmbushFast() { yield return Ambush("kit-ambush-fast", Four, true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator AmbushCalm() { yield return Ambush("kit-ambush-calm", Four, false, true); }

        // ---- Moss: bars at 85%, 78%, 72% and 60%: a fifth sets off the first only ----
        static IEnumerator Rally(string clip, bool fast, bool calm) => Film(clip, "rallyless", MirelTeam, g => { Lay(g, Turns); double[] at = { 0.85, 0.72, 0, 0.78, 0.6 }; foreach (var h in g.team) h.Charge = h.Need * at[h.Slot]; }, 110, fast, calm, (4, hg => { hg.Game.team[2].Queued = true; hg.Game.queue.Add(2); }));
        [UnityTest, Timeout(600000)] public IEnumerator RallyLess() { yield return Rally("kit-rally", false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator RallyFast() { yield return Rally("kit-rally-fast", true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator RallyCalm() { yield return Rally("kit-rally-calm", false, true); }
    }
}
