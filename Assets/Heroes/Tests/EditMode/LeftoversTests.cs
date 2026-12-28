using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    /// <summary>Setting "Leftover specials go off": what goes off, in which order, and how long it may take.</summary>
    public class LeftoversTests
    {
        LeftoverTuning k;
        [SetUp] public void Make() { k = ScriptableObject.CreateInstance<LeftoverTuning>(); }
        [TearDown] public void Drop() { Object.DestroyImmediate(k); }

        static Game Won(params (int cell, int kind)[] specials)
        {
            var g = Rules.NewGame(new GameOptions { Seed = 5, Boss = 0, Mode = "moves", Lab = Lab.Parse("fusion,heropieces") });
            for (int j = 0; j < 25; j++) { g.gems[j] = (j % 5 + 2 * (j / 5)) % 5; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; if (g.hpc != null) g.hpc[j] = -1; }
            foreach (var (cell, kind) in specials) g.sg[cell] = kind;
            g.over = g.won = true; return g;
        }
        static (int, int)[] Many(int n) => Enumerable.Range(0, n).Select(j => (j, j % 3 == 2 ? 2 : 1)).ToArray();

        [Test]
        public void OffByDefaultAndSaved()
        {
            Assert.IsFalse(HeroesSettings.I.DefaultBool(HeroesSettings.Leftovers)); Assert.AreEqual(SettingGroup.Lab, HeroesSettings.I.Info(HeroesSettings.Leftovers).group);
            SettingsStore.ClearSavedPlayerSettings();
            try { var a = new SettingsStore(HeroesSettings.I); a.SetBool(HeroesSettings.Leftovers, true); a.Save(); var b = new SettingsStore(HeroesSettings.I); b.Load(); Assert.IsTrue(b.GetBool(HeroesSettings.Leftovers), "a chosen switch comes back"); }
            finally { SettingsStore.ClearSavedPlayerSettings(); }
        }

        [Test]
        public void PrismsFirstThenBlastsClimbFromTheLastRow()
        {
            var plan = Leftovers.Plan(Won((3, 1), (12, 2), (21, 1), (24, 1), (0, 2), (10, 1)), k);
            CollectionAssert.AreEqual(new[] { 12, 0, 21, 24, 10, 3 }, plan.Select(s => s.cell).ToArray());
            Assert.AreEqual(0, plan[0].at); for (int i = 1; i < plan.Count; i++) { Assert.Greater(plan[i].at, plan[i - 1].at); Assert.Greater(plan[i].pitch, plan[i - 1].pitch, "each one higher"); }
        }

        [Test]
        public void NeverLongerThanASecondAndAHalf()
        {
            Assert.AreEqual(0, Leftovers.Plan(Won(), k).Count); Assert.AreEqual(0, Leftovers.Length(0, k)); Assert.LessOrEqual(k.most, 1.5f);
            foreach (int n in new[] { 1, 2, 3, 6, 12, 25 })
            {
                var plan = Leftovers.Plan(Won(Many(n)), k); Assert.AreEqual(n, plan.Count); float len = Leftovers.Length(n, k);
                Assert.LessOrEqual(len, 1.5f + 1e-4f, n + " specials"); Assert.LessOrEqual(plan[n - 1].at + k.each, len + 1e-4f, "the last one's light is inside it");
                Assert.LessOrEqual(plan.Max(s => s.pitch), k.pitch.y + 1e-3f); float last = -9; foreach (var s in plan) if (s.sound) { Assert.GreaterOrEqual(s.at - last, k.soundGap - 1e-4f); last = s.at; }
                Assert.IsTrue(plan[0].sound);
            }
            Assert.Less(Leftovers.Length(1, k), Leftovers.Length(3, k)); Assert.Less(Leftovers.Length(3, k), 1.5f, "a few do not fill the time");
        }

        [Test]
        public void EachGemGoesOnceAndHeroesAndBossPiecesStay()
        {
            var g = Won((7, 1), (12, 1), (18, 2)); g.hpc[10] = 0; g.piece[2] = new Piece { K = "spike", N = 3 }; var was = (int[])g.gems.Clone(); var sg = (int[])g.sg.Clone();
            var plan = Leftovers.Plan(g, k); var all = plan.SelectMany(s => s.cells).ToList();
            Assert.AreEqual(all.Count, all.Distinct().Count()); CollectionAssert.DoesNotContain(all, 10); CollectionAssert.DoesNotContain(all, 2);
            CollectionAssert.DoesNotContain(plan[1].cells, 7, "one that another reaches keeps its own moment"); Assert.AreEqual(12, plan[1].cells[0]);
            foreach (var s in plan.Skip(1)) foreach (int j in s.cells) Assert.IsTrue(j / 5 == s.cell / 5 || j % 5 == s.cell % 5);
            Assert.AreEqual(1, plan[0].colours.Distinct().Count(), "a prism takes one colour"); CollectionAssert.AreEqual(was, g.gems); CollectionAssert.AreEqual(sg, g.sg);
        }
    }
}
