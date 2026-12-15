using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The Kindle payoff pieces (part 10, Pyra Flint): the catch on the chest (a small fan of flame tongues, sparks and motes), and the Blaze: flame
    /// tongues on the boss body for as long as the rules say the burn lasts, one big tongue per move left, flaring and
    /// losing a tongue on every burn tick while the tick number pops at the boss's left.
    /// Every flame is one baked flame-tongue sprite (pale gold base, ember middle, deep red tip fading out, a curled and
    /// split tip), alpha blended, with only a small additive gold core at its base, so the colour stays fire.
    /// Play px, y up: the boss centre is about (540, 1935); 'Boss burning' sits near y 1770 and the next-attack line near
    /// y 1708, so the flames keep their bases above y 1835. The boss name and HP bar are above y 2280; the small hit
    /// numbers stack at x 870.
    /// </summary>
    public static class BurnSig
    {
        static FxStage S => FxStage.I;

        static int Scaled(int n) => n <= 0 ? 0 : S != null && S.feel != null ? Mathf.Max(1, Mathf.RoundToInt(n * S.feel.particleScale)) : n;
        static float Deg(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

        // ------------------------------------------------------------------ baked shapes

        static Sprite flame;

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

        // ------------------------------------------------------------------ the thrown coal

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
