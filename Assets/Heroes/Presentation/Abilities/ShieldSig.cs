using System;
using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// A UI graphic whose mesh is built in code by <see cref="build"/>, with per-vertex colour and an optional texture.
    /// Bark Ward uses it for shapes the kit has no sprite for: tapered wobbly bark strips, curved roots, a jagged bark
    /// chunk, and the painted plate with a top that fades out by vertex alpha (the kit shader has no clip rect and the
    /// art is not readable, so this is the one way to feather it). Coordinates are the parent's local space.
    /// </summary>
    sealed class ShieldMesh : MaskableGraphic
    {
        public Texture tex;
        public Action<VertexHelper> build;
        public override Texture mainTexture => tex != null ? tex : s_WhiteTexture;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            build?.Invoke(vh);
            // a graphic's colour only reaches the screen through its vertices: tint every vertex by it, so fades and tints work
            var tint = color; var v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                Color c = v.color; v.color = new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a * tint.a);
                vh.SetUIVertex(v, i);
            }
        }

        public static ShieldMesh Make(RectTransform parent, Material mat, Texture tex = null)
        {
            var go = new GameObject("shieldmesh", typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero; rt.sizeDelta = Vector2.zero;
            var m = go.AddComponent<ShieldMesh>();
            m.tex = tex; m.material = mat; m.raycastTarget = false; m.color = new Color(1, 1, 1, 0);
            return m;
        }
    }

    /// <summary>
    /// Code-drawn pieces of Bark Ward (Shield.cs): the bark frame round a card (four tapered strips with a dark edge and
    /// a moss line outside), the curved roots, the thrown slab (cut from the top arc of the painted -fx ring, or a jagged
    /// bark chunk with no art), and the ward plate over the card row (the painted bark ring with its top feathered out
    /// below the board, over a moss oval that stands on its own). Every piece is a child of an FxItem group the caller
    /// owns, so the shot cleans it up.
    /// </summary>
    static class ShieldSig
    {
        // ------------------------------------------------------------------ mesh helpers

        /// <summary>
        /// A band along the polyline <paramref name="p"/> (first <paramref name="n"/> points) with width <paramref name="w"/>
        /// per point. It spans from <c>a0 + a1 * w</c> to <c>b0 + b1 * w</c> along the left normal, so the same points give
        /// the body, a wider edge behind it, or a thin line off to one side.
        /// </summary>
        static void Band(VertexHelper vh, Vector2[] p, float[] w, int n, Color32 c, float a0, float a1, float b0, float b1)
        {
            if (n < 2) return;
            int start = vh.currentVertCount;
            for (int i = 0; i < n; i++)
            {
                var t = p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)];
                if (t.sqrMagnitude < 1e-6f) t = Vector2.up;
                t.Normalize();
                var nrm = new Vector2(-t.y, t.x);
                vh.AddVert(p[i] + nrm * (a0 + a1 * w[i]), c, Vector4.zero);
                vh.AddVert(p[i] + nrm * (b0 + b1 * w[i]), c, Vector4.zero);
            }
            for (int i = 0; i < n - 1; i++)
            {
                int k = start + i * 2;
                vh.AddTriangle(k, k + 1, k + 3);
                vh.AddTriangle(k, k + 3, k + 2);
            }
        }

        /// <summary>Copies the first <paramref name="grow"/> (0..1) of a sampled curve into dst, ending on an in-between point. Returns the count.</summary>
        static int Trim(Vector2[] src, float[] wsrc, float grow, Vector2[] dst, float[] wdst)
        {
            int n = src.Length;
            float f = Mathf.Clamp01(grow) * (n - 1);
            int k = Mathf.FloorToInt(f);
            for (int i = 0; i <= k && i < n; i++) { dst[i] = src[i]; wdst[i] = wsrc[i]; }
            int cnt = Mathf.Min(k + 1, n);
            if (k < n - 1 && f - k > 1e-4f)
            {
                float u = f - k;
                dst[cnt] = Vector2.Lerp(src[k], src[k + 1], u); wdst[cnt] = Mathf.Lerp(wsrc[k], wsrc[k + 1], u); cnt++;
            }
            return cnt;
        }

        static Color32 C(Color c) => new Color(c.r, c.g, c.b, 1);

        // ------------------------------------------------------------------ bark frame

        /// <summary>
        /// The bark frame round one card: six strips (bottom halves from the middle out, the two sides from the bottom
        /// corner up, top halves from the middle out), each 22 px at its base and 8 px at the corner, with a sine wobble,
        /// a dark edge and a moss line on the outside. A second mesh lays the sap tint over the bottom and the sides below
        /// the name and HP. Call <see cref="Set"/> each frame.
        /// </summary>
        public sealed class Frame
        {
            sealed class Strip { public Vector2[] p; public float[] w; public float side; public float grow = -1; public int part; }
            readonly List<Strip> strips = new List<Strip>();
            ShieldMesh bark, cover;
            float coverY, swell = -1;
            Vector2[] tp; float[] tw;

            public static Frame Build(RectTransform parent, Vector2 c, ShieldTuning k, int seed)
            {
                var f = new Frame();
                var half = k.frameSize * 0.5f;
                float phase = seed * 1.37f;
                void Add(Vector2 a, Vector2 b, Vector2 outward, int part)
                {
                    float len = (b - a).magnitude;
                    int n = Mathf.Max(4, Mathf.CeilToInt(len / 12f) + 1);
                    var s = new Strip { p = new Vector2[n], w = new float[n], part = part };
                    for (int i = 0; i < n; i++)
                    {
                        float u = (float)i / (n - 1);
                        float d = u * len;
                        s.p[i] = Vector2.Lerp(a, b, u) + outward * k.frameWobble * Mathf.Sin(d / Mathf.Max(1, k.frameWave) * Mathf.PI * 2 + phase + part);
                        s.w[i] = Mathf.Lerp(k.frameBase, k.frameTip, u);
                    }
                    var dir = (s.p[1] - s.p[0]).normalized;
                    s.side = Vector2.Dot(new Vector2(-dir.y, dir.x), outward) >= 0 ? 1 : -1;
                    f.strips.Add(s);
                }
                Vector2 bl = c + new Vector2(-half.x, -half.y), br = c + new Vector2(half.x, -half.y);
                Vector2 tl = c + new Vector2(-half.x, half.y), tr = c + new Vector2(half.x, half.y);
                Vector2 bm = c + new Vector2(0, -half.y), tm = c + new Vector2(0, half.y);
                Add(bm, bl, Vector2.down, 0); Add(bm, br, Vector2.down, 0);
                Add(bl, tl, Vector2.left, 1);
                Add(br, tr, Vector2.right, 2);
                Add(tm, tl, Vector2.up, 3); Add(tm, tr, Vector2.up, 3);
                int max = 0; foreach (var s in f.strips) max = Mathf.Max(max, s.p.Length + 1);
                f.tp = new Vector2[max]; f.tw = new float[max];
                f.coverY = c.y + half.y - k.coverTop;

                var edge = C(k.frameEdge); var body = C(k.frameBark); var moss = C(k.frameMoss);
                float e = k.frameEdgePx, m = k.frameMossPx;
                f.bark = ShieldMesh.Make(parent, FxMat.Alpha());
                f.bark.build = vh =>
                {
                    float sw = Mathf.Max(1, f.swell);
                    // moss lines first, then every edge, then every body, so the corners join cleanly
                    foreach (var s in f.strips)
                    {
                        int n = f.Get(s, sw); if (n < 2) continue;
                        if (s.side > 0) Band(vh, f.tp, f.tw, n, moss, e, 0.5f, e + m, 0.5f);
                        else Band(vh, f.tp, f.tw, n, moss, -e - m, -0.5f, -e, -0.5f);
                    }
                    foreach (var s in f.strips) { int n = f.Get(s, sw); Band(vh, f.tp, f.tw, n, edge, -e, -0.5f, e, 0.5f); }
                    foreach (var s in f.strips) { int n = f.Get(s, sw); Band(vh, f.tp, f.tw, n, body, 0, -0.5f, 0, 0.5f); }
                };
                f.cover = ShieldMesh.Make(parent, FxMat.Alpha());
                f.cover.build = vh =>
                {
                    float sw = Mathf.Max(1, f.swell);
                    var white = new Color32(255, 255, 255, 255);
                    foreach (var s in f.strips)
                    {
                        if (s.part == 3) continue;            // the top strip runs along the name: never tinted
                        int n = f.Get(s, sw);
                        int keep = 0; while (keep < n && f.tp[keep].y <= f.coverY) keep++;
                        Band(vh, f.tp, f.tw, keep, white, 0, -0.5f, 0, 0.5f);
                    }
                };
                return f;
            }

            int Get(Strip s, float swell)
            {
                int n = Trim(s.p, s.w, s.grow, tp, tw);
                if (swell != 1) for (int i = 0; i < n; i++) tw[i] *= swell;
                return n;
            }

            /// <summary>
            /// Grow of each side (bottom, left, right, top; 0..1), width swell (1 = rest), frame alpha, and the sap tint
            /// colour with its alpha.
            /// </summary>
            public void Set(float gBottom, float gLeft, float gRight, float gTop, float swellNow, float a, Color tint)
            {
                bool dirty = !Mathf.Approximately(swellNow, swell);
                foreach (var s in strips)
                {
                    float g = s.part == 0 ? gBottom : s.part == 1 ? gLeft : s.part == 2 ? gRight : gTop;
                    if (!Mathf.Approximately(g, s.grow)) { s.grow = g; dirty = true; }
                }
                swell = swellNow;
                if (dirty) { bark.SetVerticesDirty(); cover.SetVerticesDirty(); }
                bark.color = new Color(1, 1, 1, a);
                cover.color = tint;
            }
        }

        // ------------------------------------------------------------------ roots

        /// <summary>
        /// Roots as one mesh: each a cubic curve, thick at the foot and thin at the tip, with a leaf on the tip (Shield runs
        /// two of them along the ledge). Call <see cref="Set"/> with each root's
        /// grow (0..1).
        /// </summary>
        public sealed class Roots
        {
            Vector2[][] pts; float[][] ws; float[] grow; Image[] leaves; float[] leafRot;
            Vector2[] tp; float[] tw;
            ShieldMesh mesh;

            /// <summary>Each root is four control points: start, two bends, tip.</summary>
            public static Roots Build(RectTransform parent, IList<Vector2[]> ctrl, ShieldTuning k)
            {
                int n = ctrl.Count, m = Mathf.Max(2, k.rootSegments);
                var r = new Roots { pts = new Vector2[n][], ws = new float[n][], grow = new float[n], leaves = new Image[n], leafRot = new float[n], tp = new Vector2[m + 1], tw = new float[m + 1] };
                for (int j = 0; j < n; j++)
                {
                    var q = ctrl[j];
                    r.pts[j] = new Vector2[m]; r.ws[j] = new float[m];
                    for (int i = 0; i < m; i++)
                    {
                        float u = (float)i / (m - 1), v = 1 - u;
                        r.pts[j][i] = v * v * v * q[0] + 3 * v * v * u * q[1] + 3 * v * u * u * q[2] + u * u * u * q[3];
                        r.ws[j][i] = Mathf.Lerp(k.rootWidth, k.rootTipWidth, u);
                    }
                    r.grow[j] = -1;
                }
                var col = C(k.rootColour); var edge = C(k.rootEdge); float ep = Mathf.Max(0, k.rootEdgePx);
                r.mesh = ShieldMesh.Make(parent, FxMat.Alpha());
                r.mesh.build = vh =>
                {
                    // each root gets its dark edge, then its body, so a root crossing another stays outlined
                    for (int j = 0; j < r.pts.Length; j++)
                    {
                        if (r.grow[j] <= 0.001f) continue;
                        int c = Trim(r.pts[j], r.ws[j], r.grow[j], r.tp, r.tw);
                        if (ep > 0) Band(vh, r.tp, r.tw, c, edge, -ep, -0.5f, ep, 0.5f);
                        Band(vh, r.tp, r.tw, c, col, 0, -0.5f, 0, 0.5f);
                    }
                };
                for (int j = 0; j < n; j++)
                {
                    r.leaves[j] = KindsBKit.Child(parent, FxShape.Leaf, ctrl[j][3], k.rootLeaf, new Color(1, 1, 1, 0), FxMat.Alpha());
                    var d = ctrl[j][3] - ctrl[j][2];
                    r.leafRot[j] = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90;
                }
                return r;
            }

            public void Set(float[] growNow, float a, Color leafC)
            {
                bool dirty = false;
                for (int j = 0; j < grow.Length; j++)
                {
                    if (Mathf.Approximately(growNow[j], grow[j])) continue;
                    grow[j] = growNow[j]; dirty = true;
                    var arr = pts[j];
                    float f = Mathf.Clamp01(grow[j]) * (arr.Length - 1); int i0 = Mathf.Min(Mathf.FloorToInt(f), arr.Length - 2);
                    var lt = leaves[j].rectTransform;
                    lt.anchoredPosition = Vector2.Lerp(arr[i0], arr[i0 + 1], f - i0);
                    lt.localRotation = Quaternion.Euler(0, 0, leafRot[j]);
                    lt.localScale = Vector3.one * Mathf.Clamp01((grow[j] - 0.6f) / 0.3f);
                }
                if (dirty) mesh.SetVerticesDirty();
                mesh.color = new Color(1, 1, 1, a);
                for (int j = 0; j < grow.Length; j++) leaves[j].color = new Color(leafC.r, leafC.g, leafC.b, grow[j] > 0.6f ? a : 0);
            }
        }

        // ------------------------------------------------------------------ the thrown slab

        /// <summary>
        /// The slab Thorne throws: a <c>slabSize</c> piece cut from the top arc of his painted -fx ring with a soft round
        /// rim (vertex alpha), or with no plate a jagged seven point bark chunk with a dark edge. Centred on the parent.
        /// </summary>
        public static ShieldMesh Slab(RectTransform parent, Sprite plate, ShieldTuning k)
        {
            var hs = k.slabSize * 0.5f;
            if (plate != null && plate.texture != null)
            {
                var outer = UnityEngine.Sprites.DataUtility.GetOuterUV(plate);
                var cut = k.slabCut;
                float u0 = Mathf.Lerp(outer.x, outer.z, cut.xMin), u1 = Mathf.Lerp(outer.x, outer.z, cut.xMax);
                float v0 = Mathf.Lerp(outer.y, outer.w, cut.yMin), v1 = Mathf.Lerp(outer.y, outer.w, cut.yMax);
                float fe = Mathf.Clamp(k.slabFeather, 0.01f, 1);
                var m = ShieldMesh.Make(parent, FxMat.Alpha(1.1f), plate.texture);
                m.build = vh =>
                {
                    const int nx = 12, ny = 9;
                    for (int y = 0; y <= ny; y++)
                        for (int x = 0; x <= nx; x++)
                        {
                            float fx = (float)x / nx, fy = (float)y / ny;
                            float ex = fx * 2 - 1, ey = fy * 2 - 1;
                            float r = Mathf.Sqrt(ex * ex + ey * ey);   // 1 on the ellipse inside the rect
                            float a = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1 - fe, 1, r));
                            vh.AddVert(new Vector3(ex * hs.x, ey * hs.y), new Color(1, 1, 1, a), new Vector4(Mathf.Lerp(u0, u1, fx), Mathf.Lerp(v0, v1, fy)));
                        }
                    for (int y = 0; y < ny; y++)
                        for (int x = 0; x < nx; x++)
                        {
                            int i = y * (nx + 1) + x;
                            vh.AddTriangle(i, i + nx + 1, i + nx + 2);
                            vh.AddTriangle(i, i + nx + 2, i + 1);
                        }
                };
                m.SetVerticesDirty();
                return m;
            }
            // no plate: a jagged seven point chunk
            return Chunk(parent, k.slabSize, k.slabBark, k.frameEdge, k.barkLit, 0);
        }

        /// <summary>
        /// A jagged seven point bark chunk of <paramref name="size"/> centred on the parent: a dark edge, the body and a lit
        /// patch. Seed 0 is the no-plate slab; other seeds change the jag a little (the bark chips thrown off the boss).
        /// </summary>
        public static ShieldMesh Chunk(RectTransform parent, Vector2 size, Color body, Color edge, Color lit, int seed)
        {
            var hs = size * 0.5f;
            var pts = new Vector2[7];
            for (int i = 0; i < 7; i++)
            {
                float ang = (i + 0.18f * Mathf.Sin(i * 2.3f + seed * 1.7f)) / 7f * Mathf.PI * 2;
                float rr = 0.78f + 0.22f * (i % 2 == 0 ? 1 : 0.35f + 0.3f * Mathf.Sin(i * 5.1f + seed * 2.9f));
                pts[i] = new Vector2(Mathf.Cos(ang) * hs.x, Mathf.Sin(ang) * hs.y) * rr;
            }
            var poly = ShieldMesh.Make(parent, FxMat.Alpha());
            Color32 bodyC = C(body), edgeC = C(edge), litC = C(lit);
            poly.build = vh =>
            {
                void Fan(float scale, Vector2 shift, Color32 c)
                {
                    int s0 = vh.currentVertCount;
                    vh.AddVert((Vector3)shift, c, Vector4.zero);
                    for (int i = 0; i < 7; i++) vh.AddVert((Vector3)(pts[i] * scale + shift), c, Vector4.zero);
                    for (int i = 0; i < 7; i++) vh.AddTriangle(s0, s0 + 1 + i, s0 + 1 + (i + 1) % 7);
                }
                Fan(1.08f, Vector2.zero, edgeC);
                Fan(1f, Vector2.zero, bodyC);
                Fan(0.45f, new Vector2(-hs.x * 0.15f, hs.y * 0.18f), new Color32(litC.r, litC.g, litC.b, 140));
            };
            poly.SetVerticesDirty();
            return poly;
        }

        // ------------------------------------------------------------------ ward plate

        /// <summary>
        /// Moves an effect item out of its effect layer into the game UI, just under the first hero figure ("Hero0"): over
        /// the boss scene and the row shade, under every figure and strip (built after the figures). The effect layers fill
        /// the play rect, so the item keeps its place. Left where it is when the figures are not found (a Lab preview).
        /// </summary>
        public static void UnderFigures(FxItem it)
        {
            var S = FxStage.I; if (S == null || it == null || it.rt == null) return;
            var play = S.Layer(FxLayer.Impact).parent as RectTransform; if (play == null) return;
            var hero0 = play.Find("Hero0"); if (hero0 == null) return;
            it.rt.SetParent(play, false);
            it.rt.SetSiblingIndex(hero0.GetSiblingIndex());
        }

        /// <summary>
        /// The ward over the card row: a soft moss glow (always), a moss oval line when there is no plate, and, when <paramref name="plate"/> is given, the painted bark
        /// ring turned to lie along the row with its hole over the cards. Its top fades out over <c>wardFeather</c> px and
        /// is gone by canvas y <c>wardTopY</c>, so the bottom gem row stays clear at every scale. Closes in from
        /// <c>wardIn</c>, slams at <c>lockAt</c> with a hot copy, then bursts outward and fades by <c>wardOutTo</c>. Inside the
        /// card row rectangle it drops to <c>wardCardAlpha</c> so its bands never hide a card. At <paramref name="pulseAt"/>
        /// (the last card's lock) the whole plate, arch included, pulses once for <c>wardPulse</c> seconds.
        /// </summary>
        public static FxItem Ward(CineShot s, Sprite plate, ShieldTuning k, float pulseAt = -1)
        {
            var S = s.S; if (S == null) return null;
            var row = new Vector2(540, HeroesFx.Card(0).y);
            // behind the hero figures (moved into the game UI just under the first figure, over the boss scene), so the swirl
            // frames them instead of covering faces, strips and hp numbers
            var g = S.Group(FxLayer.Impact, row, 9f, null, 0, true);
            if (k.wardBehindFigures) UnderFigures(g);
            var oval = KindsBKit.Child(g.rt, FxShape.Ring, Vector2.zero, k.wardRing, Fx.Hdr(k.moss, 0), FxMat.Add(1f));
            var ovalGlow = KindsBKit.Child(g.rt, FxShape.Glow, Vector2.zero, k.wardRing * 1.15f, Fx.Hdr(k.moss, 0), FxMat.Add(1.2f));
            ovalGlow.transform.SetAsFirstSibling();
            ShieldMesh art = null, hot = null, whole = null;
            float cutFull = 1e5f, cutZero = 1e5f, botFull = -1e5f, botZero = -1e5f, sc = 1;
            // the card row rectangle on screen: inside it the plate drops to wardCardAlpha so its bands never hide a card
            var team = s.G != null ? s.G.team : null;
            int last = team != null ? Mathf.Max(0, team.Length - 1) : 4;
            float cardL = HeroesFx.Card(0).x - KindsBKit.CardSize.x * 0.5f, cardR = HeroesFx.Card(last).x + KindsBKit.CardSize.x * 0.5f;
            float cardB = row.y - KindsBKit.CardSize.y * 0.5f, cardT = row.y + KindsBKit.CardSize.y * 0.5f;
            float soft = Mathf.Max(1, k.wardCardSoft);
            if (plate != null && plate.texture != null)
            {
                var outer = UnityEngine.Sprites.DataUtility.GetOuterUV(plate);
                int q = ((Mathf.RoundToInt(k.wardTurn / 90f) % 4) + 4) % 4;
                float cos = q == 0 ? 1 : q == 2 ? -1 : 0, sin = q == 1 ? 1 : q == 3 ? -1 : 0;
                var size = k.wardSize; var off = k.wardOffset;
                // on screen the plate is axis aligned: a quarter turn swaps width and height
                float hw = (q % 2 == 1 ? size.y : size.x) * 0.5f, hh = (q % 2 == 1 ? size.x : size.y) * 0.5f;
                // plate-frame point (x, y) to canvas px: the group sits on the row centre at scale sc, the plate is offset by off
                float ScreenX(float x) => row.x + sc * (x + off.x);
                float ScreenY(float y) => row.y + sc * (y + off.y);
                float PlateX(float X) => (X - row.x) / sc - off.x;
                float PlateY(float Y) => (Y - row.y) / sc - off.y;
                float CardFactor(float X, float Y)
                {
                    float dx = Mathf.Max(cardL - X, X - cardR, 0), dy = Mathf.Max(cardB - Y, Y - cardT, 0);
                    return Mathf.Lerp(Mathf.Clamp01(k.wardCardAlpha), 1, Mathf.Clamp01(Mathf.Max(dx, dy) / soft));
                }
                // a grid over the plate from y0 to y1 (plate frame) with lines wherever the alpha bends: the cut or
                // feather rows, and the card rectangle with its soft rim, so vertex alpha draws both fades
                void Grid(VertexHelper vh, float y0, float y1, float[] bendY, Func<float, float> ay)
                {
                    if (y1 <= y0 + 0.01f) return;
                    var xs = new List<float> { -hw, hw };
                    foreach (float X in new[] { cardL - soft, cardL, cardR, cardR + soft }) xs.Add(PlateX(X));
                    var ys = new List<float> { y0, y1 };
                    foreach (float Y in new[] { cardB - soft, cardB, cardT, cardT + soft }) ys.Add(PlateY(Y));
                    foreach (float y in bendY) ys.Add(y);
                    xs.RemoveAll(x => x < -hw || x > hw); ys.RemoveAll(y => y < y0 || y > y1);
                    xs.Sort(); ys.Sort();
                    for (int i = xs.Count - 1; i > 0; i--) if (xs[i] - xs[i - 1] < 0.01f) xs.RemoveAt(i);
                    for (int i = ys.Count - 1; i > 0; i--) if (ys[i] - ys[i - 1] < 0.01f) ys.RemoveAt(i);
                    int nx = xs.Count, start = vh.currentVertCount;
                    foreach (float y in ys)
                    {
                        float a = ay(y);
                        foreach (float x in xs)
                        {
                            // screen point to the plate's own frame (undo the turn), then to the sprite's uv
                            float lx = x * cos + y * sin, ly = -x * sin + y * cos;
                            float u = 0.5f + lx / size.x, v = 0.5f + ly / size.y;
                            float f = a * CardFactor(ScreenX(x), ScreenY(y));
                            vh.AddVert(new Vector3(x + off.x, y + off.y), new Color(1, 1, 1, f), new Vector4(Mathf.Lerp(outer.x, outer.z, u), Mathf.Lerp(outer.y, outer.w, v)));
                        }
                    }
                    for (int r = 0; r < ys.Count - 1; r++)
                        for (int c = 0; c < nx - 1; c++)
                        {
                            int i = start + r * nx + c;
                            vh.AddTriangle(i, i + nx, i + nx + 1);
                            vh.AddTriangle(i, i + nx + 1, i + 1);
                        }
                }
                // the cut plate: full below cutFull, fading to nothing at cutZero (fixed on screen at wardTopY)
                // and the bottom stops at the ledge (wardBottomY), so the swirl never covers the hero strips
                float Bottom(float y) => Mathf.Clamp01((y - botZero) / Mathf.Max(0.01f, botFull - botZero));
                void Cut(VertexHelper vh)
                {
                    float span = Mathf.Max(0.01f, cutZero - cutFull);
                    Grid(vh, Mathf.Max(-hh, botZero), Mathf.Min(cutZero, hh), new[] { cutFull, botFull }, y => Mathf.Clamp01((cutZero - y) / span) * Bottom(y));
                }
                // the whole plate, arch included, its top wardPulseFeather canvas px feathered out
                void Whole(VertexHelper vh)
                {
                    float fe = Mathf.Max(1, k.wardPulseFeather) / sc;
                    Grid(vh, Mathf.Max(-hh, botZero), hh, new[] { hh - fe, botFull }, y => Mathf.Clamp01((hh - y) / fe) * Bottom(y));
                }
                art = ShieldMesh.Make(g.rt, FxMat.Alpha(1.1f), plate.texture); art.build = Cut;
                whole = ShieldMesh.Make(g.rt, FxMat.Alpha(1.1f), plate.texture); whole.build = Whole;
                hot = ShieldMesh.Make(g.rt, FxMat.Add(1.2f), plate.texture); hot.build = Cut;
            }
            bool ground = FxArt.Usable("grove-ward-ground");   // the painted ground (Shield.Ground) lies here instead of the drawn glow
            float lastScale = -1;
            float pulseLen = Mathf.Max(0.01f, k.wardPulse), rise = Mathf.Clamp(k.wardPulseRise, 0.05f, 0.95f);
            g.tick = (it, p) =>
            {
                float t = s.t;
                float e = Ease.OutCubic(s.Win(k.wardIn, k.lockAt));
                float since = t - k.lockAt;
                float scale, a, heat = 0, twist;
                if (since < 0) { scale = Mathf.Lerp(k.wardFrom, 1.04f, e); a = k.wardGhost * e; twist = -18 * (1 - e); }
                else
                {
                    scale = Mathf.LerpUnclamped(1.04f, 1f, Ease.OutBack(Ease.Win(since, 0, 0.08f), 2.5f));
                    a = 1; twist = 0;
                    heat = 1 - Ease.OutQuad(Ease.Win(since, 0, 0.2f));
                }
                float o = s.Win(k.wardOutFrom, k.wardOutTo);
                scale += k.wardBurst * Ease.OutCubic(o);
                a *= 1 - Ease.InQuad(o);
                if (t < k.wardIn) a = 0;
                // one pulse of the whole plate at the last card's lock: up to its peak, then back down to the cut plate
                float pu = (t - pulseAt) / pulseLen, pw = 0;
                if (pulseAt >= 0 && pu >= 0 && pu <= 1) pw = pu < rise ? Mathf.SmoothStep(0, 1, pu / rise) : 1 - Mathf.SmoothStep(0, 1, (pu - rise) / (1 - rise));
                if (s.Calm) { scale = 1; twist = 0; pw = 0; heat = 0; a = e * (1 - Ease.InQuad(o)); }   // Reduced motion: it only fades in and out
                it.rt.localScale = Vector3.one * scale;
                it.rt.localRotation = Quaternion.Euler(0, 0, twist);
                // with the painted ring on screen the oval line would cross the names, so only its soft glow stays
                oval.color = Fx.Hdr(k.moss, art != null || ground ? 0 : a * k.wardRingAlpha * (0.6f + 0.4f * heat));
                ovalGlow.color = Fx.Hdr(k.moss, ground ? 0 : a * 0.3f * (0.4f + 0.6f * heat));
                if (art != null)
                {
                    // the fade line is fixed on screen, so move it in plate space as the group scales
                    if (!Mathf.Approximately(scale, lastScale))
                    {
                        lastScale = scale;
                        sc = Mathf.Max(0.01f, scale);
                        cutZero = (k.wardTopY - row.y) / sc - k.wardOffset.y;
                        cutFull = (k.wardTopY - k.wardFeather - row.y) / sc - k.wardOffset.y;
                        botZero = (k.wardBottomY - row.y) / sc - k.wardOffset.y;
                        botFull = (k.wardBottomY + k.wardBottomFeather - row.y) / sc - k.wardOffset.y;
                        art.SetVerticesDirty(); hot.SetVerticesDirty(); whole.SetVerticesDirty();
                    }
                    // the cut plate gives way to the whole one while it pulses, so the two never stack
                    art.color = new Color(1, 1, 1, a * (1 - pw));
                    whole.color = new Color(1, 1, 1, Mathf.Clamp01(k.wardPulsePeak) * pw * (1 - Ease.InQuad(o)));
                    hot.color = Fx.Hdr(k.sap, a * k.wardHot * heat);
                }
            };
            return g;
        }

        /// <summary>
        /// A thin frame round a card, real time, not owned by the shot: it outlives the cutscene and fades from moss into
        /// the HUD's own pale shield outline, so the eye keeps the ward on the card after the bark frame has gone.
        /// </summary>
        /// <summary>
        /// The shield shown as its own piece beside the hp number, not in it: a small grove leaf (badgeSize px, the painted
        /// leaf when it loads, else the code leaf in sap) pops inside the right end of hero <paramref name="slot"/>'s hp
        /// bar, and a sap light runs along the top of the bar over the shield's share of it (the HUD's own shield sliver,
        /// <paramref name="amount"/> over <paramref name="max"/> of the bar width, left aligned). The number itself is the
        /// HUD's gold shield label on the name row, so nothing is written over the hp text. Real time.
        /// </summary>
        public static void Badge(int slot, double amount, double max, ShieldTuning k)
        {
            var S = FxStage.I; if (S == null) return;
            var hs = Tuning<HeroStageTuning>.I;
            float left = FightLayout.Col(slot) - hs.hpBar.z * 0.5f, top = hs.hpBar.x + hs.hpBar.y;
            // inside the bar's right end, clear of the centred hp number and under the HUD's shield label on the name row
            var at = new Vector2(left + hs.hpBar.z - k.badgeInset, hs.hpBar.x + hs.hpBar.y * 0.5f);
            var painted = FxArt.Get("grove-leaf", slot);
            var sp = painted != null ? painted : FxTex.Get(FxShape.Leaf);
            Color tint = painted != null ? Color.white : k.sap;
            float life = Mathf.Max(0.3f, k.badgeLife), size = k.badgeSize;
            S.Sprite(FxLayer.Numbers, sp, at, Vector2.one * size, Fx.Hdr(tint, 0), FxMat.Alpha(), life, (it, p) =>
            {
                float pop = Ease.OutBack(Ease.Win(p, 0, 0.12f), 2f);
                it.rt.localScale = Vector3.one * Mathf.Max(0.01f, pop);
                it.rt.localRotation = Quaternion.Euler(0, 0, -25 + 10 * Mathf.Sin(p * 9f));
                it.img.color = Fx.Hdr(tint, 1 - Ease.InQuad(Ease.Win(p, 0.75f, 1)));
            }, 0, true);
            if (amount <= 0 || max <= 0) return;
            // the light along the shield segment: grows out from the bar's left end to the segment's width, then fades
            float w = Mathf.Clamp01((float)(amount / max)) * hs.hpBar.z;
            Color sap = k.sap; float h = k.segmentGlowHeight, a0 = k.segmentGlowAlpha;
            var seg = S.Sprite(FxLayer.Numbers, FxTex.Get(FxShape.Glow), new Vector2(left, top - 3), new Vector2(1, h), Fx.Hdr(sap, 0), FxMat.Add(1.4f), life * 0.7f, (it, p) =>
            {
                float grow = Ease.OutCubic(Ease.Win(p, 0, 0.25f));
                it.rt.sizeDelta = new Vector2(Mathf.Max(1, w * grow + h * 0.6f), h);
                it.img.color = Fx.Hdr(sap, a0 * (1 - Ease.InQuad(Ease.Win(p, 0.5f, 1))));
            }, 0, true);
            if (seg != null) seg.rt.pivot = new Vector2(0, 0.5f);
        }

        public static FxItem AfterFrame(int slot, ShieldTuning k)
        {
            var S = FxStage.I; if (S == null) return null;
            var c = HeroesFx.Card(slot);
            var g = S.Group(FxLayer.Impact, c, k.afterLife, null, 0, true);
            var oval = KindsBKit.Child(g.rt, FxShape.Glow, Vector2.zero, KindsBKit.GlowSize, Fx.Hdr(k.moss, 0), FxMat.Add(2f));   // an oval on the hero, not the old card box
            Color from = k.moss, to = k.handOff;
            g.tick = (it, p) =>
            {
                var col = Color.Lerp(from, to, Ease.InOutSine(p));
                float a = 1 - Ease.InQuad(Ease.Win(p, 0.35f, 1));
                oval.color = Fx.Hdr(col, a);
            };
            return g;
        }
    }
}
