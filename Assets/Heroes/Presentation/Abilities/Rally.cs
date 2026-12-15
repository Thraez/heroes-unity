using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// rally (Moss Tender, Rally), part 10 signature payoff. Everything before the hit runs on the cutscene timeline, so it
    /// is the same picture in the fast and the full cutscene.
    /// Can (0.5): a shaded moss green watering can with brass bands pops up just above her card (canvas y 680, clear of
    /// the cut-in band) and tips 35 degrees toward the side with more heroes.
    /// Pour (0.62 to 0.89): from its rose the can throws lime drops on true parabolas to every other standing hero's card,
    /// three per card 0.05 s apart, with a ribbon of water along the first one's arc, each peaking about 250 px above the card tops and landing on the card's top edge, where
    /// it bursts into a small crown of droplets thrown upward (away from the name). Drops vary in size and carry a darker
    /// rim. The can rights itself and is gone 0.2 s after the last drop leaves.
    /// Impact (0.9): a light Grove hit (IF 1, S2, H1): a crown of lime drops and leaves on the boss. On each other card a
    /// "+N" rises over the portrait and the charge bar fills, with a lime glow riding the running edge: drawn inside the HUD's own bar, under its text, the new 30% is held dark and a lime
    /// fill with a pale glint runs into it from the old level, then fades into the hero colour the HUD already shows. A
    /// card this made ready gets a gold frame. The caster's own card gets nothing. If the hero has a painted -fx plate it
    /// glows, round-feathered, behind the can; Moss Tender has none, so the code shapes (RallySig) carry it alone.
    /// </summary>
    public sealed class Rally : AbilityFx
    {
        public override string Kind => "rally";
        readonly List<int> others = new List<int>();
        readonly double[] before = new double[5];
        readonly List<(float t, Vector2 at, string key)> landings = new List<(float, Vector2, string)>();
        Vector2 home; int dir = 1;

        static Vector2 Rot(Vector2 v, float deg) { float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r); return new Vector2(c * v.x - s * v.y, s * v.x + c * v.y); }
        /// <summary>Z rotation that turns a teardrop (tip up) so its tip trails a motion along <paramref name="d"/>.</summary>
        static float Trail(Vector2 d) => d.sqrMagnitude < 1e-6f ? 0 : Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg;
        int Order(CineShot s, int k) => Mathf.Max(0, Mathf.Abs(k - s.slot) - 1);

        /// <summary>The can at timeline t: centre, z rotation, scale and alpha. A pure function of t, so drops can start
        /// from where the rose will be when they leave.</summary>
        void Pose(RallyTuning u, float t, out Vector2 pos, out float ang, out float scale, out float alpha)
        {
            float rise = Ease.OutCubic(Ease.Win(t, u.canIn.x, u.canIn.y));
            pos = home - Vector2.up * u.canRise * (1 - rise);
            float tip = Ease.OutBack(Ease.Win(t, u.canTip.x, u.canTip.y), 1.4f) * (1 - Ease.InOutSine(Ease.Win(t, u.canOut.x, u.canOut.y)));
            float wob = Mathf.Sin(t * 40f) * u.canWobble * Ease.Win(t, u.pourStart, u.pourStart + 0.04f) * (1 - Ease.Win(t, u.canOut.x - 0.04f, u.canOut.x));
            ang = -dir * (u.canTilt * tip + wob);
            scale = Mathf.Max(0.01f, Ease.OutBack(Ease.Win(t, u.canIn.x, u.canIn.y), 1.8f));
            alpha = Ease.Win(t, u.canIn.x, u.canIn.x + 0.03f) * (1 - Ease.Win(t, u.canOut.z, u.canOut.w));
        }

        Vector2 Rose(RallyTuning u, float t)
        {
            Pose(u, t, out var pos, out var ang, out var sc, out _);
            var rs = CanArt != null ? PaintedRose : RallySig.RoseShare;
            var cs = CanSize(u);
            return pos + Rot(new Vector2(rs.x * cs.x * dir, rs.y * cs.y) * sc, ang);
        }

        public override void Begin(CineShot s)
        {
            var u = Tuning<RallyTuning>.I;
            var g = s.G;
            int left = 0, right = 0;
            for (int i = 0; i < g.team.Length; i++)
            {
                if (i < before.Length) before[i] = g.team[i].Charge;
                if (i == s.slot || !KindsBKit.Standing(g, i)) continue;
                others.Add(i); if (i < s.slot) left++; else right++;
            }
            dir = left > right ? -1 : 1;
            var top = s.CardTop;
            home = new Vector2(Mathf.Clamp(top.x + u.canHover.x * dir, u.canClampX.x, u.canClampX.y), top.y + u.canHover.y);

            BuildCan(s, u);
            foreach (int k in others) BuildStream(s, u, k);
        }

        /// <summary>The painted watering can (prop-can, spout to the upper right), or null for the code-drawn one.</summary>
        static Sprite CanArt => FxArt.Get("prop-can");
        /// <summary>The painted can's spout tip as a share of its size from the centre: pixel (232, 35) from the top left of 256 x 192.</summary>
        static readonly Vector2 PaintedRose = new Vector2(232f / 256f - 0.5f, 0.5f - 35f / 192f);
        static Vector2 CanSize(RallyTuning u) { var a = CanArt; return a != null ? new Vector2(u.canSize.x, u.canSize.x * a.rect.height / Mathf.Max(1f, a.rect.width)) : u.canSize; }

        void BuildCan(CineShot s, RallyTuning u)
        {
            var S = s.S;
            // the hero's painted -fx plate, round-feathered, glowing behind the can (none for Moss Tender today)
            var plate = s.art != null ? RallySig.Feathered(s.art.fx, u.plateFeather) : null;
            if (plate != null)
            {
                float w = u.canSize.x * u.plateScale, h = w * plate.rect.height / Mathf.Max(1f, plate.rect.width);
                var pl = s.Own(S.Sprite(FxLayer.Impact, plate, home, new Vector2(w, h), Fx.Hdr(Color.white, 0), FxMat.Alpha(1f), 8f, null, 0, true));
                pl.tick = (it, p) => it.img.color = Fx.Hdr(Color.white, u.plateAlpha * Ease.Win(s.t, u.canIn.x, u.canIn.y) * (1 - Ease.Win(s.t, u.canOut.z, u.canOut.w)));
            }
            var grp = s.Own(S.Group(FxLayer.Impact, home, 8f, null, 0, true));
            var size = CanSize(u);
            var art = CanArt;
            if (art != null)
            {
                // the painting alone, white tint: no drawn shade, trim, shine or outline over it
                var can = RallySig.Part(grp.rt, art, Vector2.zero, size, new Color(1, 1, 1, 0), FxMat.Alpha(1f));
                grp.tick = (it, p) =>
                {
                    Pose(u, s.t, out var pos, out var ang, out var sc, out var a);
                    it.rt.anchoredPosition = pos;
                    it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                    it.rt.localScale = new Vector3(dir * sc, sc, 1);
                    can.color = new Color(1, 1, 1, a);
                };
                return;
            }
            // layer order: body, shadow side, light stripe, brass, dark edge
            var body = RallySig.Part(grp.rt, RallySig.Can, Vector2.zero, size, Fx.Hdr(u.canBody, 0), FxMat.Alpha(1f));
            var shadow = RallySig.Part(grp.rt, RallySig.CanShade, Vector2.zero, size, Fx.Hdr(u.canShade, 0), FxMat.Alpha(1f));
            var shine = RallySig.Part(grp.rt, RallySig.CanShine, Vector2.zero, size, Fx.Hdr(u.canShine, 0), FxMat.Alpha(1f));
            var trim = RallySig.Part(grp.rt, RallySig.CanTrim, Vector2.zero, size, Fx.Hdr(u.canTrim, 0), FxMat.Alpha(1f));
            var edge = RallySig.Part(grp.rt, RallySig.CanOutline, Vector2.zero, size, Fx.Hdr(u.canEdge, 0), FxMat.Alpha(1f));
            grp.tick = (it, p) =>
            {
                Pose(u, s.t, out var pos, out var ang, out var sc, out var a);
                it.rt.anchoredPosition = pos;
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                it.rt.localScale = new Vector3(dir * sc, sc, 1);
                body.color = Fx.Hdr(u.canBody, a); shadow.color = Fx.Hdr(u.canShade, a); trim.color = Fx.Hdr(u.canTrim, a);
                shine.color = Fx.Hdr(u.canShine, u.canShineAlpha * a); edge.color = Fx.Hdr(u.canEdge, a);
            };
        }

        /// <summary>One card's drops: thrown from the rose one after another, each on a parabola that peaks
        /// <see cref="RallyTuning.apexAbove"/> over the card tops and lands on the card's top edge.</summary>
        void BuildStream(CineShot s, RallyTuning u, int k)
        {
            var top = HeroesFx.CardTop(k);
            float lag = Order(s, k) * u.cardLag;
            Vector2 f0 = default, f2 = default; float fApex = 0, fT0 = 0;
            for (int q = 0; q < u.dropsPerCard; q++)
            {
                float t0 = u.pourStart + lag + q * u.dropGap, t1 = t0 + u.dropTravel;
                var p0 = Rose(u, t0);
                var p2 = HeroesFx.Card(k) + KindsBKit.ChargeBar + u.landOffset + new Vector2(Fx.Rand(-u.landJitter, u.landJitter), 0);
                float apex = Mathf.Max(top.y + u.apexAbove + Fx.Rand(-14, 14), Mathf.Max(p0.y, p2.y) + 40);
                float size = q == 0 ? u.dropSize.y : Fx.Rand(u.dropSize.x, u.dropSize.y);
                if (q == 0) { f0 = p0; f2 = p2; fApex = apex; fT0 = t0; }
                Drop(s, u, p0, p2, apex, t0, t1, size);
                landings.Add((t1, p2, "land" + k + "_" + q));
            }
            if (u.dropsPerCard > 0) Ribbon(s, u, f0, f2, fApex, fT0);
        }

        /// <summary>The water arc: one ribbon on the first drop's parabola, from the tail (leaving the rose
        /// <see cref="RallyTuning.ribbonLag"/> after the head) to the head, wider at the rose, with a pale strip inside.</summary>
        void Ribbon(CineShot s, RallyTuning u, Vector2 p0, Vector2 p2, float apex, float t0)
        {
            int n = Mathf.Max(4, u.ribbonSamples);
            float r0 = Mathf.Sqrt(Mathf.Max(1f, apex - p0.y)), r2 = Mathf.Sqrt(Mathf.Max(1f, apex - p2.y));
            float a = r0 / Mathf.Max(0.001f, r0 + r2), kk = (apex - p0.y) / Mathf.Max(0.0001f, a * a);
            var g = s.Own(s.S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true));
            SiphonSig.Anchor(g.rt);
            var body = SiphonSig.NewStrip(g.rt, FxMat.Alpha(1f), n);
            var core = SiphonSig.NewStrip(g.rt, FxMat.Alpha(1f), n);
            float travel = Mathf.Max(0.01f, u.dropTravel);
            g.tick = (it, p) =>
            {
                float hw = Ease.Win(s.t, t0, t0 + travel);
                float tw = Ease.Win(s.t, t0 + u.ribbonLag, t0 + u.ribbonLag + travel);
                if (s.t < t0 || tw >= 1f || hw <= tw + 0.001f) { body.count = core.count = 0; body.SetVerticesDirty(); core.SetVerticesDirty(); return; }
                for (int i = 0; i < n; i++)
                {
                    float w = Mathf.Lerp(tw, hw, i / (float)(n - 1));
                    var pt = new Vector2(Mathf.Lerp(p0.x, p2.x, w), apex - kk * (w - a) * (w - a));
                    float fade = Mathf.Clamp01((n - 1 - i) / (float)Mathf.Max(1, u.ribbonFadeSamples));
                    float wd = Mathf.Lerp(u.ribbonWidth.x, u.ribbonWidth.y, w);
                    body.Set(i, pt, wd, Fx.Hdr(u.lime, u.ribbonAlpha * fade));
                    core.Set(i, pt, Mathf.Min(u.ribbonCoreWidth, wd), Fx.Hdr(u.barGlint, u.ribbonCoreAlpha * fade));
                }
                body.count = core.count = n; body.SetVerticesDirty(); core.SetVerticesDirty();
            };
        }

        /// <summary>
        /// A drop thrown from <paramref name="p0"/> to <paramref name="p2"/> on a true parabola (steady sideways speed, one
        /// gravity) whose top is at canvas y <paramref name="apex"/>, on the timeline from <paramref name="t0"/> to
        /// <paramref name="t1"/> and hidden outside it. A darker drop a rim wider sits behind the lime one.
        /// </summary>
        void Drop(CineShot s, RallyTuning u, Vector2 p0, Vector2 p2, float apex, float t0, float t1, float size)
        {
            // y(w) = apex - kk (w - a)^2 passes p0 at w 0 and p2 at w 1 when a = r0 / (r0 + r2), r = sqrt(height under apex)
            float r0 = Mathf.Sqrt(Mathf.Max(1f, apex - p0.y)), r2 = Mathf.Sqrt(Mathf.Max(1f, apex - p2.y));
            float a = r0 / (r0 + r2), kk = (apex - p0.y) / (a * a);
            var rimSize = Vector2.one * (size + 2 * u.dropRimWidth);
            var it = s.Own(s.S.Sprite(FxLayer.Impact, RallySig.Drop, p0, rimSize, Fx.Hdr(u.dropRim, 0), FxMat.Alpha(1f), 8f, null, 0, true));
            var body = RallySig.Part(it.rt, RallySig.Drop, Vector2.zero, new Vector2(size, size), Fx.Hdr(u.lime, 0), FxMat.Alpha(1f));
            var shine = RallySig.Part(it.rt, RallySig.DropShine, Vector2.zero, new Vector2(size, size), Fx.Hdr(u.dropShine, 0), FxMat.Alpha(1f));
            it.tick = (x, p) =>
            {
                float w = Ease.Win(s.t, t0, t1);
                bool on = s.t >= t0 && s.t < t1;
                if (!on) { x.img.color = Fx.Hdr(u.dropRim, 0); body.color = Fx.Hdr(u.lime, 0); shine.color = Fx.Hdr(u.dropShine, 0); return; }
                x.rt.anchoredPosition = new Vector2(Mathf.Lerp(p0.x, p2.x, w), apex - kk * (w - a) * (w - a));
                x.rt.localRotation = Quaternion.Euler(0, 0, Trail(new Vector2(p2.x - p0.x, -2 * kk * (w - a))));
                float pop = 0.6f + 0.4f * Ease.OutCubic(Ease.Win(w, 0, 0.15f));
                x.rt.localScale = Vector3.one * pop;
                x.img.color = Fx.Hdr(u.dropRim, u.dropAlpha);
                body.color = Fx.Hdr(u.lime, u.dropAlpha);
                shine.color = Fx.Hdr(u.dropShine, u.dropShineAlpha);
            };
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<RallyTuning>.I;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.shade, s.Win(0.12f, 0.45f));
            if (s.At(u.pourStart, "mist"))
            {
                // fine spray off the rose while it pours, along the spout
                float spout = 48f - u.canTilt;
                var m = Fx.Sparks(u.lime, u.limeDeep);
                m.shape = FxShape.Dot; m.stretch = false; m.additive = false; m.intensity = 1f;
                m.rate = u.mistRate; m.duration = s.Real(u.pourStart, u.canOut.x); m.count = 30;
                m.angle = dir > 0 ? spout : 180 - spout; m.arc = 50; m.speedMin = u.mistSpeed.x; m.speedMax = u.mistSpeed.y;
                m.sizeMin = u.mistSize.x; m.sizeMax = u.mistSize.y; m.gravity = 900; m.lifeMin = 0.2f; m.lifeMax = 0.35f;
                s.Own(Fx.Emit(FxLayer.Impact, Rose(u, u.pourStart + 0.05f), m));
            }
            foreach (var l in landings)
                if (s.At(l.t, l.key)) Splash(s.S, u, l.at);
        }

        /// <summary>A small crown of droplets thrown upward where a drop lands (the card name sits just below). Real time.</summary>
        static void Splash(FxStage S, RallyTuning u, Vector2 at)
        {
            int n = Mathf.Max(1, u.splashDrops);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, Vector2.one * u.landGlowSize, Fx.Hdr(u.lime, 0), FxMat.Alpha(), Mathf.Max(0.05f, u.landGlowLife), (it, p) =>
                it.img.color = Fx.Hdr(u.lime, u.landGlowAlpha * Ease.Bump(p, 0.2f)), 0, true);
            for (int i = 0; i < n; i++)
            {
                float deg = 90 + (i - (n - 1) * 0.5f) * u.splashSpread + Fx.Rand(-8, 8);
                var v = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * Fx.Rand(u.splashSpeed.x, u.splashSpeed.y);
                float size = Fx.Rand(u.splashSize.x, u.splashSize.y);
                const float grav = 1400;
                S.Sprite(FxLayer.Impact, RallySig.Drop, at, new Vector2(size, size), Fx.Hdr(u.lime, 0), FxMat.Alpha(1f), u.splashLife, (x, p) =>
                {
                    float t = x.age;
                    x.rt.anchoredPosition = at + v * t + Vector2.down * 0.5f * grav * t * t;
                    x.rt.localRotation = Quaternion.Euler(0, 0, Trail(v + Vector2.down * grav * t));
                    x.img.color = Fx.Hdr(u.lime, u.dropAlpha * (1 - Ease.InQuad(Ease.Win(p, 0.5f, 1))));
                }, 0, true);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<RallyTuning>.I;
            var S = s.S;
            // the boss: a light Grove hit, a crown of lime drops and leaves
            var at = s.Boss;
            Fx.ImpactFrame(u.shade, at, u.lime, s.BossTargets, 1, false, 0.6f, kit: true);
            S.Shake(2, Vector2.up); S.HitStop(1); S.PostPulse(0.5f);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, Vector2.one * u.splashGlowSize, Fx.Hdr(u.limeDeep, 0), FxMat.Alpha(1f), u.splashGlowLife, (it, p) =>
            {
                float k = Ease.Bump(p, 0.2f);
                it.rt.sizeDelta = Vector2.one * u.splashGlowSize * (0.7f + 0.3f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(u.limeDeep, u.splashGlowAlpha * k);
            }, 0, true);
            for (int i = 0; i < u.crownDrops; i++) CrownDrop(S, u, at, i);
            var lv = Fx.Sparks(u.leaf, u.limeDeep); lv.shape = FxShape.Leaf; lv.stretch = false; lv.additive = false; lv.intensity = 1f;
            lv.count = u.bossLeaves; lv.angle = 90; lv.arc = 200; lv.speedMin = 250; lv.speedMax = 600; lv.gravity = 900; lv.spin = 540; lv.sizeMin = 18; lv.sizeMax = 30;
            Fx.Emit(FxLayer.Impact, at, lv);

            // every other card: its bar filling and the gain number
            var g = s.G;
            foreach (int k in others)
            {
                float d = Order(s, k) * u.sproutStep;
                var h = g.team[k];
                double need = h.Need > 0 ? h.Need : 1;
                float was = Mathf.Clamp01((float)(before[k] / need)), now = Mathf.Clamp01((float)(h.Charge / need));
                if (now - was > 0.005f) Fill(s, u, k, was, now, d);
                int gain = Mathf.RoundToInt((float)(h.Charge - before[k]));
                if (gain > 0)
                    s.fx.Numbers.Pop("+" + gain, HeroesFx.Card(k) + new Vector2(0, -49), u.gainColour, u.gainSize, 0.9f, 90, 1.6f, FxLayer.Numbers, d + u.fillRun * 0.5f, outline: u.gainOutline);
                s.fx.CardGlow(k, u.cardGlow);
                if (h.Charge >= h.Need && before[k] < h.Need)
                    KindsBKit.CardFrame(k, u.gold, u.readyFrameLife, u.readyFrameIntensity, 8, d + u.fillRun);
            }
        }

        static void CrownDrop(FxStage S, RallyTuning u, Vector2 at, int i)
        {
            float ang = Fx.Rand(10, 170) * Mathf.Deg2Rad;
            if (i % 5 == 4) ang = Fx.Rand(-40, 220) * Mathf.Deg2Rad;
            var v = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Fx.Rand(u.crownSpeed.x, u.crownSpeed.y);
            float size = Fx.Rand(u.crownSize.x, u.crownSize.y), life = u.crownLife * Fx.Rand(0.8f, 1.1f), grav = u.crownGravity;
            var it = S.Sprite(FxLayer.Impact, RallySig.Drop, at, new Vector2(size, size), Fx.Hdr(u.lime, 0), FxMat.Alpha(1f), life, null, 0, true);
            var shine = RallySig.Part(it.rt, RallySig.DropShine, Vector2.zero, new Vector2(size, size), Fx.Hdr(u.dropShine, 0), FxMat.Alpha(1f));
            it.tick = (x, p) =>
            {
                float a = x.age;
                var vel = v + Vector2.down * grav * a;
                x.rt.anchoredPosition = at + v * a + Vector2.down * 0.5f * grav * a * a;
                x.rt.localRotation = Quaternion.Euler(0, 0, Trail(vel));
                float fade = 1 - Ease.InQuad(Ease.Win(p, 0.55f, 1));
                float pop = 0.5f + 0.5f * Ease.OutCubic(Ease.Win(p, 0, 0.15f));
                x.rt.localScale = Vector3.one * pop;
                x.img.color = Fx.Hdr(u.lime, u.dropAlpha * fade);
                shine.color = Fx.Hdr(u.dropShine, u.dropShineAlpha * fade);
            };
        }

        /// <summary>
        /// Card k's charge bar filling from <paramref name="was"/> to <paramref name="now"/> (shares of the bar). The HUD
        /// already shows the new level, so the new part is held dark and a lime fill runs into it with a pale glint at its
        /// edge, then the lime fades into the hero colour under it. Everything is parented inside the HUD's own bar ("Ch"
        /// under the card), after its fill and before its text, so the numbers and READY stay on top; anchors in shares of
        /// the bar, so it follows any card pop. With no bar found it falls back to a 168 x 30 box on the effect layer.
        /// </summary>
        static void Fill(CineShot s, RallyTuning u, int k, float was, float now, float delay)
        {
            var S = s.S;
            var back = Tuning<HeroesGameTuning>.I.chargeBack; back.a = 1;
            float life = u.fillRun + u.fillHold + u.fillFade;
            var grp = S.Group(FxLayer.Impact, HeroesFx.Card(k) + KindsBKit.ChargeBar, life, null, delay, true);
            grp.rt.sizeDelta = new Vector2(168, 30);
            var card = s.fx.CardRect(k);
            var bar = card != null ? card.Find("Ch") as RectTransform : null;
            if (bar != null)
            {
                var old = bar.Find("RallyFill"); if (old != null) Object.Destroy(old.gameObject);
                grp.go.name = "RallyFill";
                grp.rt.SetParent(bar, false);
                grp.rt.SetAsLastSibling();
                grp.rt.anchorMin = Vector2.zero; grp.rt.anchorMax = Vector2.one; grp.rt.pivot = new Vector2(0.5f, 0.5f);
                grp.rt.offsetMin = grp.rt.offsetMax = Vector2.zero;
                grp.rt.localRotation = Quaternion.identity; grp.rt.localScale = Vector3.one;
            }
            Image Span(Color c)
            {
                var img = RallySig.Part(grp.rt, null, Vector2.zero, Vector2.zero, c, FxMat.Alpha(1f));
                var r = img.rectTransform; r.anchorMin = new Vector2(was, 0); r.anchorMax = new Vector2(was, 1); r.offsetMin = r.offsetMax = Vector2.zero;
                return img;
            }
            var mask = Span(back);
            var fill = Span(Fx.Hdr(u.lime, 0));
            var glint = RallySig.Part(grp.rt, FxTex.Get(FxShape.Glow), Vector2.zero, u.barGlintSize, Fx.Hdr(u.barGlint, 0), FxMat.Alpha(1f));
            var gr = glint.rectTransform; gr.anchorMin = gr.anchorMax = new Vector2(was, 0.5f);
            var gc = HeroesFx.Card(k) + KindsBKit.ChargeBar;
            float glowLife = u.fillRun + Mathf.Max(0.05f, u.fillGlowFade);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), gc, u.fillGlowSize, Fx.Hdr(u.lime, 0), FxMat.Alpha(1f), glowLife, (it, p) =>
            {
                float a = it.age;
                float x = Mathf.Lerp(was, now, Ease.OutCubic(Ease.Win(a, 0, u.fillRun)));
                it.rt.anchoredPosition = new Vector2(gc.x - 84f + x * 168f, gc.y);
                it.img.color = Fx.Hdr(u.lime, u.fillGlowAlpha * (1 - Ease.Win(a, u.fillRun, glowLife)));
            }, delay, true);
            grp.tick = (it, p) =>
            {
                float a = it.age;
                float run = Ease.OutCubic(Ease.Win(a, 0, u.fillRun));
                float x = Mathf.Lerp(was, now, run);
                mask.rectTransform.anchorMin = new Vector2(x, 0); mask.rectTransform.anchorMax = new Vector2(now, 1);
                mask.color = run < 1 ? back : Fx.Hdr(back, 0);
                fill.rectTransform.anchorMax = new Vector2(x, 1);
                fill.color = Fx.Hdr(u.lime, u.fillAlpha * (1 - Ease.Win(a, u.fillRun + u.fillHold, life)));
                gr.anchorMin = gr.anchorMax = new Vector2(x, 0.5f); gr.anchoredPosition = Vector2.zero;
                glint.color = Fx.Hdr(u.barGlint, u.barGlintAlpha * Ease.Win(a, 0, 0.04f) * (1 - Ease.Win(a, u.fillRun - 0.04f, u.fillRun + 0.06f)));
            };
        }

        public override float ResultShotDelay => 0.2f;
    }
}
