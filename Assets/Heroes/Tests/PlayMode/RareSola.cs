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
    /// Clips of Sola Brightstep (rare-sola-* in _run/clips): Double Step in full, with Fast effects and with Reduced motion; the
    /// free swap, the paid one after it and the copy coming back; her fall while the copy stands; and her piece Light Feet.
    /// </summary>
    [Explicit("writes pictures; run with -testCategory Clips"), Category("Clips")]
    public class RareSola
    {
        const int Fps = 30, Slot = 3;
        // no match and many plays; 17 with 22 makes one on the bottom row; 14 with 13 makes none (Light Feet)
        static readonly string[] Still = { "10434", "32303", "33033", "20221", "32321" };

        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; if (FxStage.I != null) FxStage.I.feel.reducedMotion = false; }

        static void Lay(Game g, string[] rows, int cell = -1)
        {
            g.boss.Timer = 9;
            for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; if (g.hpc != null) g.hpc[j] = -1; }
            if (g.hpc == null) return;
            g.hpq.Clear(); if (cell >= 0) g.hpc[cell] = Slot;
            foreach (var h in g.team) if (Rules.HeroCell(g, h.Slot) < 0) { g.hpq.Add(h.Slot); g.hpIn[h.Slot] = 99; }
        }

        static bool Ready(Game g) => Rules.CanSwap(g) && Rules.BoardFree(g);
        static IEnumerator Free(Game g) { for (int i = 0; i < 900 && !Ready(g); i++) yield return null; Assert.IsTrue(Ready(g)); }

        static IEnumerator Load(string lab, bool fast, bool calm)
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: lab, team: new[] { 1, 1, 1, 1, 1 });
            Time.captureFramerate = Fps; CutsceneDirector.FastOverride = fast; FxStage.I.feel.reducedMotion = calm; UnityEngine.Random.InitState(11);
            var g = FxCapture.Game.Game; Assert.AreEqual("doublestep", g.team[Slot].Sp.Kind); yield return Free(g); yield return FxCapture.Frames(20);
            Lay(g, Still); yield return FxCapture.Frames(6);
        }

        static IEnumerator Record(string clip, Func<bool> over, int tail, int most)
        {
            int n = 0, quiet = 0;
            while (n < most && quiet <= tail) { FxCapture.ClipFrame(clip, n++); quiet = over() ? quiet + 1 : 0; yield return null; }
            Debug.Log("[Clip] " + clip + ": " + n + " frames at " + Fps + " fps");
        }

        static IEnumerator Cast(string clip, bool fast, bool calm)
        {
            yield return Load("tapfire", fast, calm); var cine = FxCapture.Game.Director.Cine; yield return FxShowcase.Fire(Slot);
            bool seen = false, hit = false;
            yield return Record(clip, () => { var s = cine.Shot; if (s != null) { seen = true; hit |= s.impacted; } return seen && s == null && SolaTwin.Standing; }, 45, 6 * Fps);
            Assert.IsTrue(hit && SolaTwin.Standing, clip + ": no hit, or no copy stands ready after it");
        }

        [UnityTest, Timeout(600000)] public IEnumerator DoubleStep() { yield return Cast("rare-sola-cast", false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator DoubleStepFast() { yield return Cast("rare-sola-fast", true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator DoubleStepCalm() { yield return Cast("rare-sola-calm", false, true); }

        /// <summary>The free swap takes the copy, the paid one goes without it, and it comes back when the move has settled.</summary>
        static IEnumerator Swaps(string clip, bool fast, bool calm)
        {
            yield return Load("tapfire", fast, calm); var g = FxCapture.Game.Game; var cine = FxCapture.Game.Director.Cine; yield return FxShowcase.Fire(Slot);
            for (int i = 0; i < 600 && !(cine.Shot == null && SolaTwin.Standing && Ready(g)); i++) yield return null;
            Lay(g, Still); yield return FxCapture.Frames(30); Assert.IsTrue(Rules.FreeSwapReady(g) && SolaTwin.Standing);
            int n = 0, free = -1, paid = -1; bool gone = false;
            yield return Record(clip, () =>
            {
                n++;
                if (free < 0 && n >= 12) { Assert.IsTrue(Rules.SwapGems(g, 17, 22)); free = n; Assert.IsFalse(Rules.FreeSwapReady(g)); }
                else if (free > 0 && paid < 0 && n > free + 30 && Ready(g)) { gone = !SolaTwin.Shown; Lay(g, Still); Assert.IsTrue(Rules.SwapGems(g, 17, 22)); paid = n; }
                return paid > 0 && n > paid + 10 && SolaTwin.Standing;
            }, 40, 10 * Fps);
            Assert.IsTrue(gone, clip + ": the copy was still there after the free swap"); Assert.IsTrue(SolaTwin.Standing, clip + ": the copy did not come back");
        }

        [UnityTest, Timeout(600000)] public IEnumerator FreeSwap() { yield return Swaps("rare-sola-swap", false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator FreeSwapFast() { yield return Swaps("rare-sola-swap-fast", true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator FreeSwapCalm() { yield return Swaps("rare-sola-swap-calm", false, true); }

        /// <summary>She falls while the copy stands: it goes at once, although the ramp is still there.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator Falls()
        {
            yield return Load("tapfire", true, false); var g = FxCapture.Game.Game; yield return FxShowcase.Fire(Slot);
            for (int i = 0; i < 600 && !(SolaTwin.Standing && Ready(g)); i++) yield return null;
            yield return FxCapture.Frames(20); int n = 0; bool gone = false;
            yield return Record("rare-sola-falls", () => { if (++n == 8) { g.team[Slot].Hp = 0; Assert.IsTrue(g.ramps.Count > 0); } if (n == 16) gone = !SolaTwin.Shown; return n > 40; }, 0, 2 * Fps);
            Assert.IsTrue(gone, "the copy outlived her");
        }

        /// <summary>Her piece steps aside without a match: a ribbon of light and a turn on the new cell.</summary>
        static IEnumerator Feet(string clip, bool calm)
        {
            yield return Load("heropieces,hpstart", false, calm); var g = FxCapture.Game.Game; Lay(g, Still, 14); yield return FxCapture.Frames(12);
            int n = 0; bool stepped = false; Action<GameEvent> on = e => { if (e.T == "hpiece" && e.Str("op") == "step" && e.Bool("free")) stepped = true; }; FxCapture.Game.Seen += on;
            yield return Record(clip, () => { if (++n == 10) Assert.IsTrue(Rules.SwapGems(g, 14, 13)); return stepped; }, 40, 3 * Fps);
            FxCapture.Game.Seen -= on; Assert.IsTrue(stepped, "Light Feet did not step for free");
        }

        [UnityTest, Timeout(600000)] public IEnumerator LightFeet() { yield return Feet("rare-sola-feet", false); }
        [UnityTest, Timeout(600000)] public IEnumerator LightFeetCalm() { yield return Feet("rare-sola-feet-calm", true); }
    }
}
