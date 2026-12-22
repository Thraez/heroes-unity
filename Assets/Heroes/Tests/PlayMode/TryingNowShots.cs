using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Pictures of the ideas being tried since 17 Dec, into _run/fx/try_*.png.</summary>
    [Category("Trying")]
    public class TryingNowShots
    {
        static readonly int[] Team = { 1, 1, 1, 1, 1 };   // the owner's: Vessa, Mirel, Thorne, Sola, Wren
        const string Full = "heropieces,hpstart,elements,teamup,break,pieces,fusion,combo,";

        [TearDown]
        public void Cleanup() { CutsceneDirector.FastOverride = null; SettingsStore.ClearSavedPlayerSettings(); }

        static IEnumerator Begin(string lab, int boss = 0, int seed = 7)
        {
            yield return FxCapture.Load(seed, boss, Full + lab, Team); var g = FxCapture.Game.Game; g.boss.Hp = g.boss.Max = 1e7; g.boss.Timer = 9;
            for (int i = 0; i < 600 && !Rules.CanSwap(g); i++) yield return null;
        }
        static IEnumerator Rest(Game g, int most = 900) { for (int i = 0; i < most && !(g.res == null && g.cine == null && g.queue.Count == 0); i++) yield return null; }

        [UnityTest]
        public IEnumerator CastsReadTheBoard()
        {
            yield return Begin("boardcast"); var hg = FxCapture.Game; var g = hg.Game; int put = 0;
            g.team[0].Sp = Data.FormerOf(g.team[0].Name).Sp.Clone();   // Kiln Burst: her Kiln Pressure counts blasts by itself, so the switch does nothing for it
            for (int j = 12; j < 25 && put < 3; j++) if (g.hpc[j] < 0 && g.sg[j] == 0) { g.sg[j] = 1; put++; }
            yield return FxCapture.Frames(30); FxCapture.Shot("try_cast_1_before"); Assert.Greater(Rules.CastBonus(g, g.team[0]).Add, 0.5);
            g.queue.Add(0); g.team[0].Queued = true; bool seen = false;
            for (int i = 0; i < 400; i++) { yield return null; if (!seen && g.cine == null && g.queue.Count == 0) { seen = true; yield return FxCapture.Frames(10); FxCapture.Shot("try_cast_2_after"); break; } }
            Assert.IsTrue(seen);
        }

        [UnityTest]
        public IEnumerator HeroAndBlastCombos()
        {
            for (int slot = 0; slot < 5; slot++)
            {
                yield return Begin("specialcombo"); var hg = FxCapture.Game; var g = hg.Game; int at = Rules.HeroCell(g, slot); Assert.GreaterOrEqual(at, 0);
                int b = at % 5 < 4 ? at + 1 : at - 1; int other = Rules.HeroAt(g, b) >= 0 ? (at >= 5 ? at - 5 : at + 5) : b;
                g.sg[other] = 1; g.prime[other] = true; g.res = new Res { T = 0.1, Chain = 0 }; bool fired = false;
                for (int i = 0; i < 400 && !fired; i++) { yield return null; fired = g.hpc[at] != slot; }
                Assert.IsTrue(fired, "slot " + slot); yield return FxCapture.Frames(6); FxCapture.Shot("try_combo_" + slot + "_a"); yield return FxCapture.Frames(22); FxCapture.Shot("try_combo_" + slot + "_b");
            }
        }

        [UnityTest]
        public IEnumerator ColossusRoots()
        {
            yield return Begin("roots"); var hg = FxCapture.Game; var g = hg.Game; var b = g.boss;
            b.Kind = "mega"; b.Alt = null; b.Frost = null; b.Broken = false; b.Timer = 5; b.Target = 2; Rules.MarkCounter(g); b.Marks = new List<int> { 6, 7, 11, 12 }; b.RootFrom = 12; b.RootTo = 13;
            yield return FxCapture.Frames(70); FxCapture.Shot("try_roots_1_start");
            g.pendTick = 1; yield return FxCapture.Frames(50); Assert.AreEqual(5, b.Marks.Count); FxCapture.Shot("try_roots_2_grown");
            var gone = new List<int> { 6, 7 }; b.Marks.RemoveAll(gone.Contains); b.Mdmg = 3; hg.Director.Play(new GameEvent("unmark").Add("cells", gone).Add("left", 3));
            yield return FxCapture.Frames(14); FxCapture.Shot("try_roots_3_cut");
            b.Timer = 1; yield return FxCapture.Frames(40); FxCapture.Shot("try_roots_4_last_move");
            b.Marks.Clear(); b.Mdmg = 6; b.Broken = true; g.vuln = Data.BrkMoves + 1; hg.Director.Play(new GameEvent("megabreak").Add("counter", true));
            yield return FxCapture.Frames(20); FxCapture.Shot("try_roots_5_dropped");
        }

        [UnityTest]
        public IEnumerator SpreadingEmbers()
        {
            yield return Begin("spread", 3); var hg = FxCapture.Game; var g = hg.Game; var b = g.boss;
            foreach (var h in g.team) h.Max = h.Hp = 1e6;
            b.N = 1; b.NN = 1; b.Kind = "strike"; b.Alt = null; b.Frost = null; b.Broken = false; b.Timer = 5;
            foreach (int j in new[] { 11, 13 }) if (g.hpc[j] < 0) g.piece[j] = new Piece { K = "ember", N = 0 };
            g.piece[11].Spark = 0; if (g.piece[13] != null) g.piece[13].Spark = 2;
            yield return FxCapture.Frames(60); FxCapture.Shot("try_spread_1_sparks"); Assert.Greater(Rules.Sparks(g).Count, 0);
            int was = Rules.EmberCount(g); g.pendTick = 1; yield return FxCapture.Frames(50); Assert.Greater(Rules.EmberCount(g), was); FxCapture.Shot("try_spread_2_spread");
            b.N = 3; b.Kind = "mega"; b.Timer = 3; yield return FxCapture.Frames(40); FxCapture.Shot("try_spread_3_wildfire_charging");
            for (int j = 0; j < 25; j++) if (g.piece[j] != null && g.piece[j].K == "ember") g.piece[j] = null;
            yield return FxCapture.Frames(30); FxCapture.Shot("try_spread_4_all_out");
        }

        static GameObject Cell(int j) => GameObject.Find("Cell" + j);

        [UnityTest]
        public IEnumerator LandingPreviewShowsTheBlastAMatchOfFourMakes()
        {
            yield return Begin(""); var hg = FxCapture.Game; var g = hg.Game; var S = SettingsStore.I; bool was = S.GetBool(HeroesSettings.Landing); S.SetBool(HeroesSettings.Landing, true);
            try
            {
                for (int j = 0; j < 25; j++) { g.gems[j] = (j % 5 + 2 * (j / 5)) % 5; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; g.hpc[j] = -1; }
                foreach (int j in new[] { 10, 11, 13, 17 }) g.gems[j] = 0; g.gems[12] = 3;   // 17 up into 12: four Ember gems in the middle row
                Assert.AreEqual(0, Rules.FindGroups(g).Count); yield return FxCapture.Frames(20); var w = SwapWorth.Of(g, 12, 17); Assert.IsTrue(w.Ok); Assert.AreEqual(1, w.Lands.Count(l => l.New));
                var e = new PointerEventData(EventSystem.current) { position = new Vector2(400, 400), pressPosition = new Vector2(400, 400), pointerPress = Cell(17) };
                ExecuteEvents.Execute(Cell(17), e, ExecuteEvents.pointerDownHandler); e.position += new Vector2(0, 130); ExecuteEvents.Execute(Cell(17), e, ExecuteEvents.dragHandler);
                yield return FxCapture.Frames(40); Assert.IsNotNull(hg.Held); Assert.AreEqual(2 * w.Lands.Count, hg.Director.Board.AimDrawn); FxCapture.Shot("try_land_3_new_blast");
                e.position = e.pressPosition; ExecuteEvents.Execute(Cell(17), e, ExecuteEvents.dragHandler); ExecuteEvents.Execute(Cell(17), e, ExecuteEvents.pointerUpHandler); yield return null;
            }
            finally { S.SetBool(HeroesSettings.Landing, was); }
        }

        [UnityTest]
        public IEnumerator LandingPreview()
        {
            yield return Begin("fusion"); var hg = FxCapture.Game; var g = hg.Game; var S = SettingsStore.I; bool was = S.GetBool(HeroesSettings.Landing), plate = S.GetBool(HeroesSettings.SwapWorth);
            S.SetBool(HeroesSettings.Landing, true); S.SetBool(HeroesSettings.SwapWorth, false);
            try
            {
                int bj = -1, bd = 0, top = 0;
                for (int j = 0; j < 25; j++) foreach (int d in new[] { 1, 5 }) { if (j + d >= 25 || (d == 1 && j % 5 == 4)) continue; var w = SwapWorth.Of(g, j, j + d); if (w.Ok && w.Lands.Count > top) { top = w.Lands.Count; bj = j; bd = d; } }
                Assert.Greater(top, 2); int made = g.made; yield return FxCapture.Frames(5); FxCapture.Shot("try_land_1_before");
                var e = new PointerEventData(EventSystem.current) { position = new Vector2(400, 400), pressPosition = new Vector2(400, 400), pointerPress = Cell(bj) };
                ExecuteEvents.Execute(Cell(bj), e, ExecuteEvents.pointerDownHandler); e.position += bd == 1 ? new Vector2(130, 0) : new Vector2(0, -130); ExecuteEvents.Execute(Cell(bj), e, ExecuteEvents.dragHandler);
                yield return FxCapture.Frames(40); Assert.IsNotNull(hg.Held); Assert.AreEqual(2 * top, hg.Director.Board.AimDrawn, "a square and a gem for each"); FxCapture.Shot("try_land_2_held");
                Assert.IsTrue(GameObject.Find("SwapWorth") == null, "no damage plate"); Assert.AreEqual(made, g.made);
                e.position = e.pressPosition; ExecuteEvents.Execute(Cell(bj), e, ExecuteEvents.dragHandler); yield return FxCapture.Frames(20); Assert.AreEqual(0, hg.Director.Board.AimDrawn); Assert.AreEqual(made, g.made);
                ExecuteEvents.Execute(Cell(bj), e, ExecuteEvents.pointerUpHandler); yield return null;
            }
            finally { S.SetBool(HeroesSettings.Landing, was); S.SetBool(HeroesSettings.SwapWorth, plate); }
        }

        [UnityTest]
        public IEnumerator TheBossCracksAtHalfHealthAndStaysCracked()
        {
            var S = SettingsStore.I; bool was = S.GetBool(HeroesSettings.BossBreak);
            try
            {
                for (int boss = 0; boss < 4; boss++)
                {
                    S.SetBool(HeroesSettings.BossBreak, true); yield return Begin("", boss); var hg = FxCapture.Game; var g = hg.Game; var fx = hg.Director; yield return FxCapture.Frames(60);
                    Assert.IsFalse(fx.Boss.View.Cracked);
                    g.boss.Hp = g.boss.Max * 0.49; fx.shown.SetBoss(g.boss.Hp, g.boss.Max); for (int i = 0; i < 300 && !fx.Boss.View.Cracked; i++) yield return null;
                    Assert.IsTrue(fx.Boss.View.Cracked, "boss " + boss); yield return FxCapture.Frames(10); FxCapture.Shot("try_break_" + boss + "_a");
                    yield return FxCapture.Frames(120); Assert.IsTrue(fx.Boss.View.Cracked); FxCapture.Shot("try_break_" + boss + "_b");
                }
                S.SetBool(HeroesSettings.BossBreak, false); yield return Begin("", 0); var h2 = FxCapture.Game; h2.Game.boss.Hp *= 0.4; h2.Director.shown.SetBoss(h2.Game.boss.Hp, h2.Game.boss.Max);
                yield return FxCapture.Frames(90); Assert.IsFalse(h2.Director.Boss.View.Cracked, "off");
            }
            finally { S.SetBool(HeroesSettings.BossBreak, was); }
        }

        [UnityTest]
        public IEnumerator LoudnessLadder()
        {
            var S = SettingsStore.I; bool was = S.GetBool(HeroesSettings.Ladder);
            try
            {
                foreach (bool on in new[] { false, true })
                {
                    S.SetBool(HeroesSettings.Ladder, on);
                    foreach (var (n, cells) in new[] { (3, new[] { 11, 12, 13 }), (5, new[] { 10, 11, 12, 13, 14 }) })
                    {
                        yield return Begin(""); yield return FxCapture.Frames(30);
                        FxCapture.Game.Director.Play(new GameEvent("match").Add("cells", new List<int>(cells)).Add("c", 0).Add("n", n).Add("chain", 1).Add("slot", 0).Add("sm", n == 5 ? 3 : 1).Add("alive", true));
                        yield return FxCapture.Frames(7); FxCapture.Shot("try_ladder_" + n + (on ? "_on" : "_off"));
                    }
                }
            }
            finally { S.SetBool(HeroesSettings.Ladder, was); }
        }
    }
}
