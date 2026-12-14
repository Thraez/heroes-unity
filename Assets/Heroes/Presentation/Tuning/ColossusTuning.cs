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

        [Header("Wind-up: the shoulder gathers while an attack is locked (part 9)")]
        [Tooltip("Degrees the arm spring lifts while a strike is locked; the painted figure leans back with it.")] public float lockLiftStrike = 60;
        [Tooltip("Degrees the arm spring draws back while a sweep is locked.")] public float lockLiftSweep = 70;
        [Tooltip("Colour of the glow gathering at the big arm's shoulder.")] public Color gatherColour = new Color(0.76f, 0.36f, 1f);
        [Tooltip("Size of the shoulder glow at rest of the wind-up.")] public float gatherSize = 190;
        [Tooltip("Size the shoulder glow adds when fully wound up.")] public float gatherGrow = 230;
        [Tooltip("Peak brightness of the shoulder glow.")] public float gatherAlpha = 0.9f;
        [Tooltip("Size of the burst at the shoulder on the frame the marker locks.")] public float lockBurstSize = 480;
        [Tooltip("Motes pulled into the shoulder when the marker locks.")] public int lockMotes = 18;
        [Tooltip("Extra scale of the knot eye when it flares (lock and release).")] public float eyeFlare = 0.9f;
        [Tooltip("Size of the green flash at the shoulder as the arm lets go.")] public float releaseGlow = 420;

        [Header("The bark arm: a root from the shoulder to the fist (part 9)")]
        [Tooltip("Arm width at the shoulder for a strike.")] public float rootWidthStrike = 58;
        [Tooltip("Arm width at the shoulder for Hollow Crush.")] public float rootWidthMega = 92;
        [Tooltip("Arm width at the shoulder for a sweep.")] public float rootWidthSweep = 40;
        [Tooltip("Arm width at the fist as a share of the width at the shoulder.")] [Range(0, 1)] public float rootTaper = 0.6f;
        [Tooltip("Pixels of dark outline added around the bark.")] public float rootOutline = 12;
        [Tooltip("Width of the rot-violet seam down the arm.")] public float rootCore = 7;
        [Tooltip("Bark colour of the arm.")] public Color rootBark = new Color(0.42f, 0.32f, 0.22f);
        [Tooltip("Outline colour of the arm.")] public Color rootDark = new Color(0.09f, 0.06f, 0.05f);
        [Tooltip("Pixels the overhand arm rises above the shoulder before it comes down the column.")] public float rootArc = 80;
        [Tooltip("Pixels the sweep arm bows upward.")] public float rootBow = 140;
        [Tooltip("Pixels the arm ripples sideways while it moves.")] public float rootWobble = 9;
        [Tooltip("Seconds the fist takes to reach from the shoulder to the top of the column (inside the wind-up).")] public float reachTime = 0.12f;
        [Tooltip("Seconds the fist stays in the crater before the arm pulls back.")] public float retractHold = 0.1f;
        [Tooltip("Seconds the arm takes to pull back into the shoulder.")] public float retractTime = 0.26f;
        [Tooltip("Canvas y where the fist starts its drop down the column (just under the boss panel).")] public float fistStartY = 1640;

        [Header("Fist and impact (part 9)")]
        [Tooltip("Fist size for a strike.")] public float fistStrike = 270;
        [Tooltip("Fist size for Hollow Crush (about 1.5 cards wide).")] public float fistMega = 420;
        [Tooltip("Size of the bark club at the head of a sweep.")] public float clubSweep = 220;
        [Tooltip("Canvas y of the sweep club as it crosses the cards.")] public float clubY = 610;
        [Tooltip("Fading copies trailing the fist as it drops.")] public int trailCopies = 4;
        [Tooltip("Seconds between trail copies.")] public float trailGap = 0.05f;
        [Tooltip("Ground cracks from a strike.")] public int cracksStrike = 6;
        [Tooltip("Ground cracks from Hollow Crush.")] public int cracksMega = 10;
        [Tooltip("Ground cracks per card from a sweep.")] public int cracksSweep = 3;
        [Tooltip("Shortest and longest crack of a strike, in pixels.")] public Vector2 crackLenStrike = new Vector2(100, 190);
        [Tooltip("Shortest and longest crack of Hollow Crush, in pixels.")] public Vector2 crackLenMega = new Vector2(170, 330);
        [Tooltip("Shortest and longest crack of a sweep, in pixels.")] public Vector2 crackLenSweep = new Vector2(50, 100);
        [Tooltip("Crack width of a strike (the mega is 1.5 times).")] public float crackWidth = 11;
        [Tooltip("Seconds the cracks stay, fading over the last 40%.")] public float crackLife = 0.9f;
        [Tooltip("Rot-violet embers rising from the crater after a strike (twice for the mega).")] public int aftermathEmbers = 12;
    }
}
