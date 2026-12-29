using System;
using System.Collections.Generic;
using Heroes.Presentation.Audio;
using Heroes.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>How a button looks. Primary: gold, one per screen. Secondary: dark with a gold rim. Danger: the same in red, for what loses something. Quiet: only underlined text.</summary>
    public enum UiStyle { Primary, Secondary, Danger, Quiet }

    /// <summary>Icons drawn in code. Flask, Check and Cross carry their own colours; the rest are white and take a tint.</summary>
    public enum UiIcon { Gear, Flask, Chevron, Play, Restart, Team, Copy, Info, Check, Cross, Tick, Plus, Minus }

    /// <summary>Colours a graphic from top to bottom (or left to right) by its vertices, so it also works on 9-sliced art. Multiplies the graphic's own colour.</summary>
    public sealed class UiGradient : BaseMeshEffect
    {
        public Color a = Color.white, mid = Color.white, b = Color.white; public float midAt = 0.5f; public bool sideways;

        public void Set(Color top, Color middle, Color bottom, float middleAt = 0.5f) { a = top; mid = middle; b = bottom; midAt = middleAt; if (graphic != null) graphic.SetVerticesDirty(); }
        public void Set(Color top, Color bottom) { Set(top, Color.Lerp(top, bottom, 0.5f), bottom); }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            var v = new UIVertex(); float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < vh.currentVertCount; i++) { vh.PopulateUIVertex(ref v, i); float p = sideways ? -v.position.x : v.position.y; lo = Mathf.Min(lo, p); hi = Mathf.Max(hi, p); }
            float m = Mathf.Clamp(midAt, 0.001f, 0.999f);
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                float t = hi > lo ? (hi - (sideways ? -v.position.x : v.position.y)) / (hi - lo) : 0;   // 0 at the top (or left), 1 at the bottom
                var c = t < m ? Color.Lerp(a, mid, t / m) : Color.Lerp(mid, b, (t - m) / (1 - m));
                v.color = (Color)v.color * c; vh.SetUIVertex(v, i);
            }
        }
    }

    /// <summary>A screen title with a line under it.</summary>
    public sealed class UiTitle
    {
        public RectTransform rt; public TextMeshProUGUI title, subtitle;
        /// <summary>An empty subtitle takes no room.</summary>
        public void Set(string t, string sub) { title.text = t; SetSubtitle(sub); }
        public void SetSubtitle(string sub) { subtitle.text = sub ?? ""; subtitle.gameObject.SetActive(!string.IsNullOrEmpty(sub)); }
    }

    /// <summary>A gold section header with its line and an optional count at the right.</summary>
    public sealed class UiSection
    {
        public RectTransform rt; public TextMeshProUGUI label, count;
        public void SetCount(string s) { count.text = s ?? ""; count.gameObject.SetActive(!string.IsNullOrEmpty(s)); }
    }

    /// <summary>A list row: icon, label, help, and whatever sits at the right.</summary>
    public sealed class UiRow
    {
        public RectTransform rt; public Image fill, icon, bar; public TextMeshProUGUI label, help; public CanvasGroup group;
        /// <summary>Only on rows that are a button (LinkRow).</summary>
        public Button button;
        public void SetHelp(string s) { help.text = s ?? ""; help.gameObject.SetActive(!string.IsNullOrEmpty(s)); }
        /// <summary>The gold bar on the left edge, and a white label. Off: no bar and a grey label.</summary>
        public void SetOn(bool on) { bar.gameObject.SetActive(on); label.color = on ? Tuning<MenuTuning>.I.white : Tuning<MenuTuning>.I.ink2; }
        public void SetEnabled(bool on) { if (button != null) button.interactable = on; group.alpha = on ? 1f : Tuning<MenuTuning>.I.disabledAlpha; }
    }

    /// <summary>A segmented choice: every option is a button, the chosen one is gold.</summary>
    public sealed class UiChoice
    {
        public RectTransform rt; public UiButton[] options; public string[] values;
        public string Current { get; private set; }
        public void Set(string v)
        {
            Current = v; var k = Tuning<MenuTuning>.I;
            for (int i = 0; i < options.Length; i++)
            {
                bool on = values[i] == v; var o = options[i];
                o.fill.color = on ? Color.white : new Color(0, 0, 0, 0);
                o.label.color = on ? k.darkInk : k.ink2;
            }
        }
    }

    /// <summary>A small rounded label that is as wide as its words.</summary>
    public sealed class UiPill
    {
        public RectTransform rt; public Image fill, rim, gem; public TextMeshProUGUI label, small;
        public void SetText(string s, string extra = null) { label.text = s; small.text = extra ?? ""; small.gameObject.SetActive(!string.IsNullOrEmpty(extra)); }
        /// <summary>Gem, text and line in the colour of an element (0 to 4).</summary>
        public void SetElement(int element)
        {
            var k = Tuning<MenuTuning>.I; var c = UiParts.Element(element);
            gem.sprite = BoardLook.Gem(element, 0); gem.gameObject.SetActive(gem.sprite != null);
            label.color = c; rim.color = new Color(c.r, c.g, c.b, k.pillElementLine); fill.color = UiParts.PillFill(UiParts.ElementDark(element), 0.85f);
        }
        public void SetActive(bool on) { rt.gameObject.SetActive(on); }
    }

    /// <summary>A card: dark fill, gold rim, a coloured left edge and a chosen state. Put things in content, which stays inside the rim.</summary>
    public sealed class UiCard
    {
        public RectTransform rt, content; public Image fill, rim, glow, edge; public Button button;
        /// <summary>For a card whose height depends on its text: call it once the layout has run.</summary>
        public void SetHeight(float h) { UiKit.Le(rt.gameObject, minH: h, prefH: h, flexW: 1, flexH: 0); }
        /// <summary>Show the left edge in a colour. Alpha 0 hides it.</summary>
        public void SetEdge(Color c) { edge.color = c; edge.transform.parent.gameObject.SetActive(c.a > 0); }
        /// <summary>The chosen card gets its rim and a soft light in this colour; the others the dim gold rim.</summary>
        public void SetSelected(bool on, Color c)
        {
            var k = Tuning<MenuTuning>.I;
            glow.gameObject.SetActive(on); glow.color = new Color(c.r, c.g, c.b, k.cardGlow);
            rim.color = on ? c : UiArt.Get("ui-card-frame", 40) != null ? new Color(0, 0, 0, 0) : k.goldDim;   // the painted frame has its own gold rim
        }
    }

    /// <summary>A label and a value.</summary>
    public sealed class UiStat
    {
        public RectTransform rt; public TextMeshProUGUI label, value;
        /// <summary>note: a short gold word behind the value, such as "best".</summary>
        public void Set(string v, string note = null)
        {
            var k = Tuning<MenuTuning>.I;
            value.text = string.IsNullOrEmpty(note) ? v : v + " <size=" + UiTheme.Fmt(k.smallFont) + ">" + UiKit.Tint(note, k.gold) + "</size>";
        }
    }

    /// <summary>Three small stars.</summary>
    public sealed class UiStarRow
    {
        public RectTransform rt; public Image[] full, empty;
        public void Set(int n) { for (int i = 0; i < full.Length; i++) { full[i].gameObject.SetActive(i < n); empty[i].gameObject.SetActive(i >= n); } }
    }

    /// <summary>A round picture of a hero or boss with a ring in the element colour.</summary>
    public sealed class UiPortrait
    {
        public RectTransform rt; public Image disc, picture, veil, ring, gem; public TextMeshProUGUI letter; public Button button;

        public void SetHero(int colour, int pick) { var h = Data.Heroes[colour][pick]; var a = HeroArtLibrary.HeroArt(h.Name); Set(a != null ? a.bust : null, h.Name, colour); }
        public void SetBoss(BossDef d) { var a = HeroArtLibrary.BossArt(d.Name); Set(a != null ? a.bust : null, d.Name.Replace("The ", ""), d.El); }

        /// <summary>A picture (or the first letter of the name without one) on the dark tone of an element.</summary>
        public void Set(Sprite s, string name, int element)
        {
            var c = UiParts.Element(element);
            picture.sprite = s; picture.gameObject.SetActive(s != null);
            if (s != null) picture.GetComponent<AspectRatioFitter>().aspectRatio = s.rect.width / Mathf.Max(1f, s.rect.height);
            letter.gameObject.SetActive(s == null); letter.text = string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1); letter.color = c;
            disc.color = UiParts.ElementDark(element); ringColour = c; gem.sprite = BoardLook.Gem(element, 0); SetGreyed(greyed);
        }

        Color ringColour = Color.white; bool greyed;
        /// <summary>A grey veil and a grey ring, for a fallen hero.</summary>
        public void SetGreyed(bool on) { greyed = on; veil.gameObject.SetActive(on); ring.color = on ? Tuning<MenuTuning>.I.ink3 : ringColour; }
        /// <summary>The element's gem on the lower right of the ring. Off to begin with.</summary>
        public void ShowGem(bool on) { gem.gameObject.SetActive(on); }
    }

    /// <summary>A bar that fills from the left.</summary>
    public sealed class UiBar
    {
        public RectTransform rt; public Image back, fill;
        /// <summary>0 to 1. A number that is not one (a share of no damage at all) counts as 0.</summary>
        public void Set(double share)
        {
            float s = double.IsNaN(share) || double.IsInfinity(share) ? 0 : Mathf.Clamp01((float)share);
            fill.rectTransform.anchorMax = new Vector2(s, 1); fill.gameObject.SetActive(s > 0);
        }
    }

    /// <summary>
    /// The parts every menu is built from, in the look of docs/mockups/menus. Each draws the painted piece from UiArt when
    /// the file is there and its own shape otherwise. Sizes and colours: MenuTuning.
    ///
    /// Layout: every part sets its own height and reports no spare height, so it can go straight into a VBox or an HBox.
    /// In an HBox buttons share the width evenly unless they get a fixed one; pills, stats and portraits keep their own.
    /// </summary>
    public static class UiParts
    {
        static MenuTuning K => Tuning<MenuTuning>.I;

        // ---------------------------------------------------------------- colours

        public static Color Element(int i) { var l = K.elements; return i >= 0 && i < l.Length ? l[i] : K.gold; }
        public static Color ElementDark(int i) { var l = K.elementDarks; return i >= 0 && i < l.Length ? l[i] : K.cardTop; }

        /// <summary>The colour a scrolling list fades into at the bottom of a panel.</summary>
        public static Color PanelColour => UiArt.Panel != null ? K.panelArtColour : new Color(K.panelBottom.r, K.panelBottom.g, K.panelBottom.b, 1);

        // The painted button is light grey. Dividing by that grey makes the tinted art come out in the colour asked for.
        static Color OnButtonArt(Color c) { float g = Mathf.Max(0.3f, K.buttonArtGrey); return new Color(Mathf.Min(1, c.r / g), Mathf.Min(1, c.g / g), Mathf.Min(1, c.b / g), c.a); }

        // The painted pill is nearly black already, so a colour only tints it a little, as on the fight screen's boss plate.
        internal static Color PillFill(Color c, float alpha) => UiArt.Pill != null ? Color.Lerp(Color.white, new Color(c.r, c.g, c.b, 1), 0.2f) : new Color(c.r, c.g, c.b, alpha);

        // ---------------------------------------------------------------- shapes

        static readonly Dictionary<int, Sprite> rings = new Dictionary<int, Sprite>(), glows = new Dictionary<int, Sprite>();
        static Sprite fadeRight;

        static Sprite Paint(int w, int h, Func<float, float, float> alpha, Vector4 border)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(alpha(x + 0.5f, y + 0.5f))));
            tex.SetPixels32(px); tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            s.hideFlags = HideFlags.DontSave; return s;
        }

        /// <summary>A hollow rounded rectangle, 9-sliced: corner radius and line width in px.</summary>
        public static Sprite Ring(float radius, float thick)
        {
            int r = Mathf.Max(1, Mathf.RoundToInt(radius)), t = Mathf.Max(1, Mathf.RoundToInt(thick)), key = r * 100 + t;
            if (rings.TryGetValue(key, out var s) && s != null) return s;
            int S = 2 * r + 4; float b = Mathf.Max(r, t) + 1;
            return rings[key] = Paint(S, S, (x, y) =>
            {
                float cx = Mathf.Clamp(x, r, S - r), cy = Mathf.Clamp(y, r, S - r);
                float d = r - Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                return Mathf.Clamp01(d + 0.5f) * Mathf.Clamp01(t - d + 0.5f);
            }, new Vector4(b, b, b, b));
        }

        // Soft light outside a rounded rectangle and nothing inside it. The image is as much bigger than the shape as the light is wide.
        static Sprite Glow(float radius, float spread)
        {
            int r = Mathf.Max(1, Mathf.RoundToInt(radius)), w = Mathf.Max(1, Mathf.RoundToInt(spread)), key = r * 1000 + w;
            if (glows.TryGetValue(key, out var s) && s != null) return s;
            int R = r + w, S = 2 * R + 4; float b = R + 1;
            return glows[key] = Paint(S, S, (x, y) =>
            {
                float cx = Mathf.Clamp(x, R, S - R), cy = Mathf.Clamp(y, R, S - R);
                float outside = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
                float f = Mathf.Clamp01(1 - outside / w);
                return outside < -2 ? 0 : f * f;
            }, new Vector4(b, b, b, b));
        }

        /// <summary>A sprite whose alpha runs from 1 at the left to 0 at the right. UiKit.FadeDown is the one for top to bottom.</summary>
        public static Sprite FadeRight() { if (fadeRight == null) fadeRight = Paint(64, 1, (x, y) => 1 - (x - 0.5f) / 63f, Vector4.zero); return fadeRight; }

        // A child that fills its parent and that layout groups skip. out: how far it reaches past the parent on each side.
        static Image Layer(RectTransform parent, string name, Sprite s, Color c, float grow = 0)
        {
            var im = UiKit.Img(parent, name, c, s);
            im.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Stretch(im.rectTransform, -grow, -grow, -grow, -grow); return im;
        }

        static UiGradient Shade(Image im, Color top, Color mid, Color bottom, float midAt = 0.5f) { var g = im.gameObject.AddComponent<UiGradient>(); g.Set(top, mid, bottom, midAt); return g; }
        static UiGradient Shade(Image im, Color top, Color bottom) => Shade(im, top, Color.Lerp(top, bottom, 0.5f), bottom);
        static UiGradient Gold(Image im, bool onArt = false) => onArt ? Shade(im, OnButtonArt(K.goldTop), OnButtonArt(K.goldMid), OnButtonArt(K.goldBottom), 0.45f) : Shade(im, K.goldTop, K.goldMid, K.goldBottom, 0.45f);

        static void Pin(GameObject go, float w, float h) { UiKit.Le(go, minW: w, minH: h, prefW: w, prefH: h, flexW: 0, flexH: 0); }

        // An HBox whose children keep their own height (UiKit.Horz stretches them, which also makes the row claim spare height).
        static HorizontalLayoutGroup Across(RectTransform rt, float spacing, TextAnchor align, int left = 0, int right = 0, int top = 0, int bottom = 0)
        {
            var h = UiKit.Horz(rt, spacing, 0, align); h.childForceExpandHeight = false; h.padding = new RectOffset(left, right, top, bottom); return h;
        }

        /// <summary>A row for parts side by side that takes no spare height. Buttons in it share the width.</summary>
        public static RectTransform RowBox(Transform parent, string name, float spacing = 20, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rt = UiKit.Rect(parent, name); Across(rt, spacing, align); UiKit.Le(rt.gameObject, flexW: 1, flexH: 0); return rt;
        }

        // ---------------------------------------------------------------- text

        /// <summary>A label. It wraps unless oneLine is set.</summary>
        public static TextMeshProUGUI Text(Transform parent, string s, float size, Color c, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, bool oneLine = false)
        {
            var t = UiKit.Text(parent, s, size, c, align, bold ? FontStyles.Bold : FontStyles.Normal);
            if (oneLine) t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        /// <summary>One line that shrinks to 28 px before it would leave its box.</summary>
        public static TextMeshProUGUI Fitted(Transform parent, string s, float size, Color c, bool bold, TextAlignmentOptions align)
        {
            var t = Text(parent, s, size, c, bold, align, true); float low = Mathf.Min(size, K.smallFont);
            t.enableAutoSizing = true; t.fontSizeMin = low; t.fontSizeMax = size; return t;
        }

        /// <summary>Title and subtitle. subtitle null or empty: only the title.</summary>
        public static UiTitle Title(Transform parent, string title, string subtitle = null)
        {
            var k = K; var t = new UiTitle { rt = UiKit.VBox(parent, "Title", 4) }; UiKit.Le(t.rt.gameObject, flexW: 1, flexH: 0);
            t.title = Text(t.rt, title, k.titleFont, k.white, true); t.subtitle = Text(t.rt, "", k.subtitleFont, k.ink2); t.SetSubtitle(subtitle); return t;
        }

        /// <summary>A section header in gold capitals with a line that fades out to the right. count: grey text at the right end.</summary>
        public static UiSection Section(Transform parent, string text, string count = null)
        {
            var k = K; var s = new UiSection { rt = UiKit.Rect(parent, "Section") };
            Across(s.rt, 16, TextAnchor.MiddleLeft, top: 12); UiKit.Le(s.rt.gameObject, minH: k.sectionHeight, prefH: k.sectionHeight, flexW: 1, flexH: 0);
            s.label = Text(s.rt, text, k.sectionFont, k.gold, true, TextAlignmentOptions.Left, true); s.label.fontStyle |= FontStyles.UpperCase; s.label.characterSpacing = k.sectionSpacing;
            var line = UiKit.Img(s.rt, "Line", k.rim); line.sprite = FadeRight(); UiKit.Le(line.gameObject, minW: 20, minH: 2, prefW: 20, prefH: 2, flexW: 1, flexH: 0);
            s.count = Text(s.rt, "", k.smallFont, k.ink3, false, TextAlignmentOptions.Right, true); s.SetCount(count); return s;
        }

        // ---------------------------------------------------------------- backgrounds and panels

        /// <summary>A full-screen background that ignores layout: the painted ui-menu-bg, else the given picture darkened, with dark fades at the top and bottom.</summary>
        public static RectTransform Background(RectTransform parent, Sprite fallback)
        {
            var k = K; var art = UiArt.Get("ui-menu-bg");
            var rt = UiKit.Rect(parent, "Background"); rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; UiKit.Stretch(rt);
            var picture = art != null ? art : fallback;
            if (picture != null) UiKit.CoverImage(rt, "Cover", picture, art != null ? k.paintedBgTint : k.bossBgTint);
            var top = UiKit.Img(rt, "TopShade", k.topShade); top.sprite = UiKit.FadeDown(); var tr = top.rectTransform;
            tr.anchorMin = new Vector2(0, 1); tr.anchorMax = Vector2.one; tr.pivot = new Vector2(0.5f, 1); tr.sizeDelta = new Vector2(0, k.topShadeHeight); tr.anchoredPosition = Vector2.zero;
            var low = UiKit.Img(rt, "BottomShade", k.bottomShade); low.sprite = UiKit.FadeDown(); var br = low.rectTransform;
            br.anchorMin = Vector2.zero; br.anchorMax = new Vector2(1, 0); br.pivot = new Vector2(0.5f, 0.5f); br.sizeDelta = new Vector2(0, k.bottomShadeHeight); br.anchoredPosition = new Vector2(0, k.bottomShadeHeight * 0.5f);
            br.localScale = new Vector3(1, -1, 1);   // FadeDown is solid at the top; this one is solid at the bottom
            return rt;
        }

        /// <summary>Changes the picture of a painted Background on this page: its own art by name, or the usual menu picture while there is none.</summary>
        public static void Repaint(RectTransform page, string art)
        {
            var sprite = UiArt.Get(art) ?? UiArt.Get("ui-menu-bg"); var at = page.Find("Background/Cover/Picture"); if (sprite == null || at == null) return;
            var im = at.GetComponent<Image>(); im.sprite = sprite; im.color = K.paintedBgTint; at.GetComponent<AspectRatioFitter>().aspectRatio = sprite.rect.width / sprite.rect.height;
        }

        /// <summary>A dark sheet over the whole parent that also stops taps. alpha below 0: the normal strength.</summary>
        public static Image Scrim(Transform parent, string name, float alpha = -1)
        {
            var c = K.scrim; if (alpha >= 0) c.a = alpha;
            var im = UiKit.Img(parent, name, c, null, true); UiKit.Stretch(im.rectTransform); return im;
        }

        /// <summary>A panel with padding and a vertical layout. Size and place it yourself, or use MenuScreen.MakePanel.</summary>
        public static RectTransform Panel(Transform parent, string name)
        {
            var k = K; var art = UiArt.Panel;
            var im = UiKit.Img(parent, name, Color.white, art != null ? art : UiKit.Rounded(k.panelCorner), true); var rt = im.rectTransform;
            if (art == null)
            {
                Shade(im, k.panelTop, k.panelBottom);
                Layer(rt, "Rim", Ring(k.panelCorner, 2), k.rim);
                Layer(rt, "Hairline", Ring(k.panelCorner - 7, 1), k.rimSoft, -7);
            }
            UiKit.Vert(rt, k.panelGap, k.panelPad); return rt;
        }

        /// <summary>A small flat panel for a bar or a strip on a page: no padding and no layout of its own.</summary>
        public static RectTransform Box(Transform parent, string name)
        {
            var k = K; var art = UiArt.Panel; var im = UiKit.Img(parent, name, Color.white, art != null ? art : UiKit.Rounded(k.boxCorner), true); var rt = im.rectTransform;
            if (art != null) im.pixelsPerUnitMultiplier = 48f / Mathf.Max(1, k.boxCorner);   // its corners are 48 px
            else { Shade(im, k.panelTop, k.panelBottom); Layer(rt, "Rim", Ring(k.boxCorner, 2), k.rim); }
            UiKit.Le(rt.gameObject, flexW: 1, flexH: 0); return rt;
        }

        /// <summary>
        /// A scrolling list that takes the spare height of a panel or page. fade: the last lines fade into this colour (pass
        /// UiParts.PanelColour on a panel, nothing on a page, where there is no one colour behind the list).
        /// </summary>
        public static RectTransform ScrollList(Transform parent, string name, float spacing, out ScrollRect sr, Color? fade = null)
        {
            var content = UiKit.Scroll(parent, name, spacing, 0, out sr); UiKit.Le(sr.gameObject, minH: 200, flexW: 1, flexH: 1);
            sr.GetComponent<RectMask2D>().padding = new Vector4(-K.glowSize, 0, -K.glowSize, 0);   // room at the sides for the light round a chosen card
            if (fade.HasValue) UiKit.ScrollFade(sr, fade.Value);
            return content;
        }

        // ---------------------------------------------------------------- buttons

        /// <summary>
        /// A button. small: the height for tight rows. width above 0: that wide; else it shares the row evenly. Change the
        /// text with SetLabel, the object name with rt.name.
        /// </summary>
        public static UiButton Button(Transform parent, string label, UiStyle style, Action click, UiIcon? icon = null, bool small = false, float width = -1)
        {
            var k = K; bool gold = style == UiStyle.Primary, quiet = style == UiStyle.Quiet;
            var ink = gold ? k.darkInk : quiet ? k.ink2 : style == UiStyle.Danger ? k.dangerInk : k.ink;
            float h = gold ? k.primaryHeight : small || quiet ? k.buttonSmallHeight : k.buttonHeight;
            float font = gold ? k.primaryFont : quiet ? k.quietFont : small ? k.buttonSmallFont : k.buttonFont;
            var b = ButtonBody(parent, "Button", style, click);
            Across(b.rt, k.buttonIconGap, TextAnchor.MiddleCenter, 18, 18);
            if (width > 0) Pin(b.rt.gameObject, width, h); else UiKit.Le(b.rt.gameObject, minW: 0, minH: h, prefW: 0, prefH: h, flexW: 1, flexH: 0);
            if (icon.HasValue) b.icon = Icon(b.rt, icon.Value, k.buttonIcon, gold || style == UiStyle.Danger || quiet ? ink : k.gold);
            b.label = Fitted(b.rt, label, font, ink, !quiet, TextAlignmentOptions.Center);
            if (quiet) b.label.fontStyle = FontStyles.Underline;
            return b;
        }

        /// <summary>A square button with only an icon. size below 0: 110.</summary>
        public static UiButton IconButton(Transform parent, UiIcon icon, Action click, float size = -1)
        {
            float s = size > 0 ? size : K.iconButtonSize;
            var b = ButtonBody(parent, icon + "Button", UiStyle.Secondary, click); Pin(b.rt.gameObject, s, s);
            b.icon = Icon(b.rt, icon, s * 0.54f, K.gold); Centre(b.icon.rectTransform, s * 0.54f); return b;
        }

        static void Centre(RectTransform r, float size) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(size, size); }

        static UiButton ButtonBody(Transform parent, string name, UiStyle style, Action click)
        {
            var k = K; var art = UiArt.Button; var b = new UiButton(); bool gold = style == UiStyle.Primary, quiet = style == UiStyle.Quiet;
            b.fill = UiKit.Img(parent, name, quiet ? new Color(0, 0, 0, 0) : Color.white, quiet ? null : art != null ? art : UiKit.Rounded(k.buttonCorner), true);
            b.rt = b.fill.rectTransform; b.group = b.rt.gameObject.AddComponent<CanvasGroup>();
            if (!quiet)
            {
                if (art != null) b.fill.pixelsPerUnitMultiplier = k.buttonArtCorner / Mathf.Max(1, k.buttonCorner);
                if (gold) { Gold(b.fill, art != null); Layer(b.rt, "Glow", Glow(k.buttonCorner, k.glowSize), k.primaryGlow, k.glowSize); }
                else if (art != null) Shade(b.fill, OnButtonArt(k.buttonTop), OnButtonArt(k.buttonBottom));
                else Shade(b.fill, k.buttonTop, k.buttonBottom);
                // tinted dark, the painted rim goes dark too, so the gold line is drawn over it
                b.edge = Layer(b.rt, "Rim", Ring(k.buttonCorner, 2), gold ? k.goldEdge : style == UiStyle.Danger ? k.dangerRim : k.rim);
            }
            UiKit.MakeClickable(b, click, Color.white);   // the CanvasGroup shows "cannot be used", on the words too
            return b;
        }

        // ---------------------------------------------------------------- rows

        /// <summary>A plain row with a label, a line of help (null for none) and an icon. Add what belongs at the right to rt.</summary>
        public static UiRow Row(Transform parent, string label, string help = null, UiIcon? icon = null)
        {
            var k = K; var r = new UiRow();
            r.fill = UiKit.Img(parent, "Row", UiArt.Panel != null ? k.rowFillOnArt : k.rowFill, UiKit.Rounded(k.rowCorner), true); r.rt = r.fill.rectTransform;
            int side = Mathf.RoundToInt(k.rowSidePad); Across(r.rt, 24, TextAnchor.MiddleLeft, side, side, 10, 10);
            UiKit.Le(r.rt.gameObject, minH: k.rowMinHeight, flexW: 1, flexH: 0);
            r.group = r.rt.gameObject.AddComponent<CanvasGroup>();
            Layer(r.rt, "Line", Ring(k.rowCorner, 2), k.rowLine);
            r.bar = Layer(r.rt, "OnBar", UiKit.Rounded(k.rowBarWidth * 0.5f), k.gold);
            var br = r.bar.rectTransform; br.anchorMin = Vector2.zero; br.anchorMax = new Vector2(0, 1); br.pivot = new Vector2(0, 0.5f); br.offsetMin = new Vector2(0, 18); br.offsetMax = new Vector2(k.rowBarWidth, -18);
            r.bar.gameObject.SetActive(false);
            if (icon.HasValue) r.icon = Icon(r.rt, icon.Value, k.rowIcon, k.gold);
            var box = UiKit.VBox(r.rt, "Text", 2, 0, TextAnchor.MiddleLeft); UiKit.Le(box.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0);
            r.label = Text(box, label, k.rowLabelFont, k.white, true); r.help = Text(box, "", k.rowHelpFont, k.ink2); r.SetHelp(help);
            return r;
        }

        static void RowClick(UiRow r, Action click)
        {
            r.button = r.rt.gameObject.AddComponent<Button>(); r.button.targetGraphic = r.fill;
            var cb = r.button.colors; cb.highlightedColor = Color.white; cb.pressedColor = K.rowPressed; cb.disabledColor = Color.white; r.button.colors = cb;
            UiPress.On(r.button);
            if (click != null) r.button.onClick.AddListener(() => click());
            r.button.onClick.AddListener(HeroesAudio.UiClick);
        }

        /// <summary>A row that opens something: the whole row is the button, with a chevron at the right.</summary>
        public static UiRow LinkRow(Transform parent, string label, string help, UiIcon? icon, Action click)
        {
            var r = Row(parent, label, help, icon); Icon(r.rt, UiIcon.Chevron, K.rowChevron, K.gold); RowClick(r, click); return r;
        }

        /// <summary>A row with a switch. The whole row is the button. onChange runs after the switch has moved; call Set(false) there to refuse.</summary>
        public static UiToggleRow ToggleRow(Transform parent, string key, string label, string help, bool value, Action<bool> onChange)
        {
            var row = Row(parent, label, help);
            var r = new UiToggleRow { key = key, onChange = onChange, rt = row.rt, label = row.label, help = row.help, group = row.group, row = row, sw = Switch(row.rt, value) };
            row.SetOn(value);
            RowClick(row, () => { bool nv = !r.Value; r.Set(nv); r.onChange?.Invoke(nv); });
            r.button = row.button; return r;
        }

        /// <summary>A switch on its own, not a button.</summary>
        public static UiSwitch Switch(Transform parent, bool value)
        {
            var k = K; var z = k.switchSize; var s = new UiSwitch { width = z.x, pad = (z.y - k.switchKnob) * 0.5f };
            s.track = UiKit.Img(parent, "Switch", Color.white, UiKit.Rounded(z.y * 0.5f)); s.rt = s.track.rectTransform; Pin(s.rt.gameObject, z.x, z.y);
            s.gold = Shade(s.track, k.switchOnTop, k.switchOnBottom); s.rim = Layer(s.rt, "Rim", Ring(z.y * 0.5f, 2), k.switchOffLine);
            s.knobImage = UiKit.Img(s.rt, "Knob", k.knobOff, UiKit.Rounded(k.switchKnob * 0.5f)); s.knob = s.knobImage.rectTransform;
            s.knob.anchorMin = s.knob.anchorMax = new Vector2(0, 0.5f); s.knob.pivot = new Vector2(0, 0.5f); s.knob.sizeDelta = new Vector2(k.switchKnob, k.switchKnob);
            s.Set(value, true); return s;
        }

        /// <summary>A row with minus and plus keys round a number. The keys step from the shown number, so Set from outside is safe.</summary>
        public static UiStepperRow StepperRow(Transform parent, string key, string label, string help, int min, int max, int value, Action<int> onChange)
        {
            var k = K; var row = Row(parent, label, help); var r = new UiStepperRow { key = key, min = min, max = max, rt = row.rt, label = row.label, help = row.help };
            var box = UiKit.Rect(row.rt, "Stepper"); Across(box, 10, TextAnchor.MiddleCenter); UiKit.Le(box.gameObject, flexW: 0, flexH: 0);
            r.minus = IconButton(box, UiIcon.Minus, () => { if (r.Current > min) { r.Set(r.Current - 1); onChange?.Invoke(r.Current); } }, k.stepKey);
            r.value = Text(box, "", k.stepValueFont, k.gold, true, TextAlignmentOptions.Center, true); UiKit.Le(r.value.gameObject, minW: k.stepValueWidth, prefW: k.stepValueWidth, flexW: 0);
            r.plus = IconButton(box, UiIcon.Plus, () => { if (r.Current < max) { r.Set(r.Current + 1); onChange?.Invoke(r.Current); } }, k.stepKey);
            r.Set(value); return r;
        }

        /// <summary>Every option side by side in a dark well, the chosen one gold. onChange runs only when the choice changes.</summary>
        public static UiChoice Choice(Transform parent, string[] values, string[] names, string value, Action<string> onChange)
        {
            var k = K; var c = new UiChoice { values = values, options = new UiButton[values.Length] };
            var well = UiKit.Img(parent, "Choice", k.choiceWell, UiKit.Rounded(20), true); c.rt = well.rectTransform;
            Across(c.rt, 8, TextAnchor.MiddleCenter, 6, 6, 6, 6); UiKit.Le(c.rt.gameObject, minH: k.choiceHeight + 12, prefH: k.choiceHeight + 12, flexW: 1, flexH: 0);
            Layer(c.rt, "Line", Ring(20, 2), k.rowLine);
            for (int i = 0; i < values.Length; i++)
            {
                string v = values[i]; var b = new UiButton();
                b.fill = UiKit.Img(c.rt, "Option" + i, Color.white, UiKit.Rounded(14), true); b.rt = b.fill.rectTransform; Gold(b.fill);
                UiKit.Le(b.rt.gameObject, minW: 0, minH: k.choiceHeight, prefW: 0, prefH: k.choiceHeight, flexW: 1, flexH: 0);
                b.label = Text(b.rt, names != null && i < names.Length ? names[i] : v, k.choiceFont, k.ink2, true, TextAlignmentOptions.Center); UiKit.Stretch(b.label.rectTransform, 6, 0, 6, 0);
                b.label.enableAutoSizing = true; b.label.fontSizeMin = k.smallFont; b.label.fontSizeMax = k.choiceFont;
                UiKit.MakeClickable(b, () => { if (c.Current == v) return; c.Set(v); onChange?.Invoke(v); }, Color.white);
                c.options[i] = b;
            }
            c.Set(value); return c;
        }

        /// <summary>A row with a label, help and a segmented choice under them.</summary>
        public static UiChoiceRow ChoiceRow(Transform parent, string key, string label, string help, string[] values, string[] names, string value, Action<string> onChange)
        {
            var k = K; var r = new UiChoiceRow { key = key };
            var fill = UiKit.Img(parent, "Row", UiArt.Panel != null ? k.rowFillOnArt : k.rowFill, UiKit.Rounded(k.rowCorner), true); r.rt = fill.rectTransform;
            UiKit.Vert(r.rt, 4, 0).padding = new RectOffset(Mathf.RoundToInt(k.rowSidePad), Mathf.RoundToInt(k.rowSidePad), 14, 16); UiKit.Le(r.rt.gameObject, flexW: 1, flexH: 0);
            Layer(r.rt, "Line", Ring(k.rowCorner, 2), k.rowLine);
            r.label = Text(r.rt, label, k.rowLabelFont, k.white, true); r.help = Text(r.rt, help ?? "", k.rowHelpFont, k.ink2); r.help.gameObject.SetActive(!string.IsNullOrEmpty(help));
            r.choice = Choice(r.rt, values, names, value, onChange); return r;
        }

        // ---------------------------------------------------------------- pills

        /// <summary>A dark pill with a thin gold line. Put it in a RowBox, where it is as wide as its words. colour: of the text, gold when left out.</summary>
        public static UiPill Pill(Transform parent, string text, Color? colour = null)
        {
            var k = K; var p = PillBody(parent, "Pill", UiArt.Pill, k.pillHeight); p.fill.color = PillFill(k.pillFill, k.pillFill.a);
            p.rim.color = k.pillLine; p.label.color = colour ?? k.gold; p.SetText(text); return p;
        }

        /// <summary>A pill in an element's colour with its gem: "Grove boss" and, quieter behind it, "weak to Ember".</summary>
        public static UiPill ElementPill(Transform parent, int element, string text, string small = null) { var p = Pill(parent, text); p.SetText(text, small); p.SetElement(element); return p; }

        /// <summary>A gold pill with dark capitals, for "New best".</summary>
        public static UiPill GoldPill(Transform parent, string text = "New best")
        {
            // the painted pill is nearly black and cannot be tinted gold, so this one is always drawn in code
            var k = K; var p = PillBody(parent, "GoldPill", null, k.pillHeight); p.fill.color = Color.white; Gold(p.fill); p.rim.color = k.goldEdge;
            p.label.color = k.darkInk; p.label.fontStyle |= FontStyles.UpperCase; p.label.characterSpacing = 8; p.SetText(text); return p;
        }

        /// <summary>The "On team" ribbon: solid colour, dark capitals, a tick. Place it in the corner of a card; it keeps its own size.</summary>
        public static UiPill Ribbon(Transform parent, string text, Color colour)
        {
            var k = K; var p = PillBody(parent, "Ribbon", null, k.ribbonHeight); p.fill.color = colour; p.rim.color = new Color(0, 0, 0, 0);
            p.gem.sprite = IconSprite(UiIcon.Tick); p.gem.color = k.darkInk; p.gem.gameObject.SetActive(true); Pin(p.gem.gameObject, 28, 28);
            p.label.color = k.darkInk; p.label.fontStyle |= FontStyles.UpperCase; p.label.characterSpacing = 8; p.SetText(text); Hug(p.rt); return p;
        }

        static UiPill PillBody(Transform parent, string name, Sprite art, float height)
        {
            var k = K; float r = height * 0.5f; var p = new UiPill();
            p.fill = UiKit.Img(parent, name, Color.white, art != null ? art : UiKit.Rounded(r)); p.rt = p.fill.rectTransform;
            if (art != null) p.fill.pixelsPerUnitMultiplier = 30f / r;   // its ends are 30 px round
            Across(p.rt, 8, TextAnchor.MiddleCenter, 18, 18); UiKit.Le(p.rt.gameObject, minH: height, prefH: height, flexW: 0, flexH: 0);
            p.rim = Layer(p.rt, "Rim", Ring(r, 2), k.pillLine);
            p.gem = UiKit.Img(p.rt, "Gem", Color.white); p.gem.preserveAspect = true; Pin(p.gem.gameObject, k.pillGem, k.pillGem); p.gem.gameObject.SetActive(false);
            p.label = Text(p.rt, "", k.pillFont, k.gold, true, TextAlignmentOptions.Center, true); p.small = Text(p.rt, "", k.pillFont, k.ink2, false, TextAlignmentOptions.Center, true);
            return p;
        }

        /// <summary>Makes a pill or other part size itself when it is placed by hand instead of in a layout.</summary>
        public static void Hug(RectTransform rt)
        {
            var f = rt.gameObject.GetComponent<ContentSizeFitter>(); if (f == null) f = rt.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        /// <summary>Puts a part at a corner or side of its parent, outside any layout. at: 0 to 1 from the bottom left; offset in px from there.</summary>
        public static void Place(RectTransform rt, Vector2 at, Vector2 offset)
        {
            var le = rt.gameObject.GetComponent<LayoutElement>(); if (le == null) le = rt.gameObject.AddComponent<LayoutElement>(); le.ignoreLayout = true;
            rt.anchorMin = rt.anchorMax = rt.pivot = at; rt.anchoredPosition = offset;
        }

        // ---------------------------------------------------------------- cards

        /// <summary>A card of a fixed height. With a click the whole card is the button. Lay out its content yourself, or call UiKit.Vert or Horz on it.</summary>
        public static UiCard Card(Transform parent, string name, float height, Action click = null)
        {
            var k = K; var art = UiArt.Get("ui-card-frame", 40); var c = new UiCard();
            float corner = art != null ? 6 : k.cardCorner, inset = art != null ? k.cardArtRim : k.cardRim;
            c.fill = UiKit.Img(parent, name, Color.white, art != null ? art : UiKit.Rounded(corner), true); c.rt = c.fill.rectTransform;
            if (art != null) c.fill.pixelsPerUnitMultiplier = Mathf.Max(0.1f, k.cardArtScale); else Shade(c.fill, k.cardTop, k.cardBottom);
            UiKit.Le(c.rt.gameObject, minH: height, prefH: height, flexW: 1, flexH: 0);
            c.glow = Layer(c.rt, "Glow", Glow(corner, k.glowSize), Color.white, k.glowSize);
            c.content = UiKit.Rect(c.rt, "Content"); UiKit.Stretch(c.content, inset, inset, inset, inset); c.content.gameObject.AddComponent<RectMask2D>();
            // the left edge: a wide rounded bar, cut by a narrow window, so its outer corners follow the card
            var window = UiKit.Rect(c.rt, "Edge"); window.anchorMin = Vector2.zero; window.anchorMax = new Vector2(0, 1); window.pivot = new Vector2(0, 0.5f);
            window.offsetMin = new Vector2(inset, inset); window.offsetMax = new Vector2(inset + k.cardEdge, -inset); window.gameObject.AddComponent<RectMask2D>();
            float er = Mathf.Max(2, corner - inset); c.edge = UiKit.Img(window, "Colour", Color.white, UiKit.Rounded(er)); var e = c.edge.rectTransform;
            e.anchorMin = Vector2.zero; e.anchorMax = new Vector2(0, 1); e.pivot = new Vector2(0, 0.5f); e.offsetMin = Vector2.zero; e.offsetMax = new Vector2(k.cardEdge + er * 2 + 4, 0);
            c.rim = Layer(c.rt, "Rim", Ring(corner, k.cardRim + 1), k.goldDim);
            c.SetEdge(new Color(0, 0, 0, 0)); c.SetSelected(false, k.gold);
            if (click != null)
            {
                var b = new UiButton { rt = c.rt, fill = c.fill, edge = c.rim }; UiKit.MakeClickable(b, click, Color.white); c.button = b.button;
            }
            return c;
        }

        /// <summary>The colour of a card's middle, for pictures that fade into it.</summary>
        public static Color CardColour { get { var c = UiArt.Get("ui-card-frame", 40) != null ? K.panelArtColour : Color.Lerp(K.cardTop, K.cardBottom, 0.5f); c.a = 1; return c; } }

        /// <summary>
        /// A picture on the right part of a card that fades into the card towards the left. share: how much of the width it
        /// takes. focus: which part stays in view when the picture is taller than the card, 0 the top, 1 the bottom. Call it
        /// before adding text, so the text draws on top.
        /// </summary>
        public static Image CardPicture(UiCard card, Sprite sprite, float share = 0.6f, float focus = 0.28f)
        {
            if (sprite == null) return null;
            var box = UiKit.CoverImage(card.content, "Picture", sprite, Color.white); box.anchorMin = new Vector2(1 - share, 0); box.SetAsFirstSibling(); box.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var im = box.GetChild(0).GetComponent<Image>(); im.rectTransform.pivot = new Vector2(0.5f, 1 - focus);
            var fade = UiKit.Img(box, "Fade", CardColour); fade.sprite = FadeRight(); UiKit.Stretch(fade.rectTransform); fade.rectTransform.anchorMax = new Vector2(0.65f, 1);
            return im;
        }

        // ---------------------------------------------------------------- stats, stars, portraits, bars

        /// <summary>"HEALTH 115" on one line.</summary>
        public static UiStat Stat(Transform parent, string label, string value)
        {
            var k = K; var s = new UiStat { rt = UiKit.Rect(parent, "Stat") }; Across(s.rt, 8, TextAnchor.LowerLeft); UiKit.Le(s.rt.gameObject, flexW: 0, flexH: 0);
            s.label = StatLabel(s.rt, label); s.value = Text(s.rt, "", k.statFont, k.white, true, TextAlignmentOptions.BottomLeft, true); s.label.margin = new Vector4(0, 0, 0, 4);   // both sit on one line
            s.label.alignment = TextAlignmentOptions.BottomLeft; s.Set(value); return s;
        }

        /// <summary>A dark tile with the label over the value. Tiles in a RowBox share the width.</summary>
        public static UiStat StatTile(Transform parent, string label, string value)
        {
            var k = K; var bg = UiKit.Img(parent, "StatTile", k.statTile, UiKit.Rounded(12)); var s = new UiStat { rt = bg.rectTransform };
            UiKit.Vert(s.rt, 0, 0).padding = new RectOffset(14, 14, 8, 8); UiKit.Le(s.rt.gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0); Layer(s.rt, "Line", Ring(12, 1), k.rowLine);
            s.label = StatLabel(s.rt, label); s.value = Text(s.rt, "", k.statFont, k.white, true, TextAlignmentOptions.Left, true); s.Set(value); return s;
        }

        static TextMeshProUGUI StatLabel(Transform parent, string s)
        {
            var t = Text(parent, s, K.smallFont, K.ink3, false, TextAlignmentOptions.Left, true); t.fontStyle = FontStyles.UpperCase; t.characterSpacing = 4; return t;
        }

        /// <summary>Three small stars, n of them won. size below 0: 36.</summary>
        public static UiStarRow Stars(Transform parent, int n, float size = -1)
        {
            var k = K; float z = size > 0 ? size : k.miniStar; var s = new UiStarRow { rt = UiKit.Rect(parent, "Stars"), full = new Image[3], empty = new Image[3] };
            Across(s.rt, k.miniStarGap, TextAnchor.MiddleLeft); UiKit.Le(s.rt.gameObject, flexW: 0, flexH: 0);
            for (int i = 0; i < 3; i++)
            {
                var slot = UiKit.Rect(s.rt, "Star" + i); Pin(slot.gameObject, z, z);
                s.empty[i] = EmptyStar(slot); s.full[i] = FullStar(slot);
            }
            s.Set(n); return s;
        }

        static Image EmptyStar(Transform slot)
        {
            var im = UiKit.Img(slot, "Empty", K.starEmptyFill); im.sprite = UiKit.Star(false); UiKit.Stretch(im.rectTransform);
            var line = UiKit.Img(im.transform, "Line", K.starEmptyLine); line.sprite = UiKit.Star(true); UiKit.Stretch(line.rectTransform); return im;
        }

        static Image FullStar(Transform slot)
        {
            var art = UiArt.Get("ui-star-result"); var im = UiKit.Img(slot, "Full", art != null ? Color.white : K.goldTop); im.sprite = art != null ? art : UiKit.Star(false); im.preserveAspect = true; UiKit.Stretch(im.rectTransform); return im;
        }

        /// <summary>One star, won or empty, for a line that has only one.</summary>
        public static RectTransform Star(Transform parent, bool won, float size)
        {
            var slot = UiKit.Rect(parent, "Star"); Pin(slot.gameObject, size, size); if (won) FullStar(slot); else EmptyStar(slot); return slot;
        }

        /// <summary>A round portrait. Fill it with SetHero, SetBoss or Set. With a click it is a button (keep it 96 or more across).</summary>
        public static UiPortrait Portrait(Transform parent, float size, Action click = null)
        {
            var k = K; var p = new UiPortrait(); var circle = UiKit.Rounded(size * 0.5f);
            p.rt = UiKit.Rect(parent, "Portrait"); p.rt.sizeDelta = new Vector2(size, size); Pin(p.rt.gameObject, size, size);
            p.disc = UiKit.Img(p.rt, "Disc", k.cardTop, circle, click != null); UiKit.Stretch(p.disc.rectTransform, 1, 1, 1, 1);
            p.disc.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            p.picture = UiKit.Img(p.disc.transform, "Picture", Color.white); UiKit.Stretch(p.picture.rectTransform); p.picture.rectTransform.pivot = new Vector2(0.5f, 1);   // a tall picture keeps its top, where the face is
            p.picture.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            p.letter = Text(p.disc.transform, "", size * 0.5f, k.white, true, TextAlignmentOptions.Center, true); UiKit.Stretch(p.letter.rectTransform);
            p.veil = UiKit.Img(p.disc.transform, "Veil", k.portraitGrey); UiKit.Stretch(p.veil.rectTransform);
            p.ring = UiKit.Img(p.rt, "Ring", k.gold, Ring(size * 0.5f, k.portraitRing)); UiKit.Stretch(p.ring.rectTransform);
            p.gem = UiKit.Img(p.rt, "Gem", Color.white); p.gem.preserveAspect = true; var g = p.gem.rectTransform; Centre(g, size * 0.32f); g.anchorMin = g.anchorMax = new Vector2(0.87f, 0.13f);
            p.SetGreyed(false); p.ShowGem(false); p.picture.gameObject.SetActive(false);
            if (click != null) { var b = new UiButton { rt = p.rt, fill = p.disc }; UiKit.MakeClickable(b, click, Color.white); p.button = b.button; }
            return p;
        }

        /// <summary>A bar that fills from the left. framed: inside the painted ui-bar-frame, for a big bar. height below 0: 28.</summary>
        public static UiBar Bar(Transform parent, Color colour, double share, float height = -1, bool framed = false)
        {
            var k = K; float h = height > 0 ? height : k.barHeight; var b = new UiBar();
            b.back = UiKit.Img(parent, "Bar", k.barBack, UiKit.Rounded(8)); b.rt = b.back.rectTransform; UiKit.Le(b.rt.gameObject, minW: 0, minH: h, prefW: 0, prefH: h, flexW: 1, flexH: 0);
            b.fill = UiKit.Img(b.rt, "Fill", colour, UiKit.Rounded(8)); UiKit.Stretch(b.fill.rectTransform); Shade(b.fill, new Color(0.78f, 0.78f, 0.78f, 1), Color.white, Color.white, 0.3f);
            var art = framed ? UiArt.BarFrame : null;
            if (art != null) { var f = Layer(b.rt, "Frame", art, Color.white, 6); f.pixelsPerUnitMultiplier = Mathf.Max(1, 64f / (h + 12)); }
            else Layer(b.rt, "Line", Ring(8, 2), k.rowLine);
            b.Set(share); return b;
        }

        // ---------------------------------------------------------------- icons

        static readonly Dictionary<UiIcon, Sprite> icons = new Dictionary<UiIcon, Sprite>();

        static bool OwnColours(UiIcon i) => i == UiIcon.Flask || i == UiIcon.Check || i == UiIcon.Cross;

        /// <summary>An icon of a fixed size. tint: gold when left out; icons with their own colours ignore it.</summary>
        public static Image Icon(Transform parent, UiIcon icon, float size, Color? tint = null)
        {
            var im = UiKit.Img(parent, icon + "Icon", OwnColours(icon) ? Color.white : tint ?? K.gold); im.sprite = IconSprite(icon); im.preserveAspect = true;
            im.rectTransform.sizeDelta = new Vector2(size, size); Pin(im.gameObject, size, size); return im;
        }

        /// <summary>The icon of a boss attack (strike, sweep, frost, slash, silence, drain, mega) or board piece (spike, shell, eye, lock): the painted one in the tint, else the fight screen's drawn one.</summary>
        public static Image KindIcon(Transform parent, string kind, float size, Color tint)
        {
            var art = UiArt.Icon(kind); var im = UiKit.Img(parent, "Kind-" + kind, art != null ? tint : Color.white); im.sprite = art != null ? art : HeroesGame.PlateIcon(kind); im.preserveAspect = true;
            im.rectTransform.sizeDelta = new Vector2(size, size); Pin(im.gameObject, size, size); return im;
        }

        /// <summary>The painted mark of a hero piece's power in a tint; nothing at all when the painting is missing.</summary>
        public static Image PieceIcon(Transform parent, string key, float size, Color tint)
        {
            var art = UiArt.PieceIcon(key); if (art == null) return null;
            var im = UiKit.Img(parent, "Piece-" + key, tint); im.sprite = art; im.preserveAspect = true;
            im.rectTransform.sizeDelta = new Vector2(size, size); Pin(im.gameObject, size, size); return im;
        }

        /// <summary>The mark of a hero piece's power, or the hero's own face in a ring while that mark has no painting.</summary>
        public static void PieceMark(Transform parent, string hero, string key, float size, int element)
        {
            if (PieceIcon(parent, key, size, Element(element)) != null) return;
            var a = HeroArtLibrary.HeroArt(hero); Portrait(parent, size).Set(a != null ? a.bust : null, hero, element);
        }

        // The mockup's icons are drawn on a 48 x 48 grid with y down; the painter works from -1 to 1 with y up.
        static Vector2 G(float x, float y) => new Vector2((x - 24) / 24, (24 - y) / 24);

        static float Line(Vector2 q, float width, params float[] xy)
        {
            float d = 9; for (int i = 0; i + 3 < xy.Length; i += 2) d = Mathf.Min(d, BossPaint.Capsule(q, G(xy[i], xy[i + 1]), G(xy[i + 2], xy[i + 3]), width / 48, width / 48)); return d;
        }

        static Vector2[] Shape(params float[] xy) { var v = new Vector2[xy.Length / 2]; for (int i = 0; i < v.Length; i++) v[i] = G(xy[i * 2], xy[i * 2 + 1]); return v; }

        /// <summary>The drawn sprite of an icon, 96 px, kept after the first use.</summary>
        public static Sprite IconSprite(UiIcon icon)
        {
            if (icons.TryGetValue(icon, out var s) && s != null) return s;
            s = PaintIcon(icon, K.gold).ToSprite("UiIcon" + icon, new Vector2(0.5f, 0.5f)); s.hideFlags = HideFlags.DontSave; s.texture.hideFlags = HideFlags.DontSave;
            return icons[icon] = s;
        }

        static BossPaint PaintIcon(UiIcon icon, Color gold)
        {
            var p = new BossPaint(96, 96); const float soft = 0.02f;
            BossPaint.Shade Flat(Color c) => (q, d, n) => c;
            var w = Flat(Color.white);
            switch (icon)
            {
                case UiIcon.Gear:
                    p.Fill(q =>
                    {
                        float d = BossPaint.Circle(q, Vector2.zero, 15.5f / 24);
                        for (int i = 0; i < 4; i++) d = Mathf.Min(d, BossPaint.Box(q, Vector2.zero, new Vector2(3.6f / 24, 20f / 24), 0.04f, i * 45));
                        return Mathf.Max(Mathf.Abs(d) - 1.6f / 24, -9);
                    }, w, soft);
                    p.Fill(q => Mathf.Abs(q.magnitude - 6.5f / 24) - 2.2f / 24, w, soft); break;
                case UiIcon.Flask:
                    p.Fill(q => BossPaint.Poly(q, Shape(14, 31, 34, 31, 38, 41, 10, 41)), Flat(new Color(0.69f, 0.55f, 1f)), soft);
                    p.Fill(q => Line(q, 3.5f, 18, 5, 30, 5), Flat(gold), soft);
                    p.Fill(q => Line(q, 3.5f, 20, 5, 20, 18, 8, 39, 11, 44, 37, 44, 40, 39, 28, 18, 28, 5), Flat(gold), soft);
                    p.Fill(q => Mathf.Min(BossPaint.Circle(q, G(21, 36), 2f / 24), BossPaint.Circle(q, G(28, 34), 1.5f / 24)), w, soft); break;
                case UiIcon.Chevron: p.Fill(q => Line(q, 5, 18, 10, 32, 24, 18, 38), w, soft); break;
                case UiIcon.Play: p.Fill(q => BossPaint.Poly(q, Shape(14, 8, 40, 24, 14, 40)), w, soft); break;
                case UiIcon.Restart:
                    p.Fill(q =>
                    {
                        // three quarters and a bit of a circle; the gap is the eighth between right and upper right
                        float an = Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg;
                        return an > 0 && an < 45 ? Mathf.Min((q - G(38, 24)).magnitude, (q - G(33.9f, 14.1f)).magnitude) - 2.25f / 24 : Mathf.Abs(q.magnitude - 14f / 24) - 2.25f / 24;
                    }, w, soft);
                    p.Fill(q => Line(q, 4.5f, 36, 6, 36, 16, 26, 16), w, soft); break;
                case UiIcon.Team:
                    foreach (float x in new[] { 15f, 33f })
                    {
                        p.Fill(q => BossPaint.Circle(q, G(x, 16), 6f / 24), w, soft);
                        p.Fill(q => Mathf.Max(BossPaint.Ellipse(q, G(x, 38), new Vector2(11f / 24, 13f / 24)), G(0, 38).y - q.y), w, soft);
                    }
                    break;
                case UiIcon.Copy:
                    p.Fill(q => Line(q, 3.5f, 9, 34, 9, 6, 32, 6), w, soft);
                    p.Fill(q => Mathf.Abs(BossPaint.Box(q, G(28, 28), new Vector2(12f / 24, 14f / 24), 4f / 24)) - 1.75f / 24, w, soft); break;
                case UiIcon.Info:
                    p.Fill(q => Mathf.Abs(q.magnitude - 20f / 24) - 1.75f / 24, w, soft);
                    p.Fill(q => Mathf.Min(BossPaint.Box(q, G(24, 28), new Vector2(2.5f / 24, 8f / 24), 0.06f), BossPaint.Circle(q, G(24, 13.5f), 3f / 24)), w, soft); break;
                case UiIcon.Check:
                    p.Fill(q => q.magnitude - 20f / 24, Flat(new Color32(0x2f, 0x6b, 0x3a, 255)), soft); p.Fill(q => Line(q, 5, 14, 25, 21, 32, 35, 17), Flat(new Color32(0xc9, 0xf5, 0xcf, 255)), soft); break;
                case UiIcon.Cross:
                    p.Fill(q => q.magnitude - 20f / 24, Flat(new Color32(0x5a, 0x22, 0x28, 255)), soft); p.Fill(q => Mathf.Min(Line(q, 5, 16, 16, 32, 32), Line(q, 5, 32, 16, 16, 32)), Flat(new Color32(0xff, 0xb4, 0xa8, 255)), soft); break;
                case UiIcon.Tick: p.Fill(q => Line(q, 6, 9, 25, 19, 35, 39, 13), w, soft); break;
                case UiIcon.Plus: p.Fill(q => Mathf.Min(Line(q, 6, 10, 24, 38, 24), Line(q, 6, 24, 10, 24, 38)), w, soft); break;
                case UiIcon.Minus: p.Fill(q => Line(q, 6, 10, 24, 38, 24), w, soft); break;
            }
            return p;
        }
    }
}
