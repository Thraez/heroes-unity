using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Nuke.cs (Vessa Coalheart, Kiln Burst). Defaults up to the Smoke group are the values the code used before part 8; the Part 9 groups are the H1 payoff.
    /// Beat windows, shake and hit-stop strengths stay in code.</summary>
    public sealed class NukeTuning : TuningAsset
    {
        [Header("Colours")]
        public Color heat = new Color(1f, 0.353f, 0.102f);
        public Color whiteHot = new Color(1f, 0.93f, 0.8f);
        public Color oxblood = new Color(0.353f, 0.102f, 0.078f);
        public Color chipColour = new Color(0.25f, 0.1f, 0.06f);
        public Color smokeColour = new Color(0.16f, 0.1f, 0.09f, 0.75f);

        [Header("Kiln core")]
        [Tooltip("Lantern on her shoulder in the character image's local pixels (1000 x 1500 rect, centre origin).")] public Vector2 lantern = new Vector2(-250, 400);
        public float coreIntensity = 3.5f;
        [Tooltip("Core size at the start, canvas pixels.")] public float coreSizeMin = 60;
        [Tooltip("Extra core size gained at full grow, canvas pixels.")] public float coreSizeGain = 420;
        [Tooltip("Share of the size that throbs.")] public float throbDepth = 0.12f;
        [Tooltip("Throb speed in radians per second.")] public float throbSpeed = 38f;
        public float coreAlphaRamp = 1.5f;
        [Tooltip("Vignette colour multiplier during the wind-up.")] public float vignetteMul = 0.6f;

        [Header("Heat motes")]
        public int moteCount = 24;
        public float moteInward = 320;
        public float moteOrbit = 260;
        public float moteLifeMin = 0.4f;
        public float moteLifeMax = 0.5f;
        public float moteSizeMin = 10;
        public float moteSizeMax = 20;

        [Header("Release")]
        [Tooltip("Canvas pixels above the casting card top.")] public Vector2 muzzleOffset = new Vector2(0, 20);
        public float muzzleGlowSize = 420;
        public float muzzleGlowLife = 0.22f;
        public float muzzleGlowIntensity = 4f;
        public float muzzleRingFrom = 30;
        public float muzzleRingTo = 200;
        public float muzzleRingLife = 0.25f;
        public float muzzleRingWidth = 3f;
        public int sprayCount = 16;
        public float sprayAngle = 90;
        public float sprayArc = 70;
        public float sprayGravity = 600;
        [Tooltip("Seconds the bolt flies.")] public float boltLife = 0.27f;
        public float boltWidth = 150;
        public float boltTrail = 60;
        public float boltIntensity = 4.5f;
        public int boltHead = 14;

        [Header("Impact glows")]
        public float whiteGlowSize = 900;
        public float whiteGlowLife = 0.35f;
        public float whiteGlowIntensity = 4f;
        public float heatGlowSize = 1300;
        public float heatGlowLife = 0.5f;
        public float heatGlowIntensity = 2.2f;
        public float punch = 1.4f;

        [Header("Impact rings")]
        [Tooltip("Canvas pixels the ground ring sits below the boss.")] public Vector2 groundOffset = new Vector2(0, -170);
        public float groundFrom = 60;
        public float groundTo = 700;
        public float groundLife = 0.45f;
        public float groundWidth = 3f;
        public float groundFlat = 0.3f;
        public float whiteRingFrom = 50;
        public float whiteRingTo = 520;
        public float whiteRingLife = 0.35f;
        public float whiteRingWidth = 3.5f;
        public float heatRingFrom = 40;
        public float heatRingTo = 440;
        public float heatRingLife = 0.35f;
        public float heatRingWidth = 3f;

        [Header("Impact particles")]
        public int sparkCount = 36;
        public float sparkSpeedMax = 1700;
        public int emberCount = 40;
        public float emberRadius = 160;
        public float emberSpeedMax = 320;
        public int chipCount = 14;

        [Header("Smoke")]
        public int smokeCount = 12;
        public float smokeRadius = 140;
        public float smokeGravity = -260;
        public Vector2 smokeOffset = new Vector2(0, 40);
        public int smokeEmberCount = 20;
        public float flashAlpha = 0.35f;

        [Header("Part 9: bolt heat underlay and ember trail")]
        [Tooltip("Size of the wide heat-coloured bolt flown under the white-hot one, canvas pixels.")] public float boltUnderSize = 300;
        public float boltUnderIntensity = 2.5f;
        [Tooltip("Glow copies in the heat bolt's trail.")] public int boltUnderTrail = 12;
        [Tooltip("Most length of the heat sleeve stretched behind the bolt head, canvas pixels.")] public float sleeveLength = 460;
        [Tooltip("Width of the heat sleeve at the head, canvas pixels.")] public float sleeveWidth = 190;
        public float sleeveIntensity = 3f;
        [Tooltip("Embers dropped from the bolt every frame it flies.")] public int trailEmbersPerFrame = 3;
        public float trailEmberSizeMin = 14;
        public float trailEmberSizeMax = 30;
        [Tooltip("Seconds a trail ember lives.")] public float trailEmberLifeMin = 0.45f;
        public float trailEmberLifeMax = 0.8f;
        [Tooltip("Canvas pixels a trail ember starts off the bolt's line.")] public float trailEmberJitter = 34;
        [Tooltip("Random speed a trail ember drifts off with, canvas pixels per second.")] public float trailEmberDrift = 140;
        [Tooltip("Gravity on trail embers, canvas pixels per second squared.")] public float trailEmberFall = 520;
        public float trailEmberIntensity = 3f;
        [Tooltip("Colour embers cool to before they go out.")] public Color coolColour = new Color(0.55f, 0.08f, 0.03f);

        [Header("Part 9: painted fx plate slammed over the boss")]
        [Tooltip("Height of the plate at rest, canvas pixels; the width follows the painting.")] public float plateHeight = 1250;
        [Tooltip("Canvas pixels from the boss centre to the plate centre.")] public Vector2 plateOffset = new Vector2(0, 40);
        [Tooltip("Scale the plate starts at on the hit (held there through the hit-stop).")] public float plateFrom = 1.2f;
        [Tooltip("Seconds the plate takes to slam down to size.")] public float plateIn = 0.08f;
        [Tooltip("Extra scale the plate swells by while it fades.")] public float plateGrow = 0.1f;
        [Tooltip("Seconds the plate stays fully on before fading.")] public float plateHold = 0.16f;
        [Tooltip("Seconds the plate is on screen in all.")] public float plateLife = 0.5f;
        public float plateIntensity = 1.6f;
        [Tooltip("Angle of the blast in the painting, degrees from the right edge going anticlockwise; the plate turns so it lines up with the bolt.")] public float plateArtAngle = 56.3f;

        [Header("Part 9: fireball and flame tongues")]
        [Tooltip("White-hot core disc, canvas pixels.")] public float fireCoreSize = 360;
        public float fireCoreLife = 0.28f;
        public float fireCoreIntensity = 4.5f;
        [Tooltip("Orange fire body disc behind the core, canvas pixels.")] public float fireBodySize = 560;
        public float fireBodyLife = 0.42f;
        public float fireBodyIntensity = 2.6f;
        [Tooltip("Flame tongues in all.")] public int tongueCount = 10;
        [Tooltip("How many of them fan out along the bolt's line; the rest are short and point back.")] public int tongueCone = 6;
        [Tooltip("Half the fan's spread, degrees.")] public float tongueConeSpread = 55;
        public float tongueLenMin = 380;
        public float tongueLenMax = 720;
        [Tooltip("Length of the short back tongues, canvas pixels.")] public float tongueBackLenMin = 200;
        public float tongueBackLenMax = 380;
        public float tongueWidthMin = 110;
        public float tongueWidthMax = 170;
        [Tooltip("Seconds a tongue takes to shoot out.")] public float tongueIn = 0.07f;
        [Tooltip("Seconds a tongue is on screen.")] public float tongueLife = 0.42f;
        public float tongueIntensity = 3.2f;

        [Header("Part 9: coal shockwave")]
        public Color shockColour = new Color(1f, 0.42f, 0.1f);
        [Tooltip("Start radius, canvas pixels.")] public float shockFrom = 90;
        [Tooltip("End radius, canvas pixels.")] public float shockTo = 640;
        [Tooltip("Height over width of the wave (1 round).")] public float shockAspect = 0.9f;
        public float shockLife = 0.5f;
        public float shockIntensity = 3f;

        [Header("Part 9: burning shards")]
        public int shardCount = 14;
        public float shardSizeMin = 34;
        public float shardSizeMax = 70;
        [Tooltip("Launch speed, canvas pixels per second.")] public float shardSpeedMin = 600;
        public float shardSpeedMax = 1250;
        [Tooltip("Launch directions, degrees (0 right, 90 up).")] public float shardAngleMin = 30;
        public float shardAngleMax = 150;
        [Tooltip("Canvas pixels per second squared.")] public float shardGravity = 2300;
        [Tooltip("Most spin, degrees per second.")] public float shardSpin = 720;
        public float shardLifeMin = 0.75f;
        public float shardLifeMax = 1.05f;
        [Tooltip("Canvas pixels from the boss centre a shard can start.")] public float shardSpawn = 60;
        [Tooltip("Body brightness (alpha blend), so a cooled shard reads dark.")] public float shardIntensity = 1.25f;
        [Tooltip("Colour a shard cools to.")] public Color coalColour = new Color(0.2f, 0.06f, 0.04f);
        [Tooltip("Glow round a hot shard, as a multiple of its size.")] public float shardHaloSize = 2.4f;
        public float shardHaloIntensity = 2.5f;

        [Header("Part 9: falling embers")]
        public int fallCount = 28;
        [Tooltip("Canvas pixels round the boss centre they start in.")] public float fallRadius = 200;
        [Tooltip("Upward kick, canvas pixels per second.")] public float fallUpMin = 100;
        public float fallUpMax = 450;
        [Tooltip("Sideways kick each way, canvas pixels per second.")] public float fallSide = 300;
        [Tooltip("Canvas pixels per second squared.")] public float fallGravity = 500;
        public float fallLifeMin = 1.0f;
        public float fallLifeMax = 1.5f;
        public float fallSizeMin = 10;
        public float fallSizeMax = 22;
        public float fallIntensity = 3f;

        [Header("Part 9: boss lit orange")]
        public Color litColour = new Color(1f, 0.45f, 0.12f);
        [Tooltip("Strength of the orange on the boss right after the hit.")] [Range(0, 1)] public float litAlpha = 0.85f;
        [Tooltip("Seconds the orange takes to fade off the boss.")] public float litLife = 0.6f;
        public float litIntensity = 2f;
    }
}
