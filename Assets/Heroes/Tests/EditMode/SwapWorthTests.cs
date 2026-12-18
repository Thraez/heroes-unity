using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using NUnit.Framework;

namespace Heroes.Tests
{
    /// <summary>What a held swap would do (Logic/SwapWorth.cs).</summary>
    public class SwapWorthTests
    {
        static Game Board(string lab, params string[] rows)
        {
            var g = Rules.NewGame(new GameOptions { Seed = 5, Boss = 0, Mode = "moves", Lab = Lab.Parse(lab) });
            for (int j = 0; j < 25; j++) g.gems[j] = rows[j / 5][j % 5] - '0';
            g.ev.Clear(); return g;
        }

        [Test]
        public void LookingChangesNothingInTheFight()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var g = Rules.NewGame(new GameOptions { Seed = seed, Boss = seed % 4, Mode = "moves", Lab = Lab.Parse("heropieces,hpstart,elements,teamup,break,pieces,fusion,counter") });
                var same = GameCopy.Of(g); int ev = g.ev.Count; uint rnd = (uint)g.rnd.State; int worth = 0;
                for (int j = 0; j < 25; j++) foreach (int d in new[] { 1, 5 }) { if (j + d >= 25 || (d == 1 && j % 5 == 4)) continue; if (SwapWorth.Of(g, j, j + d).Ok) worth++; }
                Assert.Greater(worth, 0); Assert.AreEqual(rnd, (uint)g.rnd.State, "its random numbers are untouched"); Assert.AreEqual(ev, g.ev.Count);
                CollectionAssert.AreEqual(same.gems, g.gems); CollectionAssert.AreEqual(same.hpc, g.hpc); Assert.AreEqual(same.boss.Hp, g.boss.Hp); Assert.AreEqual(same.made, g.made);
                CollectionAssert.AreEqual(same.team.Select(h => h.Charge), g.team.Select(h => h.Charge)); Assert.IsTrue(Rules.CanSwap(g));
            }
        }

        [Test]
        public void APlainMatchShowsItsOwnDamageAndNoChain()
        {
            // swapping 22 and 17 makes three 0s along the bottom, and nothing else lines up after
            var g = Board("", "12341", "23412", "34123", "41034", "00212");
            var w = SwapWorth.Of(g, 22, 17);
            Assert.IsTrue(w.Ok); Assert.AreEqual(3, w.Size); Assert.AreEqual(1, w.Links); Assert.AreEqual(0, w.Blasts + w.Prisms); CollectionAssert.AreEquivalent(new[] { 20, 21, 22 }, w.Cells);
            Rules.SwapGems(g, 22, 17); g.ev.Clear(); double d = 0; while (g.res != null && g.res.Chain == 0) Rules.Step(g, 1.0 / 60);
            foreach (var e in g.ev) if (e.T == "bosshit") d += e.Num("d");
            Assert.AreEqual(d, w.Damage, 1e-6, "the real first match deals what was shown");
        }

        [Test]
        public void AChainAmongGemsOnTheBoardIsSeen()
        {
            // a chain shown is one the real fight makes too
            int chains = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                var f = Rules.NewGame(new GameOptions { Seed = seed, Boss = 0, Mode = "moves", Lab = new Lab() });
                for (int j = 0; j < 25; j++) foreach (int s in new[] { 1, 5 })
                    {
                        if (j + s >= 25 || (s == 1 && j % 5 == 4)) continue;
                        var w = SwapWorth.Of(f, j, j + s); if (!w.Ok || w.Links < 2) continue;
                        chains++; var real = GameCopy.Of(f); Rules.SwapGems(real, j, j + s); int top = 0;
                        for (int i = 0; i < 4000 && real.res != null; i++) { top = System.Math.Max(top, real.res.Chain); real.queue.Clear(); Rules.Step(real, 1.0 / 60); }
                        Assert.GreaterOrEqual(top, 2, "seed " + seed + " swap " + j + "+" + s + ": the second link comes from gems that were there");
                    }
            }
            Assert.Greater(chains, 10, "boards with a chain in sight");
        }

        [Test]
        public void WithAHeroPieceTheBossLosesWhatWasShown()
        {
            // every single-link swap with a hero piece in it, played for real up to the gems that fall in
            int seen = 0; var off = new System.Collections.Generic.List<string>();
            for (int seed = 1; seed <= 60; seed++)
            {
                var f = Rules.NewGame(new GameOptions { Seed = seed, Boss = seed % 4, Mode = "moves", Lab = Lab.Parse("heropieces,hpstart,elements,teamup,break,pieces,fusion") });
                for (int j = 0; j < 25; j++) foreach (int s in new[] { 1, 5 })
                    {
                        if (j + s >= 25 || (s == 1 && j % 5 == 4)) continue;
                        var w = SwapWorth.Of(f, j, j + s); if (!w.Ok || w.Links != 1 || w.Pieces.Count == 0) continue;
                        var real = GameCopy.Of(f); double hp = real.boss.Hp; int made = real.made; Rules.SwapGems(real, j, j + s); double first = -1; bool chained = false;
                        for (int i = 0; i < 4000 && real.res != null; i++)
                        {
                            real.queue.Clear(); Rules.Step(real, 1.0 / 60);
                            if (real.res != null && real.res.Chain > 1) { chained = true; break; }
                        }
                        if (chained) continue;   // the gems that fell in made a match of their own
                        first = hp - real.boss.Hp; seen++;
                        if (System.Math.Abs(first - w.Damage) > 0.01) off.Add("seed " + seed + " swap " + j + "+" + s + " shown " + w.Damage.ToString("0.0") + " real " + first.ToString("0.0") + " pieces " + string.Join(",", w.Pieces.Select(x => Rules.PowerOf(f.team[x])?.Name)));
                    }
            }
            Assert.Greater(seen, 40); Assert.IsEmpty(off, off.Count + " of " + seen + "\n" + string.Join("\n", off.Take(12)));
        }

        [Test]
        public void ASwapWithNoMatchSaysSo()
        {
            var g = Board("", "12341", "23412", "34123", "41034", "00212");
            Assert.IsFalse(SwapWorth.Of(g, 0, 1).Ok); Assert.AreEqual(0, SwapWorth.Of(g, 0, 1).Damage);
        }

        [Test]
        public void ABlastInTheMatchIsCounted()
        {
            var g = Board("", "12341", "23412", "34123", "41034", "00212"); double plain = SwapWorth.Of(g, 22, 17).Damage;
            g.sg[20] = 1; var w = SwapWorth.Of(g, 22, 17);
            Assert.GreaterOrEqual(w.Blasts, 1); Assert.Greater(w.Damage, plain * 2);
        }

        // Finding 6: with the Combo meter on, a swap whose last combo hit beats the boss says so, not only the damage.
        [Test]
        public void ALethalComboLastHitBeatsTheBoss()
        {
            int seen = 0;
            for (int seed = 1; seed <= 40 && seen < 5; seed++)
            {
                var f = Rules.NewGame(new GameOptions { Seed = seed, Boss = 0, Mode = "moves", Lab = Lab.Parse("combo") });
                for (int j = 0; j < 25 && seen < 5; j++) foreach (int s in new[] { 1, 5 })
                    {
                        if (j + s >= 25 || (s == 1 && j % 5 == 4)) continue;
                        var w = SwapWorth.Of(f, j, j + s); if (!w.Ok || w.Links < 2 || w.Wins) continue;
                        seen++;
                        var g = GameCopy.Of(f); g.boss.Hp = w.Damage;
                        var at = SwapWorth.Of(g, j, j + s);
                        Assert.IsTrue(at.Wins, "seed " + seed + " swap " + j + "+" + s + ": " + at.Damage + " damage on a boss with " + g.boss.Hp + " left, and no Beats the boss");
                        g.boss.Hp = w.Damage + 1;
                        Assert.IsFalse(SwapWorth.Of(g, j, j + s).Wins, "one more health and it lives");
                    }
            }
            Assert.Greater(seen, 0, "no chain in sight on 40 boards");
        }
    }
}
