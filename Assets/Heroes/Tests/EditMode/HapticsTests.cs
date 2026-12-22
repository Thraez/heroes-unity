using System.Collections.Generic;
using Heroes.Editor;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    public class HapticsTests
    {
        sealed class Rec : IHapticsBackend
        {
            public readonly List<string> Log = new List<string>();
            public void Vibrate(int ms, int strength) { Log.Add(ms + "/" + strength); }
            public void Double(int ms, int gapMs, int strength) { Log.Add("double"); }
        }

        Rec rec; float now; bool on;

        [SetUp]
        public void Up()
        {
            Haptics.Reset();
            rec = new Rec(); now = 10; on = true;
            Haptics.Backend = rec; Haptics.Clock = () => now; Haptics.Enabled = () => on;
        }

        [TearDown] public void Down() { Haptics.Reset(); }

        [Test]
        public void OnePulseAtATimeWithinEightyMs()
        {
            Haptics.Hit(2); Haptics.Flush();
            now += 0.05f; Haptics.Hit(6); Haptics.Flush();
            Assert.AreEqual(new[] { "12/55" }, rec.Log.ToArray(), "a stronger one inside the window is dropped");
            now += 0.04f; Haptics.Hit(6); Haptics.Flush();   // 90 ms after the first began
            Assert.AreEqual(new[] { "12/55", "70/255" }, rec.Log.ToArray());
        }

        [Test]
        public void StrongestOfAFrameWins()
        {
            Haptics.Hit(1); Haptics.Hit(5); Haptics.Hit(3); Haptics.Flush();
            Assert.AreEqual(new[] { "40/180" }, rec.Log.ToArray());
            Haptics.Flush();
            Assert.AreEqual(1, rec.Log.Count, "nothing is left over for the next frame");
        }

        [Test]
        public void ChainRisesThenStops()
        {
            var got = new List<string>();
            foreach (int link in new[] { 1, 2, 3, 4, 5, 6, 7, 12, 40 })
            {
                rec.Log.Clear(); now += 1; Haptics.Match(3, link); Haptics.Flush(); got.Add(link + ":" + rec.Log[0]);
            }
            Assert.AreEqual(new[] { "1:12/55", "2:12/55", "3:12/55", "4:18/90", "5:18/90", "6:26/130", "7:26/130", "12:26/130", "40:26/130" }, got.ToArray());
        }

        [Test]
        public void MatchSizeSetsTheStepAndALongChainNeverPassesHigh()
        {
            now += 1; Haptics.Match(4, 1); Haptics.Flush();
            now += 1; Haptics.Match(5, 1); Haptics.Flush();
            now += 1; Haptics.Match(3, 99); Haptics.Flush();
            Assert.AreEqual(new[] { "18/90", "26/130", "26/130" }, rec.Log.ToArray());
        }

        [Test]
        public void SettingOffGivesNone()
        {
            on = false;
            Haptics.Hit(6); Haptics.Refused(); Haptics.Match(5, 9); Haptics.Flush();
            Assert.IsEmpty(rec.Log);
        }

        [Test]
        public void PausedFightAndLabStandInGiveNone()
        {
            Haptics.Paused = () => true; Haptics.Hit(6); Haptics.Flush();
            Haptics.Paused = () => false; Haptics.StandIn = true; Haptics.Hit(6); Haptics.Flush();
            Assert.IsEmpty(rec.Log);
        }

        [Test]
        public void NoBackendIsQuiet()
        {
            Haptics.Backend = null;
            Assert.DoesNotThrow(() => { Haptics.Hit(6); Haptics.Refused(); Haptics.Flush(); });
        }

        [Test]
        public void RefusedSwapIsOneDoubleTickAndAnyOtherPulseBeatsIt()
        {
            Haptics.Refused(); Haptics.Flush();
            Assert.AreEqual(new[] { "double" }, rec.Log.ToArray());
            now += 1; Haptics.Refused(); Haptics.Hit(2); Haptics.Flush();
            Assert.AreEqual(new[] { "double", "12/55" }, rec.Log.ToArray());
        }

        [Test]
        public void BackendThatThrowsNeverReachesTheGame()
        {
            Haptics.Backend = new Throwing();
            Assert.DoesNotThrow(() => { Haptics.Hit(3); Haptics.Flush(); Haptics.Refused(); now += 1; Haptics.Flush(); });
        }

        sealed class Throwing : IHapticsBackend
        {
            public void Vibrate(int ms, int strength) { throw new System.Exception("no vibrator"); }
            public void Double(int ms, int gapMs, int strength) { throw new System.Exception("no vibrator"); }
        }

        [Test]
        public void TuningDefaultsAreTheSixSteps()
        {
            var t = Tuning<HapticsTuning>.I;
            Assert.AreEqual(6, t.ms.Length); Assert.AreEqual(6, t.strength.Length);
            for (int i = 1; i < 6; i++) { Assert.Greater(t.ms[i], t.ms[i - 1]); Assert.Greater(t.strength[i], t.strength[i - 1]); }
            Assert.AreEqual(255, t.strength[5]);
        }

        const string Sample = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\" package=\"com.example.x\">\n    <application>\n        <activity android:name=\"A\" />\n    </application>\n</manifest>";

        [Test]
        public void ManifestGetsVibrateOnceAndNothingElse()
        {
            string once = AndroidVibratePermission.Add(Sample);
            StringAssert.Contains("<uses-permission android:name=\"android.permission.VIBRATE\"", once);
            Assert.AreEqual(once, AndroidVibratePermission.Add(once), "a second pass changes nothing");
            Assert.AreEqual(1, System.Text.RegularExpressions.Regex.Matches(once, "uses-permission").Count);
            StringAssert.Contains("<activity", once);
            StringAssert.Contains("package=\"com.example.x\"", once);
            Assert.AreEqual(Sample.Replace("    <application>", "    <uses-permission android:name=\"android.permission.VIBRATE\" />\n    <application>"), once.Replace("\r\n", "\n"));
        }
    }
}
