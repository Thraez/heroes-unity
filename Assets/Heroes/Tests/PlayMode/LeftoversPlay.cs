using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.Presentation.Audio;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Setting "Leftover specials go off", in real fights won by a swap: the rules end up the same with it on and off, and the results open.</summary>
    public class LeftoversPlay
    {
        // the swap makes three Tides in the fourth row and ends the fight; a hero piece sits in the last corner
        internal static readonly string[] Rows = { "02342", "23402", "40324", "11033", "04131" };
        internal static readonly (int, int)[] One = { (6, 1) }, Three = { (6, 1), (20, 1), (13, 2) }, Six = { (1, 1), (8, 1), (20, 1), (10, 1), (13, 2), (4, 2) };

        [TearDown] public void Clean() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; SettingsStore.ClearSavedPlayerSettings(); }

        internal static void Lay(Game g, (int cell, int kind)[] specials)
        {
            for (int j = 0; j < 25; j++) { g.gems[j] = Rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; if (g.hpc != null) g.hpc[j] = -1; }
            foreach (var (cell, kind) in specials) g.sg[cell] = kind;
            if (g.hpc != null) { g.hpq.Clear(); g.hpc[24] = Array.FindIndex(g.team, h => h.C == g.gems[24]); foreach (var h in g.team) if (Rules.HeroCell(g, h.Slot) < 0) { g.hpq.Add(h.Slot); g.hpIn[h.Slot] = 99; } }
            g.boss.Hp = 1; g.boss.Timer = 99;
        }

        internal static IEnumerator Win(HeroesGame hg)
        {
            var g = hg.Game; for (int i = 0; i < 900 && (!Rules.CanSwap(g) || hg.Busy); i++) yield return null;
            Assert.IsTrue(Rules.SwapGems(g, 17, 22), "no swap"); for (int i = 0; i < 300 && !g.over; i++) yield return null; Assert.IsTrue(g.over && g.won, "the swap did not win");
        }

        /// <summary>Every field and property of the fight as text, so two fights can be held side by side.</summary>
        static string Dump(object o)
        {
            var sb = new StringBuilder(); var seen = new Dictionary<object, int>(new ByRef());
            void Go(string name, object v, int deep)
            {
                sb.Append(name).Append('=');
                if (v == null) { sb.Append("null\n"); return; }
                var t = v.GetType();
                if (t.IsPrimitive || t.IsEnum || v is string) { sb.Append(Convert.ToString(v, CultureInfo.InvariantCulture)).Append('\n'); return; }
                if (v is Delegate) { sb.Append("call\n"); return; }
                if (!t.IsValueType) { if (seen.TryGetValue(v, out int at)) { sb.Append('#').Append(at).Append('\n'); return; } seen[v] = seen.Count; }
                sb.Append(t.Name).Append('\n'); if (deep > 12) return;
                if (v is IEnumerable list) { int i = 0; foreach (var x in list) Go(name + "[" + i++ + "]", x, deep + 1); return; }
                foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) Go(name + "." + f.Name, f.GetValue(v), deep + 1);
            }
            Go("g", o, 0); return sb.ToString();
        }
        sealed class ByRef : IEqualityComparer<object> { bool IEqualityComparer<object>.Equals(object a, object b) => ReferenceEquals(a, b); public int GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o); }

        static void Same(string a, string b, string why)
        {
            if (a == b) return; var x = a.Split('\n'); var y = b.Split('\n');
            for (int i = 0; i < Mathf.Min(x.Length, y.Length); i++) if (x[i] != y[i]) Assert.Fail(why + ": " + x[i] + " and " + y[i]);
            Assert.Fail(why + ": " + x.Length + " and " + y.Length + " lines");
        }

        sealed class Run { public string AtWin, AtResults; public int Events, Fired, Frames, Sounds; public List<int> Hidden = new List<int>(); }

        static IEnumerator Play(bool on, (int, int)[] specials, Run r, bool skip = false)
        {
            SettingsStore.ClearSavedPlayerSettings(); yield return FxCapture.Load(); HeroesApp app = null;
            for (int i = 0; i < 60 && app == null; i++) { app = UnityEngine.Object.FindFirstObjectByType<HeroesApp>(); yield return null; }
            app.Init(); app.Store.SetBool(HeroesSettings.Leftovers, on); app.OpenBossSelect(); app.ChooseBoss("0"); UnityEngine.Random.InitState(11); app.StartFightNow(); yield return FxCapture.Frames(60);
            var hg = FxCapture.Game; var g = app.Host.Game; Assert.AreSame(g, hg.Game); Lay(g, specials); yield return FxCapture.Frames(5);
            yield return Win(hg); yield return null;   // the win's own events are out
            var left = hg.Director.Left; r.AtWin = Dump(g); Action<GameEvent> see = e => r.Events++; hg.Seen += see;
            int blasts = HeroesAudio.RequestedCount(SoundId.Blast) + HeroesAudio.RequestedCount(SoundId.Prism);
            for (; r.Frames < 900 && !app.AnyMenuOpen; r.Frames++) { yield return null; if (skip && left.Fired == 1) left.Skip(); if (left.Playing) Assert.IsFalse(app.AnyMenuOpen, "the results came before the last one was gone"); }
            hg.Seen -= see; Assert.IsTrue(app.AnyMenuOpen, "the results never opened"); r.AtResults = Dump(g); r.Fired = left.Fired;
            r.Sounds = HeroesAudio.RequestedCount(SoundId.Blast) + HeroesAudio.RequestedCount(SoundId.Prism) - blasts; for (int j = 0; j < 25; j++) if (left.Gone(j)) r.Hidden.Add(j);
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator TheRulesAreTheSameAndTheResultsOpen()
        {
            Run off = new Run(), on = new Run(), none = new Run(), cut = new Run();
            yield return Play(false, Six, off); yield return Play(true, Six, on);
            Same(on.AtWin, on.AtResults, "the fight changed while they went off"); Same(off.AtResults, on.AtResults, "the switch changed the fight");
            Assert.AreEqual(0, off.Fired); Assert.AreEqual(0, off.Hidden.Count); Assert.AreEqual(0, off.Sounds); Assert.AreEqual(off.Events, on.Events, "a rules event more or less");
            Assert.AreEqual(6, on.Fired); Assert.AreEqual(6, on.Sounds); foreach (var (cell, _) in Six) CollectionAssert.Contains(on.Hidden, cell); CollectionAssert.DoesNotContain(on.Hidden, 24, "the hero piece stays");
            Debug.Log("[Leftovers] results after " + off.Frames + " frames without, " + on.Frames + " with six"); Assert.LessOrEqual(on.Frames - off.Frames, 90, "more than 1.5 seconds later");
            yield return Play(true, new (int, int)[0], none); Assert.AreEqual(0, none.Fired); Assert.LessOrEqual(Mathf.Abs(none.Frames - off.Frames), 3, "nothing on the board, nothing waits");
            yield return Play(true, Six, cut, true); Assert.AreEqual(1, cut.Fired); Assert.LessOrEqual(Mathf.Abs(cut.Frames - off.Frames), 3, "after a skip the results do not wait"); Same(off.AtResults, cut.AtResults, "the skip changed the fight");
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator NotInTheTutorialNorBetweenTwoBosses()
        {
            SettingsStore.I.SetBool(HeroesSettings.Leftovers, true);
            PlayLog.NextKind = "tutorial"; yield return FxCapture.Load(seed: 11, boss: 0, lab: "fusion,heropieces,hpstart"); var hg = FxCapture.Game; hg.ShowOwnEndPanel = false;
            // Load starts its own fight, which takes the kind; the one played here is started again with it
            PlayLog.NextKind = "tutorial"; hg.StartGame(); yield return FxCapture.Frames(30); Lay(hg.Game, Three); yield return Win(hg); for (int i = 0; i < 180; i++) { Assert.IsFalse(hg.Director.Left.Playing); yield return null; }
            Assert.AreEqual(0, hg.Director.Left.Fired);
            hg.boss = -1; hg.StartGame(); yield return FxCapture.Frames(30); var g = hg.Game; Lay(g, Three); for (int i = 0; i < 900 && !Rules.CanSwap(g); i++) yield return null;
            Assert.IsTrue(Rules.SwapGems(g, 17, 22)); for (int i = 0; i < 240; i++) { Assert.IsFalse(hg.Director.Left.Playing); yield return null; }
            Assert.AreEqual(1, g.stage, "the second boss is up"); Assert.IsFalse(g.over); Assert.AreEqual(0, hg.Director.Left.Fired);
        }
    }

    /// <summary>Films of it (_run/clips/leftovers-*): 1, 3 and 6 specials, the switch off, and Reduced motion.</summary>
    [Explicit("writes about 600 pictures; run with -testCategory Clips"), Category("Clips")]
    public class LeftoversClips
    {
        [TearDown] public void Clean() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; SettingsStore.ClearSavedPlayerSettings(); }

        static IEnumerator Film(string clip, bool on, (int, int)[] specials, int boss = 0, bool calm = false)
        {
            SettingsStore.I.SetBool(HeroesSettings.Leftovers, on); SettingsStore.I.SetBool(HeroesSettings.ReducedMotion, calm);
            yield return FxCapture.Load(seed: 11, boss: boss, lab: "fusion,heropieces,hpstart"); var hg = FxCapture.Game; hg.ShowOwnEndPanel = false; Time.captureFramerate = 30; yield return FxCapture.Frames(20);
            LeftoversPlay.Lay(hg.Game, specials); yield return FxCapture.Frames(5); for (int i = 0; i < 600 && !Rules.CanSwap(hg.Game); i++) yield return null;
            Assert.IsTrue(Rules.SwapGems(hg.Game, 17, 22)); int over = -1, falls = -1, last = -1;
            for (int f = 0; f < 90; f++)
            {
                FxCapture.ClipFrame(clip, f); yield return null; if (over < 0 && hg.Game.over) over = f; if (falls < 0 && hg.Director.Boss.Dead) falls = f; if (hg.Director.Left.Playing) last = f;
            }
            Debug.Log("[Clip] " + clip + ": won on frame " + over + ", the boss falls from " + falls + ", the last leftover is gone on " + last); Assert.AreEqual(on ? specials.Length : 0, hg.Director.Left.Fired);
        }

        [UnityTest, Timeout(600000)] public IEnumerator Off() { yield return Film("leftovers-off", false, LeftoversPlay.Six); }
        [UnityTest, Timeout(600000)] public IEnumerator OneBlast() { yield return Film("leftovers-1", true, LeftoversPlay.One); }
        [UnityTest, Timeout(600000)] public IEnumerator ThreeOfThem() { yield return Film("leftovers-3", true, LeftoversPlay.Three); }
        [UnityTest, Timeout(600000)] public IEnumerator SixOfThem() { yield return Film("leftovers-6", true, LeftoversPlay.Six); }
        [UnityTest, Timeout(600000)] public IEnumerator SixOverRime() { yield return Film("leftovers-6-rime", true, LeftoversPlay.Six, 1); }
        [UnityTest, Timeout(600000)] public IEnumerator Calm() { yield return Film("leftovers-calm", true, LeftoversPlay.Three, 0, true); }
    }
}
