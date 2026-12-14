using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/HealX.cs (Mirel Tidecall, Undertow). Defaults are the values the code used before part 8.
    /// Beat windows, shake and hit-stop strengths and the scaling by gem count (the 10 gem cap) stay in code.</summary>
    public sealed class HealXTuning : TuningAsset
    {
        [Header("Colours")]
        [Tooltip("Tide core, a touch deeper.")] public Color sea = new Color(0.18f, 0.62f, 1f);
        public Color foam = new Color(0.82f, 0.97f, 1f);
        [Tooltip("Heal green-aqua for the plus glyphs.")] public Color mend = new Color(0.55f, 1f, 0.78f);

        [Header("Droplets")]
        public float phaseStep = 0.73f;
        public float dropIntensity = 3f;
        public float bobSpeed = 9f;
        public float bobAmount = 8f;
        [Tooltip("Canvas pixels the droplet lifts off its gem.")] public float lift = 46;
        public float swellGain = 0.35f;
        public float dropSizeMin = 30;
        public float dropSizeGain = 60;
        public float colourSpeed = 14f;
        [Tooltip("Vignette colour multiplier during the wind-up.")] public float vignetteMul = 0.45f;

        [Header("Lift splash")]
        public float liftRingFrom = 20;
        public float liftRingTo = 90;
        public float liftRingLife = 0.35f;
        public float liftRingWidth = 2f;
        public int liftGlintCount = 3;
        public float liftGlintMin = 18;
        public float liftGlintMax = 30;

        [Header("Caster hum")]
        public float humGlowSize = 260;
        public float humGlowLife = 0.6f;
        public float humGlowIntensity = 1.8f;
        public float humGlowFade = 0.5f;
        public float humCardGlow = 0.6f;

        [Header("Release bolts")]
        public Vector2 boltFromOffset = new Vector2(0, 46);
        [Tooltip("Random spread of the landing spot on the card, canvas pixels.")] public float landX = 50;
        public float landYMin = 40;
        public float landYMax = 140;
        [Tooltip("Seconds every bolt takes.")] public float boltLife = 0.26f;
        public float boltWidth = 46;
        public float boltTrail = 140;
        public float boltTrailStep = 30;
        public float boltIntensity = 3f;
        public int boltHead = 8;
        public float bossRingFrom = 40;
        public float bossRingTo = 380;
        public float bossRingLife = 0.4f;
        public float bossRingWidth = 2f;
        public float bossRing2From = 30;
        public float bossRing2To = 300;
        public float bossGlowSize = 300;
        public float bossGlowLife = 0.2f;
        public float bossGlowIntensity = 3f;

        [Header("Boss hit")]
        public float hitGlowSize = 520;
        public float hitGlowLife = 0.28f;
        public float hitGlowIntensity = 3f;
        public float hitRingFrom = 40;
        public float hitRingTo = 360;
        public float hitRingLife = 0.35f;
        public float hitRingWidth = 2.5f;
        public int sprayCount = 18;
        public float sprayGravity = 1400;
        public float spraySpeedMax = 1000;

        [Header("Cards")]
        [Tooltip("Seconds of ripple delay per card away from the caster.")] public float rippleStep = 0.03f;
        public Vector2 ringUpOffset = new Vector2(0, 60);
        public float ringUpFrom = 30;
        public float ringUpTo = 150;
        public float ringUpGain = 60;
        public float ringUpLife = 0.4f;
        public float ringUpWidth = 2.5f;
        public Vector2 ringDownOffset = new Vector2(0, -170);
        public float ringDownFrom = 30;
        public float ringDownTo = 160;
        public float ringDownLife = 0.4f;
        public float ringDownWidth = 2f;
        public float ringDownFlat = 0.3f;
        public Vector2 pillarOffset = new Vector2(0, -200);
        [Tooltip("Share of mend green in the pillar colour.")] public float pillarMend = 0.4f;
        public float pillarWidth = 120;
        public float pillarWidthGain = 60;
        public float pillarHeight = 420;
        public float pillarHeightGain = 160;
        public float pillarLife = 0.45f;
        public float pillarIntensity = 2.2f;
        public float cardGlowSize = 300;
        public float cardGlowGain = 120;
        public float cardGlowLife = 0.4f;
        public float cardGlowIntensity = 1.8f;
        public float cardGlowFade = 0.2f;
        public float cardGlowLevel = 0.5f;

        [Header("Splash")]
        public int splashCount = 8;
        public int splashCountGain = 10;
        public float splashAngle = 90;
        public float splashArc = 80;
        public float splashSpeedMin = 300;
        public float splashSpeedMax = 700;
        public float splashGravity = 1800;
        public float splashSizeMin = 8;
        public float splashSizeMax = 16;
        public float splashLifeMax = 0.6f;

        [Header("Motes")]
        public int moteCount = 6;
        public int moteCountGain = 10;
        public float moteRadius = 70;
        public float moteGravity = -300;
        public float moteLifeMin = 0.5f;
        public float moteLifeMax = 0.8f;

        [Header("Plus glyphs")]
        public int plusCount = 1;
        public int plusCountGain = 2;
        public float plusX = 50;
        public float plusYMin = -40;
        public float plusYMax = 100;
        public float plusSize = 34;
        public float plusSizeGain = 10;
        public float plusLife = 0.45f;
        public float plusRise = 110;
        public float plusStep = 0.06f;

        [Header("Flash")]
        public float flashAlpha = 0.12f;
        public float flashGain = 0.12f;
    }
}
