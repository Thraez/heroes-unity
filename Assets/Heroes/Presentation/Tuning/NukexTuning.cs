using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Nukex.cs (Oska's riptide nuke). Defaults are the values the code used before part 8.
    /// The beat windows, the tooth cap and the shake and hit-stop strengths stay in code.</summary>
    public sealed class NukexTuning : TuningAsset
    {
        [Header("Colours")]
        public Color deep = new Color(0.16f, 0.52f, 1f);
        public Color crest = new Color(0.75f, 0.95f, 1f);
        [Tooltip("Colour of the heal glow on the cards.")] public Color life = new Color(0.45f, 1f, 0.6f);

        [Header("Riptide swirl")]
        [Tooltip("Canvas pixels above the card centre where the swirl is centred.")] public Vector2 maw = new Vector2(0, 180);
        [Tooltip("Number of tooth glints in the ring.")] public int swirlCount = 8;
        public float swirlMat = 3f;
        [Tooltip("Degrees per second at the start.")] public float spinBase = 200;
        [Tooltip("Extra degrees per second at full wind-up.")] public float spinGain = 500;
        [Tooltip("Ring squash (1 = round).")] public float squash = 0.55f;
        [Tooltip("Ring radius at the start, canvas pixels.")] public float radiusStart = 330;
        [Tooltip("Radius the ring closes in by, canvas pixels.")] public float radiusClose = 170;
        [Tooltip("Size of a tooth glint, canvas pixels.")] public Vector2 toothSize = new Vector2(34, 54);
        public float toothScaleMin = 0.7f;
        public float toothScaleGain = 0.5f;
        public float glowMat = 2.2f;
        public float glowSize = 150;
        public float glowGain = 420;
        public float glowAlpha = 0.8f;

        [Header("Wind-up")]
        [Tooltip("How far the vignette tints toward deep blue (colour times this).")] public float vignetteDim = 0.45f;

        [Header("Gem flare and tooth")]
        public float flareGlowSize = 230;
        public float flareGlowLife = 0.2f;
        public float flareGlowIntensity = 3.5f;
        public float flareGlowFade = 0.25f;
        public float flareRingFrom = 30;
        public float flareRingTo = 120;
        public float flareRingLife = 0.22f;
        public float flareRingIntensity = 3f;
        [Tooltip("Random spread of the tooth target around the boss, canvas pixels (x).")] public float aimJitterX = 50;
        [Tooltip("Random spread of the tooth target around the boss, canvas pixels (y).")] public float aimJitterY = 40;
        public float toothWidth = 54;
        [Tooltip("Sideways arc of the tooth, canvas pixels.")] public float toothArc = 140;
        public float toothIntensity = 4f;
        public int toothTrail = 8;

        [Header("Thin hit (no Tide gems)")]
        public float thinLife = 0.27f;
        public float thinWidth = 40;
        public float thinArc = 60;
        public float thinIntensity = 3f;
        public int thinTrail = 6;

        [Header("Impact glows")]
        public float glowCrestBase = 500;
        public float glowCrestGain = 500;
        public float glowCrestLife = 0.32f;
        public float glowCrestIntensity = 4f;
        public float glowCrestFade = 0.08f;
        public float glowDeepBase = 800;
        public float glowDeepGain = 600;
        public float glowDeepLife = 0.45f;
        public float glowDeepIntensity = 2.2f;
        public float glowDeepFade = 0.1f;

        [Header("Wave crest")]
        [Tooltip("Canvas pixels below the boss centre where the flat wave ring starts.")] public Vector2 waveOffset = new Vector2(0, -150);
        public float waveFrom = 60;
        public float waveToBase = 420;
        public float waveToGain = 360;
        public float waveLife = 0.45f;
        public float waveIntensity = 3f;
        public float waveFade = 0.35f;
        public float ringFrom = 40;
        public float ringToBase = 300;
        public float ringToGain = 240;
        public float ringLife = 0.32f;
        public float ringIntensity = 3.5f;

        [Header("Curl")]
        public float curlMat = 3f;
        public float curlLife = 0.32f;
        public Vector2 curlOffset = new Vector2(0, 60);
        public Vector2 curlSize = new Vector2(500, 220);
        public float curlWidthBase = 500;
        public float curlWidthGain = 500;
        public float curlHeightBase = 200;
        public float curlHeightGain = 120;
        public float curlScaleMin = 0.6f;
        public float curlScaleGain = 0.6f;
        public float curlRise = 80;

        [Header("Spray and shards")]
        public int sprayCount = 20;
        public int sprayCountGain = 30;
        public float sprayLifeMin = 0.4f;
        public float sprayLifeMax = 0.7f;
        public float spraySpeedMin = 500;
        public float spraySpeedMaxBase = 1200;
        public float spraySpeedMaxGain = 500;
        public float spraySizeMin = 12;
        public float spraySizeMax = 26;
        public float sprayAngle = 90;
        public float sprayArc = 200;
        public float sprayGravity = 2200;
        public float sprayDrag = 0.04f;
        public float sprayIntensity = 2.5f;
        public int shardCount = 8;
        public int shardCountGain = 10;

        [Header("Foam on the cards")]
        public int foamCount = 10;
        public float foamLifeMin = 0.3f;
        public float foamLifeMax = 0.45f;
        public float foamSpeedMin = 100;
        public float foamSpeedMax = 260;
        public float foamSizeMin = 14;
        public float foamSizeMax = 28;
        public float foamAngle = -90;
        public float foamArc = 50;
        public float foamRadius = 70;
        public float foamGravity = 1400;
        public float foamIntensity = 2f;
        public Vector2 foamOffset = new Vector2(0, 160);
        public float cardGlowSize = 260;
        public float cardGlowLife = 0.3f;
        public float cardGlowIntensity = 2.8f;
        public float cardGlowFade = 0.12f;
        public int motesCount = 6;
        public int motesCountGain = 10;
        public float motesRadius = 60;
        public float motesGravity = -300;
        public float motesLifeMin = 0.35f;
        public float motesLifeMax = 0.55f;

        [Header("Flash")]
        public float flashBase = 0.2f;
        public float flashGain = 0.2f;
    }
}
