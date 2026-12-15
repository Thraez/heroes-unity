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
        SettingRowSet rows;

        public SettingsPanel(HeroesApp app) : base(app) { }

        /// <summary>The settings this panel shows: favourites and the Settings group, first MaxRows of them.</summary>
        public static List<SettingInfo> Entries(HeroesSettings s)
        {
            var l = s.ShortPanel();
            if (l.Count > MaxRows) l = l.GetRange(0, MaxRows);
            return l;
        }

        public override void Build(RectTransform frame)
        {
            MakePanel(frame, "SettingsPanel", "Settings", "The switches that change the fight most.");
            rows = new SettingRowSet(app);
            foreach (var info in Entries(Store.Defaults)) rows.Add(Card, info);
            UiParts.LinkRow(Card, "Lab and advanced", "Every other switch, sound and test tools", UiIcon.Flask, () => app.OpenLab());
            var foot = UiParts.RowBox(Card, "Foot");
            UiParts.Button(foot, "Reset to defaults", UiStyle.Quiet, () => { Store.ResetToDefaults(); app.RefreshAll(); });
            var close = UiParts.Button(foot, "Close", UiStyle.Primary, () => app.CloseSettings());
            close.rt.GetComponent<LayoutElement>().flexibleWidth = Tuning<MenuTuning>.I.settingsCloseShare;
        }

        protected override void OnShow() { rows.Refresh(); }
        public void Refresh() { if (rows != null) rows.Refresh(); }
    }
}
