using System;
using System.Collections;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Clips of Mirel's High Tide and Buoy (_run/clips/rare-mirel-*): the first cast in full, a cast with two dry columns, a short
    /// one, one with Reduced motion, and her piece coming down by a swap, by a fall and by the wave. The boards are laid by hand.
    /// </summary>
    [Explicit("writes about 900 pictures; run with -testCategory Clips"), Category("Clips")]
    public class RareMirel
    {
        const int Fps = 30, Mirel = 1;
        // the wave brings a third 2 onto the two at the top of the middle column
        static readonly string[] Turns = { "01234", "34201", "10342", "23410", "01243" }, Down = { "01234", "23401", "40123", "10020", "02312" }, Fall = { "01234", "23401", "40123", "43140", "11023" };

        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; }

        static IEnumerator Load(bool fast, string[] rows, int cell = -1)
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire,heropieces,hpstart", team: new[] { 1, 1, 1, 1, 1 });
            var hg = FxCapture.Game;
            Time.captureFramerate = Fps; yield return FxCapture.Frames(20); var g = hg.Game;
            for (int i = 0; i < 600 && !Rules.CanSwap(g); i++) yield return null;
            CutsceneDirector.FastOverride = fast; Assert.AreEqual("hightide", g.team[Mirel].Sp.Kind); g.boss.Timer = 999;
            for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; g.hpc[j] = -1; }
            g.hpq.Clear(); if (cell >= 0) { g.hpc[cell] = Mirel; g.hpLow[Mirel] = cell >= 20; }
            foreach (var h in g.team) { if (Rules.HeroCell(g, h.Slot) < 0) { g.hpq.Add(h.Slot); g.hpIn[h.Slot] = 99; } h.Hp = Math.Round(h.Max * 0.45); }
            yield return FxCapture.Frames(10);
        }

        static IEnumerator Film(string clip, Func<int, bool> over, int most = 118) { for (int n = 0; n < most; n++) { FxCapture.ClipFrame(clip, n); if (over(n)) yield break; yield return null; } }

        static IEnumerator Cast(string clip, bool fast, string[] rows, int cell = -1, Action<Game> set = null, int tail = 40)
        {
            yield return Load(fast, rows, cell); set?.Invoke(FxCapture.Game.Game); yield return FxCapture.Frames(4);
            yield return FxShowcase.Fire(Mirel); var cine = FxCapture.Game.Director.Cine; int hit = -1, end = -1;
            yield return Film(clip, n => { var s = cine.Shot; if (hit < 0 && s != null && s.impacted) hit = n; if (hit >= 0 && end < 0) end = hit + tail; return end >= 0 && n >= end; });
            Assert.GreaterOrEqual(hit, 0, "no hit"); Debug.Log("[Clip] " + clip + ": the hit is on frame " + hit);
        }

        [UnityTest, Timeout(600000)] public IEnumerator Full() { yield return Cast("rare-mirel-full", false, Turns, 17); }
        [UnityTest, Timeout(600000)] public IEnumerator Dry() { yield return Cast("rare-mirel-dry", false, Turns, -1, g => { g.ice[16] = 3; g.ice[8] = 3; }); }
        [UnityTest, Timeout(600000)] public IEnumerator Fast() { yield return Cast("rare-mirel-fast", true, Turns, 21); }
        [UnityTest, Timeout(600000)] public IEnumerator Calm()
        {
            yield return Load(false, Turns); var feel = FxCapture.Game.Director.S.feel; bool was = feel.reducedMotion; feel.reducedMotion = true;
            try
            {
                yield return FxShowcase.Fire(Mirel); int hit = -1; var cine = FxCapture.Game.Director.Cine;
                yield return Film("rare-mirel-calm", n => { if (hit < 0 && cine.Shot != null && cine.Shot.impacted) hit = n; return hit >= 0 && n > hit + 30; });
            }
            finally { feel.reducedMotion = was; }
        }

        static IEnumerator Buoy(string clip, bool fast, string[] rows, int cell, int a, int b)
        {
            yield return Load(fast, rows, cell); var hg = FxCapture.Game; var g = hg.Game; bool seen = false; Action<GameEvent> on = e => { if (e.T == "hpiece" && e.Str("key") == "buoy") seen = true; };
            hg.Seen += on; yield return Film(clip, n => { if (n == 6) Assert.IsTrue(Rules.SwapGems(g, a, b), "no swap"); return n >= 60; }); hg.Seen -= on; Assert.IsTrue(seen, "she never reached the bottom row");
        }

        /// <summary>The match in the bottom row lets her fall into it.</summary>
        [UnityTest, Timeout(600000)] public IEnumerator BuoyFall() { yield return Buoy("rare-mirel-buoy-fall", false, Fall, 16, 17, 22); }
        [UnityTest, Timeout(600000)] public IEnumerator BuoySwap() { yield return Buoy("rare-mirel-buoy-swap", true, Down, 15, 15, 20); }
    }
}
