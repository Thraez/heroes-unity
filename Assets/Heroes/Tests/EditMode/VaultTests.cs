using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using NUnit.Framework;

namespace Heroes.Tests
{
    /// <summary>The Sealed Vault: a level without a boss, five marked areas to clear before the door shuts. See Rules.StartVault.</summary>
    public class VaultTests
    {
        const string Now = "elements,teamup,break,pieces,fusion,heropieces,hpstart,combo,chaintaper,wounded,counter,roots,fuselink,quickchain,revive";
        static Game New(string lab = "", int seed = 5, int keys = 5, int moves = 6, int rows = 5) =>
            Rules.NewGame(new GameOptions { Seed = seed, Boss = 0, Rows = rows, Lab = Lab.Parse(lab), Team = TeamPick.Picks(new[] { 1, 1, 1, 1, 1 }), Vault = new VaultOpt { Keys = keys, Moves = moves } });
        static Game Quiet(int keys = 5) { var g = New(keys: keys); for (int j = 0; j < 25; j++) { g.gems[j] = (j % 5 + 2 * (j / 5)) % 5; g.sg[j] = 0; } Assert.IsEmpty(Rules.FindGroups(g)); return g; }
        static List<GameEvent> Clear(Game g, bool swap = false)
        {
            int n = g.ev.Count; g.res = new Res { T = 0, Chain = 0, Swap = swap, Pops = new List<Pop> { new Pop { Kind = 6, N = 5 } } };   // every row
            for (int i = 0; i < 3 && g.ev.Count == n; i++) Rules.Step(g, 1.0 / 60); return g.ev.Skip(n).ToList();
        }
        static void Rest(Game g) { for (int i = 0; i < 4000 && !Rules.CanSwap(g) && !g.over; i++) Rules.Step(g, 1.0 / 60); }

