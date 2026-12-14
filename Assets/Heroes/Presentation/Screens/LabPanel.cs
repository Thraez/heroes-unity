using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// Lab and advanced: every setting the short panel does not show, under small headings (Rules switches, Effects,
    /// Contracts, Other, Dev). Each row is a switch or a stepper with its help line under it. Scrolls.
    /// </summary>
    public sealed class LabPanel : MenuScreen
    {
        public static readonly string[] Sections = { "Rules switches", "Effects", "Sound", "Contracts", "Other", "Dev" };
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
            // Dev: hero level, rank, mode and the timed button (the user's 13 Dec call: tools, not player settings).
            foreach (var c in Data.Contracts) if (c.Key == i.key) return Sections[3];
            if (i.key == HeroesSettings.Sound || i.key == HeroesSettings.SoundVolume || i.key == HeroesSettings.Music || i.key == HeroesSettings.MusicVolume) return Sections[2];
            if (i.key == HeroesSettings.FastFx || i.key == HeroesSettings.ReducedMotion) return Sections[1];   // how it looks, not how it plays
            if (i.group == SettingGroup.Debug || i.key == HeroesSettings.Level || i.key == HeroesSettings.Rank) return Sections[5];
            if (i.kind == SettingKind.Toggle && (i.group == SettingGroup.Lab || i.group == SettingGroup.Settings)) return Sections[0];
            return Sections[4];
        }

        public override void Build(RectTransform frame)
        {
            MakeModal(frame, "LabPanel", "Lab and advanced", true);
            var content = ScrollArea(out scroll);
            UiKit.ScrollFade(scroll, T.panel);   // a row cut by the bottom edge fades out instead of stopping mid-line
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
            TutorialButtons(content);
            PreviewButtons(content);
            UiKit.Button(Card, "Close", T, true, () => app.CloseLab());
        }

        // Tutorial: play it again now, or forget it (and the hints) so the next launch starts with it like a first launch.
        UiButton resetBtn;
        void TutorialButtons(RectTransform content)
        {
            UiKit.Heading(content, T, "Tutorial");
            var row = UiKit.HBox(content, "TutorialRow", 12);
            var play = UiKit.Button(row, "Replay tutorial", T, false, () => app.ReplayTutorial()); play.rt.name = "ReplayTutorial";
            UiKit.Le(play.rt.gameObject, flexW: 1);
            resetBtn = UiKit.Button(row, "Reset first run", T, false, () => { app.ResetFirstRun(); resetBtn.SetLabel("First run reset"); });
            resetBtn.rt.name = "ResetFirstRun";
            UiKit.Le(resetBtn.rt.gameObject, flexW: 1);
        }

        /// <summary>Every ability kind a hero has, in hero order, once each.</summary>
        public static List<string> PreviewKinds()
        {
            var l = new List<string>();
            foreach (var col in Data.Heroes) foreach (var h in col) if (h.Sp != null && !l.Contains(h.Sp.Kind)) l.Add(h.Sp.Kind);
            return l;
        }

        // Dev: one button per ability kind; it closes the menus and plays that cutscene on a stand-in hero. With no fight running
        // (boss select) a quiet stand-in fight starts behind the panel first, and the Lab comes back when the preview ends.
        void PreviewButtons(RectTransform content)
        {
            UiKit.Heading(content, T, "Cutscene preview");
            RectTransform row = null; int n = 0;
            foreach (var kind in PreviewKinds())
            {
                if (n++ % 3 == 0) row = UiKit.HBox(content, "PreviewRow", 12);
                string k = kind;
                var b = UiKit.Button(row, k, T, false, () => app.RunPreview(h => h.PreviewCutscene(k)));
                UiKit.Le(b.rt.gameObject, flexW: 1);
            }
            row = UiKit.HBox(content, "PreviewRowAll", 12);
            var all = UiKit.Button(row, "Play every cutscene", T, false, () => app.RunPreview(h => h.PreviewAllCutscenes()));
            UiKit.Le(all.rt.gameObject, flexW: 1);
            var fin = UiKit.Button(row, "Preview finisher", T, false, () => app.RunPreview(h => h.PreviewCutscene("finisher")));
            UiKit.Le(fin.rt.gameObject, flexW: 1);
            UiKit.Heading(content, T, "Boss attack preview");
            row = UiKit.HBox(content, "PreviewRowBoss", 12);
            foreach (var kind in new[] { "strike", "sweep", "open", "piece" })
            {
                string k = kind;
                var b = UiKit.Button(row, k, T, false, () => app.RunPreview(h => h.PreviewBossAttack(k)));
                UiKit.Le(b.rt.gameObject, flexW: 1);
            }
        }

        protected override void OnShow() { rows.Refresh(); if (resetBtn != null) resetBtn.SetLabel("Reset first run"); }
        public void Refresh() { if (rows != null) rows.Refresh(); }
    }
}
