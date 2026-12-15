using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of BoardLook.cs. Defaults are the values the code used before part 8.</summary>
    public sealed class BoardLookTuning : TuningAsset
    {
        [Header("Timing")]
        [Tooltip("Canvas pixels per second a blast wave travels.")] public float sweep = 4400f;
        [Tooltip("Longest stagger of a cell pop in seconds; new gems land 0.12 to 0.27 s after a clear.")] public float maxStagger = 0.18f;

        [Header("Ramp dress (a match that feeds a live Undertow, Riptide or Stoke)")]
        [Tooltip("Painted water crown on each matched cell: canvas pixels across at full size, seconds, alpha.")] public Vector3 dressCrown = new Vector3(230, 0.42f, 0.9f);
        [Tooltip("Painted drops thrown up from each matched cell.")] public int dressDrops = 4;
        [Tooltip("Drop size, canvas pixels, small to large.")] public Vector2 dressDropSize = new Vector2(34, 58);
        [Tooltip("Painted splash over a group of four or more: canvas pixels across at full size, seconds, alpha.")] public Vector3 dressSplash = new Vector3(420, 0.5f, 0.85f);
        [Tooltip("Ember dress, painted burst on each matched cell: canvas pixels across at full size, seconds, alpha.")] public Vector3 dressBurst = new Vector3(250, 0.4f, 0.9f);
        [Tooltip("Ember dress, painted flame tongue that licks up from each matched cell: width and height in canvas pixels, seconds.")] public Vector3 dressTongue = new Vector3(110, 210, 0.45f);
        [Tooltip("Ember dress, painted coals that rise from each matched cell, and their size, canvas pixels.")] public int dressCoals = 3;
        public Vector2 dressCoalSize = new Vector2(34, 58);
        [Tooltip("Ember dress, painted burst over a group of four or more: canvas pixels across at full size, seconds, alpha.")] public Vector3 dressBigBurst = new Vector3(460, 0.5f, 0.8f);
        [Tooltip("How much of the flat colour flash over each popped gem a dressed match keeps (1 is the plain match).")] [Range(0, 1)] public float dressFlash = 0.25f;
        [Tooltip("Painted head of the orbs that fly to the hero, times the orb's own size.")] public float dressOrbScale = 1.9f;

        [Header("Cell pop")]
        public float gemSize = 176;
        [Tooltip("Seconds the still copy waits before the wave reaches it; shorter waits skip the copy.")] public float holdMin = 0.03f;
        public float ghostLife = 0.2f;
        [Tooltip("Peak alpha of the swelling copy of a popped gem.")] public float ghostAlpha = 0.7f;
        [Tooltip("How far the pop flash leans to white at chain 1 (0 to 1). Low, so the gem keeps its colour.")] public float flashWhite = 0.1f;
        [Tooltip("Extra whitening of the flash at full chain heat (chain 5 and up).")] public float flashHeat = 0.35f;
        [Tooltip("The added white flash, used only from the outline chain step (outlineChainAt) up: seconds, brightness, peak alpha, peak point.")] public float flashLife = 0.17f, flashBright = 1.3f, flashAlpha = 0.9f, flashBump = 0.2f;
        [Tooltip("Every other pop flash is the gem's silhouette in its core colour drawn over it (not added): HDR boost and peak alpha.")] public float flashSoftBright = 1f, flashSoftAlpha = 0.55f;
        [Tooltip("The flash swells this many times as much as the ghost.")] public float flashSwell = 1.25f;
        [Tooltip("Added glow under each pop. Above about 1.5 brightness the gem colour clips to white.")] public float popGlowSize = 210, popGlowHeat = 40, popGlowLife = 0.2f, popGlowBright = 1.2f, popGlowBrightHeat = 0.6f;
        public float sparkSpeedMin = 250, sparkSpeedMax = 760, sparkSizeMin = 22, sparkSizeMax = 30, sparkGravity = 1200, sparkLifeMin = 0.3f, sparkLifeMax = 0.55f;

        [Header("Match")]
        [Tooltip("Chains above this count do not whiten more; chain 1 is 0 heat, this plus 1 is full.")] public float heatChains = 4f;
        [Tooltip("Seconds of stagger per 200 px between a cell and the match centre.")] public float matchStagger = 0.014f;
        public int sparksBig = 8, sparksSmall = 6;
        public float swellBase = 0.32f, swellStep = 0.05f;
        public float threeRingFrom = 40, threeRingTo = 118, threeRingLife = 0.2f, threeRingBright = 2f;
        public float fourRingFrom = 60, fourRingTo = 310, fourRingLife = 0.34f, fourRingBright = 2.5f;
        public float fourRing2From = 40, fourRing2To = 220, fourRing2Life = 0.22f, fourRing2Bright = 2.5f;
        public float fourGlowSize = 440, fourGlowLife = 0.24f, fourGlowBright = 2.4f;
        public int fourSparks = 26;
        public float fourRadius = 70, fourSpeedMin = 600, fourSpeedMax = 1300, fourSizeMin = 22, fourSizeMax = 30, fourLifeMin = 0.3f, fourLifeMax = 0.6f, fourGravity = 900;
        [Tooltip("How far the five-match centre glow leans from the gem colour to white (0 to 1).")] public float fiveGlowWhite = 0.4f;
        public float fiveGlowSize = 560, fiveGlowLife = 0.26f, fiveGlowBright = 2.4f, fiveGlowDelay = 0.1f;
        public float fiveGlow2Size = 760, fiveGlow2Life = 0.36f, fiveGlow2Bright = 2.4f, fiveGlow2Delay = 0.15f;
        [Tooltip("How far the five-match star flare leans from the gem colour to white (0 to 1).")] public float fiveFlareWhite = 0.4f;
        public float fiveFlareSize = 440, fiveFlareLife = 0.3f, fiveFlareBright = 3.5f;
        public float fiveRingFrom = 70, fiveRingTo = 200, fiveRingLife = 0.4f, fiveRingBright = 3f;
        public float fiveRing2From = 40, fiveRing2To = 160, fiveRing2Life = 0.28f, fiveRing2Bright = 3.5f;
        [Tooltip("How far the five-match inner ring and its sparks lean from the gem colour to white (0 to 1); white drew board-wide white rings.")] [Range(0, 1)] public float fiveRing2White = 0.3f;
        public int fiveSparks = 40;
        [Tooltip("Five-match spark size range, canvas px (without it the burst used the 10 px default).")] public float fiveSizeMin = 22, fiveSizeMax = 30;
        public float fiveRadius = 90, fiveSpeedMin = 700, fiveSpeedMax = 1600, fiveLifeMin = 0.35f, fiveLifeMax = 0.7f;
        public float fivePulse = 0.2f;
        [Header("Match, cascade")]
        [Tooltip("Seconds the rings of earlier blasts and chain steps take to fade once the next one fires.")] public float oldRingFade = 0.08f;
        public float chainRingFrom = 50, chainRingTo = 180, chainRingStep = 30, chainRingLife = 0.3f, chainRingBright = 2.2f, chainRingHeat = 0.8f, chainRingDelay = 0.03f;
        public int chainCap = 6;
        public float chainGlowBase = 0.2f, chainGlowStep = 0.06f;
        [Tooltip("Feel pass: the soft pop flash grows this much in alpha at full chain heat (chain 5), so each cascade step pops brighter.")] public float chainFlashGain = 0.3f;
        [Tooltip("Feel pass: a soft glow over each cascade match from chain 2: size, size per step, seconds, brightness, brightness per step.")] public float chainBloomSize = 260, chainBloomStep = 40, chainBloomLife = 0.2f, chainBloomBright = 0.9f, chainBloomBrightStep = 0.25f;

        [Header("Chain streak")]
        public float streakTravelMax = 520, streakTravelBase = 220, streakTravelStep = 50;
        public float streakLenBase = 150, streakLenStep = 50, streakWidth = 44, streakLife = 0.28f, streakDelay = 0.02f;
        public float streakBright = 2.2f, streakCoreBright = 3.5f;
        public float streakThinFrom = 0.35f, streakThinGain = 0.65f, streakBodyWidth = 46, streakCoreWidth = 16;

        [Header("Star flare")]
        public float flareTurn = 20, flareFrom = 0.6f, flareGrow = 0.5f, flareBump = 0.12f;

        [Header("Blast, shared")]
        public Color fire = new Color(1f, 0.62f, 0.3f);
        [Tooltip("Blast names: canvas pixels above the origin, size, big size, seconds, and how dark their edge is.")] public float stampLift = 170, stampSize = 64, stampBigSize = 64, stampLife = 0.9f, stampDark = 0.75f;
        [Tooltip("TMP outline width of the blast names (0 to 1); 0.67 at 48 px is about a 4 px edge.")] public float stampOutline = 0.67f;
        public Color frameDark = new Color(0.16f, 0.06f, 0.03f);
        [Tooltip("Ink fill of the flash frame of a wide blast or a board clear (0 to 1). It was the kit's 0.95, which hid the board.")] [Range(0, 1)] public float frameFill = 0.3f;
        public float prismRayDivisor = 5600f;
        public float beamLife = 0.2f, beamOvershoot = 60, beamCoreShare = 0.32f, beamThin = 0.7f, beamFade = 0.6f;
        public float beamBright = 2.4f, beamCoreBright = 3.5f, beamStarSize = 150, beamStarBright = 3.5f, beamStarExtra = 0.06f;
        public float bandLife = 0.36f, bandBright = 1.8f, bandAlpha = 0.7f, bandOpen = 0.4f, bandStretch = 1.4f, bandNarrow = 0.4f;

        [Header("Blast gem (kind 1)")]
        public float b1Mix = 0.35f;
        public float b1GlowSize = 360, b1GlowLife = 0.2f, b1GlowBright = 3.5f, b1GlowDelay = 0.1f;
        public float b1RingFrom = 40, b1RingTo = 200, b1RingLife = 0.26f, b1RingBright = 3f;
        public float b1Beam = 110;
        [Tooltip("Canvas pixels the 'Blast!' name sits above the origin cell, clear of the ring and the ghost.")] public float b1StampLift = 170;
        [Tooltip("The 'Blast!' name: font size, colour and the width of its dark edge in canvas pixels (eight offset copies).")] public float b1LabelSize = 64;
        public Color b1LabelColour = new Color(1f, 0.82f, 0.25f);
        public float b1LabelEdgePx = 4;
        public int b1Shake = 2, b1Stop = 1;

        [Header("Painted board bursts (judge 9, fix 8: no drawn rings, bars, dots or triangles)")]
        [Tooltip("Brightness of the painted burst over a match of four or five.")] public float groupImpactBright = 1.2f;
        [Tooltip("The colour's painted bits thrown from a popped gem (coal, drop, leaf, glint, shard), times the old chip size.")] public float bitScale = 1.6f;
        [Tooltip("Painted star flare: brightness cap and largest size, canvas px.")] public float flarePaintBright = 1.4f, flarePaintMax = 820;
        [Tooltip("Brightness of the painted streaks of a blast's arms and a prism's rays.")] public float beamPaintBright = 1.7f;
        [Tooltip("Width of a prism ray's painted streak, canvas px.")] public float rayPaintWidth = 56;
        [Tooltip("Painted fire burst of a wide blast: canvas px across at full size, seconds, alpha.")] public Vector3 b3Burst = new Vector3(640, 0.42f, 0.75f);

        [Header("Wide blast (kind 3)")]
        public float b3White = 0.2f;
        public float b3GlowSize = 720, b3GlowLife = 0.28f, b3GlowBright = 1.8f, b3GlowDelay = 0.1f;
        public Color b3Flare = new Color(1f, 0.9f, 0.7f);
        public float b3FlareSize = 1100, b3FlareLife = 0.34f, b3FlareBright = 3.5f;
        public float b3RingFrom = 60, b3RingTo = 560, b3RingLife = 0.42f, b3RingBright = 3f;
        [Tooltip("Width of the cross bands in canvas pixels.")] public float b3BandWidth = 620;
        [Tooltip("Extra length of the cross bands beyond the board.")] public float b3BandExtra = 80;
        public float b3BeamWhite = 0.3f, b3Beam = 120;
        public int b3Shake = 4, b3Stop = 2;
        public float b3Pulse = 0.35f;

        [Header("Prism (kind 2)")]
        [Tooltip("Centre glow in the colour the prism eats. Above about 1.5 brightness it clips to white.")] public float b2GlowSize = 420, b2GlowLife = 0.3f, b2GlowBright = 1.2f, b2GlowDelay = 0.12f;
        public float b2RingFrom = 40, b2RingTo = 200, b2RingStep = 70, b2RingLife = 0.32f, b2RingBright = 2.6f, b2RingGap = 0.04f;
        public float b2RingSat = 0.45f;
        public float b2FlareSize = 520, b2FlareLife = 0.3f, b2FlareBright = 1.2f;
        [Tooltip("Ray colour: b2RayMix 1 is the colour of the gems the prism takes, 0 a pastel rainbow of b2RaySat.")] public float b2RayBase = 0.05f, b2RaySat = 0.4f, b2RayMix = 1f, b2RayWidth = 42, b2RayBright = 3f;
        public int b2Shake = 3, b2Stop = 2;

        [Header("Board clear (kind 4)")]
        public float b4WashSize = 1500, b4WashLife = 0.3f, b4WashBright = 0.8f, b4WashDelay = 0.1f;
        public float b4GlowSize = 600, b4GlowLife = 0.32f, b4GlowBright = 1f, b4GlowDelay = 0.1f;
        public float b4FlareSize = 1300, b4FlareLife = 0.4f, b4FlareBright = 3.5f;
        [Tooltip("Board clear rings: gold lines drawn over the board. Bright is the HDR boost of the alpha-blended colour (1 = as is).")] public float b4RingFrom = 80, b4RingTo = 560, b4RingLife = 0.5f, b4RingBright = 1f;
        [Tooltip("Three more rings, each b4Ring2Step wider. Hue and Sat are no longer used: the rings are b4RingColour.")] public float b4Ring2From = 60, b4Ring2To = 380, b4Ring2Step = 90, b4Ring2Life = 0.45f, b4Ring2Bright = 1f, b4Ring2Hue = 0.1f, b4Ring2Sat = 0.5f, b4Ring2Delay = 0.03f, b4Ring2Gap = 0.04f;
        public Color b4RingColour = new Color(1f, 0.82f, 0.3f);
        [Tooltip("Largest radius of any board clear ring in canvas pixels, so none runs over the boss or the hero names; peak alpha; line width in canvas pixels.")] public float b4RingMax = 560, b4RingAlpha = 0.5f, b4RingWidth = 10;
        public Color b4Glint = new Color(0.85f, 0.9f, 1f);
        public int b4Glints = 14;
        public float b4GlintRadius = 300, b4GlintSpeed = 260;
        public int b4Shake = 5, b4Stop = 4;
        public float b4Pulse = 0.6f;
        public float b4TintReach = 1100, b4TintSat = 0.35f;

        [Header("Blast cell pops")]
        [Tooltip("Chain heat given to blast cell pops: it whitens and brightens their flash, so keep it low.")] public float blastPopHeat = 0.2f, blastPopSwell = 0.4f;
        public int blastPopSparks = 6;

        [Header("Spell, shape trace")]
        public float traceSize = 180, traceLife = 0.32f, traceBright = 1.8f, traceAlpha = 0.45f, traceBump = 0.25f, traceDelay = 0.06f, traceStep = 0.025f;

        [Header("Spell, Mend (square)")]
        public Color mendGreen = new Color(0.6f, 1f, 0.7f);
        public float mendMix = 0.5f;
        public float mendGlowSize = 520, mendGlowLife = 0.4f, mendGlowBright = 2.2f, mendGlowDelay = 0.08f;
        public int mendLeaves = 18;
        public float mendRadius = 150, mendGravity = -420, mendSizeMin = 14, mendSizeMax = 26, mendSpin = 180, mendLifeMin = 0.6f, mendLifeMax = 1f;
        public float mendFly = 0.32f, mendWidth = 60, mendArc = 140, mendBright = 3f, mendDelay = 0.12f;
        public float mendRingFrom = 60, mendRingTo = 230, mendRingLife = 0.4f, mendRingBright = 2.5f;
        public float mendHitGlowSize = 320, mendHitGlowLife = 0.3f, mendHitGlowBright = 2.4f;
        public int mendHitEmbers = 16;
        public float mendHitRadius = 80, mendCardGlow = 0.6f;

        [Header("Spell, Bolt (L)")]
        public float boltDelay = 0.06f, boltWhite = 0.3f;
        public float boltGlowSize = 360, boltGlowLife = 0.2f, boltGlowBright = 3.5f, boltGlowDelay = 0.1f;
        public float boltGlow2Size = 520, boltGlow2Life = 0.3f, boltGlow2Bright = 2.5f;
        public float boltSparkDelay = 0.1f;
        public int boltSparks = 22;
        public float boltRingWhite = 0.5f;
        public float boltRingFrom = 240, boltRingTo = 90, boltRingLife = 0.5f, boltRingBright = 2.2f, boltRingDelay = 0.2f;
        public float boltRing2From = 300, boltRing2To = 110, boltRing2Bright = 1.8f, boltRing2Delay = 0.3f;
        public float lightningJitter = 70, lightningLife = 0.22f, lightningBody = 34, lightningCore = 10, lightningBright = 2.6f, lightningCoreBright = 4f;

        [Header("Spell, Ward (T)")]
        public float wardMix = 0.5f;
        public float wardRingFrom = 60, wardRingTo = 280, wardRingLife = 0.4f, wardRingBright = 2.6f, wardDelay = 0.06f;
        public float wardRing2From = 40, wardRing2To = 200, wardRing2Life = 0.3f, wardRing2Bright = 3f;
        public float wardFlareWhite = 0.4f, wardFlareSize = 480, wardFlareLife = 0.3f, wardFlareBright = 3f;
        public float wardFly = 0.26f, wardFlyStep = 0.03f, wardWidth = 44, wardArc = 80, wardBright = 3f, wardBoltDelay = 0.12f;
        public float wardHitRingFrom = 40, wardHitRingTo = 170, wardHitRingLife = 0.34f, wardHitRingBright = 2.6f;
        public float wardHit2From = 30, wardHit2To = 120, wardHit2Life = 0.24f, wardHit2Bright = 3f;
        public float wardCardGlow = 0.5f;

        [Header("Match shards (part 9): gem chips per popped cell, by match size and chain")]
        [Tooltip("Shards per cell for a match of 3, 4 and 5 or more (HTML 4, 6, 10).")] public int shards3 = 5, shards4 = 7, shards5 = 10;
        [Tooltip("Extra shards per cell from chain 3 (HTML 2), and one more for each chain step past 3.")] public int shardsChain = 2, shardsChainStep = 1;
        [Tooltip("Most shards per cell.")] public int shardsCap = 16;
        [Tooltip("Shard size in canvas pixels; each match size step past 3 adds shardSizeStep.")] public float shardSizeMin = 22, shardSizeMax = 44, shardSizeStep = 5;
        [Tooltip("Shard speed in canvas pixels per second; each match size step past 3 and each chain step adds this share.")] public float shardSpeedMin = 380, shardSpeedMax = 950, shardSpeedStep = 0.12f;
        [Tooltip("Shard gravity, life range (seconds) and brightness. The life is short so chips stay over the board and do not fly over the hero strips.")] public float shardGravity = 1900, shardLifeMin = 0.26f, shardLifeMax = 0.42f, shardBright = 1.2f;
        [Tooltip("Chips are drawn over the colour behind them (true adds light, which turns them white over a pop).")] public bool shardAdditive = false;
        [Tooltip("Sort steps above the board effects layer, so chips draw over the pop ghost and flash.")] public int shardSort = 2;
        [Tooltip("Spawn circle radius of a cell's chips, canvas pixels.")] public float shardRadius = 40;
        [Tooltip("Spawn circle radius of the match of 3 spark burst.")] public float threeSparkRadius = 60;
        [Tooltip("Spark burst at the middle of a match of 3 (bigger matches have their own burst).")] public int threeSparks = 12;
        [Tooltip("Extra swell of the pop ghost per chain step past 1 (counted up to 4 steps).")] public float chainSwell = 0.05f;

        [Header("Match feel (feel pass): squash before the pop, painted sparks, a short hold")]
        [Tooltip("The popped gem squashes before it swells: wider by this share and flatter by it at the peak (0.2 = 20%). Reduced motion: none.")] public float popSquash = 0.2f;
        [Tooltip("Where in the ghost's life the squash peaks (0 to 1); the swell takes over after it.")] public float popSquashPeak = 0.22f;
        [Tooltip("Painted burst under each pop (FxArt fx-impact, tinted the gem colour) in place of the soft glow: size in canvas px (0: keep the glow), seconds, brightness (keep at or under 1.5, the painting burns white above it) and peak alpha.")] public float popImpactSize = 230, popImpactLife = 0.24f, popImpactBright = 1.2f, popImpactAlpha = 0.8f;
        [Tooltip("Brightness cap for the painted shockwave ring (FxArt fx-ring) on the 4 match, 5 match, Blast and frost landing rings. The drawn rings keep their own brightness.")] public float artRingBright = 1.4f;
        [Tooltip("Painted ice shards (FxArt rime-shard) are this many times the drawn shard size: a painting has empty space round it.")] public float artShardScale = 2.2f;
        [Tooltip("While the match sparks are the drawn shape (the fx-spark file is missing), their size is the painted spark size times this: the drawn spark fills its quad, the painted one does not.")] public float drawnSparkScale = 0.6f;
        [Tooltip("Painted sparks (FxArt fx-spark, grey, tinted the gem colour) per popped cell, on top of the chips. 0: none.")] public int paintedSparks = 3;
        [Tooltip("Painted spark size range and speed range, canvas px and px per second; life range in seconds.")] public Vector2 paintedSparkSize = new Vector2(46, 78), paintedSparkSpeed = new Vector2(420, 820), paintedSparkLife = new Vector2(0.16f, 0.28f);
        [Tooltip("Brightness of the painted sparks (added light).")] public float paintedSparkBright = 1.6f;
        [Tooltip("Seconds of display hold (effects freeze, rules and gems run on) on a match of 4, and on a match of 5 or more. Off under Fast effects and Reduced motion.")] public float fourHold = 0.04f, fiveHold = 0.08f;
        [Tooltip("Highest canvas y a size or chain tag may sit at: under the board top (1082), so it never lands on the hero strips.")] public float tagTopY = 1030;

        [Header("Match outline (part 9, HTML fxC_outline)")]
        [Tooltip("Matches of this size or more flash as one soft glow in the gem's glow colour over the group (no outline).")] public int outlineAt = 5;
        [Range(0, 1)] [Tooltip("Not used since the group glow replaced the big-group outline; kept so saved assets still load.")] public float outlineBigAlpha = 0.5f;
        [Tooltip("Group glow: canvas px it reaches past the outer cell centres (100 is the cell edge), seconds, brightness (added).")] public float groupGlowPad = 150, groupGlowLife = 0.32f, groupGlowBright = 1.3f;
        [Range(0, 1)] [Tooltip("Peak alpha of the group glow.")] public float groupGlowAlpha = 0.55f;
        [Tooltip("From this chain step every match gets an outline in its hot colour.")] public int outlineChainAt = 4;
        public float outlineWidth = 10, outlineGlowWidth = 38, outlineLife = 0.3f, outlineBright = 3f, outlineGlowAlpha = 0.45f;

        [Header("Match tags (part 9): size and chain multipliers over the match")]
        public float tagSize = 64, tagLife = 0.9f, tagRise = 90, tagPop = 1.5f;
        [Tooltip("Canvas pixels the tag sits above the first matched cell: the cell top (100) plus 40.")] public float tagLift = 140;
        [Tooltip("Width of the tag's solid dark edge in canvas pixels (eight offset copies under it).")] public float tagEdgePx = 4;
        public Color tagColour = new Color(1f, 0.85f, 0.3f);
        [Tooltip("Dark edge of the tags and the board clear name.")] public Color labelEdge = new Color(0.12f, 0.06f, 0.02f);
        [Tooltip("TMP outline width (0 to 1, about 10 font atlas px at 1). 0.67 at 64 px is about a 5 px edge.")] public float tagOutline = 0.67f;

        [Header("Blast weight (part 9)")]
        [Tooltip("Blast gem: width in canvas pixels of the warm band along its row and column, drawn over the board (not added).")] public float b1BandWidth = 110;
        public float b1BandAlpha = 0.6f;
        [Tooltip("Colour of the blast gem's bands, a warm orange that stays orange because it is not added.")] public Color b1BandColour = new Color(1f, 0.6f, 0.25f);
        [Tooltip("Seconds the burnt-in afterglow stays on a blasted line.")] public float afterLife = 0.6f;
        public float afterAlpha = 0.3f, afterWidth = 130, afterBright = 1.6f;
        [Tooltip("Shards thrown from the blast origin (blast gem, wide blast).")] public int b1Shards = 18, b3Shards = 28;
        public float blastShardSizeMin = 18, blastShardSizeMax = 40, blastShardSpeed = 1300, blastShardRadius = 50;
        [Tooltip("Blasts touching more cells than this throw no chips from the cells, so the particle systems stay under the cap.")] public int chipCellsMax = 12;
        [Tooltip("Wide blast: width of the beams on the side rows and columns.")] public float b3SideBeam = 74;

        [Header("Prism rays (part 9): a line from the prism to each gem it takes")]
        [Tooltip("Seconds a ray holds full before it fades.")] public float rayHold = 0.06f;
        [Tooltip("Ray body: width in canvas pixels, drawn in the gem's core colour over the board; rayBright is its HDR boost (1 = as is). The thin core is added at rayCoreBright.")] public float rayLife = 0.22f, rayWidth = 26, rayCore = 8, rayBright = 1f, rayCoreBright = 1.4f;
        [Tooltip("Peak alpha of the ray body.")] public float rayBodyAlpha = 0.85f;
        [Tooltip("How far a ray's core leans from the gem colour to white (0 to 1).")] public float rayCoreWhite = 0.4f;
        public float rayRingFrom = 30, rayRingTo = 120, rayRingLife = 0.22f, rayRingBright = 2.6f;
        public int prismShards = 20;

        [Header("Board clear, top tier (part 9)")]
        [Tooltip("Spokes that rush in to the origin before the board goes off (HTML 80 ms).")] public int b4Spokes = 8;
        public float b4SpokeFrom = 460, b4SpokeLen = 170, b4SpokeWidth = 28, b4SpokeLife = 0.09f, b4SpokeBright = 3.2f;
        [Tooltip("Every cell lights as a rainbow square, the wave travelling out from the origin at this speed (canvas pixels per second).")] public float b4CellSweep = 8000;
        public float b4CellSize = 196, b4CellLife = 0.28f, b4CellAlpha = 0.45f, b4CellBright = 1.2f;
        [Tooltip("Extra saturation of the cell wave over the pop tint (b4TintSat).")] public float b4CellSat = 0.6f;
        [Tooltip("How white a wave cell starts before it settles to its rainbow colour (0 to 1).")] public float b4CellWhite = 0.2f;
        [Tooltip("The one board clear name at the board centre: font size, seconds, TMP outline width (0.55 at 96 px is about 6 px).")] public float b4LabelSize = 96, b4LabelLife = 1.1f, b4LabelOutline = 0.55f;
        public Color b4LabelColour = new Color(1f, 0.82f, 0.25f);
        [Tooltip("The board clear name's solid dark edge: colour and width in canvas pixels (eight offset copies under it).")] public Color b4LabelEdge = new Color(0.1f, 0.05f, 0.02f);
        public float b4LabelEdgePx = 8;
        [Tooltip("Dark plate behind the board clear name: colour with alpha, and size in canvas pixels.")] public Color b4PlateColour = new Color(0f, 0f, 0f, 0.45f);
        public Vector2 b4PlateSize = new Vector2(900, 150);
        public int b4Shards = 40;
        public float b4ShardRadius = 380;

        [Header("Painted gem burst (fx-gemshard)")]
        [Tooltip("Width of the burst on one cell of a match of 4 or a blast, canvas px, and how much wider it is in a match of 5.")] public float gemBurstCell = 300, gemBurstStep = 60;
        [Tooltip("Width at the gem a blast or prism starts from.")] public float gemBurstBlast = 560;
        [Tooltip("Painted bursts thrown over the board when two prisms meet.")] public int gemBurstBoard = 12;
        [Tooltip("Seconds and light of every burst.")] public float gemBurstLife = 0.42f, gemBurstBright = 1.25f;

        [Header("Frost crystal")]
        public Color iceColour = new Color(0.75f, 0.92f, 1f);
        public float iceMix = 0.5f;
        [Tooltip("Flights shorter than this land at once.")] public float frostInstant = 0.04f;
        public float frostTravelMax = 0.34f, frostArc = 110;
        public float frostBoltWidth = 44, frostBoltBright = 2.4f;
        [Tooltip("Length of the painted ice lance that flies to a cell (rime-lance), and its trail's width and light.")] public float frostLanceLen = 200, frostLanceTrail = 22, frostLanceTrailBright = 1.1f;
        [Tooltip("Frost puffs the painted lance leaves on its path (fx-smoke in the ice tint), their size in canvas px and seconds each.")] public int frostPuffs = 4;
        public float frostPuffSize = 84, frostPuffLife = 0.32f;
        [Tooltip("The strip of names, health and charge bars, play px: bottom, top, and the px over which a falling lance fades out above it and back in below it.")] public Vector3 stripBand = new Vector3(1098, 1262, 60);
        public Vector2 crystalSize = new Vector2(64, 104);
        public float crystalBright = 1.25f, crystalFrom = 0.7f, crystalTo = 1.15f;
        [Tooltip("The landing ring starts at the cell's rim and opens outward, so it never crosses the gem.")] public float landRimFrom = 92, landRimTo = 130;
        public float landRingLife = 0.3f, landRingBright = 2.2f;
        [Tooltip("Shortest and longest life of the ice chips and glints, seconds: the whole landing is over in 0.4 s.")] public Vector2 landChipLife = new Vector2(0.2f, 0.38f);
        [Tooltip("Radius the chips start from, canvas px, so they leave from the rim.")] public float landChipRadius = 80;
        public int landShards = 8;
        public float landShardMin = 10, landShardMax = 22, landAngle = 90, landArc = 220, landSpeedMin = 300, landSpeedMax = 800, landGravity = 1800;
        public int landGlints = 3;
        public float landGlintRadius = 60, landGlintMin = 26, landGlintMax = 44;
    }
}
