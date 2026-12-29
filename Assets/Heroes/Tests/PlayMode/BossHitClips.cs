using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// How each boss takes a plain match of three, four and five, on film: 60 pictures a second into
    /// _run/clips/hit-TAG-BOSS-SIZE (TAG as in <see cref="MoveClips"/>). Every match is a real swap, played by the rules.
    /// </summary>
    [Explicit("writes pictures; run with -testCategory BossHits"), Category("BossHits")]
    public class BossHitClips
    {
        const string Lab0 = "fusion,combo,elements";
        static readonly string[] Names = { "colossus", "warden", "tyrant", "swarm" };
        [TearDown] public void Reset() { if (FxCapture.Game != null && FxCapture.Game.Director != null) FxCapture.Game.Director.S.feel.reducedMotion = false; Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; }

        static IEnumerator Film(int boss, int size, bool calm = false, bool dazed = false, bool blast = false, bool rest = false)
        {
            var f = MoveClips.Find(s => MoveClips.One(s, size), Lab0, boss); Assert.Greater(f.seed, 0, "no fight opens with a match of " + size);
            yield return FxCapture.Load(seed: f.seed, boss: boss, lab: Lab0, team: new[] { 1, 1, 1, 1, 1 }); CutsceneDirector.FastOverride = false;
            var hg = FxCapture.Game; var g = hg.Game; UnityEngine.Random.InitState(5);
            for (int i = 0; i < 600 && !Rules.CanSwap(g); i++) yield return null;
            yield return FxCapture.Frames(20);
            hg.Director.S.feel.reducedMotion = calm; if (dazed) { g.vuln = 9; yield return FxCapture.Frames(50); }
            if (rest) { g.boss.Timer = 6; yield return FxCapture.Frames(60); }   // no strike is near, so the swarm is all at home
            string clip = "hit-" + MoveClips.Tag + "-" + Names[boss] + "-" + size + (calm ? "-calm" : "") + (dazed ? "-dazed" : "") + (blast ? "-special" : "") + (rest ? "-rest" : "");
            if (blast)
            {
                foreach (int j in MoveClips.Play(g, f.a, f.b).Matches[0].Ints("cells")) if (j != f.a && j != f.b) { g.sg[j] = 1; break; }   // a row blast stands in the match
                Assert.IsTrue(MoveClips.Play(g, f.a, f.b).Cast, "the special goes off");
            }
            float was = hg.Director.Boss.View.LastHitAt; int hitAt = -1;
            Assert.IsTrue(Rules.SwapGems(g, f.a, f.b));
            for (int n = 0; n < 110; n++)
            {
                if (hitAt < 0 && hg.Director.Boss.View.LastHitAt != was) hitAt = n;
                FxCapture.ClipFrame(clip, n); yield return null;
            }
            Debug.Log("[Move] " + clip + ": fight " + f.seed + ", " + hg.Director.Boss.View.GetType().Name + " hit at frame " + hitAt + ", big " + hg.Director.Boss.View.LastHitBig);
            Assert.Greater(hitAt, 0, "the shot never landed"); Assert.IsFalse(hg.Director.Boss.View.LastHitBig, "a plain match is a small hit");
        }

        [UnityTest, Timeout(600000)] public IEnumerator Plain([Values(0, 1, 2, 3)] int boss, [Values(3, 4, 5)] int size) { yield return Film(boss, size); }
        [UnityTest, Timeout(600000)] public IEnumerator Calm([Values(0, 1, 2, 3)] int boss) { yield return Film(boss, 5, calm: true); }
        [UnityTest, Timeout(600000)] public IEnumerator Dazed([Values(0, 1, 2, 3)] int boss) { yield return Film(boss, 5, dazed: true); }
        [UnityTest, Timeout(600000)] public IEnumerator SwarmAtRest([Values(3, 4, 5)] int size) { yield return Film(3, size, rest: true); }
        [UnityTest, Timeout(600000)] public IEnumerator Special([Values(0, 1, 2, 3)] int boss) { yield return Film(boss, 3, blast: true); }
    }

    /// <summary>The order of loudness on the boss's body: a three, a four, a five, a special, a big hit. Also still with Reduced motion.</summary>
    [Category("PlainHit")]
    public class PlainHitPlay
    {
        [TearDown] public void Reset() { if (FxCapture.Game != null && FxCapture.Game.Director != null) FxCapture.Game.Director.S.feel.reducedMotion = false; Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; }
        static HeroesFx Fx => FxCapture.Game.Director;
        static readonly int[] Sizes = { 3, 4, 5, PlainHitTuning.Special };
        static IEnumerator Load(int boss)
        {
            yield return FxCapture.Load(seed: 7, boss: boss, lab: "", team: new[] { 1, 1, 1, 1, 1 }); CutsceneDirector.FastOverride = false;
            for (int i = 0; i < 600 && !Rules.CanSwap(FxCapture.Game.Game); i++) yield return null;
            yield return FxCapture.Frames(20);
        }

        BossPose top; int turns;
        /// <summary>One hit, watched until it is over: the most each part of the motion reached, and how often he swung back.</summary>
        IEnumerator Hit(BossView v, int n)
        {
            float was = v.LastHitAt, rot = 0; top = default; turns = 0; v.PlainHit(n, HeroesFx.Card(1), HeroesFx.BossHome);
            Assert.AreNotEqual(was, v.LastHitAt); Assert.IsFalse(v.LastHitBig);
            for (int i = 0; i < 135; i++)
            {
                yield return null; var p = v.PlainNow; if (rot * p.rot < -1e-4f) turns++; if (Mathf.Abs(p.rot) > 0.02f) rot = p.rot;
                top = new BossPose { dx = Mathf.Max(top.dx, Mathf.Abs(p.dx)), dy = Mathf.Max(top.dy, Mathf.Abs(p.dy)), sx = Mathf.Max(top.sx, Mathf.Abs(p.sx)), sy = Mathf.Max(top.sy, Mathf.Abs(p.sy)), rot = Mathf.Max(top.rot, Mathf.Abs(p.rot)) };
            }
            Assert.AreEqual(default(BossPose), v.PlainNow, "he is back where he stood");
        }
        static float Sum(BossPose p, float size) => p.dx + p.dy + size * (p.sx + p.sy) + size * p.rot * Mathf.Deg2Rad;

        [UnityTest, Timeout(300000)]
        public IEnumerator EachSizeMovesHimMoreAndABigHitMost([Values(0, 1, 2, 3)] int boss)
        {
            yield return Load(boss); var v = Fx.Boss.View; var k = Tuning<BossPlateTuning>.I;
            foreach (bool calm in new[] { false, true })
            {
                Fx.S.feel.reducedMotion = calm; float last = 0;
                foreach (int n in Sizes)
                {
                    yield return Hit(v, n); float now = Sum(top, v.Size);
                    Debug.Log("[Move] " + v.GetType().Name + (calm ? " calm" : "") + " " + n + ": " + now.ToString("0") + " (dx " + top.dx.ToString("0.0") + " dy " + top.dy.ToString("0.0") + " sy " + top.sy.ToString("0.000") + " rot " + top.rot.ToString("0.00") + ")");
                    Assert.Greater(now, last * 1.15f, n + " moves him more than the size below it"); last = now;
                    if (calm) Assert.AreEqual(0, turns, "nothing swings with Reduced motion");
                    // a spell: at least 0.6 of recoilRot, all of the squash and the lift
                    Assert.LessOrEqual(top.rot, k.recoilRot * 0.6f, "turn"); Assert.Less(top.sy, k.recoilSquash, "squash"); Assert.Less(top.dy, k.recoilLift, "lift");
                }
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheSwarmStaysWholeWhileItIsOverTheBoard()
        {
            yield return Load(3); var v = (Heroes.Presentation.Bosses.CinderSwarm)Fx.Boss.View; int most = 0;
            v.PlainHit(5, HeroesFx.Card(1), HeroesFx.BossHome); for (int i = 0; i < 40; i++) { yield return null; most = Mathf.Max(most, v.MothsOut); } Assert.Greater(most, 9, "moths fly out");
            Assert.AreEqual(0, v.MothsOut, "and are back"); FxCapture.Game.Game.boss.Swarm = 12;
            v.PlainHit(5, HeroesFx.Card(1), HeroesFx.BossHome); for (int i = 0; i < 40; i++) { yield return null; Assert.AreEqual(0, v.MothsOut); }
            FxCapture.Game.Game.boss.Swarm = -1;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator AFallenBossTakesNoMore()
        {
            yield return Load(0); var v = Fx.Boss.View; if (!v.Posed) Assert.Ignore("no painted poses"); v.Player.Die(0); yield return null;
            v.PlainHit(5, HeroesFx.Card(1), HeroesFx.BossHome); for (int i = 0; i < 10; i++) { yield return null; Assert.AreEqual(default(BossPose), v.PlainNow); }
        }
    }
}
