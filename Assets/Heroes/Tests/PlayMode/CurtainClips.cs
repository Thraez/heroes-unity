using System.Collections;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>The Veil Tyrant's dark curtains as moving pictures: 30 frames a second into _run/clips/dark_*/. Every swap is a real one, played by the rules.</summary>
    [Category("Curtain")]
    public class CurtainClips
    {
        static readonly int[] Team = { 1, 1, 1, 1, 1 };
        const string Full = "heropieces,hpstart,elements,teamup,break,pieces,fusion,combo,curtain";
        static HeroesGame Hg => FxCapture.Game;
        static Game G => Hg.Game;
        static DarkCurtain Dark => Hg.Director.Curtain;

        [TearDown]
        public void Cleanup() { CutsceneDirector.FastOverride = null; if (Hg != null && Hg.Director != null) Hg.Director.S.feel.reducedMotion = false; SettingsStore.ClearSavedPlayerSettings(); Time.captureFramerate = 60; }

        static IEnumerator Film(string clip, int frames, int from = 0) { for (int i = 0; i < frames; i++) { FxCapture.ClipFrame(clip, from + i); yield return null; } }

        /// <summary>The rules plan Void Verdict and its curtains on a real board.</summary>
        static IEnumerator Begin(int seed, bool fast = false, bool calm = false)
        {
            yield return FxCapture.Load(seed, 2, Full, Team); CutsceneDirector.FastOverride = fast; G.boss.Hp = G.boss.Max = 1e7; G.boss.Timer = 9; Hg.Director.S.feel.reducedMotion = calm;
            foreach (var h in G.team) h.Charge = 0;
            for (int i = 0; i < 900 && !Rules.CanSwap(G); i++) yield return null;
            Assert.IsTrue(Rules.CanSwap(G)); yield return FxCapture.Frames(30); Time.captureFramerate = 30;
            var b = G.boss; b.N = 2; b.NN = 2; b.Kind = "strike"; b.Alt = null; b.Frost = null; b.Timer = 1; b.Target = 1; G.pendTick = 1;
        }
        static IEnumerator Stand() { yield return FxCapture.Frames(150); Assert.IsTrue(Rules.CurtainsUp(G), "the rules dropped them"); Assert.AreEqual(2, Dark.Shown); G.boss.Timer = 4; for (int i = 0; i < 300 && !Rules.CanSwap(G); i++) yield return null; }

        static bool Shut(int j) => (G.boss.Curtain >> j % 5 & 1) != 0;
        static void StepOut()
        {
            int j = Enumerable.Range(0, 25).First(i => Rules.HeroAt(G, i) >= 0 && Shut(i) && (G.boss.Behind >> G.hpc[i] & 1) != 0);
            Assert.IsTrue(new[] { -1, 1 }.Any(d => j + d >= 0 && j + d < 25 && Rules.GemAdj(j, j + d) && !Shut(j + d) && Rules.SwapGems(G, j, j + d)));
        }

        [UnityTest]
        public IEnumerator Fall() { yield return Begin(7); yield return Film("dark_fall", 170); Assert.IsTrue(Rules.CurtainsUp(G)); Assert.AreEqual(2, Dark.Shown); }

        static IEnumerator AllOut(string clip, bool fast, bool calm)
        {
            yield return Begin(7, fast, calm); yield return Stand(); int f = 0, steps = 0; yield return Film(clip, 10); f = 10;
            while (!G.boss.Broken && steps++ < 5)
            {
                int was = Rules.HeroesBehind(G); StepOut(); Assert.Less(Rules.HeroesBehind(G), was); yield return Film(clip, 45, f); f += 45;
                for (int i = 0; i < 600 && !Rules.CanSwap(G); i++) yield return null;
            }
            Assert.IsTrue(G.boss.Broken); yield return Film(clip, 60, f); Assert.AreEqual(0, Dark.Shown, "the curtains are down"); for (int s = 0; s < 5; s++) Assert.AreEqual(0, Dark.Dark(s));
        }
        [UnityTest] public IEnumerator EveryHeroComesOut() { yield return AllOut("dark_out", false, false); }
        [UnityTest] public IEnumerator Fast() { yield return AllOut("dark_fast", true, false); }
        [UnityTest] public IEnumerator Calm() { yield return AllOut("dark_calm", false, true); }

        [UnityTest]
        public IEnumerator Strike()
        {
            yield return Begin(7); yield return Stand(); foreach (var h in G.team) { h.Hp = h.Max; h.Shield = 0; }
            int behind = G.boss.Behind; G.boss.Timer = 1; yield return Film("dark_strike", 12); G.pendTick = 1; yield return Film("dark_strike", 110, 12);
            Assert.AreEqual(0, Dark.Shown); for (int s = 0; s < 5; s++) Assert.AreEqual((behind >> s & 1) != 0, G.team[s].Hp < G.team[s].Max);
        }

        /// <summary>A match of five lands while he hides: he sways where he is and stays in the dark.</summary>
        [UnityTest]
        public IEnumerator HitInTheDark()
        {
            yield return Begin(7); yield return Stand(); yield return Film("dark_hit", 4); Hg.Director.Boss.View.PlainHit(5, HeroesFx.Card(1), HeroesFx.BossHome);
            yield return Film("dark_hit", 30, 4); Assert.AreEqual(2, Dark.Shown);
        }

        /// <summary>Stills on several boards: hero pieces in every colour, blasts and prisms behind the cloth.</summary>
        [UnityTest]
        public IEnumerator Boards()
        {
            foreach (int seed in new[] { 7, 12, 23 })
            {
                yield return Begin(seed); yield return Stand(); for (int j = 0; j < 25; j += 6) if (G.hpc[j] < 0) G.sg[j] = j == 12 ? 2 : 1;
                yield return FxCapture.Frames(20); FxCapture.Shot("dark_board_" + seed);
            }
        }
    }
}
