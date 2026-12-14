using System.Collections.Generic;
using Heroes.VFX;
using TMPro;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Damage, heal and status numbers. Small boss hits stack in a column beside the boss (at most 6 on screen) instead of
    /// piling up, a running total sits under the boss line on the right, the chain counter sits at the board's top right corner, and big hits get a large centred number with a pop
    /// (160% to 100% in 0.1 s, hold, then rise and fade).
    /// </summary>
    public sealed class DamageNumbers
    {
        readonly HeroesFx fx;
        readonly List<FxItem> stack = new List<FxItem>();
        FxItem total; TextMeshProUGUI totalText; double totalSum; int totalHits; float totalLast = -9, totalPop;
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
            t.outlineWidth = w; t.outlineColor = c;
            return true;
        }

        public void Reset() { stack.Clear(); total = null; totalSum = 0; }

        /// <summary>A plain text item that pops in, holds and rises out. Returns the item; the text is item.data.</summary>
        public FxItem Pop(string text, Vector2 at, Color col, float size, float life = 0.9f, float rise = 120, float popFrom = 1.6f, FxLayer layer = FxLayer.Numbers, float delay = 0, Color? outline = null, float outlineW = 0.22f, bool finisher = false)
        {
            if (S == null) return null;
            var it = S.Group(layer, at, life, null, delay, true);
            it.rt.sizeDelta = new Vector2(900, size * 1.4f);
            var t = it.go.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = col; t.fontStyle = finisher ? FontStyles.Bold | FontStyles.Italic : FontStyles.Bold;
            t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow;
            var oc = outline ?? new Color(0.05f, 0.03f, 0.06f, 1f);
            bool lined = Outline(t, outlineW, oc), under = false;
            it.data = t;
            float hold = Mathf.Max(0.1f, life - 0.5f);
            it.tick = (x, p) =>
            {
                if (!lined) lined = Outline(t, outlineW, oc);
                if (finisher && lined && !under) under = Underlay(t);
                float a = x.age;
                float s = a < 0.1f ? Mathf.Lerp(popFrom, 1f, Ease.OutCubic(a / 0.1f)) : 1f;
                x.rt.localScale = Vector3.one * s;
                float out01 = Mathf.Clamp01((a - hold) / Mathf.Max(0.01f, life - hold));
                x.rt.anchoredPosition = x.a + new Vector2(0, rise * Ease.OutQuad(out01));
                var c = t.color; c.a = 1 - out01; t.color = c;
            };
            return it;
        }

        /// <summary>A soft dark halo behind a finisher number so it holds against additive glow and bloom. False until the material exists.</summary>
        static bool Underlay(TextMeshProUGUI t)
        {
            var m = t.fontMaterial; if (m == null || !m.HasProperty(ShaderUtilities.ID_UnderlayColor)) return true;
            m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.03f, 0.01f, 0.03f, 0.6f));
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f); m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
            m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.4f); m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.4f);
            return true;
        }

        /// <summary>Boss damage: big hits centred and large, small hits stacked beside the boss.</summary>
        public void BossHit(double d, int c, bool big, Vector2 at)
        {
            var col = HeroesPalette.Core(c);   // the hero's own colour, so the player can see who hit (HTML 3434)
            string s = Mathf.RoundToInt((float)d).ToString();
            AddTotal(d);
            // multiplier chip (HTML fxC_mulChip): only hex and an open break are known here
            double mul = (fx.G.hex > 0 ? 1.5 : 1) * (fx.G.vuln > 0 ? Heroes.Logic.Data.BrkVuln : 1);
            string chip = mul > 1 ? "x" + mul.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : null;
            if (big)
            {
                if (chip != null) Pop(chip, fx.BossCentre + new Vector2(0, 175), new Color(1f, 0.89f, 0.48f), 56, 1.1f, 150, 1.5f, FxLayer.Numbers, 0, HeroesPalette.Shadow(c));
                // white at the top to the glow colour at the bottom, thick dark edge, italic (HTML fin_num, 3681-3684)
                var it = Pop(s, fx.BossCentre + new Vector2(0, 40), Color.white, 150, 1.1f, 150, 1.8f, FxLayer.Numbers, 0, HeroesPalette.Shadow(c), 0.28f, true);
                if (it != null && it.data is TextMeshProUGUI bt)
                {
                    var low = HeroesPalette.Glow(c);
                    bt.enableVertexGradient = true; bt.colorGradient = new VertexGradient(Color.white, Color.white, low, low);
                }
                return;
            }
            stack.RemoveAll(x => !x.Alive);
            while (stack.Count >= 6) { var old = stack[0]; stack.RemoveAt(0); if (old.Alive) old.age = Mathf.Max(old.age, old.life - 0.15f); }
            // push the column up, newest at the bottom
            foreach (var x in stack) x.a += new Vector2(0, 64);
            var p = new Vector2(870 + Fx.Rand(-20, 20), fx.BossCentre.y - 80);
            var n = Pop(s, p, col, 58, 0.9f, 70, 1.5f, FxLayer.Numbers, 0, HeroesPalette.Shadow(c));
            if (n != null) stack.Add(n);
            if (chip != null) Pop(chip, p + new Vector2(-125, 4), new Color(1f, 0.89f, 0.48f), 36, 0.9f, 70, 1.4f, FxLayer.Numbers, 0, HeroesPalette.Shadow(c));
        }

        void AddTotal(double d)
        {
            float now = HeroesFx.Now;
            if (now - totalLast > 1.4f) { totalSum = 0; totalHits = 0; }
            totalSum += d; totalLast = now; totalPop = 0.12f; totalHits++;
            if (totalHits < 2) return;   // one hit needs no total
            if (total == null || !total.Alive) MakeTotal();
            if (totalText != null) totalText.text = "-" + Mathf.RoundToInt((float)totalSum).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            total.age = 0;
        }

        void MakeTotal()
        {
            if (S == null) return;
            // under the per-hit stack on the right, clear of the boss line (y 1680) in the centre
            total = S.Group(FxLayer.Numbers, new Vector2(840, 1795), 2.0f, null, 0, true);
            total.rt.sizeDelta = new Vector2(420, 80);
            var t = total.go.AddComponent<TextMeshProUGUI>();
            t.fontSize = 50; t.alignment = TextAlignmentOptions.Center; t.color = new Color(1f, 0.851f, 0.851f); t.fontStyle = FontStyles.Bold;
            t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap; Outline(t, 0.2f, new Color(0.165f, 0.039f, 0.071f));
            totalText = t;
            total.tick = (x, p) =>
            {
                float k = totalPop > 0 ? 1 + 0.25f * (totalPop / 0.12f) : 1;
                x.rt.localScale = Vector3.one * k;
                var c = t.color; c.a = Mathf.Clamp01((x.life - x.age) / 0.4f); t.color = c;
            };
        }

        /// <summary>Damage to a hero card: red number, a blocked line above it, a bar-lost line below.</summary>
        public void HeroHit(int s, double d, double blocked, double lost, int weight)
        {
            heroAlt ^= 1;
            var top = HeroesFx.CardTop(s) + new Vector2(0, heroAlt == 0 ? 30 : 70);
            float size = weight >= 2 ? 72 : 58;
            if (d > 0) Pop("-" + Mathf.RoundToInt((float)d), top, new Color(1f, 0.32f, 0.3f), size, 0.95f, 110, 1.6f);
            if (blocked > 0) Pop("<size=70%>shield</size> " + Mathf.RoundToInt((float)blocked), top + new Vector2(0, d > 0 ? 70 : 0), new Color(0.65f, 0.85f, 1f), 40, 0.95f, 110, 1.4f);
            if (d <= 0 && blocked <= 0) Pop("blocked", top, new Color(0.65f, 0.85f, 1f), 40);
            if (lost > 0.05) Pop("bar -" + lost.ToString("0.0"), HeroesFx.Card(s) + new Vector2(0, -240), new Color(1f, 0.75f, 0.5f), 30, 0.9f, 40, 1.2f);
        }

        public void Heal(int s, double amt)
        {
            Pop("+" + Mathf.RoundToInt((float)amt), HeroesFx.Card(s) + new Vector2(0, -60), new Color(0.45f, 1f, 0.5f), 50, 0.9f, 160, 1.4f);
        }

        public void Chain(int n)
        {
            // top right corner of the board, right aligned, sized and coloured by chain level (HTML 3258-3262)
            int lv = Mathf.Clamp(n, 0, 5);
            float[] px = { 44, 44, 44, 55, 66, 78 };
            Color[] cols = { new Color(0.9f, 0.92f, 0.96f), new Color(0.9f, 0.92f, 0.96f), new Color(0.9f, 0.92f, 0.96f), new Color(1f, 0.82f, 0.29f), new Color(1f, 0.6f, 0.24f), new Color(1f, 0.42f, 0.29f) };
            var it = Pop("CHAIN x" + n, new Vector2(1030, 1640), cols[lv], px[lv], 0.8f, 40, 1.7f);
            if (it != null && it.data is TextMeshProUGUI t) { t.alignment = TextAlignmentOptions.Right; it.rt.pivot = new Vector2(1f, 0.5f); }
        }

        /// <summary>A big word stamped over a point: 140% to 100%, held, then faded (mega names, BROKEN).</summary>
        public FxItem Stamp(string text, Vector2 at, Color col, float size, float life = 1.0f, Color? outline = null)
            => Pop(text, at, col, size, life, 20, 1.4f, FxLayer.Numbers, 0, outline);

        public void Tick(float dt) { if (totalPop > 0) totalPop -= dt; }
    }
}
