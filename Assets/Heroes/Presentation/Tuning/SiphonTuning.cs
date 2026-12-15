using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Siphon.cs (Pell, Siphon). Part 10 rebuilt the payoff: reed pipe, water jet, a water
    /// crown on the boss and life ribbons back to every card. Positions are canvas pixels of the 1080 x 2400 design, from the bottom
    /// left. Timeline times are cutscene seconds (0.9 is the hit); other times are real seconds.</summary>
    public sealed class SiphonTuning : TuningAsset
    {
        [Header("Colours")]
        [Tooltip("Water: the thread beads and the drops shed off the jet.")] public Color water = new Color(0.18f, 0.61f, 0.92f);
        [Tooltip("Foam: the light in the thread beads and the drops at the release.")] public Color foam = new Color(0.82f, 0.96f, 1f);
        [Tooltip("Life: the ribbons where they reach the cards and the drops on the cards.")] public Color life = new Color(0.32f, 0.9f, 0.6f);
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
        [Tooltip("Canvas pixels the thread drops pulse by.")] public float beadSizeTwinkle = 12;
        [Range(0, 1), Tooltip("Alpha of the thread drops.")] public float beadAlpha = 0.9f;

        [Header("Pipe motes and glow (wind-up)")]
        [Tooltip("Water motes drawn in to the pipe at t 0.2.")] public int moteCount = 16;
        [Tooltip("Canvas pixels out the motes start.")] public float moteInward = 200;
        [Tooltip("Degrees per second the motes swirl.")] public float moteOrbit = -180;
        [Tooltip("Seconds a mote lives, shortest and longest.")] public float moteLifeMin = 0.35f;
        public float moteLifeMax = 0.45f;
        [Tooltip("Canvas pixels of a mote, smallest and largest.")] public float moteSizeMin = 10;
        public float moteSizeMax = 18;
        [Tooltip("Canvas pixels of the soft glow at the pipe.")] public float pipeGlowSize = 200;
        [Tooltip("Seconds the pipe glow lasts.")] public float pipeGlowLife = 0.3f;
        [Tooltip("Kept near 1 so the water colour does not clip to white.")] public float pipeGlowIntensity = 1.2f;
        [Tooltip("Share of its life at which the pipe glow is brightest.")] public float pipeGlowPeak = 0.4f;

        [Header("Reed pipe over Pell's card")]
        [Tooltip("Canvas pixels from the card top to the foot of the pipe (kept above the card so the name stays clear).")] public Vector2 reedBase = new Vector2(0, 60);
        [Tooltip("Canvas pixels of the pipe: width and length.")] public Vector2 reedSize = new Vector2(60, 260);
        [Tooltip("Timeline seconds the pipe pops in and has gone.")] public float reedIn = 0.58f;
        [Tooltip("Timeline second the pipe has faded out.")] public float reedOut = 1.12f;
        [Tooltip("Canvas pixels the pipe jabs toward the boss at the release.")] public float reedJab = 22;

        [Header("Water jet (release to hit)")]
        [Tooltip("Timeline second the jet leaves the pipe.")] public float jetAt = 0.64f;
        [Tooltip("Timeline second the jet's head reaches the boss chest; it then holds there until the hit (0.9). The jet shots are taken at 0.85.")] public float jetArrive = 0.83f;
        [Tooltip("Timeline seconds the jet stays at full length after the hit before it drains.")] public float jetHold = 0.09f;
        [Tooltip("Timeline second the jet's tail has drained into the boss.")] public float jetDrained = 1.1f;
        [Tooltip("Canvas pixels from the boss centre where the jet hits (the chest).")] public Vector2 jetHit = new Vector2(0, -50);
        [Tooltip("Canvas pixels of sideways bow of the jet.")] public float jetBow = 50;
        [Tooltip("Canvas pixels across the jet strip. Its soft edge is at half alpha at 0.75 of this, so 64 reads as 48 px.")] public float jetBodyWidth = 64;
        [Tooltip("Colour of the jet body and its edges.")] public Color jetEdge = new Color(0.18f, 0.561f, 0.878f);
        [Tooltip("Colour of the light core down the jet's middle.")] public Color jetCoreColour = new Color(0.624f, 0.89f, 1f);
        [Tooltip("Canvas pixels across the core strip (half alpha at 0.75 of this, so 18.7 reads as 14 px).")] public float jetCoreWidth = 18.7f;
        [Tooltip("Share the jet's width wobbles, like a stream.")] public float jetWobble = 0.14f;
        [Range(0, 1), Tooltip("Alpha of the jet body.")] public float jetAlpha = 0.92f;
        [Range(0, 1), Tooltip("Alpha of the core.")] public float jetCoreAlpha = 0.85f;
        [Tooltip("Samples along the jet strip (more is smoother).")] public int jetSegments = 40;
        [Tooltip("Colour of the foam head and the foam flecks.")] public Color jetFoam = new Color(0.875f, 0.965f, 1f);
        [Tooltip("Canvas pixels of the foam head that leads the jet.")] public float foamHeadSize = 60;
        [Tooltip("Canvas pixels between foam flecks along the jet.")] public float fleckGap = 60;
        [Tooltip("Canvas pixels of a foam fleck: along the jet and across it.")] public Vector2 fleckSize = new Vector2(16, 9);
        [Tooltip("Canvas pixels per second the flecks run toward the boss.")] public float fleckFlow = 600;
        [Range(0, 1), Tooltip("Alpha of the foam flecks.")] public float fleckAlpha = 0.85f;
        [Range(0, 1), Tooltip("After the hit, the jet's alpha inside the label band (textBand), so the labels read.")] public float jetBandAlpha = 0.45f;
        [Tooltip("Small drops shed off the jet's head on each of its seven shed beats.")] public int shedCount = 3;

        [Header("Hit on the boss: a water crown")]
        [Tooltip("Canvas y, bottom and top, of the label band under the boss ('Team siphons', 'Strike on ...'). Nothing of the hit goes in it.")] public Vector2 textBand = new Vector2(1670, 1805);
        [Tooltip("Canvas pixels above the band over which a falling drop fades out.")] public float bandMargin = 20;
        [Tooltip("Body colour of the crown drops.")] public Color crownBody = new Color(0.247f, 0.663f, 0.961f);
        [Tooltip("Highlight on each crown drop.")] public Color crownLight = new Color(0.875f, 0.965f, 1f);
        [Tooltip("Teardrop drops thrown up in the crown.")] public int crownDrops = 18;
        [Tooltip("Canvas pixels of a crown drop (height), smallest and largest.")] public Vector2 crownDropSize = new Vector2(20, 40);
        [Tooltip("Canvas pixels a crown drop is thrown out, nearest and farthest.")] public Vector2 crownThrow = new Vector2(150, 300);
        [Tooltip("Seconds a crown drop takes to reach its throw (it slows as it goes).")] public float crownOut = 0.3f;
        [Tooltip("Canvas pixels per second squared pulling the crown drops down.")] public float crownGravity = 900;
        [Tooltip("Degrees of the crown's fan, from the right: drops go up and out, never down into the labels.")] public Vector2 crownArc = new Vector2(15, 165);
        [Tooltip("Seconds a crown drop lasts, shortest and longest.")] public Vector2 crownLife = new Vector2(0.45f, 0.6f);
        [Tooltip("Colour of the crown's ring.")] public Color ringColour = new Color(0.498f, 0.831f, 1f);
        [Tooltip("Canvas pixels of the ring's radius, start and full.")] public Vector2 ringRadius = new Vector2(40, 260);
        [Tooltip("Canvas pixels thick of the ring line, start and end.")] public Vector2 ringThick = new Vector2(18, 4);
        [Range(0, 1), Tooltip("Alpha of the ring at the start; it fades to 0 over ringLife.")] public float ringAlpha = 0.6f;
        [Tooltip("Seconds the ring takes to reach full radius.")] public float ringGrow = 0.2f;
        [Tooltip("Seconds the ring lasts.")] public float ringLife = 0.4f;
        [Tooltip("Height of the ring as a share of its width: a crown seen from the side, which keeps it above the labels.")] public float ringSquash = 0.3f;
        [Tooltip("Canvas pixels the ring sits above the hit.")] public float ringLift = 10;
        [Tooltip("Samples round the ring.")] public int ringSegments = 48;
        [Tooltip("Life motes pulled into the wound before the ribbons leave.")] public int gatherCount = 18;
        [Tooltip("Canvas pixels of a life mote, smallest and largest.")] public Vector2 gatherSize = new Vector2(14, 26);
        [Tooltip("Canvas pixels above the hit where the life motes gather.")] public float gatherLift = 40;
        [Tooltip("Canvas pixels out the life motes start (kept small so they stay above the labels).")] public float gatherReach = 110;
        [Tooltip("Degrees per second the life motes swirl.")] public float gatherOrbit = 200;
        [Tooltip("Dark disc under the big boss number while it shows, so it reads over the hit.")] public Color bossBacking = new Color(0.02f, 0.08f, 0.18f);
        [Range(0, 1), Tooltip("Alpha of the boss number backing.")] public float bossBackingAlpha = 0.55f;
        [Tooltip("Canvas pixels of the boss number backing.")] public Vector2 bossBackingSize = new Vector2(380, 190);

        [Header("Painted -fx plate (only when the hero has one)")]
        [Tooltip("Canvas pixels wide, centred on the hit.")] public float plateWidth = 640;
        [Tooltip("Share of the half width that stays solid before the feather to the edge.")] public float plateFull = 0.45f;
        [Range(0, 1), Tooltip("Alpha of the plate at its peak.")] public float plateAlpha = 0.85f;
        [Tooltip("Seconds the plate lasts.")] public float plateLife = 0.5f;
        [Tooltip("Scale the plate grows from.")] public float plateFrom = 0.7f;

        [Header("Life ribbons, boss to cards (real seconds, fast effects)")]
        [Tooltip("Seconds after the hit the first ribbon leaves (after the crown's burst, so it does not double the jet).")] public float ribbonStart = 0.2f;
        [Tooltip("Extra seconds per card away from Pell.")] public float ribbonStagger = 0.035f;
        [Tooltip("Seconds the ribbon's head takes from the boss to the card.")] public float ribbonTravel = 0.24f;
        [Tooltip("Seconds the whole ribbon stays after it lands.")] public float ribbonHold = 0.1f;
        [Tooltip("Seconds the tail takes to pour down into the card.")] public float ribbonRetract = 0.2f;
        [Tooltip("All ribbon times are multiplied by this in the full cutscene.")] public float fullStretch = 1.5f;
        [Tooltip("Canvas pixels below the boss centre where the ribbons leave: the boss's feet, under the label band.")] public float ribbonFeetY = -275;
        [Tooltip("The ribbons leave spread across the boss: this share of each card's x distance from the middle.")] public float ribbonFan = 0.18f;
        [Tooltip("Canvas pixels from the hero's body top where a ribbon lands (-130 is the chest).")] public float ribbonLandY = -130;
        [Tooltip("Canvas pixels of outward bow of the ribbons.")] public float ribbonBow = 150;
        [Tooltip("Canvas pixels of the ribbon's flowing side wave.")] public float ribbonWave = 18;
        [Tooltip("Canvas pixels across a ribbon at its head.")] public float ribbonWidth = 76;
        [Tooltip("Ribbon width at the boss end as a share of ribbonWidth.")] public float ribbonTail = 0.45f;
        [Tooltip("How many twists show along a ribbon.")] public float ribbonTwist = 7;
        [Tooltip("How fast the twists flow toward the cards.")] public float ribbonFlow = 10;
        [Range(0, 1), Tooltip("Alpha of the ribbon body.")] public float ribbonAlpha = 0.92f;
        [Tooltip("Width of the light core as a share of the ribbon.")] public float ribbonCore = 0.32f;
        [Range(0, 1), Tooltip("Alpha of the ribbon core.")] public float ribbonCoreAlpha = 0.6f;
        [Range(0, 1), Tooltip("Share of the ribbon's alpha left inside the label band (textBand), so the labels read.")] public float ribbonBandAlpha = 0.3f;
        [Tooltip("Samples along a ribbon strip (more is smoother).")] public int ribbonSegments = 36;
        [Tooltip("Bright motes running down each ribbon, boss to card.")] public int ribbonMotes = 4;
        [Tooltip("Canvas pixels of a ribbon mote.")] public float ribbonMoteSize = 16;
        [Tooltip("Colour of the ribbon motes.")] public Color ribbonMoteColour = new Color(0.812f, 1f, 0.918f);
        [Tooltip("Seconds a mote takes to run the ribbon from the boss to the card.")] public float ribbonMoteTrip = 0.4f;
        [Tooltip("Canvas pixels of the soft halo round each mote.")] public float ribbonMoteHalo = 36;
        [Range(0, 1), Tooltip("Alpha of the mote halo.")] public float ribbonMoteHaloAlpha = 0.35f;

        [Header("Each card as its ribbon lands")]
        [Tooltip("Green drops splashed up where a ribbon lands.")] public int landDrops = 8;
        [Tooltip("Canvas pixels of a landing drop, smallest and largest.")] public Vector2 landDropSize = new Vector2(16, 28);
        [Tooltip("Colour of the soft glow inside the healed card's edge.")] public Color cardGlowColour = new Color(0.373f, 0.878f, 0.753f);
        [Tooltip("Canvas pixels the card's inner glow reaches in from the edge.")] public float cardGlowWidth = 30;
        [Range(0, 1), Tooltip("Alpha of the card's inner glow at the edge.")] public float cardGlowAlpha = 0f;
        [Tooltip("Seconds the card's inner glow takes to fade out.")] public float cardGlowLife = 0.5f;
        [Tooltip("Dark disc under the heal number while it shows, so the green number reads.")] public Color backing = new Color(0.03f, 0.12f, 0.16f);
        [Range(0, 1), Tooltip("Alpha of the heal number backing.")] public float backingAlpha = 0.6f;
        [Tooltip("Canvas pixels of the heal number backing.")] public Vector2 backingSize = new Vector2(220, 110);
        [Tooltip("Small life drops rising up the card's two sides.")] public int riseDrops = 4;
        [Tooltip("Canvas pixels of a rising life drop.")] public float riseDropSize = 26;
        [Tooltip("Canvas pixels from the card centre to the side the drops rise on.")] public float riseX = 84;
        [Tooltip("Canvas pixels from the card centre where the drops start and stop (below the hp bar).")] public Vector2 riseY = new Vector2(-175, -20);
        [Tooltip("Seconds a rising drop lasts.")] public float riseLife = 0.6f;
    }
}
