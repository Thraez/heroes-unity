using System.Collections.Generic;
using Heroes.VFX;
using NUnit.Framework;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    /// <summary>The moving pictures (FxFlip) and the bending trail (FxTrail): what can be shown without a scene.</summary>
    public class FlipbookTests
    {
        static readonly FlipSheet Once = new FlipSheet(4, 2, 8, 10, false, 3), Round = new FlipSheet(4, 2, 8, 10, true, 5);

        static void Frame(FlipSheet f, float age, int now, int next, float mix, bool still = false)
        {
            f.At(age, f.fps, still, out int a, out int b, out float m);
            Assert.AreEqual(now, a, "frame at " + age); Assert.AreEqual(next, b, "next frame at " + age); Assert.AreEqual(mix, m, 0.001f, "mix at " + age);
        }

        [Test]
        public void AOneShotPlaysThroughAndStaysOnItsLastFrame()
        {
            Frame(Once, -1, 0, 1, 0); Frame(Once, 0, 0, 1, 0); Frame(Once, 0.25f, 2, 3, 0.5f);
            Frame(Once, 0.75f, 7, 7, 0); Frame(Once, 60, 7, 7, 0);
            Assert.AreEqual(0.8f, Once.Length, 0.001f);
        }

        [Test]
        public void ALoopRunsIntoItsFirstFrame()
        {
            Frame(Round, 0.75f, 7, 0, 0.5f); Frame(Round, 0.85f, 0, 1, 0.5f); Frame(Round, 8.25f, 2, 3, 0.5f);
        }

        [Test]
        public void ReducedMotionShowsThePeakFrameAndFades()
        {
            for (float t = 0; t < 2; t += 0.13f) { Frame(Once, t, 3, 3, 0, true); Frame(Round, t, 5, 5, 0, true); }
            Assert.AreEqual(0, Fx.FlipStrength(false, true, 0, 1)); Assert.AreEqual(1, Fx.FlipStrength(false, true, 0.3f, 1)); Assert.AreEqual(0.5f, Fx.FlipStrength(false, true, 0.7f, 1), 0.001f); Assert.AreEqual(0, Fx.FlipStrength(false, true, 1, 1));
            Assert.AreEqual(1, Fx.FlipStrength(false, false, 0, 1), "a one-shot starts at full strength");
        }

        [Test]
        public void TheFirstFrameIsTheTopLeftCell()
        {
            Assert.AreEqual(new Rect(0, 0.5f, 0.25f, 0.5f), Once.Uv(0)); Assert.AreEqual(new Rect(0.75f, 0.5f, 0.25f, 0.5f), Once.Uv(3)); Assert.AreEqual(new Rect(0, 0, 0.25f, 0.5f), Once.Uv(4));
        }

        [Test]
        public void ASheetWithWeakLastFramesFadesBeforeThem()
        {
            var f = new FlipSheet(4, 2, 8, 10, false, 2, false, 4, 6);
            Assert.AreEqual(0.6f, f.Length, 0.001f); Assert.AreEqual(1, f.Strength(4)); Assert.AreEqual(0.5f, f.Strength(5), 0.001f); Assert.AreEqual(0, f.Strength(6)); Assert.AreEqual(0, f.Strength(8));
            Assert.AreEqual(1, Once.Strength(8), "the others play to their end");
            Fx.FlipOver(f, 0.5f, false, out _, out _, out float run, out _); Assert.AreEqual(5, Mathf.FloorToInt(run * 8), "particles stop there too");
            // the two the judges named: water hung in the air, frost turned square from about frame 10
            Assert.AreEqual(10, FxArt.Flip("flip-water-burst").fade); Assert.Less(FxArt.Flip("flip-water-burst").Length, 0.5f); Assert.LessOrEqual(FxArt.Flip("flip-frost-burst").gone, 13);
        }

        // light must not get brighter or darker half way between two frames, and a cut-out must not turn see-through there
        [Test]
        public void FramesCrossOverWithoutADip()
        {
            for (float m = 0; m <= 1; m += 0.125f)
            {
                FlipSheet.Weights(m, true, out float a, out float b); Assert.AreEqual(1, a + b, 0.001f);
                FlipSheet.Weights(m, false, out a, out b); Assert.AreEqual(1, Mathf.Max(a, b), 0.001f);
            }
            FlipSheet.Weights(0, false, out float now, out float next); Assert.AreEqual(1, now); Assert.AreEqual(0, next);
        }

        [Test]
        public void ParticlesRunThroughTheWholeSheetAndNoFurther()
        {
            Fx.FlipOver(Once, 0.5f, false, out float s0, out float s1, out float run, out int rounds);
            Assert.AreEqual(0, s0); Assert.AreEqual(0, s1); Assert.AreEqual(1, rounds); Assert.AreEqual(7, Mathf.FloorToInt(run * 8));
            Fx.FlipOver(Round, 2.3f, false, out s0, out s1, out run, out rounds);
            Assert.AreEqual(3, rounds); Assert.AreEqual(7, Mathf.FloorToInt(s1 * 8), "a loop may start on any frame");
            Fx.FlipOver(Round, 2.3f, true, out s0, out s1, out run, out rounds);
            Assert.AreEqual(0, run); Assert.AreEqual(5, Mathf.FloorToInt(s0 * 8)); Assert.AreEqual(s0, s1);
            var part = new FlipSheet(4, 2, 6, 10, true, 1); Fx.FlipOver(part, 1, false, out s0, out s1, out run, out rounds);
            Assert.AreEqual(0, s1, "with empty cells at the end every particle starts at the first frame"); Assert.AreEqual(5, Mathf.FloorToInt(run * 8));
        }

        // the list in FxArt against the pictures themselves
        [Test]
        public void EverySheetMatchesItsEntry()
        {
            FxArt.ClearCache();
            int n = 0;
            foreach (var name in FxArt.Flips)
            {
                n++;
                var f = FxArt.Flip(name); var t = FxArt.Tex(name);
                Assert.IsNotNull(t, name + " is missing from Resources/VFX");
                Assert.AreEqual(0, t.width % f.cols, name); Assert.AreEqual(0, t.height % f.rows, name);
                int most = name == "flip-finisher" || name == "flip-portal-swirl" || name == "flip-ring" || name == "flip-fathom-rise" || name == "flip-fathom-crown" ? 384 : name == "flip-tide-surge" ? 432 : name == "flip-fang" ? 512 : name == "flip-dark-curtain" ? 672 : name.StartsWith("flip-cast-") || name == "flip-fuse-wave" ? 288 : 256;   // the big ones
                int least = name == "flip-spring-twig" || name == "flip-seedpod" || name == "flip-tumble-petal" || name == "flip-briar-arrow" || name == "flip-fang" ? 56 : 100;   // a twig, an arrow and an eel are long and thin, a petal and a pod are small
                Assert.That(t.width / f.cols, Is.InRange(least, most), name); Assert.That(t.height / f.rows, Is.InRange(least, most), name);   // the small ones are cut close: a root is one board cell wide, a ribbon seen from the side is flat
                Assert.LessOrEqual(Mathf.Max(t.width, t.height), name == "flip-dark-curtain" ? 1728 : 1536, name); Assert.AreEqual(0, t.width % 4 + t.height % 4, name);
                Assert.AreEqual(f.cols * f.rows, f.frames, name + " has empty cells"); Assert.Less(f.peak, f.gone > 0 ? f.fade : f.frames, name + ": the still frame is a strong one");
                var last = FxArt.Get(name, f.frames - 1); Assert.AreEqual(t.width / f.cols, last.rect.width, 0.01f, name); Assert.AreEqual(0, last.rect.y, 0.01f, name + ": the last frame is in the bottom row");
            }
            Assert.AreEqual(96, n);
        }

        // a grey sheet drawn without its tint comes out white, and a coloured one with a tint comes out muddy
        [Test]
        public void TheGreySheetsTakeATint()
        {
            var grey = new List<string>(); foreach (var name in FxArt.Flips) if (FxArt.Tintable(name)) grey.Add(name);
            CollectionAssert.AreEquivalent(new[] { "flip-dust-puff", "flip-lightning-strike", "flip-slash-arc", "flip-heal-bloom", "flip-portal-swirl",
                "flip-chain-1", "flip-chain-2", "flip-chain-3", "flip-ring", "flip-smoke", "flip-tumble-shard", "flip-tumble-rock", "flip-gather",
                "flip-shield-break", "flip-daze", "flip-counter-break", "flip-heal-rise", "flip-orb", "flip-rise", "flip-fuse-cross", "flip-fuse-rain", "flip-fuse-wave", "flip-rescue-light", "flip-ink-burst", "flip-ink-rise", "flip-hero-join", "flip-count-small", "flip-count-mid", "flip-count-big", "flip-count-loop" }, grey);
            foreach (var name in new[] { "flip-water-burst", "flip-finisher", "flip-shadow-burst", "flip-root-burst", "flip-smoke", "flip-cast-leaf", "flip-cast-water", "flip-tumble-leaf", "flip-kiln", "flip-tide-surge", "flip-tide-crown", "flip-bark-plate", "flip-bark-root", "flip-dusk-shatter", "flip-shade" }) Assert.IsFalse(FxArt.Additive(name), name + " is a cut-out");
            foreach (var name in new[] { "flip-lightning-strike", "flip-slash-arc", "flip-heal-bloom", "flip-portal-swirl", "flip-frost-burst", "flip-chain-3", "flip-ring", "flip-cast-fire", "flip-cast-shadow", "flip-cast-light", "flip-gather", "flip-counter-break", "flip-heal-rise", "flip-orb", "flip-kiln-jet", "flip-sun-step", "flip-sun-orbit", "flip-corona", "flip-rise" }) Assert.IsTrue(FxArt.Additive(name), name + " is light on black");
        }

        [Test]
        public void ARecipeTakesASquareFlipbookAndLeavesTheRestAlone()
        {
            var b = new FxBurst { core = Color.red }.Flip("flip-fire-burst", 1.5f, 2);
            Assert.AreEqual("flip-fire-burst", b.flip); Assert.IsNull(b.art); Assert.IsTrue(b.additive); Assert.IsFalse(b.shrink); Assert.AreEqual(48, b.sizeMax); Assert.AreEqual(Color.white, b.core);
            Assert.AreEqual("flip-fire-burst", b.Clone().flip, "the cutscene's settings work on a copy");
            var d = new FxBurst { core = Color.red }.Flip("flip-dust-puff"); Assert.AreEqual(Color.red, d.core, "grey dust keeps the tint"); Assert.IsFalse(d.additive); Assert.IsTrue(d.upright);
            foreach (var name in new[] { "flip-water-wave", "no-such-flipbook", "ember-burst", null })
            {
                var r = new FxBurst { core = Color.red }.Flip(name); Assert.IsNull(r.flip, name); Assert.AreEqual(Color.red, r.core, name); Assert.IsTrue(r.shrink, name);
            }
        }

        // ---- the trail

        static TrailPath Corner()
        {
            var p = new TrailPath { tail = 10, longest = 5000 };
            for (int i = 0; i <= 10; i++) p.Advance(new Vector2(i * 20, 0), 0.01f);
            for (int i = 1; i <= 10; i++) p.Advance(new Vector2(200, i * 20), 0.01f);
            return p;
        }

        [Test]
        public void TheTrailBendsWhereThePointTurned()
        {
            var p = Corner();
            Assert.AreEqual(400, p.Length, 0.5f); Assert.AreEqual(400, p.Travelled, 0.5f);
            Assert.AreEqual(0, Vector2.Distance(new Vector2(200, 200), p.Back(0)), 0.5f, "the head is at the point");
            Assert.AreEqual(0, Vector2.Distance(new Vector2(200, 0), p.Back(200)), 0.5f, "it goes round the corner, not across it");
            Assert.AreEqual(0, Vector2.Distance(new Vector2(0, 0), p.Back(400)), 0.5f);
        }

        [Test]
        public void TheTrailIsCutByLengthAndByAge()
        {
            var p = Corner(); p.longest = 100; p.Advance(new Vector2(200, 220), 0.01f);
            Assert.AreEqual(100, p.Length, 0.5f);
            p.tail = 0.05f; float was = p.Length;
            for (int i = 0; i < 4; i++) { p.Advance(null, 0.02f); Assert.LessOrEqual(p.Length, was); was = p.Length; }
            Assert.AreEqual(0, p.Length, "a stopped point lets the tail run in"); Assert.AreEqual(0, p.Count);
        }

        [Test]
        public void AStandingPointAndABadPointDoNoHarm()
        {
            var p = new TrailPath { tail = 0.1f };
            for (int i = 0; i < 30; i++) p.Advance(new Vector2(5, 5), 0.016f);
            Assert.LessOrEqual(p.Count, 2); Assert.AreEqual(0, p.Length, 0.001f);
            p.Advance(new Vector2(float.NaN, 0), 0.01f); p.Advance(new Vector2(0, float.PositiveInfinity), 0.01f);
            Assert.IsTrue(float.IsFinite(p.Length)); Assert.AreEqual(new Vector2(5, 5), p.Back(0));
        }
    }
}
