// The sound set is generated in code, so these checks are the only thing standing between a typo in a synth formula and
// a click, a clipped burst or silence in the game.
using System;
using System.Collections.Generic;
using Heroes.Presentation;
using Heroes.Presentation.Audio;
using NUnit.Framework;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    public class AudioTests
    {
        [Test]
        public void EverySoundRendersCleanSamples()
        {
            var problems = new List<string>();
            foreach (var id in SoundBank.All)
            {
                Assert.GreaterOrEqual(SoundBank.Variants(id), 1, id.ToString());
                for (int v = 0; v < SoundBank.Variants(id); v++)
                {
                    var a = SoundBank.Render(id, v);
                    string name = id + " variant " + v;
                    if (a == null || a.Length == 0) { problems.Add(name + ": no samples"); continue; }
                    float peak = 0; bool bad = false;
                    foreach (var x in a) { if (float.IsNaN(x) || float.IsInfinity(x)) bad = true; peak = Math.Max(peak, Math.Abs(x)); }
                    double sec = (double)a.Length / Synth.Rate;
                    if (bad) problems.Add(name + ": NaN or infinity");
                    if (peak > 0.9f) problems.Add(name + ": peak " + peak + " over 0.9");
                    if (peak < 0.05f) problems.Add(name + ": nearly silent, peak " + peak);
                    if (sec < 0.03 || sec > 4) problems.Add(name + ": length " + sec + " s");
                    if (Math.Abs(a[0]) > 0.01f || Math.Abs(a[a.Length - 1]) > 0.01f) problems.Add(name + ": starts or ends away from zero (clicks)");
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void RenderIsRepeatable()
        {
            CollectionAssert.AreEqual(SoundBank.Render(SoundId.Match, 5), SoundBank.Render(SoundId.Match, 5));
            CollectionAssert.AreEqual(SoundBank.Render(SoundId.CastEmber, 0), SoundBank.Render(SoundId.CastEmber, 0));
        }

        [Test]
        public void MatchClimbsWithChainAndGrowsWithSize()
        {
            Assert.AreEqual(SoundBank.MatchSteps * SoundBank.MatchSizes, SoundBank.Variants(SoundId.Match));
            Assert.AreNotEqual(SoundBank.MatchVariant(3, 0), SoundBank.MatchVariant(3, 1));
            Assert.AreNotEqual(SoundBank.MatchVariant(3, 2), SoundBank.MatchVariant(5, 2));
            Assert.AreEqual(SoundBank.MatchVariant(3, 7), SoundBank.MatchVariant(3, 40), "steps past the top stay on the top step");
            Assert.AreEqual(SoundBank.MatchVariant(5, 0), SoundBank.MatchVariant(7, 0), "6 and 7 gems use the 5-gem chime");
            Assert.Greater(SoundBank.Render(SoundId.Match, SoundBank.MatchVariant(5, 0)).Length, SoundBank.Render(SoundId.Match, SoundBank.MatchVariant(3, 0)).Length, "a 5-gem match rings longer");
        }

        [Test]
        public void MusicLoopsHaveNoSeam()
        {
            foreach (var m in new[] { MusicId.Fight, MusicId.Menu, MusicId.Mega })
            {
                var a = SoundBank.RenderMusic(m);
                Assert.Greater(a.Length, Synth.Rate * 8, m + " is a real loop");
                float peak = 0, maxStep = 0;
                for (int i = 0; i < a.Length; i++)
                {
                    Assert.IsFalse(float.IsNaN(a[i]), m + " NaN at " + i);
                    peak = Math.Max(peak, Math.Abs(a[i]));
                    if (i > 0) maxStep = Math.Max(maxStep, Math.Abs(a[i] - a[i - 1]));
                }
                Assert.LessOrEqual(peak, 0.9f, m + " peak");
                // the jump from the last sample back to the first must look like any other step inside the loop
                float seam = Math.Abs(a[0] - a[a.Length - 1]);
                Assert.LessOrEqual(seam, Math.Max(0.002f, maxStep), m + " seam " + seam + " vs largest inner step " + maxStep);
                Assert.Less(seam, 0.02f, m + " seam");
            }
        }

        [Test]
        public void SamplesMakeAnAudioClip()
        {
            var a = SoundBank.Render(SoundId.UiClick, 0);
            var c = AudioClip.Create("test click", a.Length, 1, Synth.Rate, false);
            try
            {
                Assert.IsNotNull(c);
                Assert.AreEqual(a.Length, c.samples);
                Assert.AreEqual(Synth.Rate, c.frequency);
                Assert.IsTrue(c.SetData(a, 0));
            }
            finally { UnityEngine.Object.DestroyImmediate(c); }
        }

        [Test]
        public void DirectorDoesNothingOutsidePlayMode()
        {
            Assert.IsFalse(HeroesAudio.Allowed);
            Assert.DoesNotThrow(() =>
            {
                HeroesAudio.Play(SoundId.GemSwap); HeroesAudio.Match(5, 3); HeroesAudio.Cast(2); HeroesAudio.BossHit(2);
                HeroesAudio.Telegraph(3); HeroesAudio.Star(1); HeroesAudio.UiClick(); HeroesAudio.PlayMusic(MusicId.Fight); HeroesAudio.StopAll();
            });
            Assert.IsNull(HeroesAudio.Instance);
        }

        [Test]
        public void SoundSettingsExistAndStayOutOfTheShortPanel()
        {
            var s = HeroesSettings.CreateWithCodeDefaults();
            try
            {
                foreach (var k in new[] { HeroesSettings.Sound, HeroesSettings.SoundVolume, HeroesSettings.Music, HeroesSettings.MusicVolume })
                {
                    var i = s.Info(k); Assert.IsNotNull(i, k);
                    Assert.IsFalse(string.IsNullOrEmpty(i.label) || string.IsNullOrEmpty(i.help), k);
                    Assert.IsFalse(i.InShortPanel, k);
                }
                Assert.IsTrue(s.DefaultBool(HeroesSettings.Sound));
                Assert.IsFalse(s.DefaultBool(HeroesSettings.Music), "music is off by default");
                Assert.Less(s.DefaultInt(HeroesSettings.MusicVolume), s.DefaultInt(HeroesSettings.SoundVolume));
            }
            finally { UnityEngine.Object.DestroyImmediate(s); }
        }

        [Test]
        public void SoundSettingsSaveAndLoad()
        {
            const string prefix = "test.audio.";
            var a = new SettingsStore(HeroesSettings.CreateWithCodeDefaults(), prefix);
            try
            {
                a.SetBool(HeroesSettings.Music, true); a.SetInt(HeroesSettings.SoundVolume, 3); a.SetInt(HeroesSettings.MusicVolume, 99);
                var b = new SettingsStore(a.Defaults, prefix).Load();
                Assert.IsTrue(b.GetBool(HeroesSettings.Music));
                Assert.AreEqual(3, b.GetInt(HeroesSettings.SoundVolume));
                Assert.AreEqual(10, b.GetInt(HeroesSettings.MusicVolume), "clamped to the top of the stepper");
            }
            finally { a.DeleteSaved(); UnityEngine.Object.DestroyImmediate(a.Defaults); }
        }
    }
}
