using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Swell.cs (Mirel's Undertow, swelling). The cast reads HealXTuning; this holds
    /// what swell adds: the small heal pulse on every standing card each time a Tide gem is counted, and the ebb on
    /// Mirel's card when the tide ends.</summary>
    public sealed class SwellTuning : TuningAsset
    {
        [Header("Heal pulse (each ramp grow)")]
        [Tooltip("Real seconds the sea tint on each figure lasts.")] public float pulseLife = 0.5f;
        [Range(0, 1)] public float pulseTint = 0.35f;
        [Tooltip("Plus glyphs per card (HealX's plus).")] public int plusCount = 1;
        [Tooltip("Plus glyph place from the card centre, canvas pixels.")] public Vector2 plusOffset = new Vector2(-70, 40);
        [Tooltip("Real seconds between two pulses at least: a cascade sends one grow per match group.")] public float pulseGap = 0.15f;

        [Header("Ebb (ramp end)")]
        public float ebbGlowSize = 300;
        [Range(0, 1)] public float ebbGlowAlpha = 0.35f;
        public float ebbLife = 0.5f;
    }
}
