using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Afterimage (Wren's piece). The event comes on the same frame as her match, before the gems fall: a gem of living shadow
    /// (flip-shade) stands up on every space the rules name, the new gems fall into it, a violet slice runs through each just
    /// before the next rules step, and on that step (blast, kind 7) the gem falls apart along the slice.
    /// The slice reads the time left from the rules, so it meets the break whatever a step takes.
    /// Reduced motion: the shadow stands still, the slice fades in whole and the halves fade where they are.
    /// </summary>
    static class ShadeCut
    {
        const string Sheet = "flip-shade";
        const float Size = 255, Up = 16;      // at this width the shadow is as large as a gem; it sits a little low in its cell
        const float Lead = 0.1f, Land = 0.2f; // seconds the slice starts before the break, and the gems need to land
        static readonly Color Violet = new Color(0.62f, 0.3f, 1f), Pale = new Color(0.95f, 0.86f, 1f);

        sealed class Shade { public int cell; public float turn, sliceAt = -1, goAt = -1; public FxItem it; }
        static readonly List<Shade> shades = new List<Shade>();
        static bool Calm => FxStage.I != null && FxStage.I.feel != null && FxStage.I.feel.reducedMotion;

        /// <summary>The shadows stand up. False when the sheet is missing.</summary>
        public static bool Stand(Game g, IReadOnlyList<int> cells)
        {
            var S = FxStage.I; if (S == null || !FxArt.Usable(Sheet)) return false;
            shades.RemoveAll(x => x.it == null || !x.it.Alive);
            bool calm = Calm; int n = 0;
            foreach (int j in cells)
            {
                if (j < 0 || j >= FightLayout.Cells) continue;
                var sh = new Shade { cell = j, turn = 34 + Fx.Rand(-4, 4) }; var at = HeroesFx.Cell(j); float late = 0.015f * n++;
                float life = 1.6f;
                sh.it = Fx.Flip(FxLayer.BoardFx, Sheet, at + new Vector2(0, Up), Size, life, null, 0, 1, 0, false, (it, gfx, _) =>
                {
                    double left = g.res != null ? g.res.T : 0;
                    if (sh.sliceAt < 0 && sh.goAt < 0 && it.age > 0.1f && left <= Lead - late) { sh.sliceAt = it.age; Slice(at, sh.turn, calm); }
                    if (sh.goAt < 0 && it.age > 1.2f) sh.goAt = it.age;   // something else took the gem first
                    float up = Ease.OutCubic(Mathf.Clamp01(it.age / 0.07f)), gone = sh.goAt < 0 ? 0 : Mathf.Clamp01((it.age - sh.goAt) / 0.16f);
                    // whole while the space is empty; once the gem lies in it, thin enough to see its colour
                    float a = Mathf.Lerp(1, 0.5f, Mathf.Clamp01((it.age - Land * 0.7f) / 0.08f)) * up * (1 - gone);
                    if (!calm) it.rt.localScale = new Vector3(Mathf.Lerp(1.25f, 1, up) * (1 + 0.25f * gone), Mathf.Lerp(0.7f, 1, up) * (1 + 0.25f * gone), 1);
                    gfx.color = new Color(1, 1, 1, a); if (gone >= 1) it.age = it.life;
                });
                if (sh.it != null) shades.Add(sh);
            }
            return n > 0;
        }

        /// <summary>The rules take the gems: each falls apart along its slice. False when no shadow stands there (another piece with this kind of blast).</summary>
        public static bool Break(BoardFx b, GameEvent e)
        {
            var S = FxStage.I; var cells = e.Ints("cells"); var ks = e.Ints("ks"); if (S == null || cells == null) return false;
            bool any = false, calm = Calm; var bits = new List<Vector2>();
            for (int i = 0; i < cells.Count; i++)
            {
                int j = cells[i]; var sh = shades.Find(x => x.cell == j && x.goAt < 0 && x.it != null && x.it.Alive); if (sh == null) continue;
                any = true; sh.goAt = sh.it.age; if (sh.sliceAt < 0) Slice(HeroesFx.Cell(j), sh.turn, calm);
                bits.Add(HeroesFx.Cell(j)); Halves(HeroesFx.Cell(j), Mathf.Clamp(ks != null && i < ks.Count ? ks[i] : 4, 0, 4), sh.turn, calm);
            }
            if (!any) return false;
            for (int i = 0; i < cells.Count; i++)   // a gem of the same blast that stood in no shadow still pops
                if (cells[i] >= 0 && cells[i] < FightLayout.Cells && !bits.Contains(HeroesFx.Cell(cells[i])) && b != null) b.PopCell(cells[i], ks != null && i < ks.Count ? ks[i] : 4);
            if (!calm)
            {
                var d = Fx.Shards(Violet, Pale).Count(3); d.speedMin = 160; d.speedMax = 520; d.sizeMin = 16; d.sizeMax = 34; d.gravity = 1500;
                Fx.EmitAt(FxLayer.BoardFx, bits, d.Art("dusk-shard", 1f, 1.8f), 15);
                S.Shake(1);
            }
            shades.RemoveAll(x => x.goAt >= 0);
            return true;
        }

        /// <summary>One clean cut: a violet blade with a pale edge that runs across the space and thins out.</summary>
        static void Slice(Vector2 at, float turn, bool calm)
        {
            var dir = new Vector2(Mathf.Cos(turn * Mathf.Deg2Rad), Mathf.Sin(turn * Mathf.Deg2Rad));
            for (int i = 0; i < 2; i++)
            {
                bool edge = i == 1; float len = edge ? 270 : 310, wide = edge ? 9 : 30; var col = edge ? Pale : Violet;
                var it0 = FxStage.I.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Streak), at, new Vector2(calm ? len : 1, wide), Fx.Hdr(col, 0), FxMat.Add(1.25f), 0.34f, (it, p) =>
                {
                    float run = calm ? 1 : Ease.OutCubic(Mathf.Clamp01(it.age / 0.08f)), thin = Ease.InQuad(Ease.Win(p, 0.35f, 1));
                    it.rt.sizeDelta = new Vector2(len * run, wide * (1 - 0.8f * thin)); it.rt.anchoredPosition = at - dir * len * 0.5f * (1 - run);
                    it.img.color = Fx.Hdr(col, (calm ? Ease.Win(p, 0, 0.2f) : 1) * (1 - thin));
                });
                it0.rt.localRotation = Quaternion.Euler(0, 0, turn);
            }
        }

        static void Halves(Vector2 at, int c, float turn, bool calm)
        {
            var gem = BoardLook.Gem(c, 0); if (gem == null) return;
            var way = new Vector2(Mathf.Cos(turn * Mathf.Deg2Rad), Mathf.Sin(turn * Mathf.Deg2Rad)); var off = new Vector2(-way.y, way.x);
            var parts = new HalfGem[2];
            var g = FxStage.I.Group(FxLayer.BoardFx, at, ElementFx.Life(0.42f), (it, p) =>
            {
                for (int i = 0; i < 2; i++)
                {
                    float side = i == 0 ? 1 : -1; var rt = parts[i].rectTransform;
                    if (!calm)
                    {
                        // the upper half slides off along the cut, the lower drops away, both tipping over
                        float k = Ease.OutCubic(p); rt.anchoredPosition = off * side * (8 + 34 * k) + way * side * 30 * k + Vector2.down * 90 * p * p;
                        rt.localRotation = Quaternion.Euler(0, 0, -side * 26 * k);
                    }
                    parts[i].color = new Color(1, 1, 1, 1 - Ease.InQuad(Ease.Win(p, 0.45f, 1)));
                }
            }, 0, true);
            for (int i = 0; i < 2; i++) { parts[i] = HalfGem.New(g.rt, gem, 176, off * (i == 0 ? 1 : -1)); if (calm) parts[i].rectTransform.anchoredPosition = off * (i == 0 ? 9 : -9); }
        }
    }

    /// <summary>One side of a gem cut through its middle.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HalfGem : MaskableGraphic
    {
        Sprite sprite; Vector2 side;
        public override Texture mainTexture => sprite != null ? sprite.texture : base.mainTexture;

        public static HalfGem New(RectTransform parent, Sprite sprite, float size, Vector2 side)
        {
            var go = new GameObject("half gem", typeof(RectTransform), typeof(CanvasRenderer)); var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = Vector2.zero; rt.sizeDelta = Vector2.one * size;
            var h = go.AddComponent<HalfGem>(); h.sprite = sprite; h.side = side.normalized; h.raycastTarget = false; h.material = FxMat.Alpha(); h.SetAllDirty();
            return h;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (sprite == null) return;
            // the square of the picture, clipped to the side of the line through its middle
            float r = rectTransform.rect.width * 0.5f; var box = new[] { new Vector2(-r, -r), new Vector2(-r, r), new Vector2(r, r), new Vector2(r, -r) };
            var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite); int n = 0;
            void Put(Vector2 p) { vh.AddVert(p, color, new Vector4(Mathf.Lerp(uv.x, uv.z, p.x / (2 * r) + 0.5f), Mathf.Lerp(uv.y, uv.w, p.y / (2 * r) + 0.5f), 0, 0)); n++; }
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = box[i], b = box[(i + 1) % 4]; float da = Vector2.Dot(a, side), db = Vector2.Dot(b, side);
                if (da >= 0) Put(a);
                if (da >= 0 != db >= 0) Put(Vector2.Lerp(a, b, da / (da - db)));
            }
            for (int i = 2; i < n; i++) vh.AddTriangle(0, i - 1, i);
        }
    }
}
