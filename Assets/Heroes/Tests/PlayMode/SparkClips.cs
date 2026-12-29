using System;
using System.Collections;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Moments that throw sparks and that no other clip shows, 60 pictures a second into _run/clips/spark-TAG-NAME (TAG as in
    /// <see cref="MoveClips"/>): a match of five, a hero who gets ready, the L bolt, a thorn that goes off, the Rime Warden's
    /// frost cast and entry, and a big hit on the Cinder Swarm.
    /// </summary>
    [Explicit("writes pictures; run with -testFilter SparkClips"), Category("Sparks")]
    public class SparkClips
    {
        const string Lab0 = "fusion,combo,elements";
        const int Lead = 4, Length = 50;
        bool wasCalm;
        [SetUp] public void Keep() { wasCalm = SettingsStore.I.GetBool(HeroesSettings.ReducedMotion); }
        [TearDown] public void Reset() { SettingsStore.I.SetBool(HeroesSettings.ReducedMotion, wasCalm); Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; }

        static IEnumerator Film(string name, int boss, Action<HeroesFx> go, bool calm = false, int seed = 7)
        {
            SettingsStore.I.SetBool(HeroesSettings.ReducedMotion, calm);
            yield return FxCapture.Load(seed: seed, boss: boss, lab: Lab0, team: new[] { 1, 1, 1, 1, 1 }); CutsceneDirector.FastOverride = false;
            var hg = FxCapture.Game; UnityEngine.Random.InitState(5);
            for (int i = 0; i < 600 && !Rules.CanSwap(hg.Game); i++) yield return null;
            yield return FxCapture.Frames(20);
            string clip = "spark-" + MoveClips.Tag + "-" + name + (calm ? "-calm" : "");
            for (int n = 0; n < Lead + Length; n++) { if (n == Lead) go(hg.Director); FxCapture.ClipFrame(clip, n); yield return null; }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Five([Values(false, true)] bool calm)
        {
            var f = MoveClips.Find(s => MoveClips.One(s, 5), Lab0); Assert.Greater(f.seed, 0, "no fight opens with a match of five");
            yield return Film("five", 0, fx => Assert.IsTrue(Rules.SwapGems(FxCapture.Game.Game, f.a, f.b)), calm, f.seed);
        }

        [UnityTest, Timeout(600000)] public IEnumerator Ready([Values(false, true)] bool calm) { yield return Film("ready", 0, fx => fx.Play(new GameEvent("ready").Add("slot", 1).Add("c", 1)), calm); }
        [UnityTest, Timeout(600000)] public IEnumerator Bolt([Values(false, true)] bool calm) { yield return Film("bolt", 0, fx => fx.Play(new GameEvent("spell").Add("shape", "L").Add("c", 3).Add("slot", 3).Add("cells", new List<int> { 6, 11, 16, 17, 18 })), calm); }
        [UnityTest, Timeout(600000)] public IEnumerator Thorn([Values(false, true)] bool calm) { yield return Film("thorn", 0, fx => fx.Play(new GameEvent("piece").Add("op", "boom").Add("k", "spike").Add("j", 12).Add("slot", 2)), calm); }
        [UnityTest, Timeout(600000)] public IEnumerator Frost() { yield return Film("frost", 1, fx => fx.Boss.Attack("frost", 2, true, false)); }
        [UnityTest, Timeout(600000)] public IEnumerator Entry() { yield return Film("entry", 1, fx => fx.Boss.View.Enter()); }
        [UnityTest, Timeout(600000)] public IEnumerator SwarmBigHit() { yield return Film("swarm", 3, fx => fx.Boss.View.Hit(200, true, 1)); }
    }
}
