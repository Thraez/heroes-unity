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
    /// Part 9 payoff (NukeSig): a heat sleeve and a fat ember trail behind the bolt, Vessa's painted fireburst plate
    /// slammed over the boss when she has one, a white-hot fireball with flame tongues thrown on along the bolt's line, a
    /// coal-orange shockwave, burning shards and embers that fall and cool, and the boss lit orange for a moment.
    /// </summary>
    public sealed class Nuke : AbilityFx
    {
        public override string Kind => "nuke";
        // colours (heat #ff5a1a, oxblood #5a1a14) and the lantern spot on her shoulder live in NukeTuning
        FxItem bolt, under, sleeve, core;
        Vector2 boltFrom; bool released;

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
                Fx.Ring(FxLayer.Impact, from, u.muzzleRingColour, u.muzzleRingFrom, u.muzzleRingTo, u.muzzleRingLife, u.muzzleRingWidth);
                var spray = Fx.Sparks(u.heat, u.whiteHot); spray.count = u.sprayCount; spray.angle = u.sprayAngle; spray.arc = u.sprayArc; spray.gravity = u.sprayGravity;
                Fx.Emit(FxLayer.Impact, from, spray);
                // a wide heat bolt under the white-hot one, and the sleeve with its ember trail under both
                sleeve = s.Own(NukeSig.EmberTrail(from, s.Boss, u.boltTrail, u));
                under = s.Own(Fx.Bolt(FxLayer.Impact, from, s.Boss, u.boltUnderColour, u.boltLife, u.boltUnderSize, u.boltTrail, null, FxShape.Glow, u.boltUnderIntensity, u.boltUnderTrail, 0, true, true));
                bolt = s.Own(Fx.Bolt(FxLayer.Impact, from, s.Boss, u.fireCoreColour, u.boltLife, u.boltWidth, u.boltTrail, null, FxShape.Glow, u.boltIntensity, u.boltHead, 0, true, true));
                boltFrom = from; released = true;
                s.S.Shake(2, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<NukeTuning>.I;
            foreach (var b in new[] { bolt, under, sleeve }) if (b != null && b.Alive) Object.Destroy(b.go);
            var at = s.Boss;
            var boltDir = at - (released ? boltFrom : s.CardTop + u.muzzleOffset);
            if (boltDir.sqrMagnitude < 1) boltDir = Vector2.up;
            // the boss lit orange comes on once the impact frame and the slam are past, over the plate so it shows
            var targets = s.BossTargets;
            s.S.After(u.litDelay, () => NukeSig.BossLit(targets, u));
            // Vessa's painted fireburst, turned along the bolt; heroes with no plate get the code-drawn burst alone
            NukeSig.PlateSlam(s.art != null ? s.art.fx : null, at, boltDir, u);
            Fx.ImpactFrame(u.oxblood, at, u.whiteHot, s.BossTargets, 2, kit: true);
            s.S.Shake(6, Vector2.up);
            s.S.HitStop(3);
            s.S.Punch(at, u.punch);
            s.S.PostPulse(1f);

            Fx.Glow(FxLayer.Impact, at, u.fireCoreColour, u.whiteGlowSize, u.whiteGlowLife, u.whiteGlowIntensity, 0, 0.08f);
            Fx.Glow(FxLayer.Impact, at, Fx.Hdr(u.heat, u.heatGlowAlpha), u.heatGlowSize, u.heatGlowLife, u.heatGlowIntensity, 0, 0.1f);
            NukeSig.Fireball(at, u);
            NukeSig.FlameTongues(at, boltDir, u);
            NukeSig.Shockwave(at, u);
            // ground shock ring (flattened) plus two round rings 60 ms apart, all kept inside the boss panel
            Fx.Ring(FxLayer.Impact, at + u.groundOffset, u.heat, u.groundFrom, u.groundTo, u.groundLife, u.groundWidth, false, 0, u.groundFlat);
            Fx.Ring(FxLayer.Impact, at, u.fireCoreColour, u.whiteRingFrom, u.whiteRingTo, u.whiteRingLife, u.whiteRingWidth);
            Fx.Ring(FxLayer.Impact, at, u.shockColour, u.heatRingFrom, u.heatRingTo, u.heatRingLife, u.heatRingWidth, true, 0.06f);

            var sparks = Fx.Sparks(u.whiteHot, u.heat); sparks.count = u.sparkCount; sparks.speedMax = u.sparkSpeedMax;
            Fx.Emit(FxLayer.Impact, at, sparks);
            var embers = Fx.Embers(u.heat, u.whiteHot); embers.count = u.emberCount; embers.radius = u.emberRadius; embers.speedMax = u.emberSpeedMax;
            Fx.Emit(FxLayer.Impact, at, embers);
            if (u.chipCount > 0) Fx.Emit(FxLayer.Impact, at, Fx.Shards(u.chipColour, u.heat).Count(u.chipCount));
            NukeSig.Shards(at, u);
            NukeSig.FallingEmbers(at, u);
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
