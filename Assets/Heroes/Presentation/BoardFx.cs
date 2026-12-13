using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Board motion and board effects. HeroesGame reads <see cref="Offset"/> and <see cref="Scale"/> per cell when it
    /// redraws the gems. Fall: gems start fall*200 px up and drop under gravity with a small bounce, landing inside the
    /// 0.33 s resolve step. Match, clear and gravity happen in the same rules step, so pop ghosts are spawned at the
    /// matched cells in the matched colour from the event, never read back from the board.
    /// </summary>
    public sealed class BoardFx
    {
        readonly HeroesFx fx;
        public HeroesFx Host => fx;
        readonly float[] fallH = new float[25], fallT = new float[25], fallLand = new float[25];
        readonly Vector2[] swapFrom = new Vector2[25]; readonly float[] swapT = new float[25];
        readonly float[] bornT = new float[25];
        readonly bool[] prevIce = new bool[25];
        const float Gravity = 27400f, SwapTime = 0.12f, BornTime = 0.16f, Bounce = 0.08f;

        public BoardFx(HeroesFx fx) { this.fx = fx; }
        FxStage S => fx.S;

        public void Reset()
        {
            for (int j = 0; j < 25; j++) { fallH[j] = 0; fallT[j] = 99; swapT[j] = 99; bornT[j] = 99; prevIce[j] = false; }
        }

        // ------------------------------------------------------------------ read by HeroesGame

        /// <summary>Top edge of the board in play px (row 0 centre plus half a cell).</summary>
        const float BoardTop = 1600f;

        public Vector2 Offset(int j)
        {
            var o = Vector2.zero;
            if (fallH[j] > 0)
            {
                float t = fallT[j], land = fallLand[j];
                if (t < land) o.y += fallH[j] - 0.5f * Gravity * t * t;
                else if (t < land + Bounce) o.y += 14f * Mathf.Sin(Mathf.PI * (t - land) / Bounce) * Mathf.Min(1, fallH[j] / 400f);
            }
            if (swapT[j] < SwapTime) o += swapFrom[j] * (1 - Ease.OutCubic(swapT[j] / SwapTime));
            return o;
        }

        public Vector2 Scale(int j)
        {
            var s = Vector2.one;
            if (fallH[j] > 0)
            {
                float t = fallT[j] - fallLand[j];
                if (t >= 0 && t < Bounce) { float k = Mathf.Sin(Mathf.PI * t / Bounce) * Mathf.Min(1, fallH[j] / 400f); s = new Vector2(1 + 0.08f * k, 1 - 0.1f * k); }
            }
            if (bornT[j] < BornTime) s *= Mathf.Lerp(1.3f, 1f, Ease.OutBack(bornT[j] / BornTime));
            // refills fall from above the board: grow them in as they cross the top edge so none is drawn over the boss
            if (fallH[j] > 0)
            {
                float above = HeroesFx.Cell(j).y + Offset(j).y - BoardTop;
                if (above > 0) s *= Mathf.Clamp01(1 - above / 140f);
            }
            return s;
        }

        public void Tick(float dt)
        {
            for (int j = 0; j < 25; j++)
            {
                if (fallH[j] > 0) { fallT[j] += dt; if (fallT[j] > fallLand[j] + Bounce) fallH[j] = 0; }
                if (swapT[j] < 99) swapT[j] += dt;
                if (bornT[j] < 99) bornT[j] += dt;
            }
            var g = fx.G;
            for (int j = 0; j < 25; j++) prevIce[j] = fx.IceShown(j);
        }

        // ------------------------------------------------------------------ events

        public void Fall(IReadOnlyList<int> fall)
        {
            if (fall == null) return;
            for (int j = 0; j < 25 && j < fall.Count; j++)
            {
                if (fall[j] <= 0) continue;
                float h = fall[j] * 200f;
                fallH[j] = h; fallT[j] = 0; fallLand[j] = Mathf.Sqrt(2 * h / Gravity);
            }
        }

        public void Swap(int a, int b)
        {
            if (a < 0 || b < 0 || a >= 25 || b >= 25) return;
            swapFrom[a] = HeroesFx.Cell(b) - HeroesFx.Cell(a); swapT[a] = 0;
            swapFrom[b] = HeroesFx.Cell(a) - HeroesFx.Cell(b); swapT[b] = 0;
        }

        public void Born(int j, int kind)
        {
            if (j < 0 || j >= 25) return;
            bornT[j] = 0;
            var c = kind == 2 ? Color.white : new Color(1f, 0.6f, 0.3f);
            Fx.Ring(FxLayer.BoardFx, HeroesFx.Cell(j), c, 40, 150, 0.3f, 3f);
            Fx.Glow(FxLayer.BoardFx, HeroesFx.Cell(j), c, 260, 0.25f, 2.5f);
            if (kind == 2) Fx.Emit(FxLayer.BoardFx, HeroesFx.Cell(j), Fx.Glints(Color.white, new Color(0.8f, 0.9f, 1f)));
        }

        /// <summary>Pop ghosts: a gem-shaped copy that swells and fades, a light core and a few sparks per cell.</summary>
        public void PopCell(int j, int c, float delay = 0, float sparks = 1f)
        {
            if (S == null || c < 0 || c > 4) return;
            var at = HeroesFx.Cell(j); var core = HeroesPalette.Core(c); var glow = HeroesPalette.Glow(c);
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Gem), at, new Vector2(176, 176), core, FxMat.Alpha(1.6f), 0.22f, (it, p) =>
            {
                it.rt.localScale = Vector3.one * (1 + 0.35f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(Color.Lerp(core, Color.white, p * 0.6f), 1 - Ease.InQuad(p));
            }, delay);
            Fx.Glow(FxLayer.BoardFx, at, glow, 220, 0.2f, 2.2f, delay);
            if (sparks > 0)
            {
                var b = Fx.Sparks(glow, core).Count(Mathf.RoundToInt(6 * sparks)); b.speedMin = 250; b.speedMax = 700; b.sizeMin = 8; b.sizeMax = 16; b.gravity = 1200;
                if (delay <= 0) Fx.Emit(FxLayer.BoardFx, at, b); else S.After(delay, () => Fx.Emit(FxLayer.BoardFx, at, b));
            }
        }

        public void Match(GameEvent e) => BoardLook.Match(this, e);
        public void Blast(GameEvent e) => BoardLook.Blast(this, e);
        public void Spell(GameEvent e) => BoardLook.Spell(this, e);
        public void FrostCrystal(int j, float delay, HeroesPalette.BossCols pal) => BoardLook.Frost(this, j, delay, pal);

        /// <summary>The plain match look (BoardLook may replace it).</summary>
        public void MatchBasic(GameEvent e)
        {
            var cells = e.Ints("cells"); int c = e.Int("c"), n = e.Int("n"), chain = e.Int("chain");
            if (cells == null) return;
            Vector2 mid = Vector2.zero; foreach (var j in cells) mid += HeroesFx.Cell(j); mid /= Mathf.Max(1, cells.Count);
            foreach (var j in cells) PopCell(j, c);
            var glow = HeroesPalette.Glow(c);
            if (n >= 4) Fx.Ring(FxLayer.BoardFx, mid, glow, 60, 200 + 40 * (n - 4), 0.3f, 2.5f);
            if (n >= 5) { Fx.Ring(FxLayer.BoardFx, mid, Color.white, 40, 320, 0.36f, 3f, true, 0.05f); S.Shake(1); }
        }

        public void BlastBasic(GameEvent e)
        {
            int at = e.Int("at"), kind = e.Int("kind"); var cells = e.Ints("cells"); var ks = e.Ints("ks");
            if (at < 0 || at >= 25) return;
            var p = HeroesFx.Cell(at);
            Fx.Glow(FxLayer.BoardFx, p, new Color(1f, 0.8f, 0.5f), 420, 0.25f, 3f);
            Fx.Ring(FxLayer.BoardFx, p, new Color(1f, 0.7f, 0.4f), 40, 420, 0.35f, 3f);
            if (cells != null)
                for (int i = 0; i < cells.Count; i++)
                {
                    int j = cells[i]; float d = Vector2.Distance(HeroesFx.Cell(j), p) / 2400f;
                    PopCell(j, ks != null && i < ks.Count ? ks[i] : 0, d, 0.6f);
                }
            S.Shake(2); S.HitStop(1);
        }

        public void SpellBasic(GameEvent e)
        {
            var cells = e.Ints("cells"); int c = e.Int("c");
            if (cells == null) return;
            var glow = HeroesPalette.Glow(c);
            for (int i = 0; i < cells.Count; i++) Fx.Glow(FxLayer.BoardFx, HeroesFx.Cell(cells[i]), glow, 300, 0.35f, 3f, i * 0.03f);
        }

        /// <summary>
        /// Special fusion (HTML fxC_fusion): the two swapped specials, drawn as white outlined squares with a cross, pull
        /// together to their midpoint, then flare white with a ring and the fusion's name over the board. The blasts it
        /// sets off arrive in the same rules step and play through <see cref="Blast"/> as usual.
        /// </summary>
        public void Fusion(int a, int b, string what)
        {
            if (S == null || a < 0 || b < 0 || a >= 25 || b >= 25) return;
            Vector2 pa = HeroesFx.Cell(a), pb = HeroesFx.Cell(b), mid = (pa + pb) / 2;
            const float Pull = 0.16f, Size = 168, Line = 7;
            foreach (var from in new[] { pa, pb })
            {
                var g = S.Group(FxLayer.BoardFx, from, Pull, null, 0, true);
                var bars = new UnityEngine.UI.Image[6];
                for (int i = 0; i < 6; i++)
                {
                    var o = new GameObject("fuse", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
                    var r = (RectTransform)o.transform; r.SetParent(g.rt, false);
                    var im = o.GetComponent<UnityEngine.UI.Image>(); im.color = Fx.Hdr(Color.white, 1); im.material = FxMat.Add(2.2f); im.raycastTarget = false;
                    bars[i] = im;
                }
                // outline: top, bottom, left, right; cross: across, down (70% of the square, as the HTML)
                bars[0].rectTransform.anchoredPosition = new Vector2(0, Size / 2); bars[0].rectTransform.sizeDelta = new Vector2(Size, Line);
                bars[1].rectTransform.anchoredPosition = new Vector2(0, -Size / 2); bars[1].rectTransform.sizeDelta = new Vector2(Size, Line);
                bars[2].rectTransform.anchoredPosition = new Vector2(-Size / 2, 0); bars[2].rectTransform.sizeDelta = new Vector2(Line, Size);
                bars[3].rectTransform.anchoredPosition = new Vector2(Size / 2, 0); bars[3].rectTransform.sizeDelta = new Vector2(Line, Size);
                bars[4].rectTransform.sizeDelta = new Vector2(Size * 0.7f, Line);
                bars[5].rectTransform.sizeDelta = new Vector2(Line, Size * 0.7f);
                var start = from;
                g.tick = (it, p) =>
                {
                    float k = Ease.InOutSine(Mathf.Clamp01(p / 0.75f));
                    it.rt.anchoredPosition = Vector2.Lerp(start, mid, k);
                    it.rt.localScale = Vector3.one * (1 - 0.25f * k);
                    float alpha = p < 0.75f ? 0.9f : 0.9f * (1 - (p - 0.75f) / 0.25f);
                    foreach (var im in bars) im.color = Fx.Hdr(Color.white, alpha);
                };
            }
            // the flare where they meet, then a ring and a few glints
            Fx.Glow(FxLayer.BoardFx, mid, Color.white, 520, 0.28f, 3.2f, Pull * 0.75f);
            Fx.Ring(FxLayer.BoardFx, mid, Color.white, 40, 360, 0.3f, 3f, false, Pull * 0.75f);
            S.After(Pull * 0.75f, () => { Fx.Emit(FxLayer.BoardFx, mid, Fx.Glints(Color.white, new Color(0.85f, 0.92f, 1f))); S.Shake(2); }, true);
            if (!string.IsNullOrEmpty(what)) S.After(0.12f, () => fx.Numbers.Stamp(what + "!", mid + new Vector2(0, 110), Color.white, 56, 1.0f), true);
        }

        public void Shuffle()
        {
            for (int j = 0; j < 25; j++) { bornT[j] = 0; Fx.Glow(FxLayer.BoardFx, HeroesFx.Cell(j), Color.white, 160, 0.25f, 1.8f, (j % 5 + j / 5) * 0.02f); }
        }

        public void Thaw()
        {
            for (int j = 0; j < 25; j++)
            {
                if (!prevIce[j]) continue;
                var b = Fx.Shards(new Color(0.8f, 0.95f, 1f), Color.white).Count(8); b.sizeMin = 12; b.sizeMax = 26;
                Fx.Emit(FxLayer.BoardFx, HeroesFx.Cell(j), b);
            }
        }

        /// <summary>A frost crystal that falls onto cell j and lands after <paramref name="delay"/> (the ice shows then).</summary>
        public void FrostBasic(int j, float delay, HeroesPalette.BossCols pal)
        {
            if (S == null || j < 0 || j >= 25) return;
            var to = HeroesFx.Cell(j); var from = fx.BossCentre;
            var col = pal != null ? pal.second : new Color(0.75f, 0.92f, 1f);
            float travel = Mathf.Min(0.22f, delay);
            Fx.Bolt(FxLayer.Travel, from, to, col, travel, 70, 0, () =>
            {
                Fx.Ring(FxLayer.BoardFx, to, col, 30, 140, 0.25f, 2.5f);
                var b = Fx.Shards(col, Color.white).Count(8); b.sizeMin = 10; b.sizeMax = 22;
                Fx.Emit(FxLayer.BoardFx, to, b);
            }, FxShape.Flake, 3f, 6, Mathf.Max(0, delay - travel), true, true);
        }

        public void Piece(GameEvent e)
        {
            int j = e.Int("j"); if (j < 0 || j >= 25) return;
            string op = e.Str("op");
            var col = fx.Boss.View != null ? fx.Boss.View.pal.accent : Color.white;
            if (op == "boom") { Fx.Glow(FxLayer.Impact, HeroesFx.Cell(j), col, 400, 0.3f, 3f); S.Shake(3); }
            else Fx.Ring(FxLayer.BoardFx, HeroesFx.Cell(j), col, 30, 150, 0.3f, 2.5f);
        }
    }
}
