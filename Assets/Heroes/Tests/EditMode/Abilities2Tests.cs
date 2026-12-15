// Tests for the second set of ability kinds (docs/abilities-new.md, first batch): feed, shatter, wash, temper, rekindle.
// Each test pins the kind on its own copy of the hero's ability, so it passes whichever set the data is on, and only
// reads events, gems and heroes (no new Logic types), so it compiles against any build of the rules. Plain C#.
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    public class Abilities2Tests
    {
        // Vessa (Ember, atk 32), Mirel (Tide), Lio (Grove), Sola (Sun), Wren (Dusk): Vessa is the strongest ally of Lio.
        static readonly int[] Team = { 1, 1, 2, 1, 1 };

        static Game New(int[] picks = null, int seed = 11, string[] con = null)
        {
            var p = picks ?? Team;
            return Rules.NewGame(new GameOptions { Seed = seed, Boss = 0, Lab = Lab.Parse("tapfire"), Team = TeamPick.Picks(p), Contracts = con ?? new string[0], Mode = "moves" });
        }

        static void Pin(Game g, int slot, string kind, double pow = double.NaN, double hit = double.NaN, double heal = double.NaN, double rest = double.NaN)
        {
            var h = g.team[slot]; h.Sp = h.Sp.Clone(); h.Sp.Kind = kind;
            if (!double.IsNaN(pow)) h.Sp.Pow = pow;
            if (!double.IsNaN(hit)) h.Sp.Hit = hit;
            if (!double.IsNaN(heal)) h.Sp.Heal = heal;
            if (!double.IsNaN(rest)) h.Sp.Rest = rest;
        }

        // Fires the hero (tap to fire) and runs the rules until nothing is in flight. Returns the index of the first event
        // of the cast; events are kept in g.ev.
        static int Fire(Game g, int slot)
        {
            var h = g.team[slot]; h.Charge = h.Need; int from = g.ev.Count;
            Assert.IsTrue(Rules.FireHero(g, slot), "could not fire slot " + slot);
            for (int i = 0; i < 2000 && !g.over && (g.cine != null || g.res != null || g.queue.Count > 0); i++) Rules.Step(g, 1 / 60.0);
            return from;
        }

        static GameEvent First(Game g, int from, string t) => g.ev.Skip(from).FirstOrDefault(e => e.T == t);
        static int Count(Game g, int c) => g.gems.Count(k => k == c);

        // ---- feed (Lio, Overgrowth fed) ----

        [Test]
        public void FeedTurnsTheMostCommonColourIntoTheStrongestAllysColour()
        {
            var g = New(); Pin(g, 2, "feed", pow: 0);
            var cnt = new int[5]; foreach (var k in g.gems) cnt[k]++;
            int exp = -1, n = 0; for (int c = 1; c < 5; c++) if (cnt[c] > n) { n = cnt[c]; exp = c; }
            var before = (int[])g.gems.Clone();
            int from = g.ev.Count; var h = g.team[2]; h.Charge = h.Need; Rules.FireHero(g, 2);
            for (int i = 0; i < 200 && g.cine != null; i++) Rules.Step(g, 1 / 60.0);
            var sp = First(g, from, "special");
            Assert.AreEqual("feed", sp.Str("kind"));
            Assert.AreEqual(0, sp.Int("to"), "Vessa (Ember) has the highest attack");
            Assert.AreEqual(0, sp.Int("ally"));
            Assert.AreEqual(exp, sp.Int("from"));
            Assert.AreEqual(n, sp.Ints("cells").Count);
            foreach (int j in sp.Ints("cells")) { Assert.AreEqual(exp, before[j]); Assert.AreEqual(0, g.gems[j]); }
        }

        [Test]
        public void FeedNeverFeedsTheCasterAndGrowsItsOwnColourAlone()
        {
            var g = New(); Pin(g, 2, "feed", pow: 0);
            foreach (var x in g.team) if (x.Slot != 2) x.Hp = 0;
            var sp = First(g, Fire(g, 2), "special");
            Assert.AreEqual(2, sp.Int("to")); Assert.AreEqual(-1, sp.Int("ally"));
        }

        [Test]
        public void FeedPowCapsTheGemsTurned()
        {
            var g = New(); Pin(g, 2, "feed", pow: 2);
            var sp = First(g, Fire(g, 2), "special");
            Assert.AreEqual(2, sp.Ints("cells").Count);
        }

        // ---- shatter (Wren, Eclipse shattered) ----

        [Test]
        public void ShatterBreaksEveryGemOfTheMostCommonColour()
        {
            var g = New(); Pin(g, 4, "shatter");
            var cnt = new int[5]; foreach (var k in g.gems) cnt[k]++;
            int best = 0; for (int c = 1; c < 5; c++) if (cnt[c] > cnt[best]) best = c;
            double hp = g.boss.Hp;
            int from = Fire(g, 4);
            var sp = First(g, from, "special");
            Assert.AreEqual(best, sp.Int("from"));
            Assert.AreEqual(cnt[best], sp.Ints("cells").Count);
            var bl = First(g, from, "blast");
            Assert.IsNotNull(bl, "the shatter clears in the next resolve step as a blast");
            Assert.AreEqual(5, bl.Int("kind")); Assert.AreEqual(best, bl.Int("k"));
            Assert.AreEqual(cnt[best], bl.Ints("cells").Count);
            Assert.IsTrue(bl.Ints("ks").All(k => k == best));
            Assert.IsNull(g.res, "the board settles");
            Assert.AreEqual(0, Rules.FindGroups(g).Count);
            Assert.Less(g.boss.Hp, hp);
            Assert.AreEqual(0, g.pendTick, "an ability clear costs no move");
        }

        [Test]
        public void ShatterPaysEachGemAtTheBlastRate()
        {
            // the shattered gems' hero attacks for half a hit per gem: compare the damage Wren's colour dealt with the rate
            var g = New(); Pin(g, 4, "shatter", hit: 0);
            var cnt = new int[5]; foreach (var k in g.gems) cnt[k]++;
            int best = 0; for (int c = 1; c < 5; c++) if (cnt[c] > cnt[best]) best = c;
            var owner = g.team.First(x => x.C == best);
            int from = Fire(g, 4);
            var bl = First(g, from, "blast"); int idx = g.ev.IndexOf(bl);
            var firstHit = g.ev.Skip(idx).First(e => e.T == "bosshit" && e.Int("slot") == owner.Slot);
            Assert.AreEqual(JsMath.Round(owner.Atk * 0.5 * cnt[best]), firstHit.Num("d"), 1e-9);
        }

        [Test]
        public void ShatterLeavesShells()
        {
            var g = New(); Pin(g, 4, "shatter");
            var cnt = new int[5]; foreach (var k in g.gems) cnt[k]++;
            int best = 0; for (int c = 1; c < 5; c++) if (cnt[c] > cnt[best]) best = c;
            int shelled = System.Array.IndexOf(g.gems, best);
            g.piece[shelled] = new Piece { K = "shell", N = 2 };
            int from = Fire(g, 4);
            var bl = First(g, from, "blast");
            Assert.IsFalse(bl.Ints("cells").Contains(shelled));
            Assert.AreEqual(cnt[best] - 1, bl.Ints("cells").Count);
        }

        // ---- wash (Mirel, Undertow washed) ----

        [Test]
        public void WashClearsTheBottomRowsAndTheRestDrop()
        {
            var g = New(); Pin(g, 1, "wash", pow: 2);
            var top = g.gems.Take(15).ToArray();
            int from = Fire(g, 1);
            var sp = First(g, from, "special");
            Assert.AreEqual(2, sp.Int("rows"));
            SameCells(Enumerable.Range(15, 10), sp.Ints("cells"));
            var bl = First(g, from, "blast");
            Assert.AreEqual(6, bl.Int("kind"));
            SameCells(Enumerable.Range(15, 10), bl.Ints("cells"));
            var fall = First(g, from, "fall").Ints("fall");
            for (int j = 10; j < 25; j++) Assert.AreEqual(2, fall[j], "cell " + j + " falls two rows");
            Assert.IsNull(g.res);
            Assert.AreEqual(0, g.pendTick);
        }

        [Test]
        public void WashRowsClampAndTakeIceButNotShells()
        {
            var g = New(); Pin(g, 1, "wash", pow: 9);
            Assert.AreEqual(5, First(g, Fire(g, 1), "special").Int("rows"), "rows clamp to the board height");
            g = New(); Pin(g, 1, "wash", pow: 2);
            g.ice[20] = 3; g.piece[21] = new Piece { K = "shell", N = 2 }; g.piece[22] = new Piece { K = "spike", N = 3 };
            int from = Fire(g, 1);
            var bl = First(g, from, "blast");
            Assert.IsTrue(bl.Ints("cells").Contains(20), "iced gems wash away");
            Assert.IsFalse(bl.Ints("cells").Contains(21), "shells stay");
            Assert.IsTrue(bl.Ints("cells").Contains(22));
            Assert.IsTrue(g.piece.All(p => p == null || p.K == "shell"), "the spike goes with its gem");
        }

        // ---- temper (Garro, Sunforge struck) ----

        static readonly int[] GarroTeam = { 1, 1, 2, 2, 1 };   // Garro Sunhammer in slot 3

        [Test]
        public void TemperForgesUpToPowSunGemsIntoBlastsWithNoRush()
        {
            var g = New(GarroTeam); Pin(g, 3, "temper", pow: 3);
            int sun = Count(g, 3);
            int from = Fire(g, 3);
            var sp = First(g, from, "special"); var cells = sp.Ints("cells");
            Assert.AreEqual(System.Math.Min(3, sun), cells.Count);
            var born = g.ev.Skip(from).Where(e => e.T == "born").Select(e => e.Int("j")).ToList();
            foreach (int j in cells) { Assert.IsTrue(born.Contains(j), "a born event for cell " + j); Assert.AreEqual(3, g.gems[j]); Assert.AreEqual(1, g.sg[j]); }
            Assert.AreEqual(0, g.rush); Assert.IsFalse(g.frozen);
        }

        [Test]
        public void TemperNeverForgesASpecialGem()
        {
            var g = New(GarroTeam); Pin(g, 3, "temper", pow: 3);
            var sun = Enumerable.Range(0, 25).Where(j => g.gems[j] == 3).ToList();
            Assume(sun.Count >= 2);
            for (int i = 1; i < sun.Count; i++) g.sg[sun[i]] = 2;   // all Sun gems but one are prisms already
            var cells = First(g, Fire(g, 3), "special").Ints("cells");
            Assert.AreEqual(1, cells.Count); Assert.AreEqual(sun[0], cells[0]);
            Assert.AreEqual(1, g.sg[sun[0]]);
            for (int i = 1; i < sun.Count; i++) Assert.AreEqual(2, g.sg[sun[i]]);
        }

        // ---- rekindle (Brann, Rekindle banked) ----

        static readonly int[] BrannTeam = { 2, 1, 2, 1, 1 };   // Brann Ashward in slot 0

        static Game BrannGame(string[] con = null)
        {
            var g = New(BrannTeam, con: con); Pin(g, 0, "rekindle", pow: 0.7, rest: 0.4, heal: 0.5);
            g.team[1].Hp = 0; g.team[2].Hp = g.team[2].Max - 10;
            return g;
        }

        [Test]
        public void RekindleRaisesTheFallenAndBanksHalfTheSpareHeal()
        {
            var g = BrannGame();
            var sp = First(g, Fire(g, 0), "special");
            Assert.AreEqual(g.team[1].Max * 0.7, g.team[1].Hp, 1e-9, "the fallen come back at 70%");
            Assert.AreEqual(0, g.team[1].Shield, "with no shield");
            Assert.AreEqual(g.team[2].Max, g.team[2].Hp, 1e-9);
            Assert.AreEqual((g.team[2].Max * 0.4 - 10) * 0.5, g.team[2].Shield, 1e-9, "the spare heal of a hurt hero, halved");
            Assert.AreEqual(g.team[3].Max * 0.2, g.team[3].Shield, 1e-9, "a full hero banks half the heal");
            SameCells(new[] { 0, 2, 3, 4 }, sp.Ints("banked"));
        }

        [Test]
        public void RekindleShieldDoesNotStackWithItself()
        {
            var g = BrannGame();
            Fire(g, 0);
            double once = g.team[3].Shield;
            Fire(g, 0);
            Assert.AreEqual(once, g.team[3].Shield, 1e-9);
        }

        [Test]
        public void RekindleHonoursHealsDoHalf()
        {
            var g = BrannGame(new[] { "halfheal" });
            Fire(g, 0);
            Assert.AreEqual(g.team[1].Max * 0.35, g.team[1].Hp, 1e-9);
            Assert.AreEqual(g.team[3].Max * 0.1, g.team[3].Shield, 1e-9, "half the heal, half of it banked");
        }

        [Test]
        public void RekindleWithHealZeroBanksNothing()
        {
            var g = BrannGame(); g.team[0].Sp.Heal = 0;
            var sp = First(g, Fire(g, 0), "special");
            Assert.AreEqual(0, sp.Ints("banked").Count);
            Assert.IsTrue(g.team.All(x => x.Shield == 0));
        }

        // ---- nukex (Oska, Riptide): counts at most Data.RiptideCap gems of her colour (docs/abilities-new.md) ----

        // count gems of colour c first, then the other four colours in turn
        static void FillBoard(Game g, int c, int count)
        {
            var other = Enumerable.Range(0, 5).Where(k => k != c).ToArray();
            for (int j = 0; j < g.gems.Length; j++) g.gems[j] = j < count ? c : other[(j + j / 5) % other.Length];
        }

        [Test]
        public void RiptideCountsAtMostEightGems()
        {
            Assert.AreEqual(8, Data.RiptideCap, "the code default");
            var g = New(); Pin(g, 1, "nukex", pow: 6, heal: 0); int c = g.team[1].C;
            FillBoard(g, c, 10);
            Assert.AreEqual(10, Count(g, c));
            var sp = First(g, Fire(g, 1), "special");
            Assert.AreEqual("nukex", sp.Str("kind"));
            Assert.AreEqual(8, sp.Int("n"), "10 gems of her colour count as 8");
        }

        [Test]
        public void RiptideBelowTheCapCountsEveryGem()
        {
            var g = New(); Pin(g, 1, "nukex", pow: 6, heal: 0); int c = g.team[1].C;
            FillBoard(g, c, 5);
            var sp = First(g, Fire(g, 1), "special");
            Assert.AreEqual(5, sp.Int("n"));
        }

        // ---- the careful bot with tap to fire casts every new kind and finishes its fights ----

        [Test]
        public void CarefulBotUsesEveryNewKind()
        {
            var seen = new System.Collections.Generic.HashSet<string>(); int locks = 0, won = 0;
            // Brann, Mirel, Lio, Garro, Wren: all five new kinds in one team (the code defaults since the 15 Dec switch)
            var team = new[] { 2, 1, 2, 2, 1 };
            for (int seed = 1; seed <= 4; seed++)
            {
                var bot = new HeroesBot { Lab = Lab.Parse("tapfire"), Boss = 0, Log = _ => locks++ };
                bot.AfterStep = g =>
                {
                    if (g.made == 0 && g.team[2].Sp.Kind != "feed")   // pin the new set whatever the data says
                        foreach (var (slot, kind, pow, heal) in new[] { (0, "rekindle", 0.7, 0.5), (1, "wash", 2.0, 0.0), (2, "feed", 0.0, 0.0), (3, "temper", 3.0, 0.0), (4, "shatter", 0.0, 0.0) })
                        { var h = g.team[slot]; h.Sp = h.Sp.Clone(); h.Sp.Kind = kind; h.Sp.Pow = pow; h.Sp.Heal = heal; if (kind == "rekindle") h.Sp.Rest = 0.4; }
                    foreach (var e in g.ev) if (e.T == "special") seen.Add(e.Str("kind"));
                };
                var r = bot.Run(seed * 7919, TeamPick.Picks(team), true);
                Assert.IsFalse(r.outOfTime, "seed " + seed + " ran out of steps");
                if (r.won) won++;
            }
            foreach (var k in new[] { "feed", "shatter", "wash", "temper", "rekindle" }) Assert.IsTrue(seen.Contains(k), k + " was never cast");
            Assert.AreEqual(0, locks, "the bot found no swap");
            Assert.Greater(won, 0, "the bot won none of four solo fights");
        }

        static void Assume(bool ok) { if (!ok) Assert.Fail("the seed's board does not fit this test; pick another seed"); }

        static void SameCells(System.Collections.Generic.IEnumerable<int> want, System.Collections.Generic.IEnumerable<int> got) =>
            Assert.AreEqual(string.Join(",", want), string.Join(",", got));
    }
}
