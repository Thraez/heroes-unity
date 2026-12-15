using System.Reflection;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.VFX;
using NUnit.Framework;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    /// <summary>Fixes from the 15 Dec bug hunt that the rules and effects code can show without a scene.</summary>
    public class HuntEffectsTests
    {
        static Game NewGame() => Rules.NewGame(new GameOptions { Seed = 7, Team = TeamPick.Picks(new[] { 1, 1, 1, 1, 1 }), Boss = 0, Contracts = new string[0], Level = 1, Rank = 0, Mode = "moves" });

        // heroes.html drains the white lag bar over 250 ms. The boss formula once multiplied by 0.25 right after dividing by
        // it, which made it a full second.
        [Test]
        public void LagBarsCloseInAQuarterSecond()
        {
            var g = NewGame(); var s = new Shown(); s.Snap(g);
            double max = s.bossMax;
            s.SetBoss(max * 0.5, max);              // the boss drops to half; the ghost holds 0.3 s, then drains
            s.DrainGhosts(0.31f);                   // the hold runs out
            for (int i = 0; i < 16; i++) s.DrainGhosts(1f / 60f);   // 0.267 s more
            Assert.AreEqual(s.bossHp, s.bossGhost, 1e-6, "boss ghost still above the bar after 0.27 s");
            s.SetHero(0, s.max[0] * 0.5, s.max[0], 0);
            s.DrainGhosts(0.31f);
            for (int i = 0; i < 16; i++) s.DrainGhosts(1f / 60f);
            Assert.AreEqual(s.hp[0], s.ghost[0], 1e-6, "hero ghost still above the bar after 0.27 s");
        }

        // A new fight must not inherit a hold from the last one: the first hit's ghost would wait out the old timer.
        [Test]
        public void SnapClearsGhostHolds()
        {
            var g = NewGame(); var s = new Shown(); s.Snap(g);
            s.SetBoss(s.bossMax * 0.5, s.bossMax); s.SetHero(1, s.max[1] * 0.5, s.max[1], 0);   // both start a 0.3 s hold
            s.Snap(g);                                                                           // restart
            s.SetBoss(s.bossMax, s.bossMax);
            s.bossGhost = s.bossMax;
            s.bossHp = s.bossMax * 0.5; s.ghost[1] = s.max[1]; s.hp[1] = s.max[1] * 0.5;         // lower the bars without a new hit
            s.DrainGhosts(0.1f);
            Assert.Less(s.bossGhost, s.bossMax, "the boss ghost still waits on the old hold");
            Assert.Less(s.ghost[1], s.max[1], "the hero ghost still waits on the old hold");
        }

        // The running damage total must start from nothing in a new fight, hit count and timer included.
        [Test]
        public void DamageNumbersResetClearsTheTotal()
        {
            var n = new DamageNumbers(null);
            var t = typeof(DamageNumbers);
            const BindingFlags f = BindingFlags.NonPublic | BindingFlags.Instance;
            t.GetField("totalSum", f).SetValue(n, 123.0);
            t.GetField("totalHits", f).SetValue(n, 5);
            t.GetField("totalLast", f).SetValue(n, 99f);
            t.GetField("totalPop", f).SetValue(n, 0.2f);
            n.Reset();
            Assert.AreEqual(0.0, (double)t.GetField("totalSum", f).GetValue(n));
            Assert.AreEqual(0, (int)t.GetField("totalHits", f).GetValue(n), "a hit count left over makes the first hit show a total");
            Assert.AreEqual(0f, (float)t.GetField("totalPop", f).GetValue(n));
            Assert.Less((float)t.GetField("totalLast", f).GetValue(n), 0f);
        }

        // A painted effect texture that is not in Resources/VFX must leave every effect on its drawn shape: no sprite,
        // no texture, no throw, and a particle recipe that keeps its own shape and colours.
        [Test]
        public void MissingPaintedTextureFallsBackToTheDrawnShape()
        {
            const string none = "no-such-painting";
            FxArt.ClearCache();
            try
            {
                foreach (var name in new[] { none, null, "" })
                {
                    Assert.IsNull(FxArt.Get(name), "Get");
                    Assert.IsNull(FxArt.Get(name, -3), "Get with a negative cell");
                    Assert.IsNull(FxArt.Tex(name), "Tex");
                    Assert.IsNull(FxArt.Pick(name, 2), "Pick");
                    Assert.IsFalse(FxArt.Has(name), "Has");
                    Assert.IsFalse(FxArt.Usable(name), "Usable");
                    Assert.IsFalse(FxArt.Weak(name)); Assert.IsFalse(FxArt.Additive(name)); Assert.IsFalse(FxArt.Tintable(name));
                    Assert.AreEqual(1, FxArt.Cells(name));
                    Assert.AreEqual(1f, FxArt.Aspect(name));
                }
                Assert.IsNull(FxArt.Get(none), "the second ask reads the cached miss");

                // Or hands back the drawn shape and says so
                var drawn = FxArt.Or(none, 1, FxShape.Shard, out bool painted);
                Assert.IsFalse(painted);
                Assert.AreSame(FxTex.Get(FxShape.Shard), drawn);

                // the four held back pieces fall back too, whether or not their files are in the project
                foreach (var weak in new[] { "fx-crack", "veil-ribbon", "fx-spark", "rime-sleet" })
                {
                    Assert.IsTrue(FxArt.Weak(weak), weak);
                    Assert.IsFalse(FxArt.Usable(weak), weak);
                    Assert.IsNull(FxArt.Pick(weak), weak);
                    Assert.AreSame(FxTex.Get(FxShape.Spark), FxArt.Or(weak, 0, FxShape.Spark, out bool p2), weak);
                    Assert.IsFalse(p2, weak);
                }

                // a particle recipe asked for a missing or held back sheet is left as it was
                foreach (var name in new[] { none, null, "fx-spark" })
                {
                    var b = Fx.Shards(Color.red, Color.blue); float size = b.sizeMax, bright = b.intensity;
                    Assert.AreSame(b, b.Art(name, 9f, 3f, 2));
                    Assert.IsNull(b.art); Assert.AreEqual(-1, b.artCell);
                    Assert.AreEqual(FxShape.Shard, b.shape); Assert.AreEqual(Color.red, b.core);
                    Assert.AreEqual(size, b.sizeMax); Assert.AreEqual(bright, b.intensity);
                }
                // and one that names a missing sheet directly draws with no sheet
                var direct = new FxBurst { art = none, artCell = 2 };
                Assert.IsNull(Fx.ArtSheet(direct, out int cells, out float f0, out float f1));
                Assert.AreEqual(1, cells); Assert.AreEqual(0f, f0); Assert.AreEqual(0f, f1);
                Assert.IsNull(Fx.ArtSheet(null, out cells, out f0, out f1));
            }
            finally { FxArt.ClearCache(); }
        }

        // Sheet cells: a random cell covers the whole row and never reads past the last cell; a pinned cell sits in
        // the middle of its own cell and wraps when it is past the end.
        [Test]
        public void SheetFrameRangePicksOneCell()
        {
            Fx.FrameRange(4, -1, out float a, out float b);
            Assert.AreEqual(0f, a); Assert.Less(b, 1f); Assert.AreEqual(3, Mathf.FloorToInt(b * 4));
            for (int cell = 0; cell < 9; cell++)
            {
                Fx.FrameRange(4, cell, out a, out b);
                Assert.AreEqual(a, b);
                Assert.AreEqual(cell % 4, Mathf.FloorToInt(a * 4));
            }
            Fx.FrameRange(0, 0, out a, out b);   // a bad cell count is read as one cell
            Assert.AreEqual(0.5f, a);
        }

        // Wren's thread (Banish): gems by column and then from the top, each reached no earlier than the one before, all
        // between the throw and the boss, and every gem of a column after the shadow got there.
        [Test]
        public void WrensThreadRunsLeftToRightWithTheShadow()
        {
            var u = ScriptableObject.CreateInstance<ShatterTuning>();
            try
            {
                CollectionAssert.AreEqual(new[] { 5, 20, 1, 12, 4, 9 }, Heroes.Presentation.Abilities.Thread.Order(new[] { 1, 4, 5, 9, 12, 20 }));
                var all = new int[25]; for (int j = 0; j < 25; j++) all[j] = j;
                var order = Heroes.Presentation.Abilities.Thread.Order(all);
                var times = Heroes.Presentation.Abilities.Thread.Times(u, order);
                Assert.AreEqual(25, times.Count);
                float last = u.threadThrow;
                for (int i = 0; i < 25; i++)
                {
                    Assert.Greater(times[i], last, "gem " + i + " is reached before the one ahead of it"); last = times[i];
                    Assert.GreaterOrEqual(times[i], Heroes.Presentation.Abilities.Thread.SweepTime(u, HeroesFx.Cell(order[i]).x) - 1e-4f, "gem " + i + " is tied before the shadow reaches it");
                }
                Assert.Less(last, u.threadBoss, "the thread must leave the last gem before it reaches the boss");
                // the time is the true inverse of the shadow's path
                float x = HeroesFx.Cell(2).x, k = Mathf.InverseLerp(u.sweepTime.x, u.sweepTime.y, Heroes.Presentation.Abilities.Thread.SweepTime(u, x));
                Assert.AreEqual(x, Heroes.Presentation.Abilities.Thread.SweepX(u, k), 0.5f);
                Assert.IsEmpty(Heroes.Presentation.Abilities.Thread.Times(u, new System.Collections.Generic.List<int>()));
            }
            finally { Object.DestroyImmediate(u); }
        }
    }
}
