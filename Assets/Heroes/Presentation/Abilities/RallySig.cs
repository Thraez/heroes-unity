using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Shapes for Moss Tender's Rally that the effect kit does not have, drawn in code once and cached: a side-view
    /// watering can (body, shadow side, dark outline, brass trim, a shine stripe), a teardrop and its highlight, a sprout
    /// (curved stem, leaf with a midrib vein). White RGB with the shape in alpha, like FxTex, so they take any tint and the kit's
    /// materials. Also a round-feathered copy of a painted plate, for a hero who has one, so no rectangle edge shows.
    /// </summary>
    static class RallySig
    {
        // the can sprite is 256 x 192 texels; its spout points right and up, the rose (sprinkler head) sits at these texels
        public const int CanW = 256, CanH = 192;
        const float RoseX = 222, RoseY = 128;
        /// <summary>The rose's offset from the can sprite's centre, as a share of the sprite size (x right, y up).</summary>
        public static Vector2 RoseShare => new Vector2((RoseX - CanW * 0.5f) / CanW, (RoseY - CanH * 0.5f) / CanH);

        static Sprite can, canShade, canOutline, canTrim, canShine, drop, dropShine, stem, leaf;
        static readonly Dictionary<Sprite, Sprite> plates = new Dictionary<Sprite, Sprite>();

        public static Sprite Can => can != null ? can : can = Make("rally_can", CanW, CanH, (x, y) => Fill(CanDist(x, y)));
        /// <summary>The shadow side, light from the top left: the right of the barrel, its base, and the underside of the
        /// spout, each with a soft edge into the lit body.</summary>
        public static Sprite CanShade => canShade != null ? canShade : canShade = Make("rally_can_shade", CanW, CanH, ShadeAlpha);
        /// <summary>A dark edge about 4 texels thick, just inside the can's silhouette, so the can reads on any backdrop.</summary>
        public static Sprite CanOutline => canOutline != null ? canOutline : canOutline = Make("rally_can_edge", CanW, CanH, (x, y) => { float d = CanDist(x, y); return Fill(d) * Mathf.Clamp01((d + 4.5f) / 1.2f); });
        /// <summary>The brass parts: the top rim band, the collar where the spout meets the rose, and the rose face with holes.</summary>
        public static Sprite CanTrim => canTrim != null ? canTrim : canTrim = Make("rally_can_trim", CanW, CanH, TrimAlpha);
        /// <summary>A soft upright stripe on the left of the body (light from the top left).</summary>
        public static Sprite CanShine => canShine != null ? canShine : canShine = Make("rally_can_shine", CanW, CanH, ShineAlpha);
        /// <summary>A teardrop, tip at the top, solid.</summary>
        public static Sprite Drop => drop != null ? drop : drop = Make("rally_drop", 64, 64, (x, y) => Fill(DropDist(x / 64f, y / 64f) * 32f));
        /// <summary>The small highlight inside <see cref="Drop"/>, low on its left.</summary>
        public static Sprite DropShine => dropShine != null ? dropShine : dropShine = Make("rally_drop_shine", 64, 64, (x, y) =>
        {
            float u = x / 32f - 1, v = y / 32f - 1, hx = (u + 0.2f) / 0.15f, hy = (v + 0.12f) / 0.24f;
            return Mathf.Clamp01((1 - Mathf.Sqrt(hx * hx + hy * hy)) * 3f);
        });
        /// <summary>A sprout stem, 32 x 128 texels, base at the bottom, a gentle S curve and a taper.</summary>
        public static Sprite Stem => stem != null ? stem : stem = Make("rally_stem", 32, 128, StemAlpha);
        /// <summary>A leaf 128 x 64 texels, base on the left, tip on the right, with a vein down the middle.</summary>
        public static Sprite Leaf => leaf != null ? leaf : leaf = Make("rally_leaf", 128, 64, LeafAlpha);

        /// <summary>A child image of <paramref name="parent"/>, centred, alpha blended.</summary>
        public static Image Part(RectTransform parent, Sprite sp, Vector2 pos, Vector2 size, Color col, Material mat, Vector2? pivot = null)
        {
            var go = new GameObject(sp != null ? sp.name : "part", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.sprite = sp; img.color = col; img.material = mat; img.raycastTarget = false;
            return img;
        }

        // ------------------------------------------------------------------ painted plate, feathered round

        /// <summary>
        /// A copy of <paramref name="plate"/> whose alpha fades from full at <paramref name="inner"/> of the radius to
        /// nothing at the edge, so it shows as a soft round patch and never as a rectangle. Null if the plate cannot be read
        /// (no plate, or the copy fails).
        /// </summary>
        public static Sprite Feathered(Sprite plate, float inner)
        {
            if (plate == null || plate.texture == null) return null;
            if (plates.TryGetValue(plate, out var s)) return s;
            s = null;
            RenderTexture rt = null; var prev = RenderTexture.active;
            try
            {
                var r = plate.textureRect; var src = plate.texture;
                int w = Mathf.Max(1, Mathf.RoundToInt(r.width)), h = Mathf.Max(1, Mathf.RoundToInt(r.height));
                rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(src, rt, new Vector2(r.width / src.width, r.height / src.height), new Vector2(r.x / src.width, r.y / src.height));
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { name = plate.name + "_soft", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                var px = tex.GetPixels32();
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float u = (x + 0.5f) / w * 2 - 1, v = (y + 0.5f) / h * 2 - 1;
                        float f = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(inner, 1f, Mathf.Sqrt(u * u + v * v)));
                        int i = y * w + x; var c = px[i]; c.a = (byte)Mathf.RoundToInt(c.a * f); px[i] = c;
                    }
                tex.SetPixels32(px); tex.Apply(false, true);
                s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                s.name = tex.name;
            }
            catch (System.Exception) { s = null; }
            finally
            {
                RenderTexture.active = prev;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
            }
            plates[plate] = s;
            return s;
        }

        // ------------------------------------------------------------------ shape maths (texel units, x right, y up)

        delegate float AlphaFn(float x, float y);

        static Sprite Make(string name, int w, int h, AlphaFn fn)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(fn(x + 0.5f, y + 0.5f)) * 255));
            tex.SetPixels32(px); tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = name;
            return sp;
        }

        // a signed distance (negative inside) to alpha, with a one texel soft edge
        static float Fill(float d) => Mathf.Clamp01(0.5f - d);

        static float Box(float x, float y, float cx, float cy, float hw, float hh, float r)
        {
            float qx = Mathf.Abs(x - cx) - (hw - r), qy = Mathf.Abs(y - cy) - (hh - r);
            float ox = Mathf.Max(qx, 0), oy = Mathf.Max(qy, 0);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }

        static float Circle(float x, float y, float cx, float cy, float r) { float dx = x - cx, dy = y - cy; return Mathf.Sqrt(dx * dx + dy * dy) - r; }

        // a tube from a to b whose radius runs from ra to rb
        static float Tube(float x, float y, Vector2 a, Vector2 b, float ra, float rb)
        {
            var ab = b - a; var p = new Vector2(x, y) - a;
            float t = Mathf.Clamp01(Vector2.Dot(p, ab) / ab.sqrMagnitude);
            return (p - ab * t).magnitude - Mathf.Lerp(ra, rb, t);
        }

        static readonly Vector2 SpoutA = new Vector2(150, 52), SpoutB = new Vector2(212, 120);

        // body: a barrel a little narrower at the top; handle: an arch over the back; spout: a tapered tube; rose: a disc
        static float CanDist(float x, float y)
        {
            float hw = Mathf.Lerp(56, 48, Mathf.InverseLerp(20, 120, y));
            float body = Box(x, y, 104, 70, hw, 50, 14);
            float ring = Mathf.Abs(Circle(x, y, 96, 118, 40)) - 8;
            float handle = y >= 112 ? ring : Mathf.Max(ring, 112 - y);
            float spout = Tube(x, y, SpoutA, SpoutB, 11, 6.5f);
            float rose = Circle(x, y, RoseX, RoseY, 17);
            return Mathf.Min(Mathf.Min(body, handle), Mathf.Min(spout, rose));
        }

        static float ShadeAlpha(float x, float y)
        {
            float inside = Fill(CanDist(x, y));
            float hw = Mathf.Lerp(56, 48, Mathf.InverseLerp(20, 120, y));
            float body = Fill(Box(x, y, 104, 70, hw, 50, 14));
            float side = body * Mathf.SmoothStep(0, 1, (x - 112) / 34f);
            float baseShade = body * Mathf.Clamp01((44 - y) / 22f) * 0.8f;
            // spout: the half under its axis
            var ab = SpoutB - SpoutA;
            float cross = (ab.x * (y - SpoutA.y) - ab.y * (x - SpoutA.x)) / ab.magnitude;
            float spout = Fill(Tube(x, y, SpoutA, SpoutB, 11, 6.5f)) * Mathf.Clamp01(-cross / 3f) * (1 - body);
            return inside * Mathf.Max(Mathf.Max(side, baseShade), spout);
        }

        static float TrimAlpha(float x, float y)
        {
            float rim = Box(x, y, 104, 114, 50, 6, 3);
            float band = Box(x, y, 104, 46, 56, 4, 2);
            float collar = Tube(x, y, SpoutB - (SpoutB - SpoutA).normalized * 10, SpoutB, 9, 9);
            float rose = Circle(x, y, RoseX, RoseY, 13);
            float a = Fill(Mathf.Min(Mathf.Min(rim, band), Mathf.Min(collar, rose)));
            // holes in the rose face: a ring of six and one in the middle
            for (int i = 0; i < 7; i++)
            {
                float ang = i * Mathf.PI / 3, rr = i == 6 ? 0 : 7;
                float hole = Circle(x, y, RoseX + Mathf.Cos(ang) * rr, RoseY + Mathf.Sin(ang) * rr, 2.2f);
                a *= Mathf.Clamp01(hole + 0.5f) * 0.7f + 0.3f;
            }
            return a;
        }

        static float ShineAlpha(float x, float y)
        {
            float d = Box(x, y, 70, 74, 8, 36, 8);
            return Mathf.Clamp01(-d / 6f) * 0.9f;
        }

        // teardrop in 0..1 coordinates of a square: the inside distance as a share of half the size, negative outside
        static float DropDist(float u01, float v01)
        {
            float u = u01 * 2 - 1, v = v01 * 2 - 1;
            const float cy = -0.3f, r = 0.62f, tip = 0.96f;
            float round = r - Mathf.Sqrt(u * u + (v - cy) * (v - cy));
            float cone = -1;
            if (v > cy && v < tip) { float half = r * Mathf.Pow(1 - (v - cy) / (tip - cy), 1.15f); cone = half - Mathf.Abs(u); }
            return -Mathf.Max(round, cone);
        }

        static float StemAlpha(float x, float y)
        {
            float v = y / 128f;
            float cx = 16 + 4.5f * Mathf.Sin(v * Mathf.PI * 1.3f);
            float half = Mathf.Lerp(6.5f, 3.5f, v);
            float d = Mathf.Abs(x - cx) - half;
            float top = Mathf.Clamp01((124 - y) / 3f);
            return Fill(d) * top;
        }

        static float LeafAlpha(float x, float y)
        {
            float u = (x - 4) / 120f;
            if (u <= 0 || u >= 1) return 0;
            float half = 27f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.8f)), 0.85f);
            float mid = 32 + 3f * Mathf.Sin(u * Mathf.PI);   // the leaf bends up a little
            float d = Mathf.Abs(y - mid) - half;
            float a = Fill(d);
            // midrib: a slight alpha dip along the middle, from the base to near the tip, that reads as a vein
            if (u > 0.06f && u < 0.86f) a *= Mathf.Lerp(0.62f, 1f, Mathf.Clamp01((Mathf.Abs(y - mid) - 1f) / 1.5f));
            return a;
        }
    }
}