        [Test]
        public void AnAreaOfNineIsMarkedOnTheBoard([Values(4, 5, 6)] int rows)
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var g = New(seed: seed, rows: rows); Assert.AreEqual(9, g.vault.Area.Count); Assert.IsTrue(g.vault.Area.All(j => j >= 0 && j < rows * 5)); Assert.LessOrEqual(g.vault.At % 5, 2);
                Assert.AreEqual("door", g.boss.Kind); Assert.AreEqual(6, g.boss.Timer);
            }
            Assert.IsNull(Rules.NewGame(new GameOptions { Seed = 1, Boss = 0 }).vault);
        }

        [Test]
        public void AClearedAreaIsAKeyAndGivesTheDoorTwoMoves()
        {
            var g = Quiet(); g.boss.Timer = 2; g.vault.Glass.Clear(); int at = g.vault.At; var ev = Clear(g);
            Assert.AreEqual(1, ev.Count(e => e.T == "vault" && e.Str("op") == "key")); Assert.AreEqual(1, g.vault.Got); Assert.AreEqual(9, g.vault.Area.Count, "the same link does not count for the next area"); Assert.AreNotEqual(at, g.vault.At); Assert.AreEqual(4, g.boss.Timer);
        }

        [Test]
        public void AnHourglassIsThreeSquaresOutsideTheAreaAndTurningItHoldsTheDoorOpen([Values(4, 5, 6)] int rows)
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var a = New(seed: seed, rows: rows).vault; Assert.AreEqual(3, a.Glass.Count); Assert.IsFalse(a.Glass.Any(a.Area.Contains)); Assert.IsTrue(a.Glass.All(j => j >= 0 && j < rows * 5));
                int step = a.Glass[1] - a.Glass[0]; Assert.IsTrue(step == 1 && a.Glass[0] / 5 == a.Glass[2] / 5 || step == 5); Assert.AreEqual(step, a.Glass[2] - a.Glass[1]);
            }
            var g = Quiet(); g.vault.Glass = new List<int> { 0, 1, 2 }; g.vault.Area = new List<int> { 24 }; int t = g.boss.Timer;
            var ev = Clear(g); Assert.AreEqual(1, ev.Count(e => e.T == "vault" && e.Str("op") == "extend")); Assert.AreEqual(1, g.vault.Turned); Assert.AreEqual(t + 3 + 2, g.boss.Timer, "three for the hourglass, two for the lock");
        }

        [Test]
        public void ABegunHourglassStaysForTheNextAreaUnlessItLiesUnderIt()
        {
            int kept = 0; for (int seed = 1; seed <= 40; seed++)
            {
                var g = New(seed: seed); var was = g.vault.Glass.Skip(1).ToList(); g.vault.Glass = was.ToList(); g.vault.Area = new List<int>(); g.vault.Area.Add(Enumerable.Range(0, 25).First(j => !was.Contains(j))); int got = g.vault.Got;
                var before = g.vault.Area.ToList(); for (int i = 0; i < 3 && g.vault.Got == got; i++) { g.queue.Add(0); g.team[0].Queued = true; Rest(g); if (g.over) break; }
                if (g.vault.Got > got && g.vault.Glass.SequenceEqual(was)) kept++; Assert.IsFalse(g.vault.Glass.Any(g.vault.Area.Contains));
            }
            Assert.Greater(kept, 5);
        }

        [Test]
        public void TheSecondStarIsThreeHourglasses() { foreach (int n in new[] { 2, 3 }) { var g = Quiet(1); g.vault.Glass.Clear(); g.vault.Turned = n; Clear(g); Assert.AreEqual(n == 3 ? 3 : 2, g.stars); } }


        [Test]
        public void TheLabSwitchPutsTheDoorInFreePlay()
        {
            var g = Rules.NewGame(new GameOptions { Seed = 3, Lab = Lab.Parse("vault") }); Assert.IsNotNull(g.vault); Assert.IsTrue(g.single, "no run of four behind it"); Assert.AreEqual(Rules.VaultName, g.boss.D.Name); Assert.AreEqual(14, g.par);
            Assert.AreNotEqual(Rules.VaultName, Data.Bosses[0].Name, "the boss itself keeps its name");
        }

        [Test]
        public void TheLastKeyOpensTheVault() { var g = Quiet(1); Clear(g); Assert.IsTrue(g.over); Assert.IsTrue(g.won); }

        [Test]
        public void TheDoorShutsWhenTheMovesAreUpAndNothingElseHappens()
        {
            var g = Quiet(); g.boss.Timer = 1; g.pendTick = 1; double hp = g.team.Sum(h => h.Hp); Rules.Step(g, 1.0 / 60);
            Assert.IsTrue(g.over); Assert.IsFalse(g.won); Assert.IsTrue(g.ev.Any(e => e.T == "vault" && e.Str("op") == "shut")); Assert.IsFalse(g.ev.Any(e => e.T == "attack")); Assert.AreEqual(hp, g.team.Sum(h => h.Hp));
        }

        [Test]
        public void AnAbilityClearsTwoMarkedSquaresAndNobodyIsHurt()
        {
            var g = Quiet(); g.queue.Add(0); g.team[0].Queued = true; int n = g.ev.Count; Rest(g); var e = g.ev.Skip(n).First(x => x.T == "vault" && x.Str("why") == "cast");
            Assert.AreEqual(Data.VaultStrike, e.Ints("cells").Count); Assert.AreEqual(g.boss.Max, g.boss.Hp);
        }

        [Test]
        public void ItAlwaysEndsAndTheSameSeedPlaysTheSame()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                Game Play() => new PlayerBot { Lab = Lab.Parse(Now), Boss = 0, Samples = 1, Vault = new VaultOpt() }.Run(seed, TeamPick.Picks(new[] { 0, 1, 0, 1, 0 }), 200).game;
                Game a = Play(), b = Play(); Assert.IsTrue(a.over, "seed " + seed); Assert.AreEqual(a.won, b.won); Assert.AreEqual(a.made, b.made); Assert.AreEqual(a.won, a.vault.Got == a.vault.Keys); Assert.AreEqual(5, Rules.Living(a).Count); Assert.AreEqual(a.boss.Max, a.boss.Hp);
            }
        }
    }
}
