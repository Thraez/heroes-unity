using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// A tiny CPU painter for code-built boss parts. Shapes are signed distance functions in units where the canvas
    /// height spans -1..1 (x scaled the same, so circles stay round); negative is inside. <see cref="Fill"/> composites
    /// a shape over what is there, calling a shade function with the point, the distance and the outward normal, so parts
    /// can get bevel light, rim light and noise texture. Paint once at build time, then animate the sprites.
    /// </summary>
    public sealed class BossPaint
    {
        public readonly int W, H;
        readonly Color[] px;
        public float Aspect => (float)W / H;

        public BossPaint(int w, int h) { W = w; H = h; px = new Color[w * h]; }

        public delegate float Sdf(Vector2 p);
        public delegate Color Shade(Vector2 p, float d, Vector2 n);

        /// <summary>Paints a shape over the canvas. <paramref name="soft"/> is the edge width in units.</summary>
        public void Fill(Sdf sdf, Shade shade, float soft = 0.008f, float opacity = 1f)
        {
            float e = 1.5f / H;   // gradient step: about one pixel
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var p = new Vector2((x + 0.5f - W * 0.5f) / (H * 0.5f), (y + 0.5f - H * 0.5f) / (H * 0.5f));
                    float d = sdf(p);
                    if (d > soft) continue;
                    float a = Mathf.Clamp01(0.5f - d / (2 * soft)) * opacity;
                    if (a <= 0) continue;
                    var n = new Vector2(sdf(p + new Vector2(e, 0)) - sdf(p - new Vector2(e, 0)), sdf(p + new Vector2(0, e)) - sdf(p - new Vector2(0, e)));
                    float m = n.magnitude; n = m > 1e-6f ? n / m : Vector2.up;
                    var c = shade(p, d, n); a *= c.a; c.a = 1;
                    int i = y * W + x; var o = px[i];
                    float oa = o.a, na = a + oa * (1 - a);
                    if (na <= 0) continue;
                    px[i] = new Color((c.r * a + o.r * oa * (1 - a)) / na, (c.g * a + o.g * oa * (1 - a)) / na, (c.b * a + o.b * oa * (1 - a)) / na, na);
                }
        }

        /// <summary>Multiplies the colour already painted inside a shape (shadows, light washes), keeping alpha.</summary>
        public void Tint(Sdf sdf, Func<Vector2, float, Color> mul, float soft = 0.02f)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x; if (px[i].a <= 0) continue;
                    var p = new Vector2((x + 0.5f - W * 0.5f) / (H * 0.5f), (y + 0.5f - H * 0.5f) / (H * 0.5f));
                    float d = sdf(p); if (d > soft) continue;
                    float a = Mathf.Clamp01(0.5f - d / (2 * soft));
                    var m = mul(p, d); var o = px[i];
                    px[i] = new Color(Mathf.Lerp(o.r, o.r * m.r, a * m.a), Mathf.Lerp(o.g, o.g * m.g, a * m.a), Mathf.Lerp(o.b, o.b * m.b, a * m.a), o.a);
                }
        }

        public Sprite ToSprite(string name, Vector2 pivot)
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels(px); tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, W, H), pivot, 100f, 0, SpriteMeshType.FullRect);
            sp.name = name;
            return sp;
        }

        // ------------------------------------------------------------------ shapes

        public static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;
        public static float Ellipse(Vector2 p, Vector2 c, Vector2 r) { var q = (p - c); var k = new Vector2(q.x / r.x, q.y / r.y); float l = k.magnitude; return (l - 1) * Mathf.Min(r.x, r.y); }
        public static float Box(Vector2 p, Vector2 c, Vector2 half, float round = 0, float rotDeg = 0)
        {
            var q = Rot(p - c, -rotDeg); q = new Vector2(Mathf.Abs(q.x), Mathf.Abs(q.y)) - half + Vector2.one * round;
            return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - round;
        }
        /// <summary>A capsule from a to b, radius ra at a and rb at b (tapered limb).</summary>
        public static float Capsule(Vector2 p, Vector2 a, Vector2 b, float ra, float rb)
        {
            var pa = p - a; var ba = b - a; float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - Mathf.Lerp(ra, rb, h);
        }
        /// <summary>Polygon (any simple polygon, points in order).</summary>
        public static float Poly(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]); float s = 1;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                var e = v[j] - v[i]; var w = p - v[i];
                var b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }
        public static float Union(float a, float b) => Mathf.Min(a, b);
        public static float Sub(float a, float b) => Mathf.Max(a, -b);
        public static float Inter(float a, float b) => Mathf.Max(a, b);
        public static float Smooth(float a, float b, float k) { float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k); return Mathf.Lerp(b, a, h) - k * h * (1 - h); }
        public static Vector2 Rot(Vector2 p, float deg) { float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r); return new Vector2(c * p.x - s * p.y, s * p.x + c * p.y); }

        // ------------------------------------------------------------------ texture

        static float Hash(int x, int y, int seed) { unchecked { int h = x * 374761393 + y * 668265263 + seed * 982451653; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
        public static float Noise(Vector2 p, int seed = 0)
        {
            int ix = Mathf.FloorToInt(p.x), iy = Mathf.FloorToInt(p.y); float fx = p.x - ix, fy = p.y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            return Mathf.Lerp(Mathf.Lerp(Hash(ix, iy, seed), Hash(ix + 1, iy, seed), fx), Mathf.Lerp(Hash(ix, iy + 1, seed), Hash(ix + 1, iy + 1, seed), fx), fy);
        }
        public static float Fbm(Vector2 p, int oct = 4, int seed = 0)
        {
            float s = 0, a = 0.5f, t = 0;
            for (int i = 0; i < oct; i++) { s += Noise(p, seed + i * 17) * a; t += a; p *= 2.03f; a *= 0.5f; }
            return s / t;
        }

        /// <summary>
        /// Standard lit look: base colour with texture value <paramref name="tex"/> (0..1), bevel light from the upper
        /// left within <paramref name="bevel"/> units of the edge, and a rim of <paramref name="rim"/> on the lit edge.
        /// </summary>
        public static Color Lit(Color baseCol, float tex, float d, Vector2 n, float bevel = 0.06f, Color? rim = null, float rimW = 0.012f)
        {
            var L = new Vector2(-0.55f, 0.83f);
            float edge = Mathf.Clamp01(1 + d / bevel);           // 1 at the edge, 0 deep inside
            float lit = Vector2.Dot(n, L) * edge;                // outward normal facing the light brightens
            var c = baseCol * (0.72f + 0.5f * tex);
            c = c * (1 + 0.55f * lit) - new Color(0.1f, 0.1f, 0.1f, 0) * edge * Mathf.Max(0, -lit);
            if (rim.HasValue && d > -rimW) { float r = Mathf.Clamp01((d + rimW) / rimW) * Mathf.Clamp01(Vector2.Dot(n, L) * 1.5f + 0.3f); c = Color.Lerp(c, rim.Value, r * 0.85f); }
            c.a = 1;
            return c;
        }
    }
}
