using System.Reflection;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    /// <summary>Fixes from the 15 Dec bug hunt that the rules and effects code can show without a scene.</summary>
    public class HuntEffectsTests
    {
        static Game NewGame() => Rules.NewGame(new GameOptions { Seed = 7, Team = TeamPick.Picks(new[] { 1, 1, 1, 1, 1 }), Boss = 0, Contracts = new string[0], Level = 1, Rank = 0, Mode = "moves" });

        // heroes.html drains the white lag bar over 250 ms. The boss formula once multiplied by 0.25 right after dividing by
        // it, which made it a full second.
        [Test]
        public void LagBarsCloseInAQuarterSecond()
        {
            var g = NewGame(); var s = new Shown(); s.Snap(g);
            double max = s.bossMax;
            s.SetBoss(max * 0.5, max);              // the boss drops to half; the ghost holds 0.3 s, then drains
            s.DrainGhosts(0.31f);                   // the hold runs out
            for (int i = 0; i < 16; i++) s.DrainGhosts(1f / 60f);   // 0.267 s more
            Assert.AreEqual(s.bossHp, s.bossGhost, 1e-6, "boss ghost still above the bar after 0.27 s");
            s.SetHero(0, s.max[0] * 0.5, s.max[0], 0);
            s.DrainGhosts(0.31f);
            for (int i = 0; i < 16; i++) s.DrainGhosts(1f / 60f);
            Assert.AreEqual(s.hp[0], s.ghost[0], 1e-6, "hero ghost still above the bar after 0.27 s");
        }

        // A new fight must not inherit a hold from the last one: the first hit's ghost would wait out the old timer.
        [Test]
        public void SnapClearsGhostHolds()
        {
            var g = NewGame(); var s = new Shown(); s.Snap(g);
            s.SetBoss(s.bossMax * 0.5, s.bossMax); s.SetHero(1, s.max[1] * 0.5, s.max[1], 0);   // both start a 0.3 s hold
            s.Snap(g);                                                                           // restart
            s.SetBoss(s.bossMax, s.bossMax);
            s.bossGhost = s.bossMax;
            s.bossHp = s.bossMax * 0.5; s.ghost[1] = s.max[1]; s.hp[1] = s.max[1] * 0.5;         // lower the bars without a new hit
            s.DrainGhosts(0.1f);
            Assert.Less(s.bossGhost, s.bossMax, "the boss ghost still waits on the old hold");
            Assert.Less(s.ghost[1], s.max[1], "the hero ghost still waits on the old hold");
        }

        // The running damage total must start from nothing in a new fight, hit count and timer included.
        [Test]
        public void DamageNumbersResetClearsTheTotal()
        {
            var n = new DamageNumbers(null);
            var t = typeof(DamageNumbers);
            const BindingFlags f = BindingFlags.NonPublic | BindingFlags.Instance;
            t.GetField("totalSum", f).SetValue(n, 123.0);
            t.GetField("totalHits", f).SetValue(n, 5);
            t.GetField("totalLast", f).SetValue(n, 99f);
            t.GetField("totalPop", f).SetValue(n, 0.2f);
            n.Reset();
            Assert.AreEqual(0.0, (double)t.GetField("totalSum", f).GetValue(n));
            Assert.AreEqual(0, (int)t.GetField("totalHits", f).GetValue(n), "a hit count left over makes the first hit show a total");
            Assert.AreEqual(0f, (float)t.GetField("totalPop", f).GetValue(n));
            Assert.Less((float)t.GetField("totalLast", f).GetValue(n), 0f);
        }
    }
}
