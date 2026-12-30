using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The pieces of Wash (Mirel's Undertow, washed). As with Shatter, the gems do not go at the hit: the rules take them in
    /// the next resolve step and say so with a blast event of kind 6. The water raised over the doomed rows in the wind-up
    /// is held here between the two, and <see cref="Wave(BoardFx, GameEvent)"/> drains it into a wave that runs across
    /// those rows left to right, popping each gem as its front passes. Positions come from the board cells, so the effect
    /// follows the board wherever FightLayout puts it. Painted art (tide-wave, tide-foam, tide-drop) is used when it is in
    /// Resources/VFX, with drawn shapes as the fallback.
    /// </summary>
    static class WashSig
    {
        static FxStage S => FxStage.I;
        static FxItem water;
        static float drainAt = -1;

        /// <summary>The board rectangle the cells cover (centre and size), with the cells' full 200 px pitch.</summary>
        public static void Bounds(IReadOnlyList<int> cells, out Vector2 centre, out Vector2 size)
        {
            if (cells == null || cells.Count == 0) { centre = HeroesFx.Cell(FightLayout.LowRow + 2); size = new Vector2(1000, 200); return; }
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (int j in cells) { var p = HeroesFx.Cell(j); x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); }
            centre = new Vector2((x0 + x1) / 2, (y0 + y1) / 2); size = new Vector2(x1 - x0 + 200, y1 - y0 + 200);
        }

        /// <summary>The cells of the bottom <paramref name="rows"/> rows (row 0 is the top).</summary>
        public static List<int> Rows(int rows, int boardRows = 5)
        {
            var l = new List<int>(); rows = Mathf.Clamp(rows, 1, boardRows);
            for (int r = boardRows - rows; r < boardRows; r++) for (int c = 0; c < 5; c++) l.Add(r * 5 + c);
            return l;
        }

        public static void Clear()
        {
            if (water != null && water.Alive) Object.Destroy(water.go);
            water = null; drainAt = -1;
        }

        /// <summary>
        /// Raises the water over these cells on the timeline window <paramref name="k01"/> (read each frame; 0 to 1) and
        /// keeps it until <see cref="Wave"/> or its failsafe life. Alpha blended, so the gems still read through it.
        /// </summary>
        public static void Raise(IReadOnlyList<int> cells, System.Func<float> k01, WashTuning u)
        {
            Clear();
            if (S == null) return;
            Bounds(cells, out var c, out var sz); sz.x += u.overhang * 2;
            float bottom = c.y - sz.y / 2, life = Mathf.Max(0.5f, u.holdMaxLife);
            var g = S.Group(FxLayer.BoardFx, Vector2.zero, life, null, 0, true);
            SiphonSig.Anchor(g.rt);
            var body = SiphonSig.Part(g.rt, null, c, sz, Fx.Hdr(u.water, 0), FxMat.Alpha());
            var line = SiphonSig.Part(g.rt, FxTex.Get(FxShape.Glow), c, new Vector2(sz.x, u.surfaceThick), Fx.Hdr(u.surface, 0), FxMat.Add(1.4f));
            g.tick = (it, p) =>
            {
                float k = Ease.OutCubic(Mathf.Clamp01(k01()));
                float end = 1 - Mathf.Clamp01((it.age - (life - 0.3f)) / 0.3f);
                if (drainAt >= 0) end *= 1 - Mathf.Clamp01((it.age - drainAt) / 0.12f);
                float h = sz.y * k;
                body.rectTransform.anchoredPosition = new Vector2(c.x, bottom + h / 2);
                body.rectTransform.sizeDelta = new Vector2(sz.x, Mathf.Max(1, h));
                body.color = Fx.Hdr(u.water, u.waterAlpha * Mathf.Min(1, k * 3) * end);
                float bob = 4 * Mathf.Sin(it.age * 9f);
                line.rectTransform.anchoredPosition = new Vector2(c.x, bottom + h + bob);
                line.color = Fx.Hdr(u.surface, u.surfaceAlpha * Mathf.Min(1, k * 3) * end);
            };
            water = g;
        }

        /// <summary>The rules took the gems (blast event, kind 6): the water drains into a wave across those rows.</summary>
        public static void Wave(BoardFx b, GameEvent e) => Wave(b, e.Ints("cells"), e.Ints("ks"));

        public static void Wave(BoardFx b, IReadOnlyList<int> cells, IReadOnlyList<int> ks)
        {
            if (water != null && water.Alive) drainAt = water.age; else water = null;
            if (S == null || cells == null || cells.Count == 0) return;
            var u = Tuning<WashTuning>.I;
            Bounds(cells, out var c, out var sz);
            float xFrom = c.x - sz.x / 2 - u.waveOver, xTo = c.x + sz.x / 2 + u.waveOver, T = Mathf.Max(0.05f, u.waveTime);
            float h = sz.y + u.wavePad;

            // the wave: the painted tide wave when there is one, else the drawn slanted body; foam on its front
            var paint = FxArt.Get("tide-wave");
            var bodySprite = paint != null ? paint : HealXSig.WaveBodyShaped(0.3f, 0.06f);
            var foamSprite = FxArt.Get("tide-foam");
            Color wc = u.waveColour, fc = u.foamColour;
            S.Sprite(FxLayer.BoardFx, bodySprite, new Vector2(xFrom, c.y), new Vector2(u.waveWidth, h), paint != null ? new Color(1, 1, 1, 0) : Fx.Hdr(wc, 0), FxMat.Alpha(1.1f), T + 0.25f, (it, p) =>
            {
                float age = it.age, k = Mathf.Clamp01(age / T);
                it.rt.anchoredPosition = new Vector2(Mathf.Lerp(xFrom, xTo, k) - u.waveWidth * 0.3f, c.y + 10 * Mathf.Sin(age * 20f));
                float a = u.waveAlpha * Mathf.Min(1, age / 0.04f) * (1 - Mathf.Clamp01((age - T) / 0.25f));
                it.img.color = paint != null ? new Color(1, 1, 1, a) : Fx.Hdr(wc, a);
            }, 0, true);
            S.Sprite(FxLayer.BoardFx, foamSprite != null ? foamSprite : FxTex.Get(FxShape.Glow), new Vector2(xFrom, c.y), new Vector2(120, h * 0.95f), Fx.Hdr(fc, 0), FxMat.Add(1.6f), T + 0.25f, (it, p) =>
            {
                float age = it.age, k = Mathf.Clamp01(age / T);
                it.rt.anchoredPosition = new Vector2(Mathf.Lerp(xFrom, xTo, k), c.y);
                it.img.color = Fx.Hdr(fc, u.foamAlpha * Mathf.Min(1, age / 0.04f) * (1 - Mathf.Clamp01((age - T) / 0.2f)));
            }, 0, true);

            // each gem pops as the front reaches it, and throws a little water up and forward
            for (int i = 0; i < cells.Count; i++)
            {
                int j = cells[i]; int kc = ks != null && i < ks.Count ? Mathf.Clamp(ks[i], 0, 4) : 1;
                var at = HeroesFx.Cell(j);
                float d = Mathf.Clamp01((at.x - xFrom) / Mathf.Max(1f, xTo - xFrom)) * T;
                if (b != null) b.PopCell(j, kc, d, (i & 1) == 0 ? u.popSparks : 0);
                if (u.splashPerCell > 0)
                    S.After(d, () =>
                    {
                        var sp = new FxBurst { count = u.splashPerCell, lifeMin = 0.35f, lifeMax = 0.6f, speedMin = u.splashSpeedMin, speedMax = u.splashSpeedMax, sizeMin = 10, sizeMax = 22, angle = 60, arc = 70, gravity = u.splashGravity, shape = FxShape.Dot, additive = false, intensity = 1.2f, art = "tide-drop" }.Cols(fc, wc);
                        Fx.Emit(FxLayer.BoardFx, at, sp);
                    }, true);
            }
            S.Shake(u.shake, Vector2.right); S.HitStop(u.hitStop);
        }
    }
}
