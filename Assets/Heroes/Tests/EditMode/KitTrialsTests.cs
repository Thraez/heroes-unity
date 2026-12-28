// The kit changes being tried since 28 Dec (Logic/KitTrials.cs, docs/hero-roster.md "Kit changes to try"): one Lab switch each.
using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    public class KitTrialsTests
    {
        static readonly string[] Keys = { "rallyless" };

        // No match; swapping 17 and 22 lines up colour 0 in cells 20, 21 and 22.
        static readonly string[] Still = { "01234", "23401", "40123", "12040", "00312" };
        const int PlayA = 17, PlayB = 22;

        static GameOptions Opt(string lab, int[] picks)
        {
            var l = Lab.Parse(lab); l.freepick = true; var t = new TeamPick[5]; for (int i = 0; i < 5; i++) t[i] = TeamPick.Pair(i, picks[i]);
            return new GameOptions { Seed = 11, Boss = 0, Team = t, Mode = "moves", Lab = l, Contracts = new string[0] };
        }
        static Game New(string lab, int[] picks, PiecePick[] pieces = null, AbilityPick[] abilities = null) { var o = Opt(lab, picks); o.Pieces = pieces; o.Abilities = abilities; return Rules.NewGame(o); }
        static void Set(Game g, string[] rows, params (int slot, int cell)[] at)
        {
            g.ev.Clear(); g.boss.Timer = 999; g.boss.Hp = g.boss.Max = 1e7; g.boss.BrkMax = 1e9;
            for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; if (g.hpc != null) g.hpc[j] = -1; }
            foreach (var h in g.team) { h.Charge = 0; h.Queued = false; } g.queue.Clear();
            if (g.hpc == null) return;
            g.hpq.Clear(); foreach (var (slot, cell) in at) { Assert.AreEqual(g.team[slot].C, g.gems[cell], "wrong colour at " + cell); g.hpc[cell] = slot; }
            foreach (var h in g.team) if (Rules.HeroCell(g, h.Slot) < 0) { g.hpq.Add(h.Slot); g.hpIn[h.Slot] = 99; }
        }
        static void Quiet(Game g) => Assert.AreEqual(0, Rules.FindGroups(g).Count, "the test board starts with a match");
        static List<GameEvent> Step(Game g) { g.ev.Clear(); Rules.Step(g, 1 / 60.0); return g.ev.ToList(); }
        static List<GameEvent> Settle(Game g)
        {
            var o = new List<GameEvent>(); for (int i = 0; i < 6000 && !g.over && !(Rules.BoardFree(g) && g.pendTick == 0); i++) o.AddRange(Step(g)); return o;
        }
        static List<GameEvent> Cast(Game g, int slot)
        {
            g.team[slot].Queued = true; g.queue.Add(slot); var o = new List<GameEvent>();
            for (int i = 0; i < 600; i++) { o.AddRange(Step(g)); if (o.Any(e => e.T == "special" && e.Int("slot") == slot)) return o; }
            Assert.Fail("the cast never landed"); return o;
        }
        static SettingsStore NewStore() { var s = new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), "heroes.kittest."); s.DeleteSaved(); return s.Load(); }

        [Test]
        public void EachIsItsOwnSwitchOffByDefaultUnderTryingNow()
        {
            var off = new Lab();
            foreach (var k in Keys)
            {
                Assert.IsFalse((bool)typeof(Lab).GetField(k).GetValue(off), k); Assert.IsTrue(Data.LabSwitches.Any(s => s.Key == k), k); Assert.Contains(k, LabPanel.TryNow);
                Assert.IsFalse(HeroesSettings.CreateWithCodeDefaults().DefaultBool(k), k); Assert.IsFalse(HeroesSettings.I.DefaultBool(k), k + " in the shipped asset");
                var s = NewStore(); s.SetBool(k, true); Assert.IsTrue((bool)typeof(Lab).GetField(k).GetValue(AbilityChoices.KitLab(s)), k + " reaches the menus"); s.DeleteSaved();
            }
            foreach (var row in Data.Heroes) foreach (var h in row) Assert.AreSame(h, KitTrials.Of(h, off), h.Name + ": off, the kit is the data");
        }

        [Test]
        public void MossFillsAFifthOfTheOtherBars()
        {
            foreach (var (lab, share) in new[] { ("", 0.3), ("rallyless", 0.2) })
            {
                var g = New(lab, new[] { 1, 1, 0, 1, 1 }); Set(g, Still); Quiet(g); g.team[4].Hp = 0; var ev = Cast(g, 2);
                foreach (var h in g.team) Assert.AreEqual(h.Slot == 2 || h.Slot == 4 ? 0 : h.Need * share, h.Charge, 1e-9, h.Name);
                Assert.AreEqual(JsMath.Round(g.team[2].Atk * 5), ev.First(e => e.T == "bosshit").Num("d"), 1, "the hit is the same");
                var d = Data.Heroes[2][0]; var on = KitTrials.Of(d, Lab.Parse(lab));
                StringAssert.Contains(share == 0.3 ? "30%" : "20%", Data.SpText(on)); StringAssert.Contains(share == 0.3 ? "30%" : "20%", MenuText.Ability(on));
                Assert.AreEqual(0.3, d.Sp.Pow, "the data is never written");
            }
        }
    }
}
