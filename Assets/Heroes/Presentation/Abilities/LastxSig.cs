using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The pieces of Ione's Night Cut payoff (Lastx.cs): the dusk that falls over the screen, the long silver crescents
    /// drawn across the boss before the hit, and the violet light that opens out of them at the hit. Every shape is drawn
    /// once in code here (no asset), all alpha blended in its own colour so nothing clips to white; only the glint and the
    /// blade's lit edge are added light, at brightness 1. Every item runs on the shot's timeline (s.t and
    /// <see cref="CineShot.SinceImpact"/>), so it stretches with full mode, and fades over <see cref="LastxTuning.endFade"/>
    /// before the shot is cut at 1.35.
    /// </summary>
    internal static class LastxSig
    {
        // ------------------------------------------------------------------ crescent shape

        // The crescent's middle line in the sprite (v from -1 at the bottom to 1 at the top): -0.4 at both tips, 0.2 at the
        // middle, so the bulge is 0.3 of the box height. Its half thickness tapers to sharp tips.
        const float SagTop = 0.2f, SagEnd = -0.4f;
        static float Mid(float u) => (SagTop - SagEnd) * (1 - u * u) + SagEnd;

        // shape kinds: hard edged body, soft gaussian light, and the lit outer rim of the body
        const int Hard = 0, Soft = 1, Rim = 2;
        public const float BladeThick = 0.2f, GlowThick = 0.42f, BodyThick = 0.2f, CoreThick = 0.06f;

        static readonly Dictionary<string, Sprite> shapes = new Dictionary<string, Sprite>();

        /// <summary>
        /// A crescent sprite (white, shape in alpha), 768 x 256 texels. <paramref name="thick"/> is the half thickness at
        /// the belly in v units (1 is half the box height). Hard: a crisp body; Soft: a gaussian glow of that half width;
        /// Rim: only the outer (upper) third of the hard body.
        /// </summary>
        static Sprite Crescent(int kind, float thick)
        {
            string key = kind + "_" + thick.ToString("F3");
            if (shapes.TryGetValue(key, out var sp) && sp != null) return sp;
            const int W = 768, H = 256;
            float e = 2.5f / (H * 0.5f);   // edge softness: 2.5 texels
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "lastx_cut", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W * 2 - 1, v = (y + 0.5f) / H * 2 - 1;
                    float taper = Mathf.Pow(Mathf.Max(0, 1 - u * u), 0.9f);
                    float h = thick * taper, d = v - Mid(u);
                    float a;
                    if (kind == Soft)
                    {
                        // the glow also fades out along its last tenth so its ends have no hard cap
                        float r = h > 1e-4f ? d / h : 9;
                        a = Mathf.Exp(-2.2f * r * r) * Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - Mathf.Abs(u)) / 0.1f));
                    }
                    else
                    {
                        a = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((Mathf.Abs(d) - h + e) / (2 * e)));
                        if (kind == Rim) a *= Mathf.SmoothStep(0, 1, Mathf.Clamp01((d / Mathf.Max(1e-4f, h) - 0.25f) / 0.5f));
                    }
                    px[y * W + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            sp = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = "lastx_cut_" + key; shapes[key] = sp;
            return sp;
        }

        /// <summary>
        /// A point on a crescent drawn at <paramref name="c"/>, tilted <paramref name="ang"/> degrees, <paramref name="len"/>
        /// by <paramref name="tall"/> canvas pixels: <paramref name="u"/> runs -1 (left tip) to 1 (right tip) along its
        /// middle line. <paramref name="normal"/> points out of the bulge.
        /// </summary>
        public static Vector2 ArcPoint(Vector2 c, float ang, float len, float tall, bool flip, float u, out Vector2 normal)
        {
            float f = flip ? -1 : 1;
            var local = new Vector2(u * len * 0.5f, Mid(u) * tall * 0.5f * f);
            var tangent = new Vector2(len * 0.5f, -2 * (SagTop - SagEnd) * u * tall * 0.5f * f);
            var n = new Vector2(-tangent.y, tangent.x).normalized * f;
            var rot = Quaternion.Euler(0, 0, ang);
            normal = rot * n;
            return c + (Vector2)(rot * local);
        }

        static float EndFade(CineShot s, LastxTuning u) => 1 - s.Win(u.endFade.x, u.endFade.y);

        // ------------------------------------------------------------------ dusk

        static Sprite sky; static Color skyTop, skyBottom;

        /// <summary>A tall gradient from <paramref name="top"/> (alpha 0.8) down to <paramref name="bottom"/> (alpha 1). Cached per colour pair.</summary>
        static Sprite Sky(Color top, Color bottom)
        {
            if (sky != null && top == skyTop && bottom == skyBottom) return sky;
            const int H = 256;
            var tex = new Texture2D(4, H, TextureFormat.RGBA32, false) { name = "lastx_dusk", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[4 * H];
            for (int y = 0; y < H; y++)
            {
                float k = (y + 0.5f) / H;
                var c = Color.Lerp(bottom, top, Ease.InOutSine(k)); c.a = Mathf.Lerp(1f, 0.8f, k);
                for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
            }
            tex.SetPixels(px); tex.Apply(false, true);
            sky = Sprite.Create(tex, new Rect(0, 0, 4, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sky.name = "lastx_dusk"; skyTop = top; skyBottom = bottom;
            return sky;
        }

        /// <summary>
        /// The dusk: a violet to plum-black gradient over the whole screen (under the band and the cut), deeper the more the
        /// team is hurt, one step deeper in the still beat, lifting after the hit.
        /// </summary>
        public static void Dusk(CineShot s, LastxTuning u, float miss)
        {
            var sp = Sky(u.duskTop, u.duskBottom);
            s.Own(s.S.Sprite(FxLayer.CineBack, sp, s.S.size / 2, s.S.size * u.dimScale, new Color(1, 1, 1, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float a = (u.duskBase + u.duskGain * miss) * Ease.OutQuad(s.Win(u.duskIn.x, u.duskIn.y));
                a += u.duskStill * Ease.InOutSine(s.Win(u.drawStart + 0.1f, 0.88f));
                if (s.impacted) a *= 1 - Ease.InOutSine(Ease.Win(s.SinceImpact, u.duskLift.x, u.duskLift.y));
                it.img.color = new Color(1, 1, 1, Mathf.Clamp01(a) * EndFade(s, u));
            }, 0, true));
        }

        // ------------------------------------------------------------------ the cuts

        /// <summary>How many cuts the miss gives (cuts whose <see cref="LastxTuning.CutLook.from"/> it has reached).</summary>
        public static int CutCount(LastxTuning u, float miss)
        {
            int n = 0;
            if (u.cuts != null) foreach (var c in u.cuts) if (c != null && miss >= c.from - 1e-4f) n++;
            return Mathf.Max(1, n);
        }

        static LastxTuning.CutLook Look(LastxTuning u, int i) =>
            u.cuts != null && i < u.cuts.Length && u.cuts[i] != null ? u.cuts[i] : new LastxTuning.CutLook();

        public static float Length(LastxTuning u, int i, float miss) => (u.bladeLength + u.bladeLengthGain * miss) * Look(u, i).scale;

        /// <summary>
        /// The silver crescent of cut <paramref name="i"/>, drawn across the boss from its left tip to its right over
        /// <see cref="LastxTuning.drawTime"/> (a fill wipe), with an added glint riding the drawing tip. It then lies still,
        /// its lit edge shimmering a little, and at the hit it swells, turns lilac and fades as the violet light takes over.
        /// </summary>
        public static void Blade(CineShot s, LastxTuning u, int i, float miss)
        {
            var look = Look(u, i);
            var at = s.Boss + look.offset;
            float len = Length(u, i, miss), tall = u.bladeHeight + u.bladeHeightGain * miss, ang = look.angle;
            bool flip = look.flip;
            float t0 = u.drawStart + u.drawStagger * i, t1 = t0 + Mathf.Max(0.01f, u.drawTime);
            float open0 = u.openStagger * i;
            var silver = u.bladeSilver; var edge = u.bladeEdge; var lilac = u.lilac;

            FxItem Part(Sprite sp, Material mat)
            {
                var it = s.Own(s.S.Sprite(FxLayer.Impact, sp, at, new Vector2(len, tall), new Color(1, 1, 1, 0), mat, 9f, null, 0, true));
                if (it == null) return null;
                it.img.type = Image.Type.Filled; it.img.fillMethod = Image.FillMethod.Horizontal; it.img.fillOrigin = 0; it.img.fillAmount = 0;
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                it.rt.localScale = new Vector3(1, flip ? -1 : 1, 1);
                return it;
            }
            var body = Part(Crescent(Hard, BladeThick), FxMat.Alpha());
            var rim = Part(Crescent(Rim, BladeThick), FxMat.Add(1f));
            if (body == null || rim == null) return;
            body.tick = (it, p) =>
            {
                float k = Ease.InOutSine(s.Win(t0, t1));
                it.img.fillAmount = k;
                float swell = 0, fade = 1; var col = silver;
                if (s.impacted)
                {
                    float si = s.SinceImpact - open0;
                    swell = Ease.OutCubic(Ease.Win(si, 0, 0.08f));
                    fade = 1 - Ease.Win(si, 0.02f, 0.14f);
                    col = Color.Lerp(silver, lilac, swell);
                }
                it.rt.sizeDelta = new Vector2(len, tall * (1 + 0.25f * swell));
                it.img.color = new Color(col.r, col.g, col.b, (k > 0 ? 0.97f : 0) * fade * EndFade(s, u));
            };
            float shim = u.stillShimmer, edgeA = u.bladeEdgeAlpha;
            rim.tick = (it, p) =>
            {
                float k = Ease.InOutSine(s.Win(t0, t1));
                it.img.fillAmount = k;
                float still = s.Win(t1, 0.9f);
                float a = edgeA * (1 - shim * still * (0.5f + 0.5f * Mathf.Sin(s.t * 70f + i)));
                if (s.impacted) a *= 1 - Ease.Win(s.SinceImpact - open0, 0, 0.06f);
                it.rt.sizeDelta = body.rt != null ? body.rt.sizeDelta : it.rt.sizeDelta;
                it.img.color = new Color(edge.r, edge.g, edge.b, (k > 0 ? a : 0) * EndFade(s, u));
            };

            // the glint at the drawing tip: a short added spark lying along the cut, gone once the cut is drawn
            var gc = u.glintColour; var gs = u.glintSize;
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Spark), at, gs, Fx.Hdr(gc, 0), FxMat.Add(1f), 9f, (it, p) =>
            {
                float k = Ease.InOutSine(s.Win(t0, t1));
                float on = s.t >= t0 ? 1 - Ease.Win(s.t, t1, t1 + 0.04f) : 0;
                float uu = -1 + 2 * k;
                var pt = ArcPoint(at, ang, len, tall, flip, uu, out var n);
                it.rt.anchoredPosition = pt;
                it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg - 90);
                it.rt.sizeDelta = gs * (0.8f + 0.4f * Mathf.Sin(Mathf.PI * k));
                it.img.color = Fx.Hdr(gc, 0.9f * on);
            }, 0, true));
        }

        /// <summary>
        /// The cut opening at the hit: three layers on the same crescent line, a soft deep-violet glow, a violet body and a
        /// pale lilac line down its middle, all alpha blended. They open from <see cref="LastxTuning.openFrom"/> of their
        /// height in <see cref="LastxTuning.openTime"/>, hold, then close and fade over <see cref="LastxTuning.closeAt"/>.
        /// </summary>
        public static void Open(CineShot s, LastxTuning u, int i, float miss)
        {
            var look = Look(u, i);
            var at = s.Boss + look.offset;
            float len = Length(u, i, miss) * u.woundLength, tall = u.woundHeight + u.woundHeightGain * miss, ang = look.angle;
            float open0 = u.openStagger * i, ot = Mathf.Max(0.01f, u.openTime), from = u.openFrom; var close = u.closeAt;
            void Layer(Sprite sp, Color col, float alpha, float grow)
            {
                var it = s.Own(s.S.Sprite(FxLayer.Impact, sp, at, new Vector2(len, tall), Fx.Hdr(col, 0), FxMat.Alpha(), 9f, (x, p) =>
                {
                    float si = s.SinceImpact - open0;
                    if (si < 0) { x.img.color = Fx.Hdr(col, 0); return; }
                    float k = Ease.OutExpo(Ease.Win(si, 0, ot));
                    float c = Ease.InCubic(Ease.Win(si, close.x, close.y));
                    float h = tall * (from + (1 - from) * k) * (1 + grow * k) * (1 - 0.75f * c);
                    x.rt.sizeDelta = new Vector2(len * (0.9f + 0.1f * k), h);
                    x.img.color = Fx.Hdr(col, alpha * Mathf.Min(1, si / 0.02f + 0.3f) * (1 - Ease.InQuad(Ease.Win(si, close.x + 0.04f, close.y))) * EndFade(s, u));
                }, 0, true));
                if (it == null) return;
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                it.rt.localScale = new Vector3(1, look.flip ? -1 : 1, 1);
            }
            Layer(Crescent(Soft, GlowThick), u.woundGlow, u.woundGlowAlpha, 0.1f);
            Layer(Crescent(Hard, BodyThick), u.woundBody, u.woundBodyAlpha, 0);
            Layer(Crescent(Hard, CoreThick), u.woundCore, u.woundCoreAlpha, 0);
        }

        /// <summary>
        /// Violet light shooting out of both sides of cut <paramref name="i"/>: tapered rays (the kit streak, alpha blended)
        /// along the bulge's normals from points spread along the cut. Each ray is cut short so its tip stays between
        /// <see cref="LastxTuning.lightBottom"/> and <see cref="LastxTuning.lightTop"/>.
        /// </summary>
        public static void Rays(CineShot s, LastxTuning u, int i, float miss)
        {
            var look = Look(u, i);
            var at = s.Boss + look.offset;
            float len = Length(u, i, miss) * u.woundLength, tall = u.woundHeight + u.woundHeightGain * miss;
            int per = Mathf.Max(1, u.rayCount + Mathf.RoundToInt(u.rayCountGain * miss));
            float open0 = u.openStagger * i, rin = Mathf.Max(0.01f, u.rayIn); var fade = u.rayFade;
            var col = u.rayColour; float alpha = u.rayAlpha;
            for (int side = 0; side < 2; side++)
                for (int r = 0; r < per; r++)
                {
                    // spread along the middle 70% of the cut, where it is thick
                    float uu = Mathf.Lerp(-0.7f, 0.7f, (r + 0.5f) / per) + Fx.Rand(-0.05f, 0.05f);
                    var root = ArcPoint(at, look.angle, len, tall, look.flip, uu, out var n);
                    if (side == 1) n = -n;
                    n = (Vector2)(Quaternion.Euler(0, 0, Fx.Rand(-14, 14)) * n);
                    float want = Fx.Rand(u.rayLength.x, u.rayLength.y) + u.rayLengthGain * miss;
                    want *= 1 - 0.45f * Mathf.Abs(uu);
                    float room = want;
                    if (n.y > 0.01f) room = Mathf.Min(room, (u.lightTop - root.y) / n.y);
                    if (n.y < -0.01f) room = Mathf.Min(room, (u.lightBottom - root.y) / n.y);
                    float rl = Mathf.Max(0, room);
                    if (rl < 40) continue;
                    float w = u.rayWidth * Fx.Rand(0.75f, 1.1f), delay = open0 + Fx.Rand(0, 0.04f);
                    var it = s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), root, new Vector2(1, w), Fx.Hdr(col, 0), FxMat.Alpha(), 9f, (x, p) =>
                    {
                        float si = s.SinceImpact - delay;
                        if (si < 0) { x.img.color = Fx.Hdr(col, 0); return; }
                        float k = Ease.OutCubic(Ease.Win(si, 0, rin));
                        x.rt.sizeDelta = new Vector2(rl * k, w * (1 - 0.4f * Ease.Win(si, fade.x, fade.y)));
                        x.img.color = Fx.Hdr(col, alpha * (1 - Ease.InQuad(Ease.Win(si + delay - open0, fade.x, fade.y))) * EndFade(s, u));
                    }, 0, true));
                    if (it == null) continue;
                    it.rt.pivot = new Vector2(0, 0.5f);
                    it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg);
                }
        }

        // ------------------------------------------------------------------ boss and number

        /// <summary>
        /// The boss washed violet: alpha blended flat-colour copies of the boss parts that follow its pose, on from the hit,
        /// held <see cref="LastxTuning.litHold"/>, faded over <see cref="LastxTuning.litFade"/>. Drawn before the cut light,
        /// so the light sits over it.
        /// </summary>
        public static void BossLit(CineShot s, LastxTuning u)
        {
            var targets = s.BossTargets; if (targets == null) return;
            var g = s.Own(s.S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true));
            if (g == null) return;
            var pairs = new List<(RectTransform src, RectTransform dst, Image img)>();
            var mat = FxMat.Silhouette(1f);
            foreach (var root in targets)
            {
                if (root == null) continue;
                foreach (var src in root.GetComponentsInChildren<Image>(false))
                {
                    if (!src.enabled || src.color.a < 0.05f || src.sprite == null) continue;
                    var go = new GameObject("lastx_lit", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    var rt = (RectTransform)go.transform; rt.SetParent(g.rt, false);
                    var img = go.GetComponent<Image>(); img.sprite = src.sprite; img.type = src.type; img.preserveAspect = src.preserveAspect;
                    img.material = mat; img.raycastTarget = false; img.color = Fx.Hdr(u.litColour, 0);
                    pairs.Add((src.rectTransform, rt, img));
                }
            }
            var col = u.litColour; float peak = u.litAlpha, hold = u.litHold, fade = Mathf.Max(0.01f, u.litFade);
            g.tick = (it, p) =>
            {
                float si = s.SinceImpact;
                float a = peak * Ease.Win(si, 0, 0.03f) * (1 - Ease.OutQuad(Ease.Win(si, hold, hold + fade))) * EndFade(s, u);
                var into = (RectTransform)it.rt;
                foreach (var (src, dst, img) in pairs)
                {
                    if (src == null) { img.color = Fx.Hdr(col, 0); continue; }
                    dst.pivot = src.pivot; dst.sizeDelta = src.rect.size; dst.position = src.position; dst.rotation = src.rotation;
                    var ls = src.lossyScale; var ps = into.lossyScale;
                    dst.localScale = new Vector3(ps.x != 0 ? ls.x / ps.x : 1, ps.y != 0 ? ls.y / ps.y : 1, 1);
                    img.color = Fx.Hdr(col, a);
                }
            };
        }

        /// <summary>A soft dark patch under the big damage number (made after the light, so it draws over it), for contrast.</summary>
        public static void Backing(CineShot s, LastxTuning u)
        {
            var col = u.backingColour; float peak = u.backingAlpha; var size = u.backingSize;
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), s.Boss + u.backingOffset, size, Fx.Hdr(col, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float si = s.SinceImpact;
                it.img.color = Fx.Hdr(col, peak * Ease.Win(si, 0.01f, 0.05f) * EndFade(s, u));
            }, 0, true));
        }

        // ------------------------------------------------------------------ painted plate

        /// <summary>
        /// The hero's painted -fx plate, when there is one, behind the open cut: feathered (radial alpha mask) so no edge
        /// shows, alpha blended, at <see cref="LastxTuning.plateHeight"/> over the boss. Nothing without a plate.
        /// </summary>
        public static void Plate(CineShot s, LastxTuning u)
        {
            var plate = s.art != null ? s.art.fx : null;
            if (plate == null) return;
            var soft = Feathered(plate, u.plateFeather, u.plateMaskRes);
            if (soft == null) return;
            float aspect = plate.rect.height > 0 ? plate.rect.width / plate.rect.height : 1f;
            var size = new Vector2(u.plateHeight * aspect, u.plateHeight);
            // keep it inside the boss panel's width
            if (size.x > 960) size *= 960 / size.x;
            float peak = u.plateAlpha; var fade = u.plateFade;
            var it = s.Own(s.S.Sprite(FxLayer.Impact, soft, s.Boss, size, new Color(1, 1, 1, 0), FxMat.Alpha(), 9f, (x, p) =>
            {
                float si = s.SinceImpact;
                float k = Ease.OutCubic(Ease.Win(si, 0, 0.08f));
                x.rt.sizeDelta = size * (1.15f - 0.15f * k + 0.05f * Ease.Win(si, 0.08f, fade.y));
                x.img.color = new Color(1, 1, 1, peak * Ease.Win(si, 0, 0.03f) * (1 - Ease.InQuad(Ease.Win(si, fade.x, fade.y))) * EndFade(s, u));
            }, 0, true));
            if (it != null) it.img.preserveAspect = false;
        }

        static readonly Dictionary<Sprite, Sprite> feathered = new Dictionary<Sprite, Sprite>();

        // A copy of src with a radial alpha mask, full inside 'from' of the radius and smoothly to 0 at the rect edge (as an
        // ellipse), so the painting's straight edges never show. Through a render texture, so the source need not be
        // readable. The same recipe as NukeSig's private helper.
        static Sprite Feathered(Sprite src, float from, int res)
        {
            if (feathered.TryGetValue(src, out var done) && done != null) return done;
            var r = src.textureRect; var tex = src.texture;
            if (tex == null) return null;
            float scale = Mathf.Min(1, res / Mathf.Max(1f, Mathf.Max(r.width, r.height)));
            int w = Mathf.Max(8, Mathf.RoundToInt(r.width * scale)), h = Mathf.Max(8, Mathf.RoundToInt(r.height * scale));
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            Graphics.Blit(tex, rt, new Vector2(r.width / tex.width, r.height / tex.height), new Vector2(r.x / tex.width, r.y / tex.height));
            RenderTexture.active = rt;
            var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { name = src.name + "_lastx_soft", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            outTex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = outTex.GetPixels32();
            float span = Mathf.Max(0.001f, 1 - from);
            for (int y = 0; y < h; y++)
            {
                float dy = ((y + 0.5f) / h - 0.5f) * 2;
                for (int x = 0; x < w; x++)
                {
                    float dx = ((x + 0.5f) / w - 0.5f) * 2;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float m = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((d - from) / span));
                    int i = y * w + x;
                    px[i].a = (byte)Mathf.RoundToInt(px[i].a * m);
                }
            }
            outTex.SetPixels32(px);
            outTex.Apply(false, true);
            var sp = Sprite.Create(outTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
            sp.name = outTex.name;
            feathered[src] = sp;
            return sp;
        }
    }
}
