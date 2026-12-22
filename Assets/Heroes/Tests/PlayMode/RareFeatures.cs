using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Clips of the newer features as the default Rare team plays them (Vessa, Mirel, Thorne, Sola, Wren) with the owner's
    /// Lab switches: revive, elements, daze, team-up, boss pieces, hero pieces, wounded, counter, combo and roots. Boards are laid by
    /// hand, so each moment is sure. Frames land in _run/clips/rare-features-*. Run with -testCategory Clips.
    /// </summary>
    [Explicit("writes pictures; run with -testCategory Clips"), Category("Clips")]
    public class RareFeatures
    {
        const string Lab = "revive,elements,break,teamup,pieces,heropieces,wounded,counter,combo,roots";
        const int Rime = 1, Colossus = 0, Veil = 2;

        // No match on it. Swapping 16 and 17 lines up three of colour 1 in the middle of row 3; 3 and 8 make nothing.
        static readonly string[] Still = { "01234", "23401", "40123", "12040", "00312" };
        // Swapping cells 10 and 11 lines up colour 0 in cells 0, 5 and 10.
        static readonly string[] Left = { "01234", "02341", "10412", "23123", "34034" };

        bool calmWas;
        [SetUp] public void Keep() { calmWas = SettingsStore.I.GetBool(HeroesSettings.ReducedMotion); }
        [TearDown] public void Reset()
        {
            Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; SettingsStore.I.SetBool(HeroesSettings.ReducedMotion, calmWas);
        }

        static HeroesGame Hg => FxCapture.Game;
        static Game G => FxCapture.Game.Game;

        static IEnumerator Begin(int boss, bool fast = false, bool calm = false, string lab = Lab)
        {
            SettingsStore.I.SetBool(HeroesSettings.ReducedMotion, calm);
            yield return FxCapture.Load(seed: 11, boss: boss, lab: lab, team: new[] { 1, 1, 1, 1, 1 });
            Time.captureFramerate = 30; CutsceneDirector.FastOverride = fast;
            yield return Free(); yield return FxCapture.Frames(15);
        }

        static IEnumerator Free()
        {
            for (int i = 0; i < 400 && !(Rules.CanSwap(G) && BossStage.InFlight == null); i++) yield return null;
            Assert.IsTrue(Rules.CanSwap(G), "the board never came free");
        }

        /// <summary>Gems by row (colour digits), hero pieces as (slot, cell). The boss waits far off and has health to spare.</summary>
        static void Lay(string[] rows, params (int slot, int cell)[] at)
        {
            var g = G; g.boss.Timer = 99; g.boss.Hp = g.boss.Max * 0.9;
            for (int j = 0; j < 25; j++) { g.gems[j] = rows[j / 5][j % 5] - '0'; g.sg[j] = 0; g.ice[j] = 0; g.piece[j] = null; g.prime[j] = false; if (g.hpc != null) g.hpc[j] = -1; }
            if (g.hpc != null)
            {
                g.hpq.Clear(); foreach (var (slot, cell) in at) { Assert.AreEqual(g.team[slot].C, g.gems[cell], "cell " + cell); g.hpc[cell] = slot; }
                foreach (var h in g.team) if (Rules.HeroCell(g, h.Slot) < 0) { g.hpq.Add(h.Slot); g.hpIn[h.Slot] = 99; }
            }
            Assert.AreEqual(0, Rules.FindGroups(g).Count, "the board starts with a match");
        }

        /// <summary>These heroes' abilities go off one after another, as if one move had filled their bars.</summary>
        static void Queue(params int[] slots) { foreach (int s in slots) { var h = G.team[s]; h.Queued = true; h.Charge = 0; G.queue.Add(s); } }

        /// <summary>The boss's big attack is charging and these squares are left on the board.</summary>
        static void Mega(int turns, params int[] marks)
        {
            var b = G.boss; b.Kind = "mega"; b.Alt = null; b.Frost = null; b.Broken = false; b.Timer = turns; b.Target = b.D.Mega.Kind == "strike" ? 2 : -1;
            Rules.MarkCounter(G); b.Marks = new List<int>(marks); b.MegaNeed = 6; b.Mdmg = 6 - marks.Length; b.RootFrom = b.RootTo = -1;
        }

        /// <summary>Plays the steps at their frames and films until the board has been quiet for a while.</summary>
        static IEnumerator Film(string clip, int most, params (int frame, Action act)[] steps)
        {
            int last = steps.Length > 0 ? steps.Max(x => x.frame) : 0, quiet = 0;
            var seen = new List<string>(); int n = 0;
            Action<GameEvent> on = e => { if (e.T != "fall" && e.T != "match" && e.T != "bosshit") seen.Add(n + ":" + e.T + (e.Has("op") ? "/" + e.Str("op") : "")); };
            Hg.Seen += on;
            for (; n < most && quiet < 30; n++)
            {
                foreach (var (frame, act) in steps) if (frame == n) act();
                FxCapture.ClipFrame("rare-features-" + clip, n);
                quiet = n > last + 20 && Rules.CanSwap(G) && G.queue.Count == 0 && !Hg.Director.Cine.Active && BossStage.InFlight == null ? quiet + 1 : 0;
                yield return null;
            }
            Hg.Seen -= on; Debug.Log("[Features] " + clip + ": " + n + " frames; " + string.Join(" ", seen));
            Seen = seen;
        }
        static List<string> Seen = new List<string>();
        static void Saw(string what) => Assert.IsTrue(Seen.Any(x => x.EndsWith(":" + what) || x.Contains(":" + what + "/")), "no " + what + " in: " + string.Join(" ", Seen));
        static void Swap(int a, int b) => Assert.IsTrue(Rules.SwapGems(G, a, b), "swap " + a + " " + b);

        // ---- wounded, and the two ways back up
        static IEnumerator Revive(string clip, bool fast, bool calm)
        {
            yield return Begin(Rime, fast, calm); Lay(Left); var h = G.team[0]; h.Hp = 0; h.Rev = Rules.RiseNeed(G.lab) - 1;
            yield return FxCapture.Frames(30); yield return Film(clip, 120, (6, () => Swap(10, 11))); Saw("revive");
        }
        [UnityTest, Timeout(600000)] public IEnumerator ReviveMeter() { yield return Revive("revive", false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator ReviveFast() { yield return Revive("revive-fast", true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator ReviveCalm() { yield return Revive("revive-calm", false, true); }

        /// <summary>A hero in the middle of the row, with neighbours on both sides.</summary>
        [UnityTest, Timeout(600000)] public IEnumerator ReviveMiddle()
        {
            yield return Begin(Rime); Lay(Left.Select(r => new string(r.Select(c => c == '0' ? '2' : c == '2' ? '0' : c).ToArray())).ToArray());
            var h = G.team[2]; h.Hp = 0; h.Rev = Rules.RiseNeed(G.lab) - 1;
            yield return FxCapture.Frames(30); yield return Film("revive-middle", 120, (6, () => Swap(10, 11))); Saw("revive");
        }

        [UnityTest, Timeout(600000)] public IEnumerator Wounded()
        {
            yield return Begin(Rime); Lay(Left); var b = G.boss; b.Kind = "strike"; b.Target = 0; b.Timer = 1; G.team[0].Hp = 1;
            yield return Film("wounded", 230, (6, () => Swap(10, 11)), (110, () => { if (Rules.CanSwap(G)) Lay(Left); }), (118, () => Swap(10, 11)));
            Saw("down");
        }

        // ---- the daze meter filled by a cast
        [UnityTest, Timeout(600000)] public IEnumerator Daze()
        {
            yield return Begin(Rime); Lay(Still); G.boss.Brk = G.boss.BrkMax * 0.98;
            yield return Film("daze", 150, (4, () => Queue(4))); Saw("break");
        }

        // ---- team-ups
        static IEnumerator Team(string clip, bool fast, bool calm, params int[] slots)
        {
            yield return Begin(Rime, fast, calm); Lay(Still); foreach (var h in G.team) h.Hp = h.Max * 0.6; G.boss.Brk = 0;
            yield return Film(clip, 330, (4, () => Queue(slots))); Saw("teamup");
        }
        [UnityTest, Timeout(600000)] public IEnumerator TeamTwo() { yield return Team("team-two", false, false, 1, 4); }
        [UnityTest, Timeout(600000)] public IEnumerator TeamThree() { yield return Team("team-three", false, false, 1, 2, 4); }
        [UnityTest, Timeout(600000)] public IEnumerator TeamFast() { yield return Team("team-fast", true, false, 1, 2, 4); }
        [UnityTest, Timeout(600000)] public IEnumerator TeamCalm() { yield return Team("team-calm", true, true, 1, 2, 4); }

        // ---- the boss counter: two squares go with a match, the last one with the next
        static IEnumerator Counter(string clip, int boss, bool fast, bool calm)
        {
            yield return Begin(boss, fast, calm); Lay(Left); Mega(4, 0, 5, 14);
            yield return FxCapture.Frames(20);
            yield return Film(clip, 200, (8, () => Swap(10, 11)), (75, () => { if (!Rules.CanSwap(G)) return; Lay(Left); Mega(3, 0, 5); }), (90, () => Swap(10, 11)));
            Saw("unmark"); Saw("megabreak");
        }
        [UnityTest, Timeout(600000)] public IEnumerator CounterStop() { yield return Counter("counter", Rime, false, false); }
        [UnityTest, Timeout(600000)] public IEnumerator CounterFast() { yield return Counter("counter-fast", Rime, true, false); }
        [UnityTest, Timeout(600000)] public IEnumerator CounterCalm() { yield return Counter("counter-calm", Rime, false, true); }
        [UnityTest, Timeout(600000)] public IEnumerator Roots() { yield return Counter("roots", Colossus, false, false); }

        /// <summary>The squares go while an ability is on screen: a match fills two bars and the cascade under the casts clears the last mark.</summary>
        [UnityTest, Timeout(600000)] public IEnumerator CounterInCast()
        {
            yield return Begin(Rime); Lay(Left); Mega(3, 0, 5);
            yield return FxCapture.Frames(20); yield return Film("counter-cast", 200, (6, () => { Swap(10, 11); Queue(4); })); Saw("megabreak");
        }

        // ---- the combo meter's payout, on the first seed and swap with a real chain of four
        [UnityTest, Timeout(600000)] public IEnumerator Combo()
        {
            int seed = 0, a = -1, d = 0;
            for (int s = 1; s < 120 && a < 0; s++)
                for (int j = 0; j < 25 && a < 0; j++) foreach (int by in new[] { 1, 5 })
                    {
                        if (j + by >= 25 || (by == 1 && j % 5 == 4)) continue;
                        var t = Rules.NewGame(new GameOptions { Seed = s, Boss = Rime, Mode = "moves", Lab = Heroes.Logic.Lab.Parse(Lab) }); t.ev.Clear();
                        if (!Rules.SwapGems(t, j, j + by)) continue; bool cast = false;
                        for (int i = 0; i < 4000 && t.res != null; i++) { cast |= t.queue.Count > 0; Rules.Step(t, 1.0 / 60); }
                        if (!cast && t.ev.Any(e => e.T == "combo" && e.Int("links") >= 4)) { seed = s; a = j; d = by; break; }
                    }
            Assert.GreaterOrEqual(a, 0, "no chain of four in sight");
            yield return FxCapture.Load(seed: seed, boss: Rime, lab: Lab, team: new[] { 1, 1, 1, 1, 1 });
            Time.captureFramerate = 30; CutsceneDirector.FastOverride = false; yield return Free();
            yield return Film("combo", 200, (4, () => Swap(a, a + d))); Saw("combo");
        }

        // ---- hero pieces side by side
        static IEnumerator Side(string clip, bool fast, bool calm, params (int, int)[] at)
        {
            yield return Begin(Rime, fast, calm); Lay(Left, at); yield return FxCapture.Frames(30);
            yield return Film(clip, 150, (6, () => Swap(10, 11))); Saw("hpiece/team");
        }
        [UnityTest, Timeout(600000)] public IEnumerator SideBySide() { yield return Side("side", false, false, (0, 11), (1, 10), (2, 15), (3, 3), (4, 4)); }
        [UnityTest, Timeout(600000)] public IEnumerator SideByTwo() { yield return Side("side-two", false, false, (0, 0), (1, 1)); }
        [UnityTest, Timeout(600000)] public IEnumerator SideCalm() { yield return Side("side-calm", true, true, (0, 11), (1, 10), (2, 15)); }

        // ---- elements: a hit the boss is weak to, then one it shrugs off
        [UnityTest, Timeout(600000)] public IEnumerator Elements()
        {
            yield return Begin(Colossus); Lay(Left);
            yield return Film("elements", 150, (4, () => Swap(10, 11)), (70, () => { if (Rules.CanSwap(G)) Lay(Left.Select(r => new string(r.Select(c => c == '0' ? '1' : c == '1' ? '0' : c).ToArray())).ToArray()); }), (74, () => Swap(10, 11)));
        }

        // ---- boss pieces: put on the board, then broken by matches
        [UnityTest, Timeout(600000)] public IEnumerator BossPieces()
        {
            yield return Begin(Rime); Lay(Left);
            void Put(int j, string k, int n) { G.piece[j] = new Piece { K = k, N = n }; Hg.Director.Play(new GameEvent("piece").Add("op", "place").Add("k", k).Add("j", j)); }
            yield return Film("pieces", 170, (4, () => { Put(5, "spike", Data.PieceFuse); Put(1, "shell", 1); Put(6, "lock", 1); }), (40, () => Swap(10, 11)));
            Saw("piece");
        }
    }
}
