// One real fight in the Main scene with play logs on: the file has a header, moves and an end line, and replays.
using System.Collections;
using System.IO;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    [Category("Menus")]
    public class PlayLogPlay
    {
        string dir;
        [TearDown] public void TearDown() { PlayLog.End("quit"); PlayLog.Force = false; PlayLog.FolderOverride = null; try { Directory.Delete(dir, true); } catch (System.Exception) { } }

        [UnityTest, Timeout(120000)]
        public IEnumerator AFightWritesAPlayLog()
        {
            dir = Path.Combine(Path.GetTempPath(), "heroes-playlog-play-" + System.Guid.NewGuid().ToString("N"));
            PlayLog.Force = true; PlayLog.FolderOverride = dir;
            SceneManager.LoadScene("Main");
            yield return null;
            HeroesGame hg = null;
            for (int i = 0; i < 120 && (hg == null || !hg.Started); i++) { yield return null; hg = Object.FindFirstObjectByType<HeroesGame>(); }
            Assert.IsNotNull(hg); Assert.IsTrue(hg.Started);
            hg.NoLog = false;
            hg.StartWith(new GameOptions { Seed = 321, Team = TeamPick.Picks(1, 1, 1, 1, 1), Mode = "moves", Lab = new Lab(), Contracts = new string[0], Boss = 0, Level = 1, Rank = 0 });
            var g = hg.Game;
            Assert.IsNotNull(PlayLog.Current, "a log began with the fight");
            int made = 0;
            for (float t = 0; t < 60f && made < 3; t += Time.unscaledDeltaTime)
            {
                if (Rules.CanSwap(g))
                {
                    bool ok = false;
                    for (int a = 0; a < 25 && !ok; a++) ok = (a % 5 < 4 && hg.TrySwap(a, a + 1)) || (a < 20 && hg.TrySwap(a, a + 5));
                    if (ok) made++;
                }
                yield return null;
            }
            Assert.AreEqual(3, made, "three swaps went in");
            for (float t = 0; t < 20f && !Rules.CanSwap(g); t += Time.unscaledDeltaTime) yield return null;
            FightCheats.Apply(g, FightCheat.Win);
            yield return null; yield return null;
            Assert.IsNull(PlayLog.Current, "the win closed the log");
            var files = Directory.GetFiles(dir, "*.jsonl").OrderBy(f => f, System.StringComparer.Ordinal).ToArray();   // the scene's own first fight may be there too
            var file = files.Last();
            Assert.That(file, Does.EndWith("-321.jsonl"));
            if (files.Length > 1) Assert.That(File.ReadAllLines(files[0]).Last(), Does.Contain("\"reason\":\"left\""), "the fight our StartWith replaced ends as left");
            var lines = File.ReadAllLines(file);
            Assert.That(lines[0], Does.StartWith("{\"k\":\"head\""));
            Assert.That(lines.Last(), Does.StartWith("{\"k\":\"end\""));
            var d = PlayReplay.Parse(lines);
            Assert.GreaterOrEqual(d.Moves.Count, 3);
            Assert.AreEqual(3, d.Actions.Count(x => x.Kind == "swap" && x.Ok));
            Assert.AreEqual("won", (string)d.End["reason"]);
            Assert.IsTrue(d.Head.ContainsKey("settings"));
            Debug.Log("play log sample: " + file + "\n" + string.Join("\n", lines.Take(3).Select(l => l.Length > 400 ? l.Substring(0, 400) + "..." : l)));
        }
    }
}
