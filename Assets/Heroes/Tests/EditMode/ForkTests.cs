// Chapter 3 of the journey: the forks (ChapterFight.sides), what is saved of them (Settings/ChapterProgress.cs), and the one
// check before a fight. The bots' numbers are in docs/journey.md.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    public class ForkTests
    {
        const string Pre = "test.fork.";
        const int First = 20, Fork1 = 21, Fork2 = 23, Fork3 = 25, Fork4 = 27, Last = 29;
        [SetUp] [TearDown] public void Clean() { PlayerPrefs.DeleteKey(Pre + ChapterProgress.Pref); PlayerPrefs.DeleteKey(Pre + ChapterProgress.PrefBroken); }
        static ChapterProgress P() => new ChapterProgress(() => JourneyData.I, Pre);
        static ChapterProgress At(int fight)
        {
            var p = P(); for (int i = p.Next; i < fight; i++) { if (p.NeedsSide(i)) p.PickSide(i, 0); p.Record(i, true, 1, 20, false); if (p.Owned.PendingFight >= 0) p.Choose(p.Owned.Pending[0]); } return p;
        }

        // ---------------------------------------------------------------- the data

        [Test]
        public void TheThirdChapterHasTenStepsAndFourForks()
        {
            foreach (var j in new[] { JourneyData.I, JourneyData.CreateWithCodeDefaults() })
            {
                Assert.AreEqual(3, j.chapters.Count, "run Heroes, Data, Reset journey to code values"); var c = j.chapters[2]; Assert.AreEqual(10, c.fights.Count); Assert.AreEqual(30, j.Count); Assert.AreEqual(34, j.Playable.Count);
                CollectionAssert.AreEqual(new[] { 1, 3, 5, 7 }, Enumerable.Range(0, 10).Where(i => c.fights[i].IsFork)); CollectionAssert.AreEqual(new[] { 8 }, Enumerable.Range(0, 10).Where(i => c.fights[i].hard), "one hard fight, near the end");
                Assert.IsTrue(c.fights.All(f => f.freeTeam && f.joins.Length == 0)); Assert.IsTrue(c.fights[9].wayOrder); Assert.AreEqual(4, c.fights[9].bosses.Length);
            }
        }

        [Test]
        public void BothWaysOfAForkAskTheSameOfTheStarsAndDifferInTheBoss()
        {
            foreach (var f in JourneyData.I.Fights.Where(x => x.IsFork))
            {
                Assert.AreEqual(2, f.sides.Count); var a = f.Side(0); var b = f.Side(1); Assert.AreNotEqual(a.bosses[0].boss, b.bosses[0].boss, f.id); Assert.AreNotEqual(f.sides[0].twist, f.sides[1].twist);
                Assert.AreEqual(a.starMoves, b.starMoves); Assert.AreEqual(a.hard, b.hard); CollectionAssert.AreEqual(a.on, b.on);
                foreach (var s in f.sides) { Assert.That(s.ask.Length, Is.InRange(10, 60), s.ask); StringAssert.IsMatch("[?.]$", s.ask); Assert.That(s.twist.Length, Is.InRange(5, 22), s.twist); Assert.IsFalse((s.ask + s.twist).Contains("\u2014")); }
            }
        }

        /// <summary>A boss's own rule is a plain field: it reaches the fight, and only that boss's.</summary>
        [Test]
        public void EveryFightStartsWithItsBossesOwnRules()
        {
            foreach (var (i, f) in JourneyData.I.Playable.Where(p => p.step >= First))
            {
                var g = Rules.NewGame(JourneyData.I.Chapter(i).Options(f, TeamPick.Picks(0, 0, 0, 0, 0), false, 7)); var rules = f.bosses.Select(b => b.rule).Where(r => !string.IsNullOrEmpty(r)).ToArray();
                CollectionAssert.AreEquivalent(f.on.Concat(rules), PlayRecorder.LabOn(g.lab).Select(x => x.ToString()), f.id + ": a switch the rules do not know"); foreach (var b in f.bosses) Assert.AreEqual(ChapterData.Asks[b.boss].rule, b.rule, f.id);
                Assert.AreEqual(f.bosses[0].hp, g.boss.Max, f.id); Assert.AreEqual(f.starMoves, g.par, f.id); foreach (var r in rules) Assert.IsTrue(f.Has(r));
                foreach (var b in f.bosses) { CollectionAssert.IsSubsetOf(b.pattern.Distinct(), Data.Bosses[b.boss].Pat.Concat(new[] { "sweep" }), f.id + ": an attack this boss does not have"); Assert.Greater(b.pattern.Length, Data.Bosses[b.boss].PieceAt, f.id); }
            }
            Assert.IsTrue(Data.Bosses.Length == ChapterData.Asks.Length);
        }

        // ---------------------------------------------------------------- the save

        [Test]
        public void AForkIsOneStepWhicheverWayIsWon([Values(0, 1)] int side)
        {
            var p = At(Fork1); Assert.IsTrue(p.Open(Fork1)); Assert.IsFalse(p.Open(Fork1 + 1)); Assert.AreEqual(-1, p.Side(Fork1)); p.PickSide(Fork1, side); int before = p.Stars;
            var o = p.Record(Fork1, true, 2, 30, false, true, side); Assert.IsTrue(o.NextOpen); Assert.AreEqual(before + 2, p.Stars); Assert.AreEqual(side, p.Way(Fork1));
            // the other way later: the step counts the better of the two, and the way stays
            Assert.IsFalse(p.OfSide(Fork1, 1 - side).Won); p.Record(Fork1, true, 1, 25, false, true, 1 - side); Assert.AreEqual(before + 2, p.Stars); p.Record(Fork1, true, 3, 28, false, true, 1 - side); Assert.AreEqual(before + 3, p.Stars);
            p = P(); Assert.AreEqual(before + 3, p.Stars); Assert.AreEqual(side, p.Way(Fork1)); Assert.AreEqual(30, p.OfSide(Fork1, side).Moves); Assert.AreEqual(25, p.OfSide(Fork1, 1 - side).Moves); Assert.AreEqual(25, p.Of(Fork1).Moves); Assert.AreEqual(Fork1 + 1, p.Next); Assert.AreEqual(side, p.Side(Fork1));
        }

        [Test]
        public void LossesOnEitherSideCountTogetherAndAWinClearsThem()
        {
            var p = At(Fork1); Assert.IsFalse(p.Record(Fork1, false, 0, 30, false, true, 0).OfferEasier); Assert.IsTrue(p.Record(Fork1, false, 0, 30, false, true, 1).OfferEasier, "one loss on each side"); Assert.IsFalse(p.Open(Fork1 + 1)); Assert.AreEqual(-1, p.Way(Fork1));
            p.Record(Fork1, true, 3, 30, true, true, 0); Assert.IsTrue(p.Of(Fork1).Easier); Assert.AreEqual(1, p.Of(Fork1).Stars); Assert.IsFalse(P().OfferEasier(Fork1)); p.Record(Fork1, true, 2, 30, false, true, 1); Assert.IsFalse(p.Of(Fork1).Easier, "won without it on the other side");
        }

        [Test]
        public void NobodyFightsAtAForkBeforeTheyChose()
        {
            var p = At(Fork1); Assert.IsTrue(p.NeedsSide(Fork1)); Assert.IsFalse(p.CanStart(Fork1)); Assert.IsTrue(p.CanStart(First)); p.PickSide(Fork1, 5); p.PickSide(First, 0); Assert.IsFalse(p.CanStart(Fork1), "no such side");
            p.PickSide(Fork1, 1); Assert.IsTrue(p.CanStart(Fork1)); Assert.AreEqual(3, p.Fight(Fork1).bosses[0].boss); Assert.AreEqual("fork1fire", p.Fight(Fork1).id); p.PickSide(Fork1, 0); Assert.AreEqual(1, p.Fight(Fork1).bosses[0].boss, "a lost fight can go the other way");
            p.PickSide(Fork2, 0); Assert.IsFalse(p.CanStart(Fork2), "a later fork is closed, picked or not"); Assert.IsTrue(P().NeedsSide(Fork1), "a tap is not saved");
        }

        /// <summary>The one check before every fight holds at a fork, for both ways.</summary>
        [Test]
        public void NoHeroThePlayerDoesNotHaveGetsPastAtAFork([Values(0, 1)] int side)
        {
            var p = At(Fork1); p.PickSide(Fork1, side); var o = JourneyData.I.Chapter(Fork1).Options(p.Fight(Fork1), TeamPick.Picks(2, 2, 2, 2, 2), false, 3); Assert.IsTrue(FightGate.Check(o, FightKind.Journey, p.Owned.Has, b => false));
            for (int c = 0; c < 5; c++) Assert.IsTrue(p.Owned.Has(c, o.Team[c].Pick), "colour " + c); Assert.AreEqual(p.Fight(Fork1).bosses[0].boss, o.Boss);
            string app = File.ReadAllText(Path.Combine(Application.dataPath, "Heroes/Presentation/Screens/HeroesApp.cs")); StringAssert.Contains("Progress.Fight(i)", app.Split(new[] { "public void StartChapterFight(" }, 0)[1].Substring(0, 700), "the side is part of the fight that is checked");
        }

        [Test]
        public void TheLastFightComesInThePlayersOwnOrder()
        {
            var p = At(Fork1); CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, p.Fight(Last).bosses.Select(b => b.boss), "nothing chosen yet");
            void Win(int i, int side) { for (int n = p.Next; n < i; n++) p.Record(n, true, 1, 20, false); p.Record(i, true, 1, 20, false, true, side); }
            Win(Fork1, 1); Win(Fork2, 1); CollectionAssert.AreEqual(new[] { 3, 2, 0, 1 }, p.Fight(Last).bosses.Select(b => b.boss)); Win(Fork3, 0); Win(Fork4, 1); var want = new[] { 3, 2, 1, 0 };
            p.Record(Fork1, true, 3, 20, false, true, 0); p = P(); CollectionAssert.AreEqual(want, p.Fight(Last).bosses.Select(b => b.boss), "the first win decides, also after a new start");
            var f = p.Fight(Last); var g = Rules.NewGame(JourneyData.I.Chapter(Last).Options(f, TeamPick.Picks(p.Team), false, 5)); CollectionAssert.AreEqual(want, g.fights); Assert.AreEqual(f.bosses[0].hp, g.boss.Max); Assert.IsTrue(p.Beaten(3)); Assert.AreEqual(20, p.JourneyMoves(3));
        }

        [Test]
        public void ASaveFromBeforeTheThirdChapterKeepsEverythingAndFindsItOpen()
        {
            var two = JourneyData.I.chapters.Take(2).SelectMany(c => c.fights).ToList(); string fights = string.Join(",", two.Select(f => "\"" + f.id + "\":{\"stars\":2,\"moves\":21,\"easier\":false,\"losses\":0,\"tries\":1}"));
            PlayerPrefs.SetString(Pre + ChapterProgress.Pref, "{\"fights\":{" + fights + "},\"shown\":[\"met.sola-brightstep\"],\"team\":[0,1,0,1,0],\"choices\":{\"pieces\":\"thorne-mossback\",\"elements\":\"wren-gloamweaver\"}}");
            var p = P(); Assert.AreEqual(40, p.Stars); Assert.IsTrue(p.ChapterOpen(2)); Assert.AreEqual(First, p.Next); Assert.IsTrue(p.CanStart(First)); Assert.IsFalse(p.Finished); Assert.AreEqual(-1, p.Owned.PendingFight); Assert.IsTrue(p.HasShown("met.sola-brightstep")); CollectionAssert.AreEqual(new[] { 0, 1, 0, 1, 0 }, p.Team);
            foreach (var s in new[] { "vessa-coalheart", "thorne-mossback", "wren-gloamweaver", "orrin-stonevow", "brann-ashward" }) Assert.IsTrue(p.Owned.Has(s), s); Assert.AreEqual("garro-sunhammer", p.NextStep.hero, "the star steps have not moved");
        }

        [Test]
        public void AWayThatMakesNoSenseIsPutRight()
        {
            At(Fork1 + 1); string raw = PlayerPrefs.GetString(Pre + ChapterProgress.Pref); StringAssert.Contains("\"fork1\":\"fork1ice\"", raw);
            foreach (var bad in new[] { "\"fork1fire\"", "\"nobody\"", "7" }) { PlayerPrefs.SetString(Pre + ChapterProgress.Pref, raw.Replace("\"fork1\":\"fork1ice\"", "\"fork1\":" + bad)); Assert.AreEqual(0, P().Way(Fork1), bad + ": the side that was won stands in"); }
            var p = P(); p.Reset(); Assert.AreEqual(-1, p.Way(Fork1)); Assert.AreEqual(-1, p.Side(Fork1)); Assert.AreEqual(-1, P().Way(Fork1));
        }
    }
}
