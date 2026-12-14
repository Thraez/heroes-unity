using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Forge.cs (Garro's sun-hammer, anvil of light and board rim). Defaults are the values the
    /// code used before part 8. The beat windows stay in code.</summary>
    public sealed class ForgeTuning : TuningAsset
    {
        [Header("Colours")]
        public Color gold = new Color(1f, 0.76f, 0.26f);
        public Color whiteGold = new Color(1f, 0.95f, 0.8f);
        public Color orange = new Color(1f, 0.45f, 0.12f);
        public Color iron = new Color(0.16f, 0.12f, 0.1f);
        [Tooltip("Vignette and impact frame fill (#4a3410).")] public Color goldFill = new Color(0.29f, 0.2f, 0.06f);
        public Color smokeColour = new Color(0.2f, 0.15f, 0.1f, 0.55f);

        [Header("Places (canvas pixels)")]
        public Vector2 boardCentre = new Vector2(540, 1100);
        public Vector2 boardSize = new Vector2(1010, 1010);
        [Tooltip("The anvil rim, just under the bottom row of gems.")] public Vector2 anvil = new Vector2(540, 594);
        [Tooltip("Canvas y of the top of the hammer's arc.")] public float hammerTop = 1560;
        [Tooltip("Canvas pixels the hammer climbs.")] public float hammerRise = 220;
        [Tooltip("Canvas pixels above the anvil where the hammer head stops.")] public float hammerStop = 65;
        public float hammerX = 540;

        [Header("Anvil of light")]
        public Vector2 faceOffset = new Vector2(0, -30);
        public float faceWidth = 1200;
        public float faceHeight = 200;
        public float faceHitGain = 120;
        public float rimWidth = 980;
        public float rimHeight = 10;
        public float rimHitGain = 10;

        [Header("Hammer parts")]
        public Vector2 auraSize = new Vector2(520, 420);
        public Vector2 haftOffset = new Vector2(0, 150);
        public Vector2 haftSize = new Vector2(34, 260);
        public Vector2 headSize = new Vector2(260, 130);
        public Vector2 faceMarkOffset = new Vector2(0, -50);
        public Vector2 faceMarkSize = new Vector2(250, 26);
        public Vector2 sunOffset = new Vector2(0, 5);
        public Vector2 sunSize = new Vector2(150, 150);
        [Tooltip("Degrees the hammer leans at the start.")] public float tiltStart = -25;
        [Tooltip("Degrees of the small wind-back before the drop.")] public float windBack = 12;
        public float heatBase = 0.4f;
        public float heatPulse = 0.3f;
        public float heatSpeed = 20;

        [Header("Falling smear")]
        public Vector2 smearStart = new Vector2(240, 300);
        public Vector2 smearSize = new Vector2(220, 420);
        public float smearLift = 200;
        public float smearAlpha = 0.45f;

        [Header("Spark rain")]
        public Vector2 rainAt = new Vector2(540, 1680);
        public float rainRate = 40;
        public float rainDuration = 0.45f;
        public int rainCount = 1;
        public float rainRadius = 520;
        public float rainAngle = 270;
        public float rainArc = 30;
        public float rainSpeedMin = 300;
        public float rainSpeedMax = 600;
        public float rainGravity = 1400;
        public float rainLifeMin = 0.4f;
        public float rainLifeMax = 0.7f;
        public float rainSizeMin = 8;
        public float rainSizeMax = 16;
        public float glintGlowSize = 300;
        public float releaseGlowSize = 300;
        public int speedLines = 16;
        public float speedLineLength = 300;
        public float speedLineReach = 1300;

        [Header("Boss hit")]
        public float bossGlowSize = 460;
        public float bossRingFrom = 40;
        public float bossRingTo = 360;
        public int bossSparkCount = 14;

        [Header("Anvil strike")]
        public float strikeGlowSize = 700;
        public float ringAFrom = 60;
        public float ringATo = 900;
        public float ringBFrom = 40;
        public float ringBTo = 640;
        public Vector2 ringCOffset = new Vector2(0, 40);
        public float ringCFrom = 30;
        public float ringCTo = 260;
        public Vector2 fanOffset = new Vector2(0, 20);
        public int fanCount = 30;
        [Tooltip("Spray angle of the right fan, degrees; the left fan uses fanAngleLeft.")] public float fanAngleRight = 12;
        public float fanAngleLeft = 168;
        public float fanArc = 36;
        public float fanSpeedMin = 900;
        public float fanSpeedMax = 1900;
        public float fanGravity = 1300;
        public float fanLifeMin = 0.35f;
        public float fanLifeMax = 0.6f;
        public Vector2 fountainOffset = new Vector2(0, 30);
        public int fountainCount = 26;
        public float fountainAngle = 90;
        public float fountainArc = 70;
        public float fountainSpeedMin = 700;
        public float fountainSpeedMax = 1500;
        public float fountainGravity = 1600;
        public float fountainLifeMin = 0.4f;
        public float fountainLifeMax = 0.6f;
        public Vector2 smokeOffset = new Vector2(0, 40);
        public int smokeCount = 6;
        public float smokeRadius = 160;
        public float smokeLifeMin = 0.4f;
        public float smokeLifeMax = 0.6f;
        public float smokeGravity = -200;

        [Header("Card frames")]
        [Tooltip("Seconds the clang takes to reach the first card.")] public float frameDelay = 0.03f;
        [Tooltip("Extra seconds per 200 canvas pixels away from the anvil.")] public float frameDelayPer200 = 0.025f;
        public float frameAlpha = 0.4f;
        public float cardGlowSize = 220;
        public int glintCount = 3;
        public float glintRadius = 60;
        public float glintSizeMin = 40;
        public float glintSizeMax = 64;

        [Header("Board rim")]
        public float rimThickness = 14;
        public float rimGlowScale = 1.5f;
        public float rimGlowAlpha = 0.3f;
        public float rimPulse = 0.025f;
    }
}
