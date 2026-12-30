using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    /// <summary>Lab 'counter' (17 Dec): a mega marks a patch of squares; clearing them all stops it, and each one left costs health.</summary>
    public class CounterTests
    {
        static Game New(string lab, int boss = 0, int seed = 11)
        {
            var g = Rules.NewGame(new GameOptions { Seed = seed, Boss = boss, Lab = Lab.Parse(lab), Team = Enumerable.Range(0, 5).Select(c => TeamPick.Pair(c, 0)).ToArray(), Contracts = new string[0], Mode = "moves" });
            g.boss.Hp = g.boss.Max = 1e7; return g;
        }
        static void Charge(Game g, int target = 4)
        {
            var b = g.boss; b.Kind = "mega"; b.Alt = null; b.Broken = false; b.Timer = 5; b.Target = b.D.Mega.Kind == "strike" ? target : -1;
            Rules.MarkCounter(g);
        }
        /// <summary>One plain match of three in colour 0 on squares 0, 1 and 2, resolved by one step.</summary>
        static List<GameEvent> Match(Game g)
        {
            for (int j = 0; j < g.gems.Length; j++) { g.gems[j] = 1 + (j % 5 + 2 * (j / 5)) % 4; g.sg[j] = 0; }
            g.gems[0] = g.gems[1] = g.gems[2] = 0; Assert.AreEqual(1, Rules.FindGroups(g).Count, "test board: one match");
            g.ev.Clear(); g.res = new Res { T = 0, Chain = 0 }; Rules.Step(g, 1 / 60.0); return g.ev.ToList();
        }
        /// <summary>Plays a swap with the boss one move from its attack, and runs until the board rests.</summary>
        static void Land(Game g)
        {
            g.boss.Timer = 1; int n = g.boss.N;
            for (int i = 0; i < 4000 && g.boss.N == n && !g.over; i++)
            {
                if (Rules.CanSwap(g)) for (int j = 0; j < 25; j++) if ((j % 5 < 4 && Rules.SwapGems(g, j, j + 1)) || (j < 20 && Rules.SwapGems(g, j, j + 5))) break;
                Rules.Step(g, 1 / 60.0);
            }
            Assert.Greater(g.boss.N, n, "the mega came");
        }

        [Test]
        public void OffByDefaultAndAMegaIsStillBrokenByDamage()
        {
            Assert.IsFalse(new Lab().counter); Assert.IsTrue(Data.LabSwitches.Any(s => s.Key == "counter"));
            var g = New(""); Charge(g); Assert.IsNull(g.boss.Marks); Assert.AreEqual(0, Rules.MarksLeft(g));
            g.boss.MegaNeed = 1; Match(g); Assert.IsTrue(g.boss.Broken);
        }

        // Bug hunt 6: the hint asked the saved switch, not the fight, so it named marked squares where there were none and missed the ones that were there.
        [Test]
        public void TheMegaHintSaysMarksOnlyWhenThereAreSome()
        {
            foreach (var (lab, boss, marks, words) in new[] { ("counter", 0, true, "marked squares"), ("roots", 0, true, "every root"), ("counter,roots", 0, true, "every root"), ("", 0, false, "damage shown"), ("counter,curtain,heropieces", 2, false, "damage shown") })
            {
                var g = New(lab, boss); Charge(g); Assert.AreEqual(marks, g.boss.Marks != null, lab);
                string line = TutorialCoach.HintText(TutorialCoach.MegaHint(g)); StringAssert.Contains("Mega soon!", line); foreach (var w in new[] { "marked squares", "every root", "damage shown" }) Assert.AreEqual(w == words, line.Contains(w), lab + ": " + line);
            }
        }

        [Test]
        public void ThePatchIsTwoByThreeInsideTheBoard()
        {
            bool lying = false, standing = false;
            for (int s = 1; s < 60; s++)
            {
                var g = New("counter", s % 4, s); Charge(g); var m = g.boss.Marks; Assert.AreEqual(6, m.Distinct().Count()); Assert.AreEqual(6, Rules.MarksLeft(g));
                int w = m.Max(j => j % 5) - m.Min(j => j % 5) + 1, t = m.Max(j => j / 5) - m.Min(j => j / 5) + 1; Assert.AreEqual(6, w * t); Assert.IsTrue(m.All(j => j >= 0 && j < 25));
                lying |= w == 3; standing |= t == 3;
            }
            Assert.IsTrue(lying && standing, "both ways up");
        }

        [Test]
        public void AClearedSquareLosesItsMarkAndDamageDoesNotCount()
        {
            var g = New("counter"); Charge(g); g.boss.Marks = new List<int> { 1, 2, 3, 6, 7, 8 }; var ev = Match(g);
            CollectionAssert.AreEqual(new[] { 3, 6, 7, 8 }, g.boss.Marks); Assert.IsFalse(g.boss.Broken); Assert.Greater(g.dealt, 0);
            Assert.AreEqual(4, ev.Single(e => e.T == "unmark").Int("left"));
        }

        [Test]
        public void TheLastSquareStopsTheMegaAndDazesTheBoss()
        {
            var g = New("counter"); Charge(g); g.boss.Marks = new List<int> { 0, 2 }; var ev = Match(g);
            Assert.IsTrue(g.boss.Broken); Assert.AreEqual(0, Rules.MarksLeft(g)); Assert.Greater(g.vuln, 0); Assert.IsTrue(ev.Single(e => e.T == "megabreak").Bool("counter"));
            double hp = g.team.Sum(h => h.Hp); Land(g); Assert.AreEqual(1, g.megaFizz); Assert.AreEqual(0, g.megaLanded); Assert.AreEqual(hp, g.team.Sum(h => h.Hp), 1e-6, "nobody is hurt");
        }

        [TestCase(0)]
        [TestCase(3)]
        public void SquaresLeftCostHealth(int boss)
        {
            // the Colossus hits one hero for twice its health, the Swarm every hero for all of it, both shared over the six squares
            int seen = 0;
            for (int seed = 1; seed < 12; seed++)
            {
                var g = New("counter", boss, seed); Charge(g); foreach (var h in g.team) h.Max = h.Hp = 900; int left = 6; bool hit = false; g.boss.Timer = 1; g.ev.Clear();
                for (int i = 0; i < 4000 && !hit && g.megaFizz == 0 && !g.over; i++)
                {
                    if (Rules.CanSwap(g)) for (int j = 0; j < 24; j++) if ((j % 5 < 4 && Rules.SwapGems(g, j, j + 1)) || (j < 20 && Rules.SwapGems(g, j, j + 5))) break;
                    g.ev.Clear(); Rules.Step(g, 1 / 60.0); int at = g.ev.FindIndex(e => e.T == "bossatk"); hit = at >= 0;
                    if (!hit) { left = Rules.MarksLeft(g); continue; }
                    foreach (var e in g.ev.Skip(at).Where(e => e.T == "unmark")) left = e.Int("left");
                    var hurt = g.ev.Skip(at).Where(e => e.T == "hurt").ToList(); if (hurt.Count == 0 || g.ev.Any(e => e.T == "guard")) break;
                    Assert.AreEqual(900.0 * (boss == 0 ? 2 : 1) * left / 6, hurt[0].Num("d") + hurt[0].Num("blocked"), 1, "seed " + seed); seen++;
                    if (boss == 3) Assert.Greater(hurt.Count + g.team.Count(h => h.Hp <= 0), 4, "the whole team");
                }
            }
            Assert.Greater(seen, 3, "megas that landed");
        }

        [Test]
        public void AFullDazeMeterHoldsTheMegaBackButOnlyTheMarksStopIt()
        {
            // colour 0 is strong against the Colossus, so one match fills a tiny meter
            var g = New("counter,break,elements"); Charge(g); g.boss.Marks = new List<int> { 20, 21, 22, 15, 16, 17 }; int wait = g.boss.Timer; g.boss.BrkMax = 1;
            var ev = Match(g); Assert.IsFalse(ev.First(e => e.T == "break").Bool("mega")); Assert.IsFalse(g.boss.Broken); Assert.AreEqual(6, Rules.MarksLeft(g)); Assert.AreEqual(wait + g.boss.D.Turns, g.boss.Timer);
        }

        [Test]
        public void TheBossScreenSaysWhatTheMarksDo()
        {
            StringAssert.Contains("33%", MenuText.MegaLine(Data.Bosses[0], 6, 0, false, true)); StringAssert.Contains("every hero 17%", MenuText.MegaLine(Data.Bosses[3], 6, 0, false, true));
        }
    }
}
