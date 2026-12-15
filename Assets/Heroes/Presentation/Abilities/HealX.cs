using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// healx (Mirel Tidecall, Undertow). Storyboard section 6, FAST column, part 9 payoff.
    /// Wind-up: every Tide gem on the board lifts a glassy teardrop that bobs and swells under a deep-sea vignette.
    /// Release (0.62): each droplet streams in an arc, with a tail of smaller drops, to a hero card, and all land together
    /// at 0.88; a water crescent leaves the caster's card at 0.66 and reaches the boss on the hit.
    /// Impact (0.9): a light Tide hit (IF 1, S2, H1): the crescent cuts across the boss with spray and falling drops.
    /// Result: a wave rolls across the card row left to right (the bottom of the hero's -fx plate over a code-drawn wave
    /// body, or the code wave alone for a hero with no plate); each card it reaches fills with blue water, throws spray
    /// and bubbles, and shows its heal number then (the shown bar is held until the wave gets there).
    /// With no Tide gems there are no droplets and no wave, only the crescent hit and a thin ring on each card.
    /// Everything before the hit runs on the cutscene timeline, so it fits the fast and the full cutscene alike.
    /// </summary>
    public sealed class HealX : AbilityFx
    {
        public override string Kind => "healx";
        readonly List<int> cells = new List<int>();
        readonly List<int> landSlots = new List<int>();
        readonly float[] washAt = new float[5];
        int n;
        float cutAngle;   // the crescent's angle as it reaches the boss, so the cut across the boss lines up with it

        static Vector2 Bez(Vector2 a, Vector2 b, Vector2 c, float u) { float v = 1 - u; return v * v * a + 2 * v * u * b + u * u * c; }
        static Vector2 BezD(Vector2 a, Vector2 b, Vector2 c, float u) => 2 * (1 - u) * (b - a) + 2 * u * (c - b);
        static float Angle(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        /// <summary>Accelerating travel along a path: slow off the mark, fast into the target.</summary>
        static float Travel(float w) => Ease.InQuad(w) * 0.5f + w * 0.5f;

        /// <summary>The painted wave blade with soft ends, or null (no file, or painted water off): then the code crescent draws.</summary>
        static Sprite Blade(HealXTuning k) => k.paintedWater ? HealXSig.Blade(k.bladeSoftTail, k.bladeSoftLead, k.bladeSoftEdge) : null;

        /// <summary>
        /// Turns a sprite whose +x is its front (the painted wave, crest on the right) to face <paramref name="angle"/>
        /// degrees. <paramref name="mirror"/> (chosen once by the caller, for a wave heading left) flips it top to bottom,
        /// so the wave's top stays up instead of the wave turning upside down.
        /// </summary>
        static void PointAlong(RectTransform rt, float angle, bool mirror)
        {
            rt.localRotation = Quaternion.Euler(0, 0, angle);
            rt.localScale = new Vector3(1, mirror ? -1 : 1, 1);
        }

        static float FrontX(HealXTuning k, float t) => Mathf.LerpUnclamped(k.waveFromX, k.waveToX, Ease.Win(t, k.waveAt, k.waveEnd));
        static float FrontTime(HealXTuning k, float x) => k.waveAt + (k.waveEnd - k.waveAt) * Mathf.Clamp01((x - k.waveFromX) / Mathf.Max(1f, k.waveToX - k.waveFromX));

        public override void Begin(CineShot s)
        {
            var k = Tuning<HealXTuning>.I;
            var g = s.G;
            for (int j = 0; j < g.gems.Length && j < 25; j++) if (g.gems[j] == s.c) cells.Add(j);
            n = cells.Count;
            for (int i = 0; i < washAt.Length; i++) washAt[i] = FrontTime(k, HeroesFx.Card(i).x);

            var targets = new List<int>();
            for (int i = 0; i < g.team.Length; i++) if (KindsBKit.Standing(g, i)) targets.Add(i);
            if (targets.Count == 0) targets.Add(s.slot);

            for (int i = 0; i < cells.Count; i++)
            {
                int tgt = targets[i % targets.Count];
                if (!landSlots.Contains(tgt)) landSlots.Add(tgt);
                BuildDroplet(s, k, i, cells[i], HeroesFx.CardTop(tgt) + new Vector2(Fx.Rand(-55, 55), Fx.Rand(-80, -30)));
            }
            BuildCrescent(s, k);
            if (n > 0) BuildWave(s, k);
        }

        /// <summary>One droplet: a halo, the teardrop head and a tail of smaller drops that only show in flight.</summary>
        void BuildDroplet(CineShot s, HealXTuning k, int i, int cell, Vector2 land)
        {
            var home = HeroesFx.Cell(cell);
            float ph = i * 0.73f, lag0 = 0.02f * (cell % 5);
            var p0 = home + new Vector2(0, k.liftHeight);
            float side = home.x < 540 ? -1 : home.x > 540 ? 1 : (i % 2 == 0 ? -1 : 1);
            var p1 = (p0 + land) * 0.5f + new Vector2(side * k.arcBow, k.arcLift);
            float start = k.releaseAt + 0.01f * (i % 5);
            float liftAt = k.liftAt + lag0, liftDone = k.liftDone, lift = k.liftHeight, d0 = k.dropStart, dg = k.dropGrow, sw = k.dropSwell;
            float release = k.releaseAt, landAt = k.landAt, streamSize = k.streamSize, haloScale = k.haloScale, haloAlpha = k.haloAlpha;
            float full = (d0 + dg) * (1 + sw);

            // where a droplet is at timeline t: position, size, rotation (tip trails the motion) and alpha
            bool State(float t, out Vector2 pos, out float size, out float rot, out float a)
            {
                if (t < release)
                {
                    float up = Ease.OutCubic(Ease.Win(t, liftAt, liftDone));
                    float bob = Mathf.Sin(t * 9f + ph) * 8f * up;
                    pos = home + new Vector2(0, lift * up + bob);
                    size = (d0 + dg * up) * (1 + sw * Ease.Win(t, 0.4f, release));
                    rot = 180; a = up;
                    return up > 0.001f;
                }
                float u = Travel(Ease.Win(t, start, landAt));
                pos = Bez(p0, p1, land, u);
                var vel = BezD(p0, p1, land, u);
                size = Mathf.Lerp(full, streamSize, Mathf.Clamp01(u * 3));
                rot = vel.sqrMagnitude > 1 ? Angle(-vel) - 90 : 180;
                a = 1;
                return t < landAt;
            }

            // all alpha blended, so a droplet keeps its colour over the bright cut-in band as well as the dark board:
            // a deep blue halo, the trail, then the drop's blue body with a pale rim on top
            Color bodyC = k.dropBody, rimC = k.dropRim, haloC = k.dropHalo; float rimA = k.rimAlpha;
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), home, Vector2.one, Fx.Hdr(haloC, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                bool on = State(s.t, out var pos, out var size, out _, out var a);
                it.rt.anchoredPosition = pos; it.rt.sizeDelta = Vector2.one * size * haloScale;
                it.img.color = Fx.Hdr(haloC, on ? haloAlpha * a : 0);
            }, 0, true));

            // painted drops when the file is there: additive (the blue is painted in), a different cell per droplet, the
            // tail a fading chain of smaller painted drops so the stream ends soft; the dark halo above keeps the contrast
            var paint = k.paintedWater ? FxArt.Get("tide-drop", i) : null;
            if (paint != null)
            {
                float pb = k.paintDropBright, pa = k.paintDropAlpha, ps = k.paintDropScale;
                for (int q = k.trail; q >= 1; q--)
                {
                    float lag = q * k.trailLag, scale = Mathf.Pow(k.trailShrink, q) * 0.7f * ps, fade = Mathf.Clamp01(k.trailAlpha - (q - 1) * k.trailFadeStep) * 0.8f;
                    var cellSp = FxArt.Get("tide-drop", i + q);
                    s.Own(s.S.Sprite(FxLayer.Impact, cellSp, home, Vector2.one, Fx.Hdr(Color.white, 0), FxMat.Add(pb), 9f, (it, p) =>
                    {
                        float t = s.t - lag;
                        if (s.t < release || t < start || !State(t, out var pos, out var size, out var rot, out _)) { it.img.color = Fx.Hdr(Color.white, 0); return; }
                        it.rt.anchoredPosition = pos; it.rt.sizeDelta = Vector2.one * size * scale; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                        it.img.color = Fx.Hdr(Color.white, fade);
                    }, 0, true));
                }
                s.Own(s.S.Sprite(FxLayer.Impact, paint, home, Vector2.one, Fx.Hdr(Color.white, 0), FxMat.Add(pb), 9f, (it, p) =>
                {
                    bool on = State(s.t, out var pos, out var size, out var rot, out var a);
                    it.rt.anchoredPosition = pos; it.rt.sizeDelta = Vector2.one * size * ps; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                    it.img.color = Fx.Hdr(Color.white, on ? pa * a : 0);
                }, 0, true));
                return;
            }

            // the tail: half-size glassy drops (rim and highlight, soft inside), not solid copies of the body, which read as a
            // chain of flat blue teardrops
            for (int q = k.trail; q >= 1; q--)
            {
                float lag = q * k.trailLag, scale = Mathf.Pow(k.trailShrink, q) * 0.5f, fade = Mathf.Clamp01(k.trailAlpha - (q - 1) * k.trailFadeStep);
                s.Own(s.S.Sprite(FxLayer.Impact, HealXSig.Drop, home, Vector2.one, Fx.Hdr(bodyC, 0), FxMat.Alpha(), 9f, (it, p) =>
                {
                    float t = s.t - lag;
                    if (s.t < release || t < start || !State(t, out var pos, out var size, out var rot, out _)) { it.img.color = Fx.Hdr(bodyC, 0); return; }
                    it.rt.anchoredPosition = pos; it.rt.sizeDelta = Vector2.one * size * scale; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                    it.img.color = Fx.Hdr(bodyC, fade);
                }, 0, true));
            }

            s.Own(s.S.Sprite(FxLayer.Impact, HealXSig.DropBody, home, Vector2.one, Fx.Hdr(bodyC, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                bool on = State(s.t, out var pos, out var size, out var rot, out var a);
                it.rt.anchoredPosition = pos; it.rt.sizeDelta = Vector2.one * size; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                it.img.color = Fx.Hdr(bodyC, on ? a : 0);
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.Impact, HealXSig.DropRim, home, Vector2.one, Fx.Hdr(rimC, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                bool on = State(s.t, out var pos, out var size, out var rot, out var a);
                it.rt.anchoredPosition = pos; it.rt.sizeDelta = Vector2.one * size; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                it.img.color = Fx.Hdr(rimC, on ? rimA * a * (0.85f + 0.15f * Mathf.Sin(s.t * 14f + ph)) : 0);
            }, 0, true));
        }

        /// <summary>The water crescent: leaves the caster's card at crescentAt and reaches the boss on the hit, with fading copies behind.</summary>
        void BuildCrescent(CineShot s, HealXTuning k)
        {
            var c0 = s.CardTop + new Vector2(0, 30);
            var c2 = s.Boss + new Vector2(0, -40);
            float side = s.slot <= 2 ? -1 : 1;
            var c1 = (c0 + c2) * 0.5f + new Vector2(side * k.crescentBow, 0);
            cutAngle = Angle(BezD(c0, c1, c2, 1)) - 90;
            float from = k.crescentAt, hit = 0.9f;
            Vector2 sFrom = k.crescentFrom, sTo = k.crescentTo;

            bool State(float t, out Vector2 pos, out Vector2 size, out float rot, out float a)
            {
                float w = Ease.Win(t, from, hit), u = Travel(w);
                pos = Bez(c0, c1, c2, u);
                size = Vector2.Lerp(sFrom, sTo, u);
                rot = Angle(BezD(c0, c1, c2, u)) - 90;   // the crescent's bulge (texture top) leads
                a = Ease.Win(t, from, from + 0.03f);
                return t >= from && t < hit;
            }

            // fading copies behind (blue body only), then the head: a solid blue body with foam only on its inner edge
            // the foam is alpha blended over the body, so on a thin, side-on crescent it stays a pale line on its inner
            // edge and never blooms the whole streak white
            // painted: the breaking wave rides the path crest first, its tail and edges faded, additive
            var blade = Blade(k);
            if (blade != null)
            {
                float ba = k.bladeAlpha, bs = k.bladeScale, asp = blade.rect.height / Mathf.Max(1f, blade.rect.width);
                // the path bows sideways, so its tangent swings across straight up: pick the mirror once, from where it
                // ends, and only turn per frame, so the crest never snaps to the other side mid-flight
                bool mirror = Mathf.Cos((cutAngle + 90) * Mathf.Deg2Rad) < 0;
                s.Own(s.S.Sprite(FxLayer.Impact, blade, c0, Vector2.one, Fx.Hdr(Color.white, 0), FxMat.Add(k.bladeBright), 9f, (it, p) =>
                {
                    bool on = State(s.t, out var pos, out var size, out var rot, out var a);
                    float len = size.x * bs;
                    it.rt.anchoredPosition = pos; it.rt.sizeDelta = new Vector2(len, len * asp);
                    PointAlong(it.rt, rot + 90, mirror);
                    it.img.color = Fx.Hdr(Color.white, on ? ba * a : 0);
                }, 0, true));
                return;
            }

            Color bodyC = k.crescentBody, foamC = k.crescentFoam; float bodyA = k.crescentBodyAlpha, foamB = k.crescentFoamBright, foamA = k.crescentFoamAlpha;
            for (int e = k.crescentEchoes; e >= 1; e--)
            {
                float lag = e * 0.025f, fade = 0.5f / e, shrink = 1 - 0.08f * e;
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), c0, Vector2.one, Fx.Hdr(bodyC, 0), FxMat.Alpha(), 9f, (it, p) =>
                {
                    if (s.t < from || s.t >= hit || !State(s.t - lag, out var pos, out var size, out var rot, out var a)) { it.img.color = Fx.Hdr(bodyC, 0); return; }
                    it.rt.anchoredPosition = pos; it.rt.sizeDelta = size * shrink; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                    it.img.color = Fx.Hdr(bodyC, bodyA * fade * a);
                }, 0, true));
            }
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), c0, Vector2.one, Fx.Hdr(bodyC, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                bool on = State(s.t, out var pos, out var size, out var rot, out var a);
                it.rt.anchoredPosition = pos; it.rt.sizeDelta = size; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                it.img.color = Fx.Hdr(bodyC, on ? bodyA * a : 0);
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.Impact, HealXSig.CrescentFoam, c0, Vector2.one, Fx.Hdr(foamC, 0), FxMat.Alpha(foamB), 9f, (it, p) =>
            {
                bool on = State(s.t, out var pos, out var size, out var rot, out var a);
                it.rt.anchoredPosition = pos; it.rt.sizeDelta = size; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                it.img.color = Fx.Hdr(foamC, on ? foamA * a : 0);
            }, 0, true));
        }

        /// <summary>
        /// The wave across the card row: code body, the painted wave from the -fx plate when there is one, foam and a lit
        /// front. The body's leading edge leans back waveSlant degrees (bottom ahead) and fades in over waveFeatherPx, so
        /// no edge shows as a hard vertical line. With a plate, a soft foam strip edgeFoamPx wide sits on that edge over
        /// the plate (whose own leading edge fades over featherLead of its width); with no plate, one continuous foam strip
        /// crestPx thick runs along the code wave's top. All foam is alpha blended, so it stays foam white-blue.
        /// </summary>
        void BuildWave(CineShot s, HealXTuning k)
        {
            float W = k.waveSize.x, H = k.waveSize.y;
            var grp = s.Own(s.S.Group(FxLayer.Impact, new Vector2(k.waveFromX, k.waveY), 9f, null, 0, true));
            var plate = s.art != null ? HealXSig.PlateWave(s.art.fx, k.plateCrop, k.featherTop, k.featherLead, k.featherTrail, k.featherBottom) : null;
            // with no painted wave the code wave is drawn taller (bottom kept), so its crest peaks where the painted one would
            float bh = plate != null ? H : Mathf.Max(H, k.noPlateHeight), by = (bh - H) / 2;
            Color bodyC = plate != null ? k.sea : k.noPlateBody;
            // the slant as a share of the sprite's width: tan(slant) x height / width (30 degrees on the 900 x 700 code wave
            // puts the top of the edge 404 px behind its bottom); the feather likewise
            float slant = Mathf.Tan(Mathf.Clamp(k.waveSlant, 0, 60) * Mathf.Deg2Rad) * bh / Mathf.Max(1f, W), feather = k.waveFeatherPx / Mathf.Max(1f, W);
            var body = KindsBKit.Child(grp.rt, null, new Vector2(-W / 2, by), new Vector2(W, bh), Fx.Hdr(bodyC, 0), FxMat.Alpha(1.2f));
            body.sprite = HealXSig.WaveBodyShaped(slant, feather);
            UnityEngine.UI.Image paint = null, crest = null;
            if (plate != null)
            {
                float pw = W * 1.05f, phgt = pw * plate.rect.height / Mathf.Max(1f, plate.rect.width);
                paint = KindsBKit.Child(grp.rt, null, new Vector2(-pw / 2 + 30, -H / 2 + phgt / 2), new Vector2(pw, phgt), new Color(1, 1, 1, 0), FxMat.Alpha());
                paint.sprite = plate;
                // foam on the soft leading edge, drawn over the painted wave
                crest = KindsBKit.Child(grp.rt, null, new Vector2(-W / 2, by), new Vector2(W, bh), Fx.Hdr(k.crestColor, 0), FxMat.Alpha(k.crestBright));
                crest.sprite = HealXSig.WaveFoamShaped(slant, feather, 0, k.edgeFoamPx / Mathf.Max(1f, W));
            }
            else
            {
                crest = KindsBKit.Child(grp.rt, null, new Vector2(-W / 2, by), new Vector2(W, bh), Fx.Hdr(k.crestColor, 0), FxMat.Alpha(k.crestBright));
                crest.sprite = HealXSig.WaveFoamShaped(slant, feather, k.crestPx / Mathf.Max(1f, bh), 0);
            }
            // the lit front sits just behind the slanted edge at the body's mid height
            var front = KindsBKit.Child(grp.rt, FxShape.Glow, new Vector2(-slant * W * 0.5f - 60, by), new Vector2(300, 460), Fx.Hdr(k.foam, 0), FxMat.Add(2f));

            float at = k.waveAt, end = k.waveEnd, fadeLen = k.waveFade, y0 = k.waveY;
            float bodyA = plate != null ? k.bodyUnderPlate : k.bodyAlpha, plateA = k.plateAlpha, crestA = plate != null ? k.edgeFoamAlpha : k.crestAlpha, frontA = k.frontGlowAlpha;
            Color foam = k.foam, crestC = k.crestColor;
            grp.tick = (it, p) =>
            {
                float t = s.t;
                float a = t < at ? 0 : Ease.Win(t, at, at + 0.03f) * (1 - Ease.InQuad(Ease.Win(t, end - fadeLen, end)));
                it.rt.anchoredPosition = new Vector2(FrontX(k, t), y0 + Mathf.Sin(t * 20f) * 6f);
                body.color = Fx.Hdr(bodyC, bodyA * a);
                if (paint != null) paint.color = new Color(1, 1, 1, plateA * a);
                if (crest != null) crest.color = Fx.Hdr(crestC, crestA * a);
                front.color = Fx.Hdr(foam, frontA * a);
            };
        }

        public override void Tick(CineShot s)
        {
            var k = Tuning<HealXTuning>.I;
            if (s.t >= k.liftAt && s.t < k.releaseAt) s.S.vignetteColor = Color.Lerp(Color.black, k.sea * 0.45f, s.Win(k.liftAt, k.liftDone));
            if (s.At(k.liftAt + 0.02f, "lift"))
            {
                // each gem gives a small splash as its droplet lifts
                foreach (int j in cells)
                {
                    var at = HeroesFx.Cell(j);
                    s.Own(Fx.Ring(FxLayer.Impact, at, k.foam, 20, 90, 0.35f, 2f, true));
                    var sp = Fx.Glints(k.foam, k.sea); sp.count = 3; sp.sizeMin = 18; sp.sizeMax = 30;
                    s.Own(Fx.Emit(FxLayer.Impact, at, sp));
                }
            }
            if (s.At(0.3f, "hum") && n > 0)
            {
                // the caster's card answers the board: a soft tide glow on it
                s.Own(Fx.Glow(FxLayer.Impact, s.Card, k.sea, 260, 0.6f, 1.8f, 0, 0.5f));
                s.fx.CardGlow(s.slot, 0.6f);
            }
            if (s.At(k.landAt, "land"))
            {
                // the droplets land on the card tops together: a small splash of drop-blue water per card they reach (no ring
                // and nothing white: rings crossed every card name and HP bar, white dots read as marks on the card tops)
                foreach (int slot in landSlots)
                {
                    var top = HeroesFx.CardTop(slot) + new Vector2(0, -55);
                    Fx.Emit(FxLayer.Impact, top, Water(k, Fx.Sparks(k.sprayColor, k.sprayColor), 8, 90, 120, 250, 600, 2000, 8, 14, 0.3f, 0.5f));
                }
            }
            if (n > 0)
            {
                var g = s.G;
                float kk = Mathf.Clamp01(n / 10f);
                for (int i = 0; i < g.team.Length && i < washAt.Length; i++)
                    if (s.At(washAt[i], "wash" + i)) Wash(s, k, i, KindsBKit.Standing(g, i), kk);
            }
        }

        /// <summary>A spray recipe turned into alpha blended water drops (sprayColor, its alpha kept), so nothing blooms white.</summary>
        static FxBurst Water(HealXTuning k, FxBurst b, int count, float angle, float arc, float speedMin, float speedMax, float gravity, float sizeMin, float sizeMax, float lifeMin, float lifeMax)
        {
            b.count = count; b.shape = FxShape.Dot; b.angle = angle; b.arc = arc; b.speedMin = speedMin; b.speedMax = speedMax; b.gravity = gravity;
            b.sizeMin = sizeMin; b.sizeMax = sizeMax; b.lifeMin = lifeMin; b.lifeMax = lifeMax; b.additive = false; b.intensity = 1f;
            return b;
        }

        /// <summary>The wave reaches card i: spray off the crest, and on a standing card a blue fill, bubbles and plus glyphs.</summary>
        static void Wash(CineShot s, HealXTuning k, int i, bool standing, float kk)
        {
            var c = HeroesFx.Card(i);
            Fx.Emit(FxLayer.Impact, new Vector2(c.x, k.waveY + k.waveSize.y * 0.36f),
                Water(k, Fx.Sparks(k.sprayColor, k.sprayColor), k.spray + Mathf.RoundToInt(8 * kk), 70, 60, 400, 900, 2200, 8, 16, 0.4f, 0.7f));
            if (!standing) return;

            if (k.fillAlpha > 0) Fill(k, i);
            // the figure itself goes sea blue: rises in, holds, drains away with the water
            if (HeroesFx.I != null && k.figureTintAlpha > 0)
                HeroesFx.I.FigureGlow(i, Fx.Hdr(k.sea, k.figureTintAlpha), k.fillLife, p => Ease.OutCubic(Ease.Win(p, 0, 0.25f)) * (1 - Ease.InQuad(Ease.Win(p, 0.55f, 1))));
            Bubbles(k, i, k.bubbles + Mathf.RoundToInt(k.bubblesPerTen * kk));
            // a few small plus glyphs beside the heal number (left, right, left...), clear of the name at the top
            int plus = Mathf.Clamp(k.plusCount, 1, Mathf.Max(1, k.plusMax));
            for (int q = 0; q < plus; q++)
                Plus(k, c + new Vector2((q % 2 == 0 ? -1 : 1) * k.plusSide, k.plusY + Fx.Rand(-10, 10)), 0.05f + q * 0.07f);
            NumberBacking(k, i);
            s.fx.CardGlow(i, 0.5f);
        }

        /// <summary>
        /// A plus glyph in the mend green, alpha blended (the kit's additive plus turned white over the blue water): pops,
        /// drifts up plusRise and fades over 0.5 s. Real time.
        /// </summary>
        internal static void Plus(HealXTuning k, Vector2 at, float delay)
        {
            var S = FxStage.I; if (S == null) return;
            float size = k.plusSize, thick = Tuning<KindsBKitTuning>.I.plusThickness, rise = k.plusRise, aMax = k.plusAlpha;
            Color col = k.mend;
            var g = S.Group(FxLayer.Impact, at, 0.5f, null, delay, true);
            var h = KindsBKit.Child(g.rt, null, Vector2.zero, new Vector2(size, size * thick), Fx.Hdr(col, 0), FxMat.Alpha(k.plusBright));
            var v = KindsBKit.Child(g.rt, null, Vector2.zero, new Vector2(size * thick, size), Fx.Hdr(col, 0), FxMat.Alpha(k.plusBright));
            g.tick = (it, p) =>
            {
                float pop = Ease.OutBack(Ease.Win(p, 0, 0.25f), 2.2f);
                it.rt.anchoredPosition = at + Vector2.up * rise * Ease.OutCubic(p);
                it.rt.localScale = Vector3.one * Mathf.Max(0.01f, pop);
                h.color = v.color = Fx.Hdr(col, aMax * (1 - Ease.InQuad(Ease.Win(p, 0.55f, 1))));
            };
        }

        /// <summary>
        /// Small filled bubbles rising up card i, one every bubbleStagger seconds, from bubbleRise.x to bubbleRise.y against
        /// the card centre. A bubble is hidden (with a 10 px soft edge) while it is inside the bubbleClear box round the
        /// heal number, which follows the number's own hold and rise from DamageNumbersTuning, so nothing covers the number.
        /// Real time.
        /// </summary>
        static void Bubbles(HealXTuning k, int i, int count)
        {
            var S = FxStage.I; if (S == null) return;
            var dn = Tuning<DamageNumbersTuning>.I; var hl = dn.heal;
            var c = HeroesFx.Card(i); var num0 = c + hl.offset;
            float nLife = hl.life, nRise = hl.rise, nHold = Mathf.Max(dn.minHold, nLife - dn.fadeTime);
            const float numDelay = 0.03f;   // the number pops when the shown bar's hold ends, as in NumberBacking
            Color col = k.bubbleColor; float aMax = col.a, life = Mathf.Max(0.1f, k.bubbleLife);
            Vector2 box = k.bubbleClear * 0.5f;
            float y0 = c.y + k.bubbleRise.x, y1 = c.y + k.bubbleRise.y;
            for (int q = 0; q < count; q++)
            {
                float x = c.x + Fx.Rand(-k.bubbleSpreadX, k.bubbleSpreadX), size = Fx.Rand(k.bubbleSize.x, k.bubbleSize.y), ph = Fx.Rand(0, 6.28f);
                float delay = q * k.bubbleStagger;
                S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), new Vector2(x, y0), Vector2.one * size, Fx.Hdr(col, 0), FxMat.Alpha(), life, (it, p) =>
                {
                    var pos = new Vector2(x + Mathf.Sin(p * 9f + ph) * 6f, Mathf.Lerp(y0, y1, Ease.OutQuad(p)));
                    float r = size * (1 + 0.15f * p) * 0.5f;
                    it.rt.anchoredPosition = pos; it.rt.sizeDelta = Vector2.one * r * 2;
                    // where the heal number is now: it rises after its hold, and is gone after its life
                    float na = delay + p * life - numDelay, clear = 1;
                    if (na < nLife)
                    {
                        var num = num0 + new Vector2(0, nRise * Ease.OutQuad(Mathf.Clamp01((na - nHold) / Mathf.Max(0.01f, nLife - nHold))));
                        float outside = Mathf.Max(Mathf.Abs(pos.x - num.x) - box.x - r, Mathf.Abs(pos.y - num.y) - box.y - r);
                        clear = Mathf.Clamp01(outside / 10f);
                    }
                    it.img.color = Fx.Hdr(col, aMax * clear * Ease.Win(p, 0, 0.15f) * (1 - Ease.InQuad(Ease.Win(p, 0.7f, 1))));
                }, delay, true);
            }
        }

        /// <summary>Blue water rising up a card with a bright, wobbling waterline, then draining away. Real time, outlives the shot.</summary>
        static void Fill(HealXTuning k, int i)
        {
            var S = FxStage.I; if (S == null) return;
            var sz = KindsBKit.CardSize;
            var g = S.Group(FxLayer.Impact, HeroesFx.Card(i), k.fillLife, null, 0, true);
            var water = KindsBKit.Child(g.rt, null, new Vector2(0, -sz.y / 2), new Vector2(sz.x, 0), Fx.Hdr(k.sea, 0), FxMat.Alpha(1.2f));
            water.rectTransform.pivot = new Vector2(0.5f, 0);
            var sheen = KindsBKit.Child(g.rt, FxShape.Glow, Vector2.zero, new Vector2(sz.x * 1.5f, k.sheenHeight), Fx.Hdr(k.waterline, 0), FxMat.Add(1f));
            var line = KindsBKit.Child(g.rt, null, Vector2.zero, new Vector2(sz.x, k.waterlineThick), Fx.Hdr(k.waterline, 0), FxMat.Alpha());
            Color sea = k.sea, lineC = k.waterline; float level = k.fillLevel, aMax = k.fillAlpha, lineA = k.waterlineAlpha, sheenA = k.sheenAlpha;
            g.tick = (it, p) =>
            {
                float rise = Ease.OutCubic(Ease.Win(p, 0, 0.25f));
                float fade = 1 - Ease.InQuad(Ease.Win(p, 0.55f, 1));
                float h = sz.y * level * rise;
                water.rectTransform.sizeDelta = new Vector2(sz.x, h);
                water.color = Fx.Hdr(sea, aMax * fade);
                float y = -sz.y / 2 + h + Mathf.Sin(it.age * 18f) * 4f;
                line.rectTransform.anchoredPosition = new Vector2(0, y);
                line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(it.age * 11f) * 2.5f);
                line.color = Fx.Hdr(lineC, rise > 0.02f ? lineA * fade : 0);
                sheen.rectTransform.anchoredPosition = new Vector2(0, y);
                sheen.color = Fx.Hdr(lineC, sheenA * fade * rise);
            };
        }

        /// <summary>
        /// A soft dark disc under card i's heal number while it shows (the number is on the Numbers layer above this one),
        /// so the green reads on the blue water. Follows the number's own hold, rise and fade from DamageNumbersTuning.
        /// The number pops when the shown bar's hold ends, about 0.03 s after the wave reaches the card. Real time.
        /// </summary>
        static void NumberBacking(HealXTuning k, int i)
        {
            var S = FxStage.I; if (S == null) return;
            var dn = Tuning<DamageNumbersTuning>.I; var h = dn.heal;
            var at = HeroesFx.Card(i) + h.offset;
            float life = h.life, rise = h.rise, hold = Mathf.Max(dn.minHold, life - dn.fadeTime);
            Color col = k.numberBacking; float aMax = k.numberBackingAlpha;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), at, k.numberBackingSize, Fx.Hdr(col, 0), FxMat.Alpha(), life, (it, p) =>
            {
                float out01 = Mathf.Clamp01((it.age - hold) / Mathf.Max(0.01f, life - hold));
                it.rt.anchoredPosition = at + new Vector2(0, rise * Ease.OutQuad(out01));
                it.img.color = Fx.Hdr(col, aMax * (1 - out01));
            }, 0.03f, true);
        }

        /// <summary>A crescent of water cutting across a point: sweeps wider along its bulge and fades. Real time.</summary>
        static void Cut(HealXTuning k, Vector2 at, float rot, Vector2 size, float life, float delay)
        {
            var S = FxStage.I; if (S == null) return;
            var dir = (Vector2)(Quaternion.Euler(0, 0, rot) * Vector2.up);
            var blade = Blade(k);
            if (blade != null)
            {
                // the painted wave washes across the boss along the cut's length, crest first, growing as it goes, soft at
                // both ends
                float ba = k.bladeAlpha, len0 = size.x * k.bladeScale, asp = blade.rect.height / Mathf.Max(1f, blade.rect.width);
                var along = (Vector2)(Quaternion.Euler(0, 0, rot) * Vector2.right);
                bool mirror = along.x < 0;
                S.Sprite(FxLayer.Impact, blade, at, Vector2.one, Fx.Hdr(Color.white, 0), FxMat.Add(k.bladeBright), life, (it, p) =>
                {
                    float grow = Ease.OutCubic(Ease.Win(p, 0, 0.5f)), len = len0 * (0.6f + 0.5f * grow);
                    it.rt.anchoredPosition = at + dir * 40 * grow + along * (-90 + 180 * grow);
                    it.rt.sizeDelta = new Vector2(len, len * asp);
                    PointAlong(it.rt, rot, mirror);
                    it.img.color = Fx.Hdr(Color.white, ba * Ease.Bump(p, 0.15f));
                }, delay, true);
                return;
            }
            Color bodyC = k.crescentBody, foamC = k.crescentFoam; float bodyA = k.crescentBodyAlpha, foamB = k.crescentFoamBright, foamA = k.crescentFoamAlpha;
            // a solid blue body with foam only on its inner edge, both on the same transform
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), at, size, Fx.Hdr(bodyC, 0), FxMat.Alpha(), life, (it, p) =>
            {
                float grow = Ease.OutCubic(Ease.Win(p, 0, 0.4f));
                it.rt.anchoredPosition = at + dir * 90 * grow;
                it.rt.sizeDelta = new Vector2(size.x * (0.55f + 0.6f * grow), size.y);
                it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                it.img.color = Fx.Hdr(bodyC, bodyA * Ease.Bump(p, 0.12f));
            }, delay, true);
            S.Sprite(FxLayer.Impact, HealXSig.CrescentFoam, at, size, Fx.Hdr(foamC, 0), FxMat.Alpha(foamB), life, (it, p) =>
            {
                float grow = Ease.OutCubic(Ease.Win(p, 0, 0.4f));
                it.rt.anchoredPosition = at + dir * 90 * grow;
                it.rt.sizeDelta = new Vector2(size.x * (0.55f + 0.6f * grow), size.y);
                it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                it.img.color = Fx.Hdr(foamC, foamA * Ease.Bump(p, 0.12f));
            }, delay, true);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var k = Tuning<HealXTuning>.I;
            int count = sp != null ? sp.Int("n") : n;
            if (count <= 0) count = n;

            // a light Tide hit on the boss: one beat of fill frame, then the crescent cuts across it
            var at = s.Boss;
            Fx.ImpactFrame(s.shadow, at, k.foam, s.BossTargets, 1, false, 0.6f, kit: true);
            s.S.Shake(2, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.5f);
            // two cuts, tilted like the crescent that arrived but flatter, the second a beat later and lower
            Cut(k, at, cutAngle * 0.6f - 8, k.slashSize, k.slashLife, 0);
            Cut(k, at + new Vector2(0, -70), cutAngle * 0.6f + 14, k.slashSize * 0.72f, k.slashLife * 0.9f, 0.06f);
            Fx.Glow(FxLayer.Impact, at, k.sea, 780, 0.45f, 1.6f, 0, 0.2f);    // the boss is drenched blue for a moment
            // a light blue glow, not white, so the boss and its damage number still read through it
            Fx.Glow(FxLayer.Impact, at, k.bossFlash, 420, 0.22f, 1.2f);
            // no ring round the boss: at 360 px it drew a thin cyan code circle round the number, and at 200 it turns into the
            // thick ring sprite hugging the number; the wave and the cuts already land the hit
            var spray = Fx.Sparks(k.foam, k.sea); spray.count = 18; spray.gravity = 1400; spray.shape = FxShape.Dot; spray.stretch = true; spray.speedMax = 1000;
            Fx.Emit(FxLayer.Impact, at, spray);
            var drops = new FxBurst { count = k.bossDrops, lifeMin = 0.5f, lifeMax = 0.9f, speedMin = 150, speedMax = 450, sizeMin = 10, sizeMax = 20, radius = 160, angle = 90, arc = 140, gravity = 1800, shape = FxShape.Dot, stretch = true, stretchScale = 0.05f, intensity = 2.2f }.Cols(k.foam, k.sea);
            Fx.Emit(FxLayer.Impact, at + new Vector2(0, -40), drops);

            var g = s.G;
            if (n > 0 && count > 0)
            {
                // the heal shows on each card as the wave reaches it: hold the shown bar (and its + number) until then
                for (int i = 0; i < g.team.Length && i < washAt.Length; i++)
                    if (KindsBKit.Standing(g, i)) s.fx.HoldHero(i, s.Real(0.9f, Mathf.Max(0.9f, washAt[i])) + 0.03f);
                return;
            }
            // no Tide gems: nothing to carry, so only a thin ripple on each card shows the cast
            for (int i = 0; i < g.team.Length; i++)
                if (KindsBKit.Standing(g, i)) Fx.Ring(FxLayer.Impact, HeroesFx.Card(i) + new Vector2(0, 60), k.foam, 30, 150, 0.4f, 2.5f, true, 0.03f * Mathf.Abs(i - s.slot));
        }

        public override float ResultShotDelay => 0.1f;
    }
}
