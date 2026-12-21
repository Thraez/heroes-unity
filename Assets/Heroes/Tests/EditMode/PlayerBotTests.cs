// The player bot (Logic/Bots/PlayerBot.cs) and the balance it was used to set (docs/balance-report-15dec-2.md). Plain C#:
// no UnityEngine, so it also runs outside the Editor.
using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    public class PlayerBotTests
    {
        const string Full = "elements,teamup,break,pieces,fusion,freepick";
        static TeamPick[] Team(params int[] p) => p.Select((k, i) => TeamPick.Pair(i, k)).ToArray();

        static bool Swap(Game g, int skip)
        {
            for (int j = 0; j < 25; j++) foreach (int b in new[] { j + 1, j + 5 })
                    if (b < 25 && !(b == j + 1 && b % 5 == 0) && skip-- <= 0 && Rules.SwapGems(g, j, b)) return true;
            return false;
        }

        // The bot judges a move on a copy of the fight: the copy must play out exactly like the original, and playing it must
        // not touch the original, whatever is in flight (cascades, casts, ramps, team-ups, hero pieces, boss pieces, shields).
        [TestCase("heropieces,hpstart,swapplaces", 1, 1, 1, 1, 1)]
        [TestCase("heropieces", 0, 0, 0, 0, 0)]
        [TestCase("shapes,boosts,revive,wants,bonds,preview", 2, 2, 2, 2, 3)]
        [TestCase("tapfire", 0, 2, 1, 3, 2)]
        public void ACopyPlaysAlikeAndLeavesTheFightAlone(string lab, int a, int b, int c, int d, int e)
        {
            int copies = 0;
            foreach (int? boss in new int?[] { null, 0, 1, 2, 3 })
            {
                var g = Rules.NewGame(new GameOptions { Seed = 77 + (boss ?? 9), Team = Team(a, b, c, d, e), Boss = boss, Lab = Lab.Parse(Full + "," + lab), Mode = "moves" });
                foreach (var h in g.team) h.Charge = h.Need - 1;
                for (int i = 0; i < 6000 && !g.over && g.made < 25; i++)
                {
                    if (g.offer != null) Rules.PickBoost(g, 0);
                    foreach (var h in g.team) if (Rules.CanFire(g, h.Slot) && Rules.FireHero(g, h.Slot)) break;
                    if (Rules.CanSwap(g)) Assert.IsTrue(Swap(g, g.made) || Swap(g, 0));
                    if (i % 7 == 0)
                    {
                        var alike = GameCopy.Of(g); var other = GameCopy.Of(g, new Rng(5)); string was = State(g); copies++;
                        Play(other); Assert.AreEqual(was, State(g), "playing a copy changed the fight");
                        var again = GameCopy.Of(alike); Assert.AreEqual(Play(again), Play(alike), "two copies of one moment play out alike");
                        var first = GameCopy.Of(g); string want = Steps(first, 20); Assert.AreEqual(want, Steps(g, 20), "the fight itself goes as its copy did");
                    }
                    Rules.Step(g, 1.0 / 60); g.ev.Clear();
                }
            }
            Assert.Greater(copies, 80);
        }
        static string Steps(Game g, int n)
        {
            g.ev.Clear(); for (int i = 0; i < n && !g.over; i++) { if (g.offer != null) Rules.PickBoost(g, 0); Rules.Step(g, 1.0 / 60); }
            var s = string.Join("\n", g.ev) + State(g); g.ev.Clear(); return s;
        }
        static string Play(Game g) { string s = Steps(g, 300); if (!g.over && Rules.CanSwap(g)) Swap(g, 0); return s + Steps(g, 300); }
        static string State(Game g) => string.Join(",", g.gems) + "|" + string.Join(",", g.sg) + "|" + string.Join(",", g.ice) + "|" + string.Join(",", g.prime) + "|" + string.Join(",", g.piece.Select(p => p == null ? "-" : p.K + p.N))
            + "|" + string.Join(",", g.team.Select(h => h.Hp + "/" + h.Charge + "/" + h.Shield + "/" + h.Hush + "/" + h.Queued + "/" + h.Fires + "/" + string.Join("+", h.ShSrc.Select(x => x.Key + x.Val))))
            + "|" + g.boss.Hp + "/" + g.boss.Timer + "/" + g.boss.Kind + "/" + g.boss.Brk + "|" + g.rnd.State + "|" + g.made + "|" + string.Join(",", g.mv) + "|" + string.Join(";", g.hist.Select(m => string.Join(",", m)))
            + "|" + string.Join(",", g.burns.Select(u => u.Left + "." + u.Got)) + "|" + string.Join(",", g.ramps.Select(r => r.N + "." + r.Left)) + "|" + (g.hpc == null ? "" : string.Join(",", g.hpc) + "/" + string.Join(",", g.hpq) + "/" + string.Join(",", g.hpIn)) + "|" + (g.ban == null ? "" : g.ban.C + "." + g.ban.Left) + "|" + g.rush + "|" + g.hpAnvil + "/" + g.hpGlint + "|" + (g.res == null ? "-" : g.res.Chain + "/" + g.res.T) + "|" + (g.tu == null ? 0 : g.tu.M.Count) + "|" + g.queue.Count;

        [TestCase("", 1, 1, 1, 1, 1)] [TestCase("heropieces", 1, 1, 1, 1, 1)] [TestCase("heropieces,hpstart,swapplaces,tapfire", 0, 0, 0, 0, 0)] [TestCase("shapes,boosts", 0, 2, 2, 3, 3)]
        public void FightsEndAndRepeat(string lab, int a, int b, int c, int d, int e)
        {
            for (int boss = -1; boss < 4; boss++)
            {
                BotResult One() { var bot = new PlayerBot { Lab = Lab.Parse(Full + "," + lab), Boss = boss < 0 ? (int?)null : boss, Samples = 2 }; var r = bot.Run(4242 + boss, Team(a, b, c, d, e)); Assert.AreEqual(0, bot.Locks); return r; }
                var x = One(); Assert.IsFalse(x.outOfTime, "boss " + boss); Assert.Less(x.chain, Data.MoveLinkMax);
                if (boss == 0) { var y = One(); Assert.AreEqual(x.made, y.made); Assert.AreEqual(x.dealt, y.dealt, 0); }
            }
        }

        // Sola with her old Rush for both: the careful bot takes the best swap of the moment and never plans the pair a Double
        // Step gives, so since 22 Dec it seldom wins with the default team, and there would be nothing to compare.
        static readonly AbilityPick[] Quickstep = new[] { new AbilityPick { Hero = "Sola Brightstep", Sp = AbilitySets.VariantOf("Sola Brightstep", "frenzy").sp.Clone() } };
        static List<double> Moves(int boss, bool player)
        {
            var o = new List<double>();
            for (int s = 1; s <= 16; s++)
            {
                var r = player ? new PlayerBot { Lab = Lab.Parse(Full), Boss = boss, Samples = 2, Abilities = Quickstep }.Run(s * 7919 + 13, Team(1, 1, 1, 1, 1))
                    : new HeroesBot { Lab = Lab.Parse(Full), Boss = boss, Log = _ => { }, Abilities = Quickstep }.Run(s * 7919 + 13, Team(1, 1, 1, 1, 1), true);
                if (r.won) o.Add(r.made);
            }
            return o;
        }

        [Test]
        public void ItPlaysBetterThanTheCarefulBot()
        {
            double p = 0, c = 0; for (int b = 0; b < 4; b++) { p += Moves(b, true).Average(); c += Moves(b, false).Average(); }
            Assert.Less(p, c * 0.8, "the player bot needs at least a fifth fewer moves");
        }
    }
}
