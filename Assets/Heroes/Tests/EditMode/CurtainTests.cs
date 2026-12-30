using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    /// <summary>Lab 'curtain', the Veil Tyrant's board rule: he hides hero pieces behind two dark curtains, bring them out.</summary>
    public class CurtainTests
    {
        const int Tyrant = 2;
        static Game New(string lab, int boss, int seed)
        {
            var g = Rules.NewGame(new GameOptions { Seed = seed, Boss = boss, Lab = Lab.Parse("heropieces,hpstart," + lab), Team = TeamPick.Picks(1, 1, 1, 1, 1), Contracts = new string[0], Mode = "moves" });
            g.boss.Hp = g.boss.Max = 1e7; return g;
        }
        /// <summary>A fight whose boss has just begun to charge its mega.</summary>
        static Game Charging(string lab, int boss, int seed)
        {
            var g = New(lab, boss, seed); var b = g.boss; b.N = b.NN = 2; b.Kind = "strike"; b.Alt = null; b.Broken = false; b.Timer = 1; b.Target = 0;
            Tick(g); Assert.AreEqual("mega", g.boss.Kind); g.boss.Timer = 999; g.ev.Clear(); return g;
        }
        static List<GameEvent> Run(Game g, int n) { var o = new List<GameEvent>(); for (int i = 0; i < n; i++) { g.ev.Clear(); Rules.Step(g, 1 / 60.0); o.AddRange(g.ev); } return o; }
        static List<GameEvent> Tick(Game g) { g.pendTick = 1; return Run(g, 1); }
        static List<GameEvent> Settle(Game g) { var o = new List<GameEvent>(); for (int i = 0; i < 6000 && !g.over && (g.res != null || g.queue.Count > 0 || g.cine != null); i++) o.AddRange(Run(g, 1)); return o; }
        static bool Shut(Game g, int j) => (g.boss.Curtain >> j % 5 & 1) != 0;
        static bool Has(Game g, int slot) => (g.boss.Behind >> slot & 1) != 0;

        [Test]
        public void OnlyTheTyrantDropsThemAndOnlyWithTheSwitchAndHeroPieces()
        {
            Assert.IsFalse(new Lab().curtain, "off by default"); Assert.AreEqual(0, Charging("", Tyrant, 3).boss.Curtain, "off");
            foreach (int i in new[] { 0, 1, 3 }) Assert.AreEqual(0, Charging("curtain", i, 3).boss.Curtain, "only the Veil Tyrant");
            Assert.IsFalse(Rules.CurtainOn(Lab.Parse("curtain"), Data.Bosses[Tyrant]), "needs hero pieces");
        }

        [Test]
        public void EveryHeroBehindThemCanStepOutOnTheBoardTheyFallOn()
        {
            for (int seed = 1; seed <= 60; seed++)
            {
                var g = Charging("curtain,counter,pieces,fusion", Tyrant, seed); var b = g.boss; int n = Rules.HeroesBehind(g);
                Assert.IsNull(b.Marks, "no patch as well"); Assert.IsTrue(g.piece.All(p => p == null), "no pieces"); Assert.AreEqual(-1, b.Target);
                Assert.IsTrue(Rules.CurtainsUp(g)); Assert.IsTrue(n >= 1 && n <= Data.CurtainMost, "seed " + seed + ": " + n);
                for (int j = 0; j < 25; j++)
                {
                    int s = Rules.HeroAt(g, j); if (s < 0) continue; Assert.AreEqual(Shut(g, j), Has(g, s)); if (!Shut(g, j)) continue;
                    bool can = false;
                    foreach (int d in new[] { -1, 1 })
                    {
                        if (j + d < 0 || j + d >= 25 || !Rules.GemAdj(j, j + d) || Shut(g, j + d)) continue;
                        var c = GameCopy.Of(g); double was = c.team[s].Charge; if (!Rules.SwapGems(c, j, j + d)) continue;
                        can = true; Assert.IsFalse(Has(c, s)); Assert.IsTrue(c.ev.Any(e => e.T == "curtain" && e.Str("op") == "out" && e.Int("slot") == s)); Assert.Greater(c.team[s].Charge, was, "coming out fills some of the bar");
                        Assert.AreEqual(n == 1, c.boss.Broken); Assert.AreEqual(n == 1, c.ev.Any(e => e.T == "megabreak" && e.Bool("curtain")));
                    }
                    Assert.IsTrue(can, "seed " + seed + ": the hero on " + j + " can step out");
                }
            }
        }

        // Bug hunt 7: the number of hidden heroes stayed behind as the damage that breaks a later, plain Void Verdict.
        [Test]
        public void APlainVoidVerdictAfterTheCurtainsNeedsItsFullDamage()
        {
            var g = Charging("curtain", Tyrant, 3); Assert.LessOrEqual(g.boss.MegaNeed, Data.CurtainMost);
            for (int j = 0; j < 25; j++) if (g.hpc[j] >= 0) { g.hpq.Add(g.hpc[j]); g.hpc[j] = -1; }
            var b = g.boss; b.N = b.NN = 2; b.Kind = "strike"; b.Alt = null; b.Timer = 1; b.Target = 0; foreach (var h in g.team) h.Hp = h.Max = 1e6; Tick(g);
            Assert.AreEqual("mega", b.Kind); Assert.AreEqual(0, b.Curtain); Assert.AreEqual(b.Max * b.D.MegaBreak, b.MegaNeed, 1);
        }

        [Test]
        public void TheSilenceOfAPlainVoidVerdictFollowsTheHeroWhoTookTheHit()
        {
            var g = New("elements", Tyrant, 3); int guard = 2, aimed = 1; g.team[guard].Passive = "guard"; var b = g.boss; foreach (var h in g.team) { h.Hp = h.Max = 1e6; }
            b.Kind = "mega"; b.Broken = false; b.Curtain = 0; b.Target = aimed; b.Timer = 1; var ev = Tick(g); var hurt = ev.First(e => e.T == "hurt").Int("slot"); Assert.AreEqual(guard, hurt); Assert.AreEqual(hurt, ev.First(e => e.T == "hush").Int("slot"));
        }

        [Test]
        public void MatchingAHeroBehindACurtainDoesNotFreeIt()
        {
            int matched = 0;
            for (int seed = 1; seed <= 80; seed++)
            {
                var g = Charging("curtain", Tyrant, seed);
                for (int j = 0; j < 25; j++) foreach (int d in new[] { 1, 5 })
                {
                    // swaps inside one column or between two open ones never carry a hero out
                    if (j + d >= 25 || (d == 1 && (j % 5 == 4 || Shut(g, j) || Shut(g, j + 1)))) continue;
                    var c = GameCopy.Of(g); int was = c.boss.Behind; if (!Rules.SwapGems(c, j, j + d)) continue; var ev = Settle(c); if (c.over || c.boss.Curtain == 0) continue;
                    if (ev.Any(e => e.T == "special")) continue;   // a cast may move gems of its own
                    if (ev.Any(e => e.T == "hpiece" && e.Str("op") == "clear" && (was >> e.Int("slot") & 1) != 0)) matched++;
                    Assert.AreEqual(was, c.boss.Behind, "seed " + seed + " swap " + j + "+" + d);
                    for (int i = 0; i < 25; i++) if (Rules.HeroAt(c, i) >= 0) Assert.AreEqual(Shut(c, i), Has(c, c.hpc[i]), "nobody comes back on the other side");
                }
            }
            Assert.Greater(matched, 10);
        }

        [Test]
        public void TheHeroesStillBehindThemAreStruckAndSilencedAndNobodyElse()
        {
            var g = Charging("curtain", Tyrant, 5); int behind = g.boss.Behind; foreach (var h in g.team) { h.Max = h.Hp = 1000; h.Shield = 0; h.Charge = h.Need * 0.5; }
            g.boss.Timer = 1; var ev = Tick(g); var hit = Enumerable.Range(0, 5).Where(s => (behind >> s & 1) != 0).ToList();
            CollectionAssert.AreEquivalent(hit, ev.Where(e => e.T == "hurt").Select(e => e.Int("slot"))); CollectionAssert.AreEquivalent(hit, ev.Where(e => e.T == "hush").Select(e => e.Int("slot")));
            Assert.IsTrue(ev.Where(e => e.T == "hurt").All(e => System.Math.Abs(e.Num("d") + e.Num("blocked") - 1000 * Data.CurtainHit) < 1)); Assert.AreEqual(0, g.boss.Curtain, "the curtains are gone");
        }

        [Test]
        public void ABannedHeroDoesNotFallBackInBehindACurtain()
        {
            var due = typeof(Rules).GetMethod("PieceDueIn", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static); int fell = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var g = Charging("curtain", Tyrant, seed); int j = Enumerable.Range(0, 25).First(i => Rules.HeroAt(g, i) >= 0 && Shut(g, i)), s = g.hpc[j];
                g.hpc[j] = -1; g.hpq.Add(s); g.hpIn[s] = 0; g.ban = new Ban { C = g.team[s].C, Left = 1 };
                Assert.AreEqual(-1, due.Invoke(null, new object[] { g, j % 5 }), "the ban holds behind the curtain too"); CollectionAssert.Contains(g.hpq, s); Assert.IsTrue(Has(g, s), "still in the dark");
                g.ban = null; if (s.Equals(due.Invoke(null, new object[] { g, j % 5 }))) fell++; CollectionAssert.DoesNotContain(g.hpq, s, "the first gem after the ban brings the hero back");
            }
            Assert.AreEqual(20, fell);
        }

        // A neighbour of a hidden hero who is not hidden himself: (hidden, open).
        static (int, int) Pair(Game g) { for (int s = 0; s < 4; s++) if (Has(g, s) != Has(g, s + 1)) return Has(g, s) ? (s, s + 1) : (s + 1, s); return (-1, -1); }

        [Test]
        public void TradingPlacesKeepsWhoIsInTheDark()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var g = Charging("curtain,swapplaces", Tyrant, seed); var (dark, open) = Pair(g); if (dark < 0) continue; var h = g.team[dark]; var free = g.team[open]; foreach (var x in g.team) { x.Max = x.Hp = 1000; x.Shield = 0; } int n = Rules.HeroesBehind(g);
                g.boss.Timer = 1; Assert.IsTrue(Rules.SwapPlaces(g, dark, open)); Assert.AreEqual(open, h.Slot); Assert.IsTrue(Has(g, open), "seed " + seed); Assert.IsFalse(Has(g, dark)); Assert.AreEqual(n, Rules.HeroesBehind(g));
                var ev = g.ev.ToList(); ev.AddRange(Run(g, 1)); CollectionAssert.Contains(ev.Where(e => e.T == "hurt").Select(e => e.Int("slot")).ToList(), open); Assert.AreEqual(1000, free.Hp, "he was never in the dark"); Assert.Less(h.Hp, 1000);
            }
        }

        [Test]
        public void TheRewardForComingOutFollowsTheHeroThroughATrade()
        {
            var g = Charging("curtain,swapplaces", Tyrant, 5); g.boss.Freed = 1 << 1; Assert.IsTrue(Rules.SwapPlaces(g, 1, 2)); Assert.AreEqual(1 << 2, g.boss.Freed);
        }

        // Bug hunt 5: before anyone has cast there is no hero piece to hide, so this mega is the plain strike and the hint must say so.
        [Test]
        public void WithNobodyToHideTheHintIsThePlainOne()
        {
            var g = Charging("curtain", Tyrant, 5); Assert.AreEqual("curtain", TutorialCoach.MegaHint(g)); g.boss.Broken = true; Assert.AreEqual("curtain", TutorialCoach.MegaHint(g), "the same charge, after everyone came out");
            for (int j = 0; j < 25; j++) g.hpc[j] = -1; g.boss.Broken = false; g.boss.N = g.boss.NN = 2; g.boss.Kind = "strike"; g.boss.Timer = 1; g.boss.Target = 0; g.hpq.Clear(); Tick(g);
            Assert.AreEqual("mega", g.boss.Kind); Assert.AreEqual(0, g.boss.Curtain); Assert.AreEqual("mega", TutorialCoach.MegaHint(g)); StringAssert.Contains("no hero he can hide", MenuText.MegaLine(Data.Bosses[Tyrant], 3, 0, false, curtain: true));
        }

        // Bug hunt 5: the puzzle has stopped the mega, so a Daze meter that fills in the same move does not stop it a second time.
        [Test]
        public void AFullDazeMeterAfterThePuzzleIsAPlainDaze()
        {
            var add = typeof(Rules).GetMethod("AddBreak", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            foreach (var (lab, boss) in new[] { ("curtain,break", Tyrant), ("lure,break", 3), ("icewall,break", 1) })
                foreach (bool solved in new[] { true, false })
                {
                    var g = Charging(lab, boss, 5); Assert.IsTrue(g.boss.Curtain != 0 || g.boss.Swarm >= 0 || g.boss.Wall >= 0, lab); g.boss.Broken = solved; double timer = g.boss.Timer; add.Invoke(null, new object[] { g, g.boss.BrkMax });
                    Assert.IsFalse(g.ev.Single(e => e.T == "break").Bool("mega"), lab); Assert.AreEqual(solved, g.boss.Broken); Assert.AreEqual(solved ? timer : timer + g.boss.D.Turns, g.boss.Timer); Assert.Greater(g.vuln, 0);
                }
            var plain = Charging("break", Tyrant, 5); add.Invoke(null, new object[] { plain, plain.boss.BrkMax }); Assert.IsTrue(plain.ev.Single(e => e.T == "break").Bool("mega"), "without a puzzle the meter stops the mega"); Assert.IsTrue(plain.boss.Broken);
        }

        [Test]
        public void TheWordsNameTheCurtainAndNeverDamage()
        {
            var d = Data.Bosses[Tyrant]; string all = MenuText.MegaLine(d, 3, 0, false, counter: true, curtain: true) + MenuText.DazeLine(d, true, curtain: true) + HeroesGame.BossTraits(d, true, curtain: true).First(t => t.Key == "mega").Value.Value;
            StringAssert.Contains("sideways", all); StringAssert.Contains("70%", all); StringAssert.DoesNotContain("damage while", all); StringAssert.DoesNotContain("marked", all); StringAssert.DoesNotContain("curtain", MenuText.MegaLine(d, 0, 0, false));
            StringAssert.Contains("out of the dark", Heroes.Presentation.TutorialCoach.HintText("curtain")); StringAssert.Contains("curtain", Data.LabSwitches.First(s => s.Key == "curtain").Text);
        }

        [Test]
        public void StepByStepTheyAllComeOutAndVoidVerdictStops()
        {
            var g = Charging("curtain", Tyrant, 9); int moves = 0;
            while (!g.boss.Broken && moves++ < 6)
            {
                int j = Enumerable.Range(0, 25).First(i => Rules.HeroAt(g, i) >= 0 && Shut(g, i)); g.boss.Timer = 999;
                Assert.IsTrue(new[] { -1, 1 }.Any(d => j + d >= 0 && j + d < 25 && Rules.GemAdj(j, j + d) && !Shut(g, j + d) && Rules.SwapGems(g, j, j + d))); if (!g.boss.Broken) Settle(g);
            }
            Assert.IsTrue(g.boss.Broken); Assert.Greater(g.vuln, 0); Settle(g); g.boss.Timer = 1; Assert.IsTrue(Tick(g).Any(e => e.T == "megafizz"));
        }
    }
}
