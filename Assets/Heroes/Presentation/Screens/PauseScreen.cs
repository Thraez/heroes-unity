using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// Pause menu: which boss and move the fight is at, Resume, three quick switches, then Change team, Settings and the Lab.
    /// Restart stands apart at the bottom in red, because it loses the fight. With "Show test buttons in fights" on (Lab,
    /// Testing) the test buttons follow under it; they are hidden otherwise.
    /// </summary>
    public sealed class PauseScreen : MenuScreen
    {
        SettingRowSet rows; RectTransform pills, testBox; UiRow teamRow, chapterRow, dailyRow; UiPill bossPill, movePill;
        public PauseScreen(HeroesApp app) : base(app) { }

        public override void Build(RectTransform frame)
        {
            MakePanel(frame, "Pause", "Paused");
            pills = UiParts.RowBox(Card, "Context", 12);
            bossPill = UiParts.ElementPill(pills, 0, ""); movePill = UiParts.Pill(pills, "", Tuning<MenuTuning>.I.ink2);
            UiParts.Button(Card, "Resume", UiStyle.Primary, () => app.Resume(), UiIcon.Play);   // the first button of the screen: a test presses it

            UiParts.Section(Card, "Quick switches");
            rows = new SettingRowSet(app);
            foreach (var key in new[] { HeroesSettings.Gate, HeroesSettings.FastFx, HeroesSettings.Sound }) rows.Add(Card, Row(key));

            UiParts.Section(Card, "Menu");
            teamRow = UiParts.LinkRow(Card, "Change team", null, UiIcon.Team, () => app.OpenTeamPick());
            chapterRow = UiParts.LinkRow(Card, "Back to the chapter", null, UiIcon.Chevron, () => app.OpenChapter());
            dailyRow = UiParts.LinkRow(Card, "Back to the journey", "Ends this try. It won't count.", UiIcon.Chevron, () => app.LeaveDaily()); dailyRow.rt.name = "LeaveDaily";
            UiParts.LinkRow(Card, "Settings", null, UiIcon.Gear, () => app.OpenSettings());
            if (!PlayerVersion.On) UiParts.LinkRow(Card, "Lab and advanced", null, UiIcon.Flask, () => app.OpenLab());
            UiParts.Button(Card, "Restart this fight", UiStyle.Danger, () => app.RestartFight(), UiIcon.Restart);

            if (PlayerVersion.On) return;
            testBox = UiKit.VBox(Card, "TestBox", 12); UiKit.Le(testBox.gameObject, flexW: 1, flexH: 0);
            UiParts.Section(testBox, "Testing", "saves no best");
            LabPanel.FightTestButtons(testBox, app);
            testBox.gameObject.SetActive(false);
        }

        // Same keys, names and store as the Settings panel and the Lab, without the help line so the panel stays short.
        static SettingInfo Row(string key) { var i = HeroesSettings.I.Info(key).Copy(); i.help = ""; return i; }

        /// <summary>The Lab and Settings open over this screen, so the app calls this after a setting changed there.</summary>
        public void Refresh() { rows?.Refresh(); if (testBox != null) testBox.gameObject.SetActive(app.Store.GetBool(HeroesSettings.TestButtons)); }

        protected override void OnShow()
        {
            Refresh();
            var g = app.Host != null ? app.Host.Game : null; pills.gameObject.SetActive(g != null);
            if (g == null) return;
            // today's fight has its own team: the row leads to its page. A chapter fight with a set team has none to change, and its way out is the path
            var cf = app.ChapterFightOn; teamRow.rt.gameObject.SetActive(cf == null || cf.freeTeam); teamRow.label.text = app.DailyOn != null ? "Today's fight" : "Change team"; chapterRow.rt.gameObject.SetActive(cf != null);
            dailyRow.rt.gameObject.SetActive(app.DailyOn != null); dailyRow.label.text = app.DailyFromFree ? "Back to Free play" : "Back to the journey";
            bossPill.SetText(g.boss.D.Name); bossPill.SetElement(g.boss.D.El);
            movePill.SetText(Where(g));
        }

        /// <summary>"Boss 1 of 3, move 9", or "Move 9" when the fight is one boss. It counts the moves made, as the results do; none yet reads "no moves yet".</summary>
        public static string Where(Game g)
        {
            string move = g.made > 0 ? "move " + g.made : "no moves yet";
            return g.single ? char.ToUpperInvariant(move[0]) + move.Substring(1) : "Boss " + (g.stage + 1) + " of " + g.fights.Length + ", " + move;
        }
    }
}
