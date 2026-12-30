using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// What a boss does: its painting with the name and pills, how it attacks, its mega, the daze meter (with the switch on)
    /// and what it does to the board. Opened by a tap on the boss in a fight, or on a boss picture on the team screen. The
    /// words come from MenuText, the numbers and switches from the fight. A long text scrolls.
    /// </summary>
    public sealed class BossInfoModal : MenuScreen
    {
        BossDef boss; Lab lab; ICollection<string> contracts; bool timed; int megaNeed, runAt, runOf; List<string> team;
        RectTransform art, picture, pills, list; ScrollRect scroll; Image fade; RectTransform more; TextMeshProUGUI title;
        public BossInfoModal(HeroesApp app) : base(app) { }

        static MenuTuning K => Tuning<MenuTuning>.I;

        public override void Build(RectTransform frame)
        {
            var k = K; MakePanel(frame, "BossInfo", null);
            int rim = Mathf.RoundToInt(UiArt.Panel != null ? k.panelArtRim : 2), side = Mathf.RoundToInt(k.infoPad);
            UiKit.Vert(Card, 0, 0).padding = new RectOffset(rim, rim, rim, 0);

            art = UiKit.Rect(Card, "Art"); UiKit.Le(art.gameObject, minH: k.infoArtHeight, prefH: k.infoArtHeight, flexW: 1, flexH: 0);
            var low = UiKit.Img(art, "Fade", UiParts.PanelColour); low.sprite = UiKit.FadeDown(); UiKit.Stretch(low.rectTransform); low.rectTransform.anchorMax = new Vector2(1, 0.75f); low.rectTransform.localScale = new Vector3(1, -1, 1);   // solid at the bottom
            var head = UiKit.VBox(art, "Head", 12, 0, TextAnchor.LowerLeft); UiKit.Stretch(head, side, 0, side, 20);
            title = UiParts.Text(head, "", k.titleFont, k.white, true, oneLine: true);
            pills = UiParts.RowBox(head, "Pills", 12);

            var inner = UiKit.VBox(Card, "Inner", k.panelGap); inner.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(side, side, 0, side); UiKit.Le(inner.gameObject, flexW: 1, flexH: 0);
            list = UiParts.ScrollList(inner, "Scroll", k.infoGap, out scroll);
            fade = UiKit.ScrollFade(scroll, UiParts.PanelColour);
            more = MoreMark(inner); scroll.onValueChanged.AddListener(_ => ShowMore());
            UiParts.Button(inner, "Close", UiStyle.Primary, () => app.CloseBossInfo());
        }

        /// <summary>The boss of a running fight. Call before Show.</summary>
        public void Present(Game g) { team = g.lab.heropieces ? TeamOf(g) : null; Set(g.boss.D, g.lab, g.con, g.mode == "timed", g.boss.MegaNeed, g.single ? 0 : g.stage + 1, g.fights.Length); }

        /// <summary>A boss before the fight, with the switches and contracts the next fight would have. runAt: its place in a fight of runOf bosses, 0 for a single fight.</summary>
        public void Present(BossDef d, GameOptions next, int runAt, int runOf)
        {
            // the rules decide who is on the team (Free picks, missing picks), so ask them
            team = next.Lab != null && next.Lab.heropieces ? TeamOf(Rules.NewGame(next)) : null;
            Set(d, next.Lab ?? new Lab(), next.Contracts ?? new string[0], next.Mode == "timed", 0, runAt, runOf);
        }

        static List<string> TeamOf(Game g) { var l = new List<string>(); foreach (var h in g.team) l.Add(h.Name); return l; }

        void Set(BossDef d, Lab l, ICollection<string> con, bool t, int need, int at, int of)
        {
            boss = d; lab = l; contracts = con; timed = t; megaNeed = need; runAt = at; runOf = of;
            if (Visible) Fill();
        }

        // Filled when the screen is on: text has no size while its screen is off.
        protected override void OnShow() { Fill(); }

        void Fill()
        {
            if (boss == null) return;
            var k = K; var d = boss;
            if (picture != null) { picture.SetParent(null, false); Object.Destroy(picture.gameObject); picture = null; }
            var lib = HeroArtLibrary.BossArt(d.Name); var sprite = lib == null ? null : lib.splash != null ? lib.splash : lib.bg;
            if (sprite != null)
            {
                int i = System.Array.FindIndex(Data.Bosses, x => x.Name == d.Name); float focus = i >= 0 && i < k.infoArtFocus.Length ? k.infoArtFocus[i] : 0.2f;
                picture = UiKit.CoverImage(art, "Picture", sprite, Color.white); picture.SetAsFirstSibling();
                ((RectTransform)picture.GetChild(0)).pivot = new Vector2(0.5f, 1 - focus);
            }
            title.text = d.Name;
            UiKit.Clear(pills);
            string resists = MenuText.Resists(d);
            UiParts.ElementPill(pills, d.El, Data.Cols[d.El].Name + " boss", lab.elements ? "weak to " + MenuText.Weak(d) : null);
            if (lab.elements && resists.Length > 0) UiParts.Pill(pills, "Resists " + resists, k.ink2);
            if (runAt > 0) UiParts.Pill(pills, "Boss " + runAt + " of " + runOf);

            UiKit.Clear(list);
            int sooner = contracts.Contains("sooner") ? 1 : 0;
            bool wall = Rules.WallOn(lab, d), lure = Rules.LureOn(lab, d), curtain = Rules.CurtainOn(lab, d), names = Rules.NamesOn(lab, d);   // Lab 'icewall', 'lure', 'curtain'
            bool pieces = lab.pieces && !lure && !curtain && !names;   // the swarm and the curtains take the place of the boss's pieces
            // a chapter fight gives the boss a pattern of its own and holds things back, so its written traits would not be true
            bool own = System.Array.IndexOf(Data.Bosses, d) < 0; if (lab.nochill) { d = d.Clone(); d.ChillThaw = 0; }
            var traits = own ? new List<string>() : MenuText.Traits(d, sooner, lab.counter || wall || lure || curtain || names, Rules.RootsOn(lab, d), pieces);
            if (traits.Count > 0) { UiParts.Section(list, "In short"); foreach (var s in traits) Para(s); }
            UiParts.Section(list, "How it attacks");
            Chips(MenuText.Attacks(d, pieces));
            foreach (var s in MenuText.AttackLines(d, pieces, sooner, timed)) Para(s);
            if (d.Mega != null && !lab.nomega) { UiParts.Section(list, "Mega: " + d.Mega.Name); Para(MenuText.MegaLine(d, megaNeed, sooner, timed, lab.counter, Rules.RootsOn(lab, d), Rules.SpreadOn(lab, d), wall, lure, curtain, names)); }
            if (lab.@break) { UiParts.Section(list, "Daze meter"); Para(MenuText.DazeLine(d, lab.elements, wall, lure, curtain, names)); }
            var board = MenuText.BoardLines(d, pieces, wall);
            if (board.Count > 0) { UiParts.Section(list, "On the board"); foreach (var b in board) BoardRow(b); }
            var words = MenuText.Words(d, pieces);
            if (words.Count > 0) { UiParts.Section(list, "What the words mean"); foreach (var w in words) BoardRow(w); }
            if (lab.heropieces && team != null) { UiParts.Section(list, "Hero pieces"); PieceRows(); }
            MenuSheet.FitList(Card, scroll, fade, k.panelTallHeight - k.infoArtHeight - k.primaryHeight - k.panelGap - k.infoPad - 2 * k.panelArtRim);
            scroll.verticalNormalizedPosition = 1; ShowMore();
        }

        // A long page only looks cut off, so a small "More" with an arrow sits on the bottom edge until the end is in view.
        // It lets drags through to the list.
        RectTransform MoreMark(RectTransform host)
        {
            var k = K; var strip = UiKit.Rect(host, "More"); strip.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            strip.SetSiblingIndex(fade.transform.GetSiblingIndex() + 1);   // over the fade
            var follow = strip.gameObject.AddComponent<UiEdgeFollow>(); follow.target = (RectTransform)scroll.transform; follow.height = k.infoMoreHeight; follow.Place();
            var pill = UiKit.Img(strip, "Pill", k.infoMoreFill, UiKit.Rounded(Mathf.RoundToInt(k.infoMoreHeight * 0.5f))); pill.raycastTarget = false;
            var r = pill.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(k.infoMoreWidth, k.infoMoreHeight);
            var rim = UiKit.Img(r, "Rim", k.gold, UiParts.Ring(Mathf.RoundToInt(k.infoMoreHeight * 0.5f), 2)); rim.raycastTarget = false; UiKit.Stretch(rim.rectTransform);
            var words = UiParts.Text(r, "More", k.smallFont, k.gold, true, TextAlignmentOptions.Center, true); words.raycastTarget = false; UiKit.Stretch(words.rectTransform, 0, 0, k.infoMoreIcon, 0);
            var icon = UiParts.Icon(r, UiIcon.Chevron, k.infoMoreIcon); icon.raycastTarget = false;
            var ir = icon.rectTransform; ir.anchorMin = ir.anchorMax = new Vector2(1, 0.5f); ir.pivot = new Vector2(0.5f, 0.5f); ir.anchoredPosition = new Vector2(-k.infoMoreHeight * 0.75f, 0); ir.localEulerAngles = new Vector3(0, 0, -90);
            return strip;
        }

        void ShowMore()
        {
            float below = scroll.content.rect.height - scroll.viewport.rect.height - scroll.content.anchoredPosition.y;
            more.gameObject.SetActive(scroll.vertical && below > Tuning<UiKitTuning>.I.scrollFade);   // the last fade's height is empty space
        }

        // how the pieces work, then each hero's power with its painted mark in the hero's element colour
        void PieceRows()
        {
            var k = K; var lines = MenuText.PieceLines(team, x => PowerOf(x), lab.specialcombo); Para(lines[0]); int n = 1;
            foreach (var name in team)
            {
                var p = PowerOf(name); if (p == null || n >= lines.Count) continue;
                var row = UiParts.RowBox(list, "Piece-" + p.Key, 18, TextAnchor.UpperLeft);
                UiParts.PieceMark(row, name, p.Key, k.infoIcon, ElementOf(name));
                var t = UiParts.Text(row, lines[n++], k.bodyFont, k.ink); UiKit.Le(t.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0);
            }
        }

        // a chapter fight plays every piece as it is in the data, whatever the Lab has picked
        PiecePowerDef PowerOf(string hero) => app.ChapterFightOn != null && app.MidFight || app.ChapterPickFor != null ? Data.PiecePowerOf(hero) : AbilityChoices.PieceOf(hero, Store);

        static int ElementOf(string hero)
        {
            for (int c = 0; c < Data.Heroes.Length; c++) foreach (var h in Data.Heroes[c]) if (h.Name == hero) return c;
            return 0;
        }

        void Para(string s) { UiParts.Text(list, s, K.bodyFont, K.ink); }

        // The attack order as chips, then the mega. They wrap onto a second row when the order is long.
        void Chips(List<string> kinds)
        {
            var k = K; float room = k.panelWidth - 2 * (k.infoPad + k.panelArtRim), x = 0; const float gap = 10;
            RectTransform row = null;
            void Next(float w) { if (row == null || x + gap + w > room) { row = UiParts.RowBox(list, "Attacks", gap); x = w; } else x += gap + w; }
            foreach (var kind in kinds)
            {
                string icon = kind == "piece" ? boss.Pieces[0] : kind == "veil" ? MenuText.VeilIcon : kind;
                Next(ChipWidth(MenuText.KindName(kind))); Chip(row, icon, MenuText.KindName(kind), false);
            }
            if (boss.Mega == null || lab.nomega) return;
            string every = "every " + Data.MegaEvery + "th";
            float words = Width(every, k.smallFont, false);
            Next(words + gap + ChipWidth("Mega"));
            UiParts.Text(row, every, k.smallFont, k.ink2, oneLine: true); Chip(row, "mega", "Mega", true);
        }

        TextMeshProUGUI ruler;
        float Width(string s, float size, bool bold)
        {
            if (ruler == null) { ruler = UiParts.Text(Root, "", size, Color.clear, oneLine: true); ruler.gameObject.name = "Ruler"; }
            ruler.fontSize = size; ruler.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal; return ruler.GetPreferredValues(s).x;
        }
        float ChipWidth(string s) => 14 + K.chipIcon + 8 + Width(s, K.bodyFont, true) + 18;

        static void Chip(Transform row, string icon, string name, bool mega)
        {
            var k = K; var im = UiKit.Img(row, "Chip", mega ? k.chipMegaFill : k.chipFill, UiKit.Rounded(16)); var rt = im.rectTransform;
            var h = UiKit.Horz(rt, 8, 0); h.childForceExpandHeight = false; h.padding = new RectOffset(14, 18, 0, 0); UiKit.Le(rt.gameObject, minH: k.chipHeight, prefH: k.chipHeight, flexW: 0, flexH: 0);
            var line = UiKit.Img(rt, "Rim", mega ? k.chipMegaRim : k.chipRim, UiParts.Ring(16, 2)); line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; UiKit.Stretch(line.rectTransform);
            UiParts.KindIcon(rt, icon, k.chipIcon, k.chipInk);
            UiParts.Text(rt, name, k.bodyFont, mega ? k.white : k.chipInk, true, oneLine: true);
        }

        void BoardRow(MenuText.BoardLine b)
        {
            var k = K; var row = UiParts.RowBox(list, "Board-" + b.Name, 18, TextAnchor.UpperLeft);
            UiParts.KindIcon(row, b.Icon, k.infoIcon, k.boardInk);
            var box = UiKit.VBox(row, "Text", 0); UiKit.Le(box.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0);
            UiParts.Text(box, b.Name, k.infoNameFont, k.boardInk, true); UiParts.Text(box, b.Text, k.bodyFont, k.ink);
        }
    }
}
