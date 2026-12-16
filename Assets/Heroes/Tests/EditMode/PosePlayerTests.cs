using System.Collections.Generic;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    /// <summary>The pose player on its own: which act shows over which, the strike limit in a chain, the cast's beats and the settings.</summary>
    public class PosePlayerTests
    {
        const float Dt = 1 / 60f;

        static PosePlayer New() { var p = new PosePlayer(); p.Reset(); return p; }
        static void Run(PosePlayer p, float sec, bool down = false) { for (int i = 0; i < (int)(sec / Dt + 0.5f); i++) p.Step(Dt, down); }

        /// <summary>Runs and returns the times and sizes of the strikes that showed.</summary>
        static List<(float t, float power)> Strikes(PosePlayer p, float sec, System.Action<float> each = null)
        {
            var l = new List<(float, float)>();
            for (int i = 0; i * Dt < sec; i++) { each?.Invoke(i * Dt); p.Step(Dt, false); if (p.Struck) l.Add((i * Dt, p.Power)); }
            return l;
        }

        [Test]
        public void TheStrongerActShows()
        {
            var p = New(); var shot = new object();
            p.Step(Dt, false); Assert.AreEqual(HeroPose.Base, p.Pose);
            p.Match(1, 0); p.Step(Dt, false); Assert.AreEqual(PoseAct.Attack, p.Act);
            p.Hurt(1, false); p.Step(Dt, false); Assert.AreEqual(PoseAct.Hurt, p.Act); Assert.AreEqual(HeroPose.Hurt, p.Pose);
            p.Cast(shot, 0.3f, 0.62f, false, false); p.Step(Dt, false); Assert.AreEqual(PoseAct.Cast, p.Act); Assert.AreEqual(HeroPose.Windup, p.Pose);
            p.Step(Dt, true); Assert.AreEqual(PoseAct.Down, p.Act, "the fall starts at once"); Run(p, 0.2f, true); Assert.AreEqual(HeroPose.Down, p.Pose);
            p.Hurt(1, false); p.Match(1, 0); p.Step(Dt, true); Assert.AreEqual(HeroPose.Down, p.Pose);
        }

        [Test]
        public void ACoveredStrikeDoesNotPlayLate()
        {
            var p = New(); p.Match(1, 0.1f); p.Hurt(1, false);
            bool struck = false; for (int i = 0; i < 90; i++) { p.Step(Dt, false); struck |= p.Pose == HeroPose.Strike; }
            Assert.IsFalse(struck); Assert.AreEqual(PoseAct.Idle, p.Act);
        }

        [Test]
        public void DownLastsUntilTheHeroIsBack()
        {
            var p = New(); Run(p, 3, true); Assert.AreEqual(HeroPose.Down, p.Pose);
            Run(p, 0.5f); Assert.AreEqual(HeroPose.Base, p.Pose); Assert.AreEqual(PoseAct.Idle, p.Act);
        }

        [Test]
        public void AFallDropsForAFewFramesAndLandsOnce()
        {
            const float dt = 1 / 30f; var p = New(); int falling = 0, landed = 0; float y = 1;
            for (int i = 0; i < 30; i++)
            {
                p.Step(dt, true); if (p.Landed) { landed++; Assert.AreEqual(HeroPose.Down, p.Pose); Assert.Less(p.SY, 0.93f, "flat as it lands"); }
                if (p.Pose == HeroPose.Down) continue;
                falling++; Assert.AreEqual(0, landed); Assert.Less(p.Y, y, "always further down"); y = p.Y;
            }
            Assert.That(falling, Is.InRange(3, 4)); Assert.AreEqual(1, landed); Assert.AreEqual(1, p.SY, 0.01f);
            p = New(); p.calm = true; p.Step(dt, true); Assert.AreEqual(HeroPose.Down, p.Pose, "Reduced motion: no fall");
        }

        [Test]
        public void ARevivedHeroRisesAndACastCutsIn()
        {
            const float dt = 1 / 30f; var p = New(); for (int i = 0; i < 20; i++) p.Step(dt, true);
            int kneel = 0, rise = 0; float y = -999;
            for (int i = 0; i < 12; i++)
            {
                p.Step(dt, false); if (p.Act != PoseAct.Down) continue;
                if (p.Pose == HeroPose.Down) { kneel++; Assert.AreEqual(0, rise); } else { rise++; Assert.AreEqual(HeroPose.Base, p.Pose); Assert.Greater(p.Y, y); Assert.LessOrEqual(p.Y, 0); y = p.Y; }
            }
            Assert.That(kneel, Is.InRange(2, 3)); Assert.That(rise, Is.InRange(3, 4)); Assert.AreEqual(PoseAct.Idle, p.Act);
            p.Step(dt, true); p.Step(dt, false); p.Cast(new object(), 0.3f, 0.62f, false, false); p.Step(dt, false); Assert.AreEqual(HeroPose.Windup, p.Pose);
        }

        /// <summary>Links every .3 s; the board rests <paramref name="rest"/> s after the last. Returns the seconds of follow-through that showed.</summary>
        static float Follows(int links, float rest, int othersFrom = 99)
        {
            var p = New(); float follow = 0; int strikes = 0;
            for (int i = 0; i < 240; i++)
            {
                int link = i / 18 + 1; float over = (links - 1) * 18 * Dt + rest;
                if (i % 18 == 0 && link <= links) { p.chainLink = link; if (link < othersFrom) p.Match(1, 0.38f, link); }
                p.chainOver = i * Dt >= over; p.Step(Dt, false); if (p.Struck) strikes++;
                if (p.Pose == HeroPose.Follow) { follow += Dt; Assert.Greater(strikes, 0); }
            }
            Assert.AreEqual(HeroPose.Base, p.Pose); return follow;
        }

        [Test]
        public void OnlyTheLastLinkOfALongChainFollowsThrough()
        {
            Assert.AreEqual(0, Follows(1, 0.4f)); Assert.AreEqual(0, Follows(2, 0.4f));
            Assert.AreEqual(0.16f, Follows(3, 0.4f), 0.03f); Assert.AreEqual(0.16f, Follows(5, 0.6f), 0.03f, "the strike waits for the board to rest");
            Assert.AreEqual(0, Follows(3, 2f), "not for ever"); Assert.AreEqual(0, Follows(4, 0.4f, 4), "another hero made the last link");
        }

        [Test]
        public void AChainStrikesAtMostOncePerGapAndEndsOnTheBiggest()
        {
            foreach (bool second in new[] { false, true }) foreach (float every in new[] { 0.08f, 0.15f, 0.2f, 0.3f, 0.4f, 0.6f })
            {
                var p = New(); p.hasStrike2 = second; int link = 0; float next = 0;
                var l = Strikes(p, 8 * every + 2, t => { if (link < 8 && t >= next - 0.0001f) { link++; next += every; p.Match(0.7f + 0.1f * link, 0.3f); } });
                Assert.GreaterOrEqual(l.Count, 2, "every " + every);
                for (int i = 1; i < l.Count; i++)
                {
                    Assert.GreaterOrEqual(l[i].t - l[i - 1].t, p.m.chainGap - 1.5f * Dt, "every " + every);
                    Assert.Greater(l[i].power, l[i - 1].power, "every " + every);
                }
                Assert.AreEqual(1.5f, l[l.Count - 1].power, 0.001f, "the last link strikes, every " + every);
            }
        }

        [Test]
        public void TwoMatchesOfOneLinkAreOneStrike()
        {
            var p = New(); bool first = true;
            var l = Strikes(p, 2, t => { if (first) { p.Match(0.8f, 0.3f); p.Match(1f, 0.3f); first = false; } });
            Assert.AreEqual(1, l.Count); Assert.AreEqual(1f, l[0].power);
        }

        [Test]
        public void AShotCanLeaveOnTheStrikeOfItsOwnMatch()
        {
            var p = New(); Assert.AreEqual(-1, p.StrikeIn);
            float leaves = 0; int shots = 0, hit = 0;
            for (int i = 0; i < 120; i++)
            {
                if (i == 5 || i == 14) { p.Match(1, 0.2f); leaves = i * Dt + p.StrikeIn; shots++; if (shots == 2) Assert.Greater(p.StrikeIn, 0.2f, "the second one waits for its own strike"); }
                p.Step(Dt, false); if (!p.Struck) continue;
                hit++; if (hit == 2) Assert.AreEqual(leaves, (i + 1) * Dt, 1.5f * Dt);
            }
            Assert.AreEqual(2, hit); Assert.AreEqual(-1, p.StrikeIn);
        }

        [Test]
        public void ACastCoilsStrikesOnTheReleaseHoldsThroughTheStopAndFollows()
        {
            var p = New(); var shot = new object(); float t = 0;
            for (; t < 0.62f; t += Dt) { p.Cast(shot, t, 0.62f, false, false); p.Step(Dt, false); Assert.AreNotEqual(HeroPose.Strike, p.Pose, "at " + t); }
            Assert.AreEqual(HeroPose.Windup, p.Pose);
            p.Cast(shot, t, 0.62f, false, false); p.Step(Dt, false); Assert.AreEqual(HeroPose.Strike, p.Pose); Assert.IsTrue(p.Struck);
            for (; t < 0.9f; t += Dt) { p.Cast(shot, t, 0.62f, false, false); p.Step(Dt, false); Assert.AreEqual(HeroPose.Strike, p.Pose); Assert.IsFalse(p.Struck); }
            for (int i = 0; i < 6; i++) { p.Cast(shot, t, 0.62f, true, true); p.Step(0, false); Assert.AreEqual(HeroPose.Strike, p.Pose, "held in the hit-stop"); }
            float held = 0; for (; held < 0.5f; held += Dt) { p.Cast(shot, t, 0.62f, true, false); p.Step(Dt, false); if (p.Pose == HeroPose.Follow) break; Assert.AreEqual(HeroPose.Strike, p.Pose); }
            Assert.GreaterOrEqual(held, 2 / 30f - 0.001f, "2 to 3 frames after the hit, the stop not counted"); Assert.LessOrEqual(held, 0.1f);
            for (int i = 0; i < 40; i++) { p.Cast(shot, 1.3f, 0.62f, true, false); p.Step(Dt, false); }
            Assert.AreEqual(HeroPose.Base, p.Pose, "the same cutscene never strikes twice");
            p.Cast(null, 0, 0, false, false); p.Step(Dt, false); p.Cast(new object(), 0.2f, 0.62f, false, false); p.Step(Dt, false);
            Assert.AreEqual(HeroPose.Windup, p.Pose, "the next one does");
        }

        [Test]
        public void TheRowShowsAFewCoiledFramesAndTheCastIsNoLonger()
        {
            foreach (float t in new[] { 0f, 0.3f, 0.62f, 0.9f, 1.05f, 1.2f })
                Assert.AreEqual(CutsceneDirector.ToClock(t), CutsceneDirector.ToClock(t, true), 0.0001f, "story " + t + " comes at the same moment");
            for (float T = 0; T < 2.4f; T += 0.01f) Assert.AreEqual(T, CutsceneDirector.ToClock(CutsceneDirector.ToStory(T, true), true), 0.0001f);
            var k = UnityEngine.ScriptableObject.CreateInstance<HeroPoseTuning>();
            float full = CutsceneDirector.ToClock(0.62f, true) - CutsceneDirector.ToClock(k.bandShut.y, true), fast = 0.62f - k.bandShutFast.y;
            Assert.GreaterOrEqual(full * 30, 4, "frames at 30 a second"); Assert.GreaterOrEqual(fast * 30, 2.6f);
            Assert.LessOrEqual(k.rowLit.y, k.bandShut.y + 0.001f, "the caster is lit when the band is shut"); Assert.LessOrEqual(k.breakout.w, k.bandShut.y);
            UnityEngine.Object.DestroyImmediate(k);
        }

        [Test]
        public void TheCoilSinksInTheLastMomentAndStretchesOnce()
        {
            const float dt = 1 / 30f; var p = New(); var shot = new object(); float before = 0, deepest = 0; int tall = 0;
            for (int i = 20; i > 0; i--)
            {
                float left = (i - 0.5f) * dt; p.Cast(shot, 0.62f - left * 0.1f, 0.62f, false, false, left); p.Step(dt, false); Assert.AreEqual(HeroPose.Windup, p.Pose);
                if (i == 8) before = p.X;
                if (p.SY > 1) { tall++; Assert.AreEqual(1, i, "only on the last frame"); } else if (i <= 6) { Assert.Less(p.X, deepest); deepest = p.X; }
            }
            Assert.AreEqual(1, tall); Assert.Less(deepest, 2 * before, "a clear pull back, not a drift");
            p.Cast(shot, 0.62f, 0.62f, false, false, 0); p.Step(dt, false); Assert.AreEqual(HeroPose.Strike, p.Pose); Assert.Greater(p.X, 0);
        }

        [Test]
        public void ACutOrLateCastStillEnds()
        {
            var p = New(); p.Cast(new object(), 0.3f, 0.62f, false, false); p.Step(Dt, false);
            p.Cast(null, 0, 0, false, false); p.Step(Dt, false); Assert.AreEqual(HeroPose.Base, p.Pose, "cut in the windup");
            var late = new object(); p.Cast(late, 0.9f, 0.62f, true, false); p.Step(Dt, false); Assert.AreEqual(HeroPose.Strike, p.Pose, "a hit with no lead-in");
            for (int i = 0; i < 60; i++) { p.Cast(late, 1, 0.62f, true, false); p.Step(Dt, false); }
            Assert.AreEqual(HeroPose.Base, p.Pose);
        }

        [Test]
        public void ALightHitIsShorterAndNeverCutsAHeavyOne()
        {
            var p = New(); p.Hurt(1, true); Run(p, p.m.flinch + 0.05f); Assert.AreEqual(HeroPose.Base, p.Pose);
            p.Hurt(1, false); Run(p, 0.1f); p.Hurt(1, true); Run(p, p.m.flinch + 0.05f); Assert.AreEqual(HeroPose.Hurt, p.Pose);
        }

        [Test]
        public void FastEffectsShortenAndReducedMotionStandsStill()
        {
            var p = New(); p.fast = true; p.Hurt(1, false); Run(p, p.m.hurt * p.m.fast + 0.04f); Assert.AreEqual(HeroPose.Base, p.Pose);
            p = New(); p.calm = true; p.hasIdleB = true; p.Match(1, 0.3f); bool struck = false; var shot = new object();
            for (int i = 0; i < 400; i++)
            {
                if (i == 60) p.Hurt(1.3f, false);
                if (i >= 120 && i < 220) p.Cast(shot, (i - 120) * Dt, 0.62f, i > 180, false); else p.Cast(null, 0, 0, false, false);
                if (i == 260) p.Cheer(0);
                p.Step(Dt, false); struck |= p.Pose == HeroPose.Strike;
                Assert.IsTrue(p.X == 0 && p.Y == 0 && p.SX == 1 && p.SY == 1 && p.Lean == 0, "frame " + i);
            }
            Assert.IsTrue(struck); Assert.AreEqual(HeroPose.Cheer, p.Pose);
        }

        [Test]
        public void ASecondStrikeShowsRightAfterTheHitAndOnlyWhereItIsPainted()
        {
            foreach (bool has in new[] { true, false })
            {
                var p = New(); p.hasStrike2 = has; var shot = new object(); float t = 0; int second = 0, follow = 0;
                for (; t < 0.9f; t += Dt) { p.Cast(shot, t, 0.62f, false, false); p.Step(Dt, false); Assert.AreNotEqual(HeroPose.Strike2, p.Pose, "not before the hit"); }
                for (int i = 0; i < 6; i++) { p.Cast(shot, t, 0.62f, true, true); p.Step(0, false); Assert.AreEqual(HeroPose.Strike, p.Pose, "the hit-stop holds the strike"); }
                for (int i = 0; i < 60; i++)
                {
                    p.Cast(shot, t, 0.62f, true, false); p.Step(Dt, false); Assert.IsFalse(p.Struck, "one smear");
                    if (has && i == 0) Assert.AreEqual(HeroPose.Strike2, p.Pose, "the first step after it");
                    if (p.Pose == HeroPose.Strike2) { second++; Assert.AreEqual(0, follow); } else if (p.Pose == HeroPose.Follow) follow++;
                }
                if (has) Assert.That(second * Dt, Is.InRange(0.06f, 0.14f), "2 to 4 frames"); else Assert.AreEqual(0, second);
                Assert.Greater(follow, 0); Assert.AreEqual(HeroPose.Base, p.Pose);

                // a match: the strike, the second one, and back
                p.Match(1, 0.2f); var seen = new List<HeroPose>(); int hits = 0;
                for (int i = 0; i < 60; i++) { p.Step(Dt, false); if (p.Struck) hits++; if (seen.Count == 0 || seen[seen.Count - 1] != p.Pose) seen.Add(p.Pose); }
                CollectionAssert.AreEqual(has ? new[] { HeroPose.Base, HeroPose.Windup, HeroPose.Strike, HeroPose.Strike2, HeroPose.Base } : new[] { HeroPose.Base, HeroPose.Windup, HeroPose.Strike, HeroPose.Base }, seen);
                Assert.AreEqual(1, hits);
            }
        }

        [Test]
        public void ALaterLinkStrikesBigger()
        {
            var k = UnityEngine.ScriptableObject.CreateInstance<HeroPoseTuning>();
            float last = 0; for (int c = 1; c <= 5; c++) { Assert.Greater(k.Power(3, c), last, "link " + c); last = k.Power(3, c); }
            Assert.Less(k.Power(5, 1), k.Power(3, 2), "a later link is always the bigger one");
            UnityEngine.Object.DestroyImmediate(k);
        }
    }
}
