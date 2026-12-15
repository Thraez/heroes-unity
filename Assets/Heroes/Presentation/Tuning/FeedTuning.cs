using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Feed.cs and FeedSig.cs (Lio's Overgrowth, fed: the vine from the board to the
    /// fed ally's card and the flower that opens on that card). The bow, arrow, lash and growth wave are shared with
    /// convert and read ConvertTuning. The beat windows stay in code.</summary>
    public sealed class FeedTuning : TuningAsset
    {
        [Header("Vine to the fed ally")]
        [Tooltip("Where the vine ends, canvas pixels from the ally's card top. Above the card, so the name and bars stay clear.")] public Vector2 cardOffset = new Vector2(0, 40);
        [Tooltip("Seconds (real time) after the hit before the vine leaves the board, so it follows the lash to the boss.")] public float vineDelay = 0.1f;

        [Header("Flower on the ally's card")]
        [Tooltip("Seconds (real time) after the hit before the flower opens: the vine has arrived by then.")] public float bloomDelay = 0.18f;
        public int petals = 7;
        [Tooltip("Outer petal width and length, canvas pixels. The whole flower is about twice the length across.")] public Vector2 petalSize = new Vector2(58, 96);
        [Tooltip("Canvas pixels from the flower's centre to a petal's base.")] public float petalBase = 12;
        public float innerPetalScale = 0.55f;
        [Range(0, 1)] public float petalAlpha = 0.95f;
        [Tooltip("Seconds for the flower to open.")] public float openTime = 0.14f;
        [Tooltip("Seconds it stays open.")] public float holdTime = 0.4f;
        [Tooltip("Seconds for it to fade.")] public float fadeTime = 0.25f;
        [Tooltip("Degrees the flower turns while it is open.")] public float turn = 24;
        [Tooltip("Soft light under the flower in the ally's colour, canvas pixels across (alpha blended).")] public float glowSize = 260;
        [Range(0, 1)] public float glowAlpha = 0.4f;
        [Tooltip("Seconds the ally's card stays lit.")] public float cardGlow = 0.6f;
        public int leafCount = 10;
        public float leafSpeedMin = 160;
        public float leafSpeedMax = 420;
        public float leafSizeMin = 18;
        public float leafSizeMax = 30;
        public float leafGravity = 500;

        [Header("Marked gems (wind-up)")]
        [Tooltip("How far the thorn marks lean to the ally's colour (0 Grove green, 1 the ally's colour), so the player sees who is fed before the hit.")] [Range(0, 1)] public float markTint = 0.6f;
    }
}
