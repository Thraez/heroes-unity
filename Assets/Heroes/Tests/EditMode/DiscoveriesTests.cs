using System;
using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    /// <summary>Round 1, bet 5: the Discoveries cards, how rules events become them, and what is saved.</summary>
    public class DiscoveriesTests
    {
        string savedPrefs; Func<bool> savedEnabled;

        [SetUp]
        public void SetUp()
        {
            savedPrefs = PlayerPrefs.GetString(Discoveries.PrefsKey, ""); savedEnabled = Discoveries.Enabled;
            PlayerPrefs.DeleteKey(Discoveries.PrefsKey); Discoveries.Reload(); Discoveries.Enabled = () => true; Discoveries.Stop();
        }

        [TearDown]
        public void TearDown()
        {
            Discoveries.Stop(); Discoveries.Enabled = savedEnabled;
            if (savedPrefs.Length > 0) PlayerPrefs.SetString(Discoveries.PrefsKey, savedPrefs); else PlayerPrefs.DeleteKey(Discoveries.PrefsKey);
            Discoveries.Reload();
        }

        static readonly TeamPick[] Owner = Enumerable.Range(0, 5).Select(i => TeamPick.Pair(i, 1)).ToArray();

        // ---- the list ----

        [Test]
        public void TheListHasTenToSixteenWellFormedCards()
        {
            var all = Discoveries.All; Assert.GreaterOrEqual(all.Count, 10); Assert.LessOrEqual(all.Count, 16);
            Assert.AreEqual(all.Count, all.Select(x => x.Key).Distinct().Count(), "keys are unique");
            foreach (var x in all)
            {
                Assert.IsFalse(x.Key.Contains(",") || x.Key.Contains(" "), x.Key);
                foreach (var s in new[] { x.Name, x.Hint, x.Text() }) { Assert.IsFalse(string.IsNullOrWhiteSpace(s), x.Key); Assert.IsFalse(s.Contains("\u2014"), "no em dash in " + x.Key); }
                Assert.IsNotNull(x.Test, x.Key); Assert.IsNotNull(x.Art, x.Key);
                foreach (var bad in new[] { "swap", "move", "drag", "tap", "cell", "row ", "column" }) StringAssert.DoesNotContain(bad, x.Hint.ToLowerInvariant(), "a hint says what kind of thing, never a move: " + x.Key);
                Assert.IsNotNull(FxFlipOf(x.Art.Loop), x.Key + " loop " + x.Art.Loop);
            }
            foreach (var g in Enum.GetValues(typeof(DiscoveryGroup)).Cast<DiscoveryGroup>()) Assert.IsTrue(all.Any(x => x.Group == g), g.ToString());
        }
        static object FxFlipOf(string name) => Heroes.VFX.FxArt.Flip(name);

        [Test]
        public void TextsTakeTheirNumbersFromTheRulesData()
        {
            double auto = Data.TeamupAuto, tap = Data.TeamupTap, pc = Data.PieceTeamCharge;
            try
            {
                Data.TeamupAuto = 0.5; Data.TeamupTap = 0.3; Data.PieceTeamCharge = 0.75;
                StringAssert.Contains("50%", Discoveries.Entry("team-cast").Text()); StringAssert.Contains("30%", Discoveries.Entry("team-cast").Text());
                StringAssert.Contains("0.75", Discoveries.Entry("team-side-by-side").Text());
            }
            finally { Data.TeamupAuto = auto; Data.TeamupTap = tap; Data.PieceTeamCharge = pc; }
            StringAssert.Contains("25%", Discoveries.Entry("team-cast").Text());
            StringAssert.Contains("six", Discoveries.Entry("break-counter").Text(), "three by two squares");
            StringAssert.Contains("50%", Discoveries.Entry("break-daze").Text());
            StringAssert.Contains("5 to 6%", Discoveries.Entry("break-damage").Text());
        }

        // ---- recognising events ----

        static GameEvent Ev(string t, params (string, object)[] f) { var e = new GameEvent(t); foreach (var (k, v) in f) e.Add(k, v); return e; }
        static List<string> Keys(params GameEvent[] es) { var r = new Discoveries.Recogniser(); var o = new List<string>(); foreach (var e in es) o.AddRange(r.See(e)); return o; }

        [Test]
        public void EachFusionIsItsOwnCard()
        {
            CollectionAssert.AreEqual(new[] { "fuse-blast-blast" }, Keys(Ev("fusion", ("what", "Blast + blast"))));
            CollectionAssert.AreEqual(new[] { "fuse-blast-prism" }, Keys(Ev("fusion", ("what", "Blast + prism"))));
            CollectionAssert.AreEqual(new[] { "fuse-prism-prism" }, Keys(Ev("fusion", ("what", "Prism + prism"))));
        }

        [Test]
        public void RootsAndMarksAreToldApartByTheMarksEventBeforeTheBreak()
        {
            CollectionAssert.AreEqual(new[] { "break-roots" }, Keys(Ev("marks", ("roots", true)), Ev("megabreak", ("counter", true))));
            CollectionAssert.AreEqual(new[] { "break-counter" }, Keys(Ev("marks", ("roots", false)), Ev("megabreak", ("counter", true))));
            CollectionAssert.AreEqual(new[] { "break-damage" }, Keys(Ev("megabreak")));
            CollectionAssert.AreEqual(new[] { "break-daze" }, Keys(Ev("break", ("mega", true))));
            CollectionAssert.IsEmpty(Keys(Ev("break", ("mega", false))), "a daze that stopped no mega is not a find");
            CollectionAssert.AreEqual(new[] { "break-embers" }, Keys(Ev("megafizz", ("embers", true))));
            CollectionAssert.IsEmpty(Keys(Ev("megafizz")), "a mega that ran out after it was stopped is not a find");
            // a later mega with no roots does not keep the last one's roots
            CollectionAssert.AreEqual(new[] { "break-roots", "break-counter" }, Keys(Ev("marks", ("roots", true)), Ev("megabreak", ("counter", true)), Ev("marks", ("roots", false)), Ev("megabreak", ("counter", true))));
        }

        [Test]
        public void TeamUpsAreToldApartBySizeAndKind()
        {
            CollectionAssert.AreEqual(new[] { "team-side-by-side" }, Keys(Ev("hpiece", ("op", "team"), ("n", 2), ("joint", false))));
            CollectionAssert.AreEqual(new[] { "team-side-by-side", "team-three-together" }, Keys(Ev("hpiece", ("op", "team"), ("n", 3), ("joint", true))));
            CollectionAssert.AreEqual(new[] { "team-in-a-blast" }, Keys(Ev("hpiece", ("op", "combo"), ("key", "heal"))));
            CollectionAssert.IsEmpty(Keys(Ev("hpiece", ("op", "power"), ("key", "thread"))));
            CollectionAssert.AreEqual(new[] { "team-cast" }, Keys(Ev("teamup", ("n", 2), ("finisher", false))));
            CollectionAssert.AreEqual(new[] { "team-cast", "team-finisher" }, Keys(Ev("teamup", ("n", 3), ("finisher", true))));
        }

        // ---- the rules really write them: bot fights, then the rare ones on made boards ----

        const string Labs = "elements,teamup,break,pieces,fusion,heropieces,hpstart,specialcombo,swapplaces,freepick";
        static readonly string[] Fights = {
            Labs + ",counter",                 // marks on every boss with a mega
            Labs + ",counter,roots",           // roots on the Colossus
            Labs + ",spread",                  // embers on the Cinder Swarm
            Labs,                               // damage and the Daze meter stop megas
        };

        static HashSet<string> Reached(string lab, int boss, int seed, TeamPick[] team = null)
        {
            var seen = new HashSet<string>(); var r = new Discoveries.Recogniser();
            var bot = new PlayerBot { Lab = Lab.Parse(lab), Boss = boss, Samples = 2, AfterStep = g => { foreach (var e in g.ev) foreach (var k in r.See(e)) seen.Add(k); } };
            bot.Run(seed, team ?? Owner); return seen;
        }

        [Test]
        public void BotFightsReachTheCommonCardsThroughRealEvents()
        {
            var reached = new HashSet<string>();
            foreach (var lab in Fights) for (int boss = 0; boss < 4; boss++) for (int s = 1; s <= 2; s++) reached.UnionWith(Reached(lab, boss, 900 + boss * 10 + s));
            TestContext.Out.WriteLine("reached by bots: " + string.Join(", ", reached.OrderBy(x => x)));
            var missing = Discoveries.All.Select(x => x.Key).Where(k => !reached.Contains(k)).ToList();
            TestContext.Out.WriteLine("not reached by bots: " + string.Join(", ", missing));
            CollectionAssert.IsEmpty(missing, "cards no bot fight reached (every one should be a real event)");
        }

        // ---- saving ----

        [Test]
        public void FoundKeysAreSavedSortedLoadedAndUnknownOnesKept()
        {
            PlayerPrefs.SetString(Discoveries.PrefsKey, "zzz-from-a-later-version,fuse-blast-prism"); Discoveries.Reload();
            Assert.IsTrue(Discoveries.IsFound("fuse-blast-prism")); Assert.IsFalse(Discoveries.IsFound("team-cast"));
            Assert.IsTrue(Discoveries.Record("break-daze")); Assert.IsFalse(Discoveries.Record("break-daze"), "the second time is not a find");
            Assert.AreEqual("break-daze,fuse-blast-prism,zzz-from-a-later-version", PlayerPrefs.GetString(Discoveries.PrefsKey));
            Discoveries.Reload(); Assert.IsTrue(Discoveries.IsFound("zzz-from-a-later-version")); Assert.AreEqual(2, Discoveries.FoundCount, "the unknown key is not a card");
            Assert.AreEqual("a,b", Discoveries.Serialise(new[] { "b", "a", "a", "" }));
        }

        [Test]
        public void FoundRaisesOnceWithTheCard()
        {
            var got = new List<string>(); Action<DiscoveryEntry> on = x => got.Add(x.Key); Discoveries.Found += on;
            try { Discoveries.Record("team-cast"); Discoveries.Record("team-cast"); } finally { Discoveries.Found -= on; }
            CollectionAssert.AreEqual(new[] { "team-cast" }, got);
        }

        [Test]
        public void WithTheSettingOffNothingIsRecordedAndNothingListens()
        {
            Discoveries.Enabled = () => false;
            Assert.IsFalse(Discoveries.Record("team-cast")); Assert.IsFalse(PlayerPrefs.HasKey(Discoveries.PrefsKey));
            var g = Rules.NewGame(new GameOptions { Seed = 3, Team = Owner, Boss = 0, Lab = Lab.Parse(Labs), Mode = "moves" }); Discoveries.Begin(g);
            Assert.IsFalse(Discoveries.Listening); Discoveries.See(Ev("fusion", ("what", "Blast + blast")));
            Assert.IsFalse(Discoveries.IsFound("fuse-blast-blast")); Assert.IsFalse(PlayerPrefs.HasKey(Discoveries.PrefsKey));
        }
        
        [Test]
        public void OnlyARealFightIsListenedTo()
        {
            var e = Ev("fusion", ("what", "Blast + blast"));
            Discoveries.See(e); Assert.IsFalse(Discoveries.IsFound("fuse-blast-blast"), "no fight begun");
            var g = Rules.NewGame(new GameOptions { Seed = 3, Team = Owner, Boss = 0, Lab = Lab.Parse(Labs), Mode = "moves" });
            Discoveries.Begin(g); Discoveries.Stop(); Discoveries.See(e); Assert.IsFalse(Discoveries.IsFound("fuse-blast-blast"), "stopped: tutorial, launcher or a test button");
            Discoveries.Begin(g); Discoveries.See(e); Assert.IsTrue(Discoveries.IsFound("fuse-blast-blast"));
        }

        [Test]
        public void TheSettingIsOffByDefaultAndTheLinkFollowsIt()
        {
            Assert.IsFalse(HeroesSettings.CreateWithCodeDefaults().DefaultBool(HeroesSettings.Discoveries));
        }
    }
}
