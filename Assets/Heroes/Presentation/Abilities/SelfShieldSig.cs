using System;
using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// A UI graphic whose mesh is built in code by <see cref="build"/>, with per-vertex colour and an optional texture.
    /// Bulwark uses it for shapes the kit has no sprite for: the tower shield, the stepped sandstone slabs, their gold
    /// cracks and the guard link arcs. Its colour tints every vertex, so a fade or a flare is one colour set.
    /// Coordinates are the parent's local space. A copy of the Bark Ward mesh, kept here so the two tracks never share a type.
    /// </summary>
    sealed class SelfShieldMesh : MaskableGraphic
    {
        public Texture tex;
        public Action<VertexHelper> build;
        public override Texture mainTexture => tex != null ? tex : s_WhiteTexture;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            build?.Invoke(vh);
            var tint = color; var v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                Color c = v.color; v.color = new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a * tint.a);
                vh.SetUIVertex(v, i);
            }
        }

        public static SelfShieldMesh Make(RectTransform parent, Material mat, Texture tex = null)
        {
            var go = new GameObject("bulwarkmesh", typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero; rt.sizeDelta = Vector2.zero;
            var m = go.AddComponent<SelfShieldMesh>();
            m.tex = tex; m.material = mat; m.raycastTarget = false; m.color = new Color(1, 1, 1, 0);
            return m;
        }
    }

    /// <summary>
    /// The Bulwark payoff pieces (Orrin Stonevow, Sun), drawn in code so they stand without painted art: the tower
    /// shield (a sandstone face under an arched top, a gold trim with a dark edge, a carved sun compass and glowing gold
    /// cracks), the stepped sandstone slabs that rise round it (taller on their outer side, like the wall on his -fx
    /// plate), and the guard link, a short gold arc from his card to a neighbour he protects. When the hero has painted
    /// plates they are an extra layer: the shield face is the shield cut from his -char plate (its slanted outline mapped
    /// onto the upright code shield, edges feathered by vertex alpha) and the slab faces sample the cracked sandstone of
    /// his -fx wall. Bodies are alpha blended; the only additive parts are the soft crack glows, kept near brightness 1.
    /// Every piece sits in a container whose origin is its bottom centre, so the caller can move and squash it there.
    /// </summary>
    static class SelfShieldSig
    {
        static Color32 C(Color c, float a = 1) => new Color(c.r, c.g, c.b, Mathf.Clamp01(c.a * a));

        static RectTransform Node(RectTransform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero; rt.sizeDelta = Vector2.zero;
            return rt;
        }

        // ------------------------------------------------------------------ mesh helpers

        /// <summary>A convex polygon as a fan from its centroid, one colour, or a colour per vertex from <paramref name="col"/>.</summary>
        static void Fan(VertexHelper vh, List<Vector2> poly, Func<Vector2, Color32> col)
        {
            if (poly.Count < 3) return;
            var mid = Vector2.zero; foreach (var p in poly) mid += p; mid /= poly.Count;
            int start = vh.currentVertCount;
            vh.AddVert(mid, col(mid), Vector4.zero);
            foreach (var p in poly) vh.AddVert(p, col(p), Vector4.zero);
            for (int i = 0; i < poly.Count; i++) vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % poly.Count);
        }

        static void Quad(VertexHelper vh, Rect r, Color32 bottom, Color32 top)
        {
            int s = vh.currentVertCount;
            vh.AddVert(new Vector2(r.xMin, r.yMin), bottom, Vector4.zero);
            vh.AddVert(new Vector2(r.xMax, r.yMin), bottom, Vector4.zero);
            vh.AddVert(new Vector2(r.xMax, r.yMax), top, Vector4.zero);
            vh.AddVert(new Vector2(r.xMin, r.yMax), top, Vector4.zero);
            vh.AddTriangle(s, s + 1, s + 2); vh.AddTriangle(s, s + 2, s + 3);
        }

        /// <summary>
        /// A band along the first <paramref name="n"/> points of <paramref name="p"/>, <paramref name="half"/> px each side
        /// of the line. The centre line has colour <paramref name="c"/>; the two edges have its alpha times
        /// <paramref name="edge"/>, so 1 gives a hard line and 0 a soft glow. <paramref name="taper"/> &gt; 0 narrows both
        /// ends over that share of the length.
        /// </summary>
        static void Line(VertexHelper vh, Vector2[] p, int n, float half, Color32 c, float edge, float taper = 0)
        {
            if (n < 2) return;
            var ce = new Color32(c.r, c.g, c.b, (byte)Mathf.RoundToInt(c.a * Mathf.Clamp01(edge)));
            int start = vh.currentVertCount;
            for (int i = 0; i < n; i++)
            {
                var t = p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)];
                if (t.sqrMagnitude < 1e-6f) t = Vector2.up;
                t.Normalize();
                var nrm = new Vector2(-t.y, t.x);
                float f = (float)i / (n - 1), w = half;
                if (taper > 0) w *= Mathf.Lerp(0.35f, 1, Mathf.Clamp01(Mathf.Min(f, 1 - f) / taper));
                vh.AddVert(p[i] + nrm * w, ce, Vector4.zero);
                vh.AddVert(p[i], c, Vector4.zero);
                vh.AddVert(p[i] - nrm * w, ce, Vector4.zero);
            }
            for (int i = 0; i < n - 1; i++)
            {
                int k = start + i * 3;
                vh.AddTriangle(k, k + 1, k + 4); vh.AddTriangle(k, k + 4, k + 3);
                vh.AddTriangle(k + 1, k + 2, k + 5); vh.AddTriangle(k + 1, k + 5, k + 4);
            }
        }

        /// <summary>A four point diamond (kite) from <paramref name="a"/> to <paramref name="b"/>, its widest point a quarter of the way, lit on one side.</summary>
        static void Kite(VertexHelper vh, Vector2 a, Vector2 b, float half, Color32 lit, Color32 shade)
        {
            var d = b - a; var nrm = new Vector2(-d.y, d.x).normalized;
            var m = a + d * 0.28f;
            int s = vh.currentVertCount;
            vh.AddVert(a, lit, Vector4.zero); vh.AddVert(m + nrm * half, lit, Vector4.zero); vh.AddVert(b, lit, Vector4.zero);
            vh.AddVert(a, shade, Vector4.zero); vh.AddVert(b, shade, Vector4.zero); vh.AddVert(m - nrm * half, shade, Vector4.zero);
            vh.AddTriangle(s, s + 1, s + 2); vh.AddTriangle(s + 3, s + 4, s + 5);
        }

        static void Annulus(VertexHelper vh, Vector2 c, float r0, float r1, Color32 col, int seg = 32)
        {
            int s = vh.currentVertCount;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2 / seg; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                vh.AddVert(c + d * r0, col, Vector4.zero); vh.AddVert(c + d * r1, col, Vector4.zero);
            }
            for (int i = 0; i < seg; i++) { int k = s + i * 2; vh.AddTriangle(k, k + 1, k + 3); vh.AddTriangle(k, k + 3, k + 2); }
        }

        /// <summary>A zigzag crack from <paramref name="from"/> heading <paramref name="deg"/>, kept inside <paramref name="inside"/>.</summary>
        static Vector2[] Crack(System.Random rng, Vector2 from, float deg, int steps, float stepLen, float jitter, Func<Vector2, bool> inside)
        {
            var pts = new List<Vector2> { from };
            var at = from; float dir = deg;
            for (int i = 0; i < steps; i++)
            {
                float d = dir + (float)(rng.NextDouble() * 2 - 1) * jitter;
                var next = at + new Vector2(Mathf.Cos(d * Mathf.Deg2Rad), Mathf.Sin(d * Mathf.Deg2Rad)) * stepLen * (0.75f + 0.5f * (float)rng.NextDouble());
                if (!inside(next)) break;
                pts.Add(next); at = next;
            }
            return pts.ToArray();
        }

        // ------------------------------------------------------------------ the tower shield

        /// <summary>
        /// Orrin's tower shield, bottom centre at the container origin. <see cref="Set"/> each frame with the body alpha,
        /// the trim flare (0 rest, 1 white-gold at the slam) and the crack glow (0..1).
        /// </summary>
        public sealed class Shield
        {
            public RectTransform root;
            SelfShieldMesh edge, trim, face, plate, carve, glow;
            Color trimRest, trimHot, glowCol;
            float glowMax;

            static float ArchTop(float x, float w, float h, float arch)
            {
                float e = Mathf.Clamp01(2 * Mathf.Abs(x) / Mathf.Max(1, w));
                return h - arch + arch * Mathf.Sqrt(Mathf.Max(0, 1 - e * e));
            }

            static List<Vector2> Outline(float w, float h, float arch, float y0)
            {
                var poly = new List<Vector2> { new Vector2(-w / 2, y0), new Vector2(w / 2, y0) };
                const int seg = 18;
                for (int i = 0; i <= seg; i++)
                {
                    float x = Mathf.Lerp(w / 2, -w / 2, (float)i / seg);
                    poly.Add(new Vector2(x, y0 + ArchTop(x, w, h - y0, arch)));
                }
                return poly;
            }

            public static Shield Build(RectTransform parent, Sprite charPlate, SelfShieldTuning u)
            {
                var sh = new Shield { root = Node(parent, "BulwarkShield") };
                float w = u.shieldSize.x, h = u.shieldSize.y, arch = u.shieldArch, rim = u.shieldTrim, ed = u.shieldEdge;
                sh.trimRest = u.goldTrim; sh.trimHot = u.goldHot; sh.glowCol = u.crackGlow; sh.glowMax = u.crackGlowAlpha;

                // dark edge, then the gold trim, then the face: each a slightly smaller arch on top of the last
                sh.edge = SelfShieldMesh.Make(sh.root, FxMat.Alpha());
                var edgeCol = C(u.goldDeep);
                var edgePoly = Outline(w + 2 * (rim + ed), h + rim + ed, arch + (rim + ed) * 0.5f, -(rim + ed));
                sh.edge.build = vh => Fan(vh, edgePoly, _ => edgeCol);
                sh.trim = SelfShieldMesh.Make(sh.root, FxMat.Alpha());
                var trimPoly = Outline(w + 2 * rim, h + rim, arch + rim * 0.5f, -rim);
                var white = new Color32(255, 255, 255, 255);
                sh.trim.build = vh => Fan(vh, trimPoly, _ => white);
                sh.face = SelfShieldMesh.Make(sh.root, FxMat.Alpha());
                var facePoly = Outline(w, h, arch, 0);
                Color lo = u.sand, hi = u.sandLit;
                sh.face.build = vh => Fan(vh, facePoly, p => C(Color.Lerp(lo, hi, Mathf.Clamp01(p.y / h))));

                bool painted = charPlate != null && charPlate.texture != null;
                if (painted)
                {
                    // the painted shield: the slanted quad of the -char plate where the shield is, mapped onto the upright
                    // face as a grid, its outer cells fading to nothing so it melts into the code face under it
                    var outer = UnityEngine.Sprites.DataUtility.GetOuterUV(charPlate);
                    Vector2 UV(Vector2 q) => new Vector2(Mathf.Lerp(outer.x, outer.z, q.x), Mathf.Lerp(outer.y, outer.w, q.y));
                    Vector2 bl = UV(u.plateBL), br = UV(u.plateBR), tl = UV(u.plateTL), tr = UV(u.plateTR);
                    float fe = Mathf.Clamp(u.plateFeather, 0.01f, 0.5f), inset = u.plateInset, pa = u.plateAlpha;
                    sh.plate = SelfShieldMesh.Make(sh.root, FxMat.Alpha(), charPlate.texture);
                    sh.plate.build = vh =>
                    {
                        const int nx = 12, ny = 16;
                        float hw = w / 2 - inset;
                        for (int y = 0; y <= ny; y++)
                            for (int x = 0; x <= nx; x++)
                            {
                                float fx = (float)x / nx, fy = (float)y / ny;
                                float px = Mathf.Lerp(-hw, hw, fx);
                                float top = ArchTop(px, w, h, arch) - inset;
                                float py = Mathf.Lerp(inset * 0.5f, top, fy);
                                var uv = Vector2.Lerp(Vector2.Lerp(bl, br, fx), Vector2.Lerp(tl, tr, fx), fy);
                                float a = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Min(fx, 1 - fx) / fe)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Min(fy, 1 - fy) / fe));
                                vh.AddVert(new Vector3(px, py), new Color(1, 1, 1, a * pa), new Vector4(uv.x, uv.y));
                            }
                        for (int y = 0; y < ny; y++)
                            for (int x = 0; x < nx; x++)
                            {
                                int i = y * (nx + 1) + x;
                                vh.AddTriangle(i, i + nx + 1, i + nx + 2); vh.AddTriangle(i, i + nx + 2, i + 1);
                            }
                    };
                }

                // the carved sun compass and the cracks running out of it: only without a plate (the painted shield has its own)
                var ec = u.emblemOffset; float r0 = u.emblemRing - u.emblemRingWidth, r1 = u.emblemRing;
                var cracks = new List<Vector2[]>();
                if (!painted)
                {
                    var rng = new System.Random(u.crackSeed);
                    bool Inside(Vector2 p) => Mathf.Abs(p.x) < w / 2 - 6 && p.y > 6 && p.y < ArchTop(p.x, w, h, arch) - 6;
                    foreach (float deg in u.crackAngles)
                    {
                        var from = ec + new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * (r1 + u.emblemSpike * 0.3f);
                        var c = Crack(rng, from, deg, 9, u.crackStep, u.crackJitter, Inside);
                        if (c.Length > 1) cracks.Add(c);
                    }
                }
                var core = C(u.crackCore); var hot = C(u.crackHot); var dark = C(u.goldDeep);
                var gold = C(u.goldTrim); var goldShade = C(Color.Lerp(u.goldTrim, u.goldDeep, 0.45f));
                float cw = u.crackWidth * 0.5f;
                sh.carve = SelfShieldMesh.Make(sh.root, FxMat.Alpha());
                sh.carve.build = vh =>
                {
                    foreach (var c in cracks) Line(vh, c, c.Length, cw + 1.5f, dark, 0.6f, 0.3f);
                    foreach (var c in cracks) Line(vh, c, c.Length, cw, core, 1, 0.3f);
                    foreach (var c in cracks) Line(vh, c, c.Length, Mathf.Max(0.8f, cw * 0.35f), hot, 0.4f, 0.3f);
                    if (painted) return;
                    for (int i = 0; i < 4; i++)
                    {
                        float a = (90 + i * 90) * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        Kite(vh, ec + d * (r0 + 2), ec + d * (r1 + u.emblemSpike), u.emblemSpikeWidth * 0.5f + 2, dark, dark);
                        Kite(vh, ec + d * (r0 + 2), ec + d * (r1 + u.emblemSpike - 3), u.emblemSpikeWidth * 0.5f, gold, goldShade);
                    }
                    Annulus(vh, ec, r0 - 2, r1 + 2, dark);
                    Annulus(vh, ec, r0, r1, gold);
                    Annulus(vh, ec, r1 - u.emblemRingWidth * 0.35f, r1, goldShade);
                };
                float gw = u.crackGlowWidth * 0.5f;
                sh.glow = SelfShieldMesh.Make(sh.root, FxMat.Add(1f));
                var gc = new Color32(255, 255, 255, 255);
                sh.glow.build = vh =>
                {
                    foreach (var c in cracks) Line(vh, c, c.Length, gw, gc, 0, 0.3f);
                    if (!painted) Annulus(vh, ec, r0 - gw * 0.5f, r1 + gw * 0.5f, gc);
                };
                foreach (var m in new[] { sh.edge, sh.trim, sh.face, sh.plate, sh.carve, sh.glow }) if (m != null) m.SetVerticesDirty();
                return sh;
            }

            public void Set(float alpha, float flare, float glowAmt)
            {
                var a = Mathf.Clamp01(alpha);
                edge.color = new Color(1, 1, 1, a);
                var t = Color.Lerp(trimRest, trimHot, Mathf.Clamp01(flare)); t.a = a; trim.color = t;
                face.color = new Color(1, 1, 1, a);
                if (plate != null) plate.color = new Color(1, 1, 1, a);
                carve.color = new Color(1, 1, 1, a);
                glow.color = Fx.Hdr(glowCol, a * glowMax * Mathf.Clamp01(glowAmt));
            }
        }

        // ------------------------------------------------------------------ the stepped slabs

        /// <summary>
        /// One sandstone slab, bottom centre at the container origin: three stacked blocks stepping up towards its
        /// <paramref name="outward"/> side (+1 right, -1 left), each with a dark edge, a gold trim, a face (code sand, or
        /// the cracked sandstone of the -fx wall) and a lit top. Without a plate two gold cracks run down it.
        /// </summary>
        public sealed class Slab
        {
            public RectTransform root;
            SelfShieldMesh edge, trim, face, carve, glow;
            Color trimRest, trimHot, glowCol; float glowMax;

            public static Slab Build(RectTransform parent, Vector2 size, float outward, int seed, Sprite fxPlate, SelfShieldTuning u)
            {
                var sl = new Slab { root = Node(parent, "BulwarkSlab") };
                sl.trimRest = u.goldTrim; sl.trimHot = u.goldHot; sl.glowCol = u.crackGlow; sl.glowMax = u.crackGlowAlpha;
                float w = size.x, h = size.y, o = outward >= 0 ? 1 : -1;
                Rect Tier(float share, float height) => o > 0 ? new Rect(w / 2 - w * share, 0, w * share, h * height) : new Rect(-w / 2, 0, w * share, h * height);
                var tiers = new[] { Tier(1f, u.slabSteps.x), Tier(u.slabStepWidths.x, u.slabSteps.y), Tier(u.slabStepWidths.y, 1f) };
                float trimPx = u.slabTrim, edgePx = u.slabEdge, bevel = u.slabBevel;
                Rect Grow(Rect r, float g) => new Rect(r.xMin - g, r.yMin - g, r.width + 2 * g, r.height + 2 * g);

                var dark = C(u.goldDeep); var white = new Color32(255, 255, 255, 255);
                sl.edge = SelfShieldMesh.Make(sl.root, FxMat.Alpha());
                sl.edge.build = vh => { foreach (var r in tiers) Quad(vh, Grow(r, trimPx + edgePx), dark, dark); };
                sl.trim = SelfShieldMesh.Make(sl.root, FxMat.Alpha());
                sl.trim.build = vh => { foreach (var r in tiers) Quad(vh, Grow(r, trimPx), white, white); };

                bool painted = fxPlate != null && fxPlate.texture != null;
                var lit = C(u.sandLit); var lo = C(u.sand); var shade = C(Color.Lerp(u.sand, u.sandDark, 0.35f));
                if (painted)
                {
                    var outer = UnityEngine.Sprites.DataUtility.GetOuterUV(fxPlate);
                    var tr = u.slabTexRect;
                    sl.face = SelfShieldMesh.Make(sl.root, FxMat.Alpha(), fxPlate.texture);
                    sl.face.build = vh =>
                    {
                        foreach (var r in tiers)
                        {
                            int s = vh.currentVertCount;
                            foreach (var p in new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) })
                            {
                                float fx = (p.x + w / 2) / w, fy = p.y / h;
                                if (o < 0) fx = 1 - fx;   // the left slabs are the right ones mirrored, so the cracks differ
                                float uu = Mathf.Lerp(outer.x, outer.z, tr.xMin + tr.width * fx), vv = Mathf.Lerp(outer.y, outer.w, tr.yMin + tr.height * fy);
                                vh.AddVert(p, white, new Vector4(uu, vv));
                            }
                            vh.AddTriangle(s, s + 1, s + 2); vh.AddTriangle(s, s + 2, s + 3);
                        }
                        // lit top lip of each block, untextured: it reads as the sunlit edge of the step
                        foreach (var r in tiers) Quad(vh, new Rect(r.xMin, r.yMax - bevel, r.width, bevel), lit, lit);
                    };
                }
                else
                {
                    sl.face = SelfShieldMesh.Make(sl.root, FxMat.Alpha());
                    sl.face.build = vh =>
                    {
                        foreach (var r in tiers) Quad(vh, r, shade, lo);
                        foreach (var r in tiers) Quad(vh, new Rect(r.xMin, r.yMax - bevel, r.width, bevel), lit, lit);
                    };
                }

                // cracks: down from the tall outer block and from the low inner block (code only, the plate has its own)
                var cracks = new List<Vector2[]>();
                if (!painted)
                {
                    var rng = new System.Random(seed);
                    bool Inside(Vector2 p)
                    {
                        if (p.y < 4) return false;
                        foreach (var r in tiers) if (p.x > r.xMin + 5 && p.x < r.xMax - 5 && p.y < r.yMax - bevel - 3) return true;
                        return false;
                    }
                    var tall = tiers[2];
                    cracks.Add(Crack(rng, new Vector2(tall.center.x, tall.yMax - bevel - 6), -90 - o * 12, 10, u.crackStep * 0.8f, u.crackJitter, Inside));
                    var low = tiers[0];
                    cracks.Add(Crack(rng, new Vector2(-o * w * 0.28f, low.yMax - bevel - 6), -90 + o * 18, 8, u.crackStep * 0.8f, u.crackJitter, Inside));
                    cracks.RemoveAll(c => c.Length < 2);
                }
                var core = C(u.crackCore); var hot = C(u.crackHot); float cw = u.crackWidth * 0.5f;
                sl.carve = SelfShieldMesh.Make(sl.root, FxMat.Alpha());
                sl.carve.build = vh =>
                {
                    foreach (var c in cracks) Line(vh, c, c.Length, cw + 1.5f, dark, 0.6f, 0.3f);
                    foreach (var c in cracks) Line(vh, c, c.Length, cw, core, 1, 0.3f);
                    foreach (var c in cracks) Line(vh, c, c.Length, Mathf.Max(0.8f, cw * 0.35f), hot, 0.4f, 0.3f);
                };
                float gw = u.crackGlowWidth * 0.5f;
                sl.glow = SelfShieldMesh.Make(sl.root, FxMat.Add(1f));
                sl.glow.build = vh => { foreach (var c in cracks) Line(vh, c, c.Length, gw, white, 0, 0.3f); };
                foreach (var m in new[] { sl.edge, sl.trim, sl.face, sl.carve, sl.glow }) m.SetVerticesDirty();
                return sl;
            }

            public void Set(float alpha, float flare, float glowAmt)
            {
                var a = Mathf.Clamp01(alpha);
                edge.color = new Color(1, 1, 1, a);
                var t = Color.Lerp(trimRest, trimHot, Mathf.Clamp01(flare)); t.a = a; trim.color = t;
                face.color = new Color(1, 1, 1, a);
                carve.color = new Color(1, 1, 1, a);
                glow.color = Fx.Hdr(glowCol, a * glowMax * Mathf.Clamp01(glowAmt));
            }
        }

        // ------------------------------------------------------------------ the guard link

        /// <summary>
        /// The guard link: a short gold arc over the card tops from Orrin (<paramref name="a"/>) to a neighbour
        /// (<paramref name="b"/>), rising <paramref name="rise"/> px at its middle. A soft gold glow under a dark edged gold
        /// strip with a pale highlight, a stud at each end and a gold clasp at the top. Grows from Orrin's end; a bright
        /// bead can run along it. Positions are in the parent's local space.
        /// </summary>
        public sealed class Link
        {
            public RectTransform root;
            SelfShieldMesh glow, body;
            Image bead;
            readonly Vector2[] pts = new Vector2[33];
            Vector2[] cut = new Vector2[34];
            int count;
            float grow = -1, clasp = -1;
            Color glowCol; float glowAlpha;

            Vector2 At(float f) { f = Mathf.Clamp01(f) * (pts.Length - 1); int i = Mathf.Min(Mathf.FloorToInt(f), pts.Length - 2); return Vector2.Lerp(pts[i], pts[i + 1], f - i); }

            public static Link Build(RectTransform parent, Vector2 a, Vector2 b, float rise, SelfShieldTuning u)
            {
                var ln = new Link { root = Node(parent, "BulwarkLink"), glowCol = u.linkGlowColour, glowAlpha = u.linkGlowAlpha };
                var ctl = (a + b) * 0.5f + Vector2.up * rise * 2;
                for (int i = 0; i < ln.pts.Length; i++)
                {
                    float t = (float)i / (ln.pts.Length - 1);
                    ln.pts[i] = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * ctl + t * t * b;
                }
                var dark = C(u.goldDeep); var gold = C(u.goldTrim); var hot = C(u.goldHot); var white = new Color32(255, 255, 255, 255);
                float core = u.linkWidth * 0.5f, ed = u.linkEdge, gw = u.linkGlowWidth * 0.5f, stud = u.linkStud * 0.5f, cl = u.linkClasp * 0.5f;
                ln.glow = SelfShieldMesh.Make(ln.root, FxMat.Add(1f));
                ln.glow.build = vh => Line(vh, ln.cut, ln.count, gw, white, 0);
                ln.body = SelfShieldMesh.Make(ln.root, FxMat.Alpha());
                ln.body.build = vh =>
                {
                    if (ln.count < 2) return;
                    Line(vh, ln.cut, ln.count, core + ed, dark, 1);
                    Line(vh, ln.cut, ln.count, core, gold, 1);
                    Line(vh, ln.cut, ln.count, Mathf.Max(1, core * 0.3f), hot, 0.5f);
                    // studs where the link meets each card (the far one once the arc has reached it)
                    Diamond(vh, ln.pts[0], stud + ed, dark); Diamond(vh, ln.pts[0], stud, gold);
                    if (ln.grow >= 1) { var e = ln.pts[ln.pts.Length - 1]; Diamond(vh, e, stud + ed, dark); Diamond(vh, e, stud, gold); }
                    if (ln.clasp > 0)
                    {
                        // the clasp: a small sun compass at the top of the arc, popping in as the arc passes it
                        var m = ln.At(0.5f); float s = cl * ln.clasp;
                        Diamond(vh, m, s + ed, dark); Diamond(vh, m, s, gold); Diamond(vh, m, s * 0.45f, hot);
                    }
                };
                ln.bead = KindsBKit.Child(ln.root, FxShape.Glow, a, Vector2.one * u.linkBead, Fx.Hdr(u.goldHot, 0), FxMat.Add(1f));
                return ln;
            }

            static void Diamond(VertexHelper vh, Vector2 c, float r, Color32 col)
            {
                int s = vh.currentVertCount;
                vh.AddVert(c + new Vector2(0, r), col, Vector4.zero); vh.AddVert(c + new Vector2(r * 0.8f, 0), col, Vector4.zero);
                vh.AddVert(c + new Vector2(0, -r), col, Vector4.zero); vh.AddVert(c + new Vector2(-r * 0.8f, 0), col, Vector4.zero);
                vh.AddTriangle(s, s + 1, s + 2); vh.AddTriangle(s, s + 2, s + 3);
            }

            /// <summary>Grow (0..1 along the arc), alpha, and the bead's place along the arc (outside 0..1 hides it).</summary>
            public void Set(float growNow, float alpha, float beadAt)
            {
                growNow = Mathf.Clamp01(growNow);
                float claspNow = Ease.OutBack(Ease.Win(growNow, 0.45f, 0.75f), 2.2f);
                if (!Mathf.Approximately(growNow, grow) || !Mathf.Approximately(claspNow, clasp))
                {
                    grow = growNow; clasp = claspNow;
                    float f = grow * (pts.Length - 1);
                    int k = Mathf.FloorToInt(f);
                    count = 0;
                    for (int i = 0; i <= k && i < pts.Length; i++) cut[count++] = pts[i];
                    if (k < pts.Length - 1 && f - k > 1e-4f) cut[count++] = Vector2.Lerp(pts[k], pts[k + 1], f - k);
                    glow.SetVerticesDirty(); body.SetVerticesDirty();
                }
                var a = Mathf.Clamp01(alpha);
                glow.color = Fx.Hdr(glowCol, glowAlpha * a);
                body.color = new Color(1, 1, 1, a);
                bool show = beadAt >= 0 && beadAt <= 1 && beadAt <= grow;
                bead.rectTransform.anchoredPosition = At(beadAt);
                var bc = bead.color; bc.a = show ? a * Mathf.Sin(Mathf.Clamp01(beadAt) * Mathf.PI) : 0; bead.color = bc;
            }
        }
    }
}
