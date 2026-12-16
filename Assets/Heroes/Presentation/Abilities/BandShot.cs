using System;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;
using Look = Heroes.Presentation.HeroHitTuning.Look;
using Shot = Heroes.Presentation.BandShotTuning.Shot;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Shared by the twelve heroes whose storyboards have no plates of their own. One painted piece leaves the prop of
    /// the caster's own figure in the row (<see cref="CineShot.Launch"/>) at 0.62, flies a bowed path with the element's particles left behind
    /// it, and reaches its target at 0.90, where <see cref="Mark"/> leaves one painted contact mark. Every step is placed
    /// from the story clock, so it is the same with full and Fast effects. Reduced motion shows the path as a line that
    /// brightens and the mark fading in; nothing flies. Numbers: BandShotTuning.
    /// </summary>
    static class BandShot
    {
        public const float Release = 0.62f, Hit = 0.9f;

        static Vector2 Bez(Vector2 a, Vector2 b, Vector2 c, float u) { float v = 1 - u; return v * v * a + 2 * v * u * b + u * u * c; }
        static float Deg(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;

        /// <summary>The middle point of a path that bows <paramref name="bow"/> px to the outer side of the screen.</summary>
        public static Vector2 Bend(Vector2 from, Vector2 to, float bow)
        {
            var d = to - from; if (d.sqrMagnitude < 1) return from;
            var n = Vector2.Perpendicular(d.normalized); var mid = (from + to) / 2;
            if ((mid.x >= 540) != (n.x >= 0)) n = -n;
            return mid + n * bow * 2;
        }

        /// <summary>The middle point of this piece's path: a high lob over the row when it has a lift, else the sideways bow.</summary>
        static Vector2 Middle(Vector2 from, Vector2 to, Shot k) => k.lift > 0 ? new Vector2((from.x + to.x) / 2, Mathf.Max(from.y, to.y) + k.lift) : Bend(from, to, k.bow);

        /// <summary>The way a piece is moving when it lands.</summary>
        public static Vector2 Arrive(Vector2 from, Vector2 to, float bow)
        {
            var d = to - Bend(from, to, bow); return d.sqrMagnitude < 1 ? Vector2.up : d.normalized;
        }

        /// <summary>The element's particles at <paramref name="rate"/> a second, or as a burst of that many with <paramref name="once"/>.</summary>
        public static FxBurst Wake(CineShot s, float rate, float size, bool once = false)
        {
            var b = HeroBand.Recipe(HeroBandTuning.Of(Tuning<HeroBandTuning>.I.trail, s.c));
            b.sizeMin *= size; b.sizeMax *= size; b.start = 0; b.radius = 16;
            if (once) { b.rate = 0; b.count = Mathf.RoundToInt(rate); b.real = true; b.speedMin = 90; b.speedMax = 320; b.arc = 360; } else b.rate = rate;
            return b;
        }

        /// <summary>Throws <paramref name="k"/> from the caster in the row to the boss. Call at the release.</summary>
        public static void ToBoss(CineShot s, Shot k) => Throw(s, k, s.Launch, s.Boss, Release, Hit);

        /// <summary>Throws a piece from one point to another between two story times, with its wake. The piece is gone at the hit.</summary>
        public static FxItem Throw(CineShot s, Shot k, Vector2 from, Vector2 to, float a, float b, bool puff = true)
        {
            var u = Tuning<BandShotTuning>.I;
            if (s.Calm) return KindsBKit.PathLine(s, from, to, s.core, a, b, u.calmLine);
            var mid = Middle(from, to, k);
            float At() { float q = s.Win(a, b); return 0.55f * q + 0.45f * q * q; }
            if (puff) s.Emit(FxLayer.Impact, from, Wake(s, u.puff, 1.2f, true));
            var live = s.Own(ElementFx.Body(FxLayer.Impact, s.c, () => Bez(from, mid, to, At()), k.width, s.Real(a, b)));   // under the piece
            if (k.wake > 0) s.Trail(FxLayer.Impact, () => Bez(from, mid, to, At()), ElementFx.Alive(Wake(s, k.wake * (live != null ? Tuning<ElementFxTuning>.I.wakeShare : 1), k.wakeSize)), b);
            var sp = FxArt.Pick(k.art, k.cell); if (sp == null) return null;
            float h = k.width / Mathf.Max(0.05f, FxArt.Aspect(k.art));
            var col = FxArt.Tintable(k.art) ? s.core : Color.white;
            Image heat = null;
            var piece = s.Own(s.S.Sprite(FxLayer.Impact, sp, from, new Vector2(k.width, h), Fx.Hdr(col, 0), FxArt.Additive(k.art) ? FxMat.Add(k.bright) : FxMat.Alpha(), 9f, (it, p) =>
            {
                float q = s.Win(a, b), e = At();
                var at = Bez(from, mid, to, e);
                var d = Bez(from, mid, to, Mathf.Min(1, e + 0.02f)) - Bez(from, mid, to, Mathf.Max(0, e - 0.02f));
                it.rt.anchoredPosition = at;
                it.rt.localRotation = Quaternion.Euler(0, 0, k.spin != 0 ? -Mathf.Sign(to.x - from.x + 0.01f) * k.spin * (s.t - a) : Deg(d) - k.facing);
                it.rt.localScale = Vector3.one * Mathf.Lerp(k.from, 1, Ease.OutCubic(Mathf.Clamp01(q / Mathf.Max(0.05f, k.grow))));
                float a1 = s.impacted ? 0 : Mathf.Clamp01(q * 14) * (1 - s.Win(b, b + 0.03f));
                it.img.color = Fx.Hdr(col, a1);
                if (heat != null) heat.color = Fx.Hdr(k.markTint, a1);
            }, 0, true));
            if (k.glow > 0 && (live == null || s.c != ElementFx.Fire))   // the flame lights a coal by itself
            {
                var soft = FxArt.Pick("fx-glow"); if (soft == null) soft = FxTex.Get(FxShape.Glow);
                var go = new GameObject("Heat", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)go.transform; rt.SetParent(piece.rt, false); rt.sizeDelta = Vector2.one * k.width * k.glow;
                heat = go.GetComponent<Image>(); heat.sprite = soft; heat.material = FxMat.Add(k.bright); heat.raycastTarget = false; heat.color = new Color(1, 1, 1, 0);
            }
            return piece;
        }

        /// <summary>The painted mark on the boss where the piece landed, turned the way it flew, and the boss giving way. Call from Impact.</summary>
        /// <param name="looks">The hero's own moving hit (HeroHitTuning); it stands in for the element's hit and the painted mark.</param>
        public static void Mark(CineShot s, Shot k, Look[] looks = null) { var at = s.Boss; Mark(s, k, at, Arrive(s.Launch, at, k.bow), looks); KindsBKit.PushBoss(s, Arrive(s.Launch, at, k.bow), Tuning<BandShotTuning>.I.push, 0.4f); }

        /// <summary>One painted mark, snapped open and fading. Real time, and it outlives the shot. Reduced motion: it fades in where it stands.</summary>
        public static void Mark(CineShot s, Shot k, Vector2 at, Vector2 dir, Look[] looks = null) { if (!HeroHits.Play(looks, at, dir)) Mark(k, at, dir, s.Calm, s.c); }

        /// <summary>The same for a hit that comes after the shot (Oska's built wave).</summary>
        /// <param name="c">The element whose moving hit opens under the mark; below 0: only the mark.</param>
        public static FxItem Mark(Shot k, Vector2 at, Vector2 dir, bool calm, int c = -1)
        {
            if (c >= 0)
            {
                var e = Tuning<ElementFxTuning>.I;
                ElementFx.Hit(c, at, Mathf.Clamp(k.markWidth * e.markHit.x, e.markHit.y, e.markHit.z), null, 0, false);
                if (k.mark == "ember-burst" && ElementFx.Live(ElementFx.Fire)) return null;   // the sheet is that burst, moving
            }
            var S = FxStage.I; var sp = FxArt.Pick(k.mark, k.markCell); if (S == null || sp == null) return null;
            var col = FxArt.Tintable(k.mark) ? k.markTint : Color.white;
            var size = new Vector2(k.markWidth, k.markWidth / Mathf.Max(0.05f, FxArt.Aspect(k.mark)));
            float deg = Deg(dir) + k.markTurn;
            // pieces are painted hitting to the right: flying left they are flipped, so the picture never hangs upside down
            bool flip = dir.x < -0.05f;
            var it0 = S.Sprite(FxLayer.Impact, sp, at, size, Fx.Hdr(col, 0), FxArt.Additive(k.mark) ? FxMat.Add(k.markBright) : FxMat.Alpha(), Tuning<BandShotTuning>.I.markLife, (it, p) =>
            {
                float open = calm ? 1 : 0.6f + 0.4f * Ease.OutCubic(Ease.Win(p, 0, 0.2f));
                it.rt.localScale = new Vector3(open, flip ? -open : open, 1);
                it.img.color = Fx.Hdr(col, calm ? Ease.Bump(p, 0.35f) : 1 - Ease.InQuad(Ease.Win(p, 0.45f, 1)));
            }, 0, true);
            it0.rt.localRotation = Quaternion.Euler(0, 0, deg);
            return it0;
        }

        /// <summary>
        /// After the hit: the element runs on to a hero as a stream of its particles, from <paramref name="from"/>, and opens
        /// one painted piece behind the figure where it lands. Real time, and it outlives the shot. Reduced motion: only the
        /// piece, fading in. <paramref name="land"/>: a moving sheet at the hero's feet in place of the painted piece.
        /// </summary>
        public static void Carry(CineShot s, Vector2 from, int slot, float bow, float delay, float travel, string art, int cell, float size, Look land = null)
        {
            var S = s.S; var fx = s.fx; bool calm = s.Calm;
            var to = HeroesFx.Card(slot);
            if (!calm)
            {
                var mid = Bend(from, to, bow); float begin = 0; var b = ElementFx.Alive(s.Ruled(Wake(s, 90 * Tuning<ElementFxTuning>.I.wakeShare, 1.2f)));
                b.trail = true; b.real = true; b.duration = travel;
                S.After(delay, () =>
                {
                    begin = FxClock.RealT;
                    Vector2 Now() => Bez(from, mid, to, Ease.InOutSine((FxClock.RealT - begin) / Mathf.Max(0.01f, travel)));
                    ElementFx.Body(FxLayer.Impact, s.c, Now, 60, travel);
                    Fx.Follow(Fx.Emit(FxLayer.Impact, from, b), Now);
                }, true);
            }
            if (land == null || !HeroHits.Behind(land, fx, slot, delay + (calm ? 0 : travel), slot % 2 == 1)) Open(fx, slot, art, cell, size, delay + (calm ? 0 : travel), calm);
        }

        /// <summary>A painted piece that runs between two points after the hit (a spark to a forged gem), then calls
        /// <paramref name="land"/>. Real time, and it outlives the shot. Reduced motion: only the landing.</summary>
        public static void Dart(FxLayer layer, Vector2 from, Vector2 to, float bow, float delay, float travel, string art, int cell, float size, Action land)
        {
            var S = FxStage.I; if (S == null) return;
            bool calm = S.feel != null && S.feel.reducedMotion; var sp = FxArt.Pick(art, cell);
            if (!calm && sp != null)
            {
                var mid = Bend(from, to, bow);
                S.Sprite(layer, sp, from, new Vector2(size, size / Mathf.Max(0.05f, FxArt.Aspect(art))), new Color(1, 1, 1, 0), FxArt.Additive(art) ? FxMat.Add(1.3f) : FxMat.Alpha(), travel, (it, p) =>
                {
                    it.rt.anchoredPosition = Bez(from, mid, to, 0.5f * p + 0.5f * p * p);
                    it.rt.localRotation = Quaternion.Euler(0, 0, -360 * p);
                    it.img.color = new Color(1, 1, 1, Mathf.Clamp01(p * 8));
                }, delay, true);
            }
            if (land != null) S.After(delay + travel, land, true);
        }

        /// <summary>One painted piece that opens at a point and fades; a sun flare or a fire burst plays its moving sheet instead. Real time.</summary>
        public static FxItem Burst(FxLayer layer, Vector2 at, string art, int cell, float width, float life, float turn = 0, float bright = 1.2f)
        {
            var S = FxStage.I; var sp = FxArt.Pick(art, cell); if (S == null || sp == null) return null;
            // the two big painted bursts move now: the sheet opens, curls and dies by itself
            var live = art == "sun-flare" ? ElementFx.Flash(layer, at, width, life, turn) : art == "ember-burst" ? ElementFx.Blaze(layer, at, width, life, turn) : null;
            if (live != null) return live;
            bool calm = S.feel != null && S.feel.reducedMotion;
            var it0 = S.Sprite(layer, sp, at, new Vector2(width, width / Mathf.Max(0.05f, FxArt.Aspect(art))), new Color(1, 1, 1, 0), FxArt.Additive(art) ? FxMat.Add(bright) : FxMat.Alpha(), life, (it, p) =>
            {
                it.rt.localScale = Vector3.one * (calm ? 1 : 0.55f + 0.45f * Ease.OutCubic(p * 2.5f));
                it.img.color = new Color(1, 1, 1, Ease.Win(p, 0, 0.1f) * (1 - Ease.InQuad(Ease.Win(p, 0.35f, 1))));
            }, 0, true);
            it0.rt.localRotation = Quaternion.Euler(0, 0, turn);
            return it0;
        }

        /// <summary>One painted piece that opens behind a hero's figure, at its chest, and fades: the mark of a heal or a gift.</summary>
        public static void Open(HeroesFx fx, int slot, string art, int cell, float size, float delay, bool calm)
        {
            var S = FxStage.I; var sp = FxArt.Pick(art, cell); if (S == null || sp == null) return;
            // water breaks into drops and fire curls up, instead of one picture that swells and fades
            if (art == "tide-splash") { ElementFx.WaterAt(new[] { HeroesFx.Card(slot) }, size, fx, false, delay, Tuning<ElementFxTuning>.I.landDrops); return; }
            if (art == "ember-burst")
            {
                var fire = ElementFx.Blaze(FxLayer.Impact, HeroesFx.Card(slot), size, 0.7f, 0, delay);
                if (fire != null) { if (fx != null) fx.BehindFigures(fire); return; }
            }
            var box = new Vector2(size, size / Mathf.Max(0.05f, FxArt.Aspect(art)));
            var it0 = S.Sprite(FxLayer.Impact, sp, HeroesFx.Card(slot), box, new Color(1, 1, 1, 0), FxArt.Additive(art) ? FxMat.Add(1.2f) : FxMat.Alpha(), 0.7f, (it, p) =>
            {
                it.rt.localScale = Vector3.one * (calm ? 1 : 0.55f + 0.45f * Ease.OutCubic(p * 3));
                it.img.color = new Color(1, 1, 1, 0.9f * Ease.Win(p, 0, 0.12f) * (1 - Ease.InQuad(Ease.Win(p, 0.4f, 1))));
            }, delay, true);
            if (fx != null) fx.BehindFigures(it0);
        }

        /// <summary>A soft light that grows on a prop while the power builds and goes at the release; it follows the prop.</summary>
        public static FxItem PropLight(CineShot s, string prop, Color col, float size)
        {
            float peak = Tuning<BandShotTuning>.I.propGlowAlpha;
            var sp = FxArt.Pick("fx-glow"); if (sp == null) sp = FxTex.Get(FxShape.Glow);
            return s.Own(s.S.Sprite(FxLayer.CineFront, sp, s.Prop(prop), Vector2.one * size, Fx.Hdr(col, 0), FxMat.Add(1.2f), 9f, (it, p) =>
            {
                it.rt.anchoredPosition = s.Prop(prop);
                it.img.color = Fx.Hdr(col, peak * Ease.OutCubic(s.Win(0.28f, 0.56f)) * (1 - (s.posed ? s.Win(s.BandShut.x, s.BandShut.y) : s.Win(0.58f, 0.63f))));
            }, 0, true));
        }
    }

    /// <summary>
    /// The band of a hero whose attack starts at the prop in its own picture: the element's particles are drawn into that
    /// prop while the power builds, a soft light grows on it, and there is no hand-off to the figure in the row (that
    /// stream crossed the faces). Each hero below names its prop.
    /// </summary>
    public abstract class PropBand : HeroBand
    {
        /// <summary>The prop the power gathers in; null: the first one.</summary>
        protected virtual string Hold => null;
        /// <summary>Size of the light on the prop against the shared number; 0 for none.</summary>
        protected virtual float Light => 1;
        public override void HandOff(CineShot s) { }

        public override void PropTrail(CineShot s)
        {
            var u = Tuning<BandShotTuning>.I;
            if (Light > 0) BandShot.PropLight(s, Hold, s.core, u.propGlowSize * Light);
            if (s.Calm) return;
            var b = BandShot.Wake(s, 0, 1.1f); b.count = u.gather; b.orbit = 120; b.lifeMin = 0.35f; b.lifeMax = 0.55f; b.speedMin = b.speedMax = 0; b.noise = 0;
            s.Gather(s.PropLayer, Hold, b, u.gatherRadius, 0.56f);
        }
    }

    public sealed class BrannBand : PropBand { public override string Slug => "brann-ashward"; }
    public sealed class PyraBand : PropBand { public override string Slug => "pyra-flint"; }
    /// <summary>His drops drift on the staff side of the band only, so none lies on his face.</summary>
    public sealed class PellBand : PropBand
    {
        public override string Slug => "pell-shoreling";
        public override void Drift(CineShot s)
        {
            var k = Tuning<HeroBandTuning>.I; var u = Tuning<BandShotTuning>.I;
            var b = Recipe(HeroBandTuning.Of(k.drift, s.c)); b.rate *= u.pellDriftShare; b.start = Mathf.CeilToInt(b.start * u.pellDriftShare);
            s.Drift(b, k.driftEnd, u.pellDriftBox, s.figureRight ? -u.pellDriftShift : u.pellDriftShift);
        }
    }
    /// <summary>The drops round the axe head are drawn by <see cref="Nukex"/>, so nothing more gathers here.</summary>
    public sealed class OskaBand : PropBand { public override string Slug => "oska-deepfang"; }
    public sealed class MossBand : PropBand { public override string Slug => "moss-tender"; protected override float Light => 0.7f; }
    /// <summary>The painted flare on her shield (<see cref="Stun"/>) is the light.</summary>
    public sealed class DawnBand : PropBand { public override string Slug => "dawn-kestrel"; protected override float Light => 0; }
    public sealed class GarroBand : PropBand { public override string Slug => "garro-sunhammer"; }
    public sealed class OrrinBand : PropBand { public override string Slug => "orrin-stonevow"; }
    /// <summary>The sigil on his lamp (<see cref="Hex"/>) is the light.</summary>
    public sealed class VeyBand : PropBand { public override string Slug => "vey-duskling"; protected override float Light => 0; }
    public sealed class IoneBand : PropBand { public override string Slug => "ione-duskward"; protected override float Light => 0.8f; }
    /// <summary>The dusk gathers on the tip of his quill, where the attack leaves from.</summary>
    public sealed class QuillBand : PropBand { public override string Slug => "quill-marrow"; protected override float Light => 0.8f; }

    /// <summary>Lio: a thin string strung on the painted bow, which tightens, is let go at the release and shivers, with sap
    /// light in the bud. Nothing is drawn over the bow itself.</summary>
    public sealed class LioBand : PropBand
    {
        public override string Slug => "lio-briarshot";
        protected override float Light => 0;

        public override void Begin(CineShot s)
        {
            var u = Tuning<BandShotTuning>.I; bool calm = s.Calm;
            if (s.figure == null) return;
            var line = s.Own(s.S.Sprite(s.PropLayer, FxTex.Get(FxShape.Streak), Vector2.zero, Vector2.one, Fx.Hdr(u.sap, 0), FxMat.Add(1.1f), 9f, (it, p) =>
            {
                Vector2 a = s.Prop("bud"), b = s.Prop("bow-foot"), d = a - b;
                float shiver = calm ? 0 : Mathf.Sin(s.clock * 90f) * u.stringShiver * s.Win(0.6f, 0.62f) * (1 - s.Win(0.62f, 0.7f));
                it.rt.anchoredPosition = (a + b) / 2 + Vector2.Perpendicular(d.normalized) * shiver;
                it.rt.sizeDelta = new Vector2(d.magnitude, u.stringWidth);
                it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                it.img.color = Fx.Hdr(u.sap, u.stringAlpha * s.Win(0.26f, 0.5f) * (1 - s.Win(0.6f, 0.64f)));
            }, 0, true));
            BandShot.PropLight(s, "bud", u.sap, u.sapSize);
        }
    }
}
