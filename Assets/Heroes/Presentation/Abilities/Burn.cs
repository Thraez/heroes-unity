using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// burn (Pyra Flint, Kindle). Everything starts at the flint gauntlet she wears: it strikes three times in the band,
    /// throwing painted coals out of it, and at the cut (0.62) the struck coal flies from it to the boss's chest with a trail
    /// of embers, landing on the hit. There it leaves one painted mark and catches as a small fan of flame tongues (BurnSig);
    /// then flames keep licking the boss body for as long as the rules say the burn lasts, one big tongue per move left,
    /// and every burn tick flares them, puts one tongue out and pops the tick number at the boss's left.
    /// </summary>
    public sealed class Burn : AbilityFx
    {
        public override string Kind => "burn";

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;   // every beat here is wind-up or release
            var u = Tuning<BurnTuning>.I; Color Flint = u.flint, Ember = u.ember;
            // three flint strikes, each a fan of coals out of the gauntlet (down and out of the band)
            float[] strikes = { 0.2f, 0.35f, 0.5f };
            for (int i = 0; i < strikes.Length; i++)
                if (s.At(strikes[i], "strike" + i))
                {
                    var fan = Fx.Sparks(Flint, Ember); fan.count = u.fanCount + u.fanCountStep * i; fan.angle = u.fanAngle + u.fanAngleStep * i; fan.arc = u.fanArc; fan.speedMin = u.fanSpeedMin; fan.speedMax = u.fanSpeedMax; fan.gravity = u.fanGravity; fan.lifeMin = u.fanLifeMin; fan.lifeMax = u.fanLifeMax; fan.intensity = 1.2f; fan.Settle(2);
                    fan.Art("ember-coal", 1.2f, 3f);
                    s.Emit(FxLayer.CineFront, s.Prop("gauntlet"), fan);
                    s.S.Shake(1);
                }
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Ember * u.vignetteDim, s.Win(0.15f, 0.5f));
            if (s.At(0.62f, "release"))
            {
                BandShot.Throw(s, Tuning<BandShotTuning>.I.pyra, s.Launch, s.Boss + u.landOffset, BandShot.Release, BandShot.Hit);
                s.S.Shake(1, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<BurnTuning>.I;
            var at = s.Boss;
            var land = at + u.landOffset;
            // her painted plate, if she ever gets one, goes behind the catch; the code-drawn fire stands on its own
            BurnSig.Plate(s.art != null ? s.art.fx : null, land, u);
            var k = Tuning<BandShotTuning>.I; var way = BandShot.Arrive(s.Launch, land, k.pyra.bow);
            BandShot.Mark(s, k.pyra, land, way, HeroHits.Looks.pyra); KindsBKit.PushBoss(s, way, k.push, 0.4f);
            s.S.Shake(5, Vector2.up);
            s.S.HitStop(2);
            s.S.Punch(land, 1.0f);
            s.S.PostPulse(0.8f);

            // the coal catches on the chest: a small fan of flame tongues, gold sparks and motes, a little smoke
            BurnSig.Catch(land, u);
            if (!ElementFx.Live(ElementFx.Fire)) s.S.After(0.06f, () =>   // the moving burst ends in its own smoke
            {
                var smoke = Fx.Smoke(new Color(u.charColour.r, u.charColour.g, u.charColour.b, u.smokeAlpha)); smoke.count = u.smokeCount; smoke.radius = u.smokeRadius; smoke.gravity = u.smokeGravity;
                Fx.Emit(FxLayer.Impact, at + u.smokeOffset, smoke);
            }, true);
            if (!s.preview) BurnSig.NumberBacking(at, u);   // a Lab preview pops no number
            // and keeps burning: one big tongue per move left, a flare and one tongue out on every burn tick (BurnSig)
            var fx = s.fx; bool preview = s.preview;
            s.S.After(u.catchHold, () => BurnSig.Ignite(fx, s, preview));
            // the boss keeps the small count mark too (E19), handed over as the shot ends
            var view = s.fx.Boss.View;
            s.S.After(Mathf.Max(0.02f, 1.26f - s.t), () => { if (view != null) view.PinMark("burn", 4); }, true);
        }
    }
}
