using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using NUnit.Framework;

namespace Heroes.Tests
{
    /// <summary>Lab 'friend', The Missing Friend: one hero starts in a cage on the board. See Rules.CageHero.</summary>
    public class FriendTests
    {
        const string Base = "friend,elements,teamup,break,pieces,fusion,heropieces,combo,chaintaper,wounded,revive,counter,roots,icewall,lure,curtain,names,fuselink,quickchain", On = Base + ",hpstart";
        static Game New(string lab = "friend,heropieces,hpstart", int seed = 5, string[] con = null, int[] picks = null) =>
            Rules.NewGame(new GameOptions { Seed = seed, Boss = 0, Lab = Lab.Parse(lab), Contracts = con ?? new string[0], Team = TeamPick.Picks(picks ?? new[] { 1, 1, 1, 1, 1 }) });
        static Hero Friend(Game g) => g.team[g.friend];
        static void Rest(Game g) { for (int i = 0; i < 3000 && !Rules.CanSwap(g) && !g.over; i++) Rules.Step(g, 1.0 / 60); }

        // A board with no match and the cage on square 12, whose own colours are easy to aim: the caged colour is nowhere.
        static Game Quiet(string lab = "friend")
        {
            var g = New(lab); int no = Friend(g).C; var c = Enumerable.Range(0, 5).Where(x => x != no).ToArray();
            for (int j = 0; j < 25; j++) { g.gems[j] = c[(j % 5 + 2 * (j / 5)) % 4]; g.sg[j] = 0; }
            g.gems[12] = no; Assert.IsEmpty(Rules.FindGroups(g)); Assert.AreEqual(12, Rules.CageCell(g)); return g;
        }
        static List<GameEvent> Clear(Game g, Pop pop) { int n = g.ev.Count; g.res = new Res { T = 0, Chain = 0, Swap = false, Pops = new List<Pop> { pop } }; for (int i = 0; i < 3 && g.ev.Count == n; i++) Rules.Step(g, 1.0 / 60); return g.ev.Skip(n).ToList(); }

        [Test]
        public void OneHeroStartsInTheCageAndTheirColourDoesNotFall()
        {
            var who = new HashSet<int>();
            for (int seed = 1; seed <= 40; seed++)
            {
                var g = New(seed: seed); var h = Friend(g); who.Add(g.friend);
                Assert.IsTrue(h.Bench); Assert.AreEqual(0, h.Hp); Assert.AreEqual(4, Rules.Living(g).Count); Assert.AreEqual(12, Rules.CageCell(g)); Assert.AreEqual(Data.CageHits, g.piece[12].N);
                Assert.IsFalse(Enumerable.Range(0, 25).Any(j => j != 12 && g.gems[j] == h.C), "no gem of the caged colour"); Assert.AreEqual(-1, Rules.HeroCell(g, h.Slot));
                Assert.IsTrue(Rules.HasMove(g)); Assert.IsFalse(Rules.SwapGems(g, 12, 13), "the cage does not move"); for (int i = 0; i < 200; i++) Assert.AreNotEqual(h.C, Rules.GemKind(g));
            }
            Assert.AreEqual(5, who.Count, "any hero can be the one");
            var off = New("heropieces,hpstart"); Assert.AreEqual(-1, off.friend); Assert.AreEqual(-1, Rules.CageCell(off)); Assert.AreEqual(5, Rules.Living(off).Count);
            for (int seed = 1; seed <= 30; seed++) { var g = New(seed: seed, con: new[] { "bench" }); Assert.AreNotEqual(0, g.friend, "not the hero a contract benched"); Assert.AreEqual(3, Rules.Living(g).Count); }
        }

        [Test]
        public void AMatchBesideTheCageCracksItOnce()
        {
            var g = Quiet(); int a = g.gems[0]; foreach (int j in new[] { 6, 7, 8 }) g.gems[j] = a;   // a line over the cage
            g.res = new Res { T = 0, Chain = 0, Swap = false }; int n = g.ev.Count; for (int i = 0; i < 3 && g.ev.Count == n; i++) Rules.Step(g, 1.0 / 60);
            Assert.AreEqual(1, g.ev.Skip(n).Count(e => e.T == "piece" && e.Str("op") == "dent" && e.Str("k") == "cage"));
            Assert.AreEqual(Data.CageHits - 1, g.piece[Rules.CageCell(g)].N);
        }

