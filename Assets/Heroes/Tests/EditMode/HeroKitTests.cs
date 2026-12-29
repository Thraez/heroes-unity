using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Heroes.Logic;
using Heroes.Presentation;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    /// <summary>The final hero kits of docs/hero-roster.md: who can be picked, the default abilities, and each new rule.</summary>
    public class HeroKitTests
    {
        const double Dt = 1.0 / 60;

        static GameOptions Opt(TeamPick[] team, string lab = "", int seed = 11, int boss = 0) =>
            new GameOptions { Seed = seed, Team = team, Boss = boss, Lab = Lab.Parse(lab), Contracts = new string[0], Mode = "moves" };

        [Test]
        public void EveryHeroCanBePickedWithoutFreePicks()
        {
            for (int c = 0; c < 5; c++)
                for (int p = 0; p < Data.Heroes[c].Length; p++)
                {
                    var picks = new int[5]; picks[c] = p;
                    Assert.AreEqual(Data.Heroes[c][p].Name, Rules.NewGame(Opt(TeamPick.Picks(picks))).team[c].Name);
                }
            Assert.IsTrue(Data.Heroes.All(l => l.Length <= 5), "TeamPickScreen.HeroesOf scales one colour in a team of five");
        }

        [Test]
        public void TheProvenLabKitsAreTheDefaults()
        {
            var g = Rules.NewGame(Opt(TeamPick.Picks(1, 0, 1, 1, 1), "heropieces"));
            Assert.AreEqual("kiln", g.team[0].Sp.Kind); Assert.AreEqual("castnet", g.team[1].Sp.Kind); Assert.AreEqual("gate", g.team[2].Sp.Kind);
            Assert.AreEqual("afterimage", Rules.PowerOf(g.team[4]).Key);
        }

        // A save from when these were Lab choices names them; the names are gone from the lists, and the default is the same ability.
        [Test]
        public void SavedPicksOfTheNewDefaultsStillLandOnThem()
        {
            const string prefix = "test.kits.";
            var s = new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), prefix);
            try
            {
                PlayerPrefs.SetString(prefix + SettingsStore.PrefAbilities, "{\"" + HeroesSettings.AbilityKey("Vessa Coalheart") + "\":\"kiln\",\"" + HeroesSettings.AbilityKey("Thorne Mossback") + "\":\"wall\",\""
                    + HeroesSettings.AbilityKey("Pell Shoreling") + "\":\"castnet\",\"" + HeroesSettings.PieceKey("Wren Gloamweaver") + "\":\"afterimage\"}");
                s.Load();
                var o = Opt(TeamPick.Picks(1, 0, 1, 1, 1), "heropieces"); o.Abilities = AbilityChoices.Picks(s); o.Pieces = AbilityChoices.Pieces(s);
                var g = Rules.NewGame(o);
                CollectionAssert.AreEqual(new[] { "kiln", "castnet", "gate" }, g.team.Take(3).Select(h => h.Sp.Kind)); Assert.AreEqual("afterimage", Rules.PowerOf(g.team[4]).Key);
            }
            finally { s.DeleteSaved(); }
        }

        [Test]
        public void WhatTheyReplacedStaysInTheLab()
        {
            Assert.AreEqual("wall", AbilitySets.VariantOf("Thorne Mossback", "livingwall").sp.Kind); foreach (var (hero, id) in new[] { ("Vessa Coalheart", "nuke"), ("Thorne Mossback", "shield"), ("Pell Shoreling", "siphon"), ("Mirel Tidecall", "swell"), ("Sola Brightstep", "frenzy") }) Assert.AreEqual(id, AbilitySets.VariantOf(hero, id).sp.Kind);
            Assert.IsNotNull(Data.PieceOption("Mirel Tidecall", "spring"));
            Assert.IsNotNull(Data.PieceOption("Wren Gloamweaver", "moth")); Assert.IsNotNull(Data.PieceOption("Wren Gloamweaver", "thread"));
        }

        // ---- the new rules ----

        // No match, and none after High Tide turns it either.
        static readonly string[] Still = { "01234", "23401", "40123", "12040", "00312" };
        // Vessa, Mirel, Thorne, Sola and Wren with their hero pieces, on this board, against a boss that waits.
        static Game On(string[] rows, params (int slot, int cell)[] at)
        {
            var g = Rules.NewGame(Opt(TeamPick.Picks(1, 1, 1, 1, 1), "heropieces")); Set(g, rows, at); return g;
        }
        static void Set(Game g, string[] rows, params (int slot, int cell)[] at)
        {
            g.ev.Clear(); g.boss.Timer = 999; g.boss.Hp = g.boss.Max = 1e7; g.queue.Clear(); g.hpq.Clear();
            for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; g.hpc[j] = -1; }
            foreach (var (slot, cell) in at) { Assert.AreEqual(g.team[slot].C, g.gems[cell], "wrong colour at " + cell); g.hpc[cell] = slot; }
            foreach (var h in g.team) { h.Charge = 0; h.Queued = false; if (Rules.HeroCell(g, h.Slot) < 0) { g.hpq.Add(h.Slot); g.hpIn[h.Slot] = 99; } }
            Assert.AreEqual(0, Rules.FindGroups(g).Count, "the test board starts with a match");
        }
        static List<GameEvent> Step(Game g) { g.ev.Clear(); Rules.Step(g, Dt); return g.ev.ToList(); }
        static List<GameEvent> Settle(Game g)
        {
            var o = new List<GameEvent>(); for (int i = 0; i < 6000 && !g.over && !(Rules.BoardFree(g) && g.pendTick == 0); i++) o.AddRange(Step(g)); return o;
        }
        static void Full(Game g, int slot) { g.team[slot].Queued = true; g.queue.Add(slot); }
        // The bar fills and the ability goes off: every event up to and with the step it lands in.
        static List<GameEvent> Cast(Game g, int slot)
        {
            Full(g, slot); var o = new List<GameEvent>();
            for (int i = 0; i < 600; i++) { o.AddRange(Step(g)); if (o.Any(e => e.T == "special")) return o; }
            Assert.Fail("the cast never landed"); return o;
        }
        static string Col(Game g, int c) => string.Concat(Enumerable.Range(0, 5).Select(r => g.gems[r * 5 + c]));

        [Test]
        public void HighTideBringsTheBottomRowRoundToTheTop()
        {
            var g = On(Still, (1, 23), (0, 0)); foreach (var h in g.team) h.Hp = h.Max * 0.3; g.team[3].Hp = 0; g.sg[20] = 1;
            var ev = Cast(g, 1); var sp = ev.Single(e => e.T == "special"); Assert.AreEqual("hightide", sp.Str("kind")); Assert.AreEqual(0, sp.Int("n"));
            Assert.AreEqual("0031201234234014012312040", string.Concat(g.gems.Select(k => k.ToString())));
            Assert.AreEqual(1, g.sg[0], "the blast went round with its gem"); Assert.AreEqual(3, Rules.HeroCell(g, 1), "so did her piece"); Assert.AreEqual(5, Rules.HeroCell(g, 0));
            Assert.IsFalse(ev.Any(e => e.T == "blast"), "moving sets nothing off");
            var fall = ev.Single(e => e.T == "fall").Ints("fall"); for (int j = 0; j < 25; j++) Assert.AreEqual(j < 5 ? -4 : 1, fall[j]);
            foreach (var h in g.team) Assert.AreEqual(h.Slot == 3 ? 0 : h.Max * 0.5, h.Hp, 1e-6, h.Name + ": the standing heal, the fallen stay down");
            Assert.AreEqual(JsMath.Round(g.team[1].Atk * 5), ev.First(e => e.T == "bosshit").Num("d"), 1);
            Settle(g); Assert.IsTrue(Rules.BoardFree(g));
        }

        [Test]
        public void HighTideLeavesColumnsThatCannotMoveAndMatchesBecomeLinks()
        {
            var g = On(Still); string c1 = Col(g, 1), c2 = Col(g, 2), c3 = Col(g, 3); g.ice[7] = 3; g.piece[1] = new Piece { K = "shell", N = 2 }; g.piece[23] = new Piece { K = "lock", N = 2 };
            var sp = Cast(g, 1).Single(e => e.T == "special"); CollectionAssert.AreEqual(new[] { 0, 4 }, sp.Ints("cols"));
            Assert.AreEqual(c1, Col(g, 1)); Assert.AreEqual(c2, Col(g, 2)); Assert.AreEqual(c3, Col(g, 3)); Assert.AreEqual("00241", Col(g, 0));
            // nothing can turn: she still hits and heals
            g = On(Still); for (int j = 10; j < 15; j++) g.ice[j] = 3; g.team[0].Hp = 10; var ev = Cast(g, 1); Assert.IsFalse(ev.Any(e => e.T == "fall")); Assert.Greater(g.team[0].Hp, 10); Assert.IsTrue(ev.Any(e => e.T == "bosshit"));
            // three Ember line up in the first column: a link that fills Vessa's bar, and her own cast follows
            g = On(new[] { "01234", "03401", "40123", "12040", "00312" }); g.team[0].Charge = g.team[0].Need - 0.5; ev = Cast(g, 1); Assert.AreEqual(1, ev.Single(e => e.T == "special").Int("n"));
            ev = Settle(g); Assert.IsTrue(ev.Any(e => e.T == "special" && e.Str("kind") == "kiln"), "a bar filled by the turn goes off");
        }

        // ---- Buoy ----

        static int Heals(IEnumerable<GameEvent> ev) => ev.Count(e => e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == "buoy");
        static Game Hurt(string[] rows, params (int slot, int cell)[] at) { var g = On(rows, at); foreach (var h in g.team) h.Hp = h.Max * 0.3; return g; }
        static readonly string[] SwapDown = { "01234", "23401", "40123", "10020", "02312" };   // 15 with 20 lines up Ember in the fourth row
        // Vessa's gems in the bottom row clear and what stands over them drops into it.
        static List<GameEvent> DropIn(Game g) { Assert.IsTrue(Rules.SwapGems(g, 17, 22)); return Settle(g); }

        [Test]
        public void BuoyHealsWhenSheReachesTheBottomRow()
        {
            Assert.AreEqual("buoy", Data.PiecePowerOf("Mirel Tidecall").Key);
            var g = Hurt(SwapDown, (1, 15)); g.team[4].Hp = 0; Assert.IsTrue(Rules.SwapGems(g, 15, 20)); Assert.AreEqual(1, Heals(g.ev), "a swap down counts");
            foreach (var h in g.team) Assert.AreEqual(h.Slot == 4 ? 0 : h.Max * 0.4, h.Hp, 1e-6, h.Name);
            g = Hurt(Still, (1, 15)); Assert.AreEqual(1, Heals(DropIn(g)), "so does a fall"); Assert.AreEqual(20, Rules.HeroCell(g, 1));
            g = Hurt(Still, (1, 15)); g.con.Add("halfheal"); DropIn(g); Assert.AreEqual(g.team[2].Max * 0.35, g.team[2].Hp, 1e-6);
        }

        [Test]
        public void HighTideCarriesTheBuoyDownOrOffAndSheHealsOnceAMove()
        {
            var g = Hurt(Still, (1, 15)); Assert.AreEqual(1, Heals(Cast(g, 1))); Assert.AreEqual(20, Rules.HeroCell(g, 1)); Assert.AreEqual(g.team[0].Max * 0.6, g.team[0].Hp, 1e-6);
            Settle(g); Set(g, Still, (1, 15)); g.hpLow[1] = false; Assert.AreEqual(0, Heals(Cast(g, 1)), "once a move");
            g = Hurt(Still, (1, 20 + 3)); g.hpLow[1] = true; Assert.AreEqual(0, Heals(Cast(g, 1)), "going off the bottom is not reaching it"); Assert.IsFalse(g.hpLow[1], "but she can reach it again");
        }

        [Test]
        public void ABuoyThatIsFrozenOrDownOrStartsLowDoesNotHeal()
        {
            var g = Hurt(Still, (1, 15)); g.ice[15] = 3; Assert.AreEqual(0, Heals(DropIn(g)), "frozen"); Assert.IsTrue(g.hpLow[1], "thawing there later is not reaching it");
            g = Hurt(Still, (1, 15)); g.team[1].Hp = 0; Assert.AreEqual(0, Heals(DropIn(g)), "down");
            int low = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                g = Rules.NewGame(Opt(TeamPick.Picks(1, 1, 1, 1, 1), "heropieces,hpstart", seed)); int j = Rules.HeroCell(g, 1); if (j < 0) continue;
                Assert.AreEqual(j / 5 == 4, g.hpLow[1], "seed " + seed); if (j / 5 == 4) low++;
            }
            Assert.Greater(low, 0);
        }

        // ---- Double Step ----

        // Sola's window is open, the board is set, and nobody is about to cast.
        static Game Stepping(string lab = "heropieces")
        {
            var g = Rules.NewGame(Opt(TeamPick.Picks(1, 1, 1, 1, 1), lab)); Set(g, Still);
            var ev = Cast(g, 3); Assert.AreEqual("doublestep", ev.Single(e => e.T == "special").Str("kind")); Assert.IsTrue(ev.Any(e => e.T == "bosshit")); Settle(g);
            Assert.IsTrue(Rules.FreeSwapReady(g)); return g;
        }
        // A fresh board, and the swap that lines up three Ember on it; returns everything until the board rests.
        static List<GameEvent> Swap(Game g) { Set(g, SwapDown); Assert.IsTrue(Rules.SwapGems(g, 15, 20)); var o = g.ev.ToList(); o.AddRange(Settle(g)); return o; }
        static Ramp Steps(Game g) => g.ramps.SingleOrDefault(r => r.Kind == "doublestep");

        [Test]
        public void DoubleStepGivesTwoSwapsInEachOfThreeMoves()
        {
            var g = Stepping(); int made = g.made, turn = g.turn, ticks = g.ticks; g.ban = new Ban { C = 2, Left = 9 };
            for (int i = 1; i <= 3; i++)
            {
                Assert.IsTrue(Rules.FreeSwapReady(g)); Swap(g); Assert.AreEqual(made + i - 1, g.made, "the first swap is free"); Assert.AreEqual(ticks + i - 1, g.ticks, "the boss clock stands"); Assert.AreEqual(10 - i, g.ban.Left);
                Assert.IsFalse(Rules.FreeSwapReady(g)); Assert.AreEqual(4 - i, Steps(g).Left);
                Swap(g); Assert.AreEqual(made + i, g.made, "the second one pays"); Assert.AreEqual(ticks + i, g.ticks); Assert.AreEqual(9 - i, g.ban.Left);
                Assert.AreEqual(turn + i, g.turn, "both are one turn");
            }
            Assert.IsNull(Steps(g)); Assert.IsFalse(Rules.FreeSwapReady(g)); Swap(g); Assert.AreEqual(made + 4, g.made);
        }

        [Test]
        public void AFreeSwapNeedsAMatchAndLightFeetAddsNoThirdOne()
        {
            var g = Stepping(); int made = g.made;
            Set(g, Still, (3, 3), (0, 0)); Assert.IsFalse(Rules.SwapGems(g, 12, 13), "no match, no swap"); Assert.IsTrue(Rules.FreeSwapReady(g));
            Assert.IsTrue(Rules.SwapGems(g, 0, 1), "a hero piece may step without a match"); Settle(g); Assert.AreEqual(made + 1, g.made, "but that is the paid move"); Assert.IsTrue(Rules.FreeSwapReady(g));
            Swap(g); Assert.AreEqual(made + 1, g.made); Set(g, Still, (3, 3)); Assert.IsTrue(Rules.FreeStepReady(g)); Assert.IsTrue(Rules.SwapGems(g, 3, 8)); Settle(g); Assert.AreEqual(made + 1, g.made, "her free step");
            Assert.IsFalse(Rules.FreeStepReady(g), "once a turn"); Swap(g); Assert.AreEqual(made + 2, g.made, "then the next match pays");
        }

        [Test]
        public void TheTwoSwapsShareTheOnceAMoveLimits()
        {
            var g = Stepping(); void Dip() { Set(g, SwapDown, (1, 15)); g.hpLow[1] = false; Assert.IsTrue(Rules.SwapGems(g, 15, 20)); }
            Dip(); Assert.AreEqual(1, Heals(g.ev)); Settle(g); Dip(); Assert.AreEqual(0, Heals(g.ev), "Buoy healed on the free swap already"); Settle(g); Dip(); Assert.AreEqual(1, Heals(g.ev), "a new turn");
        }

        [Test]
        public void DoubleStepCastInsideAFreeSwapKeepsItsThreeMoves()
        {
            var g = Stepping(); Set(g, SwapDown); int made = g.made; Assert.IsTrue(Rules.SwapGems(g, 15, 20)); Full(g, 3); Settle(g); Assert.AreEqual(made, g.made);
            if (Rules.FreeSwapReady(g)) Assert.Fail("the paid swap of this turn is still to come"); Assert.AreEqual(3, Steps(g).Left);
            Swap(g); Assert.AreEqual(made + 1, g.made); Assert.AreEqual(3, Steps(g).Left); Assert.IsTrue(Rules.FreeSwapReady(g));
        }

        [Test]
        public void DoubleStepIsLostWhenSheFallsAndWaitsInARush()
        {
            var g = Stepping(); g.rush = 5; Assert.IsFalse(Rules.FreeSwapReady(g)); g.rush = 0; Assert.IsTrue(Rules.FreeSwapReady(g));
            g.team[3].Hp = 0; Assert.IsFalse(Rules.FreeSwapReady(g)); int made = g.made; Swap(g); Assert.AreEqual(made + 1, g.made); Assert.IsNull(Steps(g));
            g = On(Still); g.team[3].Hp = 0; Full(g, 3); Assert.IsFalse(Settle(g).Any(e => e.T == "special"), "the fallen do not cast");
            // frozen gems and shells refuse a free swap as they refuse any other
            g = Stepping(); Set(g, SwapDown); g.ice[15] = 3; Assert.IsFalse(Rules.SwapGems(g, 15, 20)); g.ice[15] = 0; g.piece[20] = new Piece { K = "shell", N = 2 }; Assert.IsFalse(Rules.SwapGems(g, 15, 20)); Assert.IsTrue(Rules.FreeSwapReady(g));
        }

        [Test]
        public void HighTideDoesNothingOnceSheHasFallen()
        {
            var g = On(Still); Full(g, 1); g.team[1].Hp = 0; var ev = Settle(g); Step(g);
            Assert.IsFalse(ev.Any(e => e.T == "special" || e.T == "fall")); Assert.AreEqual("02410", Col(g, 0));
        }

        // ---- Orrin: Shield Bash and Cover ----

        // Vessa, Mirel, Thorne, Orrin and Wren. Orrin's piece stands in column 1 (Mirel's) at cell 11, or nowhere.
        static Game Orrin(bool piece)
        {
            var g = Rules.NewGame(Opt(TeamPick.Picks(1, 1, 1, 3, 1), "heropieces")); Assert.AreEqual(2, g.team[3].R, "an Epic now");
            if (piece) Set(g, new[] { "01234", "23401", "43120", "12040", "00312" }, (3, 11)); else Set(g, Still); return g;
        }
        static List<GameEvent> Hit(Game g, string kind, int target)
        {
            g.boss.Kind = kind; g.boss.Target = target; g.boss.Timer = 1; g.boss.Broken = false; g.hist.Clear(); g.mv = new double[5]; g.pendTick = 1;
            var ev = Step(g); g.boss.Timer = 999; return ev;
        }
        static double Lost(IEnumerable<GameEvent> ev, int slot) => ev.Where(e => e.T == "hurt" && e.Int("slot") == slot).Sum(e => e.Num("d"));
        static double Bash(Game g) => Cast(g, 3).Single(e => e.T == "bosshit" && e.Bool("big")).Num("d") / g.team[3].Atk;

        [Test]
        public void ShieldBashGivesBackWhatHeBlockedAndStillHitsWithNothing()
        {
            var g = Orrin(false); var o = g.team[3]; Assert.AreEqual(6, Bash(g), 0.05, "nothing blocked"); Assert.AreEqual(40, o.Shield); Settle(g);
            Hit(g, "strike", 2); Assert.AreEqual(1, o.Blocks, "a strike he took for Thorne counts once, shield or not");
            Settle(g); Hit(g, "strike", 4); Assert.AreEqual(2, o.Blocks); Settle(g); Assert.AreEqual(10, Bash(g), 0.05); Assert.AreEqual(0, o.Blocks, "spent"); Settle(g);
            for (int i = 0; i < 6; i++) { o.Hp = o.Max; Hit(g, "strike", 2); Settle(g); }
            Assert.AreEqual(3, o.Blocks, "three at most"); Assert.AreEqual(12, Bash(g), 0.05);
        }

        [Test]
        public void AFallenOrrinKeepsHisCountAndBlocksNothingMeanwhile()
        {
            var g = Orrin(false); var o = g.team[3]; o.Blocks = 2; o.Hp = 0; Hit(g, "strike", 2); Assert.AreEqual(2, o.Blocks); Assert.Greater(Lost(Step(g).Concat(g.ev), 3) + 1, 0);
            o.Hp = o.Max; Settle(g); Assert.AreEqual(10, Bash(g), 0.05);
        }

        [Test]
        public void CoverTakesOneAimedAttackAndIsReadyAgainAfterHisCast()
        {
            foreach (var kind in new[] { "strike", "slash", "silence" })
            {
                var g = Orrin(true); var o = g.team[3]; var ev = Hit(g, kind, 1); Assert.AreEqual(0, Lost(ev, 1), kind); Assert.AreEqual(0, Lost(ev, 3), kind);
                var c = ev.Single(e => e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == "cover"); Assert.AreEqual(1, c.Int("for")); Assert.AreEqual(1, o.Blocks, "it feeds the bash");
                g.hpc[11] = 3; for (int r = 0; r < 5; r++) g.ice[r * 5 + 1] = 0; Assert.Greater(Lost(Hit(g, kind, 1), 1), 0, kind + ": once only");
                Settle(g); Cast(g, 3); Settle(g); Assert.IsFalse(o.CoverUsed);
            }
        }

        [Test]
        public void CoverNeedsAFreePieceUnderTheHeroAndLetsAMegaThrough()
        {
            var g = Orrin(true); g.ice[11] = 2; Assert.IsNull(Rules.CoverOf(g, g.team[1]), "frozen"); g.ice[11] = 0; Assert.AreSame(g.team[3], Rules.CoverOf(g, g.team[1]));
            Assert.IsNull(Rules.CoverOf(g, g.team[2]), "another column"); g.team[3].Hp = 0; Assert.IsNull(Rules.CoverOf(g, g.team[1]), "he is down"); g.team[3].Hp = 100;
            Hit(g, "sweep", -1); Assert.IsFalse(g.team[3].CoverUsed, "not aimed at one hero");
        }

        // ---- Tamsin: Countdown and Short Fuse ----

        // Tamsin, Mirel, Thorne, Sola and Wren on the still board; Tamsin's piece at cell 0 when asked for.
        static Game Tamsin(bool piece)
        {
            var g = Rules.NewGame(Opt(TeamPick.Picks(3, 1, 1, 1, 1), "heropieces")); Assert.AreEqual("Tamsin Slowfuse", g.team[0].Name); Assert.AreEqual(2, g.team[0].R);
            if (piece) Set(g, Fused, (0, 11)); else Set(g, Still); return g;
        }
        // Swapping 6 and 11 (or 11 with the 0 above) makes the row 10 11 12 of Ember: 11 is Tamsin's piece.
        static readonly string[] Fused = { "01234", "02043", "10423", "12340", "00312" };
        static Ramp Count(Game g) => g.ramps.SingleOrDefault(r => r.Kind == "countdown");
        // The first swap that makes a match, and all that comes of it.
        static List<GameEvent> MoveOn(Game g)
        {
            for (int a = 0; a < 25; a++) foreach (int b in new[] { a + 1, a + 5 })
                if (b < 25 && !(b == a + 1 && b % 5 == 0) && Rules.SwapGems(g, a, b)) { var o = g.ev.ToList(); g.ev.Clear(); o.AddRange(Settle(g)); return o; }
            Assert.Fail("no swap"); return null;
        }
        static GameEvent End(IEnumerable<GameEvent> ev) => ev.SingleOrDefault(e => e.T == "ramp" && e.Str("kind") == "countdown" && e.Str("op") == "end");

        [Test]
        public void CountdownLandsTheHardestHitAgainAfterThreeMoves()
        {
            foreach (var other in new[] { false, true })
            {
                var g = Tamsin(false); var t = g.team[0]; Cast(g, 0); Settle(g); var r = Count(g); Assert.IsNotNull(r); Assert.AreEqual(9, r.N, "at least nine");
                if (other) { g.team[3].Sp = new SpDef { Name = "Test", Kind = "nuke", Hit = 14 }; Cast(g, 3); Settle(g); Assert.AreEqual(14 * g.team[3].Atk, r.Top, 1e-6); }
                var ev = new List<GameEvent>(); int moves = 0; while (Count(g) != null && moves < 6) { ev = MoveOn(g); moves++; }
                Assert.AreEqual(3, moves); Assert.IsNotNull(End(ev));
                var hit = ev.Last(e => e.T == "bosshit" && e.Bool("big") && e.Int("slot") == 0); double want = System.Math.Min(20 * t.Atk, System.Math.Max(9 * t.Atk, r.Top));
                Assert.AreEqual(want, hit.Num("d"), 1.5); if (other) Assert.Greater(hit.Num("d"), 9 * t.Atk + 1);
            }
        }

        // Bug hunt 5: an attack boost makes the hit it holds fewer of her attacks, and the number says so.
        [Test]
        public void CountdownShowsWhatItDealsAfterAnAttackBoost()
        {
            foreach (var (held, shown) in new[] { (18.0, 15), (0.0, 9), (60.0, 20) })
            {
                var g = Tamsin(false); var t = g.team[0]; Cast(g, 0); Settle(g); var r = Count(g); r.Top = held * t.Atk; r.N = System.Math.Max(9, System.Math.Min(20, (int)held));
                g.offer = new[] { "atk", "moves" }; Rules.PickBoost(g, 0); Assert.AreEqual(shown, r.N); r.Left = 1; var ev = MoveOn(g); if (End(ev).Int("n") != r.N) Assert.Fail("the end tells " + End(ev).Int("n"));
                Assert.AreEqual(r.N * t.Atk * g.atkMul, ev.Last(e => e.T == "bosshit" && e.Bool("big") && e.Int("slot") == 0).Num("d"), 1.5);
            }
        }

        [Test]
        public void CountdownStopsAtTwentyAndNeverCountsItsOwnHit()
        {
            var g = Tamsin(false); var t = g.team[0]; Cast(g, 0); Settle(g); g.team[3].Sp = new SpDef { Name = "Test", Kind = "nuke", Hit = 90 }; Cast(g, 3); Settle(g);
            Assert.AreEqual(20, Count(g).N); var r = Count(g); double top = r.Top; r.Left = 1; var ev = MoveOn(g); Assert.AreEqual(20 * t.Atk, ev.Last(e => e.T == "bosshit" && e.Int("slot") == 0 && e.Bool("big")).Num("d"), 1.5);
            Assert.AreEqual(top, r.Top); Assert.IsNull(Count(g));
        }

        [Test]
        public void CountdownGoesOffEarlyWhenItWouldFinishTheBossAndAFullBarWaits()
        {
            var g = Tamsin(false); var t = g.team[0]; Cast(g, 0); Settle(g);
            t.Charge = t.Need - 0.1; Set(g, Fused); t.Charge = t.Need - 0.1; Assert.IsTrue(Rules.SwapGems(g, 6, 11)); Settle(g);
            Assert.IsNotNull(Count(g)); Assert.IsFalse(t.Queued); Assert.AreEqual(t.Need, t.Charge, "her next cast waits, and the bar stays full");
            Set(g, Fused); g.boss.Hp = 9 * t.Atk + 1; Assert.IsTrue(Rules.SwapGems(g, 6, 11)); Settle(g); Assert.IsTrue(g.over && g.won, "nine attacks were enough after the match");
        }

        [Test]
        public void CountdownIsLostWhenSheFalls()
        {
            var g = Tamsin(false); Cast(g, 0); Settle(g); g.team[0].Hp = 1; Hit(g, "sweep", -1); Assert.LessOrEqual(g.team[0].Hp, 0); Assert.IsNull(Count(g));
        }

        [Test]
        public void ShortFuseBlastsItsRowAndColumnWithTheNextSwap()
        {
            var g = Tamsin(true); Assert.IsTrue(Rules.SwapGems(g, 6, 11)); g.ev.Clear(); var ev = Settle(g);
            var p = ev.Single(e => e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == "shortfuse"); int j = p.Int("j"); CollectionAssert.AreEqual(new[] { j }, g.fuses);
            Assert.IsFalse(ev.Any(e => e.T == "blast" && e.Int("at") == j), "not in the move that lit it");
            // frozen gems and a shell in its reach: the ice breaks like under any blast, the shell stays
            foreach (var h in g.team) h.Charge = 0; int row = j / 5 * 5, shell = row + (j % 5 == 4 ? 0 : 4); g.piece[shell] = new Piece { K = "shell", N = 3 };
            ev = MoveOn(g); var b = ev.First(e => e.T == "blast" && e.Int("at") == j && e.Int("kind") == 1); var cells = b.Ints("cells");
            Assert.IsEmpty(g.fuses); Assert.IsTrue(cells.All(c => c / 5 == j / 5 || c % 5 == j % 5)); Assert.IsFalse(cells.Contains(shell)); Assert.GreaterOrEqual(cells.Count, 5);
        }

        // Bug hunt 5: the held gem is the move's swap, so it does what a swap does for her fuse and for Linnea's seeds.
        [Test]
        public void ADroppedStashGemSetsOffTheFuseAndReadiesTheSeeds()
        {
            var g = Tamsin(true); Set(g, Still); g.fuses.Add(12); g.newSeeds.Add(3); g.stash = 4; g.ev.Clear(); Assert.IsTrue(Rules.PlaceStash(g, 0)); Assert.IsEmpty(g.fuses); Assert.IsEmpty(g.newSeeds); CollectionAssert.Contains(g.seeds, 3);
            var ev = Settle(g); var b = ev.First(e => e.T == "blast"); Assert.AreEqual((12, 1), (b.Int("at"), b.Int("kind")));
        }

        // ---- Thorne: Gate Slam ----

        static readonly int[] ThorneTeam = { 1, 1, 1, 1, 1 };
        static double GateShield(Hero h) => h.ShSrc.Where(x => x.Key == "gate").Sum(x => x.Val);

        [Test]
        public void GateSlamBreaksTheColumnOfHisGemAndShieldsTheHeroAbove()
        {
            const int at = 13, col = 3; var g = With(ThorneTeam, Still, (2, at)); g.sg[23] = 1; var h = g.team[2];
            var ev = Cast(g, 2); var sp = ev.Single(e => e.T == "special"); Assert.AreEqual(col, sp.Int("col")); Assert.AreEqual(5, sp.Int("n")); Assert.AreEqual(col, sp.Int("to"));
            Assert.AreEqual(6 * h.Atk, ev.Single(e => e.T == "bosshit" && e.Bool("big")).Num("d"), 1);
            Assert.AreEqual(75, GateShield(g.team[col]), 1e-6); Assert.AreEqual(75, g.last.Sh[col], 1e-6, "Reread copies it");
            for (int s = 0; s < 5; s++) if (s != col) Assert.AreEqual(0, GateShield(g.team[s]));
            ev = Settle(g); var b = ev.First(e => e.T == "blast" && e.Int("kind") == 8); Assert.IsTrue(b.Ints("cells").All(j => j % 5 == col));
            Assert.IsTrue(ev.Any(e => e.T == "blast" && e.Int("kind") == 1), "the blast in the column went off"); Assert.IsTrue(ev.Any(e => e.T == "hpiece" && e.Str("op") == "clear" && e.Int("slot") == 2), "his own gem breaks too");
            Set(g, Still, (2, at)); double had = GateShield(g.team[col]);
            Cast(g, 2); Assert.AreEqual(had + 75, GateShield(g.team[col]), 1e-6, "a second slam adds to what is left");
        }

        [Test]
        public void GateSlamUsesTheColumnUnderHisCardWhileHisGemIsAway()
        {
            foreach (string lab in new[] { "heropieces", "" })
            {
                var g = Rules.NewGame(Opt(TeamPick.Picks(ThorneTeam), lab)); g.boss.Timer = 99; Assert.AreEqual(-1, Rules.HeroCell(g, 2)); Assert.AreEqual(2, Rules.GateColumn(g, 2));
                var sp = Cast(g, 2).Single(e => e.T == "special"); Assert.AreEqual(2, sp.Int("col")); Assert.AreEqual(-1, sp.Int("own")); Assert.AreEqual(75, GateShield(g.team[2]), 1e-6);
                Assert.IsTrue(Settle(g).Any(e => e.T == "blast" && e.Int("kind") == 8));
            }
        }

        [Test]
        public void GateSlamBreaksIceAndLocksLeavesShellsAndGivesAFallenHeroNothing()
        {
            const int at = 13, col = 3; var g = With(ThorneTeam, Still, (2, at)); g.ice[at] = 2; g.piece[col] = new Piece { K = "shell", N = 3 }; g.piece[20 + col] = new Piece { K = "lock", N = 3 };
            var sp = Cast(g, 2).Single(e => e.T == "special"); Assert.AreEqual(4, sp.Int("n"), "the shell does not count"); Assert.AreEqual(60, GateShield(g.team[col]), 1e-6);
            var b = Settle(g).First(e => e.T == "blast" && e.Int("kind") == 8).Ints("cells"); CollectionAssert.DoesNotContain(b, col); CollectionAssert.Contains(b, at); CollectionAssert.Contains(b, 20 + col);
            g = With(ThorneTeam, Still, (2, at)); g.team[col].Hp = 0; sp = Cast(g, 2).Single(e => e.T == "special"); Assert.AreEqual(-1, sp.Int("to")); Assert.AreEqual(0, GateShield(g.team[col])); Assert.AreEqual(5, sp.Int("n"));
        }

        // ---- Halda: Fathom Drop and Fang ----

        static Game With(int[] picks, string[] rows, params (int slot, int cell)[] at)
        { var g = Rules.NewGame(Opt(TeamPick.Picks(picks), "heropieces")); Set(g, rows, at); return g; }
        static readonly int[] HaldaTeam = { 1, 3, 1, 1, 1 }, LinneaTeam = { 1, 1, 3, 1, 1 };
        static GameEvent Power(IEnumerable<GameEvent> ev, string key) => ev.Single(e => e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == key);

        [Test]
        public void FathomDropHitsMoreForTideGemsAndBreaksTheBottomTwoRows()
        {
            var g = With(HaldaTeam, Still); var h = g.team[1]; Assert.AreEqual("Halda Fathombell", h.Name); Assert.AreEqual(3, h.R);
            g.sg[17] = 1; g.ice[20] = 2; g.piece[24] = new Piece { K = "shell", N = 3 }; int tide = Enumerable.Range(15, 9).Count(j => g.gems[j] == 1);
            var ev = Cast(g, 1); Assert.AreEqual((8 + tide) * h.Atk, ev.Single(e => e.T == "bosshit" && e.Bool("big")).Num("d"), 1);
            ev = Settle(g); var b = ev.First(e => e.T == "blast" && e.Int("kind") == 6); Assert.IsTrue(b.Ints("cells").All(j => j >= 15)); Assert.IsFalse(b.Ints("cells").Contains(24), "the shell stays");
            Assert.IsTrue(b.Ints("cells").Contains(20), "ice breaks with its gem"); Assert.IsTrue(ev.Any(e => e.T == "blast" && e.Int("kind") == 1), "the blast there went off");
        }

        [Test]
        public void FathomDropWithNoTideGemsStillHitsForEight()
        {
            var g = With(HaldaTeam, Still); for (int j = 15; j < 25; j++) if (g.gems[j] == 1) g.piece[j] = new Piece { K = "shell", N = 3 };
            Assert.AreEqual(8 * g.team[1].Atk, Cast(g, 1).Single(e => e.T == "bosshit" && e.Bool("big")).Num("d"), 1);
        }

        // Bug hunt 5: the bite names its own blast, so the eel never takes over the break of another ability on the same gem.
        [Test]
        public void TheBlastOfTheBiteSaysItIsHers()
        {
            var g = Tamsin(true); Set(g, Still); g.ev.Clear(); g.res = new Res { T = 0, Chain = 0, Pops = new List<Pop> { new Pop { At = 7, Kind = 7, K = 4, Cells = new List<int> { 20 }, Plain = true }, new Pop { At = 20, Kind = 7, K = 1, Cells = new List<int> { 20 }, Fang = true } } };
            var b = Settle(g).Where(e => e.T == "blast").Take(2).ToList(); Assert.IsFalse(b[0].Bool("fang")); CollectionAssert.AreEqual(new[] { 20 }, b[0].Ints("cells")); Assert.IsTrue(b[1].Bool("fang")); Assert.IsEmpty(b[1].Ints("cells"), "the other one had it first");
        }

        [Test]
        public void FangBitesAndBreaksTheLowestTideGem()
        {
            foreach (bool none in new[] { false, true })
            {
                var g = With(HaldaTeam, new[] { "02340", "10143", "21034", "42302", "00423" }, (1, 11)); if (!none) g.gems[22] = 1;
                Assert.IsTrue(Rules.SwapGems(g, 6, 11)); g.ev.Clear(); if (none) for (int k = 0; k < 25; k++) if (g.gems[k] == 1 && k > 9) g.gems[k] = 3;
                var before = g.gems.ToArray(); var ev = Settle(g); var p = Power(ev, "fang");
                int at = ev.IndexOf(p); var bite = ev.Skip(at).First(e => e.T == "bosshit"); Assert.AreEqual(1, bite.Int("slot")); Assert.AreEqual(System.Math.Round(Data.FangBite * g.team[1].Atk), bite.Num("d"), 1);
                if (!none) { Assert.AreEqual(22, p.Int("to")); Assert.IsTrue(ev.Any(e => e.T == "blast" && e.Int("kind") == 7 && e.Ints("cells").Contains(22))); }
            }
        }

        // ---- Linnea: Full Bloom and Seedpod ----

        [Test]
        public void FullBloomTurnsThreesIntoBlastsAndCountsDown()
        {
            var g = With(LinneaTeam, Still); var h = g.team[2]; Assert.AreEqual("Linnea Firstbloom", h.Name); Cast(g, 2); Settle(g); Assert.AreEqual(3, h.Blooms);
            Set(g, new[] { "01234", "02043", "10423", "12340", "00312" }); g.gems[11] = 0; g.sg[0] = 0; Assert.IsTrue(Rules.SwapGems(g, 6, 11)); g.ev.Clear(); var ev = Settle(g);
            var b = ev.First(e => e.T == "bloomed"); Assert.AreEqual(6, b.Int("cell"), "where the gem was swapped in"); Assert.AreEqual(0, b.Int("c")); Assert.AreEqual(2, b.Int("left")); Assert.IsTrue(ev.Count(e => e.T == "bloomed") <= 3);
            h.Blooms = 3; h.Hp = 0; Set(g, new[] { "01234", "02043", "10423", "12340", "00312" }); Assert.IsTrue(Rules.SwapGems(g, 6, 11)); g.ev.Clear(); ev = Settle(g); Assert.IsFalse(ev.Any(e => e.T == "bloomed"), "not while she is down"); Assert.AreEqual(3, h.Blooms);
        }

        [Test]
        public void SeedpodShieldsTheHeroWhoseColourMatchesThroughIt()
        {
            // 11 is her piece (Grove, 2); the swap of 6 and 11 makes 5 6 7 a match of Grove
            var g = With(LinneaTeam, new[] { "01234", "20243", "12403", "13140", "00312" }, (2, 11)); Assert.IsTrue(Rules.SwapGems(g, 6, 11)); g.ev.Clear(); var ev = Settle(g);
            int j = Power(ev, "seedpod").Int("j"); CollectionAssert.Contains(g.newSeeds, j); Assert.IsFalse(ev.Any(e => e.T == "hpiece" && e.Str("op") == "seed"), "not in the move that left it");
            Assert.AreEqual(6, j); Set(g, new[] { "01234", "02043", "10423", "12340", "00312" }); g.newSeeds.Clear(); g.newSeeds.Add(6); double had = g.team[0].Shield;
            Assert.IsTrue(Rules.SwapGems(g, 6, 11)); g.ev.Clear(); ev = Settle(g); var s = ev.First(e => e.T == "hpiece" && e.Str("op") == "seed"); Assert.AreEqual(0, s.Int("slot"), "Ember went through it"); Assert.AreEqual(had + Data.SeedShield, g.team[0].Shield, 1e-6); Assert.IsEmpty(g.seeds);
        }

        [Test]
        public void ASeedWaitsWhileNobodyOfTheColourStands()
        {
            var g = With(LinneaTeam, new[] { "01234", "02043", "10423", "12340", "00312" }); g.seeds.Add(6); g.team[0].Hp = 0; Assert.IsTrue(Rules.SwapGems(g, 6, 11)); g.ev.Clear();
            for (int i = 0; i < 40 && !g.ev.Any(e => e.T == "match"); i++) Rules.Step(g, Dt); CollectionAssert.Contains(g.seeds, 6);
        }

        [Test]
        public void OnlyHeroesWithAWholePaintedSetAreOffered()
        {
            for (int c = 0; c < 5; c++)
            {
                int n = Data.Offered(c); Assert.GreaterOrEqual(n, 3);
                for (int p = 0; p < Data.Heroes[c].Length; p++)
                {
                    var h = Data.Heroes[c][p]; bool art = System.IO.File.Exists("Assets/Heroes/Art/Cutscenes/" + HeroSlug(h.Name) + "/" + HeroSlug(h.Name) + "-figure.png");
                    bool poses = System.IO.File.Exists("Assets/Heroes/Resources/Poses/" + HeroSlug(h.Name) + "/points.json");
                    if (p < n) Assert.IsTrue(art, h.Name + " has no figure"); else Assert.IsFalse(art && poses, h.Name + " has a figure and poses now: take the name out of Data.NoFigureYet");
                    Assert.Less(System.Array.IndexOf(Data.Heroes[(c + 1) % 5], Data.PartnerOf(c, p)), Data.Offered((c + 1) % 5), h.Name + "'s partner");
                }
            }
        }
        static string HeroSlug(string name) => name.ToLowerInvariant().Replace(' ', '-');

        // A log's header as PlayRecorder writes it. old: without the defaults, as every log before 21 Dec 2026.
        static PlayLogData Head(GameOptions o, bool old)
        {
            var dir = Path.Combine(Path.GetTempPath(), "heroes-kit-tests-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var file = new PlayLogFile(dir, "a.jsonl"); new PlayRecorder(Rules.NewGame(o), file).Header(o, Dt, null);
                var d = PlayReplay.Load(file.Path); if (old) d.Head.Remove("defaults"); return d;
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        [Test]
        public void OldLogsKeepTheDefaultsOfTheirDay()
        {
            var o = Opt(TeamPick.Picks(1, 1, 1, 1, 1), "heropieces"); var d = Head(o, true);
            foreach (var x in (List<object>)d.Head["team"])
            { var h = (Dictionary<string, object>)x; h["kind"] = Data.FormerOf((string)h["name"]).Sp.Kind; }
            var g = Rules.NewGame(PlayReplay.Options(d.Head));
            CollectionAssert.AreEqual(new[] { "nuke", "swell", "shield", "frenzy", "banish" }, g.team.Select(h => h.Sp.Kind));
            CollectionAssert.AreEqual(new[] { "anvil", "spring", "bark", "lightfeet", "moth" }, g.team.Select(h => Rules.PowerOf(h).Key));
            Assert.IsTrue(g.team.All(h => h.Need == 10));
        }

        [Test]
        public void NewLogsCarryTheDefaultsTheyWerePlayedWith()
        {
            var o = Opt(TeamPick.Picks(1, 0, 1, 1, 1), "heropieces"); o.Level = 10; o.Rank = 2;
            var a = Rules.NewGame(o); var head = Head(o, false).Head;
            var was = Data.Heroes[0][1]; Data.Heroes[0][1] = was.Clone(); Data.Heroes[0][1].Need = 99; Data.Heroes[0][1].Sp = new SpDef { Name = "Other", Kind = "hex", Hit = 1 };
            Game b; try { b = Rules.NewGame(PlayReplay.Options(head)); } finally { Data.Heroes[0][1] = was; }
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(a.team[i].Need, b.team[i].Need); Assert.AreEqual(a.team[i].Sp.Kind, b.team[i].Sp.Kind); Assert.AreEqual(a.team[i].Sp.Hit, b.team[i].Sp.Hit);
                Assert.AreEqual(Rules.PowerOf(a.team[i]).Key, Rules.PowerOf(b.team[i]).Key);
            }
        }
    }
}
