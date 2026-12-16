using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// stun (Dawn Kestrel, Glare). There is one mirror: the shield she holds. Sunlight gathers on it and a painted flare
    /// opens on its face; at the cut (0.62) a beam of light runs from it up to the boss's eyes, led by a flare, and reaches
    /// them at the hit. Impact (0.9): one painted mark on the eyes, S4, H2, and the boss reels back. Result (StunSig): small
    /// suns circle the boss's head, one per move gained;
    /// they stay until those moves are spent. The "+N MOVES" chip flies into the next-attack line once the HUD shows it
    /// again, and the line gets gold glints and a gold underline.
    /// </summary>
    public sealed class Stun : AbilityFx
    {
        public override string Kind => "stun";
        StunSig.EyeFinder eyes;

        /// <summary>Effect seconds since the gold sweep and number pop on the next-attack line started, or -1 when none
        /// is running. Read only by the capture test (Part10Stun), so it can shoot the line at the payoff's peak.</summary>
        public static float LinePayoffAge { get; internal set; } = -1;
        /// <summary>The move number the line payoff popped ("3" for "in 3 moves"), or null when the line had no such
        /// phrase. For the capture test.</summary>
        public static string LinePayoffNumber { get; internal set; }

        public override void Begin(CineShot s)
        {
            eyes = null;   // one instance plays every Glare; the boss may have changed since the last
            LinePayoffAge = -1; LinePayoffNumber = null;
            // the sun catches in the shield she holds: one painted flare that opens on its face and turns slowly
            var u = Tuning<StunTuning>.I; var sp = FxArt.Pick("sun-flare"); bool calm = s.Calm;
            if (s.charImg == null || sp == null) return;
            s.Own(s.S.Sprite(FxLayer.CineFront, sp, s.Prop("mirror"), Vector2.one * 10, new Color(1, 1, 1, 0), FxMat.Add(1.1f), 9f, (it, p) =>
            {
                float k = Ease.InQuad(s.Win(0.26f, 0.6f));
                it.rt.anchoredPosition = s.Prop("mirror");
                it.rt.localRotation = Quaternion.Euler(0, 0, calm ? 0 : s.t * 60f);
                it.rt.sizeDelta = Vector2.one * Mathf.Lerp(calm ? u.mirrorFlare.y : u.mirrorFlare.x, u.mirrorFlare.y, k);
                it.img.color = new Color(1, 1, 1, k * (1 - s.Win(0.6f, 0.64f)));
            }, 0, true));
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<StunTuning>.I;
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.gold * u.vignetteDim, s.Win(0.15f, 0.55f));
            if (s.At(0.62f, "release"))
            {
                if (eyes == null) eyes = new StunSig.EyeFinder(s.fx, u);
                s.Own(StunSig.Beam(s, eyes, u));
                s.Own(StunSig.Glare(s, eyes, u));
                BandShot.Throw(s, Tuning<BandShotTuning>.I.dawn, s.Launch, eyes.At, 0.62f, 0.9f);   // the light runs up the beam
                s.S.Shake(2, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<StunTuning>.I;
            if (eyes == null) eyes = new StunSig.EyeFinder(s.fx, u);
            var at = s.Boss;
            var eye = eyes.At;
            BandShot.Mark(s, Tuning<BandShotTuning>.I.dawn, eye, BandShot.Arrive(s.Launch, eye, 0), HeroHits.Looks.dawn);
            s.S.Shake(4, Vector2.up);
            s.S.HitStop(2);
            s.S.Punch(eye, 0.8f);
            s.S.PostPulse(1f);
            // the boss reels: rocks back hard and wobbles off-balance
            var view = s.fx != null && s.fx.Boss != null ? s.fx.Boss.View : null;
            if (view != null)
            {
                view.Key(new BossPose { dy = 26, rot = 9, sx = -0.04f, sy = 0.05f }, 0.06f, 0.08f, 0.18f);
                view.Key(new BossPose { rot = -6, dx = -10 }, 0.1f, 0.04f, 0.2f, 0.26f);
            }

            // sun light off the eyes: a soft gold glow, gold rays and a few pale glints, all kept off the name bar
            if (!ElementFx.Live(ElementFx.Light)) Fx.Glow(FxLayer.Impact, eye, Fx.Hdr(u.sunGold, u.impactGlowAlpha), u.impactGlowSize, u.impactGlowLife, u.impactGlowIntensity, 0, 0.1f);
            var gl = Fx.Glints(u.sunCream, u.sunGold); gl.intensity = u.glintIntensity; gl.count = u.glintCount; gl.sizeMin = 36; gl.sizeMax = 64; gl.Art("sun-glint", 1.2f, 1.3f);
            Fx.Emit(FxLayer.Impact, eye, gl);
            if (!s.preview) StunSig.NumberBacking(at, u);   // a Lab preview pops no number

            // result: the dazed suns circle its head (one per move gained), and the +N MOVES chip flies into the
            // next-attack line once the HUD shows it again
            int pow = Mathf.Max(1, Mathf.RoundToInt((float)s.sp.Pow));
            StunSig.DazeOrbit(s, eyes, pow, u);
            StunSig.MovesChip(s, pow, u);
            Fx.Flash(u.sunGold, u.hitFlashAlpha);
        }
    }
}
