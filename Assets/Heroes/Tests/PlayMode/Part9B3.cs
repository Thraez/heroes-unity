using System.Collections;
using Heroes.Logic;
using Heroes.Presentation.Bosses;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 9 B3 review shots of the Veil Tyrant's attacks (not pass/fail), run with -testCategory Part9; PNGs p9_b3_* go
    /// to _run/fx/. Frames count from the move that fires the attack, at 60 fps. Each shot is a moment the effect is at
    /// full size: the chain in flight, the hook bitten in, the padlock shut with the stolen gem riding the chain back,
    /// the siphon beads and gems on their way up, the painted Void Verdict plate on the card, and the code-drawn mega.
    /// </summary>
    [Category("Part9")]
    public class Part9B3
    {
        static bool TryAnySwap(Heroes.Presentation.HeroesGame hg)
        {
            for (int a = 0; a < 25; a++)
            {
                if (a % 5 < 4 && hg.TrySwap(a, a + 1)) return true;
                if (a < 20 && hg.TrySwap(a, a + 5)) return true;
            }
            return false;
        }

        /// <summary>Plans <paramref name="kind"/> on <paramref name="slot"/> for after the next move, half fills every bar so
        /// the stolen gems have something to take, moves, and shoots the listed frames.</summary>
        static IEnumerator Attack(string kind, int slot, params (int frame, string name)[] shots)
        {
            var hg = FxCapture.Game; var g = hg.Game; var b = g.boss;
            float t = 0;
            while (!Rules.CanSwap(g) && t < 5) { t += Time.deltaTime; yield return null; }
            if (kind == "mega" && b.MegaNeed <= 0) b.MegaNeed = 100;
            b.Kind = kind; b.Target = slot; b.Timer = 1; b.Broken = false; b.Mdmg = 0;
            foreach (var h in g.team) if (h.Hp > 0 && !h.Queued) h.Charge = h.Need * 0.5;
            yield return FxCapture.Frames(6);
            int n0 = b.N;
            Assert.IsTrue(TryAnySwap(hg), "no swap");
            t = 0;
            while (b.N == n0 && t < 6) { t += Time.deltaTime; yield return null; }
            int frame = 0;
            foreach (var s in shots)
            {
                while (frame < s.frame) { yield return null; frame++; }
                FxCapture.Shot("p9_b3_" + s.name);
            }
            yield return FxCapture.Frames(70);
        }

        [UnityTest]
        public IEnumerator Painted()
        {
            yield return FxCapture.Load(seed: 5, boss: 2);
            Assert.IsTrue(FxCapture.Game.Director.Boss.View is VeilTyrant v && v.Painted, "painted Veil Tyrant not loaded");
            yield return FxCapture.Frames(40);
            // strike: chain in flight (0.28 s), then hook bitten in just after the 2 frame impact frame (0.40 s)
            yield return Attack("strike", 1, (17, "strike_travel"), (24, "strike_bite"));
            // silence: padlock shut, loops tight, the white SILENCED word above the card, the hero's gem lifted clear of it and
            // of the damage number on the plum chain (0.83 s; the chain and padlock hold to about 0.9 s)
            yield return Attack("silence", 3, (50, "silence_seal"));
            // drain: 40 px hero-coloured beads and gems halfway up the hero-coloured threads, the stage's gold bolts dimmed,
            // bars flashing, -40% on every charge bar (0.45 s)
            yield return Attack("drain", -1, (27, "drain_siphon"));
            // mega: the painted plate on the card after the impact frames, padlock popping, coins, no white ring or white
            // beam on the card, 'bar -N' held back until after the padlock (0.6 s)
            yield return Attack("mega", 2, (36, "mega_plate"));
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator CodeFallbackMega()
        {
            VeilTyrant.UseArt = false;
            try
            {
                yield return FxCapture.Load(seed: 5, boss: 2);
                Assert.IsFalse(((VeilTyrant)FxCapture.Game.Director.Boss.View).Painted, "UseArt off still painted");
                yield return FxCapture.Frames(40);
                FxCapture.Shot("part7_veil_idle_code");
                // the heavy code chain on the card after the impact frames (0.6 s)
                yield return Attack("mega", 0, (36, "mega_code"));
            }
            finally { VeilTyrant.UseArt = true; }
            Assert.Pass();
        }
    }
}
