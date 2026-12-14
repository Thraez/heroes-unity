using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// frenzy (Sola Brightstep, Quickstep). Storyboard section 7, FAST column, airy not heavy: two gold ribbons whirl
    /// round her card while stuttering afterimages of the card blur sideways, and the world drains of colour. At the cut
    /// golden speed lines start streaking across the board and a clock ring of 24 beads winds itself round the board.
    /// Impact: time stops. A white pop and a one-beat gold frame on the boss, the boss holds as a pale frozen silhouette,
    /// the clock hand sweeps one full turn and stops at twelve, every bead flares, and each standing card throws gold
    /// afterimages to the side (they move free now). S2, H1. Colour seeps back over the aftermath.
    /// </summary>
    public sealed class Frenzy : AbilityFx
    {
        public override string Kind => "frenzy";
        static readonly Color Gold = new Color(1f, 0.82f, 0.3f);
        static readonly Color Pale = new Color(1f, 0.96f, 0.8f);
        static readonly Color Amber = new Color(1f, 0.6f, 0.18f);
        static readonly Color Frost = new Color(0.78f, 0.84f, 0.95f);
        static readonly Vector2 BoardC = new Vector2(540, 1100);
        const float ClockR = 540;
        const int Beads = 24;

        public override void Begin(CineShot s)
        {
            var c = s.Card;
            // stuttering afterimages of her card: gold ghost plates that snap side to side
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                s.Own(s.S.Sprite(FxLayer.Impact, null, c, KindsBKit.CardSize, Fx.Hdr(Gold, 0), FxMat.Add(1.6f), 9f, (it, p) =>
                {
                    float on = s.Win(0.15f, 0.3f) * (1 - s.Win(0.6f, 0.66f));
                    int step = Mathf.FloorToInt(s.t * 30f);                     // jumps every two frames, not smooth
                    float dx = ((step + k) % 3 - 1) * (30 + 18 * k);
                    it.rt.anchoredPosition = c + new Vector2(dx, 0);
                    it.img.color = Fx.Hdr(Gold, on * (0.22f - 0.05f * k));
                }, 0, true));
            }
            // two ribbons whirling round the card
            for (int i = 0; i < 2; i++)
            {
                float ph = i * Mathf.PI;
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), c, new Vector2(260, 90), Fx.Hdr(Gold, 0), FxMat.Add(2.6f), 9f, (it, p) =>
                {
                    float on = Ease.OutCubic(s.Win(0.12f, 0.3f)) * (1 - s.Win(0.6f, 0.66f));
                    float ang = s.t * 14f + ph;
                    var off = new Vector2(Mathf.Cos(ang) * 130, Mathf.Sin(ang) * 230);
                    it.rt.anchoredPosition = c + off;
                    it.rt.localRotation = Quaternion.Euler(0, 0, ang * Mathf.Rad2Deg + 90);
                    it.img.color = Fx.Hdr(Color.Lerp(Gold, Pale, 0.5f + 0.5f * Mathf.Sin(ang)), on);
                }, 0, true));
            }
        }

        public override void Tick(CineShot s)
        {
            // the world drains of colour into the stop, then seeps back
            if (!s.impacted) s.S.saturationHold = -50f * s.Win(0.15f, 0.6f);
            else s.S.saturationHold = s.t < 1.28f ? -75f * (1 - Ease.InOutSine(Mathf.Clamp01(s.SinceImpact / 0.35f))) : 0;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, new Color(0.29f, 0.2f, 0.06f), s.Win(0.12f, 0.45f));

            if (s.At(0.62f, "release"))
            {
                Fx.Glow(FxLayer.Impact, s.CardTop, Pale, 320, 0.2f, 3f);
                Fx.Ring(FxLayer.Impact, s.CardTop, Gold, 30, 240, 0.25f, 3f, true);
                BuildClock(s);
                BuildSpeedLines(s);
            }
        }

        void BuildClock(CineShot s)
        {
            // 24 beads light one by one round the board, clockwise from twelve, as the clock winds to the impact
            for (int i = 0; i < Beads; i++)
            {
                float ang = 90 - i * 360f / Beads;
                var at = BoardC + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * ClockR;
                float t0 = 0.62f + 0.26f * i / Beads; bool major = i % 6 == 0;
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(major ? FxShape.Star : FxShape.Dot), at, Vector2.one * 10, Fx.Hdr(Gold, 0), FxMat.Add(major ? 3.2f : 2.4f), 9f, (it, p) =>
                {
                    float on = Ease.OutBack(s.Win(t0, t0 + 0.06f), 2f);
                    float flare = s.impacted ? 1 - Ease.OutCubic(Mathf.Clamp01(s.SinceImpact / 0.3f)) : 0;
                    float fade = 1 - s.Win(1.12f, 1.3f);
                    float size = (major ? 46 : 20) * on * (1 + 0.8f * flare);
                    it.rt.sizeDelta = Vector2.one * Mathf.Max(0, size);
                    it.img.color = Fx.Hdr(Color.Lerp(Gold, Pale, flare), Mathf.Clamp01(on) * fade);
                }, 0, true));
            }
            // the faint dial ring under the beads
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.RingThin), BoardC, Vector2.one * ClockR * 2.05f, Fx.Hdr(Gold, 0), FxMat.Add(1.8f), 9f, (it, p) =>
            {
                float on = s.Win(0.62f, 0.8f) * (1 - s.Win(1.12f, 1.3f));
                float flare = s.impacted ? 1 - Ease.OutCubic(Mathf.Clamp01(s.SinceImpact / 0.3f)) : 0;
                it.img.color = Fx.Hdr(Gold, on * (0.35f + 0.65f * flare));
            }, 0, true));
        }

        void BuildSpeedLines(CineShot s)
        {
            // gold streaks racing across the board right to left, each looping, till the aftermath ends
            for (int i = 0; i < 14; i++)
            {
                float y = 640 + i * 68 + Fx.Rand(-20, 20);
                float spd = Fx.Rand(2600, 3800), len = Fx.Rand(260, 520), ph = Fx.Rand(0, 1);
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), new Vector2(1300, y), new Vector2(len, 12), Fx.Hdr(Gold, 0), FxMat.Add(2.4f), 9f, (it, p) =>
                {
                    float run = (s.t - 0.62f) * spd / 1600f + ph;                // laps of a 1600 px track
                    float x = 1300 - (run - Mathf.Floor(run)) * 1600;
                    it.rt.anchoredPosition = new Vector2(x, y);
                    it.rt.localRotation = Quaternion.Euler(0, 0, 180);              // tip leading to the left
                    float on = s.Win(0.62f, 0.7f) * (1 - s.Win(1.1f, 1.28f));
                    float stop = s.impacted ? 1 + 1.2f * (1 - Mathf.Clamp01(s.SinceImpact / 0.2f)) : 1;
                    it.img.color = Fx.Hdr(Color.Lerp(Gold, Pale, 0.3f), on * 0.6f * Mathf.Min(1.4f, stop));
                }, 0, true));
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var at = s.Boss;
            // time stops: white pop, a gold beat on the boss, then the boss holds as a pale frozen silhouette
            Fx.Flash(Pale, 0.3f, 0.12f);
            Fx.ImpactFrame(new Color(0.29f, 0.2f, 0.06f), at, Pale, s.BossTargets, 1, false, 0.6f, kit: true);
            s.S.Shake(2, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.6f);
            Fx.Ring(FxLayer.Impact, at, Pale, 50, 420, 0.35f, 3f, true);
            Fx.Glow(FxLayer.Impact, at, Gold, 480, 0.3f, 2.5f);
            var targets = s.BossTargets;
            if (targets != null)
            {
                var frost = s.S.Group(FxLayer.Impact, Vector2.zero, 0.42f, null, 0.03f, true);
                frost.rt.anchorMin = frost.rt.anchorMax = Vector2.zero; frost.rt.pivot = Vector2.zero;
                foreach (var t in targets) Fx.Silhouette(t, FxLayer.Impact, new Color(Frost.r, Frost.g, Frost.b, 0.5f), frost.rt, 1.2f);
                var imgs = frost.go.GetComponentsInChildren<Image>(true);
                frost.tick = (it, p) => { foreach (var im in imgs) if (im != null) im.color = new Color(Frost.r, Frost.g, Frost.b, 0.55f * (1 - Ease.InQuad(p))); };
                s.Own(frost);
            }

            // the clock hand: one fast sweep and a hard stop at twelve
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), BoardC, new Vector2(ClockR * 0.92f, 26), Fx.Hdr(Pale, 0), FxMat.Add(3f), 0.42f, (it, p) =>
            {
                it.rt.pivot = new Vector2(0, 0.5f);
                float sweep = Ease.OutCubic(Ease.Win(p, 0, 0.45f));
                it.rt.localRotation = Quaternion.Euler(0, 0, 90 - 360 * (1 - sweep));
                it.img.color = Fx.Hdr(Color.Lerp(Pale, Gold, p), 1 - Ease.InQuad(Ease.Win(p, 0.5f, 1)));
            }, 0, true));
            Fx.Glow(FxLayer.Impact, BoardC, Pale, 220, 0.3f, 3f);
            Fx.Ring(FxLayer.Impact, BoardC, Gold, ClockR * 0.9f, ClockR * 1.1f, 0.35f, 2.2f, true);

            // the star: every standing card throws gold afterimages, free to move
            var g = s.G;
            for (int i = 0; i < g.team.Length; i++)
            {
                if (!KindsBKit.Standing(g, i)) continue;
                var c = HeroesFx.Card(i);
                float d = 0.02f * Mathf.Abs(i - s.slot);
                for (int q = 1; q <= 3; q++)
                {
                    float off = q * 34;
                    s.S.Sprite(FxLayer.Impact, null, c, KindsBKit.CardSize, Fx.Hdr(Gold, 0), FxMat.Add(1.8f), 0.36f, (it, p) =>
                    {
                        float k = Ease.OutCubic(p);
                        it.rt.anchoredPosition = c + new Vector2(-off * k, 0);
                        it.img.color = Fx.Hdr(Gold, (0.32f - 0.07f * off / 34) * (1 - Ease.InQuad(p)));
                    }, d + 0.02f * q, true);
                }
                s.Own(KindsBKit.CardFrame(i, Pale, 0.32f, 2.8f, 6, d));
                var streak = Fx.Sparks(Pale, Gold); streak.count = 8; streak.angle = 180; streak.arc = 20; streak.gravity = 0; streak.speedMin = 900; streak.speedMax = 1500; streak.radius = 160; streak.lifeMin = 0.2f; streak.lifeMax = 0.35f;
                Fx.Emit(FxLayer.Impact, c, streak);
                s.fx.CardGlow(i, 0.5f);
            }
        }

        public override float ResultShotDelay => 0.12f;
    }
}
