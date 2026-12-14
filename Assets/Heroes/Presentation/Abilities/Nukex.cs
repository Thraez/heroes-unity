using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// nukex (Oska Deepfang, Riptide). Storyboard section 4, FAST column: a riptide swirl of tooth-shaped glints spins up
    /// on her in the portrait; as the band shuts every Tide gem on the board flares in turn (20 ms apart) and a tooth of
    /// light peels off each one, spiralling into a staggered stream that converges on the boss. The last tooth owns the
    /// impact: IF in navy with pale cyan strokes, a crashing wave crest, shake and hit-stop that climb with n (S4 H2 for
    /// a thin board up to S6 H3 for a flooded one). Result: foam drops back onto the cards and they glow green with the
    /// team heal. n = 0 still lands as a thin hit.
    /// </summary>
    public sealed class Nukex : AbilityFx
    {
        public override string Kind => "nukex";
        const int MaxTeeth = 12;
        readonly List<int> cells = new List<int>();
        readonly List<FxItem> teeth = new List<FxItem>();

        // the board is frozen during the cine, so this is the n the rules will count
        void Scan(CineShot s)
        {
            cells.Clear();
            var g = s.G; if (g == null || g.gems == null) return;
            for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == s.c) cells.Add(j);
        }

        public override void Begin(CineShot s)
        {
            Scan(s);
            if (s.charImg == null) return;
            var u = Tuning<NukexTuning>.I;
            var host = s.charImg;
            // the riptide: a ring of tooth glints spinning faster and tighter around her
            int count = u.swirlCount;
            for (int i = 0; i < count; i++)
            {
                float a0 = i * 360f / count;
                s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Shard), Vector2.zero, Vector2.one * 40, Fx.Hdr(u.crest, 0), FxMat.Add(u.swirlMat), 9f, (it, p) =>
                {
                    if (host == null) return;
                    float k = Ease.OutCubic(s.Win(0.12f, 0.55f));
                    float fade = 1 - s.Win(0.58f, 0.66f);
                    float ang = a0 + s.t * (u.spinBase + u.spinGain * k);
                    float r = u.radiusStart - u.radiusClose * k;
                    var off = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad) * u.squash) * r;
                    it.rt.anchoredPosition = s.ToPlay(host, u.maw) + off;
                    it.rt.localRotation = Quaternion.Euler(0, 0, ang + 90);
                    it.rt.sizeDelta = u.toothSize * (u.toothScaleMin + u.toothScaleGain * k);
                    it.img.color = Fx.Hdr(Color.Lerp(u.deep, u.crest, k), Mathf.Min(1, k * 2) * fade);
                }, 0, true));
            }
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 10, Fx.Hdr(u.deep, 0), FxMat.Add(u.glowMat), 9f, (it, p) =>
            {
                if (host == null) return;
                float k = s.Win(0.12f, 0.55f) * (1 - s.Win(0.58f, 0.66f));
                it.rt.anchoredPosition = s.ToPlay(host, u.maw);
                it.rt.sizeDelta = Vector2.one * (u.glowSize + u.glowGain * k);
                it.img.color = Fx.Hdr(u.deep, u.glowAlpha * k);
            }, 0, true));
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;   // every beat here is wind-up or release
            var u = Tuning<NukexTuning>.I;
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.deep * u.vignetteDim, s.Win(0.15f, 0.5f));
            if (s.At(0.58f, "scan")) Scan(s);

            // every Tide gem flares in turn, then a tooth peels off it and spirals into the boss, all landing by 0.9
            int shown = Mathf.Min(cells.Count, MaxTeeth);
            for (int i = 0; i < shown; i++)
            {
                // spread evenly when n is above the cap so the whole board takes part
                int j = cells[shown == cells.Count ? i : Mathf.RoundToInt(i * (cells.Count - 1) / (float)Mathf.Max(1, shown - 1))];
                float flareAt = 0.6f + i * 0.02f;
                if (s.At(flareAt, "flare" + i))
                {
                    var at = HeroesFx.Cell(j);
                    s.Own(Fx.Glow(FxLayer.Impact, at, u.crest, u.flareGlowSize, u.flareGlowLife, u.flareGlowIntensity, 0, u.flareGlowFade));
                    s.Own(Fx.Ring(FxLayer.Impact, at, u.deep, u.flareRingFrom, u.flareRingTo, u.flareRingLife, u.flareRingIntensity, true));
                    float travel = Mathf.Max(0.12f, 0.9f - flareAt - 0.03f);
                    float side = at.x < 540 ? -1 : 1;
                    var tooth = Fx.Bolt(FxLayer.Impact, at, s.Boss + new Vector2(Fx.Rand(-u.aimJitterX, u.aimJitterX), Fx.Rand(-u.aimJitterY, u.aimJitterY)), u.crest, travel, u.toothWidth, u.toothArc * side, null, FxShape.Shard, u.toothIntensity, u.toothTrail, 0, true, true);
                    teeth.Add(s.Own(tooth));
                }
            }
            if (shown == 0 && s.At(0.62f, "thin"))
            {
                // no Tide gems: a single thin drip from the card so the hit still has a source
                teeth.Add(s.Own(Fx.Bolt(FxLayer.Impact, s.CardTop, s.Boss, u.deep, u.thinLife, u.thinWidth, u.thinArc, null, FxShape.Glow, u.thinIntensity, u.thinTrail, 0, true, true)));
            }
            if (s.At(0.62f, "rel")) s.S.Shake(shown >= 6 ? 2 : 1, Vector2.up);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<NukexTuning>.I;
            foreach (var t in teeth) if (t != null && t.Alive) Object.Destroy(t.go);
            teeth.Clear();
            int n = sp.Has("n") ? sp.Int("n") : cells.Count;
            float w = Mathf.Clamp01(n / 10f);   // 0 thin .. 1 flooded
            var at = s.Boss;

            Fx.ImpactFrame(s.shadow, at, u.crest, s.BossTargets, n >= 6 ? 2 : 1, kit: true);
            s.S.Shake(n >= 8 ? 6 : n >= 4 ? 5 : 4, Vector2.down);
            s.S.HitStop(n >= 8 ? 3 : 2);
            s.S.Punch(at, 0.8f + 0.6f * w);
            s.S.PostPulse(0.6f + 0.4f * w);

            Fx.Glow(FxLayer.Impact, at, u.crest, u.glowCrestBase + u.glowCrestGain * w, u.glowCrestLife, u.glowCrestIntensity, 0, u.glowCrestFade);
            Fx.Glow(FxLayer.Impact, at, u.deep, u.glowDeepBase + u.glowDeepGain * w, u.glowDeepLife, u.glowDeepIntensity, 0, u.glowDeepFade);
            // the wave crest: a flattened ring that crashes outward plus a curling arc over the top of the boss
            Fx.Ring(FxLayer.Impact, at + u.waveOffset, u.deep, u.waveFrom, u.waveToBase + u.waveToGain * w, u.waveLife, u.waveIntensity, false, 0, u.waveFade);
            Fx.Ring(FxLayer.Impact, at, u.crest, u.ringFrom, u.ringToBase + u.ringToGain * w, u.ringLife, u.ringIntensity, true);
            var curl = s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), at + u.curlOffset, u.curlSize, Fx.Hdr(u.crest, 0), FxMat.Add(u.curlMat), u.curlLife, (it, p) =>
            {
                float k = Ease.OutCubic(p);
                it.rt.sizeDelta = new Vector2(u.curlWidthBase + u.curlWidthGain * w, u.curlHeightBase + u.curlHeightGain * w) * (u.curlScaleMin + u.curlScaleGain * k);
                it.rt.anchoredPosition = at + new Vector2(u.curlOffset.x, u.curlOffset.y + u.curlRise * k);
                it.img.color = Fx.Hdr(Color.Lerp(u.crest, u.deep, k), 1 - Ease.InQuad(p));
            });
            var spray = new FxBurst { count = u.sprayCount + Mathf.RoundToInt(u.sprayCountGain * w), lifeMin = u.sprayLifeMin, lifeMax = u.sprayLifeMax, speedMin = u.spraySpeedMin, speedMax = u.spraySpeedMaxBase + u.spraySpeedMaxGain * w, sizeMin = u.spraySizeMin, sizeMax = u.spraySizeMax, angle = u.sprayAngle, arc = u.sprayArc, gravity = u.sprayGravity, drag = u.sprayDrag, shape = FxShape.Dot, intensity = u.sprayIntensity }.Cols(u.crest, u.deep);
            Fx.Emit(FxLayer.Impact, at, spray);
            Fx.Emit(FxLayer.Impact, at, Fx.Shards(u.crest, u.deep).Count(u.shardCount + Mathf.RoundToInt(u.shardCountGain * w)));

            // result: foam falls back onto the living cards, which glow green with the heal
            var team = s.G.team;
            for (int i = 0; i < team.Length; i++)
            {
                if (team[i].Hp <= 0) continue;
                int slot = i;
                // hold the bar (and its + number) until the foam reaches this card
                if (s.fx != null) s.fx.HoldHero(slot, 0.22f + 0.03f * i);
                var card = HeroesFx.CardTop(slot);
                s.S.After(0.1f + 0.03f * i, () =>
                {
                    var foam = new FxBurst { count = u.foamCount, lifeMin = u.foamLifeMin, lifeMax = u.foamLifeMax, speedMin = u.foamSpeedMin, speedMax = u.foamSpeedMax, sizeMin = u.foamSizeMin, sizeMax = u.foamSizeMax, angle = u.foamAngle, arc = u.foamArc, radius = u.foamRadius, gravity = u.foamGravity, shape = FxShape.Dot, intensity = u.foamIntensity }.Cols(u.crest, u.deep);
                    Fx.Emit(FxLayer.Impact, card + u.foamOffset, foam);
                    Fx.Glow(FxLayer.Impact, card, u.life, u.cardGlowSize, u.cardGlowLife, u.cardGlowIntensity, u.cardGlowFade);
                    var motes = Fx.Embers(u.life, u.crest); motes.count = u.motesCount + Mathf.RoundToInt(u.motesCountGain * w); motes.radius = u.motesRadius; motes.gravity = u.motesGravity; motes.lifeMin = u.motesLifeMin; motes.lifeMax = u.motesLifeMax;
                    Fx.Emit(FxLayer.Impact, card, motes);
                    if (s.fx != null) s.fx.CardGlow(slot, 0.45f);
                }, true);
            }
            Fx.Flash(u.deep, u.flashBase + u.flashGain * w);
        }
    }
}
