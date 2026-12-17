using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Setting "Boss breaks at half health" (BossStage.HalfBreak, BossView.Cracks).</summary>
    public sealed class BossBreakTuning : TuningAsset
    {
        [Range(0, 1), Tooltip("Share of the health shown on the bar at which it breaks.")] public float at = 0.5f;
        [Tooltip("Seconds the broken pose stays.")] public float pose = 1.1f;
        [Tooltip("Each crack on the figure's picture: x and y as a share of it from the bottom left, size as a share of its height, turn in degrees.")]
        public Vector4[] lines = { new Vector4(0.55f, 0.5f, 0.46f, 0), new Vector4(0.42f, 0.3f, 0.42f, 70), new Vector4(0.36f, 0.6f, 0.28f, 200) };
        [Tooltip("Brightness of the light in the cracks (added).")] public float bright = 1.25f;
        [Range(0, 1), Tooltip("How much darker the cracked figure is, so the light stands out.")] public float dark = 0.4f;
        [Range(0, 1), Tooltip("How far their colour leans from the boss's own to white.")] public float white = 0.25f;
        [Tooltip("Alpha at the low and the high of a breath, and breaths per second.")] public Vector2 alpha = new Vector2(0.55f, 0.85f);
        public float beat = 0.35f;
    }
}
