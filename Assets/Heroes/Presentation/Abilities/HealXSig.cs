using System.Collections.Generic;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Shapes for Undertow (healx) that the effect kit does not have, made in code once and cached: a glassy teardrop
    /// (solid body and a separate rim), a wave body seen from the side (front on the right), the foam line along its crest
    /// and face, and the foam on the inner edge of the kit's slash crescent. White RGB with the shape in alpha, like FxTex,
    /// so they take any tint and the kit's materials. Also cuts the wave out of the bottom of a hero's painted -fx plate,
    /// for heroes that have one, with its cut edges feathered so it never shows as a rectangle.
    /// </summary>
    static class HealXSig
    {
        static Sprite drop, dropBody, dropRim, body, foam, crescentFoam;
        static readonly Dictionary<Sprite, Sprite> plateWaves = new Dictionary<Sprite, Sprite>();

        /// <summary>A teardrop, tip at the top: a bright rim, a softer inside and a small highlight.</summary>
        public static Sprite Drop => drop != null ? drop : drop = Make("healx_drop", 128, 128, DropAlpha);
        /// <summary>The same teardrop filled solid (alpha blended under the rim, so it reads on bright art too).</summary>
        public static Sprite DropBody => dropBody != null ? dropBody : dropBody = Make("healx_drop_body", 128, 128, DropBodyAlpha);
        /// <summary>Only the teardrop's rim and highlight, to lay over <see cref="DropBody"/>.</summary>
        public static Sprite DropRim => dropRim != null ? dropRim : dropRim = Make("healx_drop_rim", 128, 128, DropRimAlpha);
        /// <summary>The inner 30% of the kit's Slash crescent (the concave edge), same 256 x 64 frame, for the foam line.</summary>
        public static Sprite CrescentFoam => crescentFoam != null ? crescentFoam : crescentFoam = Make("healx_crescent_foam", 256, 64, CrescentFoamAlpha);
        /// <summary>The water body of a wave moving right: tall curling front on the right, thinning to a tail on the left.</summary>
        public static Sprite WaveBody => body != null ? body : body = Make("healx_wave", 256, 128, BodyAlpha);
        /// <summary>The foam line along the same wave's top and front face.</summary>
        public static Sprite WaveFoam => foam != null ? foam : foam = Make("healx_foam", 256, 128, FoamAlpha);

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
            float d = DropDist(u01, v01);
            if (d <= -0.03f) return 0;
            float edge = Mathf.Clamp01((d + 0.03f) / 0.06f);
            float rim = 1 - Mathf.Clamp01((d - 0.05f) / 0.06f);          // a band about 8% of the drop wide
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
            float depth = 0.8f + 0.2f * (1 - v);                            // a touch denser low down
            return edge * tail * (0.6f + 0.4f * Mathf.Pow(u, 1.3f)) * depth;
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
