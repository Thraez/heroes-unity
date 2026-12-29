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
    /// Clips of Thorne Mossback (rare-thorne-* in _run/clips): Gate Slam (rare-thorne-gate*), his ability; from the Lab the Living Wall cast in full, with Fast effects and with Reduced
    /// motion; the plates it gives on a flat and on a tall match, cracked and broken by the boss; and his piece Bark.
    /// </summary>
    [Explicit("writes pictures; run with -testCategory Clips"), Category("Clips")]
    public class RareThorne
    {
        const int Fps = 30, Slot = 2;
        // Flat: 17 with 22 matches the bottom row over columns 0 to 2. Tall: 15 with 16 matches rows 1 to 3 of column 1.
        static readonly string[] Flat = { "01234", "23401", "40123", "12040", "00312" }, Tall = { "01234", "24401", "44123", "42040", "00312" };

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
            Time.captureFramerate = Fps; FxStage.I.feel.reducedMotion = calm; CutsceneDirector.FastOverride = fast; UnityEngine.Random.InitState(11);
            var g = FxCapture.Game.Game; g.team[Slot].Sp = AbilitySets.VariantOf("Thorne Mossback", "livingwall").sp.Clone();   // his ability before Gate Slam, still a choice in the Lab
            yield return Free(g); yield return FxCapture.Frames(20);
        }

        int n; string clip;
        IEnumerator Film(Func<bool> over, int tail, int most) { int quiet = 0; for (int i = 0; i < most && quiet <= tail; i++) { FxCapture.ClipFrame(clip, n++); quiet = over() ? quiet + 1 : 0; yield return null; } }

        static void Hit(Game g, int slot, double left) { foreach (var x in g.team[slot].ShSrc) if (x.Key == "wall") { g.team[slot].Shield -= x.Val - left; x.Val = left; } }
        static double Wall(Game g, int slot) => g.team[slot].Hp > 0 ? g.team[slot].ShSrc.Where(x => x.Key == "wall").Sum(x => x.Val) : 0;

        IEnumerator Cast(string name, bool fast, bool calm)
        {
            clip = name; n = 0; yield return Load("tapfire", fast, calm); var g = FxCapture.Game.Game; var cine = FxCapture.Game.Director.Cine;
            Lay(g, Flat); yield return FxCapture.Frames(6); yield return FxShowcase.Fire(Slot);
            bool seen = false, hit = false;
            yield return Film(() => { var s = cine.Shot; if (s != null) { seen = true; hit |= s.impacted; } return seen && s == null; }, 20, 5 * Fps);
            Assert.IsTrue(hit, clip + ": no hit"); Assert.IsTrue(g.ramps.Any(r => r.Kind == "wall"), "the wall should stand");
        }
        [UnityTest, Timeout(600000)] public IEnumerator WallCast() { yield return Cast("rare-thorne-cast", false, false); }

        /// <summary>The wall stands: a flat match, a tall one, then the boss strikes until the plates of column 1 are used up.</summary>
        IEnumerator Plates(string name, bool fast, bool calm)
        {
            yield return Cast(name + "-0", fast, calm); var g = FxCapture.Game.Game; yield return Free(g);
            clip = name; n = 0; Lay(g, Flat); yield return FxCapture.Frames(4);
            yield return Film(() => false, 0, 5); Assert.IsTrue(Rules.SwapGems(g, 17, 22)); yield return Film(() => false, 0, 34);
            Assert.Greater(Wall(g, 0), 0, "the flat match should shield column 0"); Assert.AreEqual(1, BarkPlates.Standing(0));
            yield return Free(g); Lay(g, Tall); Assert.IsTrue(Rules.SwapGems(g, 15, 16)); yield return Film(() => false, 0, 40);
            Assert.AreEqual(3, BarkPlates.Standing(1), "three gems, three plates");
            // the rest of what the boss does to a wall: a scratch, a strike that leaves little, the last of it
            double all = Wall(g, 1);
            for (int i = 0; i < 2; i++)
            {
                yield return Free(g); Lay(g, Flat); double was = Wall(g, 1); Debug.Log("[Wall] column 1 holds " + was);
                g.boss.Kind = "strike"; g.boss.Target = 1; g.boss.Timer = 1; g.hist.Clear(); g.mv = new double[5]; g.pendTick = 1;
                if (i == 0) { g.team[1].Shield += 200 - was; foreach (var x in g.team[1].ShSrc) if (x.Key == "wall") x.Val = 200; yield return null; }
                for (int f = 0; f < 90 && Wall(g, 1) >= (i == 0 ? 200 : was); f++) yield return null;
                g.boss.Timer = 999; Debug.Log("[Wall] after the strike " + Wall(g, 1)); yield return Film(() => false, 0, 40);
            }
            Hit(g, 1, 0); yield return Film(() => false, 0, 25); Assert.AreEqual(0, BarkPlates.Standing(1), "a spent wall leaves nothing");
        }
        [UnityTest, Timeout(600000)] public IEnumerator WallPlates() { yield return Plates("rare-thorne-plates", false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator WallPlatesFast() { yield return Plates("rare-thorne-fast", true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator WallPlatesCalm() { yield return Plates("rare-thorne-calm", true, true); }

        // His gem at 13: column 3. A blast gem lies under it, so the open gate shows one that waits for the rules.
        IEnumerator Gate(string name, bool fast, bool calm, int cell, int col, bool blast = false)
        {
            clip = name; n = 0; yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire,heropieces,hpstart", team: new[] { 1, 1, 1, 1, 1 });
            Time.captureFramerate = Fps; FxStage.I.feel.reducedMotion = calm; CutsceneDirector.FastOverride = fast; UnityEngine.Random.InitState(11); var g = FxCapture.Game.Game;
            yield return Free(g); Assert.AreEqual("gate", g.team[Slot].Sp.Kind); Lay(g, Flat, cell); if (blast) g.sg[18] = 1; yield return FxCapture.Frames(20);
            int hit = -1, took = -1, free = -1; GameEvent sp = null; Action<GameEvent> on = e => { if (e.T == "special" && sp == null) { sp = e; hit = n; } if (e.T == "blast" && e.Int("kind") == 8) took = n; }; FxCapture.Game.Seen += on;
            yield return FxShowcase.Fire(Slot); int start = n;
            for (int i = 0; i < 6 * Fps && (took < 0 || n < took + 45); i++) { FxCapture.ClipFrame(clip, n++); if (took >= 0 && free < 0 && Rules.BoardFree(g)) free = n; yield return null; }
            FxCapture.Game.Seen -= on; Debug.Log("[Clip] " + clip + ": cast " + start + ", hit " + hit + ", gems taken " + took + ", board free " + free);
            Assert.IsNotNull(sp, "no hit"); Assert.AreEqual(col, sp.Int("col")); Assert.GreaterOrEqual(took, 0, "the column never went");
            Assert.IsNull(GameObject.Find("gate rift"), "the open gate stayed on the board"); Assert.Greater(g.team[col].ShSrc.Where(x => x.Key == "gate").Sum(x => x.Val), 0); Assert.AreEqual(3, BarkPlates.Standing(col));
        }
        [UnityTest, Timeout(600000)] public IEnumerator GateFull() { yield return Gate("rare-thorne-gate", false, false, 13, 3, true); }
        [UnityTest, Timeout(600000)] public IEnumerator GateFast() { yield return Gate("rare-thorne-gate-fast", true, false, 13, 3); }
        [UnityTest, Timeout(600000)] public IEnumerator GateCalm() { yield return Gate("rare-thorne-gate-calm", true, true, 10, 0); }
        [UnityTest, Timeout(600000)] public IEnumerator GateFirst() { yield return Gate("rare-thorne-gate-first", true, false, -1, Slot); }

        /// <summary>The faint posts beside the column he will break: none early, there from four fifths of his bar, and they follow his gem.</summary>
        [UnityTest, Timeout(600000)] public IEnumerator GateMark()
        {
            clip = "rare-thorne-gate-mark"; n = 0; yield return FxCapture.Load(seed: 11, boss: 0, lab: "heropieces,hpstart", team: new[] { 1, 1, 1, 1, 1 });
            Time.captureFramerate = Fps; FxStage.I.feel.reducedMotion = false; var hg = FxCapture.Game; var g = hg.Game; yield return Free(g); Lay(g, Flat, 13); g.team[Slot].Charge = g.team[Slot].Need * 0.5;
            yield return Film(() => false, 0, 10); Assert.AreEqual(-1, hg.GateMark, "too early for a mark");
            g.team[Slot].Charge = g.team[Slot].Need * 0.9; yield return Film(() => false, 0, 20); Assert.AreEqual(3, hg.GateMark);
            g.hpc[13] = -1; g.hpc[11] = Slot; yield return Film(() => false, 0, 25); Assert.AreEqual(1, hg.GateMark, "it follows his gem");
        }

        IEnumerator Piece(string name, bool fast, bool calm)
        {
            clip = name; n = 0; yield return Load("heropieces,hpstart", fast, calm); var g = FxCapture.Game.Game; Lay(g, Flat, 11); yield return FxCapture.Frames(10);
            bool seen = false; Action<GameEvent> on = e => { if (e.T == "hpiece" && e.Str("op") == "bark") seen = true; }; FxCapture.Game.Seen += on;
            g.boss.Kind = "strike"; g.boss.Target = 1; g.boss.Timer = 1; g.hist.Clear(); g.mv = new double[5]; g.pendTick = 1;
            yield return Film(() => { if (seen) g.boss.Timer = 999; return seen; }, 45, 4 * Fps);
            FxCapture.Game.Seen -= on; Assert.IsTrue(seen, "Bark should have halved the strike");
        }
        [UnityTest, Timeout(600000)] public IEnumerator Bark() { yield return Piece("rare-thorne-bark", false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator BarkFast() { yield return Piece("rare-thorne-bark-fast", true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator BarkCalm() { yield return Piece("rare-thorne-bark-calm", false, true); }
    }
}
