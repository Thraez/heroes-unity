using NUnit.Framework;
using UnityEngine;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;

namespace Heroes.Tests.EditMode
{
    /// <summary>What the menus read besides the rules: damage per hero, the best against a boss, the short sentences, the setting words.</summary>
    public class MenuDataTests
    {
        const string Prefix = "menudatatest.";

        static SettingsStore NewStore() { var s = new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), Prefix); s.DeleteSaved(); return s.Load(); }
        [TearDown] public void TearDown() { new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), Prefix).DeleteSaved(); }

        static GameEvent Hit(double d, int slot) => new GameEvent("bosshit").Add("d", d).Add("c", 0).Add("slot", slot).Add("big", false);
        static Game NewFight() => Rules.NewGame(new GameOptions { Seed = 5, Team = TeamPick.Picks(0, 1, 2, 0, 1), Boss = 0, Lab = new Lab { swapplaces = true } });

        // ---- damage per hero ----

        [Test]
        public void DamageStaysWithTheHeroAfterASwapOfPlaces()
        {
            var g = NewFight(); var ember = g.team[0]; var tide = g.team[1];
            var d = new FightDamage(); d.Follow(g);
            // the real order in a frame: the hit was made first, then the rules swapped the team, then both events arrive
            var early = Hit(100, 0);
            Assert.IsTrue(Rules.SwapPlaces(g, 0, 1));
            Assert.AreSame(tide, g.team[0]);
            d.See(early); foreach (var e in g.ev) d.See(e);
            d.See(Hit(7, 0)); d.See(Hit(30, 1));
            Assert.AreEqual(130, d.Of(ember)); Assert.AreEqual(7, d.Of(tide));
            Assert.AreEqual(130, d.Of(0, 0)); Assert.IsTrue(d.IsTop(ember)); Assert.IsFalse(d.IsTop(tide));
        }

        [Test]
        public void DamageWithNoHeroIsKeptApartAndANewFightStartsAtZero()
        {
            var g = NewFight(); var d = new FightDamage(); d.Follow(g);
            Assert.IsFalse(d.IsTop(g.team[0]), "nobody is the top hitter before any damage");
            d.See(Hit(40, -1)); d.See(Hit(60, 2)); d.Follow(g);
            Assert.AreEqual(40, d.NoHero); Assert.AreEqual(60, d.Of(g.team[2])); Assert.AreEqual(100, d.Total); Assert.AreEqual(60, d.Top);
            var next = NewFight(); d.Follow(next);
            Assert.AreEqual(0, d.Total + d.NoHero + d.Top + d.Of(next.team[2]));
        }

        [Test]
        public void DamageOfAWholeFightAddsUpToTheRulesTotal()
        {
            var d = new FightDamage(); Game last = null;
            var bot = new HeroesBot { Boss = 0, Log = s => { }, AfterStep = g => { last = g; d.Follow(g); foreach (var e in g.ev) d.See(e); } };
            bot.Run(11, TeamPick.Picks(1, 1, 1, 1, 1), true);
            double sum = d.NoHero; foreach (var h in last.team) sum += d.Of(h);
            Assert.IsTrue(last.over); Assert.Greater(last.dealt, 0);
            Assert.AreEqual(last.dealt, d.Total, 0.001, "a hit was missed, the last one included"); Assert.AreEqual(d.Total, sum, 0.001);
        }

        // ---- the best against a boss ----

        [Test]
        public void BestForABossIsMostStarsThenFewestMovesOverEveryTeam()
        {
            var s = NewStore();
            s.RecordFight("b0|11111", false, 0, 0, 20, 900, 5);
            Assert.IsNull(s.BestForBoss(0), "a loss is not a best");
            s.RecordFight("b0|11111", true, 1000, 2, 40, 900, 5);
            s.RecordFight("b0|Cbench|00000|L3R2", true, 900, 3, 66, 500, 3);
            s.RecordFight("b0|22222", true, 950, 3, 60, 500, 3);
            s.RecordFight("run|11111", true, 400, 1, 250, 500, 3);
            var b = s.BestForBoss(0); Assert.AreEqual(3, b.Stars); Assert.AreEqual(60, b.Moves);
            Assert.IsNull(s.BestForBoss(1));
            Assert.AreEqual(1, s.BestForRun().Stars); Assert.AreEqual(250, s.BestForRun().Moves);
        }

        // ---- sentences ----

        [Test]
        public void PieceLinesNameEachHeroWithAPower()
        {
            // Vessa has a piece power; a name the table does not know has none
            var l = MenuText.PieceLines(new[] { "Vessa Coalheart", "Nobody Known" });
            Assert.AreEqual(2, l.Count);
            Assert.AreEqual("Vessa, Anvil: " + Data.PiecePowerOf("Vessa Coalheart").Text, l[1]);
        }

        [Test]
        public void EveryHeroHasASentenceWithItsNumbersIn()
        {
            foreach (var col in Data.Heroes) foreach (var h in col)
                foreach (var x in new[] { h, Data.Scaled(h, 1.5, 1.3, 1) })
                {
                    string s = MenuText.Ability(x);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(s), h.Name); StringAssert.DoesNotContain("#", s, h.Name);
                }
            var t = new HeroDef { Name = Data.Heroes[2][0].Name, Sp = new SpDef { Name = "Undertow", Pow = 0.07 } };
            Assert.AreEqual("Heals the team 7% for every Grove gem on the board.", MenuText.Ability(t, null, null));
        }

        [Test]
        public void BothAbilitySetsSayWhatTheyDo()
        {
            string Line(string hero, SpDef sp) => MenuText.Ability(new HeroDef { Name = hero, Sp = sp }, null, null);
            SpDef Sp(string name, string kind, double pow, double rest = 0, double heal = 0) => new SpDef { Name = name, Kind = kind, Pow = pow, Rest = rest, Heal = heal, Text = "" };
            Assert.AreEqual("Clears the bottom 2 rows of gems, except gems in shells.", Line("Mirel Tidecall", Sp("Undertow", "wash", 2)));
            Assert.AreEqual("Heals the team 4% for every Tide gem on the board.", Line("Mirel Tidecall", AbilitySets.OldOf("Mirel Tidecall").sp));
            Assert.AreEqual("Turns up to 3 random plain Sun gems into blasts.", Line("Garro Sunhammer", Sp("Sunforge", "temper", 3)));
            Assert.AreEqual("Hits 6x for every Tide gem on the board (up to " + Data.RiptideCap + ").", Line("Oska Deepfang", Sp("Riptide", "nukex", 6)));
            StringAssert.Contains("heals 2% per gem", Line("Oska Deepfang", AbilitySets.OldOf("Oska Deepfang").sp));
        }

        [Test]
        public void ASentenceForAnotherAbilityNeverShows()
        {
            var h = new HeroDef { Name = "Test", Sp = new SpDef { Name = "Kiln Burst", Text = "Hits for #hitx.", Hit = 31 } };
            Assert.AreEqual("Boom, 31x.", MenuText.Ability(h, "Boom, #hitx.", "Kiln Burst"));
            Assert.AreEqual("One big hit for 31x attack.", MenuText.Ability(h, "Boom, #hitx.", "Kindle"));
            h.Sp.Name = "An ability nobody wrote a line for";
            Assert.AreEqual("Hits for 31x.", MenuText.Ability(h, "Boom, #hitx.", "Kiln Burst"), "the rules text is the last resort");
        }

        [Test]
        public void BossAndPieceLinesTakeTheirNumbersFromTheRules()
        {
            foreach (var b in Data.Bosses)
            {
                string s = MenuText.BossHard(b);
                Assert.IsFalse(string.IsNullOrWhiteSpace(s), b.Name); StringAssert.DoesNotContain("#", s, b.Name);
                foreach (var p in b.Pieces) Assert.IsFalse(string.IsNullOrWhiteSpace(MenuText.PieceLine(p, b)), b.Name + " " + p);
            }
            var d = new BossDef { Name = "The Cinder Swarm", Turns = 3, Line = "Plain line.", Mega = new MegaDef { Kind = "sweep" } };
            StringAssert.StartsWith("Attacks every 3 moves.", MenuText.BossHard(d, null));
            d.Turns = 1; StringAssert.StartsWith("Attacks every move.", MenuText.BossHard(d, null));
            d.Mega.Kind = "strike"; Assert.AreEqual("Plain line.", MenuText.BossHard(d, null), "a line that stopped being true must not show");
            d.Spike = 2; StringAssert.Contains("2x strike", MenuText.PieceLine("spike", d)); StringAssert.Contains(Data.PieceFuse + " moves", MenuText.PieceLine("spike", d));
        }

        [Test]
        public void BossPageExplainsOnlyTheWordsItUses()
        {
            string Names(string boss, bool pieces) => string.Join(",", MenuText.Words(System.Array.Find(Data.Bosses, b => b.Name == boss), pieces).ConvertAll(w => w.Name));
            Assert.AreEqual("Frozen", Names("The Hollow Colossus", false));
            Assert.AreEqual("Frozen,Strike", Names("The Hollow Colossus", true), "a board piece replaces its strike, but the page still counts in strikes");
            Assert.AreEqual("Frozen", Names("The Rime Warden", false));
            Assert.AreEqual("Charge", Names("The Veil Tyrant", true));
            Assert.AreEqual("", Names("The Cinder Swarm", true));
        }

        [Test]
        public void BoardActionsShowOnlyWhenTheyCanHappen()
        {
            // the chill and the veil run in every fight; the roots and embers are board pieces and need that switch
            foreach (var d in Data.Bosses)
            {
                Assert.AreEqual((d.ChillThaw > 0 ? 1 : 0) + (d.VeilSwaps > 0 ? 1 : 0), MenuText.BoardLines(d, false).Count, d.Name);
                Assert.AreEqual((d.Pieces.Length > 0 ? 1 : 0) + d.Pieces.Length, MenuText.BoardLines(d, true).Count, d.Name);
                if (d.Pieces.Length > 0) Assert.AreEqual("piece", MenuText.Attacks(d, true)[d.PieceAt]); CollectionAssert.AreEqual(d.Pat, MenuText.Attacks(d, false));
            }
            var c = Data.Bosses[0];
            Assert.AreEqual("It attacks every " + (c.Turns - 1) + " moves.", MenuText.AttackLines(c, false, 1, false)[0], "the sooner contract");
            StringAssert.Contains("1,234 damage", MenuText.MegaLine(c, 1234, 0, false)); StringAssert.Contains("of its health", MenuText.MegaLine(c, 0, 0, false));
            StringAssert.DoesNotContain(MenuText.Weak(c), MenuText.DazeLine(c, false));
        }

        // ---- setting words ----

        [Test]
        public void OldSettingWordsAreReplacedAndTypedOnesStay()
        {
            var old = new SettingInfo { key = "fusion", label = "Special fusion", help = "My own words", favourite = true, defaultOn = false, group = SettingGroup.Debug };
            Assert.IsTrue(SettingText.Refresh(old));
            Assert.AreEqual("Combine special gems", old.label); Assert.AreEqual("My own words", old.help);
            Assert.IsTrue(old.favourite && !old.defaultOn && old.group == SettingGroup.Debug, "only words may change");
            Assert.IsFalse(SettingText.Refresh(old));
            // what the game shows has no old words left, whether or not the asset on disk was refreshed yet
            foreach (var info in HeroesSettings.I.All()) Assert.IsFalse(SettingText.Refresh(info.Copy()), info.key);
        }
    }
}
