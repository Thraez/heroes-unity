using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Rally.cs (Moss Tender's rally), part 10 signature payoff: the watering can,
    /// the lime drops, the sprouts and the bar fill. Times marked "timeline" are cutscene timeline seconds (0.9 is the hit),
    /// the rest are real seconds after the hit. Positions are canvas px (1080 x 2400, y up). Shake and hit-stop tiers stay
    /// in code.</summary>
    public sealed class RallyTuning : TuningAsset
    {
        [Header("Colours")]
        [Tooltip("Lime of the drops and the bar fill. Brightness near 1 so it never clips to white.")] public Color lime = new Color(0.72f, 0.93f, 0.29f);
        [Tooltip("Deeper green for the boss splash glow.")] public Color limeDeep = new Color(0.42f, 0.76f, 0.2f);
        [Tooltip("Rim round each drop.")] public Color dropRim = new Color(0.435f, 0.627f, 0.165f);
        [Tooltip("Highlight inside each drop.")] public Color dropShine = new Color(0.94f, 1f, 0.8f);
        [Tooltip("Body of the watering can: moss green.")] public Color canBody = new Color(0.306f, 0.541f, 0.227f);
        [Tooltip("Shadow side of the can (right of the barrel, its base, under the spout).")] public Color canShade = new Color(0.184f, 0.353f, 0.133f);
        [Tooltip("Brass bands, collar and rose of the can.")] public Color canTrim = new Color(0.91f, 0.761f, 0.353f);
        [Tooltip("Dark edge round the can.")] public Color canEdge = new Color(0.1f, 0.2f, 0.07f);
        [Tooltip("Light stripe on the can body.")] public Color canShine = new Color(0.8f, 0.93f, 0.62f);
        public Color stem = new Color(0.3f, 0.6f, 0.16f);
        public Color leaf = new Color(0.55f, 0.86f, 0.24f);
        public Color gold = new Color(1f, 0.82f, 0.38f);
        [Tooltip("Pale glint that runs along the gained part of each charge bar.")] public Color barGlint = new Color(0.937f, 1f, 0.753f);
        [Tooltip("Dark green of the vignette and the impact frame.")] public Color shade = new Color(0.09f, 0.23f, 0.12f);

        [Header("Watering can")]
        [Tooltip("Drawn size in canvas px (the sprite is 4:3).")] public Vector2 canSize = new Vector2(300, 225);
        [Tooltip("Where the can hovers, from the caster's card top (canvas px, y up).")] public Vector2 canHover = new Vector2(0, 140);
        [Tooltip("Canvas x range the can's centre is kept in, so it stays on screen over the edge cards.")] public Vector2 canClampX = new Vector2(190, 890);
        [Tooltip("The can rises from this far under its hover spot.")] public float canRise = 80;
        [Tooltip("Timeline: the can pops up (start, end).")] public Vector2 canIn = new Vector2(0.5f, 0.6f);
        [Tooltip("Timeline: the can tips to pour (start, end).")] public Vector2 canTip = new Vector2(0.56f, 0.62f);
        [Tooltip("Degrees the can tips while it pours.")] public float canTilt = 35;
        [Tooltip("Degrees of the little shake while pouring.")] public float canWobble = 3;
        [Tooltip("Timeline: the can rights itself, then fades (start, end of each). The fade ends within 0.25 s of the last drop.")] public Vector4 canOut = new Vector4(0.88f, 0.96f, 0.92f, 1.08f);
        [Tooltip("Alpha of the light stripe.")] public float canShineAlpha = 0.45f;
        [Tooltip("Size of the painted -fx plate behind the can, when the hero has one (a share of the can width).")] public float plateScale = 1.9f;
        public float plateAlpha = 0.5f;
        [Tooltip("Where the plate's round feather starts, a share of its radius.")] public float plateFeather = 0.45f;

        [Header("Pour")]
        [Tooltip("Drops that follow the head of the water to each other hero, all on one arc.")] public int dropsPerCard = 8;
        [Tooltip("Length of the painted stream that leads each arc, canvas px.")] public float streamWidth = 190;
        [Tooltip("How far above the spout (or the figures' tops, if higher) an arc rises: to the next hero, and more for each hero further on.")] public Vector2 arcRise = new Vector2(60, 50);
        [Tooltip("Timeline: the first drop leaves the rose.")] public float pourStart = 0.62f;
        [Tooltip("Timeline seconds between drops to one hero; small enough that they touch.")] public float dropGap = 0.01f;
        [Tooltip("Timeline seconds each card further from the caster starts later.")] public float cardLag = 0.015f;
        [Tooltip("Timeline seconds each drop flies from the rose to its card.")] public float dropTravel = 0.19f;
        [Tooltip("Drop size range, canvas px: the last drop of an arc, and the first.")] public Vector2 dropSize = new Vector2(14, 30);
        [Tooltip("Canvas px of the rim showing round each drop.")] public float dropRimWidth = 2;
        [Tooltip("Top of each drop's arc, canvas px above the card tops.")] public float apexAbove = 250;
        [Tooltip("Where drops land, from the middle of the hero's charge segment row on its strip (read from the strip layout).")] public Vector2 landOffset = new Vector2(0, 0);
        public float dropAlpha = 0.95f;
        public float dropShineAlpha = 0.85f;
        [Tooltip("Fine spray from the rose: drops per second, sizes, speeds.")] public float mistRate = 50;
        public Vector2 mistSize = new Vector2(6, 11);
        public Vector2 mistSpeed = new Vector2(90, 220);
        [Tooltip("Droplets thrown up in a crown where each drop lands: count, size, speed, degrees between them, life.")] public int splashDrops = 7;
        public Vector2 splashSize = new Vector2(14, 22);
        public Vector2 splashSpeed = new Vector2(200, 340);
        public float splashSpread = 36;
        public float splashLife = 0.3f;
        [Tooltip("Lime glow at each landing (alpha blended): size, alpha at its peak, life in seconds.")] public float landGlowSize = 160;
        public float landGlowAlpha = 0.5f;
        public float landGlowLife = 0.25f;

        [Header("Water arc")]
        [Tooltip("The ribbon of water along each drop's parabola: samples, width at the rose and at the card, alpha.")] public int ribbonSamples = 24;
        public Vector2 ribbonWidth = new Vector2(34, 22);
        public float ribbonAlpha = 0.85f;
        [Tooltip("Timeline seconds the ribbon's tail leaves after its head.")] public float ribbonLag = 0.12f;
        [Tooltip("Samples at the head end that fade to clear.")] public int ribbonFadeSamples = 3;
        [Tooltip("The pale strip inside the ribbon: width and alpha.")] public float ribbonCoreWidth = 10;
        public float ribbonCoreAlpha = 0.6f;

        [Header("Boss splash")]
        [Tooltip("Splash crown at the boss: drop count, sizes, speeds, life, gravity.")] public int crownDrops = 18;
        public Vector2 crownSize = new Vector2(34, 64);
        public Vector2 crownSpeed = new Vector2(380, 760);
        public float crownLife = 0.6f;
        public float crownGravity = 1600;
        [Tooltip("Soft lime light under the splash (alpha blended).")] public float splashGlowSize = 460;
        public float splashGlowAlpha = 0.45f;
        public float splashGlowLife = 0.35f;
        public int bossLeaves = 10;

        [Header("Sprout")]
        [Tooltip("Seconds between cards, by distance from the caster.")] public float sproutStep = 0.04f;
        [Tooltip("Base of the sprout from the card centre: standing on the right end of the charge bar, clear of the bar text and the hp number.")] public Vector2 sproutAt = new Vector2(88, 75);
        public Vector2 stemSize = new Vector2(14, 52);
        public Vector2 leafSize = new Vector2(40, 22);
        [Tooltip("Degrees each leaf rises from level.")] public float leafAngle = 26;
        [Tooltip("Seconds: the sprout pops to its peak scale, then settles to 1.")] public Vector2 sproutPop = new Vector2(0.15f, 0.25f);
        public float sproutPeak = 1.2f;
        [Tooltip("Seconds: the sprout fades out (start, end).")] public Vector2 sproutFade = new Vector2(0.9f, 1.2f);
        [Tooltip("Small lime glint as the leaves open (additive, brightness near 1).")] public float glintSize = 50;
        public float glintAlpha = 0.6f;
        public int leafBurst = 4;
        public Vector2 leafBurstSpeed = new Vector2(80, 200);
        public float cardGlow = 0.5f;

        [Header("Charge bar fill")]
        [Tooltip("Seconds the lime and its glint run from the old fill to the new one.")] public float fillRun = 0.5f;
        [Tooltip("Seconds the lime stays after it arrives, then fades into the hero colour.")] public float fillHold = 0.35f;
        public float fillFade = 0.3f;
        [Tooltip("Lime glow riding the running fill edge, canvas px, alpha blended; it fades this many seconds after the run.")] public Vector2 fillGlowSize = new Vector2(220, 90);
        public float fillGlowAlpha = 0.55f;
        public float fillGlowFade = 0.2f;

        [Header("Gain number")]
        [Tooltip("The +N over each portrait: size, colour, outline.")] public float gainSize = 68;
        public Color gainColour = new Color(0.722f, 0.941f, 0.29f);
        public Color gainOutline = new Color(0.118f, 0.227f, 0.063f);
        [Tooltip("Alpha of the lime segment, drawn under the bar text.")] public float fillAlpha = 0.85f;
        [Tooltip("The glint at the running edge, canvas px, alpha blended.")] public Vector2 barGlintSize = new Vector2(70, 44);
        public float barGlintAlpha = 0.95f;
        [Tooltip("Gold frame round a card this filled to ready.")] public float readyFrameLife = 0.45f;
        public float readyFrameIntensity = 1.2f;
    }
}
