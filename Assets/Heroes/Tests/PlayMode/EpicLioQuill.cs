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
    /// Clips of Lio Briarshot and Quill Marrow (epic-lio-*, epic-quill-* in _run/clips). Lio: Longshot in full, with Fast
    /// effects and with Reduced motion, the two matches that grow after it, and his piece Graft. Quill: Reread after a blow, a
    /// heal and a shield of an ally, with Fast effects, with Reduced motion and with nothing to repeat, and his piece Ditto.
    /// </summary>
    [Explicit("writes pictures; run with -testCategory Clips"), Category("Clips")]
    public class EpicLioQuill
    {
        const int Fps = 30, Lio = 2, Quill = 4;
        static readonly int[] Team = { 1, 1, 2, 3, 3 };   // Vessa, Mirel, Lio, Orrin, Quill
        // Still: 17 with 22 makes three Ember on the bottom row, open to the right. Upright: 17 with 18 makes three Grove in the middle column.
        static readonly string[] Still = { "01234", "23401", "40123", "12040", "00312" }, Upright = { "01340", "43201", "10234", "34021", "01432" };

        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; if (FxStage.I != null) FxStage.I.feel.reducedMotion = false; }

        static void Lay(Game g, string[] rows, int slot = -1, int cell = -1)
        {
            g.boss.Timer = 9;
            for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; if (g.hpc != null) g.hpc[j] = -1; }
            if (g.hpc == null) return;
            g.hpq.Clear(); if (cell >= 0) g.hpc[cell] = slot;
            foreach (var h in g.team) if (Rules.HeroCell(g, h.Slot) < 0) { g.hpq.Add(h.Slot); g.hpIn[h.Slot] = 99; }
        }

        static bool Ready(Game g) => Rules.CanSwap(g) && Rules.BoardFree(g);
        static IEnumerator Free(Game g) { for (int i = 0; i < 900 && !Ready(g); i++) yield return null; Assert.IsTrue(Ready(g)); }

        static IEnumerator Load(string lab, bool fast, bool calm)
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: lab, team: Team);
            var t = new TeamPick[5]; for (int i = 0; i < 5; i++) t[i] = TeamPick.Pair(i, Team[i]);
            FxCapture.Game.StartWith(new GameOptions { Seed = 11, Boss = 0, Team = t, Mode = "moves", Lab = Lab.Parse(lab), Abilities = new AbilityPick[0] });
            Time.captureFramerate = Fps; CutsceneDirector.FastOverride = fast; FxStage.I.feel.reducedMotion = calm; UnityEngine.Random.InitState(11);
            var g = FxCapture.Game.Game; Assert.AreEqual("longshot", g.team[Lio].Sp.Kind); Assert.AreEqual("reread", g.team[Quill].Sp.Kind);
            yield return Free(g); yield return FxCapture.Frames(20); foreach (var h in g.team) h.Hp = h.Max * 0.5; Lay(g, Still); yield return FxCapture.Frames(6);
        }

        static IEnumerator Record(string clip, Func<bool> over, int tail, int most)
        {
            int n = 0, quiet = 0;
            while (n < most && quiet <= tail) { FxCapture.ClipFrame(clip, n++); quiet = over() ? quiet + 1 : 0; yield return null; }
            Debug.Log("[Clip] " + clip + ": " + n + " frames at " + Fps + " fps");
        }

        static IEnumerator Shot(string clip, int slot, int tail)
        {
            var cine = FxCapture.Game.Director.Cine; yield return FxShowcase.Fire(slot); bool seen = false, hit = false;
            yield return Record(clip, () => { var s = cine.Shot; if (s != null) { seen = true; hit |= s.impacted; } return seen && s == null; }, tail, 6 * Fps);
            Assert.IsTrue(hit, clip + ": the ability never hit");
        }

        // ------------------------------------------------------------------ Lio

        [UnityTest, Timeout(600000)] public IEnumerator LongshotFull() { yield return Load("tapfire,freepick", false, false); yield return Shot("epic-lio-cast", Lio, 30); Assert.AreEqual(2, FxCapture.Game.Game.team[Lio].Shots); }
        [UnityTest, Timeout(600000)] public IEnumerator LongshotFast() { yield return Load("tapfire,freepick", true, false); yield return Shot("epic-lio-fast", Lio, 30); }
        [UnityTest, Timeout(600000)] public IEnumerator LongshotCalm() { yield return Load("tapfire,freepick", false, true); yield return Shot("epic-lio-calm", Lio, 30); }

        /// <summary>The two matches after the cast: a line of Ember that grows to the right, then a column of Grove that grows down.</summary>
        static IEnumerator Grow(string clip, bool fast, bool calm)
        {
            yield return Load("tapfire,freepick", fast, calm); var g = FxCapture.Game.Game; var cine = FxCapture.Game.Director.Cine; yield return FxShowcase.Fire(Lio);
            for (int i = 0; i < 600 && !(cine.Shot == null && g.team[Lio].Shots == 2 && Ready(g)); i++) yield return null;
            Lay(g, Still); yield return FxCapture.Frames(40); int n = 0, one = -1, two = -1, grown = 0;
            Action<GameEvent> on = e => { if (e.T == "longshot") grown++; }; FxCapture.Game.Seen += on;
            yield return Record(clip, () =>
            {
                n++;
                if (one < 0 && n >= 10) { Assert.IsTrue(Rules.SwapGems(g, 17, 22)); one = n; }
                else if (one > 0 && two < 0 && n > one + 40 && Ready(g)) { Lay(g, Upright); two = n + 12; }
                else if (two > 0 && n == two) Assert.IsTrue(Rules.SwapGems(g, 17, 18));
                return two > 0 && n > two + 50;
            }, 10, 10 * Fps);
            FxCapture.Game.Seen -= on; Assert.AreEqual(2, grown, clip + ": matches that grew"); Assert.AreEqual(0, g.team[Lio].Shots);
        }

        [UnityTest, Timeout(600000)] public IEnumerator LongshotGrows() { yield return Grow("epic-lio-grow", false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator LongshotGrowsFast() { yield return Grow("epic-lio-grow-fast", true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator LongshotGrowsCalm() { yield return Grow("epic-lio-grow-calm", false, true); }

        // ------------------------------------------------------------------ Quill

        static IEnumerator Again(string clip, int ally, bool fast, bool calm)
        {
            yield return Load("tapfire,freepick", fast, calm); var g = FxCapture.Game.Game; var cine = FxCapture.Game.Director.Cine;
            if (ally >= 0)
            {
                yield return FxShowcase.Fire(ally); yield return null; for (int i = 0; i < 600 && !(cine.Shot == null && Ready(g)); i++) yield return null;
                foreach (var h in g.team) { h.Hp = h.Max * 0.5; h.Shots = 0; } Lay(g, Still); yield return FxCapture.Frames(40);
            }
            GameEvent sp = null; Action<GameEvent> on = e => { if (e.T == "special" && e.Str("kind") == "reread") sp = e; }; FxCapture.Game.Seen += on;
            yield return Shot(clip, Quill, 36); FxCapture.Game.Seen -= on;
            Assert.IsNotNull(sp); Assert.AreEqual(ally >= 0, sp.Has("of")); if (ally >= 0) Assert.AreEqual(ally, sp.Int("of"));
        }

        [UnityTest, Timeout(600000)] public IEnumerator RereadBlow() { yield return Again("epic-quill-blow", Lio, false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator RereadHeal() { yield return Again("epic-quill-heal", 1, false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator RereadShield() { yield return Again("epic-quill-shield", 3, false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator RereadFast() { yield return Again("epic-quill-fast", 1, true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator RereadCalm() { yield return Again("epic-quill-calm", 3, false, true); }
        [UnityTest, Timeout(600000)] public IEnumerator RereadNothing() { yield return Again("epic-quill-none", -1, true, false); }

        // ------------------------------------------------------------------ their pieces

        static IEnumerator Piece(string clip, string key, int slot, string[] rows, bool fast, bool calm)
        {
            yield return Load("heropieces,hpstart,freepick", fast, calm); var g = FxCapture.Game.Game; Lay(g, rows, slot, 11); yield return FxCapture.Frames(20);
            int n = 0, seen = 0; Action<GameEvent> on = e => { if (e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == key) seen++; }; FxCapture.Game.Seen += on;
            yield return Record(clip, () => { if (++n == 8) Assert.IsTrue(Rules.SwapGems(g, 16, 17)); return seen > 0; }, 42, 4 * Fps);
            FxCapture.Game.Seen -= on; Assert.AreEqual(1, seen, clip + ": the piece did not go off once");
        }
        static readonly string[] GraftRows = { "01342", "42103", "32410", "10234", "21302" }, DittoRows = { "02314", "14203", "34120", "20431", "42304" };

        [UnityTest, Timeout(600000)] public IEnumerator Graft() { yield return Piece("epic-lio-graft", "graft", Lio, GraftRows, false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator GraftCalm() { yield return Piece("epic-lio-graft-calm", "graft", Lio, GraftRows, false, true); }
        [UnityTest, Timeout(600000)] public IEnumerator Ditto() { yield return Piece("epic-quill-ditto", "ditto", Quill, DittoRows, false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator DittoCalm() { yield return Piece("epic-quill-ditto-calm", "ditto", Quill, DittoRows, true, true); }
    }
}
