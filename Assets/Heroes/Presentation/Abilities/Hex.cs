using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// hex (Vey Duskling, Shade Mark). Storyboard section 5, FAST column: a charcoal stub scribbles a violet crescent in
    /// the air, shedding chalk dust; at the cut the crescent is flung, spinning, to the boss's flank; IF 1 in plum with
    /// lilac strokes, S4, H2; then the mark brands the boss: the crescent inside a slowly turning rune ring, pulsing, with
    /// an "x1.5" chip. Light and cursed rather than heavy: the brand is the payoff, not the blast.
    /// </summary>
    public sealed class Hex : AbilityFx
    {
        public override string Kind => "hex";
        // the colours, the stub spot and the flank spot live in HexTuning
        FxItem thrown;

        public override void Begin(CineShot s)
        {
            if (s.charImg == null) return;
            var u = Tuning<HexTuning>.I;
            var host = s.charImg;
            // the scribbled crescent: draws on left to right with a jitter, like a stub dragged through the air
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Slash), Vector2.zero, Vector2.one * 10, Fx.Hdr(u.violet, 0), FxMat.Add(u.scribbleIntensity), 9f, (it, p) =>
            {
                if (host == null) return;
                float k = Ease.OutCubic(s.Win(0.18f, 0.48f));
                float fade = 1 - s.Win(0.6f, 0.64f);
                var jit = (Time.frameCount & 1) == 0 ? new Vector2(Fx.Rand(-u.scribbleJitter, u.scribbleJitter), Fx.Rand(-u.scribbleJitter, u.scribbleJitter)) : Vector2.zero;
                it.rt.anchoredPosition = s.ToPlay(host, u.stub) + jit;
                it.rt.localRotation = Quaternion.Euler(0, 0, u.scribbleTilt);
                it.rt.sizeDelta = new Vector2(u.scribbleLength * k, u.scribbleHeight);
                it.img.color = Fx.Hdr(Color.Lerp(u.lilac, u.violet, k), Mathf.Min(1, k * u.scribbleAlphaRamp) * fade);
            }, 0, true));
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
                        var dust = new FxBurst { count = u.dustCount, lifeMin = u.dustLifeMin, lifeMax = u.dustLifeMax, speedMin = u.dustSpeedMin, speedMax = u.dustSpeedMax, sizeMin = u.dustSizeMin, sizeMax = u.dustSizeMax, radius = u.dustRadius, gravity = u.dustGravity, shape = FxShape.Dot, intensity = u.dustIntensity }.Cols(u.lilac, u.violet);
                        s.Own(Fx.Emit(FxLayer.CineFront, at, dust));
                    }

            if (s.At(0.62f, "release"))
            {
                // the flung crescent: spins end over end on a shallow arc to the flank
                var from = s.CardTop + u.fromOffset;
                var to = s.Boss + u.flank;
                Fx.Glow(FxLayer.Impact, from, u.lilac, u.throwGlowSize, u.throwGlowLife, u.throwGlowIntensity);
                thrown = s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), from, u.thrownSize, Fx.Hdr(u.violet, 1), FxMat.Add(u.thrownIntensity), 9f, (it, p) =>
                {
                    float tt = Ease.InQuad(s.Win(0.62f, 0.9f)) * 0.6f + s.Win(0.62f, 0.9f) * 0.4f;
                    var pos = Vector2.Lerp(from, to, tt); pos.x += u.arc * 4 * tt * (1 - tt);
                    it.rt.anchoredPosition = pos;
                    it.rt.localRotation = Quaternion.Euler(0, 0, -s.t * u.spin);
                    it.img.color = Fx.Hdr(Color.Lerp(u.violet, u.lilac, u.thrownMix), 1);
                }, 0, true));
                s.Own(Fx.Bolt(FxLayer.Impact, from, to, u.violet, u.boltLife, u.boltWidth, 0, null, FxShape.Glow, u.boltIntensity, u.boltHead, 0, true, true));
                s.S.Shake(1, Vector2.up);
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
            var u = Tuning<HexTuning>.I;
            if (thrown != null && thrown.Alive) Object.Destroy(thrown.go);
            var at = s.Boss;
            var mark = at + u.flank;
            Fx.ImpactFrame(s.shadow, mark, u.lilac, s.BossTargets, 1, kit: true);
            s.S.Shake(4, Vector2.up);
            s.S.HitStop(2);
            s.S.Punch(mark, u.punch);
            s.S.PostPulse(0.6f);

            Fx.Glow(FxLayer.Impact, mark, u.lilac, u.glowSize, u.glowLife, u.glowIntensity, 0, 0.08f);
            Fx.Ring(FxLayer.Impact, mark, u.violet, u.ringFrom, u.ringTo, u.ringLife, u.ringWidth);
            var puff = Fx.Smoke(new Color(u.soot.r, u.soot.g, u.soot.b, u.puffAlpha)); puff.count = u.puffCount; puff.radius = u.puffRadius; puff.sizeMin = u.puffSizeMin; puff.sizeMax = u.puffSizeMax;
            Fx.Emit(FxLayer.Impact, mark, puff);
            var flecks = new FxBurst { count = u.fleckCount, lifeMin = u.fleckLifeMin, lifeMax = u.fleckLifeMax, speedMin = u.fleckSpeedMin, speedMax = u.fleckSpeedMax, sizeMin = u.fleckSizeMin, sizeMax = u.fleckSizeMax, gravity = u.fleckGravity, shape = FxShape.Moth, spin = u.fleckSpin, intensity = u.fleckIntensity }.Cols(u.lilac, u.violet);
            Fx.Emit(FxLayer.Impact, mark, flecks);

            // result: the brand. A rune ring turns around the crescent and both pulse; it holds to the end of the shot
            s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), mark, Vector2.one * 10, Fx.Hdr(u.soot, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float k = Ease.OutCubic(Ease.Win(s.SinceImpact, 0.02f, 0.12f));
                it.rt.sizeDelta = Vector2.one * u.discSize * k;
                it.img.color = new Color(u.soot.r, u.soot.g, u.soot.b, u.discAlpha * k);
            }, 0, true)));
            s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.RingThin), mark, Vector2.one * 10, Fx.Hdr(u.violet, 0), FxMat.Add(u.ringIntensity), 9f, (it, p) =>
            {
                float since = s.SinceImpact;
                float k = Ease.OutBack(Ease.Win(since, 0.04f, 0.16f), 1.8f);
                float pulse = 1 + u.ringPulse * Mathf.Sin(since * u.ringPulseSpeed);
                it.rt.sizeDelta = Vector2.one * u.ringSize * k * pulse;
                it.img.color = Fx.Hdr(u.violet, Mathf.Clamp01(k));
            }, 0, true)));
            // runes: six small marks around the ring, turning slowly
            for (int i = 0; i < u.runeCount; i++)
            {
                int n = i;
                s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(i % 2 == 0 ? FxShape.Star : FxShape.Shard), mark, Vector2.one * 10, Fx.Hdr(u.lilac, 0), FxMat.Add(u.runeIntensity), 9f, (it, p) =>
                {
                    float since = s.SinceImpact;
                    float k = Ease.OutBack(Ease.Win(since, 0.08f + 0.02f * n, 0.18f + 0.02f * n), 2f);
                    float ang = n * u.runeStep + since * u.runeTurn;
                    it.rt.anchoredPosition = mark + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * u.runeRadius;
                    it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                    it.rt.sizeDelta = Vector2.one * u.runeSize * k;
                    it.img.color = Fx.Hdr(u.lilac, Mathf.Clamp01(k));
                }, 0, true)));
            }
            s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), mark, Vector2.one * 10, Fx.Hdr(u.violet, 0), FxMat.Add(u.brandIntensity), 9f, (it, p) =>
            {
                float since = s.SinceImpact;
                float k = Ease.OutBack(Ease.Win(since, 0f, 0.1f), 2.2f);
                float pulse = u.brandPulseBase + u.brandPulse * Mathf.Sin(since * u.ringPulseSpeed);
                it.rt.localRotation = Quaternion.Euler(0, 0, u.brandTilt);
                it.rt.sizeDelta = u.brandSize * k;
                it.img.color = Fx.Hdr(Color.Lerp(u.violet, u.lilac, u.brandMix), Mathf.Clamp01(k) * pulse);
            }, 0, true)));
            // the x1.5 chip comes from DamageNumbers.BossHit while hex is on, so no second one here
            Fx.Flash(u.violet, u.flashAlpha);
            // the held mark fades at t 1.26 to 1.34; the boss keeps a small one with the moves left (E19)
            var view = s.fx.Boss.View;
            s.S.After(Mathf.Max(0.02f, 1.26f - s.t), () => { if (view != null) view.PinMark("hex", u.markPin); }, true);
        }
    }
}
