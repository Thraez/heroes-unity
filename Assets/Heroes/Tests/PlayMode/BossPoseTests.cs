using System;
using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// The painted poses of the four bosses in a fight: coiled one move before it acts, the strike on the hit, a flinch, the fall
    /// and a change of boss. Pictures go to _run/fx/bosspose_*.png. Run with -testPlatform PlayMode -testCategory Poses.
    /// </summary>
    [Category("Poses")]
    public class BossPoseTests
    {
        static HeroesGame Hg => FxCapture.Game;
        static Game G => Hg.Game;
        static BossStage Stage => Hg.Director.Boss;
        static readonly string[] Names = { "colossus", "rime", "veil", "cinder" };

        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; }

        static IEnumerator Load(int boss)
        {
            yield return FxCapture.Load(seed: 5, boss: boss, lab: "tapfire", team: new[] { 1, 1, 1, 1, 1 });
            CutsceneDirector.FastOverride = false;
            yield return FxCapture.Frames(30);
            Assert.IsTrue(Stage.View.Posed, Names[boss] + " has no poses");
        }

        static IEnumerator Until(Func<bool> done, string what, int frames = 600)
        {
            for (int i = 0; i < frames && !done(); i++) yield return null;
            Assert.IsTrue(done(), "never came: " + what);
        }

        static void Plan(string kind, int timer) { var b = G.boss; b.Kind = kind; b.Target = -1; b.Timer = timer; b.Broken = false; b.Mdmg = kind == "mega" ? -1e9 : 0; }

        static IEnumerator Attack(int boss, string kind, BossPoseId want)
        {
            yield return Until(() => Rules.CanSwap(G) && BossStage.InFlight == null, "a free board");
            Plan(kind, 3); yield return FxCapture.Frames(40); Assert.AreEqual(BossPoseId.Base, Stage.PoseNow, "two moves away it stands at ease");
            Plan(kind, 1); yield return FxCapture.Frames(30); Assert.AreEqual(BossPoseId.Windup, Stage.PoseNow, "one move before it is coiled");
            FxCapture.Shot("bosspose_" + Names[boss] + "_windup");
            Assert.IsTrue(FxShowcase.TryAnySwap(Hg), "no swap");
            yield return Until(() => BossStage.InFlightKind == kind, "the " + kind);
            yield return Until(() => Stage.PoseNow != BossPoseId.Windup && Stage.PoseNow != BossPoseId.Hurt, "the blow", 90); Assert.AreEqual(want, Stage.PoseNow);
            yield return FxCapture.Frames(3); Assert.AreEqual(want, Stage.PoseNow, "held through the hit"); FxCapture.Shot("bosspose_" + Names[boss] + "_" + kind);
            yield return Until(() => Stage.PoseNow != want, "the end of the blow", 180);
            Assert.AreNotEqual(BossPoseId.Fallen, Stage.PoseNow);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ItCoilsAndStrikes([Values(0, 1, 2, 3)] int boss) { yield return Load(boss); yield return Attack(boss, "strike", BossPoseId.Strike); }

        [UnityTest, Timeout(600000)] public IEnumerator TheColossusSweepsInRage() { yield return Load(0); yield return Attack(0, "sweep", BossPoseId.Rage); }
        [UnityTest, Timeout(600000)] public IEnumerator TheWardenFreezesInRage() { yield return Load(1); yield return Attack(1, "frost", BossPoseId.Rage); }
        [UnityTest, Timeout(600000)] public IEnumerator TheTyrantDrainsInRage() { yield return Load(2); yield return Attack(2, "drain", BossPoseId.Rage); }
        [UnityTest, Timeout(600000)] public IEnumerator TheSwarmSweepsInRage() { yield return Load(3); yield return Attack(3, "sweep", BossPoseId.Rage); }

        [UnityTest, Timeout(600000)]
        public IEnumerator ItFlinchesAndFalls([Values(0, 1, 2, 3)] int boss)
        {
            yield return Load(boss); Plan("strike", 1); yield return FxCapture.Frames(40);
            Stage.Flinch(); yield return FxCapture.Frames(3); Assert.AreEqual(BossPoseId.Hurt, Stage.PoseNow); FxCapture.Shot("bosspose_" + Names[boss] + "_hurt");
            Stage.Flinch(); yield return FxCapture.Frames(20); Assert.AreEqual(BossPoseId.Windup, Stage.PoseNow, "the warning comes back");
            Stage.Die(); yield return FxCapture.Frames(30); Assert.AreEqual(BossPoseId.Fallen, Stage.PoseNow); FxCapture.Shot("bosspose_" + Names[boss] + "_fallen");
            Stage.Flinch(); yield return FxCapture.Frames(120); Assert.AreEqual(BossPoseId.Fallen, Stage.PoseNow, "it stays down");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator OnlyALongChainMakesItFlinch([Values(3, 4)] int links)
        {
            yield return Load(0); yield return Until(() => Rules.CanSwap(G), "a free board"); G.boss.Timer = 5; bool hurt = false;
            Hg.Director.Numbers.Chain(links);
            for (int i = 0; i < 20; i++) { yield return null; hurt |= Stage.PoseNow == BossPoseId.Hurt; }
            Assert.AreEqual(links >= 4, hurt);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheNextBossBringsItsOwnPoses()
        {
            yield return FxCapture.Load(seed: 5, lab: "tapfire", team: new[] { 1, 1, 1, 1, 1 });   // a whole run, so another boss follows
            CutsceneDirector.FastOverride = false; yield return FxCapture.Frames(30);
            Assert.IsTrue(Stage.View.Posed); Assert.AreEqual(1, BossPoseArt.Live, "only the boss on screen is in memory");
            var old = Stage.View; yield return Until(() => Rules.CanSwap(G), "a free board");
            G.boss.Timer = 5; G.boss.Hp = 1; Assert.IsTrue(FxShowcase.TryAnySwap(Hg), "no swap");
            yield return Until(() => Stage.InTransition, "its defeat"); bool fell = false;
            while (Stage.InTransition) { fell |= Stage.PoseNow == BossPoseId.Fallen; yield return null; }
            Assert.IsTrue(fell); Assert.AreNotSame(old, Stage.View); yield return FxCapture.Frames(2);
            Assert.AreEqual(1, BossPoseArt.Live, "the last boss's poses are freed"); Assert.AreNotEqual(BossPoseId.Fallen, Stage.PoseNow);
        }
    }
}
