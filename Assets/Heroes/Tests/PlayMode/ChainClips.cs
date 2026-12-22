using System;
using System.Collections;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>The same long chain with "Long chains speed up" off and on, 30 fps, into _run/clips/chain-off and chain-on.</summary>
    [Explicit("writes pictures; run with -testCategory Clips"), Category("Clips")]
    public class ChainClips
    {
        const string Lab0 = "fusion,combo,elements";
        const int Fps = 30;
        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; }

        static GameOptions Fight(int seed) => new GameOptions { Seed = seed, Boss = 0, Mode = "moves", Lab = Lab.Parse(Lab0), Team = new[] { TeamPick.Of(1), TeamPick.Of(1), TeamPick.Of(1), TeamPick.Of(1), TeamPick.Of(1) } };

        /// <summary>A fight whose first swap gives a chain of 10 links or a few more, with no cast in it.</summary>
        static (int seed, int a, int b) Find()
        {
            for (int seed = 1; seed < 6000; seed++)
            {
                var g = Rules.NewGame(Fight(seed));
                for (int j = 0; j < 25; j++) for (int d = 0; d < 2; d++)
                {
                    int b = d == 0 ? j + 1 : j + 5; if (b >= 25 || d == 0 && b % 5 == 0) continue;
                    var c = GameCopy.Of(g); if (!Rules.SwapGems(c, j, b)) continue;
                    bool cast = false; for (int i = 0; i < 3000 && c.res != null && !c.over; i++) { Rules.Step(c, 1.0 / 60); cast |= c.cine != null || c.queue.Count > 0; if (cast) break; }
                    if (!cast && c.links >= 9 && c.links <= 12) return (seed, j, b);
                }
            }
            return (0, 0, 0);
        }

        static IEnumerator Film(bool on)
        {
            var f = Find(); Assert.Greater(f.seed, 0, "no long chain without a cast in the first swap");
            yield return FxCapture.Load(seed: f.seed, boss: 0, lab: Lab0 + (on ? ",quickchain" : ""), team: new[] { 1, 1, 1, 1, 1 });
            Time.captureFramerate = Fps; yield return FxCapture.Frames(20);
            var g = FxCapture.Game.Game; Assert.IsTrue(FxCapture.Game.TrySwap(f.a, f.b), "swap refused"); double from = g.t; double took = 0;
            int n = 0, quiet = 0; string clip = on ? "chain-on" : "chain-off";
            while (n < 6 * Fps && quiet < 20) { FxCapture.ClipFrame(clip, n++); if (g.res == null) { if (took == 0) took = g.t - from; quiet++; } yield return null; }
            Debug.Log("[Chain] " + clip + ": " + g.maxChain + " links in " + took.ToString("0.00") + " s, " + n + " frames");
            Assert.GreaterOrEqual(g.maxChain, 9);
        }

        [UnityTest, Timeout(600000)] public IEnumerator Off() { yield return Film(false); }
        [UnityTest, Timeout(600000)] public IEnumerator On() { yield return Film(true); }
    }
}
