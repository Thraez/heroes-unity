using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Longshot.cs (Lio's Longshot and his piece Graft). Sizes in canvas pixels, times in real seconds.</summary>
    public sealed class LongshotTuning : TuningAsset
    {
        [Tooltip("Light round the arrow and the thorns.")] public Color sap = new Color(0.62f, 1f, 0.3f);

        [Header("The shot at the boss")]
        [Tooltip("Width of the arrow on the bow while he draws it, and in flight.")] public Vector2 arrow = new Vector2(330, 290);
        [Tooltip("How far the string pulls it back.")] public float draw = 64;
        [Tooltip("Width of the vine it drags behind it, and seconds a place of it stays.")] public Vector2 vine = new Vector2(64, 0.3f);
        [Tooltip("Seconds after the hit when the thorns are shut and burst.")] public float shut = 0.24f;

        [Header("The arrows that wait with him")]
        [Tooltip("Their length.")] public float waitSize = 236;
        [Tooltip("The first one: aside of his head and up from it; it goes to the other side in the last slot.")] public Vector2 waitAt = new Vector2(-62, 66);
        [Tooltip("What the second one adds: aside, up.")] public Vector2 waitStep = new Vector2(-44, -18);
        [Tooltip("Lean of the first one off straight up, and what the second adds, degrees.")] public Vector2 waitLean = new Vector2(14, 13);
        [Tooltip("How far they bob, and how fast.")] public Vector2 bob = new Vector2(6, 2.4f);
        [Tooltip("Seconds one takes to grow and to go.")] public Vector2 inOut = new Vector2(0.26f, 0.14f);
        [Tooltip("Strength of the light behind them.")] public float glow = 0.34f;

        [Header("A line that grows")]
        [Tooltip("Seconds from him to the first gem of the line, and along the line.")] public Vector2 fly = new Vector2(0.12f, 0.12f);
        [Tooltip("Width of the arrow over the board.")] public float boardArrow = 270;
        [Tooltip("Width of the thorns round a gem, and seconds from the first cane to the last leaf.")] public Vector2 thorns = new Vector2(330, 0.52f);
        [Tooltip("Thickness of the vine it leaves along the line, and seconds it stays.")] public Vector2 line = new Vector2(84, 0.34f);
        [Tooltip("Fast effects: share of these times.")] public float fast = 0.8f;
    }
}
