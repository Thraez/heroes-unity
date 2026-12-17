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
        public void MirelHealsMoreForEachTideGem()
        {
            double Heal(string lab) { var g = New(lab); Still(g); foreach (var h in g.team) { h.Max = 1000; h.Hp = 100; } Cast(g, 1); return g.team[2].Hp - 100; }
            Assert.AreEqual(Heal("") + 1000 * Data.CastTide * 5, Heal("boardcast"), 1e-6, "five Tide gems lie on the still board");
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
        public void TheHeroPageSaysWhatACaughtPieceAdds()
        {
            foreach (var row in Data.Heroes) foreach (var h in row) StringAssert.DoesNotContain("  ", Rules.ComboText(h.Name));
            var l = MenuText.PieceLines(new[] { "Vessa Coalheart" }, null, true); StringAssert.EndsWith("Caught by a blast or prism, it also breaks the gems around it.", l[1]);
        }
        //MORE
    }
}
