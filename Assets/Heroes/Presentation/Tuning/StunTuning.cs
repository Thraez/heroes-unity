using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Stun.cs (Dawn, Glare). Defaults are the values the code used before part 8.
    /// Timeline windows, the boss reel poses and the fade of held marks stay in code.</summary>
    public sealed class StunTuning : TuningAsset
    {
        [Header("Colours")]
        public Color gold = new Color(1f, 0.82f, 0.3f);
        public Color white = new Color(1f, 0.98f, 0.9f);
        [Tooltip("The vignette is the gold colour times this.")] public float vignetteDim = 0.6f;
        [Tooltip("Share of white mixed into the sun pips.")] public float pipWhite = 0.3f;

        [Header("Mirror flare")]
        [Tooltip("Local pixels on the 1000 x 1500 char image, centre origin.")] public Vector2 mirror = new Vector2(80, 260);
        public float flareIntensity = 2.2f;
        public float flareBase = 200;
        public float flareGain = 700;
        public float flareAlpha = 0.85f;

        [Header("Lens rays")]
        public float raysIntensity = 3.5f;
        [Tooltip("Degrees per second.")] public float raysSpin = 60f;
        [Tooltip("Degrees of offset of the second flare.")] public float raysOffset = 45;
        public float raysBase = 120;
        public float raysGain = 560;
        [Tooltip("Size of the second flare against the first.")] public float raysSecond = 0.7f;

        [Header("Beam")]
        [Tooltip("Canvas pixels above the card top where the beam starts.")] public Vector2 fromOffset = new Vector2(0, 20);
        public float fromGlowSize = 360;
        public float fromGlowLife = 0.2f;
        public float fromGlowIntensity = 4f;
        public float beamIntensity = 2.4f;
        public float beamWidth = 70;
        public float beamWidthGain = 60;
        public float beamAlpha = 0.9f;
        public float coreIntensity = 4f;
        public float coreWidth = 8;
        public float coreWidthGain = 8;
        public float coreFlickBase = 0.8f;
        public float coreFlickRange = 0.2f;

        [Header("Hot spot on the boss")]
        public float spotIntensity = 4f;
        public float spotBase = 120;
        public float spotGain = 260;
        [Tooltip("Degrees per second.")] public float spotSpin = 120f;

        [Header("Flash on the boss")]
        public float whiteGlowSize = 1100;
        public float whiteGlowLife = 0.3f;
        public float whiteGlowIntensity = 4f;
        public float whiteGlowPeak = 0.06f;
        public float goldGlowSize = 1500;
        public float goldGlowLife = 0.45f;
        public float goldGlowIntensity = 2f;
        public float goldGlowPeak = 0.1f;
        public float whiteRingR0 = 50;
        public float whiteRingR1 = 480;
        public float whiteRingLife = 0.3f;
        public float whiteRingIntensity = 3.5f;
        public float goldRingR0 = 40;
        public float goldRingR1 = 360;
        public float goldRingLife = 0.35f;
        public float goldRingIntensity = 3f;
        public int glintCount = 12;
        public int rayCount = 22;
        public float raySpeedMin = 900;
        public float raySpeedMax = 1600;
        public float rayLifeMax = 0.4f;
        public float flashAlpha = 0.6f;

        [Header("Dazed ring of sun pips")]
        [Tooltip("Canvas pixels above the boss centre.")] public Vector2 haloOffset = new Vector2(0, 240);
        public int pips = 5;
        public float pipIntensity = 3.5f;
        [Tooltip("Degrees per second the pips circle.")] public float pipOrbit = 420f;
        [Tooltip("Half width of the ellipse, canvas pixels.")] public float pipRadiusX = 150;
        [Tooltip("Half height of the ellipse, canvas pixels.")] public float pipRadiusY = 36;
        public float pipSize = 46;
        public float pipSizeFront = 14;
        [Tooltip("Degrees per second each pip turns.")] public float pipSpin = 300f;
        public float pipAlpha = 0.75f;
        public float pipAlphaFront = 0.25f;
        public float haloIntensity = 2.4f;
        public Vector2 haloSize = new Vector2(320, 80);
        public float haloAlpha = 0.6f;

        [Header("+N MOVES chip")]
        [Tooltip("Canvas pixels from the halo centre.")] public Vector2 chipOffset = new Vector2(0, -70);
        public float chipSize = 46;
        public float chipLife = 0.55f;
        public float chipRise = 40;
        public float chipPop = 1.5f;
    }
}
