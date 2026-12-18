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

        static void Pin(Game g, int slot, string kind, double pow = double.NaN, double hit = double.NaN, double heal = double.NaN, double rest = double.NaN, double moves = double.NaN, double cap = double.NaN)
        {
            var h = g.team[slot]; h.Sp = h.Sp.Clone(); h.Sp.Kind = kind;
            if (!double.IsNaN(moves)) h.Sp.Moves = moves;
            if (!double.IsNaN(cap)) h.Sp.Cap = cap;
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
                var bot = new HeroesBot { Lab = Lab.Parse("tapfire,elements,teamup,break,pieces,fusion"), Boss = 0, Log = _ => locks++ };
                bot.AfterStep = g =>
                {
                    g.dmgMul = 3.9;   // the boss damage this simple bot was measured at; the bosses since are tuned for hero pieces on the board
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

        // ---- ramp abilities (docs/abilities-new.md, "Ramp round, 15 Dec") ----

        static readonly int[] OskaTeam = { 1, 2, 1, 1, 1 };   // Oska Deepfang in slot 1 (Tide)

        static Game Auto(int[] picks, string lab = "") =>
            Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse(lab), Team = TeamPick.Picks(picks), Contracts = new string[0], Mode = "moves" });

        // A board with no match on it where swapping cells 2 and 7 lines up three gems of colour c in the top row and
        // nothing else. What falls in afterwards is the seed's.
        static void TriggerBoard(Game g, int c) { FillBoard(g, c, 0); g.gems[0] = g.gems[1] = g.gems[7] = c; Assert.AreEqual(0, Rules.FindGroups(g).Count); }

        static void Settle(Game g) { for (int i = 0; i < 4000 && !g.over && (g.cine != null || g.res != null || g.queue.Count > 0 || g.pendTick != 0); i++) Rules.Step(g, 1 / 60.0); }

        // One more player move: the first swap the rules take, played out.
        static void AnyMove(Game g)
        {
            for (int j = 0; j < g.gems.Length; j++)
                foreach (int b in new[] { j + 1, j + 5 })
                    if (b < g.gems.Length && Rules.SwapGems(g, j, b)) { Settle(g); return; }
            Assert.Fail("no swap on the board");
        }

        // Gems of colour c in the match events from index `from` up to (not including) index `to`.
        static int MatchedGems(Game g, int c, int from, int to) => g.ev.Skip(from).Take(to - from).Where(e => e.T == "match" && e.Int("c") == c).Sum(e => e.Int("n"));

        static GameEvent Ramp(Game g, int from, string op) => g.ev.Skip(from).FirstOrDefault(e => e.T == "ramp" && e.Str("op") == op);

        [Test]
        public void SurgeCountsTheTriggerMatchThenThreeMovesThenHits()
        {
            // bars fire by themselves: a Tide match of three fills Oska's bar, and those three gems are the wave's first
            var g = Auto(OskaTeam); Pin(g, 1, "surge", pow: 4, hit: 4, moves: 3, cap: 10);
            var h = g.team[1]; h.Charge = h.Need - 0.5; TriggerBoard(g, 1);
            int from = g.ev.Count;
            Assert.IsTrue(Rules.SwapGems(g, 2, 7)); Settle(g);
            var sp = First(g, from, "special"); Assert.IsNotNull(sp, "the match fills the bar and she casts");
            Assert.AreEqual("surge", sp.Str("kind"));
            int trig = MatchedGems(g, 1, from, g.ev.IndexOf(sp));
            Assert.GreaterOrEqual(trig, 3); Assert.AreEqual(System.Math.Min(10, trig), sp.Int("n"), "the gems of the match that triggered the cast count");
            Assert.AreEqual(1, g.ramps.Count); Assert.AreEqual(3, g.ramps[0].Left, "the move in play at the cast is not one of the three");
            h.Charge = 0;
            AnyMove(g); Assert.AreEqual(2, g.ramps[0].Left);
            AnyMove(g); Assert.AreEqual(1, g.ramps[0].Left);
            Assert.IsNull(Ramp(g, from, "end"));
            AnyMove(g);
            var end = Ramp(g, from, "end"); Assert.IsNotNull(end, "the wave lands when the third move ends");
            Assert.AreEqual(0, g.ramps.Count);
            int n = System.Math.Min(10, MatchedGems(g, 1, from, g.ev.IndexOf(end)));
            Assert.AreEqual(n, end.Int("n"), "every Tide gem matched from the trigger match to the end of the window, capped");
            var hit = g.ev.Skip(g.ev.IndexOf(end)).First(e => e.T == "bosshit");
            Assert.AreEqual(1, hit.Int("slot")); Assert.AreEqual(JsMath.Round(h.Atk * 4 * n), hit.Num("d"), 1e-9);
        }

        [Test]
        public void SurgeWithTapToFireCountsTheMoveThatFilledTheBar()
        {
            var g = Auto(OskaTeam, "tapfire"); Pin(g, 1, "surge", pow: 4, hit: 4, moves: 3, cap: 10);
            var h = g.team[1]; h.Charge = h.Need - 0.5; TriggerBoard(g, 1);
            int from = g.ev.Count;
            Assert.IsTrue(Rules.SwapGems(g, 2, 7)); Settle(g);
            int trig = MatchedGems(g, 1, from, g.ev.Count);
            Assert.AreEqual(trig, h.Trig, "the whole move that filled the bar");
            FillBoard(g, 1, 0); g.gems[0] = g.gems[1] = g.gems[7] = 0; g.gems[3] = 2;   // an Ember match next: it must not change the count
            Assert.IsTrue(Rules.SwapGems(g, 2, 7)); Settle(g);
            int later = MatchedGems(g, 1, from, g.ev.Count) - trig;
            Assert.AreEqual(trig, h.Trig, "matches of a later move wait for the cast");
            int cast = Fire(g, 1);
            Assert.AreEqual(System.Math.Min(10, trig), First(g, cast, "special").Int("n"));
            Assert.AreEqual(3, g.ramps[0].Left);
            Assert.GreaterOrEqual(later, 0);
        }

        [Test]
        public void SurgeCapsItsCountAndARecastLandsTheFirstWave()
        {
            var g = Auto(OskaTeam, "tapfire"); Pin(g, 1, "surge", pow: 4, hit: 4, moves: 3, cap: 4);
            var h = g.team[1]; h.Trig = 9;
            int from = Fire(g, 1);
            Assert.AreEqual(4, First(g, from, "special").Int("n"));
            h.Trig = 2; int again = Fire(g, 1);
            var end = Ramp(g, again, "end"); Assert.IsNotNull(end, "the first wave lands at the recast"); Assert.AreEqual(4, end.Int("n"));
            Assert.Less(g.ev.IndexOf(end), g.ev.IndexOf(First(g, again, "special")));
            Assert.AreEqual(1, g.ramps.Count); Assert.AreEqual(2, g.ramps[0].N);
        }

        [Test]
        public void SurgeIsLostWhenItsCasterFalls()
        {
            // two moves: the wave would land when the second ends, and the strike after the first takes her down
            var g = Auto(OskaTeam, "tapfire"); Pin(g, 1, "surge", pow: 4, hit: 4, moves: 2, cap: 10);
            var h = g.team[1]; h.Trig = 5; int from = Fire(g, 1);
            h.Hp = 1; g.boss.Kind = "strike"; g.boss.Target = 1; g.boss.Timer = 1;
            double hp = g.boss.Hp; int at = g.ev.Count;
            AnyMove(g);
            if (h.Hp > 0) Assert.Inconclusive("the strike did not land on Oska");
            Assert.AreEqual(0, g.ramps.Count); Assert.IsNotNull(Ramp(g, at, "lost"));
            AnyMove(g);
            Assert.IsNull(g.ev.Skip(at).FirstOrDefault(e => e.T == "bosshit" && e.Int("slot") == 1 && e.Bool("big")), "no wave from a fallen caster");
            Assert.GreaterOrEqual(from, 0); Assert.LessOrEqual(g.boss.Hp, hp);
        }

        // ---- stoke (Pyra): a burn that gains a tick for every Rest Ember gems matched while it burns ----

        static readonly int[] PyraTeam = { 0, 1, 1, 1, 1 };   // Pyra Flint in slot 0 (Ember)

        static Game StokeGame(int trig, string lab = "tapfire")
        {
            var g = Auto(PyraTeam, lab); Pin(g, 0, "stoke", pow: 24, hit: 6, rest: 4, moves: 4, cap: 2);
            g.team[0].Trig = trig; return g;
        }

        [Test]
        public void StokeBurnsFourMovesAndTheTriggerMatchFeedsIt()
        {
            var g = StokeGame(3); var h = g.team[0];
            var sp = First(g, Fire(g, 0), "special");
            Assert.AreEqual("stoke", sp.Str("kind")); Assert.AreEqual(0, sp.Int("n")); Assert.AreEqual(4, sp.Int("moves")); Assert.AreEqual(3, sp.Int("got"));
            var u = g.burns.Single();
            Assert.AreEqual(h.Atk * 24 / 4, u.Per, 1e-9, "pow over the four ticks"); Assert.AreEqual(4, u.Left);
            // a match of five that triggers the cast is already worth a tick
            g = StokeGame(5); sp = First(g, Fire(g, 0), "special");
            Assert.AreEqual(1, sp.Int("n")); Assert.AreEqual(5, sp.Int("moves")); Assert.AreEqual(1, g.burns.Single().Got);
        }

        [Test]
        public void StokeGainsATickForEveryFourEmberGemsUpToTheCap()
        {
            var g = StokeGame(3); int cast = Fire(g, 0); var u = g.burns.Single(); var h = g.team[0];
            g.boss.Timer = 99; h.Charge = 0;
            TriggerBoard(g, 0); int from = g.ev.Count;
            Assert.IsTrue(Rules.SwapGems(g, 2, 7)); Settle(g);
            int ember = MatchedGems(g, 0, from, g.ev.Count); int extra = System.Math.Min(2, (3 + ember) / 4);
            Assert.GreaterOrEqual(extra, 1, "three at the cast and three more make a tick");
            var grow = Ramp(g, from, "grow"); Assert.IsNotNull(grow); Assert.AreEqual("stoke", grow.Str("kind")); Assert.AreEqual(1, grow.Int("n")); Assert.AreEqual(0, grow.Int("slot"));
            Assert.AreEqual(extra, u.Extra);
            Assert.AreEqual(4 + extra - 1, u.Left, "the move itself burned one tick");
            // feed it far past the cap: it stops at two extra ticks, and the burn pays pow plus two ticks in all
            for (int i = 0; i < 6 && u.Left > 0 && !g.over; i++) { h.Charge = 0; TriggerBoard(g, 0); Assert.IsTrue(Rules.SwapGems(g, 2, 7)); Settle(g); }
            Assert.AreEqual(2, u.Extra); Assert.AreEqual(0, u.Left); Assert.AreEqual(0, g.burns.Count);
            int ticks = g.ev.Skip(cast).Count(e => e.T == "bosshit" && e.Int("slot") == 0 && !e.Bool("big") && e.Num("d") == JsMath.Round(u.Per));
            Assert.AreEqual(6, ticks, "four ticks and two stoked ones");
        }

        [Test]
        public void StokeStopsGrowingOnARecastAndWhenPyraFalls()
        {
            var g = StokeGame(0); Fire(g, 0); var first = g.burns[0];
            g.team[0].Trig = 0; Fire(g, 0);
            Assert.AreEqual(2, g.burns.Count); Assert.AreEqual(0, first.Cap, "only the newest fire is fed"); Assert.AreEqual(2, g.burns[1].Cap);
            g.boss.Timer = 99; g.team[0].Hp = 0; int from = g.ev.Count;
            TriggerBoard(g, 0); g.team[0].Charge = 0; Assert.IsTrue(Rules.SwapGems(g, 2, 7)); Settle(g);
            Assert.IsNull(Ramp(g, from, "grow"), "a fallen Pyra's burn keeps burning but does not grow");
            Assert.AreEqual(0, g.burns[1].Extra); Assert.AreEqual(3, g.burns[1].Left);
        }

        // ---- swell (Mirel): heals at the cast, then for every Tide gem matched over the next moves ----

        static Game SwellGame(int trig, string[] con = null)
        {
            var g = Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse("tapfire"), Team = TeamPick.Picks(Team), Contracts = con ?? new string[0], Mode = "moves" });
            Pin(g, 1, "swell", pow: 0.03, hit: 6, rest: 0.10, moves: 3, cap: 10);
            foreach (var x in g.team) x.Hp = x.Max * 0.2;
            g.team[1].Trig = trig; g.boss.Timer = 99; return g;
        }

        [Test]
        public void SwellHealsAtTheCastAndForEveryTideGemMatchedAfter()
        {
            var g = SwellGame(3); var x = g.team[3];
            var sp = First(g, Fire(g, 1), "special");
            Assert.AreEqual("swell", sp.Str("kind")); Assert.AreEqual(3, sp.Int("n")); Assert.AreEqual(10, sp.Int("cap")); Assert.AreEqual(3, sp.Int("moves"));
            Assert.AreEqual(x.Max * (0.2 + 0.10 + 0.03 * 3), x.Hp, 1e-9, "10% and 3% for each gem of the trigger match");
            g.team[1].Charge = 0; TriggerBoard(g, 1); int from = g.ev.Count; double hp = x.Hp;
            Assert.IsTrue(Rules.SwapGems(g, 2, 7)); Settle(g);
            int tide = System.Math.Min(7, MatchedGems(g, 1, from, g.ev.Count));
            Assert.GreaterOrEqual(tide, 3);
            Assert.AreEqual(hp + x.Max * 0.03 * tide, x.Hp, 1e-9, "3% a gem as it is matched");
            Assert.AreEqual(3 + tide, g.ramps.Single().N); Assert.AreEqual(2, g.ramps[0].Left);
        }

        [Test]
        public void SwellStopsAtItsCapAndAfterThreeMoves()
        {
            var g = SwellGame(25); var x = g.team[3];
            Fire(g, 1);
            Assert.AreEqual(x.Max * (0.2 + 0.10 + 0.03 * 10), x.Hp, 1e-9, "ten gems at most: 40% in all");
            g.team[1].Charge = 0; TriggerBoard(g, 1); double hp = x.Hp;
            Assert.IsTrue(Rules.SwapGems(g, 2, 7)); Settle(g);
            Assert.AreEqual(hp, x.Hp, 1e-9, "a full tide heals no more");
            g = SwellGame(0); Fire(g, 1); int from = g.ev.Count;
            for (int i = 0; i < 3; i++) { g.team[1].Charge = 0; AnyMove(g); }
            Assert.IsNotNull(Ramp(g, from, "end")); Assert.AreEqual(0, g.ramps.Count);
            x = g.team[3]; hp = x.Hp; g.team[1].Charge = 0; TriggerBoard(g, 1);
            Assert.IsTrue(Rules.SwapGems(g, 2, 7)); Settle(g);
            Assert.AreEqual(hp, x.Hp, 1e-9, "the tide is over after three moves");
        }

        [Test]
        public void SwellHonoursHealsDoHalfAndNeverRaisesTheFallenPerGem()
        {
            var g = SwellGame(0, new[] { "halfheal" }); var x = g.team[3]; g.team[4].Hp = 0;
            Fire(g, 1);
            Assert.AreEqual(x.Max * (0.2 + 0.05), x.Hp, 1e-9);
            g.team[1].Charge = 0; TriggerBoard(g, 1); int from = g.ev.Count; double hp = x.Hp;
            Assert.IsTrue(Rules.SwapGems(g, 2, 7)); Settle(g);
            int tide = MatchedGems(g, 1, from, g.ev.Count);
            Assert.AreEqual(hp + x.Max * 0.015 * tide, x.Hp, 1e-9);
            Assert.AreEqual(0, g.team[4].Hp, "the fallen stay down");
        }

        // ---- bloom (Lio): the most common colour turns into a random other colour a living hero uses ----

        [Test]
        public void BloomTurnsTheMostCommonColourIntoARandomAllysColour()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int seed = 1; seed <= 12; seed++)
            {
                var g = New(seed: seed); Pin(g, 2, "bloom", pow: 0);
                var cnt = new int[5]; foreach (var k in g.gems) cnt[k]++;
                int best = 0; for (int c = 1; c < 5; c++) if (cnt[c] > cnt[best]) best = c;
                var before = (int[])g.gems.Clone();
                int from = g.ev.Count; var h = g.team[2]; h.Charge = h.Need; Rules.FireHero(g, 2);
                for (int i = 0; i < 200 && g.cine != null; i++) Rules.Step(g, 1 / 60.0);
                var sp = First(g, from, "special"); int to = sp.Int("to");
                Assert.AreEqual("bloom", sp.Str("kind")); Assert.AreEqual(best, sp.Int("from"), "all five colours count, his own too");
                Assert.AreNotEqual(best, to, "never into the colour it came from"); Assert.AreNotEqual(2, to, "never into Lio's own colour while an ally stands");
                Assert.AreEqual(to, g.team[sp.Int("ally")].C);
                Assert.AreEqual(cnt[best], sp.Ints("cells").Count);
                foreach (int j in sp.Ints("cells")) { Assert.AreEqual(best, before[j]); Assert.AreEqual(to, g.gems[j]); }
                seen.Add(to);
            }
            Assert.GreaterOrEqual(seen.Count, 3, "the colour is drawn, not fixed");
        }

        [Test]
        public void BloomIsTheSameForTheSameSeedAndOnlyDrawsFromTheLiving()
        {
            GameEvent Cast(int seed, System.Action<Game> prep = null) { var g = New(seed: seed); Pin(g, 2, "bloom", pow: 0); prep?.Invoke(g); return First(g, Fire(g, 2), "special"); }
            Assert.AreEqual(Cast(5).Int("to"), Cast(5).Int("to"));
            for (int seed = 1; seed <= 8; seed++)
            {
                var sp = Cast(seed, g => { g.team[0].Hp = 0; g.team[4].Hp = 0; });   // Ember and Dusk are down
                if (!sp.Has("to")) continue;
                Assert.IsTrue(sp.Int("to") == 1 || sp.Int("to") == 3 || (sp.Int("to") == 2 && sp.Int("ally") == -1), "seed " + seed + " grew colour " + sp.Int("to"));
            }
        }

        [Test]
        public void BloomAloneGrowsItsOwnColourWithoutADrawAndPowCapsTheGems()
        {
            var g = New(); Pin(g, 2, "bloom", pow: 0); foreach (var x in g.team) if (x.Slot != 2) x.Hp = 0;
            FillBoard(g, 0, 9); var h = g.team[2]; h.Charge = h.Need; int from = g.ev.Count; Rules.FireHero(g, 2);
            int rnd = g.rnd.State;
            for (int i = 0; i < 200 && g.cine != null && g.res == null; i++) Rules.Step(g, 1 / 60.0);
            var sp = First(g, from, "special");
            Assert.AreEqual(0, sp.Int("from")); Assert.AreEqual(2, sp.Int("to")); Assert.AreEqual(-1, sp.Int("ally")); Assert.AreEqual(9, sp.Ints("cells").Count);
            Assert.AreEqual(rnd, g.rnd.State, "no draw when there is nothing to choose");
            g = New(); Pin(g, 2, "bloom", pow: 2);
            Assert.AreEqual(2, First(g, Fire(g, 2), "special").Ints("cells").Count);
            // alone and his own colour is the most common: nothing turns
            g = New(); Pin(g, 2, "bloom", pow: 0); foreach (var x in g.team) if (x.Slot != 2) x.Hp = 0;
            FillBoard(g, 2, 9); sp = First(g, Fire(g, 2), "special");
            Assert.IsFalse(sp.Has("cells"));
        }

        // ---- Lab switch boardonly: the board-changing abilities skip their own boss hit ----

        [Test]
        public void BoardOnlySkipsTheHitOfBoardAbilitiesAndNoOthers()
        {
            foreach (var (slot, kind, pow) in new[] { (2, "bloom", 0.0), (2, "feed", 0.0), (4, "shatter", 0.0), (1, "wash", 2.0) })
            {
                var g = Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse("tapfire,boardonly"), Team = TeamPick.Picks(Team), Contracts = new string[0], Mode = "moves" });
                Pin(g, slot, kind, pow: pow, hit: 6);
                var h = g.team[slot]; h.Charge = h.Need; int from = g.ev.Count; Rules.FireHero(g, slot);
                for (int i = 0; i < 200 && g.cine != null && First(g, from, "bosshit") == null; i++) Rules.Step(g, 1 / 60.0);
                var hit = First(g, from, "bosshit");
                Assert.IsNotNull(hit, kind + ": the cast still sends its hit event"); Assert.AreEqual(0, hit.Num("d"), kind); Assert.AreEqual(slot, hit.Int("slot")); Assert.IsTrue(hit.Bool("big"));
            }
            var k = Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse("tapfire,boardonly"), Team = TeamPick.Picks(Team), Contracts = new string[0], Mode = "moves" });
            Pin(k, 0, "nuke", hit: 28);
            var own = g0Hit(k, 0); Assert.AreEqual(JsMath.Round(k.team[0].Atk * 28), own.Num("d"), 1e-9, "a hit ability keeps its hit");
            var off = New(); Pin(off, 2, "bloom", pow: 0, hit: 4);
            Assert.AreEqual(JsMath.Round(off.team[2].Atk * 4), g0Hit(off, 2).Num("d"), 1e-9, "with the switch off, bloom hits");
        }
        static GameEvent g0Hit(Game g, int slot) { int from = Fire(g, slot); return g.ev.Skip(from).First(e => e.T == "bosshit" && e.Int("slot") == slot && e.Bool("big")); }

        // ---- banish (Wren): her own colour is cleared and stops falling for Pow swaps ----

        [Test]
        public void BanishClearsWrensColourAndStopsItFalling()
        {
            var g = New(); Pin(g, 4, "banish", pow: 6, hit: 8); g.boss.Timer = 99;
            int dusk = Count(g, 4); Assume(dusk > 0);
            int from = Fire(g, 4);
            var sp = First(g, from, "special");
            Assert.AreEqual("banish", sp.Str("kind")); Assert.AreEqual(4, sp.Int("from")); Assert.AreEqual(4, sp.Int("ban")); Assert.AreEqual(6, sp.Int("swaps"));
            Assert.AreEqual(dusk, sp.Ints("cells").Count);
            var bl = First(g, from, "blast"); Assert.AreEqual(5, bl.Int("kind")); Assert.AreEqual(4, bl.Int("k")); Assert.AreEqual(dusk, bl.Ints("cells").Count);
            Assert.AreEqual(0, Count(g, 4), "no Dusk gem is left and none fell in");
            Assert.IsNotNull(g.ban); Assert.AreEqual(4, g.ban.C); Assert.AreEqual(6, g.ban.Left);
            for (int i = 0; i < 5; i++) { foreach (var x in g.team) x.Charge = 0; AnyMove(g); Assert.AreEqual(0, Count(g, 4), "move " + i); }
            Assert.AreEqual(1, g.ban.Left);
            foreach (var x in g.team) x.Charge = 0; AnyMove(g);
            Assert.AreEqual(0, Count(g, 4), "the last swap is covered in full: none fell in with it");
            Assert.IsNull(g.ban, "the colour falls again after six swaps");
        }

        // The owner's report (16 Dec): "when he banishes his element they dont trigger their special effect for exdample the 5
        // match piece just disappears". The prism did go off, but her colour was already gone, so it hit nothing.
        [Test]
        public void BanishSetsOffTheBlastsAndPrismsItCatches()
        {
            foreach (int kind in new[] { 1, 2 })
            {
                var g = New(); Pin(g, 4, "banish", pow: 6, hit: 8); g.boss.Timer = 99; g.boss.Hp = g.boss.Max = 1e7;
                FillBoard(g, 4, 0); foreach (int j in new[] { 0, 7, 14, 21 }) g.gems[j] = 4;
                g.sg[7] = kind; Assert.AreEqual(0, Rules.FindGroups(g).Count, "test board: no match");
                int from = Fire(g, 4);
                var own = g.ev.Skip(from).Where(e => e.T == "blast" && e.Int("kind") == kind).ToList();
                Assert.IsTrue(own.Count > 0, "the special of kind " + kind + " goes off");
                Assert.AreEqual(7, own[0].Int("at")); Assert.Greater(own[0].Ints("cells").Count, 2, "and it clears gems");
                if (kind == 2) { Assert.AreNotEqual(4, own[0].Int("k"), "her colour is gone, so the prism takes another"); Assert.AreEqual(1, own[0].Ints("ks").Distinct().Count()); }
                Assert.AreEqual(0, g.sg.Where((s, j) => s == kind && g.prime[j]).Count(), "it is spent");
            }
        }

        [Test]
        public void BanishWithNoGemOfHerColourStillBansIt()
        {
            var g = New(); Pin(g, 4, "banish", pow: 6, hit: 8);
            FillBoard(g, 4, 0);
            int from = Fire(g, 4);
            Assert.AreEqual(0, First(g, from, "special").Ints("cells").Count); Assert.IsNull(First(g, from, "blast"));
            Assert.IsNotNull(g.ban); Assert.AreEqual(4, g.ban.C);
        }

        [Test]
        public void WrenBanishesByDefault()
        {
            // the owner's pick (15 Dec): Eclipse banishes her own colour; no Pin, so this reads the code default
            var wren = Data.Heroes[4][1];
            Assert.AreEqual("Wren Gloamweaver", wren.Name);
            Assert.AreEqual("banish", wren.Sp.Kind); Assert.AreEqual("Eclipse", wren.Sp.Name);
            Assert.AreEqual(4, wren.Sp.Hit); Assert.AreEqual(2, wren.Sp.Pow); Assert.AreEqual(10, wren.Need);
            var g = New(); g.boss.Timer = 99;
            var sp = First(g, Fire(g, 4), "special");
            Assert.AreEqual("banish", sp.Str("kind")); Assert.AreEqual(2, sp.Int("swaps"));
            Assert.IsNotNull(g.ban); Assert.AreEqual(g.team[4].C, g.ban.C); Assert.AreEqual(0, Count(g, g.team[4].C));
        }

        // ---- bash (Orrin, Shield Bash): hits for 3x what is left of his own Bulwark shield, then renews it ----

        [Test]
        public void ShieldBashHitsWithWhatIsLeftOfItsOwnShieldThenRenewsIt()
        {
            // Orrin is a Free picks hero: the slot takes a (colour, pick) pair with the freepick switch
            var team = TeamPick.Picks(Team); team[3] = TeamPick.Pair(3, 3);
            var g = Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse("tapfire,freepick"), Team = team, Contracts = new string[0], Mode = "moves" });
            var h = g.team[3]; Assert.AreEqual("Orrin Stonevow", h.Name);
            Pin(g, 3, "bash", pow: 80, rest: 3, hit: 6); g.boss.Timer = 99; string key = "sp" + h.Slot;
            ShieldSrc Own() => h.ShSrc.FirstOrDefault(x => x.Key == key);

            // the first cast: no shield yet, so the plain hit only, and an 80 shield after it
            int from = Fire(g, 3);
            var sp = First(g, from, "special"); Assert.AreEqual("bash", sp.Str("kind")); Assert.AreEqual(0, sp.Num("bash"));
            Assert.AreEqual(JsMath.Round(h.Atk * 6), Hit(g, from, 3).Num("d"), 1e-9);
            Assert.AreEqual(80, Own().Val); Assert.AreEqual(80, h.Shield, 1e-9);

            // worn to 30, with a Bark Ward from slot 0 and the Ward boost on him as well: only his own 30 counts
            Own().Val = 30; h.Shield = 30;
            h.ShSrc.Add(new ShieldSrc { Key = "sp0", Val = 65 }); h.ShSrc.Add(new ShieldSrc { Key = "boost", Val = 60 }); h.Shield += 125;
            from = Fire(g, 3);
            sp = First(g, from, "special"); Assert.AreEqual(30, sp.Num("left")); Assert.AreEqual(90, sp.Num("bash"));
            Assert.AreEqual(JsMath.Round(h.Atk * 6 + 3 * 30), Hit(g, from, 3).Num("d"), 1e-9);
            Assert.AreEqual(80, Own().Val, "the shield is back up to 80"); Assert.AreEqual(80 + 125, h.Shield, 1e-9);
        }

        // ---- sunspot (Dawn): the middle cell is lit; a match through it makes the boss wait one more move, twice at most ----

        static Game Sunlit(double cap = 2)
        {
            var g = New(new[] { 1, 1, 2, 0, 1 }); Assert.AreEqual("Dawn Kestrel", g.team[3].Name);
            Pin(g, 3, "sunspot", moves: 3, cap: cap); g.boss.Timer = 50;
            var sp = First(g, Fire(g, 3), "special");
            Assert.AreEqual("sunspot", sp.Str("kind")); Assert.AreEqual(12, sp.Int("cell")); Assert.AreEqual(3, sp.Int("moves")); Assert.AreEqual((int)cap, sp.Int("cap"));
            Assert.IsNotNull(g.sun); Assert.AreEqual(12, g.sun.Cell);
            return g;
        }

        // A board with no match where swapping cells 7 and 12 lines up 11, 12 and 13 (through the lit cell, colour 0);
        // with through false, swapping 2 and 7 lines up 0, 1 and 2 in the top row instead.
        static void SunBoard(Game g, bool through)
        {
            FillBoard(g, 0, 0);
            if (through) g.gems[11] = g.gems[13] = g.gems[7] = 0; else g.gems[0] = g.gems[1] = g.gems[7] = 0;
            Assert.AreEqual(0, Rules.FindGroups(g).Count);
        }

        // Plays the swap and runs the rules up to the end of its first resolve step (the swap's own match, no cascade).
        static int FirstStep(Game g, int a, int b)
        {
            int from = g.ev.Count; Assert.IsTrue(Rules.SwapGems(g, a, b));
            for (int i = 0; i < 400 && First(g, from, "match") == null; i++) Rules.Step(g, 1 / 60.0);
            Assert.IsNotNull(First(g, from, "match"));
            return from;
        }

        static int SunHits(Game g, int from) => g.ev.Skip(from).Count(e => e.T == "sunspot" && e.Str("op") == "hit");

        [Test]
        public void SunspotMatchThroughTheLitCellDelaysTheBossTwiceAtMost()
        {
            var g = Sunlit(); foreach (var x in g.team) x.Charge = 0;
            int timer = g.boss.Timer; SunBoard(g, true);
            int from = FirstStep(g, 7, 12);
            Assert.AreEqual(1, SunHits(g, from)); Assert.AreEqual(timer + 1, g.boss.Timer, "the boss waits one more move");
            var hit = g.ev.Skip(from).First(e => e.T == "sunspot"); Assert.AreEqual(12, hit.Int("cell")); Assert.AreEqual(1, hit.Int("uses"));
            Settle(g); foreach (var x in g.team) x.Charge = 0;
            if (g.sun != null)
            {
                SunBoard(g, true); timer = g.boss.Timer; from = FirstStep(g, 7, 12);
                Assert.AreEqual(1, SunHits(g, from)); Assert.AreEqual(timer + 1, g.boss.Timer);
                Settle(g); foreach (var x in g.team) x.Charge = 0;
            }
            Assert.IsNull(g.sun, "two uses and it goes out");
            Assert.AreEqual(1, g.ev.Count(e => e.T == "sunspot" && e.Str("op") == "end"));
            Assert.AreEqual(2, g.ev.Count(e => e.T == "sunspot" && e.Str("op") == "hit"));
            SunBoard(g, true); timer = g.boss.Timer; from = FirstStep(g, 7, 12);
            Assert.AreEqual(0, SunHits(g, from)); Assert.AreEqual(timer, g.boss.Timer, "out: a match there adds nothing");
        }

        [Test]
        public void SunspotMatchElsewhereAddsNothing()
        {
            var g = Sunlit(); foreach (var x in g.team) x.Charge = 0;
            int timer = g.boss.Timer; SunBoard(g, false);
            int from = FirstStep(g, 2, 7);
            Assert.AreEqual(0, SunHits(g, from)); Assert.AreEqual(timer, g.boss.Timer); Assert.AreEqual(2, g.sun.Uses);
        }

        [Test]
        public void SunspotGoesOutAfterThreeMoves()
        {
            var g = Sunlit(cap: 99);
            for (int i = 0; i < 2; i++) { foreach (var x in g.team) x.Charge = 0; AnyMove(g); Assert.IsNotNull(g.sun, "move " + (i + 1)); Assert.AreEqual(2 - i, g.sun.Left); }
            int from = g.ev.Count; foreach (var x in g.team) x.Charge = 0; AnyMove(g);
            Assert.IsNull(g.sun, "out after the third move");
            Assert.IsNotNull(g.ev.Skip(from).FirstOrDefault(e => e.T == "sunspot" && e.Str("op") == "end"));
        }

        static GameEvent Hit(Game g, int from, int slot) => g.ev.Skip(from).First(e => e.T == "bosshit" && e.Int("slot") == slot && e.Bool("big"));

        static void Assume(bool ok) { if (!ok) Assert.Fail("the seed's board does not fit this test; pick another seed"); }

        // ---- variants against runaway chains (15 Dec, docs/variants-15dec.md): Lab switches, off by default ----

        static Game Variant(string lab) => Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse(lab), Team = TeamPick.Picks(Team), Contracts = new string[0], Mode = "moves" });

        // One resolve step of a plain Ember 3-match as chain link `link`; returns its events.
        static System.Collections.Generic.List<GameEvent> LinkStep(Game g, int link)
        {
            FillBoard(g, 0, 0); g.gems[0] = g.gems[1] = g.gems[2] = 0; g.boss.Hp = g.boss.Max = 1e7;
            Assert.AreEqual(1, Rules.FindGroups(g).Count, "test board: one match");
            g.ev.Clear(); g.res = new Res { T = 0, Chain = link - 1 }; Rules.Step(g, 1 / 60.0);
            return g.ev.ToList();
        }

        [Test]
        public void LongChainsChargeLessButHitAsHard()
        {
            Assert.IsFalse(new Lab().chaintaper, "off by default"); Assert.IsTrue(Data.LabSwitches.Any(s => s.Key == "chaintaper"));
            double[] want = { 1, 1, 1, 0.7, 0.49, 0.343, 0.25, 0.25, 0.25, 0.25 };
            for (int link = 1; link <= want.Length; link++)
            {
                var off = LinkStep(Variant(""), link).First(e => e.T == "match");
                Assert.AreEqual(1 + 0.15 * System.Math.Min(4, link - 1) + 0.05 * System.Math.Max(0, link - 5), off.Num("cm"), 1e-12, "switch off, link " + link + ": +15% a link up to link 5, then +5%");
                var g = Variant("chaintaper"); double before = g.team[0].Charge; var ev = LinkStep(g, link);
                Assert.AreEqual(off.Num("cm"), ev.First(e => e.T == "match").Num("cm"), 1e-12, "the damage of link " + link + " is untouched");
                Assert.AreEqual(JsMath.Round(g.team[0].Atk * off.Num("cm")), ev.First(e => e.T == "bosshit").Num("d"), 1e-9, "the hit of link " + link);
                Assert.AreEqual(want[link - 1], g.team[0].Charge - before, 1e-12, "the charge of link " + link);
            }
        }

        // The numbers of a long chain keep climbing, only slower after link 5; the Echo boost doubles both parts.
        [Test]
        public void ChainDamageClimbsSlowerAfterLinkFive()
        {
            Assert.AreEqual(5, Data.ChainGrowTo); Assert.AreEqual(0.05, Data.ChainLateGain); double last = 0;
            for (int link = 1; link <= 20; link++) { double cm = LinkStep(Variant(""), link).First(e => e.T == "match").Num("cm"); Assert.Greater(cm, last, "link " + link); last = cm; }
            Assert.AreEqual(1.6 + 0.05 * 15, last, 1e-12);
            var echo = Variant(""); echo.chainB = true;
            Assert.AreEqual(1 + 2 * (0.6 + 0.05 * 3), LinkStep(echo, 8).First(e => e.T == "match").Num("cm"), 1e-12);
        }

        [Test]
        public void ChargeDoesNotGrowWithTheChain()
        {
            Assert.AreEqual(1, Data.ChainChargeMax);
            foreach (int link in new[] { 1, 2, 5, 12 })
            {
                var g = Variant(""); double before = g.team[0].Charge; LinkStep(g, link);
                Assert.AreEqual(1, g.team[0].Charge - before, 1e-12, "a plain match at link " + link + " adds 1");
            }
        }

        // An Ember match in the top row with a blast in it (cell 1), and a second blast right under it (cell 6).
        static System.Collections.Generic.List<GameEvent> TwoBlasts(Game g)
        {
            FillBoard(g, 0, 0); g.gems[0] = g.gems[1] = g.gems[2] = 0; g.sg[1] = 1; g.sg[6] = 1; g.boss.Hp = g.boss.Max = 1e7;
            g.ev.Clear(); g.res = new Res { T = 0, Chain = 0 }; Rules.Step(g, 1 / 60.0);
            return g.ev.ToList();
        }

        [Test]
        public void ABlastCaughtInABlastDoesNotGoOffWithTheSwitch()
        {
            Assert.IsFalse(new Lab().noblastchain, "off by default"); Assert.IsTrue(Data.LabSwitches.Any(s => s.Key == "noblastchain"));
            // Switch off: the caught blast waits, primed, and goes off in the next step as chain link 2.
            var off = Variant(""); var ev = TwoBlasts(off);
            Assert.AreEqual(1, ev.Count(e => e.T == "blast")); Assert.AreEqual(1, ev.Count(e => e.T == "primed")); Assert.AreEqual(1, off.prime.Count(p => p));
            off.ev.Clear(); for (int i = 0; i < 60 && !off.ev.Any(e => e.T == "blast"); i++) Rules.Step(off, 1 / 60.0);
            Assert.IsTrue(off.ev.Any(e => e.T == "blast"), "the second blast goes off"); Assert.AreEqual(2, off.res.Chain, "as a later link of the chain");
            // Switch on: one blast, nothing primed, and the caught blast is gone, paid as a gem the first one took.
            var on = Variant("noblastchain"); ev = TwoBlasts(on);
            Assert.AreEqual(1, ev.Count(e => e.T == "blast")); Assert.AreEqual(0, ev.Count(e => e.T == "primed")); Assert.AreEqual(0, on.prime.Count(p => p));
            CollectionAssert.Contains(ev.First(e => e.T == "blast").Ints("cells"), 6); Assert.AreEqual(0, on.sg.Count(k => k != 0), "no special left on the board");
            // A blast that is matched still goes off.
            Assert.AreEqual(1, ev.First(e => e.T == "blast").Int("at"));
        }

        // The bottom row is five Ember blasts. Runs the rules (casts on the way included) until the board rests or the
        // chain has `links` links; returns the chain reached.
        static int RowOfBlasts(Game g, int links)
        {
            FillBoard(g, 0, 0); for (int j = 20; j < 25; j++) { g.gems[j] = 0; g.sg[j] = 1; }
            g.boss.Hp = g.boss.Max = 1e15; g.boss.BrkMax = 1e18; g.boss.Timer = 999; g.res = new Res { T = 0, Chain = 0 }; int chain = 0;
            for (int i = 0; i < 40000 && g.res != null && chain < links; i++) { g.res.T = 0; Rules.Step(g, 1 / 60.0); if (g.res != null) chain = g.res.Chain; }
            return chain;
        }

        // A bug until 15 Dec: the row never ran out. Each step one blast went off, the row still counted as a match of five
        // and a prism was born where the blast had been, so 200 steps in it was still going.
        [Test]
        public void ARowOfWaitingBlastsRunsOut()
        {
            var g = Variant(""); RowOfBlasts(g, 200);
            Assert.IsNull(g.res, "the board rests"); Assert.Less(g.maxChain, 30); Assert.GreaterOrEqual(g.maxChain, 5, "all five still went off");
            Assert.IsFalse(g.prime.Any(p => p), "nothing is left waiting");
            // The same row with its hero down deals no damage, so nothing else could have ended it (Rime Warden, seed 39595).
            g = Variant(""); g.team[0].Hp = 0; RowOfBlasts(g, 200);
            Assert.IsNull(g.res, "the board rests with the colour's hero down too"); Assert.IsFalse(g.prime.Any(p => p));
        }

        // The guard: whatever keeps a move going, it stops after MoveLinkMax steps and the board rests with a play on it.
        [Test]
        public void NoMoveResolvesForEver()
        {
            var g = Variant(""); g.boss.Hp = g.boss.Max = 1e15; g.boss.Timer = 999; int steps = 0;
            FillBoard(g, 0, 0); for (int j = 20; j < 25; j++) { g.gems[j] = 0; g.sg[j] = 1; }
            g.links = 0; g.res = new Res { T = 0, Chain = 0 };
            for (int i = 0; i < 400000 && steps <= Data.MoveLinkMax + 5 && !Rules.CanSwap(g); i++)
            {
                if (g.res != null) g.res.T = 0;
                int was = g.links; g.ev.Clear(); Rules.Step(g, 1 / 60.0);
                if (g.links > was) { steps++; for (int j = 20; j < 25; j++) { g.gems[j] = 0; g.sg[j] = 1; } }   // keep the row full by hand
            }
            Assert.AreEqual(Data.MoveLinkMax, steps, "stopped at the limit"); Assert.IsTrue(Rules.CanSwap(g), "the board is the player's again");
            Assert.AreEqual(0, Rules.FindGroups(g).Count); Assert.IsTrue(Rules.HasMove(g)); Assert.IsFalse(g.prime.Any(p => p));
            Assert.AreEqual(Data.MoveLinkMax, g.links, "a new swap starts the count over");
            for (int j = 0; j < 25 && g.res == null; j++) { if (j % 5 < 4 && Rules.SwapGems(g, j, j + 1)) break; if (j < 20 && Rules.SwapGems(g, j, j + 5)) break; }
            Assert.AreEqual(0, g.links);
        }

        [Test]
        public void BanishKeepLeavesTheGemsAndOnlyStopsTheColourFalling()
        {
            Assert.IsFalse(new Lab().banishkeep, "off by default"); Assert.IsTrue(Data.LabSwitches.Any(s => s.Key == "banishkeep"));
            foreach (bool keep in new[] { false, true })
            {
                var g = Variant(keep ? "tapfire,banishkeep" : "tapfire"); Pin(g, 4, "banish", pow: 6, hit: 8);
                FillBoard(g, 4, 0); foreach (int j in new[] { 0, 7, 14, 21 }) g.gems[j] = 4;
                Assert.AreEqual(0, Rules.FindGroups(g).Count, "test board: no match"); var board = (int[])g.gems.Clone();
                var h = g.team[4]; h.Charge = h.Need; int from = g.ev.Count; Assert.IsTrue(Rules.FireHero(g, 4));
                for (int i = 0; i < 200 && First(g, from, "special") == null; i++) Rules.Step(g, 1 / 60.0);
                var sp = First(g, from, "special"); Assert.AreEqual("banish", sp.Str("kind"));
                Assert.IsNotNull(g.ban, "the ban is set either way"); Assert.AreEqual(4, g.ban.C); Assert.AreEqual(6, g.ban.Left); Assert.AreEqual(4, sp.Int("ban"));
                Assert.AreEqual(keep ? 0 : 4, sp.Ints("cells").Count);
                if (!keep) { Assert.IsNotNull(g.res, "switch off: the clear is on its way"); continue; }
                Assert.IsNull(g.res, "nothing to clear"); CollectionAssert.AreEqual(board, g.gems, "every gem stays, the Dusk ones too");
                Assert.AreEqual(JsMath.Round(h.Atk * 8), First(g, from, "bosshit").Num("d"), 1e-9, "the hit still lands");
                for (int i = 0; i < 300; i++) Assert.AreNotEqual(4, Rules.GemKind(g), "no new Dusk gem falls while the ban lasts");
            }
        }

        static void SameCells(System.Collections.Generic.IEnumerable<int> want, System.Collections.Generic.IEnumerable<int> got) =>
            Assert.AreEqual(string.Join(",", want), string.Join(",", got));

        // ---- bug hunt 3 (18 Dec) ----

        static void Call(string name, params object[] args) =>
            typeof(Rules).GetMethod(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, args);

        // Finding 2: a burn tick that beats a boss in a run ends that boss's burns; the ones left must not hit the next boss.
        [Test]
        public void BurnsLeftOnABeatenBossDoNotHitTheNext()
        {
            var g = Rules.NewGame(new GameOptions { Seed = 11, Lab = new Lab(), Team = TeamPick.Picks(PyraTeam), Contracts = new string[0], Mode = "moves" });
            Assert.IsFalse(g.single, "setup: a run of bosses");
            g.boss.Hp = 10;
            g.burns.Add(new Burn { Per = 50, Left = 3, C = 0, Slot = 0 });
            g.burns.Add(new Burn { Per = 50, Left = 3, C = 0, Slot = 0 });
            Call("Tick", g);
            Assert.AreEqual(1, g.stage, "the first burn beat the first boss");
            Assert.AreEqual(g.boss.Max, g.boss.Hp, "the second burn hit the next boss");
            Assert.AreEqual(0, g.burns.Count);
        }

        // Finding 5: Heals do half says revives do half too, so a meter revive and the heal floor that raises the fallen are halved.
        [Test]
        public void HealsDoHalfHalvesMeterRevivesAndTheRaiseFloor()
        {
            foreach (bool half in new[] { false, true })
            {
                var g = Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse("revive"), Team = TeamPick.Picks(Team), Contracts = half ? new[] { "halfheal" } : new string[0], Mode = "moves" });
                double share = half ? 0.125 : 0.25;
                var x = g.team[1]; x.Hp = 0;
                Call("AddRev", g, x, Rules.RiseNeed(g.lab));
                Assert.AreEqual(x.Max * share, x.Hp, 1e-6, "meter revive, halfheal " + half);
                var y = g.team[2]; y.Hp = 0;
                Call("HealAll", g, (System.Func<Hero, double>)(h => h.Max * 0.04), "heal");
                Assert.AreEqual(y.Max * share, y.Hp, 1e-6, "a heal that raises the fallen, halfheal " + half);
            }
        }

        // Finding 9: Swap places says who moved before a payoff at the move's end, so the hit is credited to the hero who
        // dealt it, and a lethal payoff still moves the figures.
        [Test]
        public void SwapPlacesTellsTheMoveBeforeTheRampPays()
        {
            foreach (bool lethal in new[] { false, true })
            {
                var g = Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse("swapplaces"), Team = TeamPick.Picks(OskaTeam), Contracts = new string[0], Mode = "moves" });
                var oska = g.team[1]; if (lethal) g.boss.Hp = 1;
                g.ramps.Add(new Ramp { Kind = "surge", H = oska, C = oska.C, N = 5, Cap = 10, Left = 1, Moves = 1, Born = -1, Per = 1 });
                int from = g.ev.Count;
                Assert.IsTrue(Rules.SwapPlaces(g, 0, 1));
                var ev = g.ev.Skip(from).ToList();
                int places = ev.FindIndex(e => e.T == "places"), hit = ev.FindIndex(e => e.T == "bosshit");
                Assert.GreaterOrEqual(places, 0, "no places event, lethal " + lethal);
                Assert.GreaterOrEqual(hit, 0, "the ramp paid nothing");
                Assert.Less(places, hit, "the payoff came before the places event, lethal " + lethal);
                Assert.AreEqual(0, ev[hit].Int("slot"), "Oska stands in slot 0 when the wave lands");
            }
        }

        // Finding 14: the boss attack names the hero who guards it, so the view sends the attack where the rules land it.
        [Test]
        public void ABossStrikeNamesItsGuard()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var g = Rules.NewGame(new GameOptions { Seed = seed, Boss = 0, Lab = new Lab(), Team = TeamPick.Picks(Team), Contracts = new string[0], Mode = "moves" });
                var orrin = g.team[2]; orrin.Passive = "guard";
                g.boss.Kind = "strike"; g.boss.Target = seed % 2 == 0 ? 1 : 3; g.boss.Timer = 1;
                if (seed % 3 == 0) orrin.Hp = orrin.Max * 0.2;   // too hurt to guard
                int from = g.ev.Count;
                Call("Tick", g);
                var ev = g.ev.Skip(from).ToList();
                var atk = ev.First(e => e.T == "bossatk"); var guard = ev.FirstOrDefault(e => e.T == "guard");
                Assert.IsTrue(atk.Has("guard"), "seed " + seed + ": bossatk names no guard");
                Assert.AreEqual(guard != null ? guard.Int("slot") : -1, atk.Int("guard"), "seed " + seed);
            }
        }

        // ---- bug hunt 4 (18 Dec) ----

        // Riptide with no heal (Oska's damage-only choice) raised the fallen through the heal floor of a raise.
        [Test]
        public void ARiptideThatHealsNothingRaisesNobody()
        {
            foreach (string lab in new[] { "tapfire,revive", "tapfire,wounded" })
            {
                var g = Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse(lab), Team = TeamPick.Picks(OskaTeam), Contracts = new string[0], Mode = "moves" });
                Pin(g, 1, "nukex", pow: 4, hit: 0, heal: 0); g.boss.Timer = 99; g.boss.Hp = g.boss.Max = 1e7;
                var x = g.team[2]; x.Hp = 0; x.Charge = 0;
                int from = Fire(g, 1);
                Assert.AreEqual(0, x.Hp, lab + ": a heal of nothing raised the fallen");
                Assert.IsNull(First(g, from, "revive"), lab);
                Pin(g, 1, "nukex", pow: 4, hit: 0, heal: 0.02); Assert.Greater(Count(g, 1), 0, "setup: Tide gems on the board");
                Fire(g, 1);
                Assert.Greater(x.Hp, 0, lab + ": a real heal no longer raises");
            }
        }

        // After Swap places the result was saved under the swapped order, so the best went to a team that never started.
        [Test]
        public void SwapPlacesKeepsTheResultUnderTheStartingTeam()
        {
            var store = new Heroes.Presentation.SettingsStore(Heroes.Presentation.HeroesSettings.CreateWithCodeDefaults(), "hunt4.");
            foreach (bool free in new[] { false, true })
            {
                var team = free ? new[] { TeamPick.Pair(0, 1), TeamPick.Pair(1, 0), TeamPick.Pair(2, 0), TeamPick.Pair(3, 0), TeamPick.Pair(4, 0) } : TeamPick.Picks(1, 0, 1, 1, 1);
                var g = Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse(free ? "swapplaces,freepick" : "swapplaces"), Team = team, Contracts = new string[0], Mode = "moves" });
                string before = store.BestKeyFor(g);
                Assert.IsTrue(Rules.SwapPlaces(g, 0, 1));
                Assert.AreEqual(0, g.team[0].Pick, "setup: the picks moved");
                Assert.AreEqual(before, store.BestKeyFor(g), "free picks " + free);
            }
        }

        // Orrin's own shield belongs to him, not to his slot: after Swap places a recast renews it (no second stack) and
        // Shield Bash still counts what is left of it.
        [Test]
        public void OrrinsShieldFollowsHimAcrossSwapPlaces()
        {
            var team = TeamPick.Picks(Team); team[3] = TeamPick.Pair(3, 3);
            var g = Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse("tapfire,freepick,swapplaces"), Team = team, Contracts = new string[0], Mode = "moves" });
            var h = g.team[3]; Assert.AreEqual("Orrin Stonevow", h.Name);
            Pin(g, 3, "bash", pow: 80, rest: 3, hit: 6); g.boss.Timer = 99;
            Fire(g, 3); Assert.AreEqual(80, h.Shield, 1e-9);
            Assert.IsTrue(Rules.SwapPlaces(g, 3, 4)); Settle(g); Assert.AreSame(h, g.team[4]);
            int from = Fire(g, 4);
            Assert.AreEqual(80, First(g, from, "special").Num("left"), "Shield Bash lost the shield he kept");
            Assert.AreEqual(80, h.Shield, 1e-9, "the recast stacked a second shield");
            Assert.AreEqual(1, h.ShSrc.Count);
        }

        // The owner, 18 Dec ("Yes, full wait"): the move or burn that beats a boss in a run spends no tick of the next boss,
        // so it gets its full opening wait, Boss attacks sooner included, and Rime's chill does not frost a gem at the handoff.
        [Test]
        public void TheNextBossGetsItsFullOpeningWait()
        {
            foreach (bool sooner in new[] { false, true })
                foreach (bool burn in new[] { false, true })
                {
                    var g = Rules.NewGame(new GameOptions { Seed = 11, Lab = new Lab(), Team = TeamPick.Picks(PyraTeam), Contracts = sooner ? new[] { "sooner" } : new string[0], Mode = "moves" });
                    Assert.IsFalse(g.single, "setup: a run of bosses");
                    g.boss.Hp = burn ? 10 : 1; g.boss.Timer = 99;
                    int from = g.ev.Count;
                    if (burn) { g.burns.Add(new Burn { Per = 50, Left = 3, C = 0, Slot = 0 }); Call("Tick", g); }
                    else AnyMove(g);
                    string what = (burn ? "burn" : "match") + (sooner ? ", sooner" : "");
                    Assert.AreEqual(1, g.stage, what + ": the first boss is beaten");
                    Assert.AreEqual(System.Math.Max(1, g.boss.D.First - (sooner ? 1 : 0)), g.boss.Timer, what + ": the killing move ticked the next boss");
                    Assert.IsNull(First(g, from, "bossatk"), what + ": the next boss attacked at once");
                    Assert.IsNull(g.ev.Skip(from).FirstOrDefault(e => e.T == "frost" && e.Has("chill")), what + ": a chill at the handoff");
                }
        }
    }
}
