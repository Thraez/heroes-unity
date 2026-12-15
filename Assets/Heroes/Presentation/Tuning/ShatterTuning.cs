using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Shatter.cs and ShatterSig.cs (Wren's Eclipse, shattered: the shadow that
    /// crosses the board, the dark shell on every gem of the doomed colour, the cracks at the hit and the break when
    /// the rules take the gems). The beat windows stay in code.</summary>
    public sealed class ShatterTuning : TuningAsset
    {
        [Header("Shadow across the board")]
        [Tooltip("Timeline window of the sweep (0.9 is the hit).")] public Vector2 sweepTime = new Vector2(0.62f, 0.88f);
        [Tooltip("Width and height of the shadow, canvas pixels. As tall as the board.")] public Vector2 sweepSize = new Vector2(520, 1040);
        [Tooltip("Canvas pixels from the middle of the board (read from the board cells) to the centre of the shadow.")] public float sweepY = 0;
        [Tooltip("Canvas pixels past each board edge where the sweep starts and ends.")] public float sweepOver = 300;
        public Color sweepColour = new Color(0.07f, 0.03f, 0.13f);
        [Range(0, 1)] public float sweepAlpha = 0.6f;
        [Tooltip("A thin dusk edge on the leading side of the shadow.")] public Color edgeColour = new Color(0.71f, 0.48f, 1f);
        [Range(0, 1)] public float edgeAlpha = 0.5f;
        public float edgeWidth = 26;

        [Header("Dark shell on each doomed gem")]
        [Tooltip("Canvas pixels across (the board gem is 176).")] public float shellSize = 184;
        public Color shellColour = new Color(0.09f, 0.04f, 0.16f);
        [Range(0, 1)] public float shellAlpha = 0.82f;
        [Tooltip("Seconds for a shell to close over its gem once the shadow reaches it.")] public float shellIn = 0.08f;
        [Tooltip("Dusk rim round each shell (additive, kept dim).")] public Color rimColour = new Color(0.55f, 0.3f, 0.95f);
        [Range(0, 1)] public float rimAlpha = 0.55f;
        public float rimSize = 214;
        [Tooltip("Real seconds a shell may wait for the rules to take its gem before it lets go by itself.")] public float shellMaxLife = 6f;

        [Header("Cracks (at the hit)")]
        public int cracks = 3;
        [Tooltip("Length and thickness of one crack, canvas pixels.")] public Vector2 crackSize = new Vector2(150, 12);
        public Color crackColour = new Color(0.9f, 0.8f, 1f);
        [Range(0, 1)] public float crackAlpha = 0.85f;
        [Tooltip("Seconds for the cracks to run across a shell.")] public float crackIn = 0.06f;

        [Header("Boss hit")]
        public int bossShards = 12;
        public float bossGlowSize = 360;
        [Range(0, 1)] public float bossGlowAlpha = 0.35f;

        [Header("Break (when the gems go)")]
        [Tooltip("Dark shell pieces thrown by each gem.")] public int shellShards = 5;
        public float shardSpeedMin = 300;
        public float shardSpeedMax = 800;
        public float shardSizeMin = 22;
        public float shardSizeMax = 44;
        public float shardGravity = 2000;
        [Tooltip("Gem-colour sparks of each pop (1 is the plain blast pop).")] public float popSparks = 1f;
        [Tooltip("One dusk ring from the middle of the broken gems, canvas pixels across at start and end.")] public Vector2 ring = new Vector2(160, 620);
        public float ringLife = 0.35f;
        [Range(0, 1)] public float ringBright = 0.9f;
        public int shake = 3;
        public int hitStop = 1;
        [Tooltip("Preview only (no rules behind it): seconds after the hit before the gems break.")] public float previewBreak = 0.45f;
    }
}
