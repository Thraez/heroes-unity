using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>What a phone needs that the Editor and the Windows player do not: the frame rate and the screen kept awake.</summary>
    public static class PhoneRules
    {
        public const int FrameRate = 60;

        // A phone runs at 30 unless asked. The rules step in fixed 1/60 whatever the frame rate, so this is only about smoothness.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!Application.isMobilePlatform) return;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = FrameRate;
        }

        /// <summary>The screen stays on while a fight runs (a player may think for a while), else the phone's own setting.</summary>
        public static int Sleep(bool fighting) => fighting ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
    }
}
