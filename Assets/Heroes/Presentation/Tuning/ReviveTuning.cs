using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Look numbers of Abilities/Revive.cs and ReviveSig.cs (Brann Ashward's Rekindle, part 10). Positions are canvas pixels
    /// of the 1080 x 2400 play area, y up; a card spans y 90 to 560 (name y 480 to 540, HP y 430 to 460, portrait y 180 to
    /// 372). Times marked "timeline" are cutscene seconds (0.9 is the hit); the rest are seconds of the effect clock.
    /// Beat times of the shot, the shake and hit-stop tiers stay in code.
    /// </summary>
    public sealed class ReviveTuning : TuningAsset
    {
        [Header("Colours")]
        [Tooltip("Hottest ember colour, the flame core.")] public Color emberHot = new Color(1f, 0.878f, 0.627f);
        [Tooltip("Gold flame, the inner tongue, lantern glass and the sweep.")] public Color gold = new Color(1f, 0.70f, 0.28f);
        [Tooltip("Ember orange, embers mid life.")] public Color ember = new Color(1f, 0.54f, 0.165f);
        [Tooltip("Deep ember, the outer flame body.")] public Color deep = new Color(1f, 0.416f, 0.118f);
        [Tooltip("Coal red: a dim coal and the colour embers cool to.")] public Color coal = new Color(0.54f, 0.118f, 0.04f);
        [Tooltip("Charred dark: the risen figure before it catches.")] public Color charred = new Color(0.30f, 0.08f, 0.03f);
        [Tooltip("Dark iron of the lantern frame.")] public Color iron = new Color(0.165f, 0.10f, 0.063f);
        [Tooltip("Soft amber heal colour on the standing cards.")] public Color heal = new Color(1f, 0.70f, 0.28f);
        [Tooltip("Pale amber of the heal motes.")] public Color healMote = new Color(1f, 0.816f, 0.54f);

        [Header("Card geometry")]
        [Tooltip("From the card centre to the portrait centre.")] public Vector2 portraitOffset = new Vector2(0, -49);
        [Tooltip("From the card centre to where the column of flame stands (just above the name).")] public Vector2 columnBase = new Vector2(0, 230);

        [Header("Coals on a fallen card (portrait square)")]
        [Tooltip("Coal bed size, canvas pixels.")] public float coalSize = 210;
        [Tooltip("Alpha of the dim coal before the light reaches it.")] [Range(0, 1)] public float coalDimAlpha = 0.45f;
        [Tooltip("Alpha of the coal once the light has blown on it.")] [Range(0, 1)] public float coalHotAlpha = 0.85f;
        [Tooltip("Alpha of the additive gold glints on a caught coal (kept near 1 brightness).")] [Range(0, 1)] public float coalGlintAlpha = 0.45f;
        [Tooltip("Timeline seconds a coal takes to flare once the light reaches it.")] public float coalCatchTime = 0.06f;
        [Tooltip("Flicker swing of the coal alpha, 0 to 1.")] [Range(0, 1)] public float coalFlicker = 0.18f;
        [Tooltip("Seconds the coal stays lit after the hit, cooling as it goes.")] public float coalAfterLife = 0.9f;
        [Tooltip("Embers puffed up from a coal when the light reaches it.")] public int catchEmbers = 10;

        [Tooltip("How far the screen vignette tints toward deep ember while the coals smoulder (colour times this).")] public float vignetteDim = 0.4f;
        [Tooltip("Smouldering embers per second off each fallen card during the wind-up.")] public float smoulderRate = 16;

        [Header("Lantern (above Brann's card)")]
        [Tooltip("Lantern size, canvas pixels (frame, handle included).")] public Vector2 lanternSize = new Vector2(140, 210);
        [Tooltip("Lantern centre at the start of the lift, from the caster's card centre.")] public Vector2 lanternFrom = new Vector2(0, 360);
        [Tooltip("Lantern centre once lifted, from the caster's card centre.")] public Vector2 lanternTo = new Vector2(0, 440);
        [Tooltip("Timeline seconds: lift starts, lift ends. Starts as the name card slides out (0.58 to 0.68), which it would cover.")] public Vector2 lanternLift = new Vector2(0.6f, 0.74f);
        [Tooltip("Timeline seconds: the lantern fades out over this window (the fast shot ends at 1.35).")] public Vector2 lanternOut = new Vector2(1.2f, 1.33f);
        [Tooltip("Degrees the lantern tilts each way while it sweeps.")] public float lanternTilt = 9f;
        [Tooltip("Alpha of the lantern glass.")] [Range(0, 1)] public float glassAlpha = 0.95f;
        [Tooltip("Size of the flame inside the lantern.")] public Vector2 wickSize = new Vector2(46, 86);
        [Tooltip("Size of the warm halo behind the lantern.")] public float haloSize = 420;
        [Tooltip("Halo alpha at rest and at its peaks (release and the hit).")] [Range(0, 1)] public float haloAlpha = 0.35f;
        [Range(0, 1)] public float haloPeak = 0.6f;
        [Tooltip("Size of Brann's painted fx plate behind the lantern, when he has one.")] public float plateSize = 380;
        [Tooltip("Alpha of the plate.")] [Range(0, 1)] public float plateAlpha = 0.55f;
        [Tooltip("Plate feather: full inside this share of the radius, soft to the edge.")] [Range(0, 1)] public float plateFeather = 0.45f;

        [Header("Light sweep across the card row")]
        [Tooltip("Timeline seconds: the sweep runs from the first card to the last.")] public Vector2 sweepTime = new Vector2(0.64f, 0.88f);
        [Tooltip("Canvas pixels the sweep starts before the first card and ends after the last.")] public float sweepOver = 70;
        [Tooltip("Size of the soft light band on the cards.")] public Vector2 sweepSize = new Vector2(270, 430);
        [Tooltip("Centre y of the light band (portrait height; its top fades before the names).")] public float sweepY = 300;
        [Tooltip("Peak alpha of the light band.")] [Range(0, 1)] public float sweepAlpha = 0.42f;
        [Tooltip("Beam width at the lantern and at the cards.")] public Vector2 beamWidth = new Vector2(70, 250);
        [Tooltip("Beam alpha at the lantern and at the cards.")] public Vector2 beamAlpha = new Vector2(0.34f, 0.12f);
        [Tooltip("Canvas y where the beam meets the cards.")] public float beamFootY = 380;
        [Tooltip("Soft edge of the beam, canvas pixels on each side.")] public float beamSoft = 40;

        [Header("Column of flame on each fallen card")]
        [Tooltip("Outer flame body size (width, height).")] public Vector2 bodySize = new Vector2(190, 470);
        [Tooltip("Side tongues size.")] public Vector2 sideSize = new Vector2(120, 300);
        [Tooltip("Side tongues: canvas pixels off centre, and their lean in degrees.")] public Vector2 sideSpread = new Vector2(52, 9);
        [Tooltip("Inner gold tongue size.")] public Vector2 innerSize = new Vector2(110, 320);
        [Tooltip("Hot core size.")] public Vector2 coreSize = new Vector2(54, 170);
        [Range(0, 1)] public float bodyAlpha = 0.88f;
        [Range(0, 1)] public float innerAlpha = 0.9f;
        [Range(0, 1)] public float coreAlpha = 0.75f;
        [Tooltip("Seconds to grow to full height.")] public float columnGrow = 0.14f;
        [Tooltip("Seconds the column holds at full height before it thins.")] public float columnHold = 0.5f;
        [Tooltip("Seconds of the whole column.")] public float columnLife = 0.95f;
        [Tooltip("Flicker of the tongues: share of their height.")] public float columnFlicker = 0.06f;
        [Tooltip("Seconds between columns, card to card.")] public float columnStagger = 0.05f;
        [Tooltip("Ember lip along the card top: size and alpha.")] public Vector2 lipSize = new Vector2(206, 26);
        [Range(0, 1)] public float lipAlpha = 0.9f;

        [Header("Rising embers in the column")]
        public int columnEmbers = 44;
        [Tooltip("Seconds over which the column keeps throwing embers.")] public float emberSpan = 0.55f;
        [Tooltip("Share of the embers that start on the portrait, under the name (the rest start at the card top).")] [Range(0, 1)] public float emberFromCard = 0.25f;
        [Tooltip("Half width of the column, canvas pixels.")] public float emberSpread = 82;
        [Tooltip("Rise speed range, canvas pixels per second.")] public Vector2 emberSpeed = new Vector2(380, 720);
        [Tooltip("Extra upward pull, canvas pixels per second squared.")] public float emberLift = 260;
        [Tooltip("Side wobble, canvas pixels.")] public float emberWobble = 22;
        [Tooltip("Ember fleck height range (width is about half), canvas pixels.")] public Vector2 emberSize = new Vector2(16, 30);
        public Vector2 emberLifeRange = new Vector2(0.7f, 1.1f);
        [Tooltip("Brightness of the additive embers (near 1 keeps their colour).")] public float emberIntensity = 1f;

        [Header("Risen figure (the fallen hero's portrait standing up in the flames)")]
        [Tooltip("Figure size, canvas pixels.")] public float figureSize = 210;
        [Tooltip("Figure centre: start and end height above the column base.")] public Vector2 figureRise = new Vector2(120, 330);
        [Tooltip("Seconds the figure rises.")] public float figureLife = 0.95f;
        [Tooltip("Figure alpha at its peak.")] [Range(0, 1)] public float figureAlpha = 0.9f;
        [Tooltip("Share of its life at which the figure has caught from char to glowing ember.")] [Range(0, 1)] public float figureCatch = 0.45f;

        [Header("Soft amber heal on the standing cards")]
        [Tooltip("Glow reach outside the card edge, canvas pixels.")] public float healPad = 46;
        [Tooltip("Peak alpha of the edge glow.")] [Range(0, 1)] public float healEdgeAlpha = 0.8f;
        [Tooltip("Peak alpha of the warm wash on the portrait (under the heal number).")] [Range(0, 1)] public float healWashAlpha = 0.3f;
        [Tooltip("Seconds of the heal glow.")] public float healLife = 1.0f;
        [Tooltip("Seconds the heal glow holds at full before it fades.")] public float healHold = 0.45f;
        [Tooltip("Delay after the hit, seconds.")] public float healDelay = 0.05f;
        public int healMotes = 8;
        public Vector2 healMoteSize = new Vector2(12, 22);

        [Header("Boss hit (small: Rekindle is a support cast)")]
        public int bossTongues = 7;
        [Tooltip("Boss flame tongue length range, canvas pixels.")] public Vector2 bossTongueLen = new Vector2(150, 230);
        public float bossTongueWidth = 70;
        public float bossTongueLife = 0.5f;
        public int bossEmbers = 18;
        [Tooltip("Alpha of the warm glow on the boss.")] [Range(0, 1)] public float bossGlowAlpha = 0.45f;
        public float bossGlowSize = 380;
        [Tooltip("Ash smoke at the boss.")] public Color ash = new Color(0.2f, 0.12f, 0.1f, 0.6f);
        public int ashCount = 6;

        [Header("No one down")]
        [Tooltip("Scale of the column when it rises on Brann's own card because no one is down.")] public float aloneScale = 0.75f;
    }
}
