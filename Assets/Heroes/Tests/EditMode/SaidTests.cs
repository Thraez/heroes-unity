using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    public class SaidTests
    {
        /// <summary>ColourLive counts without making lists now; it must say the same as before for every mix of standing, fallen, wounded and benched heroes.</summary>
        [Test]
        public void ColourLiveSaysTheSameAsWithLists()
        {
            foreach (bool wounded in new[] { false, true })
            {
                var g = Rules.NewGame(new GameOptions { Seed = 3, Boss = 0, Mode = "moves", Team = TeamPick.Picks(1, 1, 1, 1, 1), Lab = Lab.Parse(wounded ? "wounded" : "") });
                for (int two = 0; two < 2; two++)
                {
                    if (two == 1) g.team[1].C = g.team[0].C;   // two of one colour and none of another
                    for (int down = 0; down < 32; down++) for (int bench = -1; bench < 5; bench++)
                    {
                        for (int i = 0; i < 5; i++) { g.team[i].Hp = (down >> i & 1) == 1 ? 0 : 10; g.team[i].Bench = i == bench; }
                        for (int c = 0; c < 5; c++)
                        {
                            var hs = Rules.HeroesOf(g, c); bool was = hs.Count > 0 ? hs.Any(h => h.Hp > 0 || Rules.IsWounded(g, h)) : Rules.Living(g).Count > 0;
                            Assert.AreEqual(was, Rules.ColourLive(g, c));
                        }
                    }
                }
            }
        }
    }
}
