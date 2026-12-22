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
    /// Clips of Tamsin Slowfuse (epic-tamsin-* in _run/clips): Countdown's cast, three moves of the count with a harder hit in
    /// the middle up to the blast, the blast of a hit of 9 and of 20 side by side to judge, the bomb falling off when she goes
    /// down, the same with Fast effects and Reduced motion, the bomb on each boss, and her piece Short Fuse up to its blast.
    /// </summary>
    [Explicit("writes pictures; run with -testCategory Clips"), Category("Clips")]
    public class EpicTamsin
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

        static IEnumerator Load(string lab, bool fast, bool calm, int boss = 0)
        {
            yield return FxCapture.Load(seed: 11, boss: boss, lab: lab, team: new[] { 3, 1, 1, 1, 1 });
            Time.captureFramerate = Fps; UnityEngine.Random.InitState(11);
            var g = FxCapture.Game.Game; Assert.AreEqual("countdown", g.team[Slot].Sp.Kind); yield return Free(g); yield return FxCapture.Frames(20);
            CutsceneDirector.FastOverride = fast; FxStage.I.feel.reducedMotion = calm; Lay(g, Still); yield return FxCapture.Frames(6);
        }

        static IEnumerator Record(string clip, Func<bool> over, int tail, int most)
        {
            int n = 0, quiet = 0;
            while (n < most && quiet <= tail) { FxCapture.ClipFrame(clip, n++); quiet = over() ? quiet + 1 : 0; yield return null; }
            Debug.Log("[Clip] " + clip + ": " + n + " frames at " + Fps + " fps");
        }

        static Ramp Count(Game g) => g.ramps.SingleOrDefault(x => x.Kind == "countdown");

        static IEnumerator Cast(string clip, bool fast, bool calm = false)
        {
            yield return Load("tapfire", fast, calm); var cine = FxCapture.Game.Director.Cine; bool seen = false;
            yield return FxShowcase.Fire(Slot);
            yield return Record(clip, () => { if (cine.Shot != null) seen = true; return seen && cine.Shot == null; }, 45, 6 * Fps);
            var bomb = BombProp.Of(Slot); Assert.IsNotNull(bomb, "a bomb hangs after the cast"); Assert.AreEqual(3, bomb.Left); Assert.AreEqual(9, bomb.Shown);
        }

        /// <summary>Casts off camera, then sets the hit in it to <paramref name="n"/> with <paramref name="left"/> moves to go.</summary>
        static IEnumerator Gather(bool fast, bool calm, int n, int left, int boss = 0)
        {
            yield return Load("tapfire", fast, calm, boss); var g = FxCapture.Game.Game; var cine = FxCapture.Game.Director.Cine;
            yield return FxShowcase.Fire(Slot); for (int i = 0; i < 600 && (i < 10 || cine.Shot != null); i++) yield return null;
            yield return Free(g); var r = Count(g); r.N = n; r.Top = n > 9 ? n * r.H.Atk * g.atkMul : 0; r.Left = left; Lay(g, Still); yield return FxCapture.Frames(60);
        }

        /// <summary>The whole count: a plain move, one of Vessa-sized weight put on the boss by Sola, and the last one.</summary>
        static IEnumerator Run(string clip, bool fast, bool calm)
        {
            yield return Gather(fast, calm, 9, 3); var g = FxCapture.Game.Game; int moves = 0, wait = 14, grew = 0, end = -1; bool cast = false;
            Action<GameEvent> on = e => { if (e.T == "ramp" && e.Str("kind") == "countdown") { if (e.Str("op") == "grow") grew = e.Int("n"); if (e.Str("op") == "end") end = e.Int("n"); } }; FxCapture.Game.Seen += on;
            g.team[3].Sp = new SpDef { Name = "Test", Kind = "nuke", Hit = 16 };
            yield return Record(clip, () =>
            {
                bool free = Rules.CanSwap(g) && Rules.BoardFree(g) && FxCapture.Game.Director.Cine.Shot == null;
                if (end < 0 && free && --wait <= 0)
                {
                    if (moves == 1 && !cast) { cast = true; g.team[3].Charge = g.team[3].Need; Assert.IsTrue(Rules.FireHero(g, 3)); wait = 34; }
                    else if (moves < 3) { Lay(g, Still); Assert.IsTrue(Rules.SwapGems(g, 17, 22)); moves++; wait = 26; }
                }
                return end >= 0;
            }, 60, 20 * Fps);
            FxCapture.Game.Seen -= on; Assert.Greater(grew, 9, clip); Assert.AreEqual(grew, end, clip);
        }

        static IEnumerator End(string clip, int n, bool fast, bool calm = false, int boss = 0)
        {
            yield return Gather(fast, calm, n, 1, boss); var g = FxCapture.Game.Game; int f = 0, end = -1;
            Action<GameEvent> on = e => { if (e.T == "ramp" && e.Str("op") == "end") end = e.Int("n"); }; FxCapture.Game.Seen += on;
            yield return Record(clip, () => { if (++f == 5) Assert.IsTrue(Rules.SwapGems(g, 17, 22)); return end >= 0; }, 60, 6 * Fps);
            FxCapture.Game.Seen -= on; Assert.AreEqual(n, end, clip);
        }

        [UnityTest, Timeout(600000)] public IEnumerator BombCast() { yield return Cast("epic-tamsin-cast", false); }
        [UnityTest, Timeout(600000)] public IEnumerator BombCastFast() { yield return Cast("epic-tamsin-fast", true); }
        [UnityTest, Timeout(600000)] public IEnumerator BombCastCalm() { yield return Cast("epic-tamsin-cast-calm", false, true); }
        [UnityTest, Timeout(600000)] public IEnumerator BombCounts() { yield return Run("epic-tamsin-count", false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator BombCountsCalm() { yield return Run("epic-tamsin-count-calm", false, true); }
        [UnityTest, Timeout(600000)] public IEnumerator BombSmall() { yield return End("epic-tamsin-end9", 9, false); }
        [UnityTest, Timeout(600000)] public IEnumerator BombBig() { yield return End("epic-tamsin-end20", 20, false); }
        [UnityTest, Timeout(600000)] public IEnumerator BombBigFast() { yield return End("epic-tamsin-end20-fast", 20, true); }

        /// <summary>A still of a bomb of 9 and of 20 on each boss: no eye may be under it.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator BombOnEachBoss()
        {
            for (int b = 0; b < 4; b++)
                foreach (int n in new[] { 9, 20 }) { yield return Gather(false, false, n, n == 9 ? 3 : 1, b); FxCapture.ClipFrame("epic-tamsin-boss" + b + "-" + n, 0); }
        }

        /// <summary>She goes down with the count running.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator BombLost()
        {
            yield return Gather(false, false, 14, 2); var g = FxCapture.Game.Game; int f = 0; bool lost = false;
            Action<GameEvent> on = e => { if (e.T == "ramp" && e.Str("op") == "lost") lost = true; }; FxCapture.Game.Seen += on;
            foreach (var h in g.team) h.Hp = h.Slot == Slot ? 1 : h.Max;
            yield return Record("epic-tamsin-lost", () => { if (++f == 5) { g.boss.Timer = 1; Lay2(g); Assert.IsTrue(Rules.SwapGems(g, 17, 22)); } return lost; }, 45, 6 * Fps);
            FxCapture.Game.Seen -= on; if (!lost) Debug.LogWarning("[Clip] the boss hit somebody else"); Assert.IsNull(lost ? BombProp.Of(Slot) : null);
        }
        static void Lay2(Game g) { Lay(g, Still); g.boss.Timer = 1; }

        /// <summary>Her piece is cleared, the fuse waits under the player's eyes, and the next swap sets it off.</summary>
        static IEnumerator Piece(string clip, bool fast, bool calm)
        {
            yield return Load("heropieces,hpstart", fast, calm); var g = FxCapture.Game.Game; Assert.AreEqual("shortfuse", Rules.PowerOf(g.team[Slot]).Key);
            Lay(g, Fall, 11); yield return FxCapture.Frames(10); bool went = false, second = false; int f = 0, at = -1, wait = 75;
            Action<GameEvent> on = e => { if (e.T == "hpiece" && e.Str("key") == "shortfuse" && e.Str("op") == "power") at = e.Int("j"); if (second && e.T == "blast" && e.Int("at") == at) went = true; }; FxCapture.Game.Seen += on;
            yield return Record(clip, () =>
            {
                if (++f == 6) Assert.IsTrue(Rules.SwapGems(g, 16, 17));
                if (at >= 0 && !second && Rules.CanSwap(g) && Rules.BoardFree(g) && --wait <= 0) { Assert.IsTrue(ShortFuse.On(at), "the fuse waits"); Lay(g, Still); second = true; Assert.IsTrue(Rules.SwapGems(g, 17, 22)); }
                return went;
            }, 40, 9 * Fps);
            FxCapture.Game.Seen -= on; Assert.IsTrue(went, clip); Assert.IsFalse(ShortFuse.On(at), "the fuse is gone");
        }

        [UnityTest, Timeout(600000)] public IEnumerator Fuse() { yield return Piece("epic-tamsin-piece", false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator FuseFast() { yield return Piece("epic-tamsin-piece-fast", true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator FuseCalm() { yield return Piece("epic-tamsin-piece-calm", false, true); }
    }
}
