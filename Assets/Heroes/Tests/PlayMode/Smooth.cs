using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Frame time and garbage per frame in the heaviest scenes (docs/iteration-plan.md, round 4 item 4), into _run/smooth/. Each scene
    /// plays four times, the first is thrown away (scripts compile and pictures load), and every frame is the median of the other three.
    /// HEROES_SMOOTH=stacks writes who made the garbage instead (slow, so no times). Editor numbers on a PC are only a guide.
    /// </summary>
    [Explicit("measures; run with -testCategory Smooth"), Category("Smooth")]
    public class Smooth
    {
        static readonly int[] Team = { 1, 1, 1, 1, 1 };
        static HeroesGame Hg => FxCapture.Game;
        static Game G => Hg.Game;
        static bool Stacks => Environment.GetEnvironmentVariable("HEROES_SMOOTH") == "stacks";
        /// <summary>HEROES_SMOOTH=film:name writes the frames to _run/clips/name-scene, to compare the pictures before and after a change.</summary>
        static string Film { get { var v = Environment.GetEnvironmentVariable("HEROES_SMOOTH"); return v != null && v.StartsWith("film:") ? v.Substring(5) : null; } }
        static string Dir { get { var d = Path.GetFullPath(Path.Combine(Application.dataPath, "../_run/smooth")); Directory.CreateDirectory(d); return d; } }

        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; SettingsStore.ClearSavedPlayerSettings(); }

        static IEnumerator Measure(string name, int frames, string lab, int boss, int seed, Action<Game> ready, Action start, int stand = 30)
        {
            var ms = new List<double[]>(); var kb = new List<double[]>(); int reps = Film != null ? 1 : Stacks ? 2 : 4;
            for (int rep = 0; rep < reps; rep++)
            {
                yield return FxCapture.Load(seed, boss, lab, Team); CutsceneDirector.FastOverride = false; UnityEngine.Random.InitState(5);
                for (int i = 0; i < 900 && !Rules.CanSwap(G); i++) yield return null;
                yield return FxCapture.Frames(60); ready?.Invoke(G); yield return FxCapture.Frames(stand);
                GC.Collect(); GC.WaitForPendingFinalizers(); yield return FxCapture.Frames(5);
                if (Film != null)
                {
                    yield return null; start(); for (int i = 0; i < frames; i++) { yield return null; foreach (var p in UnityEngine.Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) p.enabled = false;   /* seeded afresh each run */ FxCapture.ClipFrame(Film + "-" + name.Replace(' ', '-'), i); }
                    yield break;
                }
                var m = new double[frames]; var k = new double[frames];
#if UNITY_EDITOR
                if (Stacks && rep == reps - 1) StacksOn();
#endif
                using (var time = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 2))
                using (var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 2))
                {
                    yield return null; start();
                    for (int i = 0; i < frames; i++) { yield return null; m[i] = time.LastValue / 1e6; k[i] = gc.LastValue / 1024.0; }
                }
#if UNITY_EDITOR
                if (Stacks && rep == reps - 1) StacksOut(name);
#endif
                if (rep > 0) { ms.Add(m); kb.Add(k); }
            }
            if (Stacks) yield break;
            double[] Mid(List<double[]> l) => Enumerable.Range(0, frames).Select(i => l.Select(x => x[i]).OrderBy(v => v).ElementAt(l.Count / 2)).ToArray();
            var t = Mid(ms); var g = Mid(kb); double P(double[] x, double p) => x.OrderBy(v => v).ElementAt((int)(p * (x.Length - 1)));
            string line = $"| {name} | {frames} | {P(t, 0.5):0.0} | {P(t, 0.95):0.0} | {t.Max():0.0} (frame {Array.IndexOf(t, t.Max())}) | {t.Count(v => v > 16.7)} | {g.Average():0.0} | {P(g, 0.95):0.0} | {g.Max():0} (frame {Array.IndexOf(g, g.Max())}) | {g.Sum():0} |";
            Debug.Log("[Smooth] " + line); File.AppendAllText(Path.Combine(Dir, "summary.md"), line + "\n");
            File.WriteAllLines(Path.Combine(Dir, name.Replace(' ', '-') + ".csv"), new[] { "frame,ms,kb" }.Concat(Enumerable.Range(0, frames).Select(i => $"{i},{t[i]:0.00},{g[i]:0.0}")));
        }

