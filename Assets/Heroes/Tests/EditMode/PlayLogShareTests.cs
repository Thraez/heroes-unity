using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    /// <summary>What "Share play logs" lets out of the device.</summary>
    public class PlayLogShareTests
    {
        string dir;
        [SetUp] public void SetUp() { dir = Path.Combine(Path.GetTempPath(), "heroes-share-test-" + System.Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); }
        [TearDown] public void TearDown() { try { Directory.Delete(dir, true); } catch (System.Exception) { } PlayLog.Force = false; PlayLog.FolderOverride = null; }

        /// <summary>A few real moves, logged by the game's own log.</summary>
        string Played(int seed = 5)
        {
            PlayLog.Force = true; PlayLog.FolderOverride = dir;
            var o = new GameOptions { Seed = seed, Boss = 0, Mode = "moves", Team = TeamPick.Picks(1, 1, 1, 1, 1), Lab = Lab.Parse("fusion,combo,heropieces,hpstart") };
            var g = Rules.NewGame(o); PlayLog.Begin(g, o, 1 / 60.0);
            for (int move = 0; move < 4; move++)
            {
                bool did = false; for (int j = 0; j < 24 && !did; j++) { int a = j, b = j + 1; if (b % 5 != 0 && PlayLog.Act("swap", a, b, () => Rules.SwapGems(g, a, b))) did = true; else if (j < 20 && PlayLog.Act("swap", a, a + 5, () => Rules.SwapGems(g, a, a + 5))) did = true; }
                for (int i = 0; i < 3000 && !Rules.CanSwap(g) && !g.over; i++) { Rules.Step(g, 1 / 60.0); PlayLog.Stepped(); foreach (var e in g.ev) PlayLog.Event(e); g.ev.Clear(); PlayLog.Tick(); }
            }
            PlayLog.End("quit"); PlayLog.Force = false;
            return Directory.GetFiles(dir, "*.jsonl").OrderBy(f => f).Last();
        }

        /// <summary>Every header field is known here: a new one fails this test until someone decides whether it may be shared.</summary>
        [Test]
        public void EveryHeaderFieldIsEitherSharedOrLeftOutOnPurpose()
        {
            var raw = (Dictionary<string, object>)PlayJson.Parse(File.ReadAllLines(Played())[0]); var head = (Dictionary<string, object>)PlayJson.Parse(PlayLogShare.Clean(PlayJson.Line(raw)));
            CollectionAssert.AreEquivalent(new[] { "time", "utc", "screen", "dpi" }, raw.Keys.Except(head.Keys).ToList(), "left out");
            CollectionAssert.AreEquivalent(new[] { "day", "aspect" }, head.Keys.Except(raw.Keys).ToList(), "in their place");
            Assert.AreEqual(((string)raw["utc"]).Substring(0, 10), head["day"]);
        }

        [Test]
        public void ACleanedLogStillReplaysTheSameFight()
        {
            var f = Played(); var clean = Path.Combine(dir, "clean.jsonl"); File.WriteAllText(clean, PlayLogShare.CleanLog(File.ReadAllLines(f)));
            Assert.AreEqual(File.ReadAllLines(f).Length, File.ReadAllLines(clean).Length);
            var r = PlayReplay.Run(PlayReplay.Load(clean)); Assert.IsTrue(r.Matches, r.Why);
        }

        [Test]
        public void ALogWithAnythingPersonalIsRefusedWhole()
        {
            var lines = File.ReadAllLines(Played()).ToList(); Assert.IsNotNull(PlayLogShare.CleanLog(lines));
            string Note(string v) => PlayJson.Line(new Dictionary<string, object> { ["k"] = "note", ["what"] = v });
            foreach (var bad in new[] { "C:\\Users\\someone\\x", "D:/games", "/data/user/0/app/files", "/storage/emulated/0/x", "\\\\server\\share", "someone@example.com", "https://example.com/x" })
                Assert.IsNull(PlayLogShare.CleanLog(lines.Append(Note(bad)).ToList()), bad);
            Assert.IsNull(PlayLogShare.CleanLog(lines.Append(Note("Pixel 99 Test")).ToList(), new[] { "Pixel 99 test" }), "the device's own name");
            Assert.IsNull(PlayLogShare.CleanLog(lines.Append("{\"k\":\"crash\"}").ToList()), "a kind of line the log does not have");
            Assert.IsNotNull(PlayLogShare.CleanLog(lines.Append("{\"k\":\"move\",\"n\":").ToList()), "a cut-off last line is dropped, the rest goes");
            Assert.IsNull(PlayLogShare.CleanLog(new string[0]));
        }

        [Test]
        public void TheZipHoldsNumberedFilesAndNoTimes()
        {
            var a = Played(5); var b = Played(6); File.WriteAllText(Path.Combine(dir, "99999999.jsonl"), "{\"k\":\"head\"}\n{\"k\":\"note\",\"what\":\"C:/x\"}\n");
            var before = File.ReadAllBytes(a); var zip = Path.Combine(dir, "out", PlayLogShare.ZipName);
            Assert.AreEqual((2, 1), PlayLogShare.Zip(dir, zip));
            using (var z = ZipFile.OpenRead(zip))
            {
                CollectionAssert.AreEqual(new[] { "fight-001.jsonl", "fight-002.jsonl" }, z.Entries.Select(e => e.FullName).ToArray());
                Assert.IsTrue(z.Entries.All(e => e.LastWriteTime.Year == 2000));
                using (var r = new StreamReader(z.Entries[0].Open())) { var s = r.ReadToEnd(); StringAssert.DoesNotContain("\"utc\"", s); StringAssert.DoesNotContain("\"time\"", s); }
            }
            CollectionAssert.AreEqual(before, File.ReadAllBytes(a), "the log on the device is untouched");
            var empty = Path.Combine(dir, "none"); Assert.AreEqual((0, 0), PlayLogShare.Zip(empty, zip)); Assert.IsFalse(File.Exists(zip), "no empty zip, and the old one is gone");
        }
    }
}
