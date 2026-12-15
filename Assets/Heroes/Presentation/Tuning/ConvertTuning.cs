using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Convert.cs and ConvertSig.cs (Lio's bow, the thorn arrow, the lash to the boss
    /// and the overgrowth wave over the board). The beat windows stay in code.</summary>
    public sealed class ConvertTuning : TuningAsset
    {
        [Header("Colours")]
        public Color leaf = new Color(0.4f, 0.9f, 0.4f);
        public Color sap = new Color(0.82f, 1f, 0.6f);
        [Tooltip("How far the leaf vignette is dimmed (multiplier on leaf).")] public float vignetteDim = 0.35f;
        [Tooltip("Vine body, alpha blended.")] public Color vineDark = new Color(0.17f, 0.36f, 0.12f);
        [Tooltip("The light stripe down the middle of each vine.")] public Color vineLight = new Color(0.52f, 0.82f, 0.3f);
        [Tooltip("Thorns on the vines, round marked gems and where the arrow lands.")] public Color thornColour = new Color(0.12f, 0.24f, 0.08f);
        [Tooltip("Grove petals (their outer edge) and leaves, #4CC764.")] public Color petalColour = new Color(0.298f, 0.78f, 0.392f);
        [Tooltip("Inner petals and the light at a flower's heart, #C8F0A0.")] public Color petalTipColour = new Color(0.784f, 0.941f, 0.627f);
        [Tooltip("The dot at a flower's heart.")] public Color pollenColour = new Color(0.96f, 0.88f, 0.4f);
        [Tooltip("Bark chips thrown where the arrow lands.")] public Color chipColour = new Color(0.42f, 0.27f, 0.16f);

        [Header("Bow (in the cut-in band)")]
        [Tooltip("Bow position in the band art's pixels (centre origin).")] public Vector2 bow = new Vector2(-40, 220);
        public float bowLength = 520;
        public float bowBase = 120;
        public float bowGain = 160;
        public int leafCount = 18;
        public float leafInward = 300;
        public float leafOrbit = 200;
        public float leafLifeMin = 0.4f;
        public float leafLifeMax = 0.5f;
        public float leafSizeMin = 16;
        public float leafSizeMax = 28;
        public float leafSpin = 300;

        [Header("Release")]
        [Tooltip("Canvas pixels above the card top where the arrow leaves.")] public Vector2 srcOffset = new Vector2(0, 70);
        [Tooltip("Soft green light on the card as the arrow leaves, canvas pixels across.")] public float srcGlowSize = 160;
        [Range(0, 1)] public float srcGlowAlpha = 0.5f;
        public int snapCount = 10;
        public float snapLifeMin = 0.3f;
        public float snapLifeMax = 0.5f;
        public float snapSpeedMin = 200;
        public float snapSpeedMax = 500;
        public float snapSizeMin = 18;
        public float snapSizeMax = 30;
        public float snapArc = 120;
        public float snapGravity = 600;
        public float snapSpin = 500;

        [Header("Thorn arrow")]
        [Tooltip("Width and height of the painted thorn that is the arrow, standing up, canvas pixels.")] public Vector2 thornArrow = new Vector2(85, 170);
        [Tooltip("Shaft length and thickness, canvas pixels.")] public Vector2 arrowShaft = new Vector2(200, 16);
        [Tooltip("Bark brown, #6B4428.")] public Color arrowShaftColour = new Color(0.42f, 0.267f, 0.157f);
        [Tooltip("Thorn head length and width, canvas pixels.")] public Vector2 arrowHead = new Vector2(50, 40);
        [Tooltip("Grove green, #3FBF5A.")] public Color arrowHeadColour = new Color(0.247f, 0.749f, 0.353f);
        [Tooltip("Soft light round the head, canvas pixels across (alpha blended).")] public float arrowGlowSize = 120;
        [Tooltip("#7CFF8A.")] public Color arrowGlowColour = new Color(0.486f, 1f, 0.541f);
        [Range(0, 1)] public float arrowGlowAlpha = 0.6f;
        [Tooltip("Size of each leaf of the fletching, canvas pixels.")] public float arrowFletch = 60;
        [Tooltip("Leaves trailing at the tail.")] public int arrowLeaves = 3;
        public Color arrowFletchColour = new Color(0.35f, 0.83f, 0.42f);
        [Tooltip("How far above the higher end the lob's control point sits, canvas pixels.")] public float arrowLob = 500;
        [Tooltip("How far the lob bows to the side, canvas pixels.")] public float arrowSide = 120;
        [Tooltip("Length of the green streak behind the arrow, canvas pixels.")] public float arrowTrailLength = 420;
        public float arrowTrailWidth = 26;
        public Color arrowTrailColour = new Color(0.52f, 0.82f, 0.3f);
        [Range(0, 1)] public float arrowTrailAlpha = 0.55f;
        [Tooltip("Seconds the arrow stays stuck in the board after the hit.")] public float stuckLife = 1.0f;
        [Tooltip("Seconds of that it takes to fade.")] public float stuckFade = 0.3f;
        [Tooltip("Quiver of the stuck arrow, degrees each way at the start.")] public float quiverDeg = 7;
        [Tooltip("Quiver speed, swings per second.")] public float quiverHz = 7;
        [Tooltip("How fast the quiver dies down (higher is sooner).")] public float quiverDecay = 6;

        [Header("Landing")]
        public int landThorns = 8;
        [Tooltip("Thorns spring out of the board this long, canvas pixels.")] public float landThornLength = 120;
        public float landThornWidth = 48;
        [Tooltip("Radius they start from, canvas pixels.")] public float landThornFrom = 30;
        [Tooltip("Seconds the thorn ring lasts.")] public float landLife = 0.55f;
        public int landLeafCount = 10;
        public int chipCount = 8;

        [Header("Lash to the boss")]
        public float lashWidth = 36;
        public float lashTipWidth = 16;
        [Tooltip("Sideways bow of the lash, canvas pixels.")] public float lashBow = 140;
        [Tooltip("The lash ends this far below the boss centre, canvas pixels.")] public float lashBelowBoss = 40;
        [Tooltip("Above this canvas y (the strip bottom, just over the board) the lash fades, so it never crosses the hero figures.")] public float lashFadeY = 1100;
        [Range(0, 1)] public float lashTopAlpha = 0.4f;
        [Tooltip("Seconds (real time) to reach full length.")] public float lashGrow = 0.05f;
        public float lashHold = 0.22f;
        public float lashFade = 0.25f;
        [Tooltip("Canvas pixels between thorns on the lash.")] public float lashThornEvery = 55;
        public Vector2 lashThornSize = new Vector2(24, 38);

        [Header("Boss hit")]
        public int bossThorns = 10;
        [Tooltip("Radius the thorns burst out from, canvas pixels.")] public float bossThornFrom = 90;
        [Tooltip("Longest thorn, canvas pixels (each is 0.8 to 1.1 of this, capped at 90).")] public float bossThornLength = 82;
        public float bossThornWidth = 40;
        [Tooltip("Thorns pointing straight down are this share of the length, so they stay off the label under the boss.")] [Range(0, 1)] public float bossThornDown = 0.5f;
        public Color bossThornColour = new Color(0.36f, 0.68f, 0.24f);
        [Tooltip("Soft Grove light on the boss, canvas pixels across (alpha blended).")] public float bossGlowSize = 380;
        [Range(0, 1)] public float bossGlowAlpha = 0.35f;
        public int hitLeafCount = 16;
        public float hitLeafLifeMin = 0.35f;
        public float hitLeafLifeMax = 0.6f;
        public float hitLeafSpeedMin = 300;
        public float hitLeafSpeedMax = 800;
        public float hitLeafSizeMin = 20;
        public float hitLeafSizeMax = 34;
        public float hitLeafGravity = 900;
        public float hitLeafSpin = 600;

        [Header("Marked gems (wind-up)")]
        public int markThorns = 4;
        [Tooltip("Canvas pixels from the gem centre the thorns start at.")] public float markFrom = 160;
        [Tooltip("Canvas pixels from the gem centre they close to.")] public float markTo = 108;
        public Vector2 markThornSize = new Vector2(36, 58);
        [Tooltip("Bright Grove green, #5CD66E, so the marks read on the dark board.")] public Color markColour = new Color(0.361f, 0.839f, 0.431f);
        [Range(0, 1)] public float markAlpha = 0.9f;
        [Tooltip("Timeline seconds between neighbouring marked gems.")] public float markStagger = 0.012f;

        [Header("Vines")]
        public float vineWidth = 26;
        public float vineStripe = 7;
        [Tooltip("Soft edge of every vine, canvas pixels.")] public float vineSoft = 3;
        [Tooltip("Sideways wobble of a vine between two cells, canvas pixels.")] public float vineWobble = 22;
        [Tooltip("Canvas pixels per second the vine tip races (before fitting the wave).")] public float vineSpeed = 3000;
        [Tooltip("Seconds by which the last converted gem is reached. Kept short so every old gem is gone before the board resolves.")] public float waveMax = 0.26f;
        [Tooltip("Canvas pixels between thorns along a vine.")] public float vineThornEvery = 40;
        public Vector2 vineThornSize = new Vector2(20, 32);
        [Tooltip("Canvas pixels between leaves along a vine.")] public float vineLeafEvery = 90;
        public float vineLeafSize = 46;
        [Tooltip("Seconds the vines stay after the last gem is wrapped.")] public float vineHold = 0.25f;
        public float vineFade = 0.2f;

        [Header("Wrap (each converted gem)")]
        [Tooltip("Size of the old gem drawn over the cell until the vine takes it (the board gem is 176).")] public float oldGemSize = 176;
        [Tooltip("A little bigger, so the Grove gem under it does not peek out.")] public float oldGemScale = 1.04f;
        [Tooltip("Coil radius where it starts, canvas pixels.")] public float coilRadius = 86;
        [Tooltip("Coil radius where it ends, tighter.")] public float coilTightRadius = 64;
        public float coilTurns = 1.35f;
        public float coilWidth = 20;
        [Tooltip("Seconds for the coil to wind round the gem.")] public float coilTime = 0.07f;
        [Tooltip("Seconds for the old gem to be squeezed out.")] public float squeezeTime = 0.08f;
        public int coilLeaves = 3;

        [Header("Bloom (each converted gem)")]
        public int petals = 6;
        [Tooltip("Canvas pixels from the gem centre to a petal's base.")] public float petalBase = 10;
        [Tooltip("Outer petal width and length, canvas pixels.")] public Vector2 petalSize = new Vector2(46, 66);
        public float innerPetalScale = 0.5f;
        [Range(0, 1)] public float petalAlpha = 0.95f;
        [Tooltip("Seconds for a flower to open.")] public float openTime = 0.12f;
        [Tooltip("Seconds it stays open.")] public float bloomHold = 0.08f;
        [Tooltip("Seconds for its petals to fall away and show the Grove gem.")] public float bloomFade = 0.15f;
        [Tooltip("Hard cap on a flower's life from when it starts to open, seconds.")] public float bloomLife = 0.6f;
        [Tooltip("Canvas pixels the petals drift out as they fall away.")] public float petalDrift = 8;
        public float pollenSize = 30;
        [Tooltip("Small additive light at the heart, canvas pixels across.")] public float bloomGlowSize = 120;
        [Range(0, 1)] public float bloomGlowAlpha = 0.45f;
        public int cellLeafCount = 6;
        public float cellLeafLifeMin = 0.35f;
        public float cellLeafLifeMax = 0.6f;
        public float cellLeafSpeedMin = 160;
        public float cellLeafSpeedMax = 380;
        public float cellLeafSizeMin = 20;
        public float cellLeafSizeMax = 32;
        public float cellLeafGravity = 500;
        public float cellLeafSpin = 600;
        public float cellLeafIntensity = 1f;

        [Header("Painted plate (only when the hero has an -fx plate)")]
        [Tooltip("Centre over the board, canvas pixels.")] public Vector2 plateCentre = new Vector2(540, 960);
        [Tooltip("Long side, canvas pixels. Kept inside the board.")] public float plateSize = 860;
        [Range(0, 1)] public float plateAlpha = 0.5f;
        [Tooltip("Share of the radius left solid before the edge fades.")] [Range(0, 1)] public float plateFeather = 0.55f;
        public float plateIn = 0.08f;
        public float plateHold = 0.35f;
        public float plateFade = 0.4f;
    }
}
