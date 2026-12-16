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
        static readonly string[] Keys = { HeroesSettings.LightNext, HeroesSettings.OneStar, HeroesSettings.HitBend };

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

        internal static void Blast(HeroesFx fx, int at, int colour, params int[] cells)
        {
            var colours = Array.ConvertAll(cells, _ => colour);
            fx.Play(new GameEvent("blast").Add("at", at).Add("kind", 1).Add("k", colour).Add("cells", cells).Add("ks", colours));
        }

        internal static void BlastLink(HeroesFx fx, int link)
        {
            Blast(fx, 11, 0, 10, 11, 12, 16, 21);
            if (link >= 3) Blast(fx, 13, 1, 13, 14, 18);
            fx.Play(new GameEvent("chain").Add("n", link));
        }

        internal static void PrimeNext(HeroesFx fx)
        {
            fx.G.sg[13] = 2;
            fx.G.prime[13] = true;
            Blast(fx, 11, 0, 10, 11, 12, 16, 21);
            fx.Play(new GameEvent("primed").Add("cells", new[] { 13 }).Add("ks", new[] { 2 }));
            fx.Play(new GameEvent("fall").Add("fall", new int[25]));
        }

        [UnityTest]
        public IEnumerator NextSpecialRimShowsBeforeFiring()
        {
            Color32[] before = null;
            float normalScale = 1f;
            foreach (bool on in new[] { false, true })
            {
                using var settings = new Looks(on ? HeroesSettings.LightNext : null);
                yield return FxCapture.Load(seed: 23, boss: 0);
                var fx = FxCapture.Game.Director;
                UnityEngine.Random.InitState(23);
                PrimeNext(fx);
                yield return FxCapture.Frames(13);
                var rim = fx.S.Layer(FxLayer.BoardFx).Find("Next special rim");
                float scale = fx.Board.Scale(13).x;
                var pixels = FxCapture.Board();
                if (on)
                {
                    Assert.IsNotNull(rim);
                    Assert.Less(scale, normalScale);
                    Assert.Greater(FxCapture.Apart(before, pixels), 0.0002f);
                }
                else { Assert.IsNull(rim); before = pixels; normalScale = scale; }
                fx.G.prime[13] = false;
                Blast(fx, 13, 1, 13, 14);
                yield return null;
                Assert.IsNull(fx.S.Layer(FxLayer.BoardFx).Find("Next special rim"));
            }
        }

        [UnityTest]
        public IEnumerator TheBiggerBlastGetsTheOnlyWhiteCentre()
        {
            Color32[] before = null;
            foreach (bool on in new[] { false, true })
            {
                using var settings = new Looks(on ? HeroesSettings.OneStar : null);
                yield return FxCapture.Load(seed: 22, boss: 0);
                var fx = FxCapture.Game.Director;
                UnityEngine.Random.InitState(22);
                BlastLink(fx, 2);
                Assert.IsNull(fx.S.Layer(FxLayer.BoardFx).Find("Bright blast centre"));
                yield return FxCapture.Frames(8);
                BlastLink(fx, 3);
                var centre = fx.S.Layer(FxLayer.BoardFx).Find("Bright blast centre") as RectTransform;
                if (on)
                {
                    Assert.IsNotNull(centre);
                    Assert.AreEqual(HeroesFx.Cell(11), centre.anchoredPosition);
                }
                else Assert.IsNull(centre);
                yield return FxCapture.Frames(4);
                var pixels = FxCapture.Board();
                if (on) Assert.Greater(FxCapture.Apart(before, pixels), 0.001f);
                else before = pixels;
            }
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
