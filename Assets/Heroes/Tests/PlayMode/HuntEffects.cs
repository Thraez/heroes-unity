using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Heroes.Presentation;
using Heroes.VFX;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Fixes from the 15 Dec bug hunt in the effects code that need a running scene.</summary>
    [Category("Hunt")]
    [Category("Quick")]
    public class HuntEffects
    {
        const BindingFlags NonPublic = BindingFlags.NonPublic | BindingFlags.Instance;

        static IEnumerator Ready(int boss = 0)
        {
            yield return FxCapture.Load(seed: 7, boss: boss);
            yield return FxCapture.Frames(20);
        }

        // Behind the pause menu the shake must stand still (no new random jitter) and then carry on where it left off.
        [UnityTest]
        public IEnumerator ShakeStandsStillWhilePaused()
        {
            yield return Ready();
            var s = FxStage.I;
            if (s.feel.reducedMotion) Assert.Ignore("reduced motion has no shake");
            s.Shake(6);
            yield return null; yield return null;        // running: an offset exists
            var before = s.IsPaused; s.IsPaused = () => true;
            yield return null;
            var held = s.ShakeOffset;
            for (int i = 0; i < 6; i++) { yield return null; Assert.AreEqual(held, s.ShakeOffset, "the shake jittered while paused"); }
            s.IsPaused = before;
        }

        // A restart in the middle of a boss attack: the old attack must not delay the new fight or leave its beat showing.
        [UnityTest]
        public IEnumerator RestartClearsTheAttackInFlight()
        {
            yield return Ready();
            var fx = FxCapture.Game.Director;
            Assert.IsTrue(BossStage.PreviewAttack("strike"), "no stage to preview on");
            typeof(HeroesFx).GetField("attackLand", NonPublic).SetValue(fx, HeroesFx.Now + 5f);
            Assert.IsNotNull(BossStage.InFlight, "the preview set no beat");
            fx.ResetFight();
            Assert.Less((float)typeof(HeroesFx).GetField("attackLand", NonPublic).GetValue(fx), HeroesFx.Now, "attackLand survived the restart");
            Assert.IsFalse(fx.BeatBusy, "the old attack still holds the first cutscene back");
            Assert.IsNull(BossStage.InFlight, "the old beat still shows");
        }

        // Several effects can start in one frame; Destroy only lands at the end of the frame, so the cap has to count the
        // ones already cut.
        [UnityTest]
        public IEnumerator ParticleCapHoldsWhenManyStartInOneFrame()
        {
            yield return Ready();
            var s = FxStage.I;
            int cap = s.feel.maxSystems;
            var list = (List<ParticleSystem>)typeof(FxStage).GetField("systems", NonPublic).GetValue(s);
            for (int i = 0; i < cap + 20; i++)
            {
                var go = new GameObject("hunt_ps"); var ps = go.AddComponent<ParticleSystem>();
                var m = ps.main; m.stopAction = ParticleSystemStopAction.Destroy;
                s.Track(ps);
            }
            int alive = 0; foreach (var p in list) if (p != null) alive++;
            Assert.LessOrEqual(alive, cap, "more live systems than the cap, in the frame they started");
        }

        // A particle system that is gone must leave the speed table too, or the table grows with every cast all session.
        [UnityTest]
        public IEnumerator SpeedTableDropsDeadSystems()
        {
            yield return Ready();
            var s = FxStage.I;
            var made = new List<GameObject>();
            for (int i = 0; i < 6; i++)
            {
                var go = new GameObject("hunt_ps"); s.Track(go.AddComponent<ParticleSystem>(), 1f, false); made.Add(go);
            }
            foreach (var go in made) Object.Destroy(go);
            yield return FxCapture.Frames(3);
            var speeds = (Dictionary<ParticleSystem, float>)typeof(FxStage).GetField("speeds", NonPublic).GetValue(s);
            int dead = 0; foreach (var ps in speeds.Keys) if (ps == null) dead++;
            Assert.AreEqual(0, dead, "destroyed particle systems still have a speed entry");
            var list = (List<ParticleSystem>)typeof(FxStage).GetField("systems", NonPublic).GetValue(s);
            Assert.LessOrEqual(s.SpeedEntries, list.Count, "more speed entries than tracked systems");
        }

        // A particle count of 0 in the tuning means none. Scaled() used to raise every count to at least 1.
        [UnityTest]
        public IEnumerator ScaledKeepsACountOfZero()
        {
            yield return Ready();
            var asm = typeof(HeroesFx).Assembly;
            foreach (var name in new[] { "ReviveSig", "BurnSig", "HexSig", "NukeSig", "StashSig", "StunSig" })
            {
                System.Type t = null;
                foreach (var x in asm.GetTypes()) if (x.Name == name) t = x;
                Assert.IsNotNull(t, name + " not found");
                var m = t.GetMethod("Scaled", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
                Assert.IsNotNull(m, name + ".Scaled not found");
                Assert.AreEqual(0, (int)m.Invoke(null, new object[] { 0 }), name + ": a count of 0 made particles");
                Assert.GreaterOrEqual((int)m.Invoke(null, new object[] { 1 }), 1, name + ": a count that was asked for must stay at 1 or more");
            }
        }

        // A guarded strike must land where the hit goes: the guard's card, not the card that was aimed at.
        [UnityTest]
        public IEnumerator StrikeLandsOnTheGuardsCard()
        {
            yield return Ready(boss: 3);
            var view = FxCapture.Game.Director.Boss.View;
            typeof(BossView).GetProperty("AtkGuard").SetValue(view, 3);
            var hit = typeof(BossView).GetMethod("HitSlot", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.AreEqual(3, (int)hit.Invoke(view, new object[] { 2 }), "a guarded strike should land on the guard");
            Assert.AreEqual(3, (int)hit.Invoke(view, new object[] { 3 }), "the guard hit itself keeps its own slot");
            typeof(BossView).GetProperty("AtkGuard").SetValue(view, -1);
            Assert.AreEqual(2, (int)hit.Invoke(view, new object[] { 2 }), "no guard, no change");
        }

        // A moth that is already out on an attack must never be picked again: it would be drawn by two streams at once.
        [UnityTest]
        public IEnumerator CinderMothsAreNeverPickedTwice()
        {
            yield return Ready(boss: 3);
            var view = FxCapture.Game.Director.Boss.View;
            var away = (float[])view.GetType().GetField("away", NonPublic).GetValue(view);
            for (int i = 0; i < away.Length; i++) away[i] = 5f;
            var nearest = view.GetType().GetMethod("Nearest", NonPublic);
            var picks = (List<int>)nearest.Invoke(view, new object[] { Vector2.zero, 8 });
            Assert.AreEqual(0, picks.Count, "an away moth was picked again");
        }

        // The finishing number keeps its dark edge for its whole life.
        [UnityTest]
        public IEnumerator FinisherKeepsItsOutline()
        {
            yield return Ready();
            var fx = FxCapture.Game.Director;
            var it = fx.Numbers.Pop("999", new Vector2(540, 1900), Color.white, 120, 0.9f, 120, 1.6f, FxLayer.Numbers, 0, Color.black, 0.3f, true);
            var width = it.data.GetType().GetProperty("outlineWidth");   // the text is a TMP component; this assembly does not reference TMP
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                if (i > 3) Assert.AreEqual(0.3f, (float)width.GetValue(it.data), 0.001f, "outline lost at frame " + i);
            }
        }
    }
}
