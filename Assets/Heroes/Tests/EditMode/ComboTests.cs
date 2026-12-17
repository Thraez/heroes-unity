using System.Linq;
using Heroes.Logic;
using NUnit.Framework;

namespace Heroes.Tests
{
    /// <summary>Lab 'combo': the last link's multiplier counts for the whole move (Rules.ComboEnd).</summary>
    public class ComboTests
    {
        // plays one swap to its end with no casts; every event of it
        static System.Collections.Generic.List<GameEvent> Play(Game g, int a, int b)
        {
            g.ev.Clear(); var all = new System.Collections.Generic.List<GameEvent>(); if (!Rules.SwapGems(g, a, b)) return all;
            for (int i = 0; i < 6000 && g.res != null && !g.over; i++) { g.queue.Clear(); Rules.Step(g, 1.0 / 60); if (g.res != null) { all.AddRange(g.ev); g.ev.Clear(); } }
            all.AddRange(g.ev); return all;
        }

        static Game New(int seed, string lab) => Rules.NewGame(new GameOptions { Seed = seed, Boss = seed % 4, Mode = "moves", Lab = Lab.Parse("heropieces,hpstart,elements,fusion" + lab) });

        static (int, int) Swap(Game g) { for (int j = 0; j < 25; j++) foreach (int d in new[] { 1, 5 }) if (j + d < 25 && !(d == 1 && j % 5 == 4) && Heroes.Logic.SwapWorth.Of(g, j, j + d).Size > 0) return (j, d); return (-1, 0); }

        [Test]
        public void AChainPaysItsPotTimesItsLastMultiplier()
        {
            int chains = 0, plain = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                var g = New(seed, ",combo"); var (j, d) = Swap(g); if (j < 0) continue;
                double hp = g.boss.Hp; var ev = Play(g, j, j + d); if (g.over) continue;
                var end = ev.Single(e => e.T == "combo"); int links = end.Int("links");
                Assert.AreEqual(hp - g.boss.Hp, ev.Where(e => e.T == "bosshit").Sum(e => e.Num("d")), 1e-6);
                if (links == 1) { plain++; Assert.AreEqual(1, end.Num("mul"), 1e-9); Assert.AreEqual(0, end.Num("more")); continue; }
                chains++; Assert.Greater(end.Num("mul"), 1.1); Assert.AreEqual(end.Num("base") * end.Num("mul"), end.Num("total"), 0.51);
                Assert.AreEqual(end.Num("base"), ev.Where(e => e.T == "bosshit" && e.Has("pot")).Sum(e => e.Num("pot")), 1e-6, "the pot is the plain damage of every hit");
                Assert.AreEqual(end.Num("total"), hp - g.boss.Hp, 1 + links, "the boss lost the pot times the multiplier");
                Assert.AreEqual(0, g.potLinks); Assert.AreEqual(1, g.potMul);
            }
            Assert.Greater(chains, 10); Assert.Greater(plain, 5);
        }

        [Test]
        public void WithTheSwitchOffThereIsNoLastHit()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var g = New(seed, ""); var (j, d) = Swap(g); if (j < 0) continue;
                var ev = Play(g, j, j + d); Assert.IsFalse(ev.Any(e => e.T == "combo" || e.Has("fin") || e.Has("pot")));
            }
        }
    }
}
