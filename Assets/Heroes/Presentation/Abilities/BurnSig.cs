using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The Kindle payoff pieces (part 10, Pyra Flint), drawn in code so the ability reads with no painted art: the flint
    /// strike over her card (a crescent of flame licks, a gold flash and a spray of sparks toward the boss), the thrown
    /// ember (a three-layer flame with its tail trailing and burning wisps falling off it), the catch on the boss (a fan of
    /// flame tongues up the boss's lower body, sparks, a dark backing under the number, her painted fx plate as an extra
    /// layer if she ever gets one), and the Blaze: flames that keep licking the boss for as long as the rules say the
    /// burn lasts, one big tongue per move left, flaring and losing a tongue on every burn tick.
    /// Every flame is the same code-drawn teardrop in three alpha-blended layers (deep red, ember orange, gold core), so
    /// the colour stays fire and never adds up to white. Additive is used only for small highlights at brightness 1.
    /// Play px, y up: the boss centre is about (540, 1935), its feet about 255 px below that, the boss name and HP bar
    /// above y 2280, and the small burn tick numbers stack at x 870. Flames stay left of x 780 and below y 2100.
    /// </summary>
    public static class BurnSig
    {
        static FxStage S => FxStage.I;

        static int Scaled(int n) => S != null && S.feel != null ? Mathf.Max(1, Mathf.RoundToInt(n * S.feel.particleScale)) : n;
        static float Deg(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

        /// <summary>Three-step colour over life: hot to mid by <paramref name="k1"/>, mid to cold by 1.</summary>
        static Color Cool(Color hot, Color mid, Color cold, float p, float k1)
            => p < k1 ? Color.Lerp(hot, mid, p / Mathf.Max(0.001f, k1)) : Color.Lerp(mid, cold, Mathf.Clamp01((p - k1) / Mathf.Max(0.001f, 1 - k1)));

        // ------------------------------------------------------------------ the flame shape

        static Sprite flame;

        /// <summary>
        /// A flame tongue, tip up: a round bulb at the bottom that tapers to a pointed tip with a slight S lean, soft over
        /// the last 2 texels of its edge and fading over the top 15%. White, tinted by the image colour. Made once (64 x 128).
        /// </summary>
        public static Sprite Flame()
        {
            if (flame != null) return flame;
            const int w = 64, h = 128;
            var px = new Color32[w * h];
            const float bulb = 0.3f, half = 0.92f;
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                float hw, cx;
                if (v < bulb) { float q = (bulb - v) / bulb; hw = half * Mathf.Sqrt(Mathf.Max(0, 1 - q * q)); cx = 0; }
                else { float s = (v - bulb) / (1 - bulb); hw = half * Mathf.Pow(1 - s, 1.3f); cx = 0.16f * Mathf.Sin(s * Mathf.PI * 1.25f) * s; }
                float tip = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.85f, 1f, v));
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w * 2 - 1;
                    float inside = (hw - Mathf.Abs(u - cx)) * w * 0.5f;   // texels inside the edge
                    float a = Mathf.Clamp01(inside / 2f) * tip;
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255));
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { name = "burn_flame", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px); tex.Apply(false, true);
            flame = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
            flame.name = "burn_flame";
            return flame;
        }

        /// <summary>One flame in three nested layers, each pivoted at its base so it grows and sways from there.</summary>
        sealed class Tongue
        {
            public Image outer, mid, core;
            public RectTransform Root => outer.rectTransform;
        }

        static Tongue NewTongue(RectTransform parent, BurnTuning u)
        {
            var t = new Tongue();
            t.outer = Part(parent, Flame(), Vector2.zero, Vector2.zero, Fx.Hdr(u.flameOuter, 0), FxMat.Alpha());
            t.mid = Part(t.outer.rectTransform, Flame(), Vector2.zero, Vector2.zero, Fx.Hdr(u.flameMid, 0), FxMat.Alpha());
            t.core = Part(t.outer.rectTransform, Flame(), Vector2.zero, Vector2.zero, Fx.Hdr(u.flameCore, 0), FxMat.Alpha());
            float pv = u.flamePivot;
            foreach (var im in new[] { t.outer, t.mid, t.core }) im.rectTransform.pivot = new Vector2(0.5f, pv);
            // the inner layers hang from the outer layer's base point
            foreach (var im in new[] { t.mid, t.core }) { var r = im.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0.5f, pv); r.anchoredPosition = Vector2.zero; }
            return t;
        }

        /// <summary>Puts a tongue at <paramref name="basePos"/> (play px), <paramref name="w"/> x <paramref name="h"/>, leaning <paramref name="lean"/> degrees.</summary>
        static void Lay(Tongue t, Vector2 basePos, float w, float h, float lean, float alpha, BurnTuning u)
        {
            var r = t.Root;
            r.anchoredPosition = basePos; r.sizeDelta = new Vector2(w, h); r.localRotation = Quaternion.Euler(0, 0, lean);
            t.mid.rectTransform.sizeDelta = new Vector2(w * u.midScale.x, h * u.midScale.y);
            t.core.rectTransform.sizeDelta = new Vector2(w * u.coreScale.x, h * u.coreScale.y);
            alpha = Mathf.Clamp01(alpha);
            t.outer.color = Fx.Hdr(u.flameOuter, u.outerAlpha * alpha);
            t.mid.color = Fx.Hdr(u.flameMid, u.midAlpha * alpha);
            t.core.color = Fx.Hdr(u.flameCore, u.coreAlpha * alpha);
        }

        /// <summary>
        /// A loose flame on the effect clock: starts at <paramref name="at"/>, drifts with <paramref name="v"/>, shrinks,
        /// cools from ember to deep red and fades. Tip along <paramref name="lean"/> (0 = up).
        /// </summary>
        static void Wisp(Vector2 at, Vector2 v, float w, float h, float lean, float life, BurnTuning u, bool real = false)
        {
            if (S == null) return;
            Color hot = u.flameCore, mid = u.flameMid, cold = u.flameOuter;
            var it0 = S.Sprite(FxLayer.Impact, Flame(), at, new Vector2(w, h), Fx.Hdr(mid, 0), FxMat.Alpha(), life, (it, p) =>
            {
                it.rt.anchoredPosition = at + v * it.age;
                float k = 1 - Ease.InQuad(p);
                it.rt.sizeDelta = new Vector2(w * (0.4f + 0.6f * k), h * (0.3f + 0.7f * k));
                it.img.color = Fx.Hdr(Cool(hot, mid, cold, p, 0.35f), u.wispAlpha * (1 - Ease.InQuad(Mathf.Clamp01((p - 0.4f) / 0.6f))));
            }, 0, real);
            it0.rt.pivot = new Vector2(0.5f, u.flamePivot);
            it0.rt.localRotation = Quaternion.Euler(0, 0, lean);
        }

        /// <summary>
        /// One spark: a short streak thrown with <paramref name="v"/>, pulled down by gravity, turned along its flight,
        /// cooling from pale gold through ember to a dying red. Alpha blend at a little over 1, so it blooms gold, not white.
        /// </summary>
        static void Spark(Vector2 at, Vector2 v, float len, float wid, float life, BurnTuning u, bool real = false)
        {
            if (S == null) return;
            float g = u.sparkGravity;
            Color hot = u.sparkHot, mid = u.ember, cold = u.sparkCold;
            var it0 = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), at, new Vector2(len, wid), Fx.Hdr(hot, 1), FxMat.Alpha(u.sparkBright), life, (it, p) =>
            {
                float t = it.age;
                var vel = v + new Vector2(0, -g * t);
                it.rt.anchoredPosition = at + v * t + new Vector2(0, -0.5f * g * t * t);
                it.rt.localRotation = Quaternion.Euler(0, 0, Deg(vel));
                it.rt.sizeDelta = new Vector2(len * (1 - 0.5f * p), wid * (1 - 0.3f * p));
                it.img.color = Fx.Hdr(Cool(hot, mid, cold, p, 0.3f), 1 - Ease.InQuad(Mathf.Clamp01((p - 0.5f) / 0.5f)));
            }, 0, real);
            it0.rt.localRotation = Quaternion.Euler(0, 0, Deg(v));
        }

        /// <summary>A fan of sparks centred on <paramref name="angle"/>, <paramref name="arc"/> degrees wide.</summary>
        static void SparkFan(Vector2 at, float angle, float arc, int count, BurnTuning u, float speedMin, float speedMax, bool real = false)
        {
            for (int i = 0; i < count; i++)
            {
                float a = angle + Fx.Rand(-arc * 0.5f, arc * 0.5f);
                Spark(at + Random.insideUnitCircle * 10, Dir(a) * Fx.Rand(speedMin, speedMax), Fx.Rand(u.sparkLenMin, u.sparkLenMax), Fx.Rand(u.sparkWidthMin, u.sparkWidthMax),
                      Fx.Rand(u.sparkLifeMin, u.sparkLifeMax), u, real);
            }
        }

        /// <summary>A glowing ember mote that drifts up and cools, on the effect clock.</summary>
        static void Mote(Vector2 at, Vector2 v, float size, float life, BurnTuning u)
        {
            if (S == null) return;
            Color hot = u.sparkHot, mid = u.ember, cold = u.sparkCold;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), at, Vector2.one * size, Fx.Hdr(hot, 1), FxMat.Alpha(u.sparkBright), life, (it, p) =>
            {
                float t = it.age;
                it.rt.anchoredPosition = at + v * t + new Vector2(Mathf.Sin(t * 7f + at.x) * 10f, 0);
                it.rt.sizeDelta = Vector2.one * size * (1 - 0.5f * p);
                it.img.color = Fx.Hdr(Cool(hot, mid, cold, p, 0.3f), 1 - Ease.InQuad(Mathf.Clamp01((p - 0.5f) / 0.5f)));
            });
        }

        // ------------------------------------------------------------------ release: the flint strike

        /// <summary>
        /// The flint gauntlet strikes above her card: a crescent of flame licks swept left to right over the strike point,
        /// a gold flash with an ember glow behind it, and a spray of sparks fanned at <paramref name="toward"/> (the boss). Real time, like the
        /// cutscene beat it belongs to. Sits on the bottom board row and above the card top, off the card's name and HP.
        /// </summary>
        public static void Strike(Vector2 at, Vector2 toward, bool fromLeft, BurnTuning u)
        {
            if (S == null) return;
            // the ember glow behind the flash, alpha blended so it stays orange on the board
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, Vector2.one * u.strikeGlowSize, Fx.Hdr(u.ember, 0), FxMat.Alpha(), u.strikeLife, (it, p) =>
            {
                float k = Ease.Bump(p, 0.2f);
                it.rt.sizeDelta = Vector2.one * u.strikeGlowSize * (0.7f + 0.4f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(u.ember, u.strikeGlowAlpha * k);
            }, 0, true);
            // the swipe: flame licks laid along an arc over the strike point, appearing in turn, tips pointing out
            int n = Mathf.Max(3, u.swipeFlames);
            float a0 = fromLeft ? u.swipeFrom : 180 - u.swipeFrom, a1 = fromLeft ? u.swipeTo : 180 - u.swipeTo;
            var c = at + u.swipeCentre;
            for (int i = 0; i < n; i++)
            {
                float f = (float)i / (n - 1);
                float ang = Mathf.Lerp(a0, a1, f);
                var pos = c + Dir(ang) * u.swipeRadius;
                float size = Mathf.Lerp(0.7f, 1.15f, Mathf.Sin(f * Mathf.PI));   // fattest mid swipe
                float delay = f * u.swipeTime;
                float w = u.swipeFlame.x * size, h = u.swipeFlame.y * size;
                Color hot = u.flameCore, mid = u.flameMid, cold = u.flameOuter;
                var it0 = S.Sprite(FxLayer.Impact, Flame(), pos, Vector2.zero, Fx.Hdr(mid, 0), FxMat.Alpha(), u.swipeLife, (it, p) =>
                {
                    float grow = Ease.OutBack(Mathf.Clamp01(p / 0.25f), 2f);
                    float k = 1 - Ease.InQuad(Mathf.Clamp01((p - 0.35f) / 0.65f));
                    it.rt.sizeDelta = new Vector2(w * grow * (0.6f + 0.4f * k), h * grow * (0.5f + 0.5f * k));
                    it.img.color = Fx.Hdr(Cool(hot, mid, cold, p, 0.3f), k);
                }, delay, true);
                it0.rt.pivot = new Vector2(0.5f, u.flamePivot);
                it0.rt.localRotation = Quaternion.Euler(0, 0, ang - 90);
            }
            // the gold flash: a small star at brightness 1, the one additive piece
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Star), at, Vector2.one * u.strikeStarSize, Fx.Hdr(u.sparkHot, 1), FxMat.Add(1f), u.strikeStarLife, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * u.strikeStarSize * (1.2f - 0.7f * Ease.InQuad(p));
                it.rt.localRotation = Quaternion.Euler(0, 0, 20 + 90 * p);
                it.img.color = Fx.Hdr(Color.Lerp(u.sparkHot, u.ember, p), 1 - Ease.InQuad(p));
            }, 0, true);
            // the spray toward the boss
            var aim = toward - at;
            SparkFan(at, (aim.sqrMagnitude > 1 ? Deg(aim) : 90) + u.sprayLean, u.sprayArc, Scaled(u.sprayCount), u, u.spraySpeedMin, u.spraySpeedMax, true);
        }

        // ------------------------------------------------------------------ the thrown ember

        /// <summary>Head of the ember at progress p: eases in, on a curve <paramref name="arc"/> px off the straight line.</summary>
        static Vector2 EmberAt(Vector2 a, Vector2 b, float arc, float p)
        {
            float e = Ease.InQuad(p) * 0.5f + p * 0.5f;
            var at = Vector2.Lerp(a, b, e); at.y += arc * 4 * e * (1 - e);
            return at;
        }

        /// <summary>
        /// The ember thrown at the boss: a three-layer flame with its tip trailing behind it, an ember glow around it, and
        /// burning wisps and sparks shed along the way. Flies <paramref name="time"/> real seconds and lands on
        /// <paramref name="to"/>. Returns the driver, which the caller owns and removes at the impact.
        /// </summary>
        public static FxItem ThrowEmber(Vector2 from, Vector2 to, float arc, float time, BurnTuning u)
        {
            if (S == null) return null;
            time = Mathf.Max(0.05f, time);
            var g = S.Group(FxLayer.Impact, Vector2.zero, time + 0.1f, null, 0, true);
            Anchor(g.rt);
            var glow = Part(g.rt, FxTex.Get(FxShape.Glow), from, Vector2.one * u.emberGlowSize, Fx.Hdr(u.ember, 0), FxMat.Alpha());
            var head = NewTongue(g.rt, u);
            Vector2 last = from;
            float shed = 0;
            g.tick = (it, p) =>
            {
                float q = Mathf.Clamp01(it.age / time);
                var at = EmberAt(from, to, arc, q);
                var ahead = EmberAt(from, to, arc, Mathf.Min(1, q + 0.02f));
                var dir = ahead - at; if (dir.sqrMagnitude < 0.01f) dir = to - from;
                float grow = Ease.OutBack(Mathf.Clamp01(it.age / 0.08f), 1.6f);
                float flick = 0.9f + 0.1f * Mathf.PerlinNoise(it.age * 24f, 0.7f);
                // tip trails: the flame points back along the flight
                Lay(head, at, u.emberHead.x * grow, u.emberHead.y * grow * flick, Deg(-dir) - 90, 1, u);
                glow.rectTransform.anchoredPosition = at;
                glow.color = Fx.Hdr(u.ember, u.emberGlowAlpha * Mathf.Clamp01(grow));
                // wisps and sparks shed along this frame's stretch, so a fast frame leaves no gap
                shed += FxClock.RealDt * u.emberShedRate;
                while (shed >= 1)
                {
                    shed -= 1;
                    var pos = Vector2.Lerp(last, at, Fx.Rand(0, 1)) + Random.insideUnitCircle * 12;
                    float s = Fx.Rand(0.6f, 1f);
                    Wisp(pos, -dir.normalized * Fx.Rand(60, 140) + Vector2.up * 60, u.emberWisp.x * s, u.emberWisp.y * s, Deg(-dir) - 90, Fx.Rand(0.18f, 0.3f), u, true);
                    if (Fx.Rand(0, 1) < 0.5f) Spark(pos, new Vector2(Fx.Rand(-160, 160), Fx.Rand(-80, 120)), Fx.Rand(u.sparkLenMin, u.sparkLenMax) * 0.7f, u.sparkWidthMin, Fx.Rand(0.25f, 0.4f), u, true);
                }
                last = at;
            };
            return g;
        }

        // ------------------------------------------------------------------ impact: the ember catches

        /// <summary>
        /// The ember catches on the boss's lower body: an ember glow, a fan of flame tongues that leap up the body and
        /// settle, sparks all round and motes rising. Effect clock, so the hit-stop holds it at full size; not owned by the
        /// shot, so the fast cutscene does not cut it. The fan is clipped so no tip passes x 780 (the tick numbers) or y
        /// 2100 (under the boss name bar).
        /// </summary>
        public static void Catch(Vector2 at, BurnTuning u)
        {
            if (S == null) return;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at + u.catchGlowOffset, u.catchGlowSize, Fx.Hdr(u.ember, u.catchGlowAlpha), FxMat.Alpha(), u.catchLife, (it, p) =>
            {
                it.rt.sizeDelta = u.catchGlowSize * (0.8f + 0.3f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(Color.Lerp(u.ember, u.flameOuter, p), u.catchGlowAlpha * (1 - Ease.InQuad(p)));
            });
            int n = Mathf.Max(3, u.catchTongues);
            for (int i = 0; i < n; i++)
            {
                float f = (float)i / (n - 1);
                float ang = 90 + Mathf.Lerp(-u.catchSpread, u.catchSpread, f) + Fx.Rand(-6, 6);
                // tallest up the middle, shorter to the sides
                float len = Mathf.Lerp(u.catchLen.x, u.catchLen.y, Mathf.Sin(f * Mathf.PI)) * Fx.Rand(0.85f, 1.1f);
                var d = Dir(ang);
                if (d.x > 0.01f) len = Mathf.Min(len, (u.flameMaxX - at.x) / d.x);
                if (d.y > 0.01f) len = Mathf.Min(len, (u.flameMaxY - at.y) / d.y);
                if (len < 40) continue;
                float w = Fx.Rand(u.catchWidth.x, u.catchWidth.y);
                var root = at + d * u.catchRoot;
                float delay = Mathf.Abs(f - 0.5f) * 0.06f;
                var g = S.Group(FxLayer.Impact, Vector2.zero, u.catchLife, null, delay);
                Anchor(g.rt);
                var tg = NewTongue(g.rt, u);
                float seed = Fx.Rand(0, 10);
                g.tick = (it, p) =>
                {
                    float t = it.age;
                    float grow = Ease.OutBack(Mathf.Clamp01(t / u.catchIn), 1.8f);
                    float fall = Ease.InQuad(Mathf.Clamp01((t - u.catchHold) / Mathf.Max(0.01f, u.catchLife - u.catchHold)));
                    float flick = 0.88f + 0.12f * Mathf.PerlinNoise(t * 16f, seed);
                    float sway = 6 * Mathf.Sin(t * 11f + seed);
                    Lay(tg, root, w * (1 - 0.4f * fall), len * grow * flick * (1 - 0.6f * fall), ang - 90 + sway, 1 - fall, u);
                };
            }
            SparkFan(at + new Vector2(0, 40), 90, u.catchSparkArc, Scaled(u.catchSparkCount), u, u.catchSparkSpeed.x, u.catchSparkSpeed.y);
            int m = Scaled(u.catchMotes);
            for (int i = 0; i < m; i++)
                Mote(at + new Vector2(Fx.Rand(-u.catchMoteSpread, u.catchMoteSpread), Fx.Rand(-20, 80)), new Vector2(Fx.Rand(-40, 40), Fx.Rand(120, 260)),
                     Fx.Rand(u.moteSize.x, u.moteSize.y), Fx.Rand(0.7f, 1.2f), u);
        }

        /// <summary>
        /// A soft dark disc under the big damage number for its first moments, so the pale number reads over the fire.
        /// Kept last among the Impact layer's children every frame; real time, like the number.
        /// </summary>
        public static void NumberBacking(Vector2 boss, BurnTuning u)
        {
            if (S == null) return;
            var pos = boss + Tuning<DamageNumbersTuning>.I.bigNumber.offset + u.backingOffset;
            Color col = u.backing; float peak = u.backingAlpha, life = u.backingLife, fade = Mathf.Max(0.01f, u.backingFade);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), pos, u.backingSize, Fx.Hdr(col, peak), FxMat.Alpha(), life, (it, p) =>
            {
                it.rt.SetAsLastSibling();
                it.img.color = Fx.Hdr(col, peak * (1 - Mathf.Clamp01((it.age - (life - fade)) / fade)));
            }, 0, true);
        }

        /// <summary>
        /// Her painted fx plate, if she has one, as an extra layer behind the catch: a feathered copy (radial alpha mask, so
        /// no straight edge shows) that snaps in over the boss's lower body, swells a little and fades. Untested: Pyra has
        /// no fx plate yet. Null with no plate.
        /// </summary>
        public static FxItem Plate(Sprite plate, Vector2 at, BurnTuning u)
        {
            if (S == null || plate == null) return null;
            var soft = Feathered(plate, u.plateFeather, 512);
            float aspect = plate.rect.height > 0 ? plate.rect.width / plate.rect.height : 1;
            var size = new Vector2(u.plateHeight * aspect, u.plateHeight);
            if (size.x > u.plateMaxWidth) size *= u.plateMaxWidth / size.x;
            float peak = u.plateAlpha;
            var it0 = S.Sprite(FxLayer.Impact, soft, at, size * 1.3f, new Color(1, 1, 1, peak), FxMat.Alpha(), u.plateLife, (it, p) =>
            {
                float t = it.age;
                float k = t < 0.08f ? Mathf.Lerp(1.3f, 1, Ease.OutCubic(t / 0.08f)) : 1 + 0.06f * Ease.OutQuad(p);
                it.rt.sizeDelta = size * k;
                it.img.color = new Color(1, 1, 1, peak * (1 - Ease.InQuad(Mathf.Clamp01((p - 0.4f) / 0.6f))));
            });
            it0.img.preserveAspect = false;
            return it0;
        }

        static readonly Dictionary<Sprite, Sprite> feathered = new Dictionary<Sprite, Sprite>();

        /// <summary>A copy of <paramref name="src"/> with a radial alpha mask: full inside <paramref name="from"/> of the radius, 0 at the edge.</summary>
        static Sprite Feathered(Sprite src, float from, int res)
        {
            if (feathered.TryGetValue(src, out var done) && done != null) return done;
            var r = src.textureRect; var tex = src.texture;
            float scale = Mathf.Min(1, res / Mathf.Max(1f, Mathf.Max(r.width, r.height)));
            int w = Mathf.Max(8, Mathf.RoundToInt(r.width * scale)), h = Mathf.Max(8, Mathf.RoundToInt(r.height * scale));
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            Graphics.Blit(tex, rt, new Vector2(r.width / tex.width, r.height / tex.height), new Vector2(r.x / tex.width, r.y / tex.height));
            RenderTexture.active = rt;
            var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { name = src.name + "_soft", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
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
            outTex.SetPixels32(px);
            outTex.Apply(false, true);
            var sp = Sprite.Create(outTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
            sp.name = outTex.name;
            feathered[src] = sp;
            return sp;
        }

        // ------------------------------------------------------------------ the Blaze: flames for as long as the burn lasts

        static Blaze current;

        /// <summary>True while the lasting flames are on the boss.</summary>
        public static bool Burning => current != null && current.Alive;

        /// <summary>Big flame tongues showing now: one per move the burn has left (0 when not burning).</summary>
        public static int Tongues => Burning ? current.Shown : 0;

        /// <summary>
        /// Lights the lasting flames on the boss, or flares the ones already burning (a second cast). They follow the
        /// longest g.burns Left on their own and are not tied to the cutscene, which ends long before the burn does. A
        /// preview runs a made-up countdown, since the rules never add a burn there.
        /// </summary>
        public static void Ignite(HeroesFx fx, CineShot own, bool preview)
        {
            if (fx == null || fx.G == null || S == null) return;
            if (current != null && current.Alive && current.game == fx.G && !current.ending && current.preview == preview) { current.Flare(own); return; }
            if (current != null) current.Kill();
            current = new Blaze(fx, own, preview);
        }

        static int MaxLeft(Game g) { int m = 0; if (g != null) foreach (var b in g.burns) if (b.Left > m) m = b.Left; return m; }

        sealed class Blaze
        {
            const int Big = 4;   // a burn lasts 4 moves (Rules: Left = 4)
            readonly HeroesFx fx; public readonly Game game; public readonly bool preview;
            CineShot own;
            readonly FxItem item;
            readonly Image heat;
            readonly Tongue[] big = new Tongue[Big];
            readonly Tongue[] licks;
            readonly float[] gutter = new float[Big];   // age a big tongue started going out, or -1
            readonly float[] seed;
            int shown = Big, last = -1; bool seen;
            float flareAt = -10, tickAt = -10, spawn, fake, dim = 1;
            public bool ending; float endAt;
            RectTransform follow; Vector2 follow0;
            public bool Alive => item != null && item.Alive;
            public int Shown => shown;

            public Blaze(HeroesFx fx, CineShot own, bool preview)
            {
                this.fx = fx; game = fx.G; this.own = own; this.preview = preview;
                var u = Tuning<BurnTuning>.I;
                item = S.Group(FxLayer.Impact, Vector2.zero, 1e6f);
                Anchor(item.rt);
                heat = Part(item.rt, FxTex.Get(FxShape.Glow), Vector2.zero, u.heatSize, Fx.Hdr(u.ember, 0), FxMat.Add(1f));
                // small licks behind the big tongues
                licks = new Tongue[u.lickBases.Length];
                for (int i = 0; i < licks.Length; i++) licks[i] = NewTongue(item.rt, u);
                for (int i = 0; i < Big; i++) { big[i] = NewTongue(item.rt, u); gutter[i] = -1; }
                seed = new float[Big + licks.Length];
                for (int i = 0; i < seed.Length; i++) seed[i] = Fx.Rand(0, 20);
                fake = Big;
                var targets = fx.Boss != null && fx.Boss.View != null ? fx.Boss.View.Targets : null;
                if (targets != null) foreach (var t in targets) if (t != null) { follow = t; follow0 = Local(t); break; }
                item.tick = (it, p) => Tick(it);
                item.done = _ => current = current == this ? null : current;
            }

            static Vector2 Local(RectTransform t) => S.Layer(FxLayer.Impact).InverseTransformPoint(t.position);

            public void Flare(CineShot by) { own = by; flareAt = item.age; fake = Big; for (int i = 0; i < Big; i++) gutter[i] = -1; shown = Big; }

            public void Kill()
            {
                if (item != null && item.go != null) Object.Destroy(item.go);
                if (current == this) current = null;
            }

            int Left()
            {
                if (preview)
                {
                    var u = Tuning<BurnTuning>.I;
                    float since = item.age - u.previewFirstTick;
                    return since < 0 ? Big : Mathf.Max(0, Big - 1 - Mathf.FloorToInt(since / Mathf.Max(0.1f, u.previewTickEvery)));
                }
                int n = MaxLeft(game);
                // the rules add the burn before the special event, but give it a moment in case it lands a frame late
                if (n > 0) seen = true;
                else if (!seen && item.age < 0.8f) n = Big;
                return n;
            }

            Vector2 Anchor0()
            {
                var at = fx.BossCentre;
                if (follow != null)
                {
                    var d = Local(follow) - follow0;
                    if (d.sqrMagnitude > 160 * 160) d = d.normalized * 160;
                    at += d;
                }
                return at;
            }

            void Tick(FxItem it)
            {
                var u = Tuning<BurnTuning>.I;
                if (fx == null || fx.G != game || game.over) { Kill(); return; }
                float age = it.age;
                int left = Mathf.Min(Big, Left());
                if (!ending)
                {
                    if (last >= 0 && left < last)
                    {
                        // a jump from 2 or more straight to 0 is a reset (the boss fell, the next one came): go out quietly
                        if (left <= 0 && last >= 2) { Kill(); return; }
                        for (int k = left; k < last; k++) BurnTick(k, u);
                        if (left <= 0) { ending = true; endAt = age; }
                    }
                    else if (last >= 0 && left > last) Flare(own);
                    last = left;
                }
                shown = 0; for (int i = 0; i < Big; i++) if (gutter[i] < 0 && i < Mathf.Max(left, 0)) shown++;
                if (ending && age - endAt > u.gutterLife + 0.1f) { Kill(); return; }

                // under another hero's cut-in band the fire steps back, so it never covers their art
                var sh = fx.Cine != null ? fx.Cine.Shot : null;
                bool other = sh != null && sh != own && !sh.impacted;
                dim = Mathf.MoveTowards(dim, other ? u.dimUnderCine : 1, FxClock.RealDt * 4);

                var c = Anchor0();
                float grow = Ease.OutBack(Mathf.Clamp01(age / u.blazeIn), 1.6f);
                float flare = Mathf.Max(Pulse(age - flareAt, u), Pulse(age - tickAt, u));
                float endK = ending ? 1 - Ease.InQuad(Mathf.Clamp01((age - endAt) / Mathf.Max(0.01f, u.gutterLife))) : 1;
                float strength = Mathf.Lerp(u.weakAt1, 1, Mathf.Clamp01((Mathf.Max(left, 1) - 1) / (float)(Big - 1)));

                heat.rectTransform.anchoredPosition = c + u.heatOffset;
                heat.rectTransform.sizeDelta = u.heatSize * (1 + 0.25f * flare);
                heat.color = Fx.Hdr(u.ember, u.heatAlpha * grow * endK * dim * (0.85f + 0.15f * Mathf.PerlinNoise(age * 5f, 9.1f)) * (1 + flare));

                for (int i = 0; i < licks.Length; i++)
                {
                    float s = seed[Big + i];
                    float flick = 0.8f + 0.2f * Mathf.PerlinNoise(age * 3.2f, s) + 0.08f * Mathf.Sin(age * 10f + s);
                    float sway = 7 * Mathf.Sin(age * 2.6f + s) + 5 * (Mathf.PerlinNoise(age * 1.7f, s + 3) - 0.5f);
                    var sz = u.lickSize;
                    Lay(licks[i], c + u.lickBases[i], sz.x * grow * endK, sz.y * grow * flick * strength * endK * (1 + 0.35f * flare), u.lickLeans[Mathf.Min(i, u.lickLeans.Length - 1)] + sway, grow * endK * dim, u);
                }
                for (int i = 0; i < Big; i++)
                {
                    float s = seed[i];
                    bool on = i < left || ending;
                    float g0 = 1;
                    if (gutter[i] >= 0) g0 = 1 - Ease.InQuad(Mathf.Clamp01((age - gutter[i]) / Mathf.Max(0.01f, u.gutterLife)));
                    else if (!on) g0 = 0;
                    float flick = 0.82f + 0.18f * Mathf.PerlinNoise(age * 2.8f, s) + 0.08f * Mathf.Sin(age * 9f + s * 2);
                    float sway = 6 * Mathf.Sin(age * 2.2f + s) + 6 * (Mathf.PerlinNoise(age * 1.5f, s + 5) - 0.5f);
                    var sz = u.tongueSize[i % u.tongueSize.Length];
                    float h = sz.y * grow * flick * strength * g0 * endK * (1 + u.flareGrow * flare);
                    float w = sz.x * grow * Mathf.Lerp(0.5f, 1, g0) * endK * (1 + 0.15f * flare);
                    Lay(big[i], c + u.tongueBases[i % u.tongueBases.Length], w, h, u.tongueLeans[i % u.tongueLeans.Length] + sway, Mathf.Clamp01(grow) * g0 * endK * dim, u);
                }

                // burning wisps peel off the tops and embers rise, on the effect clock
                if (dim > 0.5f && !ending)
                {
                    spawn += FxClock.Dt * u.wispRate * (S.feel != null ? S.feel.particleScale : 1) * (0.6f + 0.4f * strength) * (1 + flare);
                    while (spawn >= 1)
                    {
                        spawn -= 1;
                        int i = Random.Range(0, Big);
                        if (i >= left) i = 0;
                        var sz = u.tongueSize[i % u.tongueSize.Length];
                        var top = c + u.tongueBases[i % u.tongueBases.Length] + new Vector2(Fx.Rand(-20, 20), sz.y * Fx.Rand(0.35f, 0.6f) * strength);
                        if (Fx.Rand(0, 1) < 0.6f) Wisp(top, new Vector2(Fx.Rand(-30, 30), Fx.Rand(140, 220)), u.wispSize.x, u.wispSize.y, Fx.Rand(-12, 12), Fx.Rand(0.35f, 0.55f), u);
                        else Mote(top, new Vector2(Fx.Rand(-40, 40), Fx.Rand(140, 260)), Fx.Rand(u.moteSize.x, u.moteSize.y), Fx.Rand(0.6f, 1f), u);
                    }
                }
            }

            static float Pulse(float t, BurnTuning u)
            {
                if (t < 0) return 0;
                if (t < u.flareIn) return Ease.OutCubic(t / u.flareIn);
                if (t < u.flareIn + u.flareHold) return 1;
                return 1 - Ease.OutQuad(Mathf.Clamp01((t - u.flareIn - u.flareHold) / Mathf.Max(0.01f, u.flareOut)));
            }

            /// <summary>
            /// One burn tick: every flame jumps, a burst of sparks and an ember bloom go up the body, and big tongue
            /// <paramref name="k"/> (the outermost one still lit) gutters out: it shrinks away, a spent flame lifts off it
            /// and a puff of smoke rises.
            /// </summary>
            void BurnTick(int k, BurnTuning u)
            {
                tickAt = item.age;
                var c = Anchor0();
                if (k >= 0 && k < Big && gutter[k] < 0)
                {
                    gutter[k] = item.age;
                    var b = c + u.tongueBases[k % u.tongueBases.Length];
                    var sz = u.tongueSize[k % u.tongueSize.Length];
                    Wisp(b + new Vector2(0, sz.y * 0.2f), new Vector2(0, u.spentRise), sz.x * 0.9f, sz.y * 0.9f, u.tongueLeans[k % u.tongueLeans.Length], u.gutterLife + 0.2f, u);
                    var smoke = Fx.Smoke(new Color(u.charColour.r, u.charColour.g, u.charColour.b, u.smokeAlpha)); smoke.count = u.tickSmoke; smoke.radius = 40; smoke.gravity = -260;
                    Fx.Emit(FxLayer.Impact, b + new Vector2(0, sz.y * 0.5f), smoke);
                }
                S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), c + u.heatOffset, u.tickBloomSize, Fx.Hdr(u.ember, 0), FxMat.Alpha(), u.flareIn + u.flareHold + u.flareOut, (it, p) =>
                {
                    float t = it.age;
                    float a = t < u.flareIn ? t / u.flareIn : 1 - Ease.InQuad(Mathf.Clamp01((t - u.flareIn) / Mathf.Max(0.01f, u.flareHold + u.flareOut)));
                    it.rt.sizeDelta = u.tickBloomSize * (0.85f + 0.25f * Ease.OutCubic(p));
                    it.img.color = Fx.Hdr(u.ember, u.tickBloomAlpha * a * dim);
                });
                SparkFan(c + u.heatOffset + new Vector2(0, 40), 90, u.tickSparkArc, Scaled(u.tickSparks), u, u.tickSparkSpeed.x, u.tickSparkSpeed.y);
            }
        }

        // ------------------------------------------------------------------ small helpers

        static void Anchor(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero; rt.anchoredPosition = Vector2.zero;
        }

        /// <summary>A child image in play px under an anchored group.</summary>
        static Image Part(RectTransform parent, Sprite sp, Vector2 pos, Vector2 size, Color col, Material mat)
        {
            var go = new GameObject(sp != null ? sp.name : "part", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.sprite = sp; img.color = col; img.material = mat; img.raycastTarget = false;
            return img;
        }
    }
}
