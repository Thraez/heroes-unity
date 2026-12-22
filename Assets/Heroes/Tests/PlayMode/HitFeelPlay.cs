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
        static readonly string[] Keys = { HeroesSettings.Endings, HeroesSettings.LightNext, HeroesSettings.OneStar, HeroesSettings.HitBend, HeroesSettings.ReadableChains };

        internal sealed class Looks : IDisposable
        {
            readonly SettingsStore store = SettingsStore.I;
            readonly bool[] previous = new bool[Keys.Length + 1];

            public Looks(string enabled, bool all = false, bool reduced = false)
            {
                for (int i = 0; i < Keys.Length; i++)
                {
                    previous[i] = store.GetBool(Keys[i]);
                    Assert.IsTrue(store.SetBool(Keys[i], all || Keys[i] == enabled));
                }
                previous[Keys.Length] = store.GetBool(HeroesSettings.ReducedMotion);
                store.SetBool(HeroesSettings.ReducedMotion, reduced);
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

        [Test]
        public void LabLooksRoundTripWithoutChangingRules()
        {
            string prefix = "hit-feel-test." + Guid.NewGuid().ToString("N") + ".";
            try
            {
                var store = new SettingsStore(HeroesSettings.I, prefix).Load();
                var before = store.BuildOptions(21).Lab;
                foreach (var key in Keys) Assert.IsTrue(store.SetBool(key, true));
                var loaded = new SettingsStore(HeroesSettings.I, prefix).Load();
                foreach (var key in Keys) Assert.IsTrue(loaded.GetBool(key), key);
                var after = loaded.BuildOptions(21).Lab;
                foreach (var field in typeof(Lab).GetFields()) Assert.AreEqual(field.GetValue(before), field.GetValue(after), field.Name);
            }
            finally
            {
                foreach (string key in SettingsStore.AllPrefKeys) PlayerPrefs.DeleteKey(prefix + key);
                PlayerPrefs.Save();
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
            // what one rules step sends: its match, then the one special that went off
            fx.Play(new GameEvent("match").Add("c", 2).Add("n", 3).Add("chain", link).Add("cm", 1d).Add("cells", link % 2 == 0 ? new[] { 0, 1, 2 } : new[] { 22, 23, 24 }));
            Blast(fx, 11, 0, 10, 11, 12, 16, 21);
            fx.Play(new GameEvent("chain").Add("n", link));
        }

        internal static void PrimeNext(HeroesFx fx, int chain = 0)
        {
            fx.G.sg[13] = 2;
            fx.G.prime[13] = true;
            Blast(fx, 11, 0, 10, 11, 12, 16, 21);
            fx.Play(new GameEvent("primed").Add("cells", new[] { 13 }).Add("ks", new[] { 2 }));
            if (chain > 0) fx.Play(new GameEvent("chain").Add("n", chain));
            fx.Play(new GameEvent("fall").Add("fall", new int[25]));
        }

        internal static void ArmMega(HeroesFx fx)
        {
            fx.G.boss.Kind = "mega";
            fx.G.boss.Target = 2;
            fx.G.boss.Timer = 1;
            fx.G.boss.Broken = false;
        }

        internal static void CancelMega(HeroesFx fx)
        {
            fx.G.boss.Broken = true;
            fx.Play(new GameEvent("megabreak"));
        }

        internal static void Defeat(HeroesFx fx)
        {
            fx.Play(new GameEvent("bosshit").Add("d", 300d).Add("slot", 4).Add("c", 4).Add("big", false));
            fx.Boss.Die();
        }

        [UnityTest]
        public IEnumerator StunCancelAndDefeatHaveDifferentPictures()
        {
            Color32[] oldStun = null, oldCancel = null, oldDefeat = null;
            foreach (bool on in new[] { false, true })
            {
                using var settings = new Looks(on ? HeroesSettings.Endings : null);
                yield return FxCapture.Load(seed: 24, boss: 2);
                CutsceneDirector.FastOverride = false;
                var fx = FxCapture.Game.Director;
                UnityEngine.Random.InitState(24);
                fx.Play(new GameEvent("break").Add("mega", false));
                yield return FxCapture.Frames(8);
                var stun = FxCapture.Rows(160, 74);
                Assert.AreEqual(on, fx.S.Layer(FxLayer.Impact).Find("Stun rim") != null);
                Assert.IsFalse(fx.Boss.Dead);
                yield return FxCapture.Frames(40);

                ArmMega(fx);
                yield return FxCapture.Frames(10);
                CancelMega(fx);
                yield return FxCapture.Frames(8);
                var cancel = FxCapture.Rows(160, 74);
                Assert.AreEqual(on, fx.S.Layer(FxLayer.Impact).Find("Open shackle") != null);
                Assert.IsFalse(fx.Boss.Dead);
                yield return FxCapture.Frames(45);

                Defeat(fx);
                for (int i = 0; i < 50 && fx.Boss.PoseNow != BossPoseId.Fallen; i++) yield return null;
                Assert.AreEqual(BossPoseId.Fallen, fx.Boss.PoseNow);
                yield return FxCapture.Frames(5);
                var defeat = FxCapture.Rows(160, 74);
                Assert.AreEqual(on, fx.S.Layer(FxLayer.Impact).Find("Defeat echo") != null);

                if (on)
                {
                    Assert.Greater(FxCapture.Apart(oldStun, stun), 0.0005f, "stun pixels");
                    Assert.Greater(FxCapture.Apart(oldCancel, cancel), 0.0005f, "cancel pixels");
                    Assert.Greater(FxCapture.Apart(oldDefeat, defeat), 0.0005f, "defeat pixels");
                }
                else { oldStun = stun; oldCancel = cancel; oldDefeat = defeat; }
            }
        }

        [UnityTest]
        public IEnumerator AllLooksCanPlayTogetherWithReducedMotion()
        {
            using var settings = new Looks(null, all: true, reduced: true);
            yield return FxCapture.Load(seed: 25, boss: 0);
            var fx = FxCapture.Game.Director;
            Assert.IsTrue(fx.S.feel.reducedMotion);
            PrimeNext(fx, 3);
            Assert.IsNotNull(fx.S.Layer(FxLayer.BoardFx).Find("Bright blast centre"));
            BigHit(fx);
            Assert.IsNotNull(fx.S.Layer(FxLayer.Impact).Find("Hit bend rim"));
            fx.Play(new GameEvent("break").Add("mega", false));
            yield return FxCapture.Frames(40);   // the big hit is a cast: the boss reels after its number
            Assert.IsNotNull(fx.S.Layer(FxLayer.BoardFx).Find("Next special rim"));
            Assert.IsNotNull(fx.S.Layer(FxLayer.Impact).Find("Stun rim"));
            Assert.LessOrEqual(fx.S.LiveSystems, fx.S.feel.maxSystems);
            var rim = fx.S.Layer(FxLayer.BoardFx).Find("Next special rim");
            Assert.AreEqual(Vector3.one, rim.localScale);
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
                yield return FxCapture.Frames(3);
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
        public IEnumerator ReadableChainsKeepTheCounterAndPutTheTailBehindTheGem()
        {
            using var settings = new Looks(HeroesSettings.ReadableChains);
            yield return FxCapture.Load(seed: 22, boss: 0);
            var fx = FxCapture.Game.Director;
            PrimeNext(fx, 3);
            var board = fx.S.Layer(FxLayer.BoardFx);
            Assert.IsNotNull(board.Find("Blast handoff spark"));
            var gem = fx.CellRect(11);
            var tail = gem.parent.Find("Blast tail under gem");
            Assert.IsNotNull(tail);
            Assert.Less(tail.GetSiblingIndex(), gem.GetSiblingIndex());

            var numbers = fx.S.Layer(FxLayer.Numbers);
            var counter = numbers.Find("Chain counter");
            Assert.IsNotNull(counter);
            fx.Play(new GameEvent("chain").Add("n", 4));
            Assert.AreSame(counter, numbers.Find("Chain counter"));
            Assert.AreEqual("x4", counter.Find("Chain count").GetComponent<TMPro.TextMeshProUGUI>().text);

            fx.G.prime[13] = false;
            Blast(fx, 13, 1, 13, 14);
            yield return FxCapture.Frames(3);
            Assert.IsNull(board.Find("Blast handoff spark"));
            Assert.IsNull(board.Find("Next special rim"));
        }

        [UnityTest]
        public IEnumerator OrdinaryHitsDoNotStartABend()
        {
            using var settings = new Looks(HeroesSettings.HitBend);
            yield return FxCapture.Load(seed: 21, boss: 0);
            var fx = FxCapture.Game.Director;
            fx.Play(new GameEvent("chain").Add("n", 4));
            fx.Play(new GameEvent("bosshit").Add("slot", 0).Add("c", 0).Add("big", false).Add("d", 300d));
            Assert.IsFalse(fx.S.HoldCamera());
            Assert.IsNull(fx.S.Layer(FxLayer.Impact).Find("Hit bend rim"));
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
