using System;
using System.Collections;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.Presentation.Abilities;
using Heroes.VFX;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Clips of Vessa Coalheart (rare-vessa-* in _run/clips): Kiln Pressure's cast, the kiln filling over three moves up to its
    /// end, the end with no blast and with three side by side to judge, the same with Fast effects and Reduced motion, and
    /// her piece Anvil.
    /// </summary>
    [Explicit("writes pictures; run with -testCategory Clips"), Category("Clips")]
    public class RareVessa
    {
        const int Fps = 30, Slot = 0;
        // swapping 17 and 22 makes a row of Ember at the bottom, cells 20 to 22, and nothing else
        static readonly string[] Still = { "41234", "23401", "40123", "12043", "00312" }, Fall = { "01230", "14302", "34020", "10423", "02310" };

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

        static IEnumerator Load(string lab, bool fast, bool calm)
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: lab, team: new[] { 1, 1, 1, 1, 1 });
            Time.captureFramerate = Fps; UnityEngine.Random.InitState(11);
            var g = FxCapture.Game.Game; Assert.AreEqual("kiln", g.team[Slot].Sp.Kind); yield return Free(g); yield return FxCapture.Frames(20);
            CutsceneDirector.FastOverride = fast; FxStage.I.feel.reducedMotion = calm; Lay(g, Still); yield return FxCapture.Frames(6);
        }

        static IEnumerator Record(string clip, Func<bool> over, int tail, int most)
        {
            int n = 0, quiet = 0;
            while (n < most && quiet <= tail) { FxCapture.ClipFrame(clip, n++); quiet = over() ? quiet + 1 : 0; yield return null; }
            Debug.Log("[Clip] " + clip + ": " + n + " frames at " + Fps + " fps");
        }

        static IEnumerator Cast(string clip, bool fast)
        {
            yield return Load("tapfire", fast, false); var cine = FxCapture.Game.Director.Cine; bool seen = false;
            yield return FxShowcase.Fire(Slot);
            yield return Record(clip, () => { if (cine.Shot != null) seen = true; return seen && cine.Shot == null; }, 40, 6 * Fps);
            Assert.IsTrue(!KilnProp.Usable || KilnProp.Of(Slot) != null, "a kiln stands after the cast");
        }

        /// <summary>Casts off camera, then holds the ramp at <paramref name="n"/> blasts with <paramref name="left"/> moves to go.</summary>
        static IEnumerator Gather(bool fast, bool calm, int n, int left)
        {
            yield return Load("tapfire", fast, calm); var g = FxCapture.Game.Game; var cine = FxCapture.Game.Director.Cine;
            yield return FxShowcase.Fire(Slot); for (int i = 0; i < 600 && (i < 10 || cine.Shot != null); i++) yield return null;
            yield return Free(g); var r = g.ramps.Single(x => x.Kind == "kiln"); r.N = n; r.Left = left; Lay(g, Still); yield return FxCapture.Frames(60);
        }

        /// <summary>Three moves, a blast in each, and the end.</summary>
        static IEnumerator Fill(string clip, bool fast, bool calm)
        {
            yield return Gather(fast, calm, 0, 3); var g = FxCapture.Game.Game; int moves = 0, wait = 8, blasts = 0, end = -1;
            Action<GameEvent> on = e => { if (e.T == "ramp" && e.Str("op") == "grow") blasts++; if (e.T == "ramp" && e.Str("op") == "end") end = e.Int("n"); }; FxCapture.Game.Seen += on;
            yield return Record(clip, () =>
            {
                if (moves < 3 && end < 0 && Rules.CanSwap(g) && Rules.BoardFree(g) && --wait <= 0) { Lay(g, Still); g.sg[21] = 1; Assert.IsTrue(Rules.SwapGems(g, 17, 22)); moves++; wait = 14; }
                return end >= 0;
            }, 60, 16 * Fps);
            FxCapture.Game.Seen -= on; Assert.AreEqual(3, blasts, clip); Assert.AreEqual(3, end, clip);
        }

        static IEnumerator End(string clip, int n, bool fast, bool calm = false)
        {
            yield return Gather(fast, calm, n, 1); var g = FxCapture.Game.Game; int f = 0, end = -1;
            Action<GameEvent> on = e => { if (e.T == "ramp" && e.Str("op") == "end") end = e.Int("n"); }; FxCapture.Game.Seen += on;
            yield return Record(clip, () => { if (++f == 5) Assert.IsTrue(Rules.SwapGems(g, 17, 22)); return end >= 0; }, 60, 6 * Fps);
            FxCapture.Game.Seen -= on; Assert.AreEqual(n, end, clip);
        }

        [UnityTest, Timeout(600000)] public IEnumerator KilnCast() { yield return Cast("rare-vessa-cast", false); }
        [UnityTest, Timeout(600000)] public IEnumerator KilnCastFast() { yield return Cast("rare-vessa-fast", true); }
        [UnityTest, Timeout(600000)] public IEnumerator KilnFills() { yield return Fill("rare-vessa-fill", false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator KilnFillsCalm() { yield return Fill("rare-vessa-calm", false, true); }
        [UnityTest, Timeout(600000)] public IEnumerator KilnEndsEmpty() { yield return End("rare-vessa-end0", 0, false); }
        [UnityTest, Timeout(600000)] public IEnumerator KilnEndsFull() { yield return End("rare-vessa-end3", 3, false); }
        [UnityTest, Timeout(600000)] public IEnumerator KilnEndsFullFast() { yield return End("rare-vessa-end3-fast", 3, true); }

        static IEnumerator Piece(string clip, bool calm)
        {
            yield return Load("heropieces,hpstart", false, calm); var g = FxCapture.Game.Game; Assert.AreEqual("anvil", Rules.PowerOf(g.team[Slot]).Key);
            Lay(g, Fall, 11); yield return FxCapture.Frames(10); bool went = false; int f = 0;
            Action<GameEvent> on = e => { if (e.T == "hpiece" && e.Str("key") == "anvil" && e.Str("op") == "power") went = true; }; FxCapture.Game.Seen += on;
            yield return Record(clip, () => { if (++f == 6) Assert.IsTrue(Rules.SwapGems(g, 16, 17)); return went; }, 40, 4 * Fps);
            FxCapture.Game.Seen -= on; Assert.IsTrue(went, clip);
        }

        [UnityTest, Timeout(600000)] public IEnumerator Anvil() { yield return Piece("rare-vessa-piece", false); }
        [UnityTest, Timeout(600000)] public IEnumerator AnvilCalm() { yield return Piece("rare-vessa-piece-calm", true); }
    }
}
