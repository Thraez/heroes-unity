using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Mirel's band (build plan A): drops swirl into the conch while the power builds. The hand-off is the storyboard's own
    /// for Undertow, so it is left out there and kept for her other kind (wash), which still starts at her in the row.
    /// </summary>
    public sealed class MirelBand : HeroBand
    {
        public override string Slug => "mirel-tidecall";

        public override void PropTrail(CineShot s)
        {
            var k = Tuning<HealXTuning>.I;
            if (s.Calm) { KindsBKit.PropGlow(s, "conch", k.sea, k.conchGlow, 0.3f, 0.55f); return; }
            var b = KindsBKit.Burst(k.conchPull); b.orbit = k.conchSwirl;
            s.Gather(s.PropLayer, "conch", b, k.conchRadius, k.blowAt);   // in until she blows, then out
        }

        public override void HandOff(CineShot s) { if (s.kind != "swell" && s.kind != "healx" && s.kind != "hightide") base.HandOff(s); }
    }

    /// <summary>
    /// healx (Mirel Tidecall, Undertow), also the cast of swell. Build plan A, 15 Dec.
    /// Wind-up: every Tide gem on the board lifts a glassy teardrop that bobs and swells under a deep-sea vignette, and
    /// drops swirl into the conch in the band (<see cref="MirelBand"/>). She blows (0.5): a fan of foam leaves the conch and
    /// a painted wave crosses the band as it shuts.
    /// Release (0.62): the water blade (the painted tide-crescent) leaves the conch of her figure in the row (CineShot.Launch) for the boss with one
    /// trail of drops behind it. Nothing else flies until it has hit.
    /// Impact (0.9): a light Tide hit (IF 1, S2, H1): the blade goes on through the boss as one solid crescent, heavy drops, foam.
    /// Result: each droplet streams in an arc to a hero (0.9 to 0.99), then a wave rolls behind the figures along the row, left to right (the bottom of the hero's -fx plate over a
    /// code-drawn body), with the painted tide-wash along the ledge in front and foam and drops thrown off the crest. Each hero
    /// it reaches lifts a little, turns sea blue for half a second and shows its heal number then (the shown bar is held
    /// until the wave gets there). A few bubbles rise off the ledge after.
    /// With no Tide gems there is the conch, the blade and the hit, and nothing on the row.
    /// Reduced motion: the conch glows, the gems glimmer, the path to the boss is a line that brightens, and a still
    /// waterline fades in low across the row with the heal numbers landing on it in turn.
    /// Everything before the hit runs on the cutscene timeline, so it fits the fast and the full cutscene alike.
    /// </summary>
    public sealed class HealX : AbilityFx
    {
        public override string Kind => "healx";
        /// <summary>Only the conch, the blade and the hit: no drops off the board and no wave along the row (High Tide has its own).</summary>
        public bool Dry;
        readonly List<int> cells = new List<int>();
        readonly List<int> landSlots = new List<int>();
        readonly float[] washAt = new float[5];
        int n;
        Vector2 bladeAt;  // where the blade is, for the trail behind it
        float cutAngle;   // the crescent's angle as it reaches the boss, so the cut across the boss lines up with it

        static Vector2 Bez(Vector2 a, Vector2 b, Vector2 c, float u) { float v = 1 - u; return v * v * a + 2 * v * u * b + u * u * c; }
        static Vector2 BezD(Vector2 a, Vector2 b, Vector2 c, float u) => 2 * (1 - u) * (b - a) + 2 * u * (c - b);
        static float Angle(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        /// <summary>Accelerating travel along a path: slow off the mark, fast into the target.</summary>
        static float Travel(float w) => Ease.InQuad(w) * 0.5f + w * 0.5f;

        /// <summary>The painted wave blade with soft ends, or null (no file, or painted water off): then the code crescent draws.</summary>
        static Sprite Blade(HealXTuning k) => k.paintedWater ? HealXSig.Blade(k.bladeSoftTail, k.bladeSoftLead, k.bladeSoftEdge) : null;

        /// <summary>The painted tide-crescent, her blade, or null without it: then the wave blade draws.</summary>
        static Sprite Crescent(HealXTuning k) => k.paintedWater ? FxArt.Pick("tide-crescent") : null;
        static bool Washes(HealXTuning k) => k.paintedWater && FxArt.Usable("tide-wash");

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
            for (int j = 0; j < g.gems.Length && j < FightLayout.Cells && !Dry; j++) if (g.gems[j] == s.c) cells.Add(j);
            n = cells.Count;
            for (int i = 0; i < washAt.Length; i++) washAt[i] = FrontTime(k, HeroesFx.Card(i).x);

            var targets = new List<int>();
            for (int i = 0; i < g.team.Length; i++) if (KindsBKit.Standing(g, i)) targets.Add(i);
            if (targets.Count == 0) targets.Add(s.slot);
            if (s.Calm) return;   // nothing flies: Tick shows the gems, the path and the waterline

            for (int i = 0; i < cells.Count; i++)
            {
                int tgt = targets[i % targets.Count];
                if (!landSlots.Contains(tgt)) landSlots.Add(tgt);
                BuildDroplet(s, k, i, cells[i], HeroesFx.Card(tgt) + new Vector2(Fx.Rand(-45, 45), Fx.Rand(-40, 20)));   // the chest, under the face
            }
            if (n > 0) { BuildWave(s, k); BuildCrest(s, k); }
        }

        /// <summary>One droplet: it bobs over its gem until the blade has hit, then streams to a hero as one painted tide-stream.
        /// Without that file: a halo, the teardrop head and a tail of smaller drops that only show in flight.</summary>
        void BuildDroplet(CineShot s, HealXTuning k, int i, int cell, Vector2 land)
        {
            var home = HeroesFx.Cell(cell);
            float ph = i * 0.73f, lag0 = 0.02f * (cell % 5);
            var p0 = home + new Vector2(0, k.liftHeight);
            float side = home.x < 540 ? -1 : home.x > 540 ? 1 : (i % 2 == 0 ? -1 : 1);
            var p1 = (p0 + land) * 0.5f + new Vector2(side * k.arcBow, k.arcLift);
            float start = k.streamAt + 0.004f * (i % 5);
            float liftAt = k.liftAt + lag0, liftDone = k.liftDone, lift = k.liftHeight, d0 = k.dropStart, dg = k.dropGrow, sw = k.dropSwell;
            float release = start, landAt = k.landAt, streamSize = k.streamSize, haloScale = k.haloScale, haloAlpha = k.haloAlpha;
            float full = (d0 + dg) * (1 + sw);

            // where a droplet is at timeline t: position, size, rotation (tip trails the motion) and alpha
            bool State(float t, out Vector2 pos, out float size, out float rot, out float a)
            {
                if (t < release)
                {
                    float up = Ease.OutCubic(Ease.Win(t, liftAt, liftDone));
                    float bob = Mathf.Sin(t * 9f + ph) * 8f * up;
                    pos = home + new Vector2(0, lift * up + bob);
                    size = (d0 + dg * up) * (1 + sw * Ease.Win(t, 0.4f, k.releaseAt));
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

            var drop = k.paintedWater ? FxArt.Pick("tide-drop", i) : null; var stream = k.paintedWater ? FxArt.Pick("tide-stream") : null;
            if (drop != null && stream != null)
            {
                // waiting: one painted drop on the board's own layer, so it lies under the band and the ability's name
                s.Own(s.S.Sprite(FxLayer.BoardFx, drop, home, Vector2.one, Fx.Hdr(Color.white, 0), FxMat.Alpha(k.paintDropBright), 9f, (it, p) =>
                {
                    bool on = State(s.t, out var pos, out var size, out var rot, out var a) && s.t < start;
                    it.rt.anchoredPosition = pos; it.rt.sizeDelta = Vector2.one * size * k.paintDropScale; it.rt.localRotation = Quaternion.Euler(0, 0, rot);
                    it.img.color = Fx.Hdr(Color.white, on ? k.paintDropAlpha * a : 0);
                }, 0, true));
                // flying: one stream, head first along its path, drawn out of the gem and poured into the hero
                float thin = 1 / FxArt.Aspect("tide-stream");
                var st = s.Own(s.S.Sprite(FxLayer.Impact, stream, p0, Vector2.one, new Color(1, 1, 1, 0), FxMat.Alpha(), 9f, (it, p) =>
                {
                    float w = Ease.Win(s.t, start, landAt), u = Travel(w); bool on = s.t >= start && s.t < landAt;
                    float len = k.streamArtLong * Mathf.Min(1, 0.35f + u * 2);
                    it.rt.anchoredPosition = Bez(p0, p1, land, u); it.rt.sizeDelta = new Vector2(len, len * thin);
                    it.rt.localRotation = Quaternion.Euler(0, 0, Angle(BezD(p0, p1, land, u)));
                    it.img.color = new Color(1, 1, 1, on ? Mathf.Min(1, w * 8) : 0);
                }, 0, true));
                st.rt.pivot = new Vector2(0.9f, 0.5f);   // its head is at the right end
                return;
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

        /// <summary>The water blade: leaves the conch of her figure in the row at bladeFrom and reaches the boss on the hit, one trail of drops behind it.
        /// Built at the release.</summary>
        void BuildCrescent(CineShot s, HealXTuning k)
        {
            var c0 = s.Launch;
            var c2 = s.Boss + new Vector2(0, -40);
            float side = s.slot <= 2 ? -1 : 1;
            var c1 = (c0 + c2) * 0.5f + new Vector2(side * k.crescentBow, 0);
            cutAngle = Angle(BezD(c0, c1, c2, 1)) - 90;
            float from = k.bladeFrom, hit = 0.9f;
            bladeAt = c0;
            s.Trail(FxLayer.Impact, () => { if (s.t >= from && s.t < hit) bladeAt = Bez(c0, c1, c2, Travel(Ease.Win(s.t, from, hit))); return bladeAt; }, HeroBand.Recipe(k.bladeTrail), hit);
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

            // painted: the crescent itself, its back (+x) leading, cut out so it stays blue over anything bright
            var moon = Crescent(k);
            if (moon != null)
            {
                float thin = 1 / FxArt.Aspect("tide-crescent"); bool flip = Mathf.Cos((cutAngle + 90) * Mathf.Deg2Rad) < 0;
                s.Own(s.S.Sprite(FxLayer.Impact, moon, c0, Vector2.one, new Color(1, 1, 1, 0), FxMat.Alpha(), 9f, (it, p) =>
                {
                    bool on = State(s.t, out var pos, out _, out var rot, out var a);
                    float len = Mathf.Lerp(k.crescentArt.x, k.crescentArt.y, Travel(Ease.Win(s.t, from, hit)));
                    it.rt.anchoredPosition = pos; it.rt.sizeDelta = new Vector2(len, len * thin);
                    PointAlong(it.rt, rot + 90, flip);
                    it.img.color = new Color(1, 1, 1, on ? a : 0);
                }, 0, true));
                return;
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
            // behind the figures, so it never hides a face or a heal number; the crest in front is BuildCrest
            var grp = s.Own(s.fx.BehindFigures(s.S.Group(FxLayer.Impact, new Vector2(k.waveFromX, k.waveY), 9f, null, 0, true)));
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
                // foam on the soft leading edge, drawn over the painted wave; the painted tide-wash in front stands in for it
                if (!Washes(k)) crest = KindsBKit.Child(grp.rt, null, new Vector2(-W / 2, by), new Vector2(W, bh), Fx.Hdr(k.crestColor, 0), FxMat.Alpha(k.crestBright));
                if (crest != null) crest.sprite = HealXSig.WaveFoamShaped(slant, feather, 0, k.edgeFoamPx / Mathf.Max(1f, W));
            }
            else
            {
                crest = KindsBKit.Child(grp.rt, null, new Vector2(-W / 2, by), new Vector2(W, bh), Fx.Hdr(k.crestColor, 0), FxMat.Alpha(k.crestBright));
                crest.sprite = HealXSig.WaveFoamShaped(slant, feather, k.crestPx / Mathf.Max(1f, bh), 0);
            }

            float at = k.waveAt, end = k.waveEnd, fadeLen = k.waveFade, y0 = k.waveY;
            float bodyA = plate != null ? k.bodyUnderPlate : k.bodyAlpha, plateA = k.plateAlpha, crestA = plate != null ? k.edgeFoamAlpha : k.crestAlpha;
            Color crestC = k.crestColor;
            grp.tick = (it, p) =>
            {
                float t = s.t;
                float a = t < at ? 0 : Ease.Win(t, at, at + 0.03f) * (1 - Ease.InQuad(Ease.Win(t, end - fadeLen, end)));
                it.rt.anchoredPosition = new Vector2(FrontX(k, t), y0 + Mathf.Sin(t * 20f) * 6f);
                body.color = Fx.Hdr(bodyC, bodyA * a);
                if (paint != null) paint.color = new Color(1, 1, 1, plateA * a);
                if (crest != null) crest.color = Fx.Hdr(crestC, crestA * a);
            };
        }

        /// <summary>
        /// The part of the wave in front of the figures: the painted tide-wash, rolling along the ledge with its flat base on
        /// it, soft at both ends and under every face. Without the file: a thin line of foam whose top runs at chest height.
        /// The spray comes off its front (<see cref="CrestSpray"/>).
        /// </summary>
        void BuildCrest(CineShot s, HealXTuning k)
        {
            if (Washes(k))
            {
                float long0 = Mathf.Max(1, k.frontWash.x), tall = k.frontWash.y, tile = tall * FxArt.Aspect("tide-wash");
                var grp = s.Own(s.S.Group(FxLayer.Impact, new Vector2(k.waveFromX, HeroesFx.CardFeet(0).y), 9f, null, 0, true));
                var mesh = ShieldMesh.Make(grp.rt, FxMat.Alpha(), FxArt.Tex("tide-wash")); float roll = 0;
                mesh.build = vh =>
                {
                    const int cols = 20;
                    for (int i = 0; i <= cols; i++)
                    {
                        float e = (float)i / cols;   // 0 the back end, 1 the front
                        float a = Mathf.SmoothStep(0, 1, e / Mathf.Max(0.01f, k.frontWashFade.y)) * Mathf.SmoothStep(0, 1, (1 - e) / Mathf.Max(0.01f, k.frontWashFade.x));
                        float x = (e - 1) * long0, uu = x / Mathf.Max(1, tile) - roll, high = tall * (0.75f + 0.25f * a);
                        vh.AddVert(new Vector3(x, 0), new Color(1, 1, 1, a), new Vector4(uu, 0.01f)); vh.AddVert(new Vector3(x, high), new Color(1, 1, 1, a), new Vector4(uu, 0.99f));
                        if (i == 0) continue;
                        int v = i * 2; vh.AddTriangle(v - 2, v - 1, v + 1); vh.AddTriangle(v - 2, v + 1, v);
                    }
                };
                grp.tick = (it, p) =>
                {
                    float a = s.t < k.waveAt ? 0 : Ease.Win(s.t, k.waveAt, k.waveAt + 0.03f) * (1 - Ease.InQuad(Ease.Win(s.t, k.waveEnd - k.waveFade, k.waveEnd)));
                    it.rt.anchoredPosition = new Vector2(FrontX(k, s.t), HeroesFx.CardFeet(0).y);
                    roll = Mathf.Max(0, s.t - k.waveAt) * k.frontWashRoll; mesh.SetVerticesDirty();
                    mesh.color = new Color(1, 1, 1, a);
                };
                grp.rt.SetAsFirstSibling();
                return;
            }
            float foot = HeroesFx.CardFeet(0).y, chest = HeroesFx.Card(0).y, W = Mathf.Max(1, k.frontCrestLong);
            float H = Mathf.Max(1, (chest - foot) / 0.86f), slant = Mathf.Tan(Mathf.Clamp(k.waveSlant, 0, 60) * Mathf.Deg2Rad) * H / W;   // the wave's top sits 0.86 up its sprite
            var foam = s.Own(s.S.Sprite(FxLayer.Impact, HealXSig.WaveFoamShaped(slant, k.waveFeatherPx / W, k.frontCrestPx / H, k.frontCrestPx * 1.4f / W), new Vector2(k.waveFromX, foot + H / 2), new Vector2(W, H), Fx.Hdr(k.crestColor, 0), FxMat.Alpha(k.crestBright), 9f, (it, p) =>
            {
                float a = s.t < k.waveAt ? 0 : Ease.Win(s.t, k.waveAt, k.waveAt + 0.03f) * (1 - Ease.InQuad(Ease.Win(s.t, k.waveEnd - k.waveFade, k.waveEnd)));
                it.rt.anchoredPosition = new Vector2(FrontX(k, s.t) - W / 2, foot + H / 2 + Mathf.Sin(s.t * 20f) * 4f);
                it.img.color = Fx.Hdr(k.crestColor, k.frontCrestAlpha * a);
            }, 0, true));
            foam.rt.SetAsFirstSibling();
        }

        /// <summary>The spray that rides the crest from the left edge until it has left the screen.</summary>
        static void CrestSpray(CineShot s, HealXTuning k)
        {
            bool wash = Washes(k); float foot = HeroesFx.CardFeet(0).y;
            float chest = wash ? foot + k.frontWash.y * 0.8f : HeroesFx.Card(0).y, back = wash ? k.frontWash.x * k.frontWashFade.x : Mathf.Tan(Mathf.Clamp(k.waveSlant, 0, 60) * Mathf.Deg2Rad) * (chest - foot), until = FrontTime(k, s.S.size.x + 60);
            Vector2 At() => new Vector2(FrontX(k, s.t) - back, chest);
            var foam = HeroBand.Recipe(k.crestFoam); foam.gravity = k.crestFoamFall;
            var drops = HeroBand.Recipe(k.crestDrops); drops.gravity = k.crestDropsFall;   // low enough that no drop climbs to a face
            s.Trail(FxLayer.Impact, At, foam, until); s.Trail(FxLayer.Impact, At, drops, until);
        }

        /// <summary>She blows: foam fans out of the conch in the big picture toward the boss, and a painted wave crosses the band. Both are
        /// gone by the time the band is shut: the big conch is over another hero's place in the row.</summary>
        static void Blow(CineShot s, HealXTuning k)
        {
            var d = s.Boss - s.Prop("conch");
            var b = KindsBKit.Burst(k.blowFoam); b.angle = Angle(d); b.drag = 0.08f; b.shrink = false; b.sizeGrow = 1.4f;
            // the foam lives on the real clock, so it stops early enough for the last of it to fade with the band
            var shut = s.BandShut;
            float stop = s.Before(shut.y, k.blowFoam.life.y);
            if (stop > s.t) s.Trail(FxLayer.CineFront, () => s.Prop("conch"), b, stop);
            if (s.band == null) return;
            var wave = FxArt.Pick("tide-wave"); bool painted = wave != null;
            var c = Tuning<CutsceneTuning>.I; float rise = Mathf.Tan(c.bandRot * Mathf.Deg2Rad);
            Vector2 size = k.bandWave; float from = k.bandWaveAt.x, to = k.bandWaveAt.y, out0 = size.x * 0.6f;
            var col = painted ? Color.white : k.sea;
            var it0 = s.Own(s.S.Sprite(FxLayer.CineFront, painted ? wave : HealXSig.WaveBody, new Vector2(-out0, c.bandCentre.y), size, Fx.Hdr(col, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float u = s.Win(from, to), x = Mathf.Lerp(-out0, s.S.size.x + out0, u);
                it.rt.anchoredPosition = new Vector2(x, c.bandCentre.y + (x - c.bandCentre.x) * rise);
                it.img.color = Fx.Hdr(col, u <= 0 || u >= 1 ? 0 : k.bandWaveAlpha * (1 - s.Win(shut.x, shut.y)));
            }, 0, true));
            it0.rt.localRotation = Quaternion.Euler(0, 0, c.bandRot);
        }

        /// <summary>Reduced motion: a waterline that fades in low across the row, just under where the heal numbers land.</summary>
        static void Waterline(CineShot s, HealXTuning k)
        {
            float y = HeroesFx.Card(0).y + Tuning<DamageNumbersTuning>.I.heal.offset.y - k.stillLine.x;
            float life = s.Real(k.waveAt, 1.2f) + 0.5f, w = s.S.size.x;
            void Line(Sprite sp, float thick, Color col, float a, Material m) =>
                s.S.Sprite(FxLayer.Impact, sp, new Vector2(w / 2, y), new Vector2(w * 1.1f, thick), Fx.Hdr(col, 0), m, life, (it, p) =>
                    it.img.color = Fx.Hdr(col, a * Ease.Win(p, 0, 0.2f) * (1 - Ease.Win(p, 0.7f, 1))), 0, true);
            Line(FxTex.Get(FxShape.Glow), k.stillLine.y, k.sea, 0.5f, FxMat.Alpha());
            Line(null, k.waterlineThick, k.waterline, k.waterlineAlpha, FxMat.Alpha());
        }

        public override void Tick(CineShot s)
        {
            var k = Tuning<HealXTuning>.I;
            if (s.t >= k.liftAt && s.t < k.releaseAt) s.S.vignetteColor = Color.Lerp(Color.black, k.sea * 0.45f, s.Win(k.liftAt, k.liftDone));
            if (s.At(k.liftAt + 0.02f, "lift"))
            {
                // one small splash for all the gems as their droplets lift; with Reduced motion the gems only glimmer
                var at = new List<Vector2>(); foreach (int j in cells) at.Add(HeroesFx.Cell(j));
                var b = KindsBKit.Burst(k.gemSplash, 700);
                if (s.Calm) { b.gravity = 0; b.speedMin = b.speedMax = 0; b.fadeIn = 0.3f; b.upright = true; b.lifeMin = b.lifeMax = s.Real(k.liftAt, 0.62f); b.count = 1; }
                s.EmitAt(FxLayer.Impact, at, b, 24);
            }
            if (s.At(0.3f, "hum") && n > 0) s.fx.CardGlow(s.slot, 0.6f);   // the caster's card answers the board
            if (!s.Calm && s.At(k.blowAt, "blow")) Blow(s, k);
            if (s.At(k.bladeFrom, "blade"))
            {
                if (s.Calm) KindsBKit.PathLine(s, s.Launch, s.Boss, k.sea, k.bladeFrom, 0.9f, k.calmLine); else BuildCrescent(s, k);
            }
            if (!s.Calm && landSlots.Count > 0 && s.At(k.landAt, "land"))
            {
                // the streams land on the heroes' chests together: the water breaks behind each figure, its drops fly up and
                // fall in front, and a ring runs out at each hero's feet
                var at = new List<Vector2>(); foreach (int slot in landSlots) at.Add(HeroesFx.Card(slot));
                ElementFx.WaterAt(at, k.landBreak.x, s.fx, false, 0, k.landBreak.y);
                foreach (int slot in landSlots) ElementFx.Ripple(FxLayer.Impact, HeroesFx.CardFeet(slot) + Vector2.up * 6, k.landBreak.x * 0.8f, 0.12f);
            }
            if (n > 0 && s.At(k.waveAt, "crest")) { if (s.Calm) Waterline(s, k); else CrestSpray(s, k); }
            // after: a few bubbles off the ledge, one system; it outlives the shot
            if (n > 0 && !s.Fast && !s.Calm && s.At(k.calmAt, "bubbles"))
            {
                var b = KindsBKit.Burst(k.ledgeBubbles, -30); b.shape = FxShape.RingThin; b.Art("tide-bubble", 1.2f); b.box = new Vector2(s.S.size.x - 120, 24); b.fadeIn = 0.2f; b.shrink = false; b.noise = 12;
                Fx.Emit(FxLayer.Impact, new Vector2(s.S.size.x / 2, HeroesFx.CardFeet(0).y + 20), s.Ruled(b));
            }
            if (n > 0)
            {
                var g = s.G;
                for (int i = 0; i < g.team.Length && i < washAt.Length; i++)
                    if (s.At(washAt[i], "wash" + i) && KindsBKit.Standing(g, i)) Wash(s, k, i);
            }
        }

        /// <summary>The wave reaches standing hero i: it lifts a little, goes sea blue for a moment, and shows its heal.</summary>
        internal static void Wash(CineShot s, HealXTuning k, int i, float tint = 1)
        {
            var c = HeroesFx.Card(i);
            s.fx.Nudge(i, new Vector2(0, k.washLift.x), k.washLift.y);
            if (k.fillAlpha > 0) Fill(k, i);
            if (k.figureTintAlpha > 0)
                s.fx.FigureGlow(i, Fx.Hdr(k.sea, k.figureTintAlpha * tint), k.tintLife, p => Ease.OutCubic(Ease.Win(p, 0, 0.25f)) * (1 - Ease.InQuad(Ease.Win(p, 0.5f, 1))));
            // a few small plus glyphs beside the heal number (left, right, left...), clear of the name at the top
            // where the sheet is there, sea-green light rises behind the figure and the drawn glyphs stay away
            int plus = s.Calm || HeroHits.Behind(HeroHits.Looks.mirelHealed, s.fx, i, 0, i % 2 == 1) ? 0 : Mathf.Clamp(k.plusCount, 0, Mathf.Max(0, k.plusMax));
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
            var moon = Crescent(k);
            if (moon != null)
            {
                // the painted crescent goes on through the boss the way it flew, growing as it fades
                float len0 = k.crescentArt.y, thin = 1 / FxArt.Aspect("tide-crescent"); bool flip = dir.x < 0;
                S.Sprite(FxLayer.Impact, moon, at, Vector2.one, new Color(1, 1, 1, 0), FxMat.Alpha(), life, (it, p) =>
                {
                    float go = Ease.OutCubic(p), len = len0 * (1 + 0.25f * go);
                    it.rt.anchoredPosition = at + dir * 130 * go; it.rt.sizeDelta = new Vector2(len, len * thin);
                    PointAlong(it.rt, rot + 90, flip);
                    it.img.color = new Color(1, 1, 1, 1 - Ease.InQuad(Ease.Win(p, k.cutSolid, 1)));   // one solid blade, then gone
                }, delay, true);
                return;
            }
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

            // a light Tide hit on the boss: one beat of fill frame, the blade washes over it, one painted splash where it
            // lands, heavy drops that fall and slower foam. No ring, no second cut, no sparks: four layers hid the boss
            var at = s.Boss;
            float way = cutAngle + 90; var dir = new Vector2(Mathf.Cos(way * Mathf.Deg2Rad), Mathf.Sin(way * Mathf.Deg2Rad));
            if (s.Calm) { way = Angle(at - s.Launch); dir = Vector2.up; }
            // one frame that only darkens a little and leaves the boss itself drawn: the heroes are who this is for
            Fx.ImpactFrame(s.shadow, at, k.foam, s.BossTargets, 1, false, k.frameFill, kit: true, silhouette: false);
            s.S.Shake(2, dir); s.S.HitStop(1); s.S.PostPulse(0.5f);
            KindsBKit.PushBoss(s, dir, k.bossPush, 0.35f);
            bool burst = HeroHits.Play(HeroHits.Looks.mirel, at, dir);   // the water breaks on the boss; her blade goes on through it
            if (!s.Calm) Cut(k, at, Crescent(k) != null ? cutAngle : cutAngle * 0.6f - 8, k.slashSize, k.cutLife, 0);
            // the painted crescent is the mark itself; a second arc over it read as a pair of claws
            if (!burst && (s.Calm || Crescent(k) == null)) KindsBKit.Contact(s, "fx-contact-arc", 0, 3, at - dir * k.contactBack, way, k.contactSize, k.sea, k.contactLife, k.contactBright, k.contactHold);
            Fx.Glow(FxLayer.Impact, at, k.bossFlash, 420, 0.22f, 1.2f);   // light blue, so the boss and its number read through it
            var drops = KindsBKit.Burst(k.hitDrops, 2300); drops.radius = 90;
            Fx.Emit(FxLayer.Impact, at, s.Ruled(drops));
            var foam = KindsBKit.Burst(k.hitFoam, 420); foam.radius = 110; foam.drag = 0.06f; foam.shrink = false; foam.sizeGrow = 1.3f;
            if (!burst) Fx.Emit(FxLayer.Impact, at, s.Ruled(foam));

            var g = s.G;
            if (n > 0 && count > 0)
            {
                // the heal shows on each card as the wave reaches it: hold the shown bar (and its + number) until then
                for (int i = 0; i < g.team.Length && i < washAt.Length; i++)
                    if (KindsBKit.Standing(g, i)) s.fx.HoldHero(i, s.Real(0.9f, Mathf.Max(0.9f, washAt[i])) + 0.03f);
            }
            // no Tide gems: the conch, the blade and the hit, and nothing to carry along the row
        }

        public override float ResultShotDelay => 0.1f;
    }
}
