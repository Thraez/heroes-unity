using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Lastx.cs (Ione Duskward, Night Cut). Defaults are the values the code used before part 8.
    /// Beat windows, shake and hit-stop strengths stay in code.</summary>
    public sealed class LastxTuning : TuningAsset
    {
        [Header("Colours")]
        public Color lilac = new Color(0.86f, 0.74f, 1f);
        public Color plum = new Color(0.06f, 0.02f, 0.09f);
        public Color steel = new Color(0.95f, 0.93f, 1f);
        public Color chipColour = new Color(0.18f, 0.1f, 0.26f);

        [Header("Cut")]
        [Tooltip("Angle of the cut across the boss in degrees.")] public float cutAngle = -24f;
        [Tooltip("Blade spot on her in the character image's local pixels.")] public Vector2 blade = new Vector2(120, 120);

        [Header("Darkness")]
        [Tooltip("Black dim at full lost health (0 to 1).")] [Range(0, 1)] public float darkMax = 0.7f;
        [Tooltip("Share of plum in the vignette during the wind-up.")] [Range(0, 1)] public float vignetteMix = 0.7f;
        [Tooltip("Size of the dim as a multiple of the screen.")] public float dimScale = 1.3f;

        [Header("Fallen sigils")]
        public float sigilStart = 120;
        public float sigilIntensity = 2f;
        public float sigilSize = 110;
        public float sigilPulse = 20;
        public float sigilPulseSpeed = 6f;
        public float sigilAlpha = 0.6f;

        [Header("Blade glint")]
        public float glintIntensity = 3.5f;
        public float glintTilt = 35;
        public float glintLengthMin = 160;
        public float glintLengthGain = 340;
        public float glintThickMin = 14;
        public float glintThickGain = 10;

        [Header("Gather motes")]
        public int moteCount = 12;
        public int moteCountGain = 16;
        public float moteInward = 260;
        public float moteOrbit = 0;
        public float moteLifeMin = 0.3f;
        public float moteLifeMax = 0.4f;
        public float moteSizeMin = 6;
        public float moteSizeMax = 12;

        [Header("Hairline")]
        public float hairIntensity = 3f;
        public float hairThick = 3;
        public float hairLengthMin = 80;
        public float hairLength = 420;
        public float hairLengthGain = 400;
        public float hairAlpha = 0.9f;

        [Header("Crescent")]
        public float wideMin = 360;
        public float wideGain = 900;
        public float tallMin = 60;
        public float tallGain = 300;
        public float crescentIntensity = 3.5f;
        public float crescentLife = 0.3f;
        [Tooltip("Canvas pixels the crescent slides in from.")] public float crescentSlide = -120;
        public float coreThick = 6;
        public float coreThickGain = 10;
        public float coreIntensity = 4.5f;
        public float coreLife = 0.14f;
        public float coreLengthScale = 1.1f;

        [Header("Impact burst")]
        public float punchMin = 1.0f;
        public float punchGain = 0.6f;
        public float glowSize = 500;
        public float glowSizeGain = 500;
        public float glowLife = 0.3f;
        public float glowIntensity = 3f;
        public int sparkCount = 16;
        public int sparkCountGain = 24;
        public float sparkArc = 40;
        public float sparkSpeedMax = 1600;
        public float sparkGravity = 400;
        public int chipCount = 6;
        public int chipCountGain = 10;

        [Header("Seam")]
        public float seamIntensity = 3f;
        public float seamLength = 300;
        public float seamLengthGain = 260;
        public float seamThick = 10;
        public float seamThickGain = 18;

        [Header("Bonus chip")]
        public Vector2 chipOffset = new Vector2(0, -230);
        public float chipSize = 40;
        public float chipLife = 0.6f;
        public float chipRise = 60;
        public float chipPop = 1.3f;
        public float chipDelay = 0.12f;
        public float flashAlpha = 0.15f;
        public float flashGain = 0.2f;
    }
}
