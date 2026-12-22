// Hero pieces (Logic/HeroPieces.cs, switch 'heropieces'). Plain C#: no UnityEngine, so it also runs outside the Editor.
using System;
using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    public class HeroPieceTests
    {
        // ---- helpers ----

        const string Full = "heropieces,hpstart,elements,teamup,break,pieces,fusion";
        // Brann, Oska, Lio, Garro, Ione: the neutral team. Every hero has a power by now, so the powers that came last are taken
        // out for each test (a hero without an entry has a piece with no power); a test that wants them puts them back.
        static readonly int[] Plain = { 2, 2, 2, 2, 2 };
        static readonly string[] LastSeven = { "Brann Ashward", "Oska Deepfang", "Lio Briarshot", "Garro Sunhammer", "Orrin Stonevow", "Ione Duskward", "Quill Marrow" };
        static readonly Dictionary<string, PiecePowerDef> All = new Dictionary<string, PiecePowerDef>(Data.PiecePowers);
        [SetUp] public void Neutral() { foreach (var n in LastSeven) Data.PiecePowers.Remove(n); }
        [TearDown] public void AllPowers() { foreach (var n in LastSeven) if (All.TryGetValue(n, out var p)) Data.PiecePowers[n] = p; Data.PiecePowers["Wren Gloamweaver"] = All["Wren Gloamweaver"]; }
        static void Give(params string[] names) { foreach (var n in names) Data.PiecePowers[n] = All[n]; }

        static Game New(string lab = "heropieces", int[] picks = null, int seed = 11, int? boss = 0, string[] con = null)
        {
            var p = picks ?? Plain; var t = new TeamPick[5]; for (int i = 0; i < 5; i++) t[i] = TeamPick.Pair(i, p[i]);
            return NewTeam(lab, t, seed, boss, con);
        }
        static Game NewTeam(string lab, TeamPick[] t, int seed = 11, int? boss = 0, string[] con = null)
        {
            // Most tests here are about pieces on the board, so they put them there from the start; "late" leaves the default,
            // where a piece arrives after its hero's first cast.
            var l = Lab.Parse(lab); l.freepick = true; l.hpstart = !lab.Contains("late");
            return Rules.NewGame(new GameOptions { Seed = seed, Team = t, Boss = boss, Lab = l, Contracts = con ?? new string[0], Mode = "moves" });
        }

        // A still board with one sure play: swapping cells 17 and 22 lines up colour 0 in cells 20, 21 and 22.
        static readonly string[] Still = { "01234", "23401", "40123", "12040", "00312" };
        const int PlayA = 17, PlayB = 22;

        // Lay the board out by hand: gems by row, then hero pieces as (slot, cell). Other pieces are queued, the boss is far off.
        static void Set(Game g, string[] rows, params (int slot, int cell)[] at)
        {
            g.ev.Clear(); g.hpq.Clear(); System.Array.Clear(g.hpIn, 0, 5); g.boss.Timer = 999; g.boss.Hp = g.boss.Max = 1e7; g.boss.BrkMax = 1e9;
            for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; g.hpc[j] = -1; }
            foreach (var (slot, cell) in at) { Assert.AreEqual(g.team[slot].C, g.gems[cell], "test board: cell " + cell + " has the wrong colour"); g.hpc[cell] = slot; }
            foreach (var h in g.team) if (!h.Bench && Rules.HeroCell(g, h.Slot) < 0) g.hpq.Add(h.Slot);
            Assert.AreEqual(0, Rules.FindGroups(g).Count, "test board: it starts with a match");
        }

        static List<GameEvent> Settle(Game g, int steps = 4000)
        {
            var o = new List<GameEvent>(g.ev); g.ev.Clear();
            for (int i = 0; i < steps && !g.over; i++)
            {
                if (g.offer != null) Rules.PickBoost(g, 0);
                if (Rules.BoardFree(g) && g.pendTick == 0 && g.rush <= 0) break;
                Rules.Step(g, 1.0 / 60); Check(g); o.AddRange(g.ev); g.ev.Clear();
            }
            return o;
        }
        static List<GameEvent> Step1(Game g) { g.ev.Clear(); Rules.Step(g, 1.0 / 60); Check(g); return new List<GameEvent>(g.ev); }
        static List<GameEvent> Ops(IEnumerable<GameEvent> ev, string op) => ev.Where(e => e.T == "hpiece" && e.Str("op") == op).ToList();
        static bool Adj(int a, int b) => Rules.GemAdj(a, b);

        // What holds after every step, whatever was played. still: no shell was just taken off a standing line (see the fuzz).
        static void Check(Game g, bool still = true)
        {
            for (int s = 0; s < 5; s++)
            {
                int n = g.hpc.Count(x => x == s) + g.hpq.Count(x => x == s);
                Assert.AreEqual(g.team[s].Bench ? 0 : 1, n, "slot " + s + " must have exactly one piece, on the board or queued");
            }
            bool rest = g.res == null && !g.over;
            for (int j = 0; j < g.hpc.Length; j++)
            {
                if (g.hpc[j] < 0) continue;
                Assert.AreEqual(g.team[g.hpc[j]].C, g.gems[j], "a hero cell keeps its hero's colour");
                Assert.IsNull(g.piece[j], "no boss piece on a hero cell");
                Assert.IsTrue(g.sg[j] == 0 || g.prime[j] || g.over, "a hero cell only carries a special while that special is set off");
                if (rest) Assert.AreEqual(0, g.sg[j], "no special on a hero cell at rest");
            }
            if (rest && still) Assert.AreEqual(0, Rules.FindGroups(g).Count, "no match on a board at rest");
        }

        // ---- switch off ----

        [Test]
        public void SwitchOffLeavesNoTrace()
        {
            Assert.IsTrue(Data.LabSwitches.Any(s => s.Key == "heropieces"));
            foreach (bool careful in new[] { true, false })
            {
                int seen = 0; var bot = new HeroesBot { Lab = Lab.Parse("elements,teamup,break,pieces,fusion"), Boss = 0, Log = _ => { } };
                bot.AfterStep = g => { Assert.IsNull(g.hpc); Assert.IsNull(g.hpq); seen += g.ev.Count(e => e.T == "hpiece"); };
                bot.Run(7919, TeamPick.Picks(1, 1, 1, 1, 1), careful);
                Assert.AreEqual(0, seen);
            }
        }

        // ---- start, falling, clearing, coming back ----

        [Test]
        public void WithStartEachPieceTakesOverAGemOfItsColour()
        {
            var seen = new HashSet<int>(); int on = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                var g = New(seed: seed); Check(g); Assert.AreEqual(0, g.ev.Count(e => e.T == "hpiece"), "the first board needs no events");
                for (int s = 0; s < 5; s++)
                {
                    int j = Rules.HeroCell(g, s); if (j >= 0) { on++; seen.Add(j); continue; }
                    Assert.IsFalse(g.gems.Contains(g.team[s].C), "only a colour with no gem has to wait"); Assert.Greater(g.hpIn[s], 0);
                }
                Assert.IsTrue(Rules.HasMove(g));
            }
            Assert.Greater(on, 285, "nearly every piece is there"); Assert.AreEqual(25, seen.Count, "any cell will do");
            var b = New(con: new[] { "bench" }); Check(b); Assert.AreEqual(-1, Rules.HeroCell(b, 0), "a benched hero has no piece");
        }

        [Test]
        public void PiecesFallWithTheirGems()
        {
            var g = New(); Set(g, new[] { "01234", "23401", "41123", "12040", "00312" }, (3, 3), (1, 11));   // Garro on top of column 3, Oska lower in column 1
            Assert.IsTrue(Rules.SwapGems(g, PlayA, PlayB)); Step1(g);
            Assert.AreEqual(1, Rules.HeroAt(g, 16), "Oska fell one row with her gem");
            Assert.AreEqual(3, Rules.HeroAt(g, 3), "column 3 did not move");
        }

        // The owner, 16 Dec: "they should convert one of their already existing colors to their hero piece, if there is one".
        [Test]
        public void AClearedPieceTakesOverARandomGemOfItsColourAtRest()
        {
            int came = 0; var seen = new HashSet<int>();
            for (int seed = 1; seed <= 80; seed++)
            {
                var g = New(seed: seed); Set(g, Still, (0, 20), (3, 3), (4, 4));
                Assert.IsTrue(Rules.SwapGems(g, PlayA, PlayB));
                var first = Step1(g); var clear = Ops(first, "clear").Single();
                Assert.AreEqual(20, clear.Int("j")); Assert.AreEqual(0, clear.Int("slot"));
                Assert.Less(first.IndexOf(clear), first.FindIndex(e => e.T == "fall"), "cells are from before the fall");
                Assert.AreEqual(-1, Rules.HeroCell(g, 0)); Assert.Contains(0, g.hpq);
                while (g.res != null)
                {
                    var was = (int[])g.gems.Clone(); var ev = Step1(g); if (ev.Any(e => e.T == "shuffle" || e.Str("op") == "power")) continue; var back = Ops(ev, "back").Find(e => e.Int("slot") == 0); if (back == null) continue;
                    int j = back.Int("j"); came++; seen.Add(j); Assert.IsFalse(back.Bool("fall")); Assert.IsNull(g.res, "it comes back at rest");
                    Assert.AreEqual(j, Rules.HeroCell(g, 0)); Assert.AreEqual(0, was[j], "the gem was Ember already"); CollectionAssert.AreEqual(was, g.gems, "no gem changes colour");
                }
                Assert.AreEqual(0, Rules.FindGroups(g).Count);
            }
            Assert.Greater(came, 25); Assert.Greater(seen.Count(j => j >= 5), seen.Count / 2, "anywhere, not on top"); Assert.Greater(seen.Select(j => j % 5).Distinct().Count(), 3, "and not in its own column");
        }

        [Test]
        public void APiecePassesOverSpecialsAndIce()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var g = New(seed: seed); Set(g, Still, (1, 1), (2, 2), (3, 3), (4, 4)); g.sg[0] = 1; g.ice[8] = 1;   // slot 0 waits
                g.res = new Res { T = 0 }; int j = Ops(Step1(g), "back").Single().Int("j");
                Assert.AreNotEqual(0, j); Assert.AreNotEqual(8, j);
            }
        }

        // "And if there isn't one, they should be spawning in one out of the next X pieces, and X might be 5."
        [Test]
        public void WithNoGemOfItsColourAPieceFallsInAmongTheNextFiveNewGems()
        {
            Assert.AreEqual(5, Data.PieceWithin); var counts = new HashSet<int>(); int fell = 0;
            for (int seed = 1; seed <= 120; seed++)
            {
                // no Ember on the board, slot 0's piece waits; swapping cells 17 and 22 clears a line of three
                var g = New(seed: seed); Set(g, new[] { "41234", "23441", "42123", "12141", "11322" }, (1, 1), (2, 2), (3, 3), (4, 4));
                g.res = new Res { T = 0 }; Assert.AreEqual(0, Ops(Step1(g), "back").Count); int left = g.hpIn[0]; counts.Add(left);
                Assert.That(left, Is.InRange(1, 5)); Assert.Contains(0, g.hpq);
                Assert.IsTrue(Rules.SwapGems(g, PlayA, PlayB)); var ev = Step1(g); int fresh = ev.First(e => e.T == "match").Int("n");
                var back = Ops(ev, "back").Find(e => e.Int("slot") == 0);
                if (left > fresh) { Assert.IsNull(back); Assert.AreEqual(left - fresh, g.hpIn[0]); continue; }
                fell++; Assert.IsNotNull(back, "seed " + seed); Assert.IsTrue(back.Bool("fall")); Assert.Greater(ev.IndexOf(back), ev.FindIndex(e => e.T == "fall"), "its cell is where it landed");
                Assert.AreEqual(back.Int("j"), Rules.HeroCell(g, 0)); Assert.AreEqual(0, g.gems[back.Int("j")]); Assert.AreEqual(0, g.hpIn[0]);
            }
            Assert.AreEqual(5, counts.Count, "any of the next five"); Assert.Greater(fell, 40);
        }

        [Test]
        public void DownedPieceStaysAwayUntilTheHeroStands()
        {
            var g = New(); Set(g, Still, (0, 20)); g.team[0].Hp = 0;
            Assert.AreEqual(0, Rules.HeroAt(g, 20), "a downed hero's piece stays on the board");
            Rules.SwapGems(g, PlayA, PlayB); var ev = Settle(g);
            Assert.AreEqual(1, Ops(ev, "clear").Count(e => e.Int("slot") == 0));
            Assert.AreEqual(0, Ops(ev, "back").Count(e => e.Int("slot") == 0)); Assert.Contains(0, g.hpq);
            g.team[0].Hp = 50; g.res = new Res { T = 0 }; ev = Settle(g);
            Assert.AreEqual(1, Ops(ev, "back").Count(e => e.Int("slot") == 0));
        }

        [Test]
        public void AnotherSpecialIsNeverBornOnAHeroCell()
        {
            // Swapping 17 and 22 makes four of colour 0 in the bottom row with the hero piece in the swapped-in cell.
            var g = New(); Set(g, new[] { "01234", "23401", "40123", "12041", "00301" }, (0, 17));
            Rules.SwapGems(g, PlayA, PlayB); Assert.AreEqual(22, Rules.HeroCell(g, 0));
            var ev = Step1(g); var born = ev.Single(e => e.T == "born");
            Assert.AreNotEqual(22, born.Int("j")); Assert.That(born.Int("j"), Is.InRange(20, 23));
        }

        // Blast + prism makes every gem of the blast's colour a blast, hero pieces too. Such a piece clears when its own blast
        // goes off: once, queued once, and it comes back as a plain gem.
        [Test]
        public void FusedHeroPieceFiresOnceAndComesBackPlain()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                var g = New("heropieces,fusion", seed: seed);
                Set(g, Still, (0, 0), (1, 1), (2, 2), (3, 3), (4, 4));
                g.sg[11] = 1; g.sg[12] = 2; g.gems[11] = 0;   // blast of colour 0 beside a prism
                Assert.IsTrue(Rules.SwapGems(g, 11, 12)); var ev = Step1(g);
                Assert.IsTrue(g.hpc.Select((s, j) => (s, j)).Any(x => x.s == 0 && g.sg[x.j] == 1 && g.prime[x.j]) || Ops(ev, "clear").Any(e => e.Int("slot") == 0));
                for (int i = 0; i < 4000 && g.res != null; i++) ev.AddRange(Step1(g));   // to the first rest
                int clears = Ops(ev, "clear").Count(e => e.Int("slot") == 0);
                Assert.AreEqual(1, clears, "cleared once in the whole cascade");
                int c0 = Rules.HeroCell(g, 0); if (c0 >= 0) Assert.AreEqual(0, g.sg[c0]);
            }
        }

        // ---- swaps without a match ----

        [Test]
        public void ANoMatchHeroSwapCostsAMove()
        {
            var g = New(); Set(g, Still, (3, 3), (4, 4)); int made = g.made, ticks = g.ticks;
            Assert.IsFalse(Rules.SwapGems(g, 10, 11), "two plain gems still need a match");
            Assert.IsTrue(Rules.SwapGems(g, 3, 8)); Assert.AreEqual(3, Rules.HeroAt(g, 8)); Assert.AreEqual(made + 1, g.made);
            var st = Ops(g.ev, "step").Single(); Assert.AreEqual(8, st.Int("j")); Assert.AreEqual(3, st.Int("slot")); Assert.IsFalse(st.Bool("free"));
            Settle(g); Assert.AreEqual(ticks + 1, g.ticks, "the boss clock moves");
        }

        [Test]
        public void ANoMatchHeroSwapIsRefusedInARush()
        {
            var g = New(); Set(g, Still, (3, 3)); g.rush = 5; g.rushMax = 5;
            Assert.IsFalse(Rules.SwapGems(g, 3, 8)); Assert.AreEqual(3, g.gems[3]); Assert.AreEqual(3, Rules.HeroAt(g, 3));
            Assert.IsTrue(Rules.SwapGems(g, PlayA, PlayB), "a match is still free");
        }

        // ---- the powers ----

        static Game With(int colour, int pick, int seed = 11, string lab = "heropieces") { var p = (int[])Plain.Clone(); p[colour] = pick; return New(lab, p, seed); }

        [Test]
        public void EveryPowerIsFoundByHeroAndSaysOneSentence()
        {
            Assert.IsNull(Data.PiecePowerOf(Data.Heroes[0][2]), "taken out by the setup"); Assert.IsNull(Data.PiecePowerOf((HeroDef)null));
            AllPowers();
            foreach (var kv in Data.PiecePowers)
            {
                var h = Data.Heroes.SelectMany(c => c).Single(x => x.Name == kv.Key); Assert.AreSame(kv.Value, Data.PiecePowerOf(h));
                Assert.IsFalse(string.IsNullOrEmpty(kv.Value.Name)); Assert.AreEqual(1, kv.Value.Text.Count(c => c == '.'), kv.Value.Text); Assert.IsTrue(kv.Value.Text.EndsWith("."));
            }
            Assert.AreEqual(Data.PiecePowers.Count, Data.PiecePowers.Values.Select(p => p.Key).Distinct().Count());
        }

        [Test]
        public void AnvilWorksOncePerBossAttack()
        {
            var g = With(0, 1); Set(g, Still, (0, 20)); Rules.SwapGems(g, PlayA, PlayB); Assert.AreEqual(1, Ops(Step1(g), "power").Count);
            void Again() { Set(g, Still, (0, 20)); g.res = null; g.queue.Clear(); g.pendTick = 0; foreach (var h in g.team) { h.Charge = 0; h.Queued = false; } Assert.IsTrue(Rules.SwapGems(g, PlayA, PlayB)); }
            Again(); Assert.IsFalse(Rules.HeroPieceOn(g, 0), "spent until the boss attacks"); var ev = Step1(g);
            Assert.AreEqual(0, Ops(ev, "power").Count); Assert.AreEqual(1, Ops(ev, "clear").Count, "the piece is cleared and pays as ever"); Assert.AreEqual(0, g.sg[20]);
            g.boss.N++; Again(); Assert.AreEqual(1, Ops(Step1(g), "power").Count, "the next attack brings it back");
        }

        [Test]
        public void AnvilLeavesABlastThatWaits()
        {
            var g = With(0, 1); Set(g, Still, (0, 20)); Assert.IsTrue(Rules.HeroPieceOn(g, 0));
            Rules.SwapGems(g, PlayA, PlayB); var ev = Step1(g);
            var p = Ops(ev, "power").Single(); Assert.AreEqual("anvil", p.Str("key")); Assert.AreEqual(20, p.Int("j")); Assert.AreEqual(0, p.Int("slot"));
            Assert.AreEqual(1, g.sg[20]); Assert.AreEqual(0, g.gems[20]); Assert.IsFalse(g.prime[20], "it does not go off by itself");
            Assert.AreEqual(0, ev.Count(e => e.T == "blast")); Assert.AreEqual(-1, Rules.HeroAt(g, 20)); Assert.AreEqual(1, g.hpFires[0]);
            g = With(0, 1); Set(g, Still, (0, 20)); g.team[0].Hp = 0; Rules.SwapGems(g, PlayA, PlayB);
            Assert.AreEqual(0, Ops(Step1(g), "power").Count, "a downed hero's power is off"); Assert.IsFalse(Rules.HeroPieceOn(g, 0));
            g = With(0, 1); Set(g, Still, (0, 20)); g.ice[20] = 3; Rules.SwapGems(g, PlayA, PlayB);
            Assert.AreEqual(1, Ops(Step1(g), "power").Count, "ice does not stop an on-match power");
        }

        [Test]
        public void SpringHealsTheStandingHeroesOnceAStep()
        {
            Game Hurt(string lab = "heropieces", string[] con = null)
            {
                var x = New(lab, new[] { 2, 1, 2, 2, 2 }, con: con); Set(x, new[] { "01234", "23401", "40123", "21040", "00312" }, (1, 16));   // Mirel right above the line to come
                x.team[1].Power = Data.PieceOption("Mirel Tidecall", "spring");
                foreach (var h in x.team) h.Hp = h.Max / 2; return x;
            }
            var g = Hurt(); CollectionAssert.AreEquivalent(new[] { 11, 21, 15, 17 }, Rules.PieceAuraCells(g, 1));
            Rules.SwapGems(g, PlayA, PlayB); var ev = Step1(g);
            Assert.AreEqual("spring", Ops(ev, "power").Single().Str("key")); Assert.AreEqual(0, Ops(ev, "clear").Count);
            foreach (var h in g.team) Assert.AreEqual(h.Max * (0.5 + Data.SpringHeal), h.Hp, 1e-9);
            g = Hurt("heropieces,revive"); g.team[0].Hp = 0; Rules.SwapGems(g, PlayA, PlayB); Step1(g);
            Assert.AreEqual(0, g.team[0].Hp, "Spring never raises a fallen hero"); Assert.AreEqual(0, g.revives);
            g = Hurt(con: new[] { "halfheal" }); Rules.SwapGems(g, PlayA, PlayB); Step1(g);
            Assert.AreEqual(g.team[2].Max * (0.5 + Data.SpringHeal / 2), g.team[2].Hp, 1e-9, "heals do half with that contract");
            g = Hurt(); g.ice[16] = 2; Assert.IsFalse(Rules.HeroPieceOn(g, 1)); Assert.AreEqual(0, Rules.PieceAuraCells(g, 1).Count);
            Rules.SwapGems(g, PlayA, PlayB); Assert.AreEqual(0, Ops(Step1(g), "power").Count, "ice turns a passive off");
        }

        // The boss acts once, now, with this attack; returns the events.
        static List<GameEvent> Attack(Game g, string kind, int target)
        {
            g.boss.Kind = kind; g.boss.Target = target; g.boss.Timer = 1; g.hist.Clear(); g.mv = new double[5]; g.ev.Clear(); g.pendTick = 1;
            Rules.Step(g, 1.0 / 60); Check(g); var ev = new List<GameEvent>(g.ev); g.boss.Timer = 999; return ev;
        }
        static double Hurt(IEnumerable<GameEvent> ev, int slot) => ev.Where(e => e.T == "hurt" && e.Int("slot") == slot).Sum(e => e.Num("d"));

        [Test]
        public void BarkHalvesPlainHitsButNotMegas()
        {
            // Thorne's piece low in column 1: Oska stands over it. The Colossus strikes slot 1 (12 x 2.3), then sweeps.
            Game G(bool piece, int boss = 0) { var x = New(picks: new[] { 2, 2, 1, 2, 2 }, boss: boss); Set(x, new[] { "01234", "23401", "42123", "12040", "00312" }, piece ? new[] { (2, 11) } : new (int, int)[0]); return x; }
            foreach (var kind in new[] { "strike", "sweep", "slash" })
            {
                var on = Attack(G(true), kind, 1); var off = Attack(G(false), kind, 1);
                Assert.Greater(Hurt(off, 1), 0); Assert.AreEqual(Hurt(off, 1) / 2, Hurt(on, 1), 1, kind);
                var b = Ops(on, "bark").Single(); Assert.AreEqual(1, b.Int("slot")); Assert.AreEqual(2, b.Int("by"));
                Assert.AreEqual(Hurt(off, 0), Hurt(on, 0), "only the hero over the piece");
            }
            foreach (int boss in new[] { 0, 3 })   // a strike mega and a sweep mega
            {
                var on = Attack(G(true, boss), "mega", 1); Assert.AreEqual(Hurt(Attack(G(false, boss), "mega", 1), 1), Hurt(on, 1)); Assert.Greater(Hurt(on, 1), 0);
                Assert.AreEqual(0, Ops(on, "bark").Count, "a mega lands in full");
            }
            double was = Data.BarkMegaTake;
            try { Data.BarkMegaTake = 0.5; Assert.AreEqual(1, Ops(Attack(G(true), "mega", 1), "bark").Count, "the mega share is a number"); } finally { Data.BarkMegaTake = was; }
            var g = G(true); CollectionAssert.AreEquivalent(new[] { 6, 1 }, Rules.PieceAuraCells(g, 2));
            g.ice[11] = 3; Assert.AreEqual(0, Ops(Attack(g, "strike", 1), "bark").Count, "ice turns it off");
            g = G(true); g.team[2].Hp = 0; Assert.AreEqual(0, Ops(Attack(g, "strike", 1), "bark").Count, "so does a fallen Thorne");
        }

        [Test]
        public void BarkHalvesASpikeToo()
        {
            double Boom(bool piece)
            {
                var g = New("heropieces,pieces", new[] { 2, 2, 1, 2, 2 }); Set(g, new[] { "01234", "23401", "42123", "12040", "00312" }, piece ? new[] { (2, 11) } : new (int, int)[0]);
                g.piece[1] = new Piece { K = "spike", N = 1 }; g.pendTick = 1; g.ev.Clear(); Rules.Step(g, 1.0 / 60); return Hurt(g.ev, 1);
            }
            Assert.Greater(Boom(false), 0); Assert.AreEqual(Boom(false) / 2, Boom(true), 1);
        }

        [Test]
        public void LightFeetStepsFreeOnceAMove()
        {
            var g = With(3, 1); Set(g, Still, (3, 3), (4, 4)); int made = g.made; g.ban = new Ban { C = 2, Left = 2 };
            Assert.IsTrue(Rules.FreeStepReady(g));
            Assert.IsTrue(Rules.SwapGems(g, 3, 8)); var ev = Settle(g); var st = Ops(ev, "step").Single();
            Assert.IsTrue(st.Bool("free")); Assert.AreEqual(3, st.Int("slot")); Assert.AreEqual(8, st.Int("j"));
            Assert.AreEqual(made, g.made); Assert.AreEqual(0, g.ticks, "the boss clock did not move"); Assert.AreEqual(2, g.ban.Left);
            Assert.IsFalse(Rules.FreeStepReady(g));
            Assert.IsTrue(Rules.SwapGems(g, 8, 3), "a second step is an ordinary hero swap"); ev = Settle(g);
            Assert.IsFalse(Ops(ev, "step").Single().Bool("free")); Assert.AreEqual(made + 1, g.made); Assert.AreEqual(1, g.ticks);
            Assert.IsTrue(Rules.FreeStepReady(g), "the next move has its own step");
            // Swapped with another hero piece, from either side, the step is still hers.
            Assert.IsTrue(Rules.SwapGems(g, 3, 4)); var two = Ops(g.ev, "step").Single(); Assert.IsTrue(two.Bool("free")); Assert.AreEqual(3, two.Int("slot")); Assert.AreEqual(4, two.Int("j"));
            Settle(g);
        }

        [Test]
        public void LightFeetNeedsSolaStandingUnfrozenAndNoRush()
        {
            var g = With(3, 1); Set(g, Still, (3, 3), (4, 4)); g.rush = 5; g.rushMax = 5;
            Assert.IsFalse(Rules.FreeStepReady(g)); Assert.IsFalse(Rules.SwapGems(g, 3, 8), "a Rush refuses her step too");
            g.rush = 0; g.ice[3] = 2; Assert.IsFalse(Rules.FreeStepReady(g)); g.ice[3] = 0; g.team[3].Hp = 0; Assert.IsFalse(Rules.FreeStepReady(g));
            g = With(3, 1); Set(g, Still, (4, 4)); Assert.IsFalse(Rules.FreeStepReady(g), "her piece is off the board");
            g = With(3, 1); Set(g, Still, (3, 3), (4, 4)); int made = g.made; Assert.IsTrue(Rules.SwapGems(g, 4, 9)); Assert.AreEqual(made + 1, g.made, "only her own swap is free");
        }

        [Test]
        public void FlareTurnsPlainNeighboursEmber()
        {
            var g = With(0, 0); Set(g, new[] { "01234", "23401", "40123", "12040", "00312" }, (0, 21)); g.piece[16] = new Piece { K = "spike", N = 9 };
            Rules.SwapGems(g, PlayA, PlayB); var p = Ops(Step1(g), "power").Single(); Assert.AreEqual("flare", p.Str("key")); Assert.AreEqual(0, p.Ints("cells").Count, "a boss piece keeps its gem");
            g = With(0, 0); Set(g, Still, (0, 21)); Rules.SwapGems(g, PlayA, PlayB); p = Ops(Step1(g), "power").Single();
            CollectionAssert.AreEqual(new[] { 16 }, p.Ints("cells")); Assert.AreEqual(0, g.gems[21], "the gem above turned Ember and fell in");
            g = With(0, 0); Set(g, Still, (0, 21), (2, 16)); Rules.SwapGems(g, PlayA, PlayB); Assert.AreEqual(0, Ops(Step1(g), "power").Single().Ints("cells").Count, "a hero piece keeps its colour");
        }

        [Test]
        public void WateringChargesTheHeroOverTheColumn()
        {
            // Moss's piece in column 1 is matched: Oska stands there.
            Game G() { var x = With(2, 0); Set(x, new[] { "01234", "13401", "40123", "01240", "22312" }, (2, 21)); x.gems[17] = 2; x.gems[22] = 3; foreach (var h in x.team) h.Charge = 0; return x; }
            var g = G(); Rules.SwapGems(g, PlayA, PlayB); var p = Ops(Step1(g), "power").Single();
            Assert.AreEqual("watering", p.Str("key")); Assert.AreEqual(1, p.Int("to")); Assert.AreEqual(Data.WaterCharge, g.team[1].Charge, 1e-9);
            g = G(); g.team[1].Hp = 0; Rules.SwapGems(g, PlayA, PlayB); Assert.AreEqual(0, Ops(Step1(g), "power").Count, "nobody stands there"); Assert.AreEqual(0, g.team[1].Charge);
        }

        [Test]
        public void GlintDelaysEachBossAttackOnce()
        {
            var g = With(3, 0); Set(g, new[] { "01234", "23401", "40123", "12340", "33012" }, (3, 20)); g.gems[17] = 3; g.gems[22] = 0; int t = g.boss.Timer;
            Assert.IsTrue(Rules.HeroPieceOn(g, 3)); Rules.SwapGems(g, PlayA, PlayB); var ev = Step1(g);
            Assert.AreEqual("glint", Ops(ev, "power").Single().Str("key")); Assert.AreEqual(t + Data.GlintWait, g.boss.Timer); Settle(g);
            void Again() { Set(g, new[] { "01234", "23401", "40123", "12340", "33012" }, (3, 20)); g.gems[17] = 3; g.gems[22] = 0; g.boss.Timer = 5; Rules.SwapGems(g, PlayA, PlayB); ev = Step1(g); }
            Settle(g); Again(); Assert.AreEqual(5, g.boss.Timer, "used for this attack"); Assert.AreEqual(0, Ops(ev, "power").Count); Assert.AreEqual(1, Ops(ev, "clear").Count); Assert.IsFalse(Rules.HeroPieceOn(g, 3));
            Settle(g); g.boss.N++; Again(); Assert.AreEqual(5 + Data.GlintWait, g.boss.Timer, "the next attack can be delayed again");
        }

        [Test]
        public void ShadeMakesMatchesTouchingHerHitHarder()
        {
            double Hit(bool near, bool ice)
            {
                var g = With(4, 0); Set(g, new[] { "01234", "23401", "40123", "14040", "00312" }, near ? (4, 16) : (4, 4)); if (ice) g.ice[16] = 3;
                Rules.SwapGems(g, PlayA, PlayB); var ev = Step1(g); Assert.AreEqual(near && !ice ? 1 : 0, Ops(ev, "power").Count); return ev.First(e => e.T == "bosshit").Num("d");
            }
            double plain = Hit(false, false); Assert.AreEqual(plain * Data.ShadeMul, Hit(true, false), 1); Assert.AreEqual(plain, Hit(true, true), "frozen, it is off");
        }

        // Tide Pool, rebuilt: Pell (slot 1, cell 12) puts a Tide glow on the cell to her right (13). No match stands on any of these.
        static readonly string[] Pool = { "02310", "23403", "40112", "34024", "02341" };

        [Test]
        public void TidePoolGlowCountsAsTideAndNothingElse()
        {
            var g = With(1, 0); Set(g, new[] { "02340", "23412", "40123", "34031", "02404" }, (1, 12)); Assert.AreEqual(13, Rules.GlowCell(g, 1)); CollectionAssert.AreEqual(new[] { 13 }, Rules.PieceAuraCells(g, 1));
            Assert.AreEqual(2, g.gems[13], "the gem under the glow is still there");
            Assert.IsTrue(Rules.CountPlays(g, 1) > 0);
            Assert.IsTrue(Rules.SwapGems(g, 18, 19)); var ev = Settle(g);
            var m = ev.Where(e => e.T == "match" && e.Int("c") == 1).ToList(); Assert.IsNotEmpty(m); Assert.IsTrue(m[0].Ints("cells").Contains(13) && m[0].Ints("cells").Contains(8) && m[0].Ints("cells").Contains(18), "Tide through the glow cell");
            // it is Tide and only Tide: its own colour (2) no longer lines up through it
            g = With(1, 0); Set(g, new[] { "02340", "23412", "40123", "34031", "02404" }, (1, 12)); g.gems[8] = 2; g.gems[18] = 2; Assert.AreEqual(0, Rules.FindGroups(g).Count);
        }

        [Test]
        public void TidePoolRefusesNothing()
        {
            // the old power skipped specials and any gem that would line up; the glow covers them all
            var g = With(1, 0); Set(g, new[] { "02340", "23412", "40123", "34031", "02404" }, (1, 12)); g.gems[8] = 1; g.gems[18] = 1; g.sg[13] = 1;
            var gr = Rules.FindGroups(g); Assert.AreEqual(1, gr.Count); Assert.AreEqual(1, gr[0].K); CollectionAssert.AreEquivalent(new[] { 8, 13, 18 }, gr[0].Cells);
            // and the line it makes clears when play resumes, like any link
            g = With(1, 0); Set(g, new[] { "02340", "23412", "40123", "34031", "02404" }, (1, 12)); g.gems[8] = 1; g.gems[18] = 1;
            g.res = new Res { T = 0, Chain = 0, Swap = false }; var ev = Settle(g); Assert.IsTrue(ev.Any(e => e.T == "match" && e.Int("c") == 1 && e.Ints("cells").Contains(13)));
            Assert.AreEqual(0, Rules.FindGroups(g).Count); Assert.IsNull(g.res);
            // a settled board is never painted, and no power event fires
            Assert.AreEqual(0, ev.Count(e => e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == "tidepool"));
        }

        [Test]
        public void TidePoolDoesNothingInTheRightHandColumn()
        {
            var g = With(1, 0); Set(g, new[] { "02340", "23402", "40231", "31104", "20342" }, (1, 14));
            Assert.AreEqual(-1, Rules.GlowCell(g, 1)); Assert.AreEqual(0, Rules.PieceAuraCells(g, 1).Count);
            Assert.AreEqual(0, Rules.FindGroups(g).Count, "cell 15 on the next row must not read as Tide (it would line up with 16 and 17)");
        }

        [Test]
        public void TidePoolGlowFollowsThePieceAndEndsWithIt()
        {
            var g = With(1, 0); Set(g, Pool, (1, 12)); Assert.AreEqual(13, Rules.GlowCell(g, 1));
            // the piece steps up: the glow moves to 8, and Tide at 3 and 13 now lines up through it
            Assert.IsTrue(Rules.SwapGems(g, 12, 7)); Assert.AreEqual(1, Rules.HeroAt(g, 7)); Assert.AreEqual(8, Rules.GlowCell(g, 1));
            var ev = Settle(g); Assert.IsTrue(ev.Any(e => e.T == "match" && e.Int("c") == 1 && e.Ints("cells").Contains(8) && e.Ints("cells").Contains(3)));
            // off: frozen piece, downed hero, cleared piece
            g = With(1, 0); Set(g, new[] { "02340", "23412", "40123", "34031", "02404" }, (1, 12)); g.gems[8] = 1; g.gems[18] = 1; Assert.AreEqual(1, Rules.FindGroups(g).Count);
            g.ice[12] = 3; Assert.AreEqual(-1, Rules.GlowCell(g, 1)); Assert.AreEqual(0, Rules.FindGroups(g).Count); g.ice[12] = 0; Assert.AreEqual(1, Rules.FindGroups(g).Count);
            g.team[1].Hp = 0; Assert.AreEqual(0, Rules.FindGroups(g).Count); g.team[1].Hp = g.team[1].Max;
            g.hpc[12] = -1; Assert.AreEqual(-1, Rules.GlowCell(g, 1)); Assert.AreEqual(0, Rules.FindGroups(g).Count);
        }

        // A counted move that changed nothing on the board comes to its end.
        static List<GameEvent> EndMove(Game g) { g.moveOpen = true; g.res = new Res { T = 0 }; return Step1(g); }

        // Brann in the middle with Ember gems above him and on his right.
        static readonly string[] Fire = { "01234", "20401", "40023", "12340", "00312" };

        [Test]
        public void HearthBurnsFromTheEmberGemsBesideItOnceAMove()
        {
            Give("Brann Ashward");
            Game G(string lab = "heropieces") { var x = New(lab); Set(x, Fire, (0, 11), (1, 1), (2, 2), (3, 3), (4, 4)); return x; }
            var g = G(); CollectionAssert.AreEquivalent(new[] { 6, 16, 10, 12 }, Rules.PieceAuraCells(g, 0)); g.ice[10] = 3; g.ice[24] = 3;
            double hp = g.boss.Hp; var ev = EndMove(g); var p = Ops(ev, "power").Single(); Assert.AreEqual("hearth", p.Str("key"));
            CollectionAssert.AreEquivalent(new[] { 6, 12 }, p.Ints("cells")); CollectionAssert.AreEqual(new[] { 10 }, p.Ints("melt"));
            Assert.AreEqual(JsMath.Round(2 * Data.HearthBurn * g.team[0].Atk), hp - g.boss.Hp, 1e-9); Assert.AreEqual(0, g.ice[10]); Assert.AreEqual(3, g.ice[24], "only beside him");
            g.res = new Res { T = 0 }; Assert.AreEqual(0, Ops(Step1(g), "power").Count, "a second rest in the same move pays nothing");
            g = G(); g.rush = 5; g.rushMax = 5; Assert.AreEqual(0, Ops(EndMove(g), "power").Count, "nor does a free swap in a Rush");
            g = G(); g.ice[11] = 2; Assert.AreEqual(0, Ops(EndMove(g), "power").Count, "ice on himself turns it off");
            g = G(); g.team[0].Hp = 0; Assert.AreEqual(0, Ops(EndMove(g), "power").Count);
            g = G(); g.boss.Hp = 1; EndMove(g); Assert.IsTrue(g.over && g.won, "it may land the last hit");
        }

        [Test]
        public void NoIceLandsBesideHearth()
        {
            Give("Brann Ashward"); var g = New(); Set(g, Fire, (0, 11), (1, 1), (2, 2), (3, 3), (4, 4));
            var f = Attack(g, "slash", 1).Single(e => e.T == "frost");   // the Colossus freezes Oska's column: 1, 6, 11, 16, 21
            CollectionAssert.IsSubsetOf(f.Ints("cells"), new[] { 1, 11, 21 }, "6 and 16 stay warm"); Assert.Contains(11, f.Ints("cells").ToList(), "his own cell can freeze"); Assert.AreEqual(0, g.ice[6]); Assert.AreEqual(0, g.ice[16]);
        }

        // Swapping 16 and 17 lines up Tide in column 1 (6, 11, 16), so both cells beside 11 keep their gems. More Tide in 4, 20, 24.
        static readonly string[] Column = { "02341", "41203", "31420", "20134", "12301" };

        [Test]
        public void HookPullsTheTwoNearestTideGems()
        {
            Data.PiecePowers["Oska Deepfang"] = Data.PieceOption("Oska Deepfang", "hook"); var g = New(); Set(g, Column, (1, 11)); Assert.IsTrue(Rules.SwapGems(g, 16, 17));
            var p = Ops(Step1(g), "power").Single(); Assert.AreEqual("hook", p.Str("key")); Assert.AreEqual(11, p.Int("j"));
            CollectionAssert.AreEqual(new[] { 10, 12 }, p.Ints("cells")); CollectionAssert.AreEqual(new[] { 20, 4 }, p.Ints("from"), "20 is nearest; 4 and 24 tie, the lower cell goes");
            Assert.AreEqual(1, g.gems[10]); Assert.AreEqual(1, g.gems[12]); Assert.AreEqual(3, g.gems[20], "they trade places"); Assert.AreEqual(4, g.gems[4]); Assert.AreEqual(1, g.gems[24]);
            g = New(); Set(g, Column, (1, 11)); g.piece[12] = new Piece { K = "spike", N = 9 }; g.sg[20] = 1; Rules.SwapGems(g, 16, 17); p = Ops(Step1(g), "power").Single();
            CollectionAssert.AreEqual(new[] { 10 }, p.Ints("cells"), "a gem under a boss piece stays"); CollectionAssert.AreEqual(new[] { 4 }, p.Ints("from"), "and so does a blast");
            g = New(); Set(g, Column, (1, 11)); g.team[1].Hp = 0; Rules.SwapGems(g, 16, 17); Assert.AreEqual(0, Ops(Step1(g), "power").Count);
        }

        // The Column board with another colour in Tide's place, for the other heroes who are cleared at cell 11.
        static string[] ColumnOf(int c) => Column.Select(r => new string(r.Select(x => x == '1' ? (char)('0' + c) : x == '0' + c ? '1' : x).ToArray())).ToArray();

        [Test]
        public void GraftTurnsTheNeighboursTheColourOfTheHeroOverTheColumn()
        {
            Give("Lio Briarshot"); var g = New(); Set(g, ColumnOf(2), (2, 11)); Rules.SwapGems(g, 16, 17);
            var p = Ops(Step1(g), "power").Single(); Assert.AreEqual("graft", p.Str("key")); Assert.AreEqual(1, p.Int("to"), "Oska stands over column 1");
            CollectionAssert.AreEqual(new[] { 10, 12 }, p.Ints("cells")); Assert.AreEqual(1, g.gems[10]); Assert.AreEqual(1, g.gems[12]);
            g = New(); Set(g, ColumnOf(2), (2, 11), (3, 10)); Rules.SwapGems(g, 16, 17); p = Ops(Step1(g), "power").Single(); CollectionAssert.AreEqual(new[] { 12 }, p.Ints("cells"), "a hero piece keeps its colour"); Assert.AreEqual(3, g.gems[10]);
            g = New(); Set(g, ColumnOf(2), (2, 11)); g.team[1].Hp = 0; Rules.SwapGems(g, 16, 17); Assert.AreEqual(0, Ops(Step1(g), "power").Count, "nobody stands over the column");
        }

        [Test]
        public void TemperWidensABlastThatWouldCatchHim()
        {
            Give("Garro Sunhammer");
            // The play lines up 20, 21, 22 with a special in 21; Garro stands in its column (6) or away from it (3).
            GameEvent Blast(int at, out List<GameEvent> ev, int sg = 1, bool ice = false, bool down = false)
            {
                var g = New(); Set(g, Still, (3, at)); g.sg[21] = sg; if (ice) g.ice[at] = 3; if (down) g.team[3].Hp = 0;
                Rules.SwapGems(g, PlayA, PlayB); ev = Step1(g); return ev.Single(e => e.T == "blast");
            }
            var b = Blast(6, out var evs); Assert.AreEqual(3, b.Int("kind")); CollectionAssert.IsSupersetOf(b.Ints("cells"), new[] { 0, 1, 2, 6, 15, 19, 23 }); CollectionAssert.DoesNotContain(b.Ints("cells"), 13);
            var p = Ops(evs, "power").Single(); Assert.AreEqual("temper", p.Str("key")); Assert.AreEqual(6, p.Int("j")); Assert.AreEqual(21, p.Int("at")); Assert.AreEqual(1, Ops(evs, "clear").Count, "the blast takes him too");
            Assert.AreEqual(1, Blast(3, out _).Int("kind"), "out of its way"); Assert.AreEqual(1, Blast(6, out _, ice: true).Int("kind")); Assert.AreEqual(1, Blast(6, out _, down: true).Int("kind"));
            Assert.AreEqual(2, Blast(6, out _, sg: 2).Int("kind"), "a prism stays a prism");
            var x = New(); Set(x, Still, (3, 6)); CollectionAssert.AreEquivalent(new[] { 5, 7, 8, 9, 1, 11, 16, 21 }, Rules.PieceAuraCells(x, 3));
        }

        [Test]
        public void StonefallHitsForEveryRowHeFalls()
        {
            Data.PiecePowers["Orrin Stonevow"] = Data.PieceOption("Orrin Stonevow", "stonefall"); var picks = new[] { 2, 2, 2, 3, 2 };
            // Orrin on top of column 1; the Tide line in 6, 11, 16 is cleared under him.
            Game G() { var x = New(picks: picks); Set(x, new[] { "03241", "41203", "31420", "20134", "12301" }, (3, 1)); return x; }
            var g = G(); Rules.SwapGems(g, 16, 17); var ev = Step1(g); var p = Ops(ev, "power").Single();
            Assert.AreEqual("stonefall", p.Str("key")); Assert.AreEqual(3, p.Int("rows")); Assert.AreEqual(16, p.Int("j"), "where he landed"); Assert.AreEqual(16, Rules.HeroCell(g, 3));
            int at = ev.IndexOf(p); Assert.Greater(at, ev.FindIndex(e => e.T == "fall")); Assert.AreEqual("bosshit", ev[at + 1].T); Assert.AreEqual(3, ev[at + 1].Int("slot"));
            Assert.AreEqual(JsMath.Round(3 * Data.StoneHit * g.team[3].Atk), ev[at + 1].Num("d"), 1e-9);
            g = G(); g.ice[1] = 3; Rules.SwapGems(g, 16, 17); Assert.AreEqual(0, Ops(Step1(g), "power").Count, "ice turns it off, he falls all the same"); Assert.AreEqual(16, Rules.HeroCell(g, 3));
            g = G(); g.boss.Hp = 100; Rules.SwapGems(g, 16, 17); Step1(g); Assert.IsTrue(g.over && g.won, "it may land the last hit");
            // Cleared himself, he does not count as falling.
            g = New(picks: picks); Set(g, ColumnOf(3), (3, 11)); Rules.SwapGems(g, 16, 17); ev = Step1(g); Assert.AreEqual(1, Ops(ev, "clear").Count); Assert.AreEqual(0, Ops(ev, "power").Count);
        }

        [Test]
        public void ScytheCutsTheTwoDiagonals()
        {
            Give("Ione Duskward"); var g = New(); Set(g, ColumnOf(4), (4, 11)); double dealt = g.dealt; Rules.SwapGems(g, 16, 17); var ev = Step1(g);
            var p = Ops(ev, "power").Single(); Assert.AreEqual("scythe", p.Str("key")); CollectionAssert.AreEquivalent(new[] { 3, 5, 7, 15, 17, 23 }, p.Ints("cells")); Assert.AreEqual(6, p.Ints("ks").Count);
            var fall = ev.Single(e => e.T == "fall").Ints("fall"); Assert.AreEqual(2, fall[15 - 10], "column 0 lost two gems"); Assert.AreEqual(6, ev.Where(e => e.T == "bosshit").Skip(1).Sum(e => JsMath.Round(e.Num("d") / (0.5 * g.team[e.Int("slot")].Atk))), "every cut gem is paid like one a blast takes");
            // A hero piece on the cut is cleared, a blast on it goes off on a later step, a shell stays.
            g = New(); Set(g, ColumnOf(4), (4, 11), (1, 3)); g.sg[5] = 1; g.piece[7] = new Piece { K = "shell", N = 9 }; Rules.SwapGems(g, 16, 17); ev = Step1(g);
            CollectionAssert.AreEquivalent(new[] { 4, 1 }, Ops(ev, "clear").Select(e => e.Int("slot"))); CollectionAssert.AreEqual(new[] { 5 }, ev.Single(e => e.T == "primed").Ints("cells"));
            CollectionAssert.AreEquivalent(new[] { 3, 15, 17, 23 }, Ops(ev, "power").Single().Ints("cells")); Assert.AreEqual(1, g.piece.Count(x => x != null && x.K == "shell")); Assert.AreEqual(1, Step2(g).Count(e => e.T == "blast"));
            g = New(); Set(g, ColumnOf(4), (4, 11)); g.team[4].Hp = 0; Rules.SwapGems(g, 16, 17); Assert.AreEqual(0, Ops(Step1(g), "power").Count);
        }
        // The next resolve step of the cascade in play.
        static List<GameEvent> Step2(Game g) { g.res.T = 0; return Step1(g); }

        [Test]
        public void DittoLandsTheBiggestMatchOfTheMoveAgain()
        {
            Give("Quill Marrow"); var picks = new[] { 2, 2, 2, 2, 3 };
            // On his own match: that one, again.
            var g = New(picks: picks); Set(g, ColumnOf(4), (4, 11)); Rules.SwapGems(g, 16, 17); var ev = Step1(g); var p = Ops(ev, "power").Single();
            Assert.AreEqual("ditto", p.Str("key")); Assert.AreEqual(4, p.Int("c")); var hit = ev.Single(e => e.T == "bosshit" && e.Bool("big")); Assert.AreEqual(JsMath.Round(Data.DittoMul * g.team[4].Atk), hit.Num("d"), 1e-9);
            // A match of four came first in this move, then his own small one: the four lands again, in its own colour. A new move forgets it.
            foreach (bool later in new[] { false, true })
            {
                g = New(picks: picks); Set(g, new[] { "01234", "23401", "40123", "12041", "00301" }); Rules.SwapGems(g, PlayA, PlayB); Step1(g); if (later) { g.made++; g.turn++; }
                string[] rows = ColumnOf(4); for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.prime[j] = false; } g.gems[16] = 4; g.gems[17] = 0; g.hpc[11] = 4; g.hpq.Remove(4);
                ev = Step2(g); p = Ops(ev, "power").Single(); hit = ev.Single(e => e.T == "bosshit" && e.Bool("big")); Assert.AreEqual(later ? 4 : 0, p.Int("by")); Assert.AreEqual(later ? 4 : 0, hit.Int("slot"));
                if (!later) Assert.AreEqual(JsMath.Round(Data.DittoMul * 2 * g.team[0].Atk), hit.Num("d"), 1e-9);
            }
        }

        // ---- side by side ----

        // Vessa is the on-match hero here; Free picks may seat her twice.
        static readonly TeamPick V = TeamPick.Pair(0, 1), Oska = TeamPick.Pair(1, 2), Lio = TeamPick.Pair(2, 2), Garro = TeamPick.Pair(3, 2), Ione = TeamPick.Pair(4, 2);
        static double Charge(Game g, int s) => g.team[s].Charge;

        [Test]
        public void APassiveNeighbourStaysAndBothAreCharged()
        {
            // Vessa at 20 is matched; Oska (no power) sits above her at 15.
            var g = With(0, 1); Set(g, Still, (0, 20), (1, 15)); foreach (var h in g.team) h.Charge = 0;
            Assert.IsTrue(Rules.HeroTouching(g, 20, 15)); Assert.IsFalse(Rules.HeroTouching(g, 20, 16));
            Rules.SwapGems(g, PlayA, PlayB); var ev = Step1(g);
            Assert.AreEqual(1, Ops(ev, "clear").Count); Assert.AreEqual(1, Rules.HeroAt(g, 15)); Assert.AreEqual(Data.PieceTeamCharge, Charge(g, 1), 1e-9);
            Assert.AreEqual(1 + Data.PieceTeamCharge, Charge(g, 0), 1e-9, "the match pays 1, the group 1 more");
            var t = Ops(ev, "team").Single(); CollectionAssert.AreEqual(new[] { 20, 15 }, t.Ints("cells")); CollectionAssert.AreEqual(new[] { 0, 1 }, t.Ints("slots"));
            Assert.AreEqual(2, t.Int("n")); Assert.IsFalse(t.Bool("joint")); Assert.Less(ev.IndexOf(t), ev.FindIndex(e => e.T == "fall"));
        }

        [Test]
        public void AnOnMatchNeighbourGoesOffTooAndThreeLandAJointHit()
        {
            // Vessa at 20 is matched. The other Vessa at 15 touches her and goes off. Oska at 16 touches only the second one.
            var g = NewTeam("heropieces", new[] { V, Oska, V, Garro, Ione }); Set(g, new[] { "01234", "23401", "40123", "01040", "00312" }, (0, 20), (2, 15), (1, 16), (3, 3), (4, 4));
            foreach (var h in g.team) h.Charge = 0; double atk = g.team.Take(3).Sum(h => h.Atk);
            Rules.SwapGems(g, PlayA, PlayB); var ev = Step1(g);
            CollectionAssert.AreEqual(new[] { 15, 20 }, Ops(ev, "clear").Select(e => e.Int("j"))); Assert.AreEqual(1, Ops(ev, "power").Count(e => e.Str("key") == "anvil"), "one Anvil per boss attack, two Vessas or not");
            Assert.AreEqual(0, g.sg[15]); Assert.AreEqual(1, g.sg[20], "the one blast fell into the empty cell under it");
            var t = Ops(ev, "team").Single(); Assert.AreEqual(3, t.Int("n")); Assert.IsTrue(t.Bool("joint")); CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, t.Ints("slots"));
            Assert.AreEqual(atk, ev.Single(e => e.T == "bosshit" && e.Bool("big")).Num("d"), 1, "the joint hit is the summed attack");
            Assert.IsTrue(g.hpc.Contains(1), "the piece without an on-match power stays"); Assert.AreEqual(Data.PieceTeamCharge, Charge(g, 1), 1e-9); Assert.AreEqual(0, Charge(g, 3), 1e-9);
            Assert.AreEqual(1, g.hpJoints); Assert.AreEqual(1, g.hpTeams);
        }

        // A hero piece under a special that still waits its turn counts in a group but is not cleared before its own blast.
        [Test]
        public void AWaitingSpecialIsNotClearedByTheGroup()
        {
            var g = NewTeam("heropieces,fusion", new[] { V, Oska, V, Garro, Ione }); Set(g, new[] { "01234", "23401", "40123", "01040", "00312" }, (0, 20), (2, 15));
            g.sg[15] = 1; g.prime[15] = true; g.sg[4] = 2; g.prime[4] = true;   // the prism in cell 4 goes off first
            Rules.SwapGems(g, PlayA, PlayB); var ev = Step1(g);
            CollectionAssert.AreEqual(new[] { 0 }, Ops(ev, "clear").Select(e => e.Int("slot"))); Assert.AreEqual(2, Ops(ev, "team").Single().Int("n"));
            int j = Rules.HeroCell(g, 2); Assert.GreaterOrEqual(j, 0); Assert.IsTrue(g.prime[j]); Assert.AreEqual(1, g.sg[j]);
            for (int i = 0; i < 4000 && g.res != null; i++) ev.AddRange(Step1(g));
            Assert.AreEqual(1, Ops(ev, "clear").Count(e => e.Int("slot") == 2), "it goes once, with its own blast");
        }

        [Test]
        public void AFallenHeroNeitherLinksNorCounts()
        {
            var g = With(0, 1); Set(g, Still, (0, 20), (1, 15)); g.team[1].Hp = 0; Rules.SwapGems(g, PlayA, PlayB); Assert.AreEqual(0, Ops(Step1(g), "team").Count);
            g = With(0, 1); Set(g, Still, (0, 20), (1, 15)); g.team[0].Hp = 0; Rules.SwapGems(g, PlayA, PlayB); Assert.AreEqual(0, Ops(Step1(g), "team").Count);
        }

        // Lay a line of colour 0 in cells 20 to 22 with these pieces, and resolve it as one more step of the same move.
        static List<GameEvent> SameMove(Game g, params (int slot, int cell)[] at)
        {
            string[] rows = { "01234", "23401", "40123", "12340", "00012" };
            for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.prime[j] = false; g.hpc[j] = -1; }
            foreach (var (slot, cell) in at) g.hpc[cell] = slot;
            g.hpq.Clear(); for (int s = 0; s < 5; s++) if (Rules.HeroCell(g, s) < 0) g.hpq.Add(s);
            g.res.T = 0; return Step1(g);
        }

        [Test]
        public void ChargeIsOncePerHeroPerMoveAndTheJointHitOncePerMove()
        {
            var g = NewTeam("heropieces", new[] { V, V, Lio, Oska, Ione }); Set(g, Still, (0, 20), (3, 15)); foreach (var h in g.team) h.Charge = 0;
            Rules.SwapGems(g, PlayA, PlayB); Assert.AreEqual(2, Ops(Step1(g), "team").Single().Int("n")); double c = Charge(g, 3); Assert.AreEqual(Data.PieceTeamCharge, c, 1e-9);
            Assert.AreEqual(0, Ops(SameMove(g, (0, 20), (3, 15)), "team").Count, "the same pair again in this move"); Assert.AreEqual(c, Charge(g, 3), 1e-9);
            var t = Ops(SameMove(g, (0, 20), (3, 15), (1, 21), (2, 16)), "team").Single(); Assert.AreEqual(4, t.Int("n")); Assert.IsTrue(t.Bool("joint"));
            Assert.AreEqual(c, Charge(g, 3), 1e-9, "paid before"); Assert.AreEqual(Data.PieceTeamCharge, Charge(g, 2), 1e-9, "new in the group");
            var again = SameMove(g, (0, 20), (3, 15), (1, 21), (2, 16)); Assert.AreEqual(0, Ops(again, "team").Count); Assert.AreEqual(0, again.Count(e => e.T == "bosshit" && e.Bool("big")), "one joint hit a move");
            Assert.AreEqual(1, g.hpJoints);
            g.made++; g.turn++; Assert.IsTrue(Ops(SameMove(g, (0, 20), (3, 15), (1, 21), (2, 16)), "team").Single().Bool("joint"), "the next move pays again");
        }

        [Test]
        public void SwapCreditPaysTheGroupOnlyWhenTheSwapStartedIt()
        {
            var g = With(0, 1, lab: "heropieces,swapcredit"); Set(g, Still, (0, 20), (1, 15)); foreach (var h in g.team) h.Charge = 0;
            Rules.SwapGems(g, PlayA, PlayB); Step1(g); Assert.AreEqual(Data.PieceTeamCharge, Charge(g, 1), 1e-9);
            g.made++; g.turn++; SameMove(g, (0, 20), (1, 15)); Assert.AreEqual(Data.PieceTeamCharge, Charge(g, 1), 1e-9, "a later cascade step does not pay");
        }

        [Test]
        public void MothSetsOffTheNearestBlastAfterTheFall()
        {
            // Wren at 11 is matched in a column (6, 11, 16). Blasts far and near: the near one goes, and only that one.
            Game G(params int[] blasts) { var x = New(picks: new[] { 2, 2, 2, 2, 1 }); x.team[4].Power = Data.PieceOption("Wren Gloamweaver", "moth"); Set(x, ColumnOf(4), (4, 11)); foreach (int b in blasts) x.sg[b] = 1; Rules.SwapGems(x, 16, 17); return x; }
            var g = G(13, 24); var ev = Step1(g); var p = Ops(ev, "power").Single();
            Assert.AreEqual("moth", p.Str("key")); Assert.AreEqual(11, p.Int("j")); Assert.AreEqual(4, p.Int("slot")); Assert.AreEqual(13, p.Int("to"));
            Assert.Greater(ev.IndexOf(p), ev.FindIndex(e => e.T == "fall"), "it flies after the fall");
            Assert.IsTrue(g.prime[13]); Assert.IsFalse(g.prime[24]); Assert.AreEqual(0, ev.Count(e => e.T == "blast"), "it goes off on the next step");
            Assert.AreEqual(13, Step2(g).Single(e => e.T == "blast").Int("at"));
            // The blast above her falls three rows first, and the moth finds it where it lands.
            g = G(1); p = Ops(Step1(g), "power").Single(); Assert.AreEqual(1, g.sg[p.Int("to")]); Assert.Greater(p.Int("to"), 5);
            // One already waiting to go off is skipped for the next nearest.
            g = G(13, 24); g.prime[13] = true; g.sg[23] = 1; g.prime[23] = true; ev = Step1(g); Assert.AreEqual(24, Ops(ev, "power").Single().Int("to"));
            // Nothing to light: no blast, only a prism, or only a shelled blast. It misses and nothing is set off.
            g = G(); Assert.IsFalse(Ops(Step1(g), "power").Single().Has("to")); Assert.IsFalse(g.prime.Any(x => x));
            g = G(); g.sg[13] = 2; Assert.IsFalse(Ops(Step1(g), "power").Single().Has("to")); Assert.IsFalse(g.prime.Any(x => x));
            g = G(13); g.piece[13] = new Piece { K = "shell", N = 9 }; Assert.IsFalse(Ops(Step1(g), "power").Single().Has("to"));
            g = G(13); g.team[4].Hp = 0; Assert.AreEqual(0, Ops(Step1(g), "power").Count, "a downed Wren sends no moth");
        }

        // Thread is off the roster since Moth; the rules still know it, so this gives it back to Wren for the test.
        [Test]
        public void ThreadMakesHerWholeRowSideBySide()
        {
            Data.PiecePowers["Wren Gloamweaver"] = Data.ThreadPower;
            // Bottom row after the swap: Vessa at 20 in the match, Wren at 24 and Garro at 23 well away from her.
            Game G() { var x = New(picks: new[] { 1, 2, 2, 2, 1 }); Set(x, new[] { "01234", "23401", "40123", "12040", "00334" }, (0, 20), (3, 23), (4, 24), (1, 1), (2, 2)); foreach (var h in x.team) h.Charge = 0; return x; }
            var g = G(); Assert.IsTrue(Rules.HeroTouching(g, 20, 23)); Assert.IsTrue(Rules.HeroTouching(g, 20, 24)); Assert.IsFalse(Rules.HeroTouching(g, 1, 20));
            CollectionAssert.AreEquivalent(new[] { 20, 23 }, Rules.PieceAuraCells(g, 4));
            Rules.SwapGems(g, PlayA, PlayB); var ev = Step1(g);
            var t = Ops(ev, "team").Single(); CollectionAssert.AreEquivalent(new[] { 0, 3, 4 }, t.Ints("slots")); Assert.IsTrue(t.Bool("joint"));
            var p = Ops(ev, "power").Single(e => e.Str("key") == "thread"); Assert.AreEqual(24, p.Int("j")); Assert.AreEqual(4, p.Int("slot"));
            Assert.AreEqual(4, Rules.HeroAt(g, 24), "Wren stays"); Assert.AreEqual(1, Ops(ev, "clear").Count);
            g = G(); g.ice[24] = 2; Assert.IsFalse(Rules.HeroTouching(g, 20, 23)); Rules.SwapGems(g, PlayA, PlayB); Assert.AreEqual(0, Ops(Step1(g), "team").Count, "a frozen Wren ties nothing");
            g = G(); g.team[4].Hp = 0; Rules.SwapGems(g, PlayA, PlayB); Assert.AreEqual(0, Ops(Step1(g), "team").Count);
        }

        // ---- the boss, the shuffle, swap places, converts ----

        [Test]
        public void BossPiecesAndConvertsSkipHeroCells()
        {
            // The fuzz checks boss pieces on every step. Here: Lio's Overgrowth and Quill's Stash leave hero cells alone.
            var g = New(picks: new[] { 2, 2, 2, 2, 3 }); Set(g, Still, (0, 0), (4, 4));
            // Lio now feeds (15 Dec abilities); this test is about convert, so pin him to his old-set ability.
            { var lio = g.team[2]; var oe = Heroes.Presentation.AbilitySets.OldOf(lio.Name); lio.Sp = oe.sp.Clone(); lio.Need = oe.need; }
            g.cine = new Cine { C = 2, Slot = 2, T = Data.Cine, Id = ++g.cineN };
            for (int i = 0; i < 80 && !g.cine.Hit; i++) Rules.Step(g, 1.0 / 60);
            var sp = g.ev.Single(e => e.T == "special"); Assert.AreEqual("convert", sp.Str("kind"));
            Assert.AreEqual(0, sp.Int("from")); Assert.Greater(sp.Ints("cells").Count, 0); CollectionAssert.DoesNotContain(sp.Ints("cells"), 0); Assert.AreEqual(0, g.gems[0]);
            Settle(g);
            for (int seed = 1; seed < 20; seed++)
            {
                g = New(picks: new[] { 2, 2, 2, 2, 3 }, seed: seed); Set(g, Still, (4, 4));
                g.cine = new Cine { C = 4, Slot = 4, T = Data.Cine, Id = ++g.cineN };
                for (int i = 0; i < 80 && !g.cine.Hit; i++) Rules.Step(g, 1.0 / 60);
                Assert.AreNotEqual(4, g.ev.Single(e => e.T == "special").Int("cell")); Assert.AreEqual(4, Rules.HeroAt(g, 4));
                Settle(g); g.stash = 4; Assert.IsFalse(Rules.PlaceStash(g, Rules.HeroCell(g, 4) >= 0 ? Rules.HeroCell(g, 4) : 99), "the stash gem cannot land on a hero cell");
            }
        }

        // Cast slot's ability at once and return its special event.
        static GameEvent Cast(Game g, int slot)
        {
            g.cine = new Cine { C = g.team[slot].C, Slot = slot, T = Data.Cine, Id = ++g.cineN };
            for (int i = 0; i < 80 && !g.cine.Hit; i++) Rules.Step(g, 1.0 / 60);
            return g.ev.Single(e => e.T == "special");
        }

        [Test]
        public void FedOvergrowthLeavesHeroPiecesTheirColour()
        {
            // Lio feeds the strongest ally from the most common colour; here that is Ember, and Pyra's own piece is one of them.
            var g = New(picks: new[] { 0, 0, 2, 0, 0 }); Set(g, Still, (0, 0), (4, 4));
            foreach (var h in g.team) h.Atk = h.Slot == 4 ? 99 : 10;
            g.team[2].Sp = g.team[2].Sp.Clone(); g.team[2].Sp.Kind = "feed";   // Lio blooms by default since the ramp round
            var sp = Cast(g, 2); Assert.AreEqual("feed", sp.Str("kind")); Assert.AreEqual(0, sp.Int("from"), "test board: Ember should be the colour fed");
            Assert.Greater(sp.Ints("cells").Count, 0); CollectionAssert.DoesNotContain(sp.Ints("cells"), 0); Assert.AreEqual(0, g.gems[0]); Check(g);
        }

        [Test]
        public void TemperedBlastsNeverLandOnAHeroPiece()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var g = New(picks: new[] { 0, 0, 0, 2, 0 }, seed: seed); Set(g, Still, (3, 3));
                var sp = Cast(g, 3); Assert.AreEqual("temper", sp.Str("kind")); Assert.Greater(sp.Ints("cells").Count, 0);
                CollectionAssert.DoesNotContain(sp.Ints("cells"), 3); Assert.AreEqual(0, g.sg[3]);
            }
        }

        [Test]
        public void ShatterAndWashClearHeroPiecesLikeABlast()
        {
            // The default team. Wren shatters the most common colour (Ember here, with Vessa's piece in it); Mirel washes the
            // bottom rows, where Vessa's piece sits in cell 20.
            foreach (var (slot, kind, cell) in new[] { (4, "shatter", 0), (1, "wash", 20) })
            {
                var g = New(); { var own = g.team[slot].Sp.Clone(); own.Kind = kind; own.Pow = 2; own.Hit = 4; g.team[slot].Sp = own; } Set(g, Still, (0, cell));   // pinned: wash and shatter are no hero's default any more
                var sp = Cast(g, slot); Assert.AreEqual(kind, sp.Str("kind")); CollectionAssert.Contains(sp.Ints("cells"), cell, kind + ": test board");
                var ev = Settle(g); var c = Ops(ev, "clear"); Assert.Greater(c.Count, 0, kind); Assert.AreEqual(0, c[0].Int("slot")); Assert.AreEqual(cell, c[0].Int("j"));
                Assert.IsTrue(Rules.HeroCell(g, 0) >= 0 || g.hpq.Contains(0), kind + ": the piece is on the board or waiting"); Check(g);
            }
        }

        [Test]
        public void ShuffleKeepsHeroCells()
        {
            // No play on this board: the next rest shuffles.
            for (int seed = 1; seed <= 25; seed++)
            {
                var g = New(seed: seed); Set(g, new[] { "01234", "23401", "40123", "12340", "34012" }, (0, 0), (1, 12), (2, 24), (3, 20), (4, 4));
                Assert.AreEqual(0, Rules.CountPlays(g));
                g.res = new Res { T = 0 }; var ev = Settle(g);
                Assert.AreEqual(1, ev.Count(e => e.T == "shuffle"));
                CollectionAssert.AreEqual(new[] { 0, 12, 24, 20, 4 }, Enumerable.Range(0, 5).Select(s => Rules.HeroCell(g, s)));
                Assert.IsTrue(Rules.HasMove(g));
            }
        }

        [TestCase("heropieces")]
        [TestCase("heropieces,shapes")]
        public void FiveHeroesOfOneColourStartShuffleAndComeBack(string lab)
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                int c = seed % 5; var t = new TeamPick[5]; for (int i = 0; i < 5; i++) t[i] = TeamPick.Pair(c, 2);
                var g = NewTeam(lab, t, seed); Check(g);
                // Break the board so it has no play, then let the rules shuffle round the five faces.
                int tries = 0; var r = new Rng(seed);
                do { for (int j = 0; j < 25; j++) if (Rules.HeroAt(g, j) < 0) g.gems[j] = (int)(r.Next() * 5); } while ((Rules.FindGroups(g).Count > 0 || Rules.HasMove(g)) && ++tries < 4000);
                if (tries < 4000) { g.res = new Res { T = 0 }; Assert.AreEqual(1, Settle(g).Count(e => e.T == "shuffle")); }
                // Every piece off the board at once: they all find a way back within a few rests.
                for (int j = 0; j < 25; j++) if (g.hpc[j] >= 0) { g.hpq.Add(g.hpc[j]); g.hpc[j] = -1; }
                for (int i = 0; i < 6 && g.hpq.Count > 0; i++) { g.res = new Res { T = 0 }; Settle(g); }
                foreach (int s in g.hpq) Assert.Greater(g.hpIn[s], 0, "a piece with no gem to take over is on its way down");
            }
        }

        [Test]
        public void SwapPlacesKeepsEachPieceWithItsHero()
        {
            var g = New("heropieces,swapplaces"); Set(g, Still, (0, 20), (3, 3)); string a = g.team[0].Name;   // slots 1, 2 and 4 are queued
            Assert.IsTrue(Rules.SwapPlaces(g, 0, 1)); Check(g);
            Assert.AreEqual(a, g.team[1].Name); Assert.AreEqual(1, Rules.HeroAt(g, 20)); CollectionAssert.AreEqual(new[] { 0, 2, 4 }, g.hpq);
        }

        // ---- the bot ----

        [TestCase(-1, true)] [TestCase(-1, false)] [TestCase(0, true)] [TestCase(0, false)] [TestCase(1, true)] [TestCase(1, false)]
        [TestCase(2, true)] [TestCase(2, false)] [TestCase(3, true)] [TestCase(3, false)]
        public void BotFightsEndWithoutALock(int boss, bool careful)
        {
            AllPowers();
            foreach (var lab in new[] { Full + ",freepick", Full.Replace("hpstart,", "") + ",freepick" })
            foreach (var picks in new[] { new[] { 1, 1, 1, 1, 1 }, new[] { 0, 0, 0, 0, 0 }, new[] { 2, 2, 2, 2, 2 }, new[] { 2, 2, 2, 3, 3 } })
                for (int s = 1; s <= 3; s++)
                {
                    var bot = new HeroesBot { Lab = Lab.Parse(lab), Boss = boss < 0 ? (int?)null : boss, Log = m => Assert.Fail(m) }; int steps = 0;
                    bot.AfterStep = g => { if (g.ev.Count > 0) Assert.AreEqual(0, Ops(g.ev, "step").Count, "the bot never swaps without a match"); steps++; };
                    var r = bot.Run(s * 7919, picks.Select((p, c) => TeamPick.Pair(c, p)).ToArray(), careful);
                    Assert.AreEqual(0, bot.Locks); Assert.IsFalse(r.outOfTime); Assert.IsTrue(r.game.over); Assert.Less(r.chain, 30); Check(r.game, false);
                }
        }

        // ---- fuzz: any legal input, every hero, everything on ----

        static List<(int a, int b)> Inputs(Game g)
        {
            var o = new List<(int, int)>();
            for (int j = 0; j < 25; j++) foreach (int b in new[] { j + 1, j + 5 })
                { if (b > 24 || (b == j + 1 && b % 5 == 0) || Rules.FixedCell(g, j) || Rules.FixedCell(g, b)) continue; o.Add((j, b)); }
            return o;
        }

        [Test]
        public void FuzzHoldsTheRules()
        {
            AllPowers(); var used = new HashSet<string>(); int longest = 0, clears = 0;
            for (int seed = 1; seed <= 300; seed++)
            {
                var r = new Rng(seed * 31); int N(int n) => (int)(r.Next() * n);
                bool free = seed % 4 == 0; var t = new TeamPick[5];
                for (int i = 0; i < 5; i++) { int c = free ? N(5) : i; t[i] = TeamPick.Pair(c, N(Data.Heroes[c].Length)); }
                string lab = Full + (seed % 3 == 0 ? ",swapplaces,revive,wants" : "") + (seed % 5 == 0 ? ",shapes,preview" : "") + (seed % 7 == 0 ? ",boosts,swapcredit" : "");
                var g = NewTeam(lab, t, seed, seed % 5 == 4 ? (int?)null : seed % 5, seed % 11 == 0 ? new[] { "bench" } : null); Check(g);
                foreach (var h in g.team) if (Data.PiecePowerOf(h.Name) != null) used.Add(h.Name);
                g.boss.Hp = Math.Min(g.boss.Hp, 3000);
                bool still = true;
                for (int it = 0, moves = 0; it < 20000 && moves < 25 && !g.over; it++)
                {
                    if (g.offer != null) { Rules.PickBoost(g, 0); continue; }
                    Rules.Step(g, 1.0 / 60);
                    // Boss pieces can leave a line standing at rest: EnsurePlay or the next boss lifts a shell that split it.
                    if (g.res != null) still = true; else if (g.ev.Any(e => e.T == "nextboss" || (e.T == "piece" && e.Str("op") == "free"))) still = false;
                    Check(g, still);
                    clears += Ops(g.ev, "clear").Count; g.ev.Clear();
                    if (!Rules.CanSwap(g)) continue;
                    if (g.lab.swapplaces && N(6) == 0 && Rules.SwapPlaces(g, N(4), 0)) { Check(g, still); moves++; continue; }
                    var inputs = Inputs(g); bool did = false;
                    for (int k = 0; k < 400 && inputs.Count > 0 && !did; k++) { int at = N(inputs.Count); did = Rules.SwapGems(g, inputs[at].a, inputs[at].b); if (!did) inputs.RemoveAt(at); }
                    Assert.IsTrue(did, "seed " + seed + ": no legal swap on a board at rest"); Check(g); moves++;
                }
                longest = Math.Max(longest, g.maxChain);
            }
            Assert.AreEqual(Data.PiecePowers.Count, used.Count, "every hero with a power took part"); Assert.Greater(clears, 500);
            Assert.Less(longest, 30, "cascades end");
        }

        // ---- late pieces (the default since 15 Dec) and the piece charge variant (docs/variants-15dec.md) ----

        [Test]
        public void APieceArrivesAfterItsHerosFirstCast()
        {
            Assert.IsFalse(new Lab().hpstart, "late is the default"); Assert.IsTrue(Data.LabSwitches.Any(s => s.Key == "hpstart"));
            var off = Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Lab = Lab.Parse("hpstart"), Mode = "moves" });
            Assert.IsNull(off.hpc, "without Hero pieces the switch does nothing");
            // At the start no piece is on the board; all five wait in the queue.
            var g = New("heropieces,late"); Check(g);
            Assert.AreEqual(0, g.hpc.Count(s => s >= 0)); CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, g.hpq);
            for (int s = 0; s < 5; s++) Assert.IsTrue(Rules.HeroPieceHeld(g, s));
            // A move settles and nobody has cast: nothing comes.
            Set(g, Still); Assert.IsTrue(Rules.SwapGems(g, PlayA, PlayB)); var ev = Settle(g);
            Assert.AreEqual(0, Ops(ev, "back").Count); Assert.AreEqual(5, g.hpq.Count); Assert.AreEqual(0, g.hpWaits, "held pieces are not counted as waiting");
            // Lio casts (pinned to a plain hit, so the board stays put); at the next rest his piece takes over a Grove gem.
            g = New("heropieces,late"); Set(g, Still); g.team[2].Sp = g.team[2].Sp.Clone(); g.team[2].Sp.Kind = "nuke";
            Cast(g, 2); Settle(g); Assert.IsFalse(Rules.HeroPieceHeld(g, 2)); Assert.AreEqual(-1, Rules.HeroCell(g, 2), "it comes at a rest, not at the cast");
            Assert.IsTrue(Rules.SwapGems(g, PlayA, PlayB)); ev = Settle(g);
            var back = Ops(ev, "back").Single(); Assert.AreEqual(2, back.Int("slot")); Assert.IsFalse(back.Bool("fall"));
            Assert.AreEqual(back.Int("j"), Rules.HeroCell(g, 2)); CollectionAssert.AreEqual(new[] { 0, 1, 3, 4 }, g.hpq);
            // With the switch on the same hero starts on the board.
            Assert.GreaterOrEqual(Rules.HeroCell(New(), 2), 0);
        }

        [Test]
        public void WithThePieceChargeSwitchOnlyAMatchThroughTheHerosOwnPieceFillsItsBar()
        {
            Assert.IsFalse(new Lab().hpcharge, "off by default"); Assert.IsTrue(Data.LabSwitches.Any(s => s.Key == "hpcharge"));
            // The play lines up Ember in 20, 21, 22. Brann's piece is far away (cell 0): plain Ember gems charge nothing.
            var g = New("heropieces,hpcharge"); Set(g, Still, (0, 0)); foreach (var h in g.team) h.Charge = 0;
            Rules.SwapGems(g, PlayA, PlayB); Step1(g); Assert.AreEqual(0, Charge(g, 0), 1e-12, "a match without his piece");
            // His piece is one of the three: a fifth of his bar, whatever its size.
            g = New("heropieces,hpcharge"); Set(g, Still, (0, 20)); foreach (var h in g.team) h.Charge = 0;
            Rules.SwapGems(g, PlayA, PlayB); Step1(g); Assert.AreEqual(g.team[0].Need * Data.PieceMatchCharge, Charge(g, 0), 1e-12);
            Assert.AreEqual(0.2, Data.PieceMatchCharge, "five piece matches fill a bar");
            // A blast taking Ember gems charges nothing either; with the switch off it does.
            foreach (bool on in new[] { true, false })
            {
                g = New(on ? "heropieces,hpcharge" : "heropieces"); Set(g, Still, (0, 0)); foreach (var h in g.team) h.Charge = 0;
                g.gems[20] = g.gems[21] = g.gems[22] = 1; g.sg[21] = 1; g.gems[1] = 0; g.gems[6] = 0;   // a Tide blast match takes column 1 with two Ember gems
                g.res = new Res { T = 0, Chain = 0 }; Step1(g);
                if (on) Assert.AreEqual(0, Charge(g, 0), 1e-12); else Assert.Greater(Charge(g, 0), 0);
            }
            // Side by side still pays: Brann at 20 is matched, Oska sits above him.
            g = New("heropieces,hpcharge"); Set(g, Still, (0, 20), (1, 15)); foreach (var h in g.team) h.Charge = 0;
            Rules.SwapGems(g, PlayA, PlayB); Step1(g);
            Assert.AreEqual(Data.PieceTeamCharge, Charge(g, 1), 1e-12); Assert.AreEqual(g.team[0].Need * Data.PieceMatchCharge + Data.PieceTeamCharge, Charge(g, 0), 1e-12);
            // While pieces arrive late, a hero whose piece has not arrived charges from plain gems, or nobody could ever cast.
            g = New("heropieces,hpcharge,late"); Set(g, Still); foreach (var h in g.team) h.Charge = 0;
            Rules.SwapGems(g, PlayA, PlayB); Step1(g); Assert.AreEqual(1, Charge(g, 0), 1e-12, "no piece yet: a plain 3-match adds 1");
            g.team[0].Fires = 1; g.team[0].Charge = 0; g.gems[5] = g.gems[6] = g.gems[7] = 0; g.res = new Res { T = 0, Chain = 0 }; Step1(g);
            Assert.AreEqual(0, Charge(g, 0), 1e-12, "after his first cast only his piece charges him");
        }

        // The owner, 18 Dec: a colour ban stops that colour falling, hero pieces too. A banned hero's piece waits where its
        // count stands and comes once the ban lifts.
        [Test]
        public void ABannedColoursPieceWaitsForTheBanToLift()
        {
            var g = New(); var due = typeof(Rules).GetMethod("PieceDue", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            int s = 4, other = 1; g.hpq.Clear(); g.hpq.Add(s); g.hpq.Add(other); g.hpIn[s] = 1; g.hpIn[other] = 3;
            g.ban = new Ban { C = g.team[s].C, Left = 2 };
            Assert.AreEqual(-1, (int)due.Invoke(null, new object[] { g }), "a banned colour's piece fell in");
            Assert.AreEqual(1, g.hpIn[s], "its count holds while the ban lasts");
            Assert.AreEqual(2, g.hpIn[other], "other pieces count on");
            g.ban = null;
            Assert.AreEqual(s, (int)due.Invoke(null, new object[] { g }), "the piece comes once the ban lifts");
        }
    }
}
