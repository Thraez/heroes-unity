using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of the painted Hollow Colossus (Colossus.cs). Defaults are the values the code used before part 8.
    /// Points are normalised image points: u from the left, v from the bottom of the 1024x1536 painting.</summary>
    public sealed class ColossusTuning : TuningAsset
    {
        [Header("Figure placement")]
        [Tooltip("Width of the painted figure and break pose in body pixels.")] public float artW = 400;
        [Tooltip("Height of the painted figure and break pose in body pixels.")] public float artH = 600;
        [Tooltip("Image row (v from the bottom) of the lowest solid pixel of the standing figure; sits on the floor.")] public float figFeetV = 0.0423f;
        [Tooltip("Same for the break pose, which sags lower.")] public float brkFeetV = 0.0840f;

        [Header("Landmarks, standing figure")]
        [Tooltip("Knot eye centre.")] public Vector2 figEye = new Vector2(0.586f, 0.779f);
        [Tooltip("Hollow centre.")] public Vector2 figHollow = new Vector2(0.611f, 0.578f);
        [Tooltip("Shoulder of the big arm.")] public Vector2 figShoulder = new Vector2(0.293f, 0.740f);
        [Tooltip("Crown splinters, where the leaves fall from.")] public Vector2 figCrown = new Vector2(0.586f, 0.928f);

        [Header("Landmarks, break pose")]
        [Tooltip("Knot eye in the break pose.")] public Vector2 brkEye = new Vector2(0.750f, 0.608f);
        [Tooltip("Split hollow in the break pose.")] public Vector2 brkHollow = new Vector2(0.527f, 0.492f);

        [Header("Break")]
        [Tooltip("Seconds the break pose stays after a mega break.")] public float breakHold = 1.6f;

        [Header("Backdrop (-bg)")]
        [Tooltip("Multiply tint of the backdrop painting: lower is darker.")] public Color bgTint = new Color(0.42f, 0.36f, 0.48f, 1f);
        [Tooltip("Size of the backdrop panel in play pixels.")] public Vector2 bgSize = new Vector2(1000, 700);
        [Tooltip("Play pixels from the boss centre to the backdrop centre.")] public Vector2 bgOffset = new Vector2(0, 65);
        [Tooltip("Row of the painting (pixels from the top of 1536) at the bottom edge of the crop, where the feet stand.")] public float bgBottomRow = 1097f;

        [Header("Glows on the painted figure")]
        [Tooltip("Size of the rot light behind the hollow.")] public Vector2 rotLightSize = new Vector2(210, 300);
        [Tooltip("Size of the glow inside the hollow.")] public Vector2 hollowGlowSize = new Vector2(120, 180);
        [Tooltip("Brightness of the hollow glow.")] public float hollowGlowIntensity = 0.35f;
        [Tooltip("Size of the knot eye glow.")] public Vector2 eyeSize = new Vector2(96, 96);
        [Tooltip("Size of the bright core of the knot eye.")] public Vector2 eyeCoreSize = new Vector2(22, 22);
        [Tooltip("Size of the rim glow behind the figure.")] public Vector2 auraSize = new Vector2(720, 760);
        [Tooltip("Position of the rim glow in body pixels.")] public Vector2 auraPos = new Vector2(0, 0);
        [Tooltip("Colour of the rim glow.")] public Color auraColour = new Color(0.32f, 0.16f, 0.42f);
        [Tooltip("Brightness of the rim glow.")] public float auraIntensity = 0.5f;

        [Header("Cutin band (-cutin)")]
        [Tooltip("Seconds the band stays.")] public float cutinLife = 0.6f;
        [Tooltip("Height of the band fully open, in play pixels.")] public float cutinHeight = 300f;
        [Tooltip("Seconds the band takes to snap open.")] public float cutinOpen = 0.08f;
        [Tooltip("Seconds the band takes to close.")] public float cutinClose = 0.12f;
        [Tooltip("Painting row (pixels from the top of 1024) of the bright eye the crop centres on.")] public float cutinEyeRow = 415f;
        [Tooltip("Share of the painting width that shows.")] public float cutinWidthShare = 0.92f;
        [Tooltip("Where the slow pan starts, as a share of the painting width.")] public float cutinPanStart = 0.02f;
        [Tooltip("How far the pan travels over the band's life, as a share of the painting width.")] public float cutinPanSpan = 0.06f;
        [Tooltip("Brightness of the top and bottom edge lines.")] public float cutinEdgeIntensity = 0.9f;
        [Tooltip("Peak brightness of the white pop when the band opens.")] public float cutinPopIntensity = 0.7f;
        [Tooltip("Seconds the white pop fades over.")] public float cutinPopFade = 0.12f;
    }
}
