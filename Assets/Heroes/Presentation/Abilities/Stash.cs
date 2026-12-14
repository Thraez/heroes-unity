using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// stash (Quill Marrow, Stash). Storyboard section 5, FAST column: ink curls gather on the hand with a sly glint; at
    /// the cut a violet quill flies nib first off the card with an ink trail and waits over the board (it never goes up on
    /// the boss); a small hit on the boss (IF 1 in plum, S3, H1, violet stars and ink flecks). The real beat is the
    /// pickpocket (part 10, StashSig): the quill dives to the chosen gem and draws a violet ink circle round it; when the
    /// circle closes the gem flies on an arc to an ink pocket with sparkles just above Quill's card, the quill dips its
    /// nib in and fades, and the emptied cell stays dimmed in a dashed ring for a moment. The gem bobs in the pocket in a
    /// violet glow until the stash is placed, then arcs down into its new cell with a three ring violet splash. With no
    /// free gem (no <c>cell</c> extra) only the jab plays.
    /// </summary>
    public sealed class Stash : AbilityFx
    {
        public override string Kind => "stash";
        FxItem quill;

        public override void Begin(CineShot s)
        {
            if (s.charImg == null) return;
            var u = Tuning<StashTuning>.I;
            var host = s.charImg;
            // a sly glint that winks twice on her hand
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Star), Vector2.zero, Vector2.one * 10, Fx.Hdr(u.gleam, 0), FxMat.Add(u.glintIntensity), 9f, (it, p) =>
            {
                if (host == null) return;
                float k = Ease.Bump(s.Win(0.3f, 0.4f), 0.3f) + Ease.Bump(s.Win(0.46f, 0.56f), 0.3f);
                it.rt.anchoredPosition = s.ToPlay(host, u.hand);
                it.rt.localRotation = Quaternion.Euler(0, 0, s.t * u.glintSpin);
                it.rt.sizeDelta = Vector2.one * u.glintSize * k;
                it.img.color = Fx.Hdr(u.gleam, Mathf.Clamp01(k));
            }, 0, true));
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<StashTuning>.I;
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.dusk * u.vignetteDim, s.Win(0.15f, 0.5f));
            if (s.charImg != null && s.At(0.16f, "ink"))
            {
                var at = s.ToPlay(s.charImg, u.hand);
                var curls = Fx.Smoke(new Color(u.ink.r, u.ink.g, u.ink.b, u.curlAlpha)); curls.count = u.curlCount; curls.inward = u.curlInward; curls.orbit = u.curlOrbit; curls.lifeMin = u.curlLifeMin; curls.lifeMax = u.curlLifeMax; curls.sizeMin = u.curlSizeMin; curls.sizeMax = u.curlSizeMax; curls.gravity = 0; curls.sizeGrow = u.curlSizeGrow;
                s.Own(Fx.Emit(FxLayer.CineFront, at, curls));
                var m = Fx.Motes(u.dusk, u.gleam); m.count = u.moteCount; m.inward = u.moteInward; m.orbit = u.moteOrbit; m.lifeMin = u.moteLifeMin; m.lifeMax = u.moteLifeMax; m.sizeMin = u.moteSizeMin; m.sizeMax = u.moteSizeMax;
                s.Own(Fx.Emit(FxLayer.CineFront, at, m));
            }

            if (s.At(0.62f, "release"))
            {
                // the quill: a violet feather thrown nib first with an ink trail to wait over the board, a flick rather than a shot
                var from = s.CardTop + u.fromOffset;
                quill = s.Own(StashSig.QuillFlight(from, u.quillHover, u.quillLife, u));
                s.S.Shake(1, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<StashTuning>.I;
            if (quill != null && quill.Alive) Object.Destroy(quill.go);
            var at = s.Boss + u.hitOffset;
            Fx.ImpactFrame(s.shadow, at, u.dusk, s.BossTargets, 1, kit: true);
            s.S.Shake(3, Vector2.up);
            s.S.HitStop(1);
            s.S.PostPulse(0.5f);
            // the hit on the boss: violet stars and ink flecks, no blot, so the only ink pocket is the one by the card
            StashSig.BossStars(at, u);
            var flecks = new FxBurst { count = u.fleckCount, lifeMin = u.fleckLifeMin, lifeMax = u.fleckLifeMax, speedMin = u.fleckSpeedMin, speedMax = u.fleckSpeedMax, sizeMin = u.fleckSizeMin, sizeMax = u.fleckSizeMax, gravity = u.fleckGravity, shape = FxShape.Dot, additive = false, intensity = u.fleckIntensity }.Cols(u.ink, u.fleckInk);
            Fx.Emit(FxLayer.Impact, at, flecks);

            int j = sp.Has("cell") ? sp.Int("cell") : -1;
            bool cell = j >= 0 && j < 25;
            // the pickpocket: the quill dives from over the board to the gem and rings it in violet ink, the gem flies to
            // a pocket of ink and sparkles just above the card, where it waits until the stash is placed (StashSig.Pocket)
            StashSig.Circle(u.quillHover, cell ? HeroesFx.Cell(j) : (Vector2?)null, StashSig.PocketAt(s.slot, u), u);
            if (!cell) return;
            StashSig.StartPocket(s.fx, s.slot, s.G != null && s.G.stash.HasValue ? s.G.stash.Value : s.c, j, s.preview, s.art != null ? s.art.fx : null);
        }
    }
}
