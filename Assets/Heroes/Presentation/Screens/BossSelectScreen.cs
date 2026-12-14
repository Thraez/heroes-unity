using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// "Pick a boss": one button per boss (name in its colour, an element tag when Elements is on, its line, its two trait lines and
    /// a strong and weak line when Elements is on) and "All three in a row". Choosing one opens the team screen.
    /// </summary>
    public sealed class BossSelectScreen : MenuScreen
    {
        RectTransform list; ScrollRect scroll;
        public BossSelectScreen(HeroesApp app) : base(app) { }

        public override void Build(RectTransform frame)
        {
            MakeModal(frame, "BossSelect", "Pick a boss", true);
            Muted(Card, "Fight one boss, or all three in a row. Open the Lab below to switch on elements and set hero level and rank.");
            list = ScrollArea(out scroll);
            var row = UiKit.HBox(Card, "SettingsRow", 12);
            // Same pin as TeamPickScreen: a force-expand row reports flexible height and took half the modal from the list.
            UiKit.Le(row.gameObject, minH: T.buttonHeight, prefH: T.buttonHeight, flexH: 0);
            var sb = UiKit.Button(row, "Settings", T, false, () => app.OpenSettings());
            var lb = UiKit.Button(row, "Lab and advanced", T, false, () => app.OpenLab());
            UiKit.Le(sb.rt.gameObject, flexW: 1); UiKit.Le(lb.rt.gameObject, flexW: 1);
            Rebuild();
        }

        /// <summary>"Strong: Tide and Sun hit x1.5. Weak: Ember hit x0.75." as the HTML writes it.</summary>
        public static string StrongWeak(BossDef d)
        {
            string Names(double f) { var l = new List<string>(); for (int c = 0; c < Data.Cols.Length; c++) if (Data.ElMul(c, d.El) == f) l.Add(Data.Cols[c].Name); return string.Join(" and ", l); }
            string weak = Names(0.75);
            return "Strong: " + Names(1.5) + " hit x1.5" + (weak.Length > 0 ? ". Weak: " + weak + " hit x0.75." : ".");
        }

        const float BustSize = 150;
        /// <summary>The boss bust at the right of a row, with room kept for it so the text never runs under it. No bust, no change.</summary>
        void AddBust(UiButton b, HeroArtLibrary.Entry art)
        {
            if (art == null || art.bust == null) return;
            var im = UiKit.Img(b.rt, "Bust", Color.white); im.sprite = art.bust; im.preserveAspect = true; im.type = Image.Type.Simple;
            UiKit.Le(im.gameObject).ignoreLayout = true;
            var r = im.rectTransform; r.anchorMin = new Vector2(1, 0.5f); r.anchorMax = new Vector2(1, 0.5f); r.pivot = new Vector2(1, 0.5f);
            r.sizeDelta = new Vector2(BustSize, BustSize); r.anchoredPosition = new Vector2(-(T.borderWidth + 16), 0);
            var v = b.rt.GetComponent<VerticalLayoutGroup>();
            if (v != null) v.padding = new RectOffset(v.padding.left, v.padding.right + (int)BustSize + 16, v.padding.top, v.padding.bottom);
        }

        public void Rebuild()
        {
            if (list == null) return;
            float y = list.anchoredPosition.y;
            UiKit.Clear(list);
            bool el = Store.GetBool("elements");
            // The chosen boss (the first one before any choice) lends its splash to the panel.
            int featured = int.TryParse(Store.GetString(HeroesSettings.Boss), out var fi) && fi >= 0 && fi < Data.Bosses.Length ? fi : 0;
            var fart = HeroArtLibrary.BossArt(Data.Bosses[featured].Name);
            SetBackdrop(fart != null ? fart.splash : null, 0.75f);
            for (int i = 0; i < Data.Bosses.Length; i++)
            {
                int idx = i; var d = Data.Bosses[i];
                var sb = new StringBuilder();
                sb.Append("<b>").Append(UiKit.Tint(d.Name, T.BossName(i))).Append("</b>");
                if (el) sb.Append("   <size=75%><b>").Append(UiKit.Tint(Data.Cols[d.El].Name.ToUpperInvariant(), T.Element(d.El))).Append("</b></size>");
                sb.Append("\n<size=").Append(T.fontHelp).Append(">").Append(UiKit.Tint(d.Line, T.textMuted));
                foreach (var tr in d.Traits) sb.Append('\n').Append(UiKit.Tint(tr, T.textMuted));
                if (el) sb.Append('\n').Append(UiKit.Tint(StrongWeak(d), T.textMuted));
                sb.Append("</size>");
                var b = UiKit.Button(list, sb.ToString(), T, false, () => app.ChooseBoss(idx.ToString()), T.rowHeight, T.fontBody, TextAlignmentOptions.TopLeft);
                if (el) b.edge.color = T.Element(d.El);
                AddBust(b, HeroArtLibrary.BossArt(d.Name));
            }
            var run = UiKit.Button(list, "<b>All three in a row</b>\n<size=" + T.fontHelp + ">" + UiKit.Tint("The full run: the Colossus, the Warden and the Tyrant, one after another.", T.textMuted) + "</size>",
                T, false, () => app.ChooseBoss("run"), T.rowHeight, T.fontBody, TextAlignmentOptions.TopLeft);
            LayoutRebuilder.ForceRebuildLayoutImmediate(list);
            list.anchoredPosition = new Vector2(0, y);
        }
    }
}