#if UNITY_EDITOR
        static void StacksOn()
        {
            UnityEditorInternal.ProfilerDriver.ClearAllFrames(); UnityEditorInternal.ProfilerDriver.profileEditor = false; UnityEngine.Profiling.Profiler.enableAllocationCallstacks = true;
            UnityEditorInternal.ProfilerDriver.enabled = true; UnityEngine.Profiling.Profiler.enabled = true;
        }
        /// <summary>Garbage by the nearest of our own methods on the stack, with what called it.</summary>
        static void StacksOut(string name)
        {
            UnityEngine.Profiling.Profiler.enabled = false; UnityEditorInternal.ProfilerDriver.enabled = false;
            var by = new Dictionary<string, (double kb, int n)>(); int first = UnityEditorInternal.ProfilerDriver.firstFrameIndex, last = UnityEditorInternal.ProfilerDriver.lastFrameIndex, frames = 0; var stack = new List<ulong>();
            for (int f = Math.Max(0, first); f <= last; f++)
                using (var v = UnityEditorInternal.ProfilerDriver.GetRawFrameDataView(f, 0))
                {
                    if (v == null || !v.valid) continue; frames++; int id = v.GetMarkerId("GC.Alloc");
                    for (int s = 0; s < v.sampleCount; s++)
                    {
                        if (v.GetSampleMarkerId(s) != id) continue; long size = v.GetSampleMetadataAsLong(s, 0); v.GetSampleCallstack(s, stack); var path = new List<string>(); var notOurs = new List<string>();
                        foreach (var a in stack) { var mi = v.ResolveMethodInfo(a); if (string.IsNullOrEmpty(mi.methodName)) continue; string mn = mi.methodName; if (notOurs.Count < 5) notOurs.Add(mn.Substring(mn.IndexOf('!') + 1)); if (mn.Contains("Heroes")) { path.Add(mn + ":" + mi.sourceFileLine); if (path.Count == 3) break; } }
                        string key = path.Count > 0 ? string.Join(" < ", path) : "(not ours) " + string.Join(" < ", notOurs); by.TryGetValue(key, out var was); by[key] = (was.kb + size / 1024.0, was.n + 1);
                    }
                }
            // the four slowest frames, each marker's own time
            var worst = new List<string>(); var rank = new List<(float ms, int f)>();
            for (int f = Math.Max(0, first); f <= last; f++) using (var v = UnityEditorInternal.ProfilerDriver.GetRawFrameDataView(f, 0)) if (v != null && v.valid) rank.Add((v.frameTimeMs, f));
            foreach (var (ms, f) in rank.OrderByDescending(x => x.ms).Take(4))
                using (var v = UnityEditorInternal.ProfilerDriver.GetRawFrameDataView(f, 0))
                {
                    var own = new Dictionary<string, (double ms, int n)>(); var open = new Stack<(int end, int i)>(); var self = new double[v.sampleCount];
                    for (int s = 0; s < v.sampleCount; s++) { while (open.Count > 0 && s > open.Peek().end) open.Pop(); self[s] = v.GetSampleTimeMs(s); if (open.Count > 0) self[open.Peek().i] -= self[s]; open.Push((s + v.GetSampleChildrenCountRecursive(s), s)); }
                    for (int s = 0; s < v.sampleCount; s++) { var nm = v.GetSampleName(s); own.TryGetValue(nm, out var w); own[nm] = (w.ms + self[s], w.n + 1); }
                    worst.Add($"-- frame {f - Math.Max(0, first)}: {ms:0.0} ms"); worst.AddRange(own.OrderByDescending(x => x.Value.ms).Take(16).Select(x => $"   {x.Value.ms,6:0.00} ms {x.Value.n,5}  {x.Key}"));
                }
            File.WriteAllLines(Path.Combine(Dir, name.Replace(' ', '-') + "-worst.txt"), worst);
            File.WriteAllLines(Path.Combine(Dir, name.Replace(' ', '-') + "-stacks.txt"), new[] { frames + " frames, " + by.Values.Sum(x => x.kb).ToString("0") + " KB" }.Concat(by.OrderByDescending(x => x.Value.kb).Take(70).Select(x => $"{x.Value.kb,8:0.0} KB {x.Value.n,6}  {x.Key}")));
        }
