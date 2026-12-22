using System;
using System.Collections;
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
    /// Clips of Linnea Firstbloom (epic-linnea-* in _run/clips): the Full Bloom cast in full, with Fast effects and with Reduced motion;
    /// the three matches that bloom after it; and her piece Seedpod, from the seed to the shield.
    /// </summary>
    [Explicit("writes pictures; run with -testCategory Clips"), Category("Clips")]
    public class EpicLinnea
    {
        const int Fps = 30, Slot = 2;
        // Low: 17 with 22 matches the bottom row over columns 0 to 2. High: 6 with 11 matches 5 to 7 (Ember). Tall: 15 with 16 matches rows 1 to 3 of column 1.
        static readonly string[] Low = { "01234", "23401", "40123", "12040", "00312" }, High = { "01234", "02043", "10423", "12340", "00312" }, Drop = { "01234", "20243", "12403", "13140", "00312" }, Tall = { "01234", "24401", "44123", "42040", "00312" };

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
            yield return FxCapture.Load(seed: 11, boss: 0, lab: lab, team: new[] { 1, 1, 3, 1, 1 });
            Time.captureFramerate = Fps; FxStage.I.feel.reducedMotion = calm; CutsceneDirector.FastOverride = fast; UnityEngine.Random.InitState(11);
            var g = FxCapture.Game.Game; Assert.AreEqual("blossom", g.team[Slot].Sp.Kind); yield return Free(g); yield return FxCapture.Frames(20);
        }

        int n; string clip;
        IEnumerator Film(Func<bool> over, int tail, int most) { int quiet = 0; for (int i = 0; i < most && quiet <= tail; i++) { FxCapture.ClipFrame(clip, n++); quiet = over() ? quiet + 1 : 0; yield return null; } }

        IEnumerator Cast(string name, bool fast, bool calm)
        {
            clip = name; n = 0; yield return Load("tapfire", fast, calm); var g = FxCapture.Game.Game; var cine = FxCapture.Game.Director.Cine;
            Lay(g, Low); yield return FxCapture.Frames(6); yield return FxShowcase.Fire(Slot);
            bool seen = false, hit = false;
            yield return Film(() => { var s = cine.Shot; if (s != null) { seen = true; hit |= s.impacted; } return seen && s == null; }, 30, 6 * Fps);
            Assert.IsTrue(hit, clip + ": no hit"); Assert.AreEqual(3, g.team[Slot].Blooms); Assert.AreEqual(3, SpringGarland.Standing, "three buds stand");
        }

        /// <summary>Three matches of three after the cast: each opens in a flower and one bud less stands.</summary>
        IEnumerator Blooms(string name, bool fast, bool calm)
        {
            yield return Cast(name + "-0", fast, calm); var g = FxCapture.Game.Game; clip = name; n = 0;
            for (int m = 0; m < 3 && g.team[Slot].Blooms > 0; m++)
            {
                yield return Free(g); int had = g.team[Slot].Blooms; Lay(g, m == 0 ? High : m == 1 ? Low : Tall); yield return Film(() => false, 0, 5);
                Assert.IsTrue(m == 0 ? Rules.SwapGems(g, 6, 11) : m == 1 ? Rules.SwapGems(g, 17, 22) : Rules.SwapGems(g, 15, 16)); yield return Film(() => false, 0, fast ? 36 : 48);
                Assert.Less(g.team[Slot].Blooms, had); Assert.AreEqual(g.team[Slot].Blooms, SpringGarland.Standing, "one bud for each match left");
            }
            yield return Film(() => false, 0, 25);
        }

        IEnumerator Seed(string name, bool fast, bool calm)
        {
            clip = name; n = 0; yield return Load("heropieces,hpstart", fast, calm); var g = FxCapture.Game.Game; Assert.AreEqual("seedpod", Rules.PowerOf(g.team[Slot]).Key);
            Lay(g, Drop, 11); yield return FxCapture.Frames(10); bool opened = false; Action<GameEvent> on = e => { if (e.T == "hpiece" && e.Str("op") == "seed") opened = true; }; FxCapture.Game.Seen += on;
            yield return Film(() => false, 0, 5); Assert.IsTrue(Rules.SwapGems(g, 6, 11));
            yield return Film(() => Rules.CanSwap(g), 36, 6 * Fps); Assert.AreEqual(1, SeedBed.Count(true), "it has sprouted");
            for (int k = 0; k < 2; k++) { Lay(g, k == 0 ? Low : High); yield return Film(() => false, 0, 12); }   // the same seed over other gems
            Assert.IsTrue(Rules.SwapGems(g, 6, 11)); yield return Film(() => opened, 50, 4 * Fps);
            FxCapture.Game.Seen -= on; Assert.IsTrue(opened, "a match went through the seed"); Assert.AreEqual(0, SeedBed.Count(false), "an opened seed is gone");
        }

        [UnityTest, Timeout(600000)] public IEnumerator BloomCast() { yield return Cast("epic-linnea-cast", false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator BloomCalm() { yield return Blooms("epic-linnea-calm", false, true); }
        [UnityTest, Timeout(600000)] public IEnumerator BloomMatches() { yield return Blooms("epic-linnea-bloom", false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator BloomFast() { yield return Blooms("epic-linnea-fast", true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator Seedpod() { yield return Seed("epic-linnea-seed", false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator SeedpodCalm() { yield return Seed("epic-linnea-seed-calm", true, true); }
    }
}
