using System.Collections;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// "Show what a swap does": a drag holds the swap until the finger lifts, pulling back drops it, and a flick still swaps.
    /// Real pointer events on the board's cells, with pictures in _run/fx/worth_*.png.
    /// </summary>
    [Category("SwapHold")]
    public class SwapHoldTests
    {
        bool was;
        [SetUp] public void Keep() { was = SettingsStore.I.GetBool(HeroesSettings.SwapWorth); }
        [TearDown]
        public void Cleanup()
        {
            SettingsStore.I.SetBool(HeroesSettings.SwapWorth, was);
            Time.captureFramerate = 0; CutsceneDirector.FastOverride = null;
        }

        static GameObject Cell(int j) => GameObject.Find("Cell" + j);
        static PointerEventData Press(int j)
        {
            var e = new PointerEventData(EventSystem.current) { position = new Vector2(400, 400), pressPosition = new Vector2(400, 400), pointerPress = Cell(j) };
            ExecuteEvents.Execute(Cell(j), e, ExecuteEvents.pointerDownHandler); return e;
        }
        static void Drag(PointerEventData e, int j, Vector2 by) { e.position = e.pressPosition + by; ExecuteEvents.Execute(Cell(j), e, ExecuteEvents.dragHandler); }
        static void Lift(PointerEventData e, int j) { ExecuteEvents.Execute(Cell(j), e, ExecuteEvents.pointerUpHandler); ExecuteEvents.Execute(Cell(j), e, ExecuteEvents.pointerClickHandler); e.pointerPress = null; }

        static IEnumerator Begin(string lab = "heropieces,hpstart,elements,teamup,break,pieces,fusion")
        {
            yield return FxCapture.Load(7, 0, lab);
            var g = FxCapture.Game.Game; for (int i = 0; i < 600 && !Rules.CanSwap(g); i++) yield return null;
        }

        // the swap that pays most, of those going right (d 1) or down (d 5)
        static (int j, int d) Best(Game g, System.Func<SwapWorth, double> score)
        {
            var best = (-1, 0); double top = 0;
            for (int j = 0; j < 25; j++) foreach (int d in new[] { 1, 5 })
                { if (j + d >= 25 || (d == 1 && j % 5 == 4)) continue; var w = SwapWorth.Of(g, j, j + d); double s = w.Ok ? score(w) : 0; if (s > top) { top = s; best = (j, d); } }
            return best;
        }
        static Vector2 By(int d) => d == 1 ? new Vector2(130, 0) : new Vector2(0, -130);

        [UnityTest]
        public IEnumerator AHeldSwapWaitsForTheFingerToLift()
        {
            yield return Begin(); var hg = FxCapture.Game; var g = hg.Game; SettingsStore.I.SetBool(HeroesSettings.SwapWorth, true);
            var (j, d) = Best(g, w => w.Damage); Assert.GreaterOrEqual(j, 0); int made = g.made; var before = (int[])g.gems.Clone();
            var e = Press(j); Drag(e, j, By(d)); yield return FxCapture.Frames(30);
            Assert.AreEqual(made, g.made, "nothing happens while it is held"); CollectionAssert.AreEqual(before, g.gems);
            Assert.IsNotNull(hg.Held); Assert.IsTrue(hg.Held.Ok); Assert.Greater(hg.Held.Damage, 0); FxCapture.Shot("worth_held");
            Assert.Greater(Vector2.Distance(hg.Director.Board.Offset(j), Vector2.zero), 190, "the gem has slid over");
            // pulled back: no swap, no selected gem
            Drag(e, j, Vector2.zero); yield return FxCapture.Frames(20); Assert.IsNull(hg.Held); Lift(e, j); yield return FxCapture.Frames(5);
            Assert.AreEqual(made, g.made, "pulled back"); Assert.AreEqual(Vector2.zero, hg.Director.Board.Offset(j)); FxCapture.Shot("worth_back");
            // held again and let go
            e = Press(j); Drag(e, j, By(d)); yield return FxCapture.Frames(20); Lift(e, j); yield return FxCapture.Frames(2);
            Assert.AreEqual(made + 1, g.made, "letting go swaps"); Assert.IsNull(hg.Held);
        }

        /// <summary>A fingertip moves a few pixels in any tap. That picks the gem and does not swap it; the next tap beside it swaps.</summary>
        [UnityTest]
        public IEnumerator AWobblingTapPicksAndDoesNotSwap([Values(false, true)] bool held)
        {
            yield return Begin(); var g = FxCapture.Game.Game; SettingsStore.I.SetBool(HeroesSettings.SwapWorth, held);
            var (j, d) = Best(g, w => w.Damage); int made = g.made; var wobble = By(d).normalized * 5;
            var e = Press(j); e.position = e.pressPosition + wobble; Lift(e, j); yield return null; Assert.AreEqual(made, g.made, "a tap is no swipe");
            e = Press(j + d); e.position = e.pressPosition + wobble; Lift(e, j + d); yield return null; Assert.AreEqual(made + 1, g.made, "tapped one, then the one beside it");
        }

        [UnityTest]
        public IEnumerator AFlickSwapsAtOnce()
        {
            yield return Begin(); var g = FxCapture.Game.Game; SettingsStore.I.SetBool(HeroesSettings.SwapWorth, true);
            var (j, d) = Best(g, w => w.Damage); int made = g.made;
            var e = Press(j); e.position = e.pressPosition + By(d); Lift(e, j); yield return null;
            Assert.AreEqual(made + 1, g.made);
        }

        [UnityTest]
        public IEnumerator SwitchedOffTheSwapGoesDuringTheDrag()
        {
            yield return Begin(); var g = FxCapture.Game.Game; SettingsStore.I.SetBool(HeroesSettings.SwapWorth, false);
            var (j, d) = Best(g, w => w.Damage); int made = g.made;
            var e = Press(j); Drag(e, j, By(d)); Assert.AreEqual(made + 1, g.made); Lift(e, j); yield return null; Assert.AreEqual(made + 1, g.made);
        }

        [UnityTest]
        public IEnumerator PicturesOfTheDifferentPlates()
        {
            yield return Begin(); var hg = FxCapture.Game; var g = hg.Game; SettingsStore.I.SetBool(HeroesSettings.SwapWorth, true);
            foreach (var h in g.team) h.Charge = h.Need * 0.9;
            var shots = new (string, System.Func<SwapWorth, double>)[] { ("chain", w => w.Links * 10 + w.Ready.Count), ("piece", w => w.Pieces.Count), ("big", w => w.Size) };
            foreach (var (name, score) in shots)
            {
                var (j, d) = Best(g, score); if (j < 0) continue;
                var e = Press(j); Drag(e, j, By(d)); yield return FxCapture.Frames(25); FxCapture.Shot("worth_" + name); Debug.Log("[Worth] " + name + ": " + string.Join(" | ", HeroesGame.WorthParts(hg.Held, g)));
                Drag(e, j, Vector2.zero); Lift(e, j); yield return FxCapture.Frames(20);
            }
            // top row, and a swap with no match
            for (int j = 0; j < 4; j++)
                if (SwapWorth.Of(g, j, j + 1).Ok == false && !Rules.FixedCell(g, j)) { var e = Press(j); Drag(e, j, By(1)); yield return FxCapture.Frames(25); FxCapture.Shot("worth_none"); Drag(e, j, Vector2.zero); Lift(e, j); break; }
        }
    }
}
