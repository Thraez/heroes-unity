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
            it.tick = (x, p) =>
            {
                if (!lined) lined = Outline(t, outlineW, oc);
                if (finisher && lined && !under) under = Underlay(t, tk);
                float a = x.age;
                float s = a < popTime ? Mathf.Lerp(popFrom, 1f, Ease.OutCubic(a / popTime)) : 1f;
                x.rt.localScale = Vector3.one * s;
                float out01 = Mathf.Clamp01((a - hold) / Mathf.Max(0.01f, life - hold));
                x.rt.anchoredPosition = x.a + new Vector2(0, rise * Ease.OutQuad(out01));
                var c = t.color; c.a = 1 - out01; t.color = c;
            };
            return it;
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

        /// <summary>Boss damage: big hits centred and large, small hits stacked beside the boss.</summary>
        public void BossHit(double d, int c, bool big, Vector2 at)
        {
            var col = HeroesPalette.Core(c);   // the hero's own colour, so the player can see who hit (HTML 3434)
            string s = Mathf.RoundToInt((float)d).ToString();
            AddTotal(d);
            // multiplier chip (HTML fxC_mulChip): only hex and an open break are known here
            var k = Tuning<DamageNumbersTuning>.I;
            double mul = (fx.G.hex > 0 ? 1.5 : 1) * (fx.G.vuln > 0 ? Heroes.Logic.Data.BrkVuln : 1);
            string chip = mul > 1 ? "x" + mul.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : null;
            if (big)
            {
                var bc = k.bigChip; var bn = k.bigNumber;
                if (chip != null) Pop(chip, fx.BossCentre + bc.offset, k.chipColour, bc.size, bc.life, bc.rise, bc.popFrom, FxLayer.Numbers, 0, HeroesPalette.Shadow(c));
                // white at the top to the glow colour at the bottom, thick dark edge, italic (HTML fin_num, 3681-3684)
                var it = Pop(s, fx.BossCentre + bn.offset, Color.white, bn.size, bn.life, bn.rise, bn.popFrom, FxLayer.Numbers, 0, HeroesPalette.Shadow(c), k.bigOutline, true);
                if (it != null && it.data is TextMeshProUGUI bt)
                {
                    var low = HeroesPalette.Glow(c);
                    bt.enableVertexGradient = true; bt.colorGradient = new VertexGradient(Color.white, Color.white, low, low);
                }
                return;
            }
            stack.RemoveAll(x => !x.Alive);
            while (stack.Count >= k.stackMax) { var old = stack[0]; stack.RemoveAt(0); if (old.Alive) old.age = Mathf.Max(old.age, old.life - k.stackFadeOut); }
            // push the column up, newest at the bottom
            foreach (var x in stack) x.a += new Vector2(0, k.stackStep);
            var p = new Vector2(k.stackX + Fx.Rand(-k.stackJitter, k.stackJitter), fx.BossCentre.y - k.stackBelow);
            var sn = k.smallNumber; var sc = k.smallChip;
            var n = Pop(s, p + sn.offset, col, sn.size, sn.life, sn.rise, sn.popFrom, FxLayer.Numbers, 0, HeroesPalette.Shadow(c));
            if (n != null) stack.Add(n);
            if (chip != null) Pop(chip, p + sc.offset, k.chipColour, sc.size, sc.life, sc.rise, sc.popFrom, FxLayer.Numbers, 0, HeroesPalette.Shadow(c));
        }

        void AddTotal(double d)
        {
            var k = Tuning<DamageNumbersTuning>.I;
            float now = HeroesFx.Now;
            if (now - totalLast > k.totalReset) { totalSum = 0; totalHits = 0; }
            totalSum += d; totalLast = now; totalPop = k.totalPopTime; totalHits++;
            if (totalHits < 2) return;   // one hit needs no total
            if (total == null || !total.Alive) MakeTotal();
            if (totalText != null) totalText.text = "-" + Mathf.RoundToInt((float)totalSum).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            total.age = 0;
        }

        void MakeTotal()
        {
            if (S == null) return;
            // under the per-hit stack on the right, clear of the boss line (y 1680) in the centre
            var tk = Tuning<DamageNumbersTuning>.I;
            total = S.Group(FxLayer.Numbers, tk.totalAt, tk.totalLife, null, 0, true);
            total.rt.sizeDelta = tk.totalBox;
            var t = total.go.AddComponent<TextMeshProUGUI>();
            t.fontSize = tk.totalSize; t.alignment = TextAlignmentOptions.Center; t.color = tk.totalColour; t.fontStyle = FontStyles.Bold;
            t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap; Outline(t, tk.totalOutline, tk.totalOutlineColour);
            float popTime = tk.totalPopTime, popScale = tk.totalPopScale, fade = tk.totalFade;
            totalText = t;
            total.tick = (x, p) =>
            {
                float k = totalPop > 0 ? 1 + popScale * (totalPop / popTime) : 1;
                x.rt.localScale = Vector3.one * k;
                var c = t.color; c.a = Mathf.Clamp01((x.life - x.age) / fade); t.color = c;
            };
        }

        /// <summary>Damage to a hero card: red number, a blocked line above it, a bar-lost line below.</summary>
        public void HeroHit(int s, double d, double blocked, double lost, int weight)
        {
            var k = Tuning<DamageNumbersTuning>.I;
            heroAlt ^= 1;
            var top = HeroesFx.CardTop(s) + new Vector2(0, heroAlt == 0 ? k.heroRows.x : k.heroRows.y);
            float size = weight >= 2 ? k.heroSizeHeavy : k.heroSizeLight;
            var hd = k.heroDamage; var hs = k.heroShield; var bl = k.barLost;
            if (d > 0) Pop("-" + Mathf.RoundToInt((float)d), top, k.heroDamageColour, size, hd.life, hd.rise, hd.popFrom);
            if (blocked > 0) Pop("<size=70%>shield</size> " + Mathf.RoundToInt((float)blocked), top + new Vector2(0, d > 0 ? k.heroShieldStep : 0), k.shieldColour, hs.size, hs.life, hs.rise, hs.popFrom);
            if (d <= 0 && blocked <= 0) Pop("blocked", top, k.shieldColour, k.blockedSize);
            if (lost > 0.05) Pop("bar -" + lost.ToString("0.0"), HeroesFx.Card(s) + bl.offset, k.barLostColour, bl.size, bl.life, bl.rise, bl.popFrom);
        }

        public void Heal(int s, double amt)
        {
            var h = Tuning<DamageNumbersTuning>.I.heal;
            Pop("+" + Mathf.RoundToInt((float)amt), HeroesFx.Card(s) + h.offset, Tuning<DamageNumbersTuning>.I.healColour, h.size, h.life, h.rise, h.popFrom);
        }

        public void Chain(int n)
        {
            // top right corner of the board, right aligned, sized and coloured by chain level (HTML 3258-3262)
            var k = Tuning<DamageNumbersTuning>.I;
            int lv = Mathf.Clamp(n, 0, 5);
            var it = Pop("CHAIN x" + n, k.chainAt, k.chainColours[lv], k.chainSizes[lv], k.chainLife, k.chainRise, k.chainPopFrom);
            if (it != null && it.data is TextMeshProUGUI t) { t.alignment = TextAlignmentOptions.Right; it.rt.pivot = new Vector2(1f, 0.5f); }
        }

        /// <summary>A big word stamped over a point: 140% to 100%, held, then faded (mega names, BROKEN).</summary>
        public FxItem Stamp(string text, Vector2 at, Color col, float size, float life = 1.0f, Color? outline = null)
            { var k = Tuning<DamageNumbersTuning>.I; return Pop(text, at, col, size, life, k.stampRise, k.stampPopFrom, FxLayer.Numbers, 0, outline); }

        public void Tick(float dt) { if (totalPop > 0) totalPop -= dt; }
    }
}
