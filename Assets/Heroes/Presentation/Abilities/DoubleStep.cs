using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>doublestep (Sola, Double Step): a flash of sun at the boss. The strip says which swap is free.</summary>
    public sealed class DoubleStep : AbilityFx
    {
        public override string Kind => "doublestep";
        public override void Tick(CineShot s) { if (!s.impacted && s.At(0.62f, "release")) s.S.Shake(1, Vector2.up); }
        public override void Impact(CineShot s, GameEvent sp) { s.fx.CardGlow(s.slot, 0.6f); s.S.PostPulse(0.4f); AbilityNotes.Show(s, sp); }
        internal static void Step(HeroesFx fx, GameEvent e) { int slot = e.Int("slot"); if (fx != null && slot >= 0 && slot < 5) fx.CardGlow(slot, e.Bool("ready") ? 0.6f : 0.3f); }
    }
}
