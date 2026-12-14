using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The Rekindle payoff pieces (part 10, Brann Ashward), drawn in code so the ability reads with no painted art: a
    /// flame tongue (the shape every flame and ember fleck here is cut from), a coal bed with glowing cracks for the
    /// portrait of a fallen card, a soft light band for the sweep, the lantern (glass, iron frame and handle), a light
    /// beam mesh from the lantern to the cards, a glow that hugs a card's edge for the heal, ember flecks that rise and
    /// cool, and the column of flame a fallen hero stands up in. Shapes are white with the shape in alpha, like FxTex,
    /// so they take any tint. Bodies are alpha blended so they keep the ember colour; only small flecks and glints are
    /// additive, at brightness 1. Everything after the hit runs on the effect clock and is not owned by the shot, so it
    /// finishes when the fast cutscene ends first, and hit-stop and the pause freeze it.
    /// Self-contained on purpose: the private helpers (texture maker, ember sprite, feathered plate copy) are copies of
    /// the kind NukeSig and HealXSig hold, so a change in those files cannot break this one.
    /// </summary>
    static class ReviveSig
    {
        static FxStage S => FxStage.I;

        static Sprite flame, coalBody, coalVeins, band, glass, frame;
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

        /// <summary>
        /// A glow that hugs a card (<see cref="KindsBKit.CardSize"/>): brightest on its edge, fading to nothing
        /// <paramref name="pad"/> canvas px outside it and 18 px inside it, so the card's text stays clear. The sprite is the
        /// card plus the pad on every side, at half resolution.
        /// </summary>
        public static Sprite EdgeGlow(float pad)
        {
            int key = Mathf.RoundToInt(pad);
            if (edges.TryGetValue(key, out var s) && s != null) return s;
            var card = KindsBKit.CardSize; float p = Mathf.Max(4, pad);
            int w = Mathf.CeilToInt((card.x + 2 * p) / 2), h = Mathf.CeilToInt((card.y + 2 * p) / 2);
            s = Make("revive_edge", w, h, (x, y, tw, th) =>
            {
                float cx = (x + 0.5f) * 2 - (card.x / 2 + p), cy = (y + 0.5f) * 2 - (card.y / 2 + p);   // canvas px from the card centre
                float d = RoundRect(cx, cy, card.x / 2, card.y / 2, 14);                                    // > 0 outside
                if (d >= 0) return Mathf.Pow(1 - Mathf.SmoothStep(0, 1, d / p), 1.6f);
                return 1 - Mathf.SmoothStep(0, 1, -d / 18f);
            });
            edges[key] = s;
            return s;
        }

        // ------------------------------------------------------------------ the lantern

        /// <summary>The lantern's parts under one group. <see cref="Mouth"/> is where the beam leaves it, in play px.</summary>
        public sealed class LanternRig
        {
            public FxItem group; public Image plate, halo, glass, wick, frame;
            public Vector2 centre; public float tilt;
            public Vector2 Mouth(ReviveTuning u) => centre + (Vector2)(Quaternion.Euler(0, 0, tilt) * new Vector3(0, -u.lanternSize.y * 0.36f, 0));
        }

        /// <summary>
        /// Builds the lantern (painted plate behind it when the hero has one, a warm halo, the gold glass, the flame inside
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
            r.halo = Part(r.group.rt, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * u.haloSize, Fx.Hdr(u.gold, 0), FxMat.Alpha(1f));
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
            r.glass.color = Fx.Hdr(Color.Lerp(u.gold, u.emberHot, 0.25f * glow), u.glassAlpha * a);
            r.wick.color = Fx.Hdr(u.emberHot, (0.8f + 0.2f * flick) * a);
            r.frame.color = Fx.Hdr(u.iron, a);
        }

        // ------------------------------------------------------------------ the sweep

        /// <summary>
        /// A beam of light from the lantern down to the cards: a trapezoid mesh, soft on both long sides (vertex alpha 0 on
        /// the very edge), its alpha running from the lantern end to the card end. Set it every frame with <see cref="Set"/>.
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
            b.raycastTarget = false; b.material = FxMat.Alpha(1f); b.color = col; b.soft = u.beamSoft;
            return b;
        }

        // ------------------------------------------------------------------ embers

        /// <summary>
        /// One ember fleck (a small flame tongue) on the effect clock: thrown with <paramref name="v"/>, pulled up by
        /// <paramref name="lift"/>, wobbling sideways, pointing along its path; hot to mid to cold, then out. Additive at
        /// brightness <paramref name="intensity"/> (keep it near 1 so the colour holds).
        /// </summary>
        public static void Ember(Vector2 at, Vector2 v, float lift, float wobble, float h, float life, Color hot, Color mid, Color cold, float intensity, float delay = 0)
        {
            if (S == null) return;
            float ph = Fx.Rand(0, 6.28f), freq = Fx.Rand(6f, 11f);
            var size = new Vector2(h * 0.5f, h);
            S.Sprite(FxLayer.Impact, Flame, at, size, Fx.Hdr(hot, 0), FxMat.Add(intensity), life, (it, p) =>
            {
                float t = it.age;
                var vel = v + new Vector2(wobble * freq * Mathf.Cos(t * freq + ph), lift * t);
                it.rt.anchoredPosition = at + v * t + new Vector2(wobble * Mathf.Sin(t * freq + ph) - wobble * Mathf.Sin(ph), 0.5f * lift * t * t);
                it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg - 90);
                it.rt.sizeDelta = size * (1 - 0.45f * p);
                float a = Mathf.Clamp01(p / 0.08f) * (1 - Ease.InQuad(Mathf.Clamp01((p - 0.55f) / 0.45f)));
                it.img.color = Fx.Hdr(Cool(hot, mid, cold, p, 0.3f, 0.85f), a);
            }, delay);
        }

        // ------------------------------------------------------------------ the column

        /// <summary>
        /// The column of flame a fallen hero stands up in, rooted on the card top (<paramref name="foot"/>, just above the
        /// name): a deep ember body with two leaning side tongues, a gold inner tongue and a hot core, all alpha blended; an ember lip along the card top; the hero's portrait as a figure that rises in the flames, charred dark
        /// at first and catching to glowing ember; and a stream of ember flecks rising out of the card. Grows in
        /// columnGrow, holds at full height until columnHold, then thins and fades by columnLife.
        /// </summary>
        public static void Column(Vector2 foot, Vector2 cardCentre, Sprite portrait, float scale, float delay, ReviveTuning u)
        {
            if (S == null) return;
            float life = u.columnLife, grow = Mathf.Max(0.01f, u.columnGrow), hold = u.columnHold, flick = u.columnFlicker;
            void Tongue(Vector2 size, Vector2 off, float lean, Color col, float alpha, Material mat, float phase)
            {
                var sz = size * scale; var at = foot + off * scale;
                var it0 = S.Sprite(FxLayer.Impact, Flame, at, new Vector2(sz.x, 1), Fx.Hdr(col, 0), mat, life, (it, p) =>
                {
                    float t = it.age;
                    float up = Ease.OutCubic(Mathf.Clamp01(t / grow));
                    float late = Ease.InQuad(Mathf.Clamp01((t - hold) / Mathf.Max(0.01f, life - hold)));
                    float f = Mathf.Sin(t * 19f + phase) * 0.6f + Mathf.Sin(t * 31f + phase * 1.7f) * 0.4f;
                    float hgt = sz.y * (0.15f + 0.85f * up) * (1 + flick * f) * (1 + 0.15f * late);
                    float wid = sz.x * (1 - 0.55f * late) * (1 - 0.5f * flick * f);
                    it.rt.sizeDelta = new Vector2(wid, hgt);
                    it.rt.anchoredPosition = at + new Vector2(0, 40 * late * scale);
                    it.rt.localRotation = Quaternion.Euler(0, 0, lean + 2.5f * f);
                    it.img.color = Fx.Hdr(col, alpha * Mathf.Clamp01(t / 0.04f) * (1 - late));
                }, delay);
                it0.rt.pivot = new Vector2(0.5f, 0.04f);   // the round bottom of the flame sits on the card top
            }
            var alpha = FxMat.Alpha(1f);
            Tongue(u.sideSize, new Vector2(-u.sideSpread.x, 0), u.sideSpread.y, u.deep, u.bodyAlpha, alpha, 1.3f);
            Tongue(u.sideSize, new Vector2(u.sideSpread.x, 0), -u.sideSpread.y, u.deep, u.bodyAlpha, alpha, 4.1f);
            Tongue(u.bodySize, Vector2.zero, 0, u.deep, u.bodyAlpha, alpha, 0f);
            Tongue(u.innerSize, Vector2.zero, 0, u.gold, u.innerAlpha, alpha, 2.2f);
            Tongue(u.coreSize, Vector2.zero, 0, u.emberHot, u.coreAlpha, alpha, 3.3f);   // alpha blended too: added on the gold it went lemon

            // the ember lip along the card top, like the edge of burning paper
            var lip = u.lipSize * new Vector2(1, scale);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), foot, lip, Fx.Hdr(u.deep, 0), FxMat.Alpha(1f), life * 0.8f, (it, p) =>
            {
                float t = it.age;
                it.img.color = Fx.Hdr(Color.Lerp(u.gold, u.deep, p), u.lipAlpha * Mathf.Clamp01(t / 0.05f) * (1 - Ease.InQuad(Ease.Win(p, 0.5f, 1))));
                it.rt.sizeDelta = new Vector2(lip.x, lip.y * (1 + 0.3f * Mathf.Sin(t * 23f)));
            }, delay);

            // the fallen hero standing up in the flames
            if (portrait != null)
            {
                float flife = u.figureLife, fs = u.figureSize * scale; var r0 = u.figureRise * scale;
                Color dark = u.charred, lit = u.ember; float peak = u.figureAlpha, catchAt = Mathf.Max(0.05f, u.figureCatch);
                var fig = S.Sprite(FxLayer.Impact, portrait, foot + new Vector2(0, r0.x), Vector2.one * fs, Fx.Hdr(dark, 0), FxMat.Silhouette(1f), flife, (it, p) =>
                {
                    float rise = Ease.OutCubic(p);
                    it.rt.anchoredPosition = foot + new Vector2(0, Mathf.Lerp(r0.x, r0.y, rise));
                    it.rt.sizeDelta = Vector2.one * fs * (0.9f + 0.2f * rise);
                    float a = peak * Mathf.Clamp01(p / 0.1f) * (1 - Ease.InQuad(Ease.Win(p, 0.55f, 1)));
                    it.img.color = Fx.Hdr(Color.Lerp(dark, lit, Ease.InOutSine(Mathf.Clamp01(p / catchAt))), a);
                }, delay + 0.03f);
                fig.img.preserveAspect = true;
            }

            // ember flecks: most rise from the card top into the column, some out of the portrait under the name
            int n = Scaled(Mathf.RoundToInt(u.columnEmbers * scale));
            for (int i = 0; i < n; i++)
            {
                bool fromCard = i < n * u.emberFromCard;
                var at = fromCard
                    ? cardCentre + u.portraitOffset + new Vector2(Fx.Rand(-u.emberSpread, u.emberSpread) * 0.8f, Fx.Rand(-40, 70))
                    : foot + new Vector2(Fx.Rand(-u.emberSpread, u.emberSpread) * scale, Fx.Rand(-6, 30));
                var v = new Vector2(Fx.Rand(-40, 40), Fx.Rand(u.emberSpeed.x, u.emberSpeed.y));
                float h = Fx.Rand(u.emberSize.x, u.emberSize.y) * Mathf.Lerp(1, scale, 0.5f);
                Ember(at, v, u.emberLift, u.emberWobble, h, Fx.Rand(u.emberLifeRange.x, u.emberLifeRange.y), u.emberHot, u.ember, u.coal, u.emberIntensity, delay + Fx.Rand(0, u.emberSpan));
            }
        }

        /// <summary>
        /// The coal on a card's portrait after the hit: starts at full heat and cools to coal red as it fades. Effect
        /// clock, not owned.
        /// </summary>
        public static void AfterCoal(Vector2 at, float delay, ReviveTuning u)
        {
            if (S == null) return;
            float life = u.coalAfterLife, size = u.coalSize;
            Color hot = u.deep, cold = u.coal, glint = u.gold; float a0 = u.coalHotAlpha, g0 = u.coalGlintAlpha;
            S.Sprite(FxLayer.Impact, CoalBody, at, Vector2.one * size, Fx.Hdr(hot, a0), FxMat.Alpha(1f), life, (it, p) =>
                it.img.color = Fx.Hdr(Color.Lerp(hot, cold, Ease.OutQuad(p)), a0 * (1 - Ease.InQuad(p))), delay);
            S.Sprite(FxLayer.Impact, CoalVeins, at, Vector2.one * size, Fx.Hdr(glint, g0), FxMat.Add(1f), life * 0.7f, (it, p) =>
                it.img.color = Fx.Hdr(glint, g0 * (1 - p) * (0.85f + 0.15f * Mathf.Sin(it.age * 27f))), delay);
        }

        /// <summary>
        /// The soft amber heal on a standing card: a glow hugging the card's edge, a faint warm wash on the portrait (the
        /// heal number is drawn above it on the Numbers layer), and a few pale motes rising up the card's sides.
        /// </summary>
        public static void Heal(Vector2 card, float delay, ReviveTuning u)
        {
            if (S == null) return;
            float life = u.healLife, hold = u.healHold; Color col = u.heal;
            float Fade(float t) => Mathf.Clamp01(t / 0.12f) * (1 - Ease.InQuad(Mathf.Clamp01((t - hold) / Mathf.Max(0.01f, life - hold))));
            var edge = EdgeGlow(u.healPad);
            var size = KindsBKit.CardSize + Vector2.one * 2 * u.healPad;
            float ea = u.healEdgeAlpha, wa = u.healWashAlpha;
            S.Sprite(FxLayer.Impact, edge, card, size, Fx.Hdr(col, 0), FxMat.Alpha(1f), life, (it, p) =>
            {
                float t = it.age;
                it.img.color = Fx.Hdr(col, ea * Fade(t) * (0.9f + 0.1f * Mathf.Sin(t * 9f)));
                it.rt.sizeDelta = size * (1 + 0.03f * Ease.OutQuad(p));
            }, delay);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), card + u.portraitOffset, Vector2.one * u.coalSize, Fx.Hdr(col, 0), FxMat.Alpha(1f), life, (it, p) =>
                it.img.color = Fx.Hdr(col, wa * Fade(it.age)), delay);
            int n = Scaled(u.healMotes);
            var half = KindsBKit.CardSize * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                var at = card + new Vector2(side * (half.x + Fx.Rand(-6, 14)), Fx.Rand(-half.y * 0.7f, half.y * 0.2f));
                Ember(at, new Vector2(0, Fx.Rand(90, 170)), 60, 8, Fx.Rand(u.healMoteSize.x, u.healMoteSize.y), Fx.Rand(0.6f, 0.9f), u.healMote, col, u.deep, 1f, delay + Fx.Rand(0, 0.3f));
            }
        }

        /// <summary>
        /// The small hit on the boss: a warm glow, flame tongues licking out all round (shorter upward so they stay under
        /// the boss name bar) and ember flecks that rise and cool. Alpha blended bodies, effect clock.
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
                float up = Mathf.Max(0, Mathf.Sin(ang * Mathf.Deg2Rad));
                float len = Fx.Rand(u.bossTongueLen.x, u.bossTongueLen.y) * (1 - 0.35f * up);
                float w = u.bossTongueWidth * Fx.Rand(0.8f, 1.1f);
                Color c0 = i % 2 == 0 ? u.deep : u.gold;
                var it0 = S.Sprite(FxLayer.Impact, Flame, at, new Vector2(w, 1), Fx.Hdr(c0, 0), FxMat.Alpha(1f), life, (it, p) =>
                {
                    float g = Ease.OutCubic(Mathf.Clamp01(it.age / 0.1f));
                    it.rt.sizeDelta = new Vector2(w * (1 - 0.5f * p), len * (0.2f + 0.8f * g));
                    it.img.color = Fx.Hdr(Color.Lerp(c0, u.coal, Ease.InQuad(p)), 0.9f * (1 - Ease.InQuad(p)));
                });
                it0.rt.pivot = new Vector2(0.5f, 0.05f);
                it0.rt.localRotation = Quaternion.Euler(0, 0, ang - 90);
            }
            int m = Scaled(u.bossEmbers);
            for (int i = 0; i < m; i++)
            {
                float ang = Fx.Rand(0, 360) * Mathf.Deg2Rad;
                var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Ember(at + d * Fx.Rand(20, 90), d * Fx.Rand(120, 300) + new Vector2(0, 80), 160, 12, Fx.Rand(14, 26), Fx.Rand(0.5f, 0.9f), u.emberHot, u.ember, u.coal, u.emberIntensity, Fx.Rand(0, 0.08f));
            }
        }

        // ------------------------------------------------------------------ private helpers

        static int Scaled(int n) => S != null && S.feel != null ? Mathf.Max(1, Mathf.RoundToInt(n * S.feel.particleScale)) : n;

        /// <summary>Three-step colour over life: hot to mid by <paramref name="k1"/>, mid to cold by <paramref name="k2"/>.</summary>
        static Color Cool(Color hot, Color mid, Color cold, float p, float k1, float k2)
            => p < k1 ? Color.Lerp(hot, mid, p / Mathf.Max(0.001f, k1)) : Color.Lerp(mid, cold, Mathf.Clamp01((p - k1) / Mathf.Max(0.001f, k2 - k1)));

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
