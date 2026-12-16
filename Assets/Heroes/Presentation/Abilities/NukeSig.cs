using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The Kiln Burst pieces, drawn in code so the ability reads with or without painted art: the fire strip that follows
    /// the swing, the bolt (a tapered heat sleeve, a fireball at the head, a gold core) on its flight from the end of
    /// the swing to the boss, the hooked contact mark, the painted fx plate slammed over the boss, a
    /// fireball with a gold core and flame tongues thrown on along the flight, one coal-orange shockwave, a dark backing
    /// under the number, and the boss lit orange for a moment. Up to the hit everything reads story time; after the hit it
    /// runs on the effect clock, so hit-stop and the pause freeze it, and nothing is owned by the shot, so it finishes even
    /// when the fast cutscene ends first.
    /// Private mesh helpers live here (a soft ribbon) because the kit's ring and streak textures cannot hold a fixed width.
    /// </summary>
    static class NukeSig
    {
        static FxStage S => FxStage.I;

        /// <summary>Point of the flight at progress p (0 her figure in the row, 1 the boss): one bend, speeding up as it goes.</summary>
        public static Vector2 Flight(Vector2 from, Vector2 bend, Vector2 to, float p) => SiphonSig.Bez(from, bend, to, Ease.InQuad(p) * 0.6f + p * 0.4f);

        /// <summary>A slight bow of the flight, on toward the side the swing was going. Never lower than where it starts.</summary>
        public static Vector2 Bend(Vector2 from, Vector2 to, NukeTuning u)
        {
            var d = (to - from).normalized; var mid = (from + to) / 2 - new Vector2(-d.y, d.x) * 2 * u.boltBow;   // twice: the curve goes half way to this point
            return new Vector2(mid.x, Mathf.Max(mid.y, from.y));
        }

        /// <summary>Where the swing starts: the tongs, or her hands when no break-out shows the tongs under the band.</summary>
        static Vector2 SwingFrom(CineShot s) => s.t < 0.62f ? s.Prop(s.LaunchProp) : s.BandLaunch;   // it freezes on the first read, so not before the release

        /// <summary>
        /// Where the swing in the band ends: over her hands, a little toward the boss. The bolt does not start here but at her
        /// figure in the row (CineShot.Launch).
        /// </summary>
        static Vector2 SwingTo(CineShot s, NukeTuning u)
        {
            var hands = s.Prop("hands");
            return new Vector2(Mathf.Lerp(hands.x, s.Boss.x, u.startToBoss), Mathf.Max(hands.y + u.swingRise, HeroesFx.CardFeet(s.slot).y + u.startAboveLedge));
        }

        static int Scaled(int n) => n <= 0 ? 0 : S != null && S.feel != null ? Mathf.Max(1, Mathf.RoundToInt(n * S.feel.particleScale)) : n;

        static float Deg(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

        /// <summary>Three-step colour over life: hot to mid by <paramref name="k1"/>, mid to cold by <paramref name="k2"/>.</summary>
        static Color Cool(Color hot, Color mid, Color cold, float p, float k1, float k2)
            => p < k1 ? Color.Lerp(hot, mid, p / Mathf.Max(0.001f, k1)) : Color.Lerp(mid, cold, Mathf.Clamp01((p - k1) / Mathf.Max(0.001f, k2 - k1)));

        // ------------------------------------------------------------------ release

        /// <summary>
        /// The bolt, drawn whole here: an orange heat sleeve (a ribbon along the flight, rounded at the head, tapering to
        /// sleeveTail of its width at the tail and fading out there), a #FF8A2A fireball glow riding the head, and the hot
        /// core over both (a narrow alpha-blended ribbon in the fire core colour, so it keeps its tint and never adds up to
        /// lemon white). It follows story time from <paramref name="t0"/> to <paramref name="t1"/>. The caller owns it and
        /// kills it on impact; the coals it drops are a particle trail (Nuke).
        /// </summary>
        public static FxItem Bolt(CineShot s, Vector2 from, Vector2 bend, Vector2 to, float t0, float t1, NukeTuning u)
        {
            if (S == null) return null;
            var g = S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true);
            Anchor(g.rt);
            const int samples = 24, steps = 48;
            // the heat behind the head is live fire, its tips streaming back along the flight; the drawn sleeve only without the sheet
            var fire = ElementFx.Part(g.rt, "flip-fire-stream", u.boltFire.x, u.boltFire.z);
            if (fire != null) { fire.rectTransform.anchorMin = fire.rectTransform.anchorMax = Vector2.zero; fire.rectTransform.pivot = new Vector2(0.5f, 0.2f); }
            var under = fire != null ? null : NewRibbon(g.rt, FxMat.Add(u.sleeveIntensity), samples, false, u.sleeveSoft);
            if (under != null) under.color = Fx.Hdr(u.boltUnderColour, u.sleeveAlpha);
            var glow = Part(g.rt, FxTex.Get(FxShape.Glow), from, Vector2.one * u.boltHeadGlowSize, Fx.Hdr(u.boltHeadGlowColour, 0), FxMat.Add(u.boltHeadGlowIntensity));
            var core = NewRibbon(g.rt, FxMat.Alpha(u.boltIntensity), samples, false, u.boltCoreSoft);
            core.color = Fx.Hdr(u.fireCoreColour, 1);
            var path = new List<Vector2>(steps + 1);
            g.tick = (it, _) =>
            {
                float p = s.Win(t0, t1);
                // the flown path, head first, finely enough that the ribbons follow the bend
                float flown = Trace(path, steps, j => Flight(from, bend, to, p * (1 - j)));
                float grow = Mathf.Clamp01(flown / 120f);   // both ribbons widen over the first 120 px out of the tongs
                if (under != null) FillTaper(under, path, Mathf.Min(flown, u.sleeveLength), u.sleeveWidth * grow, u.sleeveTail);
                if (fire != null)
                {
                    var back = path[Mathf.Min(path.Count - 1, 6)] - path[0]; var rt = fire.rectTransform;
                    rt.anchoredPosition = path[0];
                    if (back.sqrMagnitude > 1) rt.localRotation = Quaternion.Euler(0, 0, Deg(back) - 90);
                    rt.localScale = new Vector3(0.6f + 0.4f * grow, Mathf.Clamp(flown / (u.boltFire.x * 0.75f), 0.15f, 1) * u.boltFire.y, 1);
                    fire.Show(it.age * 1.5f); fire.color = new Color(1, 1, 1, Mathf.Clamp01(flown / 40f));
                }
                FillTaper(core, path, Mathf.Min(flown, u.boltCoreLength), u.boltWidth * grow, u.boltCoreTail);
                glow.rectTransform.anchoredPosition = path[0];
                glow.color = Fx.Hdr(u.boltHeadGlowColour, Mathf.Clamp01(flown / 60f));
            };
            return g;
        }

        /// <summary>Fills a path with the points at 0..1 and returns its length.</summary>
        static float Trace(List<Vector2> path, int steps, System.Func<float, Vector2> at)
        {
            path.Clear(); float len = 0;
            for (int j = 0; j <= steps; j++)
            {
                path.Add(at((float)j / steps));
                if (j > 0) len += Vector2.Distance(path[j - 1], path[j]);
            }
            return len;
        }

        /// <summary>The fire flung up off the tongs at progress k: from them to over her hands, bowing out to the right
        /// of its way, as the painted arc does.</summary>
        static Vector2 SwingAt(CineShot s, NukeTuning u, float k)
        {
            Vector2 a = SwingFrom(s), b = SwingTo(s, u), d = b - a;
            return SiphonSig.Bez(a, (a + b) / 2 + new Vector2(d.y, -d.x) * u.swingBow, b, k);
        }

        static float SwingK(CineShot s, NukeTuning u) => Ease.InQuad(s.Win(u.swingTime.x, u.swingTime.y));
        /// <summary>Where the swing is now; the sparks come off it.</summary>
        public static Vector2 SwingHead(CineShot s, NukeTuning u) => SwingAt(s, u, SwingK(s, u));

        /// <summary>
        /// The fire of the swing, on the front cutscene layer over the break-out: the painted ember-arc (a crescent, thick at
        /// the lower left, with a hooked tip at its upper right) grows out from the tongs to over her hands, and
        /// fades once the bolt has left. Without the file it is a drawn strip along the same arc.
        /// </summary>
        public static FxItem Swing(CineShot s, NukeTuning u)
        {
            if (S == null) return null;
            var g = S.Group(FxLayer.CineFront, Vector2.zero, 9f, null, 0, true);
            Anchor(g.rt);
            const int samples = 24, steps = 24;
            var art = FxArt.Pick("ember-arc");
            if (art != null)
            {
                var pic = Part(g.rt, art, Vector2.zero, Vector2.one, Color.clear, FxMat.Add(u.swingArtBright)).rectTransform; var img = pic.GetComponent<Image>();
                float aspect = FxArt.Aspect("ember-arc"), diag = Mathf.Sqrt(aspect * aspect + 1), turn = Mathf.Atan2(1, aspect) * Mathf.Rad2Deg;
                g.tick = (it, _) =>
                {
                    float k = SwingK(s, u);
                    Vector2 a = SwingAt(s, u, 0), d = SwingAt(s, u, k) - a;
                    // the painted stroke runs from the lower left to the upper right corner, so the diagonal lies on the swing
                    pic.anchoredPosition = a + d / 2; pic.sizeDelta = new Vector2(aspect, 1) * Mathf.Max(1, d.magnitude * u.swingArtSize / diag);
                    pic.localRotation = Quaternion.Euler(0, 0, Deg(d) - turn);
                    img.color = new Color(1, 1, 1, Mathf.Min(1, k * 4) * (1 - s.Win(u.swingGone.x, u.swingGone.y)));
                };
                return g;
            }
            var under = NewRibbon(g.rt, FxMat.Add(u.sleeveIntensity), samples, false, u.sleeveSoft);
            var core = NewRibbon(g.rt, FxMat.Alpha(u.boltIntensity), samples, false, u.boltCoreSoft);
            var path = new List<Vector2>(steps + 1);
            g.tick = (it, _) =>
            {
                float k = SwingK(s, u), gone = s.Win(u.swingGone.x, u.swingGone.y);
                float len = Trace(path, steps, j => SwingAt(s, u, k * (1 - j))) * (1 - gone);
                FillTaper(under, path, len, u.swingWidth, 0.12f);
                FillTaper(core, path, len * 0.7f, u.swingWidth * 0.3f, 0.1f);
                under.color = Fx.Hdr(u.boltUnderColour, u.sleeveAlpha * (1 - gone)); core.color = Fx.Hdr(u.fireCoreColour, 1 - gone);
            };
            return g;
        }

        /// <summary>Reduced motion: the whole flight as one still line of fire that brightens from <paramref name="t0"/> to <paramref name="t1"/> and fades after the hit.</summary>
        public static FxItem FireLine(CineShot s, Vector2 from, Vector2 bend, Vector2 to, float t0, float t1, NukeTuning u)
        {
            if (S == null) return null;
            var g = S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true);
            Anchor(g.rt);
            const int n = 40;
            var under = NewRibbon(g.rt, FxMat.Add(u.sleeveIntensity), n, false, u.sleeveSoft);
            var core = NewRibbon(g.rt, FxMat.Alpha(u.boltIntensity), n, false, u.boltCoreSoft);
            for (int i = 0; i < n; i++)
            {
                float e = (float)i / (n - 1), w = Mathf.Lerp(0.45f, 1, e);
                under.pos[i] = core.pos[i] = SiphonSig.Bez(from, bend, to, e);
                under.wid[i] = u.sleeveWidth * 0.5f * w; core.wid[i] = u.boltWidth * 0.6f * w; under.alpha[i] = core.alpha[i] = Mathf.Clamp01(e * 12);
            }
            under.count = core.count = n;
            void Light(float a) { under.color = Fx.Hdr(u.boltUnderColour, u.sleeveAlpha * a); core.color = Fx.Hdr(u.fireCoreColour, a); }
            Light(0);
            g.tick = (it, _) => Light(Ease.OutQuad(s.Win(t0, t1)) * (1 - s.Win(t1 + 0.05f, t1 + 0.25f)));
            return g;
        }

        /// <summary>
        /// Lays a ribbon along <paramref name="path"/> (head first) for <paramref name="len"/> px: full width
        /// <paramref name="w"/> behind a rounded nose (a half circle over the first w / 2 px), tapering to
        /// <paramref name="tail"/> of it at the far end, and fading out over the last 40% so the tail has no blunt edge.
        /// Samples crowd towards the head, where the nose needs them.
        /// </summary>
        static void FillTaper(Ribbon r, List<Vector2> path, float len, float w, float tail)
        {
            int n = r.pos.Length;
            if (len < 2 || w < 1) { r.count = 0; r.SetVerticesDirty(); return; }
            float nose = Mathf.Max(1, w * 0.5f);
            for (int i = 0; i < n; i++)
            {
                float f = (float)i / (n - 1);
                float d = len * f * f;
                float k = d / len;
                float c = 1 - Mathf.Clamp01(d / nose);
                r.pos[i] = Along(path, d);
                r.wid[i] = w * Mathf.Lerp(1, tail, k) * Mathf.Sqrt(Mathf.Max(0, 1 - c * c));
                r.alpha[i] = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.6f, 1, k));
            }
            r.count = n; r.SetVerticesDirty();
        }

        /// <summary>The point <paramref name="d"/> px back along a polyline from its first point.</summary>
        static Vector2 Along(List<Vector2> path, float d)
        {
            for (int j = 1; j < path.Count; j++)
            {
                float seg = Vector2.Distance(path[j - 1], path[j]);
                if (d <= seg) return seg > 0.001f ? Vector2.Lerp(path[j - 1], path[j], d / seg) : path[j - 1];
                d -= seg;
            }
            return path[path.Count - 1];
        }

        // ------------------------------------------------------------------ impact

        /// <summary>Coals as particles: the painted heavy coals when the file is there, else the small burning ones, drawn bigger.</summary>
        public static FxBurst Coals(int n, NukeTuning u, float speedMin, float speedMax, float angle, float arc, float gravity)
        {
            var b = new FxBurst
            {
                count = n, lifeMin = 0.6f, lifeMax = 1f, speedMin = speedMin, speedMax = speedMax, sizeMin = u.heavyCoalSize.x, sizeMax = u.heavyCoalSize.y, angle = angle, arc = arc,
                gravity = gravity, radius = 60, spin = 420, shrink = false, sizeGrow = 0.7f, shape = FxShape.Dot, intensity = 1.2f,
            }.Cols(u.whiteHot, u.heat);
            return FxArt.Usable("ember-coal-heavy") ? b.Art("ember-coal-heavy", 1f) : b.Art("ember-coal", 1.5f, 1.3f);
        }

        /// <summary>
        /// The contact mark: one hooked stroke that comes in along the flight, curls back at its tip and splinters there. The
        /// painted fx-contact-hook (white, tinted here, its stroke running left to right) when the file is there, else drawn
        /// from two ribbons and a few wedges. It is whole within three frames and the hit-stop holds it. With
        /// <paramref name="still"/> (Reduced motion) it fades in and out in place.
        /// </summary>
        public static FxItem Hook(Vector2 at, Vector2 dir, NukeTuning u, bool still)
        {
            if (S == null) return null;
            float size = u.hookSize, life = u.hookLife * (still ? 1.6f : 1), rot = Deg(dir), bright = u.hookBright;
            Color warm = u.fireCoreColour, heat = u.heat, white = u.whiteHot;
            float held = Mathf.Clamp(u.hookHold / Mathf.Max(0.01f, life), 0, 0.95f);
            float Show(float p) => still ? Ease.Bump(p, 0.3f) : 1 - Ease.InQuad(Ease.Win(p, held, 1));
            // off the middle: back along the flight and to the left of it, so neither the core nor the number covers it
            at += -Dir(rot) * u.hookOff.x + Dir(rot + 90) * u.hookOff.y;
            var art = FxArt.Pick("fx-contact-hook");
            if (art != null)
            {
                var full = new Vector2(size, size / FxArt.Aspect("fx-contact-hook"));
                var pic = S.Sprite(FxLayer.Impact, art, at, full, Fx.Hdr(warm, Show(0)), FxMat.Add(bright), life, (it, p) =>
                {
                    if (!still) it.rt.sizeDelta = full * (0.8f + 0.2f * Ease.OutCubic(Mathf.Clamp01(p * 6)));
                    it.img.color = Fx.Hdr(Color.Lerp(warm, heat, Ease.InQuad(p)), Show(p));
                });
                pic.rt.localRotation = Quaternion.Euler(0, 0, rot);
                return pic;
            }
            var g = S.Group(FxLayer.Impact, Vector2.zero, life);
            Anchor(g.rt);
            Vector2 x = Dir(rot), y = new Vector2(-x.y, x.x); float up = y.y < 0 ? -1 : 1; y *= up;   // the hook curls upward whichever way the bolt came
            Vector2 P(float px, float py) => at + (x * px + y * py) * size;
            // tip first: back from the curled tip, round the bend, out along the stroke
            const int n = 30; const float turn = 0.35f;
            var path = new List<Vector2>();
            Trace(path, n - 1, j => j < turn ? SiphonSig.Bez(P(0.1f, 0.3f), P(0.36f, 0.26f), P(0.3f, 0.04f), j / turn) : SiphonSig.Bez(P(0.3f, 0.04f), P(0.22f, -0.2f), P(-0.62f, -0.16f), (j - turn) / (1 - turn)));
            Ribbon Stroke(Material mat, float w, float soft)
            {
                var r = NewRibbon(g.rt, mat, n, false, soft); r.count = n;
                for (int i = 0; i < n; i++)
                {
                    float e = (float)i / (n - 1);
                    r.pos[i] = path[i]; r.alpha[i] = 1;
                    r.wid[i] = w * Mathf.Min(Mathf.Clamp01(e / 0.3f), 1 - Mathf.SmoothStep(0, 1, (e - turn) / (1 - turn))) + 2;   // pointed at both ends, fattest at the bend
                }
                return r;
            }
            var wide = Stroke(FxMat.Add(bright), size * 0.2f, size * 0.06f);
            var hot = Stroke(FxMat.Alpha(bright), size * 0.1f, size * 0.02f);
            var chips = new List<Image>(); float[] fan = { -38, -12, 14, 46, 80 };
            foreach (float a in fan)
            {
                var im = Part(g.rt, FxTex.Get(FxShape.Wedge), P(0.31f, 0.02f), Vector2.one, Color.clear, FxMat.Add(bright));
                im.rectTransform.pivot = new Vector2(0, 0.5f); im.rectTransform.localRotation = Quaternion.Euler(0, 0, rot + a * up);
                chips.Add(im);
            }
            void Lay(float p)
            {
                float a = Show(p), open = still ? 1 : 0.4f + 0.6f * Ease.OutCubic(p * 7);
                wide.color = Fx.Hdr(heat, a); hot.color = Fx.Hdr(Color.Lerp(white, warm, p), a);
                for (int i = 0; i < chips.Count; i++)
                {
                    chips[i].rectTransform.sizeDelta = new Vector2(size * (i % 2 == 0 ? 0.3f : 0.42f) * open, size * 0.07f * (1 - 0.6f * p));
                    chips[i].color = Fx.Hdr(warm, a);
                }
            }
            Lay(0);
            g.tick = (it, p) => Lay(p);
            return g;
        }

        /// <summary>
        /// The painted fireburst plate slammed over the boss: big at the hit (held there by the hit-stop), snaps to size,
        /// swells a little and fades. Turned so the blast in the painting runs along the bolt's line. Drawn from a
        /// feathered copy (radial alpha mask), so the painting's straight edges never show. Null with no plate.
        /// Sizes: at rest the feathered ellipse reaches at most half the plate height (plus the swell) from its centre in
        /// any direction, so 600 x 1.05 / 2 = 315 canvas pixels round boss + 30: y 1650 to 2280, the boss panel.
        /// </summary>
        public static FxItem PlateSlam(Sprite plate, Vector2 at, Vector2 boltDir, NukeTuning u)
        {
            if (S == null || plate == null) return null;
            var soft = Feathered(plate, u.plateFeather, u.plateMaskRes);
            float aspect = plate.rect.height > 0 ? plate.rect.width / plate.rect.height : 2f / 3f;
            var size = new Vector2(u.plateHeight * Mathf.Min(1, aspect * u.plateStretch), u.plateHeight);
            float rot = Deg(boltDir) - u.plateArtAngle;
            float peak = u.plateAlpha;
            var it0 = S.Sprite(FxLayer.Impact, soft, at + u.plateOffset, size * u.plateFrom, new Color(1, 1, 1, peak), FxMat.Alpha(u.plateIntensity), u.plateLife, (it, p) =>
            {
                float t = it.age;
                float k = t < u.plateIn ? Mathf.Lerp(u.plateFrom, 1, Ease.OutCubic(t / u.plateIn)) : 1 + u.plateGrow * Ease.OutQuad((t - u.plateIn) / Mathf.Max(0.01f, u.plateLife - u.plateIn));
                it.rt.sizeDelta = size * k;
                float a = 1 - Ease.InQuad(Mathf.Clamp01((t - u.plateHold) / Mathf.Max(0.01f, u.plateLife - u.plateHold)));
                it.img.color = new Color(1, 1, 1, peak * a);
            });
            it0.rt.localRotation = Quaternion.Euler(0, 0, rot);
            it0.img.preserveAspect = false;
            return it0;
        }

        static readonly Dictionary<Sprite, Sprite> feathered = new Dictionary<Sprite, Sprite>();

        /// <summary>
        /// A copy of <paramref name="src"/> with a radial alpha mask: full inside <paramref name="from"/> of the radius
        /// (1 at the rect edge, as an ellipse) and smoothly to 0 at the edge, corners clear. The source need not be
        /// readable: it goes through a render texture. Made once per sprite, at most <paramref name="res"/> texels on the
        /// long side.
        /// </summary>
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

        /// <summary>The orange fire body: an additive disc that pops and shrinks behind the hot core.</summary>
        public static void Fireball(Vector2 at, NukeTuning u)
        {
            if (S == null) return;
            var heat = u.heat;
            float life = u.fireFlip.y * (CutsceneDirector.FastMode ? u.flipFast : 1);
            if (Fx.Flip(FxLayer.Impact, "flip-fire-burst", at, u.fireFlip.x, life, null, Fx.Rand(-50, 50), u.fireFlip.z) != null) return;   // it opens, curls and burns out by itself
            // the painted fire explosion (ember-burst) in its own colours when it loads: it swells, turns a little and
            // cools as it fades; the flat orange disc only without it
            var burst = FxArt.Get("ember-burst");
            if (burst != null)
            {
                float size = u.fireBodySize * u.fireBurstScale, spin = Fx.Rand(-1f, 1f) * 25, rot0 = Fx.Rand(0, 360);
                Color cool = Color.Lerp(Color.white, u.shockEndColour, 0.6f);
                S.Sprite(FxLayer.Impact, burst, at, Vector2.one * size, Fx.Hdr(Color.white, 1), FxMat.Add(u.fireBodyIntensity), u.fireBodyLife, (it, p) =>
                {
                    it.rt.sizeDelta = Vector2.one * size * (0.75f + 0.4f * Ease.OutCubic(p));
                    it.rt.localRotation = Quaternion.Euler(0, 0, rot0 + spin * p);
                    it.img.color = Fx.Hdr(Color.Lerp(Color.white, cool, Ease.InQuad(p)), 1 - Ease.InQuad(p));
                });
                return;
            }
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), at, Vector2.one * u.fireBodySize, Fx.Hdr(heat, 1), FxMat.Add(u.fireBodyIntensity), u.fireBodyLife, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * u.fireBodySize * (1.1f - 0.5f * Ease.InQuad(p));
                it.img.color = Fx.Hdr(Color.Lerp(heat, u.oxblood, Ease.InQuad(p)), 1 - Ease.InQuad(p));
            });
        }

        /// <summary>
        /// The hot core of the burst: a #FFD08A disc, alpha blended and spawned after every other impact piece, so the
        /// additive glows, tongue roots and rings stacked under it (which add up past white) cannot bleach it. At alpha 0.9
        /// the centre reads 0.9 x #FFD08A + 0.1 x whatever is under it, blue at most 0.59: gold, not white. The same with
        /// or without the painted plate.
        /// </summary>
        public static void FireCore(Vector2 at, NukeTuning u)
        {
            if (S == null) return;
            var hot = u.fireCoreColour; var heat = u.heat; float peak = u.fireCoreAlpha;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), at, Vector2.one * u.fireCoreSize, Fx.Hdr(hot, peak), FxMat.Alpha(u.fireCoreIntensity), u.fireCoreLife, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * u.fireCoreSize * (1 - 0.8f * Ease.InCubic(p));
                it.img.color = Fx.Hdr(Color.Lerp(hot, heat, p), peak * (1 - Ease.InCubic(p)));
            });
        }

        /// <summary>
        /// A soft dark disc under the big damage number for its first moments, so the pale number reads on the bright
        /// burst. On the Impact layer (the number is on Numbers, above it), put last among its siblings every frame so
        /// smoke and the lit boss spawned later never cover it. Real time, like the number.
        /// </summary>
        public static void NumberBacking(Vector2 at, NukeTuning u)
        {
            if (S == null) return;
            var pos = at + Tuning<DamageNumbersTuning>.I.bigNumber.offset + u.numberBackingOffset;
            Color col = u.numberBacking; float peak = u.numberBackingAlpha, life = u.numberBackingLife, fade = Mathf.Max(0.01f, u.numberBackingFade);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), pos, u.numberBackingSize, Fx.Hdr(col, peak), FxMat.Alpha(), life, (it, p) =>
            {
                it.rt.SetAsLastSibling();
                it.img.color = Fx.Hdr(col, peak * (1 - Mathf.Clamp01((it.age - (life - fade)) / fade)));
            }, 0, true);
        }

        /// <summary>One flame of the cone as live fire (flip-fire-stream), <paramref name="len"/> px long; false without the sheet.</summary>
        static bool LiveTongue(Vector2 at, float ang, float len, int i, NukeTuning u)
        {
            float life = u.tongueLiveLife * (CutsceneDirector.FastMode ? u.flipFast : 1) * Fx.Rand(0.85f, 1.1f); int side = i % 2 == 0 ? 1 : -1;
            var it0 = Fx.Flip(FxLayer.Impact, "flip-fire-stream", at + Dir(ang) * u.tongueRoot, len / 0.85f, life, null, ang - 90, u.tongueIntensity, 0, false, (it, g, p) =>
            {
                float grow = g.Still ? 1 : Ease.OutExpo(it.age / Mathf.Max(0.01f, u.tongueIn));
                it.rt.localScale = new Vector3(side * (0.65f + 0.35f * grow) * (1 - 0.3f * Ease.InQuad(p)), 0.2f + 0.8f * grow, 1);
            });
            if (it0 == null) return false;
            it0.rt.pivot = new Vector2(0.5f, 0.05f);
            return true;
        }

        /// <summary>
        /// Flame tongues: painted flames (or tapered streaks without the art) from the boss, most in a cone that carries on along the bolt's line (the blast
        /// punches through), a few short ones all round. They shoot out fast, then thin and fade from gold through the
        /// shockwave orange to its dark end colour. Each is cut short so its tip stays inside the boss panel.
        /// </summary>
        public static void FlameTongues(Vector2 at, Vector2 boltDir, NukeTuning u)
        {
            if (S == null) return;
            float fwd = Deg(boltDir);
            int n = Scaled(u.tongueCount), cone = Mathf.Min(n, Scaled(u.tongueCone));
            // the painted flame (ember-tongue, tip up, base at the bottom, a different cell per tongue) in its own painted
            // colours when it loads; else the painted sun-ray tinted heat; the code streak only without either, since a
            // flat streak read as a plain orange spike
            bool flames = FxArt.Has("ember-tongue");
            var ray = flames ? null : FxArt.Get("sun-ray");
            for (int i = 0; i < n; i++)
            {
                bool inCone = i < cone;
                float ang = inCone ? fwd + Mathf.Lerp(-u.tongueConeSpread, u.tongueConeSpread, cone > 1 ? (float)i / (cone - 1) : 0.5f) + Fx.Rand(-8, 8)
                                   : fwd + 180 + Fx.Rand(-110, 110);
                float len = inCone ? Fx.Rand(u.tongueLenMin, u.tongueLenMax) : Fx.Rand(u.tongueBackLenMin, u.tongueBackLenMax);
                len = Mathf.Min(len, Room(Dir(ang), u) / 1.15f - u.tongueRoot);   // 1.15: the swell below; the root sits off the centre
                if (len < 40) continue;
                // live fire where the sheet is sharp enough: every flame of the cone that is short, and every second long one cut
                // to that length. The long ones between and the short ones all round stay painted
                if (inCone && (len <= u.tongueLiveMax || i % 2 == 1) && LiveTongue(at, ang, Mathf.Min(len, u.tongueLiveMax), i, u)) continue;
                float w = Fx.Rand(u.tongueWidthMin, u.tongueWidthMax) * (inCone ? 1 : 0.7f);
                float delay = inCone ? 0 : 0.02f;
                // orange from the start (not the gold core colour): several overlapping roots added up to white round the core
                Color hot = u.shockColour, mid = u.heat, end = u.shockEndColour;
                if (flames)
                {
                    // a flame is fat: its width follows its length (the painting is 1 wide to 2 tall); it licks out, sways
                    // a little and cools to the dark end colour as it fades
                    var flame = FxArt.Get("ember-tongue", i);
                    float fw = len * u.tongueFlameAspect, sway = Fx.Rand(-1f, 1f) * u.tongueSway, ph = Fx.Rand(0, 6.28f), a0 = ang - 90;
                    Color cool = Color.Lerp(Color.white, end, 0.6f);
                    var f0 = S.Sprite(FxLayer.Impact, flame, at + Dir(ang) * u.tongueRoot, new Vector2(fw, 1), Fx.Hdr(Color.white, 0), FxMat.Add(u.tongueIntensity), u.tongueLife, (it, p) =>
                    {
                        float grow = Ease.OutExpo(it.age / Mathf.Max(0.01f, u.tongueIn));
                        float thin = 1 - 0.35f * Ease.InQuad(p);
                        it.rt.sizeDelta = new Vector2(fw * thin * (0.6f + 0.4f * grow), len * (0.2f + 0.8f * grow) * (1 + 0.12f * p));
                        it.rt.localRotation = Quaternion.Euler(0, 0, a0 + sway * Mathf.Sin(it.age * 14f + ph));
                        it.img.color = Fx.Hdr(Color.Lerp(Color.white, cool, Ease.InQuad(p)), 1 - Ease.InQuad(p));
                    }, delay);
                    f0.rt.pivot = new Vector2(0.5f, 0.05f);   // the flame's base sits on the root
                    f0.rt.localRotation = Quaternion.Euler(0, 0, a0);
                    continue;
                }
                if (ray != null)
                {
                    var r0 = S.Sprite(FxLayer.Impact, ray, at + Dir(ang) * u.tongueRoot, new Vector2(w, 1), Fx.Hdr(mid, 0), FxMat.Add(u.tongueIntensity), u.tongueLife, (it, p) =>
                    {
                        float grow = Ease.OutExpo(it.age / Mathf.Max(0.01f, u.tongueIn));
                        float thin = 1 - 0.5f * Ease.InQuad(p);
                        it.rt.sizeDelta = new Vector2(w * thin, len * (0.15f + 0.85f * grow) * (1 + 0.15f * p));
                        it.img.color = Fx.Hdr(Color.Lerp(mid, end, Ease.InQuad(p)), 1 - Ease.InQuad(p));
                    }, delay);
                    r0.rt.pivot = new Vector2(0.5f, 0.08f);   // the ball sits about 0.08 up the painting, as in FrenzySig
                    r0.rt.localRotation = Quaternion.Euler(0, 0, ang - 90);
                    continue;
                }
                var it0 = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), at + Dir(ang) * u.tongueRoot, new Vector2(1, w), Fx.Hdr(hot, 1), FxMat.Add(u.tongueIntensity), u.tongueLife, (it, p) =>
                {
                    float t = it.age;
                    float grow = Ease.OutExpo(t / Mathf.Max(0.01f, u.tongueIn));
                    float thin = 1 - 0.7f * Ease.InQuad(p);
                    it.rt.sizeDelta = new Vector2(len * (0.15f + 0.85f * grow) * (1 + 0.15f * p), w * thin);
                    it.img.color = Fx.Hdr(Cool(hot, mid, end, p, 0.15f, 1f), 1 - Ease.InQuad(p));
                }, delay);
                it0.rt.pivot = new Vector2(0, 0.5f);   // the fat root on the boss, the point outward
                it0.rt.localRotation = Quaternion.Euler(0, 0, ang);
            }
        }

        /// <summary>Canvas pixels from the boss centre to the edge of the room fire may fill, along <paramref name="d"/> (unit).</summary>
        static float Room(Vector2 d, NukeTuning u)
        {
            float ry = d.y >= 0 ? u.fireRoomUp : u.fireRoomDown;
            float a = Mathf.Abs(d.y) > 0.001f ? ry / Mathf.Abs(d.y) : float.MaxValue;
            float b = Mathf.Abs(d.x) > 0.001f ? u.fireRoomSide / Mathf.Abs(d.x) : float.MaxValue;
            return Mathf.Min(a, b);
        }

        /// <summary>
        /// The coal-orange shockwave: an elliptical band shockWidth px wide (soft over shockSoft px inside each side) that
        /// races out, darkens from orange to its end colour and fades with its radius, shockAlpha at the start to 0 at the
        /// end radius. A mesh, so the band keeps its width at every size and all round the ellipse (the ring texture grew
        /// with the ring into a 110 px solid band). Alpha blend, so it stays orange over the plate. At 460 x 0.6 it reaches
        /// 276 + 18 canvas pixels above and below the boss centre: inside the boss panel.
        /// Burst capture (7 effect frames in, p 0.23): radius 293, alpha 0.38.
        /// </summary>
        public static void Shockwave(Vector2 at, NukeTuning u)
        {
            if (S == null) return;
            const int n = 96;
            Color col = u.shockColour, end = u.shockEndColour;
            var g = S.Group(FxLayer.Impact, Vector2.zero, u.shockLife);
            Anchor(g.rt);
            var ring = NewRibbon(g.rt, FxMat.Alpha(u.shockIntensity), n, true, u.shockSoft);
            float span = Mathf.Max(1, u.shockTo - u.shockFrom);
            void Lay(float p)
            {
                float r = Mathf.Lerp(u.shockFrom, u.shockTo, Ease.OutCubic(p));
                float ry = r * u.shockAspect;
                for (int i = 0; i < n; i++)
                {
                    float ang = i * 2 * Mathf.PI / n;
                    ring.pos[i] = at + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * ry);
                    ring.wid[i] = u.shockWidth; ring.alpha[i] = 1;
                }
                ring.count = n;
                ring.color = Fx.Hdr(Color.Lerp(col, end, p), u.shockAlpha * Mathf.Clamp01(1 - (r - u.shockFrom) / span));
                ring.SetVerticesDirty();
            }
            Lay(0);
            g.tick = (it, p) => Lay(p);
        }

        // ------------------------------------------------------------------ private mesh helpers (no kit primitive for these)

        /// <summary>
        /// A ribbon through points in play px: per point a width and an alpha; four vertices across, so the solid middle
        /// has a soft edge <c>soft</c> px wide inside each side (vertex alpha 0 at the very edge). The width stays the
        /// same in canvas pixels whatever the shape, unlike a scaled texture. Closed ribbons join the last point to the
        /// first (the shockwave ring).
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

        /// <summary>A child image in play px under an anchored group.</summary>
        static Image Part(RectTransform parent, Sprite sp, Vector2 pos, Vector2 size, Color col, Material mat)
        {
            var go = new GameObject(sp != null ? sp.name : "part", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.sprite = sp; img.color = col; img.material = mat; img.raycastTarget = false;
            return img;
        }

        /// <summary>
        /// The boss lit orange: additive flat-colour copies of the boss parts that follow its pose (the hit dip included),
        /// hold, then fade out. The copies are kept in step with their source every frame. Called after the impact frame
        /// and the slam, and drawn over the plate and the fire, so the orange is seen on the boss.
        /// </summary>
        public static void BossLit(RectTransform[] targets, NukeTuning u)
        {
            if (S == null || targets == null) return;
            var pairs = new List<(RectTransform src, RectTransform dst, Image img)>();
            float hold = u.litHold, fade = u.litLife;
            var g = S.Group(FxLayer.Impact, Vector2.zero, hold + fade);
            var mat = FxMat.Silhouette(u.litIntensity, true);
            foreach (var root in targets)
            {
                if (root == null) continue;
                foreach (var src in root.GetComponentsInChildren<Image>(false))
                {
                    if (!src.enabled || src.color.a < 0.05f || src.sprite == null) continue;
                    var go = new GameObject("lit", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    var rt = (RectTransform)go.transform; rt.SetParent(g.rt, false);
                    var img = go.GetComponent<Image>(); img.sprite = src.sprite; img.type = src.type; img.preserveAspect = src.preserveAspect;
                    img.material = mat; img.raycastTarget = false; img.color = Fx.Hdr(u.litColour, 0);
                    pairs.Add((src.rectTransform, rt, img));
                }
            }
            var col = u.litColour; float peak = u.litAlpha;
            void Sync(float a)
            {
                var into = (RectTransform)g.rt;
                foreach (var (src, dst, img) in pairs)
                {
                    if (src == null) { img.color = Fx.Hdr(col, 0); continue; }
                    dst.pivot = src.pivot; dst.sizeDelta = src.rect.size; dst.position = src.position; dst.rotation = src.rotation;
                    var ls = src.lossyScale; var ps = into.lossyScale;
                    dst.localScale = new Vector3(ps.x != 0 ? ls.x / ps.x : 1, ps.y != 0 ? ls.y / ps.y : 1, 1);
                    img.color = Fx.Hdr(col, a);
                }
            }
            Sync(peak);
            g.tick = (it, p) => Sync(peak * (1 - Ease.OutQuad(Mathf.Clamp01((it.age - hold) / Mathf.Max(0.01f, fade)))));
        }
    }
}
