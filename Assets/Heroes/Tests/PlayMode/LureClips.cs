using System.Collections;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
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
            yield return Begin(7, fast, calm); filmed = 0; int at = 15, well = 8; Loose(at, well); yield return Film(clip, 100); Assert.AreEqual(at, Fx.At); Assert.AreEqual(well, Fx.Well);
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

        /// <summary>A match of five lands while its moths are over the board: the cloud takes it, and no second flock leaves it.</summary>
        [UnityTest]
        public IEnumerator HitWhileLoose()
        {
            filmed = 0; yield return Begin(7); Loose(15, 8, 0); yield return Down(); yield return Film("lure_hit", 4); Hg.Director.Boss.View.PlainHit(5, HeroesFx.Card(1), HeroesFx.BossHome);
            for (int i = 0; i < 30; i++) { yield return Film("lure_hit", 1); Assert.AreEqual(0, ((Heroes.Presentation.Bosses.CinderSwarm)Hg.Director.Boss.View).MothsOut); }
        }

        [UnityTest] public IEnumerator FromTheBossToTheWater() { yield return Whole("lure_whole"); }
        [UnityTest] public IEnumerator Fast() { yield return Whole("lure_fast", true); }
        [UnityTest] public IEnumerator Calm() { yield return Whole("lure_calm", false, true); }

        /// <summary>The swarm has flown over these squares, last one first in the list it stands on.</summary>
        static IEnumerator Burnt(int well, params int[] path)
        {
            Loose(path[0], well); yield return Down();
            for (int i = 1; i < path.Length; i++)
            {
                Hg.Director.Play(new GameEvent("swap").Add("a", path[i]).Add("b", path[i])); Hg.Director.Play(new GameEvent("swarm").Add("op", "fly").Add("from", path[i - 1]).Add("at", path[i]).Add("left", 1));
                G.boss.Swarm = path[i]; G.boss.Fires.Add(path[i - 1]); yield return FxCapture.Frames(30);
            }
        }

        [UnityTest]
        public IEnumerator TheRulesLetItLoose()
        {
            yield return Begin(7); var b = G.boss; b.N = 2; b.NN = 2; b.Kind = "strike"; b.Alt = null; b.Frost = null; b.Timer = 1; b.Target = 1; G.pendTick = 1; filmed = 0;
            yield return Film("lure_rise", 190); Assert.IsTrue(Rules.SwarmOut(G), "the rules planned Wildfire and let the swarm loose"); Assert.AreEqual(G.boss.Swarm, Fx.At); Assert.AreEqual(G.boss.Well, Fx.Well);
        }

        /// <summary>Not drowned: only the heroes over a burning column are hit, by fire that runs up from the board.</summary>
        [UnityTest]
        public IEnumerator WildfireLands()
        {
            yield return Begin(7); foreach (var h in G.team) { h.Hp = h.Max; h.Shield = 0; } yield return Burnt(4, 21, 16, 17, 18); Assert.AreEqual(3, Fx.Burning);
            G.boss.Timer = 1; filmed = 0; yield return Film("lure_lands", 12); G.pendTick = 1; yield return Film("lure_lands", 120);
            for (int s = 0; s < 5; s++) if (s >= 1 && s <= 3) Assert.Less(G.team[s].Hp, G.team[s].Max, "burnt " + s); else Assert.AreEqual(G.team[s].Max, G.team[s].Hp, "spared " + s);
            Assert.IsFalse(Fx.Shown); Assert.AreEqual(0, Fx.Burning); Assert.AreEqual(-1, Fx.Well);
        }

        /// <summary>A held swap: it leans that way and an arrow shows its next square, and it goes back when the finger does.</summary>
        [UnityTest]
        public IEnumerator ItLeansToAHeldSwap()
        {
            yield return Begin(7); SettingsStore.I.SetBool(HeroesSettings.Landing, true); Loose(15, 8); yield return Down(); int a = -1, b = -1; for (int seed = 1; seed < 400 && !Best((x, y) => 3 - Rules.Steps(Rules.SwarmStep(15, x, y), 8), out a, out b); seed++) Deal(seed);
            var cell = Hg.CellRect(a).parent.gameObject; var e = new PointerEventData(EventSystem.current) { pointerId = 0, button = PointerEventData.InputButton.Left, position = new Vector2(500, 500), pressPosition = new Vector2(500, 500) };
            filmed = 0; ExecuteEvents.Execute(cell, e, ExecuteEvents.pointerDownHandler); e.position += b - a == 1 ? new Vector2(150, 0) : new Vector2(0, -150); ExecuteEvents.Execute(cell, e, ExecuteEvents.dragHandler);
            yield return Film("lure_hold", 30); Assert.IsTrue(Hg.HeldSwap(out _, out _)); Assert.AreEqual(15, Fx.At, "it has not flown yet"); Assert.Greater(Vector2.Dot(Fx.LeanBy, (HeroesFx.Cell(Rules.SwarmStep(15, a, b)) - HeroesFx.Cell(15)).normalized), 40, "it leans");
            e.position = e.pressPosition; ExecuteEvents.Execute(cell, e, ExecuteEvents.dragHandler); yield return Film("lure_hold", 20); Assert.Less(Fx.LeanBy.magnitude, 1, "it goes back"); ExecuteEvents.Execute(cell, e, ExecuteEvents.pointerUpHandler);
        }

        /// <summary>A swap that lands before the swarm is down, and one right where it is: it comes down at once, and it stays.</summary>
        [UnityTest]
        public IEnumerator ASwapBeforeItIsDown()
        {
            yield return Begin(7); int a = -1, b = -1; for (int seed = 1; seed < 400 && !Best((x, y) => 3 - Rules.Steps(Rules.SwarmStep(15, x, y), 8), out a, out b); seed++) Deal(seed);
            Loose(15, 8); yield return null; int want = Rules.SwarmStep(15, a, b); Assert.IsTrue(Rules.SwapGems(G, a, b)); yield return FxCapture.Frames(20); Assert.AreEqual(want, Fx.At); Assert.AreEqual(8, Fx.Well); Assert.AreEqual(1, Fx.Burning);
            for (int i = 0; i < 300 && !Rules.CanSwap(G); i++) yield return null;
            int at = G.boss.Swarm; Hg.Director.Play(new GameEvent("swarm").Add("op", "stay").Add("from", at).Add("at", at).Add("left", 2)); yield return FxCapture.Frames(20); Assert.AreEqual(at, Fx.At); Assert.AreEqual(1, Fx.Burning);
            // the fight lets go of it: everything goes out by itself
            G.boss.Kind = "strike"; G.boss.Swarm = G.boss.Well = -1; G.boss.Fires = null; yield return FxCapture.Frames(60); Assert.IsFalse(Fx.Shown); Assert.AreEqual(0, Fx.Burning); Assert.AreEqual(-1, Fx.Well);
        }

        /// <summary>A still of a full board: hero pieces, frozen gems and specials under the swarm, in fire and in the water, every gem colour once in each.</summary>
        [UnityTest]
        public IEnumerator BesideEverything()
        {
            for (int c = 0; c < 5; c++)
            {
                yield return Begin(7); if (c == 1) foreach (int j in new[] { 10, 11, 13, 7 }) if (G.hpc[j] < 0) G.ice[j] = 9;
                if (c == 2) foreach (int j in new[] { 10, 11, 13, 7 }) if (G.hpc[j] < 0) G.sg[j] = 1;
                yield return Burnt(7, 10, 16, 11, 12, 13); foreach (int j in new[] { 10, 16, 11, 12, 13, 7 }) if (G.hpc[j] < 0) G.gems[j] = (c + j) % 5;
                yield return FxCapture.Frames(40); FxCapture.Shot("lure_beside_" + c);
            }
        }
    }
}
