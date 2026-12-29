// Which heroes the player has (Settings/Ownership.cs), the choice of a Rare, the one check before every fight
// (Settings/FightGate.cs), and what a new device and an old one start with. Written against Data.NoFigureYet, so the star
// steps of hidden heroes are passed over until their pictures are in.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    public class OwnershipTests
    {
        const string Pre = "test.own.", Vessa = "vessa-coalheart", Thorne = "thorne-mossback", Wren = "wren-gloamweaver";
        static readonly string[] Keys = { ChapterProgress.Pref, ChapterProgress.PrefBroken, JourneyStart.SeenPref };
        [SetUp] [TearDown] public void Clean() { foreach (var k in Keys) PlayerPrefs.DeleteKey(Pre + k); }

        // two short chapters shaped like the real ones: the three Rares are named by three fights
        static JourneyData Small()
        {
            ChapterData C(params ChapterFight[] f) { var c = ScriptableObject.CreateInstance<ChapterData>(); c.hideFlags = HideFlags.DontSave; c.fights = f.ToList(); return c; }
            ChapterFight F(string id, int boss, params string[] who) => new ChapterFight { id = id, name = id, joins = who, bosses = new[] { new ChapterBoss { boss = boss } } };
            var j = JourneyData.Of(C(F("a", 0), F("b", 1, Vessa, Thorne, Wren), F("c", 1, "sola-brightstep")), C(F("d", 3, Vessa, Thorne, Wren), F("e", 3, Vessa, Thorne, Wren)));
            j.starSteps = new List<StarStep> { new StarStep { stars = 4, hero = "brann-ashward" }, new StarStep { stars = 12, hero = "garro-sunhammer" } }; return j;
        }
        static JourneyData small; static ChapterProgress P() { if (small == null) small = Small(); return new ChapterProgress(() => small, Pre); }

        [Test]
        public void EveryNameInTheDataIsAHero()
        {
            foreach (var j in new[] { JourneyData.I, JourneyData.CreateWithCodeDefaults() })
            {
                foreach (var s in j.starters.Concat(j.starSteps.Select(x => x.hero)).Concat(j.Fights.SelectMany(f => f.joins))) Assert.IsNotNull(Ownership.Def(s), s);
                CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, j.starters.Select(s => { Ownership.Find(s, out int c, out _); return c; }), "one starter per colour");
                Assert.IsTrue(j.starters.All(s => Ownership.Def(s).R == 0)); Assert.IsTrue(j.starSteps.All(x => Ownership.Def(x.hero).R == 3), "stars open the Legendaries");
                var ids = j.Fights.Select(f => f.id).Concat(j.Fights.SelectMany(f => f.sides).Select(s => s.id)).ToList(); Assert.AreEqual(ids.Count, ids.Distinct().Count(), "every chapter and both ways of a fork share one table");
            }
        }

        [Test]
        public void ANewPlayerHasTheFiveCommons()
        {
            var o = P().Owned; for (int c = 0; c < 5; c++) for (int i = 0; i < Data.Heroes[c].Length; i++) Assert.AreEqual(i == 0, o.Has(c, i), Data.Heroes[c][i].Name);
            Assert.AreEqual(0, o.Won.Count); Assert.AreEqual(-1, o.PendingFight); CollectionAssert.AreEqual(new int[5], P().Team);
        }

        [Test]
        public void TheChoiceWaitsUntilItIsMade()
        {
            var p = P(); p.Record(0, true, 1, 9, false); Assert.IsFalse(p.Choose(Vessa), "nothing to choose yet"); Assert.IsTrue(p.Brings(1).Choice); Assert.AreEqual(3, p.Brings(1).Heroes.Length);
            var o = p.Record(1, true, 1, 9, false); Assert.IsTrue(o.Choice); Assert.AreEqual(0, o.Joined.Count);
            p = P(); Assert.AreEqual(1, p.Owned.PendingFight, "closing the game keeps the question"); CollectionAssert.AreEqual(new[] { Vessa, Thorne, Wren }, p.Owned.Pending);
            Assert.IsFalse(p.Choose("sola-brightstep")); Assert.IsTrue(p.Choose(Thorne)); Assert.IsFalse(p.Choose(Vessa), "once");
            p = P(); Assert.IsTrue(p.Owned.Has(Thorne)); Assert.IsFalse(p.Owned.Has(Vessa)); Assert.AreEqual(-1, p.Owned.PendingFight); CollectionAssert.AreEqual(new[] { Thorne }, p.Unmet); p.Meet(Thorne); Assert.AreEqual(0, P().Unmet.Count);
        }

        [Test]
        public void TheLastRareJoinsWithoutAQuestion([Values(Vessa, Thorne, Wren)] string first)
        {
            var p = P(); p.Record(0, true, 1, 9, false); Assert.IsTrue(p.Brings(3).Choice); Assert.IsFalse(p.Brings(4).Choice, "the third of three is no choice");
            p.Record(1, true, 1, 9, false); p.Choose(first); p.Record(2, true, 1, 9, false); Assert.IsTrue(p.Owned.Has("sola-brightstep"));
            var left = new[] { Vessa, Thorne, Wren }.Where(x => x != first).ToArray(); CollectionAssert.AreEqual(left, p.Brings(3).Heroes);
            p.Record(3, true, 1, 9, false); CollectionAssert.AreEqual(left, p.Owned.Pending); p.Choose(left[1]); CollectionAssert.AreEqual(new[] { left[0] }, p.Brings(4).Heroes);
            CollectionAssert.AreEqual(new[] { left[0] }, p.Record(4, true, 1, 9, false).Joined); foreach (var s in new[] { Vessa, Thorne, Wren }) Assert.IsTrue(p.Owned.Has(s));
        }

        [Test]
        public void StarsBringTheirHeroesAndAnEasierWinBringsItsOwn()
        {
            var p = P(); Assert.AreEqual(4, p.NextStep.stars); p.Record(0, true, 3, 9, false); CollectionAssert.AreEqual(new[] { "brann-ashward" }, p.Record(1, true, 1, 9, true).Joined); Assert.AreEqual(12, p.NextStep.stars);
            CollectionAssert.AreEqual(new[] { "sola-brightstep" }, p.Record(2, true, 3, 9, true).Joined, "a win on Easier brings the hero too");
        }

        [Test]
        public void AHiddenHeroIsPassedOver()
        {
            foreach (var name in Data.NoFigureYet)
            {
                string s = HeroArtLibrary.Slug(name); var j = Small(); j.starSteps.Insert(0, new StarStep { stars = 1, hero = s }); j.chapters[0].fights[0].joins = new[] { s };
                var o = Ownership.Of(j, i => 3, id => null); Assert.IsFalse(o.Has(s), s); Assert.IsFalse(o.Brought.ContainsKey(0)); Assert.AreEqual(4, Ownership.NextStep(j, 0, Ownership.Of(j, i => 0, id => null)).stars);
            }
        }

        [Test]
        public void ASaveFromBeforeTheJourneyBringsItsHeroes()
        {
            // the first chapter's save as it was: stars and a team of five Rares, no word of choices
            var c = JourneyData.CreateWithCodeDefaults(); string fights = string.Join(",", c.chapters[0].fights.Select(f => "\"" + f.id + "\":{\"stars\":2,\"moves\":20}"));
            PlayerPrefs.SetString(Pre + ChapterProgress.Pref, "{\"fights\":{" + fights + "},\"shown\":[\"teach.matches\"],\"team\":[1,1,1,1,1]}");
            var p = new ChapterProgress(() => c, Pre); Assert.AreEqual(20, p.StarsOf(0)); Assert.AreEqual(4, p.Owned.PendingFight);
            CollectionAssert.AreEqual(new[] { 0, 1, 0, 1, 0 }, p.Team, "Mirel and Sola joined, the other places are Commons until the choice"); Assert.AreEqual("brann-ashward", p.NextStep.hero, "20 stars bring no Legendary yet");
            p.Choose(Wren); CollectionAssert.AreEqual(new[] { 0, 1, 0, 1, 1 }, p.Team);
        }

        // ---------------------------------------------------------------- the one check before a fight

        static bool Commons(int c, int i) => i == 0;
        static int[] Picks(GameOptions o) => Rules.NewGame(o).team.Select(h => h.Pick).ToArray();

        [Test]
        public void NoHeroThePlayerDoesNotHaveGetsPast()
        {
            foreach (var kind in new[] { FightKind.Journey, FightKind.Free })
                for (int i = 0; i < 40; i++)
                {
                    var o = new GameOptions { Seed = i + 1, Team = TeamPick.Picks(DailyFight.RandomTeam()), Boss = 0 }; Assert.IsTrue(FightGate.Check(o, kind, Commons, b => true)); CollectionAssert.AreEqual(new int[5], Picks(o), kind.ToString());
                    // Free picks: any five, and nobody twice when the starters fill in
                    var free = DailyFight.RandomFree(); o = new GameOptions { Seed = i + 1, Team = free.Select(t => TeamPick.Pair(t[0], t[1])).ToArray(), Boss = 0, Lab = Lab.Parse("freepick") };
                    FightGate.Check(o, kind, Commons, b => true); Assert.AreEqual(5, o.Team.Select(t => t.C).Distinct().Count()); Assert.IsTrue(o.Team.All(t => t.Pick == 0));
                }
            // a hero they do have stays where they are
            var keep = new GameOptions { Team = TeamPick.Picks(1, 0, 2, 0, 0) }; FightGate.Check(keep, FightKind.Journey, (c, i) => i < 2, b => true); CollectionAssert.AreEqual(new[] { 1, 0, 0, 0, 0 }, keep.Team.Select(t => t.Pick));
        }

        [Test]
        public void TheNamedExceptionsKeepTheirTeam()
        {
            foreach (var kind in new[] { FightKind.Daily, FightKind.Tutorial, FightKind.Launcher })
            { var o = new GameOptions { Team = TeamPick.Picks(2, 2, 2, 2, 2) }; Assert.IsTrue(FightGate.Check(o, kind, Commons, b => false)); Assert.IsTrue(o.Team.All(t => t.Pick == 2)); Assert.IsNull(o.Boss); }
        }

        [Test]
        public void OnlyBeatenBossesStandInFreePlay()
        {
            var o = new GameOptions { Team = TeamPick.Picks(0, 0, 0, 0, 0) }; Assert.IsTrue(FightGate.Check(o, FightKind.Free, Commons, b => b == 0 || b == 2)); CollectionAssert.AreEqual(new[] { 0, 2 }, o.Bosses, "the run of three without the one not beaten");
            o = new GameOptions { Team = TeamPick.Picks(0, 0, 0, 0, 0), Boss = 1 }; Assert.IsTrue(FightGate.Check(o, FightKind.Free, Commons, b => b == 3)); Assert.AreEqual(3, o.Boss); Assert.IsNull(o.Bosses);
            Assert.IsFalse(FightGate.Check(o, FightKind.Free, Commons, b => false), "no boss beaten: no fight to start");
        }

        // ---------------------------------------------------------------- the choice comes before the next fight

        [Test]
        public void NoJourneyFightStartsWhileAChoiceWaits()
        {
            var p = P(); Assert.IsTrue(p.CanStart(0)); Assert.IsFalse(p.CanStart(1), "not open yet"); p.Record(0, true, 1, 9, false); p.Record(1, true, 1, 9, false);
            for (int i = 0; i < 5; i++) Assert.IsFalse(p.CanStart(i), "fight " + i); p = P(); Assert.IsFalse(p.CanStart(2), "also after the game was closed");
            p.Choose(Wren); for (int i = 0; i < 3; i++) Assert.IsTrue(p.CanStart(i), "fight " + i); Assert.IsFalse(p.CanStart(3));
        }

        /// <summary>Both ways into a journey fight ask first, before they touch anything: a lesson armed for a refused fight would show in the next one.</summary>
        [Test]
        public void BothWaysIntoAJourneyFightAskFirst()
        {
            string app = File.ReadAllText(Path.Combine(Application.dataPath, "Heroes/Presentation/Screens/HeroesApp.cs"));
            foreach (var way in new[] { "public void PlayChapter(", "public void StartChapterFight(" })
            {
                var body = app.Split(new[] { way }, 0)[1]; body = body.Substring(body.IndexOf('{') + 1).TrimStart(); StringAssert.StartsWith("if (!MayStart(i,", body, way);
            }
            StringAssert.Contains("Progress.CanStart(i)", app.Split(new[] { "bool MayStart(" }, 0)[1].Substring(0, 200)); Assert.AreEqual(2, app.Split(new[] { "FightKind.Journey)" }, 0).Length, "one place starts a journey fight");
        }

        [Test]
        public void TheChoiceCannotBeDismissed()
        {
            foreach (var mid in new[] { false, true }) { Assert.AreEqual(BackTo.Stay, BackButton.Next(BackFrom.Choice, false, mid, true)); Assert.AreEqual(BackTo.Later, BackButton.Next(BackFrom.Join, false, mid, true)); }
        }

        [Test]
        public void AGreyedHeroSaysWhereTheyJoin()
        {
            var p = P(); Assert.AreEqual("Choice after fight 2 of chapter 1", p.WhereJoins(Vessa)); Assert.AreEqual("Win fight 3 of chapter 1", p.WhereJoins("sola-brightstep")); Assert.AreEqual("4 stars, you have 0", p.WhereJoins("brann-ashward"));
            p.Record(0, true, 1, 9, false); p.Record(1, true, 1, 9, false); p.Choose(Wren); Assert.AreEqual("Choice after fight 1 of chapter 2", p.WhereJoins(Vessa)); Assert.AreEqual("", p.WhereJoins(Wren));
            var all = new ChapterProgress(() => JourneyData.I, Pre + "x."); for (int c = 0; c < 5; c++) for (int i = 1; i < Data.Offered(c); i++) StringAssert.IsMatch("^((Choice after|Win) fight \\d+ of chapter [12]|\\d+ stars, you have \\d+)$", all.WhereJoins(HeroArtLibrary.Slug(Data.Heroes[c][i].Name)), Data.Heroes[c][i].Name);
        }

        [Test]
        public void WhoAWinBringsReadsAsASentence()
        {
            Assert.AreEqual("", ChapterScreen.WhoLine(new Bringing())); Assert.AreEqual("Win it and Sola joins you.", ChapterScreen.WhoLine(new Bringing { Heroes = new[] { "sola-brightstep" } }));
            Assert.AreEqual("Win it and choose Vessa, Thorne or Wren.", ChapterScreen.WhoLine(new Bringing { Heroes = new[] { Vessa, Thorne, Wren }, Choice = true })); Assert.AreEqual("Win it and choose Vessa or Wren.", ChapterScreen.WhoLine(new Bringing { Heroes = new[] { Vessa, Wren }, Choice = true }));
        }

        /// <summary>Every point a fight's line names is one the coach knows: an unknown one never shows its line.</summary>
        [Test]
        public void EveryLessonPointIsKnownToTheCoach()
        {
            string coach = File.ReadAllText(Path.Combine(Application.dataPath, "Heroes/Presentation/Screens/TutorialCoach.cs")).Split(new[] { "Rect? LessonSpot(" }, 0)[1];
            foreach (var (_, f) in JourneyData.I.Playable) if (f.point != "") StringAssert.Contains("case \"" + f.point + "\"", coach, f.id);
        }

        /// <summary>The check is only worth something while it is the only way in.</summary>
        [Test]
        public void EveryFightOfTheAppStartsInOnePlace()
        {
            var files = Directory.GetFiles(Path.Combine(Application.dataPath, "Heroes/Presentation/Screens"), "*.cs"); int n = 0;
            foreach (var f in files) foreach (var line in File.ReadAllLines(f)) if (line.Contains("Host.StartFight(")) { n++; Assert.AreEqual("HeroesApp.cs", Path.GetFileName(f)); }
            Assert.AreEqual(1, n); StringAssert.Contains("FightGate.Check(o, kind", File.ReadAllText(files.First(f => f.EndsWith("HeroesApp.cs"))).Split(new[] { "bool Begin(" }, 0)[1].Split(new[] { "Host.StartFight(" }, 0)[0]);
        }

        [Test, Timeout(20000)]
        public void ARandomTeamComesFromWhatThePlayerHas()
        {
            for (int i = 0; i < 60; i++)
            {
                CollectionAssert.AreEqual(new int[5], DailyFight.RandomTeam(Commons)); Assert.IsTrue(DailyFight.RandomFree(Commons).All(t => t[1] == 0));
                var t2 = DailyFight.RandomTeam((c, p) => p == 0 || c == 1); Assert.IsTrue(t2.Where((p, c) => c != 1).All(p => p == 0)); Assert.LessOrEqual(DailyFight.Cost(DailyFight.RandomTeam()), Data.Budget);
            }
        }

        /// <summary>Free play tells of a journey win, by the fewest moves against exactly those bosses, and stores nothing for it.</summary>
        [Test]
        public void FreePlayKnowsWhatTheJourneyWon()
        {
            var p = P(); Assert.AreEqual(-1, p.JourneyMoves(0)); p.Record(0, false, 0, 9, false); Assert.AreEqual(-1, p.JourneyMoves(0), "a loss is no win");
            p.Record(0, true, 1, 30, true); Assert.AreEqual(0, p.JourneyMoves(0), "won on easier: no moves to tell"); p.Record(0, true, 2, 14, false); p.Record(0, true, 1, 20, false); Assert.AreEqual(14, p.JourneyMoves(0));
            p.Record(1, true, 2, 18, false); Assert.AreEqual(18, p.JourneyMoves(1), "the fewest over both fights with this boss"); p.Record(2, true, 2, 12, true); Assert.AreEqual(18, p.JourneyMoves(1)); p.Record(2, true, 2, 12, false); Assert.AreEqual(12, p.JourneyMoves(1));
            Assert.AreEqual(-1, p.JourneyMoves(0, 1), "these two were never fought in a row");
        }

        // ---------------------------------------------------------------- old and new devices

        [Test]
        public void AnOldDeviceKeepsEverythingOpenAndANewOneDoesNot([Values] bool old)
        {
            var s = new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), Pre); s.DeleteSaved(); s.Load();
            try
            {
                JourneyStart.Run(s, old, Pre); Assert.AreEqual(old, s.GetBool(HeroesSettings.AllOpen));
                // the second launch: by now the first fight has marked the device as played, and the player's own choice stays
                s = new SettingsStore(s.Defaults, Pre).Load(); JourneyStart.Run(s, true, Pre); Assert.AreEqual(old, s.GetBool(HeroesSettings.AllOpen));
                s.SetBool(HeroesSettings.AllOpen, !old); JourneyStart.Run(s, true, Pre); Assert.AreEqual(!old, s.GetBool(HeroesSettings.AllOpen));
            }
            finally { s.DeleteSaved(); }
            CollectionAssert.Contains(SettingsStore.AllPrefKeys, JourneyStart.SeenPref);
        }
    }
}
