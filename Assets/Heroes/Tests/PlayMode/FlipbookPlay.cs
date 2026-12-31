using System.Collections;
using Heroes.VFX;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Flipbooks and the bending trail in a running fight: the effect clock, hit-stop, pause and Reduced motion.</summary>
    [Category("Hunt")]
    [Category("Quick")]
    public class FlipbookPlay
    {
        static readonly Vector2 Mid = new Vector2(540, 1300);
        System.Func<bool> paused; bool calm;

        IEnumerator Ready()
        {
            yield return FxCapture.Load(seed: 7, boss: 0);
            yield return FxCapture.Frames(20);
            paused = FxStage.I.IsPaused; calm = FxStage.I.feel.reducedMotion; FxStage.I.feel.reducedMotion = false;
        }

        [TearDown]
        public void Back()
        {
            if (FxStage.I == null) return;
            FxStage.I.IsPaused = paused; FxStage.I.feel.reducedMotion = calm; FxClock.Reset();
        }

        [UnityTest]
        public IEnumerator HitStopAndPauseHoldTheFrame()
        {
            yield return Ready();
            var it = Fx.Flip(FxLayer.Impact, "flip-fire-stream", Mid, 600, 5); var g = (FlipGraphic)it.data;
            var real = Fx.Flip(FxLayer.Impact, "flip-fire-stream", Mid, 600, 5, real: true); var r = (FlipGraphic)real.data;
            yield return FxCapture.Frames(12);
            Assert.Greater(g.Now, 2, "it does not play");
            FxClock.HitStop(0.5f);
            yield return null;
            int held = g.Now, ran = r.Now; float mix = g.Mix;
            yield return FxCapture.Frames(8);
            Assert.AreEqual(held, g.Now, "hit-stop must hold it"); Assert.AreEqual(mix, g.Mix);
            Assert.AreNotEqual(ran, r.Now, "a real one goes on through hit-stop");
            FxClock.Reset(); FxStage.I.IsPaused = () => true;
            yield return null;
            held = g.Now; ran = r.Now; mix = g.Mix; float age = it.age;
            yield return FxCapture.Frames(8);
            Assert.AreEqual(held, g.Now, "a pause must hold it"); Assert.AreEqual(mix, g.Mix); Assert.AreEqual(age, it.age); Assert.AreEqual(ran, r.Now, "a pause holds a real one too");
            Object.Destroy(it.go); Object.Destroy(real.go);
        }

        [UnityTest]
        public IEnumerator AOneShotFitsItsLifeAndGoes()
        {
            yield return Ready();
            var it = Fx.Flip(FxLayer.Impact, "flip-ice-shatter", Mid, 500, 0.4f, turn: 30); var g = (FlipGraphic)it.data;
            Assert.AreEqual(500, it.rt.sizeDelta.y, 0.5f); Assert.AreEqual(30, it.rt.localEulerAngles.z, 0.01f);
            yield return FxCapture.Frames(12);
            Assert.That(g.Now, Is.InRange(9, 14), "half way through its life it should be half way through the sheet");
            yield return FxCapture.Frames(20);
            Assert.IsFalse(it.Alive, "it stayed after its life");
            Assert.IsNull(Fx.Flip(FxLayer.Impact, "no-such-flipbook", Mid, 500), "a missing sheet gives null, so the caller keeps its still picture");
        }

        [UnityTest]
        public IEnumerator ReducedMotionHoldsThePeakFrame()
        {
            yield return Ready();
            FxStage.I.feel.reducedMotion = true;
            var sheet = FxArt.Flip("flip-fire-burst");
            var it = Fx.Flip(FxLayer.Impact, "flip-fire-burst", Mid, 600); var g = (FlipGraphic)it.data; float strongest = 0;
            for (int i = 0; i < 30; i++) { Assert.AreEqual(sheet.peak, g.Now); Assert.AreEqual(sheet.peak, g.Next); strongest = Mathf.Max(strongest, g.color.a); yield return null; }
            Assert.AreEqual(1, strongest, 0.01f); Assert.Less(g.color.a, 0.9f, "it should be fading");
            var ps = Fx.Emit(FxLayer.Impact, Mid, new FxBurst { count = 1, lifeMin = 1, lifeMax = 1, sizeMin = 200, sizeMax = 200 }.Flip("flip-fire-burst"));
            var ts = ps.textureSheetAnimation;
            Assert.AreEqual(0, ts.frameOverTime.Evaluate(0.7f)); Assert.AreEqual(sheet.peak, Mathf.FloorToInt(ts.startFrame.constantMax * sheet.cols * sheet.rows));
            Object.Destroy(it.go); Object.Destroy(ps.gameObject);
        }

        [UnityTest]
        public IEnumerator ParticlesGetTheWholeGrid()
        {
            yield return Ready();
            var ps = Fx.Emit(FxLayer.Impact, Mid, new FxBurst { count = 3, lifeMin = 1, lifeMax = 1, sizeMin = 200, sizeMax = 200 }.Flip("flip-fire-burst"));
            var ts = ps.textureSheetAnimation;
            Assert.IsTrue(ts.enabled); Assert.AreEqual(5, ts.numTilesX); Assert.AreEqual(5, ts.numTilesY); Assert.AreEqual(1, ts.cycleCount);
            Assert.AreEqual(12, Mathf.FloorToInt(ts.frameOverTime.Evaluate(0.5f) * 25)); Assert.AreEqual(24, Mathf.FloorToInt(ts.frameOverTime.Evaluate(1) * 25));
            Assert.AreSame(FxArt.Tex("flip-fire-burst"), ps.GetComponent<ParticleSystemRenderer>().sharedMaterial.mainTexture);
            Object.Destroy(ps.gameObject);
        }

        [UnityTest]
        public IEnumerator TheTrailFollowsHoldsAndRunsIn()
        {
            yield return Ready();
            int f = 0; Vector2 At() => new Vector2(200 + f * 12, 1200 + 150 * Mathf.Sin(f * 0.2f));
            var it = Fx.Trail(FxLayer.Impact, At, new TrailLook { art = "veil-beam", tail = 0.2f }, 0.5f);
            var r = it.go.GetComponent<FxRibbon>(); var path = (TrailPath)it.data;
            for (; f < 20; f++) yield return null;
            Assert.Greater(r.count, 2, "nothing is drawn"); Assert.Greater(path.Length, 80);
            FxClock.HitStop(0.5f); yield return null;
            float held = path.Length, paint = r.along[0];
            for (int i = 0; i < 5; i++) { f++; yield return null; }
            Assert.AreEqual(held, path.Length, "hit-stop must hold the trail"); Assert.AreEqual(paint, r.along[0], "and the paint on it");
            FxClock.Reset();
            for (int i = 0; i < 22; i++) { f++; yield return null; }
            Assert.Less(path.Length, held * 0.8f, "past its life the tail should run in");
            yield return FxCapture.Frames(20);
            Assert.IsFalse(it.Alive);
        }
        /// <summary>Frame numbers ran fine while nothing was drawn (round 12), so this one looks at the picture.</summary>
        [UnityTest]
        public IEnumerator SheetsAndTrailsShowOnTheScreen()
        {
            yield return Ready();
            var low = new Vector2(540, 500);
            yield return FxCapture.Frames(30); var empty = FxCapture.Board(); yield return null; float still = FxCapture.Apart(empty, FxCapture.Board()); Debug.Log("[Flip] nothing on it: " + still); Assert.Less(still, 0.0015f, "the picture moves by itself");
            foreach (string name in FxArt.Flips)
            {
                var sheet = FxArt.Flip(name);   // held on its strongest frame, so a short one is not judged on its last wisps
                var it = Fx.Flip(FxLayer.Impact, name, low, 900, 2f, tick: (_, g, p) => g.Show((sheet.peak + 0.01f) / g.Rate)); Assert.IsNotNull(it, name + " did not load");
                yield return FxCapture.Frames(30);
                var with = FxCapture.Board(); it.go.SetActive(false); yield return null;
                Assert.Greater(FxCapture.Apart(with, FxCapture.Board()), name == "flip-count-small" || name == "flip-count-loop" ? 0.003f : 0.01f, name + " is not on the screen");   // one thin line, and a few embers
                Object.Destroy(it.go); yield return null;
            }
            float t0 = Time.time;
            var trail = Fx.Trail(FxLayer.Impact, () => new Vector2(150 + 1500 * (Time.time - t0), 500), new TrailLook { art = "veil-beam", width = 160, tail = 0.5f, longest = 1200 }, 2f);
            yield return FxCapture.Frames(24);
            var drawn = FxCapture.Board(); trail.go.SetActive(false); yield return null;
            Assert.Greater(FxCapture.Apart(drawn, FxCapture.Board()), 0.005f, "the trail is not on the screen");
            Object.Destroy(trail.go);
        }
    }
}
