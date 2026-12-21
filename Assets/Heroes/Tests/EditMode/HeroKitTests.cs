using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Heroes.Logic;
using Heroes.Presentation;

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
