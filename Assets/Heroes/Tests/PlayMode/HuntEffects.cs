using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Heroes.Logic;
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

        static FxBurst Drift() => new FxBurst { rate = 60, duration = 5, lifeMin = 3, lifeMax = 3, speedMin = 0, speedMax = 0, radius = 0.01f };

        // A trail: the emitter moves, what is already out stays in the air, and without trail it all rides along.
        [UnityTest]
        public IEnumerator TrailStaysBehindAMovingEmitter()
        {
            yield return Ready();
            var s = FxStage.I; var at = new Vector2(300, 700);
            var b = Drift(); b.trail = true;
            var ps = Fx.Follow(Fx.Emit(FxLayer.Impact, at, b), () => at);
            var ride = Fx.Follow(Fx.Emit(FxLayer.Impact, at, Drift()), () => at);
            yield return FxCapture.Frames(10);
            var got = new ParticleSystem.Particle[400];
            Assert.Greater(ps.GetParticles(got), 0, "the trail emitted nothing");
            var first = got[0].position; uint seed = got[0].randomSeed;
            at = new Vector2(800, 1500);
            yield return FxCapture.Frames(10);
            int n = ps.GetParticles(got); bool near = false, found = false;
            for (int i = 0; i < n; i++)
            {
                if (got[i].randomSeed == seed) { found = true; Assert.Less(Vector3.Distance(first, got[i].position), 2f, "an old particle moved with the emitter"); }
                if (Vector2.Distance(got[i].position, at - new Vector2(300, 700)) < 5) near = true;
            }
            Assert.IsTrue(found, "the first particle is gone");
            Assert.IsTrue(near, "no new particle at the new place");
            Assert.AreEqual(at, ((RectTransform)ride.transform).anchoredPosition, "without trail the whole system should move");
            Assert.AreEqual(new Vector2(300, 700), ((RectTransform)ps.transform).anchoredPosition, "a trail system must stand still");
            // shake and zoom: the trail sits in the play rect like every other effect
            Assert.AreEqual(ParticleSystemSimulationSpace.Local, ps.main.simulationSpace);
            Assert.IsTrue(ps.transform.IsChildOf(s.Layer(FxLayer.Impact)));
            int following = s.Following;
            Object.Destroy(ps.gameObject); Object.Destroy(ride.gameObject);
            yield return FxCapture.Frames(2);
            Assert.LessOrEqual(s.Following, following - 2, "gone emitters are still being followed");
        }

        // One system for many gems or heroes, each place getting its share.
        [UnityTest]
        public IEnumerator EmitAtUsesOneSystemForManyPlaces()
        {
            yield return Ready();
            var places = new List<Vector2> { new Vector2(140, 1000), new Vector2(540, 1000), new Vector2(940, 1000) };
            var b = new FxBurst { count = 4, lifeMin = 2, lifeMax = 2, speedMin = 0, speedMax = 0, radius = 3 };
            var ps = Fx.EmitAt(FxLayer.Impact, places, b);
            var got = new ParticleSystem.Particle[64]; int n = ps.GetParticles(got);
            Assert.AreEqual(3 * Fx.PerPoint(4, 3, 0, FxStage.I.feel.particleScale), n);
            foreach (var p in places)
            {
                int here = 0; for (int i = 0; i < n; i++) if (Vector2.Distance(got[i].position, p) < 10) here++;
                Assert.AreEqual(n / 3, here, "wrong share at " + p);
            }
            Assert.AreEqual(4, b.count, "the caller's recipe was changed");
            Assert.AreEqual(2, Fx.PerPoint(8, 10, 20, 1), "the cap shares out evenly");
            Assert.AreEqual(1, Fx.PerPoint(8, 50, 20, 1), "never less than one each");
            Object.Destroy(ps.gameObject);
        }

        // A real system keeps going through hit-stop and slow-mo, and everything stands still on pause.
        [UnityTest]
        public IEnumerator RealParticlesIgnoreHitStopButNotPause()
        {
            yield return Ready();
            var s = FxStage.I; var before = s.IsPaused;
            var rb = Drift(); rb.real = true; rb.speed = 2;
            var real = Fx.Emit(FxLayer.Impact, new Vector2(300, 700), rb); var plain = Fx.Emit(FxLayer.Impact, new Vector2(500, 700), Drift());
            yield return FxCapture.Frames(2);
            FxClock.HitStop(0.5f);
            yield return FxCapture.Frames(2);
            Assert.AreEqual(0f, plain.main.simulationSpeed, "hit-stop must hold a plain system");
            Assert.AreEqual(2f, real.main.simulationSpeed, "hit-stop must not hold a real one");
            s.IsPaused = () => true;
            yield return FxCapture.Frames(2);
            Assert.AreEqual(0f, real.main.simulationSpeed, "a pause must hold a real system too");
            s.IsPaused = before; FxClock.Reset();
            Object.Destroy(real.gameObject); Object.Destroy(plain.gameObject);
        }

        // A box emitter fills its box and drifts the way it is told, never at the camera.
        [UnityTest]
        public IEnumerator BoxEmitterFillsTheBoxAndDriftsFlat()
        {
            yield return Ready();
            var b = new FxBurst { rate = 1, duration = 3, start = 60, lifeMin = 2, lifeMax = 2, speedMin = 50, speedMax = 100, angle = 90, arc = 0, box = new Vector2(800, 200) };
            var ps = Fx.Emit(FxLayer.Impact, new Vector2(540, 1200), b);
            yield return FxCapture.Frames(12);
            var got = new ParticleSystem.Particle[200]; int n = ps.GetParticles(got); float lo = 999, hi = -999;
            Assert.GreaterOrEqual(n, 50);
            for (int i = 0; i < n; i++)
            {
                lo = Mathf.Min(lo, got[i].position.x); hi = Mathf.Max(hi, got[i].position.x);
                Assert.Less(Mathf.Abs(got[i].position.z), 1f, "a particle flies at the camera");
                Assert.Greater(got[i].totalVelocity.y, 10f, "it should rise");
            }
            Assert.Greater(hi - lo, 400f, "the box is not filled"); Assert.LessOrEqual(hi - lo, 810f);
            Fx.BoxSpeeds(50, 100, 0, 0, out var vlo, out var vhi);
            Assert.AreEqual(50, vlo.x, 0.01f); Assert.AreEqual(100, vhi.x, 0.01f); Assert.AreEqual(0, vhi.y, 0.01f);
            Object.Destroy(ps.gameObject);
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

        // Bug hunt 3, finding 13: under Reduced motion a full-screen flash (Kiln Burst, the next boss, Hex, Stun, team-ups)
        // is left out, the same as an impact frame.
        [UnityTest]
        public IEnumerator ReducedMotionLeavesOutFullScreenFlashes()
        {
            yield return Ready();
            var s = FxStage.I; bool calm = s.feel.reducedMotion;
            try
            {
                s.feel.reducedMotion = true;
                Assert.IsNull(Fx.Flash(Color.white, 0.8f), "a full-screen flash under Reduced motion");
                s.feel.reducedMotion = false;
                yield return new WaitForSecondsRealtime(1.1f);   // the flash cap counts the last second
                Assert.IsNotNull(Fx.Flash(Color.white, 0.8f), "no flash with Reduced motion off");
            }
            finally { s.feel.reducedMotion = calm; }
        }

        // Bug hunt 3, finding 14: the attack bends into the guard the rules named on bossatk, not into the one the view guesses.
        [UnityTest]
        public IEnumerator TheBossAttackBendsWhereTheRulesSay()
        {
            yield return Ready();
            var fx = FxCapture.Game.Director; var g = FxCapture.Game.Game;
            var orrin = g.team[2]; orrin.Passive = "guard"; orrin.Hp = orrin.Max;   // a guard the view would pick
            fx.Boss.Attack("strike", 1, false, false, -1);
            Assert.AreEqual(-1, fx.Boss.View.AtkGuard, "the rules said nobody guards this strike");
            yield return FxCapture.Frames(90);
            fx.Boss.Attack("strike", 1, false, false, 2);
            Assert.AreEqual(2, fx.Boss.View.AtkGuard);
        }

        // Bug hunt 4: Quill's stored gem drops into the square the player tapped, also when that square already holds a gem
        // of its colour (the board then shows no change to find the square by).
        [UnityTest]
        public IEnumerator StashDropsIntoTheTappedSquare()
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 1, 1, 1, 2 });
            yield return FxCapture.Frames(30);
            var g = FxCapture.Game.Game; var h = g.team[4]; var q = Heroes.Logic.Data.Heroes[4][3];
            h.Name = q.Name; h.Pick = 3; h.R = q.R; h.Sp = Heroes.Logic.Data.FormerOf(q.Name).Sp.Clone(); Abil2Kit.RefreshRow();   // Stash, his ability before Reread
            yield return FxShowcase.Fire(4);
            for (int n = 0; n < 900 && !g.stash.HasValue; n++) yield return null;
            Assert.IsTrue(g.stash.HasValue, "nothing was stashed");
            yield return FxCapture.Frames(150);
            var sig = typeof(HeroesFx).Assembly.GetType("Heroes.Presentation.Abilities.StashSig");
            object pocket = sig.GetField("current", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            Assert.IsNotNull(pocket, "no pocket");
            var pt = pocket.GetType();
            int lifted = (int)pt.GetField("cell", NonPublic).GetValue(pocket), c = g.stash.Value, placed = -1;
            for (int n = 0; n < 300 && placed < 0; n++)
            {
                for (int j = 0; j < g.gems.Length && placed < 0; j++) if (j != lifted && g.gems[j] == c && Heroes.Logic.Rules.PlaceStash(g, j)) placed = j;
                if (placed < 0) yield return null;
            }
            Assert.GreaterOrEqual(placed, 0, "no square of the stashed colour to drop on");
            for (int n = 0; n < 10 && (int)pt.GetField("dropCell", NonPublic).GetValue(pocket) < 0; n++) yield return null;
            Assert.AreEqual(placed, (int)pt.GetField("dropCell", NonPublic).GetValue(pocket), "the gem flew to the wrong square (lifted from " + lifted + ")");
        }

        // Bug hunt 4: with Distinct boss endings off, the counter break's BROKEN and the half-health crack no longer play on
        // top of each other: the crack waits as it does with endings on.
        [UnityTest]
        public IEnumerator HalfHealthCrackWaitsForTheBreak()
        {
            var store = SettingsStore.I; bool brk = store.GetBool(HeroesSettings.BossBreak), end = store.GetBool(HeroesSettings.Endings);
            try
            {
                store.SetBool(HeroesSettings.BossBreak, true); store.SetBool(HeroesSettings.Endings, false);
                yield return Ready();
                var fx = FxCapture.Game.Director; var stage = fx.Boss;
                stage.MegaBreak();
                fx.shown.bossHp = fx.shown.bossMax * 0.3;
                typeof(BossStage).GetMethod("HalfBreak", NonPublic).Invoke(stage, null);
                Assert.Less((float)typeof(BossStage).GetField("halfAt", NonPublic).GetValue(stage), 0f, "the crack played over BROKEN");
            }
            finally { store.SetBool(HeroesSettings.BossBreak, brk); store.SetBool(HeroesSettings.Endings, end); }
        }

        // Bug hunt 4: Boss counter dazes the boss (its hits land harder) with the Break meter off, so the Dazed tag and the
        // daze pose show then too.
        [UnityTest]
        public IEnumerator DazeShowsWithTheBreakMeterOff()
        {
            yield return FxCapture.Load(seed: 7, boss: 0, lab: "counter");
            yield return FxCapture.Frames(20);
            var hg = FxCapture.Game; var g = hg.Game;
            Assert.IsFalse(g.lab.@break, "setup: Break meter off");
            g.vuln = 3;
            yield return FxCapture.Frames(5);
            var tag = (RectTransform)typeof(HeroesGame).GetField("plDazedTag", NonPublic).GetValue(hg);
            Assert.IsTrue(tag.gameObject.activeSelf, "the boss is dazed but no Dazed tag shows");
            Assert.AreEqual(1f, hg.Director.Boss.View.DazeGoal, "the boss is dazed but does not look it");
        }

        // Bug hunt 5: Linnea keeps her Full Bloom matches when she falls, so the flowers that count them come back with her.
        [UnityTest]
        public IEnumerator TheGarlandComesBackWithLinnea()
        {
            yield return FxCapture.Load(11, 0, "", team: new[] { 1, 1, 3, 1, 1 }); yield return FxCapture.Frames(10); var hg = FxCapture.Game; var g = hg.Game; var h = g.team[2]; Assert.AreEqual("blossom", h.Sp.Kind);
            h.Blooms = 2; var v = Heroes.Presentation.Abilities.SpringGarland.Grow(hg.Director, h, 2, 0.2f); if (v == null) Assert.Ignore("no garland sheet"); v.Bud(0, 0.05f);
            IEnumerator Until(int n) { for (float t = Time.realtimeSinceStartup + 8; Time.realtimeSinceStartup < t && Heroes.Presentation.Abilities.SpringGarland.Standing != n;) yield return null; Assert.AreEqual(n, Heroes.Presentation.Abilities.SpringGarland.Standing); }
            yield return Until(2); double hp = h.Hp; h.Hp = 0; yield return Until(0); for (float t = Time.realtimeSinceStartup + 3; Time.realtimeSinceStartup < t;) yield return null;
            h.Hp = hp; yield return Until(2); h.Hp = 0; h.Blooms = 0; yield return Until(0); for (float t = Time.realtimeSinceStartup + 5; Time.realtimeSinceStartup < t && v != null;) yield return null; Assert.IsTrue(v == null, "with none left it goes for good");
        }

        // Bug hunt 5: a fuse nobody set off goes out with the fight, and never burns on the next board.
        [UnityTest]
        public IEnumerator AFuseLeftOverGoesOutWithTheFight()
        {
            foreach (bool restart in new[] { false, true })
            {
                yield return FxCapture.Load(11, 0, "heropieces,hpstart", team: new[] { 3, 1, 1, 1, 1 }); yield return FxCapture.Frames(10); var hg = FxCapture.Game; var g = hg.Game;
                if (!FxArt.Usable("flip-bomb")) Assert.Ignore("no bomb sheet");
                g.fuses.Add(12); Assert.IsTrue(Heroes.Presentation.Abilities.ShortFuse.Lay(hg.Director, 12)); yield return FxCapture.Frames(3); Assert.IsTrue(Heroes.Presentation.Abilities.ShortFuse.On(12));
                if (restart)
                {
                    hg.StartWith(new GameOptions { Seed = 9, Team = TeamPick.Picks(1, 1, 1, 1, 1), Mode = "moves", Lab = new Lab(), Contracts = new string[0], Boss = 0, Level = 1, Rank = 0 });
                    Assert.IsFalse(Heroes.Presentation.Abilities.ShortFuse.On(12), "gone before the new board is drawn"); yield return null;
                }
                else { Assert.IsTrue(FightCheats.Apply(g, FightCheat.Win)); yield return FxCapture.Frames(30); Assert.AreEqual(1, g.fuses.Count, "setup: the rules leave it"); }
                Assert.IsFalse(Heroes.Presentation.Abilities.ShortFuse.On(12)); Assert.IsNull(GameObject.Find("Short fuse"));
            }
        }

        // Bug hunt 6: Tamsin's bomb outlived a restart, then fell off the new boss in a puff of smoke.
        [UnityTest]
        public IEnumerator ARestartTakesTheBombAndItsSmoke([Values(false, true)] bool falling)
        {
            yield return FxCapture.Load(11, 0, "", team: new[] { 3, 1, 1, 1, 1 }); yield return FxCapture.Frames(10); var hg = FxCapture.Game;
            int Smoke() => FxStage.I.Layer(FxLayer.BoardFx).GetComponentsInChildren<ParticleSystem>().Length;   // where the bomb puffs; the bosses' own smoke is in other layers
            int before = Smoke(); var bomb = Heroes.Presentation.Abilities.BombProp.Throw(hg.Director, 0, new Vector2(200, 900), 0.05f); if (bomb == null) Assert.Ignore("no bomb sheet"); yield return FxCapture.Frames(20); Assert.IsNotNull(GameObject.Find("Bomb"));
            if (falling) { bomb.Drop(); yield return FxCapture.Frames(3); Assert.Greater(Smoke(), before, "setup: it falls in smoke"); }
            hg.StartWith(new GameOptions { Seed = 9, Team = TeamPick.Picks(3, 1, 1, 1, 1), Mode = "moves", Lab = new Lab(), Contracts = new string[0], Boss = 0, Level = 1, Rank = 0 }); yield return null;
            Assert.IsNull(GameObject.Find("Bomb"), "it is on the new board"); Assert.IsNull(Heroes.Presentation.Abilities.BombProp.Of(0));
            for (int i = 0; i < 150; i++) { yield return null; Assert.LessOrEqual(Smoke(), before, "smoke on the new board, frame " + i); }
        }

        // Bug hunt 6: in a hit-stop the sparks of a plain hit stood still while the boss swung on.
        [UnityTest]
        public IEnumerator AHitStopHoldsTheRecoilOfAPlainHit()
        {
            yield return Ready(1); var v = FxCapture.Game.Director.Boss.View; if (v.Posed && v.Player.Dead) Assert.Ignore("he is down");
            v.PlainHit(5, HeroesFx.Card(1), HeroesFx.BossHome); yield return FxCapture.Frames(3); var held = v.PlainNow; Assert.AreNotEqual(0f, held.rot, "setup: he swings");
            FxClock.HitStop(0.2f); for (int i = 0; i < 9; i++) { yield return null; Assert.IsTrue(FxClock.Stopped); Assert.AreEqual(held, v.PlainNow, "frame " + i); }
            // a second hit in the same stop is a hit of its own, and waits as well
            v.PlainHit(3, HeroesFx.Card(4), HeroesFx.BossHome); while (FxClock.Stopped) yield return null; yield return FxCapture.Frames(4); Assert.AreNotEqual(held, v.PlainNow, "and he swings on after it");
            yield return FxCapture.Frames(135); Assert.AreEqual(default(BossPose), v.PlainNow, "back where he stood");
        }

        sealed class Buzz : IHapticsBackend { public int n; public void Vibrate(int ms, int strength) { n++; } public void Double(int ms, int gapMs, int strength) { n++; } }

        // Bug hunt 6: a Fang whose gem was gone still sounded and buzzed like a blast, and made a plain match hit like a special.
        [UnityTest]
        public IEnumerator AFangThatFindsNothingIsNoBlast()
        {
            yield return Ready(); var fx = FxCapture.Game.Director; var flag = typeof(HeroesFx).GetField("blastThisFrame", NonPublic); int id = (int)Heroes.Presentation.Audio.SoundId.Blast; var asked = Heroes.Presentation.Audio.HeroesAudio.Requested;
            var buzz = new Buzz(); var had = Haptics.Backend; var on = Haptics.Enabled; Haptics.Reset(); Haptics.Backend = buzz; Haptics.Enabled = () => true;
            try
            {
                foreach (var cells in new[] { new List<int>(), new List<int> { 20 } })
                {
                    bool hit = cells.Count > 0; int before = asked[id], buzzed = buzz.n; uint stops = FxClock.StopRequest;
                    fx.Play(new GameEvent("blast").Add("at", 20).Add("kind", 7).Add("k", 1).Add("cells", cells).Add("ks", hit ? new List<int> { 1 } : new List<int>()).Add("fang", true));
                    Assert.AreEqual(hit, (bool)flag.GetValue(fx), "the special-hit reaction"); Assert.AreEqual(hit ? 1 : 0, asked[id] - before, "the blast sound"); Haptics.Flush(); Assert.AreEqual(hit ? 1 : 0, buzz.n - buzzed, "vibration"); yield return FxCapture.Frames(20); Assert.AreEqual(hit, FxClock.StopRequest != stops, "the plain blast with its shake and hit-stop");
                }
            }
            finally { Haptics.Reset(); Haptics.Backend = had; Haptics.Enabled = on; }
        }

        // Bug hunt 4: a restart in the middle of Wren's Banish lets go of the thread and shells the cast was holding.
        [UnityTest]
        public IEnumerator RestartLetsGoOfWhatTheShellsHold()
        {
            yield return Ready();
            var sig = typeof(HeroesFx).Assembly.GetType("Heroes.Presentation.Abilities.ShatterSig");
            bool let = false;
            sig.GetMethod("Hold", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { (System.Action)(() => let = true) });
            FxCapture.Game.Director.ResetFight();
            Assert.IsTrue(let, "the held thread was never let go");
            Assert.AreEqual(0, ((System.Collections.IList)sig.GetField("held", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)).Count);
        }
    }
}
