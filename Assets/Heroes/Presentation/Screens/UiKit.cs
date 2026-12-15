using System;
using System.Collections.Generic;
using Heroes.Presentation.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>Scales the 1080 x 2400 design frame to fit its parent, the same way HeroesGame fits its play area.</summary>
    public sealed class UiFrameFit : MonoBehaviour
    {
        public RectTransform parent, frame; public float w = 1080, h = 2400;
        void LateUpdate()
        {
            if (parent == null || frame == null) return;
            var s = parent.rect.size; if (s.x <= 0 || s.y <= 0) return;
            float k = Mathf.Min(s.x / w, s.y / h);
            frame.localScale = new Vector3(k, k, 1);
        }
    }

    /// <summary>
    /// Whether menu motion plays: screen entrances, the results count-up and star pops, switch knobs that slide. It is off
    /// while PlayMode tests drive the app (HeroesApp.AutoOpen off), because the menu screenshots are taken 3 frames after a
    /// screen opens and must show the finished screen. A capture test that wants the motion sets ForceInTests and clears it
    /// after. With motion off every screen lands at once on its rest state. Button presses are not gated: they only move
    /// while a pointer is down and rest at scale 1.
    /// </summary>
    public static class MenuMotion
    {
        /// <summary>Set by a capture test to see the motion while HeroesApp.AutoOpen is off.</summary>
        public static bool ForceInTests;
        public static bool Plays => HeroesApp.AutoOpen || ForceInTests;
        /// <summary>The Reduced motion setting: fades stay, slides, scale pops and shakes go.</summary>
        public static bool Reduced => SettingsStore.I.GetBool(HeroesSettings.ReducedMotion);
        /// <summary>Frame step for menu motion. Time.deltaTime, so a capture test at a fixed 60 fps sees N frames as N/60 s.</summary>
        public static float Dt => Mathf.Min(Time.deltaTime, 0.05f);
    }

    /// <summary>Calls tick with the frame step every frame while its GameObject is active. Menus are plain classes, so they borrow this for timelines.</summary>
    public sealed class UiTicker : MonoBehaviour
    {
        public Action<float> tick;
        void Update() { tick?.Invoke(MenuMotion.Dt); }
    }

    /// <summary>
    /// Keeps a strip on the bottom edge of a sibling rect, out of the layout: the scroll fade, which sits after the scroll
    /// view (outside its mask) so it draws over the list's cut edge. Placed after layout each frame, in the parent's space.
    /// </summary>
    public sealed class UiEdgeFollow : MonoBehaviour
    {
        public RectTransform target; public float height;
        void LateUpdate() { Place(); }
        public void Place()
        {
            if (target == null) return;
            var r = (RectTransform)transform; var tr = target.rect; Vector3 lp = target.localPosition;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(tr.width, height);
            // centred pivot, so the flip that makes the gradient opaque at the bottom turns it in place
            r.localPosition = new Vector3(lp.x + tr.center.x, lp.y + tr.yMin + height * 0.5f, lp.z);
        }
    }

    /// <summary>A button that sinks while held and springs back past its size on release. Rests at scale 1, so a still menu is unchanged.</summary>
    public sealed class UiPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Selectable target;
        // stays enabled (uGUI sends pointer events only to enabled components); live says whether Update has work
        bool down, live; float s = 1, v;
        /// <summary>Current scale, for tests.</summary>
        public float Scale => s;

        public void OnPointerDown(PointerEventData e) { if (target != null && !target.IsInteractable()) return; down = true; live = true; }
        public void OnPointerUp(PointerEventData e) { down = false; }
        public void OnPointerExit(PointerEventData e) { down = false; }

        void Update()
        {
            if (!live) return;
            var k = Tuning<UiKitTuning>.I; float dt = MenuMotion.Dt;
            float goal = down ? k.pressScale : 1f;
            // a damped spring: quick to sink, and a small overshoot on the way back
            v += (k.pressSpring * (goal - s) - k.pressDamping * v) * dt;
            s += v * dt;
            if (!down && Mathf.Abs(s - 1f) < 0.002f && Mathf.Abs(v) < 0.02f) { Rest(); return; }
            transform.localScale = new Vector3(s, s, 1);
        }

        void Rest() { s = 1; v = 0; live = false; transform.localScale = Vector3.one; }
        void OnDisable() { down = false; Rest(); }

        /// <summary>Add the press motion to a button's rect.</summary>
        public static UiPress On(Selectable sel)
        {
            var p = sel.gameObject.GetComponent<UiPress>(); if (p == null) p = sel.gameObject.AddComponent<UiPress>();
            p.target = sel; return p;
        }
    }

    /// <summary>A screen entrance: the root (scrim and all) fades in while the panel rises and grows into place. Hide stays instant.</summary>
    public sealed class UiEnter : MonoBehaviour
    {
        public CanvasGroup group; public RectTransform panel;
        Vector2 rest; bool restSet, reduced; float t = -1;
        public bool Running => t >= 0;

        public void Play(bool reducedMotion)
        {
            if (!restSet) { rest = panel.anchoredPosition; restSet = true; }
            reduced = reducedMotion; t = 0; enabled = true; Apply(0);
            HeroesAudio.ScreenOpen();
        }

        public void Finish()
        {
            if (!restSet && panel != null) { rest = panel.anchoredPosition; restSet = true; }
            t = -1; enabled = false;
            if (group != null) group.alpha = 1;
            if (panel != null) { panel.anchoredPosition = rest; panel.localScale = Vector3.one; }
        }

        void Update()
        {
            if (t < 0) { enabled = false; return; }
            t += MenuMotion.Dt;
            float d = Mathf.Max(0.01f, Tuning<UiKitTuning>.I.enterTime);
            if (t >= d) { Finish(); return; }
            Apply(t / d);
        }

        void Apply(float p)
        {
            var k = Tuning<UiKitTuning>.I;
            group.alpha = Heroes.VFX.Ease.OutCubic(p / Mathf.Max(0.01f, k.enterFadeShare));
            if (reduced) { panel.anchoredPosition = rest; panel.localScale = Vector3.one; return; }
            panel.anchoredPosition = rest + new Vector2(0, -k.enterRise * (1 - Heroes.VFX.Ease.OutCubic(p)));
            float sc = Mathf.LerpUnclamped(k.enterScale, 1f, Heroes.VFX.Ease.OutBack(p, k.enterOvershoot));
            panel.localScale = new Vector3(sc, sc, 1);
        }

        void OnDisable() { if (t >= 0) Finish(); }
    }

    /// <summary>Moves a rect to a goal position with an easing step each frame, then stops. Used by the switch knob.</summary>
    public sealed class UiSlide : MonoBehaviour
    {
        public Vector2 goal;
        void Update()
        {
            var rt = (RectTransform)transform;
            float a = 1f - Mathf.Exp(-Tuning<UiKitTuning>.I.knobSpeed * MenuMotion.Dt);
            rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, goal, a);
            if ((rt.anchoredPosition - goal).sqrMagnitude < 0.25f) { rt.anchoredPosition = goal; enabled = false; }
        }
        void OnDisable() { ((RectTransform)transform).anchoredPosition = goal; }
    }

    /// <summary>A button made by UiKit: border, fill, label.</summary>
    public sealed class UiButton
    {
        public RectTransform rt; public Button button; public Image edge, fill; public TextMeshProUGUI label;
        public void SetLabel(string s) { label.text = s; }
        public void SetColors(Color fillColour, Color edgeColour) { fill.color = fillColour; edge.color = edgeColour; }
        public bool Interactable { get => button.interactable; set => button.interactable = value; }
        public void SetActive(bool on) { rt.gameObject.SetActive(on); }
    }

    /// <summary>A switch drawn as a pill with a knob.</summary>
    public sealed class UiSwitch
    {
        public RectTransform rt; public Image track; public RectTransform knob; UiTheme t; public bool On { get; private set; }
        public UiSwitch(UiTheme theme) { t = theme; }
        public void Set(bool on)
        {
            bool changed = On != on;
            On = on; track.color = on ? t.toggleOn : t.toggleOff;
            float pad = 8, kw = knob.sizeDelta.x;
            var goal = new Vector2(on ? t.toggleSize.x - kw - pad : pad, 0);
            // a tap on a shown switch slides the knob over; a hidden one, or menus without motion, snap
            var sl = knob.GetComponent<UiSlide>(); if (sl == null) sl = knob.gameObject.AddComponent<UiSlide>();
            sl.goal = goal;
            // a refresh with the same value (the store redraws the rows the frame after a tap) leaves a running slide alone
            if (!changed && sl.enabled && knob.gameObject.activeInHierarchy) return;
            if (changed && MenuMotion.Plays && !MenuMotion.Reduced && knob.gameObject.activeInHierarchy) sl.enabled = true;
            else { sl.enabled = false; knob.anchoredPosition = goal; }
        }
    }

    /// <summary>A labelled row with a switch. The whole row is the tap target.</summary>
    public sealed class UiToggleRow
    {
        public RectTransform rt; public Button button; public UiSwitch sw; public TextMeshProUGUI label, help; public CanvasGroup group;
        public string key; public Action<bool> onChange;
        public bool Value => sw.On;
        public void Set(bool on) { sw.Set(on); }
        public void SetEnabled(bool on) { button.interactable = on; group.alpha = on ? 1f : Tuning<UiKitTuning>.I.disabledRowAlpha; }
    }

    /// <summary>Row with a minus button, a number and a plus button.</summary>
    public sealed class UiStepperRow
    {
        public RectTransform rt; public TextMeshProUGUI label, help, value; public UiButton minus, plus;
        public string key; public int min, max;
        /// <summary>The shown value. The buttons step from this, so a Set from outside (Reset to defaults) is never stepped from an old number.</summary>
        public int Current { get; private set; }
        public void Set(int v) { Current = v; value.text = v.ToString(); minus.Interactable = v > min; plus.Interactable = v < max; }
    }

    /// <summary>Row that cycles through named choices on a tap.</summary>
    public sealed class UiChoiceRow
    {
        public RectTransform rt; public TextMeshProUGUI label, help; public UiButton cycle;
        public string key, current; public string[] values, names;
        public void Set(string v) { current = v; int i = Array.IndexOf(values, v); cycle.SetLabel(i >= 0 && i < names.Length ? names[i] : v); }
    }

    /// <summary>Helpers that build uGUI from code with layout groups. Everything takes its look from UiTheme.</summary>
    public static class UiKit
    {
        // ---- rounded sprites, 9-sliced ----
        static readonly Dictionary<int, Sprite> rounded = new Dictionary<int, Sprite>();

        public static Sprite Rounded(float radius)
        {
            int r = Mathf.Max(1, Mathf.RoundToInt(radius));
            if (rounded.TryGetValue(r, out var s) && s != null) return s;
            int size = 2 * r + 4;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    float cx = Mathf.Clamp(fx, r, size - r), cy = Mathf.Clamp(fy, r, size - r);
                    float d = Mathf.Sqrt((fx - cx) * (fx - cx) + (fy - cy) * (fy - cy));
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r + 1, r + 1, r + 1, r + 1));
            s.hideFlags = HideFlags.DontSave;
            rounded[r] = s; return s;
        }

        public static string HexOf(Color c) { return ColorUtility.ToHtmlStringRGB(c); }
        public static string Tint(string text, Color c) { return "<color=#" + HexOf(c) + ">" + text + "</color>"; }

        // ---- rects and layout ----
        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            return rt;
        }

        public static void Stretch(RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
        }

        public static LayoutElement Le(GameObject go, float minW = -1, float minH = -1, float prefW = -1, float prefH = -1, float flexW = -1, float flexH = -1)
        {
            var le = go.GetComponent<LayoutElement>(); if (le == null) le = go.AddComponent<LayoutElement>();
            le.minWidth = minW; le.minHeight = minH; le.preferredWidth = prefW; le.preferredHeight = prefH; le.flexibleWidth = flexW; le.flexibleHeight = flexH;
            return le;
        }

        public static VerticalLayoutGroup Vert(RectTransform rt, float spacing, float pad, TextAnchor align = TextAnchor.UpperLeft, bool expandW = true)
        {
            var v = rt.gameObject.GetComponent<VerticalLayoutGroup>(); if (v == null) v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; int p = Mathf.RoundToInt(pad); v.padding = new RectOffset(p, p, p, p); v.childAlignment = align;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = expandW; v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup Horz(RectTransform rt, float spacing, float pad, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var h = rt.gameObject.GetComponent<HorizontalLayoutGroup>(); if (h == null) h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; int p = Mathf.RoundToInt(pad); h.padding = new RectOffset(p, p, p, p); h.childAlignment = align;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            return h;
        }

        public static RectTransform VBox(Transform parent, string name, float spacing, float pad = 0, TextAnchor align = TextAnchor.UpperLeft)
        { var rt = Rect(parent, name); Vert(rt, spacing, pad, align); return rt; }

        public static RectTransform HBox(Transform parent, string name, float spacing, float pad = 0, TextAnchor align = TextAnchor.MiddleLeft)
        { var rt = Rect(parent, name); Horz(rt, spacing, pad, align); return rt; }

        public static void FitHeight(RectTransform rt)
        {
            var f = rt.gameObject.GetComponent<ContentSizeFitter>(); if (f == null) f = rt.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = ContentSizeFitter.FitMode.Unconstrained; f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        public static Image Img(Transform parent, string name, Color c, Sprite sprite = null, bool raycast = false)
        {
            var rt = Rect(parent, name); var im = rt.gameObject.AddComponent<Image>();
            im.color = c; im.raycastTarget = raycast;
            if (sprite != null) { im.sprite = sprite; im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1f; }
            return im;
        }

        /// <summary>A rounded rect with a border. Put layout groups and children on the returned rect; the fill sits behind them.</summary>
        public static RectTransform Card(Transform parent, string name, Color fill, Color edge, float radius, float border, out Image edgeImg, out Image fillImg)
        {
            var edgeI = Img(parent, name, edge, Rounded(radius), true);
            var rt = edgeI.rectTransform;
            var fillI = Img(rt, "Fill", fill, Rounded(Mathf.Max(1, radius - border)), false);
            fillI.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Stretch(fillI.rectTransform, border, border, border, border);
            fillI.transform.SetAsFirstSibling();
            edgeImg = edgeI; fillImg = fillI; return rt;
        }

        public static RectTransform Card(Transform parent, string name, Color fill, Color edge, float radius, float border)
        { return Card(parent, name, fill, edge, radius, border, out _, out _); }

        // ---- painted backdrops ----
        static Sprite gradient;
        /// <summary>A 1 x 64 white sprite whose alpha runs from 1 at the top to 0 at the bottom. Tint it with Image.color.</summary>
        public static Sprite FadeDown()
        {
            if (gradient != null) return gradient;
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[64];
            for (int y = 0; y < 64; y++) px[y] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * y / 63f));   // row 0 is the bottom
            tex.SetPixels32(px); tex.Apply(false, true);
            gradient = Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f), 100f);
            gradient.hideFlags = HideFlags.DontSave;
            return gradient;
        }

        /// <summary>
        /// An image that fills its parent and keeps its aspect: scaled up until both sides are covered, the overflow cropped by a mask.
        /// Returns the masked container (stretched to the parent); the picture is its only child.
        /// </summary>
        public static RectTransform CoverImage(Transform parent, string name, Sprite sprite, Color tint)
        {
            var box = Rect(parent, name); Stretch(box);
            box.gameObject.AddComponent<RectMask2D>();
            var im = Img(box, "Picture", tint);
            im.sprite = sprite; im.preserveAspect = false;
            var r = im.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = Vector2.zero; r.sizeDelta = Vector2.zero;
            var fit = im.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = sprite != null && sprite.rect.height > 0 ? sprite.rect.width / sprite.rect.height : 1f;
            return box;
        }

        /// <summary>
        /// A darkened painted backdrop that fills a panel: the picture cover-fitted, a flat dim over it, and a fade into the panel
        /// colour at the bottom so text there stays easy to read. Ignores layout. Returns null when there is no sprite.
        /// </summary>
        public static RectTransform Backdrop(RectTransform parent, Sprite sprite, Color panelColour, float dim, float inset)
        {
            if (sprite == null) return null;
            var box = Rect(parent, "Backdrop");
            box.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Stretch(box, inset, inset, inset, inset);
            CoverImage(box, "Cover", sprite, Color.white);
            var d = Img(box, "Dim", new Color(Tuning<UiKitTuning>.I.backdropDim.r, Tuning<UiKitTuning>.I.backdropDim.g, Tuning<UiKitTuning>.I.backdropDim.b, dim)); Stretch(d.rectTransform);
            var f = Img(box, "Fade", panelColour, FadeDown()); f.type = Image.Type.Simple; Stretch(f.rectTransform);
            f.rectTransform.localScale = new Vector3(1, -1, 1);   // FadeDown is opaque at the top, this wants opaque at the bottom
            return box;
        }

        // ---- drawn stars (results), so no font needs the star glyph ----
        static Sprite starFull, starHollow;

        /// <summary>A five-point star drawn into a 128 px sprite, white in alpha. hollow: only an outline band, inner star at 62%.</summary>
        public static Sprite Star(bool hollow)
        {
            if (!hollow && starFull != null) return starFull;
            if (hollow && starHollow != null) return starHollow;
            const int S = 128;
            var outer = StarPoints(0.48f, 0.2f); var inner = StarPoints(0.48f * 0.62f, 0.2f * 0.62f);
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < 4; sy++)
                        for (int sx = 0; sx < 4; sx++)
                        {
                            float fx = (x + (sx + 0.5f) / 4f) / S, fy = (y + (sy + 0.5f) / 4f) / S;
                            if (InPoly(outer, fx, fy) && !(hollow && InPoly(inner, fx, fy))) hit++;
                        }
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.Min(255, hit * 16));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            s.hideFlags = HideFlags.DontSave;
            if (hollow) starHollow = s; else starFull = s;
            return s;
        }

        static Vector2[] StarPoints(float ro, float ri)
        {
            var p = new Vector2[10];
            for (int i = 0; i < 10; i++) { float a = Mathf.PI / 2 + i * Mathf.PI / 5, r = i % 2 == 0 ? ro : ri; p[i] = new Vector2(0.5f + r * Mathf.Cos(a), 0.47f + r * Mathf.Sin(a)); }
            return p;
        }

        static bool InPoly(Vector2[] p, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) inside = !inside;
            return inside;
        }

        // ---- text ----
        public static TextMeshProUGUI Text(Transform parent, string s, float size, Color c, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = s; t.fontSize = size; t.color = c; t.alignment = align; t.fontStyle = style; t.richText = true;
            t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        // ---- buttons ----
        public static UiButton Button(Transform parent, string label, UiTheme t, bool go, Action click, float height = -1, float fontSize = -1, TextAlignmentOptions align = TextAlignmentOptions.Center, float pad = 20)
        {
            var b = new UiButton();
            var rt = Card(parent, "Button", go ? t.buttonGo : t.button, go ? t.buttonGoEdge : t.buttonEdge, t.cardCorner, t.borderWidth, out b.edge, out b.fill);
            Vert(rt, 0, pad + t.borderWidth, align == TextAlignmentOptions.Center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
            Le(rt.gameObject, minH: height > 0 ? height : t.buttonHeight);
            b.rt = rt;
            b.button = rt.gameObject.AddComponent<Button>(); b.button.targetGraphic = b.fill;
            var cb = b.button.colors; cb.normalColor = Color.white; var uk = Tuning<UiKitTuning>.I; cb.highlightedColor = uk.buttonHighlight; cb.pressedColor = uk.buttonPressed; cb.disabledColor = uk.buttonDisabled; cb.fadeDuration = uk.buttonFade;
            b.button.colors = cb;
            UiPress.On(b.button);
            b.label = Text(rt, label, fontSize > 0 ? fontSize : t.fontButton, t.text, align, go ? FontStyles.Bold : FontStyles.Normal);
            if (click != null) b.button.onClick.AddListener(() => click());
            b.button.onClick.AddListener(() => { if (HeroesAudio.IsBackLabel(b.label.text)) HeroesAudio.UiBack(); else HeroesAudio.UiClick(); });
            return b;
        }

        // ---- scroll view ----
        public static RectTransform Scroll(Transform parent, string name, float spacing, float pad, out ScrollRect sr)
        {
            var root = Rect(parent, name);
            var bg = root.gameObject.AddComponent<Image>(); bg.color = new Color(0, 0, 0, 0); bg.raycastTarget = true;
            root.gameObject.AddComponent<RectMask2D>();
            sr = root.gameObject.AddComponent<ScrollRect>();
            var content = Rect(root, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            // Rect() makes a RectTransform with sizeDelta (100, 100). With stretched anchors that adds 100 to the width, so the content was 50 px too wide on each side.
            content.sizeDelta = Vector2.zero; content.anchoredPosition = Vector2.zero;
            Vert(content, spacing, pad); FitHeight(content);
            sr.content = content; sr.viewport = root; sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic; sr.scrollSensitivity = Tuning<UiKitTuning>.I.scrollSensitivity; sr.inertia = true;
            return content;
        }

        /// <summary>
        /// A fade into the panel colour along the bottom edge of a scroll view, drawn over the list, so a row cut by the edge
        /// fades out instead of stopping mid-line. It is the scroll view's next sibling, not its child, so the list's mask never
        /// clips it and it draws after everything in the list. It stays out of the panel layout and follows the view's bottom
        /// edge. The list gets the same space at its end, so the last row can still scroll clear.
        /// </summary>
        public static Image ScrollFade(ScrollRect sr, Color panelColour)
        {
            float h = Tuning<UiKitTuning>.I.scrollFade;
            var view = (RectTransform)sr.transform;
            var host = view.parent != null ? view.parent : view;
            var f = Img(host, "BottomFade", panelColour, FadeDown()); f.type = Image.Type.Simple; f.raycastTarget = false;
            var le = f.gameObject.AddComponent<LayoutElement>(); le.ignoreLayout = true;
            // a strip h high along the bottom edge, panel colour from alpha 0 at its top to 1 at the edge; FadeDown is opaque
            // at the top, so it is flipped
            var r = f.rectTransform; r.localScale = new Vector3(1, -1, 1);
            if (host != view) r.SetSiblingIndex(view.GetSiblingIndex() + 1);
            var follow = f.gameObject.AddComponent<UiEdgeFollow>(); follow.target = view; follow.height = h; follow.Place();
            var v = sr.content != null ? sr.content.GetComponent<VerticalLayoutGroup>() : null;
            if (v != null) { var p = v.padding; v.padding = new RectOffset(p.left, p.right, p.top, p.bottom + Mathf.RoundToInt(h)); }
            return f;
        }

        public static void Clear(RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 0; i--) { var c = rt.GetChild(i); c.SetParent(null, false); UnityEngine.Object.Destroy(c.gameObject); }
        }

        // ---- rows ----
        static RectTransform RowCard(Transform parent, UiTheme t, out TextMeshProUGUI label, out TextMeshProUGUI help, out RectTransform textBox, string labelText, string helpText)
        {
            var rt = Card(parent, "Row", t.card, t.cardEdge, t.cardCorner, t.borderWidth);
            Horz(rt, t.spacing, t.padding * 0.6f + t.borderWidth);
            Le(rt.gameObject, minH: t.rowHeight);
            textBox = VBox(rt, "Text", 6, 0, TextAnchor.MiddleLeft); Le(textBox.gameObject, flexW: 1);
            label = Text(textBox, labelText, t.fontBody, t.text);
            help = Text(textBox, helpText ?? "", t.fontHelp, t.textMuted);
            help.gameObject.SetActive(!string.IsNullOrEmpty(helpText));
            return rt;
        }

        public static UiToggleRow ToggleRow(Transform parent, UiTheme t, string key, string labelText, string helpText, bool value, Action<bool> onChange)
        {
            var r = new UiToggleRow { key = key, onChange = onChange };
            r.rt = RowCard(parent, t, out r.label, out r.help, out _, labelText, helpText);
            r.group = r.rt.gameObject.AddComponent<CanvasGroup>();
            var sw = new UiSwitch(t); r.sw = sw;
            // the row's layout stretches its children to the row height, so the switch sits in a slot that takes the stretch and
            // keeps its own fixed height, centred (it grew to about 150 x 140 on rows with two lines of help)
            float swH = Tuning<UiKitTuning>.I.switchHeight;
            var slot = Rect(r.rt, "SwitchSlot");
            Le(slot.gameObject, minW: t.toggleSize.x, minH: swH, prefW: t.toggleSize.x, prefH: swH, flexW: 0);
            var track = Img(slot, "Switch", t.toggleOff, Rounded(swH / 2f), false); sw.track = track; sw.rt = track.rectTransform;
            sw.rt.anchorMin = new Vector2(0, 0.5f); sw.rt.anchorMax = new Vector2(1, 0.5f); sw.rt.pivot = new Vector2(0.5f, 0.5f); sw.rt.sizeDelta = new Vector2(0, swH); sw.rt.anchoredPosition = Vector2.zero;
            var knob = Img(track.transform, "Knob", t.knob, Rounded((swH - 16) / 2f), false);
            var kr = knob.rectTransform; kr.anchorMin = kr.anchorMax = new Vector2(0, 0.5f); kr.pivot = new Vector2(0, 0.5f); kr.sizeDelta = new Vector2(swH - 16, swH - 16);
            sw.knob = kr; sw.Set(value);
            var fill = r.rt.GetChild(0).GetComponent<Image>();
            r.button = r.rt.gameObject.AddComponent<Button>(); r.button.targetGraphic = fill;
            var cb = r.button.colors; var uk = Tuning<UiKitTuning>.I; cb.highlightedColor = uk.buttonHighlight; cb.pressedColor = uk.toggleRowPressed; cb.disabledColor = Color.white; r.button.colors = cb;
            UiPress.On(r.button);
            r.button.onClick.AddListener(() => { bool nv = !sw.On; sw.Set(nv); r.onChange?.Invoke(nv); });
            r.button.onClick.AddListener(HeroesAudio.UiClick);
            return r;
        }

        public static UiStepperRow StepperRow(Transform parent, UiTheme t, string key, string labelText, string helpText, int min, int max, int value, Action<int> onChange)
        {
            var r = new UiStepperRow { key = key, min = min, max = max };
            r.rt = RowCard(parent, t, out r.label, out r.help, out _, labelText + "  (" + min + " to " + max + ")", helpText);
            r.minus = Button(r.rt, "-", t, false, null, t.buttonHeight); var uk = Tuning<UiKitTuning>.I; Le(r.minus.rt.gameObject, minW: uk.stepButtonWidth, minH: t.buttonHeight, prefW: uk.stepButtonWidth, flexW: 0);
            r.value = Text(r.rt, value.ToString(), t.fontHeading, t.accent, TextAlignmentOptions.Center, FontStyles.Bold); Le(r.value.gameObject, minW: uk.stepValueWidth, prefW: uk.stepValueWidth, flexW: 0);
            r.plus = Button(r.rt, "+", t, false, null, t.buttonHeight); Le(r.plus.rt.gameObject, minW: uk.stepButtonWidth, minH: t.buttonHeight, prefW: uk.stepButtonWidth, flexW: 0);
            r.minus.button.onClick.AddListener(() => { if (r.Current > min) { r.Set(r.Current - 1); onChange?.Invoke(r.Current); } });
            r.plus.button.onClick.AddListener(() => { if (r.Current < max) { r.Set(r.Current + 1); onChange?.Invoke(r.Current); } });
            r.Set(value);
            return r;
        }

        public static UiChoiceRow ChoiceRow(Transform parent, UiTheme t, string key, string labelText, string helpText, string[] values, string[] names, string value, Action<string> onChange)
        {
            var r = new UiChoiceRow { key = key, values = values, names = names };
            r.rt = RowCard(parent, t, out r.label, out r.help, out _, labelText, helpText);
            r.cycle = Button(r.rt, "", t, false, null, t.buttonHeight, t.fontSmall); var uk = Tuning<UiKitTuning>.I; Le(r.cycle.rt.gameObject, minW: uk.choiceWidth, minH: t.buttonHeight, prefW: uk.choiceWidth, flexW: 0);
            r.cycle.button.onClick.AddListener(() =>
            {
                int i = Array.IndexOf(values, r.current); i = (i + 1) % values.Length; r.Set(values[i]); onChange?.Invoke(values[i]);
            });
            r.Set(value);
            return r;
        }

        public static TextMeshProUGUI Heading(Transform parent, UiTheme t, string text)
        {
            var h = Text(parent, text.ToUpperInvariant(), t.fontSmall, t.accent, TextAlignmentOptions.BottomLeft, FontStyles.Bold);
            Le(h.gameObject, minH: 70);
            return h;
        }

        /// <summary>Make sure an event system exists so buttons can be tapped.</summary>
        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
    }
}
