using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Ban.cs (Wren's eclipse and the banned colour ribbon). Defaults are the values the code
    /// used before part 8. The beat windows stay in code.</summary>
    public sealed class BanTuning : TuningAsset
    {
        [Header("Colours")]
        public Color corona = new Color(1f, 0.9f, 0.75f);
        public Color dusk = new Color(0.6f, 0.4f, 1f);
        [Tooltip("The black moon disc.")] public Color moon = new Color(0.03f, 0.015f, 0.05f);
        [Tooltip("Strike line tint mixes the corona towards this.")] public Color strikeTint = new Color(1f, 0.35f, 0.4f);
        public Color ribbonColour = new Color(0.14f, 0.07f, 0.2f);
        [Range(0, 1)] public float ribbonAlpha = 0.92f;
        [Tooltip("How far the dusk vignette is dimmed (multiplier on dusk).")] public float vignetteDim = 0.3f;

        [Header("Thread")]
        [Tooltip("Hand point on the figure, in figure pixels.")] public Vector2 hand = new Vector2(60, 240);
        public float threadLength = 900;
        public float threadWidth = 6;
        [Tooltip("Degrees the thread swings each way.")] public float threadSwing = 8;
        public float handGlowBase = 100;
        public float handGlowGain = 160;

        [Header("Eclipse")]
        [Tooltip("Canvas pixels the eclipse sits above the boss centre.")] public Vector2 skyOffset = new Vector2(0, 40);
        [Tooltip("Canvas pixels above the card top where the dusk glow starts.")] public Vector2 fromOffset = new Vector2(0, 20);
        public float fromGlowSize = 240;
        public float coronaSize = 560;
        public float coronaTotalityGain = 260;
        public float coronaAlphaBase = 0.7f;
        public float coronaAlphaTotality = 0.3f;
        public float coronaRingSize = 300;
        public float moonSize = 290;
        [Tooltip("Where the moon starts, relative to the eclipse centre.")] public Vector2 moonStart = new Vector2(-360, 90);

        [Header("Totality")]
        [Tooltip("Diamond ring flare, relative to the eclipse centre.")] public Vector2 diamondOffset = new Vector2(105, 95);
        public float diamondGlowSize = 300;
        public float diamondStarSize = 340;
        public float diamondStarSpin = 40;
        public float shadowRingFrom = 150;
        public float shadowRingTo = 520;
        public float coronaRingFrom = 40;
        public float coronaRingTo = 320;
        public int moteCount = 20;
        public float moteRadius = 160;
        public float moteGravity = 120;
        public float moteLifeMin = 0.4f;
        public float moteLifeMax = 0.7f;

        [Header("Ribbon")]
        [Tooltip("Canvas y of the board's top edge, just above the top row.")] public float edge = 1612;
        public float ribbonX = 540;
        public float ribbonWidth = 1000;
        public float ribbonHeight = 22;
        [Tooltip("Canvas pixels the ribbon sags before it snaps taut.")] public float ribbonSag = 24;
        public float lineHeight = 4;
        public float lineLift = 11;

        [Header("Banned gem")]
        [Tooltip("Gem position relative to the ribbon centre.")] public Vector2 gemOffset = new Vector2(0, -6);
        public float gemGlowSize = 220;
        public float gemGlowAlpha = 0.8f;
        public float gemSize = 110;
        [Tooltip("How much the gem darkens when struck.")] public float gemDim = 0.35f;
        public float strikeLength = 170;
        public float strikeHeight = 12;
        [Tooltip("Degrees of the strike line.")] public float strikeAngle = -40;
        public int glintCount = 5;
    }
}
