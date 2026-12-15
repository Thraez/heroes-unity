using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/KindsBKit.cs (the shared support storyboard pieces). Defaults are the values the code
    /// used before part 8. Card size, bar offsets and default parameter values (life, intensity) stay in code.</summary>
    public sealed class KindsBKitTuning : TuningAsset
    {
        [Header("Plus glyph")]
        [Tooltip("Thickness of each plus bar as a share of its length.")] public float plusThickness = 0.3f;

        [Header("Pillar")]
        [Tooltip("Starting height of the pillar, canvas pixels.")] public float pillarStartHeight = 10;
        [Tooltip("Share of the width the pillar loses while thinning out.")] public float pillarThin = 0.7f;

        [Header("Card frame")]
        [Tooltip("Extra scale the frame starts with and loses while fading (0.06 = 6%).")] public float frameFlare = 0.06f;
        [Tooltip("Scale of the figure silhouette glow behind the hero that stands in for the card frame (1.03 is a thin line of light; at 1.06 it read as a paper cut-out).")] public float silhouetteScale = 1.03f;
    }
}
