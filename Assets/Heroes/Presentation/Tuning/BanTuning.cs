using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Ban.cs and Abilities/BanSig.cs (Wren's eclipse, the moths, the veiled gems and the
    /// banned colour ribbon). Positions are canvas pixels of the 1080 x 2400 design. Times marked "timeline" are cutscene
    /// timeline seconds (impact at 0.9, end at 1.2), which full mode stretches on its own, so one number reads in both modes.
    /// The beat windows of the wind-up stay in code.</summary>
    public sealed class BanTuning : TuningAsset
    {
        [Header("Colours")]
        public Color corona = new Color(1f, 0.9f, 0.75f);
        public Color dusk = new Color(0.6f, 0.4f, 1f);
        [Tooltip("The black moon disc, and the dark side of the crescent cut.")] public Color moon = new Color(0.03f, 0.015f, 0.05f);
        [Tooltip("Strike line tint mixes the corona towards this.")] public Color strikeTint = new Color(1f, 0.35f, 0.4f);
        public Color ribbonColour = new Color(0.14f, 0.07f, 0.2f);
        [Range(0, 1)] public float ribbonAlpha = 0.92f;
        [Tooltip("How far the dusk vignette is dimmed (multiplier on dusk).")] public float vignetteDim = 0.3f;
        [Tooltip("Moth wings (added light, so a light colour).")] public Color moth = new Color(0.86f, 0.72f, 1f);
        [Tooltip("The drained colour laid over each banned gem.")] public Color drained = new Color(0.3f, 0.27f, 0.38f);
        [Tooltip("The dusk laid over the boss panel during the eclipse.")] public Color panelDusk = new Color(0.05f, 0.02f, 0.1f);

        [Header("Thread")]
        [Tooltip("Hand point on the figure, in figure pixels.")] public Vector2 hand = new Vector2(60, 240);
        public float threadLength = 900;
        public float threadWidth = 6;
        [Tooltip("Degrees the thread swings each way.")] public float threadSwing = 8;
        public float handGlowBase = 100;
        public float handGlowGain = 160;

        [Header("Eclipse")]
        [Tooltip("Canvas pixels the eclipse sits above the boss centre.")] public Vector2 skyOffset = new Vector2(0, 40);
        [Tooltip("Canvas pixels above the card top where the dusk glow starts.")] public Vector2 fromOffset = new Vector2(0, 20);
        public float fromGlowSize = 240;
        public float coronaSize = 640;
        public float coronaTotalityGain = 300;
        public float coronaAlphaBase = 0.75f;
        public float coronaAlphaTotality = 0.3f;
        public float coronaRingSize = 360;
        public float moonSize = 340;
        [Tooltip("Where the moon starts, relative to the eclipse centre.")] public Vector2 moonStart = new Vector2(-420, 110);
        [Tooltip("Alpha of the dusk over the boss panel at totality.")] [Range(0, 1)] public float duskAlpha = 0.55f;
        [Tooltip("Alpha of the dusk left over the boss panel after the hit, until the shot ends.")] [Range(0, 1)] public float duskAfter = 0.3f;
        [Tooltip("Centre of the boss panel (HeroesGame BossPanel), which the dusk and the painted plate cover.")] public Vector2 panelCentre = new Vector2(540, 2000);
        [Tooltip("Size of the boss panel.")] public Vector2 panelSize = new Vector2(1000, 700);
        [Tooltip("Timeline second the gems about to be banned get a violet warning ring.")] public float markAt = 0.74f;

        [Header("Totality")]
        [Tooltip("Diamond ring flare, relative to the eclipse centre.")] public Vector2 diamondOffset = new Vector2(120, 110);
        public float diamondGlowSize = 320;
        public float diamondStarSize = 380;
        public float diamondStarSpin = 40;
        public float shadowRingFrom = 150;
        public float shadowRingTo = 560;
        public float coronaRingFrom = 40;
        public float coronaRingTo = 320;
        public int moteCount = 20;
        public float moteRadius = 160;
        public float moteGravity = 120;
        public float moteLifeMin = 0.4f;
        public float moteLifeMax = 0.7f;

        [Header("Crescent cut on the boss")]
        [Tooltip("Cut length and thickness, canvas pixels.")] public Vector2 cutSize = new Vector2(820, 200);
        [Tooltip("Cut tilt, degrees.")] public float cutAngle = -24;
        [Tooltip("Timeline seconds after the hit the cut takes to sweep open.")] public float cutOpen = 0.05f;
        [Tooltip("Timeline seconds after the hit the cut starts to fade (x) and is gone (y).")] public Vector2 cutFade = new Vector2(0.16f, 0.34f);

        [Header("Painted -fx plate over the boss panel (skipped when the hero has none)")]
        [Tooltip("Peak alpha of the plate, added over the boss panel.")] [Range(0, 1)] public float plateAlpha = 0.85f;
        [Tooltip("Plate width, canvas pixels (height follows the art).")] public float plateWidth = 1060;
        [Tooltip("Point of the plate (0..1 of its width and height) laid over the moon: the plate's dark hole.")] public Vector2 plateHole = new Vector2(0.5f, 0.57f);
        [Tooltip("Starting scale of the plate slam.")] public float plateFrom = 1.14f;

        [Header("Moths")]
        [Tooltip("Moth size in flight, canvas pixels.")] public Vector2 mothSize = new Vector2(78, 62);
        [Tooltip("Moth size once perched on a gem.")] public Vector2 perchSize = new Vector2(58, 46);
        [Tooltip("Where a moth perches, from the gem centre.")] public Vector2 perch = new Vector2(52, 58);
        [Tooltip("Timeline seconds a moth takes from the moon to its gem.")] public float mothTravel = 0.1f;
        [Tooltip("Timeline seconds between moth launches (squeezed so the last leaves by mothSpread).")] public float mothStagger = 0.01f;
        [Tooltip("Timeline seconds after the hit by which the last gem moth has left.")] public float mothSpread = 0.03f;
        [Tooltip("Sideways bend of a moth's path, canvas pixels.")] public float mothBend = 260;
        [Tooltip("Wing beats per timeline second.")] public float flap = 14f;
        [Tooltip("Ghost copies drawn behind each moth as its trail.")] public int trail = 4;
        [Tooltip("Extra moths that scatter out of the moon with no target.")] public int strays = 8;
        [Tooltip("How far the stray moths fly, canvas pixels.")] public float strayReach = 420;
        [Tooltip("Timeline seconds the stray moths fly.")] public float strayTravel = 0.3f;

        [Header("Veil on the banned gems")]
        [Tooltip("Board gem size, canvas pixels (the board draws gems at 176).")] public float boardGemSize = 176;
        [Tooltip("Violet halo around a veiled gem, as a scale of the gem.")] public float haloScale = 1.16f;
        [Tooltip("Alpha of the drained colour over a veiled gem.")] [Range(0, 1)] public float drainAlpha = 0.78f;
        [Tooltip("Timeline seconds the veil takes to settle once its moth lands.")] public float veilIn = 0.04f;

        [Header("Ban tag (strip row, right of the board top)")]
        [Tooltip("Centre of the ban tag text the moth trail hits.")] public Vector2 tag = new Vector2(925, 1628);
        [Tooltip("Width of the light bar drawn under the tag on the hit.")] public float tagBar = 250;
        [Tooltip("Timeline seconds the tag moth takes from the moon.")] public float tagTravel = 0.1f;
        [Tooltip("Size of the tag moth (bigger than the gem moths).")] public Vector2 tagMothSize = new Vector2(104, 82);

        [Header("Ribbon")]
        [Tooltip("Canvas y of the board's top edge, just above the top row.")] public float edge = 1612;
        [Tooltip("Canvas x of the ribbon centre. With the width it stops where the ban tag starts.")] public float ribbonX = 415;
        public float ribbonWidth = 750;
        public float ribbonHeight = 22;
        [Tooltip("Canvas pixels the ribbon sags before it snaps taut.")] public float ribbonSag = 24;
        public float lineHeight = 4;
        public float lineLift = 11;

        [Header("Banned gem")]
        [Tooltip("Gem position relative to the ribbon centre.")] public Vector2 gemOffset = new Vector2(0, -6);
        public float gemGlowSize = 220;
        public float gemGlowAlpha = 0.8f;
        public float gemSize = 110;
        [Tooltip("How much the gem darkens when struck.")] public float gemDim = 0.35f;
        public float strikeLength = 170;
        public float strikeHeight = 12;
        [Tooltip("Degrees of the strike line.")] public float strikeAngle = -40;
        public int glintCount = 5;

        [Header("Fade")]
        [Tooltip("Timeline window over which every held mark fades before the shot is cut at 1.35.")] public Vector2 heldFade = new Vector2(1.26f, 1.34f);
    }
}
