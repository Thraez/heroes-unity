using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>The Rime Warden's ice wall as moving pictures: 30 frames a second into _run/clips/ice_*/. Every swap is a real one, played by the rules.</summary>
    [Category("IceWall")]
    public class IceWallClips
    {
        static readonly int[] Team = { 1, 1, 1, 1, 1 };
        const string Full = "heropieces,hpstart,elements,teamup,break,pieces,fusion,combo,icewall";
        static HeroesGame Hg => FxCapture.Game;
        static Game G => Hg.Game;
        static IceWall Wall => Hg.Director.Wall;

        [TearDown]
        public void Cleanup() { CutsceneDirector.FastOverride = null; if (Hg != null && Hg.Director != null) Hg.Director.S.feel.reducedMotion = false; SettingsStore.ClearSavedPlayerSettings(); Time.captureFramerate = 60; }

        static IEnumerator Begin(int seed, bool fast = false, bool calm = false, string more = "")
        {
            yield return FxCapture.Load(seed, 1, Full + more, Team); CutsceneDirector.FastOverride = fast; G.boss.Hp = G.boss.Max = 1e7; G.boss.Timer = 9; Hg.Director.S.feel.reducedMotion = calm;
            foreach (var h in G.team) h.Charge = 0;
            for (int i = 0; i < 900 && !Rules.CanSwap(G); i++) yield return null;
            Assert.IsTrue(Rules.CanSwap(G)); yield return FxCapture.Frames(30); Time.captureFramerate = 30;
        }

        /// <summary>Whiteout charges with a wall on this line, as Rules.RaiseWall leaves it.</summary>
        static void Raise(int line, int layers = 3)
        {
            var b = G.boss; b.Kind = "mega"; b.Alt = null; b.Frost = null; b.Broken = false; b.Timer = 4; b.Target = 2; b.Marks = null; b.Wall = line; b.MegaNeed = 3; b.Mdmg = 3 - layers;
            Hg.Director.Play(new GameEvent("wall").Add("op", "rise").Add("line", line).Add("n", 3));
        }

        static bool Across(int line, int a, int b) => Rules.Across(line, a, b);

        /// <summary>A swap whose chain has exactly this many links. When the board has none, its plain gems are dealt again. The wall may be moved to a line of the same kind.</summary>
        static bool Find(bool upright, bool across, int links, out int line, out int a, out int b, int most = 4000, bool must = true)
        {
            var r = new System.Random(5);
            for (int tries = 0; tries < most; tries++)
            {
                for (int l = 0; l < 4; l++)
                {
                    line = upright ? 1 + (l + 1) % 4 % 3 : 4 + (l + 1) % 4;
                    for (int j = 0; j < 25; j++) foreach (int d in new[] { 1, 5 })
                    {
                        if (j + d >= 25 || d == 1 && j % 5 == 4 || Across(line, j, j + d) != across) continue;
                        var c = GameCopy.Of(G); c.boss.Kind = "mega"; c.boss.Broken = false; c.boss.Timer = 4; c.boss.Marks = null; c.boss.Wall = line; c.boss.MegaNeed = 3; c.boss.Mdmg = 0;
                        if (!Rules.SwapGems(c, j, j + d)) continue; int n = 0; bool cast = false;
                        for (int i = 0; i < 3000 && c.res != null; i++) { n = c.res.Chain; Rules.Step(c, 1 / 60.0); cast |= c.cine != null || c.queue.Count > 0; }
                        if (n == links && !cast) { a = j; b = j + d; return true; }
                    }
                }
                do for (int j = 0; j < 25; j++) { if (G.hpc[j] < 0) { G.gems[j] = r.Next(5); G.sg[j] = 0; } } while (Rules.FindGroups(G).Count > 0);
            }
            line = a = b = -1; if (must) Assert.Fail("no such swap"); return false;
        }

        static IEnumerator Film(string clip, int frames, int from = 0) { for (int i = 0; i < frames; i++) { FxCapture.ClipFrame(clip, from + i); yield return null; } }
        static IEnumerator Stand() { for (int i = 0; i < 200 && Wall.Shown == 0; i++) yield return null; yield return FxCapture.Frames(100); Assert.Greater(Wall.Shown, 0, "it stands"); }

        [UnityTest]
        public IEnumerator Rise()
        {
            yield return Begin(7); var b = G.boss; b.N = 2; b.NN = 2; b.Kind = "strike"; b.Alt = null; b.Frost = null; b.Timer = 1; b.Target = 1; G.pendTick = 1;
            yield return Film("ice_rise", 170); Assert.IsTrue(Rules.WallUp(G), "the rules planned Whiteout and its wall"); Assert.AreEqual(3, Wall.Shown);
        }

        static IEnumerator Swap(string clip, bool upright, bool across, int links, bool fast = false, bool calm = false, int frames = 130)
        {
            yield return Begin(7, fast, calm); Find(upright, across, links, out int line, out int a, out int b); yield return FxCapture.Frames(20); Raise(line); yield return Stand();
            yield return Film(clip, 12); Assert.IsTrue(Rules.SwapGems(G, a, b)); float lit = 0;
            for (int i = 0; i < frames; i++) { FxCapture.ClipFrame(clip, 12 + i); if (G.res != null) lit = Mathf.Max(lit, Wall.Light); yield return null; }
            int left = across ? Mathf.Max(0, 3 - links) : 3; Assert.AreEqual(left, Wall.Shown, "layers in the picture"); Assert.AreEqual(left == 0, G.boss.Broken || !Rules.WallUp(G));
            if (across) Assert.Greater(lit, 0.6f, "lit while it runs"); else Assert.Less(lit, 0.3f, "dark");
            if (left == 0) Assert.IsTrue(Wall.InOneChain);
        }

        [UnityTest] public IEnumerator OneLayer() { yield return Swap("ice_one_layer", false, true, 1); }
        [UnityTest] public IEnumerator OneLayerUpright() { yield return Swap("ice_one_layer_upright", true, true, 1); }
        [UnityTest] public IEnumerator ThreeLayersInOneChain() { yield return Swap("ice_three_in_one", true, true, 3, frames: 200); }
        [UnityTest] public IEnumerator ASwapThatDoesNotCount() { yield return Swap("ice_not_across", false, false, 2, frames: 150); }
        [UnityTest] public IEnumerator Fast() { yield return Swap("ice_fast", false, true, 3, true, frames: 170); }
        [UnityTest] public IEnumerator Calm() { yield return Swap("ice_calm", false, true, 3, false, true, 180); }

        /// <summary>Lab 'quickchain': a chain of seven or more from a swap across. Every layer is its own beat.</summary>
        [UnityTest]
        public IEnumerator InAQuickChain()
        {
            yield return Begin(7, more: ",quickchain"); int line = -1, a = -1, b = -1; for (int n = 7; n < 10 && a < 0; n++) if (!Find(true, true, n, out line, out a, out b, 1500, false)) a = -1;
            Assert.GreaterOrEqual(a, 0, "no long chain"); yield return FxCapture.Frames(20); Raise(line); yield return Stand();
            yield return Film("ice_quickchain", 12); Assert.IsTrue(Rules.SwapGems(G, a, b)); var at = new List<int>(); int was = Wall.Shown, f = 0, quiet = 0, links = 0;
            for (; f < 240 && quiet < 45; f++) { FxCapture.ClipFrame("ice_quickchain", 12 + f); if (G.res == null) quiet++; else links = G.res.Chain; yield return null; if (Wall.Shown != was) { Assert.AreEqual(was - 1, Wall.Shown, "one layer at a time"); was = Wall.Shown; at.Add(f); } }
            Debug.Log("[Ice] quickchain: " + links + " links, layers at frames " + string.Join(", ", at)); Assert.AreEqual(3, at.Count); Assert.GreaterOrEqual(Mathf.Min(at[1] - at[0], at[2] - at[1]), 8, "a quarter of a second each");
        }

        /// <summary>Lab 'fuselink': two blasts fused across the wall. The layer waits for the burst, not for the rules.</summary>
        [UnityTest]
        public IEnumerator AFusionAcrossIt()
        {
            yield return Begin(7, more: ",fuselink"); for (int j = 0; j < 25; j++) { G.hpc[j] = -1; G.gems[j] = (j / 5 * 2 + j % 5) % 5; G.sg[j] = 0; G.ice[j] = 0; G.piece[j] = null; } G.sg[11] = G.sg[12] = 1;
            yield return FxCapture.Frames(20); Raise(1); yield return Stand();
            yield return Film("ice_fuselink", 12); Assert.IsTrue(Rules.SwapGems(G, 11, 12)); int gone = -1, crack = -1, burst = -1; float lit = 0; System.Action<GameEvent> on = e => { if (e.T == "blast" && burst < 0) burst = gone; }; Hg.Seen += on;
            for (int i = 0; i < 130; i++) { gone = i; FxCapture.ClipFrame("ice_fuselink", 12 + i); yield return null; if (crack < 0) { lit = Mathf.Max(lit, Wall.Light); if (Wall.Shown < 3) crack = i; } }
            Hg.Seen -= on; Debug.Log("[Ice] fuselink: burst at frame " + burst + ", first layer at frame " + crack + ", " + Wall.Shown + " layers left"); Assert.Greater(crack, 5, "after the gather"); Assert.LessOrEqual(Mathf.Abs(crack - burst), 1, "with the burst"); Assert.Greater(lit, 0.6f);
        }

        [UnityTest]
        public IEnumerator BurstsOverItsTarget()
        {
            yield return Begin(7); foreach (var h in G.team) h.Shield = 0; Raise(5); yield return Stand();
            var b = G.boss; b.Timer = 1; yield return Film("ice_burst", 12); G.pendTick = 1; yield return Film("ice_burst", 130, 12);
            Assert.AreEqual(0, Wall.Shown); Assert.LessOrEqual(G.team[2].Hp, 0, "three layers fell the target");
        }

        /// <summary>Stills of every state on a full board: hero pieces, frozen gems, specials and boss pieces beside the ice.</summary>
        [UnityTest]
        public IEnumerator BesideEverything()
        {
            foreach (bool up in new[] { false, true })
                for (int layers = 3; layers >= 1; layers--)
                {
                    yield return Begin(7); foreach (int j in new[] { 6, 11, 13, 17 }) if (G.hpc[j] < 0) G.ice[j] = 9;
                    foreach (int j in new[] { 7, 12, 16 }) if (G.hpc[j] < 0) G.sg[j] = 1;
                    Raise(up ? 1 : 5); yield return Stand();
                    for (int l = 2; l >= layers; l--) { G.boss.Mdmg = 3 - l; Hg.Director.Play(new GameEvent("wall").Add("op", "crack").Add("line", G.boss.Wall).Add("n", l)); yield return FxCapture.Frames(60); }
                    Assert.AreEqual(layers, Wall.Shown); FxCapture.Shot("ice_" + (up ? "upright" : "flat") + "_" + layers);
                }
        }
    }
}