        [Test]
        public void ABlastThroughTheCageCracksItAndLeavesIt()
        {
            var g = Quiet(); var ev = Clear(g, new Pop { Kind = 6, N = 3 });   // the three lowest rows
            Assert.AreEqual(1, ev.Count(e => e.T == "piece" && e.Str("k") == "cage")); int at = Rules.CageCell(g); Assert.AreEqual(22, at, "it falls with its column"); Assert.AreEqual(Data.CageHits - 1, g.piece[at].N);
        }

        [Test]
        public void TheLastCrackSetsTheHeroFreeAndTheyAttackAtOnce()
        {
            foreach (bool start in new[] { true, false })
            {
                var g = Quiet(start ? "friend,heropieces,hpstart" : "friend,heropieces"); int slot = g.friend; var h = g.team[slot]; g.piece[12].N = 1;
                var ev = Clear(g, new Pop { Kind = 6, N = 3 });
                Assert.AreEqual(1, ev.Count(e => e.T == "freed" && e.Int("slot") == slot)); Assert.AreEqual(-1, g.friend); Assert.AreEqual(-1, Rules.CageCell(g)); Assert.IsFalse(h.Bench); Assert.AreEqual(h.Max, h.Hp);
                if (start) Assert.GreaterOrEqual(Rules.HeroCell(g, slot), 0, "their piece stands where the cage was");
                Assert.Greater(g.freeT, 0); for (double t = 0; t < Data.FreeBeat - 0.1; t += 1.0 / 60) Rules.Step(g, 1.0 / 60); Assert.IsNull(g.cine, "first they step out"); Assert.IsFalse(Rules.CanSwap(g));
                Rest(g); Assert.GreaterOrEqual(h.Fires, 1, "the full bar fires"); if (!start && !g.over) Assert.IsTrue(Rules.HeroCell(g, slot) >= 0 || g.hpq.Contains(slot));
                Assert.IsFalse(Rules.CagedColour(g, h.C)); g.ban = null;   // their own attack may have banned a colour
                bool falls = false; for (int i = 0; i < 400 && !falls; i++) falls = Rules.GemKind(g) == h.C; Assert.IsTrue(falls, "the colour falls again");
            }
        }

        [Test]
        public void AFightWithTheCageOnEveryBossEndsAndReplays([Values(0, 1, 2, 3, 4)] int boss)
        {
            int freed = 0;
            foreach (string lab in new[] { On, Base }) foreach (int pick in new[] { 0, 1 })
                {
                    Game Play()
                    {
                        System.Action<Game> check = g => { if (g.friend >= 0) { Assert.GreaterOrEqual(Rules.CageCell(g), 0, "the cage never goes away by itself"); Assert.IsTrue(g.team[g.friend].Bench); Assert.AreEqual(0, g.team[g.friend].Hp); } else Assert.AreEqual(-1, Rules.CageCell(g)); };
                        return new PlayerBot { Lab = Lab.Parse(lab), Boss = boss, Samples = 1, AfterStep = check }.Run(77 + boss, TeamPick.Picks(pick, pick, pick, pick, pick), 40).game;
                    }
                    var a = Play(); var b = Play(); Assert.IsTrue(a.over || a.made >= 40, "it never got stuck"); Assert.AreEqual(a.dealt, b.dealt); Assert.AreEqual(a.made, b.made); Assert.AreEqual(a.freed, b.freed); if (a.freed >= 0) freed++;
                }
            Assert.Greater(freed, 0, "somebody was set free");
        }

        [Test]
        public void TheCageOutlivesTheFirstBossOfARun()
        {
            var g = Rules.NewGame(new GameOptions { Seed = 5, Bosses = new[] { 0, 1 }, Lab = Lab.Parse("friend"), Team = TeamPick.Picks(1, 1, 1, 1, 1) }); int slot = g.friend; g.boss.Hp = 1;
            var play = Quiet(); System.Array.Copy(play.gems, g.gems, 25); g.gems[12] = g.team[slot].C; int a = Enumerable.Range(0, 5).First(c => c != g.team[slot].C); foreach (int j in new[] { 20, 21, 22 }) g.gems[j] = a;
            g.res = new Res { T = 0, Chain = 0, Swap = false }; for (int i = 0; i < 3000 && g.stage == 0; i++) Rules.Step(g, 1.0 / 60);
            Assert.AreEqual(1, g.stage); Assert.AreEqual(slot, g.friend); Assert.GreaterOrEqual(Rules.CageCell(g), 0); Assert.IsTrue(g.team[slot].Bench);
        }
    }
}
