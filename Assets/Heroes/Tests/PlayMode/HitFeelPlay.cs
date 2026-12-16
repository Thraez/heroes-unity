using System;
using System.Collections;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.VFX;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    [Category("HitFeel")]
    public class HitFeelPlay
    {
        static readonly string[] Keys = { HeroesSettings.HitBend };

        internal sealed class Looks : IDisposable
        {
            readonly SettingsStore store = SettingsStore.I;
            readonly bool[] previous = new bool[Keys.Length + 1];

            public Looks(string enabled)
            {
                for (int i = 0; i < Keys.Length; i++)
                {
                    previous[i] = store.GetBool(Keys[i]);
                    Assert.IsTrue(store.SetBool(Keys[i], Keys[i] == enabled));
                }
                previous[Keys.Length] = store.GetBool(HeroesSettings.ReducedMotion);
                store.SetBool(HeroesSettings.ReducedMotion, false);
            }

            public void Dispose()
            {
                for (int i = 0; i < Keys.Length; i++) store.SetBool(Keys[i], previous[i]);
                store.SetBool(HeroesSettings.ReducedMotion, previous[Keys.Length]);
            }
        }

        [TearDown]
        public void Reset()
        {
            Time.captureFramerate = 0;
            CutsceneDirector.FastOverride = null;
        }

        [Test]
        public void LabLooksAreOffByDefault()
        {
            foreach (var key in Keys)
            {
                var info = HeroesSettings.BuildCodeInfos().Find(row => row.key == key);
                Assert.IsNotNull(info, key);
                Assert.AreEqual(SettingKind.Toggle, info.kind, key);
                Assert.AreEqual(SettingGroup.Lab, info.group, key);
                Assert.IsFalse(info.defaultOn || info.favourite, key);
                Assert.IsFalse(Array.Exists(Data.LabSwitches, rule => rule.Key == key), key);
            }
        }

        internal static void BigHit(HeroesFx fx)
        {
            int slot = 0;
            var hero = fx.G.team[slot];
            hero.Sp = hero.Sp.Clone();
            hero.Sp.Kind = "nuke";
            fx.Play(new GameEvent("special").Add("slot", slot).Add("kind", "nuke"));
            fx.Play(new GameEvent("bosshit").Add("slot", slot).Add("c", hero.C).Add("big", true).Add("d", 300d));
        }

        [UnityTest]
        public IEnumerator BendMovesBossPixelsDuringTheSameStop()
        {
            Color32[] before = null;
            Vector2 off = default;
            float stop = 0;
            foreach (bool on in new[] { false, true })
            {
                using var settings = new Looks(on ? HeroesSettings.HitBend : null);
                yield return FxCapture.Load(seed: 21, boss: 0);
                var fx = FxCapture.Game.Director;
                UnityEngine.Random.InitState(21);
                BigHit(fx);
                Assert.IsTrue(FxClock.Stopped);
                if (on) Assert.AreEqual(stop, FxClock.StopLeft);
                else stop = FxClock.StopLeft;
                yield return null;
                var position = fx.Boss.View.body.anchoredPosition;
                var pixels = FxCapture.Rows(160, 74);
                if (on)
                {
                    Assert.Greater(Vector2.Distance(off, position), 4f);
                    Assert.Greater(FxCapture.Apart(before, pixels), 0.0005f);
                }
                else { off = position; before = pixels; }
            }
        }
    }
}
