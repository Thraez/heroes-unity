using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// stash (Quill Marrow, Stash). Everything starts at the tip of his quill: dusk gathers on it in the band (QuillBand), and at
    /// the cut (0.62) two painted nibs of it fly off, a big one to the boss and a small one to wait over the board. A small hit on the boss:
    /// one painted cut and ink flecks. The real beat is the
    /// pickpocket (part 10, StashSig): the sliver dives to the chosen gem and draws a violet ink circle round it; when the
    /// circle closes the gem flies on an arc to an ink pocket with sparkles just above Quill's card, the sliver dips its
    /// point in and fades, and the emptied cell stays dimmed in a dashed ring for a moment. The gem bobs in the pocket in a
    /// violet glow until the stash is placed, then arcs down into its new cell with a three ring violet splash. With no
    /// free gem (no <c>cell</c> extra) only the jab plays.
    /// </summary>
    public sealed class Stash : AbilityFx
    {
        public override string Kind => "stash";

        public override void Tick(CineShot s)
        {
            var u = Tuning<StashTuning>.I;
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.dusk * u.vignetteDim, s.Win(0.15f, 0.5f));
            if (s.At(0.62f, "release"))
            {
                var k = Tuning<BandShotTuning>.I;
                BandShot.ToBoss(s, k.quill);
                BandShot.Throw(s, k.quillBoard, s.Launch, u.quillHover, BandShot.Release, BandShot.Hit, false);
                s.S.Shake(1, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<StashTuning>.I;
            var at = s.Boss + u.hitOffset;
            BandShot.Mark(s, Tuning<BandShotTuning>.I.quill, HeroHits.Looks.quill);
            s.S.Shake(3, Vector2.up);
            s.S.HitStop(1);
            s.S.PostPulse(0.5f);
            // the hit on the boss: ink flecks, no blot, so the only ink pocket is the one by the card
            var flecks = new FxBurst { count = u.fleckCount, lifeMin = u.fleckLifeMin, lifeMax = u.fleckLifeMax, speedMin = u.fleckSpeedMin, speedMax = u.fleckSpeedMax, sizeMin = u.fleckSizeMin, sizeMax = u.fleckSizeMax, gravity = u.fleckGravity, shape = FxShape.Dot, additive = false, intensity = u.fleckIntensity }.Cols(u.ink, u.fleckInk);
            if (!HeroHits.Has(HeroHits.Looks.quill)) Fx.Emit(FxLayer.Impact, at, flecks);   // dark ink on a dark boss was not seen; his own hit throws shards

            int j = sp.Has("cell") ? sp.Int("cell") : -1;
            bool cell = j >= 0 && j < FightLayout.Cells;
            // the pickpocket: the sliver dives from over the board to the gem and rings it in violet ink, the gem flies to
            // a pocket of ink and sparkles just above the card, where it waits until the stash is placed (StashSig.Pocket)
            StashSig.Circle(u.quillHover, cell ? HeroesFx.Cell(j) : (Vector2?)null, StashSig.PocketAt(s.slot, u), u);
            if (!cell) return;
            StashSig.StartPocket(s.fx, s.slot, s.G != null && s.G.stash.HasValue ? s.G.stash.Value : s.c, j, s.preview, s.art != null ? s.art.fx : null);
        }
    }
}
