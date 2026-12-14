using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Frenzy.cs (Sola's afterimages, clock ring and speed lines). Defaults are the values the
    /// code used before part 8. The beat windows stay in code.</summary>
    public sealed class FrenzyTuning : TuningAsset
    {
        [Header("Colours")]
        public Color gold = new Color(1f, 0.82f, 0.3f);
        public Color pale = new Color(1f, 0.96f, 0.8f);
        [Tooltip("Frozen boss silhouette tint.")] public Color frost = new Color(0.78f, 0.84f, 0.95f);
        [Tooltip("Vignette and impact frame fill.")] public Color goldFill = new Color(0.29f, 0.2f, 0.06f);
        public float frostAlpha = 0.5f;
        public float frostFadeAlpha = 0.55f;

        [Header("World")]
        [Tooltip("Saturation drain before the impact.")] public float drainBefore = -50f;
        [Tooltip("Saturation drain on the impact, which seeps back.")] public float drainAfter = -75f;

        [Header("Afterimages of her card")]
        public int ghostCount = 3;
        public float ghostShift = 30;
        public float ghostShiftStep = 18;
        public float ghostAlpha = 0.22f;
        public float ghostAlphaStep = 0.05f;

        [Header("Ribbons")]
        public Vector2 ribbonSize = new Vector2(260, 90);
        [Tooltip("Radians per second the ribbons whirl.")] public float ribbonSpin = 14f;
        public float ribbonRadiusX = 130;
        public float ribbonRadiusY = 230;

        [Header("Release")]
        public float releaseGlowSize = 320;
        public float releaseRingFrom = 30;
        public float releaseRingTo = 240;

        [Header("Clock ring")]
        public Vector2 boardCentre = new Vector2(540, 1100);
        public float clockRadius = 540;
        public int beads = 24;
        public float beadSize = 20;
        public float majorBeadSize = 46;
        [Tooltip("Extra bead growth at the flare (0.8 = 80%).")] public float beadFlare = 0.8f;
        public float dialScale = 2.05f;
        public float dialAlpha = 0.35f;
        public float dialFlareAlpha = 0.65f;
        public float handLength = 0.92f;
        public float handWidth = 26;
        public float handGlowSize = 220;
        public float handRingFrom = 0.9f;
        public float handRingTo = 1.1f;

        [Header("Speed lines")]
        public int lineCount = 14;
        public float lineStartY = 640;
        public float lineGap = 68;
        public float lineJitter = 20;
        public float lineSpeedMin = 2600;
        public float lineSpeedMax = 3800;
        public float lineLenMin = 260;
        public float lineLenMax = 520;
        public float lineWidth = 12;
        public float lineStartX = 1300;
        public float lineTrack = 1600;
        public float lineAlpha = 0.6f;
        [Range(0, 1)] public float lineTint = 0.3f;

        [Header("Impact")]
        public float impactRingFrom = 50;
        public float impactRingTo = 420;
        public float impactGlowSize = 480;
        public float frostScale = 1.2f;

        [Header("Card afterimages")]
        public int afterCount = 3;
        public float stepOut = 34;
        public float afterAlpha = 0.32f;
        public float afterAlphaStep = 0.07f;
        public float afterDelay = 0.02f;
        public float slotDelay = 0.02f;
        public float frameAlpha = 0.32f;
        public int streakCount = 8;
        public float streakAngle = 180;
        public float streakArc = 20;
        public float streakSpeedMin = 900;
        public float streakSpeedMax = 1500;
        public float streakRadius = 160;
        public float streakLifeMin = 0.2f;
        public float streakLifeMax = 0.35f;
    }
}
