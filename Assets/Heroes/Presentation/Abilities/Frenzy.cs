using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Sola's band (build plan A): she sways in two hopping steps with a glint trail off her raised wrist and one off her
    /// bells, then leaps out with two gold silhouettes of her a beat behind. One picture cannot spin, so the sway, the hops
    /// and the silhouettes suggest it; the art is never flipped. For Quickstep the ribbons start at her wrist, so there is
    /// no hand-off.
    /// </summary>
    public sealed class SolaBand : HeroBand
    {
        public override string Slug => "sola-brightstep";

        struct Seen { public float at; public Vector2 pos; public Quaternion turn; public Vector3 size; }
        readonly List<Seen> seen = new List<Seen>();
        readonly LivingFigure[] echo = new LivingFigure[2];

        public override void PropTrail(CineShot s)
        {
            var u = Tuning<FrenzyTuning>.I; float until = Tuning<HeroBandTuning>.I.trailTimes.y;
            if (s.Calm) { KindsBKit.PropGlow(s, "wrist-right", u.sunGold, u.calmGlow, 0.3f, 0.55f); return; }
            s.Trail(s.PropLayer, () => s.Prop("wrist-right"), Recipe(u.bellTrail), until);
            if (!s.Fast) s.Trail(s.PropLayer, () => s.Prop("bells-raised"), Recipe(u.bellTrail), until);
        }

        public override void HandOff(CineShot s) { if (s.kind != "frenzy") base.HandOff(s); }

        public override BandPose Pose(CineShot s)
        {
            var l = s.look; if (l == null) return BandPose.Rest;
            var u = Tuning<FrenzyTuning>.I;
            float one = s.Win(0.2f, 0.35f), two = s.Win(0.35f, 0.5f), dip = Ease.InOutSine(s.Win(0.5f, 0.55f)), go = Ease.OutBack(s.Win(0.55f, 0.62f), 2f);
            float lean = Mathf.Lerp(Mathf.Lerp(0, -l.leanBack, Ease.InOutSine(one)), l.leanForward, Ease.InOutSine(two));
            float hop = u.danceHop * (Mathf.Sin(one * Mathf.PI) + Mathf.Sin(two * Mathf.PI));
            return new BandPose { move = new Vector2(0, hop - 24 * dip * (1 - go)) + l.lunge * go, lean = (s.figureRight ? 1 : -1) * lean, scale = 1 };
        }

        public override void Tick(CineShot s)
        {
            base.Tick(s);
            if (s.full && !s.Calm && s.figure != null) Echoes(s);
        }

        /// <summary>Two flat gold copies of her behind the figure, where she was 60 and 120 ms ago, as she winds up to leap.</summary>
        void Echoes(CineShot s)
        {
            var u = Tuning<FrenzyTuning>.I; float now = HeroesFx.Now; var c = s.charImg;
            if (s.t > 0.4f && s.t < 0.72f) seen.Add(new Seen { at = now, pos = c.anchoredPosition, turn = c.localRotation, size = c.localScale });
            float show = s.Win(0.5f, 0.53f) * (1 - s.Win(0.62f, 0.7f));
            for (int i = 0; i < echo.Length; i++)
            {
                if (show <= 0) { if (echo[i] != null && s.t > 0.6f) { UnityEngine.Object.Destroy(echo[i].gameObject); echo[i] = null; } continue; }
                if (echo[i] == null)
                {
                    var go = new GameObject("Echo" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(LivingFigure));
                    var f = go.GetComponent<LivingFigure>(); var r = f.rectTransform; r.SetParent(c.parent, false); r.SetSiblingIndex(c.GetSiblingIndex());
                    r.sizeDelta = c.sizeDelta; f.sprite = s.figure.sprite; f.pins = s.figure.pins; f.sway = s.figure.sway; f.fadeBottom = s.figure.fadeBottom;
                    f.material = FxMat.Silhouette(1f); f.raycastTarget = false;
                    echo[i] = f;
                }
                float back = now - u.echoDelay * (i + 1); int j = seen.Count - 1;
                while (j > 0 && seen[j].at > back) j--;
                if (j < 0) continue;
                var e = echo[i]; var rt = e.rectTransform;
                rt.anchoredPosition = seen[j].pos; rt.localRotation = seen[j].turn; rt.localScale = seen[j].size;
                e.color = Fx.Hdr(u.sunGold, show * u.echoAlpha / (i + 1)); e.time = s.figure.time - 0.3f * (i + 1); e.SetVerticesDirty();
            }
        }
    }

    /// <summary>
    /// frenzy (Sola Brightstep, Quickstep). Build plan A, 15 Dec. FAST column, airy not heavy.
    /// Wind-up: she dances in the band (<see cref="SolaBand"/>) and the world drains of colour in the last beat (0.55).
    /// Release (0.62): the colour comes back, one soft sun flare opens at her raised wrist (CineShot.Launch) and three
    /// ribbons (gold, coral, amber) run from there across the board and wrap its edge, each head trailing glints, while a
    /// clock ring of 24 beads winds itself round the board. The camera looks at the board.
    /// Impact: time stops. The boss takes a small hit and no push, shake or ring: one gold contact arc, and it holds as a pale
    /// frozen silhouette. Her painted clock plate slams over the board and stops, a thin gold hand sweeps one turn and stops at
    /// twelve, every bead flares, and 24 glints hang still over the board for a moment, then fall. Each standing hero gets
    /// a gold rim. Then the Rush rim takes over the board edge for as long as Rush lasts (FrenzySig.StartRim).
    /// Reduced motion: she stands still with her wrist glowing, the path to the board is a line that brightens, the clock
    /// fades in with its hand at twelve, and the rim is a plain shrinking line.
    /// </summary>
    public sealed class Frenzy : AbilityFx
    {
        public override string Kind => "frenzy";
        /// <summary>The ribbons and their flare start at the wrist in the band.</summary>
        public override bool LeavesFromRow => false;

        public override void Tick(CineShot s)
        {
            var u = Tuning<FrenzyTuning>.I;
            // the world drains of colour into the stop, then seeps back
            // the drain lifts at the release, so the gold payoff is not greyed by the post effect
            if (!s.impacted) s.S.saturationHold = u.drainBefore * s.Win(u.drainTime.x, u.drainTime.y) * (1 - s.Win(0.62f, 0.7f));
            else s.S.saturationHold = s.t < 1.28f ? u.drainAfter * (1 - Ease.InOutSine(Mathf.Clamp01(s.SinceImpact / 0.35f))) : 0;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.goldFill, s.Win(0.12f, 0.45f));

            if (s.t >= 0.62f && s.t < 0.88f) s.S.holdFocus = u.Board;   // follow the ribbons to the board

            if (s.At(0.62f, "release"))
            {
                var from = s.Launch;
                if (s.Calm) KindsBKit.PathLine(s, from, u.Board, u.sunGold, 0.62f, 0.88f, u.calmLine);
                else { Flare(s, from, u); FrenzySig.Ribbons(s, from); }
                BuildClock(s);
            }
        }

        /// <summary>One soft sun flare where the ribbons leave her wrist.</summary>
        static void Flare(CineShot s, Vector2 at, FrenzyTuning u)
        {
            if (s.Own(ElementFx.Flash(FxLayer.Impact, at, u.flareFlip, 0.45f)) != null) return;
            var sp = FxArt.Or("sun-flare", 0, FxShape.Glow, out bool painted); var col = painted ? Color.white : u.sunGold;
            s.Own(s.S.Sprite(FxLayer.Impact, sp, at, Vector2.one * u.flareSize, Fx.Hdr(col, 0), FxMat.Add(1f), u.flareLife, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * u.flareSize * (0.6f + 0.4f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(col, u.flareAlpha * Ease.Bump(p, 0.2f));
            }, 0, true));
        }

        void BuildClock(CineShot s)
        {
            var u = Tuning<FrenzyTuning>.I; Color Gold = u.sunGold, Soft = u.softGold;
            Vector2 BoardC = u.Board; float ClockR = u.clockRadius; int Beads = u.beads;
            // 24 beads light one by one round the board, clockwise from twelve, as the clock winds to the impact
            for (int i = 0; i < Beads; i++)
            {
                float ang = 90 - i * 360f / Beads;
                var at = BoardC + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * ClockR;
                float t0 = 0.62f + 0.26f * i / Beads; bool major = i % 6 == 0;
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(major ? FxShape.Star : FxShape.Dot), at, Vector2.one * 10, Fx.Hdr(Gold, 0), FxMat.Add(major ? 1.8f : 1.5f), 9f, (it, p) =>
                {
                    float on = s.Calm ? s.Win(t0, t0 + 0.06f) : Ease.OutBack(s.Win(t0, t0 + 0.06f), 2f);
                    float flare = s.impacted && !s.Calm ? 1 - Ease.OutCubic(Mathf.Clamp01(s.SinceImpact / 0.3f)) : 0;
                    float fade = 1 - s.Win(1.12f, 1.3f);
                    float size = (major ? u.majorBeadSize : u.beadSize) * (s.Calm ? 1 : on) * (1 + u.beadFlare * flare);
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
            var u = Tuning<FrenzyTuning>.I; Color Frost = u.frost; Vector2 BoardC = u.Board; float ClockR = u.clockRadius;
            // time stops: the boss holds as a pale frozen silhouette. Her hit is a small one: one mark, and nothing bursts, shakes or pushes
            s.S.HitStop(1); s.S.PostPulse(0.4f);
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
            var way = s.Boss - HeroesFx.Card(s.slot); way = way.sqrMagnitude < 1 ? Vector2.up : way.normalized;
            KindsBKit.Contact(s, "fx-contact-arc", 0, 3, s.Boss - way * u.contactBack, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, u.contact.x, u.sunGold, u.contact.y, u.contact.w, u.contact.z);

            // the clock hand: one fast sweep and a hard stop at twelve. A thin gold hand, a small soft gold glow at the pin
            // and a faint soft gold ring: nothing white over the gems
            Color HandCol = u.sunGold;
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), BoardC, new Vector2(ClockR * u.handLength, u.handWidth), Fx.Hdr(HandCol, 0), FxMat.Add(u.handBright), 0.42f, (it, p) =>
            {
                it.rt.pivot = new Vector2(0, 0.5f);
                float sweep = s.Calm ? 1 : Ease.OutCubic(Ease.Win(p, 0, 0.45f));
                it.rt.localRotation = Quaternion.Euler(0, 0, 90 - 360 * (1 - sweep));
                it.img.color = Fx.Hdr(HandCol, (s.Calm ? Ease.Win(p, 0, 0.2f) : 1) * (1 - Ease.InQuad(Ease.Win(p, 0.5f, 1))));
            }, 0, true));
            Fx.Glow(FxLayer.Impact, BoardC, Fx.Hdr(u.softGold, u.handGlowAlpha), u.handGlowSize, 0.3f, 1f);
            if (!s.Calm) Fx.Ring(FxLayer.Impact, BoardC, Fx.Hdr(u.softGold, u.ringSoftAlpha), ClockR * u.handRingFrom, ClockR * u.handRingTo, 0.35f, 1f, true);

            // the signature: her painted clock stops over the board, the gems glint, and the Rush rim takes the board edge
            FrenzySig.Plate(s);
            FrenzySig.Glints(s);
            FrenzySig.StartRim(s.fx, s.slot, s.preview);

            // the Rush is the whole team's: a gold rim on every standing hero, out from her
            var g = s.G;
            for (int i = 0; i < g.team.Length; i++)
            {
                if (!KindsBKit.Standing(g, i)) continue;
                s.Own(KindsBKit.CardFrame(i, u.sunGold, u.frameAlpha, 1f, 6, u.slotDelay * Mathf.Abs(i - s.slot)));
                s.fx.CardGlow(i, 0.5f);
            }
        }

        public override float ResultShotDelay => 0.12f;
    }
}
