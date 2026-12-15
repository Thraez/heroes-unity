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
        [Tooltip("Dark iron of the lantern frame.")] public Color iron = new Color(0.165f, 0.10f, 0.063f);
        [Tooltip("Soft amber heal colour on the standing cards.")] public Color heal = new Color(1f, 0.70f, 0.28f);
        [Tooltip("Pale amber of the heal motes, #FFD27A.")] public Color healMote = new Color(1f, 0.824f, 0.478f);
        [Tooltip("Foot of the glow column, #FF7A1E (it runs to gold, then out, toward the top).")] public Color columnFoot = new Color(1f, 0.478f, 0.118f);
        [Tooltip("Hot end of a rising ember, #FFD27A.")] public Color moteHot = new Color(1f, 0.824f, 0.478f);
        [Tooltip("Cool end of a rising ember, #FF5A1A.")] public Color moteCold = new Color(1f, 0.353f, 0.102f);
        [Tooltip("Coal glow on a fallen card when the light crosses it, #FF5A1A.")] public Color catchGlow = new Color(1f, 0.353f, 0.102f);

        [Header("Card geometry")]
        [Tooltip("From the card centre to the portrait centre.")] public Vector2 portraitOffset = new Vector2(0, -49);
        [Tooltip("From the hero's feet on the ledge (FightLayout.Feet) to where the column of flame stands, so it rises through the figure.")] public Vector2 columnBase = new Vector2(0, 0);

        [Header("Coals on a fallen card (portrait square)")]
        [Tooltip("Coal bed size, canvas pixels.")] public float coalSize = 210;
        [Tooltip("Alpha of the dim coal before the light reaches it.")] [Range(0, 1)] public float coalDimAlpha = 0.45f;
        [Tooltip("Alpha of the coal once the light has blown on it.")] [Range(0, 1)] public float coalHotAlpha = 0.85f;
        [Tooltip("Alpha of the additive gold glints on a caught coal (kept near 1 brightness).")] [Range(0, 1)] public float coalGlintAlpha = 0.45f;
        [Tooltip("Timeline seconds a coal takes to flare once the light reaches it.")] public float coalCatchTime = 0.06f;
        [Tooltip("Flicker swing of the coal alpha, 0 to 1.")] [Range(0, 1)] public float coalFlicker = 0.18f;
        [Tooltip("Seconds the coal stays lit after the hit, cooling as it goes.")] public float coalAfterLife = 0.9f;
        [Tooltip("Size of the coal glow on the portrait when the light crosses a fallen card, canvas pixels.")] public float catchGlowSize = 240;
        [Tooltip("Peak alpha of that coal glow.")] [Range(0, 1)] public float catchGlowAlpha = 0.8f;
        [Tooltip("Pulses of the coal glow, and their rate in Hz.")] public Vector2 catchPulse = new Vector2(2, 6);
        [Tooltip("Seconds the coal glow takes to fade after its pulses.")] public float catchGlowTail = 0.22f;
        [Tooltip("Additive sparks thrown up from a coal when the light crosses it.")] public int catchSparks = 8;
        [Tooltip("How far those sparks rise, canvas pixels.")] public Vector2 catchSparkRise = new Vector2(80, 140);

        [Tooltip("How far the screen vignette tints toward deep ember while the coals smoulder (colour times this).")] public float vignetteDim = 0.4f;
        [Tooltip("Smouldering embers per second off each fallen card during the wind-up.")] public float smoulderRate = 16;

        [Header("Lantern (above Brann's card)")]
        [Tooltip("Lantern size, canvas pixels (frame, handle included).")] public Vector2 lanternSize = new Vector2(160, 280);
        [Tooltip("Lantern centre at the start of the lift, from the caster's card centre.")] public Vector2 lanternFrom = new Vector2(0, 320);
        [Tooltip("Lantern centre once lifted, from the caster's card centre. 362 puts its iron foot at y 550 or above (bob included), just above the name, the lowest it can sit without covering it.")] public Vector2 lanternTo = new Vector2(0, 362);
        [Tooltip("Timeline seconds: lift starts, lift ends. Starts as the name card slides out (0.58 to 0.68), which it would cover.")] public Vector2 lanternLift = new Vector2(0.6f, 0.74f);
        [Tooltip("Timeline seconds: the lantern fades out over this window (the fast shot ends at 1.35).")] public Vector2 lanternOut = new Vector2(1.2f, 1.33f);
        [Tooltip("Degrees the lantern tilts each way while it sweeps.")] public float lanternTilt = 9f;
        [Tooltip("Alpha of the lantern glass.")] [Range(0, 1)] public float glassAlpha = 0.95f;
        [Tooltip("Size of the flame inside the lantern.")] public Vector2 wickSize = new Vector2(52, 112);
        [Tooltip("Size of the additive warm halo behind the lantern.")] public float haloSize = 420;
        [Tooltip("Halo alpha at rest and at its peaks (release and the hit).")] [Range(0, 1)] public float haloAlpha = 0.6f;
        [Range(0, 1)] public float haloPeak = 0.72f;
        [Tooltip("Size of Brann's painted fx plate behind the lantern, when he has one.")] public float plateSize = 380;
        [Tooltip("Alpha of the plate.")] [Range(0, 1)] public float plateAlpha = 0.55f;
        [Tooltip("Plate feather: full inside this share of the radius, soft to the edge.")] [Range(0, 1)] public float plateFeather = 0.45f;

        [Header("Light sweep across the card row")]
        [Tooltip("Timeline seconds: the sweep runs from the first card to the last.")] public Vector2 sweepTime = new Vector2(0.64f, 0.88f);
        [Tooltip("Canvas pixels the sweep starts before the first card and ends after the last.")] public float sweepOver = 70;
        [Tooltip("Size of the soft light band on the cards.")] public Vector2 sweepSize = new Vector2(270, 430);
        [Tooltip("Centre y of the light band (portrait height; its top fades before the names).")] public float sweepY = 300;
        [Tooltip("Peak alpha of the light band.")] [Range(0, 1)] public float sweepAlpha = 0.45f;
        [Tooltip("Beam width at the lantern and at the cards (the soft edges included, so the full part at the cards is 220).")] public Vector2 beamWidth = new Vector2(80, 300);
        [Tooltip("Beam alpha at the lantern and at the cards (additive, so text under it stays readable).")] public Vector2 beamAlpha = new Vector2(0.45f, 0.3f);
        [Tooltip("Canvas y where the beam meets the cards.")] public float beamFootY = 1262;
        [Tooltip("Soft edge of the beam, canvas pixels on each side.")] public float beamSoft = 40;

        [Header("Glow column on each fallen card (additive)")]
        [Tooltip("Column size (width, height); its foot sits on the hero's feet.")] public Vector2 columnSize = new Vector2(220, 420);
        [Tooltip("Peak alpha of the column (0.45 plus the crown 0.3 plus its inner copy 0.25 stays at 1 where they overlap).")] [Range(0, 1)] public float columnAlpha = 0.45f;
        [Tooltip("Seconds to grow to full height.")] public float columnGrow = 0.25f;
        [Tooltip("Seconds from the start until the column begins to fade (grow 0.25 plus hold 0.5).")] public float columnHold = 0.75f;
        [Tooltip("Seconds of the whole column (fade out 0.4).")] public float columnLife = 1.15f;
        [Tooltip("Flicker of the column alpha, 0 to 1.")] [Range(0, 1)] public float columnFlicker = 0.06f;
        [Tooltip("Seconds between columns, card to card.")] public float columnStagger = 0.05f;
        [Tooltip("Ember lip along the card top: size and alpha. Its bottom edge sits on the card top.")] public Vector2 lipSize = new Vector2(206, 26);
        [Range(0, 1)] public float lipAlpha = 0.7f;

        [Header("Card hop and flame crown on each fallen card")]
        [Tooltip("How far a fallen card hops up, canvas pixels.")] public float hopHeight = 34;
        [Tooltip("Seconds of the hop (up in 0.14, back down over the rest).")] public float hopLife = 0.4f;
        [Tooltip("Centre tongue size (width, height); its foot sits on the card top.")] public Vector2 riseTongue = new Vector2(130, 300);
        [Tooltip("Side tongue size (width, height).")] public Vector2 riseSide = new Vector2(100, 230);
        [Tooltip("Degrees the side tongues lean out.")] public float riseAngle = 22;
        [Tooltip("Alpha of an outer tongue (additive).")] [Range(0, 1)] public float riseAlpha = 0.3f;
        [Tooltip("Alpha of the inner copy of a tongue (additive), drawn gold.")] [Range(0, 1)] public float riseInner = 0.25f;
        [Tooltip("Size of the inner copy against its tongue.")] public float riseInnerScale = 0.55f;
        [Tooltip("Seconds the tongues take to stand up, hold, then shrink and fade.")] public Vector3 riseTimes = new Vector3(0.15f, 0.3f, 0.35f);
        [Tooltip("Ember shock ring on the card top: start size, end size, seconds.")] public Vector2 shockFrom = new Vector2(240, 60);
        public Vector2 shockTo = new Vector2(420, 110);
        public float shockTime = 0.3f;
        [Range(0, 1)] public float shockAlpha = 0.55f;
        [Tooltip("Warm wash on the portrait of a risen card: size, colour (#FFB347), peak alpha, seconds to peak and to fade.")] public float washSize = 210;
        public Color washColor = new Color(1f, 0.702f, 0.278f);
        [Range(0, 1)] public float washAlpha = 0.45f;
        public Vector2 washTimes = new Vector2(0.1f, 0.5f);

        [Header("Rising embers in the column (round additive dots)")]
        public int columnEmbers = 50;
        [Tooltip("Seconds over which the column keeps throwing embers.")] public float emberSpan = 0.6f;
        [Tooltip("Half width of the column the embers start in, canvas pixels.")] public float emberSpread = 70;
        [Tooltip("How far an ember rises over its life, canvas pixels.")] public Vector2 emberRise = new Vector2(350, 600);
        [Tooltip("Ember diameter range, canvas pixels.")] public Vector2 emberSize = new Vector2(6, 14);
        public Vector2 emberLifeRange = new Vector2(0.8f, 1.2f);

        [Header("Soft amber heal on the standing cards")]
        [Tooltip("Glow reach outside the card edge, canvas pixels (a soft feather with round corners).")] public float healPad = 24;
        [Tooltip("Peak alpha of the edge glow.")] [Range(0, 1)] public float healEdgeAlpha = 0.55f;
        [Tooltip("Peak alpha of the warm wash on the portrait (under the heal number).")] [Range(0, 1)] public float healWashAlpha = 0.3f;
        [Tooltip("Seconds of the heal glow.")] public float healLife = 1.0f;
        [Tooltip("Seconds the heal glow holds at full before it fades.")] public float healHold = 0.45f;
        [Tooltip("Delay after the hit, seconds.")] public float healDelay = 0.05f;
        [Tooltip("Additive motes rising off each healed card.")] public int healMotes = 5;
        [Tooltip("Glint along the hp bar: size, alpha (alpha blended), travel in canvas pixels, seconds, extra delay after the heal delay.")] public Vector2 glintSize = new Vector2(160, 44);
        [Range(0, 1)] public float glintAlpha = 0.5f;
        public float glintTravel = 168;
        public float glintTime = 0.3f;
        public float glintDelay = 0.1f;
        [Tooltip("Mote diameter range, canvas pixels.")] public Vector2 healMoteSize = new Vector2(10, 16);
        [Tooltip("How far a heal mote rises, canvas pixels.")] public float healMoteRise = 120;

        [Header("Boss hit (small: Rekindle is a support cast)")]
        public int bossTongues = 7;
        [Tooltip("Boss flame tongue length range, canvas pixels. Downward tongues are cut by bossTongueDown so they stop above the caption.")] public Vector2 bossTongueLen = new Vector2(150, 230);
        [Tooltip("Share cut off a tongue pointing straight down (less for slanted ones).")] [Range(0, 1)] public float bossTongueDown = 0.45f;
        [Tooltip("Alpha of the additive boss tongues.")] [Range(0, 1)] public float bossTongueAlpha = 0.6f;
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
