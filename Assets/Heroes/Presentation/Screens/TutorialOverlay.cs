using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// What the tutorial draws on the menu layer: a dim with a hole over the subject, a tap catcher for steps that only
    /// explain, a ring, an arrow, a hand that shows a swipe, the coach panel (step count with a dot per step, one line, Skip,
    /// and Next on steps that only explain) and the hint pill with a bar that runs out. All in the 1080 x 2400 design frame, origin at the bottom left. It only draws; TutorialCoach decides.
    /// </summary>
    public sealed class TutorialOverlay
    {
        public const float W = 1080, H = 2400;

        public readonly RectTransform root;
        readonly Image[] dims = new Image[4];
        readonly GameObject catcher;
        readonly Image ring, arrow;
        readonly RectTransform hand, handTip, handEdge, handTrail, handGoal;
        readonly Image handTipImg, handEdgeImg, handTrailImg, handGoalImg;
        readonly RectTransform panel, hintBox, lineRow, buttonRow, hintBar;
        readonly Image[] dots = new Image[10]; readonly Image hintIcon;
        readonly TextMeshProUGUI stepText, lineText, hintText;
        readonly UiButton next, skip;
        readonly CanvasGroup hintGroup, panelGroup;
        float clock;

        // the pointer this frame
        Rect? ringAt; float ringPadNow, ringThickNow; bool ringBreathes = true; bool arrowUp; Rect arrowAt; bool arrowOn;
        Vector2 handFrom, handTo; bool handOn, handGoalOn;

        public RectTransform Panel => panel;
        public GameObject SkipButton => skip.rt.gameObject;
        public GameObject NextButton => next.rt.gameObject;
        public RectTransform HintBox => hintBox;
        public bool HintShowing => hintBox.gameObject.activeSelf;
        public string HintLine => hintText.text;

        public TutorialOverlay(RectTransform frame, UiTheme theme, Action onNext, Action onSkip)
        {
            var k = Tuning<TutorialTuning>.I; var m = Tuning<MenuTuning>.I;
            root = UiKit.Rect(frame, "Tutorial"); UiKit.Stretch(root); root.pivot = Vector2.zero;
            for (int i = 0; i < 4; i++) { dims[i] = UiKit.Img(root, "Dim" + i, k.dim, null, true); Place(dims[i].rectTransform, 0, 0, 0, 0); }

            var c = UiKit.Img(root, "TutorialTapCatcher", new Color(0, 0, 0, 0), null, true); UiKit.Stretch(c.rectTransform);
            var cb = c.gameObject.AddComponent<Button>(); cb.transition = Selectable.Transition.None; cb.targetGraphic = c; cb.onClick.AddListener(() => onNext());
            catcher = c.gameObject;

            ring = UiKit.Img(root, "Ring", k.pointer); ring.sprite = RingSprite(); ring.type = Image.Type.Sliced;
            ringPadNow = k.ringPad; ringThickNow = k.ringThick; ring.pixelsPerUnitMultiplier = RingTex / Mathf.Max(1f, k.ringThick);
            arrow = UiKit.Img(root, "Arrow", k.pointer); arrow.sprite = Triangle(); arrow.type = Image.Type.Simple;
            Place(arrow.rectTransform, 0, 0, k.arrowSize.x, k.arrowSize.y);

            hand = UiKit.Rect(root, "Hand"); Place(hand, 0, 0, W, H);
            handTrailImg = UiKit.Img(hand, "Trail", k.handTrail, UiKit.Rounded(8)); handTrail = handTrailImg.rectTransform;
            handGoalImg = UiKit.Img(hand, "Goal", k.pointer); handGoalImg.sprite = RingSprite(); handGoalImg.type = Image.Type.Sliced; handGoalImg.pixelsPerUnitMultiplier = RingTex / 6f; handGoal = handGoalImg.rectTransform;
            // the rim is a hollow circle, so the gem under the see-through fingertip still shows
            handEdgeImg = UiKit.Img(hand, "Edge", k.handEdge); handEdgeImg.sprite = CircleRing(); handEdgeImg.type = Image.Type.Simple; handEdge = handEdgeImg.rectTransform;
            handTipImg = UiKit.Img(hand, "Tip", k.hand, UiKit.Rounded(k.handSize * 0.5f)); handTip = handTipImg.rectTransform;
            var finger = UiArt.Get("ui-finger");
            if (finger != null) { handTipImg.sprite = finger; handTipImg.type = Image.Type.Simple; handTipImg.preserveAspect = true; handEdgeImg.enabled = false; fingerOn = true; }
            foreach (var r in new[] { handTrail, handGoal, handEdge, handTip }) { r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = new Vector2(0.5f, 0.5f); }

            // the coach panel: the step count with its dots, the line, and the buttons
            panel = UiParts.Panel(root, "TutorialPanel");
            panel.anchorMin = panel.anchorMax = Vector2.zero; panel.pivot = new Vector2(0.5f, 1f);   // placed by its top edge, so a longer line only grows down
            panel.sizeDelta = new Vector2(k.panelWidth, 0); UiKit.FitHeight(panel);
            if (UiArt.Panel == null) Over(UiKit.Img(panel, "PointerRim", k.pointer, UiParts.Ring(m.panelCorner, 2)));
            panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
            var top = UiParts.RowBox(panel, "StepRow", k.stepDot.y);
            stepText = UiParts.Text(top, "", k.stepFont, k.pointer, true, TextAlignmentOptions.Left, true); stepText.fontStyle |= FontStyles.UpperCase; stepText.characterSpacing = 6;
            UiKit.Le(stepText.gameObject, minW: 0, prefW: 0, flexW: 1);
            for (int i = 0; i < dots.Length; i++) { dots[i] = UiKit.Img(top, "Dot" + i, k.stepDotNext, UiKit.Rounded(k.stepDot.x * 0.5f)); UiKit.Le(dots[i].gameObject, minW: k.stepDot.x, minH: k.stepDot.x, prefW: k.stepDot.x, prefH: k.stepDot.x, flexW: 0, flexH: 0); }
            lineRow = UiParts.RowBox(panel, "LineRow");
            lineText = UiParts.Text(lineRow, "", k.lineFont, m.white, true); UiKit.Le(lineText.gameObject, minW: 0, prefW: 0, flexW: 1);
            buttonRow = UiParts.RowBox(panel, "TutorialButtons");
            skip = UiParts.Button(buttonRow, k.skipLabel, UiStyle.Quiet, () => onSkip()); skip.rt.name = "TutorialSkip";
            next = UiParts.Button(buttonRow, k.nextLabel, UiStyle.Primary, () => onNext()); next.rt.name = "TutorialNext";

            // the hint pill: one line and the bar of its time. Taps go through it
            float hr = k.hintHeight * 0.5f;
            hintBox = UiKit.Img(root, "TutorialHint", k.hintFill, UiKit.Rounded(hr)).rectTransform;
            hintBox.anchorMin = hintBox.anchorMax = Vector2.zero; hintBox.pivot = new Vector2(0.5f, 0.5f);
            hintBox.sizeDelta = new Vector2(k.hintWidth, k.hintHeight); hintBox.anchoredPosition = new Vector2(W / 2f, k.hintCentreY);
            hintGroup = hintBox.gameObject.AddComponent<CanvasGroup>(); hintGroup.blocksRaycasts = false; hintGroup.interactable = false;
            Over(UiKit.Img(hintBox, "Rim", k.pointer, UiParts.Ring(hr, 3)));
            var hl = UiKit.Horz(hintBox, 14, 0, TextAnchor.MiddleCenter); hl.childForceExpandHeight = false; hl.padding = new RectOffset(40, 40, 0, 10);
            hintIcon = UiParts.Icon(hintBox, UiIcon.Info, k.hintIcon, k.pointer);
            hintText = UiParts.Fitted(hintBox, "", k.hintFont, m.white, true, TextAlignmentOptions.Center);
            var track = UiKit.Img(hintBox, "Time", k.hintBarBack, UiKit.Rounded(k.hintBarHeight * 0.5f)); Over(track);
            var tr = track.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = new Vector2(1, 0); tr.pivot = new Vector2(0.5f, 0); tr.sizeDelta = new Vector2(-2 * hr, k.hintBarHeight); tr.anchoredPosition = new Vector2(0, 8);
            hintBar = UiKit.Img(tr, "Left", k.pointer, UiKit.Rounded(k.hintBarHeight * 0.5f)).rectTransform; UiKit.Stretch(hintBar);

            HideStep(); ShowHint(null, 0);
        }

        // Fills its parent and stays out of the parent's layout.
        static void Over(Image im) { im.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; UiKit.Stretch(im.rectTransform); }

        static void Place(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = Vector2.zero;
            r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(Mathf.Max(0, w), Mathf.Max(0, h));
        }

        /// <summary>The rect of a fight part in this overlay's space (design pixels from the bottom left), from its world corners, so zoom and shake are followed.</summary>
        public Rect? Local(RectTransform target)
        {
            if (target == null) return null;
            var c = new Vector3[4]; target.GetWorldCorners(c);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            foreach (var w in c) { Vector2 p = root.InverseTransformPoint(w); min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        public static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
        public static Rect Grow(Rect r, float by) => Rect.MinMaxRect(r.xMin - by, r.yMin - by, r.xMax + by, r.yMax + by);

        // ------------------------------------------------------------------ the step

        /// <summary>
        /// Puts the panel up: its line, the step count, whether Next shows (steps that only explain) and where it sits: over
        /// the board, or over the boss. Without Next, Skip moves up beside the line, so the panel stays small.
        /// </summary>
        public void ShowStep(string line, int n, int of, bool explain, bool last, bool overBoard)
        {
            var k = Tuning<TutorialTuning>.I; float h = Tuning<MenuTuning>.I.buttonSmallHeight, w = explain ? k.skipWidths.x : k.skipWidths.y;
            panel.gameObject.SetActive(true); SetStepVisible(true);
            stepText.text = string.Format(k.stepLabel, n, of);
            for (int i = 0; i < dots.Length; i++) { dots[i].gameObject.SetActive(i < of); dots[i].color = i + 1 < n ? k.stepDotDone : i + 1 == n ? k.pointer : k.stepDotNext; }
            lineText.text = line;
            buttonRow.gameObject.SetActive(explain);
            skip.rt.SetParent(explain ? buttonRow : lineRow, false); if (explain) skip.rt.SetAsFirstSibling(); else skip.rt.SetAsLastSibling();
            UiKit.Le(skip.rt.gameObject, minW: w, minH: h, prefW: w, prefH: h, flexW: 0, flexH: 0);
            next.SetLabel(last ? k.lastLabel : k.nextLabel);
            catcher.SetActive(explain);
            panel.anchoredPosition = new Vector2(W / 2f, overBoard ? k.panelBoardTop : k.panelSceneTop);
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        }

        /// <summary>Hides the panel, the dim and every pointer (between steps and after the tutorial).</summary>
        public void HideStep()
        {
            panel.gameObject.SetActive(false); catcher.SetActive(false);
            SetHole(null, false);
            ringAt = null; arrowOn = false; handOn = false;
            ring.gameObject.SetActive(false); arrow.gameObject.SetActive(false); hand.gameObject.SetActive(false);
        }

        /// <summary>Lets the fight show through for a moment (a cutscene plays during a free step) without ending the step.</summary>
        public void SetStepVisible(bool on) { panelGroup.alpha = on ? 1f : 0f; panelGroup.blocksRaycasts = on; }

        /// <summary>The dim: on with a hole over the subject (or whole when hole is null), or off.</summary>
        public void SetHole(Rect? hole, bool dimOn)
        {
            if (!dimOn) { foreach (var d in dims) d.gameObject.SetActive(false); return; }
            foreach (var d in dims) d.gameObject.SetActive(true);
            if (hole == null) { Place(dims[0].rectTransform, 0, 0, W, H); for (int i = 1; i < 4; i++) Place(dims[i].rectTransform, 0, 0, 0, 0); return; }
            var h = hole.Value;
            float x0 = Mathf.Clamp(h.xMin, 0, W), x1 = Mathf.Clamp(h.xMax, 0, W), y0 = Mathf.Clamp(h.yMin, 0, H), y1 = Mathf.Clamp(h.yMax, 0, H);
            Place(dims[0].rectTransform, 0, 0, W, y0);                 // below
            Place(dims[1].rectTransform, 0, y1, W, H - y1);            // above
            Place(dims[2].rectTransform, 0, y0, x0, y1 - y0);          // left
            Place(dims[3].rectTransform, x1, y0, W - x1, y1 - y0);     // right
        }

        /// <summary>
        /// A ring round the subject. pad is the gap to the ring's outer edge; the band is drawn inward from there. pad and thick
        /// below zero use the tuning's ringPad and ringThick. breathe off keeps its size still (its alpha still pulses).
        /// </summary>
        public void SetRing(Rect? around, float pad = -1, float thick = -1, bool breathe = true)
        {
            var k = Tuning<TutorialTuning>.I;
            ringAt = around; ring.gameObject.SetActive(around != null); ringBreathes = breathe;
            ringPadNow = pad >= 0 ? pad : k.ringPad;
            float t = thick > 0 ? thick : k.ringThick;
            if (t != ringThickNow) { ringThickNow = t; ring.pixelsPerUnitMultiplier = RingTex / Mathf.Max(1f, t); }
        }

        /// <summary>An arrow beside the subject pointing at it: from below (up) or from above (down).</summary>
        public void SetArrow(Rect? subject, bool pointUp)
        {
            arrowOn = subject != null; arrow.gameObject.SetActive(arrowOn);
            if (arrowOn) { arrowAt = subject.Value; arrowUp = pointUp; }
        }

        /// <summary>The hand swiping from one point to another (centres of the two gems). goal puts a small ring on the second gem.</summary>
        public void SetHand(Vector2? from, Vector2? to, bool goal = true)
        {
            handOn = from != null && to != null; hand.gameObject.SetActive(handOn);
            if (handOn) { handFrom = from.Value; handTo = to.Value; }
            handGoalOn = goal; if (handGoal.gameObject.activeSelf != goal) handGoal.gameObject.SetActive(goal);
        }

        /// <summary>Per frame: breathing ring, bobbing arrow, the swipe loop, the hint fade.</summary>
        public void Tick(float dt)
        {
            var k = Tuning<TutorialTuning>.I; clock += dt;
            bool still = MenuMotion.Reduced;
            if (ringAt != null)
            {
                float pulse = still ? 0f : Mathf.Sin(clock * k.ringSpeed * 2f * Mathf.PI);
                var r = Grow(ringAt.Value, ringPadNow + (still || !ringBreathes ? 0f : 4f * pulse));
                Place(ring.rectTransform, r.x, r.y, r.width, r.height);
                var c = k.pointer; c.a = Mathf.Clamp01(k.ringPulse.x + k.ringPulse.y * pulse); ring.color = c;
            }
            if (arrowOn)
            {
                float bob = still ? 0f : k.arrowBob * (0.5f + 0.5f * Mathf.Sin(clock * 2f * Mathf.PI * 1.2f));
                var a = arrow.rectTransform; float w = k.arrowSize.x, h = k.arrowSize.y, gap = k.ringPad + 10f;
                a.pivot = new Vector2(0.5f, 0.5f); a.sizeDelta = new Vector2(w, h);
                // the tip touches the gap at the end of each bob; the triangle is drawn pointing up, so a down arrow is turned over
                float off = gap + h / 2f + k.arrowBob - bob;
                a.anchoredPosition = new Vector2(arrowAt.center.x, arrowUp ? arrowAt.yMin - off : arrowAt.yMax + off);
                a.localRotation = Quaternion.Euler(0, 0, arrowUp ? 0f : 180f);
            }
            if (handOn) TickHand(k, still);
        }

        bool fingerOn;
        void TickHand(TutorialTuning k, bool still)
        {
            // still: the end of the swipe, with the trail showing where it came from
            float q = still ? 0.7f : Mathf.Repeat(clock / Mathf.Max(0.2f, k.handPeriod), 1f);
            // 0 to 0.2 press at the first gem, 0.2 to 0.7 slide to the second, 0.7 to 1 lift and fade
            float slide = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.7f, q));
            float alpha = q < 0.1f ? q / 0.1f : q > 0.8f ? 1f - (q - 0.8f) / 0.2f : 1f;
            float press = q < 0.2f ? Mathf.Lerp(1.15f, 0.9f, q / 0.2f) : 0.9f;
            Vector2 at = Vector2.Lerp(handFrom, handTo, slide);
            float s = k.handSize;
            handTip.anchoredPosition = at; handTip.sizeDelta = new Vector2(s, s) * press;
            if (fingerOn)
            {
                // the painted glove: its fingertip (upper left of the picture) is what touches the gem. By the right edge of the
                // screen it is turned over, so the hand does not run off
                bool flip = Mathf.Max(handFrom.x, handTo.x) + k.fingerSize * 0.8f > W;
                handTip.pivot = k.fingerTip; handTip.sizeDelta = Vector2.one * k.fingerSize; handTip.localScale = new Vector3(flip ? -press : press, press, 1);
            }
            float rim = Mathf.Max(1f, k.handEdgeWidth);
            handEdge.anchoredPosition = at; handEdge.sizeDelta = new Vector2(s + 2 * rim, s + 2 * rim) * press;
            var tc = fingerOn ? Color.white : k.hand; tc.a *= alpha; handTipImg.color = tc;
            var ec = k.handEdge; ec.a *= alpha; handEdgeImg.color = ec;
            // the trail runs from the first gem to the fingertip
            Vector2 d = at - handFrom; float len = d.magnitude;
            handTrail.anchoredPosition = (handFrom + at) / 2f; handTrail.sizeDelta = new Vector2(len + 16, 16);
            handTrail.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            var trc = k.handTrail; trc.a *= alpha; handTrailImg.color = trc;
            // a ring on the gem the swipe goes to (off when a step rings both gems)
            if (!handGoalOn) return;
            float gs = s * 1.5f;
            handGoal.anchoredPosition = handTo; handGoal.sizeDelta = new Vector2(gs, gs);
            var gc = k.pointer; gc.a = 0.5f + 0.4f * slide; handGoalImg.color = gc;
        }

        // ------------------------------------------------------------------ hints

        /// <summary>Shows a hint line (null hides it). alpha fades it at the end of its time, left is the share of its time still to go, id picks its icon.</summary>
        /// <summary>Moves the hint line down from its place, so it does not lie over the box it speaks of.</summary>
        public void LowerHint(float by) { hintBox.anchoredPosition = new Vector2(W / 2f, Tuning<TutorialTuning>.I.hintCentreY - by); }

        public void ShowHint(string line, float alpha, float left = 1f, string id = null)
        {
            bool on = !string.IsNullOrEmpty(line) && alpha > 0f;
            if (hintBox.gameObject.activeSelf != on) hintBox.gameObject.SetActive(on);
            if (!on) return;
            if (hintText.text != line)
            {
                hintText.text = line;
                var art = id == "break" ? UiArt.Get("ui-spiral") : id == "mega" || id == "marks" || id == "roots" || id == "icewall" || id == "lure" || id == "curtain" || id == "names" ? UiArt.Get("icon-mega") : null;
                hintIcon.sprite = art != null ? art : UiParts.IconSprite(UiIcon.Info);
                hintIcon.color = art != null && id == "break" ? Color.white : Tuning<TutorialTuning>.I.pointer;   // the spiral has its own colours
                LayoutRebuilder.ForceRebuildLayoutImmediate(hintBox);
            }
            hintBar.anchorMax = new Vector2(Mathf.Clamp01(left), 1);
            hintGroup.alpha = alpha;
        }

        // ------------------------------------------------------------------ sprites

        const int RingTex = 8;
        static Sprite ringSprite, triSprite, circleSprite;

        /// <summary>A hollow circle, the rim is an eighth of its size: the dark edge round the fingertip.</summary>
        static Sprite CircleRing()
        {
            if (circleSprite != null) return circleSprite;
            const int S = 64; const float R = S / 2f, Rim = S / 8f;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "TutorialCircleRing", hideFlags = HideFlags.DontSave };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = R - Mathf.Sqrt((x + 0.5f - R) * (x + 0.5f - R) + (y + 0.5f - R) * (y + 0.5f - R));
                    float a = Mathf.Clamp01(d + 0.5f) * Mathf.Clamp01(Rim - d + 0.5f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            circleSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            circleSprite.hideFlags = HideFlags.DontSave;
            return circleSprite;
        }

        /// <summary>A rounded hollow frame, 9-sliced, so one sprite rings a subject of any size.</summary>
        static Sprite RingSprite()
        {
            if (ringSprite != null) return ringSprite;
            const int S = 64; const float R = 22f;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "TutorialRing", hideFlags = HideFlags.DontSave };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    float cx = Mathf.Clamp(fx, R, S - R), cy = Mathf.Clamp(fy, R, S - R);
                    float d = R - Mathf.Sqrt((fx - cx) * (fx - cx) + (fy - cy) * (fy - cy));
                    float a = Mathf.Clamp01(d + 0.5f) * Mathf.Clamp01(RingTex - d + 0.5f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            ringSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(R + 2, R + 2, R + 2, R + 2));
            ringSprite.hideFlags = HideFlags.DontSave;
            return ringSprite;
        }

        /// <summary>A triangle pointing up, white in alpha.</summary>
        static Sprite Triangle()
        {
            if (triSprite != null) return triSprite;
            const int S = 64;
            var p = new List<Vector2> { new Vector2(0.5f, 0.97f), new Vector2(0.97f, 0.05f), new Vector2(0.03f, 0.05f) };
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "TutorialArrow", hideFlags = HideFlags.DontSave };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < 4; sy++) for (int sx = 0; sx < 4; sx++) if (InPoly(p, (x + (sx + 0.5f) / 4f) / S, (y + (sy + 0.5f) / 4f) / S)) hit++;
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.Min(255, hit * 16));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            triSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            triSprite.hideFlags = HideFlags.DontSave;
            return triSprite;
        }

        static bool InPoly(List<Vector2> p, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = p.Count - 1; i < p.Count; j = i++)
                if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) inside = !inside;
            return inside;
        }
    }
}
