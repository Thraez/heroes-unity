using System.Collections.Generic;
using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// The short Settings panel: only the entries marked favourite (or in the Settings group), as big switches, then the buttons
    /// "Lab and advanced" and "Reset to defaults". Never more than MaxRows rows. Everything else lives in the LabPanel.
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
            MakeModal(frame, "SettingsPanel", "Settings", false);
            rows = new SettingRowSet(app);
            foreach (var info in Entries(Store.Defaults)) rows.Add(Card, info);
            UiKit.Button(Card, "Lab and advanced", T, false, () => app.OpenLab());
            UiKit.Button(Card, "Reset to defaults", T, false, () => { Store.ResetToDefaults(); app.RefreshAll(); });
            UiKit.Button(Card, "Close", T, true, () => app.CloseSettings());
        }

        protected override void OnShow() { rows.Refresh(); }
        public void Refresh() { if (rows != null) rows.Refresh(); }
    }
}
