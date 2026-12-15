using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Temper.cs (Garro's Sunforge, struck). The hammer, its arc, the spark rain and
    /// the clang on the board's top edge are forge's and read ForgeTuning; this holds what temper adds: the sparks that
    /// fly from the strike to each forged gem and the heat left on it. Positions come from the board cells.</summary>
    public sealed class TemperTuning : TuningAsset
    {
        [Header("Sparks to the forged gems")]
        [Tooltip("Real seconds a spark takes from the strike point to its gem.")] public float flight = 0.2f;
        [Tooltip("Real seconds between one forged gem's spark and the next.")] public float stagger = 0.06f;
        [Tooltip("Size of the spark's head, canvas pixels.")] public float headSize = 70;
        [Tooltip("How far the spark's path bows up, canvas pixels.")] public float arc = 160;
        public Color spark = new Color(1f, 0.85f, 0.35f);

        [Header("Heat on each forged gem")]
        public Color heat = new Color(1f, 0.6f, 0.15f);
        public float glowSize = 260;
        [Range(0, 1)] public float glowAlpha = 0.6f;
        public float glowLife = 0.5f;
        [Tooltip("Ring on landing, canvas pixels across at start and end.")] public Vector2 ring = new Vector2(80, 300);
        public float ringLife = 0.3f;
        public int sparkCount = 14;

        [Header("Boss hit")]
        public float bossGlowSize = 320;
    }
}
