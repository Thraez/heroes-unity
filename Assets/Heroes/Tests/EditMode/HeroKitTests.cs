using System.Linq;
using NUnit.Framework;
using Heroes.Logic;
using Heroes.Presentation;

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
    }
}
