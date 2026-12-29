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
        static readonly string[] Keys = { "mirelbuoy", "oskabite", "rallyless", "tideheal", "twocolour", "bombonce", "bloomown", "countswap" };

        // These two change the fight only. AbilityChoices.KitLab does not pass them on yet, so the hero pages still show the old numbers with
        // them on (docs/hero-roster.md, "Oska and Mirel"). Add them there and empty this list.
        static readonly string[] NotInMenusYet = { "mirelbuoy", "oskabite" };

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
                var s = NewStore(); s.SetBool(k, true); Assert.AreEqual(!NotInMenusYet.Contains(k), (bool)typeof(Lab).GetField(k).GetValue(AbilityChoices.KitLab(s)), k + " reaches the menus"); s.DeleteSaved();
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
                foreach (var h in g.team) Assert.AreEqual(h.Slot == 3 ? 0 : h.Max * (on ? 0.6 : 0.5), h.Hp, 1e-6, h.Name + " with '" + lab + "'");
                Assert.AreEqual(on ? 0.3 : 0.2, g.last.Heal, 1e-9, "what Quill would copy"); Assert.AreEqual(on, sp.Has("heals"), "the event stream is untouched with the switch off");
                if (on) StringAssert.Contains("healed 10% more", Heroes.Presentation.Abilities.AbilityNotes.Text(sp, g.team[1].Sp, g)); else StringAssert.DoesNotContain("healed", Heroes.Presentation.Abilities.AbilityNotes.Text(sp, g.team[1].Sp, g));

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
                    var g = New(lab, new[] { 1, tide, 1, 1, 3 }, null);   // Reread is his own ability
                    Set(g, new[] { "01234", "03401", "40123", "12040", "00312" }); foreach (var h in g.team) h.Hp = h.Max * 0.1; double before = g.team[0].Hp;
                    Cast(g, 1); double gave = g.team[0].Hp - before; Assert.Greater(gave, 0); if (tide == 1) Assert.AreEqual(g.team[0].Max * (lab == "" ? 0.2 : 0.3), gave, 1e-6); g.res = null; g.queue.Clear(); foreach (var h in g.team) { h.Queued = false; h.Charge = 0; h.Hp = h.Max * 0.1; }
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
                StringAssert.DoesNotContain("% more", words(KitTrials.Of(pell, on))); StringAssert.Contains("12%", words(KitTrials.Of(pell, on))); StringAssert.Contains("10% more", words(KitTrials.Of(mirel, on)));
            }
            var s = NewStore(); s.SetBool("tideheal", true); StringAssert.Contains("10% more", AbilityChoices.DescribeOf(HeroesSettings.AbilityKey(mirel.Name), HeroesSettings.AbilityDefault, AbilityChoices.KitLab(s))); s.DeleteSaved();
        }

        // ---- Ambush ----

        // Oska (slot 1) has his piece in cell 21; the play clears three Ember (PlayA) or, with a fourth beside them, four.
        static readonly string[] Oskas = { "01234", "23401", "40123", "12040", "00312" };
        static readonly string[] Fours = { "31234", "23401", "40123", "12040", "00301" };   // swapping 17 and 22 lines up 20 to 23 (cell 23 is Ember)
        static Game Oska(string[] rows, params (int slot, int cell)[] at) => OskaIn("heropieces", null, rows, at);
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
        public void AFreeSwapARushSwapAndAFusionAreAllTheNextSwap()
        {
            // Double Step's free swap (no move counted) and a swap in a Rush: each is the player's own swap with a match
            foreach (bool rush in new[] { false, true })
                foreach (var rows in new[] { Fours, Still })
                {
                    var g = Oska(rows); if (rush) { g.rush = 5; g.rushGrace = 5; } else g.ramps.Add(new Ramp { Kind = "doublestep", C = 3, H = g.team[3], N = 1, Left = 2, Born = g.made });
                    Wait(g); int made = g.made; var ev = Swap(g, PlayA, PlayB); if (!rush) Assert.AreEqual(made, g.made, "test: the swap is free");
                    Assert.AreEqual(rows == Fours ? 1 : 0, Shark(ev, "bite").Count); Assert.AreEqual(0, g.hpAmbush);
                }
            // two blasts swapped together line up nothing: the fusion is the next swap, and no match of four
            var f = OskaIn("heropieces,fusion", null, Still); f.sg[0] = f.sg[1] = 1; Wait(f); var e = Swap(f, 0, 1); Assert.IsTrue(e.Any(x => x.T == "fusion")); Assert.AreEqual(1, Shark(e, "swap").Count);
        }

        [Test]
        public void TwoOskasHaveASharkEach()
        {
            var o = Opt("heropieces", new[] { 1, 2, 1, 1, 1 }); o.Team[2] = TeamPick.Pair(1, 2); var g = Rules.NewGame(o); Set(g, Fours); g.hpAmbush = 1 << 1 | 1 << 2;
            Assert.AreEqual(2, Shark(Swap(g, PlayA, PlayB), "bite").Count); Assert.AreEqual(0, g.hpAmbush);
        }

        [Test]
        public void ALoggedFightWithTheSwitchesReplaysTheSame()
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "heroes-kit-test-" + System.Guid.NewGuid().ToString("N")); System.IO.Directory.CreateDirectory(dir);
            try
            {
                // Vessa, Moss and each Tide hero in turn; then Tamsin and Linnea
                foreach (var (seed, picks) in new[] { (4300, new[] { 1, 0, 0, 1, 1 }), (4301, new[] { 1, 1, 0, 1, 1 }), (4302, new[] { 1, 2, 0, 1, 1 }), (4303, new[] { 3, 1, 3, 1, 1 }) })
                {
                    var r = PlayReplay.Run(PlayReplay.Load(PlayLogTests.RecordBotFight(dir, Lab.Parse("heropieces,hpstart,combo," + string.Join(",", Keys)), seed, 0, 60000, TeamPick.Picks(picks))));
                    Assert.AreEqual(-1, r.FirstDiff, "Team " + string.Join(",", picks) + ": " + r.Why);
                }
            }
            finally { System.IO.Directory.Delete(dir, true); }
        }

        [Test]
        public void ItIsLostWhenOskaFallsAndWhenTheNextBossComes()
        {
            var g = Oska(Still); Wait(g); g.team[1].Hp = 1; g.team[1].Shield = 0; g.boss.Kind = "strike"; g.boss.Target = 1; g.boss.Timer = 1; g.pendTick = 1;
            foreach (var x in g.team) if (x.Slot != 1) { x.Hp = x.Max; } var ev = Settle(g);
            Assert.LessOrEqual(g.team[1].Hp, 0, "the test boss should have hit Oska"); Assert.AreEqual(1, Shark(ev, "fell").Count); Assert.AreEqual(0, g.hpAmbush);

            var o = Opt("heropieces", new[] { 1, 2, 1, 1, 1 }); o.Boss = null; o.Bosses = new[] { 0, 1 }; g = Rules.NewGame(o); Set(g, Fours); Wait(g); g.boss.Hp = 1; ev = Swap(g, PlayA, PlayB);
            Assert.AreEqual(1, g.stage, "the match should have beaten the first boss"); Assert.AreEqual(0, Shark(ev, "bite").Count, "nothing carries over"); Assert.AreEqual(1, Shark(ev, "boss").Count); Assert.AreEqual(0, g.hpAmbush);
        }

        [Test]
        public void TheSharkFollowsOskaWhenHeroesTradePlaces()
        {
            var g = OskaIn("heropieces,swapplaces", null, Still); Wait(g); Assert.IsTrue(Rules.SwapPlaces(g, 1, 2)); Assert.IsTrue(Rules.AmbushWaits(g, 2)); Assert.IsFalse(Rules.AmbushWaits(g, 1));
        }

        [Test]
        public void AmbushIsOskasOwnHookIsTheOtherChoiceAndNoMenuOffersDive()
        {
            const string who = "Oska Deepfang"; PiecePick[] Pick(string k) => k == null ? null : new[] { new PiecePick { Hero = who, Key = k } };
            Assert.IsNull(typeof(Lab).GetField("ambush"), "the switch is retired"); Assert.IsNull(HeroesSettings.I.Info("ambush"));
            foreach (var (pick, want) in new[] { (null, "ambush"), ("ambush", "ambush"), ("hook", "hook"), ("dive", "dive") })   // a log can still name Dive
                Assert.AreEqual(want, Rules.PowerOf(OskaIn("heropieces", Pick(pick), Still).team[1]).Key, "picked " + pick);
            var info = HeroesSettings.I.Info(HeroesSettings.PieceKey(who)); CollectionAssert.AreEqual(new[] { "default", "hook" }, info.choices);
            Assert.AreEqual("Ambush (default)|Hook", string.Join("|", info.choices.Select((c, i) => AbilityChoices.LabelOf(info, i, new Lab()))));
            var s = NewStore(); Assert.AreEqual("ambush", AbilityChoices.PieceOf(who, s).Key); StringAssert.StartsWith("Ambush: When I am cleared, I bite", AbilityChoices.DescribeOf(info.key, HeroesSettings.AbilityDefault));
            s.SetString(info.key, "hook"); Assert.AreEqual("hook", AbilityChoices.PieceOf(who, s).Key); Assert.AreEqual("hook", AbilityChoices.Pieces(s).Single(x => x.Hero == who).Key);
            s.SetString(info.key, HeroesSettings.AbilityDefault); Assert.IsFalse(s.SetString(info.key, "dive"), "nothing can pick Dive"); Assert.AreEqual("ambush", AbilityChoices.PieceOf(who, s).Key); s.DeleteSaved();
        }

        [Test]
        public void OldLogsWithOskaReplayAsTheyWerePlayed()
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "heroes-oska-test-" + System.Guid.NewGuid().ToString("N")); System.IO.Directory.CreateDirectory(dir);
            try
            {
                var d = PlayReplay.Load(PlayLogTests.RecordBotFight(dir, Lab.Parse("heropieces,hpstart,combo"), 4400, 0, 60000, TeamPick.Picks(1, 2, 0, 1, 1)));
                string Key() => Rules.PowerOf(Rules.NewGame(PlayReplay.Options(d.Head)).team[1]).Key;
                Assert.AreEqual("ambush", Key()); Assert.AreEqual(-1, PlayReplay.Run(d).FirstDiff);
                var o = (Dictionary<string, object>)d.Head["options"]; var def = (Dictionary<string, object>)d.Head["defaults"]; string lab = (string)o["lab"];
                List<object> One(string key) => new List<object> { new Dictionary<string, object> { ["hero"] = "Oska Deepfang", ["key"] = key } };
                foreach (var k in new[] { "hook", "dive" }) { def["pieces"] = One(k); Assert.AreEqual(k, Key(), "his default that day"); }
                def["pieces"] = new List<object>(); foreach (var k in new[] { "hook", "dive" }) { o["pieces"] = One(k); Assert.AreEqual(k, Key(), "picked that day"); }
                // with the switch on, a picked Dive was already Ambush and a picked Hook was not
                o["lab"] = lab + ",ambush"; Assert.AreEqual("ambush", Key()); o["pieces"] = One("hook"); Assert.AreEqual("hook", Key()); o["pieces"] = new List<object>(); Assert.AreEqual("ambush", Key());
            }
            finally { System.IO.Directory.Delete(dir, true); }
        }

        // ---- Tide Pool with both colours ----

        // Pell (slot 1) in cell 11, so her water is on cell 12. Column 2 holds 12 as Ember; row 2 holds 12 as Tide.
        static Game Pell(string[] rows, int at = 11, string lab = "heropieces,twocolour") { var g = New(lab, new[] { 1, 0, 1, 1, 1 }); Set(g, rows, (1, at)); return g; }
        static string[] Rows(params string[] r) => r;
        static string All(List<Group> l) => string.Join(" ", l.Select(x => x.K + ":" + string.Join(",", x.Cells.OrderBy(j => j))));
        // cell 12 is Ember under the water: Ember down column 2 (7, 12, 17) and Tide along row 2 (11, 12, 13)
        static readonly string[] Cross = { "23434", "34023", "21014", "43042", "34323" };

        [Test]
        public void TheGemUnderTheWaterJoinsAMatchOfEachColour()
        {
            var g = Pell(Cross); Assert.AreEqual("0:7,12,17 1:11,12,13", All(Rules.FindGroups(g)));
            Assert.AreEqual("1:11,12,13", All(Rules.FindGroups(Pell(Cross, 11, "heropieces"))), "with the switch off it is Tide and nothing else");
            // each alone
            g = Pell(Cross); g.gems[13] = 3; Assert.AreEqual("0:7,12,17", All(Rules.FindGroups(g)), "its own colour alone"); g = Pell(Cross); g.gems[7] = 4; Assert.AreEqual("1:11,12,13", All(Rules.FindGroups(g)), "Tide alone");
            // a Tide gem there is one match, not two
            g = Pell(Cross); g.gems[12] = 1; Assert.AreEqual("1:11,12,13", All(Rules.FindGroups(g)));
            // a shell joins nothing, a frozen gem still matches, a frozen Pell has no water, a fallen one neither
            g = Pell(Cross); g.piece[12] = new Piece { K = "shell", N = 2 }; Assert.AreEqual("", All(Rules.FindGroups(g)));
            g = Pell(Cross); g.ice[12] = 2; Assert.AreEqual(2, Rules.FindGroups(g).Count); g = Pell(Cross); g.ice[11] = 2; Assert.AreEqual("0:7,12,17", All(Rules.FindGroups(g)));
            g = Pell(Cross); g.team[1].Hp = 0; Assert.AreEqual("0:7,12,17", All(Rules.FindGroups(g)));
        }

        [Test]
        public void BothMatchesHitAndChargeAndTheGemIsClearedOnce()
        {
            var g = Pell(Cross, 11, "heropieces,twocolour,counter"); g.res = new Res { T = 0, Chain = 0 }; g.boss.Kind = "mega"; g.boss.MegaNeed = 9; g.boss.Marks = new List<int> { 12, 24 }; var ev = Step(g);
            var m = ev.Where(e => e.T == "match").ToList(); Assert.AreEqual(2, m.Count); Assert.IsTrue(m.All(e => e.Int("n") == 3 && e.Ints("cells").Contains(12)));
            var hits = ev.Where(e => e.T == "bosshit").ToList(); Assert.IsTrue(hits.Any(e => e.Int("slot") == 0)); Assert.IsTrue(hits.Any(e => e.Int("slot") == 1)); Assert.AreEqual(2, hits.Count, "nothing is paid twice");
            Assert.AreEqual(1, g.team[0].Charge, 1e-9); Assert.AreEqual(1, g.team[1].Charge, 1e-9); 
            Assert.AreEqual(1, g.boss.Marks.Count, "one mark, cleared once"); Assert.AreEqual(3, g.own[0]); Assert.AreEqual(3, g.own[1]);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void ASpecialInBothMatchesGoesOffOnce(int kind)
        {
            var g = Pell(Cross); g.gems[24] = 0; g.sg[12] = kind; g.res = new Res { T = 0, Chain = 0 }; var ev = Step(g);
            var b = ev.Where(e => e.T == "blast").ToList(); Assert.AreEqual(1, b.Count); Assert.AreEqual(0, b[0].Int("k"), "in its own colour"); Assert.AreEqual(0, ev.Count(e => e.T == "primed"));
            Assert.IsFalse(b[0].Ints("cells").Contains(12), "its own square is not paid again");
        }

        [Test]
        public void TwoFoursThroughItLeaveTheirSpecialsOnTwoSquares()
        {
            var g = Pell(Rows("23434", "34023", "21011", "43042", "34023")); Assert.AreEqual("0:7,12,17,22 1:11,12,13,14", All(Rules.FindGroups(g)));
            // swapped in: 12 is the player's own square for both
            g.res = new Res { T = 0, Chain = 0, A = 12, B = 13 }; var born = Step(g).Where(e => e.T == "born").Select(e => e.Int("j")).ToList();
            Assert.AreEqual(2, born.Count); Assert.AreEqual(2, born.Distinct().Count()); CollectionAssert.Contains(born, 12);
        }

        [Test]
        public void AHerosGemInBothMatchesIsClearedOnceAndCountsForBoth()
        {
            // Vessa's gem (Ember) stands under the water, in an Ember match and a Tide match
            var g = Pell(Cross); Set(g, Cross, (1, 11), (0, 12)); Assert.AreEqual(2, Rules.FindGroups(g).Count); g.res = new Res { T = 0, Chain = 0 }; var ev = Step(g);
            Assert.AreEqual(2, ev.Count(e => e.T == "match" && e.Ints("cells").Contains(12)), "both matches"); Assert.AreEqual(2, ev.Count(e => e.T == "bosshit"), "each match hits once");
            Assert.AreEqual(1, ev.Count(e => e.T == "hpiece" && e.Str("op") == "clear" && e.Int("slot") == 0), "one clear");
            Assert.LessOrEqual(ev.Count(e => e.T == "hpiece" && e.Str("op") == "power" && e.Int("slot") == 0), 1, "her power fires once at most");
        }

        [Test]
        public void EverySwitchReachesTheFight()
        {
            var s = new SettingsStore(HeroesSettings.I, "heroes.kittest."); s.DeleteSaved(); s.Load();
            foreach (var k in Keys)
            {
                Assert.IsNotNull(HeroesSettings.I.Info(k), k); var f = typeof(Lab).GetField(k);
                Assert.IsFalse((bool)f.GetValue(s.BuildOptions(1).Lab), k); s.SetBool(k, true); Assert.IsTrue((bool)f.GetValue(s.BuildOptions(1).Lab), k + " reaches the fight");
            }
            s.DeleteSaved();
        }

        [Test]
        public void AnIceWallCracksOnceForTheSwap()
        {
            var g = Pell(Rows("23434", "34023", "21104", "43042", "34323"), 11, "heropieces,twocolour,icewall"); Quiet(g);
            g.boss.D = Data.Bosses[1]; g.boss.Kind = "mega"; g.boss.Broken = false; g.boss.MegaNeed = 9; g.boss.Mdmg = 0; g.boss.Wall = Enumerable.Range(0, 20).First(w => Rules.Across(w, 12, 13)); Assert.IsTrue(Rules.WallUp(g));
            var ev = Swap(g, 12, 13); Assert.AreEqual(2, ev.Count(e => e.T == "match"), "test board: both matches"); Assert.AreEqual(1, g.boss.Mdmg);
        }

        [Test]
        public void AWallShieldsForTheGemOnce()
        {
            var g = New("heropieces,twocolour", new[] { 1, 0, 1, 1, 1 }); Set(g, Cross, (1, 11)); foreach (var h in g.team) h.Shield = 0;
            g.ramps.Add(new Ramp { Kind = "wall", C = 2, H = g.team[2], Per = 0.01, Cap = 1, Left = 3 }); g.res = new Res { T = 0, Chain = 0 }; var ev = Step(g);
            // column 2 holds 7, 12 and 17: three gems, though 12 is in two matches
            Assert.AreEqual(3 * 0.01, g.ramps[0].Got[2], 1e-9); Assert.AreEqual(5, g.ramps[0].N);
        }

        [Test]
        public void TheMoveChecksAndTheSwapSeeBothColours()
        {
            // the only way to line up Ember here runs through the gem under the water: 7 comes in from 6
            var g = Pell(Rows("23434", "30423", "21043", "43042", "34323")); Quiet(g); int both = Rules.CountPlays(g);
            var off = Pell(Rows("23434", "30423", "21043", "43042", "34323"), 11, "heropieces"); Assert.Greater(both, Rules.CountPlays(off), "the no-moves check counts it");
            Assert.IsFalse(Rules.SwapGems(off, 6, 7), "off, the water hides the Ember"); Assert.IsTrue(Rules.SwapGems(g, 6, 7)); Assert.IsTrue(Step(g).Any(e => e.T == "match" && e.Int("c") == 0));
            // her own gem moves the water with it: stepping up a row wets another gem
            g = Pell(Cross); g.gems[7] = 4; g.gems[8] = 1; g.gems[13] = 3; Quiet(g); Assert.IsTrue(Rules.FindGroups(g, Traded(g.gems, 6, 11), g.piece, Rules.SwappedHpc(g.hpc, 6, 11)).Any(x => x.K == 1 && x.Cells.Contains(7)));
        }

        [Test]
        public void ItHoldsThroughWholeFights()
        {
            // no board at rest ever holds a match or no play, and the water always sits beside Pell
            for (int seed = 1; seed <= 12; seed++)
            {
                var o = Opt("heropieces,twocolour,pieces,hpstart", new[] { 1, 0, 1, 1, 1 }); o.Seed = seed; o.Boss = seed % 4; var g = Rules.NewGame(o); 
                for (int move = 0; move < 60 && !g.over; move++)
                {
                    for (int i = 0; i < 6000 && !g.over && !Rules.CanSwap(g); i++) { Rules.Step(g, 1 / 20.0); g.ev.Clear(); } if (g.over) break;
                    Assert.AreEqual(0, Rules.FindGroups(g).Count, "seed " + seed); Assert.IsTrue(Rules.HasMove(g), "seed " + seed); int glow = Rules.GlowCell(g, 1); if (glow >= 0) Assert.AreEqual(Rules.HeroCell(g, 1) + 1, glow);
                    bool done = false; for (int j = move % 25, n = 0; n < 25 && !done; n++, j = (j + 1) % 25) done = (j % 5 < 4 && Rules.SwapGems(g, j, j + 1)) || (j < 20 && Rules.SwapGems(g, j, j + 5)); Assert.IsTrue(done, "seed " + seed + ": no swap was taken");
                }
            }
        }

        [Test]
        public void TheWordsOfTidePoolFollowTheSwitch()
        {
            var s = NewStore(); StringAssert.DoesNotContain("own colour", AbilityChoices.PieceOf("Pell Shoreling", s).Text); s.SetBool("twocolour", true); StringAssert.Contains("as Tide and as its own colour", AbilityChoices.PieceOf("Pell Shoreling", s).Text); s.DeleteSaved();
            Assert.AreEqual("tidepool", Rules.PowerOf(Pell(Cross).team[1]).Key);
        }

        // ---- Lab 'bombonce': Tamsin's Short Fuse, once per boss attack ----

        // Swapping 6 and 11 makes the row 5 6 7 of Ember; Tamsin (slot 0) has her piece in cell 11, so it is in that match.
        static readonly string[] Fused = { "01234", "02043", "10423", "12340", "00312" };
        static Game Bombs(string lab, params (int slot, int hero)[] more)
        {
            var o = Opt("heropieces," + lab, new[] { 3, 1, 1, 1, 1 }); foreach (var (slot, hero) in more) o.Team[slot] = TeamPick.Pair(0, hero);
            var g = Rules.NewGame(o); Assert.AreEqual("Tamsin Slowfuse", g.team[0].Name); return g;
        }
        // Clears slot's piece with the swap and returns the events of the whole move.
        static List<GameEvent> Clear(Game g, int slot) { Set(g, Fused, (slot, 11)); Quiet(g); Assert.IsTrue(Rules.SwapGems(g, 6, 11)); return Settle(g); }
        static int Left(List<GameEvent> ev, string key = "shortfuse") => ev.Count(e => e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == key);

        [Test]
        public void ShortFuseLeavesOneBombForEachBossAttack()
        {
            foreach (string lab in new[] { "", "bombonce" })
            {
                bool on = lab != ""; var g = Bombs(lab); Assert.AreEqual(1, Left(Clear(g, 0))); Assert.AreEqual(1, g.fuses.Count); Set(g, Fused, (0, 11)); Assert.AreEqual(!on, Rules.HeroPieceOn(g, 0), "spent until the next attack, as Anvil");
                var ev = Clear(g, 0); Assert.IsTrue(ev.Any(e => e.T == "blast"), "the first bomb still goes off with the next swap"); Assert.AreEqual(on ? 0 : 1, Left(ev), lab); Assert.AreEqual(on ? 0 : 1, g.fuses.Count, lab);
                g.boss.N++; Set(g, Fused, (0, 11)); Assert.IsTrue(Rules.HeroPieceOn(g, 0)); Assert.AreEqual(1, Left(Clear(g, 0)), "an attack later she can again");
                g.fuses.Clear(); int n = g.boss.N; g.stage++; Assert.AreEqual(n, g.boss.N); Assert.AreEqual(1, Left(Clear(g, 0)), "and on the next boss");
            }
        }

        [Test]
        public void TwoTamsinsShareTheBombAsTwoVessasShareTheBlast()
        {
            var g = Bombs("bombonce", (1, 3)); Assert.AreEqual(1, Left(Clear(g, 0))); Assert.AreEqual(0, Left(Clear(g, 1)), "one for the team"); g.boss.N++; Assert.AreEqual(1, Left(Clear(g, 1)));
            g = Bombs("bombonce", (1, 1), (2, 1)); Assert.AreEqual(1, Left(Clear(g, 1), "anvil")); Assert.AreEqual(0, Left(Clear(g, 2), "anvil"), "Anvil's own rule is the same");
            Assert.AreEqual(1, Left(Clear(g, 0)), "Vessa's blast does not use up Tamsin's bomb");
        }

        [Test]
        public void ABombLeftStaysWhenTamsinFalls()
        {
            var g = Bombs("bombonce"); Clear(g, 0); g.team[0].Hp = 0; int at = g.fuses.Single(); Set(g, Fused); Assert.IsTrue(Rules.SwapGems(g, 6, 11));
            Assert.IsTrue(Settle(g).Any(e => e.T == "blast" && e.Int("at") == at)); Assert.AreEqual(0, Left(Clear(g, 0)), "a fallen hero's gem has no power");
        }

        [Test]
        public void TheWordsOfShortFuseFollowTheSwitch()
        {
            var s = NewStore(); StringAssert.DoesNotContain("once per boss attack", AbilityChoices.PieceOf("Tamsin Slowfuse", s).Text); s.SetBool("bombonce", true);
            StringAssert.Contains("once per boss attack", AbilityChoices.PieceOf("Tamsin Slowfuse", s).Text); Assert.AreEqual("shortfuse", AbilityChoices.PieceOf("Tamsin Slowfuse", s).Key); s.DeleteSaved();
        }

        // ---- Lab 'bloomown': only the player's own swap gets and spends Linnea's Full Bloom ----

        // Linnea in slot 2 with three blooms ready. Swapping 6 and 11 on Fused lines up 5 6 7.
        static Game Linnea(string lab, string[] rows, int left = 3)
        {
            var g = New("heropieces," + lab, new[] { 1, 1, 3, 1, 1 }); Assert.AreEqual("Linnea Firstbloom", g.team[2].Name); Set(g, rows); g.team[2].Blooms = left; return g;
        }
        // The blooms of the first step after the swap, and those of all the steps after it.
        static (int first, int later) Bloomed(Game g)
        {
            var one = new List<GameEvent>(); while (g.res != null && g.res.Chain == 0) one.AddRange(Step(g));
            return (one.Count(e => e.T == "bloomed"), Settle(g).Count(e => e.T == "bloomed"));
        }

        [Test]
        public void OnlyTheMatchesOfTheSwapGetAndSpendFullBloom()
        {
            // the same swap on many refills: off, falling gems spend the rest; on, only the swap's own match does
            int fell = 0;
            foreach (string lab in new[] { "", "bloomown" }) for (int seed = 1; seed <= 20; seed++)
            {
                var o = Opt("heropieces," + lab, new[] { 1, 1, 3, 1, 1 }); o.Seed = seed; var g = Rules.NewGame(o); Set(g, Fused); g.team[2].Blooms = 3; Assert.IsTrue(Rules.SwapGems(g, 6, 11)); var (first, later) = Bloomed(g);
                Assert.AreEqual(1, first, "the swap's match blooms"); Assert.AreEqual(3 - first - later, g.team[2].Blooms); if (lab == "") fell += later; else Assert.AreEqual(0, later, "seed " + seed);
            }
            Assert.Greater(fell, 0, "today falling gems spend it");
        }

        [Test]
        public void ACastNeitherGetsNorSpendsFullBloom()
        {
            foreach (string lab in new[] { "", "bloomown" })
            {
                // three Sun already stand on the board when Mirel's wave rolls: a step no swap began
                var g = Linnea(lab, new[] { "01234", "23401", "43330", "12040", "00412" }); var ev = Cast(g, 1); ev.AddRange(Settle(g));
                Assert.IsTrue(ev.Any(e => e.T == "match" && e.Int("n") == 3), "test board"); if (lab == "") Assert.Less(g.team[2].Blooms, 3); else { Assert.AreEqual(3, g.team[2].Blooms); Assert.IsFalse(ev.Any(e => e.T == "bloomed")); }
            }
        }

        [Test]
        public void FreeSwapsRushSwapsFusionsAndTheStashedGemAreOwnSwaps()
        {
            var g = Linnea("bloomown", Fused); g.rush = 5; Assert.IsTrue(Rules.SwapGems(g, 6, 11)); Assert.AreEqual((1, 0), Bloomed(g), "a swap in a Rush");
            // Sola's Double Step: the free swap and the paid one after it are a swap each
            g = Linnea("bloomown", Fused); Cast(g, 3); Settle(g); g.team[2].Blooms = 3; Set(g, Fused); int made = g.made; Assert.IsTrue(Rules.FreeSwapReady(g)); Assert.IsTrue(Rules.SwapGems(g, 6, 11)); Assert.AreEqual(made, g.made, "free"); Assert.AreEqual((1, 0), Bloomed(g));
            Set(g, Fused); Assert.IsTrue(Rules.SwapGems(g, 6, 11)); Assert.AreEqual(made + 1, g.made); Assert.AreEqual((1, 0), Bloomed(g)); Assert.AreEqual(1, g.team[2].Blooms);
            // a fusion spends it only on a three the swap lines up as well
            g = Linnea("bloomown,fusion", Fused); g.sg[6] = g.sg[11] = 1; Assert.IsTrue(Rules.SwapGems(g, 6, 11)); var ev = new List<GameEvent>(); while (g.res.Chain == 0) ev.AddRange(Step(g)); Assert.IsTrue(ev.Any(e => e.T == "fusion")); int now = ev.Count(e => e.T == "match" && e.Int("n") == 3);
            Assert.AreEqual(1, now); Assert.AreEqual(now, ev.Count(e => e.T == "bloomed")); Settle(g); Assert.AreEqual(3 - now, g.team[2].Blooms);
            g = Linnea("bloomown,fusion", Still); g.sg[0] = g.sg[1] = 1; Assert.IsTrue(Rules.SwapGems(g, 0, 1)); Settle(g); Assert.AreEqual(3, g.team[2].Blooms, "no three, nothing spent");
            // Quill's stashed gem, dropped into a line, is the move's swap
            g = Linnea("bloomown", Fused); g.stash = 0; Assert.IsTrue(Rules.PlaceStash(g, 6)); Assert.AreEqual((1, 0), Bloomed(g), "the stashed gem");
        }

        [Test]
        public void ASwapWithoutAThreeKeepsFullBloomAndItLastsIntoTheNextFight()
        {
            // a match of four needs no bloom
            var g = Linnea("bloomown", Fours); Assert.IsTrue(Rules.SwapGems(g, PlayA, PlayB)); Settle(g); Assert.AreEqual(3, g.team[2].Blooms);
            g.team[2].Hp = 0; Set(g, Fused); Assert.IsTrue(Rules.SwapGems(g, 6, 11)); Assert.AreEqual((0, 0), Bloomed(g), "not while she is down"); Assert.AreEqual(3, g.team[2].Blooms); g.team[2].Hp = 1; Set(g, Fused); Assert.IsTrue(Rules.SwapGems(g, 6, 11)); Assert.AreEqual((1, 0), Bloomed(g), "raised, she has them still");
            foreach (string lab in new[] { "", "bloomown" })
            {
                var o = Opt("heropieces," + lab, new[] { 1, 1, 3, 1, 1 }); o.Boss = null; o.Bosses = new[] { 0, 1 }; g = Rules.NewGame(o); Set(g, Still); g.team[2].Blooms = 2; g.boss.Hp = 1; Assert.IsTrue(Rules.SwapGems(g, PlayA, PlayB));
                while (g.stage == 0) Step(g); Assert.LessOrEqual(1, g.team[2].Blooms, "today's rule: the next boss does not take them");
            }
        }

        [Test]
        public void TwoLinneasSpendOneBloomForAMatchAndQuillDoesNotCopyIt()
        {
            var o = Opt("bloomown", new[] { 1, 1, 3, 1, 3 }); o.Team[1] = TeamPick.Pair(2, 3); var g = Rules.NewGame(o); Set(g, Fused); g.team[1].Blooms = g.team[2].Blooms = 3; Assert.IsTrue(Rules.SwapGems(g, 6, 11)); Assert.AreEqual((1, 0), Bloomed(g));
            Assert.AreEqual(2, g.team[1].Blooms, "the first of the two pays"); Assert.AreEqual(3, g.team[2].Blooms); g.team[1].Blooms = g.team[2].Blooms = 0;
            Set(g, Still); Cast(g, 2); Settle(g); g.team[2].Blooms = 0; Set(g, Still); var hit = Cast(g, 4).Single(e => e.T == "bosshit" && e.Int("slot") == 4 && e.Bool("big")).Num("d");
            Assert.Greater(hit, 0); Assert.IsTrue(g.team.All(h => h.Blooms == 0), "Reread repeats her hit, never the blooms");
        }

        [Test]
        public void TheWordsOfFullBloomFollowTheSwitch()
        {
            var d = Data.Heroes[2][3]; var on = KitTrials.Of(d, Lab.Parse("bloomown")); Assert.AreEqual(3, on.Sp.Pow); Assert.AreEqual(0, d.Sp.Rest, "the data is never written");
            foreach (System.Func<HeroDef, string> words in new System.Func<HeroDef, string>[] { Data.SpText, MenuText.Ability }) { StringAssert.DoesNotContain("own swaps", words(d)); StringAssert.Contains("The next 3 matches of three your own swaps make", words(on)); }
            foreach (string lab in new[] { "", "bloomown" }) { var g = Linnea(lab, Still); string tag = null; Presentation.Abilities.Ramps.Tags(g, (t, c) => tag = t); Assert.AreEqual(lab == "" ? "Full Bloom, 3 matches" : "Full Bloom, your next 3 matches", tag); }
        }

        // ---- Lab 'countswap': Tamsin's Countdown repeats a third of the best whole swap ----

        // Tamsin (slot 0) has cast on a board at rest, against a boss with no trait in the way.
        static Game Counting(string lab, int seed = 11, params int[] bosses)
        {
            var o = Opt("countswap," + lab, new[] { 3, 1, 1, 1, 1 }); o.Seed = seed; if (bosses.Length > 0) { o.Boss = null; o.Bosses = bosses; }
            var g = Rules.NewGame(o); Set(g, Fused); Cast(g, 0); Settle(g); g.boss.Hp = g.boss.Max = 1e7; return g;
        }
        static Ramp Count(Game g, int slot = 0) => g.ramps.SingleOrDefault(r => r.Kind == "countdown" && r.H.Slot == slot);
        // One swap on Fused with every bar empty; its gem damage as the boss's plate adds it up.
        // blasts: five specials stand on the board and set each other off.
        static double SwapFor(Game g, List<GameEvent> all = null, bool blasts = false)
        {
            Set(g, Fused); if (blasts) { g.sg[5] = g.sg[20] = g.sg[18] = 1; g.sg[8] = g.sg[23] = 2; } g.boss.Hp = g.boss.Max = 1e7; double was = g.dealt; Assert.IsTrue(Rules.SwapGems(g, 6, 11)); var ev = new List<GameEvent>();
            while (g.res != null && !g.over) { ev.AddRange(Step(g)); foreach (var h in g.team) { h.Charge = 0; h.Queued = false; } g.queue.Clear(); }
            all?.AddRange(ev); return ev.Where(e => e.T == "bosshit" && !(e.Bool("big") && e.Int("slot") == 0)).Sum(e => e.Num("d"));
        }

        [Test]
        public void CountdownKeepsAThirdOfTheBestWholeSwap()
        {
            foreach (string lab in new[] { "", "combo" })
            {
                int kept = 0, least = 0, most = 0, longer = 0;
                for (int seed = 1; seed <= 40; seed++)
                {
                    var g = Counting(lab, seed); g.vuln = 0; var r = Count(g); double a = r.H.Atk * g.atkMul, best = 0; Assert.AreEqual(1 / 3.0, r.Per, 1e-12); Assert.AreEqual(9, r.N); Assert.AreEqual(20, r.Cap); if (seed % 2 == 0) { r.Base = 1; r.Cap = seed % 4 == 0 ? 3 : 20; } var ev = new List<GameEvent>();
                    for (int i = 1; i <= 3; i++)
                    {
                        ev.Clear(); double sum = SwapFor(g, ev, (seed + i) % 3 == 0); if (ev.Any(e => e.T == "chain")) longer++; if (sum > best * 1.0001 + 3) best = sum;
                        var grow = ev.Where(e => e.T == "ramp" && e.Str("op") == "grow" && e.Str("kind") == "countdown").ToList(); Assert.LessOrEqual(grow.Count, 1, "once a swap, when it has come to rest"); if (grow.Count == 1) { kept++; Assert.AreEqual(i, grow[0].Int("swap")); Assert.AreEqual(i, r.Kept); }
                    }
                    Assert.IsNull(Count(g), "three moves"); Assert.AreEqual(best / 3, r.Top, 3, "a third of all of it, " + lab + " seed " + seed);
                    double want = System.Math.Min(r.Cap * a, System.Math.Max(r.Base * a, r.Top)); Assert.AreEqual(want, ev.Last(e => e.T == "bosshit" && e.Bool("big") && e.Int("slot") == 0).Num("d"), 1); if (r.Top <= r.Base * a) least++; if (r.Top >= r.Cap * a) most++;
                }
                Assert.Greater(kept, 0, "test boards: none kept"); Assert.Greater(least, 0); Assert.Greater(most, 0); Assert.Greater(longer, 0, "a chain counts whole");
            }
        }

        [Test]
        public void TheSumIsBeforeTheBossesOwnMultipliers()
        {
            // the same swap on a dazed boss: half as much again lands, the same third is kept, and the daze counts once when it lands again
            var g = Counting("combo"); double plain = SwapFor(g); double top = Count(g).Top; g = Counting("combo"); g.vuln = 99; double more = SwapFor(g); Assert.Greater(more, plain * 1.1); Assert.AreEqual(top, Count(g).Top, 1e-6);
        }

        [Test]
        public void AbilitiesAndTheEchoItselfAreNotPartOfASwap()
        {
            var g = Counting(""); var r = Count(g); g.team[3].Sp = new SpDef { Name = "Test", Kind = "nuke", Hit = 90 }; Cast(g, 3); Settle(g); Assert.AreEqual(0, r.Top, "a cast at rest"); Assert.AreEqual(0, r.Swaps);
            // cast in the middle of the swap's chain: the swap keeps its own gems only
            Set(g, Fused); Assert.IsTrue(Rules.SwapGems(g, 6, 11)); double gems = 0; while (g.res.Chain == 0) gems += Step(g).Where(e => e.T == "bosshit").Sum(e => e.Num("d")); g.team[3].Queued = true; g.queue.Add(3);
            var ev = Settle(g); Assert.IsTrue(ev.Any(e => e.T == "special")); gems += ev.Where(e => e.T == "bosshit" && !e.Bool("big")).Sum(e => e.Num("d")); Assert.AreEqual(gems / 3, r.Top, 5); Assert.AreEqual(1, r.Swaps);
            // two Tamsins: each keeps the swap for herself, and the first one's blast is nothing to the second
            var o = Opt("countswap", new[] { 3, 1, 1, 1, 1 }); o.Team[1] = TeamPick.Pair(0, 3); g = Rules.NewGame(o); Set(g, Still); Cast(g, 0); Settle(g); Cast(g, 1); Settle(g); g.boss.Hp = 1e7; var one = Count(g); var two = Count(g, 1); one.Left = 1; SwapFor(g);
            Assert.IsNull(Count(g)); Assert.AreEqual(one.Top, two.Top); Assert.AreEqual(1, two.Swaps); double had = two.Top; Set(g, Still); Settle(g); Assert.AreEqual(had, two.Top);
        }

        [Test]
        public void TheSwapSheWasCastInIsNotCounted()
        {
            var g = New("countswap", new[] { 3, 1, 1, 1, 1 }); Set(g, Fused); g.boss.Hp = 1e7; Assert.IsTrue(Rules.SwapGems(g, 6, 11)); while (g.res.Chain == 0) Step(g); g.team[0].Queued = true; g.queue.Add(0); Settle(g);
            var r = Count(g); Assert.IsNotNull(r); Assert.AreEqual(0, r.Swaps); Assert.AreEqual(0, r.Top); Assert.AreEqual(3, r.Left); Assert.IsFalse(r.Late); SwapFor(g); Assert.AreEqual(1, r.Swaps); Assert.Greater(r.Top, 0);
        }

        [Test]
        public void CountdownEndsEarlyOnAKillIsLostWithTamsinAndDoesNotReachTheNextBoss()
        {
            // the swap leaves the boss with less than her hit: it lands at once
            var g = Counting(""); Set(g, Fused); var r = Count(g); double sum = 0; { var t = Counting(""); sum = SwapFor(t); }
            Set(g, Fused); g.boss.Hp = sum + 9 * r.H.Atk * g.atkMul - 2; foreach (var h in g.team) h.Charge = 0; Assert.IsTrue(Rules.SwapGems(g, 6, 11)); Settle(g); Assert.IsTrue(g.over && g.won); Assert.Greater(r.Left, 0);
            g = Counting(""); SwapFor(g); g.team[0].Hp = 1; g.team[0].Shield = 0; g.boss.Kind = "sweep"; g.boss.Timer = 1; g.pendTick = 1; Settle(g); Assert.LessOrEqual(g.team[0].Hp, 0, "test boss"); Assert.IsNull(Count(g));
            // the swap that beats a boss gives the next one nothing
            g = Counting("", 11, 0, 1); Set(g, Fused); g.boss.Hp = 1; Assert.IsTrue(Rules.SwapGems(g, 6, 11)); while (g.stage == 0) Step(g); Assert.IsNull(Count(g)); if (g.res != null) Assert.AreEqual(0, g.res.Raw);
        }

        [Test]
        public void RereadRepeatsWhatTheCountdownReallyLanded()
        {
            var o = Opt("countswap", new[] { 3, 1, 1, 1, 3 }); var g = Rules.NewGame(o); Assert.AreEqual("reread", g.team[4].Sp.Kind); Set(g, Fused); Cast(g, 0); Settle(g); var r = Count(g); r.Left = 1; r.Top = 14 * r.H.Atk * g.atkMul; Set(g, Fused); g.boss.Hp = 1e7; foreach (var h in g.team) h.Charge = -99;
            Assert.IsTrue(Rules.SwapGems(g, 6, 11)); Settle(g); Assert.IsNull(Count(g)); Assert.AreEqual(14 * r.H.Atk * g.atkMul, g.last.Hit, 1e-6, "what landed, not the whole swap"); Assert.AreEqual("countdown", g.last.Kind);
        }

        [Test]
        public void TheTagSaysWhichSwapItKeptAndShowsNoNumberBeforeOne()
        {
            string Tag(Game x) { string t = null; Presentation.Abilities.Ramps.Tags(x, (s, c) => t = t ?? s); return t; }
            var g = Counting(""); var r = Count(g); double a = r.H.Atk * g.atkMul; Assert.AreEqual("Countdown, no swap kept yet, 3 moves", Tag(g)); r.Swaps = 1; r.Left = 2; Assert.AreEqual("Countdown 9x (the least), 2 moves", Tag(g)); r.Swaps = r.Kept = 2; r.N = 14; r.Left = 1; Assert.AreEqual("Countdown 14x (swap 2), 1 move", Tag(g));
            var d = Data.Heroes[0][3]; var on = KitTrials.Of(d, Lab.Parse("countswap")); Assert.AreEqual(0, d.Sp.Pow, "the data is never written"); Assert.AreEqual(1 / 3.0, KitTrials.CountShare, "the words say a third");
            foreach (System.Func<HeroDef, string> words in new System.Func<HeroDef, string>[] { Data.SpText, MenuText.Ability }) { StringAssert.Contains("hardest hit", words(d)); StringAssert.Contains("a third of your best swap", words(on)); StringAssert.Contains("9x", words(on)); StringAssert.Contains("20x", words(on)); }
        }

        // ---- the first chapter's 'noblasts' and the pieces and abilities that make blasts ----

        [Test]
        public void NoBlastsHoldsBackWhatMatchesLeaveAndNotWhatHeroesMake()
        {
            foreach (string held in new[] { "", "noblasts," })
            {
                // Vessa's Anvil, the measure: her blast is left either way
                var g = Bombs(held + "bombonce", (1, 1)); var ev = Clear(g, 1); Assert.AreEqual(1, Left(ev, "anvil"), held); Assert.AreEqual(1, ev.Count(e => e.T == "born"), held + ": Anvil's blast");
                // Tamsin's Short Fuse: the bomb is laid, and goes off with the next swap
                Clear(g, 0); int at = g.fuses.Single(); Set(g, Fused); Assert.IsTrue(Rules.SwapGems(g, 6, 11)); Assert.IsTrue(Settle(g).Any(e => e.T == "blast" && e.Int("at") == at && e.Int("kind") == 1), held + ": the bomb");
                // Halda's Fathom Drop leaves no blast of its own: it breaks the bottom two rows, and one that lies there goes off
                g = New("heropieces," + held, new[] { 1, 3, 1, 1, 1 }); Assert.AreEqual("fathom", g.team[1].Sp.Kind); Set(g, Still); g.sg[17] = 1; Cast(g, 1); while (g.res != null && g.res.Chain == 0) { ev = Step(g); }
                Assert.IsTrue(ev.Any(e => e.T == "blast" && e.Int("kind") == 6), held + ": the rows"); Assert.IsTrue(ev.Any(e => e.T == "blast" && e.Int("kind") == 1), held + ": the blast in them"); Assert.IsFalse(ev.Any(e => e.T == "born"));
                // a match of four leaves one only when they are not held back, and Linnea's bloom is not spent on a blast that cannot come
                g = New("heropieces," + held, new[] { 1, 1, 3, 1, 1 }); Set(g, Fours); g.team[2].Blooms = 3; Assert.IsTrue(Rules.SwapGems(g, PlayA, PlayB)); ev = Step(g); Assert.AreEqual(held == "" ? 1 : 0, ev.Count(e => e.T == "born"), held + ": a match of four");
                Set(g, Fused); g.res = null; Assert.IsTrue(Rules.SwapGems(g, 6, 11)); ev = Step(g); Assert.AreEqual(held == "" ? 1 : 0, ev.Count(e => e.T == "bloomed"), held + ": Full Bloom"); Assert.AreEqual(held == "" ? 2 : 3, g.team[2].Blooms);
            }
        }

        // ---- heroes the bots found under their Common (29 Dec, docs/hero-roster.md "The ladder by bots") ----

        [Test]
        public void OskaBitesThreeTimesAsHardAndStandsLonger()
        {
            foreach (var (lab, bite, big, hp) in new[] { ("", 1.0, 3.0, 120.0), ("oskabite", 3.0, 9.0, 150.0) })
            {
                double Shot(List<GameEvent> ev, bool isBig) => ev.Where(e => e.T == "bosshit" && e.Int("slot") == 1 && e.Bool("big") == isBig).Max(e => e.Num("d"));
                var g = OskaIn("heropieces," + lab, null, Fours); Quiet(g); Assert.AreEqual(hp, g.team[1].Max, lab); Assert.AreEqual(hp, g.team[1].Hp, lab);
                Wait(g); var ev = Swap(g, PlayA, PlayB); Assert.AreEqual(1, Shark(ev, "bite").Count, "test board"); Assert.AreEqual(g.team[1].Atk * big, Shot(ev, true), 1, "the big bite, '" + lab + "'");
                // the first bite, as a Tide match through it clears his gem in cell 12
                g = OskaIn("heropieces," + lab, null, new[] { "02134", "23401", "10123", "12140", "00312" }, (1, 12)); g.gems[7] = 4; g.gems[6] = 1; g.gems[2] = 1; Quiet(g); ev = Swap(g, 6, 7);
                int at = ev.FindIndex(e => e.Str("key") == "ambush"); Assert.GreaterOrEqual(at, 0, "test board"); Assert.AreEqual(g.team[1].Atk * bite, ev.Skip(at).First(e => e.T == "bosshit").Num("d"), 1.01, "the first bite, '" + lab + "'");
                Assert.AreEqual(120, Data.Heroes[1][2].Hp, "the data is never written");
                Assert.AreSame(Data.Heroes[1][1], KitTrials.Of(Data.Heroes[1][1], Lab.Parse(lab)), "nobody else changes");
            }
        }

        [Test]
        public void MirelsBuoyAndHerWaveAreTwiceAsStrong()
        {
            foreach (var (lab, heal, hit) in new[] { ("", 0.1, 5.0), ("mirelbuoy", 0.2, 10.0) })
            {
                // Vessa's column drops: Mirel's gem in 15 falls to the bottom row
                var g = New("heropieces," + lab, new[] { 1, 1, 1, 1, 1 }); Set(g, Still, (1, 15)); Quiet(g); foreach (var h in g.team) h.Hp = h.Max * 0.3; g.team[3].Hp = 0;
                Assert.IsTrue(Rules.SwapGems(g, PlayA, PlayB)); var ev = Settle(g); Assert.AreEqual(1, ev.Count(e => e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == "buoy"), "test board: she reaches the bottom row");
                foreach (var h in g.team) Assert.AreEqual(h.Slot == 3 ? 0 : h.Max * (0.3 + heal), h.Hp, 1e-6, h.Name + " with '" + lab + "'");
                g = New(lab, new[] { 1, 1, 1, 1, 1 }); Set(g, Still); Quiet(g); foreach (var h in g.team) h.Hp = h.Max * 0.3; ev = Cast(g, 1);
                Assert.AreEqual(JsMath.Round(g.team[1].Atk * hit), ev.First(e => e.T == "bosshit").Num("d"), 1, "the hit of the wave"); Assert.AreEqual(g.team[0].Max * 0.5, g.team[0].Hp, 1e-6, "its heal is the same");
                var l = Lab.Parse(lab); StringAssert.Contains(heal == 0.2 ? "20%" : "10%", (KitTrials.Piece("Mirel Tidecall", null, l) ?? Data.PiecePowerOf("Mirel Tidecall")).Text); StringAssert.Contains(hit + "x", Data.SpText(KitTrials.Of(Data.Heroes[1][1], l)));
                Assert.AreEqual("spring", KitTrials.Piece("Mirel Tidecall", Data.PieceOption("Mirel Tidecall", "spring"), l).Key, "Spring stays Spring"); Assert.AreEqual(5, Data.Heroes[1][1].Sp.Hit, "the data is never written");
            }
        }

        // ---- the bots: 400 fights a row, same seeds, each switch alone against off, then all four (docs/hero-roster.md) ----

        // Colours are free here so that one team can field all four heroes; the other rows field the hero the switch is about.
        static readonly (string name, TeamPick[] team, string[] labs)[] BotRows =
        {
            ("Pell's team (Vessa, Pell, Moss, Sola, Wren)", TeamPick.Picks(1, 0, 0, 1, 1), new[] { "", "twocolour", "tideheal", "rallyless", "twocolour,tideheal,rallyless" }),
            ("Mirel's team (Vessa, Mirel, Moss, Sola, Wren)", TeamPick.Picks(1, 1, 0, 1, 1), new[] { "", "tideheal", "rallyless", "twocolour,tideheal,rallyless" }),
            ("Oska's team (Vessa, Oska, Moss, Sola, Wren)", TeamPick.Picks(1, 2, 0, 1, 1), new[] { "", "rallyless", "twocolour,tideheal,rallyless" }),
            ("All four (Free picks: Vessa, Pell, Mirel, Oska, Moss)", new[] { TeamPick.Pair(0, 1), TeamPick.Pair(1, 0), TeamPick.Pair(1, 1), TeamPick.Pair(1, 2), TeamPick.Pair(2, 0) }, new[] { "freepick", "freepick,twocolour,tideheal,rallyless" }),
            ("Tamsin's team (Tamsin, Mirel, Moss, Sola, Wren)", TeamPick.Picks(3, 1, 0, 1, 1), new[] { "", "bombonce", "countswap", "bombonce,countswap" }),
            ("Linnea's team (Vessa, Mirel, Linnea, Sola, Wren)", TeamPick.Picks(1, 1, 3, 1, 1), new[] { "", "bloomown" }),
        };
        [Test, Explicit]
        public void KitBotReport()
        {
            var def = HeroesSettings.CreateWithCodeDefaults(); string lab = string.Join(",", Data.LabSwitches.Where(w => def.DefaultBool(w.Key)).Select(w => w.Key));
            const int n = 400; var lines = new List<string> { n + " fights a row, seeds 9001 + 31 s, the four bosses in turn, one fight each. Bot: PlayerBot, 2 samples a move. Defaults: " + lab }; System.IO.Directory.CreateDirectory("_run");
            var jobs = new List<(string name, string team, string lab, TeamPick[] picks)>(); foreach (var r in BotRows) foreach (var l in r.labs) jobs.Add((l == "" || l == "freepick" ? "off" : l.Replace("freepick,", ""), r.name, l, r.team));
            string last = null;
            foreach (var job in jobs)
            {
                var rows = new Tally[n]; System.Threading.Tasks.Parallel.For(0, n, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 8 }, s => rows[s] = Play(lab + "," + job.lab, 9001 + 31 * s, s % 4, job.picks));
                if (job.team != last) { lines.Add(""); lines.Add(job.team); last = job.team; }
                lines.Add(Tally.Line(job.name, rows)); System.IO.File.WriteAllLines("_run/kit-bot.txt", lines);
            }
        }
        sealed class Tally
        {
            public bool won; public int made, swaps, fours, laid, relaid, bites, lostSwap, lostFell, lostBoss, twice, wet, rallies, rallied, tides, tideMatches, nets, netMatches, clears, tideNew, own0, own1, own2, own3, waitSwaps, offered; public int bombs, counts, countLeast, countMost, countEarly, countLost, blooms, bloomsOwn, bloomCasts; public double countSum, bossTurns; public double chain, dealt, biteDealt, tideHeal, netHeal, mirel, low = 1; public int chainMoves;
            public static string Line(string name, Tally[] r)
            {
                double S(System.Func<Tally, double> f) => r.Sum(f); double P(double a, double b) => b > 0 ? 100 * a / b : 0; double D(double a, double b) => b > 0 ? a / b : 0; int n = r.Length;
                double wins = S(x => x.won ? 1 : 0), won = System.Math.Max(1, wins);
                string o = "  " + name + ": won " + P(wins, n).ToString("0.0") + "%, moves in won fights " + (S(x => x.won ? x.made : 0) / won).ToString("0.0") + ", chain " + D(S(x => x.chain), S(x => x.chainMoves)).ToString("0.00") + ", swaps of 4+ " + P(S(x => x.fours), S(x => x.swaps)).ToString("0.0") + "%";
                if (S(x => x.laid) > 0) o += "; ambushes laid " + S(x => x.laid) + " (" + D(S(x => x.laid), n).ToString("0.0") + " a fight), big bites " + S(x => x.bites) + " (" + P(S(x => x.bites), S(x => x.laid)).ToString("0.0") + "% landed; left on a swap " + S(x => x.lostSwap) + ", Oska fell " + S(x => x.lostFell) + ", next boss " + S(x => x.lostBoss) + "; a match of 4+ was on offer on " + P(S(x => x.offered), S(x => x.waitSwaps)).ToString("0.0") + "% of the swaps with a shark waiting), cleared while one waited " + S(x => x.relaid) + ", both bites " + P(S(x => x.biteDealt), S(x => x.dealt)).ToString("0.0") + "% of all damage";
                if (S(x => x.wet) > 0) o += "; matches through Pell's water " + D(S(x => x.wet), n).ToString("0.0") + " a fight, steps where the gem was in two matches " + D(S(x => x.twice), n).ToString("0.00") + " a fight";
                if (S(x => x.rallies) > 0) o += "; Rally " + D(S(x => x.rallies), n).ToString("0.0") + " a fight, sets off " + D(S(x => x.rallied), S(x => x.rallies)).ToString("0.00") + " heroes, two or more at once " + P(S(x => x.clears), S(x => x.rallies)).ToString("0.0") + "%";
                if (S(x => x.tides) > 0) o += "; High Tide " + D(S(x => x.tides), n).ToString("0.0") + " a fight, " + D(S(x => x.tideMatches), S(x => x.tides)).ToString("0.00") + " matches stand after each" + (S(x => x.tideNew) > 0 ? " and " + D(S(x => x.tideNew), S(x => x.tides)).ToString("0.00") + " of them are the wave's own (none " + P(S(x => x.own0), S(x => x.tides)).ToString("0.0") + "%, one " + P(S(x => x.own1), S(x => x.tides)).ToString("0.0") + "%, two " + P(S(x => x.own2), S(x => x.tides)).ToString("0.0") + "%, three or more " + P(S(x => x.own3), S(x => x.tides)).ToString("0.0") + "%)" : "") + ", heals " + P(S(x => x.tideHeal), S(x => x.tides)).ToString("0.0") + "%";
                if (S(x => x.nets) > 0) o += "; Cast Net " + D(S(x => x.nets), n).ToString("0.0") + " a fight, " + D(S(x => x.netMatches), S(x => x.nets)).ToString("0.00") + " matches each, heals " + P(S(x => x.netHeal), S(x => x.nets)).ToString("0.0") + "%";
                if (S(x => x.bombs) > 0) o += "; bombs " + D(S(x => x.bombs), n).ToString("0.00") + " a fight, " + D(S(x => x.bombs), S(x => x.bossTurns)).ToString("0.00") + " for each boss attack";
                if (S(x => x.counts) > 0) o += "; Countdown landed " + D(S(x => x.counts), n).ToString("0.00") + " a fight (" + D(S(x => x.countLost), n).ToString("0.00") + " lost), mean " + D(S(x => x.countSum), S(x => x.counts)).ToString("0.0") + " attacks, at the least " + P(S(x => x.countLeast), S(x => x.counts)).ToString("0.0") + "%, at the most " + P(S(x => x.countMost), S(x => x.counts)).ToString("0.0") + "%, early for the kill " + P(S(x => x.countEarly), S(x => x.counts)).ToString("0.0") + "%";
                if (S(x => x.bloomCasts) > 0) o += "; Full Bloom " + D(S(x => x.bloomCasts), n).ToString("0.00") + " a fight, blooms used " + D(S(x => x.blooms), n).ToString("0.00") + " of " + D(3 * S(x => x.bloomCasts), n).ToString("0.00") + ", on own swaps " + P(S(x => x.bloomsOwn), S(x => x.blooms)).ToString("0.0") + "%";
                return o;
            }
        }
        static int[] Traded(int[] gems, int a, int b) { var o = (int[])gems.Clone(); o[a] = gems[b]; o[b] = gems[a]; return o; }
        static bool FourOnOffer(Game g)
        {
            for (int j = 0; j < 25; j++) foreach (int b in new[] { j % 5 < 4 ? j + 1 : -1, j < 20 ? j + 5 : -1 })
                if (b >= 0 && !Rules.FixedCell(g, j) && !Rules.FixedCell(g, b) && Rules.FindGroups(g, Traded(g.gems, j, b), g.piece, g.hpc != null ? Rules.SwappedHpc(g.hpc, j, b) : null).Any(x => x.Cells.Count >= 4)) return true;
            return false;
        }
        static Tally Play(string lab, int seed, int boss, TeamPick[] team)
        {
            var t = new Tally(); int cur = 0; bool first = false; int rest = -1; bool ownStep = false; Ramp count = null; int stage = 0, turns = 0; var bot = new PlayerBot { Lab = Lab.Parse(lab), Boss = boss, Samples = 2 };
            bot.AfterStep = g =>
            {
                // the event order: a swap, then its step's matches; a special and what it set off come in one step
                bool swap = g.ev.Any(e => e.T == "swap"); if (swap) { if (cur > 0) { t.chain += cur; t.chainMoves++; } cur = 0; first = true; t.swaps++; if (rest >= 0) { t.waitSwaps++; t.offered += rest; } rest = -1; }
                if (Rules.CanSwap(g)) rest = g.hpAmbush == 0 ? -1 : FourOnOffer(g) ? 1 : 0;
                if (g.res != null) cur = System.Math.Max(cur, g.res.Chain);
                var m = g.ev.Where(e => e.T == "match").ToList();
                if (m.Count > 0 && first) { if (m.Any(e => e.Int("n") >= 4)) t.fours++; first = false; }
                if (m.Count > 1 && m.Sum(e => e.Ints("cells").Count) > m.SelectMany(e => e.Ints("cells")).Distinct().Count()) t.twice++;
                bool bite = false;
                if (g.stage == stage) t.bossTurns += System.Math.Max(0, g.boss.N - turns); stage = g.stage; turns = g.boss.N;
                foreach (var e in g.ev)
                {
                    if (e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == "shortfuse") t.bombs++;
                    if (e.T == "bloomed") { t.blooms++; if (ownStep) t.bloomsOwn++; }
                    if (e.T == "special" && e.Str("kind") == "blossom") t.bloomCasts++;
                    if (e.T == "ramp" && e.Str("kind") == "countdown" && e.Str("op") == "lost") t.countLost++;
                    // what it held, not the rounded number on the bomb
                    if (e.T == "ramp" && e.Str("kind") == "countdown" && e.Str("op") == "end" && count != null)
                    { double a = count.H.Atk * g.atkMul, x = count.Top / a; t.counts++; t.countSum += System.Math.Min(count.Cap, System.Math.Max(count.Base, x)); if (x <= count.Base) t.countLeast++; if (x >= count.Cap) t.countMost++; if (count.Left > 0) t.countEarly++; }
                    if (e.T == "bosshit") { t.dealt += e.Num("d"); if (bite) t.biteDealt += e.Num("d"); bite = false; }
                    if (e.T == "hpiece" && e.Str("op") == "power" && e.Str("key") == "ambush") { if (e.Bool("laid")) t.laid++; else t.relaid++; bite = true; }
                    if (e.T == "hpiece" && e.Str("op") == "ambush") { string w = e.Str("what"); if (w == "bite") { t.bites++; bite = true; } else if (w == "swap") t.lostSwap++; else if (w == "fell") t.lostFell++; else t.lostBoss++; }
                    if (e.T != "special") continue;
                    var h = g.team[e.Int("slot")];
                    if (h.Sp.Kind == "rally") { int k = g.ev.Count(x => x.T == "ready" && x.Int("slot") != h.Slot); t.rallies++; t.rallied += k; if (k >= 2) t.clears++; }
                    if (h.Sp.Kind == "hightide") { t.tides++; t.tideMatches += e.Int("n"); if (e.Has("heals")) { int k = e.Int("heals"); t.tideNew += k; if (k == 0) t.own0++; else if (k == 1) t.own1++; else if (k == 2) t.own2++; else t.own3++; } t.tideHeal += g.last.Heal; }
                    if (h.Sp.Kind == "castnet") { t.nets++; t.netMatches += e.Int("n"); t.netHeal += g.last.Heal; }
                }
                count = g.ramps.Find(x => x.Kind == "countdown") ?? count;
            };
            // the water's matches are counted on the board as the step finds it, before it clears
            bot.BeforeStep = g => { ownStep = g.res != null && g.res.Chain == 0 && g.res.A >= 0; int w = -1; if (g.hpc != null && g.res != null && g.res.T <= 0) foreach (var h in g.team) if (h.Sp.Kind == "castnet") w = Rules.GlowCell(g, h.Slot); if (w >= 0) t.wet += Rules.FindGroups(g).Count(x => x.Cells.Contains(w)); };
            var r = bot.Run(seed, team); if (cur > 0) { t.chain += cur; t.chainMoves++; } t.won = r.won; t.made = r.made; return t;
        }
    }
}
