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
        [Tooltip("Amber crack line (alpha blended, #FFB830).")] public Color crackCore = new Color(1f, 0.722f, 0.188f);
        [Tooltip("Soft additive light along the cracks (#FF9A1A). Kept orange so it never adds up to lemon white on the sand.")] public Color crackGlow = new Color(1f, 0.604f, 0.102f);
        [Tooltip("The shield's rim (#C8901E).")] public Color shieldRim = new Color(0.784f, 0.565f, 0.118f);
        [Tooltip("Centre of the code shield face's radial shade (#E8C890).")] public Color faceCentre = new Color(0.91f, 0.784f, 0.565f);
        [Tooltip("Edge of the code shield face's radial shade (#A07840).")] public Color faceEdge = new Color(0.627f, 0.471f, 0.251f);
        [Tooltip("The slabs' stone rim (#8A6A3A).")] public Color slabRim = new Color(0.541f, 0.416f, 0.227f);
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
        [Tooltip("Canvas y of the floor the payoff stands on: the top of the bottom letterbox bar after the hit.")] public float floorY = 1262;
        [Tooltip("Canvas y the floor sinks to as the letterbox leaves: just above the card bottom (80), so the wall stays inside the card and the shield top stays under the HUD shield label (310).")] public float settleFloor = 1262;
        [Tooltip("Canvas y of the card tops where the shield lands, from the fall to 1.12. Nothing covers text there.")] public float slamFloor = 1262;
        [Tooltip("Timeline seconds the floor eases from slamFloor to settleFloor.")] public Vector2 settle = new Vector2(1.14f, 1.24f);
        [Tooltip("Timeline seconds the shield, slabs and links fade out.")] public Vector2 fade = new Vector2(1.22f, 1.33f);

        [Header("Tower shield")]
        [Tooltip("Face size in canvas pixels. The rim and edge add 15 px round it, so the whole shield is 177 x 212: about 200 x 240 on screen under the cutscene zoom (1.13), and it fits between the card bottom and the HUD shield label once settled.")] public Vector2 shieldSize = new Vector2(150, 184);
        [Tooltip("Pixels the shield's face bottom stands above the floor (the rim and edge take 15 of them).")] public float shieldLift = 14;
        [Tooltip("Pixels the top arches above its corners.")] public float shieldArch = 34;
        [Tooltip("Rim width, pixels.")] public float shieldTrim = 12;
        [Tooltip("Dark edge outside the trim, pixels.")] public float shieldEdge = 3;
        [Tooltip("Pixels above its landing spot where the shield appears.")] public float shieldFall = 700;
        [Tooltip("Timeline second the shield appears and starts to fall (it lands on the hit, 0.9).")] public float fallStart = 0.66f;
        [Tooltip("How much it squashes on landing (0.08 = 8%).")] public float squash = 0.08f;
        [Tooltip("Seconds the squash takes to spring back.")] public float squashTime = 0.1f;
        [Tooltip("Seconds the trim and cracks take to cool from the slam flare.")] public float flareTime = 0.3f;
        [Tooltip("Alpha the shield dims to after the slam, so Orrin's portrait shows through it.")] [Range(0, 1)] public float shieldDim = 0.35f;
        [Tooltip("Timeline seconds of the dim. The brief asked for impact + 1.0 s (1.9), but the shot ends at 1.35, so it is reached by the settled frame.")] public Vector2 shieldDimTime = new Vector2(1.14f, 1.22f);
        [Tooltip("Share of its size the shield shrinks to (pivot at its foot) while it slides into the HUD shield label.")] public float settleScale = 0.55f;
        [Tooltip("Pixels above settleFloor where the shrunk shield's middle ends up: the HUD Shield N label spot (about y 322).")] public float settleSlide = 230;
        [Tooltip("Blob shadow on the floor while it falls: width as a multiple of the shield width.")] public float shadowWidth = 1.3f;
        public float shadowHeight = 50;
        [Range(0, 1)] public float shadowAlpha = 0.5f;

        [Header("Carved sun and cracks (code shield, no plate)")]
        [Tooltip("Centre of the carved sun compass from the shield's bottom centre.")] public Vector2 emblemOffset = new Vector2(0, 105);
        [Tooltip("Outer radius of the compass ring, pixels.")] public float emblemRing = 32;
        public float emblemRingWidth = 7;
        [Tooltip("Length of each compass spike past the ring.")] public float emblemSpike = 28;
        public float emblemSpikeWidth = 11;
        [Tooltip("Directions (degrees, 0 = right, 90 = up) of the cracks running out of the compass.")] public float[] crackAngles = { -160f, -115f, -70f, -25f, 20f, 160f };
        [Tooltip("Seed of the crack zigzags, so they are the same every time.")] public int crackSeed = 11;
        [Tooltip("Length of one zigzag step, pixels.")] public float crackStep = 22;
        [Tooltip("Random turn per step, degrees each way.")] public float crackJitter = 28;
        [Tooltip("Amber crack line width, pixels.")] public float crackWidth = 4;
        [Tooltip("Width of the soft crack light, pixels: it fades out 14 px each side of the line.")] public float crackGlowWidth = 28;
        [Tooltip("Alpha of the crack light at rest.")] [Range(0, 1)] public float crackGlowAlpha = 0.6f;
        [Tooltip("Crack glow once settled, as a share of crackGlowAlpha.")] public float crackGlowRest = 1f;
        [Tooltip("Crack glow while falling, at the end of the fall (share of crackGlowAlpha).")] public float crackGlowFalling = 0.5f;
        [Tooltip("Extra share of crackGlowAlpha in the single pulse at the slam (0.6 lifts 0.6 to about 0.96).")] public float crackSlamPulse = 0.6f;
        [Tooltip("Seconds the slam pulse takes, up and back down once (from the hit at 0.9, so it is over by the wall frame at 1.03).")] public float crackPulseTime = 0.12f;

        [Header("Painted shield (from the -char plate, when the hero has one)")]
        [Tooltip("Plate point (0..1 across, 0..1 up from the bottom) that maps to the face's top left corner. The four points frame the upper half of the painted shield round its sun compass, at about the face's own aspect.")] public Vector2 plateTL = new Vector2(0.5908f, 0.7591f);
        public Vector2 plateTR = new Vector2(0.9668f, 0.7591f);
        public Vector2 plateBL = new Vector2(0.4297f, 0.3945f);
        public Vector2 plateBR = new Vector2(0.9619f, 0.388f);
        [Tooltip("Share of the painted face, at each edge, that fades into the code face under it.")] [Range(0, 0.5f)] public float plateFeather = 0.1f;
        [Tooltip("Pixels the painted face sits in from the trim.")] public float plateInset = 4;
        [Range(0, 1)] public float plateAlpha = 1f;

        [Header("Sandstone slabs")]
        [Tooltip("Pixels from his card centre to each inner slab. The inner slabs tuck behind the shield, the outer ones stand in front of them; with the rim they reach at most 136 px out (the card edge is 97), clear of the neighbours' ability names (which end about 141 px out).")] public float innerX = 140;
        [Tooltip("Inner slab size, pixels (90 to 140 px tall on screen).")] public Vector2 innerSize = new Vector2(80, 170);
        [Tooltip("Pixels from his card centre to each outer slab.")] public float outerX = 190;
        public Vector2 outerSize = new Vector2(60, 130);
        [Tooltip("Heights of the four broken top points as shares of the slab height, from the side next to the shield to the outer side.")] public Vector4 innerTop = new Vector4(0.92f, 1f, 0.84f, 0.62f);
        public Vector4 outerTop = new Vector4(0.95f, 1f, 0.62f, 0.4f);
        [Tooltip("Random change of each inner top point, share of the height each way (seeded, the same every time).")] public float topJitter = 0.05f;
        [Tooltip("Degrees the inner slabs lean outward once risen.")] public float innerTilt = 1.5f;
        public float outerTilt = 2f;
        [Tooltip("Timeline seconds the inner pair rises.")] public Vector2 innerRise = new Vector2(0.9f, 0.97f);
        [Tooltip("Timeline seconds the outer pair rises.")] public Vector2 outerRise = new Vector2(0.92f, 0.99f);
        [Tooltip("Overshoot of the rise (OutBack strength).")] public float riseBack = 1.6f;
        [Tooltip("Stone rim round each slab's sides and top, pixels.")] public float slabRimWidth = 6;
        [Tooltip("Dark edge outside the rim, pixels.")] public float slabEdge = 2;
        [Tooltip("Width of the soft shadow round each slab, pixels.")] public float slabShadow = 20;
        [Range(0, 1)] public float slabShadowAlpha = 0.4f;
        [Tooltip("Shadow offset, pixels; x is outward.")] public Vector2 slabShadowOffset = new Vector2(2, -3);
        [Tooltip("Width of the sunlit lip along each broken top, pixels.")] public float slabLip = 5;
        [Tooltip("Extra pixels the slabs sit down into the floor.")] public float slabSink = 0;
        [Tooltip("Timeline seconds the slabs sink back (scale to 0 at their foot, InQuad).")] public Vector2 slabSinkTime = new Vector2(1.12f, 1.2f);
        [Tooltip("Chips kicked up where each slab breaks the floor.")] public int riseChips = 5;

        [Header("Guard link (to each neighbour he protects)")]
        [Tooltip("Pixels from Orrin's card centre where the arc starts; it ends the same distance in from the neighbour's centre, so it spans the gap between the cards, clear of the first name words.")] public float linkInset = 70;
        [Tooltip("Canvas y of the arc's ends: just under the card tops (560), over the names.")] public float linkY = 1510;
        [Tooltip("Pixels the arc rises at its middle (to y 550).")] public float linkRise = 18;
        [Tooltip("Arc colour (#FFC83A).")] public Color linkCore = new Color(1f, 0.784f, 0.227f);
        [Tooltip("Arc width, pixels.")] public float linkWidth = 6;
        public float linkEdge = 1.5f;
        [Tooltip("Width of the soft additive light round the arc.")] public float linkGlowWidth = 16;
        [Tooltip("Additive light colour (#FFD27A).")] public Color linkGlowColour = new Color(1f, 0.824f, 0.478f);
        [Range(0, 1)] public float linkGlowAlpha = 0.5f;
        [Tooltip("Size of the stud at Orrin's end, pixels.")] public float linkStud = 10;
        [Tooltip("Size of the clasp at the top of the arc, pixels.")] public float linkClasp = 14;
        [Tooltip("Length and width of the chevron at the neighbour's end, pixels.")] public Vector2 linkChevron = new Vector2(18, 20);
        [Tooltip("Size of the bead of light that runs along the arc.")] public float linkBead = 22;
        [Tooltip("Timeline seconds the arc grows from his card to the neighbour.")] public Vector2 linkGrow = new Vector2(0.94f, 1.02f);
        [Tooltip("Timeline seconds the bead runs along the arc.")] public Vector2 linkBeadRun = new Vector2(1.02f, 1.16f);

        [Header("Guard wings (stone arcs from the shield to each neighbour he guards)")]
        [Tooltip("Pixels out and above slamFloor of the shield end of each wing.")] public Vector2 wingShoulder = new Vector2(130, 230);
        [Tooltip("Pixels above slamFloor of the neighbour end, over its card top centre.")] public float wingEnd = 40;
        [Tooltip("Pixels the wing's middle is raised.")] public float wingRaise = 90;
        public int wingSamples = 20;
        public float wingBodyWidth = 26;
        public Color wingBodyColour = new Color(0.91f, 0.784f, 0.565f);
        [Range(0, 1)] public float wingBodyAlpha = 0.9f;
        public float wingEdgeWidth = 34;
        public Color wingEdgeColour = new Color(0.541f, 0.416f, 0.227f);
        public float wingLightWidth = 60;
        public Color wingLightColour = new Color(1f, 0.824f, 0.478f);
        [Range(0, 1)] public float wingLightAlpha = 0.35f;
        [Tooltip("Timeline seconds the wings grow from the shield to the neighbour.")] public Vector2 wingGrow = new Vector2(0.95f, 1.02f);
        [Tooltip("Half dome of light on the neighbour's card top, pixels, and colour.")] public Vector2 domeSize = new Vector2(200, 110);
        public Color domeColour = new Color(1f, 0.784f, 0.227f);
        [Range(0, 1)] public float domeAlpha = 0.45f;

        [Header("Taking the hits (boss shards redirected along the wings)")]
        [Tooltip("Timeline second the shards start to fall.")] public float redirectAt = 1.02f;
        public Vector2 shardSize = new Vector2(160, 40);
        public Color shardColour = new Color(0.478f, 0.247f, 0.69f);
        [Range(0, 1)] public float shardAlpha = 0.9f;
        public Color shardHeadColour = new Color(0.788f, 0.627f, 1f);
        [Range(0, 1)] public float shardHeadAlpha = 0.5f;
        public float shardHeadSize = 60;
        [Tooltip("Canvas y the shards fall from.")] public float shardTop = 2000;
        [Tooltip("Pixels above slamFloor where a shard glances off the dome.")] public float shardLand = 60;
        [Tooltip("Pixels above slamFloor of the shield centre the shards run into.")] public float shardTarget = 150;
        public float shardDropTime = 0.08f;
        public float shardRunTime = 0.1f;
        public int shardSparks = 14;
        public float shardSparkSizeMin = 10;
        public float shardSparkSizeMax = 20;
        [Tooltip("Pixels the shield is knocked toward the far side by each shard, and how long it takes.")] public float knock = 10;
        public float knockTime = 0.1f;

        [Header("Dust ring and card shake at the slam")]
        [Tooltip("Dust colour (#D8B880).")] public Color ringColour = new Color(0.847f, 0.722f, 0.502f);
        [Range(0, 1)] public float ringAlpha = 0.6f;
        [Tooltip("Ellipse size at the slam, pixels.")] public Vector2 ringFrom = new Vector2(340, 90);
        [Tooltip("Ellipse size it spreads to.")] public Vector2 ringTo = new Vector2(520, 140);
        [Tooltip("Seconds it spreads and fades.")] public float ringTime = 0.3f;
        [Tooltip("Pixels the ring's bottom edge sits above the visible floor (the top of the bottom letterbox bar).")] public float ringLift = 6;
        [Tooltip("Pixels his card shakes at the slam.")] public float cardShake = 8;
        [Tooltip("Seconds the card shake lasts.")] public float cardShakeTime = 0.12f;

        [Header("Dust and chips at the slam")]
        [Tooltip("Canvas y of the dust and chips: just above the letterbox bar at the hit (230).")] public float dustY = 1270;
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
        public float moteY = 1280;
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
