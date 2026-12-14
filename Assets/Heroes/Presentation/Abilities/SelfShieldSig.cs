using System;
using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// A UI graphic whose mesh is built in code by <see cref="build"/>, with per-vertex colour and an optional texture.
    /// Bulwark uses it for shapes the kit has no sprite for: the tower shield, the broken-topped sandstone slabs, their amber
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
    /// shield (a sandstone face with a radial shade under an arched top, a #C8901E rim with a dark edge, a carved sun
    /// compass and amber cracks), the sandstone slabs that rise round it (broken tops, a stone rim, a soft shadow and
    /// amber cracks), and the guard link, a short gold arc across the gap from his card to a neighbour he protects, with
    /// a chevron at the neighbour's end. When the hero has a -char plate, the shield face is the shield cut from it (its
    /// slanted outline mapped onto the upright code shield, edges feathered by vertex alpha). The slabs no longer sample
    /// the -fx plate: its baked lemon cracks could not be recoloured, so the slabs are code stone with code cracks.
    /// Bodies are alpha blended; the only additive parts are the soft crack and link glows, kept at alpha 0.6 or less.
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

        /// <summary>A star shaped polygon as a fan from <paramref name="mid"/>, a colour per vertex from <paramref name="col"/>.</summary>
        static void Fan(VertexHelper vh, List<Vector2> poly, Vector2 mid, Func<Vector2, Color32> col)
        {
            if (poly.Count < 3) return;
            int start = vh.currentVertCount;
            vh.AddVert(mid, col(mid), Vector4.zero);
            foreach (var p in poly) vh.AddVert(p, col(p), Vector4.zero);
            for (int i = 0; i < poly.Count; i++) vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % poly.Count);
        }

        /// <summary>A convex polygon as a fan from its centroid.</summary>
        static void Fan(VertexHelper vh, List<Vector2> poly, Func<Vector2, Color32> col)
        {
            var mid = Vector2.zero; foreach (var p in poly) mid += p; mid /= Mathf.Max(1, poly.Count);
            Fan(vh, poly, mid, col);
        }

        /// <summary>
        /// The polygon pushed out <paramref name="d"/> px along its corner normals (counter-clockwise order, y up), the
        /// miter capped at 2.5 d so a sharp broken top does not spike; points are kept at or above <paramref name="floor"/>.
        /// </summary>
        static List<Vector2> Grow(List<Vector2> p, float d, float floor, Vector2 shift = default)
        {
            int n = p.Count; var r = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                Vector2 a = p[(i - 1 + n) % n], b = p[i], c = p[(i + 1) % n];
                var e1 = (b - a).normalized; var e2 = (c - b).normalized;
                var n1 = new Vector2(e1.y, -e1.x); var n2 = new Vector2(e2.y, -e2.x);
                float den = 1 + Vector2.Dot(n1, n2);
                var off = den > 0.05f ? (n1 + n2) / den * d : (n1 + n2).normalized * d;
                if (off.magnitude > 2.5f * d) off = off.normalized * 2.5f * d;
                var q = b + off + shift; if (q.y < floor) q.y = floor;
                r.Add(q);
            }
            return r;
        }

        /// <summary>A filled polygon with a soft border: <paramref name="inner"/> at full colour fading to nothing at <paramref name="outer"/> (same point count).</summary>
        static void Halo(VertexHelper vh, List<Vector2> inner, List<Vector2> outer, Vector2 mid, Color32 col)
        {
            Fan(vh, inner, mid, _ => col);
            var clear = new Color32(col.r, col.g, col.b, 0);
            int s = vh.currentVertCount, n = inner.Count;
            for (int i = 0; i < n; i++) { vh.AddVert(inner[i], col, Vector4.zero); vh.AddVert(outer[i], clear, Vector4.zero); }
            for (int i = 0; i < n; i++)
            {
                int k = s + i * 2, m = s + ((i + 1) % n) * 2;
                vh.AddTriangle(k, k + 1, m + 1); vh.AddTriangle(k, m + 1, m);
            }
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

        /// <summary>The crack strokes: a thin dark bed under the amber core (alpha blended, no pale centre line, so it never reads lemon).</summary>
        static void CrackLines(VertexHelper vh, List<Vector2[]> cracks, float coreHalf, Color32 core, Color32 dark)
        {
            foreach (var c in cracks) Line(vh, c, c.Length, coreHalf + 1.5f, dark, 0.6f, 0.3f);
            foreach (var c in cracks) Line(vh, c, c.Length, coreHalf, core, 1, 0.3f);
        }

        /// <summary>A single pulse: 0 before <paramref name="at"/>, up to 1 and back down once over <paramref name="len"/> seconds.</summary>
        public static float Pulse(float t, float at, float len)
        {
            if (t < at || len <= 0) return 0;
            float f = (t - at) / len;
            return f >= 1 ? 0 : Mathf.Sin(f * Mathf.PI);
        }

        /// <summary>
        /// The band between two closed outlines with the same point count (<paramref name="outer"/> round
        /// <paramref name="inner"/>), so a rim does not lie over the face: when the shield dims, each pixel is covered by
        /// one layer only and the dim alpha is the alpha seen.
        /// </summary>
        static void Band(VertexHelper vh, List<Vector2> outer, List<Vector2> inner, Color32 col)
        {
            int s = vh.currentVertCount, n = Mathf.Min(outer.Count, inner.Count);
            for (int i = 0; i < n; i++) { vh.AddVert(outer[i], col, Vector4.zero); vh.AddVert(inner[i], col, Vector4.zero); }
            for (int i = 0; i < n; i++)
            {
                int k = s + i * 2, m = s + ((i + 1) % n) * 2;
                vh.AddTriangle(k, m, m + 1); vh.AddTriangle(k, m + 1, k + 1);
            }
        }

        // ------------------------------------------------------------------ the tower shield

        /// <summary>
        /// Orrin's tower shield, bottom centre at the container origin. <see cref="Set"/> each frame with the body alpha,
        /// the rim flare (0 rest, 1 white-gold at the slam) and the crack glow (1 = crackGlowAlpha, more in the slam pulse).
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
                sh.trimRest = u.shieldRim; sh.trimHot = u.goldHot; sh.glowCol = u.crackGlow; sh.glowMax = u.crackGlowAlpha;

                // dark edge, then the rim, then the face: three arches nested without overlap (the edge and rim are
                // bands between them), so the dimmed shield shows its dim alpha and not three layers stacked
                var edgePoly = Outline(w + 2 * (rim + ed), h + rim + ed, arch + (rim + ed) * 0.5f, -(rim + ed));
                var trimPoly = Outline(w + 2 * rim, h + rim, arch + rim * 0.5f, -rim);
                var facePoly = Outline(w, h, arch, 0);
                sh.edge = SelfShieldMesh.Make(sh.root, FxMat.Alpha());
                var edgeCol = C(u.goldDeep);
                sh.edge.build = vh => Band(vh, edgePoly, trimPoly, edgeCol);
                sh.trim = SelfShieldMesh.Make(sh.root, FxMat.Alpha());
                var white = new Color32(255, 255, 255, 255);
                sh.trim.build = vh => Band(vh, trimPoly, facePoly, white);
                // the face: a radial shade, pale sandstone in the middle to dark sand at the rim (a fan from the centre
                // blends the two colours along every spoke)
                sh.face = SelfShieldMesh.Make(sh.root, FxMat.Alpha());
                var faceMid = new Vector2(0, h * 0.5f);
                Color32 fc = C(u.faceCentre), fe = C(u.faceEdge);
                sh.face.build = vh => Fan(vh, facePoly, faceMid, p => p == faceMid ? fc : fe);

                bool painted = charPlate != null && charPlate.texture != null;
                if (painted)
                {
                    // the painted shield: the slanted quad of the -char plate where the shield is, mapped onto the upright
                    // face as a grid, its outer cells fading to nothing so it melts into the code face under it
                    var outer = UnityEngine.Sprites.DataUtility.GetOuterUV(charPlate);
                    Vector2 UV(Vector2 q) => new Vector2(Mathf.Lerp(outer.x, outer.z, q.x), Mathf.Lerp(outer.y, outer.w, q.y));
                    Vector2 bl = UV(u.plateBL), br = UV(u.plateBR), tl = UV(u.plateTL), tr = UV(u.plateTR);
                    float fe2 = Mathf.Clamp(u.plateFeather, 0.01f, 0.5f), inset = u.plateInset, pa = u.plateAlpha;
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
                                float a = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Min(fx, 1 - fx) / fe2)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Min(fy, 1 - fy) / fe2));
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
                    bool Inside(Vector2 p) => Mathf.Abs(p.x) < w / 2 - 5 && p.y > 5 && p.y < ArchTop(p.x, w, h, arch) - 5;
                    foreach (float deg in u.crackAngles)
                    {
                        var from = ec + new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * (r1 + u.emblemSpike * 0.3f);
                        var c = Crack(rng, from, deg, 9, u.crackStep, u.crackJitter, Inside);
                        if (c.Length > 1) cracks.Add(c);
                    }
                }
                var core = C(u.crackCore); var dark = C(u.goldDeep);
                var gold = C(u.goldTrim); var goldShade = C(Color.Lerp(u.goldTrim, u.goldDeep, 0.45f));
                float cw = u.crackWidth * 0.5f;
                // the glow goes under the carved lines, so the alpha blended amber core stays amber on top of it
                float gw = u.crackGlowWidth * 0.5f;
                sh.glow = SelfShieldMesh.Make(sh.root, FxMat.Add(1f));
                var gc = new Color32(255, 255, 255, 255);
                sh.glow.build = vh =>
                {
                    foreach (var c in cracks) Line(vh, c, c.Length, gw, gc, 0, 0.3f);
                    if (!painted) Annulus(vh, ec, r0 - gw * 0.5f, r1 + gw * 0.5f, gc);
                };
                sh.carve = SelfShieldMesh.Make(sh.root, FxMat.Alpha());
                sh.carve.build = vh =>
                {
                    CrackLines(vh, cracks, cw, core, dark);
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
                foreach (var m in new[] { sh.edge, sh.trim, sh.face, sh.plate, sh.carve, sh.glow }) if (m != null) m.SetVerticesDirty();
                return sh;
            }

            public void Set(float alpha, float flare, float glowAmt)
            {
                var a = Mathf.Clamp01(alpha);
                edge.color = new Color(1, 1, 1, a);
                var t = Color.Lerp(trimRest, trimHot, Mathf.Clamp01(flare)); t.a = a; trim.color = t;
                // the painted face lies over the code face: each takes the alpha that, stacked, comes to a
                float fa = plate != null ? 1 - Mathf.Sqrt(1 - a) : a;
                face.color = new Color(1, 1, 1, fa);
                if (plate != null) plate.color = new Color(1, 1, 1, fa);
                carve.color = new Color(1, 1, 1, a);
                glow.color = Fx.Hdr(glowCol, a * Mathf.Clamp01(glowMax * Mathf.Max(0, glowAmt)));
            }
        }

        // ------------------------------------------------------------------ the slabs

        /// <summary>
        /// One sandstone slab, bottom centre at the container origin: a block with a broken top of four points, higher
        /// next to the shield and lower on its <paramref name="outward"/> side (+1 right, -1 left), so the wall steps down
        /// away from the shield. Under it a soft shadow; round its sides and top a dark edge and a stone rim; a sand face
        /// shaded dark at the foot to sunlit at the top, a sunlit lip along the broken top and two amber cracks with a
        /// soft additive glow. The bottom has no rim: it stands on the floor.
        /// </summary>
        public sealed class Slab
        {
            public RectTransform root;
            SelfShieldMesh shadow, edge, rim, face, carve, glow;
            Color rimRest, rimHot, glowCol; float glowMax, shadowMax;

            public static Slab Build(RectTransform parent, Vector2 size, float outward, Vector4 topShares, int seed, SelfShieldTuning u)
            {
                var sl = new Slab { root = Node(parent, "BulwarkSlab") };
                sl.rimRest = u.slabRim; sl.rimHot = Color.Lerp(u.slabRim, u.goldHot, 0.6f); sl.glowCol = u.crackGlow; sl.glowMax = u.crackGlowAlpha; sl.shadowMax = u.slabShadowAlpha;
                float w = size.x, h = size.y, o = outward >= 0 ? 1 : -1;
                var rng = new System.Random(seed);
                float J() => (float)(rng.NextDouble() * 2 - 1);

                // the broken top, from the shield side (inner) to the outer side; the two middle points wander a little
                var shares = new[] { topShares.x, topShares.y, topShares.z, topShares.w };
                var top = new Vector2[4];
                for (int i = 0; i < 4; i++)
                {
                    float f = i / 3f;                                   // 0 inner edge .. 1 outer edge
                    float x = o * Mathf.Lerp(-w / 2, w / 2, f);
                    float sh = shares[i];
                    if (i == 1 || i == 2) { x += J() * w * 0.07f; sh += J() * u.topJitter; }
                    top[i] = new Vector2(x, h * Mathf.Clamp(sh, 0.2f, 1f));
                }
                // counter-clockwise outline (y up): bottom left, bottom right, then the top from right to left
                var poly = new List<Vector2> { new Vector2(-w / 2, 0), new Vector2(w / 2, 0) };
                if (o > 0) for (int i = 3; i >= 0; i--) poly.Add(top[i]);
                else for (int i = 0; i < 4; i++) poly.Add(top[i]);
                var mid = new Vector2(0, h * 0.35f);

                float rimPx = u.slabRimWidth, edgePx = u.slabEdge;
                var rimPoly = Grow(poly, rimPx, 0);
                var edgePoly = Grow(poly, rimPx + edgePx, 0);
                var shift = new Vector2(o * u.slabShadowOffset.x, u.slabShadowOffset.y);
                var shadowIn = Grow(poly, rimPx + edgePx, 0, shift);
                var shadowOut = Grow(poly, rimPx + edgePx + u.slabShadow, 0, shift);

                var dark = C(u.goldDeep); var white = new Color32(255, 255, 255, 255);
                sl.shadow = SelfShieldMesh.Make(sl.root, FxMat.Alpha());
                var black = new Color32(0, 0, 0, 255);
                sl.shadow.build = vh => Halo(vh, shadowIn, shadowOut, mid + shift, black);
                sl.edge = SelfShieldMesh.Make(sl.root, FxMat.Alpha());
                sl.edge.build = vh => Fan(vh, edgePoly, mid, _ => dark);
                sl.rim = SelfShieldMesh.Make(sl.root, FxMat.Alpha());
                sl.rim.build = vh => Fan(vh, rimPoly, mid, _ => white);

                Color lit = u.sandLit, lo = Color.Lerp(u.sand, u.sandDark, 0.45f);
                var litLip = C(Color.Lerp(u.sandLit, u.sunWhite, 0.35f));
                var lip = new Vector2[4];
                for (int i = 0; i < 4; i++) lip[i] = top[i] + Vector2.down * (u.slabLip * 0.5f + 1);
                sl.face = SelfShieldMesh.Make(sl.root, FxMat.Alpha());
                sl.face.build = vh =>
                {
                    Fan(vh, poly, mid, p => C(Color.Lerp(lo, lit, Mathf.Clamp01(p.y / h))));
                    Line(vh, lip, 4, u.slabLip * 0.5f, litLip, 0.5f);
                };

                // two cracks: down from the high point next to the shield, and across the lower outer part
                var sorted = (Vector2[])top.Clone(); Array.Sort(sorted, (p, q) => p.x.CompareTo(q.x));
                float TopAt(float x)
                {
                    // the broken top's height at x, by straight lines between its points
                    if (x <= sorted[0].x) return sorted[0].y;
                    for (int i = 0; i < 3; i++)
                        if (x <= sorted[i + 1].x) return Mathf.Lerp(sorted[i].y, sorted[i + 1].y, (x - sorted[i].x) / Mathf.Max(0.01f, sorted[i + 1].x - sorted[i].x));
                    return sorted[3].y;
                }
                bool Inside(Vector2 p) => p.y > 4 && Mathf.Abs(p.x) < w / 2 - 4 && p.y < TopAt(p.x) - u.slabLip - 2;
                var cracks = new List<Vector2[]>
                {
                    Crack(rng, new Vector2(top[1].x, top[1].y - u.slabLip - 4), -90 + o * 10, 10, u.crackStep * 0.8f, u.crackJitter, Inside),
                    Crack(rng, new Vector2(o * w * 0.15f, h * 0.5f), -90 + o * 35, 7, u.crackStep * 0.8f, u.crackJitter, Inside),
                };
                cracks.RemoveAll(c => c.Length < 2);
                var core = C(u.crackCore); float cw = u.crackWidth * 0.5f;
                // the glow goes under the carved lines, so the amber core stays amber on top of it
                float gw = u.crackGlowWidth * 0.5f;
                sl.glow = SelfShieldMesh.Make(sl.root, FxMat.Add(1f));
                sl.glow.build = vh => { foreach (var c in cracks) Line(vh, c, c.Length, gw, white, 0, 0.3f); };
                sl.carve = SelfShieldMesh.Make(sl.root, FxMat.Alpha());
                sl.carve.build = vh => CrackLines(vh, cracks, cw, core, dark);
                foreach (var m in new[] { sl.shadow, sl.edge, sl.rim, sl.face, sl.carve, sl.glow }) m.SetVerticesDirty();
                return sl;
            }

            /// <summary>Body alpha, rim flare (0..1) and crack glow (1 = crackGlowAlpha, more in the pulse).</summary>
            public void Set(float alpha, float flare, float glowAmt)
            {
                var a = Mathf.Clamp01(alpha);
                shadow.color = new Color(1, 1, 1, a * shadowMax);
                edge.color = new Color(1, 1, 1, a);
                var t = Color.Lerp(rimRest, rimHot, Mathf.Clamp01(flare)); t.a = a; rim.color = t;
                face.color = new Color(1, 1, 1, a);
                carve.color = new Color(1, 1, 1, a);
                glow.color = Fx.Hdr(glowCol, a * Mathf.Clamp01(glowMax * Mathf.Max(0, glowAmt)));
            }
        }

        // ------------------------------------------------------------------ the guard link

        /// <summary>
        /// The guard link: a low gold arc across the gap between Orrin's card (<paramref name="a"/>) and a neighbour's
        /// (<paramref name="b"/>), rising <paramref name="rise"/> px at its middle: a 6 px gold line with a thin dark edge
        /// over a soft additive glow, a stud at Orrin's end, a small clasp at the top and a chevron at the neighbour's end
        /// pointing at the hero it guards. Grows from Orrin's end; a bead of light can run along it. Positions are in the
        /// parent's local space.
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
                var dark = C(u.goldDeep); var gold = C(u.linkCore); var hot = C(u.goldHot); var white = new Color32(255, 255, 255, 255);
                float core = u.linkWidth * 0.5f, ed = u.linkEdge, gw = u.linkGlowWidth * 0.5f + core, stud = u.linkStud * 0.5f, cl = u.linkClasp * 0.5f;
                var chev = u.linkChevron;
                ln.glow = SelfShieldMesh.Make(ln.root, FxMat.Add(1f));
                ln.glow.build = vh => Line(vh, ln.cut, ln.count, gw, white, 0);
                ln.body = SelfShieldMesh.Make(ln.root, FxMat.Alpha());
                ln.body.build = vh =>
                {
                    if (ln.count < 2) return;
                    Line(vh, ln.cut, ln.count, core + ed, dark, 1);
                    Line(vh, ln.cut, ln.count, core, gold, 1);
                    Diamond(vh, ln.pts[0], stud + ed, dark); Diamond(vh, ln.pts[0], stud, gold);
                    if (ln.grow >= 1)
                    {
                        // the chevron at the neighbour's end, along the arc's last direction
                        var e = ln.pts[ln.pts.Length - 1]; var dir = (e - ln.pts[ln.pts.Length - 3]).normalized;
                        Chevron(vh, e, dir, chev.x + ed * 2, chev.y * 0.5f + ed * 1.5f, dark);
                        Chevron(vh, e, dir, chev.x, chev.y * 0.5f, gold);
                    }
                    if (ln.clasp > 0)
                    {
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

            /// <summary>An arrow head centred on <paramref name="c"/> pointing along <paramref name="dir"/>, <paramref name="len"/> long and 2 x <paramref name="half"/> wide, notched at the back.</summary>
            internal static void Chevron(VertexHelper vh, Vector2 c, Vector2 dir, float len, float half, Color32 col)
            {
                var n = new Vector2(-dir.y, dir.x);
                var tip = c + dir * len * 0.55f; var back = c - dir * len * 0.45f; var notch = c - dir * len * 0.1f;
                int s = vh.currentVertCount;
                vh.AddVert(tip, col, Vector4.zero); vh.AddVert(back + n * half, col, Vector4.zero);
                vh.AddVert(notch, col, Vector4.zero); vh.AddVert(back - n * half, col, Vector4.zero);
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
                var bc = bead.color; bc.a = show ? a * 0.8f * Mathf.Sin(Mathf.Clamp01(beadAt) * Mathf.PI) : 0; bead.color = bc;
            }
        }

        // ------------------------------------------------------------------ the guard wings

        static Sprite halfGlow;

        /// <summary>The upper half of the Glow sprite, pivot at its bottom centre: a half dome that sits on a card top.</summary>
        static Sprite HalfGlow()
        {
            if (halfGlow != null) return halfGlow;
            var g = FxTex.Get(FxShape.Glow);
            if (g == null || g.texture == null) return g;
            var r = g.rect;
            halfGlow = Sprite.Create(g.texture, new Rect(r.x, r.y + r.height * 0.5f, r.width, r.height * 0.5f), new Vector2(0.5f, 0), Mathf.Max(1f, g.pixelsPerUnit));
            return halfGlow;
        }

        /// <summary>Direction to degrees, 0 when the direction is almost zero.</summary>
        static float Angle(Vector2 d) => d.sqrMagnitude < 1e-6f ? 0 : Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;

        /// <summary>
        /// A guard wing: a thick stone arc from the shield's shoulder to above a neighbour's card top, three strips (a wide
        /// additive light, a dark edge, the sand body), a half dome of gold light on the neighbour's card top and a chevron at
        /// the arc's end. The strips and the dome are in play px under an anchored group; the chevron is a mesh in the
        /// shield group's own space (origin at the card centre x). It grows from the shield end.
        /// </summary>
        public sealed class Wing
        {
            SiphonSig.Strip light, edge, body;
            Image dome;
            SelfShieldMesh chev;
            readonly Vector2[] pts;
            float relX;
            bool chevOn;
            Color lightCol, edgeCol, bodyCol, domeCol, gold, dark;
            float lightW, edgeW, bodyW, ed, lightA, bodyA, domeA;
            Vector2 chevSize;

            /// <summary>The wing's middle point (play px).</summary>
            public Vector2 Mid => pts[pts.Length / 2];

            public static Wing Build(RectTransform abs, RectTransform rel, Vector2 a, Vector2 b, float cardX, SelfShieldTuning u)
            {
                int n = Mathf.Max(4, u.wingSamples);
                var w = new Wing(n) { relX = cardX };
                // a quadratic arc whose middle sits wingRaise px above the chord's middle (the control is twice that)
                var ctl = (a + b) * 0.5f + Vector2.up * u.wingRaise * 2;
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / (n - 1);
                    w.pts[i] = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * ctl + t * t * b;
                }
                w.lightCol = u.wingLightColour; w.edgeCol = u.wingEdgeColour; w.bodyCol = u.wingBodyColour; w.domeCol = u.domeColour;
                w.gold = u.linkCore; w.dark = u.goldDeep; w.ed = u.linkEdge; w.chevSize = u.linkChevron;
                w.lightA = u.wingLightAlpha; w.bodyA = u.wingBodyAlpha; w.domeA = u.domeAlpha;
                w.lightW = u.wingLightWidth; w.edgeW = u.wingEdgeWidth; w.bodyW = u.wingBodyWidth;
                w.light = SiphonSig.NewStrip(abs, FxMat.Add(1f), n);
                w.edge = SiphonSig.NewStrip(abs, FxMat.Alpha(), n);
                w.body = SiphonSig.NewStrip(abs, FxMat.Alpha(), n);
                w.dome = SiphonSig.Part(abs, HalfGlow(), new Vector2(b.x, u.slamFloor), u.domeSize, new Color(w.domeCol.r, w.domeCol.g, w.domeCol.b, 0), FxMat.Alpha());
                w.dome.rectTransform.pivot = new Vector2(0.5f, 0);
                w.dome.rectTransform.anchoredPosition = new Vector2(b.x, u.slamFloor);
                w.chev = SelfShieldMesh.Make(rel, FxMat.Alpha());
                var end = b; var dir = b - w.pts[n - 3];
                dir = dir.sqrMagnitude < 1e-6f ? Vector2.down : dir.normalized;
                w.chev.build = vh =>
                {
                    if (!w.chevOn) return;
                    var e = end - new Vector2(w.relX, 0);
                    Link.Chevron(vh, e, dir, w.chevSize.x + w.ed * 2, w.chevSize.y * 0.5f + w.ed * 1.5f, C(w.dark));
                    Link.Chevron(vh, e, dir, w.chevSize.x, w.chevSize.y * 0.5f, C(w.gold));
                };
                return w;
            }

            Wing(int n) { pts = new Vector2[n]; }

            /// <summary>Grow (0..1 along the arc), alpha share of the wing (the fade), strength of the dome (0..1).</summary>
            public void Set(float grow, float alpha, float domeAmt)
            {
                int n = pts.Length;
                grow = Mathf.Clamp01(grow);
                float f = grow * (n - 1);
                int k = Mathf.Min(Mathf.FloorToInt(f), n - 1);
                int count = 0;
                float a = Mathf.Clamp01(alpha);
                var strips = new[] { light, edge, body };
                for (int i = 0; i <= k; i++) { AddSample(count, pts[i], a); count++; }
                if (k < n - 1 && f - k > 1e-4f) { AddSample(count, Vector2.Lerp(pts[k], pts[k + 1], f - k), a); count++; }
                foreach (var st in strips) { st.count = count < 2 ? 0 : count; st.SetVerticesDirty(); }
                bool on = grow >= 1 && a > 0;
                if (on != chevOn) { chevOn = on; chev.SetVerticesDirty(); }
                chev.color = new Color(1, 1, 1, a);
                dome.color = new Color(domeCol.r, domeCol.g, domeCol.b, Mathf.Clamp01(domeA * Mathf.Clamp01(domeAmt) * a));
            }

            void AddSample(int slot, Vector2 p, float a)
            {
                light.Set(slot, p, lightW, Fx.Hdr(lightCol, lightA * a));
                edge.Set(slot, p, edgeW, Fx.Hdr(edgeCol, bodyA * a));
                body.Set(slot, p, bodyW, Fx.Hdr(bodyCol, bodyA * a));
            }
        }

        // ------------------------------------------------------------------ the redirected boss shards

        /// <summary>
        /// A boss shard that the guard takes: it falls from <c>from</c> straight down to a spot just over the neighbour's
        /// dome (0.08 s), glances off it and runs along the wing (a quadratic Bezier through <c>via</c>, the wing's middle
        /// as control) into the shield centre <c>to</c> (0.1 s). Alpha blended body with an additive head. Hidden before
        /// <c>t0</c> and after it arrives; <see cref="ArriveAt"/> is the arrival time on the cutscene timeline.
        /// </summary>
        public sealed class Redirect
        {
            readonly Image shard, head;
            readonly Vector2 from, glance, via, to;
            readonly float t0, drop, run, alpha, headAlpha, len;
            readonly Color shardCol, headCol;

            public float ArriveAt => t0 + drop + run;

            public Redirect(RectTransform group, Vector2 from, Vector2 via, Vector2 to, float t0, SelfShieldTuning u)
            {
                this.from = from; this.via = via; this.to = to; this.t0 = t0;
                glance = new Vector2(from.x, u.slamFloor + u.shardLand);
                drop = Mathf.Max(1e-4f, u.shardDropTime); run = Mathf.Max(1e-4f, u.shardRunTime);
                shardCol = u.shardColour; headCol = u.shardHeadColour; alpha = u.shardAlpha; headAlpha = u.shardHeadAlpha;
                len = u.shardSize.x;
                shard = SiphonSig.Part(group, FxTex.Get(FxShape.Spark), from, u.shardSize, new Color(shardCol.r, shardCol.g, shardCol.b, 0), FxMat.Alpha());
                head = SiphonSig.Part(group, FxTex.Get(FxShape.Glow), from, Vector2.one * u.shardHeadSize, new Color(headCol.r, headCol.g, headCol.b, 0), FxMat.Add(1f));
            }

            /// <summary>The position and direction at timeline second <paramref name="t"/> (a shard on its way).</summary>
            void At(float t, out Vector2 pos, out Vector2 dir)
            {
                float since = t - t0;
                if (since < drop)
                {
                    float k = Ease.InQuad(Mathf.Clamp01(since / drop));
                    pos = Vector2.Lerp(from, glance, k); dir = glance - from;
                }
                else
                {
                    float k = Ease.InQuad(Mathf.Clamp01((since - drop) / run));
                    float m = 1 - k;
                    pos = m * m * glance + 2 * m * k * via + k * k * to;
                    dir = 2 * m * (via - glance) + 2 * k * (to - via);
                }
            }

            public void Set(float t, float fade)
            {
                bool live = t >= t0 && t < ArriveAt;
                if (!live)
                {
                    shard.color = new Color(shardCol.r, shardCol.g, shardCol.b, 0);
                    head.color = new Color(headCol.r, headCol.g, headCol.b, 0);
                    return;
                }
                At(t, out var pos, out var dir);
                float ang = Angle(dir);
                var fwd = dir.sqrMagnitude < 1e-6f ? Vector2.down : dir.normalized;
                shard.rectTransform.anchoredPosition = pos; shard.rectTransform.localRotation = Quaternion.Euler(0, 0, ang);
                head.rectTransform.anchoredPosition = pos + fwd * len * 0.35f;
                float a = Mathf.Clamp01(fade);
                shard.color = new Color(shardCol.r, shardCol.g, shardCol.b, alpha * a);
                head.color = new Color(headCol.r, headCol.g, headCol.b, headAlpha * a);
            }
        }

        // ------------------------------------------------------------------ the card shake

        /// <summary>
        /// Shakes a hero card at the slam by adding an offset to its position after the HUD has posed it this frame
        /// (HeroesGame sets the card position in Update; this runs in LateUpdate). It takes back last frame's offset only
        /// when the card is still where it left it, so it never drifts whether or not the HUD re-posed the card, and it
        /// takes the offset back when the payoff is destroyed. The offset comes from <see cref="offset"/> (zero = still).
        /// </summary>
        public sealed class CardShake : MonoBehaviour
        {
            public RectTransform card;
            public Func<Vector2> offset;
            Vector2 applied, lastSet; bool has;

            void LateUpdate()
            {
                if (card == null || offset == null) return;
                var p = card.anchoredPosition;
                if (has && p == lastSet) p -= applied;
                applied = offset();
                p += applied;
                card.anchoredPosition = p; lastSet = p; has = true;
            }

            void OnDestroy()
            {
                if (card != null && has && card.anchoredPosition == lastSet) card.anchoredPosition -= applied;
                has = false;
            }
        }
    }
}
