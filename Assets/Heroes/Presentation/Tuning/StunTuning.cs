using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Stun.cs and StunSig.cs (Dawn, Glare). The band flare and lens rays keep their
    /// part 8 values; the payoff after the band (part 10) has new fields. Timeline windows and the boss reel poses stay
    /// in code. Canvas y counts from the bottom of the 1080 x 2400 play area.
    /// The tuning asset on disk wins over a code default, so the part 10 fix round gave every value it changed a new
    /// field name (beamStartWidth, dazeRadiusX and so on); the old names stay so the asset still loads, unused.</summary>
    public sealed class StunTuning : TuningAsset
    {
        [Header("Band colours")]
        public Color gold = new Color(1f, 0.82f, 0.3f);
        public Color white = new Color(1f, 0.98f, 0.9f);
        [Tooltip("The vignette is the gold colour times this.")] public float vignetteDim = 0.6f;
        [Tooltip("Brightness of the glints on her painted mirror in the band (additive; near 1 keeps them gold).")] public float bandGlintIntensity = 1.2f;

        [Header("Mirror flare (painted band only)")]
        [Tooltip("The painted flare on her shield, canvas pixels across, as it opens and at the release. The shield is about 420 wide.")] public Vector2 mirrorFlare = new Vector2(70, 230);
        [Tooltip("Local pixels on the 1000 x 1500 char image, centre origin.")] public Vector2 mirror = new Vector2(80, 260);
        public float flareIntensity = 2.2f;
        public float flareBase = 200;
        public float flareGain = 700;
        public float flareAlpha = 0.85f;

        [Header("Lens rays (painted band only)")]
        public float raysIntensity = 3.5f;
        [Tooltip("Degrees per second.")] public float raysSpin = 60f;
        [Tooltip("Degrees of offset of the second flare.")] public float raysOffset = 45;
        public float raysBase = 120;
        public float raysGain = 560;
        [Tooltip("Size of the second flare against the first.")] public float raysSecond = 0.7f;

        [Header("Sun colours (payoff)")]
        [Tooltip("Sun gold, the body of the beam, the glare and the dazed suns (#FFC23A).")] public Color sunGold = new Color(1f, 0.76f, 0.23f);
        [Tooltip("Amber at ray tips and the far end of the beam (#FF9F1C).")] public Color sunAmber = new Color(1f, 0.62f, 0.11f);
        [Tooltip("Pale gold core of the beam and the small highlights (#FFEDB3). Never pure white.")] public Color sunCream = new Color(1f, 0.93f, 0.7f);
        [Tooltip("Brass rim of the mirror shield.")] public Color bronze = new Color(0.69f, 0.48f, 0.15f);
        [Tooltip("Dark edge of the mirror rim and the sun outlines.")] public Color bronzeDark = new Color(0.36f, 0.22f, 0.06f);
        [Tooltip("Brightness of the small additive highlights. Above about 1 they clip to lemon white.")] public float glintIntensity = 1.05f;

        [Header("Mirror shield over her card")]
        [Tooltip("Canvas pixels from her card top to the shield centre (keeps it off her name).")] public Vector2 shieldOffset = new Vector2(0, 125);
        [Tooltip("Shield diameter, canvas pixels.")] public float shieldSize = 250;
        [Tooltip("Width share of the shield across the beam line, so it reads as tilted toward the boss.")] [Range(0.3f, 1f)] public float shieldSquash = 0.8f;
        [Tooltip("Size of the gold flash on the shield when the beam fires.")] public float shieldFlashSize = 420;
        [Tooltip("Timeline seconds after the hit the shield starts to fade.")] public float shieldFadeFrom = 0.12f;
        [Tooltip("Timeline seconds the shield takes to fade.")] public float shieldFadeTime = 0.16f;

        [Header("Beam (fix round: 40 to 60 px, gold edges, pale core)")]
        [Tooltip("Width at the shield, canvas pixels.")] public float beamStartWidth = 52;
        [Tooltip("Width at the boss eyes, canvas pixels.")] public float beamEndWidth = 56;
        [Tooltip("Width added to both ends by the time of the hit, canvas pixels.")] public float beamHitGrow = 4;
        [Tooltip("Soft edge inside each side, canvas pixels.")] public float beamEdgeSoft = 8;
        [Tooltip("Alpha of the gold body (alpha blended).")] [Range(0, 1)] public float beamBodyAlpha = 0.85f;
        [Tooltip("Colour of the beam's pale core (#FFF3C0).")] public Color beamCoreColour = new Color(1f, 0.953f, 0.753f);
        [Tooltip("Width of the pale core, canvas pixels.")] public float beamCoreWidth = 16;

        [Header("Beam (first build, unused)")]
        [Tooltip("Height of the painted beam (veil-beam), canvas pixels.")] public float paintedBeam = 84;
        [Tooltip("Width at the shield, canvas pixels.")] public float beamWidthStart = 64;
        [Tooltip("Width at the boss eyes, canvas pixels.")] public float beamWidthEnd = 120;
        [Tooltip("Width added to both ends by the time of the hit.")] public float beamGrow = 34;
        [Tooltip("Soft edge inside each side, canvas pixels.")] public float beamSoft = 20;
        [Range(0, 1)] public float beamAlpha = 0.85f;
        [Tooltip("Width of the pale core, canvas pixels.")] public float coreWidth = 24;
        [Range(0, 1)] public float coreAlpha = 0.95f;
        [Tooltip("Sparkles running up the beam at one time.")] public int beamGlints = 5;
        public float beamGlintSize = 54;
        [Tooltip("Beam lengths per second a sparkle travels.")] public float beamGlintSpeed = 2.4f;

        [Header("Beam halo and mirror burst (fix round 2)")]
        [Tooltip("Width of the soft gold strip under the beam body, canvas pixels.")] public float beamHaloWidth = 150;
        [Tooltip("Alpha of that strip (additive, so it stays well under 1 over the core).")] [Range(0, 1)] public float beamHaloAlpha = 0.25f;
        [Tooltip("Size of the turning ray burst behind the mirror, canvas pixels.")] public float shieldBurstSize = 420;
        [Tooltip("Degrees per second that burst turns.")] public float shieldBurstSpin = 40f;
        [Tooltip("Timeline second the burst starts to show.")] public float shieldBurstFrom = 0.58f;

        [Header("Dazzle wash on the boss head (fix round 2)")]
        public float washSize = 420;
        [Range(0, 1)] public float washAlpha = 0.45f;
        [Tooltip("Seconds it takes to come up.")] public float washIn = 0.06f;
        public float washHold = 0.25f;
        [Tooltip("Seconds it takes to fade out.")] public float washOut = 0.49f;

        [Header("Glare on the boss eyes")]
        [Tooltip("Where the eyes are when the boss has no eye part, canvas pixels from the boss centre.")] public Vector2 eyeOffset = new Vector2(0, 130);
        [Tooltip("Glare size when the beam first lands, canvas pixels.")] public float glareBase = 160;
        [Tooltip("Size it gains by the hit.")] public float glareGain = 170;
        [Tooltip("Size at the hit flare against the size before it.")] public float glareFlare = 1.3f;
        [Tooltip("Seconds after the hit the glare takes to shrink away.")] public float glareShrink = 0.32f;
        [Range(0, 1)] public float glareAlpha = 0.9f;
        [Range(0, 1)] public float glareGlowAlpha = 0.45f;
        [Tooltip("Soft glow size against the ray burst.")] public float glareGlowScale = 1.4f;
        [Tooltip("Size of the small pale centre against the ray burst.")] public float glareCoreShare = 0.4f;
        [Tooltip("Degrees per second the ray burst turns.")] public float glareSpin = 40f;

        [Header("Hit")]
        public float impactGlowSize = 560;
        public float impactGlowLife = 0.35f;
        [Range(0, 1)] public float impactGlowAlpha = 0.5f;
        public float impactGlowIntensity = 1f;
        [Tooltip("Sun rays thrown from the eyes.")] public int sunRayCount = 14;
        [Tooltip("Unused (first build name).")] public int rayCount = 14;
        public float rayLenMin = 150;
        public float rayLenMax = 320;
        public float rayWidthMin = 26;
        public float rayWidthMax = 42;
        public float rayLife = 0.45f;
        [Tooltip("Canvas y the rays and glare stay below (the boss name bar starts at 2284).")] public float roomTop = 2265;
        [Tooltip("Canvas y the rays stay above (the cast note ends at 1794).")] public float roomBottom = 1800;
        public int glintCount = 12;
        [Tooltip("Gold screen flash at the hit (counts against the flash cap).")] [Range(0, 1)] public float hitFlashAlpha = 0.22f;
        [Tooltip("Unused (first build name).")] [Range(0, 1)] public float flashAlpha = 0.22f;

        [Header("Backing under the damage number")]
        public Color numberBacking = new Color(0.16f, 0.09f, 0.02f);
        [Range(0, 1)] public float numberBackingAlpha = 0.55f;
        public Vector2 numberBackingSize = new Vector2(340, 170);
        [Tooltip("Canvas pixels from the big number's own spot.")] public Vector2 numberBackingOffset = Vector2.zero;
        [Tooltip("Seconds it stays, real time like the number.")] public float numberBackingLife = 0.8f;
        public float numberBackingFade = 0.3f;

        [Header("Dazed suns (fix round)")]
        [Tooltip("Half width of the orbit ellipse, canvas pixels.")] public float dazeRadiusX = 210;
        [Tooltip("Half height of the orbit ellipse, canvas pixels.")] public float dazeRadiusY = 58;
        [Tooltip("Sun diameter, canvas pixels.")] public float dazeSunSize = 150;
        [Tooltip("Seconds after the hit the orbit starts.")] public float dazeDelay = 0.03f;
        [Tooltip("Seconds the orbit takes to open.")] public float dazeOpen = 0.1f;

        [Header("Dazed suns circling the head")]
        [Tooltip("Canvas pixels the orbit centre sits above the eyes.")] public float orbitLift = 40;
        [Tooltip("Canvas y the top of the orbit stays below (the second tag row starts at 2200).")] public float orbitTopMax = 2195;
        [Tooltip("Not read by any code now. Half width of the orbit ellipse, canvas pixels.")] public float orbitRadiusX = 190;
        [Tooltip("Not read by any code now. Half height of the orbit ellipse, canvas pixels.")] public float orbitRadiusY = 38;
        [Tooltip("Sun diameter, canvas pixels.")] public float sunSize = 80;
        [Tooltip("Extra size share on the near side of the orbit.")] public float sunFrontGrow = 0.22f;
        [Tooltip("Degrees per second the suns go round.")] public float orbitSpeed = 120f;
        [Tooltip("Degrees per second each sun turns.")] public float sunSpin = 90f;
        [Tooltip("Most suns shown (one per move gained).")] public int maxSuns = 4;
        [Tooltip("Small sparkles between the suns.")] public int twinkles = 3;
        public float twinkleSize = 60;
        [Tooltip("Width of the faint orbit trail, canvas pixels.")] public float trailWidth = 12;
        [Range(0, 1)] public float trailAlpha = 0.6f;
        [Tooltip("Not read by any code now. Seconds after the hit the orbit starts.")] public float orbitDelay = 0.06f;
        [Tooltip("Not read by any code now. Seconds the orbit takes to open.")] public float orbitIn = 0.14f;
        [Tooltip("Seconds a sun takes to drop off when a gained move is spent.")] public float dropTime = 0.45f;
        [Tooltip("Canvas pixels a dropped sun falls.")] public float dropFall = 80;
        [Tooltip("Seconds the orbit takes to fade once every sun is gone.")] public float orbitFade = 0.4f;
        [Tooltip("Seconds the orbit shows in a Lab preview, where no move is gained.")] public float previewLife = 1.4f;

        [Header("+N MOVES chip (fix round names)")]
        [Tooltip("Canvas pixels from the boss centre where the chip pops: right of the big number and of the burst on the boss's face, under the circling suns.")] public Vector2 movesChipOffset = new Vector2(310, 0);
        [Tooltip("Font size, canvas pixels.")] public float movesChipSize = 60;
        public float movesChipPop = 1.5f;

        [Header("+N MOVES chip")]
        [Tooltip("Canvas pixels from the boss centre where the chip pops (right of the big number).")] public Vector2 chipOffset = new Vector2(300, 70);
        [Tooltip("Font size, canvas pixels.")] public float chipSize = 54;
        public float chipPop = 1.5f;
        [Tooltip("Seconds after the hit it pops.")] public float chipDelay = 0.1f;
        [Tooltip("Least seconds it stays before flying to the next-attack line.")] public float chipHold = 0.4f;
        [Tooltip("Most seconds it waits for the line to show.")] public float chipWaitMax = 3f;
        [Tooltip("Seconds of the flight.")] public float chipFly = 0.38f;
        [Tooltip("Canvas pixels the flight bows out to the right of a straight line.")] public Vector2 chipBow = new Vector2(170, 60);
        [Tooltip("Canvas pixels right of the line's text end where it lands.")] public float chipLand = 70;
        [Tooltip("Scale it shrinks to as it lands.")] public float chipEndScale = 0.7f;

        [Header("Next-attack line glints")]
        [Tooltip("Seconds the glints and underline stay on the line.")] public float lineLife = 1.8f;
        [Tooltip("Seconds between the ticks of the count-up on the line (one tick per move gained).")] public float lineTickStep = 0.14f;
        [Tooltip("Scale the gold number pops to on each tick before it drops back to 1.")] public float lineTickPop = 1.6f;
        public float lineGlintSize = 120;
        [Tooltip("Canvas pixels outside each text end where a glint sits (the dark pill reaches 30).")] public float lineGlintGap = 66;
        [Tooltip("Times the glints pulse.")] public int linePulses = 3;
        [Tooltip("Underline thickness, canvas pixels.")] public float underlineWidth = 9;
        [Tooltip("Canvas pixels below the text box.")] public float underlineGap = 6;
        [Range(0, 1)] public float underlineAlpha = 0.9f;
        [Tooltip("Seconds the underline takes to draw out from the right end.")] public float underlineWipe = 0.22f;

        [Header("Next-attack line payoff (fix round)")]
        [Tooltip("Seconds the gold glint takes to sweep over the 'in N moves' text.")] public float lineSweepTime = 0.3f;
        [Tooltip("Width of the sweeping glint, canvas pixels.")] public float lineSweepWidth = 44;
        [Tooltip("Canvas pixels the glint leans over its height.")] public float lineSweepLean = 14;
        [Range(0, 1)] public float lineSweepAlpha = 0.6f;
        [Tooltip("Scale the move number pops to before it settles to 1.")] public float lineNumberPop = 1.3f;
        [Tooltip("Seconds the number takes to grow to the pop scale.")] public float lineNumberRise = 0.06f;
        [Tooltip("Seconds it holds at the pop scale.")] public float lineNumberHold = 0.12f;
        [Tooltip("Seconds it takes to settle back to 1.")] public float lineNumberSettle = 0.3f;
        [Tooltip("Seconds the gold copy of the number then takes to fade into the white one.")] public float lineNumberFade = 0.4f;
        [Tooltip("Dark outline on the gold number (TMP outline width, 0 to 1), so it does not melt into the gold glint.")] public float lineNumberOutline = 0.25f;
    }
}
