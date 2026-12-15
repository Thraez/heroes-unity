using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Cutscene.cs (the shared cutscene layers). Defaults are the values the code used before part 8.
    /// The base cutscene length, hit time and hold times are locked by the rules parity and stay in code.</summary>
    public sealed class CutsceneTuning : TuningAsset
    {
        [Header("Dim behind the cutscene")]
        [Tooltip("Colour of the dim (alpha is set by the fields below).")] public Color dimColour = new Color(0.02f, 0.01f, 0.03f);
        [Tooltip("Dim alpha once faded in.")] [Range(0, 1)] public float dimAlpha = 0.62f;
        [Tooltip("Dim alpha after the cut to the boss.")] [Range(0, 1)] public float dimAlphaBoss = 0.22f;
        [Tooltip("Size of the dim sprite as a multiple of the screen.")] public float dimScale = 1.3f;
        [Tooltip("Size of the element wash behind the band, canvas pixels.")] public Vector2 washSize = new Vector2(2200, 1400);
        [Tooltip("Brightness of the wash material.")] public float washMat = 1.2f;
        [Tooltip("Peak alpha of the wash.")] [Range(0, 1)] public float washAlpha = 0.35f;

        [Header("Letterbox")]
        [Tooltip("Width of a letterbox bar, canvas pixels.")] public float letterW = 1400;
        [Tooltip("Height of a letterbox bar, canvas pixels.")] public float letterH = 230;
        [Tooltip("Height of the top letterbox bar, canvas pixels. 0 on the hero stage, so the boss plate stays in view through the shot.")] public float letterTopH = 0;
        [Tooltip("Height the bottom bar eases down to for kinds whose result lands on the cards.")] public float letterBottomCards = 120;

        [Header("Speed lines: a few thin strokes along the band's slant, above and below it (the eyes close-up uses them too)")]
        [Tooltip("How many in all, half above and half below.")] public int bandLines = 6;
        [Tooltip("Shortest and longest, canvas pixels.")] public Vector2 bandLineLength = new Vector2(420, 860);
        [Tooltip("Thickness of the soft stroke, canvas pixels; the part that shows is about a third of it.")] public float bandLineThick = 16;
        [Tooltip("How far past the edge of the band they lie, nearest and furthest, canvas pixels.")] public Vector2 bandLineReach = new Vector2(36, 260);
        [Tooltip("How far they slide along the slant while they show, canvas pixels.")] public float bandLineSlide = 260;
        [Range(0, 1)] public float bandLineAlpha = 0.5f;
        public float bandLineBright = 1.6f;

        [Header("Portrait band")]
        public float bandW = 1700;
        public float bandH = 760;
        [Tooltip("Slant of the band, degrees.")] public float bandRot = 7f;
        [Tooltip("Centre of the band, canvas pixels.")] public Vector2 bandCentre = new Vector2(540, 1180);
        [Tooltip("Plate size as a multiple of the band width and height.")] public Vector2 plateScale = new Vector2(1.3f, 2f);
        [Tooltip("How far the plate colour is darkened toward black.")] [Range(0, 1)] public float plateDark = 0.3f;
        public Vector2 bgSize = new Vector2(1200, 1800);
        public float bgY = -200;
        public Color bgColour = new Color(0.85f, 0.85f, 0.85f);
        public float backGlowSize = 1300;
        [Tooltip("Sideways offset of the back glow toward the figure.")] public float backGlowX = 200;
        public float backGlowHdr = 0.7f;
        public float backGlowMat = 1.6f;
        public Vector2 charSize = new Vector2(1000, 1500);
        [Tooltip("Sideways offset of the figure from the band centre (sign flips with the side).")] public float charX = 230;
        public float charY = -300;
        public float sigilSize = 700;
        public float sigilHdr = 0.9f;
        public float sigilMat = 2f;
        public float initialBox = 500;
        public float initialFont = 380;
        public Color initialColour = new Color(1, 1, 1, 0.9f);
        public Vector2 fxSize = new Vector2(1250, 1875);
        public float fxX = 120;
        public float fxY = -150;
        public float fxMat = 1.4f;
        [Tooltip("Share of the fx plate's width that fades out at each side, so a picture painted to its edge (Thorne's bark) shows no straight cut while the band slides.")] [Range(0, 0.5f)] public float fxFadeSides = 0.26f;
        [Tooltip("Thickness of the edge light along the band, canvas pixels.")] public float edgeThick = 10;
        public float edgeMat = 3f;
        [Tooltip("How far off screen the band starts, canvas pixels.")] public float slideDist = 1800;
        [Tooltip("Overshoot of the slide in.")] public float slideBack = 1.2f;
        [Tooltip("Canvas pixels the band drifts per timeline second.")] public float drift = 40f;
        [Tooltip("How much of the band's offset the background and fx layers copy.")] public float parallax = 0.6f;
        [Tooltip("Extra canvas pixels per second the fx layer drifts.")] public float fxDrift = 60f;
        [Tooltip("Extra scale the figure grows by over the shot.")] public float charGrow = 0.05f;

        [Header("Name card")]
        [Tooltip("Below the band: its lower edge is near canvas y 740 at the left of the screen.")] public Vector2 cardPos = new Vector2(330, 620);
        [Tooltip("Card x before it slides in. Near its place: it fades in on a short slide, so it never shows half a word.")] public float cardStartX = 270;
        [Tooltip("Canvas pixels the card slides left on the way out.")] public float cardOutDist = 40;
        [Tooltip("The words keep at least this far from the left edge of the view while the camera pushes in, canvas pixels.")] public float cardKeep = 36;
        public Vector2 cardEdgePos = new Vector2(-270, 0);
        public Vector2 cardEdgeSize = new Vector2(620, 8);
        public float cardEdgeMat = 2.5f;
        public Vector2 abilityPos = new Vector2(-270, 62);
        public float abilitySize = 104;
        public Vector2 heroPos = new Vector2(-266, -42);
        public float heroSize = 46;
        [Tooltip("How far the hero name colour is lightened toward white.")] [Range(0, 1)] public float heroWhite = 0.4f;
        [Tooltip("The rarity stands after the hero's name on the same line, on the solid part of the brush: gap to the name, and how far it sits off the name's middle, canvas pixels.")] public Vector2 rarityAfter = new Vector2(24, -3);
        public float raritySize = 34;
        public Color outlineColour = new Color(0.04f, 0.02f, 0.05f);
        public float outlineWidth = 0.26f;
        [Tooltip("Dark plate behind the ability, hero and rarity lines, from the card's position (its left middle), canvas pixels.")] public Vector2 platePos = new Vector2(-350, 2);
        public Vector2 plateSize = new Vector2(860, 236);
        [Tooltip("Colour of the drawn plate; it fades out to the right. The painted ui-name-brush is used as it is when the file is there.")] public Color plateColour = new Color(0.05f, 0.03f, 0.07f, 0.78f);
        public Vector2 capPos = new Vector2(-250, -160);
        public float capSize = 36;
        public Vector2 capBox = new Vector2(1000, 60);
        [Tooltip("Extra pill width around the text.")] public float capPad = 44;
        public Vector2 pillPos = new Vector2(-272, -160);
        public float pillH = 58;
        public Color pillColour = new Color(0.04f, 0.05f, 0.08f, 0.9f);
        public float pillEdge = 4;
        public float pillEdgeMat = 2f;

        [Header("Boss bar in the letterbox")]
        [Tooltip("On: the hit draws its own flat boss bar and numbers at the screen top (the old card layout). Off: the boss plate stays in view and drains instead.")] public bool hitBar = false;
        public float hitBarW = 1008;
        public float hitBarH = 40;
        public float hitBarX = 36;
        [Tooltip("Canvas pixels below the screen top.")] public float hitBarBelowTop = 156;
        [Tooltip("Seconds the bar drains in full mode.")] public float hitBarDurFull = 0.45f;
        [Tooltip("Seconds the bar drains in fast mode.")] public float hitBarDurFast = 0.14f;
        public Color hitBarBack = new Color(0.05f, 0.04f, 0.07f, 0.9f);
        public Color hitBarFill = new Color(0.9f, 0.2f, 0.2f, 1);
        public float hitBarGhostDelay = 0.25f;
        [Range(0, 1)] public float hitBarGhostAlpha = 0.85f;
        public float hitBarFont = 28;

        [Header("Stamps")]
        public float teamupX = 540;
        [Tooltip("Canvas pixels below the boss centre for the team-up stamp.")] public float teamupBelow = 295;
        public Color teamupColour = new Color(1f, 0.9f, 0.55f);
        public float teamupSizeFinisher = 84;
        public float teamupSize = 64;
        public float teamupLife = 1.0f;
        public float finisherRingFrom = 60;
        public float finisherRingTo = 520;
        public float finisherRingLife = 0.45f;

        [Header("Camera")]
        [Tooltip("Zoom push through the wind-up in full mode.")] public float pushFull = 0.14f;
        [Tooltip("Zoom push through the wind-up in fast mode.")] public float pushFast = 0.06f;
        [Tooltip("How far the camera stays toward the boss when the result lands on the cards.")] [Range(0, 1)] public float cardsFocusBoss = 0.15f;
        [Tooltip("How far the wind-up focus sits from screen centre toward the band.")] [Range(0, 1)] public float focusBand = 0.5f;
        [Tooltip("How far the focus moves on to the hero's prop just before the release.")] [Range(0, 1)] public float focusProp = 0.5f;
        [Tooltip("How far the wind-up vignette colour moves from black toward the hero's shadow colour.")] [Range(0, 1)] public float vignetteTint = 0.8f;
        [Tooltip("Effect clock speed during the last part of the wind-up.")] public float windupSlow = 0.5f;
    }
}
