using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// kiln (Vessa, Kiln Pressure): nothing leaves her hand at the cast, she only lights up. Each blast throws a coal from the
    /// board to her, and the hit itself comes with the ramp's end, in her own hit art.
    /// </summary>
    public sealed class KilnPressure : AbilityFx
    {
        public override string Kind => "kiln";
        static readonly Color hot = new Color(1f, 0.55f, 0.2f);
        public override void Tick(CineShot s)
        {
            if (!s.impacted && s.At(0.62f, "release")) s.S.Shake(1, Vector2.up);
        }
        public override void Impact(CineShot s, GameEvent sp) { Heat(s.fx, s.slot, 1f); s.S.PostPulse(0.4f); AbilityNotes.Show(s, sp); }

        static void Heat(HeroesFx fx, int slot, float size)
        {
            if (fx == null || slot < 0 || slot >= 5) return;
            fx.CardGlow(slot, 0.6f);
            fx.FigureGlow(slot, hot, 0.8f, p => 0.8f * Ease.Bump(p, 0.25f), 1f, false, true, 1.3f);
            BandShot.Burst(FxLayer.Impact, HeroesFx.Card(slot), "ember-burst", 0, 230 * size, 0.5f);
        }
        internal static void Grow(HeroesFx fx, GameEvent e) => Heat(fx, e.Int("slot"), 0.8f + 0.2f * e.Int("n"));

        internal static void End(HeroesFx fx, GameEvent e)
        {
            var S = FxStage.I; if (S == null || fx == null) return;
            int slot = e.Int("slot"); if (slot < 0 || slot >= 5) return;
            var at = fx.BossCentre; var way = (at - HeroesFx.Card(slot)).normalized; float big = 1 + 0.15f * Mathf.Clamp(e.Int("n"), 0, 3);
            Heat(fx, slot, 1.2f);
            if (!HeroHits.Play(HeroHits.Looks.vessa, at, way, big)) BandShot.Burst(FxLayer.Impact, at, "ember-burst", 0, 520 * big, 0.6f);
            Fx.Emit(FxLayer.Impact, at, Fx.Embers(hot, Color.white));
            S.Shake(6, way); S.HitStop(3); S.PostPulse(0.8f);
        }
    }
}