#endif

        static void Still(Game g) { for (int j = 0; j < 25; j++) { g.gems[j] = (j / 5 * 2 + j % 5) % 5; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; } }

        [UnityTest, Order(0), Timeout(900000)] public IEnumerator Idle() { yield return Measure("a still board", 240, HeroesLab, 0, 11, null, () => { }); }

        const string HeroesLab = "elements,teamup,break,pieces,fusion,heropieces,hpstart,combo,chaintaper";

        [UnityTest, Order(1), Timeout(900000)]
        public IEnumerator Chain()
        {
            // a swap on this board whose chain is ten links with no cast; its plain gems are dealt again until there is one
            int a = -1, b = -1;
            yield return Measure("a chain of 10", 300, HeroesLab, 0, 7, g =>
            {
                var r = new System.Random(5); g.boss.Hp = g.boss.Max = 1e7; a = -1;
                for (int tries = 0; tries < 6000 && a < 0; tries++)
                {
                    for (int j = 0; j < 25 && a < 0; j++) foreach (int d in new[] { 1, 5 })
                    {
                        if (j + d >= 25 || d == 1 && j % 5 == 4) continue; var c = GameCopy.Of(g); if (!Rules.SwapGems(c, j, j + d)) continue; int n = 0; bool cast = false;
                        for (int i = 0; i < 3000 && c.res != null && !cast; i++) { n = c.res.Chain; Rules.Step(c, 1 / 60.0); cast = c.cine != null || c.queue.Count > 0; }
                        if (n == 10 && !cast) { a = j; b = j + d; break; }
                    }
                    if (a < 0) do for (int j = 0; j < 25; j++) { if (g.hpc[j] < 0) { g.gems[j] = r.Next(5); g.sg[j] = 0; } } while (Rules.FindGroups(g).Count > 0);
                }
                Assert.GreaterOrEqual(a, 0, "no chain of ten");
            }, () => Assert.IsTrue(Hg.TrySwap(a, b)));
        }

        [UnityTest, Order(2), Timeout(900000)]
        public IEnumerator Rain() { yield return Measure("blast and prism", 300, HeroesLab + ",fuselink", 0, 11, g => { Still(g); g.boss.Hp = g.boss.Max = 1e7; g.sg[11] = 1; g.sg[16] = 2; }, () => Assert.IsTrue(Hg.TrySwap(11, 16))); }

        [UnityTest, Order(3), Timeout(900000)]
        public IEnumerator Mega() { yield return Measure("a mega lands", 240, HeroesLab, 0, 11, g => { Still(g); var b = g.boss; b.Kind = "mega"; b.Alt = null; b.Broken = false; b.Timer = 1; b.Target = 2; b.MegaNeed = 1000000; b.Mdmg = 0; foreach (var h in g.team) h.Hp = h.Max; }, () => G.pendTick = 1); }

        [UnityTest, Order(4), Timeout(900000)]
        public IEnumerator Ice()
        {
            int a = -1, b = -1, line = 2;
            yield return Measure("the ice wall falls", 260, HeroesLab + ",icewall", 1, 7, g =>
            {
                var r = new System.Random(5); g.boss.Hp = g.boss.Max = 1e7; a = -1;
                void Up(Game c) { var x = c.boss; x.Kind = "mega"; x.Alt = null; x.Frost = null; x.Broken = false; x.Timer = 4; x.Target = 2; x.Marks = null; x.Wall = line; x.MegaNeed = 3; x.Mdmg = 0; }
                for (int tries = 0; tries < 6000 && a < 0; tries++)
                {
                    for (int j = 0; j < 25 && a < 0; j++)
                    {
                        if (j % 5 == 4 || !Rules.Across(line, j, j + 1)) continue; var c = GameCopy.Of(g); Up(c); if (!Rules.SwapGems(c, j, j + 1)) continue; int n = 0; bool cast = false;
                        for (int i = 0; i < 3000 && c.res != null; i++) { n = c.res.Chain; Rules.Step(c, 1 / 60.0); cast |= c.cine != null || c.queue.Count > 0; }
                        if (n == 3 && !cast) { a = j; b = j + 1; }
                    }
                    if (a < 0) do for (int j = 0; j < 25; j++) { if (g.hpc[j] < 0) { g.gems[j] = r.Next(5); g.sg[j] = 0; } } while (Rules.FindGroups(g).Count > 0);
                }
                Assert.GreaterOrEqual(a, 0, "no swap across with three links"); Up(g); Hg.Director.Play(new GameEvent("wall").Add("op", "rise").Add("line", line).Add("n", 3));
            }, () => Assert.IsTrue(Hg.TrySwap(a, b)), 160);
        }
    }
}
