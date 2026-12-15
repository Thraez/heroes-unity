using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The Kindle payoff pieces (part 10, Pyra Flint), drawn in code so the ability reads with no painted art: her flint
    /// gauntlet rising over her card and striking a cone of sparks at the boss, the struck coal flying to the boss's chest
    /// with a trail of sparks, the catch on the chest (a small fan of flame tongues, sparks and motes), and the Blaze: flame
    /// tongues on the boss body for as long as the rules say the burn lasts, one big tongue per move left, flaring and
    /// losing a tongue on every burn tick while the tick number pops at the boss's left.
    /// Every flame is one baked flame-tongue sprite (pale gold base, ember middle, deep red tip fading out, a curled and
    /// split tip), alpha blended, with only a small additive gold core at its base, so the colour stays fire.
    /// Play px, y up: the boss centre is about (540, 1935); 'Boss burning' sits near y 1770 and the next-attack line near
    /// y 1708, so the flames keep their bases above y 1835. The boss name and HP bar are above y 2280; the small hit
    /// numbers stack at x 870. Hero card names sit near y 490 to 530, so the strike stays above y 520.
    /// </summary>
    public static class BurnSig
    {
        static FxStage S => FxStage.I;

        static int Scaled(int n) => n <= 0 ? 0 : S != null && S.feel != null ? Mathf.Max(1, Mathf.RoundToInt(n * S.feel.particleScale)) : n;
        static float Deg(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

        // ------------------------------------------------------------------ baked shapes

        static Sprite flame, fist, coal;

        static Sprite Make(Color32[] px, int w, int h, string name)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px); tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
            sp.name = name;
            return sp;
        }

        static Color32 C32(Color c, float a) => new Color32((byte)Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255));

        /// <summary>
        /// A flame tongue, tip up (96 x 192): a round bulb at the bottom, a main tongue that leans a little and curls right
        /// at the top, and a thinner side lick that splits off to the left with a notch between them, so the tip reads as
        /// a real flame and not an icon. Colours are baked: the base colour low down, the middle colour in the middle,
        /// the tip colour at the top, a little lighter along the middle, and every tip fades to alpha 0.
        /// The image colour only sets the alpha (white tint). Made once from the tuning colours.
        /// </summary>
        public static Sprite Flame()
        {
            if (flame != null) return flame;
            var u = Tuning<BurnTuning>.I;
            const int w = 96, h = 192;
            const float bulb = 0.24f, half = 0.78f;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                float rag = 1 + 0.06f * Mathf.Sin(v * 31f + 1.3f);
                // main tongue: the bulb, then a taper that curls right near the tip
                float hw, cx, fade;
                if (v < bulb) { float q = (bulb - v) / bulb; hw = half * Mathf.Sqrt(Mathf.Max(0, 1 - q * q)); cx = 0; fade = 1; }
                else
                {
                    float s = (v - bulb) / (0.98f - bulb);
                    hw = s < 1 ? half * Mathf.Pow(1 - s, 1.15f) * rag : 0;
                    cx = 0.06f * Mathf.Sin(s * Mathf.PI) + 0.24f * s * s;
                    fade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 1f, s));
                }
                // side lick: splits off to the left from v 0.36 and curls up to a tip at v 0.78
                float hw2 = 0, cx2 = 0, fade2 = 0;
                if (v >= 0.36f && v < 0.78f)
                {
                    float s2 = (v - 0.36f) / 0.42f;
                    hw2 = 0.24f * Mathf.Pow(1 - s2, 1.1f) * rag;
                    cx2 = -0.28f - 0.22f * s2 + 0.1f * s2 * s2;
                    fade2 = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.4f, 1f, s2));
                }
                Color col = v < 0.45f ? Color.Lerp(u.flameBase, u.flameMid, v / 0.45f) : Color.Lerp(u.flameMid, u.flameTip, (v - 0.45f) / 0.55f);
                for (int x = 0; x < w; x++)
                {
                    float ux = (x + 0.5f) / w * 2 - 1;
                    float in1 = (hw - Mathf.Abs(ux - cx)) * w * 0.5f;     // texels inside the edge
                    float in2 = (hw2 - Mathf.Abs(ux - cx2)) * w * 0.5f;
                    float a1 = Mathf.Clamp01(in1 / 2.5f) * fade, a2 = hw2 > 0 ? Mathf.Clamp01(in2 / 2.5f) * fade2 : 0;
                    float a = Mathf.Max(a1, a2);
                    // lighter along the middle of the main tongue, low down
                    float inner = hw > 0.001f ? Mathf.Clamp01(1 - Mathf.Abs(ux - cx) / hw) : 0;
                    var c = Color.Lerp(col, u.flameBase, 0.35f * inner * (1 - v));
                    c = Color.Lerp(c, u.flameTip, 0.25f * (1 - inner) * v);
                    px[y * w + x] = C32(c, a);
                }
            }
            return flame = Make(px, w, h, "burn_flame");
        }

        static float SdBox(Vector2 p, Vector2 c, Vector2 half, float r)
        {
            var q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + Vector2.one * r;
            return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - r;
        }

        static float SdCircle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        /// <summary>
        /// Pyra's flint gauntlet as a closed fist, knuckles up (128 x 160): a leather cuff with a brass rim, the fist
        /// block with four knuckles whose top edge glows hot, finger lines, and the thumb across the front. Dark outline
        /// so it holds over the board. Made once from the tuning colours.
        /// </summary>
        public static Sprite Fist()
        {
            if (fist != null) return fist;
            var u = Tuning<BurnTuning>.I;
            const int w = 128, h = 160;
            var px = new Color32[w * h];
            var body = u.fistBody; var edge = u.fistEdge;
            var cuffCol = body * 0.72f; cuffCol.a = 1;
            var dark = new Color(0.12f, 0.07f, 0.045f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float cuff = SdBox(p, new Vector2(64, 27), new Vector2(36, 27), 8);
                    float block = SdBox(p, new Vector2(64, 86), new Vector2(50, 38), 16);
                    float knuck = 1e6f; int ki = -1;
                    for (int i = 0; i < 4; i++) { float d0 = SdCircle(p, new Vector2(27 + 25 * i, 122), 14); if (d0 < knuck) { knuck = d0; ki = i; } }
                    float d = Mathf.Min(cuff, Mathf.Min(block, knuck));
                    float a = Mathf.Clamp01(0.5f - d);
                    if (a <= 0) { px[y * w + x] = C32(body, 0); continue; }
                    float shade = 0.8f + 0.4f * (p.y / h) - 0.12f * (p.x / w);
                    Color c;
                    if (cuff < 0 && block >= 0 && knuck >= 0)
                    {
                        c = cuffCol * shade;
                        if (p.y > 45 && p.y < 53) c = Color.Lerp(c, edge, 0.8f);   // brass rim
                    }
                    else
                    {
                        c = body * shade;
                        // the thumb across the front, a shade lighter, with its own line
                        float thumb = SdBox(p, new Vector2(46, 72), new Vector2(30, 11), 10);
                        if (thumb < 0) c = body * (shade * 1.12f);
                        if (Mathf.Abs(thumb) < 1.4f) c = Color.Lerp(c, dark, 0.8f);
                        // lines between the fingers
                        if (p.y > 92 && thumb > 0) foreach (float sx in new[] { 39.5f, 64.5f, 89.5f }) if (Mathf.Abs(p.x - sx) < 1.3f) c = Color.Lerp(c, dark, 0.75f);
                        // the hot knuckle edge along the top of each knuckle
                        if (ki >= 0 && p.y > 118 && knuck < 0) c = Color.Lerp(c, edge, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-6f, -1.5f, knuck)));
                    }
                    if (d > -2.5f) c = Color.Lerp(c, dark, 0.85f);   // outline
                    px[y * w + x] = C32(c, a);
                }
            return fist = Make(px, w, h, "burn_fist");
        }

        /// <summary>A coal (64 x 64): a lumpy round body in the coal colour, darker to its rim, soft edge.</summary>
        public static Sprite Coal()
        {
            if (coal != null) return coal;
            var u = Tuning<BurnTuning>.I;
            const int w = 64;
            var px = new Color32[w * w];
            for (int y = 0; y < w; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) / w * 2 - 1, dy = (y + 0.5f) / w * 2 - 1;
                    float th = Mathf.Atan2(dy, dx);
                    float r = 0.84f + 0.07f * Mathf.Sin(3 * th + 1) + 0.05f * Mathf.Sin(5 * th + 2);
                    float q = Mathf.Sqrt(dx * dx + dy * dy) / r;
                    float a = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.82f, 1f, q));
                    var c = Color.Lerp(u.coalBody, u.flameTip, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 1f, q)) * 0.6f);
                    px[y * w + x] = C32(c, a);
                }
            return coal = Make(px, w, w, "burn_coal");
        }

        // ------------------------------------------------------------------ one flame tongue

        /// <summary>One flame: the baked body (alpha blend) pivoted at its base, and a small additive core at the base.</summary>
        sealed class Tongue
        {
            public Image body, core; public bool painted;
            public RectTransform Root => body.rectTransform;
        }

        static int tongueN;
        /// <summary>The next painted ember-tongue cell (a different drawing per flame), or null when the painting is missing.</summary>
        static Sprite TongueArt() => FxArt.Get("ember-tongue", tongueN++);

        /// <summary>
        /// The painted burst behind the strike, on her chest, with a few ember-coal embers and dark smoke (no gauntlet).
        /// Code fallback: a glow.
        /// </summary>
        public static void ChestFlash(Vector2 at, BurnTuning u)
        {
            if (S == null) return;
            var sp = FxArt.Get("ember-burst");
            if (sp != null)
                S.Sprite(FxLayer.Impact, sp, at, Vector2.one * 220, new Color(1, 1, 1, 0), FxMat.Add(u.tongueBright), 0.4f, (it, p) =>
                {
                    it.rt.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.1f, Ease.OutCubic(p));
                    it.img.color = new Color(1, 1, 1, 1 - Ease.InQuad(Ease.Win(p, 0.3f, 1)));
                }, 0, true);
            else Fx.Glow(FxLayer.Impact, at, u.ember, 220, 0.3f, 1.5f);
            var e = Fx.Embers(Color.white, Color.white).Count(10); e.art = "ember-coal"; e.intensity = 1.2f; e.sizeMin = 16; e.sizeMax = 30;
            if (!FxArt.Has("ember-coal")) e = Fx.Embers(u.ember, u.flameCore).Count(10);
            Fx.Emit(FxLayer.Impact, at, e);
            var sm = Fx.Smoke(new Color(0.16f, 0.1f, 0.08f, 0.55f)); sm.art = "fx-smoke"; sm.count = 4; sm.radius = 40; sm.sizeMin = 70; sm.sizeMax = 120;
            Fx.Emit(FxLayer.Impact, at + new Vector2(0, 40), sm);
        }

        static Tongue NewTongue(RectTransform parent, BurnTuning u)
        {
            var t = new Tongue();
            var art = TongueArt();
            t.body = Part(parent, art != null ? art : Flame(), Vector2.zero, Vector2.zero, new Color(1, 1, 1, 0), art != null ? FxMat.Add(u.tongueBright) : FxMat.Alpha());
            t.body.rectTransform.pivot = new Vector2(0.5f, art != null ? 0.03f : u.flamePivot);
            t.painted = art != null;
            t.core = Part(t.body.rectTransform, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.zero, Fx.Hdr(u.flameCore, 0), FxMat.Add(1f));
            var r = t.core.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0.5f, u.coreAt); r.anchoredPosition = Vector2.zero;
            return t;
        }

        /// <summary>Puts a tongue at <paramref name="basePos"/> (play px), <paramref name="w"/> x <paramref name="h"/>, leaning <paramref name="lean"/> degrees.</summary>
        static void Lay(Tongue t, Vector2 basePos, float w, float h, float lean, float alpha, BurnTuning u)
        {
            var r = t.Root;
            r.anchoredPosition = basePos; r.sizeDelta = new Vector2(w, h); r.localRotation = Quaternion.Euler(0, 0, lean);
            t.core.rectTransform.sizeDelta = new Vector2(w * u.coreSize.x, w * u.coreSize.y);
            alpha = Mathf.Clamp01(alpha);
            t.body.color = new Color(1, 1, 1, (t.painted ? 1f : u.bodyAlpha) * alpha);
            t.core.color = Fx.Hdr(u.flameCore, t.painted ? 0 : u.coreAlpha * alpha);   // the painting has its own hot base
        }

        /// <summary>
        /// A loose flame on the effect clock: starts at <paramref name="at"/>, drifts with <paramref name="v"/>, shrinks,
        /// darkens a little and fades. Tip along <paramref name="lean"/> (0 = up).
        /// </summary>
        static void Wisp(Vector2 at, Vector2 v, float w, float h, float lean, float life, BurnTuning u, bool real = false)
        {
            if (S == null) return;
            var cool = new Color(1f, 0.72f, 0.6f);
            var art = TongueArt();
            var it0 = S.Sprite(FxLayer.Impact, art != null ? art : Flame(), at, new Vector2(w, h), new Color(1, 1, 1, 0), art != null ? FxMat.Add(u.tongueBright) : FxMat.Alpha(), life, (it, p) =>
            {
                it.rt.anchoredPosition = at + v * it.age;
                float k = 1 - Ease.InQuad(p);
                it.rt.sizeDelta = new Vector2(w * (0.4f + 0.6f * k), h * (0.3f + 0.7f * k));
                var c = Color.Lerp(Color.white, cool, p);
                it.img.color = new Color(c.r, c.g, c.b, u.wispAlpha * (1 - Ease.InQuad(Mathf.Clamp01((p - 0.3f) / 0.7f))));
            }, 0, real);
            it0.rt.pivot = new Vector2(0.5f, u.flamePivot);
            it0.rt.localRotation = Quaternion.Euler(0, 0, lean);
        }

        /// <summary>
        /// One spark: a streak <paramref name="len"/> x <paramref name="wid"/> thrown with <paramref name="v"/>, pulled down
        /// by <paramref name="g"/>, turned along its flight, cooling from <paramref name="hot"/> to <paramref name="cold"/> and
        /// fading over its second half. Alpha blend at brightness 1, so it stays its own colour.
        /// </summary>
        static void Spark(Vector2 at, Vector2 v, float len, float wid, float life, Color hot, Color cold, float g, bool real = false)
        {
            if (S == null) return;
            var it0 = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), at, new Vector2(len, wid), Fx.Hdr(hot, 1), FxMat.Alpha(), life, (it, p) =>
            {
                float t = it.age;
                var vel = v + new Vector2(0, -g * t);
                it.rt.anchoredPosition = at + v * t + new Vector2(0, -0.5f * g * t * t);
                it.rt.localRotation = Quaternion.Euler(0, 0, Deg(vel));
                it.rt.sizeDelta = new Vector2(len * (1 - 0.4f * p), wid * (1 - 0.3f * p));
                it.img.color = Fx.Hdr(Color.Lerp(hot, cold, p), 1 - Ease.InQuad(Mathf.Clamp01((p - 0.5f) / 0.5f)));
            }, 0, real);
            it0.rt.localRotation = Quaternion.Euler(0, 0, Deg(v));
        }

        /// <summary>A small round spark that stays nearly put and fades, on the given clock.</summary>
        static void Dot(Vector2 at, Vector2 v, float size, float life, Color hot, Color cold, bool real)
        {
            if (S == null) return;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), at, Vector2.one * size, Fx.Hdr(hot, 1), FxMat.Alpha(), life, (it, p) =>
            {
                it.rt.anchoredPosition = at + v * it.age;
                it.rt.sizeDelta = Vector2.one * size * (1 - 0.4f * p);
                it.img.color = Fx.Hdr(Color.Lerp(hot, cold, p), 1 - Ease.InQuad(p));
            }, 0, real);
        }

        /// <summary>A glowing ember mote that drifts up and cools, on the effect clock.</summary>
        static void Mote(Vector2 at, Vector2 v, float size, float life, BurnTuning u)
        {
            if (S == null) return;
            Color hot = u.sparkHot, cold = u.sparkCold;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), at, Vector2.one * size, Fx.Hdr(hot, 1), FxMat.Alpha(), life, (it, p) =>
            {
                float t = it.age;
                it.rt.anchoredPosition = at + v * t + new Vector2(Mathf.Sin(t * 7f + at.x) * 8f, 0);
                it.rt.sizeDelta = Vector2.one * size * (1 - 0.5f * p);
                it.img.color = Fx.Hdr(Color.Lerp(hot, cold, p), 1 - Ease.InQuad(Mathf.Clamp01((p - 0.5f) / 0.5f)));
            });
        }

        // ------------------------------------------------------------------ release: the flint gauntlet

        /// <summary>
        /// Her flint gauntlet: a fist that rises from her card to above its top over <c>fistRise</c> seconds (fading in as
        /// it climbs, so it only grazes her card), then hovers with a warm glow under the knuckles until
        /// <see cref="Strike"/>. Real time; the caller owns it. Mirrored for cards on the right half.
        /// </summary>
        public static FxItem Gauntlet(Vector2 cardTop, BurnTuning u)
        {
            if (S == null) return null;
            var from = cardTop + u.fistFrom; var to = cardTop + u.fistTo;
            bool mirror = cardTop.x > 540;
            var g = S.Group(FxLayer.Impact, Vector2.zero, 6f, null, 0, true);
            Anchor(g.rt);
            var glow = Part(g.rt, FxTex.Get(FxShape.Glow), from, Vector2.one * u.fistGlowSize, Fx.Hdr(u.ember, 0), FxMat.Alpha());
            var body = Part(g.rt, Fist(), from, u.fistSize, new Color(1, 1, 1, 0), FxMat.Alpha());
            body.rectTransform.localScale = new Vector3(mirror ? -1 : 1, 1, 1);
            g.b = to;
            g.f0 = -1;   // age at the strike, -1 before it
            g.tick = (it, p) =>
            {
                float t = it.age;
                float k = Mathf.Clamp01(t / Mathf.Max(0.01f, u.fistRise));
                var at = Vector2.Lerp(from, to, Ease.OutCubic(k));
                float alpha = Mathf.Clamp01(k * 2.5f), scale = Mathf.Lerp(0.85f, 1, Ease.OutCubic(k)), heat = 0.6f * k;
                if (k >= 1) at += new Vector2(0, 3 * Mathf.Sin(t * 14f));
                if (it.f0 >= 0)
                {
                    float d = t - it.f0;
                    // the strike: a short jab toward the boss, then the fist fades
                    at += it.a * u.strikeJab * Ease.Bump(Mathf.Clamp01(d / 0.14f), 0.3f);
                    heat = 1 - 0.6f * Mathf.Clamp01(d / 0.2f);
                    alpha *= 1 - Ease.InQuad(Mathf.Clamp01((d - 0.12f) / Mathf.Max(0.01f, u.strikeFade)));
                }
                body.rectTransform.anchoredPosition = at;
                body.rectTransform.localScale = new Vector3(mirror ? -scale : scale, scale, 1);
                body.color = new Color(1, 1, 1, alpha);
                glow.rectTransform.anchoredPosition = at + u.knuckles;
                glow.rectTransform.sizeDelta = Vector2.one * u.fistGlowSize * (0.8f + 0.3f * heat);
                glow.color = Fx.Hdr(u.ember, u.fistGlowAlpha * heat * alpha);
            };
            return g;
        }

        /// <summary>Where the gauntlet's knuckles are now (play px), or the hover point if it is gone.</summary>
        public static Vector2 Knuckles(FxItem gauntlet, Vector2 cardTop, BurnTuning u)
            => (gauntlet != null ? gauntlet.b : cardTop + u.fistTo) + u.knuckles;

        /// <summary>
        /// The gauntlet strikes: it jabs toward <paramref name="toward"/> and fades, a small gold flash pops on the
        /// knuckles, and 20 to 30 spark streaks fly in a cone at the boss. Nothing big sits on the card row: every piece
        /// starts at the knuckles (about y 670) and flies up and away. Real time, like the cutscene beat.
        /// </summary>
        public static void Strike(FxItem gauntlet, Vector2 cardTop, Vector2 toward, BurnTuning u)
        {
            if (S == null) return;
            var at = Knuckles(gauntlet, cardTop, u);
            var aim = toward - at; aim = aim.sqrMagnitude > 1 ? aim.normalized : Vector2.up;
            if (gauntlet != null && gauntlet.Alive) { gauntlet.f0 = gauntlet.age; gauntlet.a = aim; gauntlet.life = gauntlet.age + 0.12f + u.strikeFade + 0.02f; }
            // the knuckle flash: small, additive at brightness 1
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, Vector2.one * u.flashSize, Fx.Hdr(u.flameCore, 1), FxMat.Add(1f), u.flashLife, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * u.flashSize * (0.8f + 0.4f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(u.flameCore, 1 - Ease.InQuad(p));
            }, 0, true);
            // the sparks are the strike
            int n = Scaled(Random.Range(u.strikeSparkCount.x, u.strikeSparkCount.y + 1));
            float ang = Deg(aim);
            for (int i = 0; i < n; i++)
            {
                float a = ang + Fx.Rand(-u.strikeCone * 0.5f, u.strikeCone * 0.5f);
                Spark(at + Random.insideUnitCircle * 8, Dir(a) * Fx.Rand(u.strikeSparkSpeed.x, u.strikeSparkSpeed.y), u.strikeSparkSize.x * Fx.Rand(0.8f, 1.1f), u.strikeSparkSize.y,
                      u.strikeSparkLife * Fx.Rand(0.85f, 1f), u.sparkHot, u.sparkCold, u.sparkGravity, true);
            }
        }

        // ------------------------------------------------------------------ the thrown coal

        /// <summary>Head of the coal at progress p: eases in, on a curve <paramref name="arc"/> px off the straight line.</summary>
        static Vector2 EmberAt(Vector2 a, Vector2 b, float arc, float p)
        {
            float e = Ease.InQuad(p) * 0.5f + p * 0.5f;
            var at = Vector2.Lerp(a, b, e); at.y += arc * 4 * e * (1 - e);
            return at;
        }

        /// <summary>
        /// The coal thrown at the boss: a soft orange halo, the lumpy coal body and a small additive gold core, with a
        /// trail of small sparks (about 8 alive, each fading in 0.25 s) and a few gold streaks shed close to the path.
        /// Flies <paramref name="time"/> real seconds and lands on <paramref name="to"/>. Returns the driver, which the
        /// caller owns and removes at the impact.
        /// </summary>
        public static FxItem ThrowEmber(Vector2 from, Vector2 to, float arc, float time, BurnTuning u)
        {
            if (S == null) return null;
            time = Mathf.Max(0.05f, time);
            var g = S.Group(FxLayer.Impact, Vector2.zero, time + 0.1f, null, 0, true);
            Anchor(g.rt);
            var halo = Part(g.rt, FxTex.Get(FxShape.Glow), from, Vector2.one * u.coalHaloSize, Fx.Hdr(u.coalHalo, 0), FxMat.Alpha());
            var body = Part(g.rt, Coal(), from, Vector2.one * u.coalBodySize, new Color(1, 1, 1, 0), FxMat.Alpha());
            var core = Part(g.rt, FxTex.Get(FxShape.Glow), from, Vector2.one * u.coalCoreSize, Fx.Hdr(u.flameCore, 0), FxMat.Add(1f));
            Vector2 last = from;
            float trail = 0, shed = 0;
            g.tick = (it, p) =>
            {
                float q = Mathf.Clamp01(it.age / time);
                var at = EmberAt(from, to, arc, q);
                var ahead = EmberAt(from, to, arc, Mathf.Min(1, q + 0.02f));
                var dir = ahead - at; if (dir.sqrMagnitude < 0.01f) dir = to - from;
                float grow = Ease.OutBack(Mathf.Clamp01(it.age / 0.08f), 1.6f);
                float flick = 0.92f + 0.08f * Mathf.PerlinNoise(it.age * 24f, 0.7f);
                halo.rectTransform.anchoredPosition = at;
                halo.rectTransform.sizeDelta = Vector2.one * u.coalHaloSize * flick;
                halo.color = Fx.Hdr(u.coalHalo, u.coalHaloAlpha * Mathf.Clamp01(grow));
                body.rectTransform.anchoredPosition = at;
                body.rectTransform.sizeDelta = Vector2.one * u.coalBodySize * grow;
                body.rectTransform.localRotation = Quaternion.Euler(0, 0, -it.age * 400f);
                body.color = new Color(1, 1, 1, Mathf.Clamp01(grow));
                core.rectTransform.anchoredPosition = at;
                core.rectTransform.sizeDelta = Vector2.one * u.coalCoreSize * grow * flick;
                core.color = Fx.Hdr(u.flameCore, Mathf.Clamp01(grow));
                // the trail: small sparks dropped along this frame's stretch, so a fast frame leaves no gap
                var back = -dir.normalized;
                trail += FxClock.RealDt * u.trailRate;
                while (trail >= 1)
                {
                    trail -= 1;
                    var pos = Vector2.Lerp(last, at, Fx.Rand(0, 1)) + Random.insideUnitCircle * 8;
                    Dot(pos, back * 40, Fx.Rand(u.trailSize.x, u.trailSize.y), u.trailLife, u.sparkHot, u.sparkCold, true);
                }
                // gold streaks shed off the coal, slow, so they stay close to the path
                shed += FxClock.RealDt * u.shedRate;
                while (shed >= 1)
                {
                    shed -= 1;
                    var pos = Vector2.Lerp(last, at, Fx.Rand(0, 1)) + Random.insideUnitCircle * 10;
                    var v = new Vector2(Fx.Rand(-u.shedSpeed, u.shedSpeed), Fx.Rand(-u.shedSpeed * 0.5f, u.shedSpeed));
                    Spark(pos, v, u.shedSize.x, u.shedSize.y, u.shedLife, u.shedColour, u.sparkCold, u.shedGravity, true);
                }
                last = at;
            };
            return g;
        }

        // ------------------------------------------------------------------ impact: the coal catches

        /// <summary>
        /// The coal catches on the boss's chest: a soft ember glow, a small fan of flame tongues that leap up and settle,
        /// gold sparks and a few rising motes, all within <c>catchRadius</c> of the catch point, so the burst stays on the
        /// chest and off 'Boss burning' below it. Effect clock, so the hit-stop holds it at full size; not owned by the
        /// shot, so the fast cutscene does not cut it.
        /// </summary>
        public static void Catch(Vector2 at, BurnTuning u)
        {
            if (S == null) return;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at + u.catchGlowOffset, u.catchGlowSize, Fx.Hdr(u.ember, u.catchGlowAlpha), FxMat.Alpha(), u.catchLife, (it, p) =>
            {
                it.rt.sizeDelta = u.catchGlowSize * (0.85f + 0.15f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(Color.Lerp(u.ember, u.flameTip, p), u.catchGlowAlpha * (1 - Ease.InQuad(p)));
            });
            int n = Mathf.Max(3, u.catchTongues);
            float reach = u.catchRadius - u.catchRoot;
            for (int i = 0; i < n; i++)
            {
                float f = (float)i / (n - 1);
                float ang = 90 + Mathf.Lerp(-u.catchSpread, u.catchSpread, f) + Fx.Rand(-6, 6);
                // tallest up the middle, shorter to the sides; the leap overshoots about 10%, so cap below the radius
                float len = Mathf.Lerp(u.catchLen.x, u.catchLen.y, Mathf.Sin(f * Mathf.PI)) * Fx.Rand(0.9f, 1.05f);
                len = Mathf.Min(len, reach / 1.12f);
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
                    float grow = Ease.OutBack(Mathf.Clamp01(t / Mathf.Max(0.01f, u.catchIn)), 1.8f);
                    float fall = Ease.InQuad(Mathf.Clamp01((t - u.catchHold) / Mathf.Max(0.01f, u.catchLife - u.catchHold)));
                    float flick = 1 + u.flickerAmount * Mathf.Sin(t * u.flickerHz * 2 * Mathf.PI + seed);
                    float sway = 6 * Mathf.Sin(t * 11f + seed);
                    Lay(tg, root, w * (1 - 0.4f * fall), len * grow * Mathf.Min(1, flick) * (1 - 0.6f * fall), ang - 90 + sway, 1 - fall, u);
                };
            }
            // gold sparks in every direction, short and slow enough to stay inside the radius
            int m = Scaled(u.catchSparkCount);
            for (int i = 0; i < m; i++)
            {
                float a = 90 + Fx.Rand(-u.catchSparkArc * 0.5f, u.catchSparkArc * 0.5f);
                Spark(at + Random.insideUnitCircle * 12, Dir(a) * Fx.Rand(u.catchSparkSpeed.x, u.catchSparkSpeed.y), u.shedSize.x, u.shedSize.y,
                      u.catchSparkLife * Fx.Rand(0.85f, 1f), u.shedColour, u.sparkCold, u.shedGravity);
            }
            int k = Scaled(u.catchMotes);
            for (int i = 0; i < k; i++)
                Mote(at + new Vector2(Fx.Rand(-u.catchMoteSpread, u.catchMoteSpread), Fx.Rand(-20, 30)), new Vector2(Fx.Rand(-30, 30), Fx.Rand(u.catchMoteRise.x, u.catchMoteRise.y)),
                     Fx.Rand(u.moteSize.x, u.moteSize.y), Fx.Rand(0.6f, 0.9f), u);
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
        /// no straight edge shows) that snaps in over the boss's chest, swells a little and fades. Untested: Pyra has no fx
        /// plate yet. Null with no plate.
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

        /// <summary>
        /// Flares the lasting flames now, if they burn: Stoke's grow (a burn past four moves shows no more tongues, so its
        /// gained move would show nothing otherwise).
        /// </summary>
        public static void Stoked() { if (current != null && current.Alive && !current.ending) current.Jump(); }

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
            float flareAt = -10, tickAt = -10, spawn, dim = 1;
            public bool ending; float endAt;
            RectTransform follow; Vector2 follow0;
            // the burn tick numbers to move to the boss's left: their text and colour, until numberUntil (item age)
            readonly List<double> burnPer = new List<double>(); readonly List<int> burnC = new List<int>();
            readonly List<string> wantText = new List<string>(); readonly List<int> wantC = new List<int>();
            float numberUntil = -1;
            public bool Alive => item != null && item.Alive;
            public int Shown => shown;

            public Blaze(HeroesFx fx, CineShot own, bool preview)
            {
                this.fx = fx; game = fx.G; this.own = own; this.preview = preview;
                var u = Tuning<BurnTuning>.I;
                item = S.Group(FxLayer.Impact, Vector2.zero, 1e6f);
                Anchor(item.rt);
                heat = Part(item.rt, FxTex.Get(FxShape.Glow), Vector2.zero, u.heatSize, Fx.Hdr(u.ember, 0), FxMat.Alpha());
                // the side licks sit behind the big tongues
                licks = new Tongue[u.lickBases.Length];
                for (int i = 0; i < licks.Length; i++) licks[i] = NewTongue(item.rt, u);
                for (int i = 0; i < Big; i++) { big[i] = NewTongue(item.rt, u); gutter[i] = -1; }
                seed = new float[Big + licks.Length];
                for (int i = 0; i < seed.Length; i++) seed[i] = Fx.Rand(0, 2 * Mathf.PI);
                var targets = fx.Boss != null && fx.Boss.View != null ? fx.Boss.View.Targets : null;
                if (targets != null) foreach (var t in targets) if (t != null) { follow = t; follow0 = Local(t); break; }
                item.tick = (it, p) => Tick(it);
                item.done = _ => current = current == this ? null : current;
            }

            static Vector2 Local(RectTransform t) => S.Layer(FxLayer.Impact).InverseTransformPoint(t.position);

            public void Flare(CineShot by) { own = by; flareAt = item.age; for (int i = 0; i < Big; i++) gutter[i] = -1; shown = Big; }
            public void Jump() { flareAt = item.age; }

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
                // ticks and grows are read on the rules' own count (a stoked burn runs past four moves); the tongues show at most four
                int raw = Left(), left = Mathf.Min(Big, raw);
                if (!ending)
                {
                    if (last >= 0 && raw < last)
                    {
                        // a jump from 2 or more straight to 0 is a reset (the boss fell, the next one came): go out quietly
                        if (raw <= 0 && last >= 2) { Kill(); return; }
                        for (int k = raw; k < last; k++) BurnTick(k, u);
                        if (raw <= 0) { ending = true; endAt = age; }
                    }
                    else if (last >= 0 && raw > last) Flare(own);
                    last = raw;
                }
                // the burns as they stand after this frame's tick (read before the next tick removes a spent one)
                if (!preview && game.burns.Count > 0) { burnPer.Clear(); burnC.Clear(); foreach (var b in game.burns) { burnPer.Add(b.Per); burnC.Add(b.C); } }
                // a number not found in time is dropped, not kept: a stale text would later hide an unrelated hit with the same digits
                if (numberUntil >= 0) { if (age > numberUntil) { wantText.Clear(); wantC.Clear(); numberUntil = -1; } else if (MoveTickNumbers(u)) numberUntil = -1; }

                shown = 0; for (int i = 0; i < Big; i++) if (gutter[i] < 0 && i < Mathf.Max(left, 0)) shown++;
                if (ending && age - endAt > u.gutterLife + 0.1f) { Kill(); return; }

                // under another hero's cut-in band the fire steps back, so it never covers their art
                var sh = fx.Cine != null ? fx.Cine.Shot : null;
                bool other = sh != null && sh != own && !sh.impacted;
                dim = Mathf.MoveTowards(dim, other ? u.dimUnderCine : 1, FxClock.RealDt * 4);

                var c = Anchor0();
                float grow = Ease.OutBack(Mathf.Clamp01(age / Mathf.Max(0.01f, u.blazeIn)), 1.6f);
                float flare = Mathf.Max(Pulse(age - flareAt, u), Pulse(age - tickAt, u));
                float endK = ending ? 1 - Ease.InQuad(Mathf.Clamp01((age - endAt) / Mathf.Max(0.01f, u.gutterLife))) : 1;
                float strength = Mathf.Lerp(u.weakAt1, 1, Mathf.Clamp01((Mathf.Max(left, 1) - 1) / (float)(Big - 1)));
                float tall = 1 + u.flareGrow * flare, wide = 1 + u.flareWiden * flare;
                float w6 = u.flickerHz * 2 * Mathf.PI;

                heat.rectTransform.anchoredPosition = c + u.heatOffset;
                heat.rectTransform.sizeDelta = u.heatSize * (1 + 0.2f * flare);
                heat.color = Fx.Hdr(u.ember, u.heatAlpha * Mathf.Clamp01(grow) * endK * dim * (0.85f + 0.15f * Mathf.PerlinNoise(age * 5f, 9.1f)) * (1 + 0.5f * flare));

                for (int i = 0; i < licks.Length; i++)
                {
                    float s = seed[Big + i];
                    float flick = 1 + u.flickerAmount * Mathf.Sin(age * w6 + s);
                    float sway = 5 * Mathf.Sin(age * 2.6f + s) + 4 * (Mathf.PerlinNoise(age * 1.7f, s + 3) - 0.5f);
                    var sz = u.lickSize;
                    Lay(licks[i], c + u.lickBases[i], sz.x * grow * endK * wide, sz.y * grow * flick * strength * endK * tall, u.lickLeans[Mathf.Min(i, u.lickLeans.Length - 1)] + sway, Mathf.Clamp01(grow) * endK * dim, u);
                }
                for (int i = 0; i < Big; i++)
                {
                    float s = seed[i];
                    bool on = i < left || ending;
                    float g0 = 1;
                    if (gutter[i] >= 0) g0 = 1 - Ease.InQuad(Mathf.Clamp01((age - gutter[i]) / Mathf.Max(0.01f, u.gutterLife)));
                    else if (!on) g0 = 0;
                    float flick = 1 + u.flickerAmount * Mathf.Sin(age * w6 + s);
                    float sway = 5 * Mathf.Sin(age * 2.2f + s) + 5 * (Mathf.PerlinNoise(age * 1.5f, s + 5) - 0.5f);
                    var sz = u.tongueSize[i % u.tongueSize.Length];
                    float h = sz.y * grow * flick * strength * g0 * endK * tall;
                    float w = sz.x * grow * Mathf.Lerp(0.5f, 1, g0) * endK * wide;
                    Lay(big[i], c + u.tongueBases[i % u.tongueBases.Length], w, h, u.tongueLeans[i % u.tongueLeans.Length] + sway, Mathf.Clamp01(grow) * g0 * endK * dim, u);
                }

                // a few small wisps peel off the tips and embers rise, on the effect clock
                if (dim > 0.5f && !ending)
                {
                    spawn += FxClock.Dt * u.wispRate * (S.feel != null ? S.feel.particleScale : 1) * (0.6f + 0.4f * strength) * (1 + flare);
                    while (spawn >= 1)
                    {
                        spawn -= 1;
                        int i = Random.Range(0, Big);
                        if (i >= left) i = 0;
                        var sz = u.tongueSize[i % u.tongueSize.Length];
                        var top = c + u.tongueBases[i % u.tongueBases.Length] + new Vector2(Fx.Rand(-15, 15), sz.y * Fx.Rand(0.45f, 0.7f) * strength);
                        if (Fx.Rand(0, 1) < 0.35f) Wisp(top, new Vector2(Fx.Rand(-25, 25), Fx.Rand(120, 180)), u.wispSize.x, u.wispSize.y, Fx.Rand(-12, 12), Fx.Rand(0.3f, 0.45f), u);
                        else Mote(top, new Vector2(Fx.Rand(-35, 35), Fx.Rand(120, 220)), Fx.Rand(u.moteSize.x, u.moteSize.y), Fx.Rand(0.5f, 0.8f), u);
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
            /// One burn tick: every flame flares to 1.4x, a few sparks and an ember bloom go up the body, big tongue
            /// <paramref name="k"/> (the outermost one still lit) gutters out (a spent flame lifts off, a puff of smoke),
            /// and the tick's damage number is moved from the hit column to the boss's left, in ember orange.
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
                    Wisp(b + new Vector2(0, sz.y * 0.25f), new Vector2(0, u.spentRise), sz.x * u.spentScale, sz.y * u.spentScale, u.tongueLeans[k % u.tongueLeans.Length], u.gutterLife + 0.15f, u);
                    var smoke = Fx.Smoke(new Color(u.charColour.r, u.charColour.g, u.charColour.b, u.smokeAlpha)); smoke.count = u.tickSmoke; smoke.radius = 30; smoke.gravity = -220;
                    Fx.Emit(FxLayer.Impact, b + new Vector2(0, sz.y * 0.5f), smoke);
                }
                S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), c + u.heatOffset, u.tickBloomSize, Fx.Hdr(u.ember, 0), FxMat.Alpha(), u.flareIn + u.flareHold + u.flareOut, (it, p) =>
                {
                    float t = it.age;
                    float a = t < u.flareIn ? t / u.flareIn : 1 - Ease.InQuad(Mathf.Clamp01((t - u.flareIn) / Mathf.Max(0.01f, u.flareHold + u.flareOut)));
                    it.rt.sizeDelta = u.tickBloomSize * (0.85f + 0.2f * Ease.OutCubic(p));
                    it.img.color = Fx.Hdr(u.ember, u.tickBloomAlpha * a * dim);
                });
                int n = Scaled(u.tickSparks);
                for (int i = 0; i < n; i++)
                {
                    float a = 90 + Fx.Rand(-u.tickSparkArc * 0.5f, u.tickSparkArc * 0.5f);
                    Spark(c + u.heatOffset + new Vector2(Fx.Rand(-60, 60), 20), Dir(a) * Fx.Rand(u.tickSparkSpeed.x, u.tickSparkSpeed.y), u.shedSize.x, u.shedSize.y,
                          u.catchSparkLife * Fx.Rand(0.9f, 1.2f), u.shedColour, u.sparkCold, u.sparkGravity);
                }
                // the number this tick prints: the rules' sum with the same multipliers HitBoss applies now
                if (!preview && burnPer.Count > 0)
                {
                    for (int i = 0; i < burnPer.Count; i++)
                    {
                        double d = burnPer[i];
                        if (game.hex > 0) d *= 1.5;
                        if (game.vuln > 0) d *= Heroes.Logic.Data.BrkVuln;
                        if (game.lab != null && game.lab.elements && game.boss != null && game.boss.D != null) d *= Heroes.Logic.Data.ElMul(burnC[i], game.boss.D.El);
                        wantText.Add(Mathf.RoundToInt((float)JsMath.Round(d)).ToString()); wantC.Add(burnC[i]);
                    }
                    numberUntil = item.age + u.tickNumberWait;
                }
            }

            /// <summary>
            /// Finds each burn tick number in the small hit column (its text, right of <c>stackMinX</c>, still shown),
            /// hides it there and pops it again at the boss's left in ember orange, 1.3x settling to 1x. True when every
            /// number was found. The column's own spacing is left as it is (DamageNumbers owns it).
            /// </summary>
            bool MoveTickNumbers(BurnTuning u)
            {
                if (fx.Numbers == null) { wantText.Clear(); wantC.Clear(); return true; }
                var layer = S.Layer(FxLayer.Numbers);
                for (int i = layer.childCount - 1; i >= 0 && wantText.Count > 0; i--)
                {
                    var tr = layer.GetChild(i) as RectTransform;
                    if (tr == null || tr.anchoredPosition.x < u.stackMinX) continue;
                    var t = tr.GetComponent<TextMeshProUGUI>();
                    if (t == null || !t.enabled) continue;
                    int w = wantText.IndexOf(t.text);
                    if (w < 0) continue;
                    t.enabled = false;
                    PopTick(wantText[w], wantC[w], u);
                    wantText.RemoveAt(w); wantC.RemoveAt(w);
                }
                return wantText.Count == 0;
            }

            void PopTick(string text, int c, BurnTuning u)
            {
                float popFrom = u.tickNumberPopFrom, popTime = Mathf.Max(0.01f, u.tickNumberPopTime);
                var at = Anchor0() + u.tickNumberOffset;
                var it = fx.Numbers.Pop(text, at, u.tickNumberColour, u.tickNumberSize, u.tickNumberLife, u.tickNumberRise, popFrom, FxLayer.Numbers, 0, HeroesPalette.Shadow(c));
                if (it == null) return;
                var inner = it.tick;
                it.tick = (x, p) =>
                {
                    inner?.Invoke(x, p);
                    x.rt.localScale = Vector3.one * Mathf.Lerp(popFrom, 1, Ease.OutCubic(Mathf.Clamp01(x.age / popTime)));
                };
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
