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
            var sleeve = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), from, Vector2.zero, Fx.Hdr(u.heat, 0), FxMat.Add(u.sleeveIntensity), u.boltLife, null, 0, true);
            sleeve.rt.pivot = new Vector2(0, 0.5f);
            sleeve.rt.SetAsFirstSibling();   // under the white bolt
            Vector2 last = from;
            int per = Scaled(u.trailEmbersPerFrame);
            Color hot = u.whiteHot, mid = u.heat, cold = u.coolColour;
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
                it.img.color = Fx.Hdr(u.heat, 0.95f);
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

        /// <summary>One glowing ember on the effect clock: thrown with <paramref name="v"/>, pulled down by gravity, white to heat to a dying red, then out.</summary>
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
        /// swells a little and fades. Turned so the blast in the painting runs along the bolt's line. Null with no plate.
        /// </summary>
        public static FxItem PlateSlam(Sprite plate, Vector2 at, Vector2 boltDir, NukeTuning u)
        {
            if (S == null || plate == null) return null;
            float aspect = plate.rect.height > 0 ? plate.rect.width / plate.rect.height : 2f / 3f;
            var size = new Vector2(u.plateHeight * aspect, u.plateHeight);
            float rot = Deg(boltDir) - u.plateArtAngle;
            var it0 = S.Sprite(FxLayer.Impact, plate, at + u.plateOffset, size * u.plateFrom, Color.white, FxMat.Alpha(u.plateIntensity), u.plateLife, (it, p) =>
            {
                float t = it.age;
                float k = t < u.plateIn ? Mathf.Lerp(u.plateFrom, 1, Ease.OutCubic(t / u.plateIn)) : 1 + u.plateGrow * Ease.OutQuad((t - u.plateIn) / Mathf.Max(0.01f, u.plateLife - u.plateIn));
                it.rt.sizeDelta = size * k;
                float a = 1 - Ease.InQuad(Mathf.Clamp01((t - u.plateHold) / Mathf.Max(0.01f, u.plateLife - u.plateHold)));
                it.img.color = new Color(1, 1, 1, a);
            });
            it0.rt.localRotation = Quaternion.Euler(0, 0, rot);
            it0.img.preserveAspect = false;
            return it0;
        }

        /// <summary>A white-hot core over an orange fire body: solid discs that pop and shrink, the bold centre of the burst.</summary>
        public static void Fireball(Vector2 at, NukeTuning u)
        {
            if (S == null) return;
            var heat = u.heat; var white = u.whiteHot;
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
        /// punches through), a few short ones all round. They shoot out fast, then thin and fade from white to heat.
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
                float w = Fx.Rand(u.tongueWidthMin, u.tongueWidthMax) * (inCone ? 1 : 0.7f);
                float delay = inCone ? 0 : 0.02f;
                var white = u.whiteHot; var heat = u.heat;
                var it0 = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), at + Dir(ang) * 30, new Vector2(1, w), Fx.Hdr(white, 1), FxMat.Add(u.tongueIntensity), u.tongueLife, (it, p) =>
                {
                    float t = it.age;
                    float grow = Ease.OutExpo(t / u.tongueIn);
                    float thin = 1 - 0.7f * Ease.InQuad(p);
                    it.rt.sizeDelta = new Vector2(len * (0.15f + 0.85f * grow) * (1 + 0.15f * p), w * thin);
                    it.img.color = Fx.Hdr(Color.Lerp(white, heat, Ease.OutQuad(p * 1.6f)), 1 - Ease.InQuad(p));
                }, delay);
                it0.rt.pivot = new Vector2(0, 0.5f);   // the fat root on the boss, the point outward
                it0.rt.localRotation = Quaternion.Euler(0, 0, ang);
            }
        }

        /// <summary>The coal-orange shockwave: a thick ring (the thick texture, so it reads as a wave, not a line) that races out and fades.</summary>
        public static void Shockwave(Vector2 at, NukeTuning u)
        {
            if (S == null) return;
            var col = u.shockColour;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Ring), at, Vector2.one * u.shockFrom * 2, Fx.Hdr(col, 1), FxMat.Add(u.shockIntensity), u.shockLife, (it, p) =>
            {
                float r = Mathf.Lerp(u.shockFrom, u.shockTo, Ease.OutCubic(p));
                it.rt.sizeDelta = new Vector2(r * 2, r * 2 * u.shockAspect);
                it.img.color = Fx.Hdr(Color.Lerp(u.whiteHot, col, Mathf.Clamp01(p * 4)), 1 - Ease.InQuad(p));
            });
        }

        /// <summary>
        /// Burning shards: chips thrown up and out from the boss that spin, arc down and cool from white through heat to
        /// dark coal, with an additive glow on each that dies as it cools.
        /// </summary>
        public static void Shards(Vector2 at, NukeTuning u)
        {
            if (S == null) return;
            int n = Scaled(u.shardCount);
            for (int i = 0; i < n; i++)
            {
                // all thrown up and out, so they arc back down near the boss or leave by the sides instead of raining on the board
                float ang = Fx.Rand(u.shardAngleMin, u.shardAngleMax);
                float spd = Fx.Rand(u.shardSpeedMin, u.shardSpeedMax);
                var v = Dir(ang) * spd;
                var p0 = at + Dir(ang) * Fx.Rand(0, u.shardSpawn);
                float size = Fx.Rand(u.shardSizeMin, u.shardSizeMax), life = Fx.Rand(u.shardLifeMin, u.shardLifeMax);
                float rot0 = Fx.Rand(0, 360), spin = Fx.Rand(-u.shardSpin, u.shardSpin);
                Color hot = u.whiteHot, mid = u.heat, cold = u.coalColour; float g = u.shardGravity;
                var it0 = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Shard), p0, Vector2.one * size, Fx.Hdr(hot, 1), FxMat.Alpha(u.shardIntensity), life, null);
                var halo = new GameObject("halo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var hrt = (RectTransform)halo.transform; hrt.SetParent(it0.rt, false); hrt.sizeDelta = Vector2.one * size * u.shardHaloSize;
                var him = halo.GetComponent<Image>(); him.sprite = FxTex.Get(FxShape.Glow); him.material = FxMat.Add(u.shardHaloIntensity); him.raycastTarget = false; him.color = Fx.Hdr(mid, 0);
                it0.tick = (it, p) =>
                {
                    float t = it.age;
                    it.rt.anchoredPosition = p0 + v * t + new Vector2(0, -0.5f * g * t * t);
                    it.rt.localRotation = Quaternion.Euler(0, 0, rot0 + spin * t);
                    float a = 1 - Ease.InQuad(Mathf.Clamp01((p - 0.7f) / 0.3f));
                    it.img.color = Fx.Hdr(Cool(hot, mid, cold, p, 0.15f, 0.65f), a);
                    him.color = Fx.Hdr(Color.Lerp(hot, mid, p * 2), (1 - Ease.OutQuad(Mathf.Clamp01(p / 0.6f))) * 0.9f);
                };
            }
        }

        /// <summary>Embers kicked up all round the boss that hang, fall and cool to a dying red.</summary>
        public static void FallingEmbers(Vector2 at, NukeTuning u)
        {
            if (S == null) return;
            int n = Scaled(u.fallCount);
            for (int i = 0; i < n; i++)
            {
                var p0 = at + Random.insideUnitCircle * u.fallRadius;
                var v = new Vector2(Fx.Rand(-u.fallSide, u.fallSide), Fx.Rand(u.fallUpMin, u.fallUpMax));
                Mote(p0, v, u.fallGravity, Fx.Rand(u.fallSizeMin, u.fallSizeMax), Fx.Rand(u.fallLifeMin, u.fallLifeMax), u.whiteHot, u.heat, u.coolColour, u.fallIntensity);
            }
        }

        /// <summary>
        /// The boss lit orange: additive flat-colour copies of the boss parts that follow its pose (the hit dip included)
        /// and fade out. The copies are kept in step with their source every frame.
        /// </summary>
        public static void BossLit(RectTransform[] targets, NukeTuning u)
        {
            if (S == null || targets == null) return;
            var pairs = new List<(RectTransform src, RectTransform dst, Image img)>();
            var g = S.Group(FxLayer.Impact, Vector2.zero, u.litLife);
            g.rt.SetAsFirstSibling();   // under the plate and the fire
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
            g.tick = (it, p) => Sync(peak * (1 - Ease.OutQuad(p)));
        }
    }
}
