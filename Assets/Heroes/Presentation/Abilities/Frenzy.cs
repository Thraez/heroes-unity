using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// frenzy (Sola Brightstep, Quickstep). Storyboard section 7, FAST column, airy not heavy: two gold ribbons whirl
    /// round her card while stuttering afterimages of the card blur sideways, and the world drains of colour. At the cut
    /// the colour comes back, a burst of sun rays fires from her card and three ribbons (gold, coral, amber) sweep across
    /// the board and wrap its edge, while a clock ring of 24 beads winds itself round the board (FrenzySig, part 9 H4).
    /// Impact: time stops. A one-beat gold frame on the boss, the boss holds as a pale frozen silhouette, her painted
    /// clock plate slams over the board and stops, a thin gold clock hand sweeps one full turn and stops at twelve,
    /// every bead flares, a wave of small glints runs over the gems, and each standing card throws faint gold afterimages
    /// to the side. The big rings are soft gold at low alpha, never white. S4, H1.
    /// Then the Rush rim takes over the board edge for as long as Rush lasts (FrenzySig.StartRim).
    /// </summary>
    public sealed class Frenzy : AbilityFx
    {
        public override string Kind => "frenzy";

        public override void Begin(CineShot s)
        {
            var u = Tuning<FrenzyTuning>.I; Color Gold = u.gold, Pale = u.pale;
            var c = s.Card;
            // stuttering afterimages of her card: gold ghost plates that snap side to side
            for (int i = 0; i < u.ghostCount; i++)
            {
                int k = i;
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), c, KindsBKit.GlowSize, Fx.Hdr(Gold, 0), FxMat.Add(1.6f), 9f, (it, p) =>
                {
                    float on = s.Win(0.15f, 0.3f) * (1 - s.Win(0.6f, 0.66f));
                    int step = Mathf.FloorToInt(s.t * 30f);                     // jumps every two frames, not smooth
                    float dx = ((step + k) % 3 - 1) * (u.ghostShift + u.ghostShiftStep * k);
                    it.rt.anchoredPosition = c + new Vector2(dx, 0);
                    it.img.color = Fx.Hdr(Gold, on * (u.ghostAlpha - u.ghostAlphaStep * k));
                }, 0, true));
            }
            // two ribbons whirling round the card
            for (int i = 0; i < 2; i++)
            {
                float ph = i * Mathf.PI;
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), c, u.ribbonSize, Fx.Hdr(Gold, 0), FxMat.Add(2.6f), 9f, (it, p) =>
                {
                    float on = Ease.OutCubic(s.Win(0.12f, 0.3f)) * (1 - s.Win(0.6f, 0.66f));
                    float ang = s.t * u.ribbonSpin + ph;
                    var off = new Vector2(Mathf.Cos(ang) * u.ribbonRadiusX, Mathf.Sin(ang) * u.ribbonRadiusY);
                    it.rt.anchoredPosition = c + off;
                    it.rt.localRotation = Quaternion.Euler(0, 0, ang * Mathf.Rad2Deg + 90);
                    it.img.color = Fx.Hdr(Color.Lerp(Gold, Pale, 0.5f + 0.5f * Mathf.Sin(ang)), on);
                }, 0, true));
            }
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<FrenzyTuning>.I;
            // the world drains of colour into the stop, then seeps back
            // the drain lifts at the release, so the gold payoff is not greyed by the post effect
            if (!s.impacted) s.S.saturationHold = u.drainBefore * s.Win(0.15f, 0.6f) * (1 - s.Win(0.62f, 0.7f));
            else s.S.saturationHold = s.t < 1.28f ? u.drainAfter * (1 - Ease.InOutSine(Mathf.Clamp01(s.SinceImpact / 0.35f))) : 0;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.goldFill, s.Win(0.12f, 0.45f));

            if (s.At(0.62f, "release"))
            {
                // small and at brightness 1: a 320 px glow at 3 burned her name and HP to white
                Fx.Glow(FxLayer.Impact, s.CardTop, Fx.Hdr(u.amber, u.releaseGlowAlpha), u.releaseGlowSize, 0.2f, u.releaseGlowBright);
                Fx.Ring(FxLayer.Impact, s.CardTop, u.sunGold, u.releaseRingFrom, u.releaseRingTo, 0.25f, u.releaseRingBright, true);
                FrenzySig.SunBurst(s, s.CardTop);
                FrenzySig.Ribbons(s, s.CardTop);
                BuildClock(s);
            }
        }

        void BuildClock(CineShot s)
        {
            var u = Tuning<FrenzyTuning>.I; Color Gold = u.sunGold, Soft = u.softGold;
            Vector2 BoardC = u.boardCentre; float ClockR = u.clockRadius; int Beads = u.beads;
            // 24 beads light one by one round the board, clockwise from twelve, as the clock winds to the impact
            for (int i = 0; i < Beads; i++)
            {
                float ang = 90 - i * 360f / Beads;
                var at = BoardC + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * ClockR;
                float t0 = 0.62f + 0.26f * i / Beads; bool major = i % 6 == 0;
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(major ? FxShape.Star : FxShape.Dot), at, Vector2.one * 10, Fx.Hdr(Gold, 0), FxMat.Add(major ? 1.8f : 1.5f), 9f, (it, p) =>
                {
                    float on = Ease.OutBack(s.Win(t0, t0 + 0.06f), 2f);
                    float flare = s.impacted ? 1 - Ease.OutCubic(Mathf.Clamp01(s.SinceImpact / 0.3f)) : 0;
                    float fade = 1 - s.Win(1.12f, 1.3f);
                    float size = (major ? u.majorBeadSize : u.beadSize) * on * (1 + u.beadFlare * flare);
                    it.rt.sizeDelta = Vector2.one * Mathf.Max(0, size);
                    it.img.color = Fx.Hdr(Color.Lerp(Gold, Soft, flare), Mathf.Clamp01(on) * fade);
                }, 0, true));
            }
            // the faint dial ring under the beads: soft gold, never past ringSoftAlpha, so it is light and not a white circle
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.RingThin), BoardC, Vector2.one * ClockR * u.dialScale, Fx.Hdr(Soft, 0), FxMat.Add(1f), 9f, (it, p) =>
            {
                float on = s.Win(0.62f, 0.8f) * (1 - s.Win(1.12f, 1.3f));
                float flare = s.impacted ? 1 - Ease.OutCubic(Mathf.Clamp01(s.SinceImpact / 0.3f)) : 0;
                it.img.color = Fx.Hdr(Soft, on * Mathf.Min(u.ringSoftAlpha, u.dialAlpha + u.dialFlareAlpha * flare));
            }, 0, true));
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<FrenzyTuning>.I; Color Gold = u.gold, Pale = u.pale;
            Color Frost = u.frost; Vector2 BoardC = u.boardCentre; float ClockR = u.clockRadius;
            var at = s.Boss;
            // time stops: a gold beat on the boss, then the boss holds as a pale frozen silhouette (no full-screen flash:
            // the impact frame is the only one, part 9 rule)
            Fx.ImpactFrame(u.goldFill, at, Pale, s.BossTargets, 1, false, 0.6f, kit: true);
            s.S.Shake(u.impactShake, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.6f);
            // the ring on the boss is soft gold at ringSoftAlpha (it was a pale 840 px circle that read as white)
            Fx.Ring(FxLayer.Impact, at, Fx.Hdr(u.softGold, u.ringSoftAlpha), u.impactRingFrom, u.impactRingTo, 0.35f, 1f, true);
            Fx.Glow(FxLayer.Impact, at, Gold, u.impactGlowSize, 0.3f, 2.5f);
            var targets = s.BossTargets;
            if (targets != null)
            {
                var frost = s.S.Group(FxLayer.Impact, Vector2.zero, 0.42f, null, 0.03f, true);
                frost.rt.anchorMin = frost.rt.anchorMax = Vector2.zero; frost.rt.pivot = Vector2.zero;
                foreach (var t in targets) Fx.Silhouette(t, FxLayer.Impact, new Color(Frost.r, Frost.g, Frost.b, u.frostAlpha), frost.rt, u.frostScale);
                var imgs = frost.go.GetComponentsInChildren<Image>(true);
                frost.tick = (it, p) => { foreach (var im in imgs) if (im != null) im.color = new Color(Frost.r, Frost.g, Frost.b, u.frostFadeAlpha * (1 - Ease.InQuad(p))); };
                s.Own(frost);
            }

            // the clock hand: one fast sweep and a hard stop at twelve. A thin gold hand, a small soft gold glow at the pin
            // and a faint soft gold ring: nothing white over the gems
            Color HandCol = u.sunGold;
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), BoardC, new Vector2(ClockR * u.handLength, u.handWidth), Fx.Hdr(HandCol, 0), FxMat.Add(u.handBright), 0.42f, (it, p) =>
            {
                it.rt.pivot = new Vector2(0, 0.5f);
                float sweep = Ease.OutCubic(Ease.Win(p, 0, 0.45f));
                it.rt.localRotation = Quaternion.Euler(0, 0, 90 - 360 * (1 - sweep));
                it.img.color = Fx.Hdr(HandCol, 1 - Ease.InQuad(Ease.Win(p, 0.5f, 1)));
            }, 0, true));
            Fx.Glow(FxLayer.Impact, BoardC, Fx.Hdr(u.softGold, u.handGlowAlpha), u.handGlowSize, 0.3f, 1f);
            Fx.Ring(FxLayer.Impact, BoardC, Fx.Hdr(u.softGold, u.ringSoftAlpha), ClockR * u.handRingFrom, ClockR * u.handRingTo, 0.35f, 1f, true);

            // the signature: her painted clock stops over the board, the gems glint, and the Rush rim takes the board edge
            FrenzySig.Plate(s);
            FrenzySig.Glints(s, s.CardTop);
            FrenzySig.StartRim(s.fx, s.slot, s.preview);

            // the star: every standing card throws gold afterimages, free to move
            var g = s.G;
            for (int i = 0; i < g.team.Length; i++)
            {
                if (!KindsBKit.Standing(g, i)) continue;
                var c = HeroesFx.Card(i);
                float d = u.slotDelay * Mathf.Abs(i - s.slot);
                for (int q = 1; q <= u.afterCount; q++)
                {
                    float off = q * u.stepOut;
                    // low alpha and brightness: three flat card sized plates add up, and at 0.32 and Add 1.8 they turned the
                    // whole card row cream
                    s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), c, KindsBKit.GlowSize, Fx.Hdr(u.sunGold, 0), FxMat.Add(u.afterBright), 0.36f, (it, p) =>
                    {
                        float k = Ease.OutCubic(p);
                        it.rt.anchoredPosition = c + new Vector2(-off * k, 0);
                        it.img.color = Fx.Hdr(u.sunGold, Mathf.Max(0, u.afterAlpha - u.afterAlphaStep * off / Mathf.Max(0.01f, u.stepOut)) * (1 - Ease.InQuad(p)));
                    }, d + u.afterDelay * q, true);
                }
                s.Own(KindsBKit.CardFrame(i, u.sunGold, u.frameAlpha, u.afterBright, 6, d));
                var streak = Fx.Sparks(u.softGold, u.sunGold); streak.count = u.streakCount; streak.angle = u.streakAngle; streak.arc = u.streakArc; streak.gravity = 0; streak.speedMin = u.streakSpeedMin; streak.speedMax = u.streakSpeedMax; streak.radius = u.streakRadius; streak.lifeMin = u.streakLifeMin; streak.lifeMax = u.streakLifeMax;
                Fx.Emit(FxLayer.Impact, c, streak);
                s.fx.CardGlow(i, 0.5f);
            }
        }

        public override float ResultShotDelay => 0.12f;
    }
}
