using System.Collections;
using System.Reflection;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.VFX;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Part 7 track 5 screenshots (review, not pass/fail): the loss drain half way and done, a downed hero's impact frame,
    /// and one ability impact frame so stroke strength can be judged. Run with -testCategory Part7; PNGs go to
    /// _run/fx/ as t5_*. Impact frames last about two frames, so the test polls for the fill object and shoots on the
    /// frame it appears.
    /// </summary>
    [Category("Part7")]
    public class ShowcaseLoss
    {
        static readonly FieldInfo AttackLandField = typeof(HeroesFx).GetField("attackLand", BindingFlags.NonPublic | BindingFlags.Instance);

        static IEnumerator WaitImpactFrame(string name, int maxFrames = 240)
        {
            for (int i = 0; i < maxFrames; i++)
            {
                if (GameObject.Find("if_fill") != null) { FxCapture.Shot(name); yield break; }
                yield return null;
            }
            Debug.LogWarning("[ShowcaseLoss] no impact frame appeared for " + name);
        }

        [UnityTest]
        public IEnumerator LossDrain()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(30);
            FxCapture.Shot("t5_loss_before");
            var g = FxCapture.Game.Game;
            g.won = false; g.over = true;
            // the drain starts on the first frame the beat is idle, then runs 36 frames (600 ms)
            int guard = 0;
            while (!FxStage.I.LossActive && guard++ < 120) yield return null;
            Assert.IsTrue(FxStage.I.LossActive, "loss drain never started");
            yield return FxCapture.Frames(18);
            FxCapture.Shot("t5_loss_mid");
            yield return FxCapture.Frames(30);
            Assert.GreaterOrEqual(FxStage.I.LossAmount, 0.99f);
            FxCapture.Shot("t5_loss_done");
        }

        [UnityTest]
        public IEnumerator DownedHero()
        {
            yield return FxCapture.Load(seed: 5, boss: 0);
            yield return FxCapture.Frames(40);
            var hg = FxCapture.Game; var g = hg.Game; var b = g.boss;
            float t = 0;
            while (!Rules.CanSwap(g) && t < 5) { t += Time.deltaTime; yield return null; }
            g.team[2].Hp = 1;
            b.Kind = "strike"; b.Target = 2; b.Timer = 1; b.Broken = false;
            bool moved = false;
            for (int a = 0; a < 25 && !moved; a++)
            {
                if (a % 5 < 4 && hg.TrySwap(a, a + 1)) moved = true;
                else if (a < 20 && hg.TrySwap(a, a + 5)) moved = true;
            }
            Assert.IsTrue(moved, "no swap");
            yield return WaitImpactFrame("t5_down_impactframe");
            yield return FxCapture.Frames(20);
            FxCapture.Shot("t5_down_after");
        }

        [UnityTest]
        public IEnumerator AbilityImpactFrame()
        {
            yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire");
            yield return FxCapture.Frames(30);
            yield return FxShowcase.Fire(0);
            yield return WaitImpactFrame("t5_impactframe_nuke");
        }
    }
}
