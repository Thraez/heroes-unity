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
        [Tooltip("Plus glyphs per card (HealX's plus). 0 since 15 Dec: the flat plus sat on the faces; the painted water below shows the heal, and the heal number says how much.")] public int plusCount = 0;
        [Tooltip("Painted water crown that opens at each standing hero's feet, on the ledge: canvas pixels across, alpha. 0 across turns it off.")] public Vector2 crown = new Vector2(250, 0.9f);
        [Tooltip("Crown place from the feet (HeroesFx.CardFeet), canvas pixels. Kept low: the figures stand shoulder to shoulder, so only the hips and the ledge are free of faces.")] public Vector2 crownOffset = new Vector2(0, 30);
        [Tooltip("Painted drops that rise from the feet at the card's edges.")] public int drops = 3;
        [Tooltip("Drop size, canvas pixels, small to large.")] public Vector2 dropSize = new Vector2(30, 52);
        [Tooltip("Plus glyph place from the card centre, canvas pixels.")] public Vector2 plusOffset = new Vector2(-70, 40);
        [Tooltip("Real seconds between two pulses at least: a cascade sends one grow per match group.")] public float pulseGap = 0.15f;

        [Header("Ebb (ramp end)")]
        public float ebbGlowSize = 300;
        [Range(0, 1)] public float ebbGlowAlpha = 0.35f;
        public float ebbLife = 0.5f;
    }
}
