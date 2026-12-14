using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// "Pick your team": the boss button, the rules text, one row of hero cards per colour (or the free-pick lineup when Free picks is
    /// on), the contracts row, the mode buttons, then power, Random team, Daily fight, Fight and Back to the fight.
    /// </summary>
    public sealed class TeamPickScreen : MenuScreen
    {
        public const string RulesText = "Beat the boss. One hero for each colour. A match makes that colour's hero hit the boss for its ATK: x2 for 4 gems, x3 for 5 or more, and +15% for each step of a chain. A line of 4 leaves a blast gem (clears its row and column when matched); a line of 5 leaves a prism (shatters every gem of its colour). Matches fill the hero's bar; a full bar fires its ability. The boss acts on your moves: it attacks every few moves, so take your time. Rarer heroes are stronger but cost more team power.";
        public const string ShapesText = " Spell shapes: line a colour up as a 2x2 square (heals), an L (hits) or a T (shields) and that colour's hero casts it on top of the match.";

        ScrollRect scroll; RectTransform list; UiButton bossBtn, fightBtn, backBtn;
        TextMeshProUGUI power; bool contractsOpen;
        int inspC = -1, inspI = -1;

        /// <summary>The hero whose splash is the panel backdrop: the last one tapped, else the first picked hero that has a splash.</summary>
        public void Inspect(int c, int i) { inspC = c; inspI = i; }

        Sprite BackdropSplash()
        {
            if (inspC >= 0 && inspC < Data.Heroes.Length && inspI >= 0 && inspI < Data.Heroes[inspC].Length)
            {
                var a = HeroArtLibrary.HeroArt(Data.Heroes[inspC][inspI].Name);
                if (a != null && a.splash != null) return a.splash;
            }
            bool free = Store.GetBool("freepick");
            for (int s = 0; s < 5; s++)
            {
                int c = free ? app.FreeTeam[s][0] : s, i = free ? app.FreeTeam[s][1] : app.PickTeam[s];
                if (c < 0 || c >= Data.Heroes.Length || i < 0 || i >= Data.Heroes[c].Length) continue;
                var a = HeroArtLibrary.HeroArt(Data.Heroes[c][i].Name);
                if (a != null && a.splash != null) return a.splash;
            }
            return null;
        }

        public TeamPickScreen(HeroesApp app) : base(app) { }

        public override void Build(RectTransform frame)
        {
            MakeModal(frame, "TeamPick", "Pick your team", true);
            bossBtn = UiKit.Button(Card, "", T, false, () => app.OpenBossSelect(), T.buttonHeight, T.fontBody);
            list = ScrollArea(out scroll);
            UiKit.ScrollFade(scroll, T.panel);   // a row cut by the bottom edge fades out instead of stopping mid-line
            power = UiKit.Text(Card, "", T.fontBody, T.text, TextAlignmentOptions.Center);
            var row = UiKit.HBox(Card, "Row", T.spacing);
            // A horizontal group with child force-expand height reports flexible height 1 to its parent, which split the spare room with the hero list. Pin it to the button height.
            UiKit.Le(row.gameObject, minH: T.buttonHeight, prefH: T.buttonHeight, flexH: 0);
            var rnd = UiKit.Button(row, "Random team", T, false, () => app.RandomizeTeam()); UiKit.Le(rnd.rt.gameObject, minH: T.buttonHeight, flexW: 1);
            var day = UiKit.Button(row, "Daily fight", T, false, () => app.StartDaily()); UiKit.Le(day.rt.gameObject, minH: T.buttonHeight, flexW: 1);
            fightBtn = UiKit.Button(Card, "Fight", T, true, () => app.StartFightNow());
            backBtn = UiKit.Button(Card, "Back to the fight", T, false, () => app.BackToFight());
        }

        protected override void OnShow() { Rebuild(); }

        public void Rebuild()
        {
            if (list == null) return;
            float y = list.anchoredPosition.y;
            UiKit.Clear(list);
            bool free = Store.GetBool("freepick");
            SetBackdrop(BackdropSplash(), 0.78f);   // 0.6 left the rules text unreadable over bright splashes

            if (!free)
                Muted(list, RulesText + (Store.GetBool("shapes") ? ShapesText : ""));
            else
                BuildFreeLineup();

            bool wants = Store.GetBool("wants"), bonds = Store.GetBool("bonds");
            for (int c = 0; c < Data.Heroes.Length; c++)
            {
                var head = UiKit.Text(list, Data.Cols[c].Name.ToUpperInvariant(), T.fontSmall, T.Element(c), TextAlignmentOptions.BottomLeft, FontStyles.Bold);
                UiKit.Le(head.gameObject, minH: 66);
                var heroes = new List<int>();
                for (int i = 0; i < Data.Heroes[c].Length; i++) { if (i >= 3 && !free) continue; heroes.Add(i); }
                int per = Mathf.Max(1, T.heroesPerRow);
                for (int k = 0; k < heroes.Count; k += per)
                {
                    var rowBox = UiKit.HBox(list, "Heroes", T.spacing, 0, TextAnchor.UpperLeft);
                    rowBox.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
                    for (int j = k; j < k + per && j < heroes.Count; j++) HeroCard(rowBox, c, heroes[j], free, wants, bonds);
                }
            }

            BuildContracts();
            BuildModes();
            var tools = UiKit.HBox(list, "Tools", T.spacing);
            var st = UiKit.Button(tools, "Settings", T, false, () => app.OpenSettings()); UiKit.Le(st.rt.gameObject, minH: T.buttonHeight, flexW: 1);
            var lb = UiKit.Button(tools, "Lab and advanced", T, false, () => app.OpenLab()); UiKit.Le(lb.rt.gameObject, minH: T.buttonHeight, flexW: 1);

            bossBtn.SetLabel("Boss: " + app.BossName() + " (change)");
            power.text = "Team power " + Data.TeamCost(app.CurrentTeam());
            fightBtn.SetLabel(app.MidFight ? "Restart" : "Fight");
            backBtn.SetActive(app.MidFight);
            LayoutRebuilder.ForceRebuildLayoutImmediate(list);
            list.anchoredPosition = new Vector2(0, y);
        }

        void BuildFreeLineup()
        {
            var box = UiKit.HBox(list, "Lineup", 8);
            for (int s = 0; s < 5; s++)
            {
                int slot = s; int c = app.FreeTeam[s][0], p = app.FreeTeam[s][1];
                var H = Data.Heroes[c][p];
                bool cur = slot == app.FreeCur, pend = slot == app.FreePend;
                var b = UiKit.Button(box, "<b>" + UiKit.Tint(H.Name.Split(' ')[0], T.Element(c)) + "</b>\n<size=70%>" + UiKit.Tint(Data.Cols[c].Name, T.textMuted) + "</size>", T, false, () => app.TapSlot(slot), T.rowHeight, T.fontSmall, TextAlignmentOptions.Center, 4);
                UiKit.Le(b.rt.gameObject, minW: 0, minH: T.rowHeight, flexW: 1);
                b.SetColors(pend ? T.cardSelected : T.card, pend ? Color.white : cur ? T.accent : T.Element(c));
            }
            bool need = new HashSet<int> { app.FreeTeam[0][0], app.FreeTeam[1][0], app.FreeTeam[2][0], app.FreeTeam[3][0], app.FreeTeam[4][0] }.Count < 5;
            Muted(list, !string.IsNullOrEmpty(app.FreeNote) ? app.FreeNote :
                "Five heroes, left to right is the column order. Tap two of them to swap places. Tap a hero below to fill the dashed slot."
                + (need ? " Heroes of one colour share its matches; a colour nobody has makes a random hero attack, with no charge." : ""));
        }

        /// <summary>The ability text with its numbers filled in. Data.SpText prints non-whole numbers as hex, so this formats them itself.</summary>
        public static string AbilityText(HeroDef h)
        {
            return h.Sp.Text.Replace("#hit", FightText.Num(h.Sp.Hit)).Replace("#pow", FightText.Num(h.Sp.Pow));
        }

        void HeroCard(Transform parent, int c, int i, bool free, bool wants, bool bonds)
        {
            var H = Data.Heroes[c][i];
            bool on = free ? app.IsInFreeTeam(c, i) : app.PickTeam[c] == i;
            var edgeCol = on ? T.Element(c) : new Color(T.Rarity(H.R).r, T.Rarity(H.R).g, T.Rarity(H.R).b, 0.4f);
            var rt = UiKit.Card(parent, "Hero", on ? T.cardSelected : T.card, edgeCol, T.cardCorner, T.borderWidth, out var edge, out var fill);
            var h = UiKit.Horz(rt, T.spacing, T.padding * 0.5f + T.borderWidth, TextAnchor.UpperLeft); h.childForceExpandHeight = false;
            UiKit.Le(rt.gameObject, minH: T.rowHeight, flexW: 1);
            var btn = rt.gameObject.AddComponent<Button>(); btn.targetGraphic = fill;
            var cb = btn.colors; cb.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f); btn.colors = cb;
            UiPress.On(btn);
            int cc = c, ii = i;
            btn.onClick.AddListener(() => { Inspect(cc, ii); app.TapHero(cc, ii); });

            var art = HeroArtLibrary.HeroArt(H.Name);
            if (art != null && art.bust != null)
            {
                var im = UiKit.Img(rt, "Bust", Color.white); im.sprite = art.bust; im.preserveAspect = true;
                UiKit.Le(im.gameObject, minW: T.bustSize, minH: T.bustSize, prefW: T.bustSize, prefH: T.bustSize, flexW: 0);
            }
            else
            {
                var im = UiKit.Img(rt, "Bust", new Color(T.Element(c).r, T.Element(c).g, T.Element(c).b, 0.35f), UiKit.Rounded(T.cardCorner));
                UiKit.Le(im.gameObject, minW: T.bustSize * 0.6f, minH: T.bustSize * 0.6f, prefW: T.bustSize * 0.6f, prefH: T.bustSize * 0.6f, flexW: 0);
                var ini = UiKit.Text(im.transform, H.Name.Substring(0, 1), T.fontHeading, T.Element(c), TextAlignmentOptions.Center, FontStyles.Bold);
                UiKit.Stretch(ini.rectTransform);
            }

            var box = UiKit.VBox(rt, "Text", 4); UiKit.Le(box.gameObject, flexW: 1);
            UiKit.Text(box, Data.Rar[H.R].Name.ToUpperInvariant() + " \u00B7 " + Data.Rar[H.R].Cost, T.fontHelp, T.Rarity(H.R), TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UiKit.Text(box, H.Name, T.fontBody, T.Element(c), TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UiKit.Text(box, "HP " + FightText.Num(H.Hp) + " \u00B7 ATK " + FightText.Num(H.Atk) + " \u00B7 bar " + FightText.Num(H.Need), T.fontHelp, T.textMuted);
            UiKit.Text(box, "<b>" + H.Sp.Name + "</b>: " + AbilityText(H), T.fontHelp, T.text);
            if (wants && !string.IsNullOrEmpty(H.Want) && Data.Wants.TryGetValue(H.Want, out var w)) UiKit.Text(box, "Wants: " + w.Short, T.fontHelp, T.accent);
            if (bonds) UiKit.Text(box, "Bond: " + Data.PartnerOf(c, i).Name, T.fontHelp, T.accent);
            bool done = Store.HasFeat(H.Name);
            UiKit.Text(box, (done ? T.starFull + " Feat done: " : "Feat: ") + Data.FeatTxt[i % 3], T.fontHelp, T.accent);
        }

        void BuildContracts()
        {
            var chosen = Store.Contracts();
            string head = "Contracts (" + (chosen.Length > 0 ? chosen.Length + " chosen, score +" + 25 * chosen.Length + "%" : "none") + ")";
            var b = UiKit.Button(list, (contractsOpen ? "v  " : ">  ") + head, T, false, () => { contractsOpen = !contractsOpen; Rebuild(); }, T.buttonHeight, T.fontBody, TextAlignmentOptions.Left);
            if (!contractsOpen) return;
            var set = new SettingRowSet(app);
            foreach (var c in Data.Contracts) { var info = Store.Defaults.Info(c.Key); if (info != null) set.Add(list, info); }
            set.Refresh();
        }

        void BuildModes()
        {
            if (!Store.GetBool(HeroesSettings.TimedButton)) return;
            bool timed = Store.GetString(HeroesSettings.Mode) == "timed";
            var row = UiKit.HBox(list, "Modes", T.spacing);
            var m = UiKit.Button(row, "Boss acts per move", T, !timed, () => Store.SetString(HeroesSettings.Mode, "moves"), T.buttonHeight, T.fontSmall); UiKit.Le(m.rt.gameObject, minH: T.buttonHeight, flexW: 1);
            var tm = UiKit.Button(row, "Boss acts every " + FightText.Num(Data.TickS) + " s", T, timed, () => Store.SetString(HeroesSettings.Mode, "timed"), T.buttonHeight, T.fontSmall); UiKit.Le(tm.rt.gameObject, minH: T.buttonHeight, flexW: 1);
        }
    }
}
