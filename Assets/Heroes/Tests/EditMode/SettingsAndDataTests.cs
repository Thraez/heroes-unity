// Needs "Heroes.Presentation" in the references of Heroes.Tests.EditMode.asmdef (it is not there yet).
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Heroes.Logic;
using Heroes.Presentation;

namespace Heroes.Tests.EditMode
{
    public class SettingsAndDataTests
    {
        const string Prefix = "test.settings.";

        [TestCase("Assets/Heroes/Art/Portraits/pyra-flint.png", 768, UnityEditor.TextureImporterFormat.ASTC_6x6)]
        [TestCase("Assets/Heroes/Art/Cutscenes/pyra-flint/pyra-flint-figure.png", 2048, UnityEditor.TextureImporterFormat.ASTC_6x6)]
        [TestCase("Assets/Heroes/Resources/UI/ui-panel.png", 2048, UnityEditor.TextureImporterFormat.ASTC_4x4)]
        [TestCase("Assets/Heroes/Resources/VFX/fx-glow.png", 2048, UnityEditor.TextureImporterFormat.ASTC_5x5)]
        [TestCase("Assets/Heroes/Art/Bosses/cinder-swarm/cinder-swarm.png", 512, UnityEditor.TextureImporterFormat.ASTC_6x6)]
        [TestCase("Assets/Heroes/Art/Bosses/cinder-swarm/cinder-swarm-bg.png", 2048, UnityEditor.TextureImporterFormat.ASTC_8x8)]
        [TestCase("Assets/Heroes/Art/Cutscenes/wren-gloamweaver/wren-gloamweaver-bg.png", 2048, UnityEditor.TextureImporterFormat.ASTC_6x6)]
        [TestCase("Assets/Heroes/Art/Cutscenes/pyra-flint/pyra-flint-cutin.png", 2048, UnityEditor.TextureImporterFormat.ASTC_6x6)]
        [TestCase("Assets/Heroes/Resources/UI/ui-map-1.png", 2048, UnityEditor.TextureImporterFormat.ASTC_8x8)]
        [TestCase("Assets/Heroes/Resources/VFX/flip-tide-crown.png", 2048, UnityEditor.TextureImporterFormat.ASTC_4x4)]
        public void AndroidArtSettings(string path, int size, UnityEditor.TextureImporterFormat format)
        {
            var s = Heroes.Editor.ArtPostprocessor.Android(path);
            Assert.AreEqual("Android", s.name); Assert.IsTrue(s.overridden);
            Assert.AreEqual(size, s.maxTextureSize); Assert.AreEqual(format, s.format);
        }

        static HeroesCatalog CatalogFromCode()
        {
            var cat = ScriptableObject.CreateInstance<HeroesCatalog>();
            for (int c = 0; c < Data.Heroes.Length; c++)
                for (int p = 0; p < Data.Heroes[c].Length; p++)
                { var a = ScriptableObject.CreateInstance<HeroAsset>(); a.FillFromCode(HeroesCatalog.CodeHero(c, p), c, p); cat.heroes.Add(a); }
            for (int i = 0; i < Data.Bosses.Length; i++)
            { var a = ScriptableObject.CreateInstance<BossAsset>(); a.FillFromCode(HeroesCatalog.CodeBoss(i)); cat.bosses.Add(a); }
            return cat;
        }

        static string Dump(HeroDef h) => $"{h.Name}|{h.R}|{h.Hp}|{h.Atk}|{h.Need}|{h.Passive}|{h.Want}|{h.Sp.Name}|{h.Sp.Kind}|{h.Sp.Text}|{h.Sp.Pow}|{h.Sp.Hit}|{h.Sp.Rest}|{h.Sp.Heal}";
        static string Dump(BossDef b) =>
            $"{b.Name}|{b.Line}|{b.Rule}|{b.Body}|{b.Rim}|{b.Eye}|{b.El}|{b.First}|{b.Turns}|{b.Par}|{b.PieceAt}|{b.Ice}|{b.Thaw}|{b.SlashThaw}|{b.HushMoves}" +
            $"|{string.Join(";", b.Traits ?? new string[0])}|{string.Join(";", b.Pat ?? new string[0])}|{string.Join(";", b.Pieces ?? new string[0])}" +
            $"|{b.Solo?.Hp}|{b.Solo?.Dmg}|{b.Solo?.Par}|{b.Mega?.Name}|{b.Mega?.Kind}|{b.Mega?.Mul}|{b.Mega?.T}|{b.Mega?.Ice}|{b.Mega?.Hush}" +
            $"|{b.MegaBreak}|{b.Hp}|{b.Strike}|{b.Sweep}|{b.Frost}|{b.Slash}|{b.Grow}|{b.Drain}|{b.DrainAll}|{b.Spike}|{b.RootShells}|{b.ChillThaw}|{b.VeilSwaps}|{b.Embers}|{b.EmberBurn}";

