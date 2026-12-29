using System.Collections;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>The Cinder Swarm loose over the board as moving pictures: 30 frames a second into _run/clips/lure_*/. Every swap is a real one, played by the rules.</summary>
    [Category("Lure")]
    public class LureClips
    {
        static readonly int[] Team = { 1, 1, 1, 1, 1 };
        const string Full = "heropieces,hpstart,elements,teamup,break,pieces,fusion,combo,lure";
        static HeroesGame Hg => FxCapture.Game;
        static Game G => Hg.Game;
        static LureFx Fx => Hg.Director.Lure;

        [TearDown]
        public void Cleanup() { CutsceneDirector.FastOverride = null; if (Hg != null && Hg.Director != null) Hg.Director.S.feel.reducedMotion = false; SettingsStore.ClearSavedPlayerSettings(); Time.captureFramerate = 60; }

        static IEnumerator Begin(int seed, bool fast = false, bool calm = false, string more = "")
        {
            yield return FxCapture.Load(seed, 3, Full + more, Team); CutsceneDirector.FastOverride = fast; G.boss.Hp = G.boss.Max = 1e7; G.boss.Timer = 9; Hg.Director.S.feel.reducedMotion = calm;
            foreach (var h in G.team) h.Charge = 0;
            for (int i = 0; i < 900 && !Rules.CanSwap(G); i++) yield return null;
            Assert.IsTrue(Rules.CanSwap(G)); yield return FxCapture.Frames(30); Time.captureFramerate = 30;
        }

        /// <summary>Wildfire charges with the swarm here, as Rules.LandSwarm leaves it.</summary>
        static void Loose(int at, int well, params int[] fires)
        {
            var b = G.boss; b.Kind = "mega"; b.Alt = null; b.Frost = null; b.Broken = false; b.Timer = 4; b.Target = -1; b.Marks = null; b.Swarm = at; b.Well = well; b.Fires = new List<int>(fires); b.MegaNeed = Data.LureSteps; b.Mdmg = 0;
            Hg.Director.Play(new GameEvent("swarm").Add("op", "land").Add("at", at).Add("well", well));
        }

        /// <summary>A swap that plays now without a cast, best by this score; false when none scores above 0.</summary>
        static bool Best(System.Func<int, int, float> score, out int a, out int b)
        {
            a = b = -1; float top = 0;
            for (int j = 0; j < 25; j++) foreach (int d in new[] { 1, 5 })
            {
                if (j + d >= 25 || d == 1 && j % 5 == 4) continue; float s = score(j, j + d); if (s <= top) continue;
                var c = GameCopy.Of(G); if (!Rules.SwapGems(c, j, j + d)) continue; top = s; a = j; b = j + d;
            }
            return a >= 0;
        }

        static int filmed;
        static IEnumerator Film(string clip, int frames) { for (int i = 0; i < frames; i++) { FxCapture.ClipFrame(clip, filmed++); yield return null; } }
        static IEnumerator Down() { for (int i = 0; i < 300 && Fx.At < 0; i++) yield return null; yield return FxCapture.Frames(100); Assert.GreaterOrEqual(Fx.At, 0, "it is down"); }
        static IEnumerator Settle(string clip, int most = 240) { int quiet = 0; for (int i = 0; i < most && quiet < 20; i++) { quiet = Rules.CanSwap(G) ? quiet + 1 : 0; FxCapture.ClipFrame(clip, filmed++); yield return null; } }
        static void Deal(int seed)
        {
            var r = new System.Random(seed); do for (int j = 0; j < 25; j++) { if (G.hpc[j] < 0) { G.gems[j] = r.Next(5); G.sg[j] = 0; } } while (Rules.FindGroups(G).Count > 0);
        }

        /// <summary>From the boss coming loose to the water, one real swap after another: what a player sees who follows the rule.</summary>
        static IEnumerator Whole(string clip, bool fast = false, bool calm = false)
        {
            yield return Begin(7, fast, calm); filmed = 0; int at = 6, well = 18; Loose(at, well); yield return Film(clip, 100); Assert.AreEqual(at, Fx.At); Assert.AreEqual(well, Fx.Well);
            for (int move = 0; move < 8 && !G.boss.Broken; move++)
            {
                G.boss.Timer = 4; int a = -1, b = -1; for (int seed = 1; seed < 400 && !Best((x, y) => Rules.Steps(G.boss.Swarm, well) - Rules.Steps(Rules.SwarmStep(G.boss.Swarm, x, y), well), out a, out b); seed++) Deal(seed);
                Assert.GreaterOrEqual(a, 0, "no swap that way"); yield return Film(clip, 10); int was = G.boss.Swarm, want = Rules.SwarmStep(was, a, b); var before = Fx.Middle;
                Assert.IsTrue(Rules.SwapGems(G, a, b)); yield return Film(clip, 5);
                if (!calm) Assert.Greater(Vector2.Dot(Fx.Middle - before, (HeroesFx.Cell(want) - HeroesFx.Cell(was)).normalized), 50, "it is on its way before the gems have matched");
                Debug.Log("[Lure] " + clip + ": swap " + a + "-" + b + " at frame " + (filmed - 5) + ", swarm " + was + " to " + want);
                if (want == well) break; yield return Settle(clip); Assert.AreEqual(want, Fx.At); Assert.AreEqual(G.boss.Fires.Count, Fx.Burning, "squares on fire");
            }
            Assert.IsTrue(G.boss.Broken, "it drowned"); yield return Film(clip, 110); Assert.IsFalse(Fx.Shown, "gone"); Assert.AreEqual(0, Fx.Burning, "every fire is out"); Assert.AreEqual(-1, Fx.Well);
        }

        [UnityTest] public IEnumerator FromTheBossToTheWater() { yield return Whole("lure_whole"); }
    }
}
