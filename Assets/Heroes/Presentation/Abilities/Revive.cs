using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// revive (Brann Ashward, Rekindle). Storyboard section 6, FAST column: over every downed card a half-formed ember
    /// figure smoulders up out of the ash (a flickering flame silhouette, embers streaming upward, twice the motes of a
    /// normal cast) under a low ember vignette. At the cut a phoenix spark arcs high from Brann's card to each fallen
    /// card, and a warm wash starts over the standing ones. Impact: cinders hit the boss (S3, H1); on each fallen card a
    /// flame pillar erupts, two wings of fire flare open, a ring bursts and a fountain of sparks rises; standing cards get
    /// a softer heal pulse with plus glyphs. With nobody down the phoenix rises on Brann's own card so the cast still reads.
    /// </summary>
    public sealed class Revive : AbilityFx
    {
        public override string Kind => "revive";
        readonly List<int> fallen = new List<int>();
        readonly List<int> standing = new List<int>();
        readonly List<FxItem> sparks = new List<FxItem>();

        public override void Begin(CineShot s)
        {
            // read who is down now: by the impact the rules have already raised them
            var u = Tuning<ReviveTuning>.I;
            var g = s.G;
            for (int i = 0; i < g.team.Length; i++)
            {
                if (KindsBKit.Downed(g, i)) fallen.Add(i);
                else if (KindsBKit.Standing(g, i)) standing.Add(i);
            }
            foreach (int i in fallen)
            {
                var c = HeroesFx.Card(i); float ph = i * 1.3f;
                // the half-formed figure: a tall flame silhouette that smoulders up and flickers
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), c, Vector2.one * 10, Fx.Hdr(u.ember, 0), FxMat.Add(u.figureMat), 9f, (it, p) =>
                {
                    float form = Ease.OutCubic(s.Win(0.12f, 0.6f));
                    float flick = u.flickBase + u.flickSwing * Mathf.Sin(s.t * 31f + ph) * Mathf.Sin(s.t * 13f);
                    it.rt.sizeDelta = new Vector2(u.figureWidth, u.figureHeightBase + u.figureHeightGain * form) * (u.figureScaleBase + u.figureScaleFlick * flick);
                    it.rt.anchoredPosition = c + new Vector2(0, u.figureDrop + u.figureRise * form);
                    float a = form * flick * (1 - s.Win(0.86f, 0.92f));
                    it.img.color = Fx.Hdr(Color.Lerp(u.ember, u.flame, form * u.figureColourMix), u.figureAlpha * a);
                }, 0, true));
                // a hot core where the heart would be
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), c + u.coreOffset, Vector2.one * 10, Fx.Hdr(u.whiteGold, 0), FxMat.Add(u.coreMat), 9f, (it, p) =>
                {
                    float form = Ease.InQuad(s.Win(0.3f, 0.88f));
                    it.rt.sizeDelta = Vector2.one * (u.coreSizeBase + u.coreSizeGain * form) * (1 + u.corePulse * Mathf.Sin(s.t * 26f + ph));
                    it.img.color = Fx.Hdr(u.whiteGold, form * (1 - s.Win(0.88f, 0.92f)));
                }, 0, true));
            }
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<ReviveTuning>.I;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.ember * u.vignetteDim, s.Win(0.12f, 0.45f));
            if (s.At(0.14f, "ash"))
            {
                foreach (int i in fallen)
                {
                    var c = HeroesFx.Card(i);
                    // twice the motes: embers stream up out of the ash all through the wind-up
                    var e = Fx.Embers(u.ember, u.flame); e.rate = u.ashRate; e.duration = u.ashDuration; e.radius = u.ashRadius; e.gravity = u.ashGravity; e.lifeMin = u.ashLifeMin; e.lifeMax = u.ashLifeMax; e.sizeMin = u.ashSizeMin; e.sizeMax = u.ashSizeMax;
                    s.Own(Fx.Emit(FxLayer.Impact, c + u.ashOffset, e));
                    var m = Fx.Motes(u.flame, u.whiteGold); m.count = u.moteCount; m.inward = u.moteInward; m.orbit = u.moteOrbit; m.lifeMin = u.moteLifeMin; m.lifeMax = u.moteLifeMax;
                    s.Own(Fx.Emit(FxLayer.Impact, c + u.moteOffset, m));
                }
                // Brann's lantern-staff kindles on his card
                s.Own(Fx.Glow(FxLayer.Impact, s.CardTop, u.flame, u.lanternSize, u.lanternLife, u.lanternIntensity, 0, u.lanternFade));
            }
            if (s.At(0.5f, "wash"))
                foreach (int i in standing) s.Own(Fx.Glow(FxLayer.Impact, HeroesFx.Card(i), u.mend, u.washSize, u.washLife, u.washIntensity, 0, u.washFade));

            if (s.At(0.62f, "release"))
            {
                var from = s.CardTop + u.sparkFromOffset;
                Fx.Glow(FxLayer.Impact, from, u.whiteGold, u.releaseGlowSize, u.releaseGlowLife, u.releaseGlowIntensity);
                Fx.Ring(FxLayer.Impact, from, u.flame, u.releaseRingFrom, u.releaseRingTo, u.releaseRingLife, u.releaseRingIntensity);
                foreach (int i in fallen)
                    sparks.Add(s.Own(Fx.Bolt(FxLayer.Impact, from, HeroesFx.Card(i) + u.sparkToOffset, u.whiteGold, u.sparkLife, u.sparkWidth, u.sparkArc, null, FxShape.Star, u.sparkIntensity, u.sparkTrail, 0, true, true)));
                // a warm ripple over the living
                foreach (int i in standing) Fx.Ring(FxLayer.Impact, HeroesFx.Card(i), u.mend, u.rippleFrom, u.rippleTo, u.rippleLife, u.rippleIntensity, true);
            }
        }

        void Phoenix(CineShot s, int i, float scale, float d)
        {
            var u = Tuning<ReviveTuning>.I;
            var c = HeroesFx.Card(i);
            KindsBKit.Pillar(c + u.pillarOffset, u.flame, u.flamePillarWidth * scale, u.flamePillarHeight * scale, u.flamePillarLife, u.flamePillarIntensity, d, true);
            KindsBKit.Pillar(c + u.pillarOffset, u.whiteGold, u.goldPillarWidth * scale, u.goldPillarHeight * scale, u.goldPillarLife, u.goldPillarIntensity, d, true);
            Fx.Ring(FxLayer.Impact, c, u.flame, u.phoenixRingFrom, u.phoenixRingTo * scale, u.phoenixRingLife, u.phoenixRingIntensity, false, d);
            Fx.Ring(FxLayer.Impact, c + u.emberRingOffset, u.ember, u.emberRingFrom, u.emberRingTo * scale, u.emberRingLife, u.emberRingIntensity, false, d, u.emberRingFade);
            // two wings of fire flaring open from the heart
            for (int side = -1; side <= 1; side += 2)
            {
                float sd = side;
                var root = c + u.wingRoot;
                s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), root, new Vector2(10, 10), Fx.Hdr(u.flame, 0), FxMat.Add(u.wingMat), u.wingLife, (it, p) =>
                {
                    float open = Ease.OutBack(Ease.Win(p, 0, 0.45f), 1.4f);
                    it.rt.pivot = new Vector2(0, 0.3f);   // mirrored by the negative x scale on the left wing
                    it.rt.localScale = new Vector3(sd, 1, 1);
                    it.rt.localRotation = Quaternion.Euler(0, 0, sd * (u.wingBack + u.wingSwing * (1 - open)));
                    it.rt.sizeDelta = new Vector2(u.wingWidth * scale * open, u.wingHeight * scale * (u.wingHeightBase + u.wingHeightGain * open));
                    it.rt.anchoredPosition = root;
                    it.img.color = Fx.Hdr(Color.Lerp(u.whiteGold, u.ember, p), 1 - Ease.InQuad(Ease.Win(p, 0.4f, 1)));
                }, d, true);
            }
            var up = Fx.Sparks(u.whiteGold, u.flame); up.count = Mathf.RoundToInt(u.fountainCount * scale); up.angle = 90; up.arc = u.fountainArc; up.gravity = u.fountainGravity; up.speedMin = u.fountainSpeedMin; up.speedMax = u.fountainSpeedMax;
            Fx.Emit(FxLayer.Impact, c + u.fountainOffset, up);
            var em = Fx.Embers(u.ember, u.flame); em.count = Mathf.RoundToInt(u.phoenixEmbers * scale); em.radius = u.phoenixEmberRadius; em.gravity = u.phoenixEmberGravity; em.lifeMin = u.phoenixEmberLifeMin; em.lifeMax = u.phoenixEmberLifeMax;
            Fx.Emit(FxLayer.Impact, c, em);
            Fx.Glow(FxLayer.Impact, c, u.whiteGold, u.phoenixGlowSize * scale, u.phoenixGlowLife, u.phoenixGlowIntensity, d, u.phoenixGlowFade);
            s.Own(KindsBKit.CardFrame(i, u.flame, u.frameLife, u.frameIntensity, u.frameThick, d));
            s.fx.CardGlow(i, u.phoenixCardGlow);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<ReviveTuning>.I;
            foreach (var b in sparks) if (b != null && b.Alive) Object.Destroy(b.go);
            // the boss: cinders, light
            var at = s.Boss;
            Fx.ImpactFrame(s.shadow, at, u.flame, s.BossTargets, 1, false, 0.7f, kit: true);
            s.S.Shake(3, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.7f);
            Fx.Glow(FxLayer.Impact, at, u.flame, u.bossGlowSize, u.bossGlowLife, u.bossGlowIntensity);
            Fx.Ring(FxLayer.Impact, at, u.ember, u.bossRingFrom, u.bossRingTo, u.bossRingLife, u.bossRingIntensity);
            var cinders = Fx.Embers(u.ember, u.flame); cinders.count = u.cinderCount; cinders.radius = u.cinderRadius; cinders.speedMax = u.cinderSpeedMax; cinders.lifeMin = u.cinderLifeMin; cinders.lifeMax = u.cinderLifeMax;
            Fx.Emit(FxLayer.Impact, at, cinders);
            var ash = Fx.Smoke(new Color(u.ash.r, u.ash.g, u.ash.b, u.ashAlpha)); ash.count = u.ashCount; ash.lifeMin = u.ashPuffLifeMin; ash.lifeMax = u.ashPuffLifeMax;
            Fx.Emit(FxLayer.Impact, at, ash);

            // the star: the fallen rise
            if (fallen.Count > 0)
            {
                for (int q = 0; q < fallen.Count; q++) Phoenix(s, fallen[q], 1f, 0.04f * q);
                Fx.Flash(u.ember, u.flashAlpha);
            }
            else Phoenix(s, s.slot, 0.75f, 0);
            // a softer pulse on everyone still standing
            foreach (int i in standing)
            {
                if (fallen.Count == 0 && i == s.slot) continue;
                var c = HeroesFx.Card(i);
                Fx.Ring(FxLayer.Impact, c, u.mend, u.healRingFrom, u.healRingTo, u.healRingLife, u.healRingIntensity, true, 0.05f);
                Fx.Glow(FxLayer.Impact, c, u.mend, u.healGlowSize, u.healGlowLife, u.healGlowIntensity, 0.05f, u.healGlowFade);
                KindsBKit.Plus(c + KindsBKit.HpBar + u.plusOffset, u.mend, u.plusSize, u.plusLife, u.plusRise, 0.06f);
                var m = Fx.Embers(u.mend, u.whiteGold); m.count = u.healEmbers; m.radius = u.healEmberRadius; m.gravity = u.healEmberGravity; m.lifeMin = u.healEmberLifeMin; m.lifeMax = u.healEmberLifeMax;
                Fx.Emit(FxLayer.Impact, c, m);
                s.fx.CardGlow(i, u.healCardGlow);
            }
        }

        public override float ResultShotDelay => 0.2f;
    }
}
