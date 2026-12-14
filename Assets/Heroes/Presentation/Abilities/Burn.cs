using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// burn (Pyra Flint, Kindle). Storyboard section 4, FAST column: a flint spark catches on her striking hand and
    /// spits sparks at the camera in three short bursts under an ember vignette; at the cut one small bright ember
    /// skips to the boss on a low arc; IF 1 in ember fill, S5, H2, a spark burst; then the ember sigil pins on the boss
    /// with four flame notches (one per burn tick to come) and flames lick up its body while embers rise. The ticks
    /// themselves arrive later as ordinary boss hits, so this only has to read as "ignited".
    /// </summary>
    public sealed class Burn : AbilityFx
    {
        public override string Kind => "burn";
        FxItem ember;

        Vector2 HandAt(CineShot s) => s.charImg != null ? s.ToPlay(s.charImg, Tuning<BurnTuning>.I.hand) : s.CardTop;

        public override void Begin(CineShot s)
        {
            if (s.charImg == null) return;
            var u = Tuning<BurnTuning>.I; Color Flint = u.flint, Ember = u.ember;
            var host = s.charImg;
            // the flint spark: a hard white point that flickers and grows in steps, one step per strike
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Star), Vector2.zero, Vector2.one * 10, Fx.Hdr(Flint, 0), FxMat.Add(4f), 9f, (it, p) =>
            {
                if (host == null) return;
                it.rt.anchoredPosition = s.ToPlay(host, u.hand);
                float steps = 0.35f * s.Win(0.18f, 0.22f) + 0.3f * s.Win(0.33f, 0.37f) + 0.35f * s.Win(0.48f, 0.52f);
                float flick = 0.75f + 0.25f * Mathf.PerlinNoise(s.t * 30f, 0.3f);
                float fade = 1 - s.Win(0.6f, 0.66f);
                it.rt.sizeDelta = Vector2.one * (u.sparkBase + u.sparkGain * steps) * flick;
                it.rt.localRotation = Quaternion.Euler(0, 0, s.t * u.sparkSpin);
                it.img.color = Fx.Hdr(Color.Lerp(Ember, Flint, steps), Mathf.Min(1, steps * 2) * fade);
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 10, Fx.Hdr(Ember, 0), FxMat.Add(2.2f), 9f, (it, p) =>
            {
                if (host == null) return;
                it.rt.anchoredPosition = s.ToPlay(host, u.hand);
                float k = s.Win(0.15f, 0.55f) * (1 - s.Win(0.6f, 0.66f));
                it.rt.sizeDelta = Vector2.one * (u.glowBase + u.glowGain * k);
                it.img.color = Fx.Hdr(Ember, u.glowAlpha * k);
            }, 0, true));
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;   // every beat here is wind-up or release
            var u = Tuning<BurnTuning>.I; Color Flint = u.flint, Ember = u.ember;
            // three flint strikes, each a fan of sparks toward the camera (down and out of the band)
            float[] strikes = { 0.2f, 0.35f, 0.5f };
            for (int i = 0; i < strikes.Length; i++)
                if (s.At(strikes[i], "strike" + i))
                {
                    var at = HandAt(s);
                    var fan = Fx.Sparks(Flint, Ember); fan.count = u.fanCount + u.fanCountStep * i; fan.angle = u.fanAngle + u.fanAngleStep * i; fan.arc = u.fanArc; fan.speedMin = u.fanSpeedMin; fan.speedMax = u.fanSpeedMax; fan.gravity = u.fanGravity; fan.lifeMin = u.fanLifeMin; fan.lifeMax = u.fanLifeMax;
                    s.Own(Fx.Emit(FxLayer.CineFront, at, fan));
                    s.Own(Fx.Glow(FxLayer.CineFront, at, Flint, u.strikeGlow + u.strikeGlowStep * i, 0.12f, 3.5f));
                    s.S.Shake(1);
                }
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Ember * u.vignetteDim, s.Win(0.15f, 0.5f));

            if (s.At(0.62f, "release"))
            {
                // the ember skips off the card on a low arc: small, bright, flickering
                var from = s.CardTop + u.fromOffset;
                Fx.Glow(FxLayer.Impact, from, Flint, u.fromGlowSize, 0.18f, 3.5f);
                var flick = Fx.Sparks(Flint, Ember); flick.count = u.skipSparkCount; flick.angle = u.skipSparkAngle; flick.arc = u.skipSparkArc; flick.speedMax = u.skipSparkSpeedMax; flick.gravity = u.skipSparkGravity; flick.lifeMax = u.skipSparkLifeMax;
                Fx.Emit(FxLayer.Impact, from, flick);
                ember = s.Own(Fx.Bolt(FxLayer.Impact, from, s.Boss + u.landOffset, Flint, 0.27f, u.boltWidth, u.boltArc, null, FxShape.Star, 4f, 9, 0, true, true));
                s.S.Shake(1, Vector2.up);
            }
            // a crackle of embers off the flying spark
            if (ember != null && ember.Alive && ember.rt.childCount > 0 && Time.frameCount % 3 == 0)
            {
                var head = ember.rt.GetChild(0) as RectTransform;
                if (head != null)
                {
                    var at = (Vector2)s.S.Layer(FxLayer.Impact).InverseTransformPoint(head.position);
                    var bit = Fx.Embers(Ember, Flint); bit.count = u.crackleCount; bit.radius = u.crackleRadius; bit.lifeMin = u.crackleLifeMin; bit.lifeMax = u.crackleLifeMax; bit.gravity = u.crackleGravity;
                    s.Own(Fx.Emit(FxLayer.Impact, at, bit));
                }
            }
        }

        // held marks fade over the last frames of the shot instead of popping off when it is cut at t 1.35
        static FxItem Held(CineShot s, FxItem it)
        {
            if (it == null) return null;
            var inner = it.tick;
            it.tick = (x, p) => { inner?.Invoke(x, p); float k = 1 - s.Win(1.26f, 1.34f); if (k < 1) { var c = x.img.color; c.a *= k; x.img.color = c; } };
            return it;
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<BurnTuning>.I; Color Flint = u.flint, Ember = u.ember;
            if (ember != null && ember.Alive) Object.Destroy(ember.go);
            var at = s.Boss;
            Fx.ImpactFrame(s.shadow, at, Ember, s.BossTargets, 1, kit: true);
            s.S.Shake(5, Vector2.up);
            s.S.HitStop(2);
            s.S.Punch(at, 1.0f);
            s.S.PostPulse(0.8f);

            Fx.Glow(FxLayer.Impact, at, Flint, u.impactGlowSize, 0.28f, 4f, 0, 0.08f);
            Fx.Ring(FxLayer.Impact, at, Ember, u.impactRingFrom, u.impactRingTo, 0.32f, 3f);
            var burst = Fx.Sparks(Flint, Ember); burst.count = u.burstCount; burst.speedMax = u.burstSpeedMax;
            Fx.Emit(FxLayer.Impact, at, burst);

            // result: the ember sigil pins on the boss with four flame notches, and the body catches
            var pin = at + u.pinOffset;
            s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), pin, Vector2.one * u.sigilGlowStart, Fx.Hdr(Ember, 0), FxMat.Add(2.4f), 9f, (it, p) =>
            {
                float k = Ease.OutBack(Ease.Win(s.SinceImpact, 0.04f, 0.16f), 2f);
                float flick = 0.85f + 0.15f * Mathf.PerlinNoise(s.t * 14f, 1.7f);
                it.rt.sizeDelta = Vector2.one * u.sigilGlowSize * k * flick;
                it.img.color = Fx.Hdr(Ember, u.sigilGlowAlpha * Mathf.Clamp01(k));
            }, 0, true)));
            s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Star), pin, Vector2.one * 10, Fx.Hdr(Flint, 0), FxMat.Add(3.5f), 9f, (it, p) =>
            {
                float k = Ease.OutBack(Ease.Win(s.SinceImpact, 0.04f, 0.16f), 2f);
                it.rt.sizeDelta = Vector2.one * u.sigilStarSize * k;
                it.rt.localRotation = Quaternion.Euler(0, 0, u.sigilStarAngle + s.t * u.sigilStarSpin);
                it.img.color = Fx.Hdr(Flint, Mathf.Clamp01(k));
            }, 0, true)));
            s.Own(Fx.Ring(FxLayer.Impact, pin, Ember, u.sigilRingFrom, u.sigilRingTo, 0.25f, 3f, true, 0.06f));
            for (int i = 0; i < 4; i++)
            {
                int n = i;
                float ang = u.notchAngle + u.notchAngleStep * i;
                var off = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * u.notchRadius;
                s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Leaf), pin + off, u.notchStart, Fx.Hdr(Ember, 0), FxMat.Add(3f), 9f, (it, p) =>
                {
                    float k = Ease.OutBack(Ease.Win(s.SinceImpact, 0.08f + 0.04f * n, 0.18f + 0.04f * n), 2.5f);
                    float flick = 0.8f + 0.2f * Mathf.PerlinNoise(s.t * 18f, n * 3.1f);
                    it.rt.sizeDelta = new Vector2(u.notchSize.x, u.notchSize.y * flick) * k;
                    it.img.color = Fx.Hdr(Color.Lerp(Ember, Flint, u.tongueMix), Mathf.Clamp01(k));
                }, 0, true)));
            }
            // flames lick up the body: a short continuous stream of rising tongues and embers
            s.S.After(0.06f, () =>
            {
                var tongues = new FxBurst { rate = u.tongueRate, duration = u.tongueDuration, lifeMin = u.tongueLifeMin, lifeMax = u.tongueLifeMax, speedMin = u.tongueSpeedMin, speedMax = u.tongueSpeedMax, angle = u.tongueAngle, arc = u.tongueArc, radius = u.tongueRadius, sizeMin = u.tongueSizeMin, sizeMax = u.tongueSizeMax, shape = FxShape.Leaf, gravity = u.tongueGravity, intensity = u.tongueIntensity }.Cols(Flint, Ember);
                Fx.Emit(FxLayer.Impact, at + u.tongueOffset, tongues);
                var rise = Fx.Embers(Ember, Flint); rise.count = u.riseCount; rise.radius = u.riseRadius; rise.gravity = u.riseGravity;
                Fx.Emit(FxLayer.Impact, at, rise);
                var smoke = Fx.Smoke(new Color(u.charColour.r, u.charColour.g, u.charColour.b, u.smokeAlpha)); smoke.count = u.smokeCount; smoke.radius = u.smokeRadius; smoke.gravity = u.smokeGravity;
                Fx.Emit(FxLayer.Impact, at + u.smokeOffset, smoke);
            }, true);
            Fx.Flash(Ember, 0.25f);
            // the held mark fades at t 1.26 to 1.34; the boss keeps a small one with the moves left (E19)
            var view = s.fx.Boss.View;
            s.S.After(Mathf.Max(0.02f, 1.26f - s.t), () => { if (view != null) view.PinMark("burn", 4); }, true);
        }
    }
}