        static List<string> DumpAll()
        {
            var l = new List<string>();
            foreach (var col in Data.Heroes) foreach (var h in col) l.Add(Dump(h));
            foreach (var b in Data.Bosses) l.Add(Dump(b));
            return l;
        }

        [Test]
        public void CatalogFromCodeDefaultsChangesNothing()
        {
            var before = DumpAll();
            var cat = CatalogFromCode();
            int n = cat.ApplyToLogic();
            Assert.AreEqual(Data.Heroes[0].Length + Data.Heroes[1].Length + Data.Heroes[2].Length + Data.Heroes[3].Length + Data.Heroes[4].Length + Data.Bosses.Length, n);
            CollectionAssert.AreEqual(before, DumpAll());
        }

        // The hero and boss files the game ships, against the numbers and text in Data.cs. A failure names the hero or boss.
        [Test]
        public void CatalogOnDiskMatchesTheCode()
        {
            HeroesCatalog.ClearCache();
            var cat = HeroesCatalog.I;
            Assert.IsNotNull(cat, "Resources/HeroesCatalog is missing");
            try
            {
                var code = CodeDump();
                Assert.AreEqual(code.Count, cat.ApplyToLogic(), "a hero or boss has no file");
                CollectionAssert.AreEqual(code, DumpAll());
            }
            finally { HeroesCatalog.RestoreCodeDefaults(); HeroesCatalog.ClearCache(); }
        }

        [Test]
        public void CatalogTunedHeroChangesLogicThenRestores()
        {
            var cat = CatalogFromCode();
            var def = Data.Heroes[0][0]; var was = def.Hp; var strikeWas = Data.Bosses[0].Strike;
            try
            {
                cat.Hero(def.Name).hp = was + 11; cat.Boss(Data.Bosses[0].Name).strike = strikeWas + 1;
                cat.ApplyToLogic();
                Assert.AreEqual(was + 11, def.Hp); Assert.AreEqual(strikeWas + 1, Data.Bosses[0].Strike);
            }
            finally { cat.Hero(def.Name).hp = was; cat.Boss(Data.Bosses[0].Name).strike = strikeWas; cat.ApplyToLogic(); }
            CollectionAssert.AreEqual(CodeDump(), DumpAll());
        }

        static List<string> CodeDump()
        {
            var l = new List<string>();
            for (int c = 0; c < Data.Heroes.Length; c++) for (int p = 0; p < Data.Heroes[c].Length; p++) l.Add(Dump(HeroesCatalog.CodeHero(c, p)));
            for (int i = 0; i < Data.Bosses.Length; i++) l.Add(Dump(HeroesCatalog.CodeBoss(i)));
            return l;
        }

