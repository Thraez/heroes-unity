using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// shield (Thorne Mossback, Bark Ward). Storyboard section 6, FAST column: on the band his acorn pendant and the two
    /// forearm runes kindle green while leaf motes spiral into the acorn; every standing card frame pulses once. At the
    /// cut a shove shockwave rolls along the card row and bark plates rise from below every standing card, closing in
    /// around its edges. Impact: the plates slam shut and lock (a green seam flares round each card, glints click on the
    /// corners, leaves burst), the boss takes a forest-fill forearm shove (one beat, S3, H1). The bark frames hold, then
    /// fade before the shot ends; the shield chip on the card carries the result.
    /// </summary>
    public sealed class Shield : AbilityFx
    {
        public override string Kind => "shield";
        readonly List<int> warded = new List<int>();

        public override void Begin(CineShot s)
        {
            if (s.charImg == null) return;
            var u = Tuning<ShieldTuning>.I;
            var host = s.charImg;
            void Kindle(Vector2 local, float size, float delay, float intensity)
            {
                s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 10, Fx.Hdr(u.moss, 0), FxMat.Add(intensity), 9f, (it, p) =>
                {
                    if (host == null) return;
                    it.rt.anchoredPosition = s.ToPlay(host, local);
                    float grow = Ease.OutCubic(s.Win(0.1f + delay, 0.5f));
                    float throb = 1 + u.throb * Mathf.Sin(s.t * 22f + delay * 10) * grow;
                    float fade = 1 - s.Win(0.6f, 0.68f);
                    it.rt.sizeDelta = Vector2.one * (u.kindleBase + size * grow) * throb;
                    it.img.color = Fx.Hdr(Color.Lerp(u.moss, u.sap, grow * u.kindleBlend), fade * grow);
                }, 0, true));
            }
            Kindle(u.runeL, u.runeSize, 0.04f, u.runeIntensity);
            Kindle(u.runeR, u.runeSize, 0.08f, u.runeIntensity);
            Kindle(u.acorn, u.acornSize, 0f, u.acornIntensity);
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<ShieldTuning>.I;
            var g = s.G;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.forest, s.Win(0.12f, 0.45f));
            if (s.charImg != null && s.At(0.16f, "motes"))
            {
                var m = Fx.Motes(u.moss, u.sap); m.count = u.moteCount; m.shape = FxShape.Leaf; m.inward = u.moteInward; m.orbit = u.moteOrbit; m.sizeMin = u.moteSizeMin; m.sizeMax = u.moteSizeMax; m.lifeMin = u.moteLifeMin; m.lifeMax = u.moteLifeMax;
                s.Own(Fx.Emit(FxLayer.CineFront, s.ToPlay(s.charImg, u.acorn), m));
            }
            if (s.At(0.32f, "pulse"))
                for (int i = 0; i < g.team.Length; i++)
                    if (KindsBKit.Standing(g, i)) { s.Own(KindsBKit.CardFrame(i, u.moss, u.pulseLife, u.pulseIntensity, u.pulseThick, 0.03f * Mathf.Abs(i - s.slot))); s.fx.CardGlow(i, u.pulseGlow); }

            if (s.At(0.62f, "release"))
            {
                // shove shockwave along the card row from the caster, then the plates start up
                var foot = s.Card + u.footOffset;
                Fx.Ring(FxLayer.Impact, foot, u.moss, u.ringR0, u.ringR1, u.ringLife, u.ringIntensity, false, 0, u.ringAspect);
                Fx.Glow(FxLayer.Impact, s.CardTop, u.sap, u.glowSize, u.glowLife, u.glowIntensity);
                var dust = Fx.Smoke(u.dust); dust.count = u.dustCount; dust.radius = u.dustRadius; dust.sizeMin = u.dustSizeMin; dust.sizeMax = u.dustSizeMax; dust.lifeMin = u.dustLifeMin; dust.lifeMax = u.dustLifeMax;
                Fx.Emit(FxLayer.Impact, foot, dust);
                s.S.Shake(1, Vector2.down);
                for (int i = 0; i < g.team.Length; i++) if (KindsBKit.Standing(g, i)) { warded.Add(i); BuildPlates(s, i); }
            }
        }

        void BuildPlates(CineShot s, int slot)
        {
            var u = Tuning<ShieldTuning>.I;
            var c = HeroesFx.Card(slot);
            float lag = 0.025f * Mathf.Abs(slot - s.slot);
            for (int k = 0; k < u.plates.Length; k++)
            {
                var pl = u.plates[k];
                var lockAt = c + pl.at;
                var start = c + new Vector2(pl.at.x * u.startSpreadX, -u.startBelow - u.startRowStep * (k % 3));
                float t0 = 0.62f + lag + 0.012f * k, t1 = 0.9f;
                var grp = s.Own(s.S.Group(FxLayer.Impact, start, 9f, null, 0, true));
                var body = KindsBKit.Child(grp.rt, FxShape.Square, Vector2.zero, pl.size, new Color(u.bark.r, u.bark.g, u.bark.b, 0), FxMat.Alpha());
                var grain = KindsBKit.Child(grp.rt, FxShape.Square, Vector2.zero, new Vector2(pl.size.x * u.grainWidth, pl.size.y * u.grainHeight), new Color(u.barkLit.r, u.barkLit.g, u.barkLit.b, 0), FxMat.Alpha(), 0);
                var seam = KindsBKit.Child(grp.rt, FxShape.Glow, Vector2.zero, pl.size * u.seamScale, Fx.Hdr(u.moss, 0), FxMat.Add(u.seamIntensity));
                seam.transform.SetAsFirstSibling();
                var leaf = KindsBKit.Child(grp.rt, FxShape.Leaf, Vector2.zero, Vector2.one * u.leafSize, Fx.Hdr(u.sap, 0), FxMat.Add(u.leafIntensity), 30);
                float spin0 = (k % 2 == 0 ? 1 : -1) * u.spin;
                grp.tick = (it, p) =>
                {
                    float rise = Ease.OutCubic(s.Win(t0, t1));
                    float snap = s.impacted ? s.SinceImpact : -1;
                    var pos = Vector2.LerpUnclamped(start, lockAt, rise);
                    float scale = u.startScale + 0.4f * rise;
                    if (snap >= 0) scale = 1 + u.punch * (1 - Ease.OutCubic(Mathf.Clamp01(snap / 0.12f)));   // lock punch
                    it.rt.anchoredPosition = pos;
                    it.rt.localRotation = Quaternion.Euler(0, 0, pl.rot + spin0 * (1 - rise));
                    it.rt.localScale = Vector3.one * scale;
                    float a = Mathf.Min(1, rise * 3) * (1 - s.Win(1.08f, 1.3f));
                    body.color = new Color(u.bark.r, u.bark.g, u.bark.b, u.bodyAlpha * a);
                    grain.color = new Color(u.barkLit.r, u.barkLit.g, u.barkLit.b, u.grainAlpha * a);
                    float flare = snap >= 0 ? 1 - Ease.OutCubic(Mathf.Clamp01(snap / 0.3f)) : 0;
                    seam.color = Fx.Hdr(Color.Lerp(u.moss, u.sap, flare), a * (u.seamBase + 0.65f * flare));
                    leaf.color = Fx.Hdr(u.sap, a * (u.leafBase + 0.6f * flare));
                };
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<ShieldTuning>.I;
            // the boss: a forest-fill forearm shove, light
            var at = s.Boss;
            Fx.ImpactFrame(u.forest, at, u.sap, s.BossTargets, 1, kit: true);
            s.S.Shake(3, Vector2.up); s.S.HitStop(1); s.S.Punch(at, 0.6f); s.S.PostPulse(0.6f);
            Fx.Glow(FxLayer.Impact, at, u.sap, u.bossGlowSize, u.bossGlowLife, u.bossGlowIntensity);
            Fx.Ring(FxLayer.Impact, at, u.moss, u.bossRingR0, u.bossRingR1, u.bossRingLife, u.bossRingIntensity);
            Fx.Ring(FxLayer.Impact, at + u.lowRingOffset, u.moss, u.bossRingR0, u.lowRingR1, u.lowRingLife, u.lowRingIntensity, false, 0, u.lowRingAspect);
            var chips = Fx.Shards(u.bark, u.barkLit).Count(u.chipCount);
            Fx.Emit(FxLayer.Impact, at, chips);
            var leaves = Fx.Embers(u.moss, u.sap); leaves.shape = FxShape.Leaf; leaves.count = u.leafCount; leaves.radius = u.leafRadius; leaves.spin = u.leafSpin; leaves.sizeMin = u.leafSizeMin; leaves.sizeMax = u.leafSizeMax; leaves.lifeMin = u.leafLifeMin; leaves.lifeMax = u.leafLifeMax;
            Fx.Emit(FxLayer.Impact, at, leaves);

            // the star: every ward locks
            foreach (int i in warded)
            {
                var c = HeroesFx.Card(i);
                float d = 0.025f * Mathf.Abs(i - s.slot);
                s.Own(KindsBKit.CardFrame(i, u.sap, u.lockFrameLife, u.lockFrameIntensity, u.lockFrameThick, d));
                Fx.Glow(FxLayer.Impact, c, u.moss, u.lockGlowSize, u.lockGlowLife, u.lockGlowIntensity, d, u.lockGlowPeak);
                var cl = Fx.Glints(u.sap, u.moss); cl.count = u.glintCount; cl.radius = u.glintRadius; cl.speedMax = u.glintSpeedMax; cl.sizeMin = u.glintSizeMin; cl.sizeMax = u.glintSizeMax;
                Fx.Emit(FxLayer.Impact, c, cl);
                var lv = Fx.Sparks(u.moss, u.sap); lv.shape = FxShape.Leaf; lv.stretch = false; lv.count = u.sparkCount; lv.speedMin = u.sparkSpeedMin; lv.speedMax = u.sparkSpeedMax; lv.gravity = u.sparkGravity; lv.spin = u.sparkSpin; lv.radius = u.sparkRadius; lv.intensity = u.sparkIntensity; lv.sizeMin = u.sparkSizeMin; lv.sizeMax = u.sparkSizeMax;
                Fx.Emit(FxLayer.Impact, c, lv);
                s.fx.CardGlow(i, u.cardGlow);
            }
            Fx.Flash(u.moss, u.flashAlpha);
        }

        public override float ResultShotDelay => 0.15f;
    }
}
