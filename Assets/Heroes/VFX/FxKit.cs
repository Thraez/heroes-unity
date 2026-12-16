using System.Collections.Generic;
using UnityEngine;

namespace Heroes.VFX
{
    /// <summary>
    /// The effect clock. Hit-stop and slow-motion live here, never in Time.timeScale: the rules step on Time.deltaTime
    /// and must not notice effects. <see cref="Dt"/> stops during hit-stop; <see cref="RealDt"/> never stops.
    /// </summary>
    public static class FxClock
    {
        public static float Dt { get; private set; }
        public static float RealDt { get; private set; }
        public static float T { get; private set; }
        public static float RealT { get; private set; }
        /// <summary>Slow-motion multiplier (1 = normal). Cutscenes set it for a few frames.</summary>
        public static float Slow = 1f;
        static float stopLeft;
        public static bool Stopped => stopLeft > 0;
        /// <summary>Lets a presentation event tell whether its own impact requested a stop.</summary>
        public static uint StopRequest { get; private set; }
        /// <summary>Seconds of hit-stop still to run (0 when the clock runs).</summary>
        public static float StopLeft => stopLeft > 0 ? stopLeft : 0;

        public static void Tick(float realDt)
        {
            RealDt = realDt; RealT += realDt;
            if (stopLeft > 0) { stopLeft -= realDt; Dt = 0; }
            else Dt = realDt * Slow;
            T += Dt;
        }

        /// <summary>Hit-stop: holds the effect clock. Never stacks; extends to the longer of the two.</summary>
        public static void HitStop(float seconds)
        {
            if (seconds <= 0) return;
            StopRequest++;
            if (seconds > stopLeft) stopLeft = seconds;
        }
        public static void Reset() { stopLeft = 0; Slow = 1; }
    }

    public static class Ease
    {
        public static float OutCubic(float t) { t = Mathf.Clamp01(t); float u = 1 - t; return 1 - u * u * u; }
        public static float InCubic(float t) { t = Mathf.Clamp01(t); return t * t * t; }
        public static float InQuad(float t) { t = Mathf.Clamp01(t); return t * t; }
        public static float OutQuad(float t) { t = Mathf.Clamp01(t); return 1 - (1 - t) * (1 - t); }
        public static float OutExpo(float t) { t = Mathf.Clamp01(t); return t >= 1 ? 1 : 1 - Mathf.Pow(2, -10 * t); }
        public static float InOutSine(float t) { t = Mathf.Clamp01(t); return -(Mathf.Cos(Mathf.PI * t) - 1) / 2; }
        public static float OutBack(float t, float s = 1.70158f) { t = Mathf.Clamp01(t) - 1; return t * t * ((s + 1) * t + s) + 1; }
        /// <summary>0 to 1 to 0 over t, peaking at <paramref name="peak"/>.</summary>
        public static float Bump(float t, float peak = 0.3f) { t = Mathf.Clamp01(t); return t < peak ? t / peak : 1 - (t - peak) / (1 - peak); }
        /// <summary>Fraction of a window [a, b] that t has passed, clamped.</summary>
        public static float Win(float t, float a, float b) => b <= a ? (t >= b ? 1 : 0) : Mathf.Clamp01((t - a) / (b - a));
    }

    /// <summary>Procedural textures for effects, made once at start. White RGB, the shape in alpha.</summary>
    public enum FxShape { Dot, Glow, Ring, RingThin, Streak, Shard, Smoke, Spark, Star, Moth, Square, Leaf, Flake, Wedge, Slash, Gem, Hex, HexRing, Chevron }

    public static class FxTex
    {
        static readonly Dictionary<FxShape, Sprite> sprites = new Dictionary<FxShape, Sprite>();

        public static Sprite Get(FxShape s)
        {
            if (sprites.TryGetValue(s, out var sp) && sp != null) return sp;
            var tex = Make(s);
            sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = "fx_" + s;
            sprites[s] = sp;
            return sp;
        }

        public static Texture2D Tex(FxShape s) => Get(s).texture;

        static Texture2D Make(FxShape s)
        {
            int w = 128, h = 128;
            if (s == FxShape.Streak || s == FxShape.Spark || s == FxShape.Slash) { w = 256; h = 64; }
            if (s == FxShape.Wedge) { w = 256; h = 32; }
            if (s == FxShape.Glow || s == FxShape.Ring) { w = h = 256; }
            if (s == FxShape.RingThin) { w = h = 512; }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "fx_" + s, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            var rng = new System.Random(1234 + (int)s);
            float[] noise = null;
            if (s == FxShape.Smoke) noise = ValueNoise(w, h, rng);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w * 2 - 1, v = (y + 0.5f) / h * 2 - 1; // -1..1
                    float a = Alpha(s, u, v, x, y, w, noise);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return tex;
        }

