using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Boss/RimeWarden.cs for the painted art path. Defaults are the values the code used before part 8.
    /// The code-painted fallback body keeps its numbers in the source.</summary>
    public sealed class RimeWardenTuning : TuningAsset
    {
        [Header("Figure")]
        [Tooltip("Width of the painted figure and break images in body pixels.")] public float artW = 400;
        [Tooltip("Height of the painted figure and break images in body pixels.")] public float artH = 600;
        [Tooltip("Standing pose: v (from the bottom) of the lowest solid row, where the feet stand.")] public float figFeetV = 0.0143f;
        [Tooltip("Kneeling pose: v (from the bottom) of the lowest solid row, where the knees rest.")] public float brkFeetV = 0.0677f;

        [Header("Landmarks, standing pose (u from the left, v from the bottom)")]
        [Tooltip("Between the eyes.")] public Vector2 figEye = new Vector2(0.502f, 0.796f);
        [Tooltip("Tallest crown spike.")] public Vector2 figCrown = new Vector2(0.502f, 0.984f);
        [Tooltip("Clasped hands on the hilt.")] public Vector2 figHands = new Vector2(0.502f, 0.661f);
        [Tooltip("Middle of the hanging blade.")] public Vector2 figBlade = new Vector2(0.502f, 0.349f);
        [Tooltip("The five crown spike tips, left to right.")]
        public Vector2[] figCrownTips = { new Vector2(0.375f, 0.874f), new Vector2(0.434f, 0.902f), new Vector2(0.502f, 0.984f), new Vector2(0.572f, 0.902f), new Vector2(0.631f, 0.874f) };

        [Header("Landmarks, kneeling pose")]
        [Tooltip("Eyes in the kneeling pose.")] public Vector2 brkEye = new Vector2(0.547f, 0.618f);
        [Tooltip("The lifted crown spike.")] public Vector2 brkCrown = new Vector2(0.479f, 0.941f);
        [Tooltip("Fist on the short broken blade.")] public Vector2 brkHands = new Vector2(0.270f, 0.518f);
        [Tooltip("The broken blade.")] public Vector2 brkBlade = new Vector2(0.254f, 0.414f);
        [Tooltip("Body pixels between the kneeling crown tips.")] public float brkTipGap = 26;
        [Tooltip("Body pixels the kneeling tips sit below the lifted spike.")] public float brkTipDrop = 10;
        [Tooltip("Extra body pixels each tip sits lower for each step from the middle tip.")] public float brkTipSag = 8;

        [Header("Lights on the painted figure")]
        [Tooltip("Body pixels each eye light sits left and right of the eye landmark.")] public float eyeSpread = 11;
        [Tooltip("Size of each eye light in body pixels.")] public Vector2 eyeSize = new Vector2(44, 26);
        [Tooltip("Size of the blade seam glow, standing.")] public Vector2 seamSize = new Vector2(46, 360);
        [Tooltip("Size of the blade seam glow, kneeling.")] public Vector2 seamSizeBroken = new Vector2(40, 150);
        [Tooltip("Size of the glow on the hands.")] public Vector2 handGlowSize = new Vector2(120, 120);

        [Header("Backdrop (-bg)")]
        [Tooltip("Size of the backdrop panel in canvas pixels.")] public Vector2 bgSize = new Vector2(1000, 700);
        [Tooltip("Canvas pixels the backdrop sits above the boss centre.")] public float bgRise = 65;
        [Tooltip("Row of the painting (counted from the top) at the bottom edge of the crop.")] public float bgBottomRow = 1047;
        [Tooltip("Rows in the painting.")] public float bgRows = 1536;
        [Tooltip("Multiply tint of the backdrop: the painting is brighter than the fight wants.")] public Color bgTint = new Color(0.50f, 0.56f, 0.72f, 1f);
        [Tooltip("How much the backdrop red and green darken at full mega charge.")] public float bgDimRG = 0.4f;
        [Tooltip("How much the backdrop blue darkens at full mega charge.")] public float bgDimB = 0.3f;

        [Header("Cut-in band (-cutin)")]
        [Tooltip("Seconds the band stays.")] public float cutinLife = 0.6f;
        [Tooltip("Full height of the band in canvas pixels.")] public float cutinHeight = 300;
        [Tooltip("Width of the band in canvas pixels.")] public float cutinWidth = 1080;
        [Tooltip("Canvas pixels the band sits above the boss centre.")] public float cutinRise = 20;
        [Tooltip("Height (from the bottom) of the bright eyes in the cut-in painting, 0 to 1.")] public float cutinEyeV = 1f - 410f / 1024f;
        [Tooltip("Seconds the band takes to snap open.")] public float cutinOpen = 0.08f;
        [Tooltip("Seconds the band takes to close.")] public float cutinClose = 0.12f;
        [Tooltip("Share of the painting width shown.")] public float cutinCropW = 0.92f;
        [Tooltip("Left edge of the crop at the start, as a share of the painting width.")] public float cutinPanStart = 0.06f;
        [Tooltip("How far the crop pans left over the band's life, as a share of the painting width.")] public float cutinPan = 0.05f;
        [Tooltip("Thickness of the bright edge lines in canvas pixels.")] public float cutinEdge = 6;
        [Tooltip("Brightness of the opening white pop.")] public float cutinPopGlow = 0.7f;
        [Tooltip("Seconds the opening white pop fades over.")] public float cutinPopFade = 0.12f;

        [Header("Break")]
        [Tooltip("Seconds the kneeling pose stays after a mega break.")] public float breakHold = 1.6f;
    }
}
