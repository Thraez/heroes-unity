using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// nuke (Vessa Coalheart, Kiln Burst). Storyboard section 4, FAST column: the kiln lantern on her shoulder flares
    /// white-hot while heat motes spiral in under an ember vignette; at the cut one slow white-orange bolt with a long
    /// trail and a muzzle flare crosses to the boss; impact frame in oxblood with the boss as a white silhouette, S6 shake,
    /// H3 hit-stop, a ground shock ring, rays, 36 sparks, then smoke rolling up off the boss. One bolt, one number.
    /// This is the quality bar the other kinds follow.
    /// </summary>
    public sealed class Nuke : AbilityFx
    {
        public override string Kind => "nuke";
        // colours (heat #ff5a1a, oxblood #5a1a14) and the lantern spot on her shoulder live in NukeTuning
        FxItem bolt, core;

        public override void Begin(CineShot s)
        {
            var u = Tuning<NukeTuning>.I;
            // the kiln core: grows and throbs on the lantern, follows the band art
            if (s.charImg != null)
            {
                var host = s.charImg;
                core = s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 10, Fx.Hdr(u.whiteHot, 0), FxMat.Add(u.coreIntensity), 9f, (it, p) =>
                {
                    if (host == null) return;
                    it.rt.anchoredPosition = s.ToPlay(host, u.lantern);
                    float grow = Ease.OutCubic(s.Win(0.12f, 0.58f));
                    float throb = 1 + u.throbDepth * Mathf.Sin(s.t * u.throbSpeed) * grow;
                    float fade = 1 - s.Win(0.6f, 0.68f);
                    it.rt.sizeDelta = Vector2.one * (u.coreSizeMin + u.coreSizeGain * grow) * throb;
                    it.img.color = Fx.Hdr(Color.Lerp(u.heat, u.whiteHot, grow), fade * Mathf.Min(1, grow * u.coreAlphaRamp));
                }, 0, true));
            }
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<NukeTuning>.I;
            if (s.charImg != null && s.At(0.18f, "motes"))
            {
                var at = s.ToPlay(s.charImg, u.lantern);
                var m = Fx.Motes(u.heat, u.whiteHot); m.count = u.moteCount; m.inward = u.moteInward; m.orbit = u.moteOrbit; m.lifeMin = u.moteLifeMin; m.lifeMax = u.moteLifeMax; m.sizeMin = u.moteSizeMin; m.sizeMax = u.moteSizeMax;
                s.Own(Fx.Emit(FxLayer.CineFront, at, m));
            }
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.heat * u.vignetteMul, s.Win(0.15f, 0.5f));

            if (s.At(0.62f, "release"))
            {
                // muzzle flare off the casting card, then one slow bolt to the boss
                var from = s.CardTop + u.muzzleOffset;
                Fx.Glow(FxLayer.Impact, from, u.whiteHot, u.muzzleGlowSize, u.muzzleGlowLife, u.muzzleGlowIntensity);
                Fx.Ring(FxLayer.Impact, from, u.heat, u.muzzleRingFrom, u.muzzleRingTo, u.muzzleRingLife, u.muzzleRingWidth);
                var spray = Fx.Sparks(u.heat, u.whiteHot); spray.count = u.sprayCount; spray.angle = u.sprayAngle; spray.arc = u.sprayArc; spray.gravity = u.sprayGravity;
                Fx.Emit(FxLayer.Impact, from, spray);
                bolt = s.Own(Fx.Bolt(FxLayer.Impact, from, s.Boss, u.whiteHot, u.boltLife, u.boltWidth, u.boltTrail, null, FxShape.Glow, u.boltIntensity, u.boltHead, 0, true, true));
                s.S.Shake(2, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<NukeTuning>.I;
            if (bolt != null && bolt.Alive) Object.Destroy(bolt.go);
            var at = s.Boss;
            Fx.ImpactFrame(u.oxblood, at, u.whiteHot, s.BossTargets, 2, kit: true);
            s.S.Shake(6, Vector2.up);
            s.S.HitStop(3);
            s.S.Punch(at, u.punch);
            s.S.PostPulse(1f);

            Fx.Glow(FxLayer.Impact, at, u.whiteHot, u.whiteGlowSize, u.whiteGlowLife, u.whiteGlowIntensity, 0, 0.08f);
            Fx.Glow(FxLayer.Impact, at, u.heat, u.heatGlowSize, u.heatGlowLife, u.heatGlowIntensity, 0, 0.1f);
            // ground shock ring (flattened) plus two round rings 60 ms apart
            Fx.Ring(FxLayer.Impact, at + u.groundOffset, u.heat, u.groundFrom, u.groundTo, u.groundLife, u.groundWidth, false, 0, u.groundFlat);
            Fx.Ring(FxLayer.Impact, at, u.whiteHot, u.whiteRingFrom, u.whiteRingTo, u.whiteRingLife, u.whiteRingWidth);
            Fx.Ring(FxLayer.Impact, at, u.heat, u.heatRingFrom, u.heatRingTo, u.heatRingLife, u.heatRingWidth, true, 0.06f);

            var sparks = Fx.Sparks(u.whiteHot, u.heat); sparks.count = u.sparkCount; sparks.speedMax = u.sparkSpeedMax;
            Fx.Emit(FxLayer.Impact, at, sparks);
            var embers = Fx.Embers(u.heat, u.whiteHot); embers.count = u.emberCount; embers.radius = u.emberRadius; embers.speedMax = u.emberSpeedMax;
            Fx.Emit(FxLayer.Impact, at, embers);
            var chips = Fx.Shards(u.chipColour, u.heat).Count(u.chipCount);
            Fx.Emit(FxLayer.Impact, at, chips);
            // result: smoke rolls up off the boss
            s.S.After(0.1f, () =>
            {
                var smoke = Fx.Smoke(u.smokeColour); smoke.count = u.smokeCount; smoke.radius = u.smokeRadius; smoke.gravity = u.smokeGravity;
                Fx.Emit(FxLayer.Impact, at + u.smokeOffset, smoke);
                Fx.Emit(FxLayer.Impact, at, Fx.Embers(u.heat, u.whiteHot).Count(u.smokeEmberCount));
            });
            Fx.Flash(u.heat, u.flashAlpha);
        }
    }
}
