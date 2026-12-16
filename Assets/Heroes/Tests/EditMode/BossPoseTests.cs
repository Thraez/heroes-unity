using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    /// <summary>The boss pose player on its own (which pose an action picks, which shows over which, when the strike lands) and the points of the four sets.</summary>
    public class BossPoseTests
    {
        const float Dt = 1 / 60f;
        static void Run(BossPosePlayer p, float sec, bool stopped = false) { for (int i = 0; i < (int)(sec / Dt + 0.5f); i++) p.Step(Dt, stopped); }

        [TestCase("strike", false, false, BossPoseId.Strike)]
        [TestCase("slash", false, false, BossPoseId.Strike)]
        [TestCase("silence", false, false, BossPoseId.Strike)]
        [TestCase("sweep", true, false, BossPoseId.Rage)]
        [TestCase("sweep", true, true, BossPoseId.Rage)]   // the flag of the mega planned next is already up
        [TestCase("frost", false, false, BossPoseId.Rage)]
        [TestCase("drain", true, false, BossPoseId.Rage)]
        [TestCase("veil", false, false, BossPoseId.Rage)]
        [TestCase("piece", false, false, BossPoseId.Rage)]
        [TestCase("mega", true, true, BossPoseId.Strike)]
        [TestCase("mega", false, true, BossPoseId.Strike)]
        public void EachActionHasItsPose(string kind, bool sweep, bool mega, BossPoseId want) => Assert.AreEqual(want, BossPosePlayer.For(kind, sweep, mega));

        [Test]
        public void ItCoilsAMoveAheadStrikesOnTheHitAndGoesBack()
        {
            var p = new BossPosePlayer(); p.Step(Dt); Assert.AreEqual(BossPoseId.Base, p.Pose);
            p.Arm(true); p.Step(Dt); Assert.AreEqual(BossPoseId.Windup, p.Pose); Run(p, 3); Assert.AreEqual(BossPoseId.Windup, p.Pose);
            p.Arm(false); p.Attack(BossPoseId.Strike, 0.34f, false, 0);
            float t = 0; while (p.Pose != BossPoseId.Strike && t < 1) { Assert.AreEqual(BossPoseId.Windup, p.Pose); p.Step(Dt); t += Dt; }
            Assert.That(t, Is.InRange(0.34f - 2.5f * Dt, 0.34f), "within two frames of the hit, never after it");
            Run(p, 0.2f); Assert.AreEqual(BossPoseId.Strike, p.Pose);
            Run(p, 0.2f); Assert.AreEqual(BossPoseId.Base, p.Pose);
        }

        [Test]
        public void AHitStopHoldsTheStrike()
        {
            var p = new BossPosePlayer(); p.Attack(BossPoseId.Rage, 0.1f, true, 0); Run(p, 0.12f); Assert.AreEqual(BossPoseId.Rage, p.Pose);
            Run(p, 2, true); Assert.AreEqual(BossPoseId.Rage, p.Pose);
            Run(p, p.k.hold.y + 0.1f); Assert.AreEqual(BossPoseId.Base, p.Pose);
        }

        [Test]
        public void AFlinchIsShortRareAndTheCoilComesBack()
        {
            var p = new BossPosePlayer(); p.Arm(true); p.Step(Dt);
            Assert.IsTrue(p.Hurt()); p.Step(Dt); Assert.AreEqual(BossPoseId.Hurt, p.Pose);
            Run(p, p.k.hurt.x + 0.02f); Assert.AreEqual(BossPoseId.Windup, p.Pose, "the warning is back");
            Assert.IsFalse(p.Hurt(), "a second one inside a second"); p.Step(Dt); Assert.AreEqual(BossPoseId.Windup, p.Pose);
            Run(p, 1); Assert.IsTrue(p.Hurt());
        }

        [Test]
        public void TheStrongerOneShows()
        {
            var p = new BossPosePlayer(); p.Arm(true); p.Hurt(); p.Step(Dt); Assert.AreEqual(BossPoseId.Hurt, p.Pose);
            p.Attack(BossPoseId.Strike, 0.1f, false, 0); p.Step(Dt); Assert.AreEqual(BossPoseId.Windup, p.Pose);
            Assert.IsFalse(p.Hurt(true), "an attack is never interrupted");
            p.Die(); p.Step(Dt); Assert.AreEqual(BossPoseId.Hurt, p.Pose, "it reels first");
            Run(p, 0.3f); Assert.AreEqual(BossPoseId.Fallen, p.Pose);
            p.Attack(BossPoseId.Strike, 0.1f, false, 0); p.Arm(true); p.Hurt(true); Run(p, 10); Assert.AreEqual(BossPoseId.Fallen, p.Pose, "until the next boss");
        }

        [Test]
        public void ReducedMotionSwapsPosesAndMovesNothing()
        {
            var p = new BossPosePlayer { calm = true }; p.Attack(BossPoseId.Rage, 0.2f, true, 0); bool rage = false;
            for (int i = 0; i < 60; i++)
            {
                p.Step(Dt); rage |= p.Pose == BossPoseId.Rage;
                Assert.AreEqual(1, p.SX); Assert.AreEqual(1, p.SY); Assert.AreEqual(0, p.X); Assert.AreEqual(0, p.Y); Assert.AreEqual(0, p.Lean);
            }
            Assert.IsTrue(rage);
        }

        [Test]
        public void HeavyHitBendsThroughHitStopThenSpringsBack()
        {
            var p = new BossPosePlayer(); p.Step(Dt);
            float oldTime = p.Since;
            p.Impact(1);
            p.Step(Dt, true);
            float first = p.X;
            Assert.Greater(first, 0, "the body moves toward the recoil even when the pose clock is frozen");
            Run(p, 0.1f, true);
            Assert.AreEqual(oldTime, p.Since, 1e-5f, "the rest of the pose stays stopped");
            Assert.Greater(p.X, first, "the blow bends the boss farther during hit-stop");
            Run(p, 0.35f);
            Assert.AreEqual(0, p.X, 0.01f, "the boss returns without leaving a permanent translation");
            Assert.AreEqual(0, p.Lean, 0.01f);
        }

        [Test]
        public void RecoilDirectionFollowsTheAttackingHeroAndReducedMotionDisablesIt()
        {
            var left = new BossPosePlayer(); left.Step(Dt); left.Impact(1); left.Step(Dt, true);
            var right = new BossPosePlayer(); right.Step(Dt); right.Impact(-1); right.Step(Dt, true);
            Assert.Greater(left.X, 0);
            Assert.Less(right.X, 0);
            Assert.AreEqual(-left.X, right.X, 0.0001f);
            var calm = new BossPosePlayer { calm = true };
            calm.Step(Dt); calm.Impact(1); Run(calm, 0.1f, true);
            Assert.AreEqual(0, calm.X); Assert.AreEqual(0, calm.Lean);
        }

        [Test]
        public void MegaCancellationHangsLowRatherThanPlayingTheDazeFlinch()
        {
            var p = new BossPosePlayer(); p.Arm(true); p.Step(Dt);
            p.CancelMega(); p.Step(Dt);
            Assert.IsTrue(p.Cancelling); Assert.AreEqual(BossPoseId.Hurt, p.Pose);
            Assert.Less(p.Y, 0, "cancelling an attack drops the boss, unlike its upward daze flinch");
            Run(p, 0.76f);
            Assert.IsFalse(p.Cancelling); Assert.AreEqual(BossPoseId.Base, p.Pose);
            p.Die(); p.Step(Dt);
            Assert.AreEqual(BossPoseId.Hurt, p.Pose);
            Run(p, 0.3f);
            Assert.AreEqual(BossPoseId.Fallen, p.Pose, "defeat ends in the floor pose, not in cancellation");
        }

        [Test]
        public void EveryBossHasItsPointsOnTheCanvas()
        {
            var k = UnityEngine.ScriptableObject.CreateInstance<BossPoseTuning>(); Assert.AreEqual(4, k.bosses.Length);
            foreach (var l in k.bosses)
            {
                var pts = BossPoseArt.Read(l.slug); Assert.IsNotNull(pts, l.slug); Assert.AreEqual(6, pts.poses.Length, l.slug);
                foreach (var r in pts.poses)
                    foreach (var at in new[] { r.anchor, r.eye, r.tip })
                        Assert.IsTrue(at.x > 0 && at.x < pts.canvas.x && at.y > 0 && at.y < pts.canvas.y, l.slug + " " + r.pose + " " + at);
            }
            UnityEngine.Object.DestroyImmediate(k);
        }
    }
}
