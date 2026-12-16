using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// hex (Vey Duskling, Shade Mark). Storyboard section 5, FAST column: the painted moon sigil opens on
    /// the lamp in his hand; at the cut it is flung, spinning, to the boss's flank, where it leaves one painted hook cut
    /// (S4, H2); then the mark brands the boss. Light and cursed rather than heavy: the brand is the payoff,
    /// not the blast.
    /// Part 10 payoff (HexSig): the sigil flies to the boss leaving a thin tapering violet light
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
        FxItem thrown, drawn;
        Vector2 doodleAt;

        public override void Begin(CineShot s)
        {
            if (s.charImg == null) return;
            var u = Tuning<HexTuning>.I;
            var host = s.charImg;
            // the mark opens on the lamp in his hand and follows it
            s.Own(HexSig.DrawDoodle(s, () =>
            {
                if (host != null) doodleAt = s.Prop("lamp");
                return doodleAt;
            }, u));
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<HexTuning>.I;
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.violet * u.vignetteMul, s.Win(0.15f, 0.5f));
            if (s.At(0.62f, "release"))
            {
                // the doodle itself is flung, spinning, to the brand spot on the boss's chest
                var from = s.Launch;
                var to = HexSig.Spot(s.fx, u.brandSpot);
                if (s.Calm) KindsBKit.PathLine(s, from, to, u.violet, 0.62f, 0.9f, Tuning<BandShotTuning>.I.calmLine);
                else
                {
                    thrown = s.Own(HexSig.Fling(s, from, to, u));
                    s.Emit(FxLayer.Impact, from, BandShot.Wake(s, 12, 1.2f, true));
                    // shadow is drawn into the brand spot while the mark flies, and bursts as it lands
                    if (HeroHits.Has(HeroHits.Looks.vey)) drawn = HeroHits.DrawnIn(s, HeroHits.Looks.vey[0], () => HexSig.Spot(s.fx, u.brandSpot), 0.62f, 0.9f);
                }
                s.S.Shake(1, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<HexTuning>.I;
            if (thrown != null && thrown.Alive) Object.Destroy(thrown.go);
            var mark = HexSig.Spot(s.fx, u.brandSpot);
            if (drawn == null || !drawn.Alive) BandShot.Mark(s, Tuning<BandShotTuning>.I.vey, mark, BandShot.Arrive(s.Launch, mark, 60), HeroHits.Looks.vey);
            s.S.Shake(4, Vector2.up);
            s.S.HitStop(2);
            s.S.Punch(mark, u.punch);
            s.S.PostPulse(u.postPulse);

            HexSig.Stamp(mark, u);
            var puff = Fx.Smoke(new Color(u.soot.r, u.soot.g, u.soot.b, u.puffAlpha)); puff.count = u.puffCount; puff.radius = u.puffRadius; puff.sizeMin = u.puffSizeMin; puff.sizeMax = u.puffSizeMax;
            if (!ElementFx.Live(ElementFx.Shadow)) Fx.Emit(FxLayer.Impact, mark, puff);   // the wisps of the hit are the smoke
            var flecks = new FxBurst { count = u.fleckCount, lifeMin = u.fleckLifeMin, lifeMax = u.fleckLifeMax, speedMin = u.fleckSpeedMin, speedMax = u.fleckSpeedMax, sizeMin = u.fleckSizeMin, sizeMax = u.fleckSizeMax, gravity = u.fleckGravity, shape = FxShape.Moth, spin = u.fleckSpin, additive = false, intensity = u.fleckIntensity }.Cols(u.lilac, u.violet);
            Fx.Emit(FxLayer.Impact, mark, s.Ruled(flecks.Art("dusk-shard", 1f, 1.4f)));

            // result: the brand. It outlives the shot and stays while the hex lasts (HexSig.Brand), so it is not owned here;
            // it takes over from BossView.PinMark("hex"), which drew a small copy of the same mark
            HexSig.Brand(s.fx, u);
            Fx.Flash(u.violet, u.flashAlpha);
        }
    }
}
