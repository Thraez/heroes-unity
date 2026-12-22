using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>One way to buzz the phone. The Android one lives in Haptics.cs; tests swap in a recording one.</summary>
    public interface IHapticsBackend
    {
        void Vibrate(int ms, int strength);
        /// <summary>Two ticks as one pattern: tick, gap, tick (milliseconds).</summary>
        void Double(int ms, int gapMs, int strength);
    }

    /// <summary>
    /// Vibration. Static and safe at any time: with the setting off, in the menus, in a paused fight, in the Lab's stand-in
    /// fight, or anywhere but an Android phone it does nothing and throws nothing. A moment asks for a step 1 to 6
    /// (<see cref="HapticsTuning"/>); asks made in one frame give one pulse, the strongest, and a pulse never starts less than
    /// minGap (real time) after the last one. Reduced motion and the loudness ladder switch do not change it.
    /// </summary>
    public static class Haptics
    {
        /// <summary>The thing that buzzes. Null off Android, so nothing is queued.</summary>
        public static IHapticsBackend Backend = MakeBackend();
        /// <summary>The vibration setting. Tests replace it.</summary>
        public static Func<bool> Enabled = () => SettingsStore.I.GetBool(HeroesSettings.Vibration);
        /// <summary>Real time in seconds. Tests replace it.</summary>
        public static Func<float> Clock = () => Time.realtimeSinceStartup;
        /// <summary>Set by the fight: true while it is paused.</summary>
        public static Func<bool> Paused;
        /// <summary>True while the Lab's stand-in fight runs behind the menus.</summary>
        public static bool StandIn;

        static int pending; static bool pendingDouble; static float lastStart = -1;
        static Runner runner;

        static IHapticsBackend MakeBackend()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidBackend();
#else
            return null;
#endif
        }

        /// <summary>A moment of step 1 to 6.</summary>
        public static void Hit(int step) { Ask(Mathf.Clamp(step, 1, 6), false); }
        /// <summary>A swap the rules refused: two light ticks.</summary>
        public static void Refused() { Ask(1, true); }
        /// <summary>A match of size gems at chain link link (1 is the first match of a move).</summary>
        public static void Match(int size, int link) { Ask(Tuning<HapticsTuning>.I.MatchStep(size, link), false); }

        static void Ask(int step, bool dbl)
        {
            try
            {
                if (Backend == null || !Enabled() || StandIn || (Paused != null && Paused())) return;
                if (step > pending) { pending = step; pendingDouble = dbl; }
                if (runner == null && Application.isPlaying) runner = Runner.Make();
            }
            catch (Exception) { }
        }

        /// <summary>Turns what was asked this frame into at most one pulse. The game calls it every frame (late); tests call it by hand.</summary>
        public static void Flush()
        {
            if (pending == 0) return;
            int step = pending; bool dbl = pendingDouble; pending = 0; pendingDouble = false;
            try
            {
                var tk = Tuning<HapticsTuning>.I; float now = Clock();
                if (lastStart >= 0 && now - lastStart < tk.minGap) return;
                lastStart = now;
                if (dbl) Backend.Double(tk.tick.x, tk.tickGap, Mathf.Clamp(tk.tick.y, 1, 255));
                else Backend.Vibrate(tk.Ms(step), tk.Strength(step));
            }
            catch (Exception) { }
        }

        /// <summary>Forgets everything and puts the defaults back (tests, and a fresh Play mode).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            pending = 0; pendingDouble = false; lastStart = -1; runner = null; StandIn = false; Paused = null;
            Backend = MakeBackend(); Clock = () => Time.realtimeSinceStartup; Enabled = () => SettingsStore.I.GetBool(HeroesSettings.Vibration);
        }

        sealed class Runner : MonoBehaviour
        {
            public static Runner Make()
            {
                var go = new GameObject("Haptics") { hideFlags = HideFlags.HideAndDontSave };
                DontDestroyOnLoad(go);
                return go.AddComponent<Runner>();
            }
            void LateUpdate() { Flush(); }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>Android: VibratorManager from API 31, else the vibrator service; one-shot and waveform effects from API 26, plain vibrate below. Objects are cached; one warning at most.</summary>
        sealed class AndroidBackend : IHapticsBackend
        {
            AndroidJavaObject vib; AndroidJavaClass effect; int sdk; bool amplitude, ready, warned;

            bool Init()
            {
                if (ready) return vib != null;
                ready = true;
                try
                {
                    using (var v = new AndroidJavaClass("android.os.Build$VERSION")) sdk = v.GetStatic<int>("SDK_INT");
                    using (var p = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var act = p.GetStatic<AndroidJavaObject>("currentActivity"))
                    {
                        if (sdk >= 31)
                            using (var mgr = act.Call<AndroidJavaObject>("getSystemService", "vibrator_manager")) vib = mgr.Call<AndroidJavaObject>("getDefaultVibrator");
                        else vib = act.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    }
                    if (vib != null && sdk >= 26) { effect = new AndroidJavaClass("android.os.VibrationEffect"); amplitude = vib.Call<bool>("hasAmplitudeControl"); }
                }
                catch (Exception e) { Warn(e); }
                return vib != null;
            }

            void Warn(Exception e) { if (warned) return; warned = true; Debug.LogWarning("Haptics: " + e.Message); }

            public void Vibrate(int ms, int strength)
            {
                try
                {
                    if (!Init()) return;
                    if (sdk >= 26) using (var fx = effect.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, amplitude ? strength : -1)) vib.Call("vibrate", fx);
                    else vib.Call("vibrate", (long)ms);
                }
                catch (Exception e) { Warn(e); }
            }

            public void Double(int ms, int gapMs, int strength)
            {
                try
                {
                    if (!Init()) return;
                    var times = new long[] { 0, ms, gapMs, ms };
                    if (sdk >= 26)
                    {
                        var amps = new int[] { 0, strength, 0, strength };
                        using (var fx = effect.CallStatic<AndroidJavaObject>("createWaveform", times, amps, -1)) vib.Call("vibrate", fx);
                    }
                    else vib.Call("vibrate", times, -1);
                }
                catch (Exception e) { Warn(e); }
            }
        }
#endif
    }
}
