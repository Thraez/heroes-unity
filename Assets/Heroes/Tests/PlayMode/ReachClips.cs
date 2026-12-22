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
    /// Films of special gems that reach for each other (switch fuselink), to _run/clips/reach-*, and full size stills to
    /// _run/fx/reach_*.png. Run with -testPlatform PlayMode -testFilter ReachClips; explicit, like ClipShots.
    /// </summary>
    [Explicit("writes a few hundred pictures; run with -testCategory Clips"), Category("Clips")]
    public class ReachClips
    {
        const int Fps = 30;
        bool reduced;

        [SetUp] public void Keep() => reduced = SettingsStore.I.GetBool(HeroesSettings.ReducedMotion);
        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; SettingsStore.I.SetBool(HeroesSettings.ReducedMotion, reduced); }

        // No match on it; swapping cells 3 and 8 makes one in the top row, so nothing below it moves.
        static readonly string[] Still = { "01134", "24012", "40123", "12340", "00312" };
        static readonly (int slot, int cell)[] Heroes5 = { (0, 0), (1, 23), (2, 24), (3, 14), (4, 18) };

        static IEnumerator Lay(params (int cell, int kind)[] specials)
        {
            yield return FxCapture.Load(seed: 7, boss: 0, lab: "fuselink,fusion,heropieces,hpstart,elements,pieces");
            Time.captureFramerate = Fps;
            var g = FxCapture.Game.Game;
            for (int i = 0; i < 600 && !Rules.CanSwap(g); i++) yield return null;
            g.hpq.Clear(); Array.Clear(g.hpIn, 0, 5); g.boss.Timer = 999; g.boss.Hp = g.boss.Max = 1e7;
            for (int j = 0; j < 25; j++) { g.gems[j] = Still[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; g.hpc[j] = -1; }
            foreach (var (slot, cell) in Heroes5) { Assert.AreEqual(slot, g.gems[cell]); g.hpc[cell] = slot; }
            foreach (var (cell, kind) in specials) g.sg[cell] = kind;
            Assert.AreEqual(0, Rules.FindGroups(g).Count, "the test board starts with a match");
            yield return FxCapture.Frames(5);
        }

        static IEnumerator Film(string clip, int frames, Action<int> each = null)
        {
            for (int n = 0; n < frames; n++)
            {
                each?.Invoke(n);
                FxCapture.ClipFrame(clip, n);
                if (n == 40 || n == 70) FxCapture.Shot(clip.Replace('-', '_') + "_" + n);
                yield return null;
            }
        }

        static BoardFx Fx => FxCapture.Game.Director.Board;

        /// <summary>A pair and a row of three on a busy board, five specials: three links.</summary>
        [UnityTest, Timeout(600000)] public IEnumerator Busy()
        {
            yield return Lay((3, 1), (8, 2), (15, 1), (16, 1), (17, 2));
            yield return Film("reach-busy", 3 * Fps);
            Assert.AreEqual(1, Fx.ReachShown(3, 8)); Assert.AreEqual(1, Fx.ReachShown(15, 16)); Assert.AreEqual(1, Fx.ReachShown(16, 17));
        }

        /// <summary>Four specials: a row of three and one alone. A swap elsewhere sends the arcs away; they come back at rest.</summary>
        [UnityTest, Timeout(600000)] public IEnumerator Four()
        {
            yield return Lay((5, 1), (15, 1), (16, 1), (17, 2));
            float least = 1;
            yield return Film("reach-four", 4 * Fps - 2, n =>
            {
                if (n == 45) Assert.IsTrue(Rules.SwapGems(FxCapture.Game.Game, 3, 8), "the swap");
                if (n > 45) least = Mathf.Min(least, Fx.ReachShown(15, 16));
            });
            Assert.AreEqual(0, least, "the arcs go while the board moves");
        }

        /// <summary>A finger holds one gem of a pair toward a gem beside it: the arc stays, thins as the gem is pulled away, and comes back.</summary>
        [UnityTest, Timeout(600000)] public IEnumerator Held()
        {
            yield return Lay((3, 1), (8, 2), (11, 1), (12, 1));
            yield return Film("reach-held", 2 * Fps, n => { if (n == 20) Fx.Aim(8, 7, false, null); if (n == 40) Fx.AimEnd(); });
            Assert.AreEqual(1, Fx.ReachShown(3, 8), "a held gem does not end the link");
            Fx.DropReach(3, 8); Assert.AreEqual(0, Fx.ReachShown(3, 8)); yield return FxCapture.Frames(30);
            Assert.AreEqual(0, Fx.ReachShown(3, 8), "a dropped link stays away while the board rests"); Assert.AreEqual(1, Fx.ReachShown(11, 12));
        }

        /// <summary>Reduced motion: a still, fainter arc and no lean.</summary>
        [UnityTest, Timeout(600000)] public IEnumerator Calm()
        {
            SettingsStore.I.SetBool(HeroesSettings.ReducedMotion, true);
            yield return Lay((3, 1), (8, 2), (15, 1), (16, 1), (17, 2));
            yield return Film("reach-calm", 45);
            Assert.AreEqual(Vector2.zero, Fx.Offset(3)); Assert.AreEqual(Vector2.zero, Fx.Offset(16));
        }
    }
}
