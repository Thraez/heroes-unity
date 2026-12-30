// Tests for the 15 Dec rules and balance pass (docs/balance-proposal.md, docs/overnight-plan.md row 1). Unity leads the
// rules now, so each rules change has its own test here. Plain C#: no UnityEngine, so they also run outside the Editor.
using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    public class BalanceRulesTests
    {
        [Test]
        public void BiggerMatchesPayMoreUpToSeven()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 5, 5 }, new[] { 3, 4, 5, 6, 7, 8, 9 }.Select(Rules.SizeMul).ToArray());
        }

        // ---- helpers ----

        static Game New(int? boss = 0, string lab = "", string[] con = null, int[] picks = null, int seed = 11)
        {
            var team = picks ?? new[] { 0, 0, 0, 0, 0 };
            var t = new TeamPick[5]; for (int i = 0; i < 5; i++) t[i] = TeamPick.Pair(i, team[i]);
            var l = Lab.Parse(lab); l.freepick = true;
            return Rules.NewGame(new GameOptions { Seed = seed, Team = t, Boss = boss, Lab = l, Contracts = con ?? new string[0], Mode = "moves" });
        }

        // Run the rules until nothing is in flight (no resolve, cutscene or queue), at most `steps` fixed steps.
        static void Settle(Game g, int steps = 2000)
        {
            for (int i = 0; i < steps && !g.over; i++)
            {
                if (g.offer != null) Rules.PickBoost(g, 0);
                if (Rules.BoardFree(g) && g.pendTick == 0 && g.rush <= 0) return;
                Rules.Step(g, 1.0 / 60);
            }
        }

        // Fire one hero's ability through the cutscene, as the rules do, and return its "special" event.
        static GameEvent Fire(Game g, int slot)
        {
            g.cine = new Cine { C = g.team[slot].C, Slot = slot, T = Data.Cine, Id = ++g.cineN };
            GameEvent sp = null;
            for (int i = 0; i < 200 && g.cine != null; i++) { Rules.Step(g, 1.0 / 60); foreach (var e in g.ev) if (e.T == "special") sp = e; }
            return sp;
        }

        // ---- Night Cut with the bench contract ----

        [Test]
        public void NightCutIgnoresTheBenchedHero()
        {
            var g = New(0, con: new[] { "bench" }, picks: new[] { 0, 0, 0, 0, 2 });
            Assert.IsTrue(g.team[0].Bench);
            Assert.AreEqual("lastx", g.team[4].Sp.Kind);
            var sp = Fire(g, 4);
            Assert.IsNotNull(sp);
            Assert.AreEqual(0, sp.Num("miss"), 1e-12, "a full-health team with a benched hero has lost no health");
            g.team[1].Hp = g.team[1].Max / 2;
            double lost = g.team[1].Max / 2, total = 0; foreach (var h in g.team) if (!h.Bench) total += h.Max;
            sp = Fire(g, 4);
            Assert.AreEqual(lost / total, sp.Num("miss"), 1e-9);
        }

        // ---- hero numbers (section 1, Lio option A) ----

        // Every hero's plain match lands a visible number and every ability is worth casting: match attack 26 to 36, an
        // ability hit of at least 5x attack, since a hero casts about twice a fight (Riptide's comes from its pow per gem, Kindle's from its burn), and the damage
        // a hero is worth per own 3-match (atk + ability damage / need, the proposal's measure) no lower than 40.
        [Test]
        public void EveryHeroDoesDecentDamage()
        {
            foreach (var col in Data.Heroes)
                foreach (var h in col)
                {
                    Assert.That(h.Atk, Is.InRange(26, 36), h.Name + " match attack");
                    // board kinds pay through the gems they clear, turn or forge: their hit is small on purpose and their worth
                    // is the board share the abilities doc estimates ("Balance check", in multiples of attack) on top of the hit
                    bool board = BoardWorth.TryGetValue(h.Sp.Kind, out var bw);
                    // ramp kinds (15 Dec): surge is priced at 6 gems counted, stoke at its burn with no extra tick
                    bool ramp = h.Sp.Kind == "surge" || h.Sp.Kind == "stoke";
                    // swell heals up to 40% of the team, so its hit and its floor are a little lower
                    bool healer = h.Sp.Kind == "swell"; if (healer) Assert.GreaterOrEqual(h.Sp.Hit, 4, h.Name + " ability hit");
                    double abil = h.Sp.Kind == "nukex" ? h.Sp.Pow * 5 : h.Sp.Kind == "surge" ? h.Sp.Hit + h.Sp.Pow * 6 : h.Sp.Kind == "burn" || h.Sp.Kind == "stoke" ? h.Sp.Hit + h.Sp.Pow : h.Sp.Kind == "lastx" ? h.Sp.Hit + h.Sp.Pow * 0.25 : board ? h.Sp.Hit + bw : h.Sp.Hit;
                    if (h.Sp.Kind != "nukex" && h.Sp.Kind != "burn" && !ramp && !board && !healer) Assert.GreaterOrEqual(h.Sp.Hit, 5, h.Name + " ability hit");
                    Assert.GreaterOrEqual(h.Atk + h.Atk * abil / h.Need, healer ? 38 : 40, h.Name + " damage per own 3-match");
                }
        }

        // docs/abilities-new.md "Balance check": what each board kind is worth beyond its own hit, in multiples of attack
        static readonly System.Collections.Generic.Dictionary<string, double> BoardWorth = new System.Collections.Generic.Dictionary<string, double>
        {
            { "feed", 11 }, { "bloom", 9 }, { "shatter", 8 }, { "banish", 4 }, { "wash", 5 }, { "temper", 13 },
        };

        // Lio keeps his damage-hero attack; with feed (15 Dec first batch) and bloom after it (ramp round) his own hit is 2 and his bar 11, the longest with the Legendaries':
        // the guards from the balance check, because the charge he feeds an ally is worth more than the hit.
        [Test]
        public void LioIsADamageHero()
        {
            var lio = Data.Heroes[2][2];
            Assert.AreEqual("Lio Briarshot", lio.Name);
            Assert.AreEqual(34, lio.Atk); Assert.AreEqual(115, lio.Hp);
            Assert.AreEqual("longshot", lio.Sp.Kind); Assert.AreEqual(6, lio.Sp.Hit); Assert.AreEqual(2, lio.Sp.Pow); Assert.AreEqual(11, lio.Need);
        }

        // ---- Anger: a team that stalls goes down in the end (17 Dec) ----
        [Test]
        public void ABossGetsAngryAfterManyMovesAndHitsHarderEveryMove()
        {
            var g = New(0); g.boss.N = 0; g.made = g.boss.From + Data.RageAfter;
            Assert.IsFalse(Rules.Raging(g)); Assert.AreEqual(1, Rules.BossPower(g), 1e-12);
            g.made += 10; Assert.IsTrue(Rules.Raging(g)); Assert.AreEqual(System.Math.Pow(Data.RageGrow, 10), Rules.BossPower(g), 1e-9);
            g.boss.From = g.made; Assert.IsFalse(Rules.Raging(g), "the next boss starts calm");
        }

        [Test]
        public void StallingLosesTheFight()
        {
            // a boss that cannot be beaten: the careful bot goes down well before move 150, where it used to last for ever
            double hp = Data.Bosses[0].Solo.Hp; Data.Bosses[0].Solo.Hp = 1e8;
            try
            {
                var lab = new Lab { elements = true, teamup = true, @break = true, pieces = true, fusion = true, heropieces = true };
                var r = new Heroes.Logic.Bots.HeroesBot { Lab = lab, Boss = 0, Log = _ => { } }.Run(13, TeamPick.Picks(1, 1, 1, 1, 1), true);
                Assert.IsTrue(r.game.over); Assert.IsFalse(r.won); Assert.Less(r.made, 150);
            }
            finally { Data.Bosses[0].Solo.Hp = hp; }
        }

        [Test]
        public void ARushDoesNotChargeItsOwnCaster()
        {
            var g = New(0, picks: new[] { 0, 0, 0, 1, 0 }); var sola = g.team[3]; sola.Sp = AbilitySets.VariantOf("Sola Brightstep", "frenzy").sp.Clone(); sola.Charge = 0; g.rush = 5; g.rushMax = 5;
            var add = typeof(Rules).GetMethod("AddCharge", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            add.Invoke(null, new object[] { g, sola, 1.0 }); Assert.AreEqual(0, sola.Charge);
            add.Invoke(null, new object[] { g, g.team[0], 1.0 }); Assert.AreEqual(1, g.team[0].Charge, "the others charge");
            g.rush = 0; add.Invoke(null, new object[] { g, sola, 1.0 }); Assert.AreEqual(1, sola.Charge);
        }

        // ---- Rush: longer, waits after each resolve, boss frozen for the whole rush ----

        [Test]
        public void RushIsLongerAndWaitsAfterEachResolve()
        {
            var g = New(0, picks: new[] { 0, 0, 0, 1, 0 });   // Sola Brightstep in slot 3
            g.team[3].Sp = AbilitySets.VariantOf("Sola Brightstep", "frenzy").sp.Clone();
            Assert.AreEqual("frenzy", g.team[3].Sp.Kind);
            int timer = g.boss.Timer;
            Fire(g, 3);
            Assert.AreEqual(6, g.rush, 1e-9, "Quickstep lasts 6 s");
            Assert.AreEqual(6, g.rushMax, 1e-9);
            Assert.IsTrue(g.frozen, "the boss is frozen for the rush");
            // A resolve in flight stops the clock.
            g.res = new Res { T = 0.5, Chain = 0, Swap = false };
            double before = g.rush;
            while (g.res != null) Rules.Step(g, 1.0 / 60);
            Assert.AreEqual(before, g.rush, 1e-9, "no rush time passes during a resolve");
            // Then the grace (Rest 0.4 s) holds it a little longer.
            for (int i = 0; i < 20; i++) Rules.Step(g, 1.0 / 60);
            Assert.AreEqual(before, g.rush, 1e-9, "no rush time passes in the grace after a resolve");
            for (int i = 0; i < 70; i++) Rules.Step(g, 1.0 / 60);
            Assert.Less(g.rush, before, "the clock runs again after the grace");
            g.ev.Clear();
            for (int i = 0; i < 60 * 10 && g.rush > 0; i++) Rules.Step(g, 1.0 / 60);
            Assert.AreEqual(0, g.rush);
            Assert.IsFalse(g.frozen, "the freeze ends with the rush");
            Assert.IsTrue(g.ev.Any(e => e.T == "rushend"));
            Assert.IsFalse(g.ev.Any(e => e.T == "rushhit" || e.T == "hurt"), "a frozen boss does not hit during the rush");
            Assert.AreEqual(timer, g.boss.Timer, "rush swaps are not moves: the boss clock did not move");
        }

        // A player who swaps 0.5 s after each swap lands every swap inside the grace after the last resolve. Without a bound
        // the clock would never run and the boss would stay frozen; the grace budget (RushGraceShare of the rush) ends it.
        [Test]
        public void RushEndsEvenForAFastSwapper()
        {
            var g = New(0, picks: new[] { 0, 0, 0, 1, 0 }); g.team[3].Sp = AbilitySets.VariantOf("Sola Brightstep", "frenzy").sp.Clone();
            Fire(g, 3);
            Assert.AreEqual(6, g.rush, 1e-9);
            Assert.AreEqual(6 * Data.RushGraceShare, g.rushGrace, 1e-9);
            double next = g.t, start = g.t;
            for (int i = 0; i < 60 * 120 && g.rush > 0; i++)
            {
                if (g.res == null && g.t >= next) { g.res = new Res { T = 0.33, Chain = 0, Swap = false }; next = g.t + 0.5; }   // a resolve like one swap's
                Rules.Step(g, 1.0 / 60);
            }
            Assert.AreEqual(0, g.rush, "the rush ended");
            Assert.IsFalse(g.frozen);
            // 6 s of clock at about 0.17 s a swap, plus at most 3 s of grace: well under a minute.
            Assert.Less(g.t - start, 60);
        }

        [Test]
        public void SunforgeIsSevenSecondsAndRushEndsWithTheBoss()
        {
            var g = New(null, picks: new[] { 0, 0, 0, 2, 0 });   // Garro Sunhammer, run of three
            // Garro is on temper since the 15 Dec first batch; the old Sunforge (forge) stays in the rules, pinned here
            var sp = g.team[3].Sp = g.team[3].Sp.Clone(); sp.Kind = "forge"; sp.Pow = 7; sp.Rest = 0.4;
            Fire(g, 3);
            Assert.AreEqual(7, g.rush, 1e-9);
            Assert.IsTrue(g.forge && g.frozen);
            g.boss.Hp = 1;
            Fire(g, 0);   // Pyra's hit takes the first boss down
            Assert.AreEqual(1, g.stage);
            Assert.AreEqual(0, g.rush); Assert.IsFalse(g.frozen); Assert.IsFalse(g.forge);
        }

        // ---- bosses: the Medium row ----

        static int CountAttacks(int boss, string kind, string lab = "pieces")
        {
            int n = 0;
            var bot = new HeroesBot { Boss = boss, Lab = Lab.Parse(lab), Log = _ => { } };
            bot.AfterStep = g => { foreach (var e in g.ev) if (e.T == "bossatk" && e.Str("kind") == kind) n++; };
            for (int s = 1; s <= 3; s++) bot.Run(s * 101, TeamPick.Picks(0, 0, 0, 0, 0), true);
            return n;
        }

        // With Boss pieces on, the placed piece no longer replaces each boss's main board attack.
        [Test]
        public void PiecesLeaveTheMainBoardAttack()
        {
            string[] main = { "slash", "frost", "silence", "sweep" };
            for (int b = 0; b < Data.MainBosses; b++)
            {
                var d = Data.Bosses[b];
                Assert.AreNotEqual(main[b], d.Pat[d.PieceAt % d.Pat.Length], d.Name + ": the piece takes the place of its main attack");
                Assert.Greater(CountAttacks(b, main[b]), 0, d.Name + " never used " + main[b] + " with Boss pieces on");
            }
        }

        // Bosses act more often, and the card text says the same wait as the numbers.
        [Test]
        public void BossesActMoreOftenAndSayHowOften()
        {
            int[] turns = { 3, 2, 2, 2, 2 };
            for (int b = 0; b < Data.Bosses.Length; b++)
            {
                var d = Data.Bosses[b];
                Assert.AreEqual(turns[b], d.Turns, d.Name);
                StringAssert.Contains("every " + d.Turns + " moves", string.Join(" ", MenuText.Traits(d)), d.Name + " traits");
            }
            // The hidden rises are paired: a 4-move mega has a smaller break share, a 2-move wait slower growth.
            foreach (var d in Data.Bosses.Take(3))
            {
                if (d.Mega.T == 4) Assert.AreEqual(0.05, d.MegaBreak, 1e-12, d.Name);
                if (d.Turns == 2) Assert.AreEqual(1.03, d.Grow, 1e-12, d.Name);
            }
            StringAssert.Contains("20%", string.Join(" ", MenuText.Traits(Data.Bosses[2])));
            StringAssert.Contains("up to 5 gems", string.Join(" ", MenuText.Traits(Data.Bosses[1])));
        }

        // ---- boss board actions ----

        // Make the boss's next attack happen now: plan it as `kind` aimed at `slot`, and tick once.
        static void AttackNow(Game g, string kind, int slot)
        {
            g.boss.Kind = kind; g.boss.Target = slot; g.boss.Timer = 1; g.pendTick = 1;
            for (int i = 0; i < 5 && g.pendTick > 0; i++) Rules.Step(g, 1.0 / 60);
        }

        [Test]
        public void ColossusStrikeRootsAShellInTheStruckColumn()
        {
            var g = New(0, lab: "pieces", picks: new[] { 0, 0, 0, 0, 0 });
            Assert.AreEqual(1, Data.Bosses[0].RootShells);
            AttackNow(g, "strike", 2);
            var shells = Enumerable.Range(0, g.piece.Length).Where(j => g.piece[j] != null && g.piece[j].K == "shell").ToList();
            Assert.AreEqual(1, shells.Count, "one root shell");
            Assert.AreEqual(2, shells[0] % Data.Gemc, "in the struck hero's column");
            Assert.IsTrue(g.ev.Any(e => e.T == "piece" && e.Str("by") == "root"));
            // Off without Boss pieces, and off for a boss whose field is 0.
            var g2 = New(0, picks: new[] { 0, 0, 0, 0, 0 });
            AttackNow(g2, "strike", 2);
            Assert.IsFalse(g2.piece.Any(p => p != null));
            var g3 = New(1, lab: "pieces", picks: new[] { 0, 0, 0, 0, 0 });
            AttackNow(g3, "strike", 2);
            Assert.IsFalse(g3.piece.Any(p => p != null && p.K == "shell"));
            // The root slam (slash) roots too, before it freezes the column.
            var g4 = New(0, lab: "pieces", picks: new[] { 0, 0, 0, 0, 0 });
            AttackNow(g4, "slash", 1);
            var s4 = Enumerable.Range(0, g4.piece.Length).Where(j => g4.piece[j] != null && g4.piece[j].K == "shell").ToList();
            Assert.AreEqual(1, s4.Count); Assert.AreEqual(1, s4[0] % Data.Gemc);
        }

        // In real default-Lab fights the roots show up, not only in a forced attack.
        [Test]
        public void ColossusRootsInRealFights()
        {
            int roots = 0;
            var lab = Lab.Parse("elements,teamup,break,pieces,fusion");
            var bot = new HeroesBot { Boss = 0, Lab = lab, Log = _ => { } };
            bot.AfterStep = g => { foreach (var e in g.ev) if (e.T == "piece" && e.Str("by") == "root") roots++; };
            for (int s = 1; s <= 4; s++) foreach (bool careful in new[] { true, false }) bot.Run(s * 7919 + 13, TeamPick.Picks(0, 0, 0, 0, 0), careful);
            Assert.Greater(roots, 4, "about one root or more per fight");
        }

        [Test]
        public void RimeChillFrostsOneGemOnAMoveWithNoAttack()
        {
            var g = New(1);
            Assert.AreEqual(2, Data.Bosses[1].ChillThaw);
            g.boss.Timer = 5; g.pendTick = 1;
            for (int i = 0; i < 5 && g.pendTick > 0; i++) Rules.Step(g, 1.0 / 60);
            Assert.AreEqual(4, g.boss.Timer, "no attack this move");
            var chill = g.ev.Where(e => e.T == "frost" && e.Bool("chill")).ToList();
            Assert.AreEqual(1, chill.Count);
            Assert.AreEqual(1, chill[0].Ints("cells").Count);
            Assert.AreEqual(1, g.ice.Count(v => v != 0));
            Assert.AreEqual(2, g.ice.Max());
            // Another boss (field 0) never chills.
            var c = New(0); c.boss.Timer = 5; c.pendTick = 1;
            for (int i = 0; i < 5 && c.pendTick > 0; i++) Rules.Step(c, 1.0 / 60);
            Assert.AreEqual(0, c.ice.Count(v => v != 0));
        }

        [Test]
        public void VeilTyrantVeilsTheColourOfTheFullestBar()
        {
            var g = New(2);
            Assert.Contains("veil", Data.Bosses[2].Pat);
            g.team[3].Charge = g.team[3].Need * 0.8; g.team[1].Charge = g.team[1].Need * 0.5;
            g.boss.Kind = "veil";
            Assert.AreEqual(3, Rules.BossTarget(g), "the veil aims at the fullest bar, so the telegraph can show it");
            AttackNow(g, "veil", -1);
            Assert.IsTrue(g.ev.Any(e => e.T == "bossatk" && e.Str("kind") == "veil" && e.Int("target") == 3));
            Assert.IsNotNull(g.ban);
            Assert.AreEqual(3, g.ban.C, "the Sun hero has the fullest bar");
            Assert.AreEqual(3, g.ban.Left);
            Assert.IsTrue(g.ev.Any(e => e.T == "veil" && e.Int("c") == 3));
            Assert.IsFalse(g.ev.Any(e => e.T == "hurt"), "the veil deals no damage");
            for (int i = 0; i < 50; i++) Assert.AreNotEqual(3, Rules.GemKind(g), "a veiled colour does not fall");
            // A ban already on (Wren's Eclipse) is left alone.
            g.ban = new Ban { C = 0, Left = 5 };
            AttackNow(g, "veil", -1);
            Assert.AreEqual(0, g.ban.C); Assert.AreEqual(5, g.ban.Left);
        }

        [Test]
        public void CinderSweepLightsEmbersThatBurnIfLeft()
        {
            var g = New(3, lab: "pieces");
            Assert.AreEqual(2, Data.Bosses[3].Embers);
            AttackNow(g, "sweep", -1);
            var embers = Enumerable.Range(0, g.piece.Length).Where(j => g.piece[j] != null && g.piece[j].K == "ember").ToList();
            Assert.AreEqual(2, embers.Count, "a sweep lights 2 embers");
            int col = embers[0] % Data.Gemc; var h = g.team[col];
            // Two moves with no match: the embers burn their columns' heroes.
            g.ev.Clear();
            for (int m = 0; m < 2; m++) { g.boss.Timer = 9; g.pendTick = 1; for (int i = 0; i < 5 && g.pendTick > 0; i++) Rules.Step(g, 1.0 / 60); }
            var booms = g.ev.Where(e => e.T == "piece" && e.Str("op") == "boom" && e.Str("k") == "ember").ToList();
            Assert.AreEqual(2, booms.Count);
            var hurt = g.ev.First(e => e.T == "hurt" && e.Int("slot") == col);
            var D = Data.Bosses[3];
            Assert.AreEqual(System.Math.Round(D.Strike * D.EmberBurn * g.dmgMul * Rules.BossPower(g)), hurt.Num("d") + hurt.Num("blocked"), 1);
            Assert.IsFalse(g.piece.Any(p => p != null && p.K == "ember"));
            // Without Boss pieces a sweep lights nothing.
            var g2 = New(3); AttackNow(g2, "sweep", -1);
            Assert.IsFalse(g2.piece.Any(p => p != null));
        }

        // ---- specials one at a time ----

        // A board with one match on the bottom row (cells 20, 21, 22, colour 0) and blasts on 20 and 22. The rest repeats a
        // pattern with no line of three.
        static Game TwoBlastsInOneMatch()
        {
            var g = New(0);
            for (int j = 0; j < g.gems.Length; j++) { int r = j / Data.Gemc, c = j % Data.Gemc; g.gems[j] = 1 + (c + (r % 2) * 2) % 4; g.sg[j] = 0; }
            g.gems[20] = g.gems[21] = g.gems[22] = 0; g.sg[20] = 1; g.sg[22] = 1;
            return g;
        }

        [Test]
        public void StackedSpecialsFireOneAtATime()
        {
            var g = TwoBlastsInOneMatch();
            Assert.AreEqual(1, Rules.FindGroups(g).Count, "the test board has exactly one match");
            double was = Data.SpecialStepT;
            try
            {
                Data.SpecialStepT = 0.5;
                g.res = new Res { T = 0, Chain = 0, Swap = false };
                g.ev.Clear(); Rules.Step(g, 1.0 / 60);
                Assert.AreEqual(1, g.ev.Count(e => e.T == "blast"), "only the first special fires on the first step");
                Assert.AreEqual(1, g.prime.Count(p => p), "the second stays primed on the board");
                int pj = System.Array.IndexOf(g.prime, true);
                Assert.AreNotEqual(0, g.sg[pj], "a primed cell keeps its special");
                Assert.IsTrue(g.ev.Any(e => e.T == "primed"));
                Assert.IsFalse(g.ev.Where(e => e.T == "match").Any(e => e.Ints("cells").Contains(pj)), "a primed cell is not shown as cleared");
                Assert.AreEqual(0.5, g.res.T, 1e-12, "the step delay while a special waits is SpecialStepT");
                int blasts = 0, stepsWithTwo = 0; bool ownShown = false;
                for (int i = 0; i < 600 && g.res != null; i++)
                {
                    int before = System.Array.IndexOf(g.prime, true);
                    g.ev.Clear(); Rules.Step(g, 1.0 / 60);
                    int n = g.ev.Count(e => e.T == "blast"); blasts += n; if (n > 1) stepsWithTwo++;
                    var b = g.ev.FirstOrDefault(e => e.T == "blast");
                    if (b != null && before >= 0 && b.Int("at") == before) ownShown |= b.Ints("cells").Contains(before);
                }
                Assert.IsTrue(ownShown, "a primed special's own gem is in its blast cells, so the board pops it");
                Assert.IsNull(g.res, "the resolve ends");
                Assert.GreaterOrEqual(blasts, 1, "the primed special fired on a later step");
                Assert.AreEqual(0, stepsWithTwo);
                Assert.IsFalse(g.prime.Any(p => p), "nothing is left primed");
                Assert.GreaterOrEqual(g.maxChain, 2, "each special step is a chain step");
            }
            finally { Data.SpecialStepT = was; }
        }

        // Three blasts in one match: the second fires on step 2 and its row crosses the third, still primed. The third is not
        // paid again: step 2 pays only the new cells its blast clears.
        [Test]
        public void APrimedSpecialIsPaidOnce()
        {
            var g = TwoBlastsInOneMatch(); g.sg[21] = 1;
            g.res = new Res { T = 0, Chain = 0, Swap = false };
            Rules.Step(g, 1.0 / 60);
            Assert.IsTrue(g.prime[21] && g.prime[22], "21 and 22 wait on the bottom row");
            for (int i = 0; i < 100 && g.res.T > 1.0 / 60; i++) Rules.Step(g, 1.0 / 60);   // to the next step
            Assume.That(Rules.FindGroups(g).Count == 0, "the refill made a match; the payout check below needs a quiet board");
            // What the blast at 21 (a row and a column) clears: not gone, not shelled, not primed. Count colour 0 among them.
            int per0 = 0; for (int i = 0; i < g.gems.Length; i++) { bool row = i / Data.Gemc == 4, col = i % Data.Gemc == 1; if ((row || col) && i != 21 && i != 22 && g.gems[i] == 0) per0++; }
            g.ev.Clear(); Rules.Step(g, 1.0 / 60);
            var b = g.ev.First(e => e.T == "blast");
            Assert.AreEqual(21, b.Int("at"));
            Assert.IsTrue(g.prime[22] || g.ev.Count(e => e.T == "blast") == 1, "22 is still waiting");
            double cm = 1 + 0.15 * (2 - 1), atk = g.team[0].Atk;
            double paid0 = g.ev.Where(e => e.T == "bosshit" && e.Int("c") == 0 && !e.Bool("big")).Sum(e => e.Num("d"));
            Assert.AreEqual(System.Math.Round(atk * 0.5 * per0 * cm), paid0, 0.5, "colour 0 is paid for the new cells only");
        }

        // Blast + prism turns every gem of the blast's colour into a blast, and those go off one per step.
        [Test]
        public void BlastPlusPrismBlastsGoOffOneAtATime()
        {
            var g = New(0, lab: "fusion");
            for (int j = 0; j < g.gems.Length; j++) { int r = j / Data.Gemc, c = j % Data.Gemc; g.gems[j] = 1 + (c + (r % 2) * 2) % 4; g.sg[j] = 0; }
            Assert.AreEqual(0, Rules.FindGroups(g).Count);
            int colour = g.gems[0], same = g.gems.Count(k => k == colour);
            g.sg[0] = 1; g.sg[1] = 2;
            Assert.IsTrue(Rules.SwapGems(g, 0, 1), "swapping two specials always works with fusion");
            int blasts = 0, steps = 0;
            for (int i = 0; i < 2000 && g.res != null; i++)
            {
                g.ev.Clear(); Rules.Step(g, 1.0 / 60);
                int n = g.ev.Count(e => e.T == "blast"); blasts += n; if (n > 0) steps++;
                Assert.LessOrEqual(n, 1);
            }
            Assert.IsNull(g.res);
            Assert.GreaterOrEqual(blasts, same - 2, "about every gem of the blast's colour went off");
            Assert.AreEqual(blasts, steps, "one blast per step");
        }

        // Over whole bot fights with fusion and pieces on, no resolve step ever fires two specials, and fights still end.
        [Test]
        public void NoStepFiresTwoSpecials()
        {
            int twice = 0, blasts = 0;
            var bot = new HeroesBot { Boss = 3, Lab = Lab.Parse("fusion,pieces,shapes"), Log = _ => { } };
            // kinds 5 and 6 are ability clears (shatter, wash), not special gems: they may share a step with one
            bot.AfterStep = g => { int n = g.ev.Count(e => e.T == "blast" && e.Int("kind") <= 4); blasts += n; if (n > 1) twice++; };
            for (int s = 1; s <= 6; s++) { var r = bot.Run(s * 31, TeamPick.Picks(1, 1, 1, 1, 1), true); Assert.IsFalse(r.outOfTime, "fight " + s + " ended"); }
            Assert.Greater(blasts, 0);
            Assert.AreEqual(0, twice);
            Assert.AreEqual(0, bot.Locks);
        }

        // ---- the numbers of the second balance round (15 Dec, docs/balance-report-15dec-2.md) ----

        static HeroDef Def(string first) => Data.Heroes.SelectMany(c => c).First(h => h.Name.StartsWith(first));

        // Set with the player bot so a good player needs 35 to 50 moves a boss with the owner's team. Pinned so a change is on
        // purpose; run BalanceReport (or BalanceMenu.WriteReport) when one moves.
        [Test]
        public void SecondBalanceRoundNumbers()
        {
            Assert.AreEqual(9, Def("Vessa").Sp.Hit, "Kiln Pressure");
            Assert.AreEqual(5, Def("Mirel").Sp.Hit, "High Tide");
            Assert.AreEqual(2, Def("Pyra").Sp.Hit, "Stoke");
            Assert.AreEqual(22, Def("Ione").Sp.Pow, "Night Cut");
            Assert.AreEqual(2, Def("Wren").Sp.Pow, "Eclipse: swaps without her colour");
            // bars: Common 9, Rare 10, Epic and Legendary 9.5 to 11, so a hero casts about twice in a fight of 40 moves
            foreach (var h in Data.Heroes.SelectMany(c => c)) Assert.That(h.Need, h.R == 0 ? Is.EqualTo(9.0) : h.R == 1 ? Is.EqualTo(h.Name == "Wren Gloamweaver" ? 9.0 : 10.0) : h.Name == "Quill Marrow" ? Is.EqualTo(7.0) : Is.InRange(9.5, 11.0), h.Name + " bar");
            Assert.GreaterOrEqual(Def("Vessa").Sp.Hit, 3 * 3, "a Rare's nuke is worth at least three matches of 5 (3x attack each)");
            // two casts of everyone fill the Daze meter half way, so casts alone cannot keep the boss dazed
            Assert.AreEqual(0.05, Data.BrkAb);
            CollectionAssert.AreEqual(new double[] { 12800, 10800, 11600, 12400, 11600 }, Data.Bosses.Select(b => b.Solo.Hp).ToArray(), "single fights");
            CollectionAssert.AreEqual(new double[] { 11000, 14500, 16000 }, Data.Bosses.Take(3).Select(b => b.Hp).ToArray(), "run of three");
            CollectionAssert.AreEqual(new double[] { 7, 8.5, 7.7, 4.8, 7.7 }, Data.Bosses.Select(b => b.Solo.Dmg).ToArray(), "boss damage, single fights"); Assert.AreEqual(6, Data.RunDmg, "boss damage in a run of several bosses, 5 until 18 Dec");
            foreach (var b in Data.Bosses) Assert.AreEqual(1.03, b.Grow, b.Name + ": hits grow 3% an attack");
            Assert.AreEqual(0.2, Data.Bosses[2].DrainAll); StringAssert.Contains("takes 20% of", MenuText.Traits(Data.Bosses[2])[0]);
            // the star for few moves: a good player earns it in about half the wins, a careful one in about one of ten
            CollectionAssert.AreEqual(new[] { 40, 38, 40, 39, 40 }, Data.Bosses.Select(b => b.Solo.Par).ToArray()); Assert.AreEqual(155, New(null).par);
            Assert.AreEqual(6, New(null).dmgMul, "the run of three"); Assert.AreEqual(8.5, New(1).dmgMul, "a single fight");
        }

        // Every number a player reads in an ability text comes from the data. The fixed ones are rules, not ability numbers: the
        // 50% of the mark and of the old Sunforge, the burn's 4 moves, Orrin's guard.
        [Test]
        public void AbilityTextsReadTheirNumbers()
        {
            foreach (var h in Data.Heroes.SelectMany(c => c))
            {
                string raw = h.Sp.Text.Replace("takes 50% more damage", "").Replace("above 30% health", "");
                Assert.IsFalse(raw.Any(char.IsDigit), h.Name + " has a number typed by hand: " + h.Sp.Text);
                string s = Data.SpText(h); Assert.IsFalse(s.Contains("#") || s.Contains("{") || s.Contains("|"), s);
            }
            var sp = new SpDef { Pow = 1, Rest = 0.05, Hit = 2.5 };
            Assert.AreEqual("1 move, 5%, 2.5x, 100%", Data.Words("#pow{ move| moves}, #rest%, #hitx, #pow%", sp)); sp.Pow = 2; Assert.AreEqual("2 moves", Data.Words("#pow{ move| moves}", sp));
        }

        // ---- the balance report ----

        [Test]
        public void BalanceReportWritesBothTables()
        {
            var md = BalanceReport.Run(new BalanceReport.Options { Seeds = 1, Teams = 5, TeamSeeds = 1, LabName = "test" });
            StringAssert.Contains("## Bosses", md);
            StringAssert.Contains("## Heroes", md); StringAssert.Contains("## The owner's team", md); StringAssert.Contains("| Player |", md);
            foreach (var b in Data.Bosses) StringAssert.Contains(b.Name, md);
            StringAssert.Contains("Locks: 0", md);
        }

        [Test]
        public void LegalTeamsKeepTheBudget()
        {
            var all = BalanceReport.LegalTeams();
            Assert.Greater(all.Count, 100);
            foreach (var t in all) Assert.LessOrEqual(Data.TeamCost(t), Data.Budget);
        }

        // The Colossus (topdmg) hits whoever dealt the most over the last moves. The telegraph read during the last move
        // must name the hero the hit then picks: Tick drops the oldest move before the attack, so a read that still
        // counted it could mark one hero while the hit landed on another.
        [Test]
        public void ColossusTelegraphNamesTheHeroItHits()
        {
            foreach (var kind in new[] { "strike", "mega" })
            {
                var g = New(0);
                Assert.AreEqual("topdmg", Data.Bosses[0].Rule);
                g.hist.Clear();
                g.hist.Add(new double[] { 1000, 0, 0, 0, 0 });   // the oldest move: Vessa's big hit, about to drop out
                for (int m = 0; m < Rules.HistLen - 1; m++) g.hist.Add(new double[] { 0, 100, 0, 0, 0 });
                g.mv = new double[] { 0, 50, 0, 0, 0 };          // the move in play
                g.boss.Kind = kind; g.boss.Broken = false; g.boss.Target = 4;
                int told = Rules.BossTarget(g);
                Assert.AreEqual(1, told, kind + ": the oldest move leaves the window before the hit, so the mark is on slot 1");
                AttackNow(g, kind, 4);
                var atk = g.ev.FirstOrDefault(e => e.T == "bossatk");
                Assert.IsNotNull(atk, kind);
                Assert.AreEqual(told, atk.Int("target"), kind + ": the hit lands where the telegraph pointed");
            }
        }

        // ---- Rime Warden frost: cells picked at the plan (polish round 5) ----

        // Lets the planned attack land now, keeping the planned kind and cells.
        static void HitNow(Game g)
        {
            g.boss.Timer = 1; g.pendTick = 1;
            for (int i = 0; i < 5 && g.pendTick > 0; i++) Rules.Step(g, 1.0 / 60);
        }

        static IReadOnlyList<int> FrostHit(Game g) => g.ev.Where(e => e.T == "frost" && !e.Bool("chill")).Select(e => e.Ints("cells")).FirstOrDefault();

        [Test]
        public void FrostIcesTheCellsItPlanned()
        {
            // seed 1: a board where all five fit without leaving fewer than MinPlays plays (that rule still drops cells, last first)
            var g = New(1, seed: 1);
            Assert.AreEqual("frost", g.boss.D.Pat[1]);
            AttackNow(g, "strike", 0);   // the strike lands, and the rules plan the next attack: frost
            Assert.AreEqual("frost", g.boss.Kind);
            Assert.IsNotNull(g.boss.Frost, "the frost cells are picked when it is planned");
            Assert.AreEqual(g.boss.D.Ice, g.boss.Frost.Count);
            Assert.IsTrue(g.boss.Frost.All(j => g.ice[j] == 0), "only cells that are not iced");
            var plan = g.boss.Frost.ToList();
            g.ev.Clear();
            HitNow(g);
            var cells = FrostHit(g);
            Assert.IsNotNull(cells, "the frost landed");
            CollectionAssert.AreEqual(plan, cells, "the hit ices exactly the planned cells");
            Assert.IsTrue(plan.All(j => g.ice[j] == g.boss.D.Thaw));
            Assert.AreNotEqual("frost", g.boss.Kind);
            Assert.IsNull(g.boss.Frost, "the next attack is not frost, so no cells are planned");
        }

        [Test]
        public void FrostSkipsAPlannedCellIcedBeforeTheHit()
        {
            var g = New(1, seed: 1);
            AttackNow(g, "strike", 0);
            var plan = g.boss.Frost.ToList();
            g.ice[plan[0]] = 3;   // a chill took the first cell before the hit (3: the tick before the hit thaws one move)
            g.ev.Clear();
            HitNow(g);
            var cells = FrostHit(g);
            Assert.IsNotNull(cells);
            CollectionAssert.AreEqual(plan.Skip(1).ToList(), cells, "the iced cell is skipped, the rest land as planned");
        }

        [Test]
        public void UnplannedFrostStillPicksAtTheHit()
        {
            var g = New(1);
            g.boss.Frost = null;
            g.ev.Clear();
            AttackNow(g, "frost", -1);   // a test or a piece turn setting the kind: nothing planned
            var cells = FrostHit(g);
            Assert.IsNotNull(cells);
            Assert.Greater(cells.Count, 0, "it still ices gems");
        }

        // ---- a picked set of bosses (GameOptions.Bosses)
        static System.Collections.Generic.List<string> WalkSet(int? boss, int[] set, out Game last, int seed = 7919)
        {
            var log = new System.Collections.Generic.List<string>(); var names = new System.Collections.Generic.List<string>();
            var bot = new Heroes.Logic.Bots.HeroesBot { Boss = boss, Bosses = set, Log = _ => { }, Abilities = new[] { new AbilityPick { Hero = "Sola Brightstep", Sp = AbilitySets.VariantOf("Sola Brightstep", "frenzy").sp.Clone() } } };   // with her Rush the careful bot gets through all four
            bot.AfterStep = g => { foreach (var h in g.team) h.Hp = h.Max; if (names.Count == 0 || names[names.Count - 1] != g.boss.D.Name) names.Add(g.boss.D.Name); foreach (var e in g.ev) log.Add(e.T + " " + g.t + " " + g.boss.Hp); };
            last = bot.Run(seed, TeamPick.Picks(1, 1, 1, 1, 1), true).game; log.Insert(0, string.Join("|", names)); return log;
        }
        static string SetNames(params int[] set) => string.Join("|", System.Array.ConvertAll(set, i => Data.Bosses[i].Name));

        [Test]
        public void ASetOfBossesIsFoughtInOrder()
        {
            var all = WalkSet(null, new[] { 3, 1, 0, 2 }, out var g); Assert.AreEqual(SetNames(0, 1, 2, 3), all[0]); Assert.IsTrue(g.won); Assert.AreEqual(3, g.stage);
            var two = WalkSet(null, new[] { 1, 3 }, out g); Assert.AreEqual(SetNames(1, 3), two[0]); Assert.IsTrue(g.won); Assert.AreEqual(1, g.stage); Assert.IsFalse(g.single);
            Assert.AreEqual(Data.Bosses[1].Par + Data.Bosses[3].Par, g.par);
        }

        [Test]
        public void OneEntryIsTheSingleFightAndTheFirstThreeAreTheRun()
        {
            for (int b = 0; b < 4; b++) { CollectionAssert.AreEqual(WalkSet(b, null, out var a), WalkSet(null, new[] { b }, out var c)); Assert.IsTrue(c.single); Assert.AreEqual(b, c.stage); Assert.AreEqual(a.par, c.par); }
            CollectionAssert.AreEqual(WalkSet(null, null, out _), WalkSet(null, new[] { 0, 1, 2 }, out _));
        }
    }
}
