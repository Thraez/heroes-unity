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
    /// Part 9 track B4 review shots of the painted Cinder Swarm (not pass/fail): each attack at the frames where its
    /// steps are at full size. Frames are counted from the frame the attack's beat starts (BossStage.InFlight turns on),
    /// at a fixed 60 fps. Run with -testCategory Part9; PNGs p9_b4_* go to _run/fx/.
    ///   strike_windup  locked strike: the moths bunched into a hot knot under the hive core, pointing at Sola's card
    ///   strike_travel  frame 13: three burning moth streams 120 px apart, at about 77, 37 and 10 percent of their paths
    ///                  (they leave at frames 5.4, 8.4 and 11.4 and take 9 frames; at frame 12 the third had barely left).
    ///                  Each stream is a lead and 15 followers trailing it by at most 6 frames, so at frame 13 about 16,
    ///                  12 and 4 moths are in the air; frame 14 would be fuller but sits 0.4 frames before first contact
    ///   strike_impact  frame 22: the flare on the card's top third, star, shards and moth bits, burn glow and cinders
    ///   sweep_first, _band, _mid, _last  frames 24, 29, 34 and 44: the flame front reaching heroes 0, 1, 2 and 4 (it is on
    ///                  hero s at 0.38 + 0.08 s), the moth band round it, swept heroes smouldering
    ///   wild_vortex    frame 14: first wind-up beat, the -fx plate gathering, an ember rim on every hero it will hit
    ///   wild_sun       frame 30: second beat, the plate crushed toward the sun, the rims at full
    ///   wild_wall      frame 53: the painted ember-wall risen from the ledge over heroes 0 to 2, rising on 3. The hit front
    ///                  reaches a new card every 2.7 frames and HeroesFx flashes each hit card white for 2 frames, so some
    ///                  card is always mid flash while the wall crosses the row; that flash is shared, not this view's.
    /// </summary>
    [Category("Part9")]
    public class Part9B4
    {
        static HeroesGame Hg => FxCapture.Game;
        static BossState Boss => FxCapture.Game.Game.boss;

        /// <summary>Waits until a move is allowed and no boss beat is showing.</summary>
        static IEnumerator Ready()
        {
            var g = Hg.Game; float t = 0;
            while ((!Rules.CanSwap(g) || BossStage.InFlight != null) && t < 6) { t += Time.deltaTime; yield return null; }
        }

        static IEnumerator Plan(string kind, int slot, int timer)
        {
            yield return Ready();
            var b = Boss; b.Kind = kind; b.Target = slot; b.Timer = timer; b.Broken = false;
        }

        static bool TryAnySwap()
        {
            for (int a = 0; a < 25; a++)
            {
                if (a % 5 < 4 && Hg.TrySwap(a, a + 1)) return true;
                if (a < 20 && Hg.TrySwap(a, a + 5)) return true;
            }
            return false;
        }

        /// <summary>Makes a move and returns on the frame the planned attack's beat starts.</summary>
        static IEnumerator Fire()
        {
            Assert.IsTrue(TryAnySwap(), "no swap");
            float t = 0;
            while (BossStage.InFlight == null && t < 6) { t += Time.deltaTime; yield return null; }
            Assert.IsNotNull(BossStage.InFlight, "the attack never started");
        }

        static IEnumerator Load()
        {
            yield return FxCapture.Load(seed: 5, boss: 3);
            var v = Hg.Director.Boss.View as CinderSwarm;
            Assert.IsNotNull(v, "boss 3 is not the Cinder Swarm");
            Assert.IsTrue(v.Painted, "painted art not found in HeroArtLibrary");
            yield return FxCapture.Frames(40);
        }

        /// <summary>Shots at the given frames after the beat starts; names[i] goes with frames[i].</summary>
        static IEnumerator ShotsAt(int[] frames, string[] names)
        {
            int f = 0;
            for (int i = 0; i < frames.Length; i++)
            {
                while (f < frames[i]) { yield return null; f++; }
                FxCapture.Shot("p9_b4_" + names[i]);
            }
        }

        [UnityTest]
        public IEnumerator Strike()
        {
            yield return Load();
            yield return Plan("strike", 3, 1);
            yield return FxCapture.Frames(45);
            FxCapture.Shot("p9_b4_strike_windup");
            yield return Fire();
            yield return ShotsAt(new[] { 13, 22 }, new[] { "strike_travel", "strike_impact" });
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Sweep()
        {
            yield return Load();
            yield return Plan("sweep", -1, 1);
            yield return FxCapture.Frames(30);
            yield return Fire();
            yield return ShotsAt(new[] { 24, 29, 34, 44 }, new[] { "sweep_first", "sweep_band", "sweep_mid", "sweep_last" });
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator Wildfire()
        {
            yield return Load();
            var b = Boss;
            // a long charge first so the 0.6 s cutin band is over before the release
            yield return Plan("mega", 2, 3);
            b.MegaNeed = 100000; b.Mdmg = 0;
            yield return FxCapture.Frames(60);
            yield return Plan("mega", 2, 1);
            b.MegaNeed = 100000; b.Mdmg = 0;
            yield return FxCapture.Frames(20);
            yield return Fire();
            yield return ShotsAt(new[] { 14, 30, 53 }, new[] { "wild_vortex", "wild_sun", "wild_wall" });
            Assert.Pass();
        }
    }
}
