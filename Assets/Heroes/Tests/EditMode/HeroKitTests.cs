using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Heroes.Logic;
using Heroes.Presentation;
using UnityEngine;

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

        [Test]
        public void TheProvenLabKitsAreTheDefaults()
        {
            var g = Rules.NewGame(Opt(TeamPick.Picks(1, 0, 1, 1, 1), "heropieces"));
            Assert.AreEqual("kiln", g.team[0].Sp.Kind); Assert.AreEqual("castnet", g.team[1].Sp.Kind); Assert.AreEqual("wall", g.team[2].Sp.Kind);
            Assert.AreEqual("afterimage", Rules.PowerOf(g.team[4]).Key);
        }

        // A save from when these were Lab choices names them; the names are gone from the lists, and the default is the same ability.
        [Test]
        public void SavedPicksOfTheNewDefaultsStillLandOnThem()
        {
            const string prefix = "test.kits.";
            var s = new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), prefix);
            try
            {
                PlayerPrefs.SetString(prefix + SettingsStore.PrefAbilities, "{\"" + HeroesSettings.AbilityKey("Vessa Coalheart") + "\":\"kiln\",\"" + HeroesSettings.AbilityKey("Thorne Mossback") + "\":\"wall\",\""
                    + HeroesSettings.AbilityKey("Pell Shoreling") + "\":\"castnet\",\"" + HeroesSettings.PieceKey("Wren Gloamweaver") + "\":\"afterimage\"}");
                s.Load();
                var o = Opt(TeamPick.Picks(1, 0, 1, 1, 1), "heropieces"); o.Abilities = AbilityChoices.Picks(s); o.Pieces = AbilityChoices.Pieces(s);
                var g = Rules.NewGame(o);
                CollectionAssert.AreEqual(new[] { "kiln", "castnet", "wall" }, g.team.Take(3).Select(h => h.Sp.Kind)); Assert.AreEqual("afterimage", Rules.PowerOf(g.team[4]).Key);
            }
            finally { s.DeleteSaved(); }
        }

        [Test]
        public void WhatTheyReplacedStaysInTheLab()
        {
            foreach (var (hero, id) in new[] { ("Vessa Coalheart", "nuke"), ("Thorne Mossback", "shield"), ("Pell Shoreling", "siphon"), ("Mirel Tidecall", "swell") }) Assert.AreEqual(id, AbilitySets.VariantOf(hero, id).sp.Kind);
            Assert.IsNotNull(Data.PieceOption("Wren Gloamweaver", "moth")); Assert.IsNotNull(Data.PieceOption("Wren Gloamweaver", "thread"));
        }

        // ---- the new rules ----

        // No match, and none after High Tide turns it either.
        static readonly string[] Still = { "01234", "23401", "40123", "12040", "00312" };
        // Vessa, Mirel, Thorne, Sola and Wren with their hero pieces, on this board, against a boss that waits.
        static Game On(string[] rows, params (int slot, int cell)[] at)
        {
            var g = Rules.NewGame(Opt(TeamPick.Picks(1, 1, 1, 1, 1), "heropieces")); Set(g, rows, at); return g;
        }
        static void Set(Game g, string[] rows, params (int slot, int cell)[] at)
        {
            g.ev.Clear(); g.boss.Timer = 999; g.boss.Hp = g.boss.Max = 1e7; g.queue.Clear(); g.hpq.Clear();
            for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; g.hpc[j] = -1; }
            foreach (var (slot, cell) in at) { Assert.AreEqual(g.team[slot].C, g.gems[cell], "wrong colour at " + cell); g.hpc[cell] = slot; }
            foreach (var h in g.team) { h.Charge = 0; h.Queued = false; if (Rules.HeroCell(g, h.Slot) < 0) { g.hpq.Add(h.Slot); g.hpIn[h.Slot] = 99; } }
            Assert.AreEqual(0, Rules.FindGroups(g).Count, "the test board starts with a match");
        }
        static List<GameEvent> Step(Game g) { g.ev.Clear(); Rules.Step(g, Dt); return g.ev.ToList(); }
        static List<GameEvent> Settle(Game g)
        {
            var o = new List<GameEvent>(); for (int i = 0; i < 6000 && !g.over && !(Rules.BoardFree(g) && g.pendTick == 0); i++) o.AddRange(Step(g)); return o;
        }
        static void Full(Game g, int slot) { g.team[slot].Queued = true; g.queue.Add(slot); }
        // The bar fills and the ability goes off: every event up to and with the step it lands in.
        static List<GameEvent> Cast(Game g, int slot)
        {
            Full(g, slot); var o = new List<GameEvent>();
            for (int i = 0; i < 600; i++) { o.AddRange(Step(g)); if (o.Any(e => e.T == "special")) return o; }
            Assert.Fail("the cast never landed"); return o;
        }
        static string Col(Game g, int c) => string.Concat(Enumerable.Range(0, 5).Select(r => g.gems[r * 5 + c]));

        [Test]
        public void HighTideBringsTheBottomRowRoundToTheTop()
        {
            var g = On(Still, (1, 23), (0, 0)); foreach (var h in g.team) h.Hp = h.Max * 0.3; g.team[3].Hp = 0; g.sg[20] = 1;
            var ev = Cast(g, 1); var sp = ev.Single(e => e.T == "special"); Assert.AreEqual("hightide", sp.Str("kind")); Assert.AreEqual(0, sp.Int("n"));
            Assert.AreEqual("0031201234234014012312040", string.Concat(g.gems.Select(k => k.ToString())));
            Assert.AreEqual(1, g.sg[0], "the blast went round with its gem"); Assert.AreEqual(3, Rules.HeroCell(g, 1), "so did her piece"); Assert.AreEqual(5, Rules.HeroCell(g, 0));
            Assert.IsFalse(ev.Any(e => e.T == "blast"), "moving sets nothing off");
            var fall = ev.Single(e => e.T == "fall").Ints("fall"); for (int j = 0; j < 25; j++) Assert.AreEqual(j < 5 ? -4 : 1, fall[j]);
            foreach (var h in g.team) Assert.AreEqual(h.Slot == 3 ? 0 : h.Max * 0.5, h.Hp, 1e-6, h.Name + ": the standing heal, the fallen stay down");
            Assert.AreEqual(JsMath.Round(g.team[1].Atk * 5), ev.First(e => e.T == "bosshit").Num("d"), 1);
            Settle(g); Assert.IsTrue(Rules.BoardFree(g));
        }

        [Test]
        public void HighTideLeavesColumnsThatCannotMoveAndMatchesBecomeLinks()
        {
            var g = On(Still); string c1 = Col(g, 1), c2 = Col(g, 2), c3 = Col(g, 3); g.ice[7] = 3; g.piece[1] = new Piece { K = "shell", N = 2 }; g.piece[23] = new Piece { K = "lock", N = 2 };
            var sp = Cast(g, 1).Single(e => e.T == "special"); CollectionAssert.AreEqual(new[] { 0, 4 }, sp.Ints("cols"));
            Assert.AreEqual(c1, Col(g, 1)); Assert.AreEqual(c2, Col(g, 2)); Assert.AreEqual(c3, Col(g, 3)); Assert.AreEqual("00241", Col(g, 0));
            // nothing can turn: she still hits and heals
            g = On(Still); for (int j = 10; j < 15; j++) g.ice[j] = 3; g.team[0].Hp = 10; var ev = Cast(g, 1); Assert.IsFalse(ev.Any(e => e.T == "fall")); Assert.Greater(g.team[0].Hp, 10); Assert.IsTrue(ev.Any(e => e.T == "bosshit"));
            // three Ember line up in the first column: a link that fills Vessa's bar, and her own cast follows
            g = On(new[] { "01234", "03401", "40123", "12040", "00312" }); g.team[0].Charge = g.team[0].Need - 0.5; ev = Cast(g, 1); Assert.AreEqual(1, ev.Single(e => e.T == "special").Int("n"));
            ev = Settle(g); Assert.IsTrue(ev.Any(e => e.T == "special" && e.Str("kind") == "kiln"), "a bar filled by the turn goes off");
        }

        [Test]
        public void HighTideDoesNothingOnceSheHasFallen()
        {
            var g = On(Still); Full(g, 1); g.team[1].Hp = 0; var ev = Settle(g); Step(g);
            Assert.IsFalse(ev.Any(e => e.T == "special" || e.T == "fall")); Assert.AreEqual("02410", Col(g, 0));
        }

        // A log's header as PlayRecorder writes it. old: without the defaults, as every log before 21 Dec 2026.
        static PlayLogData Head(GameOptions o, bool old)
        {
            var dir = Path.Combine(Path.GetTempPath(), "heroes-kit-tests-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var file = new PlayLogFile(dir, "a.jsonl"); new PlayRecorder(Rules.NewGame(o), file).Header(o, Dt, null);
                var d = PlayReplay.Load(file.Path); if (old) d.Head.Remove("defaults"); return d;
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        [Test]
        public void OldLogsKeepTheDefaultsOfTheirDay()
        {
            var o = Opt(TeamPick.Picks(1, 1, 1, 1, 1), "heropieces"); var d = Head(o, true);
            foreach (var x in (List<object>)d.Head["team"])
            { var h = (Dictionary<string, object>)x; h["kind"] = Data.FormerOf((string)h["name"]).Sp.Kind; }
            var g = Rules.NewGame(PlayReplay.Options(d.Head));
            CollectionAssert.AreEqual(new[] { "nuke", "swell", "shield", "frenzy", "banish" }, g.team.Select(h => h.Sp.Kind));
            CollectionAssert.AreEqual(new[] { "anvil", "spring", "bark", "lightfeet", "moth" }, g.team.Select(h => Rules.PowerOf(h).Key));
            Assert.IsTrue(g.team.All(h => h.Need == 10));
        }

        [Test]
        public void NewLogsCarryTheDefaultsTheyWerePlayedWith()
        {
            var o = Opt(TeamPick.Picks(1, 0, 1, 1, 1), "heropieces"); o.Level = 10; o.Rank = 2;
            var a = Rules.NewGame(o); var head = Head(o, false).Head;
            var was = Data.Heroes[0][1]; Data.Heroes[0][1] = was.Clone(); Data.Heroes[0][1].Need = 99; Data.Heroes[0][1].Sp = new SpDef { Name = "Other", Kind = "hex", Hit = 1 };
            Game b; try { b = Rules.NewGame(PlayReplay.Options(head)); } finally { Data.Heroes[0][1] = was; }
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(a.team[i].Need, b.team[i].Need); Assert.AreEqual(a.team[i].Sp.Kind, b.team[i].Sp.Kind); Assert.AreEqual(a.team[i].Sp.Hit, b.team[i].Sp.Hit);
                Assert.AreEqual(Rules.PowerOf(a.team[i]).Key, Rules.PowerOf(b.team[i]).Key);
            }
        }
    }
}
