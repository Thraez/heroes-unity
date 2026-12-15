using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Wash.cs and WashSig.cs (Mirel's Undertow, washed: the water that rises over the
    /// bottom rows in the wind-up and the wave that washes them away when the rules take the gems). Positions come from
    /// the board cells (FightLayout), so only sizes and timings live here. The beat windows stay in code.</summary>
    public sealed class WashTuning : TuningAsset
    {
        [Header("Water rising over the doomed rows (wind-up)")]
        [Tooltip("Timeline window in which the water rises (0.9 is the hit).")] public Vector2 riseTime = new Vector2(0.55f, 0.88f);
        public Color water = new Color(0.16f, 0.5f, 0.95f);
        [Range(0, 1)] public float waterAlpha = 0.42f;
        [Tooltip("A brighter line along the water's top edge.")] public Color surface = new Color(0.7f, 0.92f, 1f);
        [Range(0, 1)] public float surfaceAlpha = 0.7f;
        public float surfaceThick = 14;
        [Tooltip("Canvas pixels the water reaches past the board's side edges.")] public float overhang = 20;
        [Tooltip("Real seconds the water may wait for the rules to take the gems before it drains by itself.")] public float holdMaxLife = 6f;

        [Header("Drops thrown from Mirel at the release")]
        public int dropCount = 18;
        public float dropSpeedMin = 300, dropSpeedMax = 800;
        public float dropSizeMin = 10, dropSizeMax = 22;

        [Header("Boss hit")]
        public float bossGlowSize = 340;
        [Range(0, 1)] public float bossGlowAlpha = 0.35f;
        public int bossDrops = 22;

        [Header("The wave (when the gems go)")]
        [Tooltip("Real seconds for the wave to cross the board, left to right. New gems land 0.12 to 0.27 s after a clear.")] public float waveTime = 0.24f;
        [Tooltip("Wave width, canvas pixels; its height is the washed rows plus pad.")] public float waveWidth = 520;
        public float wavePad = 120;
        [Tooltip("Canvas pixels past each board edge where the wave starts and ends.")] public float waveOver = 320;
        public Color waveColour = new Color(0.22f, 0.58f, 1f);
        [Range(0, 1)] public float waveAlpha = 0.85f;
        public Color foamColour = new Color(0.9f, 0.97f, 1f);
        [Range(0, 1)] public float foamAlpha = 0.9f;
        [Tooltip("Gem-colour sparks of each pop (1 is the plain blast pop).")] public float popSparks = 0.6f;
        public int splashPerCell = 6;
        public float splashSpeedMin = 300, splashSpeedMax = 900;
        public float splashGravity = 2200;
        public int shake = 3;
        public int hitStop = 1;
        [Tooltip("Preview only (no rules behind it): seconds after the hit before the wave runs.")] public float previewWave = 0.4f;
    }
}
