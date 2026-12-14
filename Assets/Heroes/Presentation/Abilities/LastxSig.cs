using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The pieces of Ione's Night Cut payoff (Lastx.cs): the dusk that falls over the screen, the long silver crescents
    /// drawn across the boss before the hit, and the violet light that opens out of them at the hit. Every shape is drawn
    /// once in code here (no asset). The silver blade is alpha blended with a white leading edge, a faint added cool glow
    /// and a sheen glint; the open cut is light: a soft alpha blended violet glow under an added spill, body and pale core,
    /// all at brightness 1 and thin enough that the boss shows through. Every item runs on the shot's timeline (s.t and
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

        // shape kinds: hard edged body, soft gaussian light, and a thin line along the outer (bulge) edge of the body
        const int Hard = 0, Soft = 1, Edge = 2;
        // blade body thickness at the belly as a share of its box height (about 50 px on a 250 px box)
        public const float BladeThick = 0.2f;

        // Every crescent is drawn in the blade's own box, so all the layers of one cut share the same middle line. A shape
        // thickness in canvas pixels on a box this tall is px / tall (the full thickness at the belly is thick * tall),
        // rounded to 0.005 so the cache stays small.
        static float ThickOf(float px, float tall) => Mathf.Round(Mathf.Max(0.005f, px / Mathf.Max(1f, tall)) * 200f) / 200f;

        static readonly Dictionary<string, Sprite> shapes = new Dictionary<string, Sprite>();

        /// <summary>
        /// A crescent sprite (white, shape in alpha), 768 x 256 texels. <paramref name="thick"/> is the half thickness at
        /// the belly in v units (1 is half the box height). Hard: a crisp body; Soft: a gaussian glow of that half width;
        /// Edge: a line <paramref name="edge"/> v units thick along the outer (upper, bulge) edge of the hard body.
        /// </summary>
        static Sprite Crescent(int kind, float thick, float edge = 0)
        {
            string key = kind + "_" + thick.ToString("F3") + "_" + edge.ToString("F3");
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
                        // the edge line: from edge below the outer rim up to the rim, with a one texel soft inner side
                        if (kind == Edge) a *= Mathf.SmoothStep(0, 1, Mathf.Clamp01((d - (h - edge) + e * 0.4f) / (e * 0.8f)));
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

        static Sprite sky; static Vector4 skyKey; static Color skyColour;

        /// <summary>
        /// The dusk sprite for a stage <paramref name="canvasH"/> tall drawn at <paramref name="scale"/> of it round the
        /// screen centre: one flat colour, alpha 1 above canvas y <paramref name="fullAbove"/> (the boss panel), easing to
        /// <paramref name="low"/> below <paramref name="lowBelow"/> (the hero cards). Cached per setting.
        /// </summary>
        static Sprite Sky(Color col, float low, float fullAbove, float lowBelow, float canvasH, float scale)
        {
            var key = new Vector4(low, fullAbove, lowBelow, canvasH * 1000f + scale);
            if (sky != null && key == skyKey && col == skyColour) return sky;
            const int H = 256;
            var tex = new Texture2D(4, H, TextureFormat.RGBA32, false) { name = "lastx_dusk", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[4 * H];
            for (int y = 0; y < H; y++)
            {
                // the texel's canvas y: the sprite spans canvasH * scale round the screen centre
                float cy = canvasH * 0.5f + ((y + 0.5f) / H - 0.5f) * canvasH * scale;
                float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(lowBelow, fullAbove, cy));
                var c = col; c.a = Mathf.Lerp(low, 1f, k);
                for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
            }
            tex.SetPixels(px); tex.Apply(false, true);
            sky = Sprite.Create(tex, new Rect(0, 0, 4, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sky.name = "lastx_dusk"; skyKey = key; skyColour = col;
            return sky;
        }

        /// <summary>
        /// The dusk: a dark violet wash over the whole screen (under the band and the cut), strongest over the boss panel
        /// and lighter over the board and the cards (<see cref="LastxTuning.duskCards"/> of it), deeper the more the team is
        /// hurt, one step deeper in the still beat, lifting after the hit. At 45% health in the still beat it is about 0.6
        /// over the boss and 0.35 over the cards.
        /// </summary>
        public static void Dusk(CineShot s, LastxTuning u, float miss)
        {
            var sp = Sky(u.duskColour, u.duskCards, u.duskFullAbove, u.duskLowBelow, s.S.size.y, u.dimScale);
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

        /// <summary>Box height of every crescent of a cut, canvas pixels (the blade's; the open light uses the same box).</summary>
        static float Tall(LastxTuning u, float miss) => u.bladeHeight + u.bladeHeightGain * miss;

        /// <summary>
        /// The silver crescent of cut <paramref name="i"/>, drawn across the boss from its left tip to its right over
        /// <see cref="LastxTuning.drawTime"/> (a fill wipe), with an added glint riding the drawing tip. Back to front: a
        /// faint added cool glow reaching <see cref="LastxTuning.bladeGlowPx"/> out of each side, the alpha blended silver
        /// body and a white leading edge <see cref="LastxTuning.bladeEdgePx"/> thick on its bulge. Once drawn, a sheen glint
        /// runs along it tip to tip in <see cref="LastxTuning.sheenRun"/>; the edge shimmers a little in the still beat. At
        /// the hit it turns lilac and fades as the violet light takes over.
        /// </summary>
        public static void Blade(CineShot s, LastxTuning u, int i, float miss)
        {
            var look = Look(u, i);
            var at = s.Boss + look.offset;
            float len = Length(u, i, miss), tall = Tall(u, miss), ang = look.angle;
            bool flip = look.flip;
            float t0 = u.drawStart + u.drawStagger * i, t1 = t0 + Mathf.Max(0.01f, u.drawTime);
            float open0 = u.openStagger * i;
            var silver = u.bladeSilver; var edge = u.bladeEdge; var lilac = u.lilac; var glow = u.bladeGlow;

            FxItem Part(Sprite sp, Material mat)
            {
                var it = s.Own(s.S.Sprite(FxLayer.Impact, sp, at, new Vector2(len, tall), new Color(1, 1, 1, 0), mat, 9f, null, 0, true));
                if (it == null) return null;
                it.img.type = Image.Type.Filled; it.img.fillMethod = Image.FillMethod.Horizontal; it.img.fillOrigin = 0; it.img.fillAmount = 0;
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                it.rt.localScale = new Vector3(1, flip ? -1 : 1, 1);
                return it;
            }
            float bodyHalfPx = BladeThick * tall * 0.5f;
            var halo = Part(Crescent(Soft, ThickOf(2 * (bodyHalfPx + u.bladeGlowPx), tall)), FxMat.Add(1f));
            var body = Part(Crescent(Hard, BladeThick), FxMat.Alpha());
            var rim = Part(Crescent(Edge, BladeThick, ThickOf(2 * u.bladeEdgePx, tall)), FxMat.Alpha());
            if (halo == null || body == null || rim == null) return;
            // 0 before the hit; after it each piece fades as the cut opens
            float Gone(float a, float b) => s.impacted ? Ease.Win(s.SinceImpact - open0, a, b) : 0;
            float glowA = u.bladeGlowAlpha;
            halo.tick = (it, p) =>
            {
                float k = Ease.InOutSine(s.Win(t0, t1));
                it.img.fillAmount = k;
                it.img.color = Fx.Hdr(glow, (k > 0 ? glowA : 0) * (1 - Gone(0, 0.08f)) * EndFade(s, u));
            };
            body.tick = (it, p) =>
            {
                float k = Ease.InOutSine(s.Win(t0, t1));
                it.img.fillAmount = k;
                float swell = s.impacted ? Ease.OutCubic(Gone(0, 0.08f)) : 0;
                var col = Color.Lerp(silver, lilac, swell);
                it.img.color = new Color(col.r, col.g, col.b, (k > 0 ? 0.97f : 0) * (1 - Gone(0.02f, 0.14f)) * EndFade(s, u));
            };
            float shim = u.stillShimmer, edgeA = u.bladeEdgeAlpha;
            rim.tick = (it, p) =>
            {
                float k = Ease.InOutSine(s.Win(t0, t1));
                it.img.fillAmount = k;
                float still = s.Win(t1, 0.9f);
                float a = edgeA * (1 - shim * still * (0.5f + 0.5f * Mathf.Sin(s.t * 70f + i)));
                a *= 1 - Gone(0, 0.06f);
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

            // the sheen: once the cut is drawn, a glint runs along it from the left tip to the right in sheenRun, riding
            // just inside the white edge, brightest mid way; gone at the hit. With two cuts the still frame at 0.84 finds
            // the first two thirds along and the second a third along.
            float r0 = t1, r1 = t1 + Mathf.Max(0.01f, u.sheenRun); var ss = u.sheenSize; float sa = u.sheenAlpha;
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Spark), at, ss, Fx.Hdr(edge, 0), FxMat.Add(1f), 9f, (it, p) =>
            {
                float k = s.Win(r0, r1);
                float on = s.t >= r0 && s.t <= r1 && !s.impacted ? Mathf.Sin(Mathf.PI * k) : 0;
                float uu = Mathf.Lerp(-0.92f, 0.92f, k);
                var pt = ArcPoint(at, ang, len, tall, flip, uu, out var n);
                // the body's half thickness here, so the glint sits two thirds of the way out to the edge
                float half = bodyHalfPx * Mathf.Pow(Mathf.Max(0, 1 - uu * uu), 0.9f);
                it.rt.anchoredPosition = pt + n * (half * 0.66f);
                it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg - 90);
                it.rt.sizeDelta = new Vector2(ss.x * (0.6f + 0.4f * on), ss.y);
                it.img.color = Fx.Hdr(edge, sa * on * EndFade(s, u));
            }, 0, true));
        }

        /// <summary>
        /// The cut opening at the hit, on the blade's own box so it lies on the blade's line. Back to front: a soft alpha
        /// blended deep-violet glow (<see cref="LastxTuning.woundGlowPx"/> thick), an added violet spill
        /// (<see cref="LastxTuning.woundSpillScale"/> of the body), an added violet body
        /// (<see cref="LastxTuning.woundBodyPx"/>) and an added pale core line (<see cref="LastxTuning.woundCorePx"/>), all
        /// at brightness 1. They open from <see cref="LastxTuning.openFrom"/> of their thickness in
        /// <see cref="LastxTuning.openTime"/>, hold, then thin and fade to nothing over <see cref="LastxTuning.closeAt"/>.
        /// Called twice per cut: <paramref name="light"/> false lays the alpha blended glow, true the added layers, so the
        /// caller can lay every cut's glow before any cut's light and a crossing cut's glow never dims another's core.
        /// </summary>
        public static void Open(CineShot s, LastxTuning u, int i, float miss, bool light)
        {
            var look = Look(u, i);
            var at = s.Boss + look.offset;
            float len = Length(u, i, miss) * u.woundLength, tall = Tall(u, miss), ang = look.angle;
            float open0 = u.openStagger * i, ot = Mathf.Max(0.01f, u.openTime), from = u.openFrom; var close = u.closeAt;
            void Layer(Sprite sp, Color col, float alpha, Material mat)
            {
                var it = s.Own(s.S.Sprite(FxLayer.Impact, sp, at, new Vector2(len, tall), Fx.Hdr(col, 0), mat, 9f, (x, p) =>
                {
                    float si = s.SinceImpact - open0;
                    if (si < 0) { x.img.color = Fx.Hdr(col, 0); return; }
                    float k = Ease.OutExpo(Ease.Win(si, 0, ot));
                    float c = Ease.InCubic(Ease.Win(si, close.x, close.y));
                    float h = tall * (from + (1 - from) * k) * (1 - 0.3f * c);
                    x.rt.sizeDelta = new Vector2(len * (0.9f + 0.1f * k), h);
                    x.img.color = Fx.Hdr(col, alpha * Mathf.Min(1, si / 0.02f + 0.3f) * (1 - Ease.InQuad(Ease.Win(si, close.x, close.y))) * EndFade(s, u));
                }, 0, true));
                if (it == null) return;
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                it.rt.localScale = new Vector3(1, look.flip ? -1 : 1, 1);
            }
            if (!light) { Layer(Crescent(Soft, ThickOf(u.woundGlowPx, tall)), u.woundGlow, u.woundGlowAlpha, FxMat.Alpha()); return; }
            Layer(Crescent(Soft, ThickOf(u.woundBodyPx * u.woundSpillScale, tall)), u.woundSpill, u.woundSpillAlpha, FxMat.Add(1f));
            Layer(Crescent(Hard, ThickOf(u.woundBodyPx, tall)), u.woundBody, u.woundBodyAlpha, FxMat.Add(1f));
            Layer(Crescent(Hard, ThickOf(u.woundCorePx, tall)), u.woundCore, u.woundCoreAlpha, FxMat.Add(1f));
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
