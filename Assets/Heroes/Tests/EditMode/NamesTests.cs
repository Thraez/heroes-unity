using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    /// <summary>The Last Folio's board rule (docs/dusk-boss.md): swap the right gem onto each page.</summary>
    public class NamesTests
    {
        const int Bird = Data.Folio; const string All = "curtain,counter,pieces,fusion,wounded";
        static Game Charging(string lab, int boss, int seed)
        {
            var g = Rules.NewGame(new GameOptions { Seed = seed, Boss = boss, Lab = Lab.Parse("heropieces,hpstart," + lab), Team = TeamPick.Picks(1, 1, 1, 1, 1), Contracts = new string[0], Mode = "moves" });
            g.boss.Hp = g.boss.Max = 1e7; var b = g.boss; b.N = b.NN = 2; b.Kind = "strike"; b.Alt = null; b.Broken = false; b.Timer = 1; b.Target = 0;
            Tick(g); Assert.AreEqual("mega", g.boss.Kind); g.ev.Clear(); return g;
        }
        static List<GameEvent> Run(Game g, int n) { var o = new List<GameEvent>(); for (int i = 0; i < n; i++) { g.ev.Clear(); Rules.Step(g, 1 / 60.0); o.AddRange(g.ev); } return o; }
        static List<GameEvent> Tick(Game g) { g.pendTick = 1; return Run(g, 1); }
        static List<GameEvent> Settle(Game g) { var o = new List<GameEvent>(); for (int i = 0; i < 6000 && !g.over && (g.res != null || g.queue.Count > 0 || g.cine != null); i++) o.AddRange(Run(g, 1)); return o; }
        static IEnumerable<int> Next(int j) => new[] { j - 1, j + 1, j - 5, j + 5 }.Where(i => i >= 0 && i < 25 && Rules.GemAdj(i, j));
        static int From(Game g, int page) { int c = Rules.PageWants(g, page); foreach (int i in Next(page)) if (g.gems[i] == c && !Rules.FixedCell(g, i)) return i; return -1; }

        [Test]
        public void TheBirdAlwaysHasItAndNoOneElseDoes()
        {
            Assert.IsFalse(new Lab().names, "off by default"); Assert.IsFalse(HeroesSettings.CreateWithCodeDefaults().DefaultBool("names")); Assert.Contains("names", LabPanel.TryNow);
            for (int i = 0; i < Data.MainBosses; i++) Assert.IsNull(Charging("names", i, 3).boss.Pages, "the others never do this");
            Assert.IsNotNull(Charging("", Bird, 3).boss.Pages, "his own rule: no switch is needed"); Assert.AreNotEqual(0, Charging(All + ",names", 2, 3).boss.Curtain, "the Veil Tyrant keeps his curtains");
            var g = Charging(All, Bird, 3); Assert.IsTrue(Rules.PagesOut(g)); Assert.AreEqual(0, g.boss.Curtain); Assert.IsNull(g.boss.Marks); Assert.AreEqual(Data.NameMoves, g.boss.Timer); Assert.AreEqual("names", TutorialCoach.MegaHint(g));
        }

        [Test]
        public void EveryPageCanBeGivenBackOnTheBoardItLandsOn()
        {
            int dry = 0, apart = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                var g = Charging(All, Bird, seed); int n = g.boss.Pages.Count; Assert.AreEqual(Data.Bosses[Bird].Pages, n, "seed " + seed); Assert.AreEqual(n, g.boss.PageOf.Distinct().Count()); Assert.AreEqual(n, g.boss.Pages.Distinct().Count());
                if (g.boss.Pages.Select(j => j % 5).Distinct().Count() == n) apart++;
                foreach (int j in g.boss.Pages.ToList())
                {
                    Assert.AreNotEqual(Rules.PageWants(g, j), g.gems[j]); int i = From(g, j); Assert.GreaterOrEqual(i, 0, "seed " + seed + ": a gem for the page on " + j);
                    var c = GameCopy.Of(g); int made = c.made; Assert.IsTrue(Rules.SwapGems(c, i, j)); Assert.Less(c.boss.Pages.Count, n); Assert.IsFalse(c.boss.Pages.Contains(j)); Assert.AreEqual(n, g.boss.Pages.Count, "a copy shares nothing");
                    var ev = Settle(c); if (!ev.Any(e => e.T == "match" && e.Int("chain") == 1)) dry++; Assert.IsTrue(ev.Any(e => e.T == "blast" && e.Int("kind") == 7), "the page takes its gem with it"); if (!c.over) Assert.LessOrEqual(c.made - made, 1);
                }
            }
            Assert.Greater(apart, 50, "nearly always each in a column of its own"); Assert.Greater(dry, 20, "most of them need no match");
        }

        [Test]
        public void AGemThatFallsOntoAPageDoesNotCountAndAPlainSwapStillNeedsAMatch()
        {
            var g = Charging(All, Bird, 5); int j = g.boss.Pages[0]; g.gems[j] = Rules.PageWants(g, j); if (g.hpc != null) g.hpc[j] = -1; Run(g, 30); Assert.IsTrue(g.boss.Pages.Contains(j));
            int bad = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                g = Charging("", Bird, seed); var off = GameCopy.Of(g); off.boss.Pages = null; off.boss.PageOf = null;
                for (int a = 0; a < 25; a++) foreach (int b in new[] { a + 1, a + 5 })
                {
                    if (b >= 25 || !Rules.GemAdj(a, b) || Rules.GivesPage(g, a, b)) continue; bool can = Rules.SwapGems(GameCopy.Of(off), a, b);
                    Assert.AreEqual(can, Rules.SwapGems(GameCopy.Of(g), a, b)); if (!can) bad++;
                }
            }
            Assert.Greater(bad, 100);
        }

        [Test]
        public void TheLastPageStopsItAndDazesHim()
        {
            var g = Charging(All, Bird, 7); while (g.boss.Pages.Count > 1) { g.boss.Pages.RemoveAt(0); g.boss.PageOf.RemoveAt(0); }
            int j = g.boss.Pages[0]; g.ev.Clear(); Assert.IsTrue(Rules.SwapGems(g, From(g, j), j)); Assert.IsTrue(g.boss.Broken); Assert.Greater(g.vuln, 0); Assert.IsTrue(Rules.PuzzleSolved(g.boss));
            Assert.IsTrue(g.ev.Any(e => e.T == "megabreak" && e.Bool("names"))); Assert.IsTrue(g.ev.Any(e => e.T == "page" && e.Str("op") == "back"));
        }

        [Test]
        public void OnlyTheHeroesWhosePageIsOpenAreStruckAndSilenced()
        {
            var g = Charging(All, Bird, 5); foreach (var h in g.team) { h.Max = h.Hp = 1000; h.Shield = 0; } g.boss.Pages.RemoveAt(0); g.boss.PageOf.RemoveAt(0); var open = g.boss.PageOf.ToList();
            g.boss.Timer = 1; var ev = Tick(g);
            CollectionAssert.AreEquivalent(open, ev.Where(e => e.T == "hurt").Select(e => e.Int("slot"))); CollectionAssert.AreEquivalent(open, ev.Where(e => e.T == "hush").Select(e => e.Int("slot"))); Assert.IsNull(g.boss.Pages);
        }

        [Test]
        public void AFallenHeroIsNotHitAgainAndItsPageCanStillBeGivenBack()
        {
            var g = Charging(All, Bird, 9); int s = g.boss.PageOf[0], j = g.boss.Pages[0]; g.team[s].Hp = 0; Assert.AreEqual(g.team[s].C, Rules.PageWants(g, j));
            var c = GameCopy.Of(g); int n = c.boss.Pages.Count; Assert.IsTrue(Rules.SwapGems(c, From(c, j), j)); Assert.Less(c.boss.Pages.Count, n);
            g.boss.Timer = 1; Assert.IsFalse(Tick(g).Any(e => e.T == "hurt" && e.Int("slot") == s));
        }

        [Test]
        public void ThePageFollowsItsHeroWhenTwoTradePlaces()
        {
            var g = Charging(All + ",swapplaces", Bird, 4); int page = g.boss.Pages[0], want = Rules.PageWants(g, page), s = g.boss.PageOf[0], o = s < 4 ? s + 1 : s - 1; g.spUsed = false;
            Assert.IsTrue(Rules.SwapPlaces(g, s, o)); Assert.AreEqual(o, g.boss.PageOf[0]); Assert.AreEqual(want, Rules.PageWants(g, page));
        }

        [Test]
        public void DamageAndAFullDazeMeterDoNotStopIt()
        {
            var g = Charging(All + ",break", Bird, 6); g.boss.Brk = g.boss.BrkMax - 0.001; g.team[0].Charge = g.team[0].Need; int j = g.boss.Pages[0];
            for (int i = 0; i < 40 && Rules.PagesOut(g) && !g.over; i++) { bool did = false; for (int a = 0; a < 24 && !did; a++) foreach (int b in new[] { a + 1, a + 5 }) if (!did && b < 25 && Rules.GemAdj(a, b) && !Rules.GivesPage(g, a, b) && !g.boss.Pages.Contains(a) && !g.boss.Pages.Contains(b)) did = Rules.SwapGems(g, a, b); g.boss.Timer = 9; if (!did) break; Settle(g); g.pendTick = 0; }
            Assert.IsFalse(g.boss.Broken); Assert.IsTrue(Rules.PagesOut(g));
        }

        [Test]
        public void TheWordsSayWhatToDo()
        {
            var d = Data.Bosses[Bird]; string all = MenuText.MegaLine(d, 3, 0, false, counter: true, names: true) + MenuText.DazeLine(d, true, names: true) + HeroesGame.BossTraits(d, true, names: true).First(t => t.Key == "mega").Value.Value;
            StringAssert.Contains("onto its page", all); StringAssert.Contains("70%", all); StringAssert.DoesNotContain("dark", all); StringAssert.DoesNotContain("marked", all); Assert.IsNotNull(TutorialCoach.HintText("names"));
        }
    }
}
