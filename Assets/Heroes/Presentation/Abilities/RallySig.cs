using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Fallback shapes for Moss Tender's Rally, for a build without the painted drops and leaves: a teardrop, its highlight and
    /// a leaf. White RGB with the shape in alpha, like FxTex, so they take any tint. Also a round-feathered copy of a painted
    /// plate, for a hero who has one, so no rectangle edge shows.
    /// </summary>
    static class RallySig
    {
        static Sprite drop, dropShine, leaf;
        static readonly Dictionary<Sprite, Sprite> plates = new Dictionary<Sprite, Sprite>();

        /// <summary>A teardrop, tip at the top, solid.</summary>
        public static Sprite Drop => drop != null ? drop : drop = Make("rally_drop", 64, 64, (x, y) => Fill(DropDist(x / 64f, y / 64f) * 32f));
        /// <summary>The small highlight inside <see cref="Drop"/>, low on its left.</summary>
        public static Sprite DropShine => dropShine != null ? dropShine : dropShine = Make("rally_drop_shine", 64, 64, (x, y) =>
        {
            float u = x / 32f - 1, v = y / 32f - 1, hx = (u + 0.2f) / 0.15f, hy = (v + 0.12f) / 0.24f;
            return Mathf.Clamp01((1 - Mathf.Sqrt(hx * hx + hy * hy)) * 3f);
        });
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

        // body: a barrel a little narrower at the top; handle: an arch over the back; spout: a tapered tube; rose: a disc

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
