using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Surge.cs (Oska's Riptide, building). The cast and the wave that lands read
    /// NukexTuning; this holds what surge adds: the swell that pulses where the wave forms each time a Tide gem is counted,
    /// the hit when the wave lands at the end, and the fizzle when the wave is lost. Additive brightness stays under 1.</summary>
    public sealed class SurgeTuning : TuningAsset
    {
        [Header("Building (each ramp grow)")]
        [Tooltip("Where the swell pulses, from the wave's forming point (NukexTuning frontStart, waveBottom), canvas pixels.")]
        public Vector2 pulseOffset = new Vector2(-90, 210);
        [Tooltip("Glow size with one gem counted and with the cap reached, canvas pixels.")] public Vector2 pulseSize = new Vector2(200, 380);
        [Range(0, 1)] public float pulseAlpha = 0.55f;
        [Tooltip("Real seconds a pulse lasts.")] public float pulseLife = 0.45f;
        [Tooltip("Ring on each pulse, canvas pixels across at start (end is the glow size).")] public float ringFrom = 80;
        [Range(0, 1)] public float ringBright = 0.8f;
        [Tooltip("Painted water crown on each pulse: its width as a share of the glow size, and its alpha.")] public float crownScale = 0.9f;
        [Range(0, 1)] public float crownAlpha = 0.85f;
        [Tooltip("Drops thrown up per pulse, plus one for every two gems counted.")] public int pulseDrops = 4;
        [Tooltip("Real seconds between two pulses at least: a cascade sends one grow per match group.")] public float pulseGap = 0.12f;

        [Header("The wave lands (ramp end)")]
        [Range(0, 1)] public float landGlowAlpha = 0.5f;
        public float landGlowSize = 520;
        [Tooltip("Shake with few gems counted and with eight or more.")] public Vector2Int landShake = new Vector2Int(4, 6);
        [Tooltip("Real seconds a recast's old wave number waits, so it does not land on the new cast's number.")] public float recastNumberDelay = 0.45f;

        [Header("Lost (Oska fell)")]
        public int lostDrops = 10;
        public float lostGlowSize = 240;
        [Range(0, 1)] public float lostGlowAlpha = 0.35f;
    }
}
