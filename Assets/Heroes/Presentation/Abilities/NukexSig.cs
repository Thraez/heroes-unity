using System.Collections.Generic;
using Heroes.VFX;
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

        static Sprite tooth, toothRim, drop, wave;
        const int ToothW = 64, ToothH = 128;

        /// <summary>
        /// A fang, tip at the top, its point hooking to the right (clockwise, the way the wave curls), with a rounded root
        /// at the bottom. White, shape in alpha, so it takes any tint. The pivot for a claw is its root: (0.4, 0.06).
        /// </summary>
        public static Sprite Tooth => tooth != null ? tooth : tooth = MakeTooth(false);
        /// <summary>The fang's rim only (about 4 texels, 4 to 5 canvas px on a 140 px tooth), to lay over <see cref="Tooth"/>.</summary>
        public static Sprite ToothRim => toothRim != null ? toothRim : toothRim = MakeTooth(true);
        /// <summary>A round water drop with a short tip at the top.</summary>
        public static Sprite Drop => drop != null ? drop : drop = MakeDrop();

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
        /// The wave, coloured in the texture (tinted white when drawn): navy at the foot through sea blue to shallow blue
        /// at the top, lighter curl lines round the barrel, and foam along the crest and lip. The tail and foot fade out so
        /// no straight edge shows. Built once from the tuning colours of the first Riptide.
        /// </summary>
        public static Sprite Wave(NukexTuning u)
        {
            if (wave != null) return wave;
            var poly = new Vector2[WavePoly.Length];
            for (int i = 0; i < poly.Length; i++) poly[i] = new Vector2(WavePoly[i].x * WaveTW, WavePoly[i].y * WaveTH);
            Color navy = u.navy, sea = u.sea, shallow = u.shallow, foam = u.foam; float foamPx = u.foamTexels, bodyA = u.waveAlpha;
            var tex = Raster("nukex_wave", WaveTW, WaveTH, poly, 2, (x, y, cov, d) =>
            {
                if (cov <= 0) return new Color(0, 0, 0, 0);
                float uu = x / WaveTW, vv = y / WaveTH;
                var col = vv < 0.55f ? Color.Lerp(navy, sea, vv / 0.55f) : Color.Lerp(sea, shallow, (vv - 0.55f) / 0.45f);
                // curl lines: arcs round the barrel's centre on its upper side, so the eye follows the curl
                float dx = x - 0.86f * WaveTW, dy = y - 0.58f * WaveTH, r = Mathf.Sqrt(dx * dx + dy * dy) / WaveTH;
                if (r > 0.12f && r < 0.42f && dy > -0.06f * WaveTH)
                {
                    float line = Mathf.Pow(Mathf.Max(0, Mathf.Cos((r - 0.12f) * Mathf.PI * 2 / 0.075f)), 6);
                    col = Color.Lerp(col, shallow, 0.5f * line * Mathf.Clamp01((0.42f - r) / 0.12f));
                }
                // streaks of foam lying along the back slope
                float back = Mathf.Pow(Mathf.Max(0, Mathf.Sin(uu * 38f + vv * 9f)), 18) * Mathf.SmoothStep(0, 1, (vv - 0.3f) / 0.3f) * (1 - uu) * 0.35f;
                col = Color.Lerp(col, foam, back);
                // foam on the crest and lip edge
                float crest = Mathf.SmoothStep(0, 1, Mathf.Clamp01((uu - 0.5f) / 0.12f)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01((vv - 0.42f) / 0.12f));
                float f = (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((d - foamPx + 1.5f) / 3f))) * crest;
                col = Color.Lerp(col, foam, f);
                float fade = Mathf.SmoothStep(0, 1, Mathf.Clamp01(uu / 0.14f)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01(vv / 0.07f));
                col.a = cov * fade * Mathf.Lerp(bodyA, 1, f);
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

        /// <summary>The wave as drawn: a group whose origin is the front foot, the body, an optional plate under it, and claws.</summary>
        public sealed class Rig
        {
            public FxItem item; public Image body, plate; public readonly List<Image> clawBody = new List<Image>(), clawRim = new List<Image>();
            public float W, H, clawH;
            public Color clawCol, rimCol; public float rimAlpha;

            /// <summary>Sets the whole wave's alpha and each claw's share of it.</summary>
            public void Show(float a, float claws, float plateAlpha)
            {
                if (body != null) body.color = new Color(1, 1, 1, a);
                if (plate != null) plate.color = new Color(1, 1, 1, plateAlpha * a);
                for (int i = 0; i < clawBody.Count; i++)
                {
                    clawBody[i].color = Fx.Hdr(clawCol, a * claws);
                    clawRim[i].color = Fx.Hdr(rimCol, rimAlpha * a * claws);
                }
            }
        }

        /// <summary>Builds the wave at <paramref name="front"/> (its foot under the hook), hidden until <see cref="Rig.Show"/>.</summary>
        public static Rig BuildWave(Vector2 front, float W, float H, int claws, Sprite plateArt, NukexTuning u, float life, bool real)
        {
            if (S == null) return null;
            var r = new Rig { W = W, H = H, clawH = H * u.clawHeight, clawCol = u.foam, rimCol = u.navy, rimAlpha = 0.85f };
            r.item = S.Group(FxLayer.Impact, front, life, null, 0, real);
            if (plateArt != null)
            {
                var soft = Feathered(plateArt, u.plateFeather, u.plateMaskRes);
                float ph = H * u.plateScale, pw = ph * (plateArt.rect.height > 0 ? plateArt.rect.width / plateArt.rect.height : 1);
                r.plate = Part(r.item.rt, soft, new Vector2(-W * 0.2f, H * 0.55f), new Vector2(pw, ph), new Color(1, 1, 1, 0), FxMat.Alpha(), new Vector2(0.5f, 0.5f));
            }
            r.body = Part(r.item.rt, Wave(u), Vector2.zero, new Vector2(W, H), new Color(1, 1, 1, 0), FxMat.Alpha(), new Vector2(1, 0));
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
        /// One tooth thrown by a Tide gem: from <paramref name="flare"/> it rises riseHeight off the gem pointing up and
        /// swells, then flies a bowed path (tip first) and lands on <paramref name="target"/> at arriveAt, shrinking to
        /// arriveScale, where it becomes a claw of the wave. Alpha blended: a sea-blue body with a foam rim, a few fading
        /// copies behind. Returns the items so the shot owns them.
        /// </summary>
        public static void ThrowTooth(CineShot s, Vector2 home, Vector2 target, float flare, float side, NukexTuning u)
        {
            var p0 = home + new Vector2(0, u.riseHeight);
            var mid = (p0 + target) * 0.5f;
            var perp = new Vector2(-(target - p0).y, (target - p0).x).normalized;
            var p1 = mid + perp * u.throwBow * side;
            float riseEnd = flare + u.riseTime, arrive = Mathf.Max(riseEnd + 0.04f, u.arriveAt), arriveScale = u.arriveScale;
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
                float w = Ease.Win(t, riseEnd, arrive), e = Ease.InQuad(w) * 0.55f + w * 0.45f;
                pos = Bez(p0, p1, target, e);
                var vel = BezD(p0, p1, target, e);
                rot = vel.sqrMagnitude > 1 ? Deg(vel) - 90 : 0;
                scale = Mathf.Lerp(1, arriveScale, e);
                a = 1;
                return true;
            }

            Color body = u.sea, rimC = u.foam; float rimA = u.toothRimAlpha;
            for (int q = u.throwTrail; q >= 1; q--)
            {
                float lag = q * u.throwTrailLag, sc = Mathf.Pow(0.86f, q), fade = u.throwTrailAlpha / q;
                s.Own(s.S.Sprite(FxLayer.Impact, Tooth, home, full, Fx.Hdr(u.deep, 0), FxMat.Alpha(), 9f, (it, p) =>
                {
                    if (s.t - lag < riseEnd || !State(s.t - lag, out var pos, out var k, out var rot, out _)) { it.img.color = Fx.Hdr(u.deep, 0); return; }
                    it.rt.anchoredPosition = pos; it.rt.sizeDelta = full * k * sc; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                    it.img.color = Fx.Hdr(u.deep, fade);
                }, 0, true)).rt.pivot = new Vector2(0.4f, 0.4f);
            }
            s.Own(s.S.Sprite(FxLayer.Impact, Tooth, home, full, Fx.Hdr(body, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                bool on = State(s.t, out var pos, out var k, out var rot, out var a);
                it.rt.anchoredPosition = pos; it.rt.sizeDelta = full * k; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                it.img.color = Fx.Hdr(body, on ? a : 0);
            }, 0, true)).rt.pivot = new Vector2(0.4f, 0.4f);
            s.Own(s.S.Sprite(FxLayer.Impact, ToothRim, home, full, Fx.Hdr(rimC, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                bool on = State(s.t, out var pos, out var k, out var rot, out var a);
                it.rt.anchoredPosition = pos; it.rt.sizeDelta = full * k; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                it.img.color = Fx.Hdr(rimC, on ? rimA * a : 0);
            }, 0, true)).rt.pivot = new Vector2(0.4f, 0.4f);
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
                        var lip = new Vector2(x - W * 0.05f, start.y + H * sy * Fx.Rand(0.45f, 0.95f));
                        Flung(lip, Dir(Fx.Rand(-10, 70)) * Fx.Rand(300, 700), 1600, Drop, Fx.Rand(14, 26), Fx.Rand(0.3f, 0.5f), Color.Lerp(u.shallow, u.foam, Fx.Rand(0.2f, 1f)), 0.95f, 0, false);
                    }
                if (!tore && x >= boss.x) { tore = true; Tear(boss, w, u); }
            };
        }

        /// <summary>Claw tears raked across the boss (pale foam over a navy shadow, fading to sea blue), spray and torn teeth.</summary>
        static void Tear(Vector2 boss, float w, NukexTuning u)
        {
            int n = Mathf.Max(1, u.rakeCount);
            for (int i = 0; i < n; i++)
            {
                float off = (i - (n - 1) * 0.5f) * u.rakeGap;
                var at = boss + new Vector2(Fx.Rand(-30, 30) - u.rakeSize.x * 0.5f, off);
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
            int spray = Scaled(u.sprayCount + Mathf.RoundToInt(u.sprayGain * w));
            for (int i = 0; i < spray; i++)
                Flung(boss + Random.insideUnitCircle * 80, Dir(Fx.Rand(10, 100)) * Fx.Rand(u.spraySpeedMin, u.spraySpeedMax), u.sprayGravity, Drop,
                      Fx.Rand(u.spraySizeMin, u.spraySizeMax), Fx.Rand(0.45f, 0.8f), Color.Lerp(u.sea, u.foam, Fx.Rand(0, 1)), 0.95f, 0, false);
            int torn = Scaled(u.tornCount + Mathf.RoundToInt(u.tornGain * w));
            for (int i = 0; i < torn; i++)
            {
                float h = Fx.Rand(u.tornSize.x, u.tornSize.y);
                var it0 = Flung(boss + Random.insideUnitCircle * 60, Dir(Fx.Rand(-20, 160)) * Fx.Rand(300, 700), u.tornGravity, Tooth, h, Fx.Rand(0.6f, 0.9f), u.sea, 1f, Fx.Rand(-540, 540), false);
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
        /// motion (or spinning at <paramref name="spin"/> degrees a second), fading over its last 40%. Alpha blended.
        /// </summary>
        static FxItem Flung(Vector2 at, Vector2 v, float g, Sprite sp, float size, float life, Color col, float alpha, float spin, bool real)
        {
            if (S == null) return null;
            float aspect = sp != null && sp.rect.height > 0 ? sp.rect.width / sp.rect.height : 1;
            var sz = new Vector2(size * aspect, size);
            float rot0 = Fx.Rand(0, 360);
            return S.Sprite(FxLayer.Impact, sp, at, sz, Fx.Hdr(col, alpha), FxMat.Alpha(), life, (it, p) =>
            {
                float t = it.age;
                var vel = v + new Vector2(0, -g * t);
                it.rt.anchoredPosition = at + v * t + new Vector2(0, -0.5f * g * t * t);
                it.rt.localRotation = Quaternion.Euler(0, 0, spin != 0 ? rot0 + spin * t : Deg(-vel) - 90);
                it.img.color = Fx.Hdr(col, alpha * (1 - Ease.InQuad(Ease.Win(p, 0.6f, 1))));
            }, 0, real);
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
            int n = Scaled(u.splashDrops);
            for (int i = 0; i < n; i++)
                Flung(top, Dir(Fx.Rand(40, 140)) * Fx.Rand(200, 420), 1600, Drop, Fx.Rand(12, 22), Fx.Rand(0.3f, 0.45f), Color.Lerp(u.life, u.foam, Fx.Rand(0, 0.5f)), 0.95f, 0, true);
            CardFrame(slot, u);
            Bubbles(slot, u);
            if (fx != null) fx.CardGlow(slot, 0.6f);
        }

        /// <summary>
        /// A ribbon of heal-green water round card <paramref name="slot"/>, just outside its edge, running down both
        /// sides from the top centre in its first third, with a bright crest circling it, then fading. Real time.
        /// </summary>
        static void CardFrame(int slot, NukexTuning u)
        {
            var g = S.Group(FxLayer.Impact, Vector2.zero, u.frameLife, null, 0, true);
            Anchor(g.rt);
            const int n = 96;
            var rb = NewRibbon(g.rt, FxMat.Alpha(), n, true, 4);
            var c = HeroesFx.Card(slot); var half = KindsBKit.CardSize * 0.5f + Vector2.one * u.frameInflate;
            var pts = RoundRect(c, half, 22, n);
            Color col = u.life; float peak = u.frameAlpha, width = u.frameWidth;
            g.tick = (it, p) =>
            {
                float run = Ease.OutCubic(Ease.Win(p, 0, 0.32f));
                float fade = 1 - Ease.InQuad(Ease.Win(p, 0.6f, 1));
                for (int i = 0; i < n; i++)
                {
                    // pts[0] is the top centre and the points go round; distance from the top centre, 0..1 at the bottom centre
                    float d = Mathf.Min(i, n - i) / (n * 0.5f);
                    float shown = Mathf.Clamp01((run - d) * 12f + 1);
                    float crest = Mathf.Exp(-Mathf.Pow((Mathf.Repeat(i / (float)n - p * 1.6f, 1f) - 0.5f) * 9f, 2));
                    rb.pos[i] = pts[i];
                    rb.wid[i] = width * (0.75f + 0.5f * crest);
                    rb.alpha[i] = shown * (0.7f + 0.3f * crest);
                }
                rb.count = n;
                rb.color = Fx.Hdr(col, peak * fade);
                rb.SetVerticesDirty();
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

        // ------------------------------------------------------------------ private helpers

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
