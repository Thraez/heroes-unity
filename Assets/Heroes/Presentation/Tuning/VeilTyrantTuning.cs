using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of the painted path of Boss/VeilTyrant.cs. Defaults are the values the code used before part 8.
    /// The code-drawn fallback body keeps its numbers in code.</summary>
    public sealed class VeilTyrantTuning : TuningAsset
    {
        [Header("Painted figure")]
        [Tooltip("Body pixels the painted figure and break pose are drawn at (width).")] public float artW = 440;
        [Tooltip("Body pixels the painted figure and break pose are drawn at (height).")] public float artH = 660;
        [Tooltip("Body pixels the whole painted figure is moved by, on top of the feet-on-floor placement.")] public Vector2 figureOffset = new Vector2(0, 0);

        [Header("Standing figure landmarks (source image pixels from the top left)")]
        [Tooltip("Width and height of the standing figure PNG.")] public Vector2 figImage = new Vector2(1168, 1752);
        [Tooltip("Pixel row of the lowest solid row, where the feet stand.")] public float figFeetRow = 1613;
        [Tooltip("Between the mask's eye slits.")] public Vector2 figEye = new Vector2(577, 385);
        [Tooltip("Centre of the bitten halo.")] public Vector2 figHalo = new Vector2(582, 348);
        [Tooltip("Tip of the tall crown spike.")] public Vector2 figCrown = new Vector2(585, 144);
        [Tooltip("The chain bar and big padlock.")] public Vector2 figHands = new Vector2(585, 640);

        [Header("Break pose landmarks (source image pixels from the top left)")]
        [Tooltip("Width and height of the kneeling break PNG.")] public Vector2 brkImage = new Vector2(1210, 1815);
        [Tooltip("Pixel row of the lowest solid row, where the knees rest.")] public float brkFeetRow = 1606;
        [Tooltip("The one lit eye in the cracked mask.")] public Vector2 brkEye = new Vector2(664, 686);
        public Vector2 brkHalo = new Vector2(620, 460);
        public Vector2 brkCrown = new Vector2(708, 240);
        public Vector2 brkHands = new Vector2(590, 1000);
        [Tooltip("Seconds the break pose stays after a mega break.")] public float breakHold = 1.6f;

        [Header("Painted parts")]
        [Tooltip("Half distance between the glowing eyes, body pixels.")] public float eyeDx = 10;
        [Tooltip("Size of each glowing eye, body pixels.")] public Vector2 eyeSize = new Vector2(30, 14);
        [Tooltip("Brow eye offset from the mask centre, body pixels.")] public Vector2 thirdEyeAt = new Vector2(0, 15);
        [Tooltip("Brow eye size, body pixels.")] public Vector2 thirdEyeSize = new Vector2(30, 20);
        [Tooltip("Corona glow size, body pixels.")] public float coronaSize = 520;
        [Tooltip("Halo sprite size (hidden) in body pixels.")] public float haloSize = 150;
        [Tooltip("Spinning halo rim size, body pixels.")] public float haloRimSize = 146;
        [Tooltip("Halo rim brightness when calm.")] public float haloRimCalm = 0.35f;
        [Tooltip("Halo rim brightness in the idle loop, before the mega glow adds to it.")] public float haloRimIdle = 0.12f;
        [Tooltip("Aura brightness behind the figure.")] public float auraAlpha = 0.45f;
        [Tooltip("Diameter of the black-gold void over the face, body pixels.")] public float voidSize = 190;
        [Tooltip("Most opaque the void gets over the painted face.")] [Range(0, 1)] public float voidAlpha = 0.6f;
        [Tooltip("Radius the gold dust drifts from, body pixels.")] public float dustRadius = 110;
        [Tooltip("How much of the glance moves the painted eyes (1 = the full glance).")] public float lookScale = 0.25f;
        [Tooltip("Body pixels above the crown landmark where the orb (judgment ray start) sits.")] public float orbRise = 8;

        [Header("Backdrop (-bg)")]
        [Tooltip("Multiply tint of the hall behind the boss: the dim level.")] public Color bgTint = new Color(0.5f, 0.42f, 0.5f, 1f);
        [Tooltip("Play pixels the backdrop is cropped to (width, height).")] public Vector2 bgSize = new Vector2(1000, 700);
        [Tooltip("Play pixels from the boss centre.")] public Vector2 bgOffset = new Vector2(0, 65);
        [Tooltip("Source image row (from the top) of the bottom of the crop.")] public float bgBottomRow = 1100;
        [Tooltip("Rows in the source image.")] public float bgImageRows = 1536;

        [Header("Cut-in band (-cutin)")]
        [Tooltip("Seconds the band lasts.")] public float cutinLife = 0.6f;
        [Tooltip("Tallest the band opens, canvas pixels.")] public float cutinHeight = 300;
        [Tooltip("Width of the band, canvas pixels.")] public float cutinWidth = 1080;
        [Tooltip("Canvas pixels above the boss centre.")] public float cutinRise = 20;
        [Tooltip("Pixel row (from the top) of the bright eye in the cut-in image.")] public float cutinEyeRow = 271;
        [Tooltip("Rows in the cut-in image.")] public float cutinImageRows = 1024;
        [Tooltip("Seconds the band takes to snap open.")] public float cutinOpen = 0.08f;
        [Tooltip("Seconds the band takes to close.")] public float cutinClose = 0.12f;
        [Tooltip("Share of the image width shown.")] public float cutinCropW = 0.92f;
        [Tooltip("Start of the pan, as a share of the image width.")] public float cutinPanFrom = 0.08f;
        [Tooltip("How far the pan moves to the left over the band, as a share of the image width.")] public float cutinPanBy = 0.06f;
        [Tooltip("Thickness of the glowing edge lines, canvas pixels.")] public float cutinEdge = 6;
        [Tooltip("Brightness of the edge lines.")] public float cutinEdgeAlpha = 0.9f;
        [Tooltip("How far the edge colour leans from rose to white.")] public float cutinEdgeWhite = 0.3f;
        [Tooltip("Colour of the opening flash.")] public Color cutinFlash = new Color(1f, 0.9f, 1f);
        [Tooltip("Brightness of the opening flash.")] public float cutinFlashAlpha = 0.7f;
        [Tooltip("Seconds the opening flash fades over.")] public float cutinFlashFade = 0.12f;
    }
}
