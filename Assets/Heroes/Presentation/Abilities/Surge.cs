using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// surge (Oska Deepfang, Riptide, building). Counts every Tide gem matched in the move that fired it and the next
    /// moves, then hits the boss for each.
    /// Wind-up and cast hit: nukex's, played by a <see cref="Nukex"/> storyboard inside this one (the fang swirl, the
    /// Tide gems throwing teeth into the wave left of the boss, the wave tearing across it), sized by the gems the trigger
    /// match already counted. The cast note says how far the wave has built.
    /// Building (each <c>ramp grow</c>, from <see cref="Ramps"/>): a sea glow and a painted crown of water (tide-splash)
    /// where the wave forms, left of the boss, bigger with every gem counted, and a few painted drops thrown up. The Tide
    /// gems matched on the board wear the same water while the wave builds (BoardLook.Dress).
    /// Payoff (<c>ramp end</c> with gems counted): nukex's wave forms again at full size for the count and tears across the
    /// boss; the big hit's number waits until the wave reaches the boss centre (HeroesFx.BossHit asks
    /// <see cref="TakeWave"/>), with the shake and number backing there. A recast lands the old wave at the
    /// new cast's hit, so then the wave is skipped and its number waits a beat behind the new cast's. Lost (Oska fell): the swell drops.
    /// No text is covered: the pulses sit left of the boss under its name bar, the wave is nukex's.
    /// </summary>
    public sealed class Surge : AbilityFx
    {
        public override string Kind => "surge";
        readonly Nukex wind = new Nukex();

        public override void Begin(CineShot s) => wind.Begin(s);
        public override void Tick(CineShot s) => wind.Tick(s);

        public override void Impact(CineShot s, GameEvent sp)
        {
            wind.Impact(s, sp);
            // nukex shows the cast note itself when its heal is 0 (it always is for surge); a surge with a heal would not
            if (s.sp != null && s.sp.Heal > 0) AbilityNotes.Show(s, sp, late: true);
            if (!s.preview && sp != null && sp.Int("n") > 0) Pulse(sp.Int("n"), sp.Int("cap"));
        }

        public override float ResultShotDelay => 0.2f;

        // ------------------------------------------------------------------ after the cast (Ramps routes the rules' ramp events here)

        static FxStage S => FxStage.I;
        static float lastPulse = -9;
        static int waveSlot = -1; static float waveAt = -9, waveDelay;
        sealed class Landing { public System.Action OnStop; }
        static Landing nextLanding;

        /// <summary>Real seconds from the last wave's start to its tear on the boss (the shots wait this long).</summary>
        public static float LastWaveDelay { get; private set; }

        static Vector2 FormAt(NukexTuning u, SurgeTuning k) => new Vector2(u.frontStart, u.waveBottom) + k.pulseOffset;

        /// <summary>A gem counted: the swell pulses where the wave forms, bigger the nearer the cap.</summary>
        internal static void Grow(HeroesFx fx, GameEvent e) => Pulse(e.Int("n"), e.Int("cap"));

        static void Pulse(int n, int cap)
        {
            if (S == null) return;
            var k = Tuning<SurgeTuning>.I; var u = Tuning<NukexTuning>.I;
            float since = HeroesFx.Now - lastPulse;
            if (since >= 0 && since < k.pulseGap) return;
            lastPulse = HeroesFx.Now;
            float full = Mathf.Clamp01(n / (float)(cap > 0 ? cap : 10));
            float size = Mathf.Lerp(k.pulseSize.x, k.pulseSize.y, full);
            var at = FormAt(u, k);
            if (ElementFx.Live(ElementFx.Water))
            {
                // the water there breaks for every gem, and its drops arc and fall
                ElementFx.WaterAt(new[] { at }, size * k.crownScale, null, false, 0, 0.5f + 0.5f * full); return;
            }
            float life = Mathf.Max(0.05f, k.pulseLife), peak = k.pulseAlpha; Color sea = u.sea, deep = u.deep;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, Vector2.one * size, Fx.Hdr(sea, 0), FxMat.Alpha(), life, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * size * (0.7f + 0.3f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(sea, peak * Ease.Bump(p, 0.2f));
            }, 0, true);
            // the ring: a painted crown of water opening where the wave forms (tide-splash), or the soft painted ring
            var crown = FxArt.Pick("tide-splash", 0);
            if (crown != null)
            {
                float cs = size * k.crownScale, ca = k.crownAlpha;
                S.Sprite(FxLayer.Impact, crown, at, Vector2.one * cs * 0.5f, new Color(1, 1, 1, 0), FxMat.Alpha(1f), life, (it, p) =>
                {
                    it.rt.sizeDelta = Vector2.one * cs * (0.5f + 0.5f * Ease.OutCubic(p));
                    it.img.color = new Color(1, 1, 1, ca * Ease.Bump(p, 0.2f));
                }, 0, true);
            }
            else Fx.ArtRing(FxLayer.Impact, at, Fx.Hdr(deep, 1), k.ringFrom * 0.5f, Mathf.Min(240, size * 0.5f), life * 0.8f, k.ringBright, false, 0, k.ringBright);
            int drops = Mathf.Max(0, k.pulseDrops + n / 2);
            if (drops > 0)
            {
                var b = new FxBurst { count = Scaled(drops), lifeMin = 0.35f, lifeMax = 0.55f, speedMin = 220, speedMax = 480, sizeMin = 12, sizeMax = 22, angle = 90, arc = 70, gravity = 1500, shape = FxShape.Glow, additive = false, intensity = 1f, shrink = false }.Cols(u.shallow, u.foam);
                b.Art("tide-drop", 1f, 2.4f);
                Fx.Emit(FxLayer.Impact, at, b);
            }
        }

        static int Scaled(int n) => S != null && S.feel != null ? Mathf.Max(n > 0 ? 1 : 0, Mathf.RoundToInt(n * S.feel.particleScale)) : n;

        /// <summary>The wave ends: with gems counted it lands on the boss (and its hit waits for it), with none it ebbs.</summary>
        internal static void End(HeroesFx fx, GameEvent e)
        {
            if (S == null || fx == null) return;
            int n = e.Int("n"), slot = e.Int("slot");
            var u = Tuning<NukexTuning>.I; var k = Tuning<SurgeTuning>.I;
            if (n <= 0) { Ebb(u, k); return; }
            // a recast: the old wave lands at the new cast's hit (t 0.9), under the new cutscene. No second wave; its number
            // waits a beat, since big numbers pop at one spot and the new cast's own comes in the same step
            var shot = fx.Cine != null ? fx.Cine.Shot : null;
            if (shot != null && shot.slot == slot && shot.t < 1.2f)
            {
                nextLanding = null;
                waveSlot = slot; waveAt = HeroesFx.Now; waveDelay = Mathf.Max(0.01f, k.recastNumberDelay);
                return;
            }

            float w = Mathf.Clamp01(n / 10f);
            float W = Mathf.Lerp(u.waveWidthMin, u.waveWidthMax, w), H = W * u.waveAspect;
            int claws = Mathf.Clamp(u.clawsMin + n / 2, 1, NukexSig.MaxClaws);
            var g = fx.G; Sprite plate = null;
            if (g != null && slot >= 0 && slot < g.team.Length) { var art = HeroArtLibrary.HeroArt(g.team[slot].Name); plate = art != null ? art.fx : null; }
            var boss = fx.BossCentre;
            Shark(boss, W, H, w, u);
            NukexSig.Sweep(boss, W, H, claws, plate, w, u);

            // when the front reaches the boss centre: x(p) = lerp(start, end, 0.8p + 0.2p^2), solved for p
            float life = Mathf.Max(0.1f, u.sweepLife), endX = 1080 + u.frontExit * W, span = endX - u.frontStart;
            float q = span > 1f ? Mathf.Clamp01((boss.x - u.frontStart) / span) : 0f;
            float p = (-0.8f + Mathf.Sqrt(Mathf.Max(0f, 0.64f + 0.8f * q))) / 0.4f;
            float delay = Mathf.Clamp01(p) * life;
            waveSlot = slot; waveAt = HeroesFx.Now; waveDelay = Mathf.Max(0.01f, delay); LastWaveDelay = waveDelay;

            var landing = nextLanding = new Landing();
            S.After(waveDelay, () =>
            {
                if (S == null || fx == null) return;
                var at = fx.BossCentre;
                S.Shake(n >= 8 ? k.landShake.y : k.landShake.x, Vector2.right);
                S.HitStop(n >= 8 ? 3 : 2);
                landing.OnStop?.Invoke();
                S.PostPulse(0.5f + 0.3f * w);
                Fx.Glow(FxLayer.Impact, at, Fx.Hdr(u.sea, k.landGlowAlpha), k.landGlowSize, 0.45f, 0.9f);
                NukexSig.NumberBacking(at, u);
            }, true);
        }

        /// <summary>The shark of her piece rides in the wave as it lands: its head out of the front, its jaws shut on the boss. Behind the wave's own water.</summary>
        static void Shark(Vector2 boss, float W, float H, float w, NukexTuning u)
        {
            if (S.feel != null && S.feel.reducedMotion) return;
            float endX = 1080 + u.frontExit * W, life = Mathf.Max(0.1f, u.sweepLife), wide = Mathf.Lerp(200, 300, w);
            var it0 = Fx.Flip(FxLayer.Impact, "flip-oska-shark", new Vector2(u.frontStart, u.waveBottom), wide, life, null, 90, 1, 0, false, (it, f, p) =>
            {
                // the sweep's own path, a little ahead of it, in one low leap that peaks on the boss
                float x = Mathf.Lerp(u.frontStart, endX, p * 0.8f + 0.2f * p * p) + W * 0.30f, q = Mathf.Clamp01((x - u.frontStart) / Mathf.Max(1, boss.x + 60 - u.frontStart)), after = Mathf.Max(0, x - boss.x - 60) / 500;
                it.rt.anchoredPosition = new Vector2(x, Mathf.Lerp(u.waveBottom + H * 0.25f, boss.y + 10, Ease.OutQuad(q)) - 260 * after * after); it.rt.localRotation = Quaternion.Euler(0, 0, 90 + 26 * (1 - q) - 48 * Mathf.Clamp01(after));
                f.Rate = 1; f.Show(5 * Ease.InQuad(q)); f.color = new Color(1, 1, 1, Ease.Win(p, 0, 0.08f) * (1 - Ease.Win(after, 0.35f, 0.95f)));
            });
            if (it0 != null) it0.rt.pivot = new Vector2(0.5f, 0.115f);
        }

        /// <summary>
        /// HeroesFx.BossHit asks this for every boss hit: the real seconds to hold a surge wave's own hit (the big hit from
        /// the caster's slot straight after its ramp end), or 0 for any other hit. A hold is used once.
        /// </summary>
        public static float TakeWave(GameEvent e, System.Action onStop = null)
        {
            if (waveSlot < 0 || e == null) return 0;
            float since = HeroesFx.Now - waveAt;
            if (since < 0 || since > 0.5f) { waveSlot = -1; nextLanding = null; return 0; }
            if (!e.Bool("big") || e.Int("slot") != waveSlot) return 0;
            waveSlot = -1;
            if (nextLanding != null) nextLanding.OnStop = onStop;
            nextLanding = null;
            return waveDelay;
        }

        /// <summary>A wave with no gems ebbs where it formed: a faint glow and a few drops falling.</summary>
        static void Ebb(NukexTuning u, SurgeTuning k)
        {
            var at = FormAt(u, k);
            Fx.Glow(FxLayer.Impact, at, Fx.Hdr(u.sea, k.lostGlowAlpha), k.lostGlowSize, 0.4f, 0.9f);
            var b = new FxBurst { count = Scaled(k.lostDrops), lifeMin = 0.4f, lifeMax = 0.7f, speedMin = 40, speedMax = 160, sizeMin = 10, sizeMax = 18, radius = 60, angle = -90, arc = 60, gravity = 1400, shape = FxShape.Glow, additive = false, intensity = 1f, shrink = false }.Cols(u.sea, u.shallow);
            b.Art("tide-drop", 1f, 2.4f);
            Fx.Emit(FxLayer.Impact, at, b);
        }

        /// <summary>Oska fell before the wave landed: it drops back where it formed.</summary>
        internal static void Lost(HeroesFx fx, GameEvent e)
        {
            if (S == null) return;
            Ebb(Tuning<NukexTuning>.I, Tuning<SurgeTuning>.I);
        }
    }
}
