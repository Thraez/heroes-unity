using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Burn.cs and Abilities/BurnSig.cs (Pyra's flint strikes in the band, then the part 10
    /// payoff: the strike over her card, the thrown ember, the catch on the boss and the flames that last as long as the burn).
    /// Positions are canvas pixels with y up; boss offsets are from the boss centre (about 540, 1935). The beat windows stay in code.</summary>
    public sealed class BurnTuning : TuningAsset
    {
        [Header("Colours")]
        public Color flint = new Color(1f, 0.78f, 0.42f);
        public Color ember = new Color(1f, 0.42f, 0.16f);
        [Tooltip("Smoke tint.")] public Color charColour = new Color(0.22f, 0.07f, 0.04f);
        [Range(0, 1)] public float smokeAlpha = 0.55f;
        [Tooltip("How far the ember vignette is dimmed (multiplier on ember).")] public float vignetteDim = 0.55f;
        [Tooltip("Outer layer of every flame: deep red.")] public Color flameOuter = new Color(0.78f, 0.2f, 0.08f);
        [Tooltip("Middle layer of every flame: ember orange.")] public Color flameMid = new Color(1f, 0.47f, 0.12f);
        [Tooltip("Inner core of every flame: gold. Alpha blended, so it never adds up to white.")] public Color flameCore = new Color(1f, 0.8f, 0.4f);
        [Range(0, 1)] public float outerAlpha = 0.9f;
        [Range(0, 1)] public float midAlpha = 0.95f;
        [Range(0, 1)] public float coreAlpha = 0.9f;
        [Tooltip("Middle layer size as a share of the outer (width, height).")] public Vector2 midScale = new Vector2(0.7f, 0.72f);
        [Tooltip("Core size as a share of the outer (width, height).")] public Vector2 coreScale = new Vector2(0.38f, 0.42f);
        [Tooltip("Where a flame's base sits in its sprite, from the bottom (0 to 1).")] [Range(0, 0.5f)] public float flamePivot = 0.08f;
        [Tooltip("Peak alpha of loose flames (wisps off the ember and off the lasting flames).")] [Range(0, 1)] public float wispAlpha = 0.85f;

        [Header("Sparks (all of Pyra's sparks)")]
        [Tooltip("Spark colour as it leaves.")] public Color sparkHot = new Color(1f, 0.88f, 0.6f);
        [Tooltip("Spark colour as it dies.")] public Color sparkCold = new Color(0.72f, 0.2f, 0.1f);
        [Tooltip("Brightness of sparks and motes (alpha blended; a little over 1 blooms gold).")] public float sparkBright = 1.3f;
        [Tooltip("Pull down, canvas pixels per second squared.")] public float sparkGravity = 1400;
        public float sparkLenMin = 40;
        public float sparkLenMax = 90;
        public float sparkWidthMin = 8;
        public float sparkWidthMax = 12;
        public float sparkLifeMin = 0.35f;
        public float sparkLifeMax = 0.6f;
        [Tooltip("Ember mote size range (min, max), canvas pixels.")] public Vector2 moteSize = new Vector2(10, 18);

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

        [Header("Release: the gauntlet strike over her card")]
        [Tooltip("Strike point above the card top.")] public Vector2 fromOffset = new Vector2(0, 70);
        [Tooltip("Ember glow behind the strike, canvas pixels across.")] public float strikeGlowSize = 340;
        [Range(0, 1)] public float strikeGlowAlpha = 0.55f;
        [Tooltip("Seconds the strike glow lasts.")] public float strikeLife = 0.45f;
        [Tooltip("Gold flash star, canvas pixels.")] public float strikeStarSize = 170;
        public float strikeStarLife = 0.2f;
        [Tooltip("Flame licks along the swipe arc.")] public int swipeFlames = 9;
        [Tooltip("Swipe arc start and end angles in degrees (0 = right, 90 = up), for cards on the left; mirrored on the right.")] public float swipeFrom = 200;
        public float swipeTo = -20;
        [Tooltip("Arc centre from the strike point.")] public Vector2 swipeCentre = new Vector2(0, -30);
        public float swipeRadius = 120;
        [Tooltip("Seconds the swipe takes to run along the arc.")] public float swipeTime = 0.1f;
        [Tooltip("Seconds each lick lives.")] public float swipeLife = 0.4f;
        [Tooltip("Size of each lick at the middle of the arc.")] public Vector2 swipeFlame = new Vector2(80, 150);
        [Tooltip("Degrees the spark spray leans off the line to the boss (positive turns it left).")] public float sprayLean = 0;
        public float sprayArc = 50;
        public int sprayCount = 26;
        public float spraySpeedMin = 900;
        public float spraySpeedMax = 1700;

        [Header("Release: the thrown ember")]
        [Tooltip("Where the ember lands, relative to the boss centre: the lower body.")] public Vector2 landOffset = new Vector2(-20, -150);
        [Tooltip("Canvas pixels the flight bows up off the straight line.")] public float emberArc = 100;
        [Tooltip("The ember flame, width and height, canvas pixels.")] public Vector2 emberHead = new Vector2(130, 200);
        public float emberGlowSize = 300;
        [Range(0, 1)] public float emberGlowAlpha = 0.45f;
        [Tooltip("Wisps and sparks shed per second of flight.")] public float emberShedRate = 70;
        public Vector2 emberWisp = new Vector2(70, 110);

        [Header("Impact: the ember catches")]
        public Vector2 catchGlowOffset = new Vector2(0, 60);
        public Vector2 catchGlowSize = new Vector2(520, 420);
        [Range(0, 1)] public float catchGlowAlpha = 0.55f;
        [Tooltip("Seconds the catch lasts (effect clock).")] public float catchLife = 0.6f;
        [Tooltip("Flame tongues in the fan up the body.")] public int catchTongues = 9;
        [Tooltip("Degrees each side of straight up the fan spreads.")] public float catchSpread = 70;
        [Tooltip("Tongue length at the sides and in the middle.")] public Vector2 catchLen = new Vector2(150, 280);
        [Tooltip("Tongue width range.")] public Vector2 catchWidth = new Vector2(80, 115);
        [Tooltip("Canvas pixels from the catch point to each tongue root.")] public float catchRoot = 20;
        [Tooltip("Seconds a tongue takes to leap to full size.")] public float catchIn = 0.07f;
        [Tooltip("Seconds a tongue holds before it settles.")] public float catchHold = 0.28f;
        public float catchSparkArc = 160;
        public int catchSparkCount = 28;
        [Tooltip("Spark speed range (min, max).")] public Vector2 catchSparkSpeed = new Vector2(500, 1100);
        public int catchMotes = 14;
        public float catchMoteSpread = 160;
        [Tooltip("No flame tip goes right of this canvas x (the small burn numbers stack at 870).")] public float flameMaxX = 780;
        [Tooltip("No catch flame tip goes above this canvas y (the boss name and HP bar are above 2280).")] public float flameMaxY = 2100;
        [Tooltip("Dark disc under the cast's big number.")] public Color backing = new Color(0.23f, 0.07f, 0.02f);
        public Vector2 backingSize = new Vector2(300, 150);
        public Vector2 backingOffset = Vector2.zero;
        [Range(0, 1)] public float backingAlpha = 0.6f;
        public float backingLife = 0.9f;
        public float backingFade = 0.3f;
        public int smokeCount = 6;
        public float smokeRadius = 120;
        public float smokeGravity = -240;
        public Vector2 smokeOffset = new Vector2(0, 80);

        [Header("Impact: painted fx plate (only if the hero has one)")]
        [Tooltip("Feather starts at this share of the radius.")] [Range(0, 1)] public float plateFeather = 0.6f;
        public float plateHeight = 520;
        public float plateMaxWidth = 760;
        [Range(0, 1)] public float plateAlpha = 0.7f;
        public float plateLife = 0.55f;

        [Header("Lasting flames: one big tongue per move left")]
        [Tooltip("Base of each big tongue from the boss centre. The last ones go out first.")]
        public Vector2[] tongueBases = { new Vector2(-55, -235), new Vector2(70, -230), new Vector2(-175, -185), new Vector2(175, -180) };
        [Tooltip("Width and height of each big tongue.")]
        public Vector2[] tongueSize = { new Vector2(120, 230), new Vector2(115, 215), new Vector2(100, 190), new Vector2(100, 180) };
        [Tooltip("Lean of each big tongue in degrees (positive tips it left).")] public float[] tongueLeans = { -3, 4, -12, 12 };
        [Tooltip("Small licks between the big tongues, from the boss centre. They burn until the end.")]
        public Vector2[] lickBases = { new Vector2(-115, -215), new Vector2(5, -248), new Vector2(125, -210), new Vector2(-235, -130) };
        public Vector2 lickSize = new Vector2(70, 120);
        public float[] lickLeans = { -8, 2, 8, -18 };
        [Tooltip("Soft ember light behind the flames (additive at brightness 1).")] public Vector2 heatSize = new Vector2(560, 360);
        public Vector2 heatOffset = new Vector2(0, -150);
        [Range(0, 1)] public float heatAlpha = 0.35f;
        [Tooltip("Seconds the flames take to rise.")] public float blazeIn = 0.25f;
        [Tooltip("Flame height with one move left, as a share of full.")] [Range(0, 1)] public float weakAt1 = 0.7f;
        [Tooltip("Loose wisps and motes per second off the flames.")] public float wispRate = 9;
        public Vector2 wispSize = new Vector2(60, 95);
        [Tooltip("Alpha of the flames while another hero's cut-in band is up.")] [Range(0, 1)] public float dimUnderCine = 0.2f;

        [Header("Lasting flames: the burn tick")]
        [Tooltip("Seconds the flare takes to rise.")] public float flareIn = 0.07f;
        [Tooltip("Seconds the flare holds at full.")] public float flareHold = 0.2f;
        [Tooltip("Seconds the flare takes to settle.")] public float flareOut = 0.45f;
        [Tooltip("Extra height of every flame at the flare (0.55 = 55% taller).")] public float flareGrow = 0.55f;
        [Tooltip("Seconds a spent tongue takes to go out.")] public float gutterLife = 0.5f;
        [Tooltip("Canvas pixels per second the spent flame lifts off.")] public float spentRise = 220;
        public int tickSmoke = 4;
        public Vector2 tickBloomSize = new Vector2(460, 360);
        [Range(0, 1)] public float tickBloomAlpha = 0.5f;
        public int tickSparks = 18;
        public float tickSparkArc = 120;
        public Vector2 tickSparkSpeed = new Vector2(400, 900);
        [Tooltip("Lab preview: seconds before the first made-up tick.")] public float previewFirstTick = 1.4f;
        [Tooltip("Lab preview: seconds between made-up ticks.")] public float previewTickEvery = 0.8f;
    }
}
