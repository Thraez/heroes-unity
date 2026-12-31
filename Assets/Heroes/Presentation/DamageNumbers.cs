using System.Collections.Generic;
using Heroes.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// Damage, heal and status numbers. Boss hits add into one running total to the right of the boss, under the intent box;
    /// the chain counter stands opposite it on the left and grows with every link; big hits also get a large centred number
    /// with a pop (160% to 100% in 0.1 s, hold, then rise and fade).
    /// </summary>
    public sealed partial class DamageNumbers
    {
        readonly HeroesFx fx;
        FxItem total; TextMeshProUGUI totalText, totalNote; double totalSum; int totalHits, totalSteps, totalRun; float totalLast = -9, totalPop, totalPopLen = 0.12f, totalPopAmt;
        bool Calm => S != null && S.feel != null && S.feel.reducedMotion;
        /// <summary>The player's move the numbers belong to. A shot still in the air keeps its own, so the total never mixes two moves.</summary>
        public int Run { get; private set; }
        /// <summary>A new move starts: its first hit starts the running total from nothing.</summary>
        public void NewRun()
        {
            Run++;
            if (chainN > 0) { int n = chainN; chainN = 0; ChainEnd(n); }   // a quick next move: the last chain's end beat plays now, not after this one
        }
        int heroAlt;

        public DamageNumbers(HeroesFx fx) { this.fx = fx; }
        FxStage S => fx.S;

        /// <summary>
        /// Outline makes a material instance, which throws on a text that has not woken yet (built on an inactive item,
        /// as delayed items are) or has no font. Returns false when it could not be set; call again once the item is live.
        /// </summary>
        internal static bool Outline(TMP_Text t, float w, Color c)
        {
            if (!t.gameObject.activeInHierarchy) return false;
            if (t.font == null && TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
            if (t.font == null || t.fontSharedMaterial == null) return false;
            // a text with the font's own material takes a shared one with this outline. Setting the outline on the text makes a new
            // material for every label, which TextMesh Pro never destroys: nine for each edged word on the board
            if (t.fontSharedMaterial == t.font.material) { t.fontSharedMaterial = Lined(t.fontSharedMaterial, w, c); return true; }
            t.outlineWidth = w; t.outlineColor = c;
            return true;
        }

        static readonly Dictionary<(Material, float, Color32Key), Material> lined = new Dictionary<(Material, float, Color32Key), Material>();
        readonly struct Color32Key : System.IEquatable<Color32Key>
        {
            readonly int v; public Color32Key(Color32 c) { v = c.r | c.g << 8 | c.b << 16 | c.a << 24; }
            public bool Equals(Color32Key o) => v == o.v; public override int GetHashCode() => v;
        }
        static Material Lined(Material from, float w, Color c)
        {
            Color32 c32 = c; var key = (from, w, new Color32Key(c32));
            if (lined.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(from) { name = from.name + " (outline)", hideFlags = HideFlags.DontSave }; m.shaderKeywords = from.shaderKeywords;
            m.SetFloat(ShaderUtilities.ID_OutlineWidth, Mathf.Clamp01(w)); m.SetColor(ShaderUtilities.ID_OutlineColor, c32);
            return lined[key] = m;
        }

        public void Reset()
        {
            total = null; totalText = totalNote = null;
            totalSum = 0; totalHits = totalSteps = 0; totalRun = Run; totalLast = -9; totalPop = 0; heroAlt = 0; chainItem = null; chainN = 0;
            HidePersistentChain(); EndCountRings(0); potOpen = false; slamN = 0;
            Warm();
        }

        /// <summary>Makes the copies the first link's numbers need while the fight loads, so the first hit does not stop to make them.</summary>
        void Warm()
        {
            if (fx == null || S == null || spareRoot != null || !S.gameObject.activeInHierarchy) return;
            spareEdges.Clear(); spareFaces.Clear();   // the last scene's are gone
            var layer = S.Layer(FxLayer.Numbers); if (layer == null || !layer.gameObject.activeInHierarchy) return;
            var go = new GameObject("text_warm", typeof(RectTransform)); go.transform.SetParent(layer, false);
            var host = go.AddComponent<TextMeshProUGUI>(); host.enabled = false; host.raycastTarget = false;
            for (int i = 0; i < 6 * 9; i++)
            {
                bool face = i % 9 == 8; var c = Copy(host, face ? "text_face" : "text_edge", Vector2.zero);
                c.text = "8888"; c.ForceMeshUpdate(); Return(c, face ? spareFaces : spareEdges);
            }
            UnityEngine.Object.Destroy(go);
        }

        /// <summary>
        /// A pixel-true dark edge for a text: 8 copies in <paramref name="edge"/> offset <paramref name="px"/> canvas px
        /// in the 8 directions, with a face copy on top, all children of the text's own object (as the HUD's READY
        /// label). The original text stops drawing and the copies follow its text, size, style, alignment, colour and
        /// alpha every frame through the item's tick, so callers keep changing the original as before.
        /// </summary>
        internal static void DarkEdge(FxItem it, TextMeshProUGUI t, float px, Color edge)
        {
            if (it == null || t == null || px <= 0) return;
            var copies = new TextMeshProUGUI[9];
            int n = 0;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    copies[n++] = Rent(t, "text_edge", new Vector2(dx, dy) * px);
                }
            copies[8] = Rent(t, "text_face", Vector2.zero);
            void Sync()
            {
                var col = t.color;
                for (int i = 0; i < 9; i++)
                {
                    var c = copies[i];
                    if (c == null) continue;
                    if (t.font != null && c.font != t.font) c.font = t.font;
                    c.text = t.text; c.fontSize = t.fontSize; c.fontStyle = t.fontStyle; c.alignment = t.alignment; c.characterSpacing = t.characterSpacing;
                    if (i < 8) c.color = new Color(edge.r, edge.g, edge.b, edge.a * col.a);
                    else
                    {
                        c.color = col; c.enableVertexGradient = t.enableVertexGradient;
                        if (t.enableVertexGradient) c.colorGradient = t.colorGradient;
                    }
                }
            }
            t.enabled = false;
            Sync();
            var baseTick = it.tick;
            it.tick = (x, p) => { baseTick?.Invoke(x, p); Sync(); };
            it.done += _ => { for (int i = 0; i < 9; i++) { Return(copies[i], i == 8 ? spareFaces : spareEdges); copies[i] = null; } };
        }

        // The copies of a label that has run its time wait here for the next one: making nine text objects for every number was the
        // longest part of the slowest frames. A label that ends any other way takes its copies with it.
        const int SpareMost = 120;
        static readonly Stack<TextMeshProUGUI> spareEdges = new Stack<TextMeshProUGUI>(), spareFaces = new Stack<TextMeshProUGUI>();
        static RectTransform spareRoot;

        static TextMeshProUGUI Rent(TextMeshProUGUI t, string name, Vector2 off)
        {
            var from = name == "text_face" ? spareFaces : spareEdges;
            while (from.Count > 0)
            {
                var c = from.Pop(); if (c == null) continue;   // gone with its scene
                var rt = c.rectTransform; rt.SetParent(t.rectTransform, false); rt.offsetMin = off; rt.offsetMax = off;
                c.gameObject.SetActive(true); return c;
            }
            return Copy(t, name, off);
        }

        static void Return(TextMeshProUGUI c, Stack<TextMeshProUGUI> to)
        {
            // one that something else has changed is not taken back
            if (c == null || FxStage.I == null || to.Count >= SpareMost || !c.enabled || c.font == null || c.fontSharedMaterial != c.font.material || c.transform.localScale != Vector3.one) return;
            if (spareRoot == null)
            {
                var go = new GameObject("spare_text", typeof(RectTransform)); go.SetActive(false);
                spareRoot = (RectTransform)go.transform; spareRoot.SetParent(FxStage.I.transform, false);
            }
            c.gameObject.SetActive(false); c.rectTransform.SetParent(spareRoot, false);
            to.Push(c);
        }

        static TextMeshProUGUI Copy(TextMeshProUGUI t, string name, Vector2 off)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(t.rectTransform, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f); rt.offsetMin = off; rt.offsetMax = off;
            var c = go.AddComponent<TextMeshProUGUI>();
            c.raycastTarget = false; c.textWrappingMode = TextWrappingModes.NoWrap; c.overflowMode = TextOverflowModes.Overflow;
            return c;
        }

        /// <summary>A plain text item that pops in, holds and rises out. Returns the item; the text is item.data.
        /// <paramref name="driftX"/> moves it that many canvas px sideways as it rises (a hero's damage number leaves the
        /// chest for the side of the head, not the face).</summary>
        public FxItem Pop(string text, Vector2 at, Color col, float size, float life = 0.9f, float rise = 120, float popFrom = 1.6f, FxLayer layer = FxLayer.Numbers, float delay = 0, Color? outline = null, float outlineW = 0.22f, bool finisher = false, float driftX = 0)
        {
            if (S == null) return null;
            var tk = Tuning<DamageNumbersTuning>.I;
            var it = S.Group(layer, at, life, null, delay, true);
            it.rt.sizeDelta = new Vector2(tk.boxWidth, size * tk.boxHeightPerSize);
            var t = it.go.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = col; t.fontStyle = finisher ? FontStyles.Bold | FontStyles.Italic : FontStyles.Bold;
            t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow;
            var oc = outline ?? tk.outlineColour;
            bool lined = Outline(t, outlineW, oc), under = false;
            it.data = t;
            float hold = Mathf.Max(tk.minHold, life - tk.fadeTime), popTime = tk.popTime;
            bool measured = false; Vector2 lo = default, hi = default;
            it.tick = (x, p) =>
            {
                if (!lined) lined = Outline(t, outlineW, oc);
                if (finisher && lined && !under) { under = Underlay(t, tk); if (under) Outline(t, outlineW, oc); }   // the underlay swaps in a new material: set the edge on it again
                else if (finisher && lined && under && !Mathf.Approximately(t.outlineWidth, outlineW)) Outline(t, outlineW, oc);   // and if it was ever lost, put it back
                float a = x.age;
                float s = a < popTime ? Mathf.Lerp(popFrom, 1f, Ease.OutCubic(a / popTime)) : 1f;
                x.rt.localScale = Vector3.one * s;
                float out01 = Mathf.Clamp01((a - hold) / Mathf.Max(0.01f, life - hold));
                float up = Ease.OutQuad(out01);
                x.rt.anchoredPosition = x.a + new Vector2(driftX * up, rise * up);
                KeepInside(x, t, tk.playMargin, ref measured, ref lo, ref hi);
                var c = t.color; c.a = 1 - out01; t.color = c;
            };
            return it;
        }

        /// <summary>
        /// Moves label <paramref name="x"/> so that its text and every child it carries (the WEAK word, the chevron, a hex
        /// word) stay <paramref name="margin"/> canvas px inside the play area at its current scale. Runs in Pop's tick before
        /// the wrappers that follow the label's place (the hex badge, the edge copies), so they move with it. The text
        /// widths are measured once, on the first tick, when every child has been added.
        /// </summary>
        void KeepInside(FxItem x, TextMeshProUGUI t, float margin, ref bool measured, ref Vector2 lo, ref Vector2 hi)
        {
            if (S == null || x.rt == null) return;
            if (!measured)
            {
                // the extents in the label's own space, from its pivot: the main text in its box by its alignment, then the
                // children (the dark edge copies only repeat the text, so they are skipped)
                var r = x.rt; float bw = r.sizeDelta.x, w = TextWidth(t, t.text, t.fontSize), h = t.fontSize;
                var al = t.alignment;
                float cx = al == TextAlignmentOptions.Right ? (1 - r.pivot.x) * bw - w / 2 : al == TextAlignmentOptions.Left ? -r.pivot.x * bw + w / 2 : (0.5f - r.pivot.x) * bw;
                lo = new Vector2(cx - w / 2, -h / 2); hi = new Vector2(cx + w / 2, h / 2);
                for (int i = 0; i < r.childCount; i++)
                {
                    var c = r.GetChild(i) as RectTransform;
                    if (c == null || c.name == "text_edge" || c.name == "text_face") continue;
                    var ct = c.GetComponent<TextMeshProUGUI>();
                    Vector2 half = ct != null ? new Vector2(TextWidth(ct, ct.text, ct.fontSize) / 2, ct.fontSize / 2) : c.sizeDelta / 2;
                    lo = Vector2.Min(lo, c.anchoredPosition - half); hi = Vector2.Max(hi, c.anchoredPosition + half);
                }
                measured = true;
            }
            // 10% spare on the scale: a Punch wrapper scales the label after this tick (1.35 at its peak for a few frames, so
            // the margin can shrink then; it holds once the punch settles)
            var s = x.rt.localScale * 1.1f; var size = S.size; var at = x.rt.anchoredPosition;
            float x0 = at.x + lo.x * s.x, x1 = at.x + hi.x * s.x, y0 = at.y + lo.y * s.y, y1 = at.y + hi.y * s.y;
            float dx = 0, dy = 0;
            if (x1 - x0 > size.x - 2 * margin) dx = size.x / 2 - (x0 + x1) / 2;
            else if (x0 < margin) dx = margin - x0;
            else if (x1 > size.x - margin) dx = size.x - margin - x1;
            if (y1 - y0 > size.y - 2 * margin) dy = size.y / 2 - (y0 + y1) / 2;
            else if (y0 < margin) dy = margin - y0;
            else if (y1 > size.y - margin) dy = size.y - margin - y1;
            if (dx != 0 || dy != 0) x.rt.anchoredPosition = at + new Vector2(dx, dy);
        }

        /// <summary>A soft dark halo behind a finisher number so it holds against additive glow and bloom. False until the material exists.</summary>
        static bool Underlay(TextMeshProUGUI t, DamageNumbersTuning tk)
        {
            var m = t.fontMaterial; if (m == null || !m.HasProperty(ShaderUtilities.ID_UnderlayColor)) return true;
            m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            m.SetColor(ShaderUtilities.ID_UnderlayColor, tk.underlayColour);
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f); m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
            m.SetFloat(ShaderUtilities.ID_UnderlayDilate, tk.underlayDilate); m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, tk.underlaySoftness);
            return true;
        }

        /// <summary>Moves the next big number off the boss's middle, for one hit (canvas px; z, when over 0, scales it).</summary>
        public Vector3 BigOffset;

        /// <summary>
        /// Boss damage: every hit adds to the running total beside the boss, and a big one also shows large on the boss.
        /// Small hits had a number each, in a column that climbed into the intent box on a long chain.
        /// <paramref name="run"/> is the move the hit belongs to (<see cref="Run"/>), -1 for the one now.
        /// </summary>
        public void BossHit(double d, int c, bool big, Vector2 at, float el = 1f, int run = -1, double pot = -1)
        {
            var col = HeroesPalette.Core(c);   // the hero's own colour, so the player can see who hit (HTML 3434)
            bool weak = el > 1.01f, resist = el < 0.99f;
            string s = Mathf.RoundToInt((float)d).ToString();
            // multiplier chip (HTML fxC_mulChip): only hex and an open break are known here
            var k = Tuning<DamageNumbersTuning>.I;
            double mul = (fx.G.hex > 0 ? 1.5 : 1) * (fx.G.vuln > 0 ? Heroes.Logic.Data.BrkVuln : 1);
            string chip = mul > 1 ? "x" + mul.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : null;
            // the note over the total: this hit's element word and multiplier ("WEAK x1.5"), in one line
            string word = weak ? k.weakWord : resist ? k.resistWord : null;
            if (ComboOn && pot < 0 && potOpen && G.res != null) { }   // an ability in the middle of a chain is not in the pot: its own number says it
            else AddTotal(ComboOn && pot >= 0 ? pot : d, run < 0 ? Run : run, weak ? k.weakColour : col, big ? "" : string.IsNullOrEmpty(word) ? chip ?? "" : chip == null ? word : word + " " + chip, big);
            var off = BigOffset; BigOffset = default;
            if (big)
            {
                var bc = k.bigChip; var bn = k.bigNumber;
                var ci = chip != null && off.z == 0 ? Pop(chip, fx.BossCentre + bc.offset, k.chipColour, bc.size, bc.life, bc.rise, bc.popFrom, FxLayer.Numbers, 0, HeroesPalette.Shadow(c)) : null;
                if (ci != null) DarkEdge(ci, ci.data as TextMeshProUGUI, k.smallEdge, k.outlineColour);
                // white at the top to the glow colour at the bottom, thick dark edge, italic (HTML fin_num, 3681-3684)
                float bs = bn.size * (weak ? k.weakScale : resist ? k.resistScale : 1f) * (off.z > 0 ? off.z : 1);
                var it = Pop(s, fx.BossCentre + bn.offset + (Vector2)off, Color.white, bs, bn.life, bn.rise, bn.popFrom, FxLayer.Numbers, 0, HeroesPalette.Shadow(c), k.bigOutline, true);
                if (it != null && it.data is TextMeshProUGUI bt)
                {
                    var low = weak ? k.weakColour : resist ? k.resistColour : HeroesPalette.Glow(c);
                    var top = resist ? Color.Lerp(k.resistColour, Color.white, 0.4f) : Color.white;
                    bt.enableVertexGradient = true; bt.colorGradient = new VertexGradient(top, top, low, low);
                }
                ElementWord(it, weak, resist, new Vector2(0, bs * 0.62f), k);   // above: the multiplier chip sits under the big number
            }
        }

        /// <summary>
        /// The small WEAK or resist word under a boss hit number (Elements on), a child of the number so it moves and
        /// fades with it.
        /// </summary>
        void ElementWord(FxItem host, bool weak, bool resist, Vector2 local, DamageNumbersTuning k)
        {
            string w = weak ? k.weakWord : resist ? k.resistWord : null;
            if (string.IsNullOrEmpty(w) || host == null || !(host.data is TextMeshProUGUI ht)) return;
            var go = new GameObject("el_word", typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(host.rt, false); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = local; rt.sizeDelta = new Vector2(k.boxWidth, k.elementWordSize * k.boxHeightPerSize);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = w; t.fontSize = k.elementWordSize; t.alignment = TextAlignmentOptions.Center; t.fontStyle = FontStyles.Bold;
            t.color = weak ? k.weakColour : k.resistColour; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow;
            var baseTick = host.tick;
            host.tick = (x, p) => { baseTick?.Invoke(x, p); var c = t.color; c.a = ht.color.a; t.color = c; };
            DarkEdge(host, t, k.smallEdge, k.outlineColour);
        }

        void AddTotal(double d, int run, Color col, string note, bool big)
        {
            var k = Tuning<DamageNumbersTuning>.I;
            float now = HeroesFx.Now;
            if ((now - totalLast > k.totalReset && !(potOpen && G != null && G.res != null)) || run > totalRun) { totalSum = 0; totalHits = totalSteps = 0; }
            totalRun = Mathf.Max(totalRun, run);
            if (now - totalLast > 0.04f || totalSteps == 0) totalSteps++;   // hits that land together are one step
            totalSum += d; totalLast = now; totalHits++;
            totalPop = totalPopLen = k.totalPopTime; totalPopAmt = k.totalPopScale;
            if (big && totalHits < 2) { EndTotal(); return; }   // one big hit has its own number on the boss
            if (total == null || !total.Alive) MakeTotal();
            if (total == null || totalText == null) return;   // MakeTotal makes nothing without an effect stage (batchmode, tests)
            totalText.text = Mathf.RoundToInt((float)totalSum).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            totalText.color = col; totalText.fontSize = Mathf.Min(k.totalSizes.y, k.totalSizes.x + k.totalSizeStep * (totalSteps - 1));
            if (totalNote != null) { totalNote.text = note; totalNote.color = note == k.resistWord ? k.resistColour : k.chipColour; totalNote.rectTransform.anchoredPosition = new Vector2(0, totalText.fontSize * 0.5f + k.elementWordSize * 0.45f); }
            total.age = 0; total.life = k.totalLife;
        }

        void EndTotal() { if (total != null && total.Alive) total.life = Mathf.Min(total.life, total.age); }

        /// <summary>The running total's text: the hero's colour of the last hit over a dark edge, a size up with every step, a pop on each.</summary>
        void MakeTotal()
        {
            if (S == null) return;
            var tk = Tuning<DamageNumbersTuning>.I;
            total = S.Group(FxLayer.Numbers, ComboOn ? tk.comboPotAt : tk.totalAt, tk.totalLife, null, 0, true);
            total.rt.sizeDelta = tk.totalBox;
            TextMeshProUGUI Text(GameObject o, float size)
            {
                var x = o.AddComponent<TextMeshProUGUI>();
                x.fontSize = size; x.alignment = TextAlignmentOptions.Center; x.fontStyle = FontStyles.Bold;
                x.raycastTarget = false; x.textWrappingMode = TextWrappingModes.NoWrap; x.overflowMode = TextOverflowModes.Overflow; return x;
            }
            var t = Text(total.go, tk.totalSizes.x);
            var go = new GameObject("total_note", typeof(RectTransform)); var nrt = (RectTransform)go.transform;
            nrt.SetParent(total.rt, false); nrt.anchorMin = nrt.anchorMax = nrt.pivot = new Vector2(0.5f, 0.5f); nrt.sizeDelta = new Vector2(tk.totalBox.x, tk.elementWordSize * tk.boxHeightPerSize);
            var note = Text(go, tk.elementWordSize);
            float fade = tk.totalFade, baseSize = tk.totalSizes.x;
            totalText = t; totalNote = note;
            total.tick = (x, p) =>
            {
                float k = totalPop > 0 && !Calm ? 1 + totalPopAmt * (totalPop / Mathf.Max(0.01f, totalPopLen)) : 1;
                x.rt.localScale = Vector3.one * k;
                x.rt.anchoredPosition = x.a + new Vector2(0, (t.fontSize - baseSize) * 0.4f);   // it grows upward, off the cast note's row
                float a = Mathf.Clamp01((x.life - x.age) / fade);
                var c = t.color; c.a = a; t.color = c; c = note.color; c.a = a; note.color = c;
            };
            DarkEdge(total, t, tk.totalEdge, tk.outlineColour); DarkEdge(total, note, tk.smallEdge, tk.outlineColour);
        }

        /// <summary>
        /// Damage to a hero (heroes.html fxB_apply and fxB_num): a red <c>-N</c> with a down chevron, the shield's
        /// share as a number in a hexagon above it, a hexagon with 0 and "blocked" when the shield took it all, DOWN in
        /// place of the number when the hit downs the hero, and the bar-lost line on the charge row. Mega hits are bigger.
        /// The number starts low on the body, just over the ledge and the name strip (HeroesFx.CardFeet plus heroStartLift,
        /// a row higher on alternate hits), and rises to one side: it stops heroHeadClear under HeroesFx.CardHead and ends
        /// heroDrift px to the right, beside the chin, so no number sits on a face. The shield hexagon and the word
        /// blocked follow the same rule.
        /// </summary>
        public void HeroHitFull(int s, double d, double blocked, double lost, int weight, bool mega, bool down)
        {
            var k = Tuning<DamageNumbersTuning>.I;
            heroAlt ^= 1;
            float size = mega ? k.heroSizeMega : weight >= 2 ? k.heroSizeHeavy : k.heroSizeLight;
            var feet = HeroesFx.CardFeet(s);
            float row = heroAlt == 0 ? 0 : k.heroRowLift, ceiling = HeroesFx.CardHead(s).y - k.heroHeadClear, drift = k.heroDrift;
            // the text box is centred, so its centre sits baselineShare x size above the baseline and its top heroCapTop x size above the centre
            var dmg = new Vector2(feet.x, feet.y + k.heroStartLift + row + k.baselineShare * size);
            // shield badges and the word blocked: a little higher on the body, the same two rows
            var top = new Vector2(feet.x, feet.y + k.heroBlockLift + row);
            var hd = k.heroDamage; var hs = k.heroShield; var bl = k.barLost;
            // the shield's share sits above the damage number when there is one, at the badge row otherwise (DOWN)
            bool share = blocked > 0 && (d > 0 || down), stacked = share && d > 0 && !down;
            string shareText = share ? Mathf.RoundToInt((float)blocked).ToString() : null;
            var shareAt = stacked ? dmg + new Vector2(0, k.heroShieldStep) : top;
            float shareRise = share ? Mathf.Clamp(HexRoom(shareText, shareAt, k.hexNumberSize, null, k, ceiling), 0, hs.rise) : 0;
            if (down)
            {
                // centred on its own card at a fixed height (not the alternating rows), small and tight enough to stay
                // inside the card's width and clear of the neighbour's number
                var dn = k.down;
                bool hurt = fx.G != null && fx.G.lab.wounded;   // Lab: it fights on at half strength
                var it = Pop(hurt ? "WOUNDED" : "DOWN", HeroesFx.CardTop(s) + dn.offset, k.downColour, hurt ? dn.size * 0.7f : dn.size, dn.life, dn.rise, dn.popFrom, FxLayer.Numbers, 0, k.downEdge, k.downOutline);
                if (it != null && it.data is TextMeshProUGUI dt) dt.characterSpacing = k.downSpacing;
            }
            else if (d > 0)
            {
                // a pixel dark edge, so the number holds over bright boss effects (it vanished in the Cinder fire)
                float rise = Mathf.Clamp(ceiling - (dmg.y + k.heroCapTop * size), 0, hd.rise);
                if (stacked) rise = shareRise = Mathf.Min(rise, shareRise);   // the number and the badge over it rise as one, so they never meet
                var hn = Pop("-" + Mathf.RoundToInt((float)d), dmg, k.heroDamageColour, size, hd.life, rise, hd.popFrom, driftX: drift);
                Chevron(hn, size, k);
                if (hn != null) DarkEdge(hn, hn.data as TextMeshProUGUI, k.heroEdge, k.outlineColour);
            }
            else if (blocked > 0) HexBadge("0", top, k.fullBlockSize, hd, "blocked", k, Mathf.Clamp(HexRoom("0", top, k.fullBlockSize, "blocked", k, ceiling), 0, hd.rise), drift);
            if (share) HexBadge(shareText, shareAt, k.hexNumberSize, hs, null, k, shareRise, drift);
            if (d <= 0 && blocked <= 0 && !down)
            {
                float rise = Mathf.Clamp(ceiling - (top.y + k.heroCapTop * k.blockedSize), 0, hd.rise);
                var bw = Pop("blocked", top, k.shieldColour, k.blockedSize, 0.9f, rise, driftX: drift);
                if (bw != null) DarkEdge(bw, bw.data as TextMeshProUGUI, k.smallEdge, k.outlineColour);
            }
            if (lost > k.barLostMin)
            {
                // inside the card, above the ability name, with a dark edge so it reads over the portrait
                var bt = Pop("-" + lost.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), HeroesFx.Card(s) + bl.offset, k.barLostColour, bl.size, bl.life, bl.rise, bl.popFrom);
                if (bt != null) DarkEdge(bt, bt.data as TextMeshProUGUI, k.smallEdge, k.outlineColour);
            }
        }

        static float TextWidth(TextMeshProUGUI t, string text, float size)
        {
            float w = 0;
            try { if (t.font != null) w = t.GetPreferredValues(text).x; } catch (System.Exception) { w = 0; }
            return w > 1 ? w : size * 0.58f * text.Length;
        }

        /// <summary>A red down-pointing triangle with a dark edge left of a damage number; the number moves right to make room.</summary>
        void Chevron(FxItem it, float size, DamageNumbersTuning k)
        {
            if (it == null || !(it.data is TextMeshProUGUI t)) return;
            float tw = TextWidth(t, t.text, size), off = size * 0.22f;
            it.a += new Vector2(off, 0); it.rt.anchoredPosition = it.a;
            float cs = size * k.chevronSize, x = -tw / 2 - size * k.chevronGap - cs * 0.25f;
            Image Part(Color c, float grow)
            {
                var go = new GameObject("chevron", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)go.transform; rt.SetParent(it.rt, false); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = new Vector2(x, 0); rt.sizeDelta = Vector2.one * (cs + grow);
                var img = go.GetComponent<Image>(); img.sprite = FxTex.Get(FxShape.Chevron); img.color = c; img.raycastTarget = false;
                return img;
            }
            var edge = Part(k.outlineColour, k.chevronEdge); var fill = Part(k.heroDamageColour, 0);
            var baseTick = it.tick;
            it.tick = (x2, p) =>
            {
                baseTick?.Invoke(x2, p);
                float a = t.color.a;
                edge.color = Fx.Hdr(k.outlineColour, a); fill.color = Fx.Hdr(k.heroDamageColour, a);
            };
        }

        /// <summary>
        /// A pale blue number inside a hexagon (shield-blocked damage). The hexagon is its own item placed behind every
        /// number and moved with this one each frame, since a child would draw over the text. <paramref name="sub"/> puts
        /// a small word above it (below it would land on the card's name). It rises <paramref name="rise"/> px and drifts
        /// <paramref name="driftX"/> px sideways as it goes (<see cref="HexRoom"/> says how far it may rise).
        /// </summary>
        FxItem HexBadge(string text, Vector2 at, float size, DamageNumbersTuning.PopLook look, string sub, DamageNumbersTuning k, float rise, float driftX)
        {
            var it = Pop(text, at, k.shieldColour, size, look.life, rise, look.popFrom, driftX: driftX);
            if (it == null || !(it.data is TextMeshProUGUI t) || S == null) return it;
            float dia = Mathf.Max(size * k.hexPerSize, TextWidth(t, text, size) * k.hexPerWidth);
            var back = S.Sprite(FxLayer.Numbers, FxTex.Get(FxShape.Hex), at, new Vector2(dia, dia), k.hexFill, FxMat.Alpha(), look.life, null, 0, true);
            back.rt.SetAsFirstSibling();
            var ego = new GameObject("hex_edge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var ert = (RectTransform)ego.transform; ert.SetParent(back.rt, false); ert.anchorMin = Vector2.zero; ert.anchorMax = Vector2.one; ert.offsetMin = ert.offsetMax = Vector2.zero;
            var edge = ego.GetComponent<Image>(); edge.sprite = FxTex.Get(FxShape.HexRing); edge.material = FxMat.Add(k.hexEdgeBright); edge.color = k.shieldColour; edge.raycastTarget = false;
            TextMeshProUGUI word = null; bool wordLined = false;
            if (!string.IsNullOrEmpty(sub))
            {
                var wgo = new GameObject("hex_word", typeof(RectTransform));
                var wrt = (RectTransform)wgo.transform; wrt.SetParent(it.rt, false); wrt.anchorMin = wrt.anchorMax = new Vector2(0.5f, 0.5f);
                wrt.pivot = new Vector2(0.5f, 0.5f); wrt.anchoredPosition = new Vector2(0, dia * 0.5f + k.blockedGap + k.blockedWordSize * 0.5f); wrt.sizeDelta = new Vector2(k.boxWidth, k.blockedWordSize * k.boxHeightPerSize);
                word = wgo.AddComponent<TextMeshProUGUI>();
                word.text = sub; word.fontSize = k.blockedWordSize; word.alignment = TextAlignmentOptions.Center; word.color = k.shieldColour; word.fontStyle = FontStyles.Bold;
                word.raycastTarget = false; word.textWrappingMode = TextWrappingModes.NoWrap; word.overflowMode = TextOverflowModes.Overflow;
                wordLined = Outline(word, k.blockedOutline, k.outlineColour);
            }
            var baseTick = it.tick;
            it.tick = (x, p) =>
            {
                baseTick?.Invoke(x, p);
                float a = t.color.a;
                if (back.go != null)
                {
                    back.rt.anchoredPosition = x.rt.anchoredPosition; back.rt.localScale = x.rt.localScale;
                    back.img.color = Fx.Hdr(k.hexFill, k.hexFill.a * a); edge.color = Fx.Hdr(k.shieldColour, a);
                }
                if (word != null)
                {
                    if (!wordLined) wordLined = Outline(word, k.blockedOutline, k.outlineColour);
                    var wc = word.color; wc.a = a; word.color = wc;
                }
            };
            // after the tick above, so the edge copies pick up the word's alpha in the same frame
            if (word != null) DarkEdge(it, word, k.smallEdge, k.outlineColour);
            return it;
        }

        /// <summary>
        /// Canvas px a hexagon badge at <paramref name="at"/> may rise before its top (the word's, when it carries one)
        /// reaches <paramref name="ceiling"/>. The hexagon's size comes from the same width estimate TextWidth falls back to;
        /// the measured width can only make it a little wider, which the head clearance absorbs.
        /// </summary>
        static float HexRoom(string text, Vector2 at, float size, string sub, DamageNumbersTuning k, float ceiling)
        {
            float dia = Mathf.Max(size * k.hexPerSize, size * 0.58f * text.Length * k.hexPerWidth);
            return ceiling - (at.y + dia * 0.5f + (string.IsNullOrEmpty(sub) ? 0 : k.blockedGap + k.blockedWordSize));
        }

        /// <summary>Damage to a hero card: red number, a blocked line above it, a bar-lost line below (see <see cref="HeroHitFull"/>).</summary>
        public void HeroHit(int s, double d, double blocked, double lost, int weight) => HeroHitFull(s, d, blocked, lost, weight, false, false);

        public void Heal(int s, double amt)
        {
            var h = Tuning<DamageNumbersTuning>.I.heal;
            Pop("+" + Mathf.RoundToInt((float)amt), HeroesFx.Card(s) + h.offset, Tuning<DamageNumbersTuning>.I.healColour, h.size, h.life, h.rise, h.popFrom);
        }

        /// <summary>
        /// A dark pill behind a short label, with the painted ui-chain-burst flaring out round it in the label's colour (its middle
        /// is empty, so the pill is the ground), so the label reads over bright gems. It holds, rises and fades on Pop's own timing. Make it before the
        /// label: what is made later draws on top. <paramref name="textW"/> is the label's width in canvas px.
        /// </summary>
        internal static FxItem LabelPlate(FxStage S, Vector2 at, float textW, float size, Color edge, float life, float rise, bool flared = true, float tall = -1)
        {
            if (S == null) return null;
            var tk = Tuning<DamageNumbersTuning>.I; var art = flared ? UiArt.Get("ui-chain-burst") : null;
            float hold = Mathf.Max(tk.minHold, life - tk.fadeTime);
            at.x = Mathf.Clamp(at.x, textW * 0.5f + tk.playMargin, Mathf.Max(textW * 0.5f + tk.playMargin, S.size.x - textW * 0.5f - tk.playMargin));   // where Pop keeps the label
            var pill = new Vector2(textW + size * tk.platePad.x, size * (tall > 0 ? tall : tk.platePad.y)); var flare = new Vector2(pill.x * tk.plateFlare.x, pill.y * tk.plateFlare.y);
            var g = S.Group(FxLayer.Numbers, at, life, null, 0, true);
            Image Layer(string name, Sprite sp, Vector2 box, bool sliced)
            {
                var o = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); var r = (RectTransform)o.transform;
                r.SetParent(g.rt, false); r.sizeDelta = box; var im = o.GetComponent<Image>(); im.sprite = sp; if (sliced) im.type = Image.Type.Sliced; im.raycastTarget = false; im.color = Color.clear; return im;
            }
            var rim = art != null ? Layer("rim", art, flare, false) : null; var dark = Layer("dark", UiKit.Rounded(pill.y * 0.5f), pill, true); float darkA = tk.plateColour.a;
            g.tick = (it, p) =>
            {
                float out01 = Mathf.Clamp01((it.age - hold) / Mathf.Max(0.01f, life - hold)), open = Ease.OutCubic(Mathf.Clamp01(it.age / 0.09f)), a = open * (1 - out01);
                it.rt.anchoredPosition = at + new Vector2(0, rise * Ease.OutQuad(out01));
                it.rt.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, open);
                if (rim != null) rim.color = new Color(edge.r, edge.g, edge.b, a);
                dark.color = new Color(tk.plateColour.r, tk.plateColour.g, tk.plateColour.b, darkA * a);
            };
            return g;
        }

        /// <summary>A bold label's width, near enough to size a plate by.</summary>
        internal static float LabelWidth(string text, float size) => text.Length * size * 0.58f;

        FxItem chainItem, chainCounter;
        TextMeshProUGUI chainCount, chainWord;
        float counterPeak, counterFadeAt;
        int chainN;

        static bool OneCounter => SettingsStore.I.GetBool(HeroesSettings.ReadableChains);

        /// <summary>
        /// One chain link: the counter to the left of the boss, opposite the running total, takes the last one's place a size
        /// bigger and a colour hotter, with a bump that grows too. It carries the excitement of a chain, since the board
        /// itself shows one calm beat per link. It was a 40 px line squeezed between the ability names and the gems.
        /// </summary>
        public void Chain(int n)
        {
            var k = Tuning<DamageNumbersTuning>.I;
            chainN = n;
            float peak = 1 + k.chainStepPunch * Mathf.Clamp(n - 1, 1, 6);
            CountRing(n, k);
            if (ComboOn) { potOpen = true; PersistentChain(n, k, Mathf.Min(peak, k.comboMaxBump)); }
            else if (OneCounter) PersistentChain(n, k, peak);
            else { HidePersistentChain(); ChainText(n, k, 1f, k.chainLife, peak); }
        }

        /// <summary>The middle of the count: its foot stays on one line over the cast note, however big it is.</summary>
        Vector2 ChainAt(float size, DamageNumbersTuning k) => (ComboOn ? k.comboMulAt : k.chainFoot) + new Vector2(0, size * 0.36f);

        void ChainText(int n, DamageNumbersTuning k, float sizeMul, float life, float peak)
        {
            if (chainItem != null && chainItem.Alive) chainItem.life = Mathf.Min(chainItem.life, chainItem.age);   // one counter at a time
            int lv = Mathf.Clamp(n, 0, 5);
            var col = lv < 3 ? k.chainLowColour : k.chainColours[lv]; float size = (k.chainSizes[lv] + k.chainSizePast * Mathf.Clamp(n - 5, 0, 4)) * sizeMul;
            var it = chainItem = Pop("x" + n, ChainAt(size, k), col, size, life, k.chainRise, 1f);
            if (it == null || !(it.data is TextMeshProUGUI t)) return;
            // the word over the number, a child so it bumps and fades with it
            var go = new GameObject("chain_word", typeof(RectTransform)); var rt = (RectTransform)go.transform;
            rt.SetParent(it.rt, false); rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0, size * 0.42f + k.chainWordSize * 0.5f); rt.sizeDelta = new Vector2(k.boxWidth, k.chainWordSize * k.boxHeightPerSize);
            var w = go.AddComponent<TextMeshProUGUI>();
            w.text = "CHAIN"; w.fontSize = k.chainWordSize; w.alignment = TextAlignmentOptions.Center; w.fontStyle = FontStyles.Bold; w.color = col;
            w.raycastTarget = false; w.textWrappingMode = TextWrappingModes.NoWrap; w.overflowMode = TextOverflowModes.Overflow;
            var pop = it.tick; it.tick = (x, p) => { pop?.Invoke(x, p); var c = w.color; c.a = t.color.a; w.color = c; };
            if (!Calm) Punch(it, 0.8f, peak, k.chainPunchRise, k.chainPunchSettle);
            DarkEdge(it, t, k.chainEdge, k.outlineColour); DarkEdge(it, w, k.smallEdge, k.outlineColour);
        }

        void HidePersistentChain()
        {
            if (chainCounter != null && chainCounter.Alive)
            {
                chainCounter.go.SetActive(false);
                chainCounter.life = chainCounter.age;
            }
            chainCounter = null;
        }

        void PersistentChain(int n, DamageNumbersTuning k, float peak)
        {
            if (S == null) return;
            if (chainItem != null && chainItem.Alive)
            {
                chainItem.go.SetActive(false);
                chainItem.life = chainItem.age;
                chainItem = null;
            }

            // One label for the whole chain. Hold the count steady between links even if a cast delays resolution.
            int lv = Mathf.Clamp(n, 0, 5);
            float size = k.chainSizes[lv] * (ComboOn ? k.comboMulSize : 1);
            if (chainCounter == null || !chainCounter.Alive)
            {
                chainCounter = S.Group(FxLayer.Numbers, Vector2.zero, float.PositiveInfinity, null, 0, true);
                chainCounter.go.name = "Chain counter";
                chainCount = CounterLabel(chainCounter, "Chain count", k.boxWidth);
                chainWord = CounterLabel(chainCounter, "Chain heading", k.boxWidth);
                chainWord.text = "CHAIN";
                chainWord.fontSize = k.chainWordSize;
                chainCounter.tick = (it, _) =>
                {
                    if (it != chainCounter) return;
                    float p = Ease.Win(it.age, counterFadeAt, it.life);
                    float alpha = (fx.Cine == null || !fx.Cine.Active) ? 1 - p : 0;
                    var countColour = chainCount.color; countColour.a = alpha; chainCount.color = countColour;
                    var wordColour = chainWord.color; wordColour.a = alpha; chainWord.color = wordColour;
                    float t = it.age;
                    float scale = t < k.chainPunchRise ? Mathf.Lerp(1, counterPeak, Ease.OutQuad(t / Mathf.Max(0.01f, k.chainPunchRise)))
                        : 1 + (counterPeak - 1) * Mathf.Exp(-(t - k.chainPunchRise) * k.chainPunchSettle.x);
                    chainCount.rectTransform.localScale = Vector3.one * (Calm ? 1 : scale);
                };
                DarkEdge(chainCounter, chainCount, k.chainEdge, k.outlineColour);
                DarkEdge(chainCounter, chainWord, k.smallEdge, k.outlineColour);
            }

            var colour = lv < 3 ? k.chainLowColour : k.chainColours[lv];
            chainCounter.age = 0;
            chainCounter.life = counterFadeAt = float.PositiveInfinity;
            counterPeak = peak;
            chainCounter.rt.anchoredPosition = ChainAt(size, k);
            chainCount.text = ComboOn ? MulText(G.potMul) : "x" + n; chainWord.text = ComboOn ? n + " CHAIN" : "CHAIN"; chainCount.fontSize = size; chainCount.color = colour;
            chainCount.rectTransform.sizeDelta = new Vector2(k.boxWidth, size * k.boxHeightPerSize);
            chainWord.color = colour;
            chainWord.rectTransform.anchoredPosition = new Vector2(0, size * 0.42f + k.chainWordSize * 0.5f);
            chainWord.rectTransform.sizeDelta = new Vector2(k.boxWidth, k.chainWordSize * k.boxHeightPerSize);
        }

        static TextMeshProUGUI CounterLabel(FxItem host, string name, float width)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var label = go.AddComponent<TextMeshProUGUI>();
            var rt = label.rectTransform;
            rt.SetParent(host.rt, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(width, 0);
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return label;
        }

        void FinishPersistentChain(float life, DamageNumbersTuning k)
        {
            if (chainCounter == null || !chainCounter.Alive) return;
            chainCounter.life = chainCounter.age + life;
            counterFadeAt = Mathf.Max(chainCounter.age, chainCounter.life - k.fadeTime);
        }

        /// <summary>
        /// The chain is over and its last shot has landed. From chainStampFrom links the final count stamps in once more, and
        /// the running total jumps with it: both by more the longer the chain was, so a long chain ends bigger than a short one.
        /// </summary>
        void ChainEnd(int n)
        {
            var k = Tuning<DamageNumbersTuning>.I;
            if (n >= 4) fx.Boss.Flinch();   // the last link of a long chain
            if (S == null) return;
            EndCountRings(0.3f);
            if (ComboOn) { StartSlam(n, k); return; }
            if (n < k.chainStampFrom)
            {
                FinishPersistentChain(k.chainLife, k);
                return;
            }
            int past = Mathf.Clamp(n - k.chainStampFrom, 0, 4);
            if (OneCounter)
            {
                PersistentChain(n, k, k.chainStampPunch.x + k.chainStampPunch.y * past);
                FinishPersistentChain(k.chainStampLife, k);
            }
            else
            {
                HidePersistentChain();
                ChainText(n, k, k.chainStampSize + k.chainStampStep * past, k.chainStampLife, k.chainStampPunch.x + k.chainStampPunch.y * past);
            }
            if (total != null && total.Alive) { total.age = 0; totalPop = totalPopLen = k.totalEndTime; totalPopAmt = k.totalEndPunch.x + k.totalEndPunch.y * past; }
            if (n >= k.chainBurstFrom) ChainBurst(n, k);
        }

        /// <summary>
        /// A scale punch on a popped number: from <paramref name="from"/> up to <paramref name="peak"/> in
        /// <paramref name="rise"/> seconds, then a dying wobble back to 1 (settle.x per second decay, settle.y swings per
        /// second). Runs after the item's own tick, so pass popFrom 1 to Pop.
        /// </summary>
        internal static void Punch(FxItem it, float from, float peak, float rise, Vector2 settle)
        {
            if (it == null) return;
            var baseTick = it.tick;
            rise = Mathf.Max(0.01f, rise);
            it.tick = (x, p) =>
            {
                baseTick?.Invoke(x, p);
                float a = x.age, s;
                if (a < rise) s = Mathf.Lerp(from, peak, Ease.OutQuad(a / rise));
                else { float u = a - rise; s = 1 + (peak - 1) * Mathf.Exp(-settle.x * u) * Mathf.Cos(2 * Mathf.PI * settle.y * u); }
                x.rt.localScale = x.rt.localScale * s;
            };
        }

        FxItem countRing, countLoop;
        /// <summary>
        /// Light behind the chain counter that shows how long the chain is by its shape: a thin ring from 3 links, a ring of flame from 5
        /// and a crown that bursts open from 8, one at a time, in the counter's colour. From 5 links a quiet ring of embers turns there until the chain ends.
        /// </summary>
        void CountRing(int n, DamageNumbersTuning k)
        {
            if (S == null || n < k.countRingFrom.x) return;
            int lv = Mathf.Clamp(n, 0, k.chainColours.Length - 1), step = n >= k.countRingFrom.z ? 2 : n >= k.countRingFrom.y ? 1 : 0; var col = lv < 3 ? k.chainLowColour : k.chainColours[lv];
            var at = ChainAt(k.chainSizes[Mathf.Clamp(n, 0, k.chainSizes.Length - 1)] * (ComboOn ? k.comboMulSize : 1), k);
            if (countRing != null && countRing.Alive) countRing.life = Mathf.Min(countRing.life, countRing.age);
            countRing = Fx.Flip(FxLayer.Impact, step == 2 ? "flip-count-big" : step == 1 ? "flip-count-mid" : "flip-count-small", at, k.countRing[step], 0, col, step == 0 ? 47 * n : 0, k.countRingLight.x);
            if (n < k.countRingFrom.w || countLoop != null && countLoop.Alive) return;
            countLoop = Fx.Flip(FxLayer.Impact, "flip-count-loop", at, k.countRing.w, 60, new Color(col.r, col.g, col.b, k.countRingLight.y));
        }
        void EndCountRings(float fade)
        {
            if (countLoop != null && countLoop.Alive) countLoop.life = Mathf.Min(countLoop.life, countLoop.age + fade);
            countLoop = null; if (fade <= 0) countRing = null;
        }

        /// <summary>The end of a chain of 5 and up: one painted burst behind the counter and a few sparks, on the Impact layer under the numbers.</summary>
        void ChainBurst(int n, DamageNumbersTuning k)
        {
            var col = k.chainColours[k.chainColours.Length - 1];
            var at = ComboOn ? k.comboPotAt : ChainAt(k.chainSizes[k.chainSizes.Length - 1], k);
            Fx.ArtImpact(FxLayer.Impact, at, col, k.chainBurstSize + k.chainBurstStep * Mathf.Min(4, n - k.chainBurstFrom), k.chainBurstLife, k.chainBurstBright);
        }

        /// <summary>A big word stamped over a point: 140% to 100%, held, then faded (mega names, BROKEN).</summary>
        public FxItem Stamp(string text, Vector2 at, Color col, float size, float life = 1.0f, Color? outline = null)
        {
            var k = Tuning<DamageNumbersTuning>.I;
            var it = Pop(text, at, col, size, life, k.stampRise, k.stampPopFrom, FxLayer.Numbers, 0, outline);
            // a pixel dark edge, so the word holds over a white flash or a bright cut behind it (BROKEN, NIGHT CUT)
            if (it != null) DarkEdge(it, it.data as TextMeshProUGUI, Mathf.Clamp(size * k.stampEdge, 3, 7), Color.Lerp(outline ?? k.outlineColour, Color.black, 0.6f));
            return it;
        }

        public void Tick(float dt)
        {
            if (totalPop > 0) totalPop -= dt;
            SlamTick(dt);
            if (chainN > 0 && (fx.G == null || fx.G.res == null || fx.G.over) && HeroesFx.Now > fx.LinkLand + 0.03f) { int n = chainN; chainN = 0; ChainEnd(n); }
        }
    }
}
