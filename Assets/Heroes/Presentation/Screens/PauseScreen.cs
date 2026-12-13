using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Pause menu: Resume, Settings, Change team, Restart, Lab.</summary>
    public sealed class PauseScreen : MenuScreen
    {
        public PauseScreen(HeroesApp app) : base(app) { }

        public override void Build(RectTransform frame)
        {
            MakeModal(frame, "Pause", "Paused", false);
            UiKit.Button(Card, "Resume", T, true, () => app.Resume());
            UiKit.Button(Card, "Settings", T, false, () => app.OpenSettings());
            UiKit.Button(Card, "Change team", T, false, () => app.OpenTeamPick());
            UiKit.Button(Card, "Restart", T, false, () => app.RestartFight());
            UiKit.Button(Card, "Lab and advanced", T, false, () => app.OpenLab());
        }
    }
}
