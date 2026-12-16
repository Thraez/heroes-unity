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
