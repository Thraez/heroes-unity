using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// siphon (Pell Shoreling, Siphon). Storyboard section 4, FAST column: a thin water thread beads up at the reed pipe
    /// and wavers out toward the boss; at the cut the pipe jabs, a fast cyan needle pierces the boss with the thread
    /// trailing behind it; IF 1 in navy with cyan strokes, S5, H2, a droplet splash; then the thread reverses and life
    /// streams flow from the wound down to every living card, landing as green heal motes and a card glow.
    /// </summary>
    public sealed class Siphon : AbilityFx
    {
        public override string Kind => "siphon";
        FxItem needle;

        static Vector2 Curve(Vector2 a, Vector2 b, float bend, float u)
        {
            var mid = (a + b) / 2 + Vector2.Perpendicular((b - a).normalized) * bend;
            return Vector2.Lerp(Vector2.Lerp(a, mid, u), Vector2.Lerp(mid, b, u), u);
        }

        public override void Begin(CineShot s)
        {
            // the thread: a chain of beads that grows out of the pipe toward the boss, wavering like a stream
            var u = Tuning<SiphonTuning>.I;
            var host = s.charImg;
            for (int i = 0; i < u.beads; i++)
            {
                int n = i; float along = (float)i / (u.beads - 1);
                s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 30, Fx.Hdr(u.water, 0), FxMat.Add(u.beadIntensity), 9f, (it, p) =>
                {
                    var a = host != null ? s.ToPlay(host, u.pipe) : s.CardTop;
                    if (s.t >= 0.62f) a = s.CardTop + u.fromOffset;
                    var b = s.Boss;
                    float reach = s.t < 0.62f ? u.windupReach * Ease.OutCubic(s.Win(0.18f, 0.58f)) : Ease.OutCubic(s.Win(0.62f, 0.86f));
                    // every bead sits at its share of the reached length, so the thread grows out of the pipe
                    float show = reach > 0.01f ? 1 : 0;
                    float wave = Mathf.Sin(s.t * 18f - n * 0.8f) * u.waveAmp * (1 - along * 0.5f);
                    it.rt.anchoredPosition = Curve(a, b, u.bend + wave, along * reach);
                    float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, 0.02f, 0.1f) : 1;
                    float twinkle = 0.7f + 0.3f * Mathf.Sin(s.t * 25f + n);
                    it.rt.sizeDelta = Vector2.one * (u.beadSizeBase + u.beadSizeTwinkle * twinkle);
                    it.img.color = Fx.Hdr(Color.Lerp(u.water, u.foam, twinkle * 0.5f), u.beadAlpha * show * fade);
                }, 0, true));
            }
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<SiphonTuning>.I;
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.charImg != null && s.At(0.2f, "bead"))
            {
                var at = s.ToPlay(s.charImg, u.pipe);
                var m = Fx.Motes(u.water, u.foam); m.count = u.moteCount; m.inward = u.moteInward; m.orbit = u.moteOrbit; m.lifeMin = u.moteLifeMin; m.lifeMax = u.moteLifeMax; m.sizeMin = u.moteSizeMin; m.sizeMax = u.moteSizeMax;
                s.Own(Fx.Emit(FxLayer.CineFront, at, m));
                s.Own(Fx.Glow(FxLayer.CineFront, at, u.foam, u.pipeGlowSize, u.pipeGlowLife, u.pipeGlowIntensity, 0, u.pipeGlowPeak));
            }
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.water * u.vignetteDim, s.Win(0.15f, 0.5f));

            if (s.At(0.62f, "release"))
            {
                // the jab: a thin fast needle, straight, no arc
                var from = s.CardTop + u.fromOffset;
                Fx.Glow(FxLayer.Impact, from, u.foam, u.jabGlowSize, u.jabGlowLife, u.jabGlowIntensity);
                Fx.Ring(FxLayer.Impact, from, u.water, u.jabRingR0, u.jabRingR1, u.jabRingLife, u.jabRingIntensity, true);
                needle = s.Own(Fx.Bolt(FxLayer.Impact, from, s.Boss, u.foam, u.needleLife, u.needleWidth, 0, null, FxShape.Spark, u.needleIntensity, 12, 0, true, true));
                s.S.Shake(1, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<SiphonTuning>.I;
            if (needle != null && needle.Alive) Object.Destroy(needle.go);
            var at = s.Boss;
            Fx.ImpactFrame(s.shadow, at, u.water, s.BossTargets, 1, kit: true);
            s.S.Shake(5, Vector2.up);
            s.S.HitStop(2);
            s.S.Punch(at, 0.9f);
            s.S.PostPulse(0.7f);

            Fx.Glow(FxLayer.Impact, at, u.foam, u.glowSize, u.glowLife, u.glowIntensity, 0, u.glowPeak);
            Fx.Ring(FxLayer.Impact, at, u.water, u.ringR0, u.ringR1, u.ringLife, u.ringIntensity);
            Fx.Ring(FxLayer.Impact, at, u.foam, u.foamRingR0, u.foamRingR1, u.ringLife, u.ringIntensity, true, 0.05f);
            var splash = new FxBurst { count = u.splashCount, lifeMin = u.splashLifeMin, lifeMax = u.splashLifeMax, speedMin = u.splashSpeedMin, speedMax = u.splashSpeedMax, sizeMin = u.splashSizeMin, sizeMax = u.splashSizeMax, gravity = u.splashGravity, drag = u.splashDrag, shape = FxShape.Dot, intensity = u.splashIntensity }.Cols(u.foam, u.water);
            Fx.Emit(FxLayer.Impact, at, splash);

            // result: life streams from the wound to each living card, a little staggered left to right
            var team = s.G.team;
            for (int i = 0; i < team.Length; i++)
            {
                if (team[i].Hp <= 0) continue;
                int slot = i;
                // hold the bar (and its + number) until this card's stream lands
                if (s.fx != null) s.fx.HoldHero(slot, 0.27f + 0.03f * Mathf.Abs(slot - s.slot));
                var to = HeroesFx.CardTop(slot) + u.landOffset;
                float d0 = 0.05f + 0.03f * Mathf.Abs(slot - s.slot);
                float bend = (to.x < at.x ? 1 : -1) * u.streamBend;
                for (int k = 0; k < 3; k++)
                {
                    float delay = d0 + k * 0.035f;
                    bool lead = k == 0;
                    var wound = at + new Vector2(Fx.Rand(-u.woundSpreadX, u.woundSpreadX), Fx.Rand(u.woundSpreadYMin, 0));
                    Fx.Bolt(FxLayer.Impact, wound, to, k == 1 ? u.water : u.life, u.streamLife, lead ? u.streamLeadWidth : u.streamWidth, bend, lead ? () =>
                    {
                        Fx.Glow(FxLayer.Impact, to, u.life, u.landGlowSize, u.landGlowLife, u.landGlowIntensity);
                        Fx.Ring(FxLayer.Impact, to, u.life, u.landRingR0, u.landRingR1, u.landRingLife, u.landRingIntensity, true);
                        var motes = Fx.Embers(u.life, u.foam); motes.count = u.healCount; motes.radius = u.healRadius; motes.gravity = u.healGravity; motes.lifeMin = u.healLifeMin; motes.lifeMax = u.healLifeMax;
                        Fx.Emit(FxLayer.Impact, to, motes);
                        if (s.fx != null) s.fx.CardGlow(slot, u.cardGlow);
                    } : (System.Action)null, FxShape.Glow, u.streamIntensity, 7, delay, false, true);
                }
            }
            Fx.Flash(u.water, u.flashAlpha);
        }
    }
}
