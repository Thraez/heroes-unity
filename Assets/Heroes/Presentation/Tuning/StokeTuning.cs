using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Stoke.cs (Pyra's Stoke). The cast, the catch and the lasting flames read
    /// BurnTuning; this holds what stoke adds: the flame jump on the boss each time the burn gains a move.</summary>
    public sealed class StokeTuning : TuningAsset
    {
        [Header("Flame jump (each ramp grow)")]
        [Tooltip("Ember glow behind the jump, canvas pixels.")] public float jumpGlowSize = 420;
        [Range(0, 1)] public float jumpGlowAlpha = 0.5f;
        public float jumpGlowLife = 0.5f;
        [Tooltip("Sparks thrown up from the flames.")] public int jumpSparks = 14;
        public Vector2 jumpSparkSpeed = new Vector2(380, 760);
        public int jumpShake = 2;
        [Tooltip("Real seconds after the catch for the jump of a tick the trigger match earned at the cast.")] public float castJumpDelay = 0.2f;
    }
}
