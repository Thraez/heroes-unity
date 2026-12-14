using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Nuke.cs (Vessa Coalheart, Kiln Burst). Defaults are the values the code used before part 8.
    /// Beat windows, shake and hit-stop strengths stay in code.</summary>
    public sealed class NukeTuning : TuningAsset
    {
        [Header("Colours")]
        public Color heat = new Color(1f, 0.353f, 0.102f);
        public Color whiteHot = new Color(1f, 0.93f, 0.8f);
        public Color oxblood = new Color(0.353f, 0.102f, 0.078f);
        public Color chipColour = new Color(0.25f, 0.1f, 0.06f);
        public Color smokeColour = new Color(0.16f, 0.1f, 0.09f, 0.75f);

        [Header("Kiln core")]
        [Tooltip("Lantern on her shoulder in the character image's local pixels (1000 x 1500 rect, centre origin).")] public Vector2 lantern = new Vector2(-250, 400);
        public float coreIntensity = 3.5f;
        [Tooltip("Core size at the start, canvas pixels.")] public float coreSizeMin = 60;
        [Tooltip("Extra core size gained at full grow, canvas pixels.")] public float coreSizeGain = 420;
        [Tooltip("Share of the size that throbs.")] public float throbDepth = 0.12f;
        [Tooltip("Throb speed in radians per second.")] public float throbSpeed = 38f;
        public float coreAlphaRamp = 1.5f;
        [Tooltip("Vignette colour multiplier during the wind-up.")] public float vignetteMul = 0.6f;

        [Header("Heat motes")]
        public int moteCount = 24;
        public float moteInward = 320;
        public float moteOrbit = 260;
        public float moteLifeMin = 0.4f;
        public float moteLifeMax = 0.5f;
        public float moteSizeMin = 10;
        public float moteSizeMax = 20;

        [Header("Release")]
        [Tooltip("Canvas pixels above the casting card top.")] public Vector2 muzzleOffset = new Vector2(0, 20);
        public float muzzleGlowSize = 420;
        public float muzzleGlowLife = 0.22f;
        public float muzzleGlowIntensity = 4f;
        public float muzzleRingFrom = 30;
        public float muzzleRingTo = 200;
        public float muzzleRingLife = 0.25f;
        public float muzzleRingWidth = 3f;
        public int sprayCount = 16;
        public float sprayAngle = 90;
        public float sprayArc = 70;
        public float sprayGravity = 600;
        [Tooltip("Seconds the bolt flies.")] public float boltLife = 0.27f;
        public float boltWidth = 150;
        public float boltTrail = 60;
        public float boltIntensity = 4.5f;
        public int boltHead = 14;

        [Header("Impact glows")]
        public float whiteGlowSize = 900;
        public float whiteGlowLife = 0.35f;
        public float whiteGlowIntensity = 4f;
        public float heatGlowSize = 1300;
        public float heatGlowLife = 0.5f;
        public float heatGlowIntensity = 2.2f;
        public float punch = 1.4f;

        [Header("Impact rings")]
        [Tooltip("Canvas pixels the ground ring sits below the boss.")] public Vector2 groundOffset = new Vector2(0, -170);
        public float groundFrom = 60;
        public float groundTo = 700;
        public float groundLife = 0.45f;
        public float groundWidth = 3f;
        public float groundFlat = 0.3f;
        public float whiteRingFrom = 50;
        public float whiteRingTo = 520;
        public float whiteRingLife = 0.35f;
        public float whiteRingWidth = 3.5f;
        public float heatRingFrom = 40;
        public float heatRingTo = 440;
        public float heatRingLife = 0.35f;
        public float heatRingWidth = 3f;

        [Header("Impact particles")]
        public int sparkCount = 36;
        public float sparkSpeedMax = 1700;
        public int emberCount = 40;
        public float emberRadius = 160;
        public float emberSpeedMax = 320;
        public int chipCount = 14;

        [Header("Smoke")]
        public int smokeCount = 12;
        public float smokeRadius = 140;
        public float smokeGravity = -260;
        public Vector2 smokeOffset = new Vector2(0, 40);
        public int smokeEmberCount = 20;
        public float flashAlpha = 0.35f;
    }
}
