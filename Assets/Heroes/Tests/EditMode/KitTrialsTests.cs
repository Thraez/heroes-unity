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
        static readonly string[] Keys = { "rallyless", "tideheal", "ambush" };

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

        [Test]
        public void TheHealingForEachMatchMovesFromTheNetToTheWave()
        {
            foreach (string lab in new[] { "", "tideheal" })
            {
                bool on = lab != "";
                // Mirel: the turn puts a vertical line of Ember together in the first column (rows 1 to 3 after it)
                var g = New(lab, new[] { 1, 1, 1, 1, 1 }); Set(g, new[] { "01234", "03401", "40123", "12040", "00312" }); Quiet(g); foreach (var h in g.team) h.Hp = h.Max * 0.3; g.team[3].Hp = 0;
                var sp = Cast(g, 1).Single(e => e.T == "special"); Assert.AreEqual(1, sp.Int("n"), "test board: the turn makes one match");
                foreach (var h in g.team) Assert.AreEqual(h.Slot == 3 ? 0 : h.Max * (on ? 0.53 : 0.5), h.Hp, 1e-6, h.Name + " with '" + lab + "'");
                Assert.AreEqual(on ? 0.23 : 0.2, g.last.Heal, 1e-9, "what Quill would copy"); Assert.AreEqual(on, sp.Has("heals"), "the event stream is untouched with the switch off");
                if (on) StringAssert.Contains("healed 3% more", Heroes.Presentation.Abilities.AbilityNotes.Text(sp, g.team[1].Sp, g)); else StringAssert.DoesNotContain("healed", Heroes.Presentation.Abilities.AbilityNotes.Text(sp, g.team[1].Sp, g));

                // Pell: a net that lines Tide up heals 3% more only with the switch off
                g = New(lab, new[] { 1, 0, 1, 1, 1 }); Set(g, Still); Quiet(g); foreach (var h in g.team) h.Hp = h.Max * 0.3;
                sp = Cast(g, 1).Single(e => e.T == "special"); int n = sp.Int("n"); Assert.Greater(n, 0, "test board: the net makes a match");
                foreach (var h in g.team) Assert.AreEqual(h.Max * (0.42 + (on ? 0 : 0.03 * n)), h.Hp, 1e-6, h.Name + " under the net with '" + lab + "'");
                Assert.AreEqual(0.12 + (on ? 0 : 0.03 * n), g.last.Heal, 1e-9);
            }
        }

        [Test]
        public void AMatchThatStoodBeforeTheWaveIsNotItsDoing()
        {
            // three Sun on the middle row wait to clear when the cast lands: they come down a row together and count for nothing
            var g = New("tideheal", new[] { 1, 1, 1, 1, 1 }); Set(g, new[] { "01234", "23401", "43330", "12040", "00412" }); Assert.AreEqual(1, Rules.FindGroups(g).Count);
            foreach (var h in g.team) h.Hp = h.Max * 0.3; var sp = Cast(g, 1).Single(e => e.T == "special");
            Assert.AreEqual(1, sp.Int("n")); Assert.AreEqual(0, sp.Int("heals")); foreach (var h in g.team) Assert.AreEqual(h.Max * 0.5, h.Hp, 1e-6);
            // frozen in every column: nothing turns, nothing more is healed
            g = New("tideheal", new[] { 1, 1, 1, 1, 1 }); Set(g, Still); for (int j = 10; j < 15; j++) g.ice[j] = 3; foreach (var h in g.team) h.Hp = h.Max * 0.3;
            sp = Cast(g, 1).Single(e => e.T == "special"); Assert.AreEqual(0, sp.Int("heals")); foreach (var h in g.team) Assert.AreEqual(h.Max * 0.5, h.Hp, 1e-6);
        }

        [Test]
        public void QuillRepeatsWhatTheWaveOrTheNetReallyHealed()
        {
            foreach (string lab in new[] { "", "tideheal" })
                foreach (int tide in new[] { 0, 1 })
                {
                    var quill = AbilitySets.VariantOf("Quill Marrow", "reread");
                    var g = New(lab, new[] { 1, tide, 1, 1, 3 }, null, new[] { new AbilityPick { Hero = "Quill Marrow", Sp = quill.sp.Clone(), Need = quill.need } });
                    Set(g, new[] { "01234", "03401", "40123", "12040", "00312" }); foreach (var h in g.team) h.Hp = h.Max * 0.1; double before = g.team[0].Hp;
                    Cast(g, 1); double gave = g.team[0].Hp - before; Assert.Greater(gave, 0); g.res = null; g.queue.Clear(); foreach (var h in g.team) { h.Queued = false; h.Charge = 0; h.Hp = h.Max * 0.1; }
                    Cast(g, 4); Assert.AreEqual(gave, g.team[0].Hp - before, 1e-6, (tide == 0 ? "Pell" : "Mirel") + " with '" + lab + "'");
                }
        }

        [Test]
        public void TheWordsSayWhoHealsForMatchesUnderEitherSetting()
        {
            var pell = Data.Heroes[1][0]; var mirel = Data.Heroes[1][1]; var on = Lab.Parse("tideheal");
            foreach (System.Func<HeroDef, string> words in new System.Func<HeroDef, string>[] { Data.SpText, MenuText.Ability, h => MenuText.Ability(h, null, null) })
            {
                StringAssert.Contains("3% more", words(pell)); StringAssert.DoesNotContain("% more", words(mirel));
                StringAssert.DoesNotContain("% more", words(KitTrials.Of(pell, on))); StringAssert.Contains("12%", words(KitTrials.Of(pell, on))); StringAssert.Contains("3% more", words(KitTrials.Of(mirel, on)));
            }
            var s = NewStore(); s.SetBool("tideheal", true); StringAssert.Contains("3% more", AbilityChoices.DescribeOf(HeroesSettings.AbilityKey(mirel.Name), HeroesSettings.AbilityDefault, AbilityChoices.KitLab(s))); s.DeleteSaved();
        }

        // ---- Ambush ----

        // Oska (slot 1) has his piece in cell 21; the play clears three Ember (PlayA) or, with a fourth beside them, four.
        static readonly string[] Oskas = { "01234", "23401", "40123", "12040", "00312" };
        static readonly string[] Fours = { "31234", "23401", "40123", "12040", "00301" };   // swapping 17 and 22 lines up 20 to 23 (cell 23 is Ember)
        static Game Oska(string[] rows, params (int slot, int cell)[] at) => OskaIn("heropieces,ambush", null, rows, at);
        static Game OskaIn(string lab, PiecePick[] pieces, string[] rows, params (int slot, int cell)[] at) { var g = New(lab, new[] { 1, 2, 1, 1, 1 }, pieces); Set(g, rows, at); return g; }
        static List<GameEvent> Shark(List<GameEvent> ev, string what = null) => ev.Where(e => e.T == "hpiece" && e.Str("op") == "ambush" && (what == null || e.Str("what") == what)).ToList();
        static int Laid(List<GameEvent> ev) => ev.Count(e => e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == "ambush");
        static void Wait(Game g) => g.hpAmbush = 1 << 1;
        // one swap, up to the end of its first step
        static List<GameEvent> Swap(Game g, int a, int b) { g.ev.Clear(); Assert.IsTrue(Rules.SwapGems(g, a, b), "the swap is refused"); var o = g.ev.ToList(); o.AddRange(Step(g)); return o; }

        [Test]
        public void AClearedOskaBitesAndLeavesAShark()
        {
            var g = Oska(new[] { "02134", "23401", "10123", "12140", "00312" }, (1, 12)); Quiet(g); var h = g.team[1];
            g.gems[7] = 4; g.gems[6] = 1; g.gems[2] = 1; Quiet(g);   // Oska in 12: the Tide in 6 swaps into 7, under the one in 2
            var ev = Swap(g, 6, 7);
            Assert.AreEqual(1, Laid(ev)); Assert.IsTrue(Rules.AmbushWaits(g, 1)); Assert.IsTrue(ev.First(e => e.Str("key") == "ambush").Bool("laid"));
            int at = ev.FindIndex(e => e.Str("key") == "ambush"); Assert.AreEqual(h.Atk, ev.Skip(at).First(e => e.T == "bosshit").Num("d") / (g.lab.elements ? Data.ElMul(1, g.boss.D.El) : 1), 1.01, "one attack");
            // whatever falls after it, the shark waits for a swap
            var rest = Settle(g); Assert.AreEqual(0, Shark(rest, "bite").Count + Shark(rest, "swap").Count); Assert.IsTrue(Rules.AmbushWaits(g, 1));
        }

        [Test]
        public void OnlyAFourOnTheNextSwapBringsTheBigBite()
        {
            var g = Oska(Fours); Quiet(g); Wait(g); var ev = Swap(g, PlayA, PlayB);
            Assert.AreEqual(4, ev.First(e => e.T == "match").Ints("cells").Count, "test board"); Assert.AreEqual(1, Shark(ev, "bite").Count); Assert.IsFalse(Rules.AmbushWaits(g, 1));
            int at = ev.FindIndex(e => e.Str("op") == "ambush"); var hit = ev.Skip(at).First(e => e.T == "bosshit"); Assert.AreEqual(1, hit.Int("slot")); Assert.IsTrue(hit.Bool("big"));
            Assert.AreEqual(g.team[1].Atk * 3 * (g.lab.elements ? Data.ElMul(1, g.boss.D.El) : 1), hit.Num("d"), 1.01); Assert.Greater(at, ev.FindIndex(e => e.T == "bosshit"), "after the match's own hit");

            g = Oska(Still); Quiet(g); Wait(g); ev = Swap(g, PlayA, PlayB);
            Assert.AreEqual(0, Shark(ev, "bite").Count); Assert.AreEqual(1, Shark(ev, "swap").Count); Assert.IsFalse(Rules.AmbushWaits(g, 1), "a match of three sends it away");
        }

        [Test]
        public void FallingGemsAndCastsNeverCount()
        {
            // a four that stands with no swap (what a cascade or a cast leaves) neither bites nor sends the shark away
            var g = Oska(new[] { "01234", "23401", "40123", "12340", "00003" }); Wait(g); g.res = new Res { T = 0, Chain = 0 };
            var ev = Step(g); Assert.IsTrue(ev.Any(e => e.T == "match" && e.Ints("cells").Count == 4)); Assert.AreEqual(0, Shark(ev).Count); Assert.IsTrue(Rules.AmbushWaits(g, 1));
            // a swap of three followed by a four further down the chain: the first step decided
            g = Oska(Still); Wait(g); Swap(g, PlayA, PlayB); for (int j = 20; j < 24; j++) g.gems[j] = 2; ev = new List<GameEvent>(); for (int i = 0; i < 200 && !ev.Any(e => e.T == "match"); i++) ev.AddRange(Step(g));
            Assert.AreEqual(0, Shark(ev, "bite").Count);
            // a cast between leaves it waiting
            g = Oska(Still); Wait(g); Cast(g, 3); Assert.IsTrue(Rules.AmbushWaits(g, 1));
        }

        [Test]
        public void OneSharkAtATimeAndTheBigBiteComesBeforeANewOne()
        {
            // the swap's four holds Oska himself: the waiting shark bites, then his clearing bites once and lays a new one
            var g = Oska(new[] { "00234", "23401", "40223", "32140", "11314" }, (1, 21)); Quiet(g); Wait(g); var ev = Swap(g, 17, 22);
            Assert.AreEqual(4, ev.First(e => e.T == "match").Ints("cells").Count, "test board"); int big = ev.FindIndex(e => e.Str("op") == "ambush"), lay = ev.FindIndex(e => e.Str("key") == "ambush");
            Assert.AreEqual("bite", ev[big].Str("what")); Assert.Greater(lay, big); Assert.IsTrue(ev[lay].Bool("laid")); Assert.IsTrue(Rules.AmbushWaits(g, 1));
            // cleared again while one waits (here by a step with no swap): a bite, and still one shark
            g = Oska(new[] { "01234", "23401", "40123", "12340", "31112" }, (1, 22)); Wait(g); g.res = new Res { T = 0, Chain = 0 }; ev = Step(g);
            Assert.AreEqual(1, Laid(ev)); Assert.IsFalse(ev.First(e => e.Str("key") == "ambush").Bool("laid")); Assert.AreEqual(1 << 1, g.hpAmbush);
        }

        [Test]
        public void AFreeStepLeavesItWaitingAndAPaidMoveWithNoMatchDoesNot()
        {
            // Sola's Light Feet: a swap with no match that costs no move
            var g = Oska(Still, (3, 3)); Quiet(g); Wait(g); Assert.IsTrue(Rules.FreeStepReady(g)); Assert.IsTrue(Rules.SwapGems(g, 3, 4)); Settle(g); Assert.IsTrue(Rules.AmbushWaits(g, 1), "a free step");
            // a stashed gem dropped with no match is the move
            g = Oska(Still); Quiet(g); Wait(g); g.stash = 2; Assert.IsTrue(Rules.PlaceStash(g, 4)); var ev = Settle(g); Assert.AreEqual(1, Shark(ev, "swap").Count); Assert.IsFalse(Rules.AmbushWaits(g, 1));
        }

        [Test]
        public void ItIsLostWhenOskaFallsAndWhenTheNextBossComes()
        {
            var g = Oska(Still); Wait(g); g.team[1].Hp = 1; g.team[1].Shield = 0; g.boss.Kind = "strike"; g.boss.Target = 1; g.boss.Timer = 1; g.pendTick = 1;
            foreach (var x in g.team) if (x.Slot != 1) { x.Hp = x.Max; } var ev = Settle(g);
            Assert.LessOrEqual(g.team[1].Hp, 0, "the test boss should have hit Oska"); Assert.AreEqual(1, Shark(ev, "fell").Count); Assert.AreEqual(0, g.hpAmbush);

            var o = Opt("heropieces,ambush", new[] { 1, 2, 1, 1, 1 }); o.Boss = null; o.Bosses = new[] { 0, 1 }; g = Rules.NewGame(o); Set(g, Fours); Wait(g); g.boss.Hp = 1; ev = Swap(g, PlayA, PlayB);
            Assert.AreEqual(1, g.stage, "the match should have beaten the first boss"); Assert.AreEqual(0, Shark(ev, "bite").Count, "nothing carries over"); Assert.AreEqual(1, Shark(ev, "boss").Count); Assert.AreEqual(0, g.hpAmbush);
        }

        [Test]
        public void TheSharkFollowsOskaWhenHeroesTradePlaces()
        {
            var g = OskaIn("heropieces,ambush,swapplaces", null, Still); Wait(g); Assert.IsTrue(Rules.SwapPlaces(g, 1, 2)); Assert.IsTrue(Rules.AmbushWaits(g, 2)); Assert.IsFalse(Rules.AmbushWaits(g, 1));
        }

        [Test]
        public void HookStaysAChoiceAndDiveIsReplaced()
        {
            PiecePick[] Pick(string k) => k == null ? null : new[] { new PiecePick { Hero = "Oska Deepfang", Key = k } };
            foreach (var (lab, pick, want) in new[] { ("", null, "hook"), ("", "dive", "dive"), ("", "hook", "hook"), ("ambush", null, "ambush"), ("ambush", "dive", "ambush"), ("ambush", "hook", "hook"), ("ambush", "ambush", "ambush") })
                Assert.AreEqual(want, Rules.PowerOf(OskaIn("heropieces," + lab, Pick(pick), Still).team[1]).Key, "'" + lab + "' with " + pick);
            var s = NewStore(); Assert.AreEqual("hook", AbilityChoices.PieceOf("Oska Deepfang", s).Key); s.SetBool("ambush", true); Assert.AreEqual("ambush", AbilityChoices.PieceOf("Oska Deepfang", s).Key);
            StringAssert.StartsWith("Ambush: When I am cleared, I bite", AbilityChoices.DescribeOf(HeroesSettings.PieceKey("Oska Deepfang"), HeroesSettings.AbilityDefault, AbilityChoices.KitLab(s)));
            s.SetString(HeroesSettings.PieceKey("Oska Deepfang"), "hook"); Assert.AreEqual("hook", AbilityChoices.PieceOf("Oska Deepfang", s).Key); s.DeleteSaved();
        }
    }
}
