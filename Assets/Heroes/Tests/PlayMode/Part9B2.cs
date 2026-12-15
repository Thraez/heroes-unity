using System.Collections;
using System.Collections.Generic;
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
    /// code-built fallback body (one idle shot), so a missing painted part fails it through the error log.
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

        /// <summary><paramref name="n"/> cells with no ice, the preferred ones first, then any other free cell.</summary>
        static List<int> FreeCells(Game g, int n, params int[] prefer)
        {
            var list = new List<int>();
            foreach (int j in prefer) if (list.Count < n && j < g.ice.Length && g.ice[j] == 0) list.Add(j);
            for (int j = 0; j < g.ice.Length && list.Count < n; j++) if (g.ice[j] == 0 && !list.Contains(j)) list.Add(j);
            return list;
        }

        /// <summary>Plans <paramref name="kind"/> on <paramref name="slot"/> for after the next move, makes a move, and takes each
        /// shot at its seconds after the attack starts. <paramref name="lockShot"/> names a shot taken while the marker is
        /// locked, before the move, when the gather glow on the attack's landmark has built up.</summary>
        static IEnumerator Attack(string kind, int slot, float[] at, string[] names, string lockShot = null)
        {
            var hg = FxCapture.Game; var g = hg.Game; var b = g.boss;
            float w = 0;
            while ((!Rules.CanSwap(g) || BossStage.InFlight != null) && w < 6) { w += Time.deltaTime; yield return null; }
            b.Kind = kind; b.Target = Living(g, slot); b.Timer = 1; b.Broken = false;
            // a mega that the move's own match could break would fizzle instead of firing
            if (kind == "mega") { b.MegaNeed = 1000000; b.Mdmg = 0; }
            // setting Kind by hand skips the planning step that picks the frost cells, so pick four free ones here; without
            // them RimeWarden.WatchFrostPlan has nothing to outline and the lock shot cannot show the warning
            if (kind == "frost") b.Frost = FreeCells(g, 4, 2, 8, 17, 19);
            yield return FxCapture.Frames(30);   // the lock glow on the landmark builds up
            if (lockShot != null) FxCapture.Shot(lockShot);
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

        // strike: first the lock (the cyan glow and motes on the sword hilt while the marker is locked), then the lance three
        // quarters down its flight (wind 0.18 + 0.75 of travel 0.16 = 0.30). On card 4 the lance hangs near play (690, 2006)
        // and stops near (908, 730), so its centre is at y 2006 - 0.75 x 1276 = about 1050: tip near 820, tail near 1280 and
        // the four puffs up to about 1530, the whole trail over the board (play y 600 to 1640) with the cyan halo around it
        [UnityTest]
        public IEnumerator Strike()
        {
            yield return Fresh();
            yield return Attack("strike", 4, new[] { 0.30f }, new[] { "p9_b2_strike_travel" }, "p9_b2_strike_lock");
            Assert.Pass();
        }

        // frost: the lock (the cast ring must stay clear of the HUD), then the cold burst on the hands and the frost front falling over the board toward the row; then, on the first
        // cell whose new ice shows, the crystals halfway through their 0.3 s growth
        [UnityTest]
        public IEnumerator Frost()
        {
            yield return Fresh();
            var hg = FxCapture.Game; var g = hg.Game;
            var had = new bool[25];
            for (int j = 0; j < 25 && j < g.ice.Length; j++) had[j] = g.ice[j] > 0 && hg.Director.IceShown(j);
            yield return Attack("frost", 2, new[] { 0.25f }, new[] { "p9_b2_frost_front" }, "p9_b2_frost_lock");
            int found = -1; float w = 0;
            while (found < 0 && w < 4)
            {
                for (int j = 0; j < 25 && j < g.ice.Length && found < 0; j++)
                    if (!had[j] && g.ice[j] > 0 && hg.Director.IceShown(j)) found = j;
                if (found >= 0) break;
                w += Time.deltaTime; yield return null;
            }
            if (found < 0) Debug.LogWarning("Part9B2.Frost: no new ice showed within 4 s; the growth shot is taken anyway");
            float t0 = HeroesFx.Now;
            while (HeroesFx.Now - t0 < 0.15f) yield return null;
            FxCapture.Shot("p9_b2_ice_grow");
            Assert.Pass();
        }

        // slash: first the thin blade streak halfway down the column (it runs 0.20 to 0.26 and is gone by 0.32), then after the
        // impact frame and the H3 hit-stop (land 0.26 + 0.09): the cut on the card with spikes and the capped cyan impact glow
        [UnityTest]
        public IEnumerator Slash()
        {
            yield return Fresh();
            yield return Attack("slash", 3, new[] { 0.235f, 0.38f }, new[] { "p9_b2_slash_streak", "p9_b2_slash_cut" });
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
                FxCapture.Shot("paintedrime_idle_code");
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
