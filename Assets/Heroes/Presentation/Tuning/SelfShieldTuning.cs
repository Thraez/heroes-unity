using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/SelfShield.cs (Orrin's Bulwark). Defaults are the values the code used before part 8.
    /// Beat windows (slab fall and thud times), the guard-passive delay and the shake and hit-stop strengths stay in code.</summary>
    public sealed class SelfShieldTuning : TuningAsset
    {
        [Header("Colours")]
        public Color sun = new Color(1f, 0.78f, 0.3f);
        public Color sunWhite = new Color(1f, 0.95f, 0.78f);
        public Color sand = new Color(0.72f, 0.58f, 0.38f);
        public Color sandDark = new Color(0.46f, 0.35f, 0.2f);
        [Tooltip("Outline on the neighbour cards.")] public Color brass = new Color(0.85f, 0.62f, 0.3f);
        [Tooltip("Dark gold of the vignette and the impact frame (#4a3410).")] public Color goldFill = new Color(0.29f, 0.2f, 0.06f);

        [Header("Sun haze")]
        public float hazeMat = 1.8f;
        public Vector2 hazeSize = new Vector2(320, 520);
        public float hazeScaleBase = 0.5f;
        public float hazeScaleGain = 0.5f;
        public float hazeFlicker = 0.06f;
        public float hazeAlpha = 0.8f;

        [Header("Slabs")]
        [Tooltip("Canvas pixels from the card centre to the left pillar landing spot.")] public Vector2 pillarLeft = new Vector2(-100, -40);
        public Vector2 pillarRight = new Vector2(100, -40);
        public Vector2 pillarSize = new Vector2(54, 330);
        [Tooltip("Canvas pixels above the landing spot where the pillars start.")] public float pillarFall = 700;
        public Vector2 slabLand = new Vector2(0, 10);
        public Vector2 slabSize = new Vector2(200, 300);
        public float slabFall = 900;
        public float releaseGlowSize = 300;
        public float releaseGlowLife = 0.2f;
        public float releaseGlowIntensity = 3f;
        [Tooltip("Width of the blob shadow as a multiple of the slab width.")] public float shadowWidth = 1.6f;
        public float shadowHeight = 60;
        public float shadowAlpha = 0.45f;
        [Tooltip("Size of the lighter face as a multiple of the slab.")] public float faceScale = 0.84f;
        public float faceDrop = 4;
        [Tooltip("How much the slab squashes on landing (0.08 = 8%).")] public float squashAmount = 0.08f;
        public float sunMat = 2.6f;
        public Vector2 sunOffset = new Vector2(0, 20);
        [Tooltip("Carved sun size as a multiple of the slab width.")] public float sunScale = 0.75f;
        public float crackMat = 3f;
        public Vector2 crack1Pos = new Vector2(-30, -50);
        public Vector2 crack1Size = new Vector2(110, 14);
        public float crack1Angle = 115;
        public Vector2 crack2Pos = new Vector2(35, -10);
        public Vector2 crack2Size = new Vector2(90, 12);
        public float crack2Angle = -60;
        public float litBase = 0.35f;
        public float litGain = 0.65f;
        public float crackBase = 0.5f;
        public float crackGain = 0.5f;

        [Header("Grit (wind-up)")]
        public int gritCount = 18;
        public float gritInward = 220;
        public float gritOrbit = 90;
        public float gritSizeMin = 6;
        public float gritSizeMax = 12;
        public float gritLifeMin = 0.4f;
        public float gritLifeMax = 0.5f;
        public float gritIntensity = 2f;

        [Header("Thud dust (small pillars, then the big slab)")]
        public Vector2 thudLeft = new Vector2(-100, -205);
        public Vector2 thudRight = new Vector2(100, -205);
        public Vector2 thudBig = new Vector2(0, -200);
        public Color dustColour = new Color(0.55f, 0.44f, 0.28f);
        public float dustAlphaSmall = 0.5f;
        public float dustAlphaBig = 0.7f;
        public int dustCountSmall = 4;
        public int dustCountBig = 10;
        public float dustRadiusSmall = 40;
        public float dustRadiusBig = 120;
        public float dustSizeMinSmall = 50;
        public float dustSizeMinBig = 80;
        public float dustSizeMaxSmall = 80;
        public float dustSizeMaxBig = 150;
        public float dustLifeMin = 0.35f;
        public float dustLifeMaxSmall = 0.45f;
        public float dustLifeMaxBig = 0.6f;
        public float dustGravity = -60;
        public float dustAngle = 90;
        public float dustArc = 160;
        public float dustSpeedMinSmall = 80;
        public float dustSpeedMinBig = 150;
        public float dustSpeedMaxSmall = 200;
        public float dustSpeedMaxBig = 420;
        public int chipCountSmall = 5;
        public int chipCountBig = 12;
        public float chipAngle = 90;
        public float chipArc = 140;
        public float chipSizeMin = 8;
        public float chipSizeMax = 18;
        public float chipSpeedMaxSmall = 500;
        public float chipSpeedMaxBig = 800;

        [Header("Boss bash")]
        public float bossGlowSize = 520;
        public float bossGlowLife = 0.3f;
        public float bossGlowIntensity = 3f;
        public float bossRingFrom = 50;
        public float bossRingTo = 420;
        public float bossRingLife = 0.35f;
        public float bossRingIntensity = 3f;
        public int bossChips = 10;

        [Header("Slam on his card")]
        public Vector2 groundRingOffset = new Vector2(0, -205);
        public float groundRingFrom = 60;
        public float groundRingTo = 420;
        public float groundRingLife = 0.4f;
        public float groundRingIntensity = 2.8f;
        public float groundRingFade = 0.25f;
        public float slamRingFrom = 60;
        public float slamRingTo = 260;
        public float slamRingLife = 0.3f;
        public float slamRingIntensity = 3f;
        public float slamGlowSize = 520;
        public float slamGlowLife = 0.3f;
        public float slamGlowIntensity = 3.2f;
        public float slamGlowFade = 0.1f;

        [Header("Gold rays")]
        public int rayCount = 9;
        public float raySpacing = 22;
        public float rayJitter = 6;
        public float rayLenMin = 260;
        public float rayLenMax = 420;
        public Vector2 rayOffset = new Vector2(0, 20);
        public float rayWidth = 34;
        public float rayMat = 2.8f;
        public float rayLife = 0.38f;
        [Tooltip("How much a ray thins by the end (0.6 = down to 40%).")] public float rayThin = 0.6f;

        [Header("Sparks and frame")]
        public int sparkCount = 16;
        public float sparkAngle = 90;
        public float sparkArc = 140;
        public float sparkSpeedMax = 1000;
        public float cardGlow = 0.6f;
        public float frameLife = 0.45f;
        public float frameIntensity = 1.5f;
        public float frameThick = 4;
    }
}
