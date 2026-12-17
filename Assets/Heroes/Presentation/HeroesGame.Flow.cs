using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Fight flow: start from full options, real pause, own end panel switch, and the settings that reach the fight.</summary>
    public sealed partial class HeroesGame
    {
        /// <summary>While true Update does nothing: no rules step, no event drain. Effects already playing may ease out.</summary>
        public bool Paused;

        /// <summary>When false the built-in end panel stays hidden (the menu app shows its own results screen).</summary>
        public bool ShowOwnEndPanel = true;

        /// <summary>The "Fast effects" setting, for the cutscene director to read.</summary>
        public static bool FastFx => SettingsStore.I.GetBool(HeroesSettings.FastFx);

        FxFeel runtimeFeel;
        bool feelSubscribed;

        /// <summary>The options the inspector fields describe (the old StartGame behaviour).</summary>
        GameOptions OptionsFromFields()
        {
            return new GameOptions
            {
                Seed = seed,
                Team = TeamPick.Picks(team != null && team.Length > 0 ? team : new[] { 1, 1, 1, 1, 1 }),
                Boss = boss >= 0 ? boss : (int?)null,
                Lab = string.IsNullOrEmpty(lab) ? null : Lab.Parse(lab),
            };
        }

        /// <summary>A menu app drives the fight itself; do not start a bare one under it.</summary>
        static bool ShouldAutoStart()
        {
            return !(HeroesApp.AutoOpen && FindFirstObjectByType<HeroesApp>() != null);
        }

        /// <summary>A scene copy of the feel so the reduced motion switch never writes to the asset on disk.</summary>
        FxFeel MakeRuntimeFeel(FxFeel src)
        {
            runtimeFeel = src != null ? Instantiate(src) : ScriptableObject.CreateInstance<FxFeel>();
            runtimeFeel.reducedMotion = SettingsStore.I.GetBool(HeroesSettings.ReducedMotion);
            SettingsStore.I.Changed += OnSettingChanged;
            feelSubscribed = true;
            return runtimeFeel;
        }

        void OnSettingChanged(string key)
        {
            if (runtimeFeel != null && key == HeroesSettings.ReducedMotion)
                runtimeFeel.reducedMotion = SettingsStore.I.GetBool(HeroesSettings.ReducedMotion);
            if (string.IsNullOrEmpty(key) || key == HeroesSettings.Ladder) ApplyLadder();
        }

        void ApplyLadder() { var k = LadderTuning.On; if (Director != null && Director.S != null) Director.S.SetLadder(k?.shake, k?.stop, k != null ? k.pulse : Vector2.one); }

        void OnDestroy()
        {
            if (feelSubscribed) { SettingsStore.I.Changed -= OnSettingChanged; feelSubscribed = false; }
            if (runtimeFeel != null) Destroy(runtimeFeel);
            HeroPoseArt.FreeAll();
        }
    }
}
