using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Burn.cs (Pyra's flint strikes, the skipping ember and the ember sigil). Defaults are the
    /// values the code used before part 8. The beat windows stay in code.</summary>
    public sealed class BurnTuning : TuningAsset
    {
        [Header("Colours")]
        public Color flint = new Color(1f, 0.78f, 0.42f);
        public Color ember = new Color(1f, 0.42f, 0.16f);
        [Tooltip("Smoke tint.")] public Color charColour = new Color(0.22f, 0.07f, 0.04f);
        public float smokeAlpha = 0.55f;
        [Tooltip("How far the ember vignette is dimmed (multiplier on ember).")] public float vignetteDim = 0.55f;
        [Tooltip("Flame tongue tint mixes ember towards flint by this much.")] [Range(0, 1)] public float tongueMix = 0.35f;

        [Header("Striking hand")]
        [Tooltip("The striking hand in the band art's pixels (centre origin).")] public Vector2 hand = new Vector2(150, 220);
        public float sparkBase = 40;
        public float sparkGain = 260;
        [Tooltip("Degrees per second the flint spark turns.")] public float sparkSpin = 90;
        public float glowBase = 120;
        public float glowGain = 340;
        public float glowAlpha = 0.8f;

        [Header("Flint strikes (three fans)")]
        public int fanCount = 10;
        public int fanCountStep = 4;
        public float fanAngle = -60;
        public float fanAngleStep = -20;
        public float fanArc = 80;
        public float fanSpeedMin = 400;
        public float fanSpeedMax = 1100;
        public float fanGravity = 1400;
        public float fanLifeMin = 0.25f;
        public float fanLifeMax = 0.45f;
        public float strikeGlow = 220;
        public float strikeGlowStep = 60;

        [Header("Skipping ember")]
        [Tooltip("Canvas pixels above the card top where it leaves.")] public Vector2 fromOffset = new Vector2(0, 20);
        public float fromGlowSize = 260;
        public int skipSparkCount = 10;
        public float skipSparkAngle = 80;
        public float skipSparkArc = 50;
        public float skipSparkSpeedMax = 900;
        public float skipSparkGravity = 1200;
        public float skipSparkLifeMax = 0.4f;
        [Tooltip("Where the ember lands, relative to the boss centre.")] public Vector2 landOffset = new Vector2(-40, -30);
        public float boltWidth = 70;
        public float boltArc = -160;
        public int crackleCount = 3;
        public float crackleRadius = 10;
        public float crackleLifeMin = 0.2f;
        public float crackleLifeMax = 0.35f;
        public float crackleGravity = -60;

        [Header("Impact")]
        public float impactGlowSize = 620;
        public float impactRingFrom = 40;
        public float impactRingTo = 380;
        public int burstCount = 28;
        public float burstSpeedMax = 1300;

        [Header("Ember sigil")]
        [Tooltip("Sigil centre relative to the boss centre.")] public Vector2 pinOffset = new Vector2(0, -20);
        public float sigilGlowStart = 200;
        public float sigilGlowSize = 260;
        public float sigilGlowAlpha = 0.9f;
        public float sigilStarSize = 150;
        public float sigilStarAngle = 45;
        [Tooltip("Degrees per second the sigil star turns.")] public float sigilStarSpin = 20;
        public float sigilRingFrom = 30;
        public float sigilRingTo = 120;
        [Tooltip("Canvas pixels from the sigil centre to each flame notch.")] public float notchRadius = 105;
        public float notchAngle = 45;
        public float notchAngleStep = 90;
        public Vector2 notchStart = new Vector2(30, 60);
        public Vector2 notchSize = new Vector2(34, 70);

        [Header("Body flames")]
        public float tongueRate = 40;
        public float tongueDuration = 0.32f;
        public float tongueLifeMin = 0.25f;
        public float tongueLifeMax = 0.4f;
        public float tongueSpeedMin = 160;
        public float tongueSpeedMax = 320;
        public float tongueAngle = 90;
        public float tongueArc = 30;
        public float tongueRadius = 170;
        public float tongueSizeMin = 40;
        public float tongueSizeMax = 80;
        public float tongueGravity = -300;
        public float tongueIntensity = 2.5f;
        public Vector2 tongueOffset = new Vector2(0, -120);
        public int riseCount = 26;
        public float riseRadius = 180;
        public float riseGravity = -280;
        public int smokeCount = 6;
        public float smokeRadius = 120;
        public float smokeGravity = -240;
        public Vector2 smokeOffset = new Vector2(0, 80);
    }
}
