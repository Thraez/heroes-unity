using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Rekindle.cs (Brann's Rekindle, banked). The ember colours, the glow column,
    /// the rising embers and the boss flare are revive's and read ReviveTuning; this holds the lantern light along the
    /// heroes, the heal on the standing and the amber shell banked on each hero that had healing to spare. Every
    /// position comes from the hero figures (HeroesFx.Card, CardHead, CardFeet), so only offsets and sizes live here.</summary>
    public sealed class RekindleTuning : TuningAsset
    {
        [Header("Fallen heroes smoulder (wind-up)")]
        [Range(0, 1)] public float smoulderAlpha = 0.45f;

        [Header("Lantern over Brann")]
        [Tooltip("From Brann's head to the lantern once lifted.")] public Vector2 lanternOffset = new Vector2(0, 150);
        public float lanternSize = 150;
        public float haloSize = 300;
        [Range(0, 1)] public float haloAlpha = 0.5f;

        [Header("Light along the heroes (the cut, 0.64 to 0.88)")]
        public Vector2 sweepTime = new Vector2(0.64f, 0.88f);
        [Tooltip("Width and height of the band of light, canvas pixels. It runs at the heroes' body height.")] public Vector2 sweepSize = new Vector2(360, 460);
        [Range(0, 1)] public float sweepAlpha = 0.35f;
        [Tooltip("Canvas pixels past the first and last hero where the light starts and ends.")] public float sweepOver = 240;

        [Header("Heal on the standing")]
        [Range(0, 1)] public float healTint = 0.45f;
        public float healLife = 0.6f;
        public int healMotes = 6;

        [Header("Banked shield (the spare healing)")]
        public Color shell = new Color(1f, 0.66f, 0.2f);
        [Tooltip("The shell is a rim behind the figure this much larger than it.")] public float shellScale = 1.03f;
        [Range(0, 2)] public float shellAlpha = 0.75f;
        [Tooltip("Real seconds the shell stays lit before it settles into the hero's shield bar.")] public float shellLife = 1.2f;
        [Tooltip("Seconds after the hit before the shells harden, after the heal.")] public float shellDelay = 0.18f;
        [Tooltip("Ring on each banked hero, canvas pixels across at start and end.")] public Vector2 shellRing = new Vector2(160, 420);
        public float shellRingLife = 0.4f;
    }
}
