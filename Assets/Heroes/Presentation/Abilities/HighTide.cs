using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>hightide (Mirel, High Tide): Undertow's water and healing. The turning columns come from the rules' fall event.</summary>
    public sealed class HighTide : AbilityFx
    {
        public override string Kind => "hightide";
        readonly HealX water = new HealX();
        public override void Begin(CineShot s) => water.Begin(s);
        public override void Tick(CineShot s) => water.Tick(s);
        public override void Impact(CineShot s, GameEvent sp) { water.Impact(s, sp); AbilityNotes.Show(s, sp); }
        public override float ResultShotDelay => 0.1f;
    }
}
