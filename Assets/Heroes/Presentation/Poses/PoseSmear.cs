using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>The streak a prop leaves between the windup and the strike: a tapered ribbon along a bow, hot at its front edge. One small mesh, no texture.</summary>
    public sealed class PoseSmear : MaskableGraphic
    {
        public Vector2 from, bend, to; public float width = 40, head = 1, tail; public Color hot = Color.white, cool = Color.red;
        const int Steps = 18;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (head <= tail) return;
            for (int i = 0; i <= Steps; i++)
            {
                float u = i / (float)Steps, t = Mathf.Lerp(tail, head, u), v = 1 - t;
                Vector2 p = v * v * from + 2 * v * t * bend + t * t * to, d = 2 * v * (bend - from) + 2 * t * (to - bend);
                var n = d.sqrMagnitude > 0.01f ? new Vector2(-d.y, d.x).normalized : Vector2.up;
                // thin at the tail, thickest near the front, closed at the tip
                float w = width * Mathf.Pow(u, 0.8f) * Mathf.Sqrt(Mathf.Clamp01((1 - u) * 6)) * 0.5f;
                Color mid = Color.Lerp(cool, hot, u * u), rim = cool; mid.a = color.a * u; rim.a = 0;
                Vertex(vh, p + n * w, rim); Vertex(vh, p, mid); Vertex(vh, p - n * w, rim);
                if (i == 0) continue;
                int b = i * 3;
                vh.AddTriangle(b - 3, b, b - 2); vh.AddTriangle(b, b + 1, b - 2); vh.AddTriangle(b - 2, b + 1, b - 1); vh.AddTriangle(b + 1, b + 2, b - 1);
            }
        }

        static void Vertex(VertexHelper vh, Vector2 p, Color c) { var v = UIVertex.simpleVert; v.position = p; v.color = c; v.uv0 = new Vector2(0.5f, 0.5f); vh.AddVert(v); }

        /// <summary>Plays one smear in play pixels: it runs out to the tip, then its tail catches up. Behind the figures for a match, over the dim for a cast.</summary>
        public static void Play(HeroesFx fx, bool cast, Vector2 from, Vector2 bend, Vector2 to, float width, float alpha, float life, Color hot, Color cool)
        {
            PoseSmear g = null;
            var it = fx.S.Group(cast ? FxLayer.CineFront : FxLayer.Impact, Vector2.zero, life, (i, p) =>
            {
                if (g == null) return;
                g.head = Ease.OutCubic(p * 2.2f); g.tail = Ease.InOutSine(Ease.Win(p, 0.25f, 1)); g.color = new Color(1, 1, 1, alpha * (1 - Ease.InQuad(p))); g.SetVerticesDirty();
            }, 0, true);
            var go = new GameObject("PoseSmear", typeof(RectTransform), typeof(CanvasRenderer), typeof(PoseSmear));
            g = go.GetComponent<PoseSmear>(); g.rectTransform.SetParent(it.rt, false); g.rectTransform.sizeDelta = Vector2.zero; g.raycastTarget = false;
            g.material = FxMat.Add(1.6f); g.from = from; g.bend = bend; g.to = to; g.width = width; g.hot = hot; g.cool = cool; g.color = new Color(1, 1, 1, 0); g.maskable = false;
            if (cast) it.rt.SetAsFirstSibling(); else fx.BehindFigures(it);
        }
    }
}
