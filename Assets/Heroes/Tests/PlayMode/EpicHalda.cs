using System;
using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Clips of Halda's Fathom Drop and Fang (_run/clips/epic-halda-*): the first cast in full with three Tide gems going down, one
    /// with eight, one with none, a short one, one with Reduced motion; and her piece. The boards are
    /// laid by hand.
    /// </summary>
    [Explicit("writes about 700 pictures; run with -testCategory Clips"), Category("Clips")]
    public class EpicHalda
    {
        const int Fps = 30, Halda = 1;
        static readonly string[] Three = { "01234", "23401", "40123", "12041", "31402" }, Eight = { "02342", "23402", "40324", "11011", "11311" }, None = { "01234", "23401", "14123", "02343", "30422" };
        // the swap makes three Tides with her piece in the middle; the lowest Tide gem left lies in the corner
        static readonly string[] Bite = { "02342", "23402", "40324", "11033", "04131" };

        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; }

        static IEnumerator Load(bool fast, string[] rows, int cell = -1)
        {
            int at = Array.FindIndex(Data.Heroes[1], h => h.Name == "Halda Fathombell"); Assert.GreaterOrEqual(at, 0);
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire,heropieces,hpstart", team: new[] { 1, at, 1, 1, 1 });
            var hg = FxCapture.Game; Time.captureFramerate = Fps; yield return FxCapture.Frames(20); var g = hg.Game;
            for (int i = 0; i < 600 && !Rules.CanSwap(g); i++) yield return null;
            CutsceneDirector.FastOverride = fast; Assert.AreEqual("fathom", g.team[Halda].Sp.Kind); g.boss.Timer = 999;
            for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; g.hpc[j] = -1; }
            g.hpq.Clear(); if (cell >= 0) g.hpc[cell] = Halda;
            foreach (var h in g.team) if (Rules.HeroCell(g, h.Slot) < 0) { g.hpq.Add(h.Slot); g.hpIn[h.Slot] = 99; }
            yield return FxCapture.Frames(10);
        }

        /// <summary>The player can move again and no cast is on screen: "control back" in the log.</summary>
        static bool Free(HeroesGame hg) => Rules.CanSwap(hg.Game) && Rules.BoardFree(hg.Game) && hg.Director.Cine.Shot == null;

        static IEnumerator Cast(string clip, bool fast, string[] rows, int n, int tail = 50, bool calm = false)
        {
            yield return Load(fast, rows); var hg = FxCapture.Game; int got = -1, hit = -1, blast = -1, free = -1, f = 0; Action<GameEvent> on = e => { if (e.T == "special") { got = e.Int("n"); hit = f; } if (e.T == "blast" && e.Int("kind") == 6) blast = f; };
            hg.Seen += on; var feel = hg.Director.S.feel; bool was = feel.reducedMotion; feel.reducedMotion = calm;
            try
            {
                yield return FxShowcase.Fire(Halda);
                for (; f < 150 && (hit < 0 || f < hit + tail); f++) { FxCapture.ClipFrame(clip, f); if (free < 0 && blast >= 0 && Free(hg)) free = f; yield return null; }
            }
            finally { feel.reducedMotion = was; hg.Seen -= on; }
            Debug.Log("[Clip] " + clip + ": event on frame " + hit + ", rows taken on " + blast + ", control back on " + free); Assert.AreEqual(n, got); Assert.GreaterOrEqual(blast, 0, "the rows never went");
        }

        [UnityTest, Timeout(600000)] public IEnumerator Full() { yield return Cast("epic-halda-full", false, Three, 3); }
        [UnityTest, Timeout(600000)] public IEnumerator EightGems() { yield return Cast("epic-halda-eight", true, Eight, 8); }
        [UnityTest, Timeout(600000)] public IEnumerator NoGems() { yield return Cast("epic-halda-none", true, None, 0); }
        [UnityTest, Timeout(600000)] public IEnumerator Fast() { yield return Cast("epic-halda-fast", true, Three, 3); }
        [UnityTest, Timeout(600000)] public IEnumerator Calm() { yield return Cast("epic-halda-calm", true, Three, 3, 40, true); }

        static IEnumerator Fang(string clip, string[] rows)
        {
            yield return Load(true, rows, 16); var hg = FxCapture.Game; var g = hg.Game; int to = -2, f = 0, free = -1; Action<GameEvent> on = e => { if (e.T == "hpiece" && e.Str("key") == "fang") { to = e.Has("to") ? e.Int("to") : -1; Debug.Log("[Clip] " + clip + ": the eel sets off on frame " + f); } };
            hg.Seen += on; for (; f < 50; f++) { FxCapture.ClipFrame(clip, f); if (f == 5) Assert.IsTrue(Rules.SwapGems(g, 17, 22), "no swap"); if (free < 0 && to > -2 && Free(hg)) free = f; yield return null; }
            hg.Seen -= on; Debug.Log("[Clip] " + clip + ": control back on " + free); Assert.GreaterOrEqual(to, 0, "the eel never bit, or found no gem");
        }
        [UnityTest, Timeout(600000)] public IEnumerator Eel() { yield return Fang("epic-halda-fang", Bite); }
    }
}
