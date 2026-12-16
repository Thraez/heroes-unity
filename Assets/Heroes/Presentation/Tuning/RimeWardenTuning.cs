using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Boss/RimeWarden.cs for the painted art path. Defaults are the values the code used before part 8.
    /// The code-painted fallback body keeps its numbers in the source.</summary>
    public sealed class RimeWardenTuning : TuningAsset
    {
        [Header("Figure")]
        [Tooltip("Width of the painted figure and break images in body pixels.")] public float artW = 400;
        [Tooltip("Height of the painted figure and break images in body pixels.")] public float artH = 600;
        [Tooltip("Standing pose: v (from the bottom) of the lowest solid row, where the feet stand.")] public float figFeetV = 0.0143f;
        [Tooltip("Kneeling pose: v (from the bottom) of the lowest solid row, where the knees rest.")] public float brkFeetV = 0.0677f;

        [Header("Landmarks, standing pose (u from the left, v from the bottom)")]
        [Tooltip("Between the eyes.")] public Vector2 figEye = new Vector2(0.502f, 0.796f);
        [Tooltip("Tallest crown spike.")] public Vector2 figCrown = new Vector2(0.502f, 0.984f);
        [Tooltip("Clasped hands on the hilt.")] public Vector2 figHands = new Vector2(0.502f, 0.661f);
        [Tooltip("Middle of the hanging blade.")] public Vector2 figBlade = new Vector2(0.502f, 0.349f);
        [Tooltip("The five crown spike tips, left to right.")]
        public Vector2[] figCrownTips = { new Vector2(0.375f, 0.874f), new Vector2(0.434f, 0.902f), new Vector2(0.502f, 0.984f), new Vector2(0.572f, 0.902f), new Vector2(0.631f, 0.874f) };

        [Header("Landmarks, kneeling pose")]
        [Tooltip("Eyes in the kneeling pose.")] public Vector2 brkEye = new Vector2(0.547f, 0.618f);
        [Tooltip("The lifted crown spike.")] public Vector2 brkCrown = new Vector2(0.479f, 0.941f);
        [Tooltip("Fist on the short broken blade.")] public Vector2 brkHands = new Vector2(0.270f, 0.518f);
        [Tooltip("The broken blade.")] public Vector2 brkBlade = new Vector2(0.254f, 0.414f);
        [Tooltip("Body pixels between the kneeling crown tips.")] public float brkTipGap = 26;
        [Tooltip("Body pixels the kneeling tips sit below the lifted spike.")] public float brkTipDrop = 10;
        [Tooltip("Extra body pixels each tip sits lower for each step from the middle tip.")] public float brkTipSag = 8;

        [Header("Lights on the painted figure")]
        [Tooltip("Body pixels each eye light sits left and right of the eye landmark.")] public float eyeSpread = 11;
        [Tooltip("Size of each eye light in body pixels.")] public Vector2 eyeSize = new Vector2(44, 26);
        [Tooltip("Size of the blade seam glow, standing.")] public Vector2 seamSize = new Vector2(46, 360);
        [Tooltip("Size of the blade seam glow, kneeling.")] public Vector2 seamSizeBroken = new Vector2(40, 150);
        [Tooltip("Size of the glow on the hands.")] public Vector2 handGlowSize = new Vector2(120, 120);

        [Header("Backdrop (-bg)")]
        [Tooltip("Size of the backdrop panel in canvas pixels. 1140 tall and 103 down (was 1000 and 33): the backdrop reaches the ledge top at 1262 now that the hero row sits 140 px lower; the crop row moved 133 rows down with it, so the painting keeps its place behind the boss.")] public Vector2 bgSize = new Vector2(1080, 1140);
        [Tooltip("Canvas pixels the backdrop sits above the boss centre.")] public float bgRise = -103;
        [Tooltip("Row of the painting (counted from the top) at the bottom edge of the crop.")] public float bgBottomRow = 1415;
        [Tooltip("Rows in the painting.")] public float bgRows = 1536;
        [Tooltip("Multiply tint of the backdrop: the painting is brighter than the fight wants.")] public Color bgTint = new Color(0.50f, 0.56f, 0.72f, 1f);
        [Tooltip("How much the backdrop red and green darken at full mega charge.")] public float bgDimRG = 0.4f;
        [Tooltip("How much the backdrop blue darkens at full mega charge.")] public float bgDimB = 0.3f;

        [Header("Cut-in band (-cutin)")]
        [Tooltip("Seconds the band stays.")] public float cutinLife = 0.6f;
        [Tooltip("Full height of the band in canvas pixels.")] public float cutinHeight = 300;
        [Tooltip("Width of the band in canvas pixels.")] public float cutinWidth = 1080;
        [Tooltip("Canvas pixels the band sits above the boss centre.")] public float cutinRise = 20;
        [Tooltip("Height (from the bottom) of the bright eyes in the cut-in painting, 0 to 1.")] public float cutinEyeV = 1f - 410f / 1024f;
        [Tooltip("Seconds the band takes to snap open.")] public float cutinOpen = 0.08f;
        [Tooltip("Seconds the band takes to close.")] public float cutinClose = 0.12f;
        [Tooltip("Share of the painting width shown.")] public float cutinCropW = 0.92f;
        [Tooltip("Left edge of the crop at the start, as a share of the painting width.")] public float cutinPanStart = 0.06f;
        [Tooltip("How far the crop pans left over the band's life, as a share of the painting width.")] public float cutinPan = 0.05f;
        [Tooltip("Thickness of the bright edge lines in canvas pixels.")] public float cutinEdge = 6;
        [Tooltip("Brightness of the opening white pop.")] public float cutinPopGlow = 0.7f;
        [Tooltip("Seconds the opening white pop fades over.")] public float cutinPopFade = 0.12f;

        [Header("Break")]
        [Tooltip("Seconds the kneeling pose stays after a mega break.")] public float breakHold = 1.6f;

        // ------------------------------------------------------------------ part 9: attacks in four steps
        // Wind-up on the figure, a travelling body of ice, an impact sized by weight, an aftermath. When each hit lands is
        // the rules' (the attack's return value), so nothing here moves a hit; these numbers only shape what is drawn.

        [Header("Part 9: wind-up on the figure")]
        [Tooltip("Strength of the frost veil laid over the whole figure at the peak of a plain attack's wind-up, 0 to 1.")]
        [Range(0, 1)] public float rimPeak = 0.32f;
        [Tooltip("Strength of the frost veil at the peak of the Whiteout wind-up, 0 to 1.")]
        [Range(0, 1)] public float rimPeakMega = 0.5f;
        [Tooltip("Size in body pixels of the gather glow on the attack's landmark (crown tip, hands, blade or feet).")] public float gatherGlow = 200;
        [Tooltip("Size in body pixels of the spinning flake star on the crown tip or the hands.")] public float gatherStar = 120;
        [Tooltip("Strength of the gather glow while the marker is locked, before the attack fires, 0 to 1.")]
        [Range(0, 1)] public float lockGlow = 0.75f;
        [Tooltip("Pulses per second of the gather glow and the hilt glow while the marker is locked (1.91 is the telegraph's own 12 radians a second).")] public float lockPulse = 1.91f;
        [Tooltip("Colour of the gather glow, the hand glow and the hilt glow.")] public Color gatherColor = new Color(0.498f, 0.847f, 1f, 1f);
        [Tooltip("Light intensity of the gather glow and the hand glow (1 keeps the colour; above 1 blows out to white).")] public float gatherIntensity = 1f;
        [Tooltip("Size of the white core in the middle of the gather glow and the frost burst, as a share of the glow size.")]
        [Range(0, 1)] public float gatherCore = 0.3f;
        [Tooltip("Size in canvas pixels of the glow on the sword hilt while the marker is locked (the image drawn is 2.1 times this, as the glow fades from its middle).")]
        public float hiltGlow = 200;
        [Tooltip("Strength of the hilt glow at the top of its pulse, 0 to 1.")]
        [Range(0, 1)] public float hiltGlowAlpha = 0.8f;
        [Tooltip("Motes that drift up around the hilt while the marker is locked.")] public int hiltMotes = 6;
        [Tooltip("Size of a hilt mote in canvas pixels.")] public float hiltMoteSize = 18;
        [Tooltip("Canvas pixels the hilt motes spread to each side and climb over one drift.")] public Vector2 hiltMoteDrift = new Vector2(70, 150);

        [Header("Part 9: ice lance (strike)")]
        [Tooltip("Width at the base and length of the thrown lance in canvas pixels (a fat three-facet ice lance).")] public Vector2 lanceSize = new Vector2(90, 460);
        [Tooltip("y: length of the lance halo as a multiple of the lance length (the strike and the giant lance). x is no longer read: the halo width is lanceHaloW (times megaHaloScale for the giant lance).")] public Vector2 lanceHalo = new Vector2(3.4f, 1.15f);
        [Tooltip("Width of the cyan halo that shows behind the strike lance in canvas pixels (the glow image drawn is 2.1 times this); its length is the lance length times lanceHalo y.")] public float lanceHaloW = 220;
        [Tooltip("Colour of the strike lance halo.")] public Color lanceHaloColor = new Color(0.498f, 0.847f, 1f, 1f);
        [Tooltip("Strength of the strike lance halo in flight, 0 to 1.")]
        [Range(0, 1)] public float lanceHaloAlpha = 0.7f;
        [Tooltip("Light intensity of the lance halo (an added light, so it shows cyan over the dark board).")] public float lanceHaloIntensity = 1.5f;
        [Tooltip("Size in canvas pixels of each frost puff that trails the strike lance.")] public float lancePuffSize = 70;
        [Tooltip("Canvas pixels between the lance's tail and the first puff, and between one puff and the next.")] public float lancePuffGap = 55;
        [Tooltip("Seconds a lance puff stays before it has faded.")] public float lancePuffLife = 0.4f;
        [Tooltip("Strength of the strike lance frost puffs, 0 to 1.")]
        [Range(0, 1)] public float lancePuffAlpha = 0.7f;
        [Tooltip("Canvas y (from the bottom) that no thrown lance reaches above, so the lances stay under the boss name and hp bar (2240 is 160 px below the top).")]
        public float lanceCeiling = 2240;
        [Tooltip("Canvas pixels from the crown tip to where the lance hangs while it forms and turns to aim; x goes toward the target's side, so it hangs beside the helm and stays on screen.")] public Vector2 lanceFrom = new Vector2(110, 0);
        [Tooltip("Puffs of frost that trail behind the lance's tail in flight, drifting and fading as it goes.")] public int lanceWakePuffs = 4;
        [Tooltip("Ice spikes that burst out of the struck card (rooted 60 px below its top, so they stay off the board).")] public int strikeSpikes = 6;
        [Tooltip("Shortest and longest strike spike in canvas pixels.")] public Vector2 strikeSpikeLen = new Vector2(100, 170);
        [Tooltip("Width of a strike spike in canvas pixels.")] public float strikeSpikeW = 32;
        [Tooltip("Seconds the strike spikes stay before they melt away.")] public float strikeSpikeLife = 0.55f;
        [Tooltip("Size of the frost left on the struck card in canvas pixels.")] public Vector2 strikePatch = new Vector2(260, 190);

        [Header("Part 9: frost left on cards")]
        [Tooltip("Seconds a frost patch stays on a card.")] public float patchLife = 0.9f;
        [Tooltip("Strength of a frost patch, 0 to 1.")]
        [Range(0, 1)] public float patchAlpha = 0.5f;
        [Tooltip("Flakes that drift down from a frost patch.")] public int patchFlakes = 8;

        [Header("Part 9: frost cast")]
        [Tooltip("Seconds after the start that the cold bursts from the hands; the front then falls to the hero row and lands at the hit.")]
        public float frostCastAt = 0.16f;
        [Tooltip("Width and height of the falling frost front in canvas pixels (1020 wide spans x 30 to 1050, inside the screen edges).")] public Vector2 frostFront = new Vector2(1020, 220);
        [Tooltip("Canvas pixels the top and bottom of the frost front fade over.")] public float frostFrontSoft = 70;
        [Tooltip("Strength of the frost front while it crosses the board, 0 to 1.")]
        [Range(0, 1)] public float frostFrontAlpha = 0.5f;
        [Tooltip("Height in canvas pixels of the bright line along the code-drawn front's leading (lower) edge; 0 = none. Never drawn over the painted rime-front, which has its own ice edge.")] public float frostEdge = 0;
        [Tooltip("Colour of the frost front's leading edge.")] public Color frostEdgeColor = new Color(0.91f, 0.973f, 1f, 1f);
        [Tooltip("Flakes carried inside the falling front.")] public int frostFrontFlakes = 20;
        [Tooltip("Shortest and longest flake in the falling front, canvas pixels.")] public Vector2 frostFlakeSize = new Vector2(30, 46);
        [Tooltip("Sleet lines falling with the front (0: they read as vertical scratches; the flakes carry the front).")] public int frostFrontStreaks = 0;
        [Tooltip("Size in canvas pixels of the cold burst glow image on the hands when the frost is cast, in gatherColor at gatherIntensity; a white core gatherCore of this size sits in its middle.")] public float frostBurst = 420;
        [Tooltip("Small ice spikes on each hero card as the cold lands.")] public int frostCardSpikes = 2;
        [Tooltip("Shortest and longest card spike in canvas pixels.")] public Vector2 frostSpikeLen = new Vector2(60, 100);
        [Tooltip("Width and height of the rime glaze left along the card tops.")] public Vector2 rimeBand = new Vector2(1040, 140);
        [Tooltip("Seconds the rime glaze stays.")] public float rimeLife = 0.8f;
        [Tooltip("Strength of the rime glaze, 0 to 1.")]
        [Range(0, 1)] public float rimeAlpha = 0.45f;

        [Header("Part 9: slash")]
        [Tooltip("Width and height of the blade arc that forms above the boss.")] public Vector2 slashArc = new Vector2(580, 240);
        [Tooltip("Canvas pixels the blade arc sits above the boss centre.")] public float slashArcRise = 330;
        [Tooltip("Canvas y where the vertical smear starts, at the bottom of the boss panel.")] public float smearTop = 1500;
        [Tooltip("Width of the blade streak down the column in canvas pixels.")] public float smearWidth = 20;
        [Tooltip("Strength of the blade streak, 0 to 1 (painted, not light, so the gems read through it).")]
        [Range(0, 1)] public float smearBoardAlpha = 0.5f;
        [Tooltip("Seconds the blade streak takes to fade once it reaches the card; it runs down in 0.06 s, so 0.06 here gives a 0.12 s life.")] public float smearFade = 0.06f;
        [Tooltip("The diagonal cut across the hero: length and width in canvas px, and the light of its streak (at 1.5 and above it turns white).")] public Vector3 slashCut = new Vector3(600, 64, 1.4f);
        [Tooltip("Seconds the cut stays at full after the hit, before it thins out in 0.22 s. The white burst is gone by about 0.15 s.")] public float slashCutHold = 0.3f;
        [Tooltip("Size in canvas pixels of the impact glow image on the struck card.")] public float slashGlow = 260;
        [Tooltip("Highest strength of the impact glow on the struck card, 0 to 1 (painted in gatherColor, so the card stays readable).")]
        [Range(0, 1)] public float slashGlowAlpha = 0.3f;
        [Tooltip("Strength of the frost patch the slash leaves on the card, 0 to 1 (under patchAlpha, so the struck card stays readable).")]
        [Range(0, 1)] public float slashPatchAlpha = 0.3f;
        [Tooltip("Ice spikes that jut out of the cut on the card.")] public int slashSpikes = 5;
        [Tooltip("Shortest and longest slash spike in canvas pixels.")] public Vector2 slashSpikeLen = new Vector2(70, 130);
        [Tooltip("Seconds the frozen glaze down the column stays.")] public float columnGlazeLife = 0.6f;
        [Tooltip("Strength of the frozen glaze down the column, 0 to 1 (0, the default, draws none: it read as a white pillar).")]
        [Range(0, 1)] public float columnGlazeAlpha = 0f;
        [Tooltip("Width of the frozen glaze down the column in canvas pixels.")] public float columnGlazeW = 20;

        [Header("Part 9: sleet (sweep)")]
        [Tooltip("Canvas y of the middle of the sleet wall (the card row, below the board).")] public float sleetY = 1420;
        [Tooltip("Width and height of the sleet wall glow in canvas pixels.")] public Vector2 sleetWall = new Vector2(340, 520);
        [Tooltip("Sleet streaks in the wall.")] public int sleetStreaks = 24;
        [Tooltip("Ice needles flying flat at the front of the wall.")] public int sleetNeedles = 8;
        [Tooltip("Width and length of an ice needle in canvas pixels.")] public Vector2 sleetNeedle = new Vector2(26, 120);
        [Tooltip("Small ice spikes on each card as the wall passes.")] public int sleetCardSpikes = 2;
        [Tooltip("Width and height of the solid frost band that rides the front of the wall under the needles (height: the card row).")]
        public Vector2 sleetBand = new Vector2(140, 260);
        [Tooltip("Canvas y of the middle of the frost band (the middle of the card row).")] public float sleetBandY = 1420;
        [Tooltip("Canvas pixels the middle of the frost band sits ahead of the wall's centre (the bright edge is 110 ahead).")] public float sleetBandLead = 60;
        [Tooltip("Colour of the frost band.")] public Color sleetBandColor = new Color(0.812f, 0.937f, 1f, 1f);
        [Tooltip("Strength of the frost band, 0 to 1.")]
        [Range(0, 1)] public float sleetBandAlpha = 0.3f;

        [Header("Part 9: Whiteout")]
        [Tooltip("Width and length of the giant lance in canvas pixels (1.6 times the strike lance). Its halo is the strike halo at megaHaloScale.")] public Vector2 megaLanceSize = new Vector2(144, 736);
        [Tooltip("The giant lance's halo is the strike lance halo (colour, strength, intensity) scaled by this.")] public float megaHaloScale = 1.6f;
        [Tooltip("Canvas pixels from the crown tip to where the giant lance hangs while it forms; x goes toward the target's side.")] public Vector2 megaLanceFrom = new Vector2(170, -60);
        [Tooltip("Where the bright burst sits in the -fx painting, u from the left and v from the bottom.")] public Vector2 fxBurstUV = new Vector2(0.68f, 0.54f);
        [Tooltip("Width of the -fx blizzard as a multiple of the 1080 canvas width.")] public float fxScale = 1.1f;
        [Tooltip("Canvas pixels the blizzard starts away from its landing place, toward the upper right (mirrored for left targets).")]
        public Vector2 fxSlide = new Vector2(520, 700);
        [Tooltip("Strength of the blizzard as it arrives, 0 to 1.")]
        [Range(0, 1)] public float fxAlpha = 0.55f;
        [Tooltip("Strength of the blizzard on the hit, 0 to 1.")]
        [Range(0, 1)] public float fxPeak = 0.8f;
        [Tooltip("Seconds after the hit until the blizzard is gone (an even fade from its hit strength).")] public float fxFade = 0.3f;
        [Tooltip("Canvas pixels every border of the blizzard plate fades over, so no hard edge of the painting shows.")] public float fxFeather = 140;
        [Tooltip("Canvas y (from the bottom) under which the blizzard is held to fxCardCap, so the hero names and hp stay readable (570 is the card tops).")]
        public float fxCardY = 1490;
        [Tooltip("Across the -fx painting's width (0 left, 1 right, before any mirroring) the blizzard climbs from clear at x to full at y. Off while y is at or below x (the default): a mock-up showed a ramp wide enough to soften the storm line at about 0.56 also loses the loose shards on the left that make the plate read.")]
        public Vector2 fxRampU = new Vector2(0, 0);
        [Tooltip("Highest strength of the blizzard over the card row, 0 to 1.")]
        [Range(0, 1)] public float fxCardCap = 0.55f;
        [Tooltip("Strength of the white wash when the -fx blizzard plays (the code-body fallback keeps its own 0.6).")]
        [Range(0, 1)] public float washAlpha = 0.2f;
        [Tooltip("Canvas y (from the bottom) of the top of the white wash: 1640 is the bottom of the boss panel, so the HUD and boss bar keep their colours.")]
        public float washTop = 1500;
        [Tooltip("Canvas pixels the top of the white wash fades over.")] public float washSoft = 80;
        [Tooltip("Ice spikes that burst up from the feet of the hero the Whiteout hits, fanned 60 to 120 degrees.")] public int megaSpikes = 5;
        [Tooltip("Shortest and longest Whiteout spike in canvas pixels. From the feet (1412), 230 keeps the tips under the faces (1640 and up).")] public Vector2 megaSpikeLen = new Vector2(150, 230);
        [Tooltip("Width of a Whiteout spike in canvas pixels.")] public float megaSpikeW = 54;
        [Tooltip("Seconds the Whiteout spikes stay before they shatter.")] public float megaSpikeLife = 0.6f;
        [Tooltip("Width of the frost wake the giant lance leaves in canvas pixels.")] public float wakeWidth = 130;
        [Tooltip("Seconds the frost wake lingers after the hit.")] public float wakeLinger = 0.35f;
        [Tooltip("Strength of the frost wake over the board, 0 to 1.")]
        [Range(0, 1)] public float wakeAlpha = 0.4f;
        [Tooltip("Seconds of snowfall over the hero row after the hit.")] public float snowLife = 0.8f;
        [Tooltip("Flakes per second of that snowfall.")] public float snowRate = 60;

        [Header("Part 9: ice growing on cells")]
        [Tooltip("Crystals that grow one after another on each cell the ice takes.")] public int cellCrystals = 5;
        [Tooltip("Shortest and longest cell crystal in canvas pixels.")] public Vector2 cellCrystalLen = new Vector2(26, 42);
        [Tooltip("Canvas pixels from the cell centre down to the crystals' roots. 90 is the cell's lower rim, clear of the gem.")] public float cellCrystalRoot = 90;
        [Tooltip("Width of a cell crystal image in canvas pixels (the crystal itself fills about 80 percent at its base).")] public float cellCrystalW = 26;
        [Tooltip("Seconds between one crystal and the next on a cell.")] public float cellCrystalStep = 0.025f;
        [Tooltip("Seconds one crystal takes to grow; with the step, all of them have grown 4 steps plus this after the first starts.")] public float cellCrystalGrow = 0.1f;
        [Tooltip("Colour of the rim around each crystal.")] public Color cellCrystalEdge = new Color(0.498f, 0.847f, 1f, 1f);
        [Tooltip("Canvas pixels the cyan rim shows around each crystal.")] public float cellCrystalRim = 4;
        [Tooltip("Seconds a grown crystal stays before it fades into the ice tile.")] public float cellCrystalHold = 0.08f;
        [Tooltip("Seconds a crystal takes to fade.")] public float cellCrystalFade = 0.12f;
        [Tooltip("Strength of the crystals, 0 to 1.")]
        [Range(0, 1)] public float cellCrystalAlpha = 0.85f;

        [Header("Polish round 5: frost warning on the cells it will take")]
        [Tooltip("Colour of the frost outline on each cell a planned frost will ice (alpha is its peak strength).")] public Color frostMarkColour = new Color(0.75f, 0.94f, 1f, 0.95f);
        [Tooltip("Side of the outline square in canvas pixels (a cell is 200).")] public float frostMarkSize = 176;
        [Tooltip("Width of the outline lines in canvas pixels.")] public float frostMarkWidth = 6;
        [Tooltip("Dark edge drawn under the outline, so it reads on pale gems: extra width in canvas pixels each side.")] public float frostMarkEdge = 2;
        public Color frostMarkEdgeColour = new Color(0.04f, 0.1f, 0.18f, 0.7f);
        [Tooltip("Soft cold glow inside the outline (additive): peak strength, 0 to 1.")] [Range(0, 1)] public float frostMarkGlow = 0.22f;
        [Tooltip("Pulses per second of the outline, and how far it dims at the low point (0.3 = to 70%).")] public Vector2 frostMarkPulse = new Vector2(1.4f, 0.3f);
        [Tooltip("Seconds after the frost hits that an outlined cell the rules left free (to keep enough plays open) lets go.")] public float frostMarkLinger = 0.6f;

        [Header("Painted ice (15 Dec art)")]
        [Tooltip("Width and length of the strike's ice lance in canvas pixels. The painting is four times as long as it is wide.")] public Vector2 strikeLance = new Vector2(150, 600);
        [Tooltip("The painted rime-spike is this many times as long as the spike lengths above, which were set for drawn spikes.")] public float spikeArtLen = 1.35f;
        [Tooltip("Canvas pixels to each side a row of spikes grows along the ledge at the struck hero's feet.")] public float ledgeSpread = 80;
        [Tooltip("The painted rime-shard is this many times the size of the drawn shard it replaces (it has empty space round it).")] public float shardArtScale = 2f;
        [Tooltip("Light of the painted rime-burst.")] public float burstBright = 1.3f;
        [Tooltip("Size of the burst behind the hero the strike hits.")] public float strikeBurst = 430;
        [Tooltip("Size of the burst at the hands as the frost is cast.")] public float castBurst = 320;
        [Tooltip("Size of the burst behind the hero the Whiteout hits.")] public float megaBurst = 640;
        [Tooltip("Size of the burst as the Warden falls.")] public float dieBurst = 900;
        [Tooltip("Width and height of the painted sleet in the sweep, canvas pixels.")] public Vector2 stormSize = new Vector2(820, 520);
        [Tooltip("Light of the painted sleet.")] public float stormBright = 0.9f;
        [Tooltip("Strength of the sleet drawn over the figures as it passes (the copy behind them is at full).")] [Range(0, 1)] public float stormFrontAlpha = 0.12f;
        [Tooltip("The sweep's front: rime-front stood on end, its height on screen and its depth, canvas px, and its strength over the figures.")] public Vector2 sleetFront = new Vector2(500, 300);
        [Range(0, 1)] public float sleetFrontAlpha = 0.3f;
        [Tooltip("Degrees the front leans forward, its top ahead of its foot.")] public float sleetTilt = 14;
        [Tooltip("Painted ice spikes along the front: how many, the shortest and longest in canvas px, and their strength.")] public int sleetTeeth = 6;
        public Vector2 sleetTooth = new Vector2(130, 270);
        [Range(0, 1)] public float sleetToothAlpha = 0.95f;
        [Tooltip("Sideways px and degrees the Warden leans back before the sweep; it swings the other way, further, as the front comes in.")] public Vector2 sleetLean = new Vector2(36, 5);
        [Tooltip("How fast its streaks run ahead inside it: strip widths per second.")] public float stormScroll = 1.6f;
        [Tooltip("Painted ice pieces torn along at each hero as the sweep passes.")] public int sleetShards = 5;

        [Header("Breaking ice (flip-ice-shatter, over the painted ring)")]
        [Tooltip("Width against the ring, seconds, brightness.")] public Vector3 shatterFlip = new Vector3(0.95f, 0.7f, 1f);
        [Tooltip("Widest it is drawn, canvas pixels: twice its cell.")] public float shatterMost = 512;
        [Tooltip("Fast effects: it plays this share of its time.")] [Range(0.3f, 1)] public float flipFast = 0.7f;
        [Tooltip("Ring of ice that bursts out of the Warden when its mega is broken.")] public float breakBurst = 640;
        [Tooltip("Sleet behind the mega's lance: width, longest, strength.")] public Vector3 wakeTrail = new Vector3(150, 900, 0.6f);
    }
}
