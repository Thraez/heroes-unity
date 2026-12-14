using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Convert.cs (Lio's vine arrow and the board growth sweep). Defaults are the values the
    /// code used before part 8. The beat windows and the sweep delay maths stay in code.</summary>
    public sealed class ConvertTuning : TuningAsset
    {
        [Header("Colours")]
        public Color leaf = new Color(0.4f, 0.9f, 0.4f);
        public Color sap = new Color(0.82f, 1f, 0.6f);
        [Tooltip("Dust tint.")] public Color bark = new Color(0.2f, 0.14f, 0.08f);
        public float dustAlpha = 0.4f;
        [Tooltip("How far the leaf vignette is dimmed (multiplier on leaf).")] public float vignetteDim = 0.35f;

        [Header("Bow")]
        [Tooltip("Bow position in the band art's pixels (centre origin).")] public Vector2 bow = new Vector2(-40, 220);
        public float bowLength = 520;
        public float bowBase = 120;
        public float bowGain = 160;
        public int leafCount = 18;
        public float leafInward = 300;
        public float leafOrbit = 200;
        public float leafLifeMin = 0.4f;
        public float leafLifeMax = 0.5f;
        public float leafSizeMin = 16;
        public float leafSizeMax = 28;
        public float leafSpin = 300;

        [Header("Release")]
        [Tooltip("Canvas pixels above the card top where the arrow leaves.")] public Vector2 srcOffset = new Vector2(0, 20);
        public float srcGlowSize = 240;
        public int snapCount = 10;
        public float snapLifeMin = 0.3f;
        public float snapLifeMax = 0.5f;
        public float snapSpeedMin = 200;
        public float snapSpeedMax = 500;
        public float snapSizeMin = 14;
        public float snapSizeMax = 24;
        public float snapArc = 120;
        public float snapGravity = 600;
        public float snapSpin = 500;
        public float snapIntensity = 2f;
        public float arrowWidth = 44;
        public float arrowArc = 40;

        [Header("Marked gems")]
        public float markRingFrom = 40;
        public float markRingTo = 92;
        public float markGlowSize = 170;
        [Tooltip("Seconds between neighbouring marked gems.")] public float markStagger = 0.012f;
        [Tooltip("Canvas pixels below a row centre where the vine runs.")] public float runnerDrop = 96;
        public float runnerStartX = 50;
        public float runnerEndX = 1030;
        public float runnerWidth = 26;

        [Header("Impact")]
        public float impactGlowSize = 420;
        public float impactRingFrom = 30;
        public float impactRingTo = 280;
        public int hitLeafCount = 16;
        public float hitLeafLifeMin = 0.35f;
        public float hitLeafLifeMax = 0.6f;
        public float hitLeafSpeedMin = 300;
        public float hitLeafSpeedMax = 800;
        public float hitLeafSizeMin = 16;
        public float hitLeafSizeMax = 30;
        public float hitLeafGravity = 900;
        public float hitLeafSpin = 600;
        public float hitLeafIntensity = 2f;

        [Header("Growth sweep (each converted cell)")]
        [Tooltip("Where the wave starts, canvas pixels below the card top.")] public Vector2 sweepOffset = new Vector2(0, 100);
        public float cellGlowSize = 240;
        public float cellRingFrom = 20;
        public float cellRingTo = 110;
        public int cellLeafCount = 7;
        public float cellLeafLifeMin = 0.3f;
        public float cellLeafLifeMax = 0.5f;
        public float cellLeafSpeedMin = 160;
        public float cellLeafSpeedMax = 380;
        public float cellLeafSizeMin = 14;
        public float cellLeafSizeMax = 24;
        public float cellLeafGravity = 500;
        public float cellLeafSpin = 600;
        public float cellLeafIntensity = 2f;
        public int dustCount = 4;
        public float dustRadius = 80;
        public float dustSizeMin = 60;
        public float dustSizeMax = 100;
    }
}
