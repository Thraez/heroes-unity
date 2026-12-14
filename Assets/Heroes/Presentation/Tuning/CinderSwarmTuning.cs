using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of CinderSwarm.cs, painted path only. Defaults are the values the code used before part 8.</summary>
    public sealed class CinderSwarmTuning : TuningAsset
    {
        [Header("Painted figure")]
        [Tooltip("Width of the figure and break images in body pixels.")] public float artW = 460;
        [Tooltip("Height of the figure and break images in body pixels.")] public float artH = 690;
        [Tooltip("Hive core in the figure image: u from the left, v from the bottom.")] public Vector2 figCoreUV = new Vector2(0.497f, 0.505f);
        [Tooltip("Last ember in the break image: u from the left, v from the bottom.")] public Vector2 brkCoreUV = new Vector2(0.490f, 0.590f);

        [Header("Backdrop (-bg)")]
        [Tooltip("Multiply tint of the backdrop painting. Lower is darker.")] public Color bgTint = new Color(0.5f, 0.4f, 0.38f, 1f);
        [Tooltip("Size of the backdrop in play pixels.")] public Vector2 bgSize = new Vector2(1000, 700);
        [Tooltip("Backdrop centre in play pixels from the boss panel centre.")] public Vector2 bgOffset = new Vector2(0, 65);
        [Tooltip("Row in the 1536 row backdrop image where the crop ends, counted from the top.")] public float bgCropRow = 1097f;
        [Tooltip("Rows in the backdrop image (the image height the crop was read against).")] public float bgImageRows = 1536f;

        [Header("Cut-in band (-cutin)")]
        [Tooltip("Big moth's head in the cut-in image, v from the bottom.")] public float cutinHeadV = 1f - 465f / 1024f;
        [Tooltip("Seconds the band stays.")] public float cutinLife = 0.6f;
        [Tooltip("Band height when fully open, canvas pixels.")] public float cutinHeight = 300f;
        [Tooltip("Seconds the band takes to snap open.")] public float cutinOpen = 0.08f;
        [Tooltip("Seconds the band takes to close.")] public float cutinClose = 0.12f;
        [Tooltip("Share of the image width the band shows (0 to 1).")] public float cutinCropW = 0.92f;
        [Tooltip("Pan start, u from the left.")] public float cutinPanStart = 0.02f;
        [Tooltip("How far the pan moves over the life of the band, in u.")] public float cutinPanDist = 0.06f;

        [Header("Break pose")]
        [Tooltip("Seconds the break pose stays after a mega break.")] public float breakHold = 1.6f;
        [Tooltip("Seconds between code ember bursts over the break pose.")] public float brokenEmberGap = 0.12f;
        [Tooltip("Strength of the code core glow while the break pose shows (1 is full).")] public float brokenGlow = 0.45f;
    }
}
