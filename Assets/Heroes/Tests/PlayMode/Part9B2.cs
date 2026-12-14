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
    /// Part 9 track B2 review shots: the Rime Warden's attacks in four steps (wind-up on the figure, a travelling body of ice,
    /// an impact sized by weight, frost that lingers). Each attack gets a fresh fight on the painted figure, a planned attack
    /// on a fixed card, one move, and shots timed from the moment the attack starts (BossStage.InFlight turns on), never on
    /// the impact frame itself. Run with -testCategory Part9; PNGs p9_b2_* go to _run/fx/. A last test plays all five on the
    /// code-built fallback body with no shots, so a missing painted part fails it through the error log.
    /// </summary>
    [Category("Part9")]
    public class Part9B2
    {
        const int RimeBoss = 1;

        static bool TrySwap(HeroesGame hg)
        {
            for (int a = 0; a < 25; a++)
            {
                if (a % 5 < 4 && hg.TrySwap(a, a + 1)) return true;
                if (a < 20 && hg.TrySwap(a, a + 5)) return true;
            }
            return false;
        }

        static int Living(Game g, int want)
        {
            if (want >= 0 && want < g.team.Length && g.team[want].Hp > 0) return want;
            for (int s = 0; s < g.team.Length; s++) if (g.team[s].Hp > 0) return s;
            return 0;
        }

        /// <summary>Plans <paramref name="kind"/> on <paramref name="slot"/> for after the next move, makes a move, and takes each
        /// shot at its seconds after the attack starts.</summary>
        static IEnumerator Attack(string kind, int slot, float[] at, string[] names)
        {
            var hg = FxCapture.Game; var g = hg.Game; var b = g.boss;
            float w = 0;
            while ((!Rules.CanSwap(g) || BossStage.InFlight != null) && w < 6) { w += Time.deltaTime; yield return null; }
            b.Kind = kind; b.Target = Living(g, slot); b.Timer = 1; b.Broken = false;
            // a mega that the move's own match could break would fizzle instead of firing
            if (kind == "mega") { b.MegaNeed = 1000000; b.Mdmg = 0; }
            yield return FxCapture.Frames(30);   // the lock glow on the landmark builds up
            Assert.IsTrue(TrySwap(hg), "no swap");
            w = 0;
            while (BossStage.InFlight == null && w < 6) { w += Time.deltaTime; yield return null; }
            Assert.IsNotNull(BossStage.InFlight, kind + " never started");
            float t0 = HeroesFx.Now;
            for (int i = 0; i < at.Length; i++)
            {
                while (HeroesFx.Now - t0 < at[i]) yield return null;
                if (names != null) FxCapture.Shot(names[i]);
            }
        }

        static IEnumerator Fresh()
        {
            yield return FxCapture.Load(seed: 5, boss: RimeBoss);
            var v = FxCapture.Game.Director.Boss.View as RimeWarden;
            Assert.IsNotNull(v, "boss 1 is not the Rime Warden");
            yield return FxCapture.Frames(40);
        }

        // strike: the lance halfway down its flight, the halo and frost puffs behind it, the crown still lit
        [UnityTest]
        public IEnumerator Strike()
        {
            yield return Fresh();
            yield return Attack("strike", 4, new[] { 0.27f }, new[] { "p9_b2_strike_travel" });
            Assert.Pass();
        }

        // frost: the cold burst on the hands and the frost front falling over the board toward the row
        [UnityTest]
        public IEnumerator Frost()
        {
            yield return Fresh();
            yield return Attack("frost", 2, new[] { 0.25f }, new[] { "p9_b2_frost_front" });
            Assert.Pass();
        }

        // slash: after the impact frame and the H3 hit-stop (land 0.26 + 0.09): the cut on the card with spikes, the column smear fading, the glaze
        [UnityTest]
        public IEnumerator Slash()
        {
            yield return Fresh();
            yield return Attack("slash", 3, new[] { 0.38f }, new[] { "p9_b2_slash_cut" });
            Assert.Pass();
        }

        // sweep: the sleet wall between card 1 and card 2, spikes and frost on the cards it has passed
        [UnityTest]
        public IEnumerator Sweep()
        {
            yield return Fresh();
            yield return Attack("sweep", 0, new[] { 0.46f }, new[] { "p9_b2_sweep_wall" });
            Assert.Pass();
        }

        // Whiteout: the wind-up (blizzard plate sliding in, the giant lance formed beside the helm, the figure veiled in frost);
        // then the hit after the impact frames and the H4 hit-stop (land 0.5 + 0.12): spikes, rings, the fading plate, the wake
        [UnityTest]
        public IEnumerator Whiteout()
        {
            yield return Fresh();
            yield return Attack("mega", 3, new[] { 0.3f, 0.68f }, new[] { "p9_b2_whiteout_windup", "p9_b2_whiteout_hit" });
            Assert.Pass();
        }

        // the code-built body plays all five without the painted art; any exception or error log fails the test
        [UnityTest]
        public IEnumerator FallbackPlaysAll()
        {
            RimeWarden.UseArt = false;
            try
            {
                yield return FxCapture.Load(seed: 5, boss: RimeBoss);
                var v = FxCapture.Game.Director.Boss.View as RimeWarden;
                Assert.IsNotNull(v, "boss 1 is not the Rime Warden");
                Assert.IsFalse(v.Painted, "UseArt off still painted");
                yield return FxCapture.Frames(30);
                foreach (var kind in new[] { "strike", "frost", "slash", "sweep", "mega" })
                {
                    yield return Attack(kind, 2, new[] { 1.2f }, null);
                    if (FxCapture.Game.Game.over) break;
                }
            }
            finally { RimeWarden.UseArt = true; }
            Assert.Pass();
        }
    }
}
