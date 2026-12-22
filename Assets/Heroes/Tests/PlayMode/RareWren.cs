using System;
using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.VFX;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Clips of Wren Gloamweaver (rare-wren-* in _run/clips): Eclipse in full, with Fast effects, with Reduced motion and cast a
    /// second time, and her piece Afterimage after her own match, after a blast took her, and with Reduced motion.
    /// </summary>
    [Explicit("writes pictures; run with -testCategory Clips"), Category("Clips")]
    public class RareWren
    {
        const int Fps = 30, Slot = 4;
        static readonly string[] Still = { "01234", "23401", "40123", "12040", "40312" }, Fall = { "01230", "14302", "34020", "10423", "02310" }, Row = { "01230", "14302", "34040", "10423", "02310" };

        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; if (FxStage.I != null) FxStage.I.feel.reducedMotion = false; }

        static void Lay(Game g, string[] rows, int cell = -1)
        {
            g.boss.Timer = 999;
            for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; if (g.hpc != null) g.hpc[j] = -1; }
            if (g.hpc == null) return;
            g.hpq.Clear(); if (cell >= 0) g.hpc[cell] = Slot;
            foreach (var h in g.team) if (Rules.HeroCell(g, h.Slot) < 0) { g.hpq.Add(h.Slot); g.hpIn[h.Slot] = 99; }
        }

        static IEnumerator Free(Game g) { for (int i = 0; i < 900 && !(Rules.CanSwap(g) && Rules.BoardFree(g)); i++) yield return null; Assert.IsTrue(Rules.CanSwap(g)); }

        static IEnumerator Load(string lab)
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: lab, team: new[] { 1, 1, 1, 1, 1 });
            Time.captureFramerate = Fps; FxStage.I.feel.reducedMotion = false; UnityEngine.Random.InitState(11);
            var g = FxCapture.Game.Game; Assert.AreEqual("banish", g.team[Slot].Sp.Kind); yield return Free(g); yield return FxCapture.Frames(20);
        }

        static IEnumerator Record(string clip, Func<bool> over, int tail, int most)
        {
            int n = 0, quiet = 0;
            while (n < most && quiet <= tail) { FxCapture.ClipFrame(clip, n++); quiet = over() ? quiet + 1 : 0; yield return null; }
            Debug.Log("[Clip] " + clip + ": " + n + " frames at " + Fps + " fps");
        }

        /// <summary>One cast on a board with five Dusk gems, from the tap until the gems have landed again.</summary>
        static IEnumerator Cast(string clip, bool fast, bool calm = false, bool again = false)
        {
            yield return Load("tapfire"); var g = FxCapture.Game.Game; var cine = FxCapture.Game.Director.Cine; CutsceneDirector.FastOverride = fast; FxStage.I.feel.reducedMotion = calm;
            for (int i = 0; i < (again ? 2 : 1); i++)
            {
                if (i > 0) { yield return Free(g); yield return FxCapture.Frames(10); }
                Lay(g, Still); yield return FxCapture.Frames(6); yield return FxShowcase.Fire(Slot);
                if (again && i == 0) for (int f = 0; f < 600 && (f < 10 || cine.Shot != null); f++) yield return null;
            }
            bool seen = false, hit = false; int broke = 0; Action<GameEvent> on = e => { if (e.T == "blast" && e.Int("kind") == 5) broke = e.Ints("cells").Count; }; FxCapture.Game.Seen += on;
            yield return Record(clip, () => { var s = cine.Shot; if (s != null) { seen = true; hit |= s.impacted; } return seen && s == null && broke > 0; }, 40, 6 * Fps);
            FxCapture.Game.Seen -= on;
            Assert.IsTrue(hit && broke >= 5, clip + ": no hit, or only " + broke + " gems broke");
        }

        [UnityTest, Timeout(600000)] public IEnumerator Eclipse() { yield return Cast("rare-wren-cast", false); }
        [UnityTest, Timeout(600000)] public IEnumerator EclipseFast() { yield return Cast("rare-wren-fast", true); }
        [UnityTest, Timeout(600000)] public IEnumerator EclipseCalm() { yield return Cast("rare-wren-calm", false, true); }
        [UnityTest, Timeout(600000)] public IEnumerator EclipseAgain() { yield return Cast("rare-wren-again", false, false, true); }

        /// <summary>No Dusk gem on the board: the thread parts in her hands, the moon still comes and goes.</summary>
        [UnityTest, Timeout(600000)] public IEnumerator EclipseEmpty()
        {
            yield return Load("tapfire"); var g = FxCapture.Game.Game; var cine = FxCapture.Game.Director.Cine; CutsceneDirector.FastOverride = false;
            Lay(g, new[] { "01230", "23012", "10123", "12030", "20312" }); yield return FxCapture.Frames(6); yield return FxShowcase.Fire(Slot);
            bool seen = false, hit = false;
            yield return Record("rare-wren-empty", () => { var s = cine.Shot; if (s != null) { seen = true; hit |= s.impacted; } return seen && s == null; }, 60, 6 * Fps);
            Assert.IsTrue(hit); Assert.IsNull(GameObject.Find("eclipse moon"), "the moon stayed on the board");
        }

        /// <summary>Her piece goes and the gems that land there are cut. <paramref name="cells"/>: how many the rules name.</summary>
        static IEnumerator Piece(string clip, string[] rows, int cell, int blast, int cells, bool calm = false)
        {
            yield return Load("heropieces,hpstart"); var g = FxCapture.Game.Game; FxStage.I.feel.reducedMotion = calm;
            Assert.AreEqual("afterimage", Rules.PowerOf(g.team[Slot]).Key); Lay(g, rows, cell); if (blast >= 0) g.sg[blast] = 1;
            yield return FxCapture.Frames(10);
            int named = 0, n = 0; Action<GameEvent> on = e => { if (e.T == "hpiece" && e.Str("key") == "afterimage" && e.Str("op") == "power") named = e.Ints("cells").Count; }; FxCapture.Game.Seen += on;
            yield return Record(clip, () => { if (++n == 6) Assert.IsTrue(Rules.SwapGems(g, 16, 17)); return named > 0; }, 45, 4 * Fps);
            FxCapture.Game.Seen -= on; Assert.AreEqual(cells, named, clip);
        }

        [UnityTest, Timeout(600000)] public IEnumerator Afterimage() { yield return Piece("rare-wren-piece", Fall, 11, -1, 3); }
        [UnityTest, Timeout(600000)] public IEnumerator AfterimageOne() { yield return Piece("rare-wren-one", Row, 13, 11, 1); }
        [UnityTest, Timeout(600000)] public IEnumerator AfterimageCalm() { yield return Piece("rare-wren-piece-calm", Fall, 11, -1, 3, true); }
    }
}
