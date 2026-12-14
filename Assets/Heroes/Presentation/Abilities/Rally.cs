using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// rally (Moss Tender, Rally). Storyboard section 6, FAST column: a rallying banner of light rises over the caster's
    /// card and pulses three horn-call rings outward (0.28, 0.4, 0.52) while green seed motes gather. At the cut a volley
    /// of seed streams arcs from the banner to every other standing hero's charge bar. Impact: a small clod hits the boss
    /// (S2, H1); each other card's charge bar flares along its length, three up-chevrons climb the card and a leaf burst
    /// pops at the bar, and any bar this filled gets a gold ready ring. The caster's own bar is visibly left alone.
    /// </summary>
    public sealed class Rally : AbilityFx
    {
        public override string Kind => "rally";
        readonly List<int> others = new List<int>();
        readonly List<FxItem> streams = new List<FxItem>();

        Vector2 BannerAt(CineShot s) => s.CardTop + Tuning<RallyTuning>.I.bannerOffset;

        public override void Begin(CineShot s)
        {
            var u = Tuning<RallyTuning>.I;
            var g = s.G;
            for (int i = 0; i < g.team.Length; i++) if (i != s.slot && KindsBKit.Standing(g, i)) others.Add(i);
            // the banner: a tall pennant of light that unfurls above the card and sways
            var at = BannerAt(s);
            var grp = s.Own(s.S.Group(FxLayer.Impact, at, 9f, null, 0, true));
            var pole = KindsBKit.Child(grp.rt, null, new Vector2(0, 0), u.poleSize, Fx.Hdr(u.spring, 0), FxMat.Add(u.poleMat));
            var cloth = KindsBKit.Child(grp.rt, FxShape.Wedge, u.clothPos, u.clothSize, Fx.Hdr(u.leaf, 0), FxMat.Add(u.clothMat));
            cloth.rectTransform.pivot = new Vector2(0, 0.5f);
            var halo = KindsBKit.Child(grp.rt, FxShape.Glow, u.haloPos, Vector2.one * 10, Fx.Hdr(u.leaf, 0), FxMat.Add(u.haloMat));
            halo.transform.SetAsFirstSibling();
            grp.tick = (it, p) =>
            {
                float up = Ease.OutBack(s.Win(0.12f, 0.36f), 1.6f);
                float fade = 1 - s.Win(0.9f, 1.1f);
                float sway = Mathf.Sin(s.t * 11f) * u.swayDeg;
                pole.rectTransform.sizeDelta = new Vector2(u.poleWidth, u.poleHeight * up);
                pole.rectTransform.anchoredPosition = new Vector2(0, u.poleRise * up - u.poleDrop);
                cloth.rectTransform.anchoredPosition = new Vector2(u.clothX, u.clothRise * up - u.clothDrop);
                cloth.rectTransform.sizeDelta = new Vector2(u.clothLength * Ease.OutCubic(s.Win(0.2f, 0.42f)), u.clothHeight + u.clothFlutter * Mathf.Sin(s.t * 17f));
                cloth.rectTransform.localRotation = Quaternion.Euler(0, 0, sway);
                halo.rectTransform.sizeDelta = Vector2.one * u.haloSize * up;
                float a = Mathf.Clamp01(up) * fade;
                pole.color = Fx.Hdr(u.spring, a); cloth.color = Fx.Hdr(Color.Lerp(u.leaf, u.spring, u.clothMixBase + u.clothMixSwing * Mathf.Sin(s.t * 9f)), a); halo.color = Fx.Hdr(u.leaf, u.haloAlpha * a);
            };
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<RallyTuning>.I;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.shade, s.Win(0.12f, 0.45f));
            var at = BannerAt(s) + u.hornOffset;
            // three horn calls, each a ring and a brief card glow
            for (int i = 0; i < 3; i++)
                if (s.At(0.28f + 0.12f * i, "horn" + i))
                {
                    s.Own(Fx.Ring(FxLayer.Impact, at, i == 2 ? u.spring : u.leaf, u.hornRingFrom, u.hornRingToBase + u.hornRingToStep * i, u.hornRingLife, u.hornRingIntensity, i != 2));
                    s.Own(Fx.Glow(FxLayer.Impact, at, u.spring, u.hornGlowSize, u.hornGlowLife, u.hornGlowIntensity));
                    s.fx.CardGlow(s.slot, u.hornCardGlow);
                }
            if (s.At(0.2f, "seeds"))
            {
                var m = Fx.Motes(u.leaf, u.spring); m.count = u.moteCount; m.inward = u.moteInward; m.orbit = u.moteOrbit; m.sizeMin = u.moteSizeMin; m.sizeMax = u.moteSizeMax; m.lifeMin = u.moteLifeMin; m.lifeMax = u.moteLifeMax;
                s.Own(Fx.Emit(FxLayer.Impact, at, m));
            }

            if (s.At(0.62f, "release"))
            {
                Fx.Glow(FxLayer.Impact, at, u.spring, u.releaseGlowSize, u.releaseGlowLife, u.releaseGlowIntensity);
                Fx.Ring(FxLayer.Impact, at, u.gold, u.releaseRingFrom, u.releaseRingTo, u.releaseRingLife, u.releaseRingIntensity);
                foreach (int k in others)
                {
                    var to = HeroesFx.Card(k) + KindsBKit.ChargeBar;
                    float dist = Mathf.Abs(to.x - at.x);
                    for (int q = 0; q < 3; q++)
                    {
                        // fast cut: a 3-seed volley per hero, all landing on the impact
                        float delay = q * 0.03f, time = 0.26f - delay;
                        streams.Add(s.Own(Fx.Bolt(FxLayer.Impact, at, to + new Vector2((q - 1) * u.seedSpread, 0), q == 1 ? u.spring : u.leaf, time, q == 1 ? u.seedWidthMid : u.seedWidthSide, u.seedArcBase + u.seedArcPerDist * dist + u.seedArcPerSeed * q, null, FxShape.Glow, u.seedIntensity, u.seedTrail, delay, false, true)));
                    }
                }
                if (others.Count == 0) Fx.Ring(FxLayer.Impact, s.Card, u.leaf, u.aloneRingFrom, u.aloneRingTo, u.aloneRingLife, u.aloneRingIntensity);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<RallyTuning>.I;
            foreach (var b in streams) if (b != null && b.Alive) Object.Destroy(b.go);
            // the boss: a light clod hit
            var at = s.Boss;
            Fx.ImpactFrame(u.shade, at, u.spring, s.BossTargets, 1, false, 0.6f, kit: true);
            s.S.Shake(2, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.5f);
            Fx.Glow(FxLayer.Impact, at, u.spring, u.clodGlowSize, u.clodGlowLife, u.clodGlowIntensity);
            Fx.Ring(FxLayer.Impact, at, u.leaf, u.clodRingFrom, u.clodRingTo, u.clodRingLife, u.clodRingIntensity);
            Fx.Emit(FxLayer.Impact, at, Fx.Shards(u.soil, u.clod).Count(u.clodShards));
            var dust = Fx.Smoke(u.dustColour); dust.count = u.dustCount; dust.lifeMin = u.dustLifeMin; dust.lifeMax = u.dustLifeMax;
            Fx.Emit(FxLayer.Impact, at, dust);

            // the star: every other bar surges
            var g = s.G;
            foreach (int k in others)
            {
                var c = HeroesFx.Card(k); var bar = c + KindsBKit.ChargeBar;
                float d = 0.02f * Mathf.Abs(k - s.slot);
                // a surge along the bar, left to right
                s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), bar, u.surgeStartSize, Fx.Hdr(u.spring, 0), FxMat.Add(u.surgeMat), u.surgeLife, (it, p) =>
                {
                    float x = Mathf.Lerp(-u.surgeTravel, u.surgeTravel, Ease.OutCubic(p));
                    it.rt.anchoredPosition = bar + new Vector2(x, 0);
                    it.rt.sizeDelta = new Vector2(u.surgeWidthBase + u.surgeWidthGain * p, u.surgeHeight);
                    it.img.color = Fx.Hdr(u.spring, 1 - Ease.InQuad(p));
                }, d, true);
                s.S.Sprite(FxLayer.Impact, null, bar, u.barSize, Fx.Hdr(u.leaf, 0), FxMat.Add(u.barMat), u.barLife, (it, p) =>
                    it.img.color = Fx.Hdr(u.leaf, u.barAlpha * Ease.Bump(p, 0.2f)), d, true);
                // up-chevrons climbing the card
                for (int q = 0; q < 3; q++)
                {
                    float qd = d + q * 0.06f;
                    var from = c + u.chevronFrom;
                    s.S.Group(FxLayer.Impact, from, u.chevronLife, null, qd, true).tick = Chevron(u, from, q == 0 ? u.gold : u.spring);
                }
                var burst = Fx.Sparks(u.leaf, u.spring); burst.shape = FxShape.Leaf; burst.stretch = false; burst.count = u.leafCount; burst.angle = u.leafAngle; burst.arc = u.leafArc;
                burst.speedMin = u.leafSpeedMin; burst.speedMax = u.leafSpeedMax; burst.gravity = u.leafGravity; burst.spin = u.leafSpin; burst.sizeMin = u.leafSizeMin; burst.sizeMax = u.leafSizeMax; burst.intensity = u.leafIntensity;
                Fx.Emit(FxLayer.Impact, bar, burst);
                s.fx.CardGlow(k, u.cardGlow);
                var h = g.team[k];
                if (h.Charge >= h.Need)
                {
                    // this one is now full: a gold ready ring and frame
                    Fx.Ring(FxLayer.Impact, c, u.gold, u.readyRingFrom, u.readyRingTo, u.readyRingLife, u.readyRingIntensity, true, d + 0.1f);
                    s.Own(KindsBKit.CardFrame(k, u.gold, u.readyFrameLife, u.readyFrameIntensity, 8, d + 0.1f));
                }
            }
        }

        static System.Action<FxItem, float> Chevron(RallyTuning u, Vector2 from, Color col)
        {
            UnityEngine.UI.Image a = null, b = null;
            return (it, p) =>
            {
                if (a == null)
                {
                    a = KindsBKit.Child(it.rt, null, new Vector2(-u.chevronGap, 0), u.chevronSize, Fx.Hdr(col, 0), FxMat.Add(u.chevronMat), u.chevronTilt);
                    b = KindsBKit.Child(it.rt, null, new Vector2(u.chevronGap, 0), u.chevronSize, Fx.Hdr(col, 0), FxMat.Add(u.chevronMat), -u.chevronTilt);
                }
                it.rt.anchoredPosition = from + Vector2.up * u.chevronRise * Ease.OutCubic(p);
                float al = Ease.Bump(p, 0.2f);
                a.color = b.color = Fx.Hdr(col, al);
            };
        }

        public override float ResultShotDelay => 0.15f;
    }
}
