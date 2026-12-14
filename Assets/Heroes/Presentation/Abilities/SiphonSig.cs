using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Shapes and mesh pieces for Pell Shoreling's Siphon that the effect kit does not have, made in code once and cached:
    /// a water drop (tip up), a water splat seen from the front (a pool with droplet-tipped spikes), a reed pipe with nodes
    /// and finger holes, a continuous strip mesh for the jet and the life ribbons, and an optional painted -fx plate drawn
    /// as a grid mesh with a feathered radial alpha mask (so no rectangle edge shows). Shape sprites are white RGB with the
    /// shape in alpha, so they take any tint; the reed is grey shading in RGB so its tint keeps the darker nodes.
    /// </summary>
    static class SiphonSig
    {
        static Sprite drop, splat, reed;
        static Texture2D profileTex;

        /// <summary>A water drop, tip at the top: a solid body with a soft edge and a slightly denser rim.</summary>
        public static Sprite Drop => drop != null ? drop : drop = Make("siphon_drop", 96, 128, DropAlpha, false);
        /// <summary>A water splat seen from the front: a see-through pool in the middle and nine spikes with drops at their tips.</summary>
        public static Sprite Splat => splat != null ? splat : splat = Make("siphon_splat", 256, 256, SplatAlpha, false);
        /// <summary>Pell's reed pipe standing up (mouth at the top), grey shading for a tint: nodes and finger holes darker.</summary>
        public static Sprite Reed => reed != null ? reed : reed = Make("siphon_reed", 48, 256, ReedPixel, true);

        // ------------------------------------------------------------------ shapes

        delegate Color PixelFn(float u, float v);

        static Sprite Make(string name, int w, int h, PixelFn fn, bool rgb)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var c = fn((x + 0.5f) / w, (y + 0.5f) / h);
                    if (!rgb) c = new Color(1, 1, 1, c.a);
                    px[y * w + x] = c;
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = name;
            return sp;
        }

        static float Edge(float d, float soft) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(d / soft + 0.5f));

        // teardrop in -1..1 of a 96 x 128 frame: a round body low down and a cone to the tip at the top
        static Color DropAlpha(float u01, float v01)
        {
            float u = (u01 * 2 - 1) * 0.75f, v = v01 * 2 - 1;   // width is 0.75 of the height, so the drop keeps round
            const float cy = -0.35f, r = 0.55f, tip = 0.97f;
            float round = r - Mathf.Sqrt(u * u + (v - cy) * (v - cy));
            float cone = -1;
            if (v > cy && v < tip) { float half = r * Mathf.Pow(1 - (v - cy) / (tip - cy), 1.2f); cone = half - Mathf.Abs(u); }
            float d = Mathf.Max(round, cone);
            float a = Edge(d, 0.04f);
            float rim = 0.82f + 0.18f * (1 - Mathf.Clamp01(d / 0.12f));
            return new Color(1, 1, 1, a * rim);
        }

        // nine spikes: angle in degrees, reach (share of the half size) and tip drop radius
        static readonly float[] SpikeA = { 8, 46, 82, 118, 160, 200, 238, 284, 322 };
        static readonly float[] SpikeL = { 0.78f, 0.62f, 0.92f, 0.66f, 0.84f, 0.58f, 0.74f, 0.88f, 0.64f };
        static readonly float[] SpikeR = { 0.085f, 0.07f, 0.1f, 0.075f, 0.09f, 0.065f, 0.08f, 0.095f, 0.07f };

        static Color SplatAlpha(float u01, float v01)
        {
            float u = u01 * 2 - 1, v = v01 * 2 - 1;
            float r = Mathf.Sqrt(u * u + v * v), th = Mathf.Atan2(v, u);
            // the pool: a wobbly disc, see-through in the middle and denser at its rim, so the boss and its number read through
            float poolR = 0.3f + 0.035f * Mathf.Sin(th * 5f + 0.6f);
            float pool = Edge(poolR - r, 0.04f);
            float poolA = pool * Mathf.Lerp(0.35f, 0.95f, Mathf.SmoothStep(0, 1, Mathf.Clamp01((r - poolR * 0.55f) / (poolR * 0.45f))));
            float best = poolA;
            for (int i = 0; i < SpikeA.Length; i++)
            {
                float a = SpikeA[i] * Mathf.Deg2Rad; var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float L = SpikeL[i], tr = SpikeR[i];
                // distance along and across the spike
                float along = u * dir.x + v * dir.y, across = Mathf.Abs(-u * dir.y + v * dir.x);
                float s = Mathf.Clamp01(along / L);
                float half = Mathf.Lerp(0.12f, 0.03f, s);
                float body = along > 0 && along < L ? Edge(half - across, 0.03f) : 0;
                var tip = dir * L; float dt = Vector2.Distance(new Vector2(u, v), tip);
                float tipA = Edge(tr - dt, 0.03f);
                // a loose drop flying off past every other spike
                float loose = 0;
                if (i % 2 == 0) { var fly = dir * Mathf.Min(0.96f, L + tr + 0.07f); loose = Edge(tr * 0.55f - Vector2.Distance(new Vector2(u, v), fly), 0.03f); }
                best = Mathf.Max(best, Mathf.Max(body, Mathf.Max(tipA, loose)));
            }
            return new Color(1, 1, 1, best);
        }

        // reed pipe along v (mouth at the top): a slightly tapering tube, cylinder shading, two darker nodes, three holes
        static Color ReedPixel(float u01, float v01)
        {
            float x = u01 * 2 - 1;
            float half = Mathf.Lerp(0.8f, 0.66f, v01);
            // the nodes bulge a little
            float node = Mathf.Max(Bell(v01, 0.3f, 0.025f), Bell(v01, 0.66f, 0.025f));
            half += 0.1f * node;
            float aSide = Edge((half - Mathf.Abs(x)) * 24f, 1f);
            float aEnds = Edge((v01 - 0.02f) * 120f, 1f) * Edge((0.985f - v01) * 120f, 1f);
            float a = aSide * aEnds;
            float xs = x / Mathf.Max(0.01f, half);
            float shade = 0.62f + 0.38f * Mathf.Sqrt(Mathf.Max(0, 1 - xs * xs));           // round tube
            shade += 0.25f * Bell(xs, -0.35f, 0.18f);                                     // a lit streak
            shade *= 1 - 0.42f * node;
            // finger holes up the middle and the dark mouth at the top
            float hole = 0;
            float[] hv = { 0.42f, 0.5f, 0.58f };
            foreach (float h in hv) hole = Mathf.Max(hole, Edge(0.09f - Mathf.Sqrt(xs * xs * 0.25f + (v01 - h) * (v01 - h) * 36f) * 0.5f, 0.02f));
            hole = Mathf.Max(hole, Edge((v01 - 0.955f) * 80f, 1f) * 0.8f);
            shade *= 1 - 0.75f * hole;
            shade = Mathf.Clamp01(shade);
            return new Color(shade, shade, shade, a);
        }

        static float Bell(float x, float c, float w) { float d = (x - c) / Mathf.Max(0.0001f, w); return Mathf.Exp(-d * d); }

        // ------------------------------------------------------------------ strip mesh

        /// <summary>
        /// A continuous strip in the parent's play px: two vertices per sample, offset along the normal taken from the
        /// neighbouring samples, so the edge is one smooth line. Vertex colours carry the colour and alpha; a soft profile
        /// texture runs across the width, so the edges are soft and there are no stepped pieces.
        /// </summary>
        public sealed class Strip : MaskableGraphic
        {
            [System.NonSerialized] public Vector2[] pos; [System.NonSerialized] public float[] wid; [System.NonSerialized] public Color[] col;
            [System.NonSerialized] public int count;
            public override Texture mainTexture => ProfileTex();
            public void Set(int i, Vector2 p, float w, Color c) { pos[i] = p; wid[i] = w; col[i] = c; }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (pos == null || count < 2) return;
                for (int i = 0; i < count; i++)
                {
                    Vector2 a = pos[Mathf.Max(0, i - 1)], b = pos[Mathf.Min(count - 1, i + 1)];
                    var t = b - a;
                    if (t.sqrMagnitude < 1e-6f) t = Vector2.right;
                    t.Normalize();
                    var n = new Vector2(-t.y, t.x) * (wid[i] * 0.5f);
                    float uu = (float)i / (count - 1);
                    Color32 c = col[i];
                    vh.AddVert(pos[i] - n, c, new Vector4(uu, 0, 0, 0));
                    vh.AddVert(pos[i] + n, c, new Vector4(uu, 1, 0, 0));
                    if (i > 0) { int k = i * 2; vh.AddTriangle(k - 2, k - 1, k + 1); vh.AddTriangle(k - 2, k + 1, k); }
                }
            }
        }

        /// <summary>A new strip with room for <paramref name="cap"/> samples under an anchored group (see <see cref="Anchor"/>).</summary>
        public static Strip NewStrip(RectTransform parent, Material mat, int cap)
        {
            var go = new GameObject("strip", typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero; rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(1080, 2400);   // the play area, so nothing culls it; vertices are play px from its corner
            var st = go.AddComponent<Strip>();
            st.raycastTarget = false; st.material = mat;
            st.pos = new Vector2[cap]; st.wid = new float[cap]; st.col = new Color[cap]; st.count = 0;
            return st;
        }

        /// <summary>A soft band across the height: full in the middle half, smooth falloff to clear at both edges.</summary>
        static Texture2D ProfileTex()
        {
            if (profileTex != null) return profileTex;
            const int H = 64;
            profileTex = new Texture2D(4, H, TextureFormat.RGBA32, false) { name = "siphon_profile", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[4 * H];
            for (int y = 0; y < H; y++)
            {
                float v = Mathf.Abs((y + 0.5f) / H * 2 - 1);
                byte a = (byte)Mathf.RoundToInt(255 * Mathf.SmoothStep(1, 0, Mathf.Clamp01((v - 0.5f) / 0.5f)));
                for (int x = 0; x < 4; x++) px[y * 4 + x] = new Color32(255, 255, 255, a);
            }
            profileTex.SetPixels32(px); profileTex.Apply(false, true);
            return profileTex;
        }

        // ------------------------------------------------------------------ painted plate

        /// <summary>
        /// The painted plate as a grid mesh whose vertex alpha is 1 inside <c>full</c> of the half width and fades smoothly
        /// to 0 at the edge of the circle, so the plate never shows a rectangle edge.
        /// </summary>
        public sealed class PlateGfx : MaskableGraphic
        {
            const int N = 24;
            [System.NonSerialized] public Sprite sp; [System.NonSerialized] public float full = 0.5f;
            public override Texture mainTexture => sp != null ? sp.texture : s_WhiteTexture;

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (sp == null) return;
                var o = UnityEngine.Sprites.DataUtility.GetOuterUV(sp); Vector2 lo = new Vector2(o.x, o.y), hi = new Vector2(o.z, o.w);
                var r = rectTransform.rect; var tint = color;
                float radius = Mathf.Max(1, Mathf.Min(r.width, r.height) * 0.5f), f0 = Mathf.Clamp(full, 0, 0.95f);
                for (int y = 0; y <= N; y++)
                    for (int x = 0; x <= N; x++)
                    {
                        float fx = (float)x / N, fy = (float)y / N;
                        var pos = new Vector2(Mathf.Lerp(r.xMin, r.xMax, fx), Mathf.Lerp(r.yMin, r.yMax, fy));
                        var uv = new Vector2(Mathf.Lerp(lo.x, hi.x, fx), Mathf.Lerp(lo.y, hi.y, fy));
                        float d = pos.magnitude / radius;
                        var c = tint; c.a *= 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((d - f0) / (1 - f0)));
                        vh.AddVert(pos, c, new Vector4(uv.x, uv.y, 0, 0));
                    }
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        int i = y * (N + 1) + x;
                        vh.AddTriangle(i, i + N + 1, i + N + 2); vh.AddTriangle(i, i + N + 2, i + 1);
                    }
            }
        }

        /// <summary>A feathered plate under <paramref name="parent"/>, centred at its origin, <paramref name="width"/> px wide.</summary>
        public static PlateGfx NewPlate(RectTransform parent, Sprite sp, float width, float full, Material mat)
        {
            var go = new GameObject("plate", typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = Vector2.zero;
            float h = width * sp.rect.height / Mathf.Max(1, sp.rect.width);
            rt.sizeDelta = new Vector2(width, h);
            var pl = go.AddComponent<PlateGfx>();
            pl.raycastTarget = false; pl.material = mat; pl.sp = sp; pl.full = full; pl.color = new Color(1, 1, 1, 0);
            return pl;
        }

        // ------------------------------------------------------------------ small helpers

        /// <summary>Makes a group's children use play px: anchored at the layer's bottom left.</summary>
        public static void Anchor(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero; rt.anchoredPosition = Vector2.zero;
        }

        /// <summary>A child image in play px under an anchored group.</summary>
        public static Image Part(RectTransform parent, Sprite sp, Vector2 pos, Vector2 size, Color col, Material mat)
        {
            var go = new GameObject("part", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.sprite = sp; img.color = col; img.material = mat; img.raycastTarget = false;
            return img;
        }

        /// <summary>Point on a quadratic curve a, b (control), c.</summary>
        public static Vector2 Bez(Vector2 a, Vector2 b, Vector2 c, float u) { float v = 1 - u; return v * v * a + 2 * v * u * b + u * u * c; }
        /// <summary>Direction of the same curve at u.</summary>
        public static Vector2 BezD(Vector2 a, Vector2 b, Vector2 c, float u) => 2 * (1 - u) * (b - a) + 2 * u * (c - b);
        /// <summary>Degrees of a direction, 0 = right.</summary>
        public static float Angle(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
    }
}
