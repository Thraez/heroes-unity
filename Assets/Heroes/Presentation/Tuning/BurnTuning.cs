using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Burn.cs and Abilities/BurnSig.cs (Pyra's flint strikes in the band, then the part 10
    /// payoff: her gauntlet striking over her card, the thrown coal, the catch on the boss's chest and the flames that last as
    /// long as the burn). Positions are canvas pixels with y up; boss offsets are from the boss centre (about 540, 1935).
    /// The beat windows stay in code. The flame, fist and coal shapes are baked once from these colours, so a colour change
    /// shows after the next Play.</summary>
    public sealed class BurnTuning : TuningAsset
    {
        [Header("Colours")]
        public Color flint = new Color(1f, 0.78f, 0.42f);
        public Color ember = new Color(1f, 0.42f, 0.16f);
        [Tooltip("Smoke tint.")] public Color charColour = new Color(0.22f, 0.07f, 0.04f);
        [Range(0, 1)] public float smokeAlpha = 0.55f;
        [Tooltip("How far the ember vignette is dimmed (multiplier on ember).")] public float vignetteDim = 0.55f;

        [Header("Flame tongues (every flame)")]
        [Tooltip("Flame colour at the base (#FFE08A).")] public Color flameBase = new Color(1f, 0.878f, 0.541f);
        [Tooltip("Flame colour in the middle (#FF7A1E).")] public Color flameMid = new Color(1f, 0.478f, 0.118f);
        [Tooltip("Flame colour at the tip, which fades to alpha 0 (#C8321A).")] public Color flameTip = new Color(0.784f, 0.196f, 0.102f);
        [Tooltip("Small additive core at the base of each flame (#FFE6A0), brightness 1.")] public Color flameCore = new Color(1f, 0.902f, 0.627f);
        [Tooltip("Alpha of a flame body (alpha blend).")] [Range(0, 1)] public float bodyAlpha = 0.8f;
        [Range(0, 1)] public float coreAlpha = 0.7f;
        [Tooltip("Core size as a share of the flame width (width, height).")] public Vector2 coreSize = new Vector2(0.6f, 0.45f);
        [Tooltip("Where the core sits up the flame, as a share of its height.")] [Range(0, 0.5f)] public float coreAt = 0.13f;
        [Tooltip("Where a flame's base sits in its sprite, from the bottom (0 to 1).")] [Range(0, 0.5f)] public float flamePivot = 0.06f;
        [Tooltip("On: the code-drawn brown gauntlet rises over her and strikes (the hero art already holds one). Off: an ember-burst flash on her chest and the coal leaves from there.")] public bool gauntlet = false;
        [Tooltip("HDR brightness of the painted ember-tongue flames (additive, white tint).")] public float tongueBright = 1.2f;
        [Tooltip("Peak alpha of loose flames (wisps off the lasting flames).")] [Range(0, 1)] public float wispAlpha = 0.7f;
        [Tooltip("Flicker: height swings 1 +- this.")] [Range(0, 0.5f)] public float flickerAmount = 0.15f;
        [Tooltip("Flicker speed in swings per second.")] public float flickerHz = 6f;

        [Header("Sparks")]
        [Tooltip("Spark colour as it leaves (#FFD27A).")] public Color sparkHot = new Color(1f, 0.824f, 0.478f);
        [Tooltip("Spark colour as it dies (#FF6A1E).")] public Color sparkCold = new Color(1f, 0.416f, 0.118f);
        [Tooltip("Pull down, canvas pixels per second squared.")] public float sparkGravity = 1400;
        [Tooltip("Ember mote size range (min, max), canvas pixels.")] public Vector2 moteSize = new Vector2(8, 14);

        [Header("Band: the striking hand")]
        [Tooltip("The striking hand in the band art's pixels (centre origin).")] public Vector2 hand = new Vector2(150, 220);
        public float sparkBase = 40;
        public float sparkGain = 260;
        [Tooltip("Degrees per second the flint spark turns.")] public float sparkSpin = 90;
        public float glowBase = 120;
        public float glowGain = 340;
        public float glowAlpha = 0.8f;

        [Header("Band: flint strikes (three fans)")]
        public int fanCount = 10;
        public int fanCountStep = 4;
        public float fanAngle = -60;
        public float fanAngleStep = -20;
        public float fanArc = 80;
        public float fanSpeedMin = 400;
        public float fanSpeedMax = 1100;
        public float fanGravity = 1400;
        public float fanLifeMin = 0.25f;
        public float fanLifeMax = 0.45f;
        [Tooltip("Brightness of the band's spark fans (was the kit's 3, which turned them white).")] public float fanBright = 1.4f;
        public float strikeGlow = 220;
        public float strikeGlowStep = 60;
        [Tooltip("Brightness of the glow at each band strike (was 3.5).")] public float strikeGlowBright = 1.5f;

        [Header("Release: the flint gauntlet over her card")]
        [Tooltip("Gauntlet body (#5A3A28).")] public Color fistBody = new Color(0.353f, 0.227f, 0.157f);
        [Tooltip("Hot knuckle edge and cuff rim (#FFB040).")] public Color fistEdge = new Color(1f, 0.69f, 0.25f);
        [Tooltip("Gauntlet size, canvas pixels.")] public Vector2 fistSize = new Vector2(128, 160);
        [Tooltip("Gauntlet centre at the start of its rise, from the card top (the card top is y 540).")] public Vector2 fistFrom = new Vector2(0, -140);
        [Tooltip("Gauntlet centre at the top of its rise, from the card top. Its bottom edge stays above y 520, clear of the card names.")] public Vector2 fistTo = new Vector2(0, 60);
        [Tooltip("Seconds the gauntlet takes to rise.")] public float fistRise = 0.15f;
        [Tooltip("Knuckles from the gauntlet centre: where the sparks and the coal leave.")] public Vector2 knuckles = new Vector2(0, 62);
        public float fistGlowSize = 170;
        [Range(0, 1)] public float fistGlowAlpha = 0.5f;
        [Tooltip("Canvas pixels the gauntlet jabs toward the boss at the strike.")] public float strikeJab = 28;
        [Tooltip("Seconds the gauntlet takes to fade after the strike.")] public float strikeFade = 0.25f;
        [Tooltip("Knuckle flash at the strike, canvas pixels (additive, brightness 1).")] public float flashSize = 90;
        public float flashLife = 0.1f;
        [Tooltip("Spark streaks in the strike (min, max).")] public Vector2Int strikeSparkCount = new Vector2Int(20, 30);
        [Tooltip("Spark streak length and width.")] public Vector2 strikeSparkSize = new Vector2(30, 4);
        [Tooltip("Degrees wide the cone of sparks is, centred on the boss.")] public float strikeCone = 70;
        public Vector2 strikeSparkSpeed = new Vector2(600, 1100);
        public float strikeSparkLife = 0.35f;

        [Header("Release: the thrown coal")]
        [Tooltip("Where the coal lands, relative to the boss centre: the chest.")] public Vector2 landOffset = new Vector2(0, 45);
        [Tooltip("Canvas pixels the flight bows up off the straight line.")] public float emberArc = 100;
        [Tooltip("Coal body colour (#FF6A1E).")] public Color coalBody = new Color(1f, 0.416f, 0.118f);
        public float coalBodySize = 70;
        public float coalCoreSize = 30;
        [Tooltip("Soft halo round the coal (#FF5A1A).")] public Color coalHalo = new Color(1f, 0.353f, 0.102f);
        public float coalHaloSize = 120;
        [Range(0, 1)] public float coalHaloAlpha = 0.5f;
        [Tooltip("Trail sparks dropped per second (about 8 alive at once).")] public float trailRate = 32;
        [Tooltip("Trail spark size range.")] public Vector2 trailSize = new Vector2(6, 10);
        public float trailLife = 0.25f;
        [Tooltip("Gold streaks shed off the coal, the catch and the burn ticks (#FFB040).")] public Color shedColour = new Color(1f, 0.69f, 0.25f);
        [Tooltip("Shed streak length and width.")] public Vector2 shedSize = new Vector2(18, 6);
        public float shedLife = 0.3f;
        [Tooltip("Shed streaks per second of flight.")] public float shedRate = 20;
        [Tooltip("Top speed of a shed streak; slow, so it stays near the path.")] public float shedSpeed = 120;
        public float shedGravity = 600;

        [Header("Impact: the coal catches")]
        [Tooltip("Nothing in the catch burst goes further than this from the catch point.")] public float catchRadius = 150;
        public Vector2 catchGlowOffset = Vector2.zero;
        public Vector2 catchGlowSize = new Vector2(300, 260);
        [Range(0, 1)] public float catchGlowAlpha = 0.5f;
        [Tooltip("Seconds the catch lasts (effect clock).")] public float catchLife = 0.6f;
        [Tooltip("Flame tongues in the fan.")] public int catchTongues = 6;
        [Tooltip("Degrees each side of straight up the fan spreads.")] public float catchSpread = 65;
        [Tooltip("Tongue length at the sides and in the middle.")] public Vector2 catchLen = new Vector2(80, 125);
        [Tooltip("Tongue width range.")] public Vector2 catchWidth = new Vector2(60, 90);
        [Tooltip("Canvas pixels from the catch point to each tongue root.")] public float catchRoot = 10;
        [Tooltip("Seconds a tongue takes to leap to full size.")] public float catchIn = 0.07f;
        [Tooltip("Seconds a tongue holds before it settles.")] public float catchHold = 0.28f;
        public float catchSparkArc = 300;
        public int catchSparkCount = 18;
        [Tooltip("Spark speed range (min, max); with the life this keeps them inside the radius.")] public Vector2 catchSparkSpeed = new Vector2(250, 420);
        public float catchSparkLife = 0.3f;
        public int catchMotes = 8;
        public float catchMoteSpread = 60;
        [Tooltip("Mote rise speed range.")] public Vector2 catchMoteRise = new Vector2(60, 140);
        [Tooltip("No flame tip goes right of this canvas x (the small hit numbers stack at 870).")] public float flameMaxX = 780;
        [Tooltip("No catch flame tip goes above this canvas y (the boss name and HP bar are above 2280).")] public float flameMaxY = 2200;
        [Tooltip("Dark disc under the cast's big number.")] public Color backing = new Color(0.23f, 0.07f, 0.02f);
        public Vector2 backingSize = new Vector2(300, 150);
        public Vector2 backingOffset = Vector2.zero;
        [Range(0, 1)] public float backingAlpha = 0.6f;
        public float backingLife = 0.9f;
        public float backingFade = 0.3f;
        public int smokeCount = 4;
        public float smokeRadius = 80;
        public float smokeGravity = -240;
        public Vector2 smokeOffset = new Vector2(0, 60);

        [Header("Impact: painted fx plate (only if the hero has one)")]
        [Tooltip("Feather starts at this share of the radius.")] [Range(0, 1)] public float plateFeather = 0.6f;
        public float plateHeight = 420;
        public float plateMaxWidth = 600;
        [Range(0, 1)] public float plateAlpha = 0.7f;
        public float plateLife = 0.55f;

        [Header("Lasting flames: one big tongue per move left")]
        [Tooltip("Base of each big tongue from the boss centre: on the body, above 'Boss burning'. The last ones go out first.")]
        public Vector2[] tongueBases = { new Vector2(-50, -85), new Vector2(65, -82), new Vector2(-150, -70), new Vector2(160, -66) };
        [Tooltip("Width and height of each big tongue (60 to 120 wide, 140 to 220 tall).")]
        public Vector2[] tongueSize = { new Vector2(115, 220), new Vector2(110, 205), new Vector2(95, 180), new Vector2(92, 170) };
        [Tooltip("Lean of each big tongue in degrees (positive tips it left).")] public float[] tongueLeans = { -3, 4, -10, 10 };
        [Tooltip("Small licks between the big tongues, from the boss centre. They burn until the end. Big tongues plus licks stay at 6 or fewer.")]
        public Vector2[] lickBases = { new Vector2(-100, -88), new Vector2(112, -86) };
        public Vector2 lickSize = new Vector2(66, 145);
        public float[] lickLeans = { -8, 8 };
        [Tooltip("Soft ember light behind the flames (alpha blend), kept above y 1800.")] public Vector2 heatSize = new Vector2(420, 260);
        public Vector2 heatOffset = Vector2.zero;
        [Range(0, 1)] public float heatAlpha = 0.3f;
        [Tooltip("Seconds the flames take to rise.")] public float blazeIn = 0.25f;
        [Tooltip("Flame height with one move left, as a share of full.")] [Range(0, 1)] public float weakAt1 = 0.7f;
        [Tooltip("Loose wisps and motes per second off the flames.")] public float wispRate = 5;
        public Vector2 wispSize = new Vector2(46, 76);
        [Tooltip("Alpha of the flames while another hero's cut-in band is up.")] [Range(0, 1)] public float dimUnderCine = 0.2f;

        [Header("Lasting flames: the burn tick")]
        [Tooltip("Seconds the flare takes to rise.")] public float flareIn = 0.04f;
        [Tooltip("Seconds the flare holds at full.")] public float flareHold = 0.16f;
        [Tooltip("Seconds the flare takes to settle.")] public float flareOut = 0.15f;
        [Tooltip("Extra height of every flame at the flare (0.4 = 1.4x).")] public float flareGrow = 0.4f;
        [Tooltip("Extra width of every flame at the flare.")] public float flareWiden = 0.2f;
        [Tooltip("Seconds a spent tongue takes to go out.")] public float gutterLife = 0.5f;
        [Tooltip("Canvas pixels per second the spent flame lifts off.")] public float spentRise = 200;
        [Tooltip("Size of the spent flame as a share of its tongue.")] public float spentScale = 0.6f;
        public int tickSmoke = 3;
        public Vector2 tickBloomSize = new Vector2(380, 240);
        [Range(0, 1)] public float tickBloomAlpha = 0.4f;
        public int tickSparks = 14;
        public float tickSparkArc = 100;
        public Vector2 tickSparkSpeed = new Vector2(300, 650);
        [Tooltip("Where the tick number pops, from the boss centre: the boss's left (about x 300).")] public Vector2 tickNumberOffset = new Vector2(-240, 15);
        [Tooltip("Tick number colour (#FF7A2A).")] public Color tickNumberColour = new Color(1f, 0.478f, 0.165f);
        public float tickNumberSize = 64;
        [Tooltip("Tick number starts at this scale and settles to 1.")] public float tickNumberPopFrom = 1.3f;
        public float tickNumberPopTime = 0.15f;
        public float tickNumberLife = 0.9f;
        public float tickNumberRise = 70;
        [Tooltip("Seconds to look for the tick's number in the hit column.")] public float tickNumberWait = 0.4f;
        [Tooltip("Numbers right of this canvas x are in the small hit column (x 870).")] public float stackMinX = 700;
        [Tooltip("Lab preview: seconds before the first made-up tick.")] public float previewFirstTick = 1.4f;
        [Tooltip("Lab preview: seconds between made-up ticks.")] public float previewTickEvery = 0.8f;
    }
}
