using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The Kiln Burst payoff pieces (part 9 H1), drawn in code so the ability reads with or without painted art: a heat
    /// sleeve and an ember trail behind the bolt, the painted fx plate slammed over the boss, a white-hot fireball with
    /// flame tongues thrown along the bolt's line, a coal-orange shockwave, burning shards and embers that fall and cool,
    /// and the boss lit orange for a moment. Everything after the hit runs on the effect clock, so hit-stop and the pause
    /// freeze it, and nothing is owned by the shot, so it finishes even when the fast cutscene ends first.
    /// Private kit helpers live here (sprite particles with their own colour over life) because the kit's particle
    /// gradient cannot cool a colour to dark coal.
    /// </summary>
    static class NukeSig
    {
        static FxStage S => FxStage.I;

        /// <summary>Head of a Fx.Bolt with easeIn on, at progress p: the same path, so trail pieces sit on the bolt.</summary>
        public static Vector2 BoltHead(Vector2 a, Vector2 b, float arc, float p)
        {
            float e = Ease.InQuad(p) * 0.6f + p * 0.4f;
            var at = Vector2.Lerp(a, b, e); at.y += arc * 4 * e * (1 - e);
            return at;
        }

        static int Scaled(int n) => S != null && S.feel != null ? Mathf.Max(1, Mathf.RoundToInt(n * S.feel.particleScale)) : n;

        static float Deg(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

        /// <summary>Three-step colour over life: hot to mid by <paramref name="k1"/>, mid to cold by <paramref name="k2"/>.</summary>
        static Color Cool(Color hot, Color mid, Color cold, float p, float k1, float k2)
            => p < k1 ? Color.Lerp(hot, mid, p / Mathf.Max(0.001f, k1)) : Color.Lerp(mid, cold, Mathf.Clamp01((p - k1) / Mathf.Max(0.001f, k2 - k1)));

        // ------------------------------------------------------------------ release

        /// <summary>
        /// The fat ember trail: a heat sleeve (tapered streak, fat end at the head) that stretches behind the bolt as it
        /// flies, and embers dropped from the head every frame that drift, fall and cool. Returns the sleeve's driver,
        /// which the caller owns and kills on impact; the dropped embers finish on their own.
        /// </summary>
        public static FxItem EmberTrail(Vector2 from, Vector2 to, float arc, NukeTuning u)
        {
            if (S == null) return null;
            var sleeve = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), from, Vector2.zero, Fx.Hdr(u.boltUnderColour, 0), FxMat.Add(u.sleeveIntensity), u.boltLife, null, 0, true);
            sleeve.rt.pivot = new Vector2(0, 0.5f);
            sleeve.rt.SetAsFirstSibling();   // under the white bolt
            Vector2 last = from;
            int per = Scaled(u.trailEmbersPerFrame);
            Color hot = u.emberHot, mid = Color.Lerp(u.emberHot, u.emberCold, 0.5f), cold = u.emberCold;
            sleeve.tick = (it, p) =>
            {
                var head = BoltHead(from, to, arc, p);
                var back = head - from; float flown = back.magnitude;
                var move = head - last;
                float ang = move.sqrMagnitude > 1 ? Deg(move) : Deg(to - from);
                float len = Mathf.Min(flown, u.sleeveLength);
                it.rt.anchoredPosition = head;
                it.rt.localRotation = Quaternion.Euler(0, 0, ang + 180);   // the streak's fat root sits on the head and tapers back
                it.rt.sizeDelta = new Vector2(len, u.sleeveWidth * Mathf.Clamp01(flown / 120f));
                it.img.color = Fx.Hdr(u.boltUnderColour, u.sleeveAlpha);
                // embers along the stretch flown this frame, so a fast frame leaves no gap
                for (int i = 0; i < per; i++)
                {
                    var at = Vector2.Lerp(last, head, Fx.Rand(0, 1)) + Random.insideUnitCircle * u.trailEmberJitter;
                    var v = new Vector2(Fx.Rand(-u.trailEmberDrift, u.trailEmberDrift), Fx.Rand(-u.trailEmberDrift, u.trailEmberDrift * 0.5f));
                    Mote(at, v, u.trailEmberFall, Fx.Rand(u.trailEmberSizeMin, u.trailEmberSizeMax), Fx.Rand(u.trailEmberLifeMin, u.trailEmberLifeMax), hot, mid, cold, u.trailEmberIntensity);
                }
                last = head;
            };
            return sleeve;
        }

        /// <summary>One glowing ember on the effect clock: thrown with <paramref name="v"/>, pulled down by gravity, hot to mid to cold, then out.</summary>
        static void Mote(Vector2 at, Vector2 v, float gravity, float size, float life, Color hot, Color mid, Color cold, float intensity)
        {
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), at, Vector2.one * size, Fx.Hdr(hot, 1), FxMat.Add(intensity), life, (it, p) =>
            {
                float t = it.age;
                it.rt.anchoredPosition = at + v * t + new Vector2(0, -0.5f * gravity * t * t);
                var c = Cool(hot, mid, cold, p, 0.25f, 0.8f);
                float a = 1 - Ease.InQuad(Mathf.Clamp01((p - 0.55f) / 0.45f));
                it.img.color = Fx.Hdr(c, a);
                it.rt.sizeDelta = Vector2.one * size * (1 - 0.45f * p);
            });
        }

        // ------------------------------------------------------------------ impact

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

        /// <summary>
        /// A small gold core over an orange fire body: discs that pop and shrink, the bold centre of the burst. Both
        /// additive near brightness 1, so the body stays orange and the centre gold, not a white disc.
        /// </summary>
        public static void Fireball(Vector2 at, NukeTuning u)
        {
            if (S == null) return;
            var heat = u.heat; var white = u.fireCoreColour;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), at, Vector2.one * u.fireBodySize, Fx.Hdr(heat, 1), FxMat.Add(u.fireBodyIntensity), u.fireBodyLife, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * u.fireBodySize * (1.1f - 0.5f * Ease.InQuad(p));
                it.img.color = Fx.Hdr(Color.Lerp(heat, u.oxblood, Ease.InQuad(p)), 1 - Ease.InQuad(p));
            });
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), at, Vector2.one * u.fireCoreSize, Fx.Hdr(white, 1), FxMat.Add(u.fireCoreIntensity), u.fireCoreLife, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * u.fireCoreSize * (1 - 0.8f * Ease.InCubic(p));
                it.img.color = Fx.Hdr(Color.Lerp(white, heat, p), 1 - Ease.InCubic(p));
            });
        }

        /// <summary>
        /// Flame tongues: tapered streaks from the boss, most in a cone that carries on along the bolt's line (the blast
        /// punches through), a few short ones all round. They shoot out fast, then thin and fade from gold through the
        /// shockwave orange to its dark end colour. Each is cut short so its tip stays inside the boss panel.
        /// </summary>
        public static void FlameTongues(Vector2 at, Vector2 boltDir, NukeTuning u)
        {
            if (S == null) return;
            float fwd = Deg(boltDir);
            int n = Scaled(u.tongueCount), cone = Mathf.Min(n, Scaled(u.tongueCone));
            for (int i = 0; i < n; i++)
            {
                bool inCone = i < cone;
                float ang = inCone ? fwd + Mathf.Lerp(-u.tongueConeSpread, u.tongueConeSpread, cone > 1 ? (float)i / (cone - 1) : 0.5f) + Fx.Rand(-8, 8)
                                   : fwd + 180 + Fx.Rand(-110, 110);
                float len = inCone ? Fx.Rand(u.tongueLenMin, u.tongueLenMax) : Fx.Rand(u.tongueBackLenMin, u.tongueBackLenMax);
                len = Mathf.Min(len, Room(Dir(ang), u) / 1.15f - 30);   // 1.15: the swell below; 30: the root sits off the centre
                if (len < 40) continue;
                float w = Fx.Rand(u.tongueWidthMin, u.tongueWidthMax) * (inCone ? 1 : 0.7f);
                float delay = inCone ? 0 : 0.02f;
                Color hot = u.fireCoreColour, mid = u.shockColour, end = u.shockEndColour;
                var it0 = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), at + Dir(ang) * 30, new Vector2(1, w), Fx.Hdr(hot, 1), FxMat.Add(u.tongueIntensity), u.tongueLife, (it, p) =>
                {
                    float t = it.age;
                    float grow = Ease.OutExpo(t / u.tongueIn);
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

        /// <summary>The coal-orange shockwave: a thick ring (the thick texture, so it reads as a wave, not a line) that races out, darkens from orange to
        /// its end colour and fades. Alpha blend, so it stays orange over the bright plate. At 460 x 0.6 it reaches 276
        /// canvas pixels above and below the boss centre: inside the boss panel, clear of the name and HP bar.</summary>
        public static void Shockwave(Vector2 at, NukeTuning u)
        {
            if (S == null) return;
            var col = u.shockColour;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Ring), at, Vector2.one * u.shockFrom * 2, Fx.Hdr(col, 1), FxMat.Alpha(u.shockIntensity), u.shockLife, (it, p) =>
            {
                float r = Mathf.Lerp(u.shockFrom, u.shockTo, Ease.OutCubic(p));
                it.rt.sizeDelta = new Vector2(r * 2, r * 2 * u.shockAspect);
                it.img.color = Fx.Hdr(Color.Lerp(col, u.shockEndColour, p), 1 - Ease.InQuad(p));
            });
        }

        /// <summary>
        /// Burning shards: jagged 1.6:1 chunks thrown up and out from the boss that spin, arc down and cool from gold
        /// through heat to dark coal. Each has a glowing edge (the same shape drawn a few pixels bigger behind it,
        /// additive) that fades out over the last moments of its life, and a soft halo that dies as it cools.
        /// </summary>
        public static void Shards(Vector2 at, NukeTuning u)
        {
            if (S == null) return;
            int n = Scaled(u.shardCount);
            var shape = JaggedShard();
            for (int i = 0; i < n; i++)
            {
                // all thrown up and out, so they arc back down near the boss or leave by the sides instead of raining on the board
                float ang = Fx.Rand(u.shardAngleMin, u.shardAngleMax);
                float spd = Fx.Rand(u.shardSpeedMin, u.shardSpeedMax);
                var v = Dir(ang) * spd;
                var p0 = at + Dir(ang) * Fx.Rand(0, u.shardSpawn);
                float h = Fx.Rand(u.shardSizeMin, u.shardSizeMax), life = Fx.Rand(u.shardLifeMin, u.shardLifeMax);
                var body = new Vector2(h * u.shardAspect, h);
                var rimSize = body + Vector2.one * u.shardRim * 2;
                float rot0 = Fx.Rand(0, 360), spin = Fx.Rand(-u.shardSpin, u.shardSpin);
                Color hot = u.fireCoreColour, mid = u.heat, cold = u.coalColour, rim = u.shardRimColour; float g = u.shardGravity;
                float rimFrom = Mathf.Max(0, life - u.shardRimFade);
                // the root is the edge glow (drawn first, so behind); the body and the halo are its children, over it
                var it0 = S.Sprite(FxLayer.Impact, shape, p0, rimSize, Fx.Hdr(rim, 1), FxMat.Add(u.shardRimIntensity), life, null);
                var bgo = new GameObject("body", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var brt = (RectTransform)bgo.transform; brt.SetParent(it0.rt, false); brt.sizeDelta = body;
                var bim = bgo.GetComponent<Image>(); bim.sprite = shape; bim.material = FxMat.Alpha(u.shardIntensity); bim.raycastTarget = false; bim.color = Fx.Hdr(hot, 1);
                var halo = new GameObject("halo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var hrt = (RectTransform)halo.transform; hrt.SetParent(it0.rt, false); hrt.sizeDelta = Vector2.one * h * u.shardHaloSize;
                var him = halo.GetComponent<Image>(); him.sprite = FxTex.Get(FxShape.Glow); him.material = FxMat.Add(u.shardHaloIntensity); him.raycastTarget = false; him.color = Fx.Hdr(mid, 0);
                it0.tick = (it, p) =>
                {
                    float t = it.age;
                    it.rt.anchoredPosition = p0 + v * t + new Vector2(0, -0.5f * g * t * t);
                    it.rt.localRotation = Quaternion.Euler(0, 0, rot0 + spin * t);
                    float a = 1 - Ease.InQuad(Mathf.Clamp01((p - 0.7f) / 0.3f));
                    bim.color = Fx.Hdr(Cool(hot, mid, cold, p, 0.15f, 0.65f), a);
                    it.img.color = Fx.Hdr(rim, 1 - Ease.InQuad(Mathf.Clamp01((t - rimFrom) / Mathf.Max(0.01f, life - rimFrom))));
                    him.color = Fx.Hdr(Color.Lerp(hot, mid, p * 2), (1 - Ease.OutQuad(Mathf.Clamp01(p / 0.6f))) * 0.9f);
                };
            }
        }

        static Sprite jagged;

        /// <summary>
        /// A jagged 1.6:1 chunk (a broken quad with notched sides), rasterised once with 4 x 4 supersampling. The shape
        /// fills its rect to within a texel or two, so drawing it a few pixels bigger gives an even edge band.
        /// </summary>
        static Sprite JaggedShard()
        {
            if (jagged != null) return jagged;
            const int w = 96, h = 60;
            // outline in 0..1 across the rect, going round: notches on every side so it never reads as a triangle
            var pts = new[]
            {
                new Vector2(0.02f, 0.34f), new Vector2(0.16f, 0.06f), new Vector2(0.40f, 0.16f), new Vector2(0.56f, 0.02f),
                new Vector2(0.80f, 0.12f), new Vector2(0.98f, 0.40f), new Vector2(0.88f, 0.60f), new Vector2(0.97f, 0.86f),
                new Vector2(0.70f, 0.97f), new Vector2(0.50f, 0.84f), new Vector2(0.27f, 0.98f), new Vector2(0.07f, 0.80f),
                new Vector2(0.15f, 0.56f),
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < 4; sy++)
                        for (int sx = 0; sx < 4; sx++)
                            if (InPoly(new Vector2((x + (sx + 0.5f) / 4) / w, (y + (sy + 0.5f) / 4) / h), pts)) hit++;
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(hit * 255 / 16));
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { name = "nuke_shard", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px); tex.Apply(false, true);
            jagged = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
            jagged.name = "nuke_shard";
            return jagged;
        }

        /// <summary>Even-odd point in polygon.</summary>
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

        /// <summary>Embers kicked up all round the boss that hang, fall and cool from amber to a dying red.</summary>
        public static void FallingEmbers(Vector2 at, NukeTuning u)
        {
            if (S == null) return;
            int n = Scaled(u.fallCount);
            for (int i = 0; i < n; i++)
            {
                var p0 = at + Random.insideUnitCircle * u.fallRadius;
                var v = new Vector2(Fx.Rand(-u.fallSide, u.fallSide), Fx.Rand(u.fallUpMin, u.fallUpMax));
                Mote(p0, v, u.fallGravity, Fx.Rand(u.fallSizeMin, u.fallSizeMax), Fx.Rand(u.fallLifeMin, u.fallLifeMax), u.emberHot, u.heat, u.coolColour, u.fallIntensity);
            }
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
