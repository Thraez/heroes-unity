using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Pause menu: Resume, the gate, fast effects and sound switches (as on the HTML pause screen), Settings, Change team, Restart, Lab.</summary>
    public sealed class PauseScreen : MenuScreen
    {
        SettingRowSet rows;
        public PauseScreen(HeroesApp app) : base(app) { }

        public override void Build(RectTransform frame)
        {
            MakeModal(frame, "Pause", "Paused", false);
            rows = new SettingRowSet(app);
            UiKit.Button(Card, "Resume", T, true, () => app.Resume());
            rows.Add(Card, Row(HeroesSettings.Gate, "Wait for boss hits to land"));
            rows.Add(Card, Row(HeroesSettings.FastFx, "Fast effects (short cutscenes)"));
            rows.Add(Card, Row(HeroesSettings.Sound, "Sound"));
            UiKit.Button(Card, "Settings", T, false, () => app.OpenSettings());
            UiKit.Button(Card, "Change team", T, false, () => app.OpenTeamPick());
            UiKit.Button(Card, "Restart", T, false, () => app.RestartFight());
            UiKit.Button(Card, "Lab and advanced", T, false, () => app.OpenLab());
        }

        // Same keys and store as the Settings panel; the HTML labels, no help line so the pause card stays short.
        static SettingInfo Row(string key, string label)
        {
            var i = HeroesSettings.I.Info(key).Copy(); i.label = label; i.help = ""; return i;
        }

        protected override void OnShow() { rows?.Refresh(); }
    }
}
