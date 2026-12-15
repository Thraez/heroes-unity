using System.Collections.Generic;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Shapes for Undertow (healx) that the effect kit does not have, made in code once and cached: a glassy teardrop
    /// (solid body and a separate rim), a wave body seen from the side (front on the right), the foam line along its crest
    /// and face, and the foam on the inner edge of the kit's slash crescent. White RGB with the shape in alpha, like FxTex,
    /// so they take any tint and the kit's materials. The wave shapes take their lean, edge fade and foam widths from the
    /// caller (canvas sizes turned into shares of the sprite) and are cached per set of values. Also cuts the wave out of the bottom of a hero's painted -fx plate,
    /// for heroes that have one, with its cut edges feathered so it never shows as a rectangle.
    /// </summary>
    static class HealXSig
    {
        static Sprite drop, dropBody, dropRim, crescentFoam;
        static readonly Dictionary<Sprite, Sprite> plateWaves = new Dictionary<Sprite, Sprite>();
        static readonly Dictionary<string, Sprite> waves = new Dictionary<string, Sprite>();
        const int WaveW = 512, WaveH = 256;   // fine enough that a 900 x 700 wave shows no stair steps on its crest

        /// <summary>
        /// The painted breaking wave (Resources/VFX/tide-wave, crest on the right) with its edges faded: the tail (left)
        /// over <paramref name="tail"/> of its width, the crest (right) over <paramref name="lead"/>, top and bottom over
        /// <paramref name="edge"/> of its height, so the blade ends soft. Null when the file is missing. Cached per set of values.
        /// </summary>
        public static Sprite Blade(float tail, float lead, float edge)
        {
            string key = "blade" + tail.ToString("F3") + "_" + lead.ToString("F3") + "_" + edge.ToString("F3");
            if (waves.TryGetValue(key, out var s)) return s;
            var src = Heroes.VFX.FxArt.Get("tide-wave");
            if (src != null)
            {
                var soft = Feather(src.texture, src.textureRect, edge, lead, tail, edge);
                if (soft != null)
                {
                    s = Sprite.Create(soft, new Rect(0, 0, soft.width, soft.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                    s.name = "healx_blade"; s.hideFlags = HideFlags.DontSave;
                }
                else s = src;
            }
            waves[key] = s;
            return s;
        }

        /// <summary>A teardrop, tip at the top: a bright rim, a softer inside and a small highlight.</summary>
        public static Sprite Drop => drop != null ? drop : drop = Make("healx_drop", 128, 128, DropAlpha);
        /// <summary>The same teardrop filled solid (alpha blended under the rim, so it reads on bright art too).</summary>
        public static Sprite DropBody => dropBody != null ? dropBody : dropBody = Make("healx_drop_body", 128, 128, DropBodyAlpha);
        /// <summary>Only the teardrop's thin rim (about 3 canvas px on a 130 to 150 px drop sprite) and highlight, to lay over <see cref="DropBody"/>.</summary>
        public static Sprite DropRim => dropRim != null ? dropRim : dropRim = Make("healx_drop_rim", 128, 128, DropRimAlpha);
        /// <summary>The inner 30% of the kit's Slash crescent (the concave edge), same 256 x 64 frame, for the foam line.</summary>
        public static Sprite CrescentFoam => crescentFoam != null ? crescentFoam : crescentFoam = Make("healx_crescent_foam", 256, 64, CrescentFoamAlpha);
        /// <summary>The water body of a wave moving right with the default lean and edge fade (see <see cref="WaveBodyShaped"/>).</summary>
        public static Sprite WaveBody => WaveBodyShaped(0.4f, 0.067f);
        /// <summary>The continuous foam strip along the default wave's top (see <see cref="WaveFoamShaped"/>).</summary>
        public static Sprite WaveFoam => WaveFoamShaped(0.4f, 0.067f, 0.03f, 0);

        /// <summary>
        /// The water body of a wave moving right: high at the front on the right, thinning to a tail on the left. Its
        /// leading edge is a straight slant, the bottom ahead of the top by <paramref name="slant"/> of the sprite's width,
        /// and fades in over <paramref name="feather"/> of the width, so it never shows as a hard vertical line.
        /// </summary>
        public static Sprite WaveBodyShaped(float slant, float feather)
        {
            string key = "b" + slant.ToString("F3") + "_" + feather.ToString("F3");
            if (waves.TryGetValue(key, out var s) && s != null) return s;
            s = Make("healx_wave", WaveW, WaveH, (u, v, w, h) => BodyAlpha(u, v, w, h, slant, feather));
            waves[key] = s;
            return s;
        }

        /// <summary>
        /// Foam for the same wave (same <paramref name="slant"/> and <paramref name="feather"/>): one continuous strip
        /// <paramref name="top"/> of the height thick along the top (fading into the soft front), and a strip
        /// <paramref name="face"/> of the width wide along the slanted leading edge. Either can be 0.
        /// </summary>
        public static Sprite WaveFoamShaped(float slant, float feather, float top, float face)
        {
            string key = "f" + slant.ToString("F3") + "_" + feather.ToString("F3") + "_" + top.ToString("F3") + "_" + face.ToString("F3");
            if (waves.TryGetValue(key, out var s) && s != null) return s;
            s = Make("healx_foam", WaveW, WaveH, (u, v, w, h) => FoamAlpha(u, v, w, h, slant, feather, top, face));
            waves[key] = s;
            return s;
        }

        /// <summary>
        /// The bottom <paramref name="crop"/> of a painted plate (where Mirel's -fx plate has its breaking wave) as its own
        /// sprite, or null when the plate cannot be cut (no plate, or a tightly packed atlas sprite). The cut is copied
        /// through the GPU (the plate need not be readable) and its alpha feathered: the top <paramref name="top"/> of
        /// its height, the leading (right) <paramref name="lead"/> and trailing (left) <paramref name="trail"/> of its
        /// width and the bottom <paramref name="bottom"/> fade to nothing, so no straight cut edge shows. If the copy
        /// fails the plain cut is used.
        /// </summary>
        public static Sprite PlateWave(Sprite plate, float crop, float top, float lead, float trail, float bottom)
        {
            if (plate == null || plate.texture == null) return null;
            if (plateWaves.TryGetValue(plate, out var s) && s != null) return s;
            try
            {
                var r = plate.textureRect;
                var cut = new Rect(r.x, r.y, r.width, Mathf.Max(1, r.height * Mathf.Clamp01(crop)));
                var soft = Feather(plate.texture, cut, top, lead, trail, bottom);
                s = soft != null
                    ? Sprite.Create(soft, new Rect(0, 0, soft.width, soft.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect)
                    : Sprite.Create(plate.texture, cut, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                s.name = plate.name + "_wave";
            }
            catch (System.Exception) { s = null; }
            plateWaves[plate] = s;
            return s;
        }

        /// <summary>Copies <paramref name="cut"/> of <paramref name="src"/> into a new texture and fades its edges in alpha.</summary>
        static Texture2D Feather(Texture src, Rect cut, float top, float lead, float trail, float bottom)
        {
            int w = Mathf.Max(1, Mathf.RoundToInt(cut.width)), h = Mathf.Max(1, Mathf.RoundToInt(cut.height));
            RenderTexture rt = null; var prev = RenderTexture.active;
            try
            {
                rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var scale = new Vector2(cut.width / src.width, cut.height / src.height);
                var offset = new Vector2(cut.x / src.width, cut.y / src.height);
                Graphics.Blit(src, rt, scale, offset);
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { name = src.name + "_wave", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                var px = tex.GetPixels32();
                for (int y = 0; y < h; y++)
                {
                    float v = (y + 0.5f) / h;   // 0 at the plate's bottom, 1 at the cut line
                    float fy = Soft(1 - v, top) * Soft(v, bottom);
                    for (int x = 0; x < w; x++)
                    {
                        float u = (x + 0.5f) / w;
                        float f = fy * Soft(1 - u, lead) * Soft(u, trail);
                        int i = y * w + x; var c = px[i];
                        c.a = (byte)Mathf.RoundToInt(c.a * f);
                        px[i] = c;
                    }
                }
                tex.SetPixels32(px); tex.Apply(false, true);
                return tex;
            }
            catch (System.Exception) { return null; }
            finally
            {
                RenderTexture.active = prev;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
            }
        }

        // 0 at an edge rising smoothly to 1 at 'width' in from it (width 0 = no fade)
        static float Soft(float d, float width) => width <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01(d / width));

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

        // inside distance of the teardrop in -1..1, about 0 at the edge (shared by the body and the rim)
        static float DropDist(float u01, float v01)
        {
            float u = u01 * 2 - 1, v = v01 * 2 - 1;
            const float cy = -0.32f, r = 0.6f, tip = 0.96f;
            float round = r - Mathf.Sqrt(u * u + (v - cy) * (v - cy));
            float cone = -1;
            if (v > cy && v < tip) { float half = r * Mathf.Pow(1 - (v - cy) / (tip - cy), 1.15f); cone = half - Mathf.Abs(u); }
            return Mathf.Max(round, cone);
        }

        static float DropBodyAlpha(float u01, float v01, int w, int h)
        {
            float d = DropDist(u01, v01);
            if (d <= -0.03f) return 0;
            return Mathf.Clamp01((d + 0.03f) / 0.06f) * (0.85f + 0.15f * Mathf.Clamp01(d / 0.3f));
        }

        static float DropRimAlpha(float u01, float v01, int w, int h)
        {
            // the drop's half width is 1 unit = half the sprite, so on a 150 px sprite 0.04 units is 3 px: a thin glassy rim,
            // not a cartoon outline (the old band of 0.11 units read as an 8 px white line)
            float d = DropDist(u01, v01);
            if (d <= -0.015f) return 0;
            float edge = Mathf.Clamp01((d + 0.015f) / 0.03f);
            float rim = 1 - Mathf.Clamp01((d - 0.01f) / 0.025f);
            float u = u01 * 2 - 1, v = v01 * 2 - 1, hx = u + 0.22f, hy = v + 0.12f;
            float hi = Mathf.Clamp01(1 - Mathf.Sqrt(hx * hx + hy * hy) / 0.16f);
            return edge * Mathf.Max(rim, hi);
        }

        // the kit's Slash crescent (FxKit: centre 0,-1.8, radius 2.35, half thickness 0.42(1-u^2)), only its inner 30%
        static float CrescentFoamAlpha(float u01, float v01, int w, int h)
        {
            float u = u01 * 2 - 1, v = v01 * 2 - 1;
            const float cy = -1.8f, mid = 2.35f;
            float rr = Mathf.Sqrt(u * u + (v - cy) * (v - cy)), th = 0.42f * (1 - u * u);
            if (th <= 0.01f) return 0;
            float inner = mid - th, outer = inner + 0.6f * th;              // 30% of the full 2 th thickness
            float a = Mathf.SmoothStep(0, 1, Mathf.Clamp01((rr - inner + 0.03f) / 0.06f)) * Mathf.SmoothStep(1, 0, Mathf.Clamp01((rr - outer + 0.04f) / 0.08f));
            return a;
        }

        // wave profile shared by body and foam: top height at u, and the leading edge's u at height v (a straight slant,
        // bottom ahead). The top's gentle ripple is low so the crest strip on it stays one smooth line.
        static float Top(float u) => 0.4f + 0.46f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.2f, 0.88f, u)) + 0.015f * Mathf.Sin(u * 21f) * (1 - u);
        static float Face(float v, float slant) => 1f - slant * v;
        // 0 outside the leading edge rising smoothly to 1 at 'feather' (share of the width) inside it
        static float Front(float u, float v, float slant, float feather) => Mathf.SmoothStep(0, 1, Mathf.Clamp01((Face(v, slant) - u) / Mathf.Max(0.001f, feather)));

        static float BodyAlpha(float u, float v, int w, int h, float slant, float feather)
        {
            float dTop = (Top(u) - v) * h;   // texels under the top
            if (dTop <= -1.5f) return 0;
            float edge = Mathf.Clamp01((dTop + 1.5f) / 3f) * Front(u, v, slant, feather);
            float tail = Mathf.SmoothStep(0, 1, Mathf.Clamp01(u / 0.12f));
            float depth = 0.8f + 0.2f * (1 - v);                            // a touch denser low down
            return edge * tail * (0.6f + 0.4f * Mathf.Pow(u, 1.3f)) * depth;
        }

        static float FoamAlpha(float u, float v, int w, int h, float slant, float feather, float top, float face)
        {
            float dTop = (Top(u) - v) * h;
            if (dTop < -1.5f) return 0;
            float crest = 0;
            if (top > 0)
            {
                float tb = top * h;   // strip thickness in texels, measured down from the top line
                crest = Mathf.Clamp01((dTop + 0.75f) / 1.5f) * Mathf.Clamp01((tb - dTop + 0.75f) / 1.5f)
                        * Front(u, v, slant, feather) * Mathf.SmoothStep(0, 1, Mathf.Clamp01(u / 0.25f));
            }
            float edge = 0;
            if (face > 0)
            {
                // centred in the soft front, soft on both sides, fading in from the bottom and out under the top line
                float half = face * w * 0.5f, d = (Face(v, slant) - u) * w - feather * w * 0.5f;
                edge = Mathf.SmoothStep(0, 1, Mathf.Clamp01(1 - Mathf.Abs(d) / Mathf.Max(0.5f, half)))
                       * Mathf.SmoothStep(0, 1, Mathf.Clamp01(v / 0.1f)) * Mathf.Clamp01((dTop + 1.5f) / 6f);
            }
            return Mathf.Max(crest, edge);
        }
    }
}
