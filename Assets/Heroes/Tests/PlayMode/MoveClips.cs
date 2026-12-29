using System;
using System.Collections;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// The plain move on film, 60 pictures a second, made with a finger that presses, drags and lifts like a player's:
    /// a refused swap, a match of three, a match of four, two links, the longest fall a match of three gives, a match through a
    /// hero piece, and the match of three again with Reduced motion and with Fast effects.
    /// Writes _run/clips/move-TAG-NAME; the environment variable HEROES_MOVE sets TAG ("now" without it), so a film from
    /// before a change can lie beside one from after it. Logs how long each move kept the player waiting.
    /// </summary>
    [Explicit("writes pictures; run with -testCategory Moves"), Category("Moves")]
    public class MoveClips
    {
        const string Lab0 = "fusion,combo,elements", Pieces = "heropieces,hpstart,fusion,combo,elements";
        const int Lead = 6, DragFrames = 5, Tail = 24;
        [TearDown] public void Reset() { SettingsStore.I.SetBool(HeroesSettings.ReducedMotion, wasCalm); Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; }

        bool wasCalm;
        [SetUp] public void Keep() { wasCalm = SettingsStore.I.GetBool(HeroesSettings.ReducedMotion); }

        internal static string Tag => string.IsNullOrEmpty(Environment.GetEnvironmentVariable("HEROES_MOVE")) ? "now" : Environment.GetEnvironmentVariable("HEROES_MOVE");
        static TeamPick[] Team() => new[] { TeamPick.Of(1), TeamPick.Of(1), TeamPick.Of(1), TeamPick.Of(1), TeamPick.Of(1) };
        static GameOptions Fight(int seed, string lab, int boss) => new GameOptions { Seed = seed, Boss = boss, Mode = "moves", Lab = Lab.Parse(lab), Team = Team() };

        internal sealed class Seen { public bool Ok, Cast, Piece; public int Links; public readonly List<GameEvent> Matches = new List<GameEvent>(); public int Fall; }

        /// <summary>What a swap does, played out on a copy.</summary>
        internal static Seen Play(Game g, int a, int b)
        {
            var s = new Seen(); var c = GameCopy.Of(g); if (!Rules.SwapGems(c, a, b)) return s;
            s.Ok = true;
            for (int i = 0; i < 1200 && c.res != null && !c.over && !s.Cast; i++) { Rules.Step(c, 1.0 / 60); s.Cast |= c.cine != null || c.queue.Count > 0; }
            foreach (var e in c.ev)
            {
                if (e.T == "match")
                {
                    s.Matches.Add(e);
                    foreach (int j in e.Ints("cells")) s.Piece |= s.Matches.Count == 1 && j != a && j != b && Rules.HeroAt(g, j) >= 0;
                }
                if (e.T == "blast" || e.T == "special") s.Cast = true;
                if (e.T == "fall") foreach (int f in e.Ints("fall")) s.Fall = Mathf.Max(s.Fall, f);
            }
            s.Links = c.links; return s;
        }

        /// <summary>The first fight whose opening swap fits; a swap across (1) or down (5).</summary>
        internal static (int seed, int a, int b) Find(Func<Seen, bool> fits, string lab, int boss = 0)
        {
            for (int seed = 1; seed < 3000; seed++)
            {
                var g = Rules.NewGame(Fight(seed, lab, boss));
                for (int j = 0; j < 25; j++) foreach (int d in new[] { 1, 5 })
                    if (j + d < 25 && !(d == 1 && j % 5 == 4) && fits(Play(g, j, j + d))) return (seed, j, j + d);
            }
            return (0, 0, 0);
        }

        static GameObject Cell(int j) => GameObject.Find("Cell" + j);

        static IEnumerator Film(string name, Func<Seen, bool> fits, string lab = Lab0, bool calm = false, bool fast = true)
        {
            var f = Find(fits, lab); SettingsStore.I.SetBool(HeroesSettings.ReducedMotion, calm); Assert.Greater(f.seed, 0, "no fight opens with " + name);
            yield return FxCapture.Load(seed: f.seed, boss: 0, lab: lab, team: new[] { 1, 1, 1, 1, 1 }); CutsceneDirector.FastOverride = fast;
            var hg = FxCapture.Game; var g = hg.Game; UnityEngine.Random.InitState(5);
            for (int i = 0; i < 600 && !Rules.CanSwap(g); i++) yield return null;
            yield return FxCapture.Frames(20);
            string clip = "move-" + Tag + "-" + name; int n = 0, made = g.made, swapAt = -1, freeAt = -1;
            for (int i = 0; i < Lead; i++) { FxCapture.ClipFrame(clip, n++); yield return null; }
            var cell = Cell(f.a); var e = new PointerEventData(EventSystem.current) { position = new Vector2(400, 400), pressPosition = new Vector2(400, 400), pointerPress = cell };
            ExecuteEvents.Execute(cell, e, ExecuteEvents.pointerDownHandler);
            var way = f.b - f.a == 1 ? Vector2.right : Vector2.down; bool refused = false; hg.SwapRefused += _ => refused = true;
            for (int i = 0; i < 180 && (freeAt < 0 || n < freeAt + Tail); i++)
            {
                // two frames of a still finger, then a swipe of 130 px in five frames, then the lift
                int k = i - 1; if (k > 0 && k <= DragFrames) { e.position = e.pressPosition + way * (130f * k / DragFrames); ExecuteEvents.Execute(cell, e, ExecuteEvents.dragHandler); }
                if (k == DragFrames + 1) ExecuteEvents.Execute(cell, e, ExecuteEvents.pointerUpHandler);
                if (swapAt < 0 && (g.made > made || refused)) swapAt = n;
                if (swapAt >= 0 && freeAt < 0 && n > swapAt && Rules.BoardFree(g)) freeAt = n;
                FxCapture.ClipFrame(clip, n++); yield return null;
            }
            Debug.Log("[Move] " + clip + ": fight " + f.seed + ", " + f.a + " to " + f.b + ", swap at frame " + swapAt + ", free after " + (freeAt - swapAt) + " frames, " + n + " frames");
            Assert.GreaterOrEqual(swapAt, 0, "the swipe did nothing");
            Assert.LessOrEqual(freeAt - swapAt, refused ? 1 : 1 + 20 * g.links, "the player waits longer for the next swap than on 29 December 2026");
        }

        internal static bool One(Seen s, int size) => s.Ok && !s.Cast && s.Links == 1 && s.Matches.Count == 1 && s.Matches[0].Ints("cells").Count == size;

        [UnityTest, Timeout(600000)] public IEnumerator Fail() { yield return Film("fail", s => !s.Ok); }
        [UnityTest, Timeout(600000)] public IEnumerator Three() { yield return Film("three", Row); }
        static bool Row(Seen s) => One(s, 3) && s.Fall < 5 && s.Matches[0].Ints("cells")[0] / 5 == 2 && s.Matches[0].Ints("cells")[2] / 5 == 2;
        [UnityTest, Timeout(600000)] public IEnumerator Full() { yield return Film("full", Row, fast: false); }
        [UnityTest, Timeout(600000)] public IEnumerator Calm() { yield return Film("calm", Row, calm: true, fast: false); }
        [UnityTest, Timeout(600000)] public IEnumerator Piece() { yield return Film("piece", s => One(s, 3) && s.Piece, Pieces); }
        [UnityTest, Timeout(600000)] public IEnumerator Four() { yield return Film("four", s => One(s, 4)); }
        [UnityTest, Timeout(600000)] public IEnumerator Two() { yield return Film("two", s => s.Ok && !s.Cast && s.Links == 2 && s.Matches.Count == 2); }
        [UnityTest, Timeout(600000)] public IEnumerator Long() { yield return Film("long", s => One(s, 3) && s.Fall >= 3 && s.Matches[0].Ints("cells")[2] >= 20); }
    }
}
