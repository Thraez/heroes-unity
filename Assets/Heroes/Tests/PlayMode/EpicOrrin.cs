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
    /// Clips of Orrin Stonevow (epic-orrin-* in _run/clips): Shield Bash in full with three blocks and with none, with Fast
    /// effects and with Reduced motion; three strikes that each leave a crack on his shield; and his piece Cover, which takes one.
    /// </summary>
    [Explicit("writes pictures; run with -testCategory Clips"), Category("Clips")]
    public class EpicOrrin
    {
        const int Fps = 30, Slot = 3;
        static readonly string[] Still = { "01234", "23401", "40123", "12040", "00312" };

        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; if (FxStage.I != null) FxStage.I.feel.reducedMotion = false; }

        static void Lay(Game g, int cell = -1)
        {
            g.boss.Timer = 999;
            for (int j = 0; j < 25; j++) { g.gems[j] = Still[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; if (g.hpc != null) g.hpc[j] = -1; }
            if (g.hpc == null) return;
            g.hpq.Clear(); if (cell >= 0) g.hpc[cell] = Slot;
            foreach (var h in g.team) if (Rules.HeroCell(g, h.Slot) < 0) { g.hpq.Add(h.Slot); g.hpIn[h.Slot] = 99; }
        }

        static IEnumerator Free(Game g) { for (int i = 0; i < 900 && !(Rules.CanSwap(g) && Rules.BoardFree(g)); i++) yield return null; Assert.IsTrue(Rules.CanSwap(g)); }

        static IEnumerator Load(string lab, bool fast, bool calm, int boss = 0)
        {
            yield return FxCapture.Load(seed: 11, boss: boss, lab: lab, team: new[] { 1, 1, 1, 3, 1 });
            Time.captureFramerate = Fps; FxStage.I.feel.reducedMotion = calm; CutsceneDirector.FastOverride = fast; UnityEngine.Random.InitState(11);
            var g = FxCapture.Game.Game; Assert.AreEqual("riposte", g.team[Slot].Sp.Kind); yield return Free(g); yield return FxCapture.Frames(20);
        }

        int n; string clip;
        IEnumerator Film(Func<bool> over, int tail, int most) { int quiet = 0; for (int i = 0; i < most && quiet <= tail; i++) { FxCapture.ClipFrame(clip, n++); quiet = over() ? quiet + 1 : 0; yield return null; } }

        IEnumerator Cast(string name, int blocks, bool fast, bool calm)
        {
            clip = name; n = 0; yield return Load("tapfire", fast, calm); var g = FxCapture.Game.Game; var cine = FxCapture.Game.Director.Cine;
            Lay(g); g.team[Slot].Blocks = blocks; yield return FxCapture.Frames(20); Assert.AreEqual(blocks, OrrinShield.Cracks); yield return FxShowcase.Fire(Slot);
            bool seen = false, hit = false;
            yield return Film(() => { var s = cine.Shot; if (s != null) { seen = true; hit |= s.impacted; } return seen && s == null; }, 20, 5 * Fps);
            Assert.IsTrue(hit, clip + ": no hit"); Assert.AreEqual(0, OrrinShield.Cracks, "the cracks went with the ram"); Assert.Greater(g.team[Slot].Shield, 0);
        }
        [UnityTest, Timeout(600000)] public IEnumerator BashThree() { yield return Cast("epic-orrin-bash3", 3, false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator BashOne() { yield return Cast("epic-orrin-bash1", 1, true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator BashNone() { yield return Cast("epic-orrin-bash0", 0, true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator BashFast() { yield return Cast("epic-orrin-fast", 3, true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator BashCalm() { yield return Cast("epic-orrin-calm", 3, true, true); }

        static void Aim(Game g, int target) { g.boss.Kind = "strike"; g.boss.Target = target; g.boss.Timer = 1; g.hist.Clear(); g.mv = new double[5]; g.pendTick = 1; }

        /// <summary>Three strikes at the hero beside him: he takes each, and a crack more stands on his shield.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator Blocks()
        {
            clip = "epic-orrin-blocks"; n = 0; yield return Load("tapfire", false, false); var g = FxCapture.Game.Game; var o = g.team[Slot]; Lay(g); yield return FxCapture.Frames(6);
            for (int i = 1; i <= 3; i++)
            {
                yield return Free(g); Lay(g); o.Hp = o.Max; Aim(g, 2);
                yield return Film(() => { if (o.Blocks == i) g.boss.Timer = 999; return o.Blocks == i; }, i == 3 ? 45 : 32, 3 * Fps); Assert.AreEqual(i, OrrinShield.Cracks);
            }
        }

        IEnumerator Cover(string name, bool fast, bool calm, int boss = 0)
        {
            clip = name; n = 0; yield return Load("heropieces,hpstart", fast, calm, boss); var g = FxCapture.Game.Game; Lay(g, 11);
            yield return Film(() => false, 0, 20); Assert.IsTrue(OrrinShield.Waiting(1), "the shield should wait in front of Mirel"); Assert.IsFalse(OrrinShield.Waiting(2));
            double hp = g.team[1].Hp; bool seen = false; Action<GameEvent> on = e => { if (e.T == "hpiece" && e.Str("key") == "cover") seen = true; }; FxCapture.Game.Seen += on; Aim(g, 1);
            yield return Film(() => { if (seen) g.boss.Timer = 999; return seen; }, 60, 5 * Fps);
            FxCapture.Game.Seen -= on; Assert.IsTrue(seen, "Cover should have taken the strike"); Assert.AreEqual(hp, g.team[1].Hp); Assert.AreEqual(1, OrrinShield.Cracks); Assert.IsFalse(OrrinShield.Waiting(1), "spent until his next cast");
        }
        [UnityTest, Timeout(600000)] public IEnumerator CoverTakesAStrike() { yield return Cover("epic-orrin-cover", false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator CoverFast() { yield return Cover("epic-orrin-cover-fast", true, false, 1); }
        [UnityTest, Timeout(600000)] public IEnumerator CoverCalm() { yield return Cover("epic-orrin-cover-calm", false, true); }
    }
}
