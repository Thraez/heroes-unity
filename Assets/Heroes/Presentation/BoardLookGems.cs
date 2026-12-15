using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Procedural cut-gem sprites for the board. Each colour has its own silhouette (Ember pear, Tide round brilliant,
    /// Grove emerald step cut, Sun trillion, Dusk kite), painted once per (colour, special) at 160 px and cached. A cut is
    /// a convex outline plus a centre: every pixel finds the outline edge it faces (the support-function maximum), which
    /// gives a crown facet per edge and a table in the middle, so facets, seams and the rim all come from one pass.
    /// Blast gems add a burning core in a dark fuse ring; the prism is a rainbow brilliant with a pip of the colour it
    /// matches as, since the rules count a prism as its own colour.
    /// </summary>
    static class BoardLookGems
    {
        const int N = 160;
        static readonly Sprite[] cache = new Sprite[15];
        static readonly Sprite[] prisms = new Sprite[5];
        static Sprite ice;

        sealed class Cut
        {
            public Vector2[] v; public Vector2 centre; public float table = 0.5f; public bool sparkle; public float[] steps;
            public Vector2[] n; public float[] d;
            public Cut Build()
            {
                int k = v.Length; n = new Vector2[k]; d = new float[k];
                for (int i = 0; i < k; i++)
                {
                    var e = v[(i + 1) % k] - v[i];
                    n[i] = new Vector2(e.y, -e.x).normalized;   // outward for a counter-clockwise outline
                    d[i] = Vector2.Dot(v[i] - centre, n[i]);
                }
                return this;
            }
        }

        public static Sprite Get(int c, int sg)
        {
            c = Mathf.Clamp(c, 0, 4); sg = Mathf.Clamp(sg, 0, 2);
            if (sg == 2)
            {
                if (prisms[c] == null) prisms[c] = Paint("gem_prism_" + c, RoundCut(6, 0.88f, 0f, 0.45f), -1, 2, c);
                return prisms[c];
            }
            int key = c * 3 + sg;
            var sp = cache[key];
            if (sp != null) return sp;
            sp = Paint("gem_" + c + "_" + sg, CutFor(c), c, sg);
            cache[key] = sp;
            return sp;
        }

        /// <summary>An ice crystal (tall kite cut in pale blue) for the boss's frost shots.</summary>
        public static Sprite Ice()
        {
            if (ice == null)
            {
                var cut = new Cut { v = new[] { new Vector2(0, 0.90f), new Vector2(-0.42f, 0.35f), new Vector2(-0.34f, -0.5f), new Vector2(0, -0.90f), new Vector2(0.34f, -0.5f), new Vector2(0.42f, 0.35f) }, centre = new Vector2(0, 0.05f), table = 0.38f }.Build();
                ice = Paint("gem_ice", cut, -2, 0);
            }
            return ice;
        }

        // ------------------------------------------------------------------ cuts

        static Cut CutFor(int c)
        {
            switch (c)
            {
                case 0: return PearCut();
                case 1: return RoundCut(14, 0.88f, 0f, 0.52f);
                case 2:
                    return new Cut
                    {
                        v = new[] { new Vector2(-0.40f, 0.86f), new Vector2(-0.64f, 0.62f), new Vector2(-0.64f, -0.62f), new Vector2(-0.40f, -0.86f), new Vector2(0.40f, -0.86f), new Vector2(0.64f, -0.62f), new Vector2(0.64f, 0.62f), new Vector2(0.40f, 0.86f) },
                        centre = Vector2.zero, table = 0.56f, steps = new[] { 0.72f, 0.86f }
                    }.Build();
                case 3: return TrillionCut();
                default:
                    return new Cut
                    {
                        v = new[] { new Vector2(0, 0.92f), new Vector2(-0.72f, 0.30f), new Vector2(-0.52f, -0.42f), new Vector2(0, -0.92f), new Vector2(0.52f, -0.42f), new Vector2(0.72f, 0.30f) },
                        centre = new Vector2(0, 0.05f), table = 0.45f
                    }.Build();
            }
        }

        static Cut RoundCut(int sides, float r, float rotDeg, float table)
        {
            var v = new Vector2[sides];
            for (int i = 0; i < sides; i++) { float a = (90 + rotDeg + i * 360f / sides) * Mathf.Deg2Rad; v[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
            return new Cut { v = v, centre = Vector2.zero, table = table, sparkle = true }.Build();
        }

        static Cut PearCut()
        {
            // a point at the top and a round bottom, joined along the tangents
            var top = new Vector2(0, 0.9f); var cc = new Vector2(0, -0.2f); float r = 0.66f;
            float half = Mathf.Acos(r / (top - cc).magnitude) * Mathf.Rad2Deg;
            float a0 = 90 + half, a1 = 90 - half + 360; int k = 10;
            var v = new Vector2[k + 2]; v[0] = top;
            for (int i = 0; i <= k; i++) { float a = Mathf.Lerp(a0, a1, (float)i / k) * Mathf.Deg2Rad; v[i + 1] = cc + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
            return new Cut { v = v, centre = new Vector2(0, -0.12f), table = 0.5f }.Build();
        }

        static Cut TrillionCut()
        {
            var c = new Vector2(0, -0.14f); float R = 1.04f;
            var t = new[] { c + new Vector2(0, R), c + new Vector2(-0.866f * R, -0.5f * R), c + new Vector2(0.866f * R, -0.5f * R) };
            var v = new Vector2[6];
            for (int i = 0; i < 3; i++)
            {
                var p = t[(i + 2) % 3]; var x = t[i]; var nx = t[(i + 1) % 3];
                v[i * 2] = x + (p - x) * 0.17f; v[i * 2 + 1] = x + (nx - x) * 0.17f;
            }
            return new Cut { v = v, centre = c, table = 0.48f }.Build();
        }

        // ------------------------------------------------------------------ painter

        /// <summary>c is 0..4 for a colour, -1 for the prism, -2 for ice. pip (0..4) puts a colour pip in a prism's table.</summary>
        static Sprite Paint(string name, Cut cut, int c, int sg, int pip = -1)
        {
            var tk = Tuning<BoardLookGemsTuning>.I;
            var L = tk.light.normalized;
            Color core, glow, dark;
            if (c >= 0) { core = HeroesPalette.Core(c); glow = HeroesPalette.Glow(c); dark = HeroesPalette.Shadow(c); }
            else if (c == -2) { core = tk.iceCore; glow = tk.iceGlow; dark = tk.iceDark; }
            else { core = tk.prismCore; glow = Color.white; dark = tk.prismDark; }
            var outline = Color.Lerp(dark, Color.black, tk.outlineBlack);
            float px = 2f / N, ow = tk.outlineWidth;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var buf = new Color32[N * N];
            int k = cut.v.Length;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var p = new Vector2((x + 0.5f) / N * 2 - 1, (y + 0.5f) / N * 2 - 1);
                    var q = p - cut.centre;
                    float s1 = -9, s2 = -9; int i1 = 0;
                    for (int i = 0; i < k; i++)
                    {
                        float s = Vector2.Dot(q, cut.n[i]) / cut.d[i];
                        if (s > s1) { s2 = s1; s1 = s; i1 = i; } else if (s > s2) s2 = s;
                    }
                    float dEdge = cut.d[i1];
                    float sd = (s1 - 1) * dEdge;                       // signed distance to the outline, units
                    float aOut = Mathf.Clamp01(0.5f - (sd - ow) / px);
                    if (aOut <= 0) { buf[y * N + x] = new Color32(0, 0, 0, 0); continue; }
                    float aIn = Mathf.Clamp01(0.5f - sd / px);
                    float lit = Vector2.Dot(cut.n[i1], L);
                    Color col;
                    if (s1 < cut.table)
                    {
                        // table: a soft gradient toward the light, a touch of depth noise
                        float g = 0.5f + 0.5f * Vector2.Dot(q, L) / Mathf.Max(0.2f, cut.table * dEdge);
                        col = c == -1 ? Color.Lerp(Color.white, Color.HSVToRGB(Mathf.Repeat(Mathf.Atan2(q.y, q.x) / (2 * Mathf.PI), 1), tk.prismTableSat, 1f), tk.prismTableMix) * (0.86f + 0.14f * g)
                                      : Color.Lerp(core, glow, tk.tableGlow + tk.tableGlowGain * g);
                    }
                    else
                    {
                        float t = (s1 - cut.table) / (1 - cut.table);
                        float b = 0.5f + 0.5f * lit;
                        if (cut.sparkle) b += (i1 & 1) == 0 ? tk.sparkleSwing : -tk.sparkleSwing;
                        if (c == -1)
                        {
                            float hue = Mathf.Repeat(Mathf.Atan2(cut.n[i1].y, cut.n[i1].x) / (2 * Mathf.PI) + tk.prismHueShift, 1);
                            col = Color.HSVToRGB(hue, tk.prismFacetSat, tk.prismFacetLow + tk.prismFacetGain * Mathf.Clamp01(b));
                        }
                        else col = Ramp(dark, core, glow, Mathf.Clamp01(b));
                        col *= 1 - tk.crownDarken * t;
                    }
                    col *= tk.noiseBase + tk.noiseGain * BossPaint.Fbm(p * tk.noiseScale + new Vector2(c * 7, sg * 3), 3, 11);
                    // seams: crown ridges, the table edge and step-cut rings
                    float seam = s1 >= cut.table ? 1 - Mathf.Clamp01((s1 - s2) * dEdge / (tk.ridgePx * px)) : 0;
                    seam = Mathf.Max(seam, 1 - Mathf.Clamp01(Mathf.Abs(s1 - cut.table) * dEdge / (tk.tableSeamPx * px)));
                    if (cut.steps != null) foreach (var st in cut.steps) seam = Mathf.Max(seam, tk.stepSeam * (1 - Mathf.Clamp01(Mathf.Abs(s1 - st) * dEdge / (tk.stepSeamPx * px))));
                    col = Color.Lerp(col, lit > -0.2f ? Color.Lerp(glow, Color.white, tk.seamLight) : dark, tk.seamStrength * seam);
                    // rim light on the lit edge
                    float rim = Mathf.Clamp01(1 + sd / tk.rimWidth) * Mathf.Clamp01(lit * 1.4f + 0.2f);
                    col = Color.Lerp(col, Color.white, tk.rimStrength * rim);
                    // specular highlights: a soft streak upper left and a small dot lower right
                    var h = BossPaint.Rot(q - tk.streakAt, tk.streakAngle);
                    float hl = Mathf.Clamp01(1 - Mathf.Sqrt(h.x * h.x / (tk.streakSize.x * tk.streakSize.x) + h.y * h.y / (tk.streakSize.y * tk.streakSize.y)));
                    col = Color.Lerp(col, Color.white, tk.streakStrength * hl * hl * (2 - hl));
                    float hd = Mathf.Clamp01(1 - (q - tk.dotAt).magnitude / tk.dotSize);
                    col = Color.Lerp(col, Color.white, tk.dotStrength * hd * hd);
                    if (sg == 1) col = BlastCore(col, q, tk, glow);
                    if (pip >= 0) col = Pip(col, q, pip, L, tk);
                    if (c == -1) col = Glint(col, q - tk.sparkleAt, tk.sparkleSize, tk);
                    // outside the body: the dark outline stroke
                    col = Color.Lerp(outline, col, aIn);
                    col.r = Mathf.Clamp01(col.r); col.g = Mathf.Clamp01(col.g); col.b = Mathf.Clamp01(col.b);
                    col.a = aOut;
                    buf[y * N + x] = col;
                }
            tex.SetPixels32(buf); tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = name;
            return sp;
        }

        static Color Ramp(Color dark, Color core, Color glow, float x) =>
            x < 0.5f ? Color.Lerp(Color.Lerp(dark, core, 0.45f), core, x * 2) : Color.Lerp(core, glow, (x - 0.5f) * 1.6f);

        /// <summary>
        /// The blast mark: a fuse ring holding a white-hot core with a plus of light through the cell. With plusSoft above
        /// 0 it is painted soft: tapered rays in the gem's pale colour with feathered edges, a fainter fuse ring and dark
        /// edge, and a warm halo round the core, so it reads as light inside the gem and not as a reticle drawn on it.
        /// </summary>
        static Color BlastCore(Color col, Vector2 q, BoardLookGemsTuning tk, Color glow)
        {
            float r = q.magnitude, soft = Mathf.Clamp01(tk.plusSoft);
            float ring = 1 - Mathf.Clamp01((Mathf.Abs(r - tk.blastRingAt) - tk.blastRingHalf) / (tk.blastRingSoft + 0.03f * soft));
            col = Color.Lerp(col, tk.blastFuse, tk.blastRingStrength * (1 - 0.6f * soft) * ring);
            // the halo: the core's warmth spills a little way past the ring
            if (soft > 0 && r >= tk.blastCoreRadius) col = Color.Lerp(col, tk.blastFireOuter, 0.55f * soft * Mathf.Clamp01(1 - (r - tk.blastCoreRadius) / 0.16f));
            if (r < tk.blastCoreRadius)
            {
                float k = 1 - r / tk.blastCoreRadius;
                var fire = Color.Lerp(tk.blastFireOuter, tk.blastFireInner, Mathf.Pow(k, 0.8f));
                col = Color.Lerp(col, fire, Mathf.Clamp01(tk.blastFireBase + k));
            }
            // a white plus, the shape of the row and column the blast clears (HTML 2241-2243)
            // a dark edge first so the white arms read on the yellow and orange gems
            float d = Mathf.Min(Mathf.Abs(q.x), Mathf.Abs(q.y)), len = r > tk.plusStart ? Mathf.Clamp01((tk.plusEnd - r) / tk.plusFade) : 0;
            // soft: the arms taper to a point along their length, their edges feather, and they take the gem's pale colour
            float along = Mathf.Clamp01((r - tk.plusStart) / Mathf.Max(0.01f, tk.plusEnd - tk.plusStart)), taper = 1 - 0.65f * soft * along;
            col = Color.Lerp(col, tk.blastFuse, tk.plusEdgeStrength * (1 - 0.7f * soft) * Mathf.Clamp01((tk.plusEdge * taper - d) / (tk.plusEdgeSoft + 0.03f * soft)) * len);
            var ray = Color.Lerp(Color.white, Color.Lerp(glow, Color.white, 0.55f), soft);
            return Color.Lerp(col, ray, (1 - 0.15f * soft) * Mathf.Clamp01((tk.plusWhite * (1 + 0.5f * soft) * taper - d) / (tk.plusWhiteSoft + 0.035f * soft)) * len);
        }

        /// <summary>The prism's colour pip: a lit disc of colour c in a dark ring, big enough to read at cell size.</summary>
        static Color Pip(Color col, Vector2 q, int c, Vector2 L, BoardLookGemsTuning tk)
        {
            float r = q.magnitude, R = tk.pipRadius;
            float ring = 1 - Mathf.Clamp01((Mathf.Abs(r - R) - tk.pipRingHalf) / tk.pipRingSoft);
            col = Color.Lerp(col, tk.pipRing, tk.pipRingStrength * ring);
            if (r < R - tk.pipInset)
            {
                float g = 0.5f + 0.5f * Vector2.Dot(q, L) / R;
                var fill = Ramp(HeroesPalette.Shadow(c), HeroesPalette.Core(c), HeroesPalette.Glow(c), Mathf.Clamp01(tk.pipLiftBase + tk.pipLiftGain * g));
                float hl = Mathf.Clamp01(1 - (q - tk.pipHighlightAt).magnitude / tk.pipHighlightSize);
                col = Color.Lerp(fill, Color.white, tk.pipHighlightStrength * hl * hl);
            }
            return col;
        }

        /// <summary>A four-point white star (the prism's sparkle).</summary>
        static Color Glint(Color col, Vector2 q, float size, BoardLookGemsTuning tk)
        {
            float ax = Mathf.Abs(q.x) / size, ay = Mathf.Abs(q.y) / size;
            float star = Mathf.Max(Mathf.Clamp01(1 - ax * tk.sparkleArm) * Mathf.Clamp01(1 - ay), Mathf.Clamp01(1 - ay * tk.sparkleArm) * Mathf.Clamp01(1 - ax));
            star = Mathf.Max(star, Mathf.Clamp01(1 - q.magnitude / (size * tk.sparkleCore)));
            return Color.Lerp(col, Color.white, star);
        }
    }
}
