using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    /// <summary>The ideas being tried since 17 Dec (docs/design-guidelines.md, "Being tried now"): the ones that change the rules.</summary>
    public class TryingNowTests
    {
        // The owner's team: Vessa, Mirel, Thorne, Sola, Wren, with the abilities and pieces they had when these switches were made.
        static Game New(string lab, int boss = 0, int seed = 11)
        {
            var g = Rules.NewGame(new GameOptions { Seed = seed, Boss = boss, Lab = Lab.Parse("heropieces,hpstart," + lab), Team = TeamPick.Picks(1, 1, 1, 1, 1), Contracts = new string[0], Mode = "moves",
                Abilities = Data.Former.Select(f => new AbilityPick { Hero = f.Hero, Need = f.Need, Sp = f.Sp }).ToArray(), Pieces = Data.Former.Where(f => f.Piece != null).Select(f => new PiecePick { Hero = f.Hero, Key = f.Piece }).ToArray() });
            g.boss.Hp = g.boss.Max = 1e7; g.boss.Timer = 999; return g;
        }
        static void Steps(Game g, int n, List<GameEvent> o) { for (int i = 0; i < n; i++) { g.ev.Clear(); Rules.Step(g, 1 / 60.0); o.AddRange(g.ev); } }
        /// <summary>A board with no match and nothing special, every hero piece off it.</summary>
        static void Still(Game g)
        {
            for (int j = 0; j < 25; j++) { g.gems[j] = (j % 5 + 2 * (j / 5)) % 5; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; if (g.hpc != null) g.hpc[j] = -1; }
            g.hpq.Clear(); g.ev.Clear(); Assert.AreEqual(0, Rules.FindGroups(g).Count);
        }
        static void Put(Game g, int slot, int cell) { g.gems[cell] = g.team[slot].C; g.hpc[cell] = slot; }

        [Test]
        public void AllAreOffByDefaultAndListedFirstInTheLab()
        {
            var l = new Lab(); Assert.IsFalse(l.boardcast || l.specialcombo || l.roots);
            foreach (var k in new[] { "boardcast", "specialcombo", "roots" }) Assert.IsTrue(Data.LabSwitches.Any(s => s.Key == k), k);
            foreach (var k in new[] { "lure", "curtain", "icewall", "fuselink", "fuseleft", "quickchain", "discoveries", "spread", "landing", "boardcast", "specialcombo", "roots", "bossbreak", "ladder", "leftovers" }) { Assert.Contains(k, LabPanel.TryNow); Assert.IsFalse(HeroesSettings.CreateWithCodeDefaults().DefaultBool(k), k); Assert.IsFalse(HeroesSettings.I.DefaultBool(k), k + " in the shipped asset"); }
        }

        // ---- casts read the board ----

        /// <summary>Queues this hero and runs its one cast; gives back the special event.</summary>
        static GameEvent Cast(Game g, int slot)
        {
            foreach (var h in g.team) h.Charge = 0; g.queue.Add(slot); g.team[slot].Queued = true;
            var o = new List<GameEvent>(); Steps(g, 240, o); return o.First(e => e.T == "special" && e.Int("slot") == slot);
        }
        [Test]
        public void VessaHitsHarderForEachBlastUpToFour()
        {
            double Deal(string lab, int blasts) { var g = New(lab); Still(g); for (int j = 0; j < blasts; j++) g.sg[j * 2] = 1; double was = g.dealt; var e = Cast(g, 0); Assert.AreEqual(lab != "" && blasts > 0, e.Has("board")); return g.dealt - was; }
            double plain = Deal("", 3); Assert.AreEqual(plain, Deal("boardcast", 0), 1e-6, "nothing on the board, nothing more");
            Assert.AreEqual(plain * 1.2, Deal("boardcast", 1), 1e-6); Assert.AreEqual(plain * 1.6, Deal("boardcast", 3), 1e-6); Assert.AreEqual(plain * 1.8, Deal("boardcast", 7), 1e-6, "four at most");
        }
        [Test]
        public void MirelStaysOutBecauseHerHealAlreadyCountsTideGems()
        {
            double Heal(string lab) { var g = New(lab); Still(g); foreach (var h in g.team) { h.Max = 1000; h.Hp = 100; } Cast(g, 1); return g.team[2].Hp - 100; }
            Assert.AreEqual(Heal(""), Heal("boardcast"), 1e-6); var g2 = New("boardcast"); Still(g2); Assert.AreEqual(0, Rules.CastBonus(g2, g2.team[1]).Add);
        }
        [Test]
        public void ThornesShieldGrowsWithTheRowHisPieceIsIn()
        {
            double Shield(string lab, int cell) { var g = New(lab); Still(g); if (cell >= 0) Put(g, 2, cell); Cast(g, 2); return g.team[0].Shield; }
            double plain = Shield("", 22); Assert.Greater(plain, 0);
            Assert.AreEqual(plain, Shield("boardcast", -1), 1e-6, "off the board"); Assert.AreEqual(plain, Shield("boardcast", 1), 1e-6, "top row");
            Assert.AreEqual(plain * 1.6, Shield("boardcast", 22), 1e-6, "bottom row");
        }
        [Test]
        public void TheBonusShowsBeforeTheCast()
        {
            var g = New("boardcast"); Still(g); g.sg[3] = g.sg[9] = 1; var b = Rules.CastBonus(g, g.team[0]); CollectionAssert.AreEqual(new[] { 3, 9 }, b.Cells); Assert.AreEqual("+40% hit", HeroesGame.BonusText(g.team[0], b.Add));
            Assert.AreEqual(0, Rules.CastBonus(g, g.team[3]).Add, "Sola has none"); Assert.AreEqual(0, Rules.CastBonus(New(""), New("").team[0]).Add, "off");
        }
        // ---- hero and blast combos ----

        /// <summary>Two matching steps on a still board: a match of three Dusk gems in the top row, the middle one a blast, so its
        /// cross clears the top row and column 1. The piece of slot sits at the bottom of that column. All events of the resolve.</summary>
        static List<GameEvent> Caught(Game g, int slot, int steps = 60)
        {
            Still(g); foreach (int j in new[] { 0, 1, 2 }) g.gems[j] = 4; g.sg[1] = 1; if (slot >= 0) Put(g, slot, 21);
            Assert.AreEqual(1, Rules.FindGroups(g).Count, "test board: one match"); g.res = new Res { T = 0, Chain = 0 };
            var o = new List<GameEvent>(); for (int i = 0; i < steps && g.res != null; i++) { g.ev.Clear(); Rules.Step(g, 1 / 60.0); o.AddRange(g.ev); g.queue.Clear(); if (o.Any(e => e.T == "blast") && steps < 10) break; } return o;
        }
        static GameEvent Combo(List<GameEvent> ev) => ev.FirstOrDefault(e => e.T == "hpiece" && e.Str("op") == "combo");

        [Test]
        public void OnlyAPieceCaughtByABlastMakesACombo()
        {
            for (int s = 0; s < 5; s++)
            {
                Assert.IsNull(Combo(Caught(New(""), s)), "off");
                var e = Combo(Caught(New("specialcombo"), s)); Assert.IsNotNull(e, "slot " + s); Assert.AreEqual(s, e.Int("slot")); Assert.AreEqual(21, e.Int("j")); Assert.Greater(e.Int("n"), 3);
            }
            Assert.IsNull(Combo(Caught(New("specialcombo"), -1)), "no piece there");
            var g = New("specialcombo"); Still(g); foreach (int j in new[] { 0, 1, 2 }) g.gems[j] = 4; g.hpc[0] = 4; g.res = new Res { T = 0, Chain = 0 }; g.ev.Clear(); Rules.Step(g, 1 / 60.0);
            Assert.IsTrue(g.ev.Any(e => e.T == "hpiece" && e.Str("op") == "clear")); Assert.IsNull(Combo(g.ev), "a plain match is not one");
        }
        [Test]
        public void VessasComboBreaksTheGemsAroundHer()
        {
            var ev = Caught(New("specialcombo"), 0); Assert.AreEqual("burst", Combo(ev).Str("key"));
            var b = ev.First(e => e.T == "blast" && e.Int("kind") == 7); Assert.AreEqual(21, b.Int("at")); Assert.Greater(b.Ints("cells").Count, 2);
            Assert.IsTrue(b.Ints("cells").All(c => c >= 15 && c % 5 <= 2), "only squares around 21");
        }
        [Test]
        public void MirelsComboHealsForEachGemBroken()
        {
            double Hp(string lab, out int n) { var g = New(lab); foreach (var h in g.team) { h.Max = 1000; h.Hp = 100; } var ev = Caught(g, 1, 1); n = Combo(ev)?.Int("n") ?? 0; return g.team[0].Hp; }
            double off = Hp("", out _), on = Hp("specialcombo", out int gems); Assert.Greater(gems, 3); Assert.AreEqual(off + 1000 * Data.ComboHeal * gems, on, 1e-6);
        }
        [Test]
        public void ThornesComboShieldsTheHeroesOverTheBlast()
        {
            var g = New("specialcombo"); Caught(g, 2, 1); Assert.AreEqual(Data.ComboShield * 4, g.team[1].Shield, 1e-6, "four gems broke under slot 1: the blast's own gem was matched");
            Assert.Greater(g.team[3].Shield, 0); Assert.AreEqual(0, g.team[0].Shield, "only matched gems under slot 0");
        }
        [Test]
        public void SolasComboFillsEveryBarAndWrensSendsASecondMoth()
        {
            double Bar(string lab) { var g = New(lab); foreach (var h in g.team) h.Charge = 0; Caught(g, 3, 1); return g.team[2].Charge / g.team[2].Need; }
            Assert.AreEqual(Bar("") + Data.ComboCharge, Bar("specialcombo"), 1e-6);
            int Moths(string lab) => Caught(New(lab), 4).Count(e => e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == "moth");
            Assert.AreEqual(1, Moths("")); Assert.AreEqual(2, Moths("specialcombo"));
        }
        [Test]
        public void TheComboFollowsThePiecePowerPicked()
        {
            // Wren with Afterimage has no Moth, so no second moth: a picked power with no combo of its own hits once.
            Game Picked(TeamPick[] team, string hero, string key) =>
                Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse("heropieces,hpstart,specialcombo"), Team = team, Contracts = new string[0], Mode = "moves", Pieces = new[] { new PiecePick { Hero = hero, Key = key } } });
            var g = Picked(TeamPick.Picks(1, 1, 1, 1, 1), "Wren Gloamweaver", "afterimage"); g.boss.Hp = g.boss.Max = 1e7; g.boss.Timer = 999;
            Assert.AreEqual("afterimage", Rules.PowerOf(g.team[4]).Key); var ev = Caught(g, 4);
            Assert.AreEqual("hit", Combo(ev).Str("key")); Assert.IsFalse(ev.Any(e => e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == "moth"));
            // Oska with Dive: Dive has no combo either, so he hits once, the same as with Hook.
            g = Picked(TeamPick.Picks(1, 2, 1, 1, 1), "Oska Deepfang", "dive"); g.boss.Hp = g.boss.Max = 1e7; g.boss.Timer = 999;
            Assert.AreEqual("dive", Rules.PowerOf(g.team[1]).Key); double was = g.dealt; ev = Caught(g, 1);
            Assert.AreEqual("hit", Combo(ev).Str("key")); Assert.Greater(g.dealt, was);
            // and the hero page says so
            Assert.AreEqual("also hits the boss for 1.5x attack", Rules.ComboText(Data.PiecePowerOf("Wren Gloamweaver")));
            Assert.AreEqual("also sets off one more nearby blast", Rules.ComboText(Data.PieceOption("Wren Gloamweaver", "moth")));
            StringAssert.Contains("also hits the boss for 1.5x attack", MenuText.PieceLines(new[] { "Wren Gloamweaver" }, n => Data.PiecePowerOf(n), true)[1]);
        }
        [Test]
        public void TheHeroPageSaysWhatACaughtPieceAdds()
        {
            foreach (var row in Data.Heroes) foreach (var h in row) StringAssert.DoesNotContain("  ", Rules.ComboText(Data.PiecePowerOf(h.Name)));
            var l = MenuText.PieceLines(new[] { "Vessa Coalheart" }, null, true); StringAssert.EndsWith("Caught by a blast or prism, it also breaks the plain gems around it after the gems land.", l[1]);
        }
        // ---- the Colossus's roots ----

        static void Raise(Game g) { var b = g.boss; b.Kind = "mega"; b.Alt = null; b.Broken = false; b.Timer = 5; b.Target = 4; Rules.MarkCounter(g); }
        /// <summary>One move of the boss's clock, with nothing cleared.</summary>
        static List<GameEvent> Move(Game g) { var o = new List<GameEvent>(); g.pendTick = 1; Steps(g, 1, o); return o; }

        [Test]
        public void OnlyTheColossusGrowsRootsFourOfThemInASquare()
        {
            for (int seed = 1; seed < 30; seed++)
            {
                var g = New("roots", 0, seed); Raise(g); var m = g.boss.Marks; Assert.AreEqual(4, m.Distinct().Count()); Assert.AreEqual(6, g.boss.MegaNeed); Assert.AreEqual(4, Rules.MarksLeft(g));
                Assert.AreEqual(1, m.Max(j => j % 5) - m.Min(j => j % 5)); Assert.AreEqual(1, m.Max(j => j / 5) - m.Min(j => j / 5));
                Assert.Contains(g.boss.RootFrom, m); Assert.IsFalse(m.Contains(g.boss.RootTo)); Assert.IsTrue(Rules.GemAdj(g.boss.RootFrom, g.boss.RootTo));
            }
            var r = New("roots", 1); Raise(r); Assert.IsNull(r.boss.Marks); var c = New("roots,counter", 1); Raise(c); Assert.AreEqual(6, c.boss.Marks.Count, "the boss counter still marks six squares on the others");
            var off = New("", 0); Raise(off); Assert.IsNull(off.boss.Marks);
        }
        [Test]
        public void OneRootGrowsAMoveWhereTheShootPointsUpToSix()
        {
            var g = New("roots"); Still(g); Raise(g);
            for (int n = 5; n <= 8; n++)
            {
                int to = g.boss.RootTo; var ev = Move(g); if (n > 6) { Assert.AreEqual(6, g.boss.Marks.Count); Assert.IsFalse(ev.Any(e => e.T == "rootgrow")); continue; }
                Assert.AreEqual(n, g.boss.Marks.Count); Assert.Contains(to, g.boss.Marks); Assert.AreEqual(to, ev.Single(e => e.T == "rootgrow").Int("to"));
            }
        }
        [Test]
        public void ClearingTheRootAShootComesFromMakesItWither()
        {
            var g = New("roots"); Still(g); Raise(g); g.boss.Marks = new List<int> { 0, 1, 5, 6 }; g.boss.RootFrom = 1; g.boss.RootTo = 2; foreach (int j in new[] { 0, 1, 2 }) g.gems[j] = 4;
            g.res = new Res { T = 0, Chain = 0 }; var o = new List<GameEvent>(); Steps(g, 1, o); Assert.AreEqual(-1, g.boss.RootTo); Assert.AreEqual(2, Rules.MarksLeft(g));
            g.res = null; var ev = Move(g); Assert.IsFalse(ev.Any(e => e.T == "rootgrow")); Assert.AreEqual(2, g.boss.Marks.Count); Assert.GreaterOrEqual(g.boss.RootTo, 0, "a new shoot starts");
        }
        [Test]
        public void TheLastRootDropsTheArmAndTheColossusPlacesNoSpikes()
        {
            var g = New("roots"); Still(g); Raise(g); g.boss.Marks = new List<int> { 0, 2 }; foreach (int j in new[] { 0, 1, 2 }) g.gems[j] = 4;
            g.res = new Res { T = 0, Chain = 0 }; var o = new List<GameEvent>(); Steps(g, 1, o); Assert.IsTrue(g.boss.Broken); Assert.Greater(g.vuln, 0); Assert.AreEqual(1, o.Count(e => e.T == "megabreak"));
            Assert.IsTrue(Placed("pieces", 4).Contains("spike")); CollectionAssert.DoesNotContain(Placed("pieces,roots", 4), "spike"); CollectionAssert.Contains(Placed("pieces,roots", 4), "shell");
        }
        static List<string> Placed(string lab, int seeds)
        {
            var l = new List<string>();
            for (int seed = 1; seed <= seeds; seed++)
            {
                var g = New(lab, 0, seed); g.boss.Timer = 1; foreach (var h in g.team) h.Max = h.Hp = 1e6;
                for (int i = 0; i < 12; i++) { g.boss.Timer = 1; foreach (var e in Move(g)) if (e.T == "piece" && e.Str("op") == "place") l.Add(e.Str("k")); g.res = null; g.queue.Clear(); g.over = false; }
            }
            return l;
        }
        [Test]
        public void RootsLeftCostTheTargetAThirdOfItsHealthEach()
        {
            var g = New("roots"); Still(g); Raise(g); foreach (var h in g.team) h.Max = h.Hp = 900; g.boss.Marks = new List<int> { 12, 13 }; g.boss.Timer = 1;
            var ev = Move(g); var hurt = ev.First(e => e.T == "hurt"); Assert.AreEqual(900 * Data.CounterHit * 2 / 6, hurt.Num("d") + hurt.Num("blocked"), 1);
            StringAssert.Contains("33%", MenuText.MegaLine(Data.Bosses[0], 6, 0, false, false, true));
        }
        [Test]
        public void AFightPlaysTheSameFromACopyWithEverySwitchOn()
        {
            var g = New("roots,boardcast,specialcombo,pieces,elements,teamup,break,fusion,combo"); g.boss.Timer = 1; Raise(g); var c = GameCopy.Of(g);
            foreach (var x in new[] { g, c }) for (int i = 0; i < 3000 && !x.over; i++) { if (Rules.CanSwap(x)) for (int j = 0; j < 24; j++) if ((j % 5 < 4 && Rules.SwapGems(x, j, j + 1)) || (j < 20 && Rules.SwapGems(x, j, j + 5))) break; Rules.Step(x, 1 / 60.0); x.ev.Clear(); }
            Assert.AreEqual(g.dealt, c.dealt, 1e-6); CollectionAssert.AreEqual(g.gems, c.gems); Assert.AreEqual(g.boss.RootTo, c.boss.RootTo);
        }
        // ---- spreading embers (the Cinder Swarm) ----

        static void Arm(int moves, double hit, int cap) { Data.SpreadMoves = moves; Data.SpreadHit = hit; Data.SpreadCap = cap; }
        static (int, double, int) ArmNow() => (Data.SpreadMoves, Data.SpreadHit, Data.SpreadCap);
        static Game Swarm(string lab = "", int seed = 11) { var g = New("spread," + lab, 3, seed); Still(g); foreach (var h in g.team) h.Max = h.Hp = 1e6; return g; }
        /// <summary>Sets the Swarm's next attack: its count in the cycle, its kind and its wait.</summary>
        static void Next(Game g, int n, string kind, int timer) { var b = g.boss; b.N = n; b.NN = n; b.Kind = kind; b.Alt = null; b.Broken = false; b.Timer = timer; b.Target = 0; }
        static void Ember(Game g, int j, int spark = -1) => g.piece[j] = new Piece { K = "ember", N = 0, Spark = spark };
        static List<GameEvent> Settle(Game g, List<GameEvent> o) { for (int i = 0; i < 600 && (g.res != null || g.pendTick != 0); i++) Steps(g, 1, o); return o; }

        [Test]
        public void TheSwarmLightsTwoEmbersOnTheFirstAttackOfEveryCycleAndIgnoresTheCounter()
        {
            int seeded = 0;
            foreach (var lab in new[] { "", "pieces", "pieces,counter" })
            {
                var g = Swarm(lab); int fires = 0;
                for (int i = 0; i < 80 && g.boss.N < 20; i++)
                {
                    int n0 = g.boss.N; g.boss.Timer = 1; foreach (var h in g.team) h.Hp = h.Max; var ev = Move(g); g.res = null; g.queue.Clear(); g.cine = null;
                    if (g.boss.N == n0) { Assert.IsFalse(ev.Any(e => e.Str("by") == "seed")); continue; }   // a cast's turn, no tick
                    int seeds = ev.Count(e => e.T == "piece" && e.Str("op") == "place" && e.Str("by") == "seed");
                    Assert.AreEqual(n0 % Data.MegaEvery == 0 ? Data.SpreadSeed : 0, seeds, lab + " attack " + n0); seeded += seeds;
                    Assert.IsFalse(ev.Any(e => e.T == "piece" && e.Str("op") == "place" && e.Str("k") == "ember" && e.Str("by") != "seed"), "a sweep lights no embers of its own");
                    if (g.boss.Kind == "mega") Assert.IsNull(g.boss.Marks, "no counter patch on the Swarm");
                    fires += ev.Count(e => e.T == "megafizz" || (e.T == "bossatk" && e.Str("kind") == "mega"));
                    Assert.LessOrEqual(Rules.EmberCount(g), Data.SpreadCap);
                    Assert.IsTrue(g.piece.Where(p => p != null && p.K == "ember").All(p => p.N == 0), "no fuse");
                }
                Assert.AreEqual(5, fires, lab);
            }
            Assert.AreEqual(3 * 5 * Data.SpreadSeed, seeded);
            var off = New("pieces", 3); Still(off); Next(off, 0, "strike", 1); Assert.IsFalse(Move(off).Any(e => e.Str("by") == "seed"), "off by default");
            var other = New("spread", 0); Still(other); Next(other, 0, "strike", 1); Assert.IsFalse(Move(other).Any(e => e.Str("by") == "seed"), "only the Swarm");
        }
        [Test]
        public void EmbersSpreadWhereTheSparkPointsEveryMoveButTheOneWildfireLandsOn()
        {
            var keep = ArmNow();
            try
            {
                foreach (var (moves, hit, cap) in new[] { (1, 0.1, 6), (2, 0.05, 12) })
                {
                    Arm(moves, hit, cap); var g = Swarm(); Next(g, 0, "strike", 1); Move(g);
                    Assert.AreEqual(2, Rules.EmberCount(g)); Assert.AreEqual(System.Math.Min(moves, 2), Rules.Sparks(g).Count, "the next spread shows a move ahead");
                    var to = Rules.Sparks(g).Select(x => x.to).ToList(); g.boss.Timer = 5; var ev = Move(g);
                    CollectionAssert.AreEquivalent(to, ev.Where(e => e.Str("op") == "spread").Select(e => e.Int("j"))); Assert.AreEqual(2 + to.Count, Rules.EmberCount(g));
                    for (int i = 0; i < 10; i++) { g.boss.Timer = 5; Move(g); } Assert.AreEqual(cap, Rules.EmberCount(g), "up to the cap");
                    Next(g, 3, "mega", 1); var land = Move(g);
                    Assert.IsFalse(land.Any(e => e.Str("op") == "spread"), "no spread on the move Wildfire lands");
                    Assert.AreEqual(cap, land.Single(e => e.T == "bossatk").Int("embers")); Assert.AreEqual(0, Rules.EmberCount(g), "Wildfire burns them all up");
                }
            }
            finally { Arm(keep.Item1, keep.Item2, keep.Item3); }
        }
        [Test]
        public void LeftAloneBothArmsReachSixtyPercent()
        {
            var keep = ArmNow();
            try
            {
                foreach (var (moves, hit, cap) in new[] { (1, 0.1, 6), (2, 0.05, 12) })
                {
                    Arm(moves, hit, cap); var g = Swarm(); Next(g, 0, "strike", 1); GameEvent fire = null;
                    for (int i = 0; i < 20 && fire == null; i++) { fire = Move(g).FirstOrDefault(e => e.T == "bossatk" && e.Str("kind") == "mega"); g.res = null; g.queue.Clear(); }
                    Assert.IsNotNull(fire); Assert.AreEqual(0.6, fire.Int("embers") * hit, 1e-9, "arm " + moves);
                }
            }
            finally { Arm(keep.Item1, keep.Item2, keep.Item3); }
        }
        [Test]
        public void AMatchNextToAnEmberPutsItOutAndItsSparkWithIt()
        {
            var g = Swarm(); Next(g, 1, "strike", 5); Ember(g, 5, 2); Ember(g, 24); foreach (int j in new[] { 0, 1, 2 }) g.gems[j] = 4;
            g.res = new Res { T = 0, Chain = 0 }; var o = new List<GameEvent>(); Steps(g, 1, o);
            var put = o.Single(e => e.T == "piece" && e.Int("j") == 5); Assert.AreEqual("defuse", put.Str("op")); Assert.AreEqual(1, put.Int("chain"), "the player's own link"); Assert.IsFalse(put.Bool("cast"));
            Assert.IsNull(g.piece[5]); Assert.AreEqual(1, g.pst["embers_you"]);
            Settle(g, o); g.res = null; var ev = Move(g); Assert.IsFalse(ev.Any(e => e.Str("op") == "spread"), "the spark went out with its ember");
            Assert.AreEqual(1, Rules.Sparks(g).Count, "the ember left gets a new spark");
        }
        [Test]
        public void WildfireTakesAShareForEachEmberLeft()
        {
            var keep = ArmNow();
            try
            {
                foreach (var (moves, hit, cap) in new[] { (1, 0.1, 6), (2, 0.05, 12) })
                {
                    Arm(moves, hit, cap); var g = Swarm(); foreach (var h in g.team) h.Max = h.Hp = 1000;
                    Ember(g, 6); Ember(g, 12); Ember(g, 18); Next(g, 3, "mega", 1); Assert.AreEqual(3 * hit, Rules.EmberShare(g), 1e-9);
                    var hurt = Move(g).Where(e => e.T == "hurt").ToList(); Assert.AreEqual(5, hurt.Count);
                    foreach (var e in hurt) Assert.AreEqual(1000 * hit * 3, e.Num("d") + e.Num("blocked"), 1);
                    Assert.AreEqual(1, g.megaLanded); Assert.AreEqual(0, Rules.EmberCount(g));
                }
            }
            finally { Arm(keep.Item1, keep.Item2, keep.Item3); }
        }
        [Test]
        public void WithNoEmberLeftWildfireFizzlesAndTheSwarmIsDazed()
        {
            var g = Swarm("break"); Next(g, 3, "mega", 1); g.vuln = 0; var ev = Move(g);
            Assert.IsTrue(ev.Single(e => e.T == "megafizz").Bool("embers")); Assert.IsFalse(ev.Any(e => e.T == "hurt")); Assert.Greater(g.vuln, 0);
            Assert.AreEqual(1, g.megaFizz); Assert.AreEqual(0, g.megaLanded);
            // damage no longer breaks it, and a full Daze meter only holds it back
            var d = Swarm("break"); Ember(d, 12); Next(d, 3, "mega", 3); d.boss.MegaNeed = 1; double was = d.boss.Hp;
            foreach (int j in new[] { 0, 1, 2 }) d.gems[j] = 4; d.res = new Res { T = 0, Chain = 0 }; Settle(d, new List<GameEvent>());
            Assert.Less(d.boss.Hp, was); Assert.IsFalse(d.boss.Broken, "damage does not break it");
            typeof(Rules).GetMethod("AddBreak", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { d, d.boss.BrkMax });
            Assert.IsFalse(d.boss.Broken); Assert.AreEqual(3 + d.boss.D.Turns, d.boss.Timer, "a full Daze meter holds it back");
            StringAssert.Contains("10% of every hero's health", MenuText.MegaLine(Data.Bosses[3], 0, 0, false, false, false, true));
        }
        [Test]
        public void ASwarmFightWithEmbersPlaysTheSameFromACopy()
        {
            var g = New("spread,pieces,elements,teamup,break,fusion,combo", 3); g.boss.Timer = 1; var c = GameCopy.Of(g);
            foreach (var x in new[] { g, c }) for (int i = 0; i < 3000 && !x.over; i++) { if (Rules.CanSwap(x)) for (int j = 0; j < 24; j++) if ((j % 5 < 4 && Rules.SwapGems(x, j, j + 1)) || (j < 20 && Rules.SwapGems(x, j, j + 5))) break; Rules.Step(x, 1 / 60.0); x.ev.Clear(); }
            Assert.AreEqual(g.dealt, c.dealt, 1e-6); CollectionAssert.AreEqual(g.gems, c.gems); CollectionAssert.AreEqual(Rules.Sparks(g), Rules.Sparks(c));
            Assert.Greater(g.pst.TryGetValue("spread", out var n) ? n : 0, 0, "the fire spread in this fight");
        }
        // ---- the swarm follows your swaps ----

        [Test]
        public void TheSwarmFollowsEverySwapAndDrownsInTheWater()
        {
            Assert.IsFalse(new Lab().lure, "off by default");
            Game Charging(string lab, int boss, int seed) { var g = New(lab, boss, seed); Next(g, 2, "strike", 1); Move(g); Assert.AreEqual("mega", g.boss.Kind); g.boss.Timer = 999; g.ev.Clear(); return g; }
            Assert.AreEqual(-1, Charging("", 3, 3).boss.Swarm, "off"); for (int i = 0; i < 3; i++) Assert.AreEqual(-1, Charging("lure", i, 3).boss.Swarm, "only the Cinder Swarm");
            // one step toward the middle of the swap, slanting when it is off to both sides, none when the swap is right there
            Assert.AreEqual(6, Rules.SwarmStep(0, 23, 24)); Assert.AreEqual(5, Rules.SwarmStep(0, 15, 20)); Assert.AreEqual(1, Rules.SwarmStep(0, 3, 4)); Assert.AreEqual(12, Rules.SwarmStep(12, 12, 13)); Assert.AreEqual(12, Rules.SwarmStep(12, 7, 12)); Assert.AreEqual(8, Rules.SwarmStep(12, 3, 4));
            int moved = 0, stopped = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                var g = Charging("lure,counter,spread,pieces,fusion", 3, seed); var b = g.boss; Assert.IsNull(b.Marks, "no patch as well"); Assert.IsTrue(Rules.SwarmOut(g)); Assert.AreEqual(Data.LureSteps, Rules.Steps(b.Swarm, b.Well)); Assert.IsFalse(Rules.SpreadOn(g.lab, b.D)); Assert.IsTrue(g.piece.All(p => p == null), "no pieces");
                bool nearer = false; var before = g.boss.Fires;
                for (int j = 0; j < 25; j++) foreach (int d in new[] { 1, 5 })
                {
                    if (j + d >= 25 || (d == 1 && j % 5 == 4)) continue; var c = Heroes.Logic.Bots.GameCopy.Of(g); if (!Rules.SwapGems(c, j, j + d)) continue;
                    int want = Rules.SwarmStep(b.Swarm, j, j + d); Assert.AreEqual(want, c.boss.Swarm); CollectionAssert.AreEqual(want == b.Swarm ? new int[0] : new[] { b.Swarm }, c.boss.Fires); nearer |= Rules.Steps(want, b.Well) < Data.LureSteps;
                    for (int i = 0; i < 6000 && c.res != null; i++) Steps(c, 1, new List<GameEvent>()); Assert.AreEqual(want, c.boss.Swarm, "falling gems and blasts do not move it"); moved++;
                }
                Assert.IsTrue(nearer, "it can be answered from the board it comes on"); Assert.AreEqual(0, before.Count, "a copy of the fight has fires of its own");
                // one step from the water, a swap on the water stops it
                g.boss.Swarm = g.boss.Well == 12 ? 7 : 12; g.boss.Well = g.boss.Swarm == 12 ? 13 : 12;
                foreach (var (a, c) in new[] { (13, 14), (12, 13), (12, 17) }) if (!g.boss.Broken && Rules.SwarmStep(g.boss.Swarm, a, c) == g.boss.Well && Rules.SwapGems(g, a, c)) { Assert.IsTrue(g.boss.Broken); Assert.IsTrue(g.ev.Any(e => e.T == "megabreak" && e.Bool("lure"))); Assert.IsFalse(Enumerable.Range(0, 5).Any(x => Rules.Burning(g, x)), "every fire is out"); Assert.Greater(g.vuln, 0); stopped++; }
            }
            Assert.Greater(moved, 100); Assert.Greater(stopped, 3);
            // still loose: the heroes over the burning columns are hit, and nobody else
            var land = Charging("lure", 3, 5); land.boss.Swarm = 6; land.boss.Fires = new List<int> { 13, 18 }; land.boss.Timer = 1; foreach (var h in land.team) { h.Max = h.Hp = 1000; h.Shield = 0; }
            var ev = Move(land); CollectionAssert.AreEquivalent(new[] { 1, 3 }, ev.Where(e => e.T == "hurt").Select(e => e.Int("slot"))); Assert.IsTrue(ev.Where(e => e.T == "hurt").All(e => System.Math.Abs(e.Num("d") + e.Num("blocked") - 600) < 1)); Assert.AreEqual(-1, land.boss.Swarm);
        }

        [Test]
        public void EveryWordAboutTheLooseSwarmNamesTheWaterAndNeverDamage()
        {
            var d = Data.Bosses[3]; string trait = HeroesGame.BossTraits(d, true, false, false, false, true, true).First(t => t.Key == "mega").Value.Value, page = MenuText.MegaLine(d, 3, 0, false, true, false, false, false, true);
            string all = page + trait + MenuText.DazeLine(d, true, false, true) + string.Join(" ", MenuText.Traits(d, 0, true, false, false));
            foreach (var s in new[] { page, trait }) { StringAssert.Contains("into the water", s); StringAssert.Contains("60%", s); StringAssert.Contains("you swapped", s.Replace("follows your swaps", "you swapped")); }
            StringAssert.Contains("only the water stops the swarm", all); foreach (var bad in new[] { "while it charges to stop it", "marked square", "damage</b>", "ember" }) StringAssert.DoesNotContain(bad, all.ToLowerInvariant());
            StringAssert.DoesNotContain("water", MenuText.MegaLine(d, 0, 0, false) + MenuText.DazeLine(d, true)); StringAssert.Contains("into the water", TutorialCoach.HintText("lure"));
        }

        [Test]
        public void TheSheetOfTheSwarmHoldsFourLoops()
        {
            var f = VFX.FxArt.Flip(LureFx.Sheet); Assert.AreEqual(LureFx.Lip + LureFx.Loop, f.frames); Assert.AreEqual(f.frames, f.cols * f.rows);
            var t = VFX.FxArt.Tex(LureFx.Sheet); Assert.AreEqual(t.width / f.cols, t.height / f.rows, "square cells"); Assert.IsTrue(Heroes.Presentation.Abilities.FlipLoader.For(new string[0], 0, lure: true).Contains(LureFx.Sheet)); Assert.IsFalse(Heroes.Presentation.Abilities.FlipLoader.For(new string[0], 0).Contains(LureFx.Sheet));
        }

        // ---- ice wall ----

        [Test]
        public void OnlyASwapAcrossTheIceWallCracksItOnceForEachLinkOfItsChain()
        {
            Assert.IsFalse(new Lab().icewall, "off by default"); Assert.IsFalse(HeroesSettings.CreateWithCodeDefaults().DefaultBool("icewall"));
            // the Warden's attack before its mega lands, and Whiteout is planned
            Game Charging(string lab, int boss, int seed) { var g = New(lab, boss, seed); Next(g, 2, "strike", 1); Move(g); Assert.AreEqual("mega", g.boss.Kind); g.boss.Timer = 999; g.ev.Clear(); return g; }
            Assert.AreEqual(-1, Charging("", 1, 3).boss.Wall, "off"); Assert.AreEqual(-1, Charging("icewall", 0, 3).boss.Wall, "only the Warden"); Assert.IsNotNull(Charging("counter", 1, 3).boss.Marks);
            int across = 0, elsewhere = 0, broke = 0, most = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                var g = Charging("icewall,counter,fusion", 1, seed); var b = g.boss; Assert.IsNull(b.Marks, "no patch as well"); Assert.IsTrue(Rules.WallUp(g)); Assert.AreEqual(3, b.MegaNeed);
                Assert.Greater(Rules.LinePlays(g, b.Wall), 0, "it can be answered from the board it comes on"); int plays = 0;
                for (int j = 0; j < 25; j++) foreach (int d in new[] { 1, 5 })
                {
                    if (j + d >= 25 || (d == 1 && j % 5 == 4)) continue;
                    var c = Heroes.Logic.Bots.GameCopy.Of(g); if (!Rules.SwapGems(c, j, j + d)) continue;
                    bool crosses = b.Wall < 4 ? d == 1 && j % 5 == b.Wall : d == 5 && j / 5 == b.Wall - 4; int links = 0; var ev = new List<GameEvent>();
                    for (int i = 0; i < 6000 && c.res != null; i++) { var r = c.res; Steps(c, 1, ev); links = r.Chain; }
                    int cracks = ev.Count(e => e.T == "wall" && e.Str("op") == "crack"); most = System.Math.Max(most, links);
                    Assert.AreEqual(crosses ? System.Math.Min(3, links) : 0, cracks, "seed " + seed + " swap " + j + "+" + d + " links " + links);
                    Assert.AreEqual(cracks == 3, c.boss.Broken); Assert.AreEqual(cracks == 3 ? 1 : 0, ev.Count(e => e.T == "megabreak"));
                    if (crosses) { if (links > 0) plays++; across++; if (cracks == 3) broke++; } else elsewhere++;
                }
                Assert.LessOrEqual(plays, Rules.LinePlays(g, b.Wall));
            }
            Assert.Greater(across, 40); Assert.Greater(elsewhere, 100); Assert.Greater(broke, 3, "one long chain across it brings it down"); Assert.Greater(most, 3);
            // two layers down: Whiteout still lands, for the last one's two thirds; all three down: it fizzles
            var half = Charging("icewall", 1, 5); half.boss.Mdmg = 2; half.boss.Timer = 1; foreach (var h in half.team) { h.Max = h.Hp = 1000; h.Shield = 0; }
            var land = Move(half); Assert.AreEqual(1000 * 2 / 3.0, land.Where(e => e.T == "hurt").Sum(e => e.Num("d") + e.Num("blocked")), 1); Assert.AreEqual(-1, half.boss.Wall);
            var stop = Charging("icewall", 1, 5); stop.boss.Mdmg = 3; stop.boss.Broken = true; stop.boss.Timer = 1; Assert.IsTrue(Move(stop).Any(e => e.T == "megafizz"));
            // while it stands the Warden chills nothing, and damage does not stop it
            var up = Charging("icewall", 1, 5); up.boss.Timer = 5; System.Array.Clear(up.ice, 0, 25); Move(up); Assert.IsTrue(up.ice.All(v => v == 0)); Assert.IsTrue(Rules.WallUp(up));
        }
        [Test]
        public void NoGemIsChilledOnTheMoveTheIceWallFalls()
        {
            int broke = 0, chilledAfter = 0, chilledAsBefore = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                var g = New("icewall,fusion", 1, seed); Next(g, 2, "strike", 1); Move(g); g.boss.Timer = 999; System.Array.Clear(g.ice, 0, 25); g.ev.Clear();
                for (int j = 0; j < 25; j++) foreach (int d in new[] { 1, 5 })
                {
                    if (j + d >= 25 || (d == 1 && j % 5 == 4) || !Rules.Across(g.boss.Wall, j, j + d)) continue;
                    var c = GameCopy.Of(g); if (!Rules.SwapGems(c, j, j + d)) continue;
                    var ev = new List<GameEvent>(); Settle(c, ev); if (!ev.Any(e => e.T == "megabreak")) continue;
                    // the move ended (Settle waits for its tick) and nothing froze; the next quiet move chills again
                    broke++; Assert.IsFalse(ev.Any(e => e.T == "frost"), "seed " + seed + " swap " + j + "+" + d); Assert.IsFalse(c.boss.WallFell);
                    if (Move(c).Any(e => e.T == "frost" && e.Bool("chill"))) chilledAfter++;
                }
                // with the switch off a quiet move chills as it always did
                var off = New("fusion", 1, seed); System.Array.Clear(off.ice, 0, 25); if (Move(off).Any(e => e.T == "frost" && e.Bool("chill"))) chilledAsBefore++;
            }
            Assert.Greater(broke, 3); Assert.Greater(chilledAfter, 0); Assert.Greater(chilledAsBefore, 20);
        }

        [Test]
        public void EveryWordAboutWhiteoutNamesTheIceWallAndNeverDamage()
        {
            var d = Data.Bosses[1]; var trait = HeroesGame.BossTraits(d, true, false, false, true).First(t => t.Key == "mega").Value.Value;
            string page = MenuText.MegaLine(d, 3, 0, false, true, false, false, true), all = page + trait + MenuText.DazeLine(d, true, true) + string.Join(" ", MenuText.Traits(d, 0, true)) + string.Join(" ", MenuText.BoardLines(d, true, true).Select(l => l.Text));
            foreach (var s in new[] { page, trait }) { StringAssert.Contains("across the ice", s); StringAssert.Contains("3 layers", s.Replace("three", "3")); }
            StringAssert.Contains("67%", page); StringAssert.Contains("an ability adds", page); StringAssert.Contains("while its ice wall stands", all); StringAssert.Contains("only breaking the ice wall stops it", all);
            foreach (var bad in new[] { "while it charges to stop it", "marked square", "damage</b>" }) StringAssert.DoesNotContain(bad, all);
            StringAssert.DoesNotContain("ice wall", MenuText.MegaLine(d, 0, 0, false) + MenuText.DazeLine(d, true)); StringAssert.DoesNotContain("Not drawn", SettingText.Help("icewall") + Data.LabSwitches.First(s => s.Key == "icewall").Text);
        }

        [Test]
        public void EachStateOfTheIceWallHasItsOwnPictureAndLoudness()
        {
            Assert.AreEqual(3, new[] { 3, 2, 1 }.Select(IceWall.RestFrame).Distinct().Count()); Assert.Less(IceWall.RestFrame(1), VFX.FxArt.Flip(IceWall.Sheet).frames);
            var k = Tuning<IceWallTuning>.I; Assert.AreEqual(Data.WallLayers + 1, k.loud.Length); Assert.AreEqual(k.loud.Length, k.shards.Length);
            for (int i = 1; i < k.loud.Length; i++) { Assert.Greater(k.loud[i].x, k.loud[i - 1].x); Assert.Greater(k.loud[i].y, k.loud[i - 1].y); Assert.Greater(k.shards[i], k.shards[i - 1]); }
        }
        // ---- landing preview and loudness ladder ----

        [Test]
        public void TheLandingPreviewIsWhereTheGemsReallyLand()
        {
            int swaps = 0, moved = 0, made = 0, still = 0;
            for (int seed = 1; seed <= 60; seed++)
                for (int j = 0; j < 25; j++) foreach (int d in new[] { 1, 5 })
                {
                    if (j + d >= 25 || (d == 1 && j % 5 == 4)) continue;
                    var g = New("fusion,pieces", seed % 4, seed); var w = Heroes.Logic.SwapWorth.Of(g, j, j + d); if (!w.Ok) continue;
                    Assert.IsTrue(Rules.SwapGems(g, j, j + d)); swaps++; GameEvent fall = null;
                    for (int i = 0; i < 400 && fall == null && g.res != null; i++) { g.ev.Clear(); Rules.Step(g, 1 / 60.0); fall = g.ev.FirstOrDefault(e => e.T == "fall"); }
                    if (fall == null) { Assert.AreEqual(0, w.Lands.Count); continue; }
                    var f = fall.Ints("fall"); var born = g.ev.Where(e => e.T == "born").Select(e => e.Int("j")).ToList(); made += born.Count; still += born.Count(i => f[i] == 0);
                    int old = Enumerable.Range(0, 25).Count(i => f[i] > 0 && i / 5 >= f[i % 5]); Assert.AreEqual(old + born.Count(i => f[i] == 0), w.Lands.Count); Assert.AreEqual(born.Count, w.Lands.Count(l => l.New), "every blast and prism the match makes is shown");
                    foreach (var l in w.Lands) { moved++; Assert.AreEqual(f[l.To] * 5, l.To - l.From); Assert.AreEqual(g.gems[l.To], l.C, "seed " + seed + " cell " + l.To); Assert.AreEqual(g.hpc[l.To], l.Slot); Assert.AreEqual(g.sg[l.To], l.Sg); if (l.New) { Assert.Contains(l.From, born); Assert.Greater(l.Sg, 0); } }
                }
            Assert.Greater(swaps, 60); Assert.Greater(moved, 200); Assert.Greater(made, 10); Assert.Greater(still, 0, "some stay where they are made");
        }
        [Test]
        public void EachRungOfTheLadderIsLouderThanTheOneBelow()
        {
            var k = UnityEngine.ScriptableObject.CreateInstance<LadderTuning>();
            Assert.Less(k.Match(3, 1), k.Match(4, 1)); Assert.Less(k.Match(4, 1), k.Match(5, 1)); Assert.Less(k.Chime(3, 1), k.Chime(5, 1));
            for (int n = 2; n < 6; n++) { Assert.Less(k.Match(3, n - 1), k.Match(3, n)); Assert.Less(k.Chain(n).x, k.Chain(n + 1).x); }
            Assert.GreaterOrEqual(k.mega.x, k.Chain(9).x); Assert.Greater(k.kill.x, k.mega.x); Assert.Greater(k.kill.y, k.mega.y); Assert.Less(k.shake[1], k.shake[6]);
            Assert.AreEqual(7, k.shake.Length); Assert.AreEqual(6, k.stop.Length); UnityEngine.Object.DestroyImmediate(k);
        }
        /// <summary>Is stopping a mega skill or luck? The player bot fights each case with today's default switches plus the case's,
        /// once going all out to stop the mega (MegaCare 1) and once ignoring it (MegaCare 0). Compare the gap with Boss counter's
        /// from this same report (the first case), not with State.md's 75% against 51%: that 51 was a bot chasing only damage. Edit Cases for the idea under test. Writes _run/mega-bot.txt. Slow: run by name.</summary>
        static readonly (string name, string lab, int boss, int moves, double hit, int cap)[] Cases =
        {
            ("Boss counter, Cinder Swarm", "counter", 3, 1, 0.1, 6),
            ("Spreading embers A (1 a move, 10% each, cap 6)", "spread", 3, 1, 0.1, 6),
            ("Spreading embers B (2 a move, 5% each, cap 12)", "spread", 3, 2, 0.05, 12),
        };
        [Test, Explicit]
        public void MegaStopBotReport()
        {
            var def = HeroesSettings.CreateWithCodeDefaults(); string lab = string.Join(",", Data.LabSwitches.Where(w => def.DefaultBool(w.Key)).Select(w => w.Key));
            int n = 100; var lines = new List<string> { "Single fight, owner's team, " + n + " fights each, same seeds. Defaults: " + lab,
                "Wildfire damage: share of each hero's full health per Wildfire due, a stopped one counting 0. Chain: the longest link of each move, averaged." };
            var keep = ArmNow();
            try
            {
                foreach (var (name, extra, boss, am, ah, ac) in Cases)
                    foreach (var care in new[] { 1.0, 0.0 })
                    {
                        Arm(am, ah, ac);
                        int fizz = 0, fires = 0, wins = 0, you = 0, fall = 0, cast = 0, moved = 0, chainMoves = 0; double moves = 0, hurt = 0, chains = 0;
                        for (int s = 0; s < n; s++)
                        {
                            var bot = new PlayerBot { Lab = Lab.Parse(lab + "," + extra), Boss = boss, Samples = 2, MegaCare = care }; int cur = 0;
                            bot.AfterStep = g =>
                            {
                                if (g.ev.Any(e => e.T == "swap")) { if (cur > 0) { chains += cur; chainMoves++; } cur = 0; }
                                if (g.res != null) cur = System.Math.Max(cur, g.res.Chain);
                                if (g.ev.Any(e => e.T == "megafizz")) { fizz++; fires++; }
                                if (g.ev.Any(e => e.T == "bossatk" && e.Str("kind") == "mega"))
                                {
                                    var hs = g.ev.Where(e => e.T == "hurt").ToList(); fires++;
                                    if (hs.Count > 0) hurt += hs.Average(e => (e.Num("d") + e.Num("blocked")) / g.team[e.Int("slot")].Max);
                                }
                                foreach (var e in g.ev) if (e.T == "piece" && e.Str("k") == "ember" && e.Has("chain")) { if (e.Bool("cast")) cast++; else if (e.Int("chain") <= 1) you++; else fall++; }
                            };
                            var r = bot.Run(9001 + 31 * s, TeamPick.Picks(1, 1, 1, 1, 1));
                            if (cur > 0) { chains += cur; chainMoves++; }
                            if (r.won) wins++; moves += r.made; moved++;
                        }
                        string embers = extra == "spread" ? ", embers put out by your match " + you + ", by falling gems " + fall + ", by casts " + cast : "";
                        lines.Add(name + (care > 0 ? ", all out" : ", ignored") + ": won " + wins + "/" + n + ", moves " + (moves / n).ToString("0.0") + ", Wildfire stopped " + fizz + "/" + fires + " (" + (fires > 0 ? 100 * fizz / fires : 0) + "%)"
                            + ", Wildfire damage " + (fires > 0 ? 100 * hurt / fires : 0).ToString("0.0") + "% a hero, chain " + (chainMoves > 0 ? chains / chainMoves : 0).ToString("0.00") + embers);
                    }
            }
            finally { Arm(keep.Item1, keep.Item2, keep.Item3); }
            System.IO.Directory.CreateDirectory("_run"); System.IO.File.WriteAllLines("_run/mega-bot.txt", lines);
            foreach (var x in lines) UnityEngine.Debug.Log(x);
        }
        //MORE
    }
}
