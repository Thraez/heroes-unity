using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>Base of every menu screen: a dimmed full-frame root with one rounded panel in the middle.</summary>
    public abstract class MenuScreen
    {
        protected readonly HeroesApp app;
        protected UiTheme T => app.Theme;
        protected SettingsStore Store => app.Store;
        public RectTransform Root { get; protected set; }
        public RectTransform Card { get; protected set; }
        public bool Visible => Root != null && Root.gameObject.activeSelf;

        protected MenuScreen(HeroesApp app) { this.app = app; }

        public abstract void Build(RectTransform frame);
        protected virtual void OnShow() { }
        /// <summary>The screen was open and has closed: let go of pictures here.</summary>
        protected virtual void OnHide() { }

        /// <summary>Opens the screen. A screen that was closed comes in with the entrance (fade, rise, grow); one already open only redraws.</summary>
        public void Show()
        {
            bool was = Root.gameObject.activeSelf;
            if (!was) CloseSheets();   // a sheet left open when the screen was hidden does not come back with it
            Root.gameObject.SetActive(true); Root.SetAsLastSibling(); OnShow();
            if (!was) Enter(Root, Card);
        }

        // Plays the entrance of a root and the panel in it, or puts both at rest when menus do not move.
        internal static void Enter(RectTransform root, RectTransform panel)
        {
            var e = root.GetComponent<UiEnter>();
            if (e == null)
            {
                e = root.gameObject.AddComponent<UiEnter>(); e.panel = panel;
                e.group = root.GetComponent<CanvasGroup>(); if (e.group == null) e.group = root.gameObject.AddComponent<CanvasGroup>();
            }
            if (MenuMotion.Plays) e.Play(MenuMotion.Reduced); else e.Finish();
        }

        /// <summary>Closes at once (AnyMenuOpen and the pause button read activeSelf right after).</summary>
        public void Hide() { if (!Visible) return; Root.gameObject.SetActive(false); OnHide(); }

        /// <summary>Make the dim root and the panel. tall: a fixed-height panel that holds a scroll area; otherwise the panel grows to fit.</summary>
        protected RectTransform MakeModal(RectTransform frame, string name, string title, bool tall)
        {
            var root = UiKit.Img(frame, name, T.scrim, null, true);
            Root = root.rectTransform; UiKit.Stretch(Root);
            var card = UiKit.Card(Root, "Panel", T.panel, T.panelEdge, T.corner, T.borderWidth);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(T.modalWidth, tall ? T.modalHeight : 0);
            UiKit.Vert(card, T.spacing, T.padding + T.borderWidth);
            if (!tall) UiKit.FitHeight(card);
            Card = card;
            if (!string.IsNullOrEmpty(title)) UiKit.Text(card, title, T.fontTitle, T.text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            Root.gameObject.SetActive(false);
            return card;
        }

        // ---- the new look (UiParts). MakeModal above stays for screens that were not rebuilt yet. ----

        /// <summary>Title of a page or panel made by MakePage or MakePanel, to change the text later. Null without a title.</summary>
        protected UiTitle Heading { get; private set; }
        bool page;

        /// <summary>
        /// A full-screen page: the menu background edge to edge and the content on it with no panel. fallback: the picture
        /// used, darkened, while there is no painted background. Returns Card, the content column; only it moves in the entrance.
        /// </summary>
        protected RectTransform MakePage(RectTransform frame, string name, string title, string subtitle = null, Sprite fallback = null)
        {
            var k = Tuning<MenuTuning>.I; page = true;
            Root = UiKit.Img(frame, name, k.pageBase, null, true).rectTransform; UiKit.Stretch(Root);
            UiParts.Background(Root, fallback);
            Card = UiKit.Rect(Root, "Page"); UiKit.Stretch(Card);
            int side = Mathf.RoundToInt(k.pageSide);
            UiKit.Vert(Card, k.pageGap, 0).padding = new RectOffset(side, side, Mathf.RoundToInt(k.pageTop), Mathf.RoundToInt(k.pageBottom));
            Heading = string.IsNullOrEmpty(title) ? null : UiParts.Title(Card, title, subtitle);
            Root.gameObject.SetActive(false); return Card;
        }

        /// <summary>
        /// The dim root and the new panel. tall: a fixed height, for a panel with a ScrollList; else it grows to fit what is in
        /// it. scrim: how dark the screen behind is, below 0 for the normal strength. Returns Card, the panel.
        /// </summary>
        protected RectTransform MakePanel(RectTransform frame, string name, string title, string subtitle = null, bool tall = false, float scrim = -1)
        {
            page = false; Root = UiParts.Scrim(frame, name, scrim).rectTransform;
            Card = MenuSheet.CentredPanel(Root, Tuning<MenuTuning>.I.panelWidth, tall ? Tuning<MenuTuning>.I.panelTallHeight : 0);
            Heading = string.IsNullOrEmpty(title) ? null : UiParts.Title(Card, title, subtitle);
            Root.gameObject.SetActive(false); return Card;
        }

        /// <summary>The scrolling list of a page or a tall panel. It takes the height the other parts leave. Returns where the rows go.</summary>
        protected RectTransform ScrollList(out ScrollRect sr, float spacing = 12) => UiParts.ScrollList(Card, "Scroll", spacing, out sr, page ? (Color?)null : UiParts.PanelColour);

        readonly List<MenuSheet> sheets = new List<MenuSheet>();
        /// <summary>A small panel over this screen with a title, a scrolling list and a Close button. Call after the page or panel is made. Fill Content, then Open.</summary>
        protected MenuSheet MakeSheet(string name, string title, string subtitle = null, string close = "Close") { var s = new MenuSheet(Root, name, title, subtitle, close); sheets.Add(s); return s; }
        /// <summary>Closes every sheet of this screen.</summary>
        protected void CloseSheets() { foreach (var s in sheets) s.Close(); }
        /// <summary>True while a sheet of this screen is open, for the back button.</summary>
        public bool SheetOpen { get { foreach (var s in sheets) if (s.Visible) return true; return false; } }
        /// <summary>The back button closes the open sheet first.</summary>
        public void BackOutOfSheet() { CloseSheets(); }

        MenuSheet quitSheet;
        /// <summary>For the first page: the question the back button asks before it leaves the game. Call at the end of Build.</summary>
        protected void MakeQuitSheet()
        {
            quitSheet = MakeSheet("QuitSheet", "Quit the game?", "Your team, settings and best results are saved.", "Stay");
            UiParts.Button(quitSheet.Content, "Quit", UiStyle.Danger, Application.Quit);
        }
        /// <summary>The back button on a first page asks before it leaves the game.</summary>
        public void AskQuit() { quitSheet?.Open(); }

        RectTransform backdrop;
        /// <summary>Show a painted picture, darkened, behind everything on the panel. A null sprite removes it, so the panel looks as it did before the art existed.</summary>
        protected void SetBackdrop(Sprite sprite, float dim = 0.6f)
        {
            if (backdrop != null) { backdrop.SetParent(null, false); UnityEngine.Object.Destroy(backdrop.gameObject); backdrop = null; }
            if (Card == null) return;
            backdrop = UiKit.Backdrop(Card, sprite, T.panel, dim, T.corner * 0.4f);
            if (backdrop != null) backdrop.SetSiblingIndex(1);     // above the panel fill, below the text
        }

        protected TextMeshProUGUI Body(Transform parent, string s) { return UiKit.Text(parent, s, T.fontBody, T.text); }
        protected TextMeshProUGUI Muted(Transform parent, string s) { return UiKit.Text(parent, s, T.fontHelp, T.textMuted); }

        protected RectTransform ScrollArea(out ScrollRect sr)
        {
            var content = UiKit.Scroll(Card, "Scroll", T.spacing, 0, out sr);
            UiKit.Le(sr.gameObject, flexH: 1, minH: 300);
            return content;
        }
    }

    /// <summary>
    /// A small panel over a menu screen: title, a list that scrolls when it is long, and a Close button. It is a child of the
    /// screen, so it hides with it and the app does not count it as a menu of its own. Made by MenuScreen.MakeSheet.
    /// </summary>
    public sealed class MenuSheet
    {
        public readonly RectTransform Root, Panel, Content; public readonly UiTitle Heading; public readonly UiButton CloseButton; public readonly ScrollRect Scroll;
        /// <summary>Runs after the sheet closed, by its button or from code.</summary>
        public Action Closed;
        readonly Image fade;
        public bool Visible => Root.gameObject.activeSelf;

        internal MenuSheet(RectTransform screen, string name, string title, string subtitle, string close)
        {
            var k = Tuning<MenuTuning>.I; var scrim = UiParts.Scrim(screen, name); Root = scrim.rectTransform;
            scrim.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Panel = CentredPanel(Root, k.sheetWidth, 0);
            Heading = UiParts.Title(Panel, title, subtitle);
            Content = UiParts.ScrollList(Panel, "Scroll", 12, out var sr); Scroll = sr;
            fade = UiKit.ScrollFade(sr, UiParts.PanelColour);
            CloseButton = UiParts.Button(Panel, close, UiStyle.Secondary, Close); CloseButton.rt.name = name + "Close";
            Root.gameObject.SetActive(false);
        }

        /// <summary>A panel in the middle of its parent. height 0: as high as what is in it.</summary>
        internal static RectTransform CentredPanel(RectTransform parent, float width, float height)
        {
            var p = UiParts.Panel(parent, "Panel"); p.anchorMin = p.anchorMax = p.pivot = new Vector2(0.5f, 0.5f); p.sizeDelta = new Vector2(width, height);
            if (height <= 0) UiKit.FitHeight(p);
            return p;
        }

        /// <summary>Shows the sheet from the top of its list. Fill Content first.</summary>
        public void Open()
        {
            bool was = Visible; Root.gameObject.SetActive(true); Root.SetAsLastSibling(); Fit(); Scroll.verticalNormalizedPosition = 1;
            if (!was) MenuScreen.Enter(Root, Panel);
        }

        public void Close() { if (!Visible) return; Root.gameObject.SetActive(false); Closed?.Invoke(); }

        /// <summary>Makes the sheet as high as its list, up to MenuTuning.sheetMaxList; a longer list scrolls and fades at the end. Call after changing Content while the sheet is open.</summary>
        public void Fit()
        {
            FitList(Panel, Scroll, fade, Tuning<MenuTuning>.I.sheetMaxList);
        }

        /// <summary>Makes a list in a panel that grows as high as its rows, up to max; a longer one scrolls and fades at the end. fade: made by UiKit.ScrollFade. The panel must be on screen.</summary>
        internal static void FitList(RectTransform panel, ScrollRect scroll, Image fade, float max)
        {
            var content = scroll.content; var list = content.GetComponent<VerticalLayoutGroup>(); var pad = list.padding;
            list.padding = new RectOffset(pad.left, pad.right, pad.top, 0);
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);   // gives the list its width, so wrapped text knows its height
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            float want = LayoutUtility.GetPreferredHeight(content); bool tooLong = want > max;
            if (tooLong) list.padding = new RectOffset(pad.left, pad.right, pad.top, Mathf.RoundToInt(Tuning<UiKitTuning>.I.scrollFade));   // the last row can scroll clear of the fade
            float h = Mathf.Min(want, max);
            UiKit.Le(scroll.gameObject, minH: h, prefH: h, flexW: 1, flexH: 0);
            scroll.vertical = tooLong; fade.gameObject.SetActive(tooLong);
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        }
    }

    /// <summary>Builds settings rows (toggle, stepper or choice) wired to the SettingsStore, and keeps them in step with it.</summary>
    public sealed class SettingRowSet
    {
        readonly HeroesApp app; readonly List<Action> refreshers = new List<Action>();
        public int Count { get; private set; }
        public SettingRowSet(HeroesApp app) { this.app = app; }

        SettingsStore S => app.Store;

        static int ContractsOn(SettingsStore s) { int n = 0; foreach (var c in Data.Contracts) if (s.GetBool(c.Key)) n++; return n; }
        static bool IsContract(string key) { foreach (var c in Data.Contracts) if (c.Key == key) return true; return false; }

        public void Add(Transform parent, SettingInfo info)
        {
            Count++;
            string key = info.key;
            switch (info.kind)
            {
                case SettingKind.Toggle:
                {
                    UiToggleRow row = null;
                    row = UiParts.ToggleRow(parent, key, info.label, info.help, S.GetBool(key), v =>
                    {
                        if (v && IsContract(key) && ContractsOn(S) >= Data.ConMax) { row.Set(false); return; }   // at most 2 contracts, like the HTML
                        S.SetBool(key, v);
                    });
                    refreshers.Add(() =>
                    {
                        row.Set(S.GetBool(key));
                        if (key == HeroesSettings.Gate)
                        {
                            bool off = S.GetString(HeroesSettings.Mode) == "timed";     // timed mode runs a clock, so the gate does nothing there
                            row.label.text = info.label + (off ? " (moves mode only)" : "");
                            row.SetEnabled(!off);
                        }
                        else if (IsContract(key)) row.SetEnabled(row.Value || ContractsOn(S) < Data.ConMax);
                    });
                    break;
                }
                case SettingKind.Number:
                {
                    var row = UiParts.StepperRow(parent, key, info.label, info.help, info.min, info.max, S.GetInt(key), v => S.SetInt(key, v));
                    refreshers.Add(() => row.Set(S.GetInt(key)));
                    break;
                }
                default:
                {
                    var row = UiParts.ChoiceRow(parent, key, info.label, info.help, info.choices, info.choiceLabels ?? info.choices, S.GetString(key), v => S.SetString(key, v));
                    refreshers.Add(() => row.Set(S.GetString(key)));
                    break;
                }
            }
        }

        public void Refresh() { foreach (var r in refreshers) r(); }
    }
}
