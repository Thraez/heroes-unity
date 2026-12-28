// Play logs (Logic/PlayRecord.cs, Presentation/PlayLog.cs): the writer, the setting, and the replay of a recorded bot fight.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    /// <summary>Play logs stay off for every EditMode test unless a test turns them on, and never write to the real folder.</summary>
    [SetUpFixture]
    public class PlayLogsOffInEditMode
    {
        [OneTimeSetUp] public void Off() { PlayLog.Force = false; }
        [OneTimeTearDown] public void Back() { PlayLog.Force = null; PlayLog.FolderOverride = null; }
    }

    public class PlayLogTests
    {
        string dir;
        [SetUp] public void SetUp() { dir = Path.Combine(Path.GetTempPath(), "heroes-playlog-test-" + System.Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); }
        [TearDown] public void TearDown() { try { Directory.Delete(dir, true); } catch (System.Exception) { } }

        [Test]
        public void Json_round_trips_numbers_strings_and_lists()
        {
            var line = PlayJson.Line(new Dictionary<string, object> { ["a"] = 0.1 + 0.2, ["b"] = "x \"y\"\n", ["c"] = new List<int> { 1, 2 }, ["d"] = double.NaN, ["e"] = true, ["f"] = null });
            var o = (Dictionary<string, object>)PlayJson.Parse(line);
            Assert.AreEqual(0.1 + 0.2, (double)o["a"]);
            Assert.AreEqual("x \"y\"\n", o["b"]);
            CollectionAssert.AreEqual(new object[] { 1.0, 2.0 }, (List<object>)o["c"]);
            Assert.IsNull(o["d"]); Assert.AreEqual(true, o["e"]); Assert.IsNull(o["f"]);
            Assert.IsNull(PlayJson.Parse("{\"k\":\"move\",\"n\":"), "a cut-off line reads as nothing, not a throw");
        }

        [Test]
        public void Writer_buffers_until_flush_and_prunes_old_files()
        {
            for (int i = 0; i < 5; i++) File.WriteAllText(Path.Combine(dir, "2026010" + i + ".jsonl"), "{}");
            PlayLogFile.Prune(dir, 3);
            CollectionAssert.AreEqual(new[] { "20260102.jsonl", "20260103.jsonl", "20260104.jsonl" }, Directory.GetFiles(dir, "*.jsonl").Select(Path.GetFileName).OrderBy(x => x).ToArray());
            var f = new PlayLogFile(dir, "z.jsonl");
            f.Add(new Dictionary<string, object> { ["k"] = "head" });
            Assert.IsFalse(File.Exists(f.Path), "nothing on disk before a flush");
            f.Flush(); f.Add(new Dictionary<string, object> { ["k"] = "end" }); f.Flush();
            CollectionAssert.AreEqual(new[] { "{\"k\":\"head\"}", "{\"k\":\"end\"}" }, File.ReadAllLines(f.Path));
        }

        [Test]
        public void Writer_never_throws_on_a_folder_it_cannot_use()
        {
            var bad = Path.Combine(dir, "file");
            File.WriteAllText(bad, "x");
            var f = new PlayLogFile(Path.Combine(bad, "under"), "a.jsonl");
            Assert.IsTrue(f.Broken);
            Assert.DoesNotThrow(() => { f.Add(new Dictionary<string, object>()); f.Flush(); });
        }

        [Test]
        public void Setting_is_in_the_settings_group_on_by_default_and_saved()
        {
            var info = HeroesSettings.CreateWithCodeDefaults().Info(HeroesSettings.PlayLogs);
            Assert.IsNotNull(info);
            Assert.AreEqual(SettingGroup.Settings, info.group);
            Assert.IsTrue(info.defaultOn);
            Assert.AreEqual("Save play logs", SettingText.Label(HeroesSettings.PlayLogs));
            Assert.IsFalse(string.IsNullOrEmpty(SettingText.Help(HeroesSettings.PlayLogs)));
            const string pre = "test.playlog.";
            var a = new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), pre); a.DeleteSaved(); a.Load();
            try
            {
                Assert.IsTrue(a.GetBool(HeroesSettings.PlayLogs));
                a.SetBool(HeroesSettings.PlayLogs, false); a.Save();
                Assert.IsFalse(new SettingsStore(a.Defaults, pre).Load().GetBool(HeroesSettings.PlayLogs));
            }
            finally { a.DeleteSaved(); }
        }

        [Test]
        public void Logs_are_off_under_tests_unless_a_test_turns_them_on()
        {
            Assert.IsFalse(PlayLog.On);
            PlayLog.Force = true; try { Assert.IsTrue(PlayLog.On); } finally { PlayLog.Force = false; }
        }

        /// <summary>A plain bot: the first legal swap each time the board is still, and every full bar fired at once.</summary>
        internal static string RecordBotFight(string dir, Lab lab, int seed, int? boss, int maxSteps, TeamPick[] team = null)
        {
            var o = new GameOptions { Seed = seed, Team = team ?? TeamPick.Picks(0, 1, 2, 1, 0), Mode = "moves", Lab = lab, Contracts = new string[0], Boss = boss, Level = 1, Rank = 0 };
            var g = Rules.NewGame(o);
            var file = new PlayLogFile(dir, "bot-" + seed + ".jsonl");
            var rec = new PlayRecorder(g, file);
            rec.Header(o, 1.0 / 60, new Dictionary<string, object> { ["kind"] = "test" });
            var rng = new Rng(seed * 7 + 1);
            for (int s = 0; s < maxSteps && !g.over; s++)
            {
                Rules.Step(g, 1.0 / 60); rec.Stepped();
                foreach (var e in g.ev) rec.Event(e);
                g.ev.Clear();
                rec.Tick();
                if (g.over) break;
                if (g.offer != null) { var l = rec.Action("boost", 0, -1); Rules.PickBoost(g, 0); rec.Done(l, true); continue; }
                if (lab.tapfire) for (int i = 0; i < 5; i++) if (Rules.CanFire(g, i)) { var l = rec.Action("fire", i, -1); rec.Done(l, Rules.FireHero(g, i)); break; }
                if (!Rules.CanSwap(g) || s % 20 != 0) continue;
                int start = (int)(rng.Next() * 25);
                for (int k = 0; k < 50; k++)
                {
                    int a = (start + k / 2) % 25, b = k % 2 == 0 ? a + 1 : a + 5;
                    if (b >= 25 || !Rules.GemAdj(a, b) || Rules.FixedCell(g, a) || Rules.FixedCell(g, b)) continue;
                    var gm = (int[])g.gems.Clone(); int t = gm[a]; gm[a] = gm[b]; gm[b] = t;
                    if (Rules.FindGroups(g, gm, g.piece).Count == 0) continue;
                    var l = rec.Action("swap", a, b); rec.Done(l, Rules.SwapGems(g, a, b)); break;
                }
            }
            rec.End(null);
            return file.Path;
        }

        [Test]
        public void A_recorded_bot_fight_replays_to_the_same_end()
        {
            var path = RecordBotFight(dir, new Lab { tapfire = true, combo = true }, 4242, 0, 120000);
            var lines = File.ReadAllLines(path);
            Assert.That(lines[0], Does.StartWith("{\"k\":\"head\""));
            Assert.That(lines.Last(), Does.StartWith("{\"k\":\"end\""));
            var d = PlayReplay.Load(path);
            Assert.Greater(d.Moves.Count, 5, "the bot made moves");
            Assert.Greater(d.Actions.Count(a => a.Kind == "fire"), 0, "the bot fired a hero");
            var r = PlayReplay.Run(d);
            Assert.IsTrue(r.Matches, r.Why);
            try { Directory.CreateDirectory("_run"); File.Copy(path, Path.Combine("_run", "playlog-sample.jsonl"), true); } catch (System.Exception) { }   // a sample to read (git-ignored)
        }

        static Game NewFight(int seed, out GameOptions o)
        {
            o = new GameOptions { Seed = seed, Team = TeamPick.Picks(0, 1, 2, 1, 0), Mode = "moves", Lab = new Lab(), Contracts = new string[0], Boss = null, Level = 1, Rank = 0 };
            return Rules.NewGame(o);
        }

        [Test]
        public void Several_fights_in_a_row_each_get_a_complete_file()
        {
            PlayLog.Force = true; PlayLog.FolderOverride = dir;
            try
            {
                for (int i = 0; i < 4; i++) { var g = NewFight(500 + i, out var o); PlayLog.Begin(g, o, 1.0 / 60); Assert.IsNotNull(PlayLog.Current, "fight " + i + " began a log"); }
                PlayLog.End("quit");
            }
            finally { PlayLog.Force = false; PlayLog.FolderOverride = null; }
            var files = Directory.GetFiles(dir, "*.jsonl");
            Assert.AreEqual(4, files.Length, "one file a fight");
            foreach (var f in files)
            {
                var lines = File.ReadAllLines(f);
                Assert.That(lines.First(), Does.StartWith("{\"k\":\"head\""), f);
                Assert.That(lines.Last(), Does.StartWith("{\"k\":\"end\""), f + " has its end line");
            }
        }

        [Test]
        public void A_script_reload_mid_fight_closes_the_file_and_says_why()
        {
            PlayLog.Force = true; PlayLog.FolderOverride = dir;
            try
            {
                var g = NewFight(77, out var o); PlayLog.Begin(g, o, 1.0 / 60);
                PlayLog.Reloading();
                Assert.IsNull(PlayLog.Current, "nothing is left half open");
            }
            finally { PlayLog.Force = false; PlayLog.FolderOverride = null; }
            var lines = File.ReadAllLines(Directory.GetFiles(dir, "*.jsonl").Single());
            Assert.That(lines.Last(), Does.StartWith("{\"k\":\"end\""));
            Assert.That(lines.Last(), Does.Contain("\"reason\":\"reload\""));
            Assert.IsTrue(lines.Any(l => l.Contains("\"k\":\"note\"") && l.Contains("\"what\":\"reload\"")), "a note marks the reload");
        }

        [Test]
        public void Replay_reads_a_log_cut_off_mid_line()
        {
            var path = RecordBotFight(dir, new Lab(), 99, 1, 6000);
            var lines = File.ReadAllLines(path).ToList();
            lines.RemoveAt(lines.Count - 1);             // no end line
            lines.Add(lines[lines.Count - 1].Substring(0, 20));   // and half a line
            var d = PlayReplay.Parse(lines);
            Assert.IsNotNull(d.Head); Assert.IsNull(d.End);
            var r = PlayReplay.Run(d);
            Assert.AreEqual(-1, r.FirstDiff, r.Why);
        }

        [Test]
        public void A_changed_log_says_which_move_parts_ways()
        {
            var path = RecordBotFight(dir, new Lab(), 7, 0, 20000);
            var d = PlayReplay.Load(path);
            Assume.That(d.Moves.Count, Is.GreaterThan(3));
            ((Dictionary<string, object>)d.Head["options"])["seed"] = 8.0;   // another board from the start
            var r = PlayReplay.Run(d);
            Assert.IsFalse(r.Matches);
            Assert.AreEqual(1, r.FirstDiff, r.Why);
        }
    }
}
