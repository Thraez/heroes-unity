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

        /// <summary>Opens the screen. A screen that was closed comes in with the entrance (fade, rise, grow); one already open only redraws.</summary>
        public void Show()
        {
            bool was = Root.gameObject.activeSelf;
            Root.gameObject.SetActive(true); Root.SetAsLastSibling(); OnShow();
            if (was) return;
            var e = Root.GetComponent<UiEnter>();
            if (e == null)
            {
                e = Root.gameObject.AddComponent<UiEnter>(); e.panel = Card;
                e.group = Root.GetComponent<CanvasGroup>(); if (e.group == null) e.group = Root.gameObject.AddComponent<CanvasGroup>();
            }
            if (MenuMotion.Plays) e.Play(MenuMotion.Reduced); else e.Finish();
        }

        /// <summary>Closes at once (AnyMenuOpen and the pause button read activeSelf right after).</summary>
        public void Hide() { if (Root != null) Root.gameObject.SetActive(false); }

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

    /// <summary>Builds settings rows (toggle, stepper or choice) wired to the SettingsStore, and keeps them in step with it.</summary>
    public sealed class SettingRowSet
    {
        readonly HeroesApp app; readonly List<Action> refreshers = new List<Action>();
        public int Count { get; private set; }
        public SettingRowSet(HeroesApp app) { this.app = app; }

        UiTheme T => app.Theme; SettingsStore S => app.Store;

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
                    row = UiKit.ToggleRow(parent, T, key, info.label, info.help, S.GetBool(key), v =>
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
                    var row = UiKit.StepperRow(parent, T, key, info.label, info.help, info.min, info.max, S.GetInt(key), v => S.SetInt(key, v));
                    refreshers.Add(() => row.Set(S.GetInt(key)));
                    break;
                }
                default:
                {
                    var row = UiKit.ChoiceRow(parent, T, key, info.label, info.help, info.choices, info.choiceLabels ?? info.choices, S.GetString(key), v => S.SetString(key, v));
                    refreshers.Add(() => row.Set(S.GetString(key)));
                    break;
                }
            }
        }

        public void Refresh() { foreach (var r in refreshers) r(); }
    }
}