        static float Alpha(FxShape s, float u, float v, int x, int y, int w, float[] noise)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            switch (s)
            {
                case FxShape.Dot: return Mathf.SmoothStep(1, 0, Mathf.Clamp01((r - 0.55f) / 0.45f));
                case FxShape.Glow: { float g = Mathf.Clamp01(1 - r); return g * g * g; }
                case FxShape.Ring: return Band(r, 0.82f, 0.1f);
                case FxShape.RingThin: return Band(r, 0.94f, 0.008f, 0.016f);   // a line, so a 500 px ring stays about 12 px wide
                case FxShape.Streak:
                    {   // tapered wedge, fat at the left (root), point at the right (tip)
                        float t = (u + 1) / 2, half = 0.9f * (1 - t) * Mathf.SmoothStep(0, 1, t * 8);
                        return Mathf.SmoothStep(1, 0, Mathf.Clamp01((Mathf.Abs(v) - half + 0.08f) / 0.16f));
                    }
                case FxShape.Wedge:
                    {   // brush stroke: root at left, sharp tip, slightly ragged
                        float t = (u + 1) / 2, half = (1 - t) * 0.95f;
                        return Mathf.Abs(v) < half ? Mathf.Clamp01((half - Mathf.Abs(v)) * 6) : 0;
                    }
                case FxShape.Spark:
                    {   // bright elongated diamond
                        float d = Mathf.Abs(u) + Mathf.Abs(v) * 3.2f; return Mathf.Pow(Mathf.Clamp01(1 - d), 1.4f);
                    }
                case FxShape.Slash:
                    {   // crescent smear: a thick arc that thins to points
                        float cy = -1.8f, rr = Mathf.Sqrt(u * u + (v - cy) * (v - cy)), mid = 2.35f, th = 0.42f * (1 - u * u);
                        return Mathf.SmoothStep(1, 0, Mathf.Clamp01((Mathf.Abs(rr - mid) - th + 0.06f) / 0.12f));
                    }
                case FxShape.Shard:
                    {   // irregular triangle chip
                        float a = 0; Vector2 p = new Vector2(u, v);
                        if (Inside(p, new Vector2(-0.8f, -0.7f), new Vector2(0.9f, -0.35f), new Vector2(-0.1f, 0.95f))) a = 1;
                        return a;
                    }
                case FxShape.Smoke: { float n = noise[y * w + x]; float f = Mathf.Clamp01(1 - r); return f * f * (0.45f + 0.55f * n); }
                case FxShape.Star:
                    {   // four-point flare plus a soft core
                        float core = Mathf.Pow(Mathf.Clamp01(1 - r * 2.2f), 2);
                        float rays = Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(u) * 12) * Mathf.Clamp01(1 - Mathf.Abs(v)), 2) + Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(v) * 12) * Mathf.Clamp01(1 - Mathf.Abs(u)), 2);
                        return Mathf.Clamp01(core + rays);
                    }
                case FxShape.Moth:
                    {   // two swept wing triangles
                        var p = new Vector2(Mathf.Abs(u), v);
                        bool wing = Inside(p, new Vector2(0.05f, -0.1f), new Vector2(0.95f, 0.55f), new Vector2(0.75f, -0.75f));
                        bool body = Mathf.Abs(u) < 0.08f && Mathf.Abs(v) < 0.6f;
                        return wing || body ? 1 : 0;
                    }
                case FxShape.Square: return Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) < 0.9f ? 1 : 0;
                case FxShape.Leaf:
                    {   // pointed oval
                        float vv = v / 0.95f, half = 0.5f * (1 - vv * vv);
                        return Mathf.SmoothStep(1, 0, Mathf.Clamp01((Mathf.Abs(u) - half + 0.05f) / 0.1f));
                    }
                case FxShape.Flake:
                    {   // six-armed ice flake
                        float ang = Mathf.Atan2(v, u), k = Mathf.Abs(Mathf.Cos(3 * ang));
                        float arm = Mathf.Clamp01(1 - Mathf.Abs(Mathf.Sin(3 * ang)) * r * 7);
                        return r < 0.95f ? Mathf.Max(arm * (1 - r), Mathf.Clamp01(1 - r * 5)) * (0.6f + 0.4f * k) * 1.4f : 0;
                    }
                case FxShape.Gem:
                    {   // faceted rounded gem body with a lit top facet (used as a base, tinted per colour)
                        float d = Mathf.Max(Mathf.Abs(u) * 0.92f + Mathf.Abs(v) * 0.38f, Mathf.Abs(v) * 0.92f + Mathf.Abs(u) * 0.38f);
                        return Mathf.SmoothStep(1, 0, Mathf.Clamp01((d - 0.86f) / 0.06f));
                    }
                case FxShape.Hex:
                    {   // filled hexagon, point up (shield-blocked numbers)
                        float d = HexDist(u, v);
                        return Mathf.SmoothStep(1, 0, Mathf.Clamp01((d - 0.8f) / 0.05f));
                    }
                case FxShape.HexRing:
                    {   // hexagon outline, point up, the same size as Hex
                        float d = HexDist(u, v);
                        return Band(d, 0.76f, 0.05f, 0.03f);
                    }
                case FxShape.Chevron:
                    {   // filled triangle pointing down (the mark beside damage taken)
                        return Inside(new Vector2(u, v), new Vector2(-0.9f, 0.62f), new Vector2(0.9f, 0.62f), new Vector2(0f, -0.88f)) ? 1 : 0;
                    }
            }
            return 0;
        }

        // distance to a point-up hexagon's sides (flat sides left and right), 1 = the apothem of the unit square
        static float HexDist(float u, float v) => Mathf.Max(Mathf.Abs(u), Mathf.Max(Mathf.Abs(0.5f * u + 0.866f * v), Mathf.Abs(0.5f * u - 0.866f * v)));

        static float Band(float r, float mid, float half, float soft = 0.05f) => Mathf.SmoothStep(1, 0, Mathf.Clamp01((Mathf.Abs(r - mid) - half) / soft));

        static bool Inside(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(p, a, b), d2 = Cross(p, b, c), d3 = Cross(p, c, a);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }
        static float Cross(Vector2 p, Vector2 a, Vector2 b) => (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);

        static float[] ValueNoise(int w, int h, System.Random rng)
        {
            int g = 8; var grid = new float[(g + 1) * (g + 1)];
            for (int i = 0; i < grid.Length; i++) grid[i] = (float)rng.NextDouble();
            var o = new float[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float gx = (float)x / w * g, gy = (float)y / h * g; int ix = (int)gx, iy = (int)gy; float fx = gx - ix, fy = gy - iy;
                    fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
                    float a = grid[iy * (g + 1) + ix], b = grid[iy * (g + 1) + ix + 1], c = grid[(iy + 1) * (g + 1) + ix], d = grid[(iy + 1) * (g + 1) + ix + 1];
                    o[y * w + x] = Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
                }
            return o;
        }
    }

    /// <summary>Shared materials for the Heroes/Fx shader, cached by blend, silhouette and intensity.</summary>
    public static class FxMat
    {
        static Shader shader;
        static readonly Dictionary<int, Material> cache = new Dictionary<int, Material>();

        public static Shader Shader
        {
            get
            {
                if (shader != null) return shader;
                var assets = Resources.Load<FxAssets>("HeroesFxAssets");
                if (assets != null && assets.fxShader != null) shader = assets.fxShader;
                if (shader == null) shader = Shader.Find("Heroes/Fx");
                if (shader == null) Debug.LogError("[HeroesFx] shader Heroes/Fx missing");
                return shader;
            }
        }

        /// <summary>Additive glow material. Intensity above 1 blooms.</summary>
        public static Material Add(float intensity = 1f) => Get(true, false, intensity);
        /// <summary>Normal alpha blend, optional HDR boost.</summary>
        public static Material Alpha(float intensity = 1f) => Get(false, false, intensity);
        /// <summary>Flat colour through the texture alpha (impact-frame silhouettes).</summary>
        public static Material Silhouette(float intensity = 1f, bool additive = false) => Get(additive, true, intensity);

        static Material Get(bool add, bool sil, float intensity)
        {
            int q = Mathf.RoundToInt(intensity * 4);
            int key = (add ? 1 : 0) | (sil ? 2 : 0) | (q << 2);
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Shader) { name = "fx_" + (add ? "add" : "alpha") + (sil ? "_sil" : "") + "_" + (q / 4f) };
            m.SetFloat("_Intensity", q / 4f);
            m.SetFloat("_Silhouette", sil ? 1 : 0);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", add ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            cache[key] = m;
            return m;
        }
    }
}
