using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Look numbers of Abilities/Nukex.cs and NukexSig.cs (Oska's Riptide). The swirl in the band is the part 8 look; the
    /// payoff after the band (thrown teeth, the hooked wave, the tear on the boss and the backwash heal) is part 10.
    /// Timeline seconds count the cutscene timeline (0.9 is the hit, the same in fast and full mode). The beat windows of
    /// the swirl and the shake and hit-stop strengths stay in code.
    /// </summary>
    public sealed class NukexTuning : TuningAsset
    {
        [Header("Colours")]
        [Tooltip("Bright Tide blue: swirl, gem glow, thrown teeth.")] public Color deep = new Color(0.16f, 0.52f, 1f);
        [Tooltip("Pale sea foam: tooth rims, the wave's lip, spray highlights.")] public Color crest = new Color(0.75f, 0.95f, 1f);
        [Tooltip("Colour of the heal on the cards (the frame of water and the bubbles).")] public Color life = new Color(0.36f, 0.94f, 0.69f);
        [Tooltip("Darkest water: the bottom of the wave and the tooth bodies' shade.")] public Color navy = new Color(0.04f, 0.165f, 0.4f);
        [Tooltip("Middle water: the wave's body and tooth bodies.")] public Color sea = new Color(0.086f, 0.408f, 0.784f);
        [Tooltip("Lit water near the wave's top.")] public Color shallow = new Color(0.21f, 0.706f, 0.925f);
        [Tooltip("Foam along the wave's lip and on its claws.")] public Color foam = new Color(0.82f, 0.956f, 1f);

        [Header("Riptide swirl (in the band)")]
        [Tooltip("Canvas pixels above the card centre where the swirl is centred.")] public Vector2 maw = new Vector2(0, 180);
        [Tooltip("Number of teeth in the ring.")] public int swirlCount = 8;
        [Tooltip("Degrees per second at the start.")] public float spinBase = 200;
        [Tooltip("Extra degrees per second at full wind-up.")] public float spinGain = 500;
        [Tooltip("Ring squash (1 = round).")] public float squash = 0.55f;
        [Tooltip("Ring radius at the start, canvas pixels.")] public float radiusStart = 330;
        [Tooltip("Radius the ring closes in by, canvas pixels.")] public float radiusClose = 170;
        [Tooltip("Size of a swirl tooth, canvas pixels.")] public Vector2 toothSize = new Vector2(48, 100);
        public float toothScaleMin = 0.7f;
        public float toothScaleGain = 0.5f;
        [Tooltip("Soft deep-blue glow behind the swirl, alpha blended.")] public float glowSize = 150;
        public float glowGain = 420;
        [Range(0, 1)] public float glowAlpha = 0.5f;

        [Header("Wind-up")]
        [Tooltip("How far the vignette tints toward deep blue (colour times this).")] public float vignetteDim = 0.45f;

        [Header("Gem flare (timeline)")]
        [Tooltip("Timeline second the first Tide gem flares.")] public float flareAt = 0.6f;
        [Tooltip("Timeline seconds between one gem's flare and the next.")] public float flareStep = 0.012f;
        [Tooltip("Most teeth thrown; above this the gems taking part are spread evenly over the board.")] public int maxTeeth = 14;
        [Tooltip("Soft blue glow under a flaring gem, canvas pixels, alpha blended.")] public float gemGlowSize = 210;
        [Range(0, 1)] public float gemGlowAlpha = 0.55f;
        [Tooltip("Water drops thrown up off each gem as its tooth leaves.")] public int gemDrops = 5;

        [Header("Thrown teeth (timeline)")]
        [Tooltip("Size of a thrown tooth at full size, canvas pixels (width, height).")] public Vector2 throwSize = new Vector2(74, 150);
        [Tooltip("Timeline seconds a tooth rises off its gem before it flies.")] public float riseTime = 0.05f;
        [Tooltip("Canvas pixels a tooth rises off its gem.")] public float riseHeight = 70;
        [Tooltip("Timeline second every tooth reaches the wave (the claws pop in then).")] public float arriveAt = 0.86f;
        [Tooltip("Sideways bow of a tooth's flight, canvas pixels: the teeth spiral in.")] public float throwBow = 260;
        [Tooltip("Size of a tooth when it joins the wave, share of its full size.")] public float arriveScale = 0.75f;
        [Tooltip("Copies trailing each tooth.")] public int throwTrail = 3;
        [Tooltip("Timeline seconds between trail copies.")] public float throwTrailLag = 0.016f;
        [Range(0, 1)] public float throwTrailAlpha = 0.45f;
        [Range(0, 1)] public float toothRimAlpha = 0.95f;

        [Header("Thin hit (no Tide gems)")]
        public float thinLife = 0.27f;
        public float thinWidth = 40;
        public float thinArc = 60;
        public float thinIntensity = 1f;
        public int thinTrail = 6;
        [Tooltip("Wave size with no Tide gems, share of the smallest wave.")] public float thinWaveScale = 0.7f;

        [Header("The hooked wave")]
        [Tooltip("Wave width with one Tide gem, canvas pixels.")] public float waveWidthMin = 700;
        [Tooltip("Wave width with ten or more Tide gems, canvas pixels.")] public float waveWidthMax = 860;
        [Tooltip("Height as a share of the width. At 860 x 0.625 the lip claws stay under canvas y 2250, below the boss name bar.")] public float waveAspect = 0.625f;
        [Tooltip("Canvas y of the wave's bottom (the boss panel's floor).")] public float waveBottom = 1662;
        [Tooltip("Canvas x of the wave's front (its hooked lip) while it forms, left of the boss.")] public float frontStart = 330;
        [Tooltip("Canvas pixels past the right edge the front reaches, as a share of the wave width.")] public float frontExit = 0.35f;
        [Tooltip("Timeline seconds the wave starts to rise at the gather spot.")] public float formAt = 0.74f;
        [Tooltip("Timeline seconds the wave reaches full size.")] public float formDone = 0.88f;
        [Tooltip("Wave scale when it starts to rise.")] public float formFrom = 0.3f;
        [Tooltip("Effect seconds the wave takes to tear across the boss and out.")] public float sweepLife = 0.62f;
        [Tooltip("How far the wave sinks as it leaves (share of its height lost).")] public float sweepSink = 0.45f;
        [Range(0, 1)] [Tooltip("Body alpha: high, so the boss shows only faintly through it.")] public float waveAlpha = 0.93f;
        [Tooltip("Texels of foam along the lip on the 512 x 320 wave texture.")] public float foamTexels = 7;
        [Tooltip("Drops flung off the front per frame while the wave runs.")] public int frontDrops = 2;
        [Range(0, 1)] [Tooltip("Hero's painted -fx plate behind the wave, when there is one.")] public float plateAlpha = 0.6f;
        [Tooltip("Plate size, share of the wave height.")] public float plateScale = 1.1f;
        [Tooltip("Plate feather: full inside this share of its radius, fading to 0 at the edge.")] public float plateFeather = 0.55f;
        public int plateMaskRes = 512;

        [Header("Claws on the lip")]
        [Tooltip("Claws on the smallest wave; one more for every two Tide gems, up to six.")] public int clawsMin = 2;
        [Tooltip("Claw height, share of the wave height.")] public float clawHeight = 0.2f;
        [Tooltip("How far a claw's base sits inside the lip, share of the claw height.")] public float clawInset = 0.28f;

        [Header("Tear on the boss (effect clock)")]
        [Tooltip("Claw tears left on the boss as the front passes it.")] public int rakeCount = 3;
        [Tooltip("Size of one tear, canvas pixels.")] public Vector2 rakeSize = new Vector2(440, 70);
        [Tooltip("Canvas pixels between tears.")] public float rakeGap = 95;
        [Tooltip("Tilt of the tears, degrees.")] public float rakeAngle = -16;
        public float rakeLife = 0.55f;
        [Range(0, 1)] public float rakeAlpha = 0.95f;
        [Tooltip("Spray drops at the tear on a thin board; more are added for a flooded one.")] public int sprayCount = 16;
        public int sprayGain = 20;
        public float spraySpeedMin = 400;
        public float spraySpeedMax = 1000;
        public float spraySizeMin = 12;
        public float spraySizeMax = 28;
        public float sprayGravity = 1800;
        [Tooltip("Small teeth torn off the boss and flung.")] public int tornCount = 4;
        public int tornGain = 6;
        public Vector2 tornSize = new Vector2(30, 60);
        public float tornGravity = 1600;

        [Header("Backwash heal on the cards (real time)")]
        [Tooltip("Seconds after the hit the water falls back toward the cards.")] public float backDelay = 0.3f;
        [Tooltip("Seconds a drop takes from the boss to a card.")] public float backTravel = 0.34f;
        [Tooltip("Extra seconds per card slot, so the drops land left to right.")] public float backStep = 0.03f;
        [Tooltip("Size of a falling drop, canvas pixels.")] public float backDropSize = 78;
        [Tooltip("Canvas pixels the drops' path bows up between the boss and the cards.")] public float backArc = 160;
        public int backTrail = 3;
        [Tooltip("Width of the water frame round a healed card, canvas pixels.")] public float frameWidth = 10;
        [Tooltip("Canvas pixels the frame sits outside the card's edge (cards are 8 px apart, so neighbouring frames just meet).")] public float frameInflate = 2;
        public float frameLife = 0.9f;
        [Range(0, 1)] public float frameAlpha = 0.95f;
        [Tooltip("Bubbles rising up each side of a healed card.")] public int bubblesPerSide = 3;
        public Vector2 bubbleSize = new Vector2(12, 22);
        [Range(0, 1)] public float bubbleAlpha = 0.75f;
        public int splashDrops = 8;

        [Header("Number backing")]
        [Tooltip("Dark disc under the big hit number for its first moments, so it reads over the wave.")] public Color numberBacking = new Color(0.024f, 0.094f, 0.227f);
        [Range(0, 1)] public float numberBackingAlpha = 0.55f;
        public Vector2 numberBackingSize = new Vector2(320, 160);
        public float numberBackingLife = 0.75f;

        [Header("Impact")]
        [Tooltip("Camera punch at the hit, plus this times the flood share.")] public float punchBase = 0.8f;
        public float punchGain = 0.6f;
        public float postBase = 0.6f;
        public float postGain = 0.4f;
    }
}
