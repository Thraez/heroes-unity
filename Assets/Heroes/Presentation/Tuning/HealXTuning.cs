using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Look numbers of Abilities/HealX.cs (Mirel Tidecall, Undertow). Times are on the cutscene timeline (0 at the cast,
    /// 0.9 at the hit, 1.2 at the end), so the same values serve the fast and the full cutscene. Positions and sizes are
    /// canvas pixels of the 1080 x 2400 design.
    /// </summary>
    public sealed class HealXTuning : TuningAsset
    {
        [Header("Colours")]
        [Tooltip("Deep Tide blue: droplet bodies, the wave body, the card fill.")] public Color sea = new Color(0.18f, 0.62f, 1f);
        [Tooltip("Foam white-blue: droplet rims, the wave crest, spray and bubbles.")] public Color foam = new Color(0.82f, 0.97f, 1f);
        [Tooltip("Heal green for the plus glyphs on the cards (#7CFFB0), alpha blended so it stays green on the blue water.")] public Color mend = new Color(0.486f, 1f, 0.69f);
        [Tooltip("Droplet body (#4FC3FF), alpha blended so it reads on the bright cut-in band and the dark board alike.")] public Color dropBody = new Color(0.31f, 0.765f, 1f);
        [Tooltip("Droplet rim and highlight (#DFF6FF).")] public Color dropRim = new Color(0.875f, 0.965f, 1f);
        [Tooltip("Halo behind each droplet (#2A8CFF), alpha blended.")] public Color dropHalo = new Color(0.165f, 0.55f, 1f);
        [Tooltip("Crescent body (#3FA9F5), alpha blended.")] public Color crescentBody = new Color(0.247f, 0.663f, 0.961f);
        [Tooltip("Crescent foam on its inner edge (#E8FAFF).")] public Color crescentFoam = new Color(0.91f, 0.98f, 1f);

        [Header("Wind-up: droplets lift off every Tide gem")]
        [Tooltip("Timeline seconds the first droplet starts to lift.")] public float liftAt = 0.12f;
        [Tooltip("Timeline seconds the droplets are fully up.")] public float liftDone = 0.45f;
        [Tooltip("Canvas pixels a droplet rises above its gem.")] public float liftHeight = 46;
        [Tooltip("Droplet size on the gem as it starts to lift, canvas pixels.")] public float dropStart = 40;
        [Tooltip("Size a droplet grows by once fully lifted, canvas pixels.")] public float dropGrow = 60;
        [Tooltip("Extra swell just before the release (0.3 = 30% bigger).")] public float dropSwell = 0.3f;
        [Tooltip("Soft halo behind each droplet, as a multiple of the droplet sprite size (the drop itself fills about 0.6 of its sprite's width).")] public float haloScale = 1.3f;
        [Range(0, 1)] [Tooltip("Halo alpha.")] public float haloAlpha = 0.5f;
        [Range(0, 1)] [Tooltip("Rim alpha over the droplet body.")] public float rimAlpha = 0.95f;

        [Header("Release: droplets stream in arcs to the cards")]
        [Tooltip("Timeline seconds the droplets leave the board.")] public float releaseAt = 0.62f;
        [Tooltip("Story time the streams leave the gems: after the blade has hit, so only one attack is in the air. They land at landAt, just before the wave reaches the first hero.")] public float streamAt = 0.9f;
        [Tooltip("Length of the painted tide-stream in flight, canvas pixels.")] public float streamArtLong = 300;
        [Tooltip("Timeline seconds every droplet lands on a card (all together, fast cut).")] public float landAt = 0.99f;
        [Tooltip("Canvas pixels the arc bows up above the straight line.")] public float arcLift = 180;
        [Tooltip("Canvas pixels the arc bows out to the side, away from the board centre.")] public float arcBow = 140;
        [Tooltip("Trailing droplets behind each head.")] public int trail = 4;
        [Tooltip("Timeline seconds between trailing droplets.")] public float trailLag = 0.018f;
        [Tooltip("Size of each trailing droplet against the one before it.")] public float trailShrink = 0.78f;
        [Tooltip("Head droplet sprite size in flight, canvas pixels (the drop shows about 0.6 of this wide, 0.94 tall).")] public float streamSize = 150;
        [Range(0, 1)] [Tooltip("Alpha of the first trailing droplet; each one after loses trailFadeStep.")] public float trailAlpha = 0.9f;
        [Range(0, 1)] [Tooltip("Alpha lost per trailing droplet.")] public float trailFadeStep = 0.12f;

        [Header("Water crescent to the boss")]
        [Tooltip("Crescent size as it leaves the card (width, height), canvas pixels.")] public Vector2 crescentFrom = new Vector2(300, 80);
        [Tooltip("Crescent size as it reaches the boss (width, height), canvas pixels.")] public Vector2 crescentTo = new Vector2(640, 170);
        [Tooltip("Length along its path of the painted tide-crescent, as it leaves the conch and as it reaches the boss, canvas pixels.")] public Vector2 crescentArt = new Vector2(300, 620);
        [Tooltip("Canvas pixels the crescent's path bows to the side.")] public float crescentBow = 220;
        [Tooltip("Fading copies trailing the crescent (0: none; at small sizes they read as flat smudges).")] public int crescentEchoes = 0;
        [Tooltip("Size of the crescent that cuts across the boss on the hit (width, height), canvas pixels.")] public Vector2 slashSize = new Vector2(940, 250);
        [Range(0, 1)] [Tooltip("Alpha of the crescent body (and the cut across the boss). Low, so the foam edge leads: solid it read as a flat blue blade.")] public float crescentBodyAlpha = 0.35f;
        [Tooltip("HDR strength of the crescent's foam edge. Alpha blended, so 1 keeps it the foam colour, not white.")] public float crescentFoamBright = 1f;
        [Range(0, 1)] [Tooltip("Alpha of the crescent's foam edge (its inner 30% only).")] public float crescentFoamAlpha = 0.8f;
        [Tooltip("Tint of the soft glow on the boss at the hit (#7FD4FF, alpha 0.6), so the boss reads blue, not white.")] public Color bossFlash = new Color(0.498f, 0.831f, 1f, 0.6f);

        [Header("Painted water (Resources/VFX tide-drop and tide-wave; the code shapes above are the fallback)")]
        [Tooltip("Use the painted drops and wave for the stream, the crescent and the cut when the files are there.")] public bool paintedWater = true;
        [Tooltip("HDR strength of the painted drops, additive. Their blue is painted in; the dark halo behind keeps them from washing out on the bright band.")] public float paintDropBright = 1.25f;
        [Range(0, 1)] [Tooltip("Alpha of the painted head drop.")] public float paintDropAlpha = 0.9f;
        [Tooltip("Painted drop size against the code drop's sprite size (both fill about 0.9 of their cell's height).")] public float paintDropScale = 1f;
        [Tooltip("Length of the painted wave blade along its path, as a share of the crescent width (its height follows the painting, half the length).")] public float bladeScale = 0.85f;
        [Range(0, 1)] [Tooltip("Alpha of the painted wave blade in flight and on the cut, additive.")] public float bladeAlpha = 0.75f;
        [Tooltip("HDR strength of the painted wave blade.")] public float bladeBright = 1.3f;
        [Range(0, 1)] [Tooltip("Part of the painted wave's length that fades out at its tail (left of the painting), so it ends soft.")] public float bladeSoftTail = 0.4f;
        [Range(0, 1)] [Tooltip("Part of the painted wave's length that fades out at its crest (right of the painting).")] public float bladeSoftLead = 0.15f;
        [Range(0, 1)] [Tooltip("Part of the painted wave's height that fades out at the top and the bottom.")] public float bladeSoftEdge = 0.15f;

        [Header("The wave across the card row")]
        [Tooltip("Timeline seconds the wave front enters at the left edge.")] public float waveAt = 0.96f;
        [Tooltip("Timeline seconds the wave front leaves past the right edge (the wave has faded by then).")] public float waveEnd = 1.21f;
        [Tooltip("Canvas x of the wave front when it starts.")] public float waveFromX = -40;
        [Tooltip("Canvas x of the wave front when it ends.")] public float waveToX = 1500;
        [Tooltip("Canvas y of the wave's middle. The painted wave's bottom sits at waveY - waveSize.y / 2: 1560 and 560 put it at 1280, just above the ledge top (1262), so the name strips stay clear.")] public float waveY = 1560;
        [Tooltip("Wave size (width, height), canvas pixels.")] public Vector2 waveSize = new Vector2(900, 560);
        [Range(0, 1)] [Tooltip("Alpha of the code-drawn wave body when the hero has no painted wave.")] public float bodyAlpha = 0.85f;
        [Range(0, 1)] [Tooltip("Alpha of the code-drawn wave body under the painted wave, when the hero has one.")] public float bodyUnderPlate = 0.8f;
        [Range(0, 1)] [Tooltip("Alpha of the painted wave (the bottom of the hero's -fx plate).")] public float plateAlpha = 0.95f;
        [Range(0.1f, 1)] [Tooltip("Part of the -fx plate, from the bottom, used as the wave.")] public float plateCrop = 0.42f;
        [Tooltip("Timeline seconds before the end the wave starts to fade.")] public float waveFade = 0.1f;
        [Range(0, 1)] [Tooltip("Part of the painted wave's height, from its top (the cut line), that fades in.")] public float featherTop = 0.3f;
        [Range(0, 1)] [Tooltip("Part of the painted wave's width at its leading (right) edge that fades out.")] public float featherLead = 0.3f;
        [Range(0, 1)] [Tooltip("Part of the painted wave's width at its trailing (left) edge that fades out.")] public float featherTrail = 0.15f;
        [Range(0, 1)] [Tooltip("Part of the painted wave's height at its bottom that fades out.")] public float featherBottom = 0.06f;
        [Tooltip("Wave body colour when the hero has no painted wave (#2F7FD8).")] public Color noPlateBody = new Color(0.184f, 0.498f, 0.847f);
        [Tooltip("Wave height with no painted wave, canvas pixels, so its crest peaks near where the painted wave's top is (canvas y about 610). The bottom stays where waveSize puts it.")] public float noPlateHeight = 700;
        [Range(0, 1)] [Tooltip("Alpha of the foam crest on the code-drawn wave.")] public float crestAlpha = 0.85f;
        [Tooltip("HDR strength of the foam crest and the foam strip on the leading edge. Alpha blended, so 1 keeps the foam colour.")] public float crestBright = 1f;
        [Tooltip("Foam colour of the crest strip and the leading edge strip (#E8FAFF).")] public Color crestColor = new Color(0.91f, 0.98f, 1f);
        [Tooltip("Thickness of the continuous foam strip along the code-drawn wave's top, canvas pixels.")] public float crestPx = 20;
        [Tooltip("Degrees the wave's leading edge leans back from vertical (the bottom leads).")] public float waveSlant = 30;
        [Tooltip("Width of the soft fade on the wave body's leading edge, canvas pixels.")] public float waveFeatherPx = 60;
        [Tooltip("Width of the foam strip on the leading edge when the hero has a painted wave, canvas pixels.")] public float edgeFoamPx = 24;
        [Range(0, 1)] [Tooltip("Alpha of the foam strip on the leading edge when the hero has a painted wave.")] public float edgeFoamAlpha = 0.8f;

        [Header("Each card as the wave reaches it")]
        [Tooltip("Real seconds the blue fill stays on a card.")] public float fillLife = 1.0f;
        [Range(0, 1)] [Tooltip("Alpha of the old blue card-box fill (0 = off; the figure tint below shows instead).")] public float fillAlpha = 0f;
        [Range(0, 1)] [Tooltip("Alpha of the sea-blue tint laid over each healed hero's figure (its silhouette) for fillLife. Replaces the old card-box fill.")] public float figureTintAlpha = 0.45f;
        [Range(0, 1)] [Tooltip("How high the water rises up the card (1 = the full card). 0.7 keeps the waterline under the name.")] public float fillLevel = 0.7f;
        [Tooltip("Waterline colour (#BFEFFF).")] public Color waterline = new Color(0.749f, 0.937f, 1f);
        [Range(0, 1)] [Tooltip("Waterline alpha.")] public float waterlineAlpha = 0.6f;
        [Tooltip("Waterline thickness, canvas pixels.")] public float waterlineThick = 3;
        [Range(0, 1)] [Tooltip("Alpha of the soft sheen along the waterline.")] public float sheenAlpha = 0.25f;
        [Tooltip("Height of the soft sheen along the waterline, canvas pixels.")] public float sheenHeight = 60;
        [Tooltip("Dark backing behind each card's heal number while the water is up (#0B2A40), so the green reads on the blue.")] public Color numberBacking = new Color(0.043f, 0.165f, 0.251f);
        [Range(0, 1)] [Tooltip("Alpha of the heal number backing.")] public float numberBackingAlpha = 0.6f;
        [Tooltip("Size of the heal number backing (a soft disc), canvas pixels.")] public Vector2 numberBackingSize = new Vector2(120, 60);
        [Tooltip("Colour and alpha of the drawn ledge bubbles (#DFF6FF, alpha 0.6), used until the painted tide-bubble is there.")] public Color bubbleColor = new Color(0.875f, 0.965f, 1f, 0.6f);
        [Tooltip("Upper limit on plus glyphs per card (plusCount is used up to this).")] public int plusMax = 3;
        [Tooltip("Plus glyphs rising per card.")] public int plusCount = 2;
        [Tooltip("Plus glyph size, canvas pixels.")] public float plusSize = 40;
        [Tooltip("HDR strength of the plus glyphs. Alpha blended, so 1 keeps them the mend green, not white.")] public float plusBright = 1f;
        [Range(0, 1)] [Tooltip("Alpha of the plus glyphs.")] public float plusAlpha = 0.9f;
        [Tooltip("Canvas pixels the plus glyphs sit out from the card centre, left and right of the heal number.")] public float plusSide = 66;
        [Tooltip("Canvas y of the plus glyphs against the card centre as they appear.")] public float plusY = -20;
        [Tooltip("Canvas pixels a plus glyph rises over its life.")] public float plusRise = 70;

        [Header("Build plan A (15 Dec): the conch, the blow and the blade. In the particle entries below, \"per second\" is the count where the tooltip says so")]
        [Tooltip("Drops that swirl into the conch while the power builds: a count.")] public HeroBandTuning.Motes conchPull = new HeroBandTuning.Motes { art = "tide-drop", tint = new Color(0.31f, 0.765f, 1f), bright = 1.1f, perSecond = 22, size = new Vector2(22, 46), life = new Vector2(0.32f, 0.42f), spin = 0, wobble = 0 };
        [Tooltip("How far out those drops start, canvas pixels.")] public float conchRadius = 300;
        [Tooltip("How fast they swirl on the way in, degrees a second.")] public float conchSwirl = 200;
        [Tooltip("Reduced motion: size of the glow on the conch in place of the drops.")] public float conchGlow = 340;
        [Tooltip("Story time she blows. Early enough for the foam to be gone when the band shuts (0.63).")] public float blowAt = 0.42f;
        [Tooltip("Foam that fans out of the conch toward the boss: a count.")] public HeroBandTuning.Motes blowFoam = new HeroBandTuning.Motes { art = "tide-foam", tint = new Color(0.82f, 0.97f, 1f), bright = 1f, perSecond = 16, size = new Vector2(56, 120), life = new Vector2(0.12f, 0.2f), speed = new Vector2(380, 900), arc = 60, spin = 90, wobble = 0 };
        [Tooltip("The painted wave that crosses the band before it shuts: width and height, canvas pixels.")] public Vector2 bandWave = new Vector2(1240, 620);
        [Tooltip("Story times it enters on the left and has left on the right. It also fades with the band (HeroBandTuning.bandShut).")] public Vector2 bandWaveAt = new Vector2(0.43f, 0.63f);
        [Range(0, 1)] public float bandWaveAlpha = 0.95f;
        [Tooltip("Story time the water blade leaves the conch of her figure in the row (0.6 or later, when the figure is lit). It lands on the hit at 0.9.")] public float bladeFrom = 0.62f;
        [Tooltip("Drops left in the air behind the blade, a second.")] public HeroBandTuning.Motes bladeTrail = new HeroBandTuning.Motes { art = "tide-drop", tint = new Color(0.31f, 0.765f, 1f), bright = 1.1f, perSecond = 50, atStart = 3, size = new Vector2(24, 52), life = new Vector2(0.28f, 0.5f), speed = new Vector2(30, 120), angle = -90, arc = 200, spin = 0, wobble = 0, upright = true };
        [Tooltip("Reduced motion: thickness of the line from the conch to the boss.")] public float calmLine = 46;

        [Header("Build plan A: gems and landings, one system each")]
        [Tooltip("Drops that jump off each Tide gem as its droplet lifts: a count a gem.")] public HeroBandTuning.Motes gemSplash = new HeroBandTuning.Motes { art = "tide-drop", tint = new Color(0.31f, 0.765f, 1f), bright = 1.1f, perSecond = 2, size = new Vector2(20, 38), life = new Vector2(0.3f, 0.45f), speed = new Vector2(90, 220), arc = 120, spin = 0, wobble = 0, upright = true };
        [Tooltip("Drops where the droplets land on a hero: a count a hero.")] public HeroBandTuning.Motes landSplash = new HeroBandTuning.Motes { art = "tide-drop", tint = new Color(0.31f, 0.765f, 1f), bright = 1.1f, perSecond = 3, size = new Vector2(18, 34), life = new Vector2(0.28f, 0.42f), speed = new Vector2(100, 240), arc = 120, spin = 0, wobble = 0, upright = true };

        [Header("Build plan A: the hit on the boss")]
        [Tooltip("Size of the one splash where the blade lands, canvas pixels.")] public float contactSize = 560;
        [Tooltip("Canvas pixels the contact mark stands back from the middle of the boss, toward where the blade came from.")] public float contactBack = 120;
        [Tooltip("Seconds it stays at full strength.")] public float contactHold = 0.2f;
        public float contactBright = 1.7f;
        [Tooltip("How far the one frame of the hit darkens the screen. Low, so the heroes stay in view.")] [Range(0, 1)] public float frameFill = 0.3f;
        public float contactLife = 0.45f;
        [Tooltip("Real seconds the blade's wash over the boss stays.")] public float cutLife = 0.36f;
        [Tooltip("Share of that time it stays fully solid before it fades.")] [Range(0, 0.95f)] public float cutSolid = 0.6f;
        [Tooltip("Canvas pixels the boss gives way along the blade.")] public float bossPush = 12;
        [Tooltip("Heavy drops thrown off the boss: a count.")] public HeroBandTuning.Motes hitDrops = new HeroBandTuning.Motes { art = "tide-drop", tint = new Color(0.31f, 0.765f, 1f), bright = 1.15f, perSecond = 12, size = new Vector2(44, 88), life = new Vector2(0.5f, 0.8f), speed = new Vector2(380, 900), arc = 200, spin = 0, wobble = 0, upright = true };
        [Tooltip("Slower foam off the boss: a count.")] public HeroBandTuning.Motes hitFoam = new HeroBandTuning.Motes { art = "tide-foam", tint = new Color(0.82f, 0.97f, 1f), bright = 1f, perSecond = 8, size = new Vector2(70, 140), life = new Vector2(0.4f, 0.7f), speed = new Vector2(140, 420), arc = 300, spin = 60, wobble = 0 };

        [Header("Build plan A: the crest in front of the row")]
        [Tooltip("Length of the thin foam line in front of the figures, canvas pixels. Its top runs at chest height.")] public float frontCrestLong = 620;
        [Tooltip("Thickness of that line, canvas pixels.")] public float frontCrestPx = 16;
        [Range(0, 1)] public float frontCrestAlpha = 0.85f;
        [Tooltip("The painted tide-wash in front of the figures, its flat base on the ledge: length of the piece that rolls by, and its height, canvas pixels. Under every face.")] public Vector2 frontWash = new Vector2(1100, 165);
        [Tooltip("How much of its length fades out at the front and at the back.")] public Vector2 frontWashFade = new Vector2(0.12f, 0.45f);
        [Tooltip("How far its foam rolls on against the water under it, pictures a story second.")] public float frontWashRoll = 1.2f;
        [Tooltip("Foam off the crest, a second, for the whole row.")] public HeroBandTuning.Motes crestFoam = new HeroBandTuning.Motes { art = "tide-foam", tint = new Color(0.82f, 0.97f, 1f), bright = 1f, perSecond = 40, size = new Vector2(44, 92), life = new Vector2(0.28f, 0.5f), speed = new Vector2(40, 160), angle = 120, arc = 80, spin = 60, wobble = 0 };
        [Tooltip("Pull on that foam, canvas pixels a second squared.")] public float crestFoamFall = 500;
        [Tooltip("Drops off the crest, a second, for the whole row.")] public HeroBandTuning.Motes crestDrops = new HeroBandTuning.Motes { art = "tide-drop", tint = new Color(0.31f, 0.765f, 1f), bright = 1.1f, perSecond = 30, size = new Vector2(20, 42), life = new Vector2(0.3f, 0.5f), speed = new Vector2(140, 320), angle = 80, arc = 70, spin = 0, wobble = 0, upright = true };
        [Tooltip("Pull on those drops. 320 up against 1100 climbs 47 px, so none reaches a face.")] public float crestDropsFall = 1100;
        [Tooltip("Each hero as the crest passes: canvas pixels it lifts, real seconds up and down.")] public Vector2 washLift = new Vector2(8, 0.3f);
        [Tooltip("Real seconds the sea tint stays on a hero.")] public float tintLife = 0.5f;

        [Header("Build plan A: after")]
        [Tooltip("Story time the bubbles rise off the ledge (full effects only).")] public float calmAt = 1.05f;
        [Tooltip("Bubbles along the whole ledge: a count.")] public HeroBandTuning.Motes ledgeBubbles = new HeroBandTuning.Motes { art = "", tint = new Color(0.875f, 0.965f, 1f), bright = 1f, perSecond = 10, size = new Vector2(20, 44), life = new Vector2(0.7f, 1.2f), speed = new Vector2(40, 110), arc = 20, spin = 0, wobble = 12 };
        [Tooltip("Reduced motion: the still waterline. Canvas pixels it lies under the heal numbers, and the height of its soft water.")] public Vector2 stillLine = new Vector2(34, 110);
    }
}
