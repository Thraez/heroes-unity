using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// healx (Mirel Tidecall, Undertow). Storyboard section 6, FAST column: every Tide gem on the board lifts a glowing
    /// droplet that bobs and swells through the wind-up under a deep-sea vignette; at the cut each droplet arcs down onto a
    /// hero card (one per gem, so the count reads as n) and a ripple ring rolls over the boss. Impact: a light Tide hit on
    /// the boss (S2, H1), then the droplets land together: a splash ring, a water pillar and rising plus glyphs on every
    /// standing card, all scaled by n. With no Tide gems it still plays a thin ripple so the cast reads.
    /// </summary>
    public sealed class HealX : AbilityFx
    {
        public override string Kind => "healx";
        // the Sea, Foam and Mend colours live in HealXTuning
        readonly List<int> cells = new List<int>();
        readonly List<FxItem> drops = new List<FxItem>();
        readonly List<FxItem> bolts = new List<FxItem>();
        int n;

        public override void Begin(CineShot s)
        {
            var u = Tuning<HealXTuning>.I;
            var g = s.G;
            for (int j = 0; j < g.gems.Length && j < 25; j++) if (g.gems[j] == s.c) cells.Add(j);
            n = cells.Count;
            for (int i = 0; i < cells.Count; i++)
            {
                int j = cells[i]; var home = HeroesFx.Cell(j); float ph = i * u.phaseStep;
                // a droplet that lifts off its gem from 0.12, bobs, and swells toward the cut
                drops.Add(s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), home, Vector2.one * 10, Fx.Hdr(u.foam, 0), FxMat.Add(u.dropIntensity), 9f, (it, p) =>
                {
                    float up = Ease.OutCubic(s.Win(0.12f + 0.02f * (j % 5), 0.45f));
                    float bob = Mathf.Sin(s.t * u.bobSpeed + ph) * u.bobAmount * up;
                    float swell = 1 + u.swellGain * s.Win(0.4f, 0.6f);
                    it.rt.anchoredPosition = home + new Vector2(0, u.lift * up + bob);
                    it.rt.sizeDelta = Vector2.one * (u.dropSizeMin + u.dropSizeGain * up) * swell;
                    float a = up * (s.t < 0.62f ? 1 : 0);
                    it.img.color = Fx.Hdr(Color.Lerp(u.sea, u.foam, 0.5f + 0.5f * Mathf.Sin(s.t * u.colourSpeed + ph)), a);
                }, 0, true)));
            }
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<HealXTuning>.I;
            var g = s.G;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.sea * u.vignetteMul, s.Win(0.12f, 0.45f));
            if (s.At(0.14f, "lift"))
            {
                // each gem gives a small splash as its droplet lifts
                foreach (int j in cells)
                {
                    var at = HeroesFx.Cell(j);
                    s.Own(Fx.Ring(FxLayer.Impact, at, u.foam, u.liftRingFrom, u.liftRingTo, u.liftRingLife, u.liftRingWidth, true));
                    var sp = Fx.Glints(u.foam, u.sea); sp.count = u.liftGlintCount; sp.sizeMin = u.liftGlintMin; sp.sizeMax = u.liftGlintMax;
                    s.Own(Fx.Emit(FxLayer.Impact, at, sp));
                }
            }
            if (s.At(0.3f, "hum") && n > 0)
            {
                // the caster's card answers the board: a soft tide glow on it
                s.Own(Fx.Glow(FxLayer.Impact, s.Card, u.sea, u.humGlowSize, u.humGlowLife, u.humGlowIntensity, 0, u.humGlowFade));
                s.fx.CardGlow(s.slot, u.humCardGlow);
            }

            if (s.At(0.62f, "release"))
            {
                var targets = new List<int>();
                for (int i = 0; i < g.team.Length; i++) if (KindsBKit.Standing(g, i)) targets.Add(i);
                if (targets.Count == 0) targets.Add(s.slot);
                for (int i = 0; i < cells.Count; i++)
                {
                    var from = HeroesFx.Cell(cells[i]) + u.boltFromOffset;
                    int tgt = targets[i % targets.Count];
                    var to = HeroesFx.Card(tgt) + new Vector2(Fx.Rand(-u.landX, u.landX), Fx.Rand(u.landYMin, u.landYMax));
                    // fast cut: all land together at the impact, so every bolt takes the same 0.26 s
                    bolts.Add(s.Own(Fx.Bolt(FxLayer.Impact, from, to, u.foam, u.boltLife, u.boltWidth, u.boltTrail + u.boltTrailStep * (i % 3), null, FxShape.Glow, u.boltIntensity, u.boltHead, 0, true, true)));
                }
                // the boss gets a ripple ring off the cast
                Fx.Ring(FxLayer.Impact, s.Boss, u.foam, u.bossRingFrom, u.bossRingTo, u.bossRingLife, u.bossRingWidth, true);
                Fx.Ring(FxLayer.Impact, s.Boss, u.sea, u.bossRing2From, u.bossRing2To, u.bossRingLife, u.bossRingWidth, true, 0.07f);
                Fx.Glow(FxLayer.Impact, s.CardTop, u.foam, u.bossGlowSize, u.bossGlowLife, u.bossGlowIntensity);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<HealXTuning>.I;
            foreach (var b in bolts) if (b != null && b.Alive) Object.Destroy(b.go);
            int count = sp != null ? sp.Int("n") : n;
            if (count <= 0) count = n;
            float k = Mathf.Clamp01(count / 10f);   // 0 with no gems, 1 at ten or more

            // a light Tide hit on the boss: blue fill frame of one beat, a splash ring and spray
            var at = s.Boss;
            Fx.ImpactFrame(s.shadow, at, u.foam, s.BossTargets, 1, false, 0.6f, kit: true);
            s.S.Shake(2, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.5f);
            Fx.Glow(FxLayer.Impact, at, u.foam, u.hitGlowSize, u.hitGlowLife, u.hitGlowIntensity);
            Fx.Ring(FxLayer.Impact, at, u.sea, u.hitRingFrom, u.hitRingTo, u.hitRingLife, u.hitRingWidth);
            var spray = Fx.Sparks(u.foam, u.sea); spray.count = u.sprayCount; spray.gravity = u.sprayGravity; spray.shape = FxShape.Dot; spray.stretch = true; spray.speedMax = u.spraySpeedMax;
            Fx.Emit(FxLayer.Impact, at, spray);

            // the star: water lands on every standing card
            var g = s.G;
            for (int i = 0; i < g.team.Length; i++)
            {
                if (!KindsBKit.Standing(g, i)) continue;
                var c = HeroesFx.Card(i); var top = HeroesFx.CardTop(i);
                float d = u.rippleStep * Mathf.Abs(i - s.slot);   // ripple outward from the caster
                Fx.Ring(FxLayer.Impact, c + u.ringUpOffset, u.foam, u.ringUpFrom, u.ringUpTo + u.ringUpGain * k, u.ringUpLife, u.ringUpWidth, false, d);
                Fx.Ring(FxLayer.Impact, c + u.ringDownOffset, u.sea, u.ringDownFrom, u.ringDownTo, u.ringDownLife, u.ringDownWidth, true, d, u.ringDownFlat);
                KindsBKit.Pillar(c + u.pillarOffset, Color.Lerp(u.sea, u.mend, u.pillarMend), u.pillarWidth + u.pillarWidthGain * k, u.pillarHeight + u.pillarHeightGain * k, u.pillarLife, u.pillarIntensity, d);
                Fx.Glow(FxLayer.Impact, c, u.mend, u.cardGlowSize + u.cardGlowGain * k, u.cardGlowLife, u.cardGlowIntensity, d, u.cardGlowFade);
                var splash = Fx.Sparks(u.foam, u.sea); splash.count = u.splashCount + Mathf.RoundToInt(u.splashCountGain * k); splash.angle = u.splashAngle; splash.arc = u.splashArc; splash.speedMin = u.splashSpeedMin; splash.speedMax = u.splashSpeedMax;
                splash.gravity = u.splashGravity; splash.shape = FxShape.Dot; splash.sizeMin = u.splashSizeMin; splash.sizeMax = u.splashSizeMax; splash.lifeMax = u.splashLifeMax;
                Fx.Emit(FxLayer.Impact, top, splash);
                var motes = Fx.Embers(u.mend, u.foam); motes.count = u.moteCount + Mathf.RoundToInt(u.moteCountGain * k); motes.radius = u.moteRadius; motes.gravity = u.moteGravity; motes.lifeMin = u.moteLifeMin; motes.lifeMax = u.moteLifeMax;
                Fx.Emit(FxLayer.Impact, c, motes);
                int plus = u.plusCount + Mathf.RoundToInt(u.plusCountGain * k);
                for (int q = 0; q < plus; q++)
                    KindsBKit.Plus(c + new Vector2(Fx.Rand(-u.plusX, u.plusX), Fx.Rand(u.plusYMin, u.plusYMax)), u.mend, u.plusSize + u.plusSizeGain * k, u.plusLife, u.plusRise, d + q * u.plusStep);
                s.fx.CardGlow(i, u.cardGlowLevel);
            }
            Fx.Flash(u.sea, u.flashAlpha + u.flashGain * k);
        }

        public override float ResultShotDelay => 0.18f;
    }
}