        static SettingsStore NewStore() { var s = new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), Prefix); s.DeleteSaved(); return s.Load(); }

        [TearDown] public void TearDown() { new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), Prefix).DeleteSaved(); }

        [Test]
        public void StoreStartsAtDefaults()
        {
            var s = NewStore(); var d = s.Defaults;
            Assert.IsTrue(s.GetBool("gate")); Assert.IsFalse(s.GetBool("fastfx")); Assert.IsFalse(s.GetBool("reducedmotion"));
            foreach (var sw in Data.LabSwitches) Assert.AreEqual(System.Array.IndexOf(HeroesSettings.Favourites, sw.Key) >= 0 || System.Array.IndexOf(HeroesSettings.LabOn, sw.Key) >= 0, s.GetBool(sw.Key), sw.Key);
            Assert.AreEqual(1, s.GetInt("level")); Assert.AreEqual(0, s.GetInt("rank"));
            Assert.AreEqual("moves", s.GetString("mode")); Assert.AreEqual("run", s.GetString("boss")); Assert.IsFalse(s.GetBool("timedbutton"));
            Assert.AreEqual(0, s.Contracts().Length);
            var o = s.BuildOptions(7); Assert.IsNull(o.Boss); Assert.AreEqual(5, o.Team.Length);
        }

        [Test]
        public void StoreRoundTripsEveryKey()
        {
            var a = NewStore(); var contractsOn = 0;
            foreach (var info in a.Defaults.All())
            {
                switch (info.kind)
                {
                    case SettingKind.Toggle:
                        bool isCon = System.Array.Exists(Data.Contracts, c => c.Key == info.key);
                        if (isCon && contractsOn >= Data.ConMax) { Assert.IsFalse(a.SetBool(info.key, true), "third contract must be refused"); break; }
                        if (isCon) contractsOn++;
                        Assert.IsTrue(a.SetBool(info.key, !info.defaultOn)); break;
                    case SettingKind.Number: Assert.IsTrue(a.SetInt(info.key, info.max)); break;
                    case SettingKind.Choice: Assert.IsTrue(a.SetString(info.key, info.choices[info.choices.Length - 1])); break;
                }
            }
            a.Team = new[] { TeamPick.Pair(0, 2), TeamPick.Pair(0, 1), TeamPick.Of(3), TeamPick.Of(0), TeamPick.Of(2) };

            var b = new SettingsStore(a.Defaults, Prefix).Load();
            foreach (var info in a.Defaults.All())
            {
                switch (info.kind)
                {
                    case SettingKind.Toggle: Assert.AreEqual(a.GetBool(info.key), b.GetBool(info.key), info.key); break;
                    case SettingKind.Number: Assert.AreEqual(a.GetInt(info.key), b.GetInt(info.key), info.key); break;
                    case SettingKind.Choice: Assert.AreEqual(a.GetString(info.key), b.GetString(info.key), info.key); break;
                }
            }
            Assert.AreEqual(50, b.GetInt("level")); Assert.AreEqual(5, b.GetInt("rank"));
            var t = b.Team; Assert.AreEqual(5, t.Length);
            Assert.IsTrue(t[0].IsPair && t[0].C == 0 && t[0].Pick == 2); Assert.IsTrue(!t[2].IsPair && t[2].Pick == 3);
        }

        [Test]
        public void BuildOptionsMapsValues()
        {
            var s = NewStore();
            s.SetBool("shapes", true); s.SetBool("break", true); s.SetBool("preview", true);
            s.SetBool("bench", true); s.SetBool("sooner", true); Assert.IsFalse(s.SetBool("bosshp", true));
            s.SetInt("level", 12); s.SetInt("rank", 3); s.SetInt("level", 99);
            s.SetString("boss", "2"); s.SetString("mode", "timed"); Assert.IsFalse(s.SetString("mode", "nonsense"));
            s.Team = TeamPick.Picks(0, 1, 2, 0, 1);
            var o = s.BuildOptions(1234);
            Assert.AreEqual(1234, o.Seed); Assert.AreEqual(2, o.Boss); Assert.AreEqual("timed", o.Mode);
            Assert.AreEqual(50, o.Level); Assert.AreEqual(3, o.Rank);
            Assert.IsTrue(o.Lab.shapes && o.Lab.@break && o.Lab.preview); Assert.IsFalse(o.Lab.boosts || o.Lab.freepick);
            CollectionAssert.AreEqual(new[] { "sooner", "bench" }, o.Contracts);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 0, 1 }, System.Array.ConvertAll(o.Team, p => p.Pick));
            s.SetString("boss", "run"); Assert.IsNull(s.BuildOptions(1).Boss);
        }

        [Test]
        public void ResetToDefaultsRestoresAndRaisesChanged()
        {
            var s = NewStore(); var changed = new List<string>();
            s.SetBool("gate", false); s.SetInt("level", 9);
            s.Changed += k => changed.Add(k);
            s.ResetToDefaults();
            Assert.IsTrue(s.GetBool("gate")); Assert.AreEqual(1, s.GetInt("level"));
            CollectionAssert.IsSupersetOf(changed, new[] { "gate", "level" });
            Assert.IsTrue(new SettingsStore(s.Defaults, Prefix).Load().GetBool("gate"));
        }

        [Test]
        public void PiecesFromTheStartIsTheDefaultAndEachSwitchTakesItsNewDefaultInItsOwnRound()
        {
            var s = NewStore(); Assert.IsTrue(s.GetBool("hpstart")); Assert.IsTrue(s.BuildOptions(1).Lab.hpstart); Assert.IsTrue(HeroesSettings.I.DefaultBool("hpstart"), "the shipped settings asset says so too");
            Assert.IsFalse(s.GetBool(HeroesSettings.SwapWorth), "the owner found the number on a held swap strange"); Assert.IsTrue(s.GetBool(HeroesSettings.Combo)); Assert.IsTrue(HeroesSettings.I.DefaultBool("combo")); Assert.IsFalse(HeroesSettings.I.DefaultBool("swapworth"));
            PlayerPrefs.SetString(Prefix + SettingsStore.PrefLab, "{\"briskcasts\":false,\"hpstart\":false,\"defaults\":1}");
            s = new SettingsStore(s.Defaults, Prefix).Load();
            Assert.IsTrue(s.GetBool("hpstart"), "a save from the first round takes the second round's default"); Assert.IsFalse(s.GetBool(HeroesSettings.BriskCasts), "and keeps what was chosen since the first");
            s.SetBool("hpstart", false);
            Assert.IsFalse(new SettingsStore(s.Defaults, Prefix).Load().GetBool("hpstart"), "switched off after that, it stays off");
        }

        [Test]
        public void LongChainsChargeLessIsOnInANewDefaultGameAndReachesSavesFromBefore()
        {
            var s = NewStore(); Assert.IsTrue(s.GetBool("chaintaper")); Assert.IsTrue(s.BuildOptions(1).Lab.chaintaper, "a new default game has it on");
            Assert.IsTrue(HeroesSettings.I.DefaultBool("chaintaper"), "the shipped settings asset says so too");
            Assert.IsFalse(new Lab().chaintaper, "the rules' own Lab stays all off, so bots and parity recordings are unchanged");
            PlayerPrefs.SetString(Prefix + SettingsStore.PrefLab, "{\"chaintaper\":false,\"hpstart\":false,\"defaults\":2}");
            s = new SettingsStore(s.Defaults, Prefix).Load();
            Assert.IsTrue(s.GetBool("chaintaper"), "a save from round 2 takes the round 3 default"); Assert.IsFalse(s.GetBool("hpstart"), "and keeps what was chosen since round 2");
            s.SetBool("chaintaper", false);
            Assert.IsFalse(new SettingsStore(s.Defaults, Prefix).Load().GetBool("chaintaper"), "switched off after that, it stays off");
        }

        // The owner, 30 Dec: "please make those recommendations on by default".
        [Test]
        public void TheRecommendedSwitchesAreOnAndReachSavesFromBefore()
        {
            string[] now = { "wounded", "counter", "roots", "icewall", "lure", "curtain", "fuselink", "quickchain" };
            var s = NewStore(); foreach (var k in now) { Assert.IsTrue(s.GetBool(k), k); Assert.IsTrue(HeroesSettings.I.DefaultBool(k), k + " in the shipped asset"); }
            Assert.IsFalse(s.GetBool("revive")); Assert.IsFalse(HeroesSettings.I.DefaultBool("revive"));
            PlayerPrefs.SetString(Prefix + SettingsStore.PrefLab, "{\"revive\":true,\"allopen\":true,\"chaintaper\":false," + string.Join(",", now.Select(k => "\"" + k + "\":false")) + ",\"defaults\":4}");
            s = new SettingsStore(s.Defaults, Prefix).Load(); foreach (var k in now) Assert.IsTrue(s.GetBool(k), k + ": a save from round 4 takes the new default");
            Assert.IsFalse(s.GetBool("revive"), "Wounded heroes does its job"); Assert.IsTrue(s.GetBool("allopen"), "and everything else stays as it was"); Assert.IsFalse(s.GetBool("chaintaper"));
            s.SetBool("wounded", false); s.SetBool("revive", true); s = new SettingsStore(s.Defaults, Prefix).Load();
            Assert.IsFalse(s.GetBool("wounded"), "switched off after that, it stays off"); Assert.IsTrue(s.GetBool("revive"));
        }

        [Test]
        public void ASaveFromBeforeTakesTheNewBriskCastsDefaultOnceAndKeepsALaterChoice()
        {
            var s = NewStore(); Assert.IsTrue(s.GetBool(HeroesSettings.BriskCasts), "on by default since 17 Dec");
            PlayerPrefs.SetString(Prefix + SettingsStore.PrefLab, "{\"briskcasts\":false,\"fuseleft\":true,\"lightpieces\":true}");
            s = new SettingsStore(s.Defaults, Prefix).Load();
            Assert.IsTrue(s.GetBool(HeroesSettings.BriskCasts), "an old save takes the new default"); Assert.IsTrue(s.GetBool("fuseleft"), "and keeps the rest");
            s.SetBool(HeroesSettings.BriskCasts, false);
            Assert.IsFalse(new SettingsStore(s.Defaults, Prefix).Load().GetBool(HeroesSettings.BriskCasts), "switched off after that, it stays off");
        }

        [Test]
        public void ResetAllIsAFreshInstall()
        {
            var s = NewStore(); var changed = new List<string>();
            Assert.IsFalse(s.GetBool(HeroesSettings.TestButtons), "the test buttons are off by default");
            s.SetBool(HeroesSettings.TestButtons, true); s.SetBool("gate", false); s.Team = TeamPick.Picks(0, 2, 0, 2, 0);
            Assert.IsTrue(new SettingsStore(s.Defaults, Prefix).Load().GetBool(HeroesSettings.TestButtons), "the switch is saved");
            s.RecordFight("b0|11111", true, 500, 3, 20, 90, 4); s.AddFeats(new[] { "Someone" });
            s.Changed += k => changed.Add(k);
            s.ResetAll();
            Assert.IsTrue(s.GetBool("gate")); Assert.IsFalse(s.GetBool(HeroesSettings.TestButtons)); Assert.AreEqual(1, s.Team[1].Pick);
            Assert.IsNull(s.GetBest("b0|11111")); Assert.AreEqual(0, s.FeatCount); Assert.IsNull(s.BestForBoss(0));
            CollectionAssert.IsSupersetOf(changed, new[] { "gate", HeroesSettings.TestButtons, "team", "reset" });
            var again = new SettingsStore(s.Defaults, Prefix).Load();
            Assert.IsNull(again.GetBest("b0|11111")); Assert.AreEqual(0, again.FeatCount); Assert.IsTrue(again.GetBool("gate"));
        }

        [Test]
        public void BestsAndFeatsRoundTrip()
        {
            var s = NewStore();
            string key = SettingsStore.BestKey(true, 1, new[] { "sooner", "bench" }, TeamPick.Picks(0, 1, 2, 0, 1), false, 3, 2);
            Assert.AreEqual("b1|Cbench+sooner|01201|L3R2", key);
            Assert.AreEqual("run|11111", SettingsStore.BestKey(false, 0, null, TeamPick.Picks(1, 1, 1, 1, 1), false, 1, 0));
            var u = s.RecordFight(key, true, 5000, 2, 30, 400, 4);
            Assert.IsTrue(u.NewScore && u.NewStars && u.NewMoves && u.NewHit && u.NewChain);
            var u2 = s.RecordFight(key, true, 4000, 3, 35, 500, 3);
            Assert.IsFalse(u2.NewScore); Assert.IsTrue(u2.NewStars); Assert.IsFalse(u2.NewMoves); Assert.IsTrue(u2.NewHit); Assert.IsFalse(u2.NewChain);
            var fresh = s.AddFeats(new[] { "Pyra Flint", "Moss Tender" }); Assert.AreEqual(2, fresh.Count);
            Assert.AreEqual(0, s.AddFeats(new[] { "Pyra Flint" }).Count);

            var r = new SettingsStore(s.Defaults, Prefix).Load(); var b = r.GetBest(key);
            Assert.AreEqual(5000, b.Score); Assert.AreEqual(3, b.Stars); Assert.AreEqual(30, b.Moves); Assert.AreEqual(500, b.Hit); Assert.AreEqual(4, b.Chain);
            Assert.IsTrue(r.HasFeat("Pyra Flint") && r.HasFeat("Moss Tender") && !r.HasFeat("Vey Duskling"));
        }

        [Test]
        public void EverySwitchAndContractHasASettingInfo()
        {
            foreach (var settings in new[] { HeroesSettings.CreateWithCodeDefaults(), HeroesSettings.I })
            {
                foreach (var sw in Data.LabSwitches)
                {
                    var i = settings.Info(sw.Key);
                    Assert.IsNotNull(i, "no SettingInfo for Lab switch " + sw.Key);
                    Assert.AreEqual(SettingKind.Toggle, i.kind); Assert.AreEqual(SettingGroup.Lab, i.group); Assert.IsFalse(string.IsNullOrEmpty(i.help));
                }
                foreach (var c in Data.Contracts)
                {
                    var i = settings.Info(c.Key);
                    Assert.IsNotNull(i, "no SettingInfo for contract " + c.Key); Assert.AreEqual(SettingKind.Toggle, i.kind);
                }
                foreach (var k in new[] { "gate", "fastfx", "reducedmotion", "level", "rank", "mode", "boss", "timedbutton" }) Assert.IsNotNull(settings.Info(k), k);
                var fav = settings.ShortPanel().ConvertAll(x => x.key);
                CollectionAssert.AreEquivalent(new[] { "gate", "elements", "teamup", "break", "pieces", "fusion", "heropieces", "playlogs" }, fav);
                Assert.IsFalse(settings.DefaultBool("preview"), "next-gem preview is off by default (user, 13 Dec)");
                foreach (var k in fav) Assert.IsTrue(settings.DefaultBool(k), k + " should be on by default");
                StringAssert.DoesNotContain("15 heroes", settings.Info("freepick").help);
            }
        }
    }
}
