using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// hex (Vey Duskling, Shade Mark). Storyboard section 5, FAST column: a charcoal stub scribbles a violet crescent in
    /// the air, shedding chalk dust; at the cut the crescent is flung, spinning, to the boss's flank; IF 1 in plum with
    /// lilac strokes, S4, H2; then the mark brands the boss. Light and cursed rather than heavy: the brand is the payoff,
    /// not the blast.
    /// Part 10 payoff (HexSig): the crescent is drawn on the band as a chalk doodle (a hand line sweeping round, the
    /// violet body filling in behind it), then that same doodle flies to the boss leaving a thin tapering violet light
    /// trail; at the hit it stamps a violet crescent brand on the boss's chest with an ink blot, small crescents knocked
    /// loose and a rune circle snapping open. The brand stays on the boss for as long as the hex lasts, with the moves
    /// left as pips on an arc under it, and pulses with a rune flash on every hit the boss takes. It sits on the Impact
    /// layer, under every number, well above the HUD lines under the boss and left of the small number column. The x1.5
    /// chip comes from DamageNumbers.BossHit while hex is on; the brand restyles it in lilac and fades the boss stage's
    /// cracked glass lines, since the brand is now the hex readout.
    /// </summary>
    public sealed class Hex : AbilityFx
    {
        public override string Kind => "hex";
        // the colours, the stub spot and the brand spot live in HexTuning
        FxItem thrown;
        Vector2 doodleAt; bool doodleSeen;

        public override void Begin(CineShot s)
        {
            if (s.charImg == null) return;
            var u = Tuning<HexTuning>.I;
            var host = s.charImg;
            doodleSeen = false;
            // the doodle follows the band art; its last spot is where the throw starts
            s.Own(HexSig.DrawDoodle(s, () =>
            {
                if (host != null) { doodleAt = s.ToPlay(host, u.stub); doodleSeen = true; }
                return doodleAt;
            }, u));
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<HexTuning>.I;
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.violet * u.vignetteMul, s.Win(0.15f, 0.5f));
            if (s.charImg != null)
                for (int i = 0; i < 3; i++)
                    if (s.At(0.22f + i * 0.09f, "dust" + i))
                    {
                        var at = s.ToPlay(s.charImg, u.stub) + new Vector2(u.dustStartX + u.dustStepX * i, u.dustStartY - u.dustStepY * i);
                        var dust = new FxBurst { count = u.dustCount, lifeMin = u.dustLifeMin, lifeMax = u.dustLifeMax, speedMin = u.dustSpeedMin, speedMax = u.dustSpeedMax, sizeMin = u.dustSizeMin, sizeMax = u.dustSizeMax, radius = u.dustRadius, gravity = u.dustGravity, shape = FxShape.Dot, additive = false, intensity = u.dustIntensity }.Cols(u.lilac, u.violet);
                        s.Own(Fx.Emit(FxLayer.CineFront, at, dust));
                    }

            if (s.At(0.62f, "release"))
            {
                // the doodle itself is flung, spinning, to the brand spot on the boss's chest
                var from = doodleSeen ? doodleAt : s.CardTop + u.fromOffset;
                var to = HexSig.Spot(s.fx, u.brandSpot);
                Fx.Glow(FxLayer.Impact, from, Fx.Hdr(u.violet, u.throwGlowAlpha), u.throwGlowSize, u.throwGlowLife, u.throwGlowIntensity);
                thrown = s.Own(HexSig.Fling(s, from, to, u));
                s.S.Shake(1, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<HexTuning>.I;
            if (thrown != null && thrown.Alive) Object.Destroy(thrown.go);
            var mark = HexSig.Spot(s.fx, u.brandSpot);
            Fx.ImpactFrame(s.shadow, mark, u.lilac, s.BossTargets, 1, kit: true);
            s.S.Shake(4, Vector2.up);
            s.S.HitStop(2);
            s.S.Punch(mark, u.punch);
            s.S.PostPulse(u.postPulse);

            HexSig.Stamp(mark, u);
            var puff = Fx.Smoke(new Color(u.soot.r, u.soot.g, u.soot.b, u.puffAlpha)); puff.count = u.puffCount; puff.radius = u.puffRadius; puff.sizeMin = u.puffSizeMin; puff.sizeMax = u.puffSizeMax;
            Fx.Emit(FxLayer.Impact, mark, puff);
            var flecks = new FxBurst { count = u.fleckCount, lifeMin = u.fleckLifeMin, lifeMax = u.fleckLifeMax, speedMin = u.fleckSpeedMin, speedMax = u.fleckSpeedMax, sizeMin = u.fleckSizeMin, sizeMax = u.fleckSizeMax, gravity = u.fleckGravity, shape = FxShape.Moth, spin = u.fleckSpin, additive = false, intensity = u.fleckIntensity }.Cols(u.lilac, u.violet);
            Fx.Emit(FxLayer.Impact, mark, flecks);

            // result: the brand. It outlives the shot and stays while the hex lasts (HexSig.Brand), so it is not owned here;
            // it takes over from BossView.PinMark("hex"), which drew a small copy of the same mark
            HexSig.Brand(s.fx, u);
            Fx.Flash(u.violet, u.flashAlpha);
        }
    }
}
