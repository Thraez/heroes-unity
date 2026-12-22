using System;
using System.Collections;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Clips of the two Tide heroes Oska and Pell (_run/clips/epic-oska-* and epic-pell-*): Riptide cast and landing, her piece
    /// diving, and Cast Net in full, short, with Reduced motion and with nothing to match. The boards are laid by hand.
    /// </summary>
    [Explicit("writes about 1200 pictures; run with -testCategory Clips"), Category("Clips")]
    public class EpicOska
    {
        const int Fps = 30, Slot = 1;
        // the Tide gems of these columns sink into a row of five; Few sinks two gems and matches nothing; Two makes a match at the bottom and one at the top
        static readonly string[] Nets = { "31204", "10342", "14021", "23410", "40143" }, Few = { "01234", "34203", "40342", "23410", "42043" }, Two = { "10024", "04332", "21403", "33240", "42130" };
        // two matches at once clear two gems under the piece on top of the third column, and two are left below her. In Side the
        // match stands under her, so she falls three rows, bites the gem below and then one beside her
        static readonly string[] Dives = { "23104", "33012", "14300", "24213", "02431" }, Side = { "23104", "04320", "14302", "23041", "41243" }, Tides = { "31204", "10342", "14021", "23411", "41130" };

        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; }

        static IEnumerator Load(int hero, bool fast, string[] rows, int cell = -1)
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire,heropieces,hpstart", team: new[] { 1, hero, 1, 1, 1 });
            Time.captureFramerate = Fps; yield return FxCapture.Frames(20); var g = FxCapture.Game.Game;
            CutsceneDirector.FastOverride = fast; g.boss.Timer = 999; yield return Lay(g, rows, cell);
            foreach (var h in g.team) h.Hp = Math.Round(h.Max * 0.45);
            yield return FxCapture.Frames(10);
        }

        static IEnumerator Lay(Game g, string[] rows, int cell)
        {
            for (int i = 0; i < 900 && !Rules.CanSwap(g); i++) yield return null;
            for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; g.hpc[j] = -1; }
            g.hpq.Clear(); if (cell >= 0) g.hpc[cell] = Slot;
            foreach (var h in g.team) if (Rules.HeroCell(g, h.Slot) < 0) { g.hpq.Add(h.Slot); g.hpIn[h.Slot] = 99; }
        }

        static IEnumerator Film(string clip, Func<int, bool> over, int most = 150) { for (int n = 0; n < most; n++) { FxCapture.ClipFrame(clip, n); if (over(n)) yield break; yield return null; } }

        static IEnumerator Cast(string clip, int tail = 55)
        {
            yield return FxShowcase.Fire(Slot); var cine = FxCapture.Game.Director.Cine; int hit = -1, end = -1;
            yield return Film(clip, n => { var s = cine.Shot; if (hit < 0 && s != null && s.impacted) hit = n; if (hit >= 0 && end < 0) end = hit + tail; return end >= 0 && n >= end; });
            Assert.GreaterOrEqual(hit, 0, "no hit"); Debug.Log("[Clip] " + clip + ": the hit is on frame " + hit);
        }

        static IEnumerator Calm(IEnumerator run)
        {
            var feel = FxCapture.Game.Director.S.feel; bool was = feel.reducedMotion; feel.reducedMotion = true;
            try { while (run.MoveNext()) yield return run.Current; } finally { feel.reducedMotion = was; }
        }

        static IEnumerator Net(string clip, bool fast, string[] rows) { yield return Load(0, fast, rows); Assert.AreEqual("castnet", FxCapture.Game.Game.team[Slot].Sp.Kind); yield return Cast(clip); }
        [UnityTest, Timeout(600000)] public IEnumerator PellFull() { yield return Net("epic-pell-full", false, Nets); }
        [UnityTest, Timeout(600000)] public IEnumerator PellFast() { yield return Net("epic-pell-fast", true, Nets); }
        [UnityTest, Timeout(600000)] public IEnumerator PellFew() { yield return Net("epic-pell-few", true, Few); }
        [UnityTest, Timeout(600000)] public IEnumerator PellTwo() { yield return Net("epic-pell-two", false, Two); }
        [UnityTest, Timeout(600000)] public IEnumerator PellCalm() { yield return Load(0, false, Nets); yield return Calm(Cast("epic-pell-calm")); }

        [UnityTest, Timeout(600000)] public IEnumerator RiptideFull() { yield return Load(2, false, Tides); Assert.AreEqual("surge", FxCapture.Game.Game.team[Slot].Sp.Kind); yield return Cast("epic-oska-riptide", 45); }

        /// <summary>Two of her moves match Tide gems, then the wave she built lands.</summary>
        [UnityTest, Timeout(600000)] public IEnumerator RiptideLands()
        {
            yield return Load(2, true, Tides); var g = FxCapture.Game.Game; yield return FxShowcase.Fire(Slot); yield return Lay(g, Dives, -1);
            var ramp = g.ramps.First(r => r.Kind == "surge"); ramp.N = 7; ramp.Left = 1; yield return FxCapture.Frames(10);
            yield return Film("epic-oska-lands", n => { if (n == 6) Assert.IsTrue(Rules.SwapGems(g, 7, 12), "no swap"); return n >= 90; });
        }

        static IEnumerator Dive(string clip, bool fast, string[] rows, int a, int b)
        {
            yield return Load(2, fast, rows, 2); var hg = FxCapture.Game; var g = hg.Game; bool seen = false; Action<GameEvent> on = e => { if (e.T == "hpiece" && e.Str("key") == "dive") seen = true; };
            hg.Seen += on; yield return Film(clip, n => { if (n == 6) Assert.IsTrue(Rules.SwapGems(g, a, b), "no swap"); return n >= 60; }); hg.Seen -= on; Assert.IsTrue(seen, "she did not dive");
        }
        [UnityTest, Timeout(600000)] public IEnumerator DiveFull() { yield return Dive("epic-oska-dive", false, Dives, 7, 12); }
        [UnityTest, Timeout(600000)] public IEnumerator DiveFast() { yield return Dive("epic-oska-dive-fast", true, Dives, 7, 12); }
        [UnityTest, Timeout(600000)] public IEnumerator DiveSide() { yield return Dive("epic-oska-dive-side", false, Side, 16, 17); }
        [UnityTest, Timeout(600000)] public IEnumerator DiveCalm() { yield return Load(2, false, Dives, 2); yield return Calm(DiveBody()); }
        static IEnumerator DiveBody() { var g = FxCapture.Game.Game; yield return Film("epic-oska-dive-calm", n => { if (n == 6) Assert.IsTrue(Rules.SwapGems(g, 7, 12), "no swap"); return n >= 60; }); }
    }
}
