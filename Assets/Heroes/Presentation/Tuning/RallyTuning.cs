using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Rally.cs (Moss Tender's rally), part 10 signature payoff: the watering can,
    /// the lime drops, the sprouts and the bar fill. Times marked "timeline" are cutscene timeline seconds (0.9 is the hit),
    /// the rest are real seconds after the hit. Shake and hit-stop tiers stay in code.</summary>
    public sealed class RallyTuning : TuningAsset
    {
        [Header("Colours")]
        [Tooltip("Lime of the drops and the bar fill. Brightness near 1 so it never clips to white.")] public Color lime = new Color(0.72f, 0.93f, 0.29f);
        [Tooltip("Deeper green for the boss splash glow and drop trails.")] public Color limeDeep = new Color(0.42f, 0.76f, 0.2f);
        [Tooltip("Highlight inside each drop.")] public Color dropShine = new Color(0.94f, 1f, 0.8f);
        [Tooltip("Body of the watering can: moss green.")] public Color canBody = new Color(0.36f, 0.62f, 0.27f);
        [Tooltip("Brass rim, collar and rose of the can.")] public Color canTrim = new Color(0.88f, 0.7f, 0.32f);
        [Tooltip("Dark edge round the can.")] public Color canEdge = new Color(0.1f, 0.2f, 0.07f);
        [Tooltip("Light stripe on the can body.")] public Color canShine = new Color(0.8f, 0.93f, 0.62f);
        public Color stem = new Color(0.3f, 0.6f, 0.16f);
        public Color leaf = new Color(0.55f, 0.86f, 0.24f);
        public Color soil = new Color(0.36f, 0.25f, 0.13f);
        public Color gold = new Color(1f, 0.82f, 0.38f);
        [Tooltip("Dark green of the vignette and the impact frame.")] public Color shade = new Color(0.09f, 0.23f, 0.12f);

        [Header("Watering can")]
        [Tooltip("Drawn size in canvas px (the sprite is 4:3).")] public Vector2 canSize = new Vector2(300, 225);
        [Tooltip("Where the can hovers, from the caster's card top.")] public Vector2 canHover = new Vector2(0, 300);
        [Tooltip("Canvas x range the can's centre is kept in, so it stays on screen over the edge cards.")] public Vector2 canClampX = new Vector2(190, 890);
        [Tooltip("The can rises from this far under its hover spot.")] public float canRise = 260;
        [Tooltip("Timeline: the can pops up (start, end).")] public Vector2 canIn = new Vector2(0.5f, 0.62f);
        [Tooltip("Timeline: the can tips to pour (start, end).")] public Vector2 canTip = new Vector2(0.58f, 0.66f);
        [Tooltip("Degrees the can tips while it pours.")] public float canTilt = 50;
        [Tooltip("Degrees of the little shake while pouring.")] public float canWobble = 4;
        [Tooltip("Timeline: the can rights itself, then fades (start, end of each).")] public Vector4 canOut = new Vector4(0.9f, 1.0f, 1.0f, 1.15f);
        [Tooltip("Alpha of the light stripe.")] public float canShineAlpha = 0.55f;
        [Tooltip("Size of the painted -fx plate behind the can, when the hero has one (a share of the can width).")] public float plateScale = 1.9f;
        public float plateAlpha = 0.5f;
        [Tooltip("Where the plate's round feather starts, a share of its radius.")] public float plateFeather = 0.45f;

        [Header("Pour")]
        [Tooltip("Lime drops in the stream to each other card.")] public int dropsPerCard = 7;
        [Tooltip("Timeline: the first drop leaves the rose.")] public float pourStart = 0.62f;
        [Tooltip("Timeline seconds between drops of one stream.")] public float dropGap = 0.018f;
        [Tooltip("Timeline seconds each card further from the caster starts later.")] public float cardLag = 0.015f;
        [Tooltip("Timeline seconds a drop takes from the rose to its card.")] public float dropTravel = 0.12f;
        [Tooltip("Drop size, canvas px: the lead drops and the smaller ones between.")] public float dropSize = 54;
        public float dropSizeSmall = 38;
        [Tooltip("Height of each arc over the straight line, plus a share of the sideways distance.")] public float arcBase = 160;
        public float arcPerDist = 0.22f;
        [Tooltip("Where drops land and sprouts stand, from the card centre (the portrait, under the charge bar).")] public Vector2 sproutBase = new Vector2(0, -120);
        public float landJitter = 26;
        public float dropAlpha = 0.95f;
        public float dropShineAlpha = 0.85f;
        [Tooltip("Fine spray from the rose: drops per second, sizes.")] public float mistRate = 70;
        public Vector2 mistSize = new Vector2(8, 15);
        public Vector2 mistSpeed = new Vector2(90, 240);
        [Tooltip("Splash flecks on each landing drop.")] public int landFlecks = 4;

        [Header("Boss water bomb")]
        [Tooltip("Timeline: the big drop leaves the rose; it lands on the hit.")] public float bombAt = 0.66f;
        public float bombSize = 120;
        public float bombArc = 280;
        [Tooltip("Trailing drops behind the bomb and their lag, a share of the path.")] public int bombTrail = 5;
        public float bombTrailLag = 0.06f;
        [Tooltip("Splash crown at the boss: drop count, sizes, speeds, life, gravity.")] public int crownDrops = 14;
        public Vector2 crownSize = new Vector2(34, 64);
        public Vector2 crownSpeed = new Vector2(380, 760);
        public float crownLife = 0.6f;
        public float crownGravity = 1600;
        [Tooltip("Soft lime light under the splash (alpha blended).")] public float splashGlowSize = 380;
        public float splashGlowAlpha = 0.45f;
        public float splashGlowLife = 0.35f;
        public int bossLeaves = 10;

        [Header("Sprout")]
        [Tooltip("Seconds between cards, by distance from the caster.")] public float sproutStep = 0.04f;
        public Vector2 stemSize = new Vector2(28, 118);
        public Vector2 leafSize = new Vector2(84, 44);
        [Tooltip("Degrees each leaf rises from level.")] public float leafAngle = 26;
        public Vector2 moundSize = new Vector2(124, 46);
        [Tooltip("Seconds: the stem grows, the leaves pop (start, end), the sprout holds, then fades.")] public float stemGrow = 0.14f;
        public Vector2 leafPop = new Vector2(0.08f, 0.26f);
        public float sproutHold = 1.1f;
        public float sproutFade = 0.3f;
        [Tooltip("Small lime glint as the leaves open (additive, brightness near 1).")] public float glintSize = 80;
        public float glintAlpha = 0.8f;
        public int leafBurst = 6;
        public Vector2 leafBurstSpeed = new Vector2(120, 300);
        public float cardGlow = 0.5f;

        [Header("Charge bar fill")]
        [Tooltip("Seconds the lime runs from the old fill to the new one.")] public float fillRun = 0.38f;
        [Tooltip("Seconds the lime stays after it arrives, then fades into the hero colour.")] public float fillHold = 0.2f;
        public float fillFade = 0.3f;
        public float fillAlpha = 0.92f;
        [Tooltip("Bright bead at the running edge (additive, brightness near 1).")] public float headSize = 54;
        public float headAlpha = 0.85f;
        [Tooltip("Gold frame round a card this filled to ready.")] public float readyFrameLife = 0.45f;
        public float readyFrameIntensity = 1.2f;
    }
}
