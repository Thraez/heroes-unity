using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// wall (Thorne, Living Wall): he throws a chip of bark for the hit. Each match while it stands sets bark plates over the
    /// heroes it shields: one for each 12 shield they got in this move, three at most.
    /// </summary>
    public sealed class LivingWall : AbilityFx
    {
        public override string Kind => "wall";
        static BandShotTuning.Shot Chip()
        {
            var t = Tuning<BandShotTuning>.I.moss; return new BandShotTuning.Shot { art = "grove-ward-chip", width = 190, spin = 160, bow = 60, wake = 90, mark = t.mark, markTint = t.markTint, markWidth = t.markWidth };
        }
        public override void Tick(CineShot s)
        {
            if (s.impacted || !s.At(0.62f, "release")) return;
            BandShot.ToBoss(s, Chip()); s.S.Shake(1, Vector2.up);
        }
        public override void Impact(CineShot s, GameEvent sp)
        {
            BandShot.Mark(s, Chip(), HeroHits.Looks.thorne); s.S.Shake(3, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.5f); AbilityNotes.Show(s, sp);
        }

        internal static void Grow(HeroesFx fx, GameEvent e)
        {
            var S = FxStage.I; var to = e.Ints("to"); if (S == null || fx == null || fx.G == null || to == null) return;
            double[] got = null; double per = 12; foreach (var r in fx.G.ramps) if (r.Kind == "wall") { got = r.Got; per = r.Per; }
            foreach (int slot in to)
            {
                if (slot < 0 || slot >= 5) continue;
                fx.CardGlow(slot, 0.5f);
                int n = got != null && per > 0 ? Mathf.Clamp(Mathf.RoundToInt((float)(got[slot] / per)), 1, 3) : 1;
                for (int i = 0; i < n; i++) BandShot.Burst(FxLayer.Impact, HeroesFx.Card(slot) + new Vector2(0, -50 + 45 * i), "grove-bark-ridge", 0, 190 - 20 * i, 0.9f, 0, 1f);
            }
        }
    }
}
