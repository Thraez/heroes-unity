using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Siphon.cs (Pell, Siphon). Defaults are the values the code used before part 8.
    /// Timeline windows stay in code.</summary>
    public sealed class SiphonTuning : TuningAsset
    {
        [Header("Colours")]
        public Color water = new Color(0.36f, 0.78f, 1f);
        public Color foam = new Color(0.8f, 0.96f, 1f);
        [Tooltip("Heal streams and heal motes.")] public Color life = new Color(0.45f, 1f, 0.6f);
        [Tooltip("The vignette is the water colour times this.")] public float vignetteDim = 0.35f;

        [Header("Water thread")]
        [Tooltip("Local pixels on the char image where the reed pipe is.")] public Vector2 pipe = new Vector2(-120, 260);
        [Tooltip("Number of beads in the thread.")] public int beads = 16;
        public float beadIntensity = 2.4f;
        [Tooltip("Share of the way to the boss the thread reaches before the cut.")] public float windupReach = 0.45f;
        [Tooltip("Canvas pixels above the card top where the thread starts after the cut.")] public Vector2 fromOffset = new Vector2(0, 20);
        [Tooltip("Canvas pixels of sideways bow of the thread.")] public float bend = 120;
        [Tooltip("Canvas pixels of wave.")] public float waveAmp = 24f;
        public float beadSizeBase = 22;
        public float beadSizeTwinkle = 14;
        public float beadAlpha = 0.85f;

        [Header("Pipe motes and glow")]
        public int moteCount = 16;
        public float moteInward = 200;
        public float moteOrbit = -180;
        public float moteLifeMin = 0.35f;
        public float moteLifeMax = 0.45f;
        public float moteSizeMin = 8;
        public float moteSizeMax = 16;
        public float pipeGlowSize = 200;
        public float pipeGlowLife = 0.3f;
        public float pipeGlowIntensity = 3f;
        public float pipeGlowPeak = 0.4f;

        [Header("The jab")]
        public float jabGlowSize = 240;
        public float jabGlowLife = 0.16f;
        public float jabGlowIntensity = 3.5f;
        public float jabRingR0 = 20;
        public float jabRingR1 = 140;
        public float jabRingLife = 0.2f;
        public float jabRingIntensity = 3f;
        public float needleLife = 0.27f;
        public float needleWidth = 46;
        public float needleIntensity = 4.5f;

        [Header("Impact on the boss")]
        public float glowSize = 520;
        public float glowLife = 0.25f;
        public float glowIntensity = 3.5f;
        public float glowPeak = 0.08f;
        public float ringR0 = 40;
        public float ringR1 = 340;
        public float ringLife = 0.3f;
        public float ringIntensity = 3f;
        public float foamRingR0 = 30;
        public float foamRingR1 = 240;
        public int splashCount = 30;
        public float splashLifeMin = 0.35f;
        public float splashLifeMax = 0.6f;
        public float splashSpeedMin = 400;
        public float splashSpeedMax = 1000;
        public float splashSizeMin = 10;
        public float splashSizeMax = 22;
        public float splashGravity = 2000;
        public float splashDrag = 0.05f;
        public float splashIntensity = 2.5f;
        public float flashAlpha = 0.22f;

        [Header("Life streams to the cards")]
        [Tooltip("Canvas pixels from the card top where each stream lands.")] public Vector2 landOffset = new Vector2(0, -40);
        public float streamBend = 120;
        public float streamLife = 0.2f;
        public float streamLeadWidth = 46;
        public float streamWidth = 30;
        public float streamIntensity = 3f;
        public float woundSpreadX = 30;
        public float woundSpreadYMin = -40;
        public float landGlowSize = 260;
        public float landGlowLife = 0.25f;
        public float landGlowIntensity = 3f;
        public float landRingR0 = 30;
        public float landRingR1 = 150;
        public float landRingLife = 0.25f;
        public float landRingIntensity = 2.5f;
        public int healCount = 12;
        public float healRadius = 60;
        public float healGravity = -320;
        public float healLifeMin = 0.35f;
        public float healLifeMax = 0.6f;
        public float cardGlow = 0.45f;
    }
}
