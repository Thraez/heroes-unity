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
    /// Can (0.5): a moss green watering can with brass trim pops up over her card as the cut-in band closes and tips to pour
    /// toward the side with more heroes.
    /// Pour (0.62): from its rose an arc of lime drops streams to every other standing hero's card, a stream per card,
    /// landing on the portrait with small splashes; a big water drop with a trail arcs to the boss and lands on the hit.
    /// Impact (0.9): a light Grove hit (IF 1, S2, H1): the drop bursts into a crown of lime drops and leaves on the boss.
    /// Then on each other card a sprout pops out of a soil mound on the portrait (under the charge bar, clear of the name
    /// and health), and the charge bar fills: the new 30% is held dark and a lime fill runs into it from the old level with
    /// a bright bead at its edge, then fades into the hero colour the HUD already shows. A card this made ready gets a gold
    /// frame. The caster's own card gets nothing. If the hero has a painted -fx plate it glows, round-feathered, behind the
    /// can; Moss Tender has none, so the code shapes (RallySig) carry it alone.
    /// </summary>
    public sealed class Rally : AbilityFx
    {
        public override string Kind => "rally";
        readonly List<int> others = new List<int>();
        readonly double[] before = new double[5];
        readonly List<(float t, Vector2 at, string key)> landings = new List<(float, Vector2, string)>();
        Vector2 home; int dir = 1;

        static Vector2 Bez(Vector2 a, Vector2 b, Vector2 c, float u) { float v = 1 - u; return v * v * a + 2 * v * u * b + u * u * c; }
        static Vector2 BezD(Vector2 a, Vector2 b, Vector2 c, float u) => 2 * (1 - u) * (b - a) + 2 * u * (c - b);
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
            float wob = Mathf.Sin(t * 40f) * u.canWobble * Ease.Win(t, u.pourStart, u.pourStart + 0.04f) * (1 - Ease.Win(t, 0.86f, 0.9f));
            ang = -dir * (u.canTilt * tip + wob);
            scale = Mathf.Max(0.01f, Ease.OutBack(Ease.Win(t, u.canIn.x, u.canIn.y), 1.8f));
            alpha = Ease.Win(t, u.canIn.x, u.canIn.x + 0.03f) * (1 - Ease.Win(t, u.canOut.z, u.canOut.w));
        }

        Vector2 Rose(RallyTuning u, float t)
        {
            Pose(u, t, out var pos, out var ang, out var sc, out _);
            var rs = RallySig.RoseShare;
            return pos + Rot(new Vector2(rs.x * u.canSize.x * dir, rs.y * u.canSize.y) * sc, ang);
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
            BuildBomb(s, u);
        }

        void BuildCan(CineShot s, RallyTuning u)
        {
            var S = s.S;
            // the hero's painted -fx plate, round-feathered, glowing behind the can (none for Moss Tender today)
            var plate = s.art != null ? RallySig.Feathered(s.art.fx, u.plateFeather) : null;
            if (plate != null)
            {
                float w = u.canSize.x * u.plateScale, h = w * plate.rect.height / Mathf.Max(1f, plate.rect.width);
                var pl = s.Own(S.Sprite(FxLayer.Impact, plate, home, new Vector2(w, h), Fx.Hdr(Color.white, 0), FxMat.Alpha(1f), 8f, null, 0, true));
                pl.tick = (it, p) => it.img.color = Fx.Hdr(Color.white, u.plateAlpha * Ease.Win(s.t, u.canIn.x, u.canIn.y) * (1 - Ease.Win(s.t, u.canOut.x, u.canOut.w)));
            }
            var grp = s.Own(S.Group(FxLayer.Impact, home, 8f, null, 0, true));
            var size = u.canSize;
            var body = RallySig.Part(grp.rt, RallySig.Can, Vector2.zero, size, Fx.Hdr(u.canBody, 0), FxMat.Alpha(1f));
            var shine = RallySig.Part(grp.rt, RallySig.CanShine, Vector2.zero, size, Fx.Hdr(u.canShine, 0), FxMat.Alpha(1f));
            var trim = RallySig.Part(grp.rt, RallySig.CanTrim, Vector2.zero, size, Fx.Hdr(u.canTrim, 0), FxMat.Alpha(1f));
            var edge = RallySig.Part(grp.rt, RallySig.CanOutline, Vector2.zero, size, Fx.Hdr(u.canEdge, 0), FxMat.Alpha(1f));
            grp.tick = (it, p) =>
            {
                Pose(u, s.t, out var pos, out var ang, out var sc, out var a);
                it.rt.anchoredPosition = pos;
                it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                it.rt.localScale = new Vector3(dir * sc, sc, 1);
                body.color = Fx.Hdr(u.canBody, a); trim.color = Fx.Hdr(u.canTrim, a);
                shine.color = Fx.Hdr(u.canShine, u.canShineAlpha * a); edge.color = Fx.Hdr(u.canEdge, a);
            };
        }

        /// <summary>One card's stream: drops leave the rose one after another and arc down onto the portrait.</summary>
        void BuildStream(CineShot s, RallyTuning u, int k)
        {
            var land = HeroesFx.Card(k) + u.sproutBase;
            float lag = Order(s, k) * u.cardLag;
            for (int q = 0; q < u.dropsPerCard; q++)
            {
                float t0 = u.pourStart + lag + q * u.dropGap, t1 = t0 + u.dropTravel;
                var p0 = Rose(u, t0);
                var p2 = land + new Vector2(Fx.Rand(-u.landJitter, u.landJitter), Fx.Rand(-10, 10));
                var p1 = (p0 + p2) * 0.5f + Vector2.up * (u.arcBase + u.arcPerDist * Mathf.Abs(p2.x - p0.x));
                p1.y = Mathf.Max(p1.y, Mathf.Max(p0.y, p2.y) + u.arcBase * 0.5f);
                float size = q % 2 == 0 ? u.dropSize : u.dropSizeSmall;
                Drop(s, u, p0, p1, p2, t0, t1, size);
                if (q % 2 == 0) landings.Add((t1, p2, "land" + k + "_" + q));
            }
        }

        /// <summary>A drop on a timeline path from <paramref name="t0"/> to <paramref name="t1"/>, hidden outside it.</summary>
        void Drop(CineShot s, RallyTuning u, Vector2 p0, Vector2 p1, Vector2 p2, float t0, float t1, float size, float trailLag = 0)
        {
            var it = s.Own(s.S.Sprite(FxLayer.Impact, RallySig.Drop, p0, new Vector2(size, size), Fx.Hdr(u.lime, 0), FxMat.Alpha(1f), 8f, null, 0, true));
            var shine = RallySig.Part(it.rt, RallySig.DropShine, Vector2.zero, new Vector2(size, size), Fx.Hdr(u.dropShine, 0), FxMat.Alpha(1f));
            it.tick = (x, p) =>
            {
                float w = Ease.Win(s.t, t0, t1) - trailLag;
                bool on = s.t >= t0 && s.t < t1 && w > 0;
                if (!on) { x.img.color = Fx.Hdr(u.lime, 0); shine.color = Fx.Hdr(u.dropShine, 0); return; }
                var d = BezD(p0, p1, p2, w);
                x.rt.anchoredPosition = Bez(p0, p1, p2, w);
                x.rt.localRotation = Quaternion.Euler(0, 0, Trail(d));
                float pop = 0.45f + 0.55f * Ease.OutCubic(Ease.Win(w, 0, 0.2f));
                x.rt.localScale = new Vector3(pop, pop * (1 + 0.22f * Mathf.Sin(Mathf.PI * w)), 1);
                x.img.color = Fx.Hdr(u.lime, u.dropAlpha);
                shine.color = Fx.Hdr(u.dropShine, u.dropShineAlpha);
            };
        }

        /// <summary>The big drop to the boss and its trail, landing on the hit.</summary>
        void BuildBomb(CineShot s, RallyTuning u)
        {
            var p0 = Rose(u, u.bombAt); var p2 = s.Boss;
            var p1 = (p0 + p2) * 0.5f + new Vector2(-dir * 120, u.bombArc);
            const float hit = 0.9f;
            for (int i = u.bombTrail; i >= 0; i--)
                Drop(s, u, p0, p1, p2, u.bombAt, hit, u.bombSize * Mathf.Pow(0.72f, i), i * u.bombTrailLag);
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
                m.rate = u.mistRate; m.duration = s.Real(u.pourStart, 0.86f); m.count = 40;
                m.angle = dir > 0 ? spout : 180 - spout; m.arc = 50; m.speedMin = u.mistSpeed.x; m.speedMax = u.mistSpeed.y;
                m.sizeMin = u.mistSize.x; m.sizeMax = u.mistSize.y; m.gravity = 900; m.lifeMin = 0.25f; m.lifeMax = 0.45f;
                s.Own(Fx.Emit(FxLayer.Impact, Rose(u, u.pourStart + 0.05f), m));
            }
            foreach (var l in landings)
                if (s.At(l.t, l.key))
                {
                    var f = Fx.Sparks(u.lime, u.limeDeep);
                    f.shape = FxShape.Dot; f.stretch = false; f.additive = false; f.intensity = 1f; f.count = u.landFlecks;
                    f.angle = 90; f.arc = 120; f.speedMin = 120; f.speedMax = 260; f.gravity = 900; f.sizeMin = 8; f.sizeMax = 14; f.lifeMin = 0.2f; f.lifeMax = 0.35f;
                    Fx.Emit(FxLayer.Impact, l.at, f);
                }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<RallyTuning>.I;
            var S = s.S;
            // the boss: a light Grove hit, the big drop bursting into a crown of lime drops and leaves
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

            // every other card: a sprout and its bar filling
            var g = s.G;
            foreach (int k in others)
            {
                float d = Order(s, k) * u.sproutStep;
                Sprout(s, u, k, d);
                var h = g.team[k];
                double need = h.Need > 0 ? h.Need : 1;
                float was = Mathf.Clamp01((float)(before[k] / need)), now = Mathf.Clamp01((float)(h.Charge / need));
                if (now - was > 0.005f) Fill(s, u, k, was, now, d);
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

        /// <summary>A sprout on card k's portrait: a soil mound, a stem that shoots up, two leaves that pop open. Real time,
        /// so it outlives the shot.</summary>
        static void Sprout(CineShot s, RallyTuning u, int k, float delay)
        {
            var S = s.S;
            var at = HeroesFx.Card(k) + u.sproutBase;
            float life = u.sproutHold + u.sproutFade;
            var grp = S.Group(FxLayer.Impact, at, life, null, delay, true);
            var mound = RallySig.Part(grp.rt, RallySig.Mound, new Vector2(0, -u.moundSize.y * 0.3f), u.moundSize, Fx.Hdr(u.soil, 0), FxMat.Alpha(1f), new Vector2(0.5f, 0));
            var stem = RallySig.Part(grp.rt, RallySig.Stem, Vector2.zero, u.stemSize, Fx.Hdr(u.stem, 0), FxMat.Alpha(1f), new Vector2(0.5f, 0));
            var lr = RallySig.Part(grp.rt, RallySig.Leaf, Vector2.zero, u.leafSize, Fx.Hdr(u.leaf, 0), FxMat.Alpha(1f), new Vector2(0, 0.5f));
            var ll = RallySig.Part(grp.rt, RallySig.Leaf, Vector2.zero, u.leafSize, Fx.Hdr(u.leaf, 0), FxMat.Alpha(1f), new Vector2(0, 0.5f));
            mound.transform.SetAsFirstSibling();
            float topX = -3f * u.stemSize.x / 28f;
            grp.tick = (it, p) =>
            {
                float a = it.age;
                float grow = Ease.OutBack(Mathf.Clamp01(a / Mathf.Max(0.01f, u.stemGrow)), 1.4f);
                float pop = Mathf.Max(0.01f, Ease.OutBack(Ease.Win(a, u.leafPop.x, u.leafPop.y), 2.2f));
                float fade = 1 - Ease.Win(a, u.sproutHold, u.sproutHold + u.sproutFade);
                float sway = Mathf.Sin(a * 6f) * 4f;
                mound.rectTransform.localScale = Vector3.one * Mathf.Max(0.01f, Ease.OutBack(Ease.Win(a, 0, 0.1f), 1.6f));
                stem.rectTransform.localScale = new Vector3(1, Mathf.Max(0.01f, grow), 1);
                var tip = new Vector2(topX, u.stemSize.y * 0.96f * Mathf.Min(grow, 1.05f));
                lr.rectTransform.anchoredPosition = ll.rectTransform.anchoredPosition = tip;
                lr.rectTransform.localRotation = Quaternion.Euler(0, 0, u.leafAngle + sway);
                lr.rectTransform.localScale = Vector3.one * pop;
                ll.rectTransform.localRotation = Quaternion.Euler(0, 0, -(u.leafAngle - sway));
                ll.rectTransform.localScale = new Vector3(-pop, pop, 1);
                mound.color = Fx.Hdr(u.soil, 0.95f * fade); stem.color = Fx.Hdr(u.stem, fade);
                lr.color = ll.color = Fx.Hdr(u.leaf, fade);
            };
            var top = at + new Vector2(topX, u.stemSize.y * 0.96f);
            Fx.Glow(FxLayer.Impact, top, Fx.Hdr(u.lime, u.glintAlpha), u.glintSize, 0.3f, 1f, delay + u.leafPop.x);
            S.After(delay + u.leafPop.x, () =>
            {
                var b = Fx.Sparks(u.leaf, u.limeDeep); b.shape = FxShape.Leaf; b.stretch = false; b.additive = false; b.intensity = 1f;
                b.count = u.leafBurst; b.angle = 90; b.arc = 150; b.speedMin = u.leafBurstSpeed.x; b.speedMax = u.leafBurstSpeed.y;
                b.gravity = 700; b.spin = 540; b.sizeMin = 12; b.sizeMax = 22;
                Fx.Emit(FxLayer.Impact, top, b);
            }, true);
        }

        /// <summary>
        /// Card k's charge bar filling from <paramref name="was"/> to <paramref name="now"/> (shares of the bar). The HUD
        /// already shows the new level, so the new part is held dark and a lime fill runs into it with a bead at its edge,
        /// then the lime fades into the hero colour under it. The bar geometry mirrors HeroesGame's card layout (168 x 30,
        /// centred at <see cref="KindsBKit.ChargeBar"/>).
        /// </summary>
        static void Fill(CineShot s, RallyTuning u, int k, float was, float now, float delay)
        {
            const float BarW = 168, BarH = 30;
            var S = s.S;
            var c = HeroesFx.Card(k) + KindsBKit.ChargeBar;
            var back = Tuning<HeroesGameTuning>.I.chargeBack; back.a = 1;
            float life = u.fillRun + u.fillHold + u.fillFade;
            var grp = S.Group(FxLayer.Impact, c, life, null, delay, true);
            var mask = RallySig.Part(grp.rt, null, Vector2.zero, new Vector2(0, BarH), back, FxMat.Alpha(1f), new Vector2(0, 0.5f));
            var fill = RallySig.Part(grp.rt, null, Vector2.zero, new Vector2(0, BarH), Fx.Hdr(u.lime, 0), FxMat.Alpha(1f), new Vector2(0, 0.5f));
            var head = RallySig.Part(grp.rt, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * u.headSize, Fx.Hdr(u.lime, 0), FxMat.Add(1f));
            float x0 = -BarW / 2 + was * BarW, x1 = -BarW / 2 + now * BarW;
            grp.tick = (it, p) =>
            {
                float a = it.age;
                float run = Ease.OutCubic(Ease.Win(a, 0, u.fillRun));
                float x = Mathf.Lerp(x0, x1, run);
                mask.rectTransform.anchoredPosition = new Vector2(x, 0); mask.rectTransform.sizeDelta = new Vector2(Mathf.Max(0, x1 - x), BarH);
                mask.color = run < 1 ? back : Fx.Hdr(back, 0);
                fill.rectTransform.anchoredPosition = new Vector2(x0, 0); fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(0, x - x0), BarH);
                fill.color = Fx.Hdr(u.lime, u.fillAlpha * (1 - Ease.Win(a, u.fillRun + u.fillHold, life)));
                head.rectTransform.anchoredPosition = new Vector2(x, 0);
                head.color = Fx.Hdr(u.lime, u.headAlpha * Ease.Win(a, 0, 0.04f) * (1 - Ease.Win(a, u.fillRun, u.fillRun + 0.15f)));
            };
        }

        public override float ResultShotDelay => 0.2f;
    }
}
