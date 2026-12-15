using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Bloom.cs (Lio's Overgrowth, in bloom). Everything else reads ConvertTuning and
    /// FeedTuning; the thorn marks before the hit are drawn in a neutral colour here, because the rules draw the colour
    /// the gems turn into at random and the view cannot know it before the hit.</summary>
    public sealed class BloomTuning : TuningAsset
    {
        [Header("Marks before the hit")]
        [Tooltip("Neutral colour the thorn marks lean to.")] public Color mark = new Color(0.86f, 0.82f, 0.72f);
        [Range(0, 1)] public float markTint = 0.7f;
    }
}
