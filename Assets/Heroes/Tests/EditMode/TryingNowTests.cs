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
        // The owner's team: Vessa, Mirel, Thorne, Sola, Wren.
        static Game New(string lab, int boss = 0, int seed = 11)
        {
            var g = Rules.NewGame(new GameOptions { Seed = seed, Boss = boss, Lab = Lab.Parse("heropieces,hpstart," + lab), Team = TeamPick.Picks(1, 1, 1, 1, 1), Contracts = new string[0], Mode = "moves" });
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
            foreach (var k in new[] { "landing", "boardcast", "specialcombo", "roots", "bossbreak", "ladder" }) { Assert.Contains(k, LabPanel.TryNow); Assert.IsFalse(HeroesSettings.CreateWithCodeDefaults().DefaultBool(k), k); Assert.IsFalse(HeroesSettings.I.DefaultBool(k), k + " in the shipped asset"); }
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
            Assert.AreEqual("hits the boss once", Rules.ComboText(Data.PieceOption("Wren Gloamweaver", "afterimage")));
            Assert.AreEqual("sends a second moth", Rules.ComboText(Data.PiecePowerOf("Wren Gloamweaver")));
            StringAssert.Contains("hits the boss once", MenuText.PieceLines(new[] { "Wren Gloamweaver" }, n => Data.PieceOption(n, "afterimage"), true)[1]);
        }
        [Test]
        public void TheHeroPageSaysWhatACaughtPieceAdds()
        {
            foreach (var row in Data.Heroes) foreach (var h in row) StringAssert.DoesNotContain("  ", Rules.ComboText(Data.PiecePowerOf(h.Name)));
            var l = MenuText.PieceLines(new[] { "Vessa Coalheart" }, null, true); StringAssert.EndsWith("Caught by a blast or prism, it also breaks the gems around it.", l[1]);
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
        // ---- the Cinder Moth ----

        const int Swarm = 3;
        /// <summary>Plays the boss's next attack so the one after it is its mega, planned the way a fight plans it.</summary>
        static void Summon(Game g)
        {
            var b = g.boss; foreach (var h in g.team) h.Max = h.Hp = 1e6; b.N = Data.MegaEvery - 2; b.Timer = 1; Move(g); g.res = null;
            Assert.AreEqual("mega", b.Kind); b.Timer = 5;
        }

        static readonly int[] Inner = { 6, 7, 8, 11, 12, 13, 16, 17, 18 };
        static bool NextTo(int a, int b) => (a / 5 == b / 5 && System.Math.Abs(a - b) == 1) || System.Math.Abs(a - b) == 5;
        /// <summary>A flat match of three on row 1 (squares 5, 6, 7), the first link of a move.</summary>
        static void RowOne(Game g) { foreach (int j in new[] { 5, 6, 7 }) g.gems[j] = 4; }

        [Test]
        public void OnlyTheSwarmSendsAMothOntoAnInnerSquareAndTheCounterLeavesItAlone()
        {
            var seen = new HashSet<int>();
            for (int seed = 1; seed < 40; seed++)
            {
                var g = New("moth", Swarm, seed); Summon(g); var b = g.boss; seen.Add(b.Moth);
                Assert.Contains(b.Moth, Inner, "never on the outer ring"); Assert.IsTrue(Rules.MothLeft(g)); Assert.AreEqual(Data.MothHits, b.MegaNeed); Assert.AreEqual(0, b.Mdmg);
                Assert.Contains(Rules.MothNext(b), Inner); Assert.IsTrue(NextTo(b.Moth, Rules.MothNext(b)), "it hops to a square next to it");
            }
            Assert.Greater(seen.Count, 5, "it starts on different squares");
            var c = New("moth,counter", Swarm); Summon(c); Assert.IsNull(c.boss.Marks); Assert.GreaterOrEqual(c.boss.Moth, 0);
            var other = New("moth,counter", 1); Summon(other); Assert.AreEqual(-1, other.boss.Moth); Assert.AreEqual(6, other.boss.Marks.Count, "the counter still marks the other bosses");
            var off = New("", Swarm); Summon(off); Assert.AreEqual(-1, off.boss.Moth); Assert.IsFalse(new Lab().moth);
            Assert.Contains("moth", LabPanel.TryNow); Assert.IsFalse(HeroesSettings.CreateWithCodeDefaults().DefaultBool("moth"));
        }
        [Test]
        public void ALinkThatClearsItsSquareIsOneHitAndTheBossStillTakesTheDamage()
        {
            var g = New("moth", Swarm); Summon(g); Still(g); var b = g.boss; b.Moth = 6; RowOne(g);
            double was = g.dealt; g.res = new Res { T = 0, Chain = 0 }; var o = new List<GameEvent>(); Steps(g, 1, o);
            Assert.Greater(g.dealt, was, "the boss takes the match as always"); Assert.AreEqual(1, b.Mdmg);
            Assert.AreEqual(6, o.Single(e => e.T == "mothhit").Int("cell")); Assert.AreEqual(2, o.Single(e => e.T == "mothhit").Int("left"));
            var miss = New("moth", Swarm); Summon(miss); Still(miss); miss.boss.Moth = 12; RowOne(miss);
            miss.res = new Res { T = 0, Chain = 0 }; o.Clear(); Steps(miss, 1, o); Assert.AreEqual(0, miss.boss.Mdmg); Assert.IsFalse(o.Any(e => e.T == "mothhit"), "a match next to it does not count");
        }
        [Test]
        public void LaterLinksOfOneMoveCanHitItAgain()
        {
            var g = New("moth", Swarm); Summon(g); Still(g); var b = g.boss; b.Moth = 6; RowOne(g);
            g.res = new Res { T = 0, Chain = 0 }; var o = new List<GameEvent>(); Steps(g, 1, o); Assert.AreEqual(1, b.Mdmg);
            Still(g); RowOne(g); g.res.T = 0; Steps(g, 1, o);
            Assert.AreEqual(2, b.Mdmg, "a second link through its square in the same move is a second hit"); Assert.AreEqual(2, o.Count(e => e.T == "mothhit"));
        }
        [Test]
        public void TheThirdHitStopsWildfireAndDazesTheSwarm()
        {
            var g = New("moth", Swarm); Summon(g); Still(g); var b = g.boss; b.Moth = 7; b.Mdmg = Data.MothHits - 1; RowOne(g);
            g.res = new Res { T = 0, Chain = 0 }; var o = new List<GameEvent>(); Steps(g, 1, o);
            Assert.IsTrue(b.Broken); Assert.AreEqual(-1, b.Moth); Assert.Greater(g.vuln, 0); Assert.AreEqual(7, o.Single(e => e.T == "megabreak").Int("moth"));
            double hp = g.team.Sum(h => h.Hp); g.res = null; b.Timer = 1; Move(g); Assert.AreEqual(1, g.megaFizz); Assert.AreEqual(hp, g.team.Sum(h => h.Hp), 1e-6);
        }
        [Test]
        public void ItHopsToTheSquareItShowedAndNeverOntoTheOuterRing()
        {
            var g = New("moth", Swarm); Summon(g); Still(g); var b = g.boss; b.Moth = 12; b.MothTo = 7; b.Timer = 99;
            for (int i = 0; i < 40; i++)
            {
                int from = b.Moth, shown = Rules.MothNext(b); var ev = Move(g); g.res = null;
                Assert.AreEqual(shown, b.Moth, "it goes where the chevron pointed"); Assert.AreEqual(shown, ev.Single(e => e.T == "mothmove").Int("to"));
                Assert.Contains(b.Moth, Inner); Assert.Contains(b.MothTo, Inner); Assert.IsTrue(NextTo(b.Moth, b.MothTo)); Assert.AreNotEqual(from, b.MothTo, "it does not hop straight back");
            }
        }
        [Test]
        public void ALivingMothLetsWildfireTakeHalfOfEveryHeroAThirdLessForEachHit()
        {
            var g = New("moth", Swarm); Summon(g); Still(g); var b = g.boss; foreach (var h in g.team) { h.Max = h.Hp = 900; h.Shield = 0; } b.Mdmg = 1; b.Timer = 1;
            var ev = Move(g); var hurt = ev.Where(e => e.T == "hurt").ToList(); Assert.AreEqual(5, hurt.Count);
            foreach (var x in hurt) Assert.AreEqual(900 * Data.MothSweep * 2 / 3.0, x.Num("d") + x.Num("blocked"), 1);
            StringAssert.Contains("50%", MenuText.MegaLine(Data.Bosses[Swarm], 0, 0, false, true, false, true));
        }
        [Test]
        public void AFightWithTheMothPlaysTheSameFromACopy()
        {
            var g = New("moth,pieces,elements,teamup,break,fusion,combo", Swarm); Summon(g); var c = GameCopy.Of(g);
            foreach (var x in new[] { g, c }) for (int i = 0; i < 3000 && !x.over; i++) { if (Rules.CanSwap(x)) for (int j = 0; j < 24; j++) if ((j % 5 < 4 && Rules.SwapGems(x, j, j + 1)) || (j < 20 && Rules.SwapGems(x, j, j + 5))) break; Rules.Step(x, 1 / 60.0); x.ev.Clear(); }
            Assert.AreEqual(g.dealt, c.dealt, 1e-6); CollectionAssert.AreEqual(g.gems, c.gems); Assert.AreEqual(g.boss.Moth, c.boss.Moth); Assert.AreEqual(g.boss.MothTo, c.boss.MothTo); Assert.AreEqual(g.boss.Mdmg, c.boss.Mdmg, 1e-6);
        }
        /// <summary>Is stopping Wildfire skill or luck? The player bot fights the Swarm with today's default switches and the moth,
        /// once going for the moth and once ignoring it, at 3, 4 and 5 hits. Writes _run/moth-bot.txt. Slow: run by name.</summary>
        [Test, Explicit]
        public void MothBotReport()
        {
            var def = HeroesSettings.CreateWithCodeDefaults(); string lab = string.Join(",", Data.LabSwitches.Where(w => def.DefaultBool(w.Key)).Select(w => w.Key));
            int n = 30; var lines = new List<string> { "Cinder Swarm, single fight, owner's team, " + n + " fights each. Defaults: " + lab };
            int keep = Data.MothHits;
            foreach (var (name, l, care, hits) in new[] { 3, 4, 5 }.SelectMany(k => new[] { ("moth " + k + " hits, all out", lab + ",moth", 1.0, k), ("moth " + k + " hits, ignored", lab + ",moth", 0.0, k) }))
            {
                Data.MothHits = hits;
                int sent = 0, killed = 0, oneMove = 0, wins = 0, landed = 0, hitsAll = 0; double moves = 0;
                for (int s = 0; s < n; s++)
                {
                    int earlier = 0; bool hitNow = false;
                    var bot = new PlayerBot { Lab = Lab.Parse(l), Boss = Swarm, Samples = 2, MegaCare = care };
                    bot.AfterStep = g =>
                    {
                        foreach (var e in g.ev)
                        {
                            if (e.T == "moth") { sent++; earlier = 0; hitNow = false; }
                            if (e.T == "mothmove") { if (hitNow) earlier++; hitNow = false; }
                            if (e.T == "mothhit") { hitNow = true; hitsAll++; }
                            if (e.T == "megabreak" && e.Has("moth")) { killed++; if (earlier == 0) oneMove++; }
                        }
                    };
                    var r = bot.Run(9001 + 31 * s, TeamPick.Picks(1, 1, 1, 1, 1));
                    if (r.won) wins++; moves += r.made; landed += r.mL;
                }
                lines.Add(name + ": won " + wins + "/" + n + ", moves " + (moves / n).ToString("0.0") + ", moths " + sent + ", killed " + killed + " (" + (sent > 0 ? 100 * killed / sent : 0) + "%), hits " + hitsAll + " (" + (sent > 0 ? (hitsAll / (double)sent).ToString("0.0") : "0") + " a moth), killed in one move " + oneMove + ", megas landed " + landed);
            }
            Data.MothHits = keep;
            System.IO.Directory.CreateDirectory("_run"); System.IO.File.WriteAllLines("_run/moth-bot.txt", lines);
            foreach (var x in lines) UnityEngine.Debug.Log(x);
        }
        //MORE
    }
}
