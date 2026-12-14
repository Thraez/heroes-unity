using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// stun (Dawn Kestrel, Glare). Storyboard section 5, FAST column: a brass mirror catches the sun and a four-point
    /// flare builds behind her with turning lens rays under a white-gold vignette; at the cut a hard beam of light
    /// snaps from the card to the boss's eyes and holds; impact is a blinding white-gold flash, IF in gold with the boss
    /// as a white silhouette, S4, H2, and the boss reels back. Result: a ring of sun pips circles over its head (dazed)
    /// and a "+N MOVES" chip tells the player its attack was pushed back.
    /// </summary>
    public sealed class Stun : AbilityFx
    {
        public override string Kind => "stun";
        FxItem beam, beamCore;

        public override void Begin(CineShot s)
        {
            if (s.charImg == null) return;
            var u = Tuning<StunTuning>.I;
            var host = s.charImg;
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 10, Fx.Hdr(u.gold, 0), FxMat.Add(u.flareIntensity), 9f, (it, p) =>
            {
                if (host == null) return;
                float k = Ease.InQuad(s.Win(0.1f, 0.58f)) * (1 - s.Win(0.6f, 0.66f));
                it.rt.anchoredPosition = s.ToPlay(host, u.mirror);
                it.rt.sizeDelta = Vector2.one * (u.flareBase + u.flareGain * k);
                it.img.color = Fx.Hdr(u.gold, u.flareAlpha * k);
            }, 0, true));
            // lens rays: two crossed flares turning against each other
            for (int i = 0; i < 2; i++)
            {
                float dirn = i == 0 ? 1 : -1;
                s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Star), Vector2.zero, Vector2.one * 10, Fx.Hdr(u.white, 0), FxMat.Add(u.raysIntensity), 9f, (it, p) =>
                {
                    if (host == null) return;
                    float k = Ease.InQuad(s.Win(0.12f, 0.58f)) * (1 - s.Win(0.6f, 0.66f));
                    it.rt.anchoredPosition = s.ToPlay(host, u.mirror);
                    it.rt.localRotation = Quaternion.Euler(0, 0, dirn * s.t * u.raysSpin + (dirn < 0 ? u.raysOffset : 0));
                    it.rt.sizeDelta = Vector2.one * (u.raysBase + u.raysGain * k) * (dirn < 0 ? u.raysSecond : 1f);
                    it.img.color = Fx.Hdr(u.white, k);
                }, 0, true));
            }
        }

        static void Stretch(FxItem it, Vector2 a, Vector2 b, float width)
        {
            var d = b - a;
            it.rt.pivot = new Vector2(0, 0.5f);
            it.rt.anchoredPosition = a;
            it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            it.rt.sizeDelta = new Vector2(d.magnitude, width);
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<StunTuning>.I;
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.gold * u.vignetteDim, s.Win(0.15f, 0.55f));
            if (s.charImg != null && s.At(0.4f, "glint"))
                s.Own(Fx.Emit(FxLayer.CineFront, s.ToPlay(s.charImg, u.mirror), Fx.Glints(u.white, u.gold)));

            if (s.At(0.62f, "release"))
            {
                // the beam: snaps out from the card to the boss in 60 ms and holds, thickening toward impact
                var from = s.CardTop + u.fromOffset;
                Fx.Glow(FxLayer.Impact, from, u.white, u.fromGlowSize, u.fromGlowLife, u.fromGlowIntensity);
                Fx.Emit(FxLayer.Impact, from, Fx.Glints(u.white, u.gold));
                beam = s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), from, Vector2.one, Fx.Hdr(u.gold, 0), FxMat.Add(u.beamIntensity), 9f, (it, p) =>
                {
                    float reach = Ease.OutExpo(s.Win(0.62f, 0.68f));
                    float w = u.beamWidth + u.beamWidthGain * s.Win(0.68f, 0.9f);
                    Stretch(it, from, Vector2.Lerp(from, s.Boss, reach), w);
                    float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, 0.02f, 0.12f) : 1;
                    it.img.color = Fx.Hdr(u.gold, u.beamAlpha * fade);
                }, 0, true));
                beamCore = s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), from, Vector2.one, Fx.Hdr(u.white, 0), FxMat.Add(u.coreIntensity), 9f, (it, p) =>
                {
                    float reach = Ease.OutExpo(s.Win(0.62f, 0.68f));
                    float flick = u.coreFlickBase + u.coreFlickRange * Mathf.PerlinNoise(s.t * 40f, 0.5f);
                    Stretch(it, from, Vector2.Lerp(from, s.Boss, reach), (u.coreWidth + u.coreWidthGain * s.Win(0.68f, 0.9f)) * flick);
                    float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, 0f, 0.08f) : 1;
                    it.img.color = Fx.Hdr(u.white, fade);
                }, 0, true));
                s.S.Shake(2, Vector2.up);
            }
            if (s.At(0.68f, "strike"))
            {
                // where the beam meets the boss it burns a hot spot that grows to impact
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Star), s.Boss, Vector2.one * 10, Fx.Hdr(u.white, 0), FxMat.Add(u.spotIntensity), 9f, (it, p) =>
                {
                    float k = s.Win(0.68f, 0.9f) * (s.impacted ? 0 : 1);
                    it.rt.sizeDelta = Vector2.one * (u.spotBase + u.spotGain * k);
                    it.rt.localRotation = Quaternion.Euler(0, 0, s.t * u.spotSpin);
                    it.img.color = Fx.Hdr(u.white, Mathf.Min(1, k * 2));
                }, 0, true));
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
            var u = Tuning<StunTuning>.I;
            var at = s.Boss;
            Fx.ImpactFrame(s.shadow, at, u.gold, s.BossTargets, 2, kit: true);
            s.S.Shake(4, Vector2.up);
            s.S.HitStop(2);
            s.S.Punch(at, 0.8f);
            s.S.PostPulse(1f);
            // the boss reels: rocks back hard and wobbles off-balance
            var view = s.fx != null && s.fx.Boss != null ? s.fx.Boss.View : null;
            if (view != null)
            {
                view.Key(new BossPose { dy = 26, rot = 9, sx = -0.04f, sy = 0.05f }, 0.06f, 0.08f, 0.18f);
                view.Key(new BossPose { rot = -6, dx = -10 }, 0.1f, 0.04f, 0.2f, 0.26f);
            }

            Fx.Glow(FxLayer.Impact, at, u.white, u.whiteGlowSize, u.whiteGlowLife, u.whiteGlowIntensity, 0, u.whiteGlowPeak);
            Fx.Glow(FxLayer.Impact, at, u.gold, u.goldGlowSize, u.goldGlowLife, u.goldGlowIntensity, 0, u.goldGlowPeak);
            Fx.Ring(FxLayer.Impact, at, u.white, u.whiteRingR0, u.whiteRingR1, u.whiteRingLife, u.whiteRingIntensity, true);
            Fx.Ring(FxLayer.Impact, at, u.gold, u.goldRingR0, u.goldRingR1, u.goldRingLife, u.goldRingIntensity, false, 0.05f);
            Fx.Emit(FxLayer.Impact, at, Fx.Glints(u.white, u.gold).Count(u.glintCount));
            var rays = Fx.Sparks(u.white, u.gold); rays.count = u.rayCount; rays.gravity = 0; rays.speedMin = u.raySpeedMin; rays.speedMax = u.raySpeedMax; rays.lifeMax = u.rayLifeMax;
            Fx.Emit(FxLayer.Impact, at, rays);

            // result: the dazed ring, sun pips circling over its head
            var halo = at + u.haloOffset;
            int pips = u.pips;
            for (int i = 0; i < pips; i++)
            {
                int n = i;
                s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Star), halo, Vector2.one * 10, Fx.Hdr(u.gold, 0), FxMat.Add(u.pipIntensity), 9f, (it, p) =>
                {
                    float since = s.SinceImpact;
                    float k = Ease.OutBack(Ease.Win(since, 0.08f, 0.2f), 2f);
                    float ang = n * 360f / pips + since * u.pipOrbit;
                    float front = Mathf.Sin(ang * Mathf.Deg2Rad);   // the near half of the ellipse is bigger and brighter
                    it.rt.anchoredPosition = halo + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad) * u.pipRadiusX, front * u.pipRadiusY);
                    it.rt.sizeDelta = Vector2.one * (u.pipSize - u.pipSizeFront * front) * k;
                    it.rt.localRotation = Quaternion.Euler(0, 0, since * u.pipSpin);
                    it.img.color = Fx.Hdr(Color.Lerp(u.gold, u.white, u.pipWhite), Mathf.Clamp01(k) * (u.pipAlpha - u.pipAlphaFront * front));
                }, 0, true)));
            }
            s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.RingThin), halo, Vector2.one * 10, Fx.Hdr(u.gold, 0), FxMat.Add(u.haloIntensity), 9f, (it, p) =>
            {
                float k = Ease.OutCubic(Ease.Win(s.SinceImpact, 0.08f, 0.2f));
                it.rt.sizeDelta = u.haloSize * k;
                it.img.color = Fx.Hdr(u.gold, u.haloAlpha * k);
            }, 0, true)));
            if (s.fx != null && s.fx.Numbers != null)
                s.fx.Numbers.Pop("+" + Mathf.RoundToInt((float)s.sp.Pow) + " MOVES", halo + u.chipOffset, u.gold, u.chipSize, u.chipLife, u.chipRise, u.chipPop, FxLayer.Numbers, 0.14f);
            Fx.Flash(u.white, u.flashAlpha);
        }
    }
}
