using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Revive.cs (Brann's Rekindle). Defaults are the values the code used before part 8.
    /// Beat windows, the cast delays between cards, shake and hit-stop strengths and the wing pivot stay in code.</summary>
    public sealed class ReviveTuning : TuningAsset
    {
        [Header("Colours")]
        public Color ember = new Color(1f, 0.42f, 0.16f);
        public Color flame = new Color(1f, 0.72f, 0.32f);
        public Color whiteGold = new Color(1f, 0.94f, 0.78f);
        public Color ash = new Color(0.2f, 0.12f, 0.1f);
        [Tooltip("Alpha of the ash smoke at the boss.")] [Range(0, 1)] public float ashAlpha = 0.6f;
        [Tooltip("Heal colour on the standing cards.")] public Color mend = new Color(1f, 0.82f, 0.55f);

        [Header("Smouldering figure (over each fallen card)")]
        public float figureMat = 2.2f;
        public float figureWidth = 150;
        public float figureHeightBase = 160;
        public float figureHeightGain = 300;
        public float figureScaleBase = 0.95f;
        public float figureScaleFlick = 0.05f;
        [Tooltip("Canvas pixels from the card centre when the figure starts.")] public float figureDrop = -120;
        public float figureRise = 150;
        [Tooltip("Flicker brightness: base and swing.")] public float flickBase = 0.8f;
        public float flickSwing = 0.2f;
        public float figureColourMix = 0.6f;
        public float figureAlpha = 0.85f;

        [Header("Hot core")]
        public Vector2 coreOffset = new Vector2(0, 40);
        public float coreMat = 3.5f;
        public float coreSizeBase = 30;
        public float coreSizeGain = 90;
        public float corePulse = 0.15f;

        [Header("Wind-up")]
        [Tooltip("How far the vignette tints toward ember (colour times this).")] public float vignetteDim = 0.4f;
        public float ashRate = 60;
        public float ashDuration = 0.5f;
        public float ashRadius = 80;
        public float ashGravity = -500;
        public float ashLifeMin = 0.5f;
        public float ashLifeMax = 0.8f;
        public float ashSizeMin = 8;
        public float ashSizeMax = 16;
        public Vector2 ashOffset = new Vector2(0, -180);
        public int moteCount = 24;
        public float moteInward = 200;
        public float moteOrbit = 160;
        public float moteLifeMin = 0.45f;
        public float moteLifeMax = 0.55f;
        public Vector2 moteOffset = new Vector2(0, 40);
        [Header("Lantern and wash")]
        public float lanternSize = 260;
        public float lanternLife = 0.6f;
        public float lanternIntensity = 2.2f;
        public float lanternFade = 0.5f;
        public float washSize = 300;
        public float washLife = 0.5f;
        public float washIntensity = 1.4f;
        public float washFade = 0.6f;

        [Header("Release")]
        public Vector2 sparkFromOffset = new Vector2(0, 30);
        public float releaseGlowSize = 340;
        public float releaseGlowLife = 0.22f;
        public float releaseGlowIntensity = 3.5f;
        public float releaseRingFrom = 30;
        public float releaseRingTo = 220;
        public float releaseRingLife = 0.25f;
        public float releaseRingIntensity = 3f;
        public Vector2 sparkToOffset = new Vector2(0, 40);
        public float sparkLife = 0.27f;
        public float sparkWidth = 70;
        public float sparkArc = 380;
        public float sparkIntensity = 4f;
        public int sparkTrail = 14;
        public float rippleFrom = 40;
        public float rippleTo = 180;
        public float rippleLife = 0.4f;
        public float rippleIntensity = 1.8f;

        [Header("Phoenix (scaled by the caster size)")]
        public Vector2 pillarOffset = new Vector2(0, -230);
        public float flamePillarWidth = 170;
        public float flamePillarHeight = 720;
        public float flamePillarLife = 0.5f;
        public float flamePillarIntensity = 2.8f;
        public float goldPillarWidth = 70;
        public float goldPillarHeight = 560;
        public float goldPillarLife = 0.4f;
        public float goldPillarIntensity = 3.6f;
        public float phoenixRingFrom = 50;
        public float phoenixRingTo = 300;
        public float phoenixRingLife = 0.4f;
        public float phoenixRingIntensity = 3f;
        public Vector2 emberRingOffset = new Vector2(0, -225);
        public float emberRingFrom = 40;
        public float emberRingTo = 260;
        public float emberRingLife = 0.4f;
        public float emberRingIntensity = 2.5f;
        public float emberRingFade = 0.3f;

        [Header("Wings")]
        public Vector2 wingRoot = new Vector2(0, 60);
        public float wingMat = 3f;
        public float wingLife = 0.45f;
        public float wingBack = -10;
        public float wingSwing = 45;
        public float wingWidth = 260;
        public float wingHeight = 130;
        public float wingHeightBase = 0.6f;
        public float wingHeightGain = 0.4f;

        [Header("Fountain and embers")]
        public Vector2 fountainOffset = new Vector2(0, -120);
        public int fountainCount = 22;
        public float fountainArc = 50;
        public float fountainGravity = 700;
        public float fountainSpeedMin = 600;
        public float fountainSpeedMax = 1200;
        public int phoenixEmbers = 30;
        public float phoenixEmberRadius = 100;
        public float phoenixEmberGravity = -320;
        public float phoenixEmberLifeMin = 0.5f;
        public float phoenixEmberLifeMax = 0.9f;
        public float phoenixGlowSize = 420;
        public float phoenixGlowLife = 0.3f;
        public float phoenixGlowIntensity = 3.2f;
        public float phoenixGlowFade = 0.1f;
        public float frameLife = 0.45f;
        public float frameIntensity = 3f;
        public float frameThick = 10;
        public float phoenixCardGlow = 0.5f;

        [Header("Boss cinders")]
        public float bossGlowSize = 520;
        public float bossGlowLife = 0.3f;
        public float bossGlowIntensity = 3f;
        public float bossRingFrom = 40;
        public float bossRingTo = 380;
        public float bossRingLife = 0.35f;
        public float bossRingIntensity = 3f;
        public int cinderCount = 24;
        public float cinderRadius = 140;
        public float cinderSpeedMax = 420;
        public float cinderLifeMin = 0.5f;
        public float cinderLifeMax = 0.9f;
        public int ashCount = 6;
        public float ashPuffLifeMin = 0.5f;
        public float ashPuffLifeMax = 0.7f;
        public float flashAlpha = 0.25f;

        [Header("Heal pulse on the standing")]
        public float healRingFrom = 40;
        public float healRingTo = 200;
        public float healRingLife = 0.4f;
        public float healRingIntensity = 2f;
        public float healGlowSize = 280;
        public float healGlowLife = 0.35f;
        public float healGlowIntensity = 1.8f;
        public float healGlowFade = 0.2f;
        [Tooltip("Canvas pixels above the HP bar where the plus glyphs sit.")] public Vector2 plusOffset = new Vector2(0, 30);
        public float plusSize = 36;
        public float plusLife = 0.45f;
        public float plusRise = 100;
        public int healEmbers = 8;
        public float healEmberRadius = 70;
        public float healEmberGravity = -260;
        public float healEmberLifeMin = 0.4f;
        public float healEmberLifeMax = 0.7f;
        public float healCardGlow = 0.4f;
    }
}
