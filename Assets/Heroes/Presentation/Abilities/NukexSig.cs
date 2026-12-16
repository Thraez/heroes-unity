using System.Collections.Generic;
using Heroes.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Riptide's payoff pieces (Oska Deepfang, part 10), drawn in code so they read with no painted art: a hooked fang
    /// of water (the tooth every Tide gem throws), a breaking wave seen from the side whose lip curls into a hook, with
    /// fang claws along that lip, the claw tears it leaves on the boss, and the backwash that falls on the cards as the
    /// team heal (a frame of green water running round each card, bubbles up its sides). Everything is alpha blended in
    /// the water colours, so nothing adds up to white. After the hit nothing is owned by the shot, so the payoff plays out
    /// even when the fast cutscene ends first. Private helpers live here (a polygon rasteriser, a soft ribbon mesh)
    /// because the kit has no fang, wave or card-frame shape.
    /// </summary>
    public static class NukexSig
    {
        static FxStage S => FxStage.I;

        /// <summary>Test probe: canvas x of the running wave's front (its hooked lip), -1 before the first sweep.</summary>
        public static float FrontX = -1;
        /// <summary>Test probe: true once the backwash has reached the cards of the latest Riptide.</summary>
        public static bool HealLanded;

        static int Scaled(int n) => S != null && S.feel != null ? Mathf.Max(n > 0 ? 1 : 0, Mathf.RoundToInt(n * S.feel.particleScale)) : n;
        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
        static float Deg(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        static Vector2 Bez(Vector2 a, Vector2 b, Vector2 c, float u) { float v = 1 - u; return v * v * a + 2 * v * u * b + u * u * c; }
        static Vector2 BezD(Vector2 a, Vector2 b, Vector2 c, float u) => 2 * (1 - u) * (b - a) + 2 * u * (c - b);

        // ------------------------------------------------------------------ shapes

        static Sprite tooth, toothRim, drop, wave, fang, fangRim;
        const int ToothW = 64, ToothH = 128;
        const int FangW = 80, FangH = 128;   // 1.6 to 1 less the root, so a 70 x 110 tooth is not stretched

        /// <summary>
        /// A fang, tip at the top, its point hooking to the right (clockwise, the way the wave curls), with a rounded root
        /// at the bottom. White, shape in alpha, so it takes any tint. The pivot for a claw is its root: (0.4, 0.06).
        /// </summary>
        public static Sprite Tooth => tooth != null ? tooth : tooth = MakeTooth(false);
        /// <summary>The fang's rim only (about 4 texels, 4 to 5 canvas px on a 140 px tooth), to lay over <see cref="Tooth"/>.</summary>
        public static Sprite ToothRim => toothRim != null ? toothRim : toothRim = MakeTooth(true);
        /// <summary>A round water drop with a short tip at the top.</summary>
        public static Sprite Drop { get { var art = FxArt.Pick("tide-drop", 0); return art != null ? art : drop != null ? drop : drop = MakeDrop(); } }
        /// <summary>
        /// The thrown tooth: a stout fang whose upper half hooks hard to the right, 80 x 128 texels so it draws at about
        /// 1.6 to 1 (70 x 110 canvas px) unstretched. White, shape in alpha. Pivot (0.4, 0.35), inside the body.
        /// </summary>
        public static Sprite Fang => fang != null ? fang : fang = MakeFang(false);
        /// <summary>The fang's edge only: 3.5 texels, about 3 canvas px on a 70 px wide fang.</summary>
        public static Sprite FangRim => fangRim != null ? fangRim : fangRim = MakeFang(true);

        static Vector2[] FangPoly()
        {
            const int n = 16;
            var right = new List<Vector2>(); var left = new List<Vector2>();
            for (int i = 0; i <= n; i++)
            {
                float s = (float)i / n;
                // centre line: straight up from the root, then bending right ever harder toward the tip (the hook)
                var c = new Vector2(FangW * (0.34f + 0.50f * Mathf.Pow(s, 2.6f)), FangH * (0.07f + 0.86f * s));
                var t = new Vector2(FangW * 0.50f * 2.6f * Mathf.Pow(Mathf.Max(s, 0.0001f), 1.6f), FangH * 0.86f);
                var nl = new Vector2(-t.y, t.x).normalized;
                float hw = 24f * Mathf.Pow(1 - s, 0.8f);
                right.Add(c - nl * hw); left.Add(c + nl * hw);
            }
            var pts = new List<Vector2>(right);
            for (int i = n; i >= 0; i--) pts.Add(left[i]);
            var bc = new Vector2(FangW * 0.34f, FangH * 0.07f);
            for (int i = 1; i < 10; i++)
            {
                float a = Mathf.PI + Mathf.PI * i / 10f;
                pts.Add(bc + new Vector2(Mathf.Cos(a) * 24f, Mathf.Sin(a) * 8f));
            }
            return pts.ToArray();
        }

        static Sprite MakeFang(bool rimOnly)
        {
            const float rim = 3.5f;
            var tex = Raster(rimOnly ? "nukex_fang_rim" : "nukex_fang", FangW, FangH, FangPoly(), 4, (x, y, cov, d) =>
            {
                if (!rimOnly) return new Color(1, 1, 1, cov);
                float band = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((d - rim + 0.75f) / 1.5f));
                return new Color(1, 1, 1, cov * band);
            });
            return ToSprite(tex, new Vector2(0.4f, 0.35f));
        }

        static Vector2[] ToothPoly()
        {
            const int n = 14;
            var right = new List<Vector2>(); var left = new List<Vector2>();
            for (int i = 0; i <= n; i++)
            {
                float s = (float)i / n;
                var c = new Vector2(ToothW * (0.38f + 0.34f * Mathf.Pow(s, 2.2f)), ToothH * (0.08f + 0.88f * s));
                var t = new Vector2(ToothW * 0.34f * 2.2f * Mathf.Pow(Mathf.Max(s, 0.0001f), 1.2f), ToothH * 0.88f);
                var nl = new Vector2(-t.y, t.x).normalized;
                float hw = 22f * Mathf.Pow(1 - s, 0.85f);
                right.Add(c - nl * hw); left.Add(c + nl * hw);
            }
            var pts = new List<Vector2>(right);
            for (int i = n; i >= 0; i--) pts.Add(left[i]);
            // the rounded root: a flat half ellipse under the base, from the left base point round to the right one
            var bc = new Vector2(ToothW * 0.38f, ToothH * 0.08f);
            for (int i = 1; i < 10; i++)
            {
                float a = Mathf.PI + Mathf.PI * i / 10f;
                pts.Add(bc + new Vector2(Mathf.Cos(a) * 22f, Mathf.Sin(a) * 9f));
            }
            return pts.ToArray();
        }

        static Sprite MakeTooth(bool rimOnly)
        {
            var poly = ToothPoly();
            const float rim = 4f;
            var tex = Raster(rimOnly ? "nukex_tooth_rim" : "nukex_tooth", ToothW, ToothH, poly, 4, (x, y, cov, d) =>
            {
                if (!rimOnly) return new Color(1, 1, 1, cov);
                float band = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((d - rim + 1) / 2f));
                // a short gloss stroke down the inside of the curve, so the fang reads as glassy water
                float gx = x - (ToothW * 0.3f + 0.12f * y), gloss = (y > ToothH * 0.22f && y < ToothH * 0.7f) ? Mathf.Clamp01(1 - Mathf.Abs(gx) / 2.5f) * 0.8f : 0;
                return new Color(1, 1, 1, cov * Mathf.Max(band, gloss));
            });
            return ToSprite(tex, new Vector2(0.4f, 0.06f));
        }

        static Sprite MakeDrop()
        {
            const int w = 64, h = 80;
            var pts = new List<Vector2>();
            var c = new Vector2(32, 30); const float r = 28;
            // round body from the right side of the tip round the bottom to the left side, then up to the tip
            for (int i = 0; i <= 24; i++)
            {
                float a = Mathf.Deg2Rad * (60 - 300f * i / 24f);
                pts.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            pts.Add(new Vector2(32, 78));
            var tex = Raster("nukex_drop", w, h, pts.ToArray(), 4, (x, y, cov, d) =>
            {
                float hx = x - 22, hy = y - 38;
                float hi = Mathf.Clamp01(1 - Mathf.Sqrt(hx * hx + hy * hy) / 7f);
                // body a touch lighter at the rim so it reads as a drop, with a small highlight; colour comes from the tint
                float rimA = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((d - 2) / 3f));
                return new Color(1, 1, 1, cov * Mathf.Max(0.82f + 0.18f * rimA, hi));
            });
            return ToSprite(tex, new Vector2(0.5f, 0.375f));
        }

        // the wave outline in 0..1 of the texture (u right, v up): tail low on the left, the back rising to the crest, the
        // lip curling forward and down to a hook, the hollow of the barrel under it, then the face down to the front foot
        static readonly Vector2[] WavePoly =
        {
            new Vector2(0.00f, 0.00f), new Vector2(0.90f, 0.00f), new Vector2(0.86f, 0.08f), new Vector2(0.80f, 0.18f),
            new Vector2(0.76f, 0.30f), new Vector2(0.75f, 0.42f), new Vector2(0.77f, 0.53f), new Vector2(0.81f, 0.60f),
            new Vector2(0.86f, 0.63f), new Vector2(0.90f, 0.60f), new Vector2(0.925f, 0.53f), new Vector2(0.935f, 0.46f),
            new Vector2(0.955f, 0.50f), new Vector2(0.985f, 0.60f), new Vector2(1.00f, 0.72f), new Vector2(0.98f, 0.84f),
            new Vector2(0.92f, 0.94f), new Vector2(0.83f, 0.99f), new Vector2(0.72f, 0.99f), new Vector2(0.62f, 0.94f),
            new Vector2(0.52f, 0.85f), new Vector2(0.42f, 0.74f), new Vector2(0.31f, 0.62f), new Vector2(0.20f, 0.52f),
            new Vector2(0.10f, 0.45f), new Vector2(0.00f, 0.40f),
        };
        const int WaveTW = 512, WaveTH = 320;

        /// <summary>
        /// The wave, coloured in the texture (tinted white when drawn): shaded from waveBase at the foot to waveTop at the
        /// crest at waveAlpha, faint foam streaks on the back slope, and a foamWidth strip of lipFoam along the crest and
        /// curl lip. The canvas-space fades (panel edges, floor, boss labels) are done per vertex by <see cref="WaveMesh"/>.
        /// Built once from the tuning values of the first Riptide.
        /// </summary>
        public static Sprite Wave(NukexTuning u)
        {
            if (wave != null) return wave;
            var poly = new Vector2[WavePoly.Length];
            for (int i = 0; i < poly.Length; i++) poly[i] = new Vector2(WavePoly[i].x * WaveTW, WavePoly[i].y * WaveTH);
            Color baseC = u.waveBase, top = u.waveTop, foam = u.lipFoam; float bodyA = u.waveAlpha;
            // the foam strip in texels: foamWidth canvas px on a wave of middle width
            float foamPx = u.foamWidth * WaveTW / Mathf.Max(1f, (u.waveWidthMin + u.waveWidthMax) * 0.5f);
            var tex = Raster("nukex_wave", WaveTW, WaveTH, poly, 2, (x, y, cov, d) =>
            {
                if (cov <= 0) return new Color(0, 0, 0, 0);
                float uu = x / WaveTW, vv = y / WaveTH;
                var col = Color.Lerp(baseC, top, Mathf.SmoothStep(0, 1, vv));
                // streaks of foam lying along the back slope
                float back = Mathf.Pow(Mathf.Max(0, Mathf.Sin(uu * 38f + vv * 9f)), 18) * Mathf.SmoothStep(0, 1, (vv - 0.3f) / 0.3f) * (1 - uu) * 0.35f;
                col = Color.Lerp(col, foam, back);
                // foam on the crest and lip edge
                float crest = Mathf.SmoothStep(0, 1, Mathf.Clamp01((uu - 0.5f) / 0.12f)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01((vv - 0.42f) / 0.12f));
                float f = (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((d - foamPx + 1.5f) / 3f))) * crest;
                col = Color.Lerp(col, foam, f);
                float fade = Mathf.SmoothStep(0, 1, Mathf.Clamp01(uu / 0.14f)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01(vv / 0.07f));
                col.a = cov * fade * bodyA;
                return col;
            });
            wave = ToSprite(tex, new Vector2(1, 0));
            return wave;
        }

        /// <summary>
        /// Where claw i sits on a wave W x H (the group's origin is the wave's front foot): its root in local canvas px
        /// and the direction its tip points, degrees. Claw 0 is the hook's tip, pointing down; the rest climb back
        /// along the lip, pointing forward and up.
        /// </summary>
        public static void ClawPose(int i, float W, float H, float clawH, float inset, out Vector2 local, out float deg)
        {
            Vector3[] pose =
            {
                new Vector3(0.942f, 0.50f, -100), new Vector3(0.99f, 0.66f, -55), new Vector3(0.975f, 0.83f, -18),
                new Vector3(0.89f, 0.96f, 8), new Vector3(0.77f, 0.995f, 22), new Vector3(0.65f, 0.95f, 32),
            };
            var q = pose[Mathf.Clamp(i, 0, pose.Length - 1)];
            deg = q.z;
            local = new Vector2((q.x - 1) * W, q.y * H) - Dir(deg) * clawH * inset;
        }

        public const int MaxClaws = 6;

        // ------------------------------------------------------------------ the wave rig

        /// <summary>
        /// The wave as drawn: a group whose origin is the front foot, the body and an optional plate under it (both
        /// <see cref="WaveMesh"/>, faded per vertex in canvas space), foam spray dots off the curl lip, and claws.
        /// </summary>
        public sealed class Rig
        {
            public FxItem item; public WaveMesh body, plate; public readonly List<Image> clawBody = new List<Image>(), clawRim = new List<Image>();
            public readonly List<Image> spray = new List<Image>(); public readonly List<Vector3> sprayBase = new List<Vector3>();
            public float W, H, clawH;
            public Color clawCol, rimCol, sprayCol; public float rimAlpha, sprayAlpha;
            public NukexTuning u;

            // the panel fade at a child's canvas position (the group's position plus its local position times the scale)
            float Edge(RectTransform child)
            {
                if (u == null || item == null || item.rt == null) return 1;
                var sc = item.rt.localScale; var lp = child.anchoredPosition;
                return PanelMask(item.rt.anchoredPosition + new Vector2(lp.x * sc.x, lp.y * sc.y), u);
            }

            /// <summary>Sets the whole wave's alpha and each claw's share of it, and moves the lip spray. Call every frame.</summary>
            public void Show(float a, float claws, float plateAlpha)
            {
                if (body != null) { body.color = new Color(1, 1, 1, a); body.SetVerticesDirty(); }
                if (plate != null) { plate.color = new Color(1, 1, 1, plateAlpha * a); plate.SetVerticesDirty(); }
                for (int i = 0; i < clawBody.Count; i++)
                {
                    float e = Edge(clawBody[i].rectTransform);
                    clawBody[i].color = Fx.Hdr(clawCol, a * claws * e);
                    clawRim[i].color = Fx.Hdr(rimCol, rimAlpha * a * claws * e);
                }
                float t = FxClock.T;   // the effect clock, so the bob stops with hit-stop and pause like the rest of the wave
                for (int i = 0; i < spray.Count; i++)
                {
                    // each dot bobs out and back along its own line off the lip; z holds its phase
                    var b = sprayBase[i]; var dir = new Vector2(b.x + W * 0.14f, b.y - H * 0.6f).normalized;
                    spray[i].rectTransform.anchoredPosition = new Vector2(b.x, b.y) + dir * (5f * Mathf.Sin(t * 9f + b.z));
                    spray[i].color = Fx.Hdr(sprayCol, sprayAlpha * a * Edge(spray[i].rectTransform));
                }
            }
        }

        /// <summary>Builds the wave at <paramref name="front"/> (its foot under the hook), hidden until <see cref="Rig.Show"/>.</summary>
        public static Rig BuildWave(Vector2 front, float W, float H, int claws, Sprite plateArt, NukexTuning u, float life, bool real)
        {
            if (S == null) return null;
            var r = new Rig { W = W, H = H, clawH = H * u.clawHeight, clawCol = u.foam, rimCol = u.navy, rimAlpha = 0.85f, u = u };
            r.item = S.Group(FxLayer.Impact, front, life, null, 0, real);
            // the painted wave (its crest on the right, like the drawn one) is the whole picture: no plate, claws or dots on it
            var paint = FxArt.Usable("tide-wave") ? FxArt.Tex("tide-wave") : null;
            if (paint != null) { r.body = NewWaveMesh(r.item.rt, paint, new Rect(-W, 0, W, H), u); return r; }
            if (plateArt != null)
            {
                var soft = Feathered(plateArt, u.plateFeather, u.plateMaskRes);
                float ph = H * u.plateScale, pw = ph * (plateArt.rect.height > 0 ? plateArt.rect.width / plateArt.rect.height : 1);
                if (soft != null) r.plate = NewWaveMesh(r.item.rt, soft.texture, new Rect(-W * 0.2f - pw * 0.5f, H * 0.55f - ph * 0.5f, pw, ph), u);
            }
            r.body = NewWaveMesh(r.item.rt, Wave(u).texture, new Rect(-W, 0, W, H), u);
            // foam spray just off the curl lip, along its outer curve (outline points 12 to 19)
            r.sprayCol = u.lipFoam; r.sprayAlpha = u.lipSprayAlpha;
            int dots = Mathf.Max(0, u.lipSprayCount);
            for (int i = 0; i < dots; i++)
            {
                float k = 12 + 7f * (i + 0.5f) / Mathf.Max(1, dots);
                int a0 = Mathf.FloorToInt(k); var q = Vector2.Lerp(WavePoly[a0], WavePoly[Mathf.Min(a0 + 1, WavePoly.Length - 1)], k - a0);
                var local = new Vector2((q.x - 1) * W, q.y * H);
                var outDir = (local - new Vector2(-W * 0.14f, H * 0.6f)).normalized;
                var at = local + outDir * Fx.Rand(8, 22);
                float size = Fx.Rand(u.lipSpraySize.x, u.lipSpraySize.y);
                r.spray.Add(Part(r.item.rt, FxTex.Get(FxShape.Dot), at, Vector2.one * size, Fx.Hdr(r.sprayCol, 0), FxMat.Alpha(), new Vector2(0.5f, 0.5f)));
                r.sprayBase.Add(new Vector3(at.x, at.y, Fx.Rand(0, 6.28f)));
            }
            for (int i = 0; i < Mathf.Clamp(claws, 0, MaxClaws); i++)
            {
                ClawPose(i, W, H, r.clawH, u.clawInset, out var at, out var deg);
                var size = new Vector2(r.clawH * 0.5f, r.clawH);
                var b = Part(r.item.rt, Tooth, at, size, Fx.Hdr(r.clawCol, 0), FxMat.Alpha(), new Vector2(0.4f, 0.06f));
                var m = Part(r.item.rt, ToothRim, at, size, Fx.Hdr(r.rimCol, 0), FxMat.Alpha(), new Vector2(0.4f, 0.06f));
                b.rectTransform.localRotation = m.rectTransform.localRotation = Quaternion.Euler(0, 0, deg - 90);
                r.clawBody.Add(b); r.clawRim.Add(m);
            }
            return r;
        }

        /// <summary>Canvas position of claw i's tip region (a little out from its root) on a rig at scale 1 sitting at <paramref name="front"/>.</summary>
        public static Vector2 ClawPoint(int i, Vector2 front, float W, float H, NukexTuning u)
        {
            float ch = H * u.clawHeight;
            ClawPose(i, W, H, ch, u.clawInset, out var at, out var deg);
            return front + at + Dir(deg) * ch * 0.45f;
        }

        // ------------------------------------------------------------------ thrown teeth (timeline, owned by the shot)

        /// <summary>
        /// One drop thrown by a Tide gem: from <paramref name="flare"/> it rises off the gem and swells, then runs over the board
        /// to <paramref name="gather"/>, a point just under the caster's name strip, and slips away there. It comes out again
        /// behind the row of heroes at <paramref name="rise"/> and climbs to <paramref name="target"/> on the wave at arriveAt,
        /// so no drop crosses a name, a bar or a face. Alpha blended, over a tapering additive glow trail on the board only.
        /// Without the painted drop: a hooked <see cref="Fang"/> in waveTop blue with a 3 px lipFoam edge. The shot owns them.
        /// </summary>
        public static void ThrowTooth(CineShot s, Vector2 home, Vector2 gather, Vector2 rise, Vector2 target, float flare, NukexTuning u)
        {
            var p0 = home + new Vector2(0, u.riseHeight); p0.y = Mathf.Min(p0.y, gather.y);
            var p1 = new Vector2(gather.x, p0.y);   // in under the caster first, then up: the path never climbs over the gather point
            var up1 = new Vector2(rise.x, Mathf.Lerp(rise.y, target.y, 0.7f));
            float riseEnd = flare + u.riseTime, arrive = Mathf.Max(riseEnd + 0.04f, u.arriveAt), arriveScale = u.arriveScale, under = Mathf.Lerp(riseEnd, arrive, u.gatherShare);
            Vector2 full = u.throwSize;

            bool State(float t, out Vector2 pos, out float scale, out float rot, out float a)
            {
                pos = home; scale = 0; rot = 0; a = 0;
                if (t < flare || t >= arrive) return false;
                if (t < riseEnd)
                {
                    float k = Ease.OutCubic(Ease.Win(t, flare, riseEnd));
                    pos = Vector2.Lerp(home, p0, k); scale = 0.35f + 0.65f * Ease.OutBack(Ease.Win(t, flare, riseEnd), 2f); rot = 0; a = Mathf.Clamp01(k * 3);
                    return true;
                }
                bool board = t < under;
                float w = board ? Ease.Win(t, riseEnd, under) : Ease.Win(t, under, arrive), e = board ? Ease.InQuad(w) * 0.55f + w * 0.45f : w;
                pos = board ? Bez(p0, p1, gather, e) : Bez(rise, up1, target, e);
                var vel = board ? BezD(p0, p1, gather, e) : BezD(rise, up1, target, e);
                rot = vel.sqrMagnitude > 1 ? Deg(vel) - 90 : 0;
                scale = board ? Mathf.Lerp(1, arriveScale, e) : arriveScale;
                a = board ? 1 - Ease.Win(w, 0.85f, 1) : 1;
                return true;
            }

            Color body = u.waveTop, rimC = u.lipFoam; float rimA = u.toothRimAlpha;

            // the glow trail: the tooth's own path over the last trailLife timeline seconds, read back from State, so it
            // needs no history; drawn first so it sits under the tooth
            int pts = Mathf.Clamp(u.trailPoints, 2, 64);
            float trailLife = Mathf.Max(0.02f, u.trailLife), w0 = u.trailWidth.x, w1 = u.trailWidth.y, trailA = u.trailAlpha; Color trailC = u.waveTop;
            var tg = s.Own(s.S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true));
            Anchor(tg.rt);
            var rb = NewRibbon(tg.rt, FxMat.Add(1f), pts, false, 15f);
            rb.color = Fx.Hdr(trailC, trailA);
            tg.tick = (it, p) =>
            {
                // the trails fade over the last 0.03 s before the drops gather, so their heads never stack up additively there
                rb.color = Fx.Hdr(trailC, trailA * (1 - Ease.Win(s.t, under - 0.03f, under)));
                int n = 0;
                if (s.t < under && State(s.t, out _, out _, out _, out _))
                    for (int i = 0; i < pts; i++)
                    {
                        float f = i / (float)(pts - 1);
                        if (!State(s.t - trailLife * f, out var pos, out var k, out _, out var a)) break;
                        rb.pos[n] = pos; rb.wid[n] = Mathf.Lerp(w0, w1, f) * Mathf.Max(0.4f, k); rb.alpha[n] = a * (1 - f);
                        n++;
                    }
                rb.count = n;
                rb.SetVerticesDirty();
            };

            var water = FxArt.Pick("tide-drop", 3);
            if (water != null)
            {
                float big = full.y * 1.25f; bool behind = false;
                s.Own(s.S.Sprite(FxLayer.Impact, water, home, Vector2.one * big, new Color(1, 1, 1, 0), FxMat.Alpha(), 9f, (it, p) =>
                {
                    bool on = State(s.t, out var pos, out var k, out var rot, out var a);
                    if (!behind && s.t >= under) { behind = true; if (s.fx != null) s.fx.BehindFigures(it); }   // the same drop goes on behind the heroes
                    it.rt.anchoredPosition = pos; it.rt.sizeDelta = Vector2.one * big * k; it.rt.localRotation = Quaternion.Euler(0, 0, s.t < riseEnd ? 0 : rot + 180);   // the point trails
                    it.img.color = new Color(1, 1, 1, on ? a : 0);
                }, 0, true));
                return;
            }
            s.Own(s.S.Sprite(FxLayer.Impact, Fang, home, full, Fx.Hdr(body, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                bool on = State(s.t, out var pos, out var k, out var rot, out var a);
                it.rt.anchoredPosition = pos; it.rt.sizeDelta = full * k; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                it.img.color = Fx.Hdr(body, on ? a : 0);
            }, 0, true)).rt.pivot = new Vector2(0.4f, 0.35f);
            s.Own(s.S.Sprite(FxLayer.Impact, FangRim, home, full, Fx.Hdr(rimC, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                bool on = State(s.t, out var pos, out var k, out var rot, out var a);
                it.rt.anchoredPosition = pos; it.rt.sizeDelta = full * k; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                it.img.color = Fx.Hdr(rimC, on ? rimA * a : 0);
            }, 0, true)).rt.pivot = new Vector2(0.4f, 0.35f);
        }

        /// <summary>A flaring gem: a soft blue glow under it and a few drops thrown up, all alpha blended.</summary>
        public static void GemFlare(CineShot s, Vector2 at, NukexTuning u)
        {
            float size = u.gemGlowSize, peak = u.gemGlowAlpha; Color c = u.deep;
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, Vector2.one * size, Fx.Hdr(c, 0), FxMat.Alpha(), 0.3f, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * size * (0.7f + 0.4f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(c, peak * Ease.Bump(p, 0.2f));
            }, 0, true));
            int n = Scaled(u.gemDrops);
            for (int i = 0; i < n; i++)
                Flung(at + new Vector2(Fx.Rand(-30, 30), 30), Dir(Fx.Rand(55, 125)) * Fx.Rand(260, 520), 1500, Drop, Fx.Rand(14, 24), Fx.Rand(0.3f, 0.45f), Color.Lerp(u.shallow, u.foam, Fx.Rand(0, 0.6f)), 0.95f, 0, true);
        }

        // ------------------------------------------------------------------ the hit (effect clock, not owned)

        /// <summary>
        /// The wave tears across the boss: from frontStart its front runs off the right edge over sweepLife, sinking and
        /// fading as it goes, throwing drops off its hook every frame. As the front passes the boss centre it leaves
        /// claw tears on the boss with spray and small torn teeth. On the effect clock, so the hit-stop holds it.
        /// </summary>
        public static void Sweep(Vector2 boss, float W, float H, int claws, Sprite plateArt, float w, NukexTuning u)
        {
            if (S == null) return;
            var start = new Vector2(u.frontStart, u.waveBottom);
            float endX = 1080 + u.frontExit * W, life = Mathf.Max(0.1f, u.sweepLife);
            var r = BuildWave(start, W, H, claws, plateArt, u, life, false);
            if (r == null) return;
            r.Show(1, 1, u.plateAlpha);
            bool tore = false;
            int perFrame = Scaled(u.frontDrops);
            float sink = u.sweepSink, plateA = u.plateAlpha;
            FrontX = start.x;
            r.item.tick = (it, p) =>
            {
                float x = Mathf.Lerp(start.x, endX, p * 0.8f + 0.2f * p * p);
                float sy = 1 - sink * Ease.InQuad(Ease.Win(p, 0.45f, 1));
                it.rt.anchoredPosition = new Vector2(x, start.y + Mathf.Sin(it.age * 14f) * 6f);
                it.rt.localScale = new Vector3(1, sy, 1);
                r.Show(1 - Ease.InQuad(Ease.Win(p, 0.55f, 1)), 1, plateA);
                FrontX = x;
                if (FxClock.Dt > 0 && p < 0.8f)
                    for (int i = 0; i < perFrame; i++)
                    {
                        // off the upper lip only, so they start above the boss labels; they fade out at the panel's edges
                        var lip = new Vector2(x - W * 0.05f, start.y + H * sy * Fx.Rand(0.6f, 0.95f));
                        Flung(lip, Dir(Fx.Rand(-10, 70)) * Fx.Rand(300, 700), 1600, Drop, Fx.Rand(14, 26), Fx.Rand(u.frontDropLife.x, u.frontDropLife.y), Color.Lerp(u.shallow, u.foam, Fx.Rand(0.2f, 1f)), 0.95f, 0, false, u);
                    }
                if (!tore && x >= boss.x) { tore = true; Tear(boss, w, u); }
            };
        }

        /// <summary>Claw tears raked across the boss (pale foam over a navy shadow, fading to sea blue), spray and torn teeth.</summary>
        static void Tear(Vector2 boss, float w, NukexTuning u)
        {
            // one painted mark; the drawn rakes and torn teeth are the stand-in when the art is missing
            // the axe's sweep in sea blue with heavy drops, and the water he built up breaks over it, bigger the fuller the wave
            var looks = HeroHits.Looks; bool painted = HeroHits.Play(looks.oska, boss, Vector2.right);
            if (painted && w > 0.15f) HeroHits.Sheet(looks.oskaWave, boss, default, null, 0.05f, Mathf.Lerp(0.6f, 1, w));
            painted = painted || BandShot.Mark(Tuning<BandShotTuning>.I.oska, boss, Vector2.right, S.feel != null && S.feel.reducedMotion, ElementFx.Water) != null;
            int n = painted ? 0 : Mathf.Max(1, u.rakeCount);
            for (int i = 0; i < n; i++)
            {
                float off = (i - (n - 1) * 0.5f) * u.rakeGap;
                var at = boss + new Vector2(Fx.Rand(-30, 30) - u.rakeSize.x * 0.5f, off + u.rakeLift);
                float delay = 0.025f * i, life = u.rakeLife, peak = u.rakeAlpha; var size = u.rakeSize; float ang = u.rakeAngle;
                Color shade = u.navy, lit = u.foam, sea = u.sea;
                var sh = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), at, size, Fx.Hdr(shade, 0), FxMat.Alpha(), life, (it, p) =>
                {
                    float grow = Ease.OutCubic(Ease.Win(p, 0, 0.18f));
                    it.rt.sizeDelta = new Vector2(size.x * (0.3f + 0.75f * grow), size.y * 1.5f);
                    it.img.color = Fx.Hdr(shade, 0.6f * (1 - Ease.InQuad(Ease.Win(p, 0.4f, 1))));
                }, delay);
                sh.rt.pivot = new Vector2(0, 0.5f); sh.rt.localRotation = Quaternion.Euler(0, 0, ang);
                var lt = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), at, size, Fx.Hdr(lit, 0), FxMat.Alpha(), life, (it, p) =>
                {
                    float grow = Ease.OutCubic(Ease.Win(p, 0, 0.18f));
                    it.rt.sizeDelta = new Vector2(size.x * (0.3f + 0.7f * grow), size.y * (1 - 0.4f * p));
                    it.img.color = Fx.Hdr(Color.Lerp(lit, sea, Ease.OutQuad(Ease.Win(p, 0.15f, 0.7f))), peak * (1 - Ease.InQuad(Ease.Win(p, 0.4f, 1))));
                }, delay);
                lt.rt.pivot = new Vector2(0, 0.5f); lt.rt.localRotation = Quaternion.Euler(0, 0, ang);
            }
            int spray = painted ? 0 : Scaled(u.sprayCount + Mathf.RoundToInt(u.sprayGain * w));
            for (int i = 0; i < spray; i++)
                Flung(boss + Random.insideUnitCircle * 80, Dir(Fx.Rand(10, 100)) * Fx.Rand(u.spraySpeedMin, u.spraySpeedMax), u.sprayGravity, Drop,
                      Fx.Rand(u.spraySizeMin, u.spraySizeMax), Fx.Rand(u.sprayLife.x, u.sprayLife.y), Color.Lerp(u.sea, u.foam, Fx.Rand(0, 1)), 0.95f, 0, false, u, 0.3f);
            int torn = painted ? 0 : Scaled(u.tornCount + Mathf.RoundToInt(u.tornGain * w));
            for (int i = 0; i < torn; i++)
            {
                float h = Fx.Rand(u.tornSize.x, u.tornSize.y);
                // gone by the tear plus tornLife.y (0.3 s), fading over the whole life, so no chips are left over the labels
                var it0 = Flung(boss + Random.insideUnitCircle * 60, Dir(Fx.Rand(-20, 160)) * Fx.Rand(300, 700), u.tornGravity, Tooth, h, Fx.Rand(u.tornLife.x, u.tornLife.y), u.sea, 1f, Fx.Rand(-540, 540), false, u, 0f);
                if (it0 == null) continue;
                var rim = new GameObject("rim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rrt = (RectTransform)rim.transform; rrt.SetParent(it0.rt, false);
                rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one; rrt.offsetMin = rrt.offsetMax = Vector2.zero;
                var ri = rim.GetComponent<Image>(); ri.sprite = ToothRim; ri.material = FxMat.Alpha(); ri.raycastTarget = false; ri.color = Fx.Hdr(u.foam, 0.9f);
                var baseTick = it0.tick; Color foam = u.foam;
                it0.tick = (it, p) => { baseTick(it, p); ri.color = Fx.Hdr(foam, 0.9f * it.img.color.a); };
            }
        }

        /// <summary>
        /// One sprite thrown with <paramref name="v"/>, pulled down by <paramref name="g"/>, its tip turned along its
        /// motion (or spinning at <paramref name="spin"/> degrees a second), fading from <paramref name="fadeFrom"/> of its
        /// life. With <paramref name="panel"/> it also fades out at the boss panel's edges. Alpha blended.
        /// </summary>
        static FxItem Flung(Vector2 at, Vector2 v, float g, Sprite sp, float size, float life, Color col, float alpha, float spin, bool real, NukexTuning panel = null, float fadeFrom = 0.6f)
        {
            if (S == null) return null;
            if (FxArt.Usable("tide-drop") && sp == Drop) { col = Color.white; size *= 1.7f; }   // the painted drop keeps its own blue
            float aspect = sp != null && sp.rect.height > 0 ? sp.rect.width / sp.rect.height : 1;
            var sz = new Vector2(size * aspect, size);
            float rot0 = Fx.Rand(0, 360);
            return S.Sprite(FxLayer.Impact, sp, at, sz, Fx.Hdr(col, alpha), FxMat.Alpha(), life, (it, p) =>
            {
                float t = it.age;
                var vel = v + new Vector2(0, -g * t);
                var pos = at + v * t + new Vector2(0, -0.5f * g * t * t);
                it.rt.anchoredPosition = pos;
                it.rt.localRotation = Quaternion.Euler(0, 0, spin != 0 ? rot0 + spin * t : Deg(-vel) - 90);
                float edge = panel != null ? PanelMask(pos, panel) : 1;
                it.img.color = Fx.Hdr(col, alpha * edge * (1 - Ease.InQuad(Ease.Win(p, fadeFrom, 1))));
            }, 0, real);
        }

        /// <summary>1 inside the boss panel, falling to 0 over panelFade canvas px at its sides, floor and top.</summary>
        static float PanelMask(Vector2 q, NukexTuning u)
        {
            float f = Mathf.Max(1f, u.panelFade);
            float x = Mathf.Min(Mathf.Clamp01((q.x - u.panelX.x) / f), Mathf.Clamp01((u.panelX.y - q.x) / f));
            float y = Mathf.Min(Mathf.Clamp01((q.y - u.panelY.x) / f), Mathf.Clamp01((u.panelY.y - q.y) / f));
            return x * y;
        }

        /// <summary>
        /// The wave body's alpha share at canvas point <paramref name="q"/>: 0 at the panel's sides fading in over
        /// maskSideFeather, 0 at the wave floor fading in over maskBottomFeather, and held to labelAlpha (of the body's
        /// waveAlpha) below labelTop so the boss labels read through it.
        /// </summary>
        static float WaveMask(Vector2 q, NukexTuning u)
        {
            float side = Mathf.Max(1f, u.maskSideFeather);
            float x = Mathf.SmoothStep(0, 1, Mathf.Clamp01((q.x - u.maskLeft) / side)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01((u.maskRight - q.x) / side));
            float floor = Mathf.SmoothStep(0, 1, Mathf.Clamp01((q.y - u.waveBottom) / Mathf.Max(1f, u.maskBottomFeather)));
            float low = Mathf.Clamp01(u.labelAlpha / Mathf.Max(0.01f, u.waveAlpha));
            float label = Mathf.Lerp(low, 1, Mathf.SmoothStep(0, 1, Mathf.Clamp01((q.y - u.labelTop) / Mathf.Max(1f, u.labelFeather))));
            return x * Mathf.Min(floor, label);
        }

        // ------------------------------------------------------------------ backwash heal (real time, like the heal number)

        /// <summary>
        /// The water falls back on the team: one drop per standing card arcs down from the boss panel's floor, turning
        /// from sea blue to the heal green, with a few fading copies behind, and lands on the card's top edge at
        /// <paramref name="delay"/> + backTravel. Then the card gets the heal: a splash, a frame of green water running
        /// down both sides from the top, bubbles up its sides clear of the number, and the HUD's own card glow.
        /// </summary>
        public static void Backwash(HeroesFx fx, int slot, Vector2 from, float delay, NukexTuning u)
        {
            if (S == null) return;
            var to = HeroesFx.CardTop(slot) + new Vector2(0, 14);
            var ctl = (from + to) * 0.5f + new Vector2(0, u.backArc);
            float travel = Mathf.Max(0.05f, u.backTravel), size = u.backDropSize;
            Color c0 = u.sea, c1 = u.life;
            for (int q = u.backTrail; q >= 0; q--)
            {
                float lag = q * 0.035f, sc = Mathf.Pow(0.72f, q), fade = q == 0 ? 1 : 0.5f / q;
                var it0 = S.Sprite(FxLayer.Impact, Drop, from, Vector2.one * size * sc, Fx.Hdr(c0, 0), FxMat.Alpha(), travel, (it, p) =>
                {
                    float e = Ease.InQuad(p) * 0.6f + p * 0.4f;
                    var pos = Bez(from, ctl, to, e); var vel = BezD(from, ctl, to, e);
                    it.rt.anchoredPosition = pos;
                    it.rt.localRotation = Quaternion.Euler(0, 0, Deg(-vel) - 90);
                    it.rt.sizeDelta = new Vector2(size * sc * 0.8f, size * sc);
                    it.img.color = Fx.Hdr(Color.Lerp(c0, c1, Ease.InQuad(p)), fade * Mathf.Clamp01(p * 8));
                }, delay + lag, true);
                if (q == 0) it0.done = _ => Land(fx, slot, u);
            }
        }

        static void Land(HeroesFx fx, int slot, NukexTuning u)
        {
            if (S == null) return;
            HealLanded = true;
            var top = HeroesFx.CardTop(slot) + new Vector2(0, 14);
            // two or three filled drops hop up off the card's top edge; at splashGravity and splashLife they stay above
            // it (y = vy t - g t^2 / 2 is still above 0 at the end of their life), clear of the name line under it
            int n = Mathf.Max(1, Scaled(Random.Range(u.splashDrops.x, u.splashDrops.y + 1)));
            for (int i = 0; i < n; i++)
            {
                float ang = n == 1 ? 90 : Mathf.Lerp(55, 125, i / (float)(n - 1)) + Fx.Rand(-6, 6);
                Flung(top, Dir(ang) * Fx.Rand(u.splashSpeed.x, u.splashSpeed.y), u.splashGravity, Drop, Fx.Rand(u.splashSize.x, u.splashSize.y), u.splashLife, u.splashColour, u.splashAlpha, 0, true);
            }
            StyleHealNumber(slot, u);
            CardFrame(slot, u);
            Bubbles(slot, u);
            if (fx != null) fx.CardGlow(slot, 0.6f);
        }

        /// <summary>
        /// A heal-green oval glow (260 x 340, FxShape.Glow) on hero <paramref name="slot"/>: it swells in, holds a beat and fades.
        /// It replaces the ribbon that ran round the old 192 x 470 card box. Real time.
        /// </summary>
        static void CardFrame(int slot, NukexTuning u)
        {
            var g = S.Group(FxLayer.Impact, HeroesFx.Card(slot), u.frameLife, null, 0, true);
            var oval = KindsBKit.Child(g.rt, FxShape.Glow, Vector2.zero, KindsBKit.GlowSize, Fx.Hdr(u.life, 0), FxMat.Add(1.6f));
            Color col = u.life; float peak = u.frameAlpha;
            g.tick = (it, p) =>
            {
                it.rt.localScale = Vector3.one * (1 + 0.08f * (1 - Ease.OutCubic(p)));
                oval.color = Fx.Hdr(col, peak * Ease.Win(p, 0, 0.2f) * (1 - Ease.InQuad(Ease.Win(p, 0.5f, 1))));
            };
        }

        /// <summary>Points round a rounded rectangle, starting at the top centre and going clockwise.</summary>
        static Vector2[] RoundRect(Vector2 c, Vector2 half, float rad, int n)
        {
            var outline = new List<Vector2>();
            // corners clockwise from top right; each corner 6 points
            Vector2[] centres = { c + new Vector2(half.x - rad, half.y - rad), c + new Vector2(half.x - rad, -half.y + rad), c + new Vector2(-half.x + rad, -half.y + rad), c + new Vector2(-half.x + rad, half.y - rad) };
            float[] a0 = { 90, 0, -90, -180 };
            outline.Add(c + new Vector2(0, half.y));
            for (int k = 0; k < 4; k++)
                for (int j = 0; j <= 6; j++) outline.Add(centres[k] + Dir(a0[k] - 90f * j / 6f) * rad);
            outline.Add(c + new Vector2(0, half.y));
            // resample evenly by length
            float total = 0; for (int i = 1; i < outline.Count; i++) total += Vector2.Distance(outline[i - 1], outline[i]);
            var res = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float d = total * i / n;
                for (int j = 1; j < outline.Count; j++)
                {
                    float seg = Vector2.Distance(outline[j - 1], outline[j]);
                    if (d <= seg || j == outline.Count - 1) { res[i] = Vector2.Lerp(outline[j - 1], outline[j], seg > 0 ? Mathf.Clamp01(d / seg) : 0); break; }
                    d -= seg;
                }
            }
            return res;
        }

        /// <summary>Heal-green bubbles rising up both sides of a card, inside its edge and clear of the centred number. Real time.</summary>
        static void Bubbles(int slot, NukexTuning u)
        {
            var c = HeroesFx.Card(slot); var sz = KindsBKit.CardSize;
            int per = Scaled(u.bubblesPerSide);
            Color col = u.life; float aMax = u.bubbleAlpha;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < per; i++)
                {
                    float x = c.x + side * (sz.x * 0.5f - 18) + Fx.Rand(-6, 6), size = Fx.Rand(u.bubbleSize.x, u.bubbleSize.y), ph = Fx.Rand(0, 6.28f);
                    float y0 = c.y - sz.y * 0.42f, y1 = c.y + sz.y * 0.12f, life = Fx.Rand(0.6f, 0.85f);
                    S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), new Vector2(x, y0), Vector2.one * size, Fx.Hdr(col, 0), FxMat.Alpha(), life, (it, p) =>
                    {
                        it.rt.anchoredPosition = new Vector2(x + Mathf.Sin(p * 8f + ph) * 5f, Mathf.Lerp(y0, y1, Ease.OutQuad(p)));
                        it.img.color = Fx.Hdr(col, aMax * Ease.Win(p, 0, 0.15f) * (1 - Ease.InQuad(Ease.Win(p, 0.65f, 1))));
                    }, i * 0.08f, true);
                }
        }

        /// <summary>A soft dark disc under the big hit number for its first moments, kept last on the Impact layer so the wave never covers it.</summary>
        public static void NumberBacking(Vector2 boss, NukexTuning u)
        {
            if (S == null) return;
            var pos = boss + Tuning<DamageNumbersTuning>.I.bigNumber.offset;
            Color col = u.numberBacking; float peak = u.numberBackingAlpha, life = u.numberBackingLife;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), pos, u.numberBackingSize, Fx.Hdr(col, peak), FxMat.Alpha(), life, (it, p) =>
            {
                it.rt.SetAsLastSibling();
                it.img.color = Fx.Hdr(col, peak * (1 - Ease.InQuad(Ease.Win(p, 0.6f, 1))));
            }, 0, true);
        }

        /// <summary>
        /// Makes card <paramref name="slot"/>'s heal number read over its portrait: the HUD pops it a moment after the
        /// drop lands (its hold ends), so this looks for it on the Numbers layer for half a second. Once found it turns
        /// healText at healTextSize with a healEdgePx healEdge edge (eight offset copies, as DamageNumbers' DarkEdge),
        /// over a healDisc disc for healDiscLife seconds on the Impact layer, under the number. Real time.
        /// </summary>
        static void StyleHealNumber(int slot, NukexTuning u)
        {
            var layer = S.Layer(FxLayer.Numbers);
            if (layer == null) return;
            var heal = Tuning<DamageNumbersTuning>.I.heal;
            var want = HeroesFx.Card(slot) + heal.offset;
            bool found = false;
            var poll = S.Group(FxLayer.Screen, Vector2.zero, 0.5f, null, 0, true);
            poll.tick = (it, p) =>
            {
                if (found) return;
                for (int i = layer.childCount - 1; i >= 0; i--)
                {
                    var ch = layer.GetChild(i) as RectTransform;
                    if (ch == null || ch.name == "nukex_heal") continue;
                    var t = ch.GetComponent<TextMeshProUGUI>();
                    if (t == null || string.IsNullOrEmpty(t.text) || t.text[0] != '+') continue;
                    if ((ch.anchoredPosition - want).sqrMagnitude > 90f * 90f) continue;
                    found = true; ch.name = "nukex_heal";
                    Restyle(ch, t, heal.life + 0.2f, u);
                    break;
                }
            };
        }

        static void Restyle(RectTransform rt, TextMeshProUGUI t, float life, NukexTuning u)
        {
            t.fontSize = u.healTextSize;
            var face = u.healText; face.a = t.color.a; t.color = face;
            Color edge = u.healEdge; float px = u.healEdgePx;
            var copies = new TextMeshProUGUI[9];
            int n = 0;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    copies[n++] = CopyText(t, "heal_edge", new Vector2(dx, dy) * px);
                }
            copies[8] = CopyText(t, "heal_face", Vector2.zero);
            void Sync()
            {
                if (t == null) return;
                var col = t.color;
                for (int i = 0; i < 9; i++)
                {
                    var c = copies[i];
                    if (c == null) continue;
                    if (t.font != null && c.font != t.font) c.font = t.font;
                    c.text = t.text; c.fontSize = t.fontSize; c.fontStyle = t.fontStyle; c.alignment = t.alignment; c.characterSpacing = t.characterSpacing;
                    c.color = i < 8 ? new Color(edge.r, edge.g, edge.b, edge.a * col.a) : col;
                }
            }
            t.enabled = false;
            Sync();
            S.Group(FxLayer.Screen, Vector2.zero, life, (it, p) => Sync(), 0, true);

            Color disc = u.healDisc; float peak = u.healDiscAlpha;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), rt.anchoredPosition, u.healDiscSize, Fx.Hdr(disc, peak), FxMat.Alpha(), u.healDiscLife, (it, p) =>
            {
                if (rt != null) it.rt.anchoredPosition = rt.anchoredPosition;   // follows the number as it rises
                it.rt.SetAsLastSibling();   // over the card frames, still under the Numbers layer
                it.img.color = Fx.Hdr(disc, peak * (1 - Ease.InQuad(Ease.Win(p, 0.7f, 1))));
            }, 0, true);
        }

        static TextMeshProUGUI CopyText(TextMeshProUGUI t, string name, Vector2 off)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(t.rectTransform, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f); rt.offsetMin = off; rt.offsetMax = off;
            var c = go.AddComponent<TextMeshProUGUI>();
            c.raycastTarget = false; c.textWrappingMode = TextWrappingModes.NoWrap; c.overflowMode = TextOverflowModes.Overflow;
            return c;
        }

        // ------------------------------------------------------------------ private helpers

        /// <summary>
        /// A textured quad drawn as a grid of vertices whose alpha comes from <see cref="WaveMask"/> at each vertex's canvas
        /// position (the group's position and scale applied), so the wave fades at the panel's sides, its floor and over
        /// the boss labels wherever it sits and however it is scaled. Rebuilt every frame by <see cref="Rig.Show"/>.
        /// </summary>
        public sealed class WaveMesh : MaskableGraphic
        {
            [System.NonSerialized] public Texture tex; [System.NonSerialized] public Rect local; [System.NonSerialized] public RectTransform origin;
            [System.NonSerialized] public NukexTuning u;
            const int N = 24;   // about 36 canvas px between columns on the widest wave, finer than the 60 px side fade
            public override Texture mainTexture => tex != null ? tex : s_WhiteTexture;

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (origin == null || u == null) return;
                var o = origin.anchoredPosition; var sc = origin.localScale; var tint = color;
                for (int j = 0; j < N; j++)
                    for (int i = 0; i < N; i++)
                    {
                        float uu = i / (N - 1f), vv = j / (N - 1f);
                        var lp = new Vector2(local.xMin + uu * local.width, local.yMin + vv * local.height);
                        var c = tint; c.a *= WaveMask(o + new Vector2(lp.x * sc.x, lp.y * sc.y), u);
                        vh.AddVert(lp, c, new Vector4(uu, vv, 0, 0));
                    }
                for (int j = 0; j < N - 1; j++)
                    for (int i = 0; i < N - 1; i++)
                    {
                        int k = j * N + i;
                        vh.AddTriangle(k, k + N, k + N + 1); vh.AddTriangle(k, k + N + 1, k + 1);
                    }
            }
        }

        static WaveMesh NewWaveMesh(RectTransform parent, Texture tex, Rect local, NukexTuning u)
        {
            var go = new GameObject(tex != null ? tex.name : "wave", typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            // at the group's origin, so the vertices are in the group's local canvas px
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.anchoredPosition = Vector2.zero;
            rt.pivot = new Vector2(local.width > 0 ? -local.xMin / local.width : 0.5f, local.height > 0 ? -local.yMin / local.height : 0.5f);
            rt.sizeDelta = local.size;
            var m = go.AddComponent<WaveMesh>();
            m.raycastTarget = false; m.material = FxMat.Alpha(); m.tex = tex; m.local = local; m.origin = parent; m.u = u;
            m.color = new Color(1, 1, 1, 0);
            return m;
        }

        delegate Color Shade(float x, float y, float coverage, float edgeDist);

        /// <summary>
        /// Rasterises a polygon (texel coordinates) with <paramref name="ss"/> x <paramref name="ss"/> supersampling; the
        /// shade gets the texel centre, the coverage and the distance in texels to the nearest edge.
        /// </summary>
        static Texture2D Raster(string name, int w, int h, Vector2[] poly, int ss, Shade shade)
        {
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                            if (InPoly(new Vector2(x + (sx + 0.5f) / ss, y + (sy + 0.5f) / ss), poly)) hit++;
                    float cov = hit / (float)(ss * ss);
                    if (cov <= 0) { px[y * w + x] = new Color(1, 1, 1, 0); continue; }
                    var q = new Vector2(x + 0.5f, y + 0.5f);
                    float d = float.MaxValue;
                    for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++) d = Mathf.Min(d, SegDist(q, poly[j], poly[i]));
                    px[y * w + x] = shade(q.x, q.y, cov, d);
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels(px); tex.Apply(false, true);
            return tex;
        }

        static Sprite ToSprite(Texture2D tex, Vector2 pivot)
        {
            var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, 100f, 0, SpriteMeshType.FullRect);
            sp.name = tex.name;
            return sp;
        }

        static float SegDist(Vector2 q, Vector2 a, Vector2 b)
        {
            var ab = b - a; float l = ab.sqrMagnitude;
            float t = l > 1e-6f ? Mathf.Clamp01(Vector2.Dot(q - a, ab) / l) : 0;
            return Vector2.Distance(q, a + ab * t);
        }

        static bool InPoly(Vector2 q, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                var a = poly[i]; var b = poly[j];
                if ((a.y > q.y) != (b.y > q.y) && q.x < (b.x - a.x) * (q.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        static readonly Dictionary<Sprite, Sprite> feathered = new Dictionary<Sprite, Sprite>();

        /// <summary>A copy of a painted plate with a radial alpha mask (full inside <paramref name="from"/> of the radius, 0 at the edge), through a render texture.</summary>
        static Sprite Feathered(Sprite src, float from, int res)
        {
            if (feathered.TryGetValue(src, out var done) && done != null) return done;
            Sprite sp = null;
            try
            {
                var r = src.textureRect; var tex = src.texture;
                float scale = Mathf.Min(1, res / Mathf.Max(1f, Mathf.Max(r.width, r.height)));
                int w = Mathf.Max(8, Mathf.RoundToInt(r.width * scale)), h = Mathf.Max(8, Mathf.RoundToInt(r.height * scale));
                var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var prev = RenderTexture.active;
                Graphics.Blit(tex, rt, new Vector2(r.width / tex.width, r.height / tex.height), new Vector2(r.x / tex.width, r.y / tex.height));
                RenderTexture.active = rt;
                var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { name = src.name + "_nukex_soft", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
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
                        float m = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - from) / span));
                        int i = y * w + x;
                        px[i].a = (byte)Mathf.RoundToInt(px[i].a * m);
                    }
                }
                outTex.SetPixels32(px); outTex.Apply(false, true);
                sp = ToSprite(outTex, new Vector2(0.5f, 0.5f));
            }
            catch (System.Exception) { sp = null; }
            feathered[src] = sp;
            return sp;
        }

        /// <summary>
        /// A ribbon through points in play px: per point a width and an alpha, four vertices across so the solid middle
        /// has a soft edge <c>soft</c> px wide inside each side. Closed ribbons join the last point to the first.
        /// </summary>
        sealed class Ribbon : MaskableGraphic
        {
            [System.NonSerialized] public Vector2[] pos; [System.NonSerialized] public float[] wid; [System.NonSerialized] public float[] alpha;
            [System.NonSerialized] public int count; [System.NonSerialized] public bool closed; [System.NonSerialized] public float soft;

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                int n = count;
                if (pos == null || n < 2) return;
                var tint = color;
                for (int i = 0; i < n; i++)
                {
                    Vector2 a = closed ? pos[(i - 1 + n) % n] : pos[Mathf.Max(0, i - 1)];
                    Vector2 b = closed ? pos[(i + 1) % n] : pos[Mathf.Min(n - 1, i + 1)];
                    var t = b - a;
                    if (t.sqrMagnitude < 1e-6f) t = Vector2.right;
                    t.Normalize();
                    var nrm = new Vector2(-t.y, t.x);
                    float h = wid[i] * 0.5f, s = Mathf.Min(soft, h);
                    var c = tint; c.a *= Mathf.Clamp01(alpha[i]);
                    var e = c; e.a = 0;
                    vh.AddVert(pos[i] - nrm * h, e, Vector4.zero);
                    vh.AddVert(pos[i] - nrm * (h - s), c, Vector4.zero);
                    vh.AddVert(pos[i] + nrm * (h - s), c, Vector4.zero);
                    vh.AddVert(pos[i] + nrm * h, e, Vector4.zero);
                }
                int segs = closed ? n : n - 1;
                for (int i = 0; i < segs; i++)
                {
                    int k = i * 4, m = (i + 1) % n * 4;
                    for (int j = 0; j < 3; j++) { vh.AddTriangle(k + j, m + j, m + j + 1); vh.AddTriangle(k + j, m + j + 1, k + j + 1); }
                }
            }
        }

        static Ribbon NewRibbon(RectTransform parent, Material mat, int cap, bool closed, float soft)
        {
            var go = new GameObject("ribbon", typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            Anchor(rt);
            rt.sizeDelta = new Vector2(1080, 2400);   // the play area, so nothing culls it; vertices are play px from its corner
            var rb = go.AddComponent<Ribbon>();
            rb.raycastTarget = false; rb.material = mat;
            rb.pos = new Vector2[cap]; rb.wid = new float[cap]; rb.alpha = new float[cap]; rb.count = 0; rb.closed = closed; rb.soft = soft;
            return rb;
        }

        static void Anchor(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero; rt.anchoredPosition = Vector2.zero;
        }

        /// <summary>A child image of a group, placed in the group's local canvas px with the given pivot.</summary>
        static Image Part(RectTransform parent, Sprite sp, Vector2 pos, Vector2 size, Color col, Material mat, Vector2 pivot)
        {
            var go = new GameObject(sp != null ? sp.name : "part", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.sprite = sp; img.color = col; img.material = mat; img.raycastTarget = false;
            return img;
        }
    }
}
