using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Siphon.cs (Pell, Siphon). Part 10 rebuilt the payoff: reed pipe, water jet, splat on
    /// the boss and life ribbons back to every card. Positions are canvas pixels of the 1080 x 2400 design, from the bottom
    /// left. Timeline times are cutscene seconds (0.9 is the hit); other times are real seconds.</summary>
    public sealed class SiphonTuning : TuningAsset
    {
        [Header("Colours")]
        [Tooltip("Water: the jet, the thread beads, the splat spikes and the thrown drops.")] public Color water = new Color(0.18f, 0.61f, 0.92f);
        [Tooltip("Deep water: the jet near the pipe and the boss drench.")] public Color deep = new Color(0.08f, 0.36f, 0.72f);
        [Tooltip("Foam: the light core down the jet and the splat's inner spray.")] public Color foam = new Color(0.82f, 0.96f, 1f);
        [Tooltip("Life: the ribbons where they reach the cards, the card frame and the drops on the cards.")] public Color life = new Color(0.32f, 0.9f, 0.6f);
        [Tooltip("Light core down the life ribbons.")] public Color lifeLight = new Color(0.82f, 1f, 0.9f);
        [Tooltip("Tint of the reed pipe (the texture carries the darker nodes and holes).")] public Color reedColour = new Color(0.66f, 0.78f, 0.4f);
        [Tooltip("The wind-up vignette is the water colour times this.")] public float vignetteDim = 0.35f;

        [Header("Wind-up thread (in the cut-in band)")]
        [Tooltip("Local pixels on the painted char image where the reed pipe is (used only when the hero has a char plate).")] public Vector2 pipe = new Vector2(-120, 260);
        [Tooltip("Number of drops in the thread.")] public int beads = 16;
        [Tooltip("Share of the way to the boss the thread reaches before the release.")] public float windupReach = 0.45f;
        [Tooltip("Canvas pixels of sideways bow of the thread.")] public float bend = 120;
        [Tooltip("Canvas pixels of wave.")] public float waveAmp = 24f;
        [Tooltip("Canvas pixels of a thread drop, plus the twinkle on top.")] public float beadSizeBase = 30;
        public float beadSizeTwinkle = 12;
        [Range(0, 1)] public float beadAlpha = 0.9f;

        [Header("Pipe motes and glow (wind-up)")]
        public int moteCount = 16;
        public float moteInward = 200;
        public float moteOrbit = -180;
        public float moteLifeMin = 0.35f;
        public float moteLifeMax = 0.45f;
        public float moteSizeMin = 10;
        public float moteSizeMax = 18;
        public float pipeGlowSize = 200;
        public float pipeGlowLife = 0.3f;
        [Tooltip("Kept near 1 so the water colour does not clip to white.")] public float pipeGlowIntensity = 1.2f;
        public float pipeGlowPeak = 0.4f;

        [Header("Reed pipe over Pell's card")]
        [Tooltip("Canvas pixels from the card top to the foot of the pipe (kept above the card so the name stays clear).")] public Vector2 reedBase = new Vector2(0, 60);
        [Tooltip("Canvas pixels of the pipe: width and length.")] public Vector2 reedSize = new Vector2(46, 200);
        [Tooltip("Timeline seconds the pipe pops in and has gone.")] public float reedIn = 0.58f;
        public float reedOut = 1.02f;
        [Tooltip("Canvas pixels the pipe jabs toward the boss at the release.")] public float reedJab = 22;

        [Header("Water jet (release to hit)")]
        [Tooltip("Timeline second the jet leaves the pipe; its head reaches the boss on the hit (0.9).")] public float jetAt = 0.64f;
        [Tooltip("Timeline second the jet's tail has drained into the boss.")] public float jetDrained = 1.0f;
        [Tooltip("Canvas pixels from the boss centre where the jet hits.")] public Vector2 jetHit = new Vector2(0, -50);
        [Tooltip("Canvas pixels of sideways bow of the jet.")] public float jetBow = 50;
        [Tooltip("Canvas pixels across the jet at the boss end.")] public float jetWidth = 88;
        [Tooltip("Jet width at the pipe as a share of jetWidth.")] public float jetMouth = 0.5f;
        [Tooltip("Share the jet's width wobbles, like a stream.")] public float jetWobble = 0.14f;
        [Range(0, 1)] public float jetAlpha = 0.92f;
        [Tooltip("Width of the foam core as a share of the jet.")] public float jetCore = 0.3f;
        [Range(0, 1)] public float jetCoreAlpha = 0.7f;
        public int jetSegments = 40;
        [Tooltip("Canvas pixels of the drop at the jet's head.")] public float headDrop = 100;
        [Tooltip("Small drops shed off the jet's head on each of its seven shed beats.")] public int shedCount = 3;

        [Header("Hit on the boss")]
        [Tooltip("Canvas pixels of the water splat at full size.")] public float splatSize = 560;
        [Range(0, 1)] public float splatAlpha = 0.88f;
        [Tooltip("Seconds the splat lasts.")] public float splatLife = 0.5f;
        [Tooltip("Share of the splat's life spent growing.")] public float splatGrow = 0.22f;
        [Tooltip("Size of the foam spray over the splat as a share of it.")] public float foamScale = 0.62f;
        [Range(0, 1)] public float foamAlpha = 0.5f;
        [Tooltip("Canvas pixels of the soft deep-water drench behind the splat.")] public float drenchSize = 680;
        [Range(0, 1)] public float drenchAlpha = 0.45f;
        public int dropCount = 14;
        [Tooltip("Canvas pixels of the thrown drops, smallest and largest.")] public Vector2 dropSize = new Vector2(34, 60);
        [Tooltip("Canvas pixels per second of the thrown drops, slowest and fastest.")] public Vector2 dropSpeed = new Vector2(450, 950);
        public float dropGravity = 1800;
        [Tooltip("Seconds the thrown drops last, shortest and longest.")] public Vector2 dropLife = new Vector2(0.4f, 0.6f);
        [Tooltip("Life motes pulled into the wound before the ribbons leave.")] public int gatherCount = 18;
        public Vector2 gatherSize = new Vector2(14, 26);
        public float gatherInward = 220;
        public float gatherOrbit = 200;

        [Header("Painted -fx plate (only when the hero has one)")]
        [Tooltip("Canvas pixels wide, centred on the hit.")] public float plateWidth = 640;
        [Tooltip("Share of the half width that stays solid before the feather to the edge.")] public float plateFull = 0.45f;
        [Range(0, 1)] public float plateAlpha = 0.85f;
        public float plateLife = 0.5f;
        [Tooltip("Scale the plate grows from.")] public float plateFrom = 0.7f;

        [Header("Life ribbons, boss to cards (real seconds, fast effects)")]
        [Tooltip("Seconds after the hit the first ribbon leaves.")] public float ribbonDelay = 0.06f;
        [Tooltip("Extra seconds per card away from Pell.")] public float ribbonStagger = 0.035f;
        [Tooltip("Seconds the ribbon's head takes from the boss to the card.")] public float ribbonTravel = 0.24f;
        [Tooltip("Seconds the whole ribbon stays after it lands.")] public float ribbonHold = 0.1f;
        [Tooltip("Seconds the tail takes to pour down into the card.")] public float ribbonRetract = 0.2f;
        [Tooltip("All ribbon times are multiplied by this in the full cutscene.")] public float fullStretch = 1.5f;
        [Tooltip("Canvas pixels below the boss centre where the ribbons leave.")] public float ribbonFromY = -70;
        [Tooltip("The ribbons leave spread across the boss: this share of each card's x distance from the middle.")] public float ribbonFan = 0.18f;
        [Tooltip("Canvas pixels above the card top where a ribbon lands (clear of the name).")] public float ribbonLandY = 40;
        [Tooltip("Canvas pixels of outward bow of the ribbons.")] public float ribbonBow = 150;
        [Tooltip("Canvas pixels of the ribbon's flowing side wave.")] public float ribbonWave = 18;
        [Tooltip("Canvas pixels across a ribbon at its head.")] public float ribbonWidth = 76;
        [Tooltip("Ribbon width at the boss end as a share of ribbonWidth.")] public float ribbonTail = 0.45f;
        [Tooltip("How many twists show along a ribbon.")] public float ribbonTwist = 7;
        [Tooltip("How fast the twists flow toward the cards.")] public float ribbonFlow = 10;
        [Range(0, 1)] public float ribbonAlpha = 0.92f;
        [Tooltip("Width of the light core as a share of the ribbon.")] public float ribbonCore = 0.32f;
        [Range(0, 1)] public float ribbonCoreAlpha = 0.6f;
        public int ribbonSegments = 36;
        [Tooltip("Bright drops flowing down each ribbon.")] public int ribbonBeads = 3;
        public float ribbonBeadSize = 34;
        [Tooltip("Trips per second of a flowing drop along the ribbon.")] public float ribbonBeadSpeed = 2.2f;

        [Header("Each card as its ribbon lands")]
        public int landDrops = 8;
        public Vector2 landDropSize = new Vector2(16, 28);
        [Range(0, 1)] public float frameAlpha = 0.85f;
        public float frameLife = 0.5f;
        [Tooltip("Kept near 1 so the green frame does not clip to white.")] public float frameIntensity = 1.1f;
        public float frameThick = 10;
        public float cardGlow = 0.45f;
        [Tooltip("Dark disc under the heal number while it shows, so the green number reads.")] public Color backing = new Color(0.03f, 0.12f, 0.16f);
        [Range(0, 1)] public float backingAlpha = 0.6f;
        public Vector2 backingSize = new Vector2(220, 110);
        [Tooltip("Small life drops rising up the card's two sides.")] public int riseDrops = 4;
        public float riseDropSize = 26;
        [Tooltip("Canvas pixels from the card centre to the side the drops rise on.")] public float riseX = 84;
        [Tooltip("Canvas pixels from the card centre where the drops start and stop (below the hp bar).")] public Vector2 riseY = new Vector2(-175, -20);
        public float riseLife = 0.6f;
    }
}
