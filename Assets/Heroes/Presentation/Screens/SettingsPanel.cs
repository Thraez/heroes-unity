using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// The short Settings panel: only the entries marked favourite (or in the Settings group), each a switch with one
    /// line of help, then a row to the Lab, "Reset to defaults" as quiet text, and Close. Never more than MaxRows rows. Everything else lives in the LabPanel.
    /// </summary>
    public sealed class SettingsPanel : MenuScreen
    {
        public const int MaxRows = 7;   // the user picked seven favourites (13 Dec)
        SettingRowSet rows; UiRow share; UiButton chapterReset; bool sure;

        public SettingsPanel(HeroesApp app) : base(app) { }

        /// <summary>The settings this panel shows: favourites and the Settings group, first MaxRows of them. The player version has its own rows.</summary>
        public static List<SettingInfo> Entries(HeroesSettings s)
        {
            if (PlayerVersion.On) return new List<SettingInfo>(System.Array.ConvertAll(PlayerVersion.Rows, k => { var i = s.Info(k); if (k == HeroesSettings.Gate) { i = i.Copy(); i.help = "Your swaps wait while a boss hit plays."; } return i; }));   // no Lab there, so what stands in it for a player is here
            var l = s.ShortPanel();
            if (l.Count > MaxRows) l = l.GetRange(0, MaxRows);
            return l;
        }

        public override void Build(RectTransform frame)
        {
            MakePanel(frame, "SettingsPanel", "Settings", PlayerVersion.On ? "Sound, motion and pace." : "The switches that change the fight most.");
            rows = new SettingRowSet(app);
            foreach (var info in Entries(Store.Defaults)) rows.Add(Card, info);
            if (!PlayerVersion.On) UiParts.LinkRow(Card, "Lab and advanced", "Every other switch, sound and test tools", UiIcon.Flask, () => app.OpenLab());
            share = UiParts.LinkRow(Card, ShareLabel, ShareHelp, UiIcon.Copy, () => share.help.text = PlayLogShare.Press() ?? ShareHelp);
            share.rt.name = "SharePlayLogs";
            // two taps, since stars cannot be brought back
            chapterReset = UiParts.Button(Card, "", UiStyle.Danger, () => { if (!sure) { sure = true; ShowReset("Tap again: erases stars and won heroes"); } else { app.ResetChapter(); sure = false; ShowReset("Journey reset"); } }, UiIcon.Restart, true);
            chapterReset.rt.name = "ResetChapter";
            var foot = UiParts.RowBox(Card, "Foot");
            UiParts.Button(foot, "Reset to defaults", UiStyle.Quiet, () => { Store.ResetToDefaults(); app.RefreshAll(); });
            var close = UiParts.Button(foot, "Close", UiStyle.Primary, () => app.CloseSettings());
            close.rt.GetComponent<LayoutElement>().flexibleWidth = Tuning<MenuTuning>.I.settingsCloseShare;
        }

        public static string ShareLabel => PlayLogShare.Shares ? "Share play logs" : "Open the play log folder";
        public static string ShareHelp => PlayLogShare.Shares ? "Your last fights as a zip. You pick who gets it." : "One file for each fight you played";

        void ShowReset(string label) { chapterReset.SetActive(app.ChapterOn); chapterReset.SetLabel(label); }

        protected override void OnShow() { rows.Refresh(); share.help.text = ShareHelp; sure = false; ShowReset("Reset journey: stars and heroes"); }
        public void Refresh() { if (rows != null) { rows.Refresh(); chapterReset.SetActive(app.ChapterOn); } }
    }
}
