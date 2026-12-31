using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// Lab and advanced: every setting the short panel does not show, the tutorial buttons and the previews, in sections.
    /// The chips under the title jump to a section and show how much is on in it. One row per setting, with a gold edge on
    /// the switches that are on. Close stays at the bottom.
    /// </summary>
    public sealed class LabPanel : MenuScreen
    {
        /// <summary>Headers of the sections that hold settings. SectionOf gives one of these.</summary>
        public static readonly string[] Sections = { "Rules", "Look and motion", "Sound", "Contracts", "Boss", "Dev", "Abilities", "Testing" };
        /// <summary>The chips, in the order of the sections: the setting sections under a short name, then the two with only buttons. JumpTo takes these names.</summary>
        public static readonly string[] Chips = { "Rules", "Look", "Sound", "Contracts", "Boss", "Dev", "Abilities", "Testing", "Tutorial", "Previews" };
        const int Rules = 0, Look = 1, Contracts = 3, Dev = 5, Abilities = 6, Testing = 7, Tutorial = 8, Previews = 9;

        sealed class Chip { public UiButton button; public TextMeshProUGUI count; }
        readonly Chip[] chips = new Chip[Chips.Length]; readonly UiSection[] heads = new UiSection[Chips.Length];
        readonly List<SettingInfo>[] inSection = new List<SettingInfo>[Chips.Length];
        SettingRowSet rows; ScrollRect scroll; int lit = -1; float jumpedTo = -1;

        static MenuTuning K => Tuning<MenuTuning>.I;

        public LabPanel(HeroesApp app) : base(app) { }

        /// <summary>Every setting that is not in the short panel.</summary>
        public static List<SettingInfo> Entries(HeroesSettings s)
        {
            var short_ = SettingsPanel.Entries(s); var l = new List<SettingInfo>();
            foreach (var i in s.All()) { bool inShort = false; foreach (var x in short_) if (x.key == i.key) inShort = true; if (!inShort) l.Add(i); }
            return l;
        }

        /// <summary>The Rules section in three parts (the owner's list, 16 Dec): what is being tried now, the rest, and ideas kept for much later.</summary>
        public static readonly string[] TryNow = { "chapter", "allopen", "vault", "friend", "sixrows", "fourrows", "twocolour", "tideheal", "rallyless", "bombonce", "countswap", "bloomown", "names", "lure", "curtain", "mirelbuoy", "oskabite", "icewall", "fuselink", "fuseleft", "quickchain", "discoveries", "spread", "landing", "boardcast", "specialcombo", "roots", "bossbreak", "ladder", "leftovers", "counter", "wounded", "hpcharge", "revive", "freepick", "chaintaper", "noblastchain" }, Later = { "wants", "bonds" };
        /// <summary>The Rules rows in the order shown: TryNow, the others, Later.</summary>
        public static List<SettingInfo> RulesOrder(List<SettingInfo> l)
        {
            var o = new List<SettingInfo>(); void Pick(string[] keys) { foreach (var k in keys) { var i = l.Find(x => x.key == k); if (i != null) o.Add(i); } }
            Pick(TryNow); foreach (var i in l) if (System.Array.IndexOf(TryNow, i.key) < 0 && System.Array.IndexOf(Later, i.key) < 0) o.Add(i);
            Pick(Later); return o;
        }

        /// <summary>Which heading a setting sits under.</summary>
        public static string SectionOf(SettingInfo i)
        {
            if (i.key != null && i.key.StartsWith(HeroesSettings.AbilityPrefix, System.StringComparison.Ordinal)) return Sections[6];   // the ability switch
            // Dev: hero level, rank, mode and the timed button (the user's 13 Dec call: tools, not player settings).
            if (i.key == HeroesSettings.TestButtons) return Sections[7];   // with the test buttons it shows
            foreach (var c in Data.Contracts) if (c.Key == i.key) return Sections[3];
            if (i.key == HeroesSettings.Sound || i.key == HeroesSettings.SoundVolume || i.key == HeroesSettings.Vibration || i.key == HeroesSettings.Music || i.key == HeroesSettings.MusicVolume) return Sections[2];
            if (i.key == HeroesSettings.FastFx || i.key == HeroesSettings.ReducedMotion) return Sections[1];   // how it looks, not how it plays
            if (i.group == SettingGroup.Debug || i.key == HeroesSettings.Level || i.key == HeroesSettings.Rank) return Sections[5];
            if (i.kind == SettingKind.Toggle && (i.group == SettingGroup.Lab || i.group == SettingGroup.Settings)) return Sections[0];
            return Sections[4];
        }

        public override void Build(RectTransform frame)
        {
            MakePanel(frame, "LabPanel", "Lab and advanced", "Test switches and tools. Tap a section to jump to it.", true);
            var box = UiKit.VBox(Card, "Chips", K.labChipGap); UiKit.Le(box.gameObject, flexW: 1, flexH: 0);
            RectTransform line = null;
            for (int i = 0; i < Chips.Length; i++)
            {
                if (i % 3 == 0) line = UiParts.RowBox(box, "ChipRow", K.labChipGap);   // rows of three, and room for "2 changed"
                int at = i; chips[i] = MakeChip(line, Chips[i], () => Jump(at));
            }
            for (int n = Chips.Length; n % 3 != 0; n++) UiKit.Le(UiKit.Rect(line, "Gap").gameObject, minW: 0, prefW: 0, flexW: 1);   // the last row keeps the three columns

            var content = ScrollList(out scroll);
            scroll.onValueChanged.AddListener(_ => Follow());
            rows = new SettingRowSet(app);
            var list = Entries(Store.Defaults); string first = null;
            for (int i = 0; i < Chips.Length; i++)
            {
                heads[i] = UiParts.Section(content, i < Sections.Length ? Sections[i] : i == Tutorial ? "Tutorial" : "Cutscene preview");
                inSection[i] = i < Sections.Length ? list.FindAll(x => SectionOf(x) == Sections[i]) : new List<SettingInfo>();
                if (i == Contracts) UiParts.Text(content, "Harder fights. Each one adds 25% to the score. Pick " + Data.ConMax + " at most.", K.smallFont, K.ink2);
                if (i == Abilities) UiParts.Text(content, "Which ability each hero takes into your next fight. The first choice is the default. Daily fights and the tutorial always use the defaults.", K.smallFont, K.ink2);
                if (i == Rules) { inSection[i] = RulesOrder(inSection[i]); Part(content, "Trying now"); }
                foreach (var info in inSection[i])
                {
                    if (i == Rules && info.key == Later[0]) Part(content, "Ideas for later");
                    if (i == Rules && !ReferenceEquals(info, inSection[i][0]) && first == null && System.Array.IndexOf(TryNow, info.key) < 0) { first = info.key; Part(content, "Other switches"); }
                    if (i == Abilities) AbilityRow(content, info); else rows.Add(content, info);
                }
                if (i == Testing) TestingButtons(content);
                if (i == Tutorial) TutorialButtons(content);
                if (i == Previews) PreviewButtons(content);
            }
            heads[Dev].SetCount("tools, not play");
            UiParts.Button(Card, "Close", UiStyle.Primary, () => app.CloseLab());
            Counts(); Light(0);
        }

        // ---------------------------------------------------------------- the chips

        static Chip MakeChip(Transform row, string name, System.Action click)
        {
            var k = K; float r = k.labChipHeight * 0.5f; var c = new Chip { button = new UiButton() }; var b = c.button;
            b.fill = UiKit.Img(row, "Chip-" + name, k.labChipFill, UiKit.Rounded(r), true); b.rt = b.fill.rectTransform;
            var h = UiKit.Horz(b.rt, 10, 0, TextAnchor.MiddleCenter); h.childForceExpandHeight = false; h.padding = new RectOffset(18, 18, 0, 0);
            UiKit.Le(b.rt.gameObject, minH: k.labChipHeight, prefH: k.labChipHeight, flexW: 1, flexH: 0);
            b.edge = UiKit.Img(b.rt, "Rim", k.labChipRim, UiParts.Ring(r, 2)); b.edge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; UiKit.Stretch(b.edge.rectTransform);
            b.label = UiParts.Text(b.rt, name, k.labChipFont, k.ink, true, TextAlignmentOptions.Center, true);
            c.count = UiParts.Text(b.rt, "", k.smallFont, k.gold, false, TextAlignmentOptions.Center, true);
            UiKit.MakeClickable(b, click, Color.white); return c;
        }

        void Light(int at)
        {
            if (lit == at) return;
            lit = at;
            for (int i = 0; i < chips.Length; i++) chips[i].button.SetColors(i == at ? K.labChipOnFill : K.labChipFill, i == at ? K.gold : K.labChipRim);
        }

        /// <summary>Scrolls to a section by the name on its chip (see Chips) and lights that chip. The panel must be open. False for a name there is none of.</summary>
        public bool JumpTo(string chip)
        {
            int at = System.Array.IndexOf(Chips, chip); if (at < 0 || !Visible) return false;
            Jump(at); return true;
        }

        void Jump(int at)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(Card); LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);   // the panel may have opened this frame
            scroll.StopMovement();
            jumpedTo = Mathf.Clamp(Top(at), 0, MaxScroll());
            scroll.content.anchoredPosition = new Vector2(scroll.content.anchoredPosition.x, jumpedTo);
            Light(at);
        }

        float MaxScroll() => Mathf.Max(0, scroll.content.rect.height - scroll.viewport.rect.height);
        // How far down the list a section starts.
        float Top(int at) { var r = heads[at].rt; return -r.anchoredPosition.y - r.rect.height * (1 - r.pivot.y); }

        // The lit chip follows the scroll. The last sections can never reach the top of the list, so over the last screenful
        // the line that decides moves from the top of the view to its bottom. A chip that was tapped stays lit until the list moves on.
        void Follow()
        {
            if (heads[0] == null) return;
            float y = scroll.content.anchoredPosition.y, view = scroll.viewport.rect.height;
            if (jumpedTo >= 0) { if (Mathf.Abs(y - jumpedTo) < 4) return; jumpedTo = -1; }
            float line = y + 40 + view * Mathf.Clamp01(1 - (MaxScroll() - y) / Mathf.Max(1, view));
            int at = 0; for (int i = 1; i < heads.Length; i++) if (Top(i) <= line) at = i;
            Light(at);
        }

        static void Part(RectTransform content, string name) => UiParts.Text(content, name, K.rowHelpFont, K.gold, true);

        int SwitchesOn(int section) { int n = 0; foreach (var i in inSection[section]) if (i.kind == SettingKind.Toggle && Store.GetBool(i.key)) n++; return n; }

        // "1 on" where the switches are tests, "0 of 2" for contracts, else how many things the section has.
        void Counts()
        {
            for (int i = 0; i < Chips.Length; i++)
            {
                int on = SwitchesOn(i), all = i == Tutorial ? 2 : i == Previews ? previews : i == Testing ? inSection[i].Count + FightCheats.All.Length + 2 : inSection[i].Count;
                chips[i].count.text = i == Contracts ? on + " of " + Data.ConMax : (i == Rules || i == Look || i == Testing) && on > 0 ? on + " on" : i == Abilities && AbilitiesChanged() > 0 ? AbilitiesChanged() + " changed" : all.ToString();
            }
            heads[Abilities].SetCount(inSection[Abilities].Count + " heroes, " + AbilitiesChanged() + " changed");
            heads[Rules].SetCount(inSection[Rules].Count + " switches, " + SwitchesOn(Rules) + " on");
            heads[Contracts].SetCount(SwitchesOn(Contracts) + " of " + Data.ConMax + " chosen");
        }

        // ---------------------------------------------------------------- buttons

        // Tutorial: play it again now, or forget it (and the hints) so the next launch starts with it like a first launch.
        UiButton resetBtn;
        void TutorialButtons(RectTransform content)
        {
            var row = UiParts.RowBox(content, "TutorialRow");
            Small(row, "Replay tutorial", () => app.ReplayTutorial()).rt.name = "ReplayTutorial";
            resetBtn = Small(row, "Reset first run", () => { app.ResetFirstRun(); resetBtn.SetLabel("First run reset"); });
            resetBtn.rt.name = "ResetFirstRun";
        }

        // Testing: the fight buttons (the pause menu shows the same ones with the switch above on), the tutorial from a clean
        // first run, and a fresh install. Erasing takes two taps, and the button goes back to its first words when the Lab opens.
        UiButton wipeBtn; bool wipeArmed;
        const string WipeLabel = "Erase all saved data", WipeAsk = "Tap again to erase";
        void TestingButtons(RectTransform content)
        {
            UiParts.Text(content, "These change the fight you paused, then go back to it. A fight you use one in saves no best and no feat.", K.smallFont, K.ink2);
            FightTestButtons(content, app);
            UiParts.Text(content, "Restart tutorial forgets the tutorial and the hints, then starts it. Erase puts settings, team, bests, feats and the tutorial back to a first launch.", K.smallFont, K.ink2);
            var row = UiParts.RowBox(content, "TestingRow");
            Small(row, "Restart tutorial", () => app.RestartTutorial()).rt.name = "RestartTutorial";
            wipeBtn = UiParts.Button(row, WipeLabel, UiStyle.Danger, () =>
            {
                if (!wipeArmed) { wipeArmed = true; wipeBtn.SetLabel(WipeAsk); return; }
                wipeArmed = false; wipeBtn.SetLabel(WipeLabel); app.ResetEverything();
            }, null, true);
            wipeBtn.rt.name = "EraseAll";
        }

        /// <summary>One small button per test change of the fight, three to a row. Each does nothing without a running fight.</summary>
        internal static void FightTestButtons(Transform parent, HeroesApp app)
        {
            RectTransform row = null; int n = 0;
            foreach (var cheat in FightCheats.All)
            {
                if (n++ % 3 == 0) row = UiParts.RowBox(parent, "TestRow", 12);
                var c = cheat;
                Small(row, FightCheats.Label(c), () => app.RunCheat(c)).rt.name = "Test-" + c;
            }
            for (; n % 3 != 0; n++) UiKit.Le(UiKit.Rect(row, "Gap").gameObject, minW: 0, prefW: 0, flexW: 1);
        }

        static UiButton Small(Transform row, string label, System.Action click) => UiParts.Button(row, label, UiStyle.Secondary, click, null, true);

        /// <summary>Every ability kind a hero has, in hero order, once each, then the kinds of the old ability set, which stay in the game.</summary>
        public static List<string> PreviewKinds()
        {
            var l = new List<string>();
            foreach (var col in Data.Heroes) foreach (var h in col) if (h.Sp != null && !l.Contains(h.Sp.Kind)) l.Add(h.Sp.Kind);
            foreach (var k in AbilitySets.OldKinds()) if (!l.Contains(k)) l.Add(k);
            return l;
        }

        // The ability players know a kind by: the one of the first hero who has it.
        static string AbilityName(string kind)
        {
            foreach (var col in Data.Heroes) foreach (var h in col) if (h.Sp != null && h.Sp.Kind == kind && !string.IsNullOrEmpty(h.Sp.Name)) return h.Sp.Name;
            return AbilitySets.FindOld(kind, out _, out var old) ? old.Name : kind;
        }

        // One button per ability kind; it closes the menus and plays that cutscene on a stand-in hero. With no fight running
        // (boss select) a quiet stand-in fight starts behind the panel first, and the Lab comes back when the preview ends.
        int previews;
        void PreviewButtons(RectTransform content)
        {
            var kinds = PreviewKinds(); RectTransform row = null; int n = 0;
            heads[Previews].SetCount(kinds.Count + " cutscenes");
            foreach (var kind in kinds)
            {
                if (n++ % 3 == 0) row = UiParts.RowBox(content, "PreviewRow", 12);
                string k = kind;
                var b = Small(row, "", () => app.RunPreview(h => h.PreviewCutscene(k))); b.rt.name = "Preview-" + k;
                b.label.fontSizeMax = K.labPreviewFont;
                b.SetLabel(AbilityName(k) + "\n<size=" + UiTheme.Fmt(K.smallFont) + ">" + UiKit.Tint(k, K.ink3) + "</size>");
            }
            for (; n % 3 != 0; n++) UiKit.Le(UiKit.Rect(row, "Gap").gameObject, minW: 0, prefW: 0, flexW: 1);   // keeps the last row in the same three columns
            row = UiParts.RowBox(content, "PreviewRowAll");
            Small(row, "Play every cutscene", () => app.RunPreview(h => h.PreviewAllCutscenes()));
            Small(row, "Finisher", () => app.RunPreview(h => h.PreviewCutscene("finisher")));

            UiParts.Section(content, "Boss attack preview");
            row = UiParts.RowBox(content, "PreviewRowBoss", 12);
            var attacks = new[] { "strike", "sweep", "open", "piece" }; var names = new[] { "Strike", "Sweep", "Dazed", "Piece" };
            for (int i = 0; i < attacks.Length; i++) { string k = attacks[i]; Small(row, names[i], () => app.RunPreview(h => h.PreviewBossAttack(k))).rt.name = "PreviewBoss-" + k; }
            previews = kinds.Count + 2 + attacks.Length;
        }

        // ---------------------------------------------------------------- the ability switch

        // One row per hero with variants: its name, a choice between its own ability and each variant, and under the choice
        // one sentence on the ability chosen. Built here and not in SettingRowSet because of that sentence.
        readonly List<System.Action> abilityRows = new List<System.Action>();
        void AbilityRow(RectTransform content, SettingInfo info)
        {
            string key = info.key, hero = info.label;
            var values = info.choices ?? new string[0]; var names = new string[values.Length];
            for (int j = 0; j < values.Length; j++)
                names[j] = AbilityChoices.LabelOf(info, j, AbilityChoices.KitLab(Store));
            TextMeshProUGUI line = null;
            var row = UiParts.ChoiceRow(content, key, hero, "", values, names, Store.GetString(key), v => { Store.SetString(key, v); line.text = AbilityChoices.DescribeOf(key, v, AbilityChoices.KitLab(Store)); });
            row.rt.name = "Ability-" + key;
            line = UiParts.Text(row.rt, AbilityChoices.DescribeOf(key, row.Current, AbilityChoices.KitLab(Store)), K.rowHelpFont, K.ink2);
            abilityRows.Add(() =>
            {
                var lab = AbilityChoices.KitLab(Store); row.Set(Store.GetString(key)); line.text = AbilityChoices.DescribeOf(key, row.Current, lab);
                for (int j = 0; j < values.Length; j++) row.choice.options[j].label.text = AbilityChoices.LabelOf(info, j, lab);
            });
        }

        int AbilitiesChanged() { int n = 0; foreach (var i in inSection[Abilities]) { var v = Store.GetString(i.key); if (!string.IsNullOrEmpty(v) && v != HeroesSettings.AbilityDefault) n++; } return n; }

        protected override void OnShow()
        {
            Refresh(); if (resetBtn != null) resetBtn.SetLabel("Reset first run");
            wipeArmed = false; if (wipeBtn != null) wipeBtn.SetLabel(WipeLabel);
        }
        public void Refresh() { if (rows == null) return; rows.Refresh(); foreach (var r in abilityRows) r(); Counts(); }
    }
}
