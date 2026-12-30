using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    /// <summary>Lab 'wounded' (17 Dec): a hero at 0 health stays, hits at half strength and cannot cast until it is back up.</summary>
    public class WoundedTests
    {
        static Game New(string lab, int boss = 0)
        {
            var g = Rules.NewGame(new GameOptions { Seed = 11, Boss = boss, Lab = Lab.Parse(lab), Team = Enumerable.Range(0, 5).Select(c => TeamPick.Pair(c, 0)).ToArray(), Contracts = new string[0], Mode = "moves" });
            g.boss.Hp = g.boss.Max = 1e7; return g;
        }

        /// <summary>Puts one plain match of three in colour 0 on a board with no other match, and resolves that one step.</summary>
        static List<GameEvent> Match(Game g)
        {
            for (int j = 0; j < g.gems.Length; j++) { g.gems[j] = 1 + (j % 5 + 2 * (j / 5)) % 4; g.sg[j] = 0; }
            g.gems[0] = g.gems[1] = g.gems[2] = 0;
            Assert.AreEqual(1, Rules.FindGroups(g).Count, "test board: one match");
            g.ev.Clear(); g.res = new Res { T = 0, Chain = 0 }; Rules.Step(g, 1 / 60.0); return g.ev.ToList();
        }
        static double Dealt(List<GameEvent> ev) => ev.Where(e => e.T == "bosshit").Sum(e => e.Num("d"));
        static void Fell(Game g, int slot) { g.team[slot].Hp = 0; g.team[slot].Charge = 0; }

        [Test]
        public void OffByDefaultAndAFallenHeroDoesNothing()
        {
            Assert.IsFalse(new Lab().wounded); Assert.IsTrue(Data.LabSwitches.Any(s => s.Key == "wounded"));
            var g = New(""); Fell(g, 0);
            Assert.AreEqual(0, Dealt(Match(g))); Assert.IsFalse(Rules.ColourLive(g, 0)); Assert.AreEqual(0, g.team[0].Rev);
        }

        [Test]
        public void AWoundedHeroHitsAtHalfStrengthAndItsBarStaysEmpty()
        {
            double full = Dealt(Match(New("wounded")));
            var g = New("wounded"); Fell(g, 0); var ev = Match(g);
            Assert.AreEqual(full * Data.WoundHit, Dealt(ev), 1); Assert.Greater(full, 0);
            Assert.AreEqual(0, g.team[0].Charge, "a wounded hero does not charge"); Assert.IsFalse(Rules.CanFire(g, 0));
            Assert.IsTrue(Rules.ColourLive(g, 0), "its gems still count as a play"); Assert.IsTrue(ev.Any(e => e.T == "match" && e.Bool("wounded")));
        }

        [Test]
        public void MatchesOfItsColourBringItBack()
        {
            var g = New("wounded"); Fell(g, 0); int n = 0;
            while (g.team[0].Hp <= 0 && n < 20) { g.res = null; Match(g); n++; }
            Assert.AreEqual((int)Data.WoundNeed, n, "plain matches of three"); Assert.Greater(g.team[0].Hp, 0); Assert.AreEqual(1, g.revives); Assert.AreEqual(0, g.team[0].Rev);
        }

        [Test]
        public void AHealAbilityBringsItBack()
        {
            // the swell ends in a heal for the whole team; any heal ability goes through the same rule
            var g = Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse("wounded"), Contracts = new string[0], Mode = "moves",
                Team = Enumerable.Range(0, 5).Select(c => TeamPick.Pair(c, 0)).ToArray() });
            g.boss.Hp = g.boss.Max = 1e7; Fell(g, 0); g.team[1].Sp = new SpDef { Name = "Test heal", Kind = "healx", Pow = 0.02 };
            g.cine = new Cine { C = 1, Slot = 1, T = Data.Cine, Id = ++g.cineN };
            for (int i = 0; i < 200 && g.cine != null; i++) Rules.Step(g, 1 / 60.0);
            Assert.GreaterOrEqual(g.team[0].Hp, g.team[0].Max * 0.25);
        }

        [Test]
        public void NobodyGetsBackUpOnceTheBossIsAngry()
        {
            var g = New("wounded"); Fell(g, 0); g.boss.From = g.made - Data.RageAfter - 1; Assert.IsTrue(Rules.Raging(g));
            for (int n = 0; n < 10; n++) { g.res = null; Assert.Greater(Dealt(Match(g)), 0, "it still hits"); }
            Assert.AreEqual(0, g.team[0].Hp); Assert.AreEqual(0, g.team[0].Rev);
        }

        // The plain fall and the Revive meter (17 Dec): 6 matches bring a hero back, and it keeps its bar.
        static void BossFells(Game g, int slot)
        {
            foreach (var h in g.team) h.Passive = null;
            g.team[slot].Hp = 1; g.team[slot].Shield = 0; g.boss.Target = slot; g.boss.Kind = "strike"; g.boss.Timer = 1; g.boss.Alt = null; g.boss.Pk = null;
            typeof(Rules).GetMethod("HurtHero", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { g, g.team[slot], 1e5, 0.0, false });
            Assert.AreEqual(0, g.team[slot].Hp);
        }

        [Test]
        public void SixMatchesFillTheReviveMeter()
        {
            var g = New("revive"); Fell(g, 0); int n = 0;
            while (g.team[0].Hp <= 0 && n < 20) { g.res = null; Match(g); n++; }
            Assert.AreEqual(6, n); Assert.AreEqual(1, g.revives);
        }

        [Test]
        public void AFallingHeroKeepsItsBar()
        {
            var g = New("revive"); g.team[0].Charge = 2.5; BossFells(g, 0);
            Assert.AreEqual(2.5, g.team[0].Charge, 1e-9);
            while (g.team[0].Hp <= 0) { g.res = null; Match(g); Assert.IsFalse(g.team[0].Queued); }
            Assert.GreaterOrEqual(g.team[0].Charge, 2.5);
        }

        [Test]
        public void ACastThatWaitedGoesBackIntoTheBarAndFiresOnceItIsUp()
        {
            var g = New("revive"); var h = g.team[0]; h.Queued = true; h.Charge = 0; g.queue.Add(0); BossFells(g, 0);
            Assert.AreEqual(h.Need, h.Charge, 1e-9); Assert.IsFalse(h.Queued); CollectionAssert.DoesNotContain(g.queue, 0);
            for (int n = 0; h.Hp <= 0 && n < 20; n++) { g.res = null; Match(g); }
            Assert.Greater(h.Hp, 0); Assert.IsTrue(h.Queued || g.cine != null && g.cine.Slot == 0, "the kept cast fires");
        }

        [Test]
        public void TheBenchedHeroIsNotWounded()
        {
            var g = Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse("wounded"), Contracts = new[] { "bench" }, Mode = "moves",
                Team = Enumerable.Range(0, 5).Select(c => TeamPick.Pair(c, 0)).ToArray() });
            g.boss.Hp = g.boss.Max = 1e7; Assert.IsFalse(Rules.IsWounded(g, g.team[0])); Assert.AreEqual(0, Dealt(Match(g)));
        }

        [Test]
        public void FiveWoundedHeroesLoseTheFight()
        {
            var g = New("wounded"); for (int s = 0; s < 4; s++) Fell(g, s);
            g.team[4].Hp = 1; g.team[4].Shield = 0; g.boss.Kind = "strike"; g.boss.Target = 4; g.boss.Timer = 1; g.boss.N = 30;
            for (int i = 0; i < 20000 && !g.over; i++)
            {
                if (g.offer != null) Rules.PickBoost(g, 0);
                if (Rules.CanSwap(g)) { g.team[0].Rev = g.team[1].Rev = g.team[2].Rev = g.team[3].Rev = 0; for (int a = 0; a < 24; a++) if (a % 5 < 4 && Rules.SwapGems(g, a, a + 1)) break; else if (a < 20 && Rules.SwapGems(g, a, a + 5)) break; }
                Rules.Step(g, 1 / 60.0);
            }
            Assert.IsTrue(g.over); Assert.IsFalse(g.won);
        }

        /// <summary>The box of a boss that acts every two moves said "Swarm" for every boss.</summary>
        [Test]
        public void OnlyTheSwarmIsCalledSwarm()
        {
            foreach (var d in Data.Bosses) { var t = Heroes.Presentation.HeroesGame.BossTraits(d).Where(x => x.Value.Key == "Swarm"); Assert.IsTrue(d.Name.Contains("Swarm") || !t.Any(), d.Name); }
        }

        // The owner, 30 Dec: "Yes, add it" (with harder hits). Only a fight with no hits of its own is touched: the journey and today's fight have theirs.
        [Test]
        public void BossesHitHarderWithItUnlessTheFightSetsItsOwnHits()
        {
            double Mul(string lab, int[] run, params BossTweak[] tw) => Rules.NewGame(new GameOptions { Seed = 11, Boss = run == null ? 0 : (int?)null, Bosses = run, Lab = Lab.Parse(lab), Team = TeamPick.Picks(1, 1, 1, 1, 1), Contracts = new string[0], Mode = "moves", Tweaks = tw.Length > 0 ? tw : null }).dmgMul;
            Assert.AreEqual(1.2, Data.WoundPay, 1e-9);
            foreach (var run in new[] { null, new[] { 0, 1 } }) Assert.AreEqual(Mul("", run) * Data.WoundPay, Mul("wounded", run), 1e-9);
            var own = new BossTweak { Hp = 5000, Dmg = 7 }; Assert.AreEqual(7, Mul("wounded", null, own), 1e-9); Assert.AreEqual(7, Mul("", null, own), 1e-9);
        }

        // The owner, 18 Dec: once the boss is angry the Revive meter and revive abilities still bring heroes back, and the
        // switch text says so (it said nobody gets back up).
        [Test]
        public void WoundedTextSaysRevivesStillWorkOnceTheBossIsAngry()
        {
            var text = Data.LabSwitches.First(s => s.Key == "wounded").Text;
            StringAssert.DoesNotContain("nobody gets back up", text);
            StringAssert.Contains("Revive meter still", text);
            var g = Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse("wounded,revive"), Team = TeamPick.Picks(1, 1, 1, 1, 1), Contracts = new string[0], Mode = "moves" });
            g.made = 999; Assert.IsTrue(Rules.Raging(g), "setup: the boss is angry");
            Assert.IsTrue(Rules.CanRise(g), "the Revive meter still raises an angry boss's fallen");
        }

        // Bug hunt 4. The owner, 18 Dec: once the boss is angry, matches and heals no longer raise heroes under Wounded
        // heroes, with the Revive meter on as well; the meter and revive abilities still do.
        [Test]
        public void OnceTheBossIsAngryAHealRaisesNobodyEvenWithTheReviveMeter()
        {
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            var heal = typeof(Rules).GetMethod("HealAll", F); var add = typeof(Rules).GetMethod("AddRev", F);
            System.Func<Hero, double> amt = h => h.Max * 0.3;
            var g = New("wounded,revive"); g.made = 999; Assert.IsTrue(Rules.Raging(g), "setup: the boss is angry");
            Fell(g, 2);
            heal.Invoke(null, new object[] { g, amt, "heal" });
            Assert.AreEqual(0, g.team[2].Hp, "a heal raised a hero after the boss got angry");
            add.Invoke(null, new object[] { g, g.team[2], Rules.RiseNeed(g.lab) });
            Assert.Greater(g.team[2].Hp, 0, "the Revive meter still raises");
            // before the boss is angry a heal still raises, and the Revive meter alone keeps its heals that raise
            foreach (var lab in new[] { "wounded", "revive" })
            {
                var q = New(lab); if (lab == "revive") q.made = 999; Fell(q, 2);
                heal.Invoke(null, new object[] { q, amt, "heal" });
                Assert.Greater(q.team[2].Hp, 0, lab);
            }
        }

        // Bug hunt 7
        [Test]
        public void TheHitThatBeatsABossDoesNotFillTheMeterOfAHeroItStoodUp()
        {
            var g = Rules.NewGame(new GameOptions { Seed = 11, Bosses = new[] { 0, 1 }, Lab = Lab.Parse("wounded"), Team = Enumerable.Range(0, 5).Select(c => TeamPick.Pair(c, 0)).ToArray(), Contracts = new string[0], Mode = "moves" });
            Fell(g, 0); g.boss.Hp = 1; Match(g); Assert.AreEqual(1, g.stage, "the next boss is up"); Assert.Greater(g.team[0].Hp, 0); Assert.AreEqual(0, g.team[0].Rev);
        }

        [Test]
        public void AWoundedMatchCountsAsTheHardestOfTheMove()
        {
            var g = New("wounded,heropieces"); Fell(g, 0); Match(g); Assert.AreEqual(0, g.hpTopSlot); Assert.Greater(g.hpTop, 0); Assert.AreEqual(g.team[0].Atk * g.atkMul * Data.WoundHit, g.hpTop, 0.001);
        }

        [Test]
        public void SecondWindHelpsAWoundedHeroUp()
        {
            var g = New("wounded,boosts"); Fell(g, 2); g.offer = new[] { "heal", "atk" }; Rules.PickBoost(g, 0); Assert.AreEqual(g.team[2].Max * 0.4, g.team[2].Hp, 0.01);
        }

        [Test]
        public void ThePlayerIsToldWhatStillHelpsOnceTheBossIsAngry()
        {
            StringAssert.Contains("half strength", Heroes.Presentation.TutorialCoach.HintText("woundedlate")); StringAssert.DoesNotContain("up", Heroes.Presentation.TutorialCoach.HintText("woundedlate"));
        }

        // Bug hunt 4: with two heroes of one colour (Free picks) and one of them down, matches of that colour still fill the
        // fallen one's Rising meter, as the Revive meter text and the card's meter promise.
        [Test]
        public void AFallenHeroRisesWhileAnAllyOfItsColourStands()
        {
            foreach (var lab in new[] { "freepick,revive", "freepick,wounded" })
            {
                var team = new[] { TeamPick.Pair(0, 0), TeamPick.Pair(0, 1), TeamPick.Pair(2, 0), TeamPick.Pair(3, 0), TeamPick.Pair(4, 0) };
                var g = Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse(lab), Team = team, Contracts = new string[0], Mode = "moves" });
                g.boss.Hp = g.boss.Max = 1e7;
                Assert.AreEqual(0, g.team[1].C, "setup: two Ember heroes");
                Fell(g, 1);
                Match(g);
                Assert.Greater(g.team[1].Rev, 0, lab + ": the fallen hero's meter stayed at 0");
                Assert.AreEqual(0, g.team[0].Rev, lab + ": the standing hero has no meter");
            }
        }
    }
}
