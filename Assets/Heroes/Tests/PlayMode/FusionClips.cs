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
    /// Films of Lab 'fuselink' (FusionFx): each fusion through a real swap, 30 fps, every frame in _run/clips/fuse-*. The log
    /// says in which frame the swap, the blast and the fall reached the screen. Run with -testCategory Clips or a filter.
    /// </summary>
    [Explicit("writes pictures; run with -testFilter FusionClips"), Category("Clips")]
    public class FusionClips
    {
        const int Fps = 30, SwapFrame = 3;
        const string Labs = "heropieces,hpstart,elements,teamup,break,pieces,fusion,combo";

        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; }

        static IEnumerator Film(string clip, int a, int b, int sa, int sb, bool on = true, bool fast = false, bool calm = false, int frames = 50, Action<Game> also = null, bool full = false, bool left = false)
        {
            var store = SettingsStore.I; bool fastWas = store.GetBool(HeroesSettings.FastFx);
            using var looks = new HitFeelPlay.Looks(null, false, calm);
            store.SetBool(HeroesSettings.FastFx, fast);
            HeroesGame hg = null; Action<GameEvent> see = null;
            try
            {
                yield return FxCapture.Load(seed: 11, boss: 0, lab: Labs + (on ? ",fuselink" : "") + (left ? ",fuseleft" : ""), team: new[] { 1, 1, 1, 1, 1 });
                Time.captureFramerate = Fps; CutsceneDirector.FastOverride = !full; UnityEngine.Random.InitState(5);
                hg = FxCapture.Game; yield return FxCapture.Frames(30);
                var g = hg.Game;
                for (int j = 0; j < 25; j++) { g.gems[j] = (j / 5 * 2 + j % 5) % 5; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; if (left) g.hpc[j] = -1; }   // no hero pieces: Vessa's leaves a blast of her own
                g.sg[a] = sa; g.sg[b] = sb; also?.Invoke(g);
                yield return FxCapture.Frames(2);
                int n = 0, blastAt = -1, fallAt = -1, castAt = -1; string log = "";
                see = e =>
                {
                    if (e.T == "blast" && blastAt < 0) blastAt = n; if (e.T == "fall" && fallAt < 0) fallAt = n; if (e.T == "cine" && castAt < 0) castAt = n;
                    if (e.T == "swap" || e.T == "fusion" || e.T == "blast" || e.T == "fall" || e.T == "cine" || e.T == "hit" || e.T == "nextboss" || e.T == "over") log += " " + e.T + "@" + n;
                };
                hg.Seen += see; int fell = -1;
                for (; n < frames; n++)
                {
                    if (n == SwapFrame) Assert.IsTrue(hg.TrySwap(a, b), clip + ": the swap was refused");
                    FxCapture.ClipFrame(clip, n);
                    if (fell < 0 && n > SwapFrame && g.res != null && g.res.Chain > 1) { fell = n; log += " link2@" + n; }
                    yield return null;
                }
                Debug.Log("[Clip] " + clip + ":" + log);
                if (on) { Assert.Greater(blastAt, SwapFrame + (fast ? 4 : 9), clip + ": the blast waits for the burst"); if (!g.over) Assert.GreaterOrEqual(fallAt, blastAt, clip); }
                Assert.IsFalse(hg.Director.Fuse.Playing, clip + ": the scene ends by itself");
            }
            finally { if (hg != null) hg.Seen -= see; store.SetBool(HeroesSettings.FastFx, fastWas); }
        }

        static void NearlyFull(Game g) { foreach (var h in g.team) h.Charge = h.Need - 0.5; }

        [UnityTest, Timeout(600000)] public IEnumerator Cross() { yield return Film("fuse-cross", 11, 12, 1, 1); }
        [UnityTest, Timeout(600000)] public IEnumerator CrossOff() { yield return Film("fuse-cross-off", 11, 12, 1, 1, on: false); }
        [UnityTest, Timeout(600000)] public IEnumerator CrossFast() { yield return Film("fuse-cross-fast", 11, 12, 1, 1, fast: true); }
        [UnityTest, Timeout(600000)] public IEnumerator CrossCalm() { yield return Film("fuse-cross-calm", 11, 12, 1, 1, calm: true); }
        [UnityTest, Timeout(600000)] public IEnumerator CrossCorner() { yield return Film("fuse-cross-corner", 3, 4, 1, 1); }
        [UnityTest, Timeout(600000)] public IEnumerator CrossLeft() { yield return Film("fuse-left", 11, 12, 1, 1, left: true); }
        [UnityTest, Timeout(600000)] public IEnumerator CrossLeftPlain() { yield return Film("fuse-left-plain", 11, 12, 1, 1, on: false, left: true); }
        [UnityTest, Timeout(600000)] public IEnumerator CrossLeftFast() { yield return Film("fuse-left-fast", 11, 12, 1, 1, fast: true, left: true); }
        [UnityTest, Timeout(600000)] public IEnumerator CrossLeftCalm() { yield return Film("fuse-left-calm", 11, 12, 1, 1, calm: true, left: true); }
        [UnityTest, Timeout(600000)] public IEnumerator CrossLeftCorner() { yield return Film("fuse-left-corner", 3, 4, 1, 1, left: true); }
        [UnityTest, Timeout(600000)] public IEnumerator Rain() { yield return Film("fuse-rain", 11, 16, 1, 2, frames: 90); }
        [UnityTest, Timeout(600000)] public IEnumerator Wave() { yield return Film("fuse-wave", 12, 17, 2, 2); }
        [UnityTest, Timeout(600000)] public IEnumerator WaveCastFull() { yield return Film("fuse-wave-cast", 12, 17, 2, 2, frames: 120, also: NearlyFull, full: true); }
        [UnityTest, Timeout(600000)] public IEnumerator CrossKill() { yield return Film("fuse-cross-kill", 11, 12, 1, 1, frames: 90, also: g => g.boss.Hp = 1); }
    }
}
