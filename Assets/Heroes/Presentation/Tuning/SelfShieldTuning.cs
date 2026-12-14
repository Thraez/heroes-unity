using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/SelfShield.cs and SelfShieldSig.cs (Orrin's Bulwark). Canvas pixels are of the
    /// 1080 x 2400 design with y up; payoff positions are from Orrin's card centre x and the screen bottom. Timeline
    /// seconds are on the cutscene timeline, where 0.9 is the hit. The shake and hit-stop strengths stay in code.</summary>
    public sealed class SelfShieldTuning : TuningAsset
    {
        [Header("Colours")]
        public Color sun = new Color(1f, 0.78f, 0.3f);
        public Color sunWhite = new Color(1f, 0.95f, 0.78f);
        [Tooltip("Sandstone face, lower part.")] public Color sand = new Color(0.74f, 0.58f, 0.42f);
        [Tooltip("Sandstone face, sunlit top and the lit lip of each slab step.")] public Color sandLit = new Color(0.88f, 0.75f, 0.57f);
        public Color sandDark = new Color(0.46f, 0.35f, 0.2f);
        [Tooltip("Gold trim round the shield and slabs, the carved sun and the guard link.")] public Color goldTrim = new Color(0.88f, 0.66f, 0.23f);
        [Tooltip("The trim's colour at the slam, easing back to goldTrim; also the link highlight and bead.")] public Color goldHot = new Color(1f, 0.91f, 0.66f);
        [Tooltip("Dark edge round every gold and stone shape, so they read on any background.")] public Color goldDeep = new Color(0.29f, 0.18f, 0.05f);
        [Tooltip("Gold crack line (alpha blended).")] public Color crackCore = new Color(1f, 0.76f, 0.23f);
        [Tooltip("Thin pale line down the middle of a crack.")] public Color crackHot = new Color(1f, 0.94f, 0.75f);
        [Tooltip("Soft additive light along the cracks. Kept orange so it never adds up to lemon white on the sand.")] public Color crackGlow = new Color(1f, 0.55f, 0.1f);
        [Tooltip("Dark gold of the vignette and the impact frame (#4a3410).")] public Color goldFill = new Color(0.29f, 0.2f, 0.06f);

        [Header("Sun haze (wind-up)")]
        public float hazeMat = 1f;
        public Vector2 hazeSize = new Vector2(320, 520);
        public float hazeScaleBase = 0.5f;
        public float hazeScaleGain = 0.5f;
        public float hazeFlicker = 0.06f;
        [Range(0, 1)] public float hazeAlpha = 0.6f;

        [Header("Grit (wind-up)")]
        public int gritCount = 18;
        public float gritInward = 220;
        public float gritOrbit = 90;
        public float gritSizeMin = 6;
        public float gritSizeMax = 12;
        public float gritLifeMin = 0.4f;
        public float gritLifeMax = 0.5f;
        public float gritIntensity = 2f;

        [Header("Release")]
        [Tooltip("Canvas pixels from the card centre to the small sun glow at the release (kept below the name and HP).")] public Vector2 releaseGlowOffset = new Vector2(0, -60);
        public float releaseGlowSize = 260;
        public float releaseGlowLife = 0.2f;
        public float releaseGlowIntensity = 1f;

        [Header("Floor and timing")]
        [Tooltip("Canvas y of the floor the payoff stands on: the top of the bottom letterbox bar after the hit.")] public float floorY = 120;
        [Tooltip("Timeline seconds the floor sinks to the screen bottom (as the letterbox leaves), dropping the wall below the HUD shield label.")] public Vector2 settle = new Vector2(1.05f, 1.16f);
        [Tooltip("Timeline seconds the shield, slabs and links fade out.")] public Vector2 fade = new Vector2(1.24f, 1.34f);

        [Header("Tower shield")]
        [Tooltip("Face size in canvas pixels (the trim and edge add round it). Its top must stay under the HP bar at y 430.")] public Vector2 shieldSize = new Vector2(220, 280);
        [Tooltip("Pixels the shield's bottom stands above the floor.")] public float shieldLift = 12;
        [Tooltip("Pixels the top arches above its corners.")] public float shieldArch = 50;
        [Tooltip("Gold trim width, pixels.")] public float shieldTrim = 10;
        [Tooltip("Dark edge outside the trim, pixels.")] public float shieldEdge = 3;
        [Tooltip("Pixels above its landing spot where the shield appears.")] public float shieldFall = 700;
        [Tooltip("Timeline second the shield appears and starts to fall (it lands on the hit, 0.9).")] public float fallStart = 0.66f;
        [Tooltip("How much it squashes on landing (0.08 = 8%).")] public float squash = 0.08f;
        [Tooltip("Seconds the squash takes to spring back.")] public float squashTime = 0.1f;
        [Tooltip("Seconds the trim and cracks take to cool from the slam flare.")] public float flareTime = 0.3f;
        [Tooltip("Blob shadow on the floor while it falls: width as a multiple of the shield width.")] public float shadowWidth = 1.3f;
        public float shadowHeight = 50;
        [Range(0, 1)] public float shadowAlpha = 0.5f;

        [Header("Carved sun and cracks (code shield, no plate)")]
        [Tooltip("Centre of the carved sun compass from the shield's bottom centre.")] public Vector2 emblemOffset = new Vector2(0, 175);
        [Tooltip("Outer radius of the compass ring, pixels.")] public float emblemRing = 30;
        public float emblemRingWidth = 10;
        [Tooltip("Length of each compass spike past the ring.")] public float emblemSpike = 42;
        public float emblemSpikeWidth = 16;
        [Tooltip("Directions (degrees, 0 = right, 90 = up) of the cracks running out of the compass.")] public float[] crackAngles = { -160f, -115f, -70f, -25f, 20f, 160f };
        [Tooltip("Seed of the crack zigzags, so they are the same every time.")] public int crackSeed = 11;
        [Tooltip("Length of one zigzag step, pixels.")] public float crackStep = 22;
        [Tooltip("Random turn per step, degrees each way.")] public float crackJitter = 28;
        [Tooltip("Gold crack line width, pixels.")] public float crackWidth = 5;
        [Tooltip("Width of the soft crack light, pixels.")] public float crackGlowWidth = 22;
        [Tooltip("Alpha of the crack light at full glow.")] [Range(0, 1)] public float crackGlowAlpha = 0.5f;
        [Tooltip("Crack glow once the slam flare has cooled (0..1).")] [Range(0, 1)] public float crackGlowRest = 0.55f;
        [Tooltip("Crack glow while falling, at the end of the fall (0..1).")] [Range(0, 1)] public float crackGlowFalling = 0.3f;
        [Tooltip("Share the crack glow throbs by after the slam.")] public float crackPulse = 0.12f;

        [Header("Painted shield (from the -char plate, when the hero has one)")]
        [Tooltip("Plate point (0..1 across, 0..1 up from the bottom) that maps to the face's top left corner. The four points frame the upper half of the painted shield round its sun compass, at about the face's own aspect.")] public Vector2 plateTL = new Vector2(0.5908f, 0.7591f);
        public Vector2 plateTR = new Vector2(0.9668f, 0.7591f);
        public Vector2 plateBL = new Vector2(0.4297f, 0.3945f);
        public Vector2 plateBR = new Vector2(0.9619f, 0.388f);
        [Tooltip("Share of the painted face, at each edge, that fades into the code face under it.")] [Range(0, 0.5f)] public float plateFeather = 0.1f;
        [Tooltip("Pixels the painted face sits in from the trim.")] public float plateInset = 4;
        [Range(0, 1)] public float plateAlpha = 1f;

        [Header("Sandstone slabs")]
        [Tooltip("Pixels from his card centre to each inner slab.")] public float innerX = 168;
        public Vector2 innerSize = new Vector2(100, 175);
        [Tooltip("Pixels from his card centre to each outer slab.")] public float outerX = 262;
        public Vector2 outerSize = new Vector2(90, 130);
        [Tooltip("Degrees the inner slabs lean outward once risen.")] public float innerTilt = 3;
        public float outerTilt = 5;
        [Tooltip("Timeline seconds the inner pair rises.")] public Vector2 innerRise = new Vector2(0.9f, 0.97f);
        [Tooltip("Timeline seconds the outer pair rises.")] public Vector2 outerRise = new Vector2(0.92f, 0.99f);
        [Tooltip("Overshoot of the rise (OutBack strength).")] public float riseBack = 1.6f;
        [Tooltip("Heights of the low and middle steps as shares of the slab height (the top step is the full height).")] public Vector2 slabSteps = new Vector2(0.55f, 0.8f);
        [Tooltip("Widths of the middle and top steps as shares of the slab width; they sit on the slab's outer side.")] public Vector2 slabStepWidths = new Vector2(0.7f, 0.42f);
        [Tooltip("Gold trim round each step, pixels.")] public float slabTrim = 5;
        public float slabEdge = 2;
        [Tooltip("Height of the lit lip on top of each step, pixels.")] public float slabBevel = 7;
        [Tooltip("Extra pixels the slabs sit down into the floor.")] public float slabSink = 0;
        [Tooltip("Part of the -fx plate (0..1, from the bottom left) whose cracked sandstone fills the slab faces.")] public Rect slabTexRect = new Rect(0.322f, 0.0625f, 0.225f, 0.156f);
        [Tooltip("Chips kicked up where each slab breaks the floor.")] public int riseChips = 5;

        [Header("Guard link (to each neighbour he protects)")]
        [Tooltip("Pixels in from each card centre where the arc meets the card top.")] public float linkInset = 25;
        [Tooltip("Canvas y of the arc's ends, just above the card tops (560).")] public float linkY = 572;
        [Tooltip("Pixels the arc rises at its middle.")] public float linkRise = 60;
        [Tooltip("Gold strip width, pixels.")] public float linkWidth = 14;
        public float linkEdge = 3;
        [Tooltip("Width of the soft light under the arc.")] public float linkGlowWidth = 40;
        public Color linkGlowColour = new Color(1f, 0.62f, 0.12f);
        [Range(0, 1)] public float linkGlowAlpha = 0.45f;
        [Tooltip("Size of the stud at each end, pixels.")] public float linkStud = 18;
        [Tooltip("Size of the clasp at the top of the arc, pixels.")] public float linkClasp = 28;
        [Tooltip("Size of the bead of light that runs along the arc.")] public float linkBead = 30;
        [Tooltip("Timeline seconds the arc grows from his card to the neighbour.")] public Vector2 linkGrow = new Vector2(0.94f, 1.02f);
        [Tooltip("Timeline seconds the bead runs along the arc.")] public Vector2 linkBeadRun = new Vector2(1.02f, 1.16f);

        [Header("Dust and chips at the slam")]
        [Tooltip("Canvas y of the dust and chips: just above the letterbox bar at the hit (230).")] public float dustY = 240;
        [Tooltip("Pixels each side of the card centre the dust starts.")] public float dustSpread = 110;
        public Color dustColour = new Color(0.55f, 0.44f, 0.28f);
        [Range(0, 1)] public float dustAlpha = 0.6f;
        public int dustCount = 5;
        public float dustRadius = 30;
        public float dustSizeMin = 70;
        public float dustSizeMax = 120;
        public float dustLifeMin = 0.35f;
        public float dustLifeMax = 0.6f;
        public float dustGravity = -40;
        [Tooltip("Spread of the dust round its sideways direction, degrees.")] public float dustArc = 40;
        public float dustSpeedMin = 150;
        public float dustSpeedMax = 380;
        public int chipCount = 5;
        public float chipArc = 50;
        public float chipSizeMin = 8;
        public float chipSizeMax = 18;
        public float chipSpeedMin = 250;
        public float chipSpeedMax = 600;

        [Header("Gold motes over the wall")]
        [Tooltip("Timeline second the motes rise.")] public float moteAt = 0.97f;
        public float moteY = 250;
        [Tooltip("Spawn spread round the card centre, pixels.")] public float moteSpread = 150;
        public int moteCount = 12;
        public float moteArc = 60;
        public float moteSpeedMin = 60;
        public float moteSpeedMax = 180;
        [Tooltip("Negative rises.")] public float moteGravity = -80;
        public float moteSizeMin = 6;
        public float moteSizeMax = 12;
        public float moteLifeMin = 0.5f;
        public float moteLifeMax = 0.8f;
        public float moteIntensity = 1f;

        [Header("Boss bash")]
        public float bossGlowSize = 420;
        public float bossGlowLife = 0.3f;
        public float bossGlowIntensity = 1f;
        public int bossChips = 14;
        public float bossChipSizeMin = 22;
        public float bossChipSizeMax = 44;
        public int bossSparks = 12;
        public float sparkIntensity = 1.2f;
        public float bossSparkSpeed = 900;

        [Header("His card")]
        public float cardGlow = 0.6f;
    }
}
