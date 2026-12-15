using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Dawn Kestrel's Glare payoff (part 10), drawn in code so it reads with no painted art. After the cut-in band a
    /// brass mirror shield rises over her card and flashes; one hard sun-gold beam (amber body, pale gold core, sparkles
    /// running up it) snaps from the shield into the boss's eyes, where a turning ray burst grows until the hit. At the
    /// hit the burst flares and shrinks away, gold rays and glints fly off the eyes, and a ring of small suns starts
    /// circling the boss's head: one sun per move the boss lost. The suns stay for as long as those moves last in the
    /// fight (one drops off each time a gained move is spent), so the dazed state reads after the cutscene too. A
    /// "+N MOVES" chip pops beside the number, waits for the next-attack line to come back after the cutscene, flies
    /// into its end, and the line gets gold glints at both ends and a gold underline that pulse a few times.
    /// Colours are sun gold #FFC23A, amber #FF9F1C and pale gold #FFEDB3, alpha blended for every body; the only additive
    /// pieces are small highlights at a brightness near 1, so nothing clips to white or lemon.
    /// Private helpers here (a soft strip mesh, three rasterised sprites, the eye finder, the boss line finder) because
    /// the kit has no strip, no sun shape and no hook to the HUD line.
    /// </summary>
    static class StunSig
    {
        static FxStage S => FxStage.I;

        /// <summary>Angle of d in degrees; 0 for a zero-length or non-finite d, so nothing turns to NaN.</summary>
        static float Deg(Vector2 d) => Ok(d) && d.sqrMagnitude > 1e-6f ? Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg : 0;
        /// <summary>True for a finite point inside any sane play px range. A NaN or infinite size or position on a UI
        /// graphic makes Unity assert "Invalid AABB" every frame, so every computed point is checked before use.</summary>
        static bool Ok(Vector2 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && Mathf.Abs(v.x) < 1e5f && Mathf.Abs(v.y) < 1e5f;
        static bool Ok(float f) => float.IsFinite(f) && Mathf.Abs(f) < 1e5f;
        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
        static int Scaled(int n) => n <= 0 ? 0 : S != null && S.feel != null ? Mathf.Max(1, Mathf.RoundToInt(n * S.feel.particleScale)) : n;

        // ------------------------------------------------------------------ where things are

        /// <summary>
        /// The boss's eyes in play px, following the pose: the mean of its eye parts (Colossus "Knot", Rime and Veil
        /// "EyeL" and "EyeR"), or the boss centre plus eyeOffset for a boss with none. The parts are looked up once.
        /// </summary>
        public sealed class EyeFinder
        {
            readonly HeroesFx fx; readonly BossView view; readonly List<RectTransform> eyes = new List<RectTransform>();
            readonly Vector2 offset;

            public EyeFinder(HeroesFx fx, StunTuning u)
            {
                this.fx = fx; offset = u.eyeOffset;
                view = fx != null && fx.Boss != null ? fx.Boss.View : null;
                if (view == null || view.root == null) return;
                foreach (var t in view.root.GetComponentsInChildren<RectTransform>(false))
                    if (t.name == "Knot" || t.name == "EyeL" || t.name == "EyeR") eyes.Add(t);
            }

            public Vector2 At
            {
                get
                {
                    var fallback = (fx != null ? fx.BossCentre : HeroesFx.BossHome) + offset;
                    if (!Ok(fallback)) fallback = HeroesFx.BossHome + offset;
                    if (S == null || eyes.Count == 0) return fallback;
                    var layer = S.Layer(FxLayer.Impact);
                    if (layer == null) return fallback;
                    Vector2 sum = Vector2.zero; int n = 0;
                    foreach (var e in eyes)
                        if (e != null && e.gameObject.activeInHierarchy)
                        {
                            Vector2 p = layer.InverseTransformPoint(e.position);
                            if (Ok(p)) { sum += p; n++; }   // a part with a zero scale gives no point
                        }
                    return n > 0 ? sum / n : fallback;
                }
            }
        }

        /// <summary>The shield's spot over her card: shieldOffset above the card top.</summary>
        public static Vector2 ShieldAt(CineShot s, StunTuning u) => s.CardTop + u.shieldOffset;

        // ------------------------------------------------------------------ release: shield, beam, glare

        /// <summary>
        /// The brass mirror shield over her card, tilted toward the boss (narrow across the beam line), on the timeline:
        /// it rises and pops in from 0.56 to 0.62, flashes gold when the beam fires (0.62) and again at the hit, and fades
        /// shieldFadeFrom after the hit. A soft gold glow sits behind it so it reads over the board. Owned by the shot.
        /// </summary>
        public static FxItem Shield(CineShot s, EyeFinder eyes, StunTuning u)
        {
            if (S == null) return null;
            var at = ShieldAt(s, u);
            var g = S.Group(FxLayer.Impact, at, 9f, null, 0, true);
            // behind everything: a slowly turning gold ray burst, so the coin reads as a sun mirror
            var rays = Child(g.rt, BurstSprite(), Vector2.one * u.shieldBurstSize, Fx.Hdr(u.sunGold, 0), FxMat.Alpha());
            var glow = Child(g.rt, FxTex.Get(FxShape.Glow), Vector2.one * u.shieldSize * 1.7f, Fx.Hdr(u.sunGold, 0), FxMat.Alpha());
            var body = Child(g.rt, MirrorSprite(u), Vector2.one * u.shieldSize, new Color(1, 1, 1, 0), FxMat.Alpha());
            var flash = Child(g.rt, FxTex.Get(FxShape.Star), Vector2.one * u.shieldFlashSize, Fx.Hdr(u.sunCream, 0), FxMat.Add(u.glintIntensity));
            flash.rectTransform.anchoredPosition = new Vector2(-u.shieldSize * 0.16f, u.shieldSize * 0.16f);   // the lit upper left of the face
            g.tick = (it, p) =>
            {
                float pop = Ease.OutBack(s.Win(0.56f, 0.62f), 2f);
                float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, u.shieldFadeFrom, u.shieldFadeFrom + u.shieldFadeTime) : 1;
                float a = Mathf.Clamp01(s.Win(0.56f, 0.6f)) * fade;
                it.rt.anchoredPosition = at + new Vector2(0, -40 * (1 - Ease.OutCubic(s.Win(0.56f, 0.62f))));
                var d = eyes.At - at;
                body.rectTransform.localRotation = Quaternion.Euler(0, 0, Deg(d));   // Deg gives 0 for a zero d
                body.rectTransform.sizeDelta = new Vector2(u.shieldSquash, 1) * u.shieldSize * pop;
                body.color = new Color(1, 1, 1, a);
                glow.color = Fx.Hdr(u.sunGold, 0.5f * a);
                rays.rectTransform.localRotation = Quaternion.Euler(0, 0, s.t * u.shieldBurstSpin);
                rays.color = Fx.Hdr(u.sunGold, 0.5f * a * Mathf.Clamp01(s.Win(u.shieldBurstFrom, u.shieldBurstFrom + 0.04f)));
                // two flashes: the beam leaving (0.62) and the hit (0.9)
                float f = Mathf.Max(Ease.Bump(s.Win(0.6f, 0.74f), 0.2f), s.impacted ? Ease.Bump(Ease.Win(s.SinceImpact, 0, 0.2f), 0.2f) : 0);
                flash.rectTransform.sizeDelta = Vector2.one * u.shieldFlashSize * (0.5f + 0.5f * f);
                flash.rectTransform.localRotation = Quaternion.Euler(0, 0, 15 + 30 * f);
                flash.color = Fx.Hdr(u.sunCream, f * fade);
            };
            return g;
        }

        /// <summary>
        /// The beam from the shield to the eyes, on the timeline: snaps out over 0.62 to 0.66 (ease out), holds and widens
        /// by beamGrow up to the hit, and is gone 0.12 after it. A gold to amber body with soft sides, a narrow pale gold
        /// core and a few small sparkles that run up it toward the boss. It follows the boss's reel. Owned by the shot.
        /// </summary>
        public static FxItem Beam(CineShot s, EyeFinder eyes, StunTuning u)
        {
            if (S == null) return null;
            var from = ShieldAt(s, u);
            var g = S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true);
            Anchor(g.rt);
            var halo = NewStrip(g.rt, FxMat.Add(1f), 3, false, 40f);   // soft gold volume under the body
            var body = NewStrip(g.rt, FxMat.Alpha(), 3, false, u.beamEdgeSoft);
            var core = NewStrip(g.rt, FxMat.Alpha(), 3, false, u.beamCoreWidth * 0.35f);
            int n = Mathf.Max(0, u.beamGlints);
            var glints = new Image[n];
            for (int i = 0; i < n; i++) glints[i] = Part(g.rt, FxTex.Get(FxShape.Star), from, Vector2.one * u.beamGlintSize, Fx.Hdr(u.sunCream, 0), FxMat.Add(u.glintIntensity));
            float t0 = s.t;
            g.tick = (it, p) =>
            {
                var to = eyes.At;
                float reach = Ease.OutExpo(s.Win(0.62f, 0.66f));
                float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, 0.02f, 0.12f) : 1;
                float grow = u.beamHitGrow * s.Win(0.66f, 0.9f);
                var end = Vector2.Lerp(from, to, reach);
                var mid = Vector2.Lerp(from, end, 0.12f);
                // halo: the same points and life as the body, wide and faint (additive at 0.25, so it stays under 1)
                Lay(halo, 0, from, u.beamHaloWidth * 0.6f, Fx.Hdr(u.sunGold, 0.6f));
                Lay(halo, 1, mid, u.beamHaloWidth, Fx.Hdr(u.sunGold, 1));
                Lay(halo, 2, end, u.beamHaloWidth, Fx.Hdr(u.sunGold, 1));
                halo.count = 3; halo.color = new Color(1, 1, 1, u.beamHaloAlpha * fade); halo.SetVerticesDirty();
                // body: sun gold (#FFC23A) edges, alpha blended; 52 px at the shield to 56 at the eyes, plus 4 by the hit,
                // with an 8 px soft edge inside each side, so it reads 44 to 52 px wide and is never over 60. A soft start
                // on the shield, full width from 12% on.
                Lay(body, 0, from, u.beamStartWidth * 0.9f + grow, Fx.Hdr(u.sunGold, 0.55f));
                Lay(body, 1, mid, u.beamStartWidth + grow, Fx.Hdr(u.sunGold, 1));
                Lay(body, 2, end, u.beamEndWidth + grow, Fx.Hdr(Color.Lerp(u.sunGold, u.sunAmber, 0.25f), 1));
                body.count = 3; body.color = new Color(1, 1, 1, u.beamBodyAlpha * fade); body.SetVerticesDirty();
                // core: pale gold #FFF3C0, 16 to about 21 px, about a third of the body, so the gold edges show either side
                float flick = 0.85f + 0.15f * Mathf.PerlinNoise(s.t * 30f, 0.5f);
                float cw = (u.beamCoreWidth + grow * 0.3f) * flick;
                Lay(core, 0, from, cw * 0.7f, Fx.Hdr(u.beamCoreColour, 0.6f));
                Lay(core, 1, mid, cw, Fx.Hdr(u.beamCoreColour, 1));
                Lay(core, 2, end, cw * 1.2f, Fx.Hdr(u.beamCoreColour, 1));
                core.count = 3; core.color = new Color(1, 1, 1, u.coreAlpha * fade); core.SetVerticesDirty();
                if (!Ok(end)) return;
                // sparkles evenly spaced along the beam, running toward the boss
                for (int i = 0; i < n; i++)
                {
                    float q = Mathf.Repeat((s.t - t0) * u.beamGlintSpeed + (float)i / n, 1f);
                    var im = glints[i];
                    im.rectTransform.anchoredPosition = Vector2.Lerp(from, end, q);
                    im.rectTransform.localRotation = Quaternion.Euler(0, 0, 45 * q);
                    float a = Mathf.Sin(q * Mathf.PI) * reach * fade;
                    im.color = Fx.Hdr(u.sunCream, a);
                }
            };
            return g;
        }

        /// <summary>
        /// The glare on the eyes: a turning gold ray burst over a soft gold glow with a small pale centre. It grows from
        /// glareBase while the beam holds (0.66 to 0.9), flares to glareFlare of its size on the hit and shrinks away over
        /// glareShrink seconds, so it is gone before the number has risen into it. Owned by the shot.
        /// </summary>
        public static FxItem Glare(CineShot s, EyeFinder eyes, StunTuning u)
        {
            if (S == null) return null;
            var g = S.Group(FxLayer.Impact, eyes.At, 9f, null, 0, true);
            var glow = Child(g.rt, FxTex.Get(FxShape.Glow), Vector2.one, Fx.Hdr(u.sunGold, 0), FxMat.Alpha());
            var burst = Child(g.rt, BurstSprite(), Vector2.one, Fx.Hdr(u.sunGold, 0), FxMat.Alpha());
            var core = Child(g.rt, FxTex.Get(FxShape.Star), Vector2.one, Fx.Hdr(u.sunCream, 0), FxMat.Add(u.glintIntensity));
            g.tick = (it, p) =>
            {
                var at = eyes.At;
                if (!Ok(at)) return;
                it.rt.anchoredPosition = at;
                float k = Ease.OutCubic(s.Win(0.65f, 0.9f));
                float size = u.glareBase + u.glareGain * k;
                float a = Mathf.Clamp01(s.Win(0.64f, 0.68f));
                if (s.impacted)
                {
                    float since = s.SinceImpact;
                    float flare = 1 + (u.glareFlare - 1) * Ease.Bump(Ease.Win(since, 0, 0.12f), 0.3f);
                    float shrink = 1 - Ease.InQuad(Ease.Win(since, 0.05f, u.glareShrink));
                    size *= flare * shrink; a *= shrink;
                }
                // keep the burst under the boss name bar
                size = Mathf.Min(size, Mathf.Max(60, (u.roomTop - at.y) * 2));
                burst.rectTransform.sizeDelta = Vector2.one * size;
                burst.rectTransform.localRotation = Quaternion.Euler(0, 0, s.t * u.glareSpin);
                burst.color = Fx.Hdr(Color.Lerp(u.sunGold, u.sunCream, 0.25f * k), u.glareAlpha * a);
                glow.rectTransform.sizeDelta = Vector2.one * size * u.glareGlowScale;
                glow.color = Fx.Hdr(u.sunGold, u.glareGlowAlpha * a);
                core.rectTransform.sizeDelta = Vector2.one * size * u.glareCoreShare;
                core.rectTransform.localRotation = Quaternion.Euler(0, 0, -s.t * u.glareSpin * 1.5f);
                core.color = Fx.Hdr(u.sunCream, a);
            };
            return g;
        }

        // ------------------------------------------------------------------ hit

        /// <summary>
        /// Gold sun rays thrown off the eyes: tapered strokes (fat root, sharp tip) in sun gold cooling to amber, alpha
        /// blended, each cut short so its tip stays between roomBottom and roomTop. Effect clock, not owned.
        /// </summary>
        public static void SunRays(Vector2 at, StunTuning u)
        {
            if (S == null || !Ok(at)) return;
            int n = Scaled(u.sunRayCount);
            for (int i = 0; i < n; i++)
            {
                float ang = i * 360f / n + Fx.Rand(-8, 8);
                var d = Dir(ang);
                float room = d.y > 0.01f ? (u.roomTop - at.y) / d.y : d.y < -0.01f ? (at.y - u.roomBottom) / -d.y : 999;
                float len = Mathf.Min(Fx.Rand(u.rayLenMin, u.rayLenMax) * (i % 2 == 0 ? 1 : 0.65f), room - 30);
                if (len < 50) continue;
                float w = Fx.Rand(u.rayWidthMin, u.rayWidthMax);
                Color hot = u.sunGold, end = u.sunAmber;
                var it0 = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Wedge), at + d * 30, new Vector2(1, w), Fx.Hdr(hot, 1), FxMat.Alpha(), u.rayLife, (it, p) =>
                {
                    float grow = Ease.OutExpo(Mathf.Clamp01(it.age / 0.08f));
                    it.rt.sizeDelta = new Vector2(len * (0.2f + 0.8f * grow), w * (1 - 0.6f * Ease.InQuad(p)));
                    it.img.color = Fx.Hdr(Color.Lerp(hot, end, p), 0.95f * (1 - Ease.InQuad(p)));
                });
                it0.rt.pivot = new Vector2(0, 0.5f);
                it0.rt.localRotation = Quaternion.Euler(0, 0, ang);
            }
        }

        /// <summary>
        /// A soft gold wash over the boss head at the hit: alpha blended (it cannot clip to white), up to washAlpha in
        /// washIn seconds, held washHold, then out over washOut. Follows the eyes. Effect clock, not owned.
        /// </summary>
        public static void Wash(EyeFinder eyes, StunTuning u)
        {
            if (S == null || eyes == null) return;
            var at = eyes.At;
            if (!Ok(at)) return;
            float tin = Mathf.Max(0.01f, u.washIn), hold = Mathf.Max(0, u.washHold), tout = Mathf.Max(0.01f, u.washOut);
            float life = tin + hold + tout;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, Vector2.one * u.washSize, Fx.Hdr(u.sunGold, 0), FxMat.Alpha(), life, (it, p) =>
            {
                var e = eyes.At;
                if (Ok(e)) it.rt.anchoredPosition = e;
                float a = it.age < tin ? it.age / tin : it.age < tin + hold ? 1 : 1 - Mathf.Clamp01((it.age - tin - hold) / tout);
                it.img.color = Fx.Hdr(u.sunGold, u.washAlpha * a);
            });
        }

        /// <summary>
        /// A soft dark disc under the big damage number for its first moments, so it reads over the gold glare. Put last
        /// among its siblings every frame (the number itself is on the Numbers layer above). Real time, like the number.
        /// </summary>
        public static void NumberBacking(Vector2 boss, StunTuning u)
        {
            if (S == null) return;
            var pos = boss + Tuning<DamageNumbersTuning>.I.bigNumber.offset + u.numberBackingOffset;
            Color col = u.numberBacking; float peak = u.numberBackingAlpha, life = u.numberBackingLife, fade = Mathf.Max(0.01f, u.numberBackingFade);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), pos, u.numberBackingSize, Fx.Hdr(col, peak), FxMat.Alpha(), life, (it, p) =>
            {
                it.rt.SetAsLastSibling();
                it.img.color = Fx.Hdr(col, peak * (1 - Mathf.Clamp01((it.age - (life - fade)) / fade)));
            }, 0, true);
        }

        // ------------------------------------------------------------------ result: dazed suns

        /// <summary>The live dazed orbit, so a second Glare while one is up adds to it rather than stacking two.</summary>
        static FxItem orbit; static BossState orbitBoss; static int orbitBase, orbitN;

        /// <summary>
        /// The dazed ring: small suns (one per move gained, at most maxSuns) circle the boss's head on a flat ellipse with
        /// a faint gold trail, with a few sparkles between them; the near side is bigger and brighter. In a fight it stays
        /// while the boss timer is above where it was before the Glare: each spent move drops one sun (it falls, turns and
        /// fades), and when the last is gone the ring fades. It also ends when the boss attacks (its N moves on), the fight
        /// ends or the game is rebuilt. In a Lab preview, where no move is gained, it shows for previewLife seconds.
        /// Effect clock, so the pause freezes it; not owned by the shot.
        /// </summary>
        public static void DazeOrbit(CineShot s, EyeFinder eyes, int pow, StunTuning u)
        {
            if (S == null) return;
            var fx = s.fx; var game = fx != null ? fx.G : null; var boss = game != null ? game.boss : null;
            bool live = !s.preview && boss != null;
            if (live && orbit != null && orbit.Alive && orbitBoss == boss && orbitN == boss.N)
                Object.Destroy(orbit.go);   // keep the older base, so the earlier Glare's moves still count
            else if (live) { orbitBase = boss.Timer - pow; orbitBoss = boss; orbitN = boss.N; }
            int baseTimer = orbitBase, n0 = orbitN;
            int suns = live ? Mathf.Clamp(boss.Timer - baseTimer, 1, Mathf.Max(1, u.maxSuns)) : Mathf.Clamp(pow, 1, Mathf.Max(1, u.maxSuns));
            int tw = Mathf.Max(0, u.twinkles);

            var g = S.Group(FxLayer.Impact, Vector2.zero, 600f, null, u.dazeDelay);
            Anchor(g.rt);
            const int ringPts = 48;
            var trail = NewStrip(g.rt, FxMat.Alpha(), ringPts, true, u.trailWidth * 0.4f);
            var sunSp = SunSprite(u);
            var sunImg = new Image[suns]; var dropAt = new float[suns];
            for (int i = 0; i < suns; i++) { sunImg[i] = Part(g.rt, sunSp, Vector2.zero, Vector2.one * u.dazeSunSize, new Color(1, 1, 1, 0), FxMat.Alpha()); dropAt[i] = -1; }
            var twImg = new Image[tw];
            for (int i = 0; i < tw; i++) twImg[i] = Part(g.rt, FxTex.Get(FxShape.Star), Vector2.zero, Vector2.one * u.twinkleSize, Fx.Hdr(u.sunCream, 0), FxMat.Add(u.glintIntensity));
            var dropFrom = new Vector2[suns];
            float endAt = -1;
            if (live) orbit = g;

            g.tick = (it, p) =>
            {
                float age = it.age;
                // how many suns the fight still owes; -1 when the orbit should go
                int keep;
                if (live)
                {
                    var gg = fx != null ? fx.G : null;
                    bool same = fx != null && gg == game && gg.boss == boss && boss.N == n0 && !gg.over;
                    keep = same ? Mathf.Clamp(boss.Timer - baseTimer, 0, suns) : 0;
                }
                else keep = age < u.previewLife ? suns : 0;
                // drop the suns past the count, last one first
                for (int i = suns - 1; i >= keep; i--)
                    if (dropAt[i] < 0) dropAt[i] = age;
                bool anyUp = false;
                for (int i = 0; i < suns; i++) if (dropAt[i] < 0 || age - dropAt[i] < u.dropTime) anyUp = true;
                if (!anyUp && endAt < 0) { endAt = age; it.life = age + u.orbitFade; }
                float ringFade = endAt < 0 ? 1 : 1 - Ease.Win(age, endAt, endAt + u.orbitFade);
                float open = Ease.OutBack(Ease.Win(age, 0, u.dazeOpen), 1.6f);

                var e = eyes.At;
                var c = e + new Vector2(0, u.orbitLift);
                c.y = Mathf.Min(c.y, u.orbitTopMax - u.dazeRadiusY - u.dazeSunSize * (1 + u.sunFrontGrow) * 0.5f);
                float rx = u.dazeRadiusX * open, ry = u.dazeRadiusY * open;
                for (int i = 0; i < ringPts; i++)
                {
                    float a = i * 2 * Mathf.PI / ringPts;
                    trail.pos[i] = c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                    trail.wid[i] = u.trailWidth;
                    // brighter on the near (lower) half
                    trail.col[i] = Fx.Hdr(u.sunGold, 0.55f - 0.45f * Mathf.Sin(a));
                }
                trail.count = ringPts; trail.color = new Color(1, 1, 1, u.trailAlpha * Mathf.Clamp01(open) * ringFade); trail.SetVerticesDirty();

                float spin = age * u.orbitSpeed;
                for (int i = 0; i < suns; i++)
                {
                    var im = sunImg[i]; var rt = im.rectTransform;
                    float ang = spin + i * 360f / suns;
                    float front = -Mathf.Sin(ang * Mathf.Deg2Rad);   // 1 on the near (lower) side
                    var pos = c + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad) * rx, Mathf.Sin(ang * Mathf.Deg2Rad) * ry);
                    float size = u.dazeSunSize * (1 + u.sunFrontGrow * front) * Mathf.Clamp01(open);
                    float alpha = (0.8f + 0.2f * front) * Mathf.Clamp01(open * 2);
                    float rot = age * u.sunSpin;
                    if (dropAt[i] >= 0)
                    {
                        float q = Mathf.Clamp01((age - dropAt[i]) / Mathf.Max(0.01f, u.dropTime));
                        if (q <= 0.001f) dropFrom[i] = pos;
                        pos = dropFrom[i] + new Vector2(0, -u.dropFall * Ease.InQuad(q));
                        rot += 360 * q;
                        size *= 1 - 0.4f * q;
                        alpha *= 1 - Ease.InQuad(q);
                    }
                    rt.anchoredPosition = pos;
                    rt.sizeDelta = Vector2.one * size;
                    rt.localRotation = Quaternion.Euler(0, 0, rot);
                    im.color = new Color(1, 1, 1, alpha * ringFade);
                }
                // sparkles between the suns, twinkling
                for (int i = 0; i < tw; i++)
                {
                    float ang = spin + (i + 0.5f) * 360f / Mathf.Max(1, tw) + 20;
                    var pos = c + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad) * rx, Mathf.Sin(ang * Mathf.Deg2Rad) * ry);
                    float tw01 = 0.5f + 0.5f * Mathf.Sin(age * 9f + i * 2.1f);
                    var rt = twImg[i].rectTransform;
                    rt.anchoredPosition = pos;
                    rt.sizeDelta = Vector2.one * u.twinkleSize * (0.6f + 0.4f * tw01) * Mathf.Clamp01(open);
                    rt.localRotation = Quaternion.Euler(0, 0, age * 120 + i * 30);
                    twImg[i].color = Fx.Hdr(u.sunCream, (0.35f + 0.65f * tw01) * ringFade * Mathf.Clamp01(open));
                }
            };
        }

        // ------------------------------------------------------------------ result: the moves chip and the line

        static TextMeshProUGUI line;

        /// <summary>
        /// The HUD's next-attack line (HeroesGame.Hud.cs makes a text named "BossLine"; the HUD clears it while a cutscene
        /// runs). Found by name, since no hook reaches it from here. Its text ends in play px; false while it is empty.
        /// </summary>
        static bool Line(out Vector2 left, out Vector2 right, out float bottom)
        {
            left = right = Vector2.zero; bottom = 0;
            if (S == null) return false;
            if (line == null)
            {
                var go = GameObject.Find("BossLine");
                line = go != null ? go.GetComponent<TextMeshProUGUI>() : null;
            }
            if (line == null || !line.isActiveAndEnabled || string.IsNullOrEmpty(line.text)) return false;
            var rt = line.rectTransform; var r = rt.rect;
            var b = line.textBounds;
            float x0 = r.center.x - 160, x1 = r.center.x + 160;
            if (b.size.x > 1) { x0 = b.min.x; x1 = b.max.x; }
            if (!Ok(x0) || !Ok(x1) || x1 < x0) { x0 = r.center.x - 160; x1 = r.center.x + 160; }   // bounds not built yet
            var layer = S.Layer(FxLayer.Impact);
            if (layer == null) return false;
            left = layer.InverseTransformPoint(rt.TransformPoint(new Vector3(x0, r.center.y, 0)));
            right = layer.InverseTransformPoint(rt.TransformPoint(new Vector3(x1, r.center.y, 0)));
            bottom = ((Vector2)layer.InverseTransformPoint(rt.TransformPoint(new Vector3(r.center.x, r.yMin, 0)))).y;
            if (!Ok(left) || !Ok(right) || !Ok(bottom)) { left = right = Vector2.zero; bottom = 0; return false; }
            return true;
        }

        /// <summary>
        /// Where "in N moves" sits on the next-attack line, from the line's own laid-out glyphs: the play px box of the
        /// whole phrase (x0, x1, its descender and ascender), the number's text, and the number's centre on its baseline.
        /// False when the line is empty or has no "in N" (it reads "after this move", "now" or a rush wait).
        /// </summary>
        static bool MoveSpan(out float x0, out float x1, out float yLo, out float yHi, out string num, out Vector2 numAt)
        {
            x0 = x1 = yLo = yHi = 0; num = null; numAt = Vector2.zero;
            if (!Line(out _, out _, out _)) return false;
            var ti = line.textInfo;
            if (ti == null || ti.characterCount < 4 || ti.characterInfo == null) return false;
            int n = Mathf.Min(ti.characterCount, ti.characterInfo.Length);
            var chars = new char[n];
            for (int i = 0; i < n; i++) chars[i] = ti.characterInfo[i].character;
            var txt = new string(chars);
            int k = -1;
            for (int from = 0; ; )
            {
                int at = txt.IndexOf(" in ", from, System.StringComparison.Ordinal);
                if (at < 0) break;
                if (at + 4 < n && char.IsDigit(txt[at + 4])) { k = at; break; }
                from = at + 1;
            }
            if (k < 0) return false;
            int d0 = k + 4, d1 = d0;
            while (d1 + 1 < n && char.IsDigit(txt[d1 + 1])) d1++;
            int e = d1;   // last glyph of the phrase: the end of "moves" after the space, or the number itself
            if (e + 1 < n && txt[e + 1] == ' ') { int f = e + 2; while (f < n && char.IsLetter(txt[f])) { e = f; f++; } }
            var ci = ti.characterInfo;
            var rt = line.rectTransform; var layer = S.Layer(FxLayer.Impact);
            Vector2 P(float x, float y) => layer.InverseTransformPoint(rt.TransformPoint(new Vector3(x, y, 0)));
            float lx0 = ci[k + 1].bottomLeft.x, lx1 = ci[e].topRight.x;
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = k + 1; i <= e; i++) { lo = Mathf.Min(lo, ci[i].descender); hi = Mathf.Max(hi, ci[i].ascender); }
            var a = P(lx0, lo); var b = P(lx1, hi);
            float nx = (ci[d0].bottomLeft.x + ci[d1].topRight.x) * 0.5f;
            numAt = P(nx, ci[d0].baseLine);
            num = txt.Substring(d0, d1 - d0 + 1);
            x0 = a.x; x1 = b.x; yLo = a.y; yHi = b.y;
            return Ok(a) && Ok(b) && Ok(numAt) && x1 > x0 && yHi > yLo;
        }

        /// <summary>
        /// The "+N MOVES" chip: pops gold beside the big number, holds at least chipHold seconds, and once the next-attack
        /// line is back (or after chipWaitMax) flies on a bow out to the right into the line's text end, shrinking; on
        /// landing it fades and the line gets its glints. Real time, like every popped number.
        /// </summary>
        public static void MovesChip(CineShot s, int pow, StunTuning u)
        {
            if (S == null || s.fx == null || s.fx.Numbers == null) return;
            var start = s.Boss + u.movesChipOffset;
            var it = s.fx.Numbers.Pop("+" + pow + (pow == 1 ? " MOVE" : " MOVES"), start, u.sunGold, u.movesChipSize, 60f, 0, u.movesChipPop, FxLayer.Numbers, u.chipDelay);
            if (it == null) return;
            var inner = it.tick;
            float flyAt = -1, landAt = -1; Vector2 from = start;
            it.tick = (x, p) =>
            {
                inner?.Invoke(x, p);
                float age = x.age;
                bool shown = Line(out _, out var right, out _);
                var to = right + new Vector2(u.chipLand, 0);
                if (!Ok(to)) { shown = false; to = Vector2.zero; }
                if (flyAt < 0)
                {
                    if (age >= u.chipHold && (shown || age >= u.chipWaitMax)) { flyAt = age; from = x.rt.anchoredPosition; }
                    else return;
                }
                if (!shown) to = new Vector2(HeroesFx.BossHome.x + 200, 1708);
                float q = Mathf.Clamp01((age - flyAt) / Mathf.Max(0.01f, u.chipFly));
                float e = Ease.InOutSine(q);
                var ctrl = (from + to) * 0.5f + u.chipBow;
                var a = Vector2.Lerp(from, ctrl, e); var b = Vector2.Lerp(ctrl, to, e);
                x.rt.anchoredPosition = Vector2.Lerp(a, b, e);
                x.rt.localScale = Vector3.one * Mathf.Lerp(1, u.chipEndScale, e);
                if (q >= 1 && landAt < 0)
                {
                    landAt = age; x.life = age + 0.16f;
                    LineGlints(u, pow);
                    var gl = Fx.Glints(u.sunCream, u.sunGold); gl.intensity = u.glintIntensity; gl.count = Scaled(8);
                    Fx.Emit(FxLayer.Impact, to, gl);
                }
                if (landAt >= 0 && x.data is TextMeshProUGUI t)
                {
                    var c = t.color; c.a = 1 - Mathf.Clamp01((age - landAt) / 0.16f); t.color = c;
                }
            };
        }

        /// <summary>
        /// Gold on the next-attack line once the chip lands: a small sun glint just outside each text end (clear of the
        /// letters) and a gold underline below the text box that draws out from the right end, where the move count is.
        /// They pulse linePulses times and fade over the last third of lineLife. They follow the line and hide while it
        /// is empty (a new cutscene). Effect clock.
        /// The payoff on the words themselves (fix round): a slanted sun gold (#FFC23A) glint sweeps left to right over
        /// "in N moves" in lineSweepTime (0.3 s), alpha blended and feathered on both sides so the letters stay readable
        /// through it, and a gold copy of the number pops over the HUD's own: 1 to lineNumberPop (1.3) in lineNumberRise,
        /// holds lineNumberHold, settles back to 1 in lineNumberSettle and fades into the white number. The HUD text is
        /// never changed. Stun.LinePayoffAge reports the payoff's age so the capture test can shoot it at its peak.
        /// </summary>
        public static void LineGlints(StunTuning u, int pow)
        {
            if (S == null) return;
            var g = S.Group(FxLayer.Impact, Vector2.zero, u.lineLife + Mathf.Max(0, pow) * Mathf.Max(0, u.lineTickStep));
            g.go.name = "StunLinePayoff";
            Anchor(g.rt);
            Stun.LinePayoffAge = 0;
            g.done = _ => Stun.LinePayoffAge = -1;
            // the sweep: a four point strip leaning right, as wide as lineSweepWidth and soft over its whole half width,
            // clear at both ends so it has no hard cut above or below the letters
            var sweep = NewStrip(g.rt, FxMat.Alpha(), 4, false, u.lineSweepWidth * 0.5f);
            var sweepTip = Part(g.rt, FxTex.Get(FxShape.Star), Vector2.zero, Vector2.one * 40, Fx.Hdr(u.sunCream, 0), FxMat.Add(u.glintIntensity));
            // the gold number, laid out like the HUD's (same font, size and bold), its baseline on the rect centre
            var numGo = new GameObject("StunLineNumber", typeof(RectTransform));
            var numRt = (RectTransform)numGo.transform; numRt.SetParent(g.rt, false);
            numRt.anchorMin = numRt.anchorMax = Vector2.zero; numRt.pivot = new Vector2(0.5f, 0.5f); numRt.sizeDelta = new Vector2(240, 120);
            var numTx = numGo.AddComponent<TextMeshProUGUI>();
            numTx.raycastTarget = false; numTx.textWrappingMode = TextWrappingModes.NoWrap; numTx.alignment = TextAlignmentOptions.Baseline;
            numTx.fontStyle = FontStyles.Bold; numTx.color = new Color(u.sunGold.r, u.sunGold.g, u.sunGold.b, 0); numTx.text = "";
            if (line != null) { numTx.font = line.font; numTx.fontSharedMaterial = line.fontSharedMaterial; }
            // a dark edge on its own material instance (never the HUD's shared one), so the gold number reads on the glint
            bool edged = DamageNumbers.Outline(numTx, u.lineNumberOutline, u.bronzeDark);
            var under = NewStrip(g.rt, FxMat.Alpha(), 3, false, u.underlineWidth * 0.35f);
            var sunSp = SunSprite(u);
            var gl = new Image[2]; var sp = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                gl[i] = Part(g.rt, sunSp, Vector2.zero, Vector2.one * u.lineGlintSize * 0.6f, new Color(1, 1, 1, 0), FxMat.Alpha());
                sp[i] = Part(g.rt, FxTex.Get(FxShape.Star), Vector2.zero, Vector2.one * u.lineGlintSize, Fx.Hdr(u.sunCream, 0), FxMat.Add(u.glintIntensity));
            }
            int ticksDone = 0;
            g.tick = (it, p) =>
            {
                Stun.LinePayoffAge = it.age;
                if (!edged) edged = DamageNumbers.Outline(numTx, u.lineNumberOutline, u.bronzeDark);
                LinePayoff(it.age, sweep, sweepTip, numRt, numTx, u, pow, ref ticksDone);
                bool shown = Line(out var left, out var right, out float bottom);
                float fade = 1 - Ease.Win(p, 0.66f, 1f);
                float pulse = 0.6f + 0.4f * Mathf.Cos(p * Mathf.Max(1, u.linePulses) * 2 * Mathf.PI);
                float a = shown ? fade : 0;
                float wipe = Ease.OutCubic(Ease.Win(it.age, 0, u.underlineWipe));
                float y = bottom - u.underlineGap;
                var r0 = new Vector2(right.x + 20, y); var l0 = new Vector2(Mathf.Lerp(right.x + 20, left.x - 20, wipe), y);
                Lay(under, 0, r0, u.underlineWidth, Fx.Hdr(u.sunAmber, 1));
                Lay(under, 1, Vector2.Lerp(r0, l0, 0.5f), u.underlineWidth, Fx.Hdr(u.sunGold, 1));
                Lay(under, 2, l0, u.underlineWidth * 0.7f, Fx.Hdr(u.sunGold, 0.3f));
                under.count = 3; under.color = new Color(1, 1, 1, u.underlineAlpha * a * (0.7f + 0.3f * pulse)); under.SetVerticesDirty();
                for (int i = 0; i < 2; i++)
                {
                    var at = i == 0 ? left - new Vector2(u.lineGlintGap, 0) : right + new Vector2(u.lineGlintGap, 0);
                    gl[i].rectTransform.anchoredPosition = at; sp[i].rectTransform.anchoredPosition = at;
                    gl[i].rectTransform.localRotation = Quaternion.Euler(0, 0, it.age * 90 * (i == 0 ? -1 : 1));
                    gl[i].rectTransform.sizeDelta = Vector2.one * u.lineGlintSize * 0.6f * (0.85f + 0.15f * pulse);
                    gl[i].color = new Color(1, 1, 1, a);
                    sp[i].rectTransform.sizeDelta = Vector2.one * u.lineGlintSize * (0.6f + 0.5f * pulse);
                    sp[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 20 * pulse);
                    sp[i].color = Fx.Hdr(u.sunCream, a * pulse);
                }
            };
        }

        /// <summary>One frame of the sweep and the number pop on "in N moves" (see LineGlints). Hidden when the line
        /// has no such phrase.</summary>
        static void LinePayoff(float age, Strip sweep, Image tip, RectTransform numRt, TextMeshProUGUI numTx, StunTuning u, int pow, ref int ticksDone)
        {
            bool has = MoveSpan(out float x0, out float x1, out float yLo, out float yHi, out string num, out Vector2 numAt);
            // sweep: from just left of "in" to just right of "moves" over lineSweepTime, faded in and out at the ends
            float q = Mathf.Clamp01(age / Mathf.Max(0.01f, u.lineSweepTime));
            float on = has && age < u.lineSweepTime ? Mathf.Sin(q * Mathf.PI) : 0;
            float half = u.lineSweepWidth * 0.5f;
            float x = Mathf.Lerp(x0 - half, x1 + half, Ease.InOutSine(q));
            float lean = u.lineSweepLean;
            Vector2 lo = new Vector2(x - lean, yLo - 8), hi = new Vector2(x + lean, yHi + 8);
            Lay(sweep, 0, lo, u.lineSweepWidth * 0.6f, Fx.Hdr(u.sunGold, 0));
            Lay(sweep, 1, Vector2.Lerp(lo, hi, 0.3f), u.lineSweepWidth, Fx.Hdr(u.sunGold, 1));
            Lay(sweep, 2, Vector2.Lerp(lo, hi, 0.7f), u.lineSweepWidth, Fx.Hdr(u.sunGold, 1));
            Lay(sweep, 3, hi, u.lineSweepWidth * 0.6f, Fx.Hdr(u.sunGold, 0));
            sweep.count = has ? 4 : 0; sweep.color = new Color(1, 1, 1, u.lineSweepAlpha * on); sweep.SetVerticesDirty();
            tip.rectTransform.anchoredPosition = hi;
            tip.rectTransform.sizeDelta = Vector2.one * 40 * (0.6f + 0.4f * on);
            tip.color = Fx.Hdr(u.sunCream, 0.8f * on);
            // count-up: the gold copy starts pow below the HUD's number and ticks up one per lineTickStep (the boss's
            // attack waits that many moves); each tick pops and drops glints. When the number cannot be read, or
            // there is nothing to count, it is today's single pop.
            float step = Mathf.Max(0.01f, u.lineTickStep), tickPop = Mathf.Max(1f, u.lineTickPop);
            int total = 0, first = 0;
            if (has && pow > 0 && int.TryParse(num, out int target)) { first = Mathf.Max(0, target - pow); total = target - first; }
            float countEnd = total > 0 ? total * step + 0.12f : 0;
            if (total > 0 && age < countEnd)
            {
                int k = Mathf.Min(total, Mathf.FloorToInt(age / step));
                float local = age - k * step;
                if (k > ticksDone)
                {
                    ticksDone = k;
                    var gl = Fx.Glints(u.sunCream, u.sunCream); gl.intensity = u.glintIntensity; gl.count = Scaled(6); gl.sizeMin = 30; gl.sizeMax = 50;
                    Fx.Emit(FxLayer.Impact, numAt, gl);
                }
                float tsc = k == 0 ? 1 : Mathf.Lerp(tickPop, 1, Ease.OutCubic(Mathf.Clamp01(local / 0.12f)));
                Stun.LinePayoffNumber = num;
                string shown = (first + k).ToString();
                if (numTx.text != shown) numTx.text = shown;
                if (line != null) numTx.fontSize = line.fontSize;
                numRt.anchoredPosition = numAt;
                numRt.localScale = Vector3.one * tsc;
                numTx.color = new Color(u.sunGold.r, u.sunGold.g, u.sunGold.b, 1);
                return;
            }
            if (total > 0) { age -= countEnd; if (numTx.text != num) numTx.text = num; }
            // number pop: rise to lineNumberPop, hold, settle to 1, then fade into the HUD's white number
            float rise = Mathf.Max(0.01f, u.lineNumberRise), hold = rise + Mathf.Max(0, u.lineNumberHold);
            float settle = hold + Mathf.Max(0.01f, u.lineNumberSettle), gone = settle + Mathf.Max(0.01f, u.lineNumberFade);
            float sc = age < rise ? Mathf.Lerp(1, u.lineNumberPop, Ease.OutCubic(age / rise))
                     : age < hold ? u.lineNumberPop
                     : Mathf.Lerp(u.lineNumberPop, 1, Ease.OutCubic(Ease.Win(age, hold, settle)));
            float na = has ? 1 - Ease.Win(age, settle, gone) : 0;
            if (has && line != null)
            {
                Stun.LinePayoffNumber = num;
                if (numTx.text != num) numTx.text = num;
                numTx.fontSize = line.fontSize;   // the HUD auto sizes the line; match what it drew
                numRt.anchoredPosition = numAt;
                numRt.localScale = Vector3.one * sc;
            }
            numTx.color = new Color(u.sunGold.r, u.sunGold.g, u.sunGold.b, na);
        }

        // ------------------------------------------------------------------ rasterised sprites (no image files)

        static Sprite mirrorSp, sunSp, burstSp;

        static Sprite Make(string name, int size, System.Func<float, float, Color> shade, int ss = 3)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Color acc = Color.clear;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                        {
                            float u = ((x + (sx + 0.5f) / ss) / size - 0.5f) * 2, v = ((y + (sy + 0.5f) / ss) / size - 0.5f) * 2;
                            var c = shade(u, v);
                            acc += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                        }
                    acc /= ss * ss;
                    px[y * size + x] = acc.a > 0.0001f ? (Color32)new Color(acc.r / acc.a, acc.g / acc.a, acc.b / acc.a, acc.a) : new Color32(0, 0, 0, 0);
                }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px); tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
            sp.name = name;
            return sp;
        }

        /// <summary>
        /// The mirror shield, colours baked in: a brass rim lit from the upper left with a dark outer edge, a polished
        /// gold face shading from pale gold (upper left) to deep gold, an inner ring, and a pale diagonal shine band.
        /// </summary>
        static Sprite MirrorSprite(StunTuning u)
        {
            if (mirrorSp != null) return mirrorSp;
            var painted = FxArt.Get("prop-mirror");   // the painted brass mirror shield, drawn white; the baked code one is the fallback
            if (painted != null) return mirrorSp = painted;
            Color rimLit = Color.Lerp(u.bronze, u.sunCream, 0.35f), rim = u.bronze, edge = u.bronzeDark;
            Color faceLit = u.sunCream, faceDeep = Color.Lerp(u.sunGold, u.sunAmber, 0.5f), shine = new Color(1f, 0.97f, 0.86f);
            mirrorSp = Make("stun_mirror", 160, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y);
                if (d > 0.98f) return Color.clear;
                float lit = Mathf.Clamp01(0.5f + 0.5f * (-x + y) * 0.7071f);   // 1 at the upper left
                if (d > 0.9f) return edge;
                if (d > 0.76f) return Color.Lerp(rim, rimLit, lit);
                if (d > 0.72f) return edge;
                var c = Color.Lerp(faceDeep, faceLit, Mathf.SmoothStep(0, 1, lit));
                if (d > 0.5f && d < 0.54f) c = Color.Lerp(c, rim, 0.6f);   // the inner ring
                float band = Mathf.Abs((x + y) * 0.7071f - 0.12f);
                if (band < 0.13f) c = Color.Lerp(c, shine, 0.75f * (1 - band / 0.13f));
                float band2 = Mathf.Abs((x + y) * 0.7071f + 0.25f);
                if (band2 < 0.05f) c = Color.Lerp(c, shine, 0.5f * (1 - band2 / 0.05f));
                return c;
            });
            return mirrorSp;
        }

        /// <summary>
        /// A small sun, colours baked in: a disc from pale gold to sun gold inside a dark bronze rim, and eight pointed
        /// rays (gold to amber at the tips) with a dark edge, so it reads on the bright boss art and on dark backdrops.
        /// </summary>
        static Sprite SunSprite(StunTuning u)
        {
            if (sunSp != null) return sunSp;
            var painted = FxArt.Get("sun-disc");   // the painted small sun (alpha, white tint) for the circling suns and glints
            if (painted != null) return sunSp = painted;
            Color cream = u.sunCream, gold = u.sunGold, amber = u.sunAmber, edge = u.bronzeDark;
            const float disc = 0.46f, rayIn = 0.4f, rayOut = 0.98f, halfAng = 0.3f;
            bool InRay(float d, float ang, float grow)
            {
                if (d < rayIn || d > rayOut + grow) return false;
                float step = Mathf.PI / 4, k = Mathf.Repeat(ang + step / 2, step) - step / 2;
                float hw = halfAng * (1 - (d - rayIn) / (rayOut + grow - rayIn)) + grow * 0.6f;
                return Mathf.Abs(k) < hw;
            }
            sunSp = Make("stun_sun", 128, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y), ang = Mathf.Atan2(y, x);
                if (d < disc - 0.07f) return Color.Lerp(cream, gold, Mathf.SmoothStep(0, 1, d / disc));
                if (d < disc) return edge;
                if (InRay(d, ang, 0)) return Color.Lerp(gold, amber, (d - disc) / (rayOut - disc));
                if (InRay(d, ang, 0.06f)) return edge;
                return Color.clear;
            });
            return sunSp;
        }

        /// <summary>
        /// The glare ray burst, white (tinted by the image colour): twelve long thin rays from the centre, alternating
        /// long and short, fading toward their tips, over a soft round core.
        /// </summary>
        static Sprite BurstSprite()
        {
            if (burstSp != null) return burstSp;
            burstSp = Make("stun_burst", 256, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y), ang = Mathf.Atan2(y, x);
                float step = 2 * Mathf.PI / 12, k = Mathf.Repeat(ang + step / 2, step) - step / 2;
                int idx = Mathf.RoundToInt((ang - k) / step);
                float len = (idx & 1) == 0 ? 0.98f : 0.66f;
                float hw = 0.16f * Mathf.Clamp01(1 - d / len);
                float ray = d < len && Mathf.Abs(k) < hw ? Mathf.Clamp01((hw - Mathf.Abs(k)) / Mathf.Max(0.001f, hw) * 3) * (1 - d / len * 0.7f) : 0;
                // Unity's SmoothStep(from, to, t) blends from..to by t (not the shader smoothstep), so the edge goes
                // through InverseLerp; the first build passed d as t and filled the whole square at about 0.7 alpha
                float core = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.22f, 0.36f, d));
                float a = Mathf.Clamp01(Mathf.Max(ray, core));
                return new Color(1, 1, 1, a);
            }, 2);
            return burstSp;
        }

        // ------------------------------------------------------------------ private mesh and image helpers

        /// <summary>
        /// A strip through points in play px with a width and a colour per point; four vertices across, so the solid
        /// middle has a soft edge <c>soft</c> px wide inside each side (alpha 0 at the very edge). Closed strips join
        /// the last point to the first. The graphic colour multiplies every point colour.
        /// </summary>
        sealed class Strip : MaskableGraphic
        {
            [System.NonSerialized] public Vector2[] pos; [System.NonSerialized] public float[] wid; [System.NonSerialized] public Color[] col;
            [System.NonSerialized] public int count; [System.NonSerialized] public bool closed; [System.NonSerialized] public float soft;

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                int n = count;
                if (pos == null || wid == null || col == null || n < 2) return;
                n = Mathf.Min(n, pos.Length);
                // one NaN or infinite vertex makes the canvas assert "Invalid AABB" every frame: draw nothing instead
                for (int i = 0; i < n; i++) if (!Ok(pos[i]) || !Ok(wid[i])) return;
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
                    var c = col[i] * tint;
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

        static Strip NewStrip(RectTransform parent, Material mat, int cap, bool closed, float soft)
        {
            var go = new GameObject("strip", typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            Anchor(rt);
            rt.sizeDelta = new Vector2(1080, 2400);   // the play area, so nothing culls it; vertices are play px from its corner
            var st = go.AddComponent<Strip>();
            st.raycastTarget = false; st.material = mat;
            st.pos = new Vector2[cap]; st.wid = new float[cap]; st.col = new Color[cap]; st.count = 0; st.closed = closed; st.soft = soft;
            return st;
        }

        static void Lay(Strip st, int i, Vector2 p, float w, Color c) { st.pos[i] = p; st.wid[i] = w; st.col[i] = c; }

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

        /// <summary>A child image centred on a positioned group.</summary>
        static Image Child(RectTransform parent, Sprite sp, Vector2 size, Color col, Material mat)
        {
            var go = new GameObject(sp != null ? sp.name : "part", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = Vector2.zero; rt.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.sprite = sp; img.color = col; img.material = mat; img.raycastTarget = false;
            return img;
        }
    }
}
