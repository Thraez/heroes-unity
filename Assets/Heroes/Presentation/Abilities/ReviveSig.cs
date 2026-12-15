using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The Rekindle payoff pieces (part 10, Brann Ashward), drawn in code so the ability reads with no painted art: a
    /// flame tongue (the lantern wick and the boss flare), a coal bed with glowing cracks for the portrait of a fallen
    /// card, a soft light band for the sweep, the lantern (glass, iron frame and handle), a light beam mesh from the
    /// lantern to the cards, a glow that hugs a card's edge for the heal, round ember dots that rise and cool, and the
    /// glow column a fallen hero is raised in. Shapes are white with the shape in alpha, like FxTex, so they take any
    /// tint; the column alone has its colour baked in, foot orange to gold. Bodies over the cards keep their colour:
    /// the coal is alpha blended, and the light (column, beam, halo, embers) is additive at brightness 1 and peak
    /// alpha 0.75 or less, so it does not clip to white and text under it stays readable. Everything after the hit runs
    /// on the effect clock and is not owned by the shot, so it finishes when the fast cutscene ends first, and hit-stop
    /// and the pause freeze it.
    /// Self-contained on purpose: the private helpers (texture maker, feathered plate copy) are copies of the kind
    /// NukeSig and HealXSig hold, so a change in those files cannot break this one.
    /// </summary>
    static class ReviveSig
    {
        static FxStage S => FxStage.I;

        static Sprite flame, coalBody, coalVeins, band, glass, frame, dot, soft, column;
        static readonly Dictionary<int, Sprite> edges = new Dictionary<int, Sprite>();
        static readonly Dictionary<Sprite, Sprite> feathered = new Dictionary<Sprite, Sprite>();

        /// <summary>A flame tongue, round at the bottom, licking to a point at the top with a slight S bend. 96 x 192.</summary>
        public static Sprite Flame => flame != null ? flame : flame = Make("revive_flame", 96, 192, FlameAlpha);
        /// <summary>A soft square bed of coal: mottled body with brighter cracks. Alpha blended in coal or ember colour.</summary>
        public static Sprite CoalBody => coalBody != null ? coalBody : coalBody = Make("revive_coal", 128, 128, (x, y, w, h) => Coal(x, y, w, h, false));
        /// <summary>Only the cracks of the same coal bed, for the additive glints that light up when it catches.</summary>
        public static Sprite CoalVeins => coalVeins != null ? coalVeins : coalVeins = Make("revive_coal_veins", 128, 128, (x, y, w, h) => Coal(x, y, w, h, true));
        /// <summary>A soft upright band of light: full in the middle, soft at the sides, fading out over its top 38%.</summary>
        public static Sprite Band => band != null ? band : band = Make("revive_band", 64, 128, BandAlpha);
        /// <summary>The lantern's glass, in the same 128 x 192 frame as <see cref="Frame"/>.</summary>
        public static Sprite Glass => glass != null ? glass : glass = Make("revive_glass", 128, 192, GlassAlpha);
        /// <summary>The lantern's iron: side bars, top and bottom rims, foot, cap, knob and handle.</summary>
        public static Sprite Frame => frame != null ? frame : frame = Make("revive_frame", 128, 192, FrameAlpha);
        /// <summary>A round soft dot: a full core to 35% of the radius, then soft to the edge. For the embers.</summary>
        public static Sprite Dot => dot != null ? dot : dot = Make("revive_dot", 32, 32, DotAlpha);
        /// <summary>A wide soft glow, much fuller than FxShape.Glow: about 0.45 at half the radius, 0 at the edge.</summary>
        public static Sprite Soft => soft != null ? soft : soft = Make("revive_soft", 128, 128, SoftAlpha);

        /// <summary>
        /// The glow column, colour baked in: <see cref="ReviveTuning.columnFoot"/> at the foot running to
        /// <see cref="ReviveTuning.gold"/> by 40% of its height, then fading to nothing at the top. Soft on both sides and
        /// narrowing upward; its bottom 3% fades in, so nothing shows below the foot. Tint it white. 64 x 256.
        /// </summary>
        public static Sprite Column(ReviveTuning u)
        {
            if (column != null) return column;
            Color foot = u.columnFoot, mid = u.gold;
            column = MakeRgba("revive_column", 64, 256, (x, y, w, h) =>
            {
                float cu = (x + 0.5f) / w, v = (y + 0.5f) / h;
                float half = 1 - 0.35f * v;                                                 // narrows toward the top
                float side = Mathf.Pow(1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Abs(cu - 0.5f) * 2 / half)), 1.3f);
                float vert = Mathf.SmoothStep(0, 1, Mathf.Clamp01(v / 0.03f)) * (1 - Mathf.SmoothStep(0.35f, 1f, v));
                var c = Color.Lerp(foot, mid, Mathf.Clamp01(v / 0.4f));
                c.a = side * vert;
                return c;
            });
            return column;
        }

        /// <summary>
        /// A glow that hugs a card (<see cref="KindsBKit.CardSize"/>): brightest on its edge, feathered smoothly to nothing
        /// <paramref name="pad"/> canvas px outside it (the outer contours are rounded, no square corner) and 12 px inside
        /// it, so the card's text stays clear. The sprite is the card plus the pad and 4 px on every side, at half
        /// resolution, so its own rect edge is always clear.
        /// </summary>
        public static Sprite EdgeGlow(float pad)
        {
            int key = Mathf.RoundToInt(pad);
            if (edges.TryGetValue(key, out var s) && s != null) return s;
            var card = KindsBKit.CardSize; float p = Mathf.Max(4, pad), m = p + 4;
            int w = Mathf.CeilToInt((card.x + 2 * m) / 2), h = Mathf.CeilToInt((card.y + 2 * m) / 2);
            s = Make("revive_edge", w, h, (x, y, tw, th) =>
            {
                float cx = (x + 0.5f) * 2 - w, cy = (y + 0.5f) * 2 - h;                                    // canvas px from the card centre
                float d = RoundRect(cx, cy, card.x / 2, card.y / 2, 14);                                    // > 0 outside
                if (d >= 0) return 1 - Mathf.SmoothStep(0, 1, d / p);
                return 1 - Mathf.SmoothStep(0, 1, -d / 12f);
            });
            edges[key] = s;
            return s;
        }

        // ------------------------------------------------------------------ the lantern

        /// <summary>The lantern's parts under one group. <see cref="Mouth"/> is where the beam leaves it, in play px.</summary>
        public sealed class LanternRig
        {
            public FxItem group; public Image plate, halo, glass, wick, frame; public bool painted;
            public Vector2 centre; public float tilt;
            public Vector2 Mouth(ReviveTuning u) => centre + (Vector2)(Quaternion.Euler(0, 0, tilt) * new Vector3(0, -u.lanternSize.y * 0.36f, 0));
        }

        /// <summary>
        /// Builds the lantern (painted plate behind it when the hero has one, an additive warm halo, the gold glass, the flame inside
        /// and the iron over all) on the Impact layer, hidden; the caller moves and lights it every frame through
        /// <see cref="Pose"/>. Owned by the shot.
        /// </summary>
        public static LanternRig Lantern(CineShot s, ReviveTuning u)
        {
            if (S == null) return null;
            var r = new LanternRig();
            r.group = s.Own(S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true));
            Anchor(r.group.rt);
            Sprite plate = null;
            try { plate = s.art != null && s.art.fx != null ? Feathered(s.art.fx, u.plateFeather, 512) : null; } catch (System.Exception) { plate = null; }
            if (plate != null) r.plate = Part(r.group.rt, plate, Vector2.zero, Vector2.one * u.plateSize, new Color(1, 1, 1, 0), FxMat.Alpha(1f));
            if (r.plate != null) r.plate.preserveAspect = true;
            r.halo = Part(r.group.rt, Soft, Vector2.zero, Vector2.one * u.haloSize, Fx.Hdr(u.gold, 0), FxMat.Add(1f));   // additive light, under the alpha blended glass
            var art = FxArt.Get("prop-lantern");
            if (art != null)
            {
                // the painted lantern alone (ring at the top), white tint; the halo stays as its light, no drawn wick or iron
                r.painted = true;
                r.glass = Part(r.group.rt, art, Vector2.zero, u.lanternSize, new Color(1, 1, 1, 0), FxMat.Alpha(1f));
                r.glass.preserveAspect = true;
                return r;
            }
            r.glass = Part(r.group.rt, Glass, Vector2.zero, u.lanternSize, Fx.Hdr(u.gold, 0), FxMat.Alpha(1f));
            r.wick = Part(r.group.rt, Flame, Vector2.zero, u.wickSize, Fx.Hdr(u.emberHot, 0), FxMat.Alpha(1f));   // added on the gold glass it went lemon
            r.frame = Part(r.group.rt, Frame, Vector2.zero, u.lanternSize, Fx.Hdr(u.iron, 0), FxMat.Alpha(1f));
            return r;
        }

        /// <summary>Places and lights the lantern: <paramref name="a"/> fades it, <paramref name="glow"/> 0..1 lifts the halo to its peak.</summary>
        public static void Pose(LanternRig r, ReviveTuning u, Vector2 centre, float scale, float tilt, float a, float glow, float flick)
        {
            if (r == null || r.group == null || !r.group.Alive) return;
            r.centre = centre; r.tilt = tilt;
            var rot = Quaternion.Euler(0, 0, tilt);
            void Put(Image img, Vector2 size, Vector2 off)
            {
                if (img == null) return;
                var t = img.rectTransform;
                t.anchoredPosition = centre + (Vector2)(rot * (Vector3)(off * scale));
                t.localRotation = rot; t.sizeDelta = size * scale;
            }
            Put(r.plate, Vector2.one * u.plateSize, Vector2.zero);
            Put(r.halo, Vector2.one * u.haloSize * (1 + 0.15f * glow), new Vector2(0, -10));
            Put(r.glass, u.lanternSize, Vector2.zero);
            Put(r.wick, new Vector2(u.wickSize.x, u.wickSize.y * (0.92f + 0.12f * flick)), new Vector2(0, -u.lanternSize.y * 0.12f));
            Put(r.frame, u.lanternSize, Vector2.zero);
            if (r.plate != null) r.plate.color = new Color(1, 1, 1, u.plateAlpha * a);
            r.halo.color = Fx.Hdr(u.gold, Mathf.Lerp(u.haloAlpha, u.haloPeak, glow) * a);
            if (r.painted) { r.glass.color = new Color(1, 1, 1, a); return; }
            r.glass.color = Fx.Hdr(Color.Lerp(u.gold, u.emberHot, 0.25f * glow), u.glassAlpha * a);
            r.wick.color = Fx.Hdr(u.emberHot, (0.8f + 0.2f * flick) * a);
            r.frame.color = Fx.Hdr(u.iron, a);
        }

        // ------------------------------------------------------------------ the sweep

        /// <summary>
        /// A beam of light from the lantern down to the cards: a trapezoid mesh, soft on both long sides (vertex alpha 0 on
        /// the very edge), its alpha running from the lantern end to the card end. Additive, so the names it crosses stay
        /// readable. Set it every frame with <see cref="Set"/>.
        /// </summary>
        public sealed class Beam : MaskableGraphic
        {
            [System.NonSerialized] public Vector2 top, foot; [System.NonSerialized] public float wTop, wFoot, aTop, aFoot, soft;

            public void Set(Vector2 top, Vector2 foot, float wTop, float wFoot, float aTop, float aFoot)
            {
                this.top = top; this.foot = foot; this.wTop = wTop; this.wFoot = wFoot; this.aTop = aTop; this.aFoot = aFoot;
                SetVerticesDirty();
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                var d = foot - top;
                if (d.sqrMagnitude < 1) return;
                var n = new Vector2(-d.y, d.x).normalized;
                var tint = color;
                void Row(Vector2 at, float w, float a)
                {
                    float h = w * 0.5f, s = Mathf.Min(soft, h);
                    var c = tint; c.a *= Mathf.Clamp01(a); var e = c; e.a = 0;
                    vh.AddVert(at - n * h, e, Vector4.zero);
                    vh.AddVert(at - n * (h - s), c, Vector4.zero);
                    vh.AddVert(at + n * (h - s), c, Vector4.zero);
                    vh.AddVert(at + n * h, e, Vector4.zero);
                }
                Row(top, wTop, aTop);
                Row(foot, wFoot, aFoot);
                for (int j = 0; j < 3; j++) { vh.AddTriangle(j, 4 + j, 4 + j + 1); vh.AddTriangle(j, 4 + j + 1, j + 1); }
            }
        }

        /// <summary>A beam on the Impact layer, under the lantern (placed first among its siblings), owned by the shot.</summary>
        public static Beam NewBeam(CineShot s, ReviveTuning u, Color col)
        {
            if (S == null) return null;
            var g = s.Own(S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true));
            Anchor(g.rt);
            g.rt.SetAsFirstSibling();
            var go = new GameObject("beam", typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(g.rt, false);
            Anchor(rt); rt.sizeDelta = new Vector2(1080, 2400);   // the play area, so nothing culls it; vertices are play px
            var b = go.AddComponent<Beam>();
            b.raycastTarget = false; b.material = FxMat.Add(1f); b.color = col; b.soft = u.beamSoft;
            return b;
        }

        // ------------------------------------------------------------------ embers

        /// <summary>
        /// One round ember on the effect clock: rises <paramref name="rise"/> canvas px over its life (fast at first, then
        /// slowing), drifts <paramref name="drift"/> sideways with a small wobble, shrinks a little and cools from
        /// <paramref name="hot"/> to <paramref name="cold"/> as it fades. Additive at brightness 1 so it keeps its colour.
        /// </summary>
        public static void Mote(Vector2 at, float rise, float drift, float size, float life, Color hot, Color cold, float delay = 0)
        {
            if (S == null) return;
            float ph = Fx.Rand(0, 6.28f), freq = Fx.Rand(5f, 9f), wob = Fx.Rand(3f, 8f);
            S.Sprite(FxLayer.Impact, Dot, at, Vector2.one * size, Fx.Hdr(hot, 0), FxMat.Add(1f), life, (it, p) =>
            {
                float up = rise * (1 - Mathf.Pow(1 - p, 1.6f));
                float side = drift * p + wob * (Mathf.Sin(it.age * freq + ph) - Mathf.Sin(ph));
                it.rt.anchoredPosition = at + new Vector2(side, up);
                it.rt.sizeDelta = Vector2.one * size * (1 - 0.35f * p);
                float a = Mathf.Clamp01(p / 0.08f) * (1 - Ease.InQuad(Mathf.Clamp01((p - 0.6f) / 0.4f)));
                it.img.color = Fx.Hdr(Color.Lerp(hot, cold, Ease.OutQuad(p)), a);
            }, delay);
        }

        /// <summary>
        /// The catch on a fallen card as the light crosses it: a coal glow on the portrait that pulses
        /// <see cref="ReviveTuning.catchPulse"/> times and then fades, and a few sparks thrown up off it. Alpha blended
        /// glow (it is the coal's body), additive sparks. Effect clock, not owned.
        /// </summary>
        public static void Catch(Vector2 portrait, ReviveTuning u)
        {
            if (S == null) return;
            float hz = Mathf.Max(0.1f, u.catchPulse.y), pulses = Mathf.Max(0, u.catchPulse.x), beat = pulses / hz, tail = Mathf.Max(0.01f, u.catchGlowTail);
            float size = u.catchGlowSize, peak = u.catchGlowAlpha; Color col = u.catchGlow;
            S.Sprite(FxLayer.Impact, Soft, portrait, Vector2.one * size, Fx.Hdr(col, 0), FxMat.Alpha(1f), beat + tail, (it, p) =>
            {
                float t = it.age;
                float pulse = t < beat ? 0.7f + 0.3f * Mathf.Cos(2 * Mathf.PI * hz * t) : 1f;   // starts and ends each beat at the peak
                float fade = Mathf.Clamp01(t / 0.03f) * (1 - Ease.InQuad(Mathf.Clamp01((t - beat) / tail)));
                it.rt.sizeDelta = Vector2.one * size * (0.94f + 0.06f * pulse);
                it.img.color = Fx.Hdr(col, peak * pulse * fade);
            });
            int n = Scaled(u.catchSparks);
            for (int i = 0; i < n; i++)
                Mote(portrait + new Vector2(Fx.Rand(-70, 70), Fx.Rand(-40, 20)), Fx.Rand(u.catchSparkRise.x, u.catchSparkRise.y), Fx.Rand(-30, 30),
                    Fx.Rand(6, 12), Fx.Rand(0.45f, 0.7f), u.moteHot, u.moteCold, Fx.Rand(0, 0.06f));
        }

        // ------------------------------------------------------------------ the column

        /// <summary>
        /// The glow column a fallen hero is raised in, its foot on the card top (<paramref name="foot"/>, above the name):
        /// one additive column (<see cref="Column(ReviveTuning)"/>) that grows up from the foot in columnGrow, holds until
        /// columnHold, then thins, lifts a little and fades by columnLife; a soft ember lip whose bottom edge sits on the
        /// card top; and round embers rising out of the foot through the column. Nothing is drawn below the foot, so the
        /// name and hp stay clear.
        /// </summary>
        public static void Column(Vector2 foot, float scale, float delay, ReviveTuning u)
        {
            if (S == null) return;
            float life = u.columnLife, grow = Mathf.Max(0.01f, u.columnGrow), hold = u.columnHold, flick = u.columnFlicker, peak = u.columnAlpha;
            var sz = u.columnSize * scale;
            var col = S.Sprite(FxLayer.Impact, Column(u), foot, new Vector2(sz.x, 1), new Color(1, 1, 1, 0), FxMat.Add(1f), life, (it, p) =>
            {
                float t = it.age;
                float up = Ease.OutCubic(Mathf.Clamp01(t / grow));
                float late = Ease.InQuad(Mathf.Clamp01((t - hold) / Mathf.Max(0.01f, life - hold)));
                float f = Mathf.Sin(t * 17f) * 0.6f + Mathf.Sin(t * 29f + 1.3f) * 0.4f;
                it.rt.sizeDelta = new Vector2(sz.x * (0.8f + 0.2f * up) * (1 - 0.35f * late), sz.y * (0.3f + 0.7f * up) * (1 + 0.1f * late));
                it.rt.anchoredPosition = foot + new Vector2(0, 30 * late * scale);
                it.img.color = new Color(1, 1, 1, peak * Mathf.Clamp01(t / 0.06f) * (1 - late) * (1 - flick * (0.5f + 0.5f * f)));
            }, delay);
            col.rt.pivot = new Vector2(0.5f, 0f);   // the foot of the column sits on the card top
            col.rt.anchoredPosition = foot;

            // the ember lip along the card top, like the edge of burning paper; it sits on the card top, not over the name
            var lip = u.lipSize * new Vector2(scale, 1);
            var lipAt = foot + new Vector2(0, lip.y * 0.5f);
            S.Sprite(FxLayer.Impact, Soft, lipAt, lip, Fx.Hdr(u.deep, 0), FxMat.Alpha(1f), life * 0.8f, (it, p) =>
            {
                float t = it.age;
                it.img.color = Fx.Hdr(Color.Lerp(u.gold, u.deep, p), u.lipAlpha * Mathf.Clamp01(t / 0.05f) * (1 - Ease.InQuad(Ease.Win(p, 0.5f, 1))));
            }, delay);

            // round embers rising out of the foot through the column
            int n = Scaled(Mathf.RoundToInt(u.columnEmbers * scale));
            for (int i = 0; i < n; i++)
            {
                var at = foot + new Vector2(Fx.Rand(-u.emberSpread, u.emberSpread) * scale, Fx.Rand(6, 60));
                float rise = Fx.Rand(u.emberRise.x, u.emberRise.y) * Mathf.Lerp(1, scale, 0.5f);
                float d = Fx.Rand(u.emberSize.x, u.emberSize.y);
                Mote(at, rise, Fx.Rand(-40, 40), d, Fx.Rand(u.emberLifeRange.x, u.emberLifeRange.y), u.moteHot, u.moteCold, delay + Fx.Rand(0, u.emberSpan));
            }
        }

        /// <summary>
        /// A warm wash on the portrait of a risen card (relight, not char): additive soft glow, rises to its peak
        /// quickly after the hit and fades. Effect clock, not owned.
        /// </summary>
        public static void Wash(Vector2 at, float delay, ReviveTuning u)
        {
            if (S == null) return;
            float up = Mathf.Max(0.01f, u.washTimes.x), down = Mathf.Max(0.01f, u.washTimes.y), peak = u.washAlpha; Color col = u.washColor;
            S.Sprite(FxLayer.Impact, Soft, at, Vector2.one * Mathf.Max(0.01f, u.washSize), Fx.Hdr(col, 0), FxMat.Add(1f), up + down + 0.02f, (it, p) =>
            {
                float t = it.age;
                it.img.color = Fx.Hdr(col, peak * Ease.OutQuad(Mathf.Clamp01(t / up)) * (1 - Ease.InOutSine(Mathf.Clamp01((t - up) / down))));
            }, delay);
        }

        /// <summary>
        /// The fallen card hops up and settles back: a short group whose card shake component moves the card rectangle
        /// and puts it back when the group ends. No hop under Reduced motion.
        /// </summary>
        public static void Hop(CineShot s, int slot, float delay, ReviveTuning u)
        {
            if (S == null) return;
            RectTransform card = null;
            try { card = s.fx.CardRect(slot); } catch (System.Exception) { card = null; }
            if (card == null) return;
            float height = u.hopHeight, life = Mathf.Max(0.01f, u.hopLife);
            var g = S.Group(FxLayer.Impact, Vector2.zero, life + delay + 0.05f);
            var shake = g.go.AddComponent<SelfShieldSig.CardShake>();
            shake.card = card;
            shake.offset = () =>
            {
                if (S.feel != null && S.feel.reducedMotion) return Vector2.zero;
                float t = g.age - delay;
                return new Vector2(0, height * Ease.OutBack(Ease.Win(t, 0, 0.14f), 1.4f) * (1 - Ease.InOutSine(Ease.Win(t, 0.14f, life))));
            };
        }

        /// <summary>
        /// The flame crown on the card top: three tongues (centre, and two leaning out) with a gold inner copy each, that
        /// stand up, hold, then shrink and fade, and an alpha blended ember ring whose bottom edge sits on the card top.
        /// Additive at low alpha so the sum with the column stays under 1. Effect clock, not owned.
        /// </summary>
        public static void Rise(Vector2 foot, float delay, ReviveTuning u, float scale = 1f)
        {
            if (S == null) return;
            float stand = Mathf.Max(0.01f, u.riseTimes.x), hold = u.riseTimes.y, fade = Mathf.Max(0.01f, u.riseTimes.z);
            float life = stand + hold + fade;
            var tongues = new (Vector2 size, float angle)[] { (u.riseTongue, 0), (u.riseSide, u.riseAngle), (u.riseSide, -u.riseAngle) };
            foreach (var (size0, angle) in tongues)
            {
                float ph = Fx.Rand(0, 6.28f);
                for (int k = 0; k < 2; k++)
                {
                    bool inner = k == 1;
                    float m = (inner ? u.riseInnerScale : 1f) * scale;
                    var size = size0 * m;
                    Color col = inner ? u.gold : u.columnFoot;
                    float a0 = inner ? u.riseInner : u.riseAlpha;
                    var it0 = S.Sprite(FxLayer.Impact, Flame, foot, new Vector2(Mathf.Max(0.01f, size.x), 0.01f), Fx.Hdr(col, 0), FxMat.Add(1f), life, (it, p) =>
                    {
                        float t = it.age;
                        float up = Ease.OutBack(Mathf.Clamp01(t / stand), 1.4f);
                        float late = Mathf.Clamp01((t - stand - hold) / fade);
                        float flick = 1 + 0.1f * Mathf.Sin(t * 6.2832f * 7f + ph);
                        float h = size.y * up * Mathf.Lerp(1f, 0.6f, late) * flick;
                        it.rt.sizeDelta = new Vector2(Mathf.Max(0.01f, size.x * Mathf.Lerp(1f, 0.6f, late)), Mathf.Max(0.01f, h));
                        it.img.color = Fx.Hdr(col, a0 * Mathf.Clamp01(t / 0.04f) * (1 - Ease.InQuad(late)));
                    }, delay);
                    it0.rt.pivot = new Vector2(0.5f, 0f);
                    it0.rt.anchoredPosition = foot;
                    it0.rt.localRotation = Quaternion.Euler(0, 0, angle);
                }
            }
            // the ember shock: a ring spreading along the card top, its bottom edge on the card top (never over the name)
            var from = u.shockFrom * scale; var to = u.shockTo * scale;
            float st = Mathf.Max(0.01f, u.shockTime), sa = u.shockAlpha; Color rc = u.columnFoot;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Ring), foot + new Vector2(0, from.y * 0.5f), from, Fx.Hdr(rc, 0), FxMat.Alpha(1f), st, (it, p) =>
            {
                var sz = Vector2.Lerp(from, to, Ease.OutCubic(p));
                it.rt.sizeDelta = new Vector2(Mathf.Max(0.01f, sz.x), Mathf.Max(0.01f, sz.y));
                it.rt.anchoredPosition = foot + new Vector2(0, sz.y * 0.5f);
                it.img.color = Fx.Hdr(rc, sa * (1 - Ease.InQuad(p)));
            }, delay);
        }

        /// <summary>
        /// The soft amber heal on a standing card: a feathered glow hugging the card's edge, a faint warm wash on the
        /// portrait (the heal number is drawn above it on the Numbers layer), and a few round additive motes rising off
        /// the card's sides and top.
        /// </summary>
        public static void Heal(Vector2 card, float delay, ReviveTuning u)
        {
            if (S == null) return;
            float life = u.healLife, hold = u.healHold; Color col = u.heal;
            float Fade(float t) => Mathf.Clamp01(t / 0.12f) * (1 - Ease.InQuad(Mathf.Clamp01((t - hold) / Mathf.Max(0.01f, life - hold))));
            var edge = FxTex.Get(FxShape.Glow);
            var size = KindsBKit.GlowSize;   // a 260 x 340 oval on the hero, not a glow hugging the old card box
            float ea = u.healEdgeAlpha, wa = u.healWashAlpha;
            S.Sprite(FxLayer.Impact, edge, card, size, Fx.Hdr(col, 0), FxMat.Alpha(1f), life, (it, p) =>
            {
                float t = it.age;
                it.img.color = Fx.Hdr(col, ea * Fade(t) * (0.9f + 0.1f * Mathf.Sin(t * 9f)));
                it.rt.sizeDelta = size * (1 + 0.03f * Ease.OutQuad(p));
            }, delay);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), card + u.portraitOffset, Vector2.one * u.coalSize, Fx.Hdr(col, 0), FxMat.Alpha(1f), life, (it, p) =>
                it.img.color = Fx.Hdr(col, wa * Fade(it.age)), delay);
            // one glint running along the hp bar, under the hp number
            var bar = card + KindsBKit.HpBar; float travel = u.glintTravel * 0.5f, gt = Mathf.Max(0.01f, u.glintTime), ga = u.glintAlpha; Color gc = u.healMote;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), bar - new Vector2(travel, 0), new Vector2(Mathf.Max(0.01f, u.glintSize.x), Mathf.Max(0.01f, u.glintSize.y)), Fx.Hdr(gc, 0), FxMat.Alpha(1f), gt, (it, p) =>
            {
                it.rt.anchoredPosition = bar + new Vector2(Mathf.Lerp(-travel, travel, Ease.InOutSine(p)), 0);
                it.img.color = Fx.Hdr(gc, ga * Mathf.Sin(Mathf.PI * Mathf.Clamp01(p)));
            }, delay + u.glintDelay);
            int n = Scaled(u.healMotes);
            var half = KindsBKit.CardSize * 0.5f;
            for (int i = 0; i < n; i++)
            {
                // left side, right side, then the top corners in turn
                int k = i % 3; float side = k == 0 ? -1 : k == 1 ? 1 : (i / 3 % 2 == 0 ? -0.6f : 0.6f);
                var at = k < 2 ? card + new Vector2(side * (half.x + Fx.Rand(-4, 6)), Fx.Rand(-half.y * 0.5f, half.y * 0.1f))
                               : card + new Vector2(side * half.x, half.y + Fx.Rand(0, 10));
                Mote(at, u.healMoteRise, 0, Fx.Rand(u.healMoteSize.x, u.healMoteSize.y), Fx.Rand(0.8f, 1.0f), u.healMote, col, delay + Fx.Rand(0, 0.25f));
            }
        }

        /// <summary>
        /// The small hit on the boss: a warm glow, additive flame tongues licking out all round (shorter upward so they
        /// stay under the boss name bar, and shorter downward so they stop above the caption) and round embers that rise
        /// and cool. Effect clock.
        /// </summary>
        public static void BossFlare(Vector2 at, ReviveTuning u)
        {
            if (S == null) return;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, Vector2.one * u.bossGlowSize, Fx.Hdr(u.deep, 0), FxMat.Alpha(1f), 0.6f, (it, p) =>
                it.img.color = Fx.Hdr(Color.Lerp(u.gold, u.deep, p), u.bossGlowAlpha * Mathf.Clamp01(it.age / 0.04f) * (1 - Ease.InQuad(p))));
            int n = Scaled(u.bossTongues);
            float life = u.bossTongueLife;
            for (int i = 0; i < n; i++)
            {
                float ang = i * 360f / n + Fx.Rand(-12, 12) + 90;
                float sn = Mathf.Sin(ang * Mathf.Deg2Rad), up = Mathf.Max(0, sn), down = Mathf.Max(0, -sn);
                float len = Fx.Rand(u.bossTongueLen.x, u.bossTongueLen.y) * (1 - 0.35f * up) * (1 - u.bossTongueDown * down);
                float ta = u.bossTongueAlpha;
                float w = u.bossTongueWidth * Fx.Rand(0.8f, 1.1f);
                Color c0 = i % 2 == 0 ? u.deep : u.gold;
                var it0 = S.Sprite(FxLayer.Impact, Flame, at, new Vector2(w, 1), Fx.Hdr(c0, 0), FxMat.Add(1f), life, (it, p) =>
                {
                    float g = Ease.OutCubic(Mathf.Clamp01(it.age / 0.1f));
                    it.rt.sizeDelta = new Vector2(w * (1 - 0.5f * p), len * (0.2f + 0.8f * g));
                    it.img.color = Fx.Hdr(Color.Lerp(c0, u.coal, Ease.InQuad(p)), ta * (1 - Ease.InQuad(p)));
                });
                it0.rt.pivot = new Vector2(0.5f, 0.05f);
                it0.rt.localRotation = Quaternion.Euler(0, 0, ang - 90);
            }
            int m = Scaled(u.bossEmbers);
            for (int i = 0; i < m; i++)
            {
                float ang = Fx.Rand(0, 360) * Mathf.Deg2Rad;
                var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Mote(at + d * Fx.Rand(20, 90), Fx.Rand(80, 180), d.x * Fx.Rand(60, 140), Fx.Rand(8, 14), Fx.Rand(0.5f, 0.9f), u.moteHot, u.moteCold, Fx.Rand(0, 0.08f));
            }
        }

        // ------------------------------------------------------------------ private helpers

        // a tuning count of 0 means none: only a count that was asked for is kept at 1 or more after scaling
        static int Scaled(int n) => n <= 0 ? 0 : S != null && S.feel != null ? Mathf.Max(1, Mathf.RoundToInt(n * S.feel.particleScale)) : n;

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

        delegate float AlphaFn(int x, int y, int w, int h);

        static Sprite Make(string name, int w, int h, AlphaFn fn)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(fn(x, y, w, h)) * 255));
            tex.SetPixels32(px); tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = name;
            return sp;
        }

        delegate Color RgbaFn(int x, int y, int w, int h);

        static Sprite MakeRgba(string name, int w, int h, RgbaFn fn)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var c = fn(x, y, w, h);
                    c.r = Mathf.Clamp01(c.r); c.g = Mathf.Clamp01(c.g); c.b = Mathf.Clamp01(c.b); c.a = Mathf.Clamp01(c.a);
                    px[y * w + x] = c;
                }
            tex.SetPixels(px); tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = name;
            return sp;
        }

        static float Radius(int x, int y, int w, int h)
        {
            float dx = ((x + 0.5f) / w - 0.5f) * 2, dy = ((y + 0.5f) / h - 0.5f) * 2;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        static float DotAlpha(int x, int y, int w, int h) => 1 - Mathf.SmoothStep(0.35f, 1f, Mathf.Clamp01(Radius(x, y, w, h)));

        static float SoftAlpha(int x, int y, int w, int h) => Mathf.Pow(1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(Radius(x, y, w, h))), 1.2f);

        // signed distance (px) to a rounded rectangle of half size hx, hy centred on 0: > 0 outside
        static float RoundRect(float x, float y, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(x) - hx + r, qy = Mathf.Abs(y) - hy + r;
            float ox = Mathf.Max(qx, 0), oy = Mathf.Max(qy, 0);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }

        // texel coverage from a signed inside distance in texels (> 0 inside)
        static float Cover(float d) => Mathf.Clamp01(d + 0.5f);

        static float FlameAlpha(int x, int y, int w, int h)
        {
            float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
            const float neck = 0.24f, r = 0.44f;
            float cx = 0.5f + 0.06f * Mathf.Sin(v * 6.5f) * v;           // a gentle S bend towards the tip
            float hw;
            if (v < neck) { float k = (neck - v) / neck; hw = r * Mathf.Sqrt(Mathf.Max(0, 1 - k * k)); }
            else hw = r * Mathf.Pow(Mathf.Max(0, 1 - (v - neck) / (0.98f - neck)), 0.85f);
            float d = (hw - Mathf.Abs(u - cx)) * w;                     // texels inside the edge
            float edge = Mathf.SmoothStep(0, 1, Mathf.Clamp01((d + 0.5f) / 3f));
            return edge * (0.88f + 0.12f * (1 - v));
        }

        static float Coal(int x, int y, int w, int h, bool veinsOnly)
        {
            float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
            float dx = Mathf.Abs(u - 0.5f) * 2, dy = Mathf.Abs(v - 0.5f) * 2;
            float rr = Mathf.Pow(Mathf.Pow(dx, 4) + Mathf.Pow(dy, 4), 0.25f);   // a soft square
            float soft = 1 - Mathf.SmoothStep(0.5f, 1f, rr);
            float n = Mathf.PerlinNoise(u * 4.6f + 3.1f, v * 4.6f + 7.7f);
            float n2 = Mathf.PerlinNoise(u * 11f + 1.3f, v * 11f + 2.9f);
            float crack = 1 - Mathf.SmoothStep(0, 1, Mathf.Abs(n - 0.5f) / 0.06f);
            if (veinsOnly) return soft * crack;
            return soft * Mathf.Clamp01(0.4f + 0.3f * n2 + 0.5f * crack);
        }

        static float BandAlpha(int x, int y, int w, int h)
        {
            float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
            float side = 1 - Mathf.SmoothStep(0.12f, 0.5f, Mathf.Abs(u - 0.5f));
            float vert = Mathf.SmoothStep(0, 1, Mathf.Clamp01(v / 0.15f)) * (1 - Mathf.SmoothStep(0.62f, 1f, v));
            return side * vert;
        }

        // the lantern in a 128 x 192 frame, in texels: glass between rims at y 31 and 140, barrel-shaped
        static float GlassHalf(float py) => 36 + 5 * Mathf.Sin(Mathf.PI * Mathf.Clamp01((py - 31) / 109f));

        static float GlassAlpha(int x, int y, int w, int h)
        {
            float px = x + 0.5f - w / 2f, py = y + 0.5f;
            if (py < 29 || py > 142) return 0;
            float d = Mathf.Min(GlassHalf(py) - Mathf.Abs(px), Mathf.Min(py - 29, 142 - py));
            float a = Cover(d);
            // brighter towards the middle, like light through glass
            return a * (0.8f + 0.2f * (1 - Mathf.Abs(px) / 40f));
        }

        static float FrameAlpha(int x, int y, int w, int h)
        {
            float px = x + 0.5f - w / 2f, py = y + 0.5f, ax = Mathf.Abs(px);
            float d = -99;
            // side bars along the glass
            if (py > 26 && py < 145) d = Mathf.Max(d, Mathf.Min(4 - Mathf.Abs(ax - GlassHalf(py)), Mathf.Min(py - 26, 145 - py)));
            // bottom rim and top rim
            d = Mathf.Max(d, Mathf.Min(48 - ax, 6 - Mathf.Abs(py - 28)));
            d = Mathf.Max(d, Mathf.Min(46 - ax, 6 - Mathf.Abs(py - 143)));
            // a foot that narrows downward
            if (py > 6 && py < 24) d = Mathf.Max(d, Mathf.Min(34 - (24 - py) * 0.8f - ax, Mathf.Min(py - 6, 24 - py)));
            // the cap: a trapezoid over the top rim
            if (py > 147 && py < 166) d = Mathf.Max(d, Mathf.Min(44 - (py - 147) * 1.6f - ax, Mathf.Min(py - 147, 166 - py)));
            // a knob on the cap
            d = Mathf.Max(d, 6 - Mathf.Sqrt(px * px + (py - 168) * (py - 168)));
            // the handle: a half ring over the cap
            float rr = Mathf.Sqrt(px * px + (py - 160) * (py - 160));
            if (py > 160) d = Mathf.Max(d, 3 - Mathf.Abs(rr - 24));
            return Cover(d);
        }

        /// <summary>
        /// A copy of a painted plate with a radial alpha mask: full inside <paramref name="from"/> of the radius and
        /// smoothly to 0 at the rect edge, corners clear, so no straight edge shows. The source need not be readable: it
        /// goes through a render texture. Made once per sprite, at most <paramref name="res"/> texels on the long side.
        /// </summary>
        static Sprite Feathered(Sprite src, float from, int res)
        {
            if (src == null || src.texture == null) return null;
            if (feathered.TryGetValue(src, out var done) && done != null) return done;
            var r = src.textureRect; var tex = src.texture;
            float k = Mathf.Min(1, res / Mathf.Max(1f, Mathf.Max(r.width, r.height)));
            int w = Mathf.Max(8, Mathf.RoundToInt(r.width * k)), h = Mathf.Max(8, Mathf.RoundToInt(r.height * k));
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            Texture2D outTex;
            try
            {
                Graphics.Blit(tex, rt, new Vector2(r.width / tex.width, r.height / tex.height), new Vector2(r.x / tex.width, r.y / tex.height));
                RenderTexture.active = rt;
                outTex = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { name = src.name + "_soft", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                outTex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
            }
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
            outTex.SetPixels32(px); outTex.Apply(false, true);
            var sp = Sprite.Create(outTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
            sp.name = outTex.name;
            feathered[src] = sp;
            return sp;
        }
    }
}
