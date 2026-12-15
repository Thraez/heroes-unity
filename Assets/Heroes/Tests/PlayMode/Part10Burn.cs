using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.Presentation.Abilities;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 10 review shots: Pyra Flint's Kindle (burn) payoff on the Colossus. Pyra has no painted plates, so every shot
    /// shows the code-drawn fire alone. Run with -testCategory Part10; PNGs p10_burn_* go to _run/fx/. FxCapture runs at
    /// 60 fps and starts in Fast effects (the 1.2 s cutscene).
    /// p10_burn_strike (Fast): her flint gauntlet over her card just after the strike, the cone of sparks flying at the boss.
    /// p10_burn_ember (Fast): the coal in flight between the board top and the boss (about y 1600 up, 800 on screen), its spark trail behind it.
    /// p10_burn_catch (Fast): the coal caught on the boss's chest, the small fan of flame tongues at full height, the dark disc under the number.
    /// p10_burn_blaze (Fast): after the cutscene, four big tongues and two licks burning on the boss body, clear of 'Boss burning'.
    /// p10_burn_tick (Fast): a burn tick after a move: every flame flared to 1.4x, one tongue going out, the tick number at the boss's left.
    /// p10_burn_full_catch: the catch on the full cutscene (Fast effects off), the same moment after the hit.
    /// </summary>
    [Category("Part10")]
    public class Part10Burn
    {
        const int Slot = 0, Pick = 0;   // Ember column, pick 0 is Pyra Flint

        static CutsceneDirector Cine => FxCapture.Game.Director.Cine;

        [TearDown] public void BackToSetting() { CutsceneDirector.FastOverride = null; }

        static IEnumerator Setup(bool fast)
        {
            var team = new[] { 1, 1, 1, 1, 1 }; team[Slot] = Pick;
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: team);
            if (!fast) CutsceneDirector.FastOverride = false;
            var g = FxCapture.Game.Game;
            { var old = AbilitySets.OldOf(g.team[Slot].Name); g.team[Slot].Sp = old.sp.Clone(); g.team[Slot].Need = old.need; }   // Pyra stokes by default since the ramp round; Kindle stays playable
            Assert.AreEqual("burn", g.team[Slot].Sp.Kind, "Pyra is not in slot " + Slot);
            g.boss.Timer = 40;   // no boss attack over the shots
            yield return FxCapture.Frames(30);
        }

        static IEnumerator At(float t, string name)
        {
            int n = 0;
            while ((Cine.Shot == null || Cine.Shot.t < t) && n < 600) { n++; yield return null; }
            Assert.IsNotNull(Cine.Shot, "the cutscene ended before " + name);
            FxCapture.Shot(name);
        }

        static IEnumerator UntilImpact()
        {
            int n = 0;
            while ((Cine.Shot == null || !Cine.Shot.impacted) && n < 600) { n++; yield return null; }
            Assert.IsNotNull(Cine.Shot, "the burn shot never reached its impact");
        }

        static int MaxLeft(Game g) { int m = 0; foreach (var b in g.burns) if (b.Left > m) m = b.Left; return m; }

        static bool TryAnySwap(HeroesGame hg)
        {
            for (int a = 0; a < 25; a++)
            {
                if (a % 5 < 4 && hg.TrySwap(a, a + 1)) return true;
                if (a < 20 && hg.TrySwap(a, a + 5)) return true;
            }
            return false;
        }

        [UnityTest]
        public IEnumerator Kindle()
        {
            yield return Setup(true);
            var hg = FxCapture.Game; var g = hg.Game;
            yield return FxShowcase.Fire(Slot);
            // the gauntlet rises 0.47 to 0.62 and strikes at the release; at 0.72 it is still up (it fades from 0.74)
            // and the sparks are 0.1 s out, 60 to 110 px along their cone
            yield return At(0.72f, "p10_burn_strike");
            // the coal flies 0.62 to 0.89 from the knuckles (y about 660) to the chest (y 1980); at 0.82 it is 74% of the
            // way in time, near y 1600 (about 800 on screen), between the board top and the boss
            yield return At(0.82f, "p10_burn_ember");
            yield return UntilImpact();
            // 2 frames of impact frame and a 2-step hit-stop, then the tongues leap in 0.07 s and hold to 0.28 s
            yield return FxCapture.Frames(10);
            FxCapture.Shot("p10_burn_catch");

            // after the cutscene: the lasting flames, one big tongue per move left
            int n = 0;
            while ((g.cine != null || Cine.Shot != null || !Rules.CanSwap(g)) && n++ < 900) yield return null;
            yield return FxCapture.Frames(30);
            Assert.IsTrue(BurnSig.Burning, "the lasting flames should be on the boss after the cutscene");
            Assert.AreEqual(4, MaxLeft(g), "the burn should have 4 moves left before any move");
            Assert.AreEqual(4, BurnSig.Tongues, "one big tongue per move left");
            FxCapture.Shot("p10_burn_blaze");

            // one move: the burn ticks, every flame flares and one tongue goes out
            g.boss.Timer = 40;
            Assert.IsTrue(TryAnySwap(hg), "no swap");
            n = 0;
            while (MaxLeft(g) >= 4 && n++ < 900) yield return null;
            Assert.AreEqual(3, MaxLeft(g), "the burn should tick once after one move");
            // the flare rises in 0.04 s and holds 0.16 s (effect clock); 10 frames lands in the hold, and the tick
            // number has popped at the boss's left and settled from 1.3x
            yield return FxCapture.Frames(10);
            FxCapture.Shot("p10_burn_tick");
            Assert.AreEqual(3, BurnSig.Tongues, "a tongue should go out on the tick");
            yield return FxCapture.Frames(60);
            Assert.Pass();
        }

        [UnityTest]
        public IEnumerator KindleFull()
        {
            yield return Setup(false);
            yield return FxShowcase.Fire(Slot);
            yield return UntilImpact();
            yield return FxCapture.Frames(10);
            FxCapture.Shot("p10_burn_full_catch");
            yield return FxCapture.Frames(90);
            Assert.Pass();
        }
    }
}
