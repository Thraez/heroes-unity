// What a chapter fight can hold back or change in the rules: the five "holds" and the boss tweaks (Logic/Game.cs).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    public class ChapterRulesTests
    {
        static readonly TeamPick[] Team = TeamPick.Picks(1, 1, 1, 1, 1);

        /// <summary>Plays bot fights and gathers what was seen in them.</summary>
        static (int blasts, int prisms, int casts, int megas, HashSet<string> kinds) Watch(string lab, int boss, BossTweak[] tweaks = null)
        {
            int blasts = 0, prisms = 0, casts = 0, megas = 0; var kinds = new HashSet<string>();
            for (int s = 1; s <= 6; s++)
            {
                var bot = new HeroesBot { Lab = Lab.Parse(lab), Boss = boss, Tweaks = tweaks, Log = _ => { } };
                bot.AfterStep = g =>
                {
                    blasts = System.Math.Max(blasts, g.sg.Count(x => x == 1)); prisms = System.Math.Max(prisms, g.sg.Count(x => x == 2));
                    casts += g.team.Sum(h => h.Fires); if (g.boss.Kind == "mega") megas++; kinds.Add(g.boss.Kind);
                };
                bot.Run(s, Team, true);
            }
            return (blasts, prisms, casts, megas, kinds);
        }

        [Test]
        public void TheHoldsKeepBackWhatTheyName()
        {
            var all = Watch("", 0);
            Assert.Greater(all.blasts, 0); Assert.Greater(all.prisms, 0); Assert.Greater(all.casts, 0); Assert.Greater(all.megas, 0);
            var none = Watch("noblasts,nocasts,nomega", 0);
            Assert.AreEqual((0, 0, 0, 0), (none.blasts, none.prisms, none.casts, none.megas));
            var some = Watch("noprisms,nocasts", 0);
            Assert.Greater(some.blasts, 0); Assert.AreEqual(0, some.prisms, "a match of five leaves a blast"); Assert.Greater(some.megas, 0);
        }

        [Test]
        public void NoChillLeavesTheWardensGemsAloneBetweenAttacks()
        {
            int Iced(string lab)
            {
                int n = 0;
                for (int s = 1; s <= 4; s++)
                {
                    var bot = new HeroesBot { Lab = Lab.Parse(lab), Boss = 1, Tweaks = new[] { new BossTweak { Pat = new[] { "strike", "sweep" } } }, Log = _ => { } };
                    bot.AfterStep = g => n += g.ice.Count(x => x > 0); bot.Run(s, Team, true);
                }
                return n;
            }
            Assert.Greater(Iced("nomega"), 0); Assert.AreEqual(0, Iced("nomega,nochill"));
        }

        [Test]
        public void ATweakChangesOneFightAndNeverTheData()
        {
            var d = Data.Bosses[0]; double hp = d.Solo.Hp; var pat = d.Pat;
            var g = Rules.NewGame(new GameOptions { Seed = 3, Team = Team, Boss = 0, Tweaks = new[] { new BossTweak { Hp = 900, Dmg = 2, Par = 11, Pat = new[] { "sweep" } } } });
            Assert.AreEqual(900, g.boss.Max); Assert.AreEqual(2, g.dmgMul); Assert.AreEqual(11, g.par); Assert.AreEqual("sweep", g.boss.Kind);
            Assert.AreEqual(hp, d.Solo.Hp); Assert.AreSame(pat, d.Pat); Assert.AreNotSame(d, g.boss.D);
            var plain = Rules.NewGame(new GameOptions { Seed = 3, Team = Team, Boss = 0 });
            Assert.AreSame(d, plain.boss.D); Assert.AreEqual(hp, plain.boss.Max); Assert.AreEqual(d.Solo.Par, plain.par);
        }

        [Test]
        public void ATweakPerBossFollowsTheRun()
        {
            var tw = new[] { new BossTweak { Hp = 500, Dmg = 1, Par = 5 }, new BossTweak { Hp = 700, Dmg = 1, Par = 7 } };
            var seen = new List<double>(); int par = 0;
            var bot = new HeroesBot { Bosses = new[] { 0, 1 }, Tweaks = tw, Log = _ => { }, AfterStep = g => { par = g.par; if (seen.Count == 0 || seen[seen.Count - 1] != g.boss.Max) seen.Add(g.boss.Max); } };
            Assert.IsTrue(bot.Run(5, Team, true).won);
            CollectionAssert.AreEqual(new[] { 500.0, 700.0 }, seen); Assert.AreEqual(12, par);
        }

        [Test]
        public void ALogCarriesTheTweaksAndTheHolds()
        {
            var o = new GameOptions { Seed = 8, Team = Team, Boss = 1, Lab = Lab.Parse("noprisms,nochill"), Contracts = new string[0], Tweaks = new[] { new BossTweak { Hp = 1234, Dmg = 3.5, Par = 9, Pat = new[] { "strike", "sweep" } } } };
            var head = new Dictionary<string, object> { ["options"] = PlayRecorder.OptionsJson(o, 8) };
            var back = PlayReplay.Options((Dictionary<string, object>)PlayJson.Parse(PlayJson.Line(head)));
            Assert.IsTrue(back.Lab.noprisms); Assert.IsTrue(back.Lab.nochill); Assert.AreEqual(1, back.Tweaks.Length);
            var t = back.Tweaks[0]; Assert.AreEqual((1234.0, 3.5, 9), (t.Hp, t.Dmg, t.Par)); CollectionAssert.AreEqual(new[] { "strike", "sweep" }, t.Pat);
            Assert.IsNull(PlayReplay.Options((Dictionary<string, object>)PlayJson.Parse(PlayJson.Line(new Dictionary<string, object> { ["options"] = PlayRecorder.OptionsJson(new GameOptions { Seed = 1, Team = Team }, 1) }))).Tweaks);
        }

        /// <summary>The player's own way decides the order of the last fight of chapter 3. Every other fight keeps the order of the boss list.</summary>
        [Test]
        public void BossesComeInTheGivenOrderOnlyWhenAsked()
        {
            GameOptions O(bool given) => new GameOptions { Seed = 8, Bosses = new[] { 3, 0, 3, 9, 1 }, InOrder = given, Tweaks = new[] { new BossTweak { Hp = 11 }, new BossTweak { Hp = 22 }, new BossTweak { Hp = 33 } } };
            CollectionAssert.AreEqual(new[] { 0, 1, 3 }, Rules.NewGame(O(false)).fights); var g = Rules.NewGame(O(true));
            CollectionAssert.AreEqual(new[] { 3, 0, 1 }, g.fights); Assert.AreEqual(Data.Bosses[3].Name, g.boss.D.Name); Assert.AreEqual(11, g.boss.Max, "a boss's own numbers go by its place in the fight");
            // through a play log and back; a log from before the field has the fixed order
            GameOptions Back(Dictionary<string, object> json) => PlayReplay.Options((Dictionary<string, object>)PlayJson.Parse(PlayJson.Line(new Dictionary<string, object> { ["options"] = json })));
            var log = PlayRecorder.OptionsJson(O(true), 8); Assert.IsTrue(Back(log).InOrder); CollectionAssert.AreEqual(new[] { 3, 0, 1 }, Rules.NewGame(Back(log)).fights);
            log.Remove("inOrder"); Assert.IsFalse(Back(log).InOrder); CollectionAssert.AreEqual(new[] { 0, 1, 3 }, Rules.NewGame(Back(log)).fights);
        }
    }
}
