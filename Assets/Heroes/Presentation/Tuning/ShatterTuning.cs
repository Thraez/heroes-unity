using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Shatter.cs, ShatterSig.cs and Banish.cs (Wren's Eclipse: the shadow that
    /// crosses the board, the dark shell on every gem of the doomed colour, the cracks at the hit and the break when
    /// the rules take the gems, and for banish the gold thread that runs through them). The beat windows stay in code.</summary>
    public sealed class ShatterTuning : TuningAsset
    {
        [Header("Shadow across the board")]
        [Tooltip("Timeline window of the sweep (0.9 is the hit).")] public Vector2 sweepTime = new Vector2(0.62f, 0.88f);
        [Tooltip("Width and height of the shadow, canvas pixels. As tall as the board.")] public Vector2 sweepSize = new Vector2(520, 1040);
        [Tooltip("Canvas pixels from the middle of the board (read from the board cells) to the centre of the shadow.")] public float sweepY = 0;
        [Tooltip("Canvas pixels past each board edge where the sweep starts and ends.")] public float sweepOver = 300;
        public Color sweepColour = new Color(0.07f, 0.03f, 0.13f);
        [Range(0, 1)] public float sweepAlpha = 0.6f;
        [Tooltip("A thin dusk edge on the leading side of the shadow.")] public Color edgeColour = new Color(0.71f, 0.48f, 1f);
        [Range(0, 1)] public float edgeAlpha = 0.5f;
        public float edgeWidth = 26;

        [Header("Dark shell on each doomed gem")]
        [Tooltip("Canvas pixels across (the board gem is 176).")] public float shellSize = 184;
        public Color shellColour = new Color(0.09f, 0.04f, 0.16f);
        [Range(0, 1)] public float shellAlpha = 0.82f;
        [Tooltip("Seconds for a shell to close over its gem once the shadow reaches it.")] public float shellIn = 0.08f;
        [Tooltip("Dusk rim round each shell (additive, kept dim).")] public Color rimColour = new Color(0.55f, 0.3f, 0.95f);
        [Range(0, 1)] public float rimAlpha = 0.55f;
        public float rimSize = 214;
        [Tooltip("Real seconds a shell may wait for the rules to take its gem before it lets go by itself.")] public float shellMaxLife = 6f;

        [Header("Cracks (at the hit)")]
        public int cracks = 3;
        [Tooltip("Length and thickness of one crack, canvas pixels.")] public Vector2 crackSize = new Vector2(150, 12);
        public Color crackColour = new Color(0.9f, 0.8f, 1f);
        [Range(0, 1)] public float crackAlpha = 0.85f;
        [Tooltip("Seconds for the cracks to run across a shell.")] public float crackIn = 0.06f;

        [Header("Banish: the gold thread")]
        public Color threadGold = new Color(1f, 0.79f, 0.36f);
        [Tooltip("Width of the drawn thread with its glow, canvas pixels; the bright line is about a fifth of it.")] public float threadWidth = 46;
        [Tooltip("The same for the painted dusk-thread (the height of its picture).")] public float threadArtWidth = 60;
        public float threadBright = 1.5f;
        [Tooltip("How far it hangs between her hands before it is pulled straight, canvas pixels.")] public float threadSag = 120;
        [Tooltip("How far it hums once it is straight, canvas pixels.")] public float threadHum = 3;
        [Tooltip("Story time its end leaves her hand for the board (it reaches each gem with the shadow).")] public float threadThrow = 0.53f;
        [Tooltip("The same when no gem of her colour is there: it parts in her hands and the piece goes for the boss.")] public float threadNoGems = 0.57f;
        [Tooltip("How far the end swings out on its way to the first gem, canvas pixels.")] public float threadSwing = 160;
        [Tooltip("Story time its end reaches the boss.")] public float threadBoss = 0.86f;
        [Tooltip("Most a stretch between two gems hangs while it is slack, canvas pixels.")] public float threadSlack = 34;
        [Tooltip("Gold glints a second off the moving end.")] public float threadGlints = 40;
        [Tooltip("Story times it is pulled tight. From the end of it until the hit nothing moves.")] public Vector2 tightTime = new Vector2(0.825f, 0.865f);
        [Tooltip("How much the shells shrink as it tightens.")] public float tightShrink = 0.06f;
        [Tooltip("Knot on each gem, canvas pixels.")] public float knotSize = 64;
        [Tooltip("Seconds the two ends take to whip back after the snap.")] public float snapTime = 0.22f;
        [Tooltip("How far the free ends throw sideways, canvas pixels.")] public float snapWhip = 70;
        public int snapGlints = 12;
        [Tooltip("The painted dusk-snap where it parts: length along the thread in canvas pixels, seconds on screen, seconds at full strength.")] public Vector3 snapArt = new Vector3(400, 0.42f, 0.18f);
        public float snapBright = 1.6f;

        [Header("Banish: on the boss")]
        [Tooltip("The contact arc: long side in canvas pixels, seconds on screen, seconds at full strength, brightness.")] public Vector4 contact = new Vector4(560, 0.45f, 0.2f, 1.8f);
        [Tooltip("Canvas pixels it stands back from the middle of the boss, toward where the thread came from, clear of the number.")] public float contactBack = 120;
        [Tooltip("Width of the dusk slash, canvas pixels (only without the painted contact arc).")] public float slashSize = 460;
        public float slashBright = 1.2f;
        public float slashLife = 0.3f;
        [Tooltip("Dusk shards off the boss.")] public int hitShards = 10;
        [Tooltip("Canvas pixels the boss is pushed.")] public float bossPush = 22;

        [Header("Banish: the loose end ties the ban")]
        [Tooltip("The knot's place, from the middle of the boss plate's status row (left of the ban text).")] public Vector2 tagKnot = new Vector2(-235, 0);
        [Tooltip("Real seconds after the hit it leaves, takes to fly, and the knot stays.")] public float tagDelay = 0.08f;
        public float tagFly = 0.3f;
        public float tagHold = 1.1f;
        [Tooltip("Moths that follow it (full effects only).")] public int tagMoths = 3;

        [Header("Wren in the band")]
        [Tooltip("Violet dust motes a second.")] public float bandDust = 10;
        [Tooltip("Gold glints among them.")] public int bandGlints = 4;
        [Tooltip("Motes that swirl into the shuttle.")] public int bandMotes = 16;

        [Header("Boss hit (shatter)")]
        public int bossShards = 12;
        public float bossGlowSize = 360;
        [Range(0, 1)] public float bossGlowAlpha = 0.35f;

        [Header("Break (when the gems go)")]
        [Tooltip("Dark shell pieces thrown by each gem.")] public int breakShards = 3;
        [Tooltip("Most pieces in all (one for each gem is always there).")] public int breakMost = 30;
        [Tooltip("Most smoke puffs in all.")] public int breakSmoke = 8;
        public float shardSpeedMin = 300;
        public float shardSpeedMax = 800;
        public float shardSizeMin = 22;
        public float shardSizeMax = 44;
        public float shardGravity = 2000;
        [Tooltip("Gem-colour sparks of each pop (1 is the plain blast pop, 0 none).")] public float breakSparks = 0f;
        public int shake = 3;
        public int hitStop = 1;
        [Tooltip("Preview only (no rules behind it): seconds after the hit before the gems break.")] public float previewBreak = 0.45f;

        [Header("The rendered break (flip-dusk-shatter)")]
        [Tooltip("Canvas pixels across. At 352 the gem in it is as large as the one on the board.")] public float shatterSize = 352;
        [Tooltip("Seconds from the crack to the last splinter.")] public float shatterLife = 0.6f;

        [Header("Banish: the moon over the board")]
        [Tooltip("Canvas pixels across the painted dusk-moon.")] public float moonSize = 900;
        [Range(0, 1)] public float moonAlpha = 0.74f;
        [Tooltip("The rest of the board goes this dark with it.")] public Color moonNight = new Color(0.03f, 0.015f, 0.07f, 0.45f);
        [Tooltip("Where it comes from, canvas pixels from the middle of the board.")] public Vector2 moonFrom = new Vector2(-1050, -160);
        [Tooltip("Strength of the light round it (flip-corona), at the hit and while it waits for the gems to break.")] public Vector2 moonLight = new Vector2(1f, 0.45f);
        public float coronaBright = 1f;
        [Tooltip("Real seconds it takes to shrink into the sign on the boss plate once the gems break, and it stays there.")] public Vector2 moonGo = new Vector2(0.5f, 1.2f);
        [Tooltip("Size of the sign, canvas pixels.")] public float moonSign = 74;
        [Tooltip("Its place, from the middle of the boss plate's status row (left of the ban text).")] public Vector2 moonSignAt = new Vector2(-120, 0);

        [Header("Moving sheet (flip-shadow-wisp)")]
        [Tooltip("Wisps that ride the front of the shadow over the board.")] public int edgeWisps = 4;
        [Tooltip("Size of one, strength.")] public Vector2 edgeWisp = new Vector2(400, 0.5f);
        [Tooltip("Size of the wisp that rises out of the cut on the boss.")] public float cutWisp = 420;
    }
}
