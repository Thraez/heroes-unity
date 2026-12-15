using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.Presentation.Bosses;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 9 track B1 for review (not pass/fail): the Hollow Colossus attacks in four steps and the shared telegraph.
    /// Shots go to _run/fx/ as p9_b1_*:
    /// strike_watch (two moves out: the dim marker at the top of its 1.6 Hz pulse with the faint card wash, so the ramp
    /// from watch to lock can be judged), strike_lock (the marker locks on Thorne with Orrin beside him: shoulder burst and gather, card wash, bracket ping,
    /// bead on the aim line, the guard chip inside Thorne's card), strike_travel (the fist on its bark arm coming down
    /// Thorne's column), strike_after (the hit landed on Thorne, the bracketed card: fist, crack star, ring and dust centred
    /// on x 540, the arm pulling back; the guard is taken off before the strike so the fist does not bend into the next
    /// card, part 9 fix round 2), slash_travel, slash_after and slash_column (the slash on Mirel, three claws raking down her and on down her column, then the column frozen), sweep_first,
    /// sweep_travel, sweep_mid and sweep_last (the fist on its short forearm reaching heroes 0, 1, 2 and 4 of the row), mega_lock_hex (Hollow Crush locked and charged, ring cracks, motes, the
    /// boss hexed and just hit: cracked glass and flash), mega_travel (the giant fist on a thick arm just before it lands).
    /// The slash and the sweep are fired by a real move, so the hurt numbers, each hero's push and the slash's frozen column
    /// show. The other attacks are played straight through BossStage.Attack so the shots are timed from its return value and do not
    /// depend on which hero the Colossus's damage history would pick.
    /// </summary>
    [Category("Part9")]
    public class Part9B1
    {
        static HeroesFx Dir => FxCapture.Game.Director;

        static IEnumerator Plan(string kind, int slot, int timer)
        {
            var g = FxCapture.Game.Game; var b = g.boss;
            float t = 0;
            while (!Rules.CanSwap(g) && t < 5) { t += Time.deltaTime; yield return null; }
            b.Kind = kind; b.Target = slot; b.Timer = timer; b.Broken = false;
        }

        /// <summary>Orrin's guard passive on slot 3, so strikes on slots 2 and 4 bend into him. Returns the passive it replaced.</summary>
        static string MakeGuard(int slot)
        {
            var h = FxCapture.Game.Game.team[slot];
            string was = h.Passive;
            h.Passive = "guard"; h.Hp = h.Max;
            Assert.AreEqual("guard", FxCapture.Game.Game.team[slot].Passive);
            return was;
        }

        /// <summary>Plays an attack through the boss stage and shoots at the given seconds from its landing (negative is
        /// before it). Never exactly at the landing: that frame is the full-screen impact frame.</summary>
        static IEnumerator Fire(string kind, int target, bool sweep, bool mega, (string name, float fromLand)[] shots)
        {
            float t0 = HeroesFx.Now;
            float land = Dir.Boss.Attack(kind, target, sweep, mega);
            foreach (var s in shots)
            {
                int guard = 0;
                while (HeroesFx.Now < t0 + land + s.fromLand && guard++ < 600) yield return null;
                FxCapture.Shot("p9_b1_" + s.name);
            }
        }

        /// <summary>Makes a move that fires the planned attack and shoots at the given seconds after the attack starts.</summary>
        static IEnumerator FireByMove((string name, float at)[] shots)
        {
            var hg = FxCapture.Game; bool moved = false;
            for (int a = 0; a < 25 && !moved; a++) moved = (a % 5 < 4 && hg.TrySwap(a, a + 1)) || (a < 20 && hg.TrySwap(a, a + 5));
            Assert.IsTrue(moved, "no swap");
            float w = 0;
            while (BossStage.InFlight == null && w < 6) { w += Time.deltaTime; yield return null; }
            Assert.IsNotNull(BossStage.InFlight, "the attack never started");
            float t0 = HeroesFx.Now;
            foreach (var s in shots)
            {
                int guard = 0;
                while (HeroesFx.Now < t0 + s.at && guard++ < 600) yield return null;
                FxCapture.Shot("p9_b1_" + s.name);
            }
        }

        [UnityTest]
        public IEnumerator Strike()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            Assert.IsNotNull(Dir.Boss.View as Colossus, "boss 0 is not the Colossus");
            string sideWas = MakeGuard(3);
            yield return Plan("strike", 2, 2);
            yield return FxCapture.Frames(40);
            // two moves out: wait for the peak of the watch pulse (the marker and the wash both peak when the sine is 1)
            float hz = Tuning<BossStageTuning>.I.watchPulseNear; int wait = 0;
            while (Mathf.Sin(HeroesFx.Now * Mathf.PI * 2 * hz) < 0.95f && wait++ < 90) yield return null;
            FxCapture.Shot("p9_b1_strike_watch");
            // the countdown drops to the last move: Lock, the shoulder burst and the guard chip
            yield return Plan("strike", 2, 1);
            yield return FxCapture.Frames(9);
            FxCapture.Shot("p9_b1_strike_lock");
            // the guard steps off before the strike, so the fist, crack star and ring land on Thorne, the bracketed card (the
            // stage re-reads the guard every locked frame, so 30 frames clear its prediction)
            FxCapture.Game.Game.team[3].Passive = sideWas;
            yield return FxCapture.Frames(30);
            yield return Fire("strike", 2, false, false, new[] { ("strike_travel", -0.05f), ("strike_after", 0.14f) });
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Slash()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(30);
            yield return Plan("slash", 1, 1);
            yield return FxCapture.Frames(40);
            // lands at 0.34: the claws halfway down the hero, then the marks run on down the column, and the column after it
            yield return FireByMove(new[] { ("slash_travel", 0.29f), ("slash_after", 0.48f), ("slash_column", 0.9f) });
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Sweep()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(30);
            yield return Plan("sweep", 2, 1);
            yield return FxCapture.Frames(40);
            yield return FireByMove(new[] { ("sweep_first", 0.40f), ("sweep_travel", 0.48f), ("sweep_mid", 0.56f), ("sweep_last", 0.73f) });
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Mega()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(30);
            var g = FxCapture.Game.Game; var b = g.boss;
            if (b.MegaNeed <= 0) b.MegaNeed = 100;
            yield return Plan("mega", 0, 3); b.Mdmg = b.MegaNeed * 0.2;
            yield return FxCapture.Frames(50);
            yield return Plan("mega", 0, 1); b.Mdmg = b.MegaNeed * 0.55;
            yield return FxCapture.Frames(50);
            // hexed and hit: the cracked glass steadies on the body and flares with the hit, the boss flashes white
            g.hex = 3;
            Dir.Boss.View.Hit(120, true, 4);
            yield return FxCapture.Frames(12);
            FxCapture.Shot("p9_b1_mega_lock_hex");
            g.hex = 0;
            yield return FxCapture.Frames(20);
            yield return Fire("mega", 0, false, true, new[] { ("mega_travel", -0.03f) });
            Assert.Pass();
        }
    }
}
