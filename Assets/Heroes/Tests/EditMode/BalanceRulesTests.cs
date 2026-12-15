// Tests for the 15 Dec rules and balance pass (docs/balance-proposal.md, docs/overnight-plan.md row 1). Unity leads the
// rules now, so each rules change has its own test here. Plain C#: no UnityEngine, so they also run outside the Editor.
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    public class BalanceRulesTests
    {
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

        // ---- the balance report ----

        [Test]
        public void BalanceReportWritesBothTables()
        {
            var md = BalanceReport.Run(new BalanceReport.Options { Seeds = 1, Teams = 5, LabName = "test" });
            StringAssert.Contains("## Bosses", md);
            StringAssert.Contains("## Heroes", md);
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
    }
}
