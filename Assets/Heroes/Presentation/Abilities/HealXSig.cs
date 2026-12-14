using System.Collections.Generic;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Shapes for Undertow (healx) that the effect kit does not have, made in code once and cached: a glassy teardrop, a
    /// wave body seen from the side (front on the right) and the foam line along its crest and face. White RGB with the
    /// shape in alpha, like FxTex, so they take any tint and the kit's materials. Also cuts the wave out of the bottom of
    /// a hero's painted -fx plate, for heroes that have one.
    /// </summary>
    static class HealXSig
    {
        static Sprite drop, body, foam;
        static readonly Dictionary<Sprite, Sprite> plateWaves = new Dictionary<Sprite, Sprite>();

        /// <summary>A teardrop, tip at the top: a bright rim, a softer inside and a small highlight.</summary>
        public static Sprite Drop => drop != null ? drop : drop = Make("healx_drop", 128, 128, DropAlpha);
        /// <summary>The water body of a wave moving right: tall curling front on the right, thinning to a tail on the left.</summary>
        public static Sprite WaveBody => body != null ? body : body = Make("healx_wave", 256, 128, BodyAlpha);
        /// <summary>The foam line along the same wave's top and front face.</summary>
        public static Sprite WaveFoam => foam != null ? foam : foam = Make("healx_foam", 256, 128, FoamAlpha);

        /// <summary>
        /// The bottom <paramref name="crop"/> of a painted plate (where Mirel's -fx plate has its breaking wave) as its own
        /// sprite, or null when the plate cannot be cut (no plate, or a tightly packed atlas sprite).
        /// </summary>
        public static Sprite PlateWave(Sprite plate, float crop)
        {
            if (plate == null || plate.texture == null) return null;
            if (plateWaves.TryGetValue(plate, out var s) && s != null) return s;
            try
            {
                var r = plate.textureRect;
                var cut = new Rect(r.x, r.y, r.width, Mathf.Max(1, r.height * Mathf.Clamp01(crop)));
                s = Sprite.Create(plate.texture, cut, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                s.name = plate.name + "_wave";
            }
            catch (System.Exception) { s = null; }
            plateWaves[plate] = s;
            return s;
        }

        delegate float AlphaFn(float u, float v, int w, int h);

        static Sprite Make(string name, int w, int h, AlphaFn fn)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(fn(u, v, w, h)) * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = name;
            return sp;
        }

        // teardrop in -1..1: a round body low down and a cone to the tip at the top
        static float DropAlpha(float u01, float v01, int w, int h)
        {
            float u = u01 * 2 - 1, v = v01 * 2 - 1;
            const float cy = -0.32f, r = 0.6f, tip = 0.96f;
            float round = r - Mathf.Sqrt(u * u + (v - cy) * (v - cy));
            float cone = -1;
            if (v > cy && v < tip) { float half = r * Mathf.Pow(1 - (v - cy) / (tip - cy), 1.15f); cone = half - Mathf.Abs(u); }
            float d = Mathf.Max(round, cone);                       // inside distance, about 0 at the edge
            if (d <= -0.03f) return 0;
            float edge = Mathf.Clamp01((d + 0.03f) / 0.06f);
            float rim = 0.42f + 0.58f * (1 - Mathf.Clamp01(d / 0.16f)); // bright rim, softer glassy inside
            float hx = u + 0.22f, hy = v + 0.12f;
            float hi = Mathf.Clamp01(1 - Mathf.Sqrt(hx * hx + hy * hy) / 0.14f);
            return edge * Mathf.Max(rim, hi);
        }

        // wave profile shared by body and foam: top height at u, and the front face x at v (front on the right)
        static float Top(float u) => 0.4f + 0.46f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.2f, 0.88f, u)) + 0.035f * Mathf.Sin(u * 21f) * (1 - u);
        static float Face(float v) => 1f - 0.13f * Mathf.Pow(Mathf.Clamp01(v / 0.86f), 2f);

        static float BodyAlpha(float u, float v, int w, int h)
        {
            float dTop = (Top(u) - v) * h, dFace = (Face(v) - u) * w;   // texels inside
            float d = Mathf.Min(dTop, dFace);
            if (d <= -1.5f) return 0;
            float edge = Mathf.Clamp01((d + 1.5f) / 3f);
            float tail = Mathf.SmoothStep(0, 1, Mathf.Clamp01(u / 0.12f));
            float depth = 0.55f + 0.45f * (1 - v);                          // a touch denser low down
            return edge * tail * (0.3f + 0.7f * Mathf.Pow(u, 1.3f)) * depth;
        }

        static float FoamAlpha(float u, float v, int w, int h)
        {
            float dTop = (Top(u) - v) * h, dFace = (Face(v) - u) * w;
            if (dTop < -2 || dFace < -2) return 0;
            float top = Band(dTop, 5f), face = Band(dFace, 6f) * Mathf.SmoothStep(0, 1, v / 0.5f);
            float ragged = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(u * 97f) * Mathf.Sin(u * 41f + v * 13f));
            float tail = Mathf.SmoothStep(0, 1, Mathf.Clamp01(u / 0.25f));
            return Mathf.Max(top, face) * ragged * tail;
        }

        // 1 inside a band of 'width' texels just under an edge, soft both sides
        static float Band(float d, float width) => d < 0 ? Mathf.Clamp01(1 + d / 2f) : Mathf.Clamp01(1 - (d - width) / 3f);
    }
}
