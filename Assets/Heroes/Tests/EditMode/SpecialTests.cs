using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    /// <summary>The special levels beside the path (docs/journey.md).</summary>
    public class SpecialTests
    {
        const string Pre = "test.special."; const int Pass = JourneyData.SpecialFrom, Flood = Pass + 1, Friend = Pass + 2, Vault = Pass + JourneyData.SpecialStep + 1; JourneyData j;
        [SetUp] public void Fresh() { Clean(); j = JourneyData.CreateWithCodeDefaults(); }
        [TearDown] public void Clean() { PlayerPrefs.DeleteKey(Pre + ChapterProgress.Pref); PlayerPrefs.DeleteKey(Pre + ChapterProgress.PrefBroken); }
        ChapterProgress P() => new ChapterProgress(() => j, Pre);

        [Test]
        public void ItOpensWithItsFightAndTheWayOnNeverNeedsIt()
        {
            var p = P(); CollectionAssert.AreEqual(new[] { Pass, Flood, Vault, Friend }, j.Specials); Assert.IsFalse(p.Open(Pass));
            for (int i = 0; i < 5; i++) p.Record(i, true, 1, 20, false); if (p.Owned.PendingFight >= 0) p.Choose(p.Owned.Pending[0]);
            Assert.IsFalse(p.Open(Pass)); p.Record(5, true, 1, 20, false); Assert.IsTrue(p.CanStart(Pass)); Assert.IsFalse(p.Open(Flood)); Assert.AreEqual(6, p.Next);
            int stars = p.Stars; var o = p.Record(Pass, true, 3, 12, false); Assert.IsTrue(o.Special && !o.Last && !o.NextOpen && !o.EndsChapter); Assert.AreEqual(6, p.Next, "the way on waits");
            Assert.AreEqual(stars + 3, p.Stars); Assert.AreEqual(stars + 3, p.StarsOf(0)); Assert.AreEqual(33, p.StarsIn(0)); Assert.AreEqual(33, p.StarsIn(2)); Assert.AreEqual(36, p.StarsIn(1)); Assert.AreEqual(12, P().Of(Pass).Moves, "it is saved");
        }

        [Test]
        public void ItsStarsBringHeroesLikeAnyOthers()
        {
            Assert.IsFalse(Ownership.Of(j, i => i < 9 ? 3 : 0, id => null).Has("brann-ashward")); Assert.IsTrue(Ownership.Of(j, i => i < 9 || i == Pass ? 3 : 0, id => null).Has("brann-ashward"));
        }

        [Test]
        public void TheMissingFriendStartsInTheCageAndOpensOnTheThirdPath()
        {
            Assert.AreEqual(24, j.Opener(Friend)); var g = Rules.NewGame(j.Chapter(Friend).Options(j.Step(Friend), TeamPick.Picks(new int[5]), false, 5)); Assert.GreaterOrEqual(g.friend, 0); Assert.AreEqual(12, Rules.CageCell(g));
            foreach (var f in j.Fights) CollectionAssert.DoesNotContain(f.on, "friend", f.id);
        }

        [Test]
        public void TheVaultIsADoorWithItsOwnStarsAndEasierGivesMoves()
        {
            Assert.AreEqual(12, j.Opener(Vault)); Assert.AreEqual(1, j.ChapterOf(Vault)); var f = j.Step(Vault); var team = TeamPick.Picks(new int[5]);
            var g = Rules.NewGame(j.Chapter(Vault).Options(f, team, false, 5)); Assert.AreEqual(5, g.vault.Keys); Assert.AreEqual(6, g.boss.Timer); Assert.AreEqual(14, g.par); Assert.AreEqual(9, Rules.NewGame(j.Chapter(Vault).Options(f, team, true, 5)).boss.Timer);
            foreach (var x in j.Fights) Assert.IsNull(Rules.NewGame(j.Chapter(0).Options(x.IsFork ? x.Side(0) : x, team, false, 5)).vault, x.id);
            var p = P(); for (int i = 0; i < 13; i++) { p.Record(i, true, 1, 20, false); while (p.Owned.PendingFight >= 0) p.Choose(p.Owned.Pending[0]); } Assert.IsTrue(p.CanStart(Vault)); int stars = p.StarsOf(1); p.Record(Vault, true, 2, 15, false); Assert.AreEqual(stars + 2, p.StarsOf(1)); Assert.AreEqual(2, P().Of(Vault).Stars, "it is saved");
        }

        [Test]
        public void ItsPlaceIsPaintedAndItBringsNobodyByItself()
        {
            foreach (int at in j.Specials)
            {
                var f = j.Step(at); Assert.IsEmpty(f.joins, f.id); Assert.IsNotNull(UiArt.Get("ui-place-" + f.place), f.id); Assert.IsNotNull(UiArt.Get("ui-badge-" + f.place), f.id);
            }
        }

        [Test]
        public void AChosenOrderOfBossesWorksOnASpecialLevelToo()
        {
            var f = j.Step(Friend); f.wayOrder = true; f.bosses = new[] { new ChapterBoss { boss = 2 }, new ChapterBoss { boss = 3 } };
            var o = j.InWayOrder(Friend, i => 0); Assert.AreEqual(2, o.bosses.Length); Assert.AreEqual(f.place, o.place);
        }

        [Test]
        public void ItsBoardHasItsOwnHeight()
        {
            foreach (var (at, rows) in new[] { (Pass, 4), (Flood, 6), (Friend, 5), (Vault, 5) })
            {
                var f = j.Step(at); Assert.IsFalse(j.Fights.Any(x => x.id == f.id)); var g = Rules.NewGame(j.Chapter(at).Options(f, TeamPick.Picks(new int[5]), false, 5)); Assert.AreEqual(rows, g.GR); Assert.AreEqual(rows * 5, g.gems.Length);
            }
            Assert.AreEqual(5, Rules.NewGame(j.Chapter(0).Options(j.Fights[0], null, false, 5)).GR);
        }
    }
}
