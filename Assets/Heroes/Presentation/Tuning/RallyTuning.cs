using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Rally.cs (Moss Tender's rally). Defaults are the values the code used before part 8.
    /// Beat windows, horn timings, shake and hit-stop strengths and the delay steps between cards stay in code.</summary>
    public sealed class RallyTuning : TuningAsset
    {
        [Header("Colours")]
        public Color leaf = new Color(0.42f, 0.86f, 0.4f);
        public Color spring = new Color(0.82f, 1f, 0.6f);
        public Color gold = new Color(1f, 0.86f, 0.42f);
        public Color soil = new Color(0.32f, 0.22f, 0.12f);
        [Tooltip("Second colour of the clod shards.")] public Color clod = new Color(0.5f, 0.36f, 0.2f);
        [Tooltip("Dust puff colour (with alpha).")] public Color dustColour = new Color(0.3f, 0.22f, 0.12f, 0.55f);
        [Tooltip("Dark green of the vignette and the impact frame.")] public Color shade = new Color(0.09f, 0.23f, 0.12f);

        [Header("Banner")]
        [Tooltip("Canvas pixels above the card top.")] public Vector2 bannerOffset = new Vector2(0, 120);
        [Tooltip("Extra offset of the horn rings from the banner.")] public Vector2 hornOffset = new Vector2(60, 60);
        public float poleMat = 2.5f;
        public float clothMat = 2.2f;
        public float haloMat = 1.6f;
        public Vector2 poleSize = new Vector2(8, 10);
        public Vector2 clothSize = new Vector2(10, 70);
        public Vector2 clothPos = new Vector2(4, 60);
        public Vector2 haloPos = new Vector2(0, 40);
        public float poleWidth = 8;
        public float poleHeight = 200;
        public float poleRise = 100;
        public float poleDrop = 100;
        public float clothRise = 200;
        public float clothDrop = 140;
        public float clothX = 4;
        public float clothLength = 150;
        public float clothHeight = 70;
        public float clothFlutter = 6;
        public float haloSize = 340;
        public float haloAlpha = 0.5f;
        [Tooltip("Degrees the cloth sways each way.")] public float swayDeg = 6f;
        [Tooltip("Cloth colour mix toward spring: base and swing.")] public float clothMixBase = 0.3f;
        public float clothMixSwing = 0.3f;

        [Header("Horn rings")]
        public float hornRingFrom = 30;
        public float hornRingToBase = 260;
        public float hornRingToStep = 60;
        public float hornRingLife = 0.4f;
        public float hornRingIntensity = 2.4f;
        public float hornGlowSize = 200;
        public float hornGlowLife = 0.2f;
        public float hornGlowIntensity = 2.5f;
        public float hornCardGlow = 0.3f;

        [Header("Seed motes")]
        public int moteCount = 20;
        public float moteInward = 240;
        public float moteOrbit = 180;
        public float moteSizeMin = 8;
        public float moteSizeMax = 16;
        public float moteLifeMin = 0.4f;
        public float moteLifeMax = 0.5f;

        [Header("Release")]
        public float releaseGlowSize = 360;
        public float releaseGlowLife = 0.22f;
        public float releaseGlowIntensity = 3f;
        public float releaseRingFrom = 30;
        public float releaseRingTo = 220;
        public float releaseRingLife = 0.25f;
        public float releaseRingIntensity = 3f;
        [Tooltip("Sideways spacing of the three seeds, canvas pixels.")] public float seedSpread = 30;
        public float seedWidthMid = 46;
        public float seedWidthSide = 34;
        public float seedArcBase = 120;
        public float seedArcPerDist = 0.25f;
        public float seedArcPerSeed = 30;
        public float seedIntensity = 3f;
        public int seedTrail = 9;
        public float aloneRingFrom = 40;
        public float aloneRingTo = 300;
        public float aloneRingLife = 0.35f;
        public float aloneRingIntensity = 2f;

        [Header("Boss clod hit")]
        public float clodGlowSize = 420;
        public float clodGlowLife = 0.25f;
        public float clodGlowIntensity = 2.8f;
        public float clodRingFrom = 40;
        public float clodRingTo = 320;
        public float clodRingLife = 0.3f;
        public float clodRingIntensity = 2.5f;
        public int clodShards = 12;
        public int dustCount = 5;
        public float dustLifeMin = 0.4f;
        public float dustLifeMax = 0.6f;

        [Header("Charge bar surge")]
        public float surgeMat = 3f;
        public float surgeLife = 0.32f;
        public Vector2 surgeStartSize = new Vector2(40, 60);
        [Tooltip("Canvas pixels the surge travels each way along the bar.")] public float surgeTravel = 84;
        public float surgeWidthBase = 90;
        public float surgeWidthGain = 80;
        public float surgeHeight = 70;
        public Vector2 barSize = new Vector2(176, 38);
        public float barMat = 2.4f;
        public float barLife = 0.35f;
        public float barAlpha = 0.7f;

        [Header("Chevrons")]
        [Tooltip("Where the chevrons start, from the card centre.")] public Vector2 chevronFrom = new Vector2(0, -170);
        public float chevronLife = 0.4f;
        public float chevronRise = 360;
        public float chevronMat = 2.8f;
        public Vector2 chevronSize = new Vector2(70, 16);
        public float chevronGap = 26;
        public float chevronTilt = 35;

        [Header("Leaf burst")]
        public int leafCount = 10;
        public float leafAngle = 90;
        public float leafArc = 150;
        public float leafSpeedMin = 200;
        public float leafSpeedMax = 520;
        public float leafGravity = 700;
        public float leafSpin = 540;
        public float leafSizeMin = 12;
        public float leafSizeMax = 22;
        public float leafIntensity = 2f;
        public float cardGlow = 0.5f;

        [Header("Ready ring")]
        public float readyRingFrom = 60;
        public float readyRingTo = 260;
        public float readyRingLife = 0.4f;
        public float readyRingIntensity = 3f;
        public float readyFrameLife = 0.4f;
        public float readyFrameIntensity = 2.8f;
    }
}
