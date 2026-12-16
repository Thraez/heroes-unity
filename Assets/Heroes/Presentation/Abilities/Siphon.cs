using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// siphon (Pell Shoreling, Siphon), part 10 payoff.
    /// Wind-up: drops gather into the shell at the top of the staff in his picture (PellBand).
    /// Release (0.62): a painted stream of water leaves the shell, bends over the hero row with drops falling behind it and
    /// strikes the boss at 0.9.
    /// Impact (0.9): one painted contact mark, S5, H2; the boss throws up a crown of painted drops, and green life motes pull
    /// into the wound.
    /// Result: a stream of drops runs from the boss to each standing hero, a crown of water opens behind the figure, the
    /// figure glows life green and the heal number pops (the shown bar is held until then). It runs on real time and outlives
    /// the shot, so it plays in full in the fast cutscene too. Reduced motion: a line to the boss, then the crowns fade in.
    /// </summary>
    public sealed class Siphon : AbilityFx
    {
        public override string Kind => "siphon";
        public override void Tick(CineShot s)
        {
            var u = Tuning<SiphonTuning>.I;
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.water * u.vignetteDim, s.Win(0.15f, 0.5f));

            if (s.At(0.62f, "release"))
            {
                // the water leaves the shell at the top of the staff his figure in the row holds
                BandShot.ToBoss(s, Tuning<BandShotTuning>.I.pell);
                s.S.Shake(1, Vector2.up);
            }
        }

        /// <summary>Alpha blended water drops (no bloom), so they keep the water colour on any background.</summary>
        static FxBurst Drops(Color a, Color b, int count, float angle, float arc, float speedMin, float speedMax, float gravity, float sizeMin, float sizeMax, float lifeMin, float lifeMax)
        {
            return new FxBurst
            {
                count = count, angle = angle, arc = arc, speedMin = speedMin, speedMax = speedMax, gravity = gravity, sizeMin = sizeMin, sizeMax = sizeMax,
                lifeMin = lifeMin, lifeMax = lifeMax, shape = FxShape.Dot, stretch = true, stretchScale = 0.04f, additive = false, intensity = 1f,
            }.Cols(a, b).Art("tide-drop", 1f, 1.8f);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<SiphonTuning>.I;
            var at = s.Boss + u.jetHit;
            BandShot.Mark(s, Tuning<BandShotTuning>.I.pell, HeroHits.Looks.pell);
            s.S.Shake(5, Vector2.up);
            s.S.HitStop(2);
            s.S.Punch(at, 0.9f);
            s.S.PostPulse(0.7f);

            if (!ElementFx.Live(ElementFx.Water)) Crown(s, u, at);   // the mark's own hit throws real drops
            Plate(s, u, at);
            BossNumberBacking(s, u);

            // life is pulled into the wound before the ribbons carry it out; kept above the label band
            var m = Fx.Motes(u.life, u.lifeLight); m.count = u.gatherCount; m.sizeMin = u.gatherSize.x; m.sizeMax = u.gatherSize.y; m.inward = u.gatherReach; m.orbit = u.gatherOrbit;
            m.lifeMin = 0.25f; m.lifeMax = 0.35f; m.additive = false; m.intensity = 1f;
            Fx.Emit(FxLayer.Impact, at + new Vector2(0, u.gatherLift), m);

            // life for each standing hero, staggered out from Pell's card
            var g = s.G;
            float k = s.full ? Mathf.Max(0.1f, u.fullStretch) : 1;
            for (int i = 0; i < g.team.Length && i < 5; i++)
            {
                if (!KindsBKit.Standing(g, i)) continue;
                int slot = i;
                float delay = (u.ribbonStart + u.ribbonStagger * Mathf.Abs(slot - s.slot)) * k;
                float travel = s.Calm ? 0.05f : Mathf.Max(0.05f, u.ribbonTravel * k);
                var card = HeroesFx.CardTop(slot);
                var from = s.Boss + new Vector2((card.x - 540) * u.ribbonFan, u.ribbonFeetY);
                var to = HeroesFx.Card(slot) + new Vector2(0, u.ribbonLandY);
                // hold the bar (and its + number) until this card's ribbon lands
                if (s.fx != null) s.fx.HoldHero(slot, delay + travel + 0.02f);
                // a stream of painted drops from the boss to the hero, and a soft sea light that rises behind the figure
                BandShot.Carry(s, from, slot, u.ribbonBow * 0.5f, delay, travel, "tide-splash", 0, 300, HeroHits.Looks.pellHealed);
                s.S.After(delay + travel, () => Land(s, u, slot, to), true);
            }
        }

        /// <summary>
        /// The jet bursts on the boss as a water crown: teardrop drops (water body, foam highlight) fanned up and out
        /// over crownArc, slowing as they reach their throw while gravity pulls them down, and one flat ring (a crown seen
        /// from the side) growing and thinning. Nothing goes into the label band: the arc never points down, the ring is
        /// squashed to stay above it, and a drop fades out as it falls toward it. Real time.
        /// </summary>
        static void Crown(CineShot s, SiphonTuning u, Vector2 at)
        {
            int n = Mathf.Max(1, u.crownDrops);
            float life = Mathf.Max(u.crownLife.y, u.ringLife) + 0.05f;
            var g = s.S.Group(FxLayer.Impact, Vector2.zero, life, null, 0, true);
            SiphonSig.Anchor(g.rt);
            int segs = Mathf.Max(12, u.ringSegments);
            var ring = SiphonSig.NewStrip(g.rt, FxMat.Alpha(), segs + 1);
            bool wet = FxArt.Usable("tide-drop");   // painted drops, and no drawn ring (the contact mark is the shape of the hit)
            var dir = new Vector2[n]; var dist = new float[n]; var size = new float[n]; var dl = new float[n];
            var body = new UnityEngine.UI.Image[n]; var lit = new UnityEngine.UI.Image[n];
            for (int q = 0; q < n; q++)
            {
                float ang = Mathf.Lerp(u.crownArc.x, u.crownArc.y, (q + 0.5f) / n) + Fx.Rand(-6, 6);
                dir[q] = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                dist[q] = Fx.Rand(u.crownThrow.x, u.crownThrow.y);
                size[q] = Fx.Rand(u.crownDropSize.x, u.crownDropSize.y);
                dl[q] = Fx.Rand(u.crownLife.x, u.crownLife.y);
                body[q] = SiphonSig.Part(g.rt, wet ? FxArt.Pick("tide-drop", q % 4) : SiphonSig.Drop, at, wet ? Vector2.one * size[q] * 1.5f : new Vector2(size[q] * 0.75f, size[q]), Color.clear, FxMat.Alpha());
            }
            // highlights after every body, so each draws on top
            for (int q = 0; q < n; q++)
                lit[q] = SiphonSig.Part(g.rt, SiphonSig.Drop, at, new Vector2(size[q] * 0.3f * 0.75f, size[q] * 0.3f), Color.clear, FxMat.Alpha());
            Color bodyC = u.crownBody, litC = u.crownLight, ringC = u.ringColour;
            float outT = Mathf.Max(0.05f, u.crownOut), grav = u.crownGravity, bandTop = u.textBand.y, margin = Mathf.Max(1, u.bandMargin);
            Vector2 rR = u.ringRadius, rT = u.ringThick; float rA = u.ringAlpha, rGrow = Mathf.Max(0.02f, u.ringGrow), rLife = Mathf.Max(0.05f, u.ringLife), squash = u.ringSquash;
            var ringAt = at + new Vector2(0, u.ringLift);
            g.tick = (it, p) =>
            {
                float age = it.age;
                // the ring: grows fast, thins and fades over its life
                float rp = Mathf.Clamp01(age / rLife);
                if (wet || rp >= 1) ring.count = 0;
                else
                {
                    float rr = Mathf.Lerp(rR.x, rR.y, Ease.OutCubic(age / rGrow));
                    float th = Mathf.Lerp(rT.x, rT.y, rp) / 0.75f;   // the strip's soft edge is at half alpha at 0.75 of its width
                    var col = Fx.Hdr(ringC, rA * (1 - rp) * Ease.Win(age, 0, 0.02f));
                    for (int i = 0; i <= segs; i++)
                    {
                        float a = (float)i / segs * Mathf.PI * 2;
                        ring.Set(i, ringAt + new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr * squash), th, col);
                    }
                    ring.count = segs + 1;
                }
                ring.SetVerticesDirty();
                // the drops: thrown out, slowing, falling, tip trailing
                for (int q = 0; q < n; q++)
                {
                    if (age >= dl[q]) { body[q].color = lit[q].color = Color.clear; continue; }
                    float k = Mathf.Clamp01(age / outT), e = 1 - (1 - k) * (1 - k) * (1 - k);
                    float de = k < 1 ? 3 * (1 - k) * (1 - k) / outT : 0;
                    var pos = at + dir[q] * (20 + dist[q] * e) + new Vector2(0, -0.5f * grav * age * age);
                    var vel = dir[q] * dist[q] * de + new Vector2(0, -grav * age);
                    var vd = vel.sqrMagnitude > 1e-4f ? vel.normalized : Vector2.down;
                    var rot = Quaternion.Euler(0, 0, SiphonSig.Angle(-vel) - 90);
                    float a = Ease.Win(age, 0, 0.03f) * (1 - Ease.InQuad(Ease.Win(age, dl[q] * 0.6f, dl[q]))) * Mathf.Clamp01((pos.y - bandTop) / margin);
                    body[q].rectTransform.anchoredPosition = pos; body[q].rectTransform.localRotation = rot;
                    body[q].color = Fx.Hdr(wet ? Color.white : bodyC, 0.95f * a);
                    // the highlight sits on the round body, which leads (the tip trails), a little to one side
                    lit[q].rectTransform.anchoredPosition = pos + vd * size[q] * 0.2f + Vector2.Perpendicular(vd) * size[q] * 0.1f;
                    lit[q].rectTransform.localRotation = rot;
                    lit[q].color = Fx.Hdr(litC, wet ? 0 : 0.9f * a);
                }
            };
        }

        /// <summary>
        /// A soft navy disc where the big boss number pops (numbers draw on the layer above), following its hold and rise
        /// from DamageNumbersTuning, so the number reads over the crown. Real time.
        /// </summary>
        static void BossNumberBacking(CineShot s, SiphonTuning u)
        {
            var dn = Tuning<DamageNumbersTuning>.I; var bn = dn.bigNumber;
            var at = s.Boss + bn.offset;
            float life = bn.life, rise = bn.rise, hold = Mathf.Max(dn.minHold, life - dn.fadeTime);
            Color col = u.bossBacking; float aMax = u.bossBackingAlpha;
            s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), at, u.bossBackingSize, Fx.Hdr(col, 0), FxMat.Alpha(), life, (it, p) =>
            {
                float out01 = Mathf.Clamp01((it.age - hold) / Mathf.Max(0.01f, life - hold));
                it.rt.anchoredPosition = at + new Vector2(0, rise * Ease.OutQuad(out01));
                it.img.color = Fx.Hdr(col, aMax * Ease.Win(it.age, 0, 0.04f) * (1 - out01));
            }, 0, true);
        }

        /// <summary>The hero's painted -fx plate, feathered round, swelling over the hit. Only when the hero has one. Real time.</summary>
        static void Plate(CineShot s, SiphonTuning u, Vector2 at)
        {
            var sp = s.art != null ? s.art.fx : null;
            if (sp == null || sp.texture == null) return;
            float life = Mathf.Max(0.1f, u.plateLife), from = u.plateFrom, aMax = u.plateAlpha;
            var g = s.S.Group(FxLayer.Impact, at, life, null, 0, true);
            var pl = SiphonSig.NewPlate(g.rt, sp, u.plateWidth, u.plateFull, FxMat.Alpha());
            // drawn first in the group's layer order is not guaranteed, so put it under the crown by sibling order
            g.rt.SetAsFirstSibling();
            g.tick = (it, p) =>
            {
                it.rt.localScale = Vector3.one * Mathf.Lerp(from, 1f, Ease.OutCubic(Ease.Win(p, 0, 0.3f)));
                pl.color = new Color(1, 1, 1, aMax * Ease.Win(p, 0, 0.08f) * (1 - Ease.InQuad(Ease.Win(p, 0.5f, 1))));
            };
        }

        /// <summary>The drops reach card <paramref name="slot"/>: a small green splash above the card, a soft green glow inside
        /// the card's edge, life drops rising up its sides and a dark backing under its heal number. Real time.</summary>
        static void Land(CineShot s, SiphonTuning u, int slot, Vector2 at)
        {
            var S = FxStage.I; if (S == null) return;
            if (!ElementFx.Live(ElementFx.Water)) Fx.Emit(FxLayer.Impact, at, Drops(u.life, u.lifeLight, u.landDrops, 90, 150, 200, 450, 1500, u.landDropSize.x, u.landDropSize.y, 0.25f, 0.4f));

            // a soft inner glow (no hard frame line), fading out over cardGlowLife
            Color gc = u.cardGlowColour; float gA = u.cardGlowAlpha, gLife = Mathf.Max(0.05f, u.cardGlowLife);
            // the hero's own figure glows life green instead of a card-box edge glow
            if (HeroesFx.I != null) HeroesFx.I.FigureGlow(slot, Fx.Hdr(gc, 0.45f), gLife + 0.1f, p => Ease.Win(p, 0, 0.1f) * (1 - p));
            if (gA > 0) S.Sprite(FxLayer.Impact, SiphonSig.CardGlow(KindsBKit.CardSize, u.cardGlowWidth), HeroesFx.Card(slot), KindsBKit.CardSize, Color.clear, FxMat.Alpha(), gLife, (it, p) =>
            {
                it.img.color = Fx.Hdr(gc, gA * Ease.Win(it.age, 0, 0.05f) * (1 - p));
            }, 0, true);

            var c = HeroesFx.Card(slot);
            int rise = Mathf.Max(0, u.riseDrops);
            float y0 = c.y + u.riseY.x, y1 = c.y + u.riseY.y, sz = u.riseDropSize, rl = Mathf.Max(0.1f, u.riseLife);
            Color lifeC = u.life;
            for (int q = 0; q < rise; q++)
            {
                float x = c.x + (q % 2 == 0 ? -1 : 1) * u.riseX + Fx.Rand(-6, 6), ph = Fx.Rand(0, 6.28f);
                // rising drops point their tip down, trailing
                S.Sprite(FxLayer.Impact, SiphonSig.Drop, new Vector2(x, y0), new Vector2(sz * 0.75f, sz), Fx.Hdr(lifeC, 0), FxMat.Alpha(), rl, (it, p) =>
                {
                    it.rt.anchoredPosition = new Vector2(x + Mathf.Sin(p * 8f + ph) * 5f, Mathf.Lerp(y0, y1, Ease.OutQuad(p)));
                    it.rt.localRotation = Quaternion.Euler(0, 0, 180);
                    it.img.color = Fx.Hdr(lifeC, 0.9f * Ease.Win(p, 0, 0.15f) * (1 - Ease.InQuad(Ease.Win(p, 0.6f, 1))));
                }, q * 0.06f, true);
            }

            // a soft dark disc under the heal number while it shows (numbers draw on the layer above this one)
            var dn = Tuning<DamageNumbersTuning>.I; var h = dn.heal;
            var nAt = c + h.offset;
            float nLife = h.life, nRise = h.rise, nHold = Mathf.Max(dn.minHold, nLife - dn.fadeTime);
            Color bk = u.backing; float bkA = u.backingAlpha;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), nAt, u.backingSize, Fx.Hdr(bk, 0), FxMat.Alpha(), nLife, (it, p) =>
            {
                float out01 = Mathf.Clamp01((it.age - nHold) / Mathf.Max(0.01f, nLife - nHold));
                it.rt.anchoredPosition = nAt + new Vector2(0, nRise * Ease.OutQuad(out01));
                it.img.color = Fx.Hdr(bk, bkA * Ease.Win(it.age, 0, 0.05f) * (1 - out01));
            }, 0.02f, true);
        }

        public override float ResultShotDelay => 0.35f;
    }
}
