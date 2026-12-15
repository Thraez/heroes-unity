using Heroes.Logic;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// revive (Brann Ashward's older Rekindle; Ember, Legendary). The same picture as <see cref="Rekindle"/>, coals from the
    /// lantern he holds to every hero and to the boss, without the banked shields at the end.
    /// </summary>
    public sealed class Revive : AbilityFx
    {
        public override string Kind => "revive";
        readonly Rekindle fire = new Rekindle { banks = false };

        public override void Begin(CineShot s) => fire.Begin(s);
        public override void Tick(CineShot s) => fire.Tick(s);
        public override void Impact(CineShot s, GameEvent sp) => fire.Impact(s, sp);
        public override float ResultShotDelay => 0.2f;
    }
}
