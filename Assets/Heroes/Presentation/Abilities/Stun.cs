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
    /// Part 10 payoff (StunSig): after the band her brass mirror shield rises over her card and flashes, one hard
    /// sun-gold beam snaps from it into the boss's eyes, where a turning gold ray burst grows to the hit. At the hit the
    /// burst flares, gold rays fly off the eyes, and small suns start circling the boss's head, one per move gained;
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

        public override void Tick(CineShot s)
        {
            var u = Tuning<StunTuning>.I;
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.gold * u.vignetteDim, s.Win(0.15f, 0.55f));
            if (s.charImg != null && s.At(0.4f, "glint"))
            {
                var gl = Fx.Glints(u.white, u.gold); gl.intensity = u.bandGlintIntensity;
                s.Own(Fx.Emit(FxLayer.CineFront, s.ToPlay(s.charImg, u.mirror), gl));
            }

            // the payoff (StunSig): her mirror shield rises over her card as the band closes, then one hard beam
            if (s.At(0.56f, "shield"))
            {
                eyes = new StunSig.EyeFinder(s.fx, u);
                s.Own(StunSig.Shield(s, eyes, u));
            }
            if (s.At(0.62f, "release"))
            {
                if (eyes == null) eyes = new StunSig.EyeFinder(s.fx, u);
                s.Own(StunSig.Beam(s, eyes, u));
                s.Own(StunSig.Glare(s, eyes, u));
                s.S.Shake(2, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<StunTuning>.I;
            if (eyes == null) eyes = new StunSig.EyeFinder(s.fx, u);
            var at = s.Boss;
            var eye = eyes.At;
            Fx.ImpactFrame(s.shadow, eye, u.sunGold, s.BossTargets, 2, kit: true);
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
            Fx.Glow(FxLayer.Impact, eye, Fx.Hdr(u.sunGold, u.impactGlowAlpha), u.impactGlowSize, u.impactGlowLife, u.impactGlowIntensity, 0, 0.1f);
            StunSig.SunRays(eye, u);
            StunSig.Wash(eyes, u);
            var gl = Fx.Glints(u.sunCream, u.sunGold); gl.intensity = u.glintIntensity; gl.count = u.glintCount; gl.sizeMin = 36; gl.sizeMax = 64;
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
