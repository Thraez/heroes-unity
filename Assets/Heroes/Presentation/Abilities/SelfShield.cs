using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// selfshield (Orrin Stonevow, Bulwark). Storyboard section 6, FAST column: a dusty sun haze gathers on his own card
    /// only while sandstone grit drifts in. At the cut two sandstone pillars drop either side of his card (small thuds at
    /// 0.76 and 0.83), then a heavy sun-carved slab falls from high above and slams onto the card at the impact: dust
    /// rolls out along the floor, gold rays burst through the cracks round the slab, a flattened ground ring. The boss
    /// takes a gold-fill shield bash (one beat, S3, H1). Neighbour cards get only a faint brass outline (his guard
    /// passive): every other card stays untouched, which is the point.
    /// </summary>
    public sealed class SelfShield : AbilityFx
    {
        public override string Kind => "selfshield";

        public override void Begin(CineShot s)
        {
            // sun haze on his card, growing through the wind-up
            var u = Tuning<SelfShieldTuning>.I;
            var c = s.Card;
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), c, Vector2.one * 10, Fx.Hdr(u.sun, 0), FxMat.Add(u.hazeMat), 9f, (it, p) =>
            {
                float grow = Ease.OutCubic(s.Win(0.15f, 0.6f));
                float flick = 1 + u.hazeFlicker * Mathf.Sin(s.t * 30f);
                it.rt.sizeDelta = u.hazeSize * (u.hazeScaleBase + u.hazeScaleGain * grow) * flick;
                it.img.color = Fx.Hdr(u.sun, u.hazeAlpha * grow * (1 - s.Win(0.88f, 0.95f)));
            }, 0, true));
        }

        /// <summary>A falling stone block (body, lighter face, carved sun) that lands on <paramref name="land"/> at <paramref name="t1"/>.</summary>
        void Slab(CineShot s, Vector2 land, Vector2 size, float t0, float t1, float fallH, bool carved)
        {
            var u = Tuning<SelfShieldTuning>.I;
            var grp = s.Own(s.S.Group(FxLayer.Impact, land + Vector2.up * fallH, 9f, null, 0, true));
            var shadow = KindsBKit.Child(grp.rt, FxShape.Glow, new Vector2(0, -size.y * 0.5f), new Vector2(size.x * u.shadowWidth, u.shadowHeight), new Color(0, 0, 0, 0), FxMat.Alpha());
            var body = KindsBKit.Child(grp.rt, FxShape.Square, Vector2.zero, size, new Color(u.sandDark.r, u.sandDark.g, u.sandDark.b, 0), FxMat.Alpha());
            var face = KindsBKit.Child(grp.rt, FxShape.Square, new Vector2(0, u.faceDrop), size * u.faceScale, new Color(u.sand.r, u.sand.g, u.sand.b, 0), FxMat.Alpha());
            UnityEngine.UI.Image sun = null, crack1 = null, crack2 = null;
            if (carved)
            {
                sun = KindsBKit.Child(grp.rt, FxShape.Star, u.sunOffset, Vector2.one * size.x * u.sunScale, Fx.Hdr(u.sun, 0), FxMat.Add(u.sunMat));
                crack1 = KindsBKit.Child(grp.rt, FxShape.Streak, u.crack1Pos, u.crack1Size, Fx.Hdr(u.sunWhite, 0), FxMat.Add(u.crackMat), u.crack1Angle);
                crack2 = KindsBKit.Child(grp.rt, FxShape.Streak, u.crack2Pos, u.crack2Size, Fx.Hdr(u.sunWhite, 0), FxMat.Add(u.crackMat), u.crack2Angle);
            }
            grp.tick = (it, p) =>
            {
                float k = Ease.InQuad(s.Win(t0, t1));                       // accelerates into the card
                float landed = s.t >= t1 ? s.t - t1 : -1;
                float squash = landed >= 0 ? 1 - u.squashAmount * (1 - Ease.OutCubic(Mathf.Clamp01(landed / 0.1f))) : 1;
                it.rt.anchoredPosition = land + Vector2.up * fallH * (1 - k);
                it.rt.localScale = new Vector3(2 - squash, squash, 1);
                float a = (s.t >= t0 ? 1 : 0) * (1 - s.Win(1.1f, 1.32f));
                body.color = new Color(u.sandDark.r, u.sandDark.g, u.sandDark.b, a);
                face.color = new Color(u.sand.r, u.sand.g, u.sand.b, a);
                shadow.color = new Color(0, 0, 0, u.shadowAlpha * a * k);
                if (carved)
                {
                    float burst = landed >= 0 ? 1 - Ease.OutCubic(Mathf.Clamp01(landed / 0.35f)) : 0;
                    float lit = u.litBase + u.litGain * burst;
                    sun.color = Fx.Hdr(Color.Lerp(u.sun, u.sunWhite, burst), a * lit);
                    crack1.color = crack2.color = Fx.Hdr(u.sunWhite, a * (landed >= 0 ? u.crackBase + u.crackGain * burst : 0));
                }
            };
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<SelfShieldTuning>.I;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.goldFill, s.Win(0.12f, 0.45f));
            if (s.At(0.2f, "grit"))
            {
                var m = Fx.Motes(u.sand, u.sun); m.count = u.gritCount; m.shape = FxShape.Square; m.inward = u.gritInward; m.orbit = u.gritOrbit; m.sizeMin = u.gritSizeMin; m.sizeMax = u.gritSizeMax; m.lifeMin = u.gritLifeMin; m.lifeMax = u.gritLifeMax; m.intensity = u.gritIntensity;
                s.Own(Fx.Emit(FxLayer.Impact, s.Card, m));
            }
            if (s.At(0.62f, "release"))
            {
                var c = s.Card;
                Fx.Glow(FxLayer.Impact, s.CardTop, u.sunWhite, u.releaseGlowSize, u.releaseGlowLife, u.releaseGlowIntensity);
                Slab(s, c + u.pillarLeft, u.pillarSize, 0.62f, 0.76f, u.pillarFall, false);
                Slab(s, c + u.pillarRight, u.pillarSize, 0.66f, 0.83f, u.pillarFall, false);
                Slab(s, c + u.slabLand, u.slabSize, 0.7f, 0.9f, u.slabFall, true);
            }
            if (s.At(0.76f, "thudL")) Thud(s, s.Card + u.thudLeft, false);
            if (s.At(0.83f, "thudR")) Thud(s, s.Card + u.thudRight, false);
        }

        void Thud(CineShot s, Vector2 at, bool big)
        {
            var u = Tuning<SelfShieldTuning>.I;
            var dust = Fx.Smoke(new Color(u.dustColour.r, u.dustColour.g, u.dustColour.b, big ? u.dustAlphaBig : u.dustAlphaSmall)); dust.count = big ? u.dustCountBig : u.dustCountSmall; dust.radius = big ? u.dustRadiusBig : u.dustRadiusSmall;
            dust.sizeMin = big ? u.dustSizeMinBig : u.dustSizeMinSmall; dust.sizeMax = big ? u.dustSizeMaxBig : u.dustSizeMaxSmall; dust.lifeMin = u.dustLifeMin; dust.lifeMax = big ? u.dustLifeMaxBig : u.dustLifeMaxSmall; dust.gravity = u.dustGravity;
            dust.angle = u.dustAngle; dust.arc = u.dustArc; dust.speedMin = big ? u.dustSpeedMinBig : u.dustSpeedMinSmall; dust.speedMax = big ? u.dustSpeedMaxBig : u.dustSpeedMaxSmall;
            Fx.Emit(FxLayer.Impact, at, dust);
            var grit = Fx.Shards(u.sandDark, u.sand).Count(big ? u.chipCountBig : u.chipCountSmall); grit.angle = u.chipAngle; grit.arc = u.chipArc; grit.sizeMin = u.chipSizeMin; grit.sizeMax = u.chipSizeMax; grit.speedMax = big ? u.chipSpeedMaxBig : u.chipSpeedMaxSmall;
            Fx.Emit(FxLayer.Impact, at, grit);
            s.S.Shake(big ? 3 : 1, Vector2.down);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            // the boss: a gold-fill shield bash, light
            var u = Tuning<SelfShieldTuning>.I;
            var at = s.Boss;
            Fx.ImpactFrame(u.goldFill, at, u.sunWhite, s.BossTargets, 1, kit: true);
            s.S.HitStop(1); s.S.PostPulse(0.6f);
            Fx.Glow(FxLayer.Impact, at, u.sun, u.bossGlowSize, u.bossGlowLife, u.bossGlowIntensity);
            Fx.Ring(FxLayer.Impact, at, u.sunWhite, u.bossRingFrom, u.bossRingTo, u.bossRingLife, u.bossRingIntensity);
            var chips = Fx.Shards(u.sandDark, u.sand).Count(u.bossChips);
            Fx.Emit(FxLayer.Impact, at, chips);

            // the star: the slab lands on his card
            var c = s.Card;
            Thud(s, c + u.thudBig, true);
            s.S.Punch(c, 0.5f);
            Fx.Ring(FxLayer.Impact, c + u.groundRingOffset, u.sun, u.groundRingFrom, u.groundRingTo, u.groundRingLife, u.groundRingIntensity, false, 0, u.groundRingFade);
            Fx.Ring(FxLayer.Impact, c, u.sunWhite, u.slamRingFrom, u.slamRingTo, u.slamRingLife, u.slamRingIntensity, true);
            Fx.Glow(FxLayer.Impact, c, u.sunWhite, u.slamGlowSize, u.slamGlowLife, u.slamGlowIntensity, 0, u.slamGlowFade);
            // gold rays through the cracks
            for (int i = 0; i < u.rayCount; i++)
            {
                float ang = 90 + (i - 4) * u.raySpacing + Fx.Rand(-u.rayJitter, u.rayJitter);
                float len = Fx.Rand(u.rayLenMin, u.rayLenMax);
                s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), c + u.rayOffset, new Vector2(len, u.rayWidth), Fx.Hdr(u.sun, 0), FxMat.Add(u.rayMat), u.rayLife, (it, p) =>
                {
                    float grow = Ease.OutCubic(Ease.Win(p, 0, 0.3f));
                    it.rt.pivot = new Vector2(0, 0.5f);
                    it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                    it.rt.sizeDelta = new Vector2(len * grow, u.rayWidth * (1 - u.rayThin * p));
                    it.img.color = Fx.Hdr(Color.Lerp(u.sunWhite, u.sun, p), 1 - Ease.InQuad(p));
                }, 0, true);
            }
            var sparks = Fx.Sparks(u.sunWhite, u.sun); sparks.count = u.sparkCount; sparks.angle = u.sparkAngle; sparks.arc = u.sparkArc; sparks.speedMax = u.sparkSpeedMax;
            Fx.Emit(FxLayer.Impact, c, sparks);
            s.fx.CardGlow(s.slot, u.cardGlow);
            // the guard passive: a faint brass outline on the neighbours, nothing more
            for (int d = -1; d <= 1; d += 2)
                if (KindsBKit.Standing(s.G, s.slot + d)) s.Own(KindsBKit.CardFrame(s.slot + d, u.brass, u.frameLife, u.frameIntensity, u.frameThick, 0.08f));
        }

        public override float ResultShotDelay => 0.15f;
    }
}
