using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// Lab and advanced: every setting the short panel does not show, under small headings (Rules switches, Hero level and rank,
    /// Contracts, Mode, Debug). Each row is a switch or a stepper with its help line under it. Scrolls.
    /// </summary>
    public sealed class LabPanel : MenuScreen
    {
        public static readonly string[] Sections = { "Rules switches", "Hero level and rank", "Contracts", "Mode", "Debug", "Other" };
        SettingRowSet rows; ScrollRect scroll;

        public LabPanel(HeroesApp app) : base(app) { }

        /// <summary>Every setting that is not in the short panel.</summary>
        public static List<SettingInfo> Entries(HeroesSettings s)
        {
            var short_ = SettingsPanel.Entries(s); var l = new List<SettingInfo>();
            foreach (var i in s.All()) { bool inShort = false; foreach (var x in short_) if (x.key == i.key) inShort = true; if (!inShort) l.Add(i); }
            return l;
        }

        /// <summary>Which heading a setting sits under.</summary>
        public static string SectionOf(SettingInfo i)
        {
            foreach (var c in Data.Contracts) if (c.Key == i.key) return Sections[2];
            if (i.key == HeroesSettings.Level || i.key == HeroesSettings.Rank) return Sections[1];
            if (i.key == HeroesSettings.Mode || i.key == HeroesSettings.Boss) return Sections[3];
            if (i.group == SettingGroup.Debug) return Sections[4];
            if (i.kind == SettingKind.Toggle && (i.group == SettingGroup.Lab || i.group == SettingGroup.Settings)) return Sections[0];
            return Sections[5];
        }

        public override void Build(RectTransform frame)
        {
            MakeModal(frame, "LabPanel", "Lab and advanced", true);
            var content = ScrollArea(out scroll);
            rows = new SettingRowSet(app);
            var list = Entries(Store.Defaults);
            foreach (var sec in Sections)
            {
                bool first = true;
                foreach (var info in list)
                {
                    if (SectionOf(info) != sec) continue;
                    if (first) { UiKit.Heading(content, T, sec); first = false; }
                    rows.Add(content, info);
                }
            }
            UiKit.Button(Card, "Close", T, true, () => app.CloseLab());
        }

        protected override void OnShow() { rows.Refresh(); }
        public void Refresh() { if (rows != null) rows.Refresh(); }
    }
}
