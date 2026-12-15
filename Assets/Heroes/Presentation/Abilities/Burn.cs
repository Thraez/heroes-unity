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
    /// Part 10 payoff (BurnSig): from 0.47 her flint gauntlet rises out of her card, and at the release (0.62) it strikes
    /// a cone of sparks at the boss; the struck coal flies to the boss's chest with a trail of sparks; at the hit it
    /// catches there as a small fan of flame tongues; then flames keep licking the boss body for as long as the rules say
    /// the burn lasts, one big tongue per move left, and every burn tick flares them, puts one tongue out and pops the
    /// tick number at the boss's left.
    /// </summary>
    public sealed class Burn : AbilityFx
    {
        public override string Kind => "burn";
        FxItem ember, gauntlet;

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
                    var fan = Fx.Sparks(Flint, Ember); fan.count = u.fanCount + u.fanCountStep * i; fan.angle = u.fanAngle + u.fanAngleStep * i; fan.arc = u.fanArc; fan.speedMin = u.fanSpeedMin; fan.speedMax = u.fanSpeedMax; fan.gravity = u.fanGravity; fan.lifeMin = u.fanLifeMin; fan.lifeMax = u.fanLifeMax; fan.intensity = u.fanBright;
                    s.Own(Fx.Emit(FxLayer.CineFront, at, fan));
                    s.Own(Fx.Glow(FxLayer.CineFront, at, Flint, u.strikeGlow + u.strikeGlowStep * i, 0.12f, u.strikeGlowBright));
                    s.S.Shake(1);
                }
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Ember * u.vignetteDim, s.Win(0.15f, 0.5f));

            // the gauntlet rises out of her card over 0.15 s, so it is up and hovering by the release
            if (u.gauntlet && s.At(0.47f, "gauntlet")) gauntlet = s.Own(BurnSig.Gauntlet(s.CardTop, u));
            if (s.At(0.62f, "release"))
            {
                // the gauntlet strikes (sparks in a cone at the boss), and the coal it struck flies to the boss's chest,
                // landing on the hit at 0.89 on either clock
                var to = s.Boss + u.landOffset;
                var from = u.gauntlet ? BurnSig.Knuckles(gauntlet, s.CardTop, u) : s.Card;
                if (!u.gauntlet) BurnSig.ChestFlash(s.Card, u);
                // no gauntlet: Knuckles falls back to cardTop + fistTo + knuckles, so hand it the point that lands that on her chest
                BurnSig.Strike(gauntlet, u.gauntlet ? s.CardTop : s.Card - u.fistTo - u.knuckles, to, u);
                ember = s.Own(BurnSig.ThrowEmber(from, to, u.emberArc, s.Real(0.62f, 0.89f), u));
                s.S.Shake(1, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<BurnTuning>.I;
            if (ember != null && ember.Alive) Object.Destroy(ember.go);
            var at = s.Boss;
            var land = at + u.landOffset;
            // her painted plate, if she ever gets one, goes behind the catch; the code-drawn fire stands on its own
            BurnSig.Plate(s.art != null ? s.art.fx : null, land, u);
            Fx.ImpactFrame(s.shadow, land, u.ember, s.BossTargets, 1, kit: true);
            s.S.Shake(5, Vector2.up);
            s.S.HitStop(2);
            s.S.Punch(land, 1.0f);
            s.S.PostPulse(0.8f);

            // the coal catches on the chest: a small fan of flame tongues, gold sparks and motes, a little smoke
            BurnSig.Catch(land, u);
            s.S.After(0.06f, () =>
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
