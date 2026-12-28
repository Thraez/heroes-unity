// The seven abilities of 16 Dec (docs/hero-swaps-brief.md): two piece powers (afterimage, dive) and five main abilities
// (castnet, wall, kiln, longshot, reread). They are Lab choices, so each test hands them over as the Lab does.
using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    public class Abilities3Tests
    {
        // Vessa, Pell, Thorne, Sola, Quill: every new main ability but Lio's. Pick 2 of Grove is Lio.
        static readonly int[] Team = { 1, 0, 1, 1, 3 };

        static Game New(int[] picks = null, string lab = "tapfire", params PiecePick[] pieces)
        {
            var p = picks ?? Team; var t = new TeamPick[5]; for (int i = 0; i < 5; i++) t[i] = TeamPick.Pair(i, p[i]);
            var l = Lab.Parse(lab); l.freepick = true;
            return Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Team = t, Mode = "moves", Lab = l, Contracts = new string[0], Abilities = AbilitySets.Batch3.Select(e => new AbilityPick { Hero = e.hero, Sp = e.sp.Clone(), Need = e.need }).ToArray(), Pieces = pieces });
        }

        // No match; swapping 17 and 22 lines up colour 0 in cells 20, 21 and 22.
        static readonly string[] Still = { "01234", "23401", "40123", "12040", "00312" };
        const int PlayA = 17, PlayB = 22;

        static void Set(Game g, string[] rows, params (int slot, int cell)[] at)
        {
            g.ev.Clear(); g.boss.Timer = 999; g.boss.Hp = g.boss.Max = 1e7; g.boss.BrkMax = 1e9;
            for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; if (g.hpc != null) g.hpc[j] = -1; }
            foreach (var h in g.team) { h.Charge = 0; h.Queued = false; } g.queue.Clear();
            if (g.hpc != null)
            {
                g.hpq.Clear(); foreach (var (slot, cell) in at) { Assert.AreEqual(g.team[slot].C, g.gems[cell], "wrong colour at " + cell); g.hpc[cell] = slot; }
                foreach (var h in g.team) if (Rules.HeroCell(g, h.Slot) < 0) { g.hpq.Add(h.Slot); g.hpIn[h.Slot] = 99; }
            }
            Assert.AreEqual(0, Rules.FindGroups(g).Count, "the test board starts with a match");
        }
        static List<GameEvent> Step(Game g) { g.ev.Clear(); Rules.Step(g, 1 / 60.0); return g.ev.ToList(); }
        static List<GameEvent> Until(Game g, System.Func<GameEvent, bool> want)
        {
            var o = new List<GameEvent>(); for (int i = 0; i < 3000; i++) { var e = Step(g); o.AddRange(e); if (e.Any(want)) return o; }
            Assert.Fail("the event never came"); return o;
        }
        static List<GameEvent> Settle(Game g)
        {
            var o = new List<GameEvent>(); for (int i = 0; i < 4000 && !g.over && !(Rules.BoardFree(g) && g.pendTick == 0); i++) o.AddRange(Step(g)); return o;
        }
        static GameEvent Cast(Game g, int slot)
        {
            g.team[slot].Charge = g.team[slot].Need; Assert.IsTrue(Rules.FireHero(g, slot), "could not fire slot " + slot);
            return Until(g, e => e.T == "special").First(e => e.T == "special");
        }
        // Any swap that makes a match.
        static void PlayAny(Game g)
        {
            int made = g.made;
            for (int j = 0; j < 25; j++) foreach (int b in new[] { j + 1, j + 5 }) if (b < 25 && Rules.GemAdj(j, b)) { Rules.SwapGems(g, j, b); if (g.made > made) return; }
            Assert.Fail("no move found");
        }
        static List<GameEvent> Powers(IEnumerable<GameEvent> ev) => ev.Where(e => e.T == "hpiece" && e.Str("op") == "power").ToList();
        static PiecePick Pick(string hero, string key) => new PiecePick { Hero = hero, Key = key };

        // ---- the pieces ----

        [Test]
        public void AfterimageBreaksWhatLandsWhereSheWas()
        {
            Game G() => New(new[] { 1, 1, 1, 1, 1 }, "heropieces", Pick("Wren Gloamweaver", "afterimage"));
            var g = G(); Assert.AreEqual("afterimage", Rules.PowerOf(g.team[4]).Key);
            // 4s at 6, 11 and, after the swap, 16; a blast far from them lands nowhere near
            Set(g, new[] { "01230", "14302", "34020", "10423", "02310" }, (4, 11)); Assert.IsTrue(Rules.SwapGems(g, 16, 17));
            var ev = Step(g); var p = Powers(ev).Single(); Assert.AreEqual("afterimage", p.Str("key"));
            CollectionAssert.AreEquivalent(new[] { 6, 11, 16 }, p.Ints("cells"), "the three spaces of her match");
            Assert.Greater(ev.IndexOf(p), ev.FindIndex(e => e.T == "fall"), "after the fall");
            ev = Until(g, e => e.T == "blast"); CollectionAssert.AreEquivalent(new[] { 6, 11, 16 }, ev.Single(e => e.T == "blast").Ints("cells")); Assert.AreEqual(0, Powers(ev).Count, "she does not set herself off again");

            // specials and hero pieces that land there stay: the blast on top of the column falls into it
            g = G(); Set(g, new[] { "01230", "14302", "34020", "10423", "02310" }, (4, 11)); g.sg[1] = 1; Rules.SwapGems(g, 16, 17);
            p = Powers(Step(g)).Single(); CollectionAssert.AreEquivalent(new[] { 6, 11 }, p.Ints("cells"), "the blast landed in 16");

            // a blast took her: only her own space
            g = G(); Set(g, Still, (4, 7)); g.sg[PlayA] = 1; Rules.SwapGems(g, PlayA, PlayB);
            ev = Step(g); Assert.IsTrue(ev.Any(e => e.T == "blast")); CollectionAssert.AreEqual(new[] { 7 }, Powers(ev).Single().Ints("cells"));
        }

        [Test]
        public void DiveBreaksTwoGemsAfterATwoRowFall()
        {
            Game G() => New(new[] { 1, 2, 1, 1, 1 }, "heropieces", Pick("Oska Deepfang", "dive"));
            // Oska on top of column 1, where three 4s go: he falls three rows to 16, one gem under him and one beside him
            var g = G(); Set(g, new[] { "01230", "14302", "34020", "10423", "02310" }, (1, 1)); Rules.SwapGems(g, 16, 17);
            var p = Powers(Step(g)).Single(); Assert.AreEqual("dive", p.Str("key")); Assert.AreEqual(16, p.Int("j")); Assert.AreEqual(3, p.Int("rows"));
            CollectionAssert.AreEqual(new[] { 21, 15 }, p.Ints("cells"));
            CollectionAssert.AreEquivalent(new[] { 21, 15 }, Until(g, e => e.T == "blast").Single(e => e.T == "blast").Ints("cells"));
            // a gem he breaks goes off like any blast would set it off
            g = G(); Set(g, new[] { "01230", "14302", "34020", "10423", "02310" }, (1, 1)); g.sg[21] = 1; Rules.SwapGems(g, 16, 17); Step(g);
            Assert.AreEqual(2, Until(g, e => e.T == "blast").Count(e => e.T == "blast"), "his break and the blast under him");
            // one row is not enough, and rows add up over the move; once a move
            g = G(); Set(g, Still, (1, 1)); Rules.SwapGems(g, PlayA, PlayB); Assert.AreEqual(0, Powers(Step(g)).Count); Assert.AreEqual(1, g.hpDive[1]);
            for (int seed = 0; seed < 12; seed++) { g = G(); Set(g, new[] { "01230", "14302", "34020", "10423", "02310" }, (1, 1)); g.rnd = new Rng(seed + 1); Rules.SwapGems(g, 16, 17); Assert.AreEqual(1, Powers(Settle(g)).Count(e => e.Str("key") == "dive"), "once a move"); }
        }

        // ---- the main abilities ----

        [Test]
        public void CastNetSinksTheTideAndHealsForTheMatches()
        {
            var g = New(); Set(g, Still); foreach (var h in g.team) h.Hp = h.Max * 0.3; g.sg[1] = 1;   // a blast on a Tide gem goes down with it
            var was = (int[])g.gems.Clone(); var sp = Cast(g, 1); Assert.AreEqual("castnet", sp.Str("kind")); Assert.IsTrue(sp.Bool("sort"));
            for (int c = 0; c < 5; c++)
            {
                var col = Enumerable.Range(0, 5).Select(r => was[r * 5 + c]).ToArray();
                CollectionAssert.AreEqual(col.Where(k => k != 1).Concat(col.Where(k => k == 1)), Enumerable.Range(0, 5).Select(r => g.gems[r * 5 + c]), "column " + c + ": Tide at the bottom, the rest in order");
            }
            Assert.AreEqual(1, g.sg[21], "the blast went with its gem");
            int n = sp.Int("n"); Assert.AreEqual(Rules.FindGroups(g).Count, n); Assert.Greater(n, 0);
            foreach (var h in g.team) Assert.AreEqual(h.Max * (0.3 + 0.12 + 0.03 * n), h.Hp, 1e-6);
            Settle(g); sp = Cast(g, 1); Assert.IsFalse(sp.Bool("sort"), "one sort a move"); Assert.AreEqual(0, sp.Int("n"));
        }

        [Test]
        public void LivingWallShieldsTheHeroOverEachMatchedGem()
        {
            var g = New(); Set(g, Still); Cast(g, 2); Settle(g); Set(g, Still);
            double Wall(int s) => g.team[s].ShSrc.Where(x => x.Key == "wall").Sum(x => x.Val);
            Rules.SwapGems(g, PlayA, PlayB); var ev = Step(g);
            CollectionAssert.AreEqual(new[] { 12, 12, 12, 0, 0 }, Enumerable.Range(0, 5).Select(Wall)); CollectionAssert.AreEqual(new[] { 0, 1, 2 }, ev.First(e => e.T == "ramp").Ints("to"));
            ev = Settle(g); for (int s = 0; s < 5; s++) Assert.LessOrEqual(Wall(s), 36, "36 a hero a move");
            Assert.AreEqual(1, g.ramps.Count); PlayAny(g); Settle(g); Assert.AreEqual(0, g.ramps.Count, "two moves");
            // three in one column is the whole 36, and the fallen get none
            g = New(); Set(g, Still); Cast(g, 2); Settle(g); Set(g, new[] { "01230", "14302", "34020", "10423", "02310" }); Rules.SwapGems(g, 16, 17); Step(g); Assert.AreEqual(36, Wall(1));
        }

        [Test]
        public void KilnPressureGathersThenHitsForTheBlasts()
        {
            var g = New(); Set(g, Still); var v = g.team[0]; double dealt = g.dealt; var sp = Cast(g, 0);
            Assert.AreEqual(dealt, g.dealt, "nothing lands at the cast"); Settle(g); var r = g.ramps.Single();
            v.Charge = v.Need; Assert.IsFalse(Rules.CanFire(g, 0), "her next cast waits"); v.Charge = 0;
            // one blast in the first move
            Set(g, Still); g.sg[20] = 1; Rules.SwapGems(g, PlayA, PlayB); Step(g); Assert.AreEqual(1, r.N);
            Settle(g); GameEvent end = null; List<GameEvent> all = new List<GameEvent>();
            for (int i = 0; i < 2; i++) { Set(g, Still); PlayAny(g); all.AddRange(g.ev); all.AddRange(Settle(g)); }
            end = all.Single(e => e.T == "ramp" && e.Str("op") == "end"); Assert.AreEqual(0, g.ramps.Count); Assert.AreEqual(r.N, end.Int("n")); Assert.LessOrEqual(r.N, 3);
            var hit = all.Skip(all.IndexOf(end)).First(e => e.T == "bosshit"); Assert.AreEqual(JsMath.Round(v.Atk * g.atkMul * (9 + 2 * r.N)), hit.Num("d"), 1);
            // early, when it would finish the boss
            g = New(); Set(g, Still); g.boss.Hp = 5; var ev = new List<GameEvent>(); g.team[0].Charge = g.team[0].Need; Rules.FireHero(g, 0); ev = Until(g, e => e.T == "special");
            Assert.IsTrue(ev.Any(e => e.T == "ramp" && e.Str("op") == "end")); Assert.AreEqual(0, g.ramps.Count);
        }

        [Test]
        public void KilnPressureCastFromAnEmberMatchStartsEmpty()
        {
            // The usual way she casts: a match of three Ember fills her bar. Those three gems must not count as blasts.
            var g = New(lab: ""); Set(g, Still); var v = g.team[0]; Assert.AreEqual(0, v.C, "Vessa is Ember");
            v.Charge = v.Need - 0.001; Rules.SwapGems(g, PlayA, PlayB);
            var sp = Until(g, e => e.T == "special").Last(e => e.T == "special"); Assert.AreEqual(0, sp.Int("slot"));
            Assert.GreaterOrEqual(g.own[0], 3, "the cast came from a match of Ember"); var r = g.ramps.Single();
            Assert.AreEqual(0, r.N, "no blast has gone off yet"); Settle(g); Assert.AreEqual(0, r.N);
            // one blast in the next move raises it to one
            Set(g, Still); g.sg[20] = 1; Rules.SwapGems(g, PlayA, PlayB); Step(g); Assert.AreEqual(1, r.N);
        }

        [Test]
        public void KilnPressureHoldsItsNextCastWithoutTapToFire()
        {
            var g = New(lab: ""); Set(g, Still); var v = g.team[0]; v.Queued = true; g.queue.Add(0); Until(g, e => e.T == "special"); Settle(g);
            Assert.AreEqual(1, g.ramps.Count); v.Charge = v.Need - 0.01; Set(g, Still); v.Charge = v.Need - 0.01;
            g.sg[20] = 2; g.gems[20] = 0; PlayAny(g); Step(g); Assert.IsFalse(v.Queued); Assert.IsFalse(g.queue.Contains(0)); Assert.LessOrEqual(v.Charge, v.Need);
        }

        [Test]
        public void LongshotGrowsTheMatchesThePlayerMakes()
        {
            var g = New(new[] { 1, 0, 2, 1, 3 }); Set(g, Still); Cast(g, 2); Settle(g); Assert.AreEqual(2, g.team[2].Shots);
            Set(g, Still); Rules.SwapGems(g, PlayA, PlayB); var ev = Step(g); var e1 = ev.Single(e => e.T == "longshot");
            Assert.AreEqual(23, e1.Int("cell")); Assert.AreEqual(4, e1.Int("n")); Assert.AreEqual(1, g.sg.Count(x => x == 1), "three became four, which leaves a blast"); Assert.AreEqual(1, g.team[2].Shots);
            ev = Settle(g); Assert.AreEqual(0, ev.Count(e => e.T == "longshot"), "falling matches do not use a shot"); Assert.AreEqual(1, g.team[2].Shots);
            // four become five: a prism
            Set(g, new[] { "01234", "23401", "40123", "12040", "00302" }); Rules.SwapGems(g, PlayA, PlayB); ev = Step(g);
            Assert.AreEqual(5, ev.Single(e => e.T == "longshot").Int("n")); Assert.AreEqual(1, g.sg.Count(x => x == 2)); Assert.AreEqual(0, g.team[2].Shots);
            // a special at the only open end stays, and the shot waits
            g.team[2].Shots = 1; Settle(g); Set(g, Still); g.sg[23] = 1; g.team[2].Shots = 1; Rules.SwapGems(g, PlayA, PlayB); Assert.AreEqual(0, Step(g).Count(e => e.T == "longshot")); Assert.AreEqual(1, g.team[2].Shots);
        }

        // ---- found by the bug hunt of 28 Dec ----

        [Test]
        public void ACopiedShieldFollowsTheHeroThroughSwapPlaces()
        {
            // Orrin (Sun, pick 3) shields himself, trades places with Thorne, then Quill repeats it: the copy is Orrin's, not Thorne's.
            var g = New(new[] { 1, 0, 1, 3, 3 }, "tapfire,swapplaces"); Set(g, Still); var orrin = g.team[3]; var thorne = g.team[2]; var quill = g.team[4];
            orrin.Sp = AbilitySets.VariantOf("Orrin Stonevow", "selfshield")?.sp.Clone() ?? orrin.Sp; Assert.AreEqual("selfshield", orrin.Sp.Kind);
            Cast(g, 3); Settle(g); Set(g, Still); g.spUsed = false;
            Assert.IsTrue(Rules.SwapPlaces(g, 2, 3)); Settle(g); Set(g, Still); Assert.AreEqual(3, thorne.Slot);
            var sp = Cast(g, 4); string src = "sp" + quill.Start;
            Assert.IsFalse(thorne.ShSrc.Any(x => x.Key == src), "Thorne got Orrin's shield");
            Assert.IsTrue(orrin.ShSrc.Any(x => x.Key == src && x.Val > 0), "Orrin's shield was not repeated on him"); Assert.AreEqual(orrin.Slot, sp.Int("of"));
        }

        [Test]
        public void ACastThatBeatsABossLeavesTheNextOnesDazeEmpty()
        {
            var g = Rules.NewGame(new GameOptions { Seed = 11, Bosses = new[] { 0, 1 }, Team = Enumerable.Range(0, 5).Select(i => TeamPick.Pair(i, Team[i])).ToArray(), Mode = "moves", Lab = Lab.Parse("tapfire,break,freepick"), Contracts = new string[0] });
            Set(g, Still); g.team[0].Sp = AbilitySets.VariantOf("Vessa Coalheart", "nuke").sp.Clone(); g.boss.Hp = 1; Cast(g, 0); Settle(g);
            Assert.AreEqual(1, g.stage, "the cast beats the first boss"); Assert.AreEqual(0, g.boss.Brk, 1e-9, "the next boss starts with an empty Daze meter");
        }

        [Test]
        public void ABenchedHeroTakesNoShareOfARevive([Values(false, true)] bool blast)
        {
            // Two Ember heroes, the first on the bench and the other fallen: the fallen one gets all of the match and of the blast's gems.
            double[] Rise(bool bench)
            {
                var team = new[] { TeamPick.Pair(0, 0), TeamPick.Pair(bench ? 0 : 1, 1), TeamPick.Pair(2, 1), TeamPick.Pair(3, 1), TeamPick.Pair(4, 1) };
                if (!bench) { team[0] = TeamPick.Pair(0, 1); team[1] = TeamPick.Pair(1, 0); }
                var g = Rules.NewGame(new GameOptions { Seed = 11, Boss = 0, Team = team, Mode = "moves", Lab = Lab.Parse("revive,freepick"), Contracts = bench ? new[] { "bench" } : new string[0] });
                Set(g, Still); if (blast) g.sg[20] = 1; var down = g.team[bench ? 1 : 0]; Assert.AreEqual(bench, g.team[0].Bench); down.Hp = 0; down.Rev = 0;
                Assert.IsTrue(Rules.SwapGems(g, PlayA, PlayB)); var o = new List<double>(); double was = 0;
                for (int i = 0; i < 400 && o.Count < 1; i++) { Step(g); if (down.Rev != was) { o.Add(down.Rev - was); was = down.Rev; } }
                return o.ToArray();
            }
            var with = Rise(true); var alone = Rise(false); Assert.AreEqual(1, with.Length); Assert.GreaterOrEqual(with[0], blast ? 1.01 : 1);
            CollectionAssert.AreEqual(alone, with, "the same as a fallen hero with no one on the bench");
        }

        [Test]
        public void RereadRepeatsTheLastAllysAbility()
        {
            var g = New(); Set(g, Still); var q = g.team[4]; double own = JsMath.Round(8 * q.Atk * g.atkMul), was = g.dealt;
            var sp = Cast(g, 4); Assert.IsFalse(sp.Has("of")); Assert.AreEqual(own, g.dealt - was, 1, "nothing to repeat: his own hit"); Assert.IsNull(g.last);
            // Pell: his heal, and his smaller hit does not lower Quill's
            Settle(g); Set(g, Still); sp = Cast(g, 1); double heal = 0.12 + 0.03 * sp.Int("n"); Settle(g); Set(g, Still);
            foreach (var h in g.team) h.Hp = h.Max * 0.2; was = g.dealt; sp = Cast(g, 4); Assert.AreEqual(1, sp.Int("of"));
            foreach (var h in g.team) Assert.AreEqual(h.Max * (0.2 + heal), h.Hp, 1e-6); Assert.GreaterOrEqual(g.dealt - was, own - 1);
            Assert.AreEqual("castnet", g.last.Kind, "a copy is never copied");
            // Vessa's plain Kiln Burst: the bigger hit. Thorne's plain Bark Ward: the shields.
            g.team[0].Sp = AbilitySets.VariantOf("Vessa Coalheart", "nuke").sp.Clone(); Settle(g); Set(g, Still); Cast(g, 0); Settle(g); Set(g, Still); was = g.dealt; Cast(g, 4);
            Assert.AreEqual(JsMath.Round(System.Math.Max(8 * q.Atk, g.team[0].Sp.Hit * g.team[0].Atk) * g.atkMul), g.dealt - was, 1);
            g.team[2].Sp = AbilitySets.VariantOf("Thorne Mossback", "shield").sp.Clone(); Settle(g); Set(g, Still); Cast(g, 2); Settle(g); foreach (var h in g.team) h.ShSrc.Clear(); Set(g, Still); Cast(g, 4);
            foreach (var h in g.team) Assert.AreEqual(g.team[2].Sp.Pow, h.ShSrc.Where(x => x.Key == "sp4").Sum(x => x.Val), 1e-6);
        }

        // ---- whole fights ----

        [Test]
        public void WholeFightsHoldTogether()
        {
            var ab = AbilitySets.Batch3.Select(e => new AbilityPick { Hero = e.hero, Sp = e.sp.Clone(), Need = e.need }).ToArray();
            foreach (var lab in new[] { "heropieces,elements,teamup,break,pieces,fusion,swapplaces,freepick", "elements,teamup,break,pieces,fusion,freepick" })
                foreach (int grove in new[] { 1, 2 })
                {
                    var seen = new HashSet<string>();   // over the three fights: a hero can fall before a first cast
                    for (int seed = 1; seed <= 3; seed++)
                    {
                        var bot = new PlayerBot { Lab = Lab.Parse(lab), Boss = seed % 4, Abilities = ab, PiecePicks = new[] { Pick("Wren Gloamweaver", "afterimage"), Pick("Oska Deepfang", "dive") } };
                        bot.AfterStep = g =>
                        {
                            foreach (var e in g.ev) if (e.T == "special") seen.Add(e.Str("kind"));
                            foreach (var r in g.ramps) if (r.Kind == "wall" && r.Got != null) foreach (double x in r.Got) Assert.LessOrEqual(x, r.Cap);
                            if (g.hpc != null) for (int j = 0; j < 25; j++) if (g.hpc[j] >= 0) Assert.AreEqual(g.team[g.hpc[j]].C, g.gems[j], "a hero cell keeps its colour");
                        };
                        bot.Run(seed * 7919, new[] { TeamPick.Pair(0, 1), TeamPick.Pair(1, seed == 2 ? 2 : 0), TeamPick.Pair(2, grove), TeamPick.Pair(3, 1), TeamPick.Pair(4, seed == 3 ? 2 : 3) });
                    }
                    Assert.IsTrue(seen.Contains("kiln"), $"no kiln: lab {lab}, grove {grove}"); Assert.IsTrue(seen.Contains(grove == 1 ? "wall" : "longshot"), $"no grove cast: lab {lab}, grove {grove}");
                }
        }
    }
}
