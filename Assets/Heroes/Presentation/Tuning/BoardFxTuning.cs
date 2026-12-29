using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of BoardFx.cs. Defaults are the values the code used before part 8.</summary>
    public sealed class BoardFxTuning : TuningAsset
    {
        [Header("Gem motion")]
        [Tooltip("Fall acceleration in canvas pixels per second squared.")] public float gravity = 27400f;
        [Tooltip("Seconds a swapped gem slides, overshoot and settle included.")] public float swapTime = 0.15f;
        [Tooltip("Overshoot of the swap slide (Ease.OutBack strength; 0 = no overshoot, 1.7 = about 10% past the cell). Reduced motion slides without it.")] public float swapOvershoot = 1.5f;
        [Tooltip("Stretch along the slide at its fastest (0.1 = 10% longer, 5% thinner). Reduced motion: none.")] public float swapStretch = 0.1f;
        [Tooltip("Seconds a new gem grows in.")] public float bornTime = 0.16f;
        [Tooltip("Seconds of bounce after a gem lands.")] public float bounce = 0.08f;
        [Tooltip("Canvas pixels a gem starts above its cell per cell fallen.")] public float fallPerCell = 200f;
        [Tooltip("Canvas pixels of the landing bounce.")] public float bounceHeight = 14f;
        [Tooltip("Fall height in canvas pixels at which the bounce is full size.")] public float bounceFullAt = 400f;
        [Tooltip("Sideways stretch of the landing squash at its peak (0.2 = 20%), for a fall of bounceFullAt or more.")] public float squashX = 0.2f;
        [Tooltip("Height squash of the landing at its peak (0.24 = 24%), for a fall of bounceFullAt or more.")] public float squashY = 0.24f;
        [Tooltip("Start scale of a new gem.")] public float bornFrom = 1.3f;
        [Tooltip("Canvas y of the board top edge; refills grow in as they cross it.")] public float boardTop = 1082f;
        [Tooltip("Canvas pixels over which a refill grows in above the board top.")] public float edgeGrow = 140f;

        [Header("Gem motion, landing settle (part 9)")]
        [Tooltip("Seconds from the landing to the end of the first squash; the gem then stretches and settles.")] public float landQuarter = 0.05f;
        [Tooltip("How fast the squash and stretch wobble dies away, per second.")] public float landDecay = 9f;
        [Tooltip("Seconds the landing wobble lasts in all.")] public float settle = 0.24f;
        [Tooltip("Half a gem's height in canvas pixels; a squash pushes the gem down by this times the squash so it stays on the cell floor.")] public float gemHalf = 80f;
        [Tooltip("Height stretch of a falling gem at full speed (0.1 = 10%).")] public float fallStretch = 0.1f;
        [Tooltip("Fall speed in canvas pixels per second at which the stretch is full.")] public float fallStretchAt = 4500f;

        [Header("The gem under the finger")]
        [Tooltip("How much a touched or picked gem grows (0.1 = 10%), and seconds to get there.")] public float liftScale = 0.1f, liftTime = 0.045f;

        [Header("The swapped gem arrives, then the match bursts")]
        [Tooltip("Seconds the burst of a plain swap's match waits for the swapped gem to reach its cell (the slide gets there after about 45% of swapTime). The rules do not wait: the fall must still land inside their 0.33 s step, so it is cut short when it would not fit. 0 = burst at once. Fast effects shorten it.")] public float arrive = 0.07f;
        [Tooltip("Share of that with Fast effects.")] public float arriveFast = 0.6f;
        [Tooltip("Spare seconds kept between the last landing and the next rules step.")] public float landSpare = 0.02f;
        [Tooltip("Shortest flight of a match's light to its hero, seconds. It leaves with the burst and still lands when it always did.")] public float orbLeast = 0.15f;
        [Tooltip("A match pushes the gems beside it away: canvas pixels for a match of 3, 4, 5 and more. Reduced motion: none.")] public Vector3 push = new Vector3(9, 13, 17);
        [Tooltip("Seconds of that push, out and back, and the share of it spent going out.")] public Vector2 pushTime = new Vector2(0.18f, 0.25f);

        [Header("Falls have weight")]
        [Tooltip("Seconds the gems hang after the burst before they drop, and how much later each gem starts than the one under it. All of it is cut short when the last landing would miss the rules step.")] public float hang = 0.03f, stagger = 0.016f;
        [Tooltip("Landing squash after a fall of one cell and after a long one, against squashX and squashY (1 = as they are).")] public Vector2 landWeight = new Vector2(0.6f, 1.1f);
        [Tooltip("Fall in canvas pixels that counts as long.")] public float landLong = 600f;
        [Tooltip("The gem at rest under a landing one gives way: share of that landing's squash, and seconds. Reduced motion: none.")] public Vector2 give = new Vector2(0.45f, 0.14f);

        [Header("Idle hint (feel pass): the gems of a legal move shimmer after a pause")]
        [Tooltip("Idle seconds with the board free before the hint shows; 0 turns it off.")] public float hintDelay = 5f;
        [Tooltip("Seconds per shimmer: a soft swell in the first half, a rest in the second.")] public float hintPeriod = 1.3f;
        [Tooltip("How much the two gems swell at the top of a shimmer (0.06 = 6%). Reduced motion: no swell, the glow only.")] public float hintScale = 0.06f;
        [Tooltip("The light over the two gems: peak alpha, brightness (added), how far its colour leans to white, and size in canvas px (the gem is 176).")] public float hintAlpha = 0.4f, hintBright = 1.2f, hintWhite = 0.5f, hintSize = 176f;

        [Header("Failed swap (part 9)")]
        [Tooltip("Seconds the two gems lunge at each other.")] public float failOut = 0.07f;
        [Tooltip("Share of a cell each gem lunges toward the other (0.28 = 56 px).")] public float failLunge = 0.26f;
        [Tooltip("Seconds of the shake back after the lunge (lunge plus shake stay under 0.35 s).")] public float failBack = 0.25f;
        [Tooltip("Shake back swings per second: high enough to read as a short buzz, not a wobble.")] public float failHz = 11f;
        [Tooltip("How fast the shake back dies away, per second.")] public float failDecay = 9f;
        [Tooltip("Canvas px of a sideways buzz across the swap line while the gems shake back (a no). Reduced motion: none.")] public float failBuzz = 7f;
        [Tooltip("Buzz swings per second.")] public float failBuzzHz = 26f;
        [Tooltip("Squash along the swap line when the gems bump (0.22 = 22%).")] public float failSquash = 0.22f;
        [Tooltip("Colour of the red bump disc and ring, drawn over the gems (not added), so it stays red.")] public Color failGlow = new Color(1f, 0.3f, 0.25f);
        [Tooltip("Red bump disc between the two cells: size in canvas pixels, seconds, HDR boost of the alpha-blended colour (1 = as is).")] public float failGlowSize = 200, failGlowLife = 0.22f, failGlowBright = 1f;
        [Tooltip("Peak alpha of the red bump disc.")] public float failGlowAlpha = 0.7f;
        [Tooltip("Thin red ring from the bump: start and end radius in canvas pixels, line width, seconds, peak alpha.")] public float failRingFrom = 120, failRingTo = 200, failRingWidth = 6, failRingLife = 0.2f, failRingAlpha = 1f;

        [Header("New special: light gathers, then it slams in (part 9, HTML fxC_born)")]
        [Tooltip("Seconds the matched gems' light takes to pull into the new special's cell.")] public float gather = 0.12f;
        [Tooltip("Scale of the new special while the light gathers, at the start and at the end.")] public float gatherFrom = 0.45f, gatherTo = 0.8f;
        public float gatherMoteWidth = 84, gatherMoteBright = 3.4f;
        public int gatherTrail = 6;
        [Tooltip("Glow at the new special's cell while the light gathers: start and end size in canvas pixels.")] public float gatherGlowFrom = 120, gatherGlowTo = 380;
        [Tooltip("Brightness of the gather glow, in the special's own colour. Above about 1.5 it clips to white.")] public float gatherGlowBright = 1f;
        [Tooltip("Seconds the slam takes to settle from slamFrom to full size.")] public float slamTime = 0.16f;
        [Tooltip("Scale the new special slams in from.")] public float slamFrom = 1.45f;
        [Tooltip("Overshoot of the slam as it settles (Ease.OutBack strength; was 1.2). Higher snaps harder. Reduced motion: none.")] public float slamOvershoot = 2.2f;
        public float slamFlashLife = 0.16f, slamFlashBright = 1.2f;
        [Tooltip("Size of the white flash of the special's shape in canvas pixels (the gem is 176).")] public float slamFlashSize = 176;
        [Tooltip("Seconds the gather glow takes to fade once the special has slammed in.")] public float gatherGlowFade = 0.08f;
        [Tooltip("Size of the copy of the new special drawn over the board effects while it gathers and slams (the gem is 176).")] public float specialSize = 176;
        [Tooltip("Sort steps above the board effects layer for that copy, so no pop ghost, glow or ring covers the special.")] public int specialSort = 1;
        public float slamRingFrom = 50, slamRingTo = 150, slamRingLife = 0.28f, slamRingBright = 3.4f;
        public int prismSparks = 8;
        public float prismSparkSpeed = 900, prismSparkRadius = 30;
        [Tooltip("How soon the sparks come to rest: they get about speed / this px far.")] public float prismSettle = 3;
        [Tooltip("Shake tier at the slam of a blast gem and of a prism (HTML S1 and S2).")] public int blastSlamShake = 1, prismSlamShake = 2;

        [Tooltip("Painted burst as a new special slams in (gold sun-flare for a blast gem, the gem's light for a prism): canvas px across, seconds, brightness.")] public Vector3 slamBurst = new Vector3(380, 0.32f, 1.2f);

        [Header("New gem (born)")]
        public Color bornColour = new Color(1f, 0.6f, 0.3f);
        public Color bornGlint = new Color(0.8f, 0.9f, 1f);
        public float bornGlowSize = 260, bornGlowLife = 0.25f, bornGlowBright = 1.5f;

        [Header("Pop ghost")]
        public float popSize = 176;
        public float popLife = 0.22f;
        public float popBright = 1.6f;
        [Tooltip("Extra scale the ghost swells by (0.35 = 35%).")] public float popSwell = 0.35f;
        [Tooltip("How far the ghost lightens towards white (0 to 1). Keep it low so a popped gem keeps its colour.")] public float popWhite = 0.25f;
        public float popGlowSize = 220, popGlowLife = 0.2f, popGlowBright = 2.2f;
        public int popSparks = 6;
        [Tooltip("How soon a popped cell's sparks come to rest: they get about speed / this px far.")] public float popSettle = 3;
        public float sparkSpeedMin = 250, sparkSpeedMax = 700, sparkSizeMin = 8, sparkSizeMax = 16, sparkGravity = 1200;

        [Header("Plain match, blast, spell")]
        public float matchRingFrom = 60, matchRingTo = 200, matchRingStep = 40, matchRingLife = 0.3f, matchRingBright = 2.5f;
        public float bigRingFrom = 40, bigRingTo = 320, bigRingLife = 0.36f, bigRingBright = 3f, bigRingDelay = 0.05f;
        public Color blastGlow = new Color(1f, 0.8f, 0.5f);
        public float blastGlowSize = 420, blastGlowLife = 0.25f, blastGlowBright = 3f;
        public Color blastRing = new Color(1f, 0.7f, 0.4f);
        public float blastRingFrom = 40, blastRingTo = 420, blastRingLife = 0.35f, blastRingBright = 3f;
        [Tooltip("Canvas pixels of distance that delay a blast pop by one second.")] public float blastReach = 2400f;
        public float blastSparks = 0.6f;
        public float spellGlowSize = 300, spellGlowLife = 0.35f, spellGlowBright = 3f, spellGlowStep = 0.03f;

        [Header("Fusion")]
        [Tooltip("Seconds the two specials take to pull together.")] public float fusePull = 0.16f;
        public float fuseSize = 168, fuseLine = 7;
        [Tooltip("Length of the cross as a share of the square.")] public float fuseCross = 0.7f;
        [Tooltip("Share of the pull where the move ends and the fade starts.")] public float fuseSplit = 0.75f;
        public float fuseShrink = 0.25f, fuseAlpha = 0.9f, fuseBright = 2.2f;
        public float fuseGlowSize = 520, fuseGlowLife = 0.28f, fuseGlowBright = 3.2f;
        public float fuseRingFrom = 40, fuseRingTo = 360, fuseRingLife = 0.3f, fuseRingBright = 3f;
        public Color fuseGlint = new Color(0.85f, 0.92f, 1f);
        [Tooltip("Seconds after the fusion before its name appears.")] public float fuseNameDelay = 0.12f;
        public Vector2 fuseNameOffset = new Vector2(0, 110);
        public float fuseNameSize = 56, fuseNameLife = 1.0f;

        [Header("Shuffle and thaw")]
        public float shuffleGlowSize = 160, shuffleGlowLife = 0.25f, shuffleGlowBright = 1.8f, shuffleStep = 0.02f;
        public Color thawShard = new Color(0.8f, 0.95f, 1f);
        public int thawCount = 8;
        public float thawSizeMin = 12, thawSizeMax = 26;
        [Tooltip("Painted ice shards (FxArt rime-shard) on thaw and frost landing are this many times the drawn shard size: a painting has empty space round it.")] public float artShardScale = 2.2f;

        [Tooltip("Ink fill of the one-frame flash when a spike goes off (0 to 1). It was the kit's 0.95: a frame of solid green with the board and heroes gone.")] [Range(0, 1)] public float boomFrameFill = 0.3f;

        [Header("Frost crystal")]
        public Color frostColour = new Color(0.75f, 0.92f, 1f);
        [Tooltip("Longest flight in seconds.")] public float frostTravel = 0.22f;
        public float frostBoltWidth = 70, frostBoltBright = 3f;
        public float frostRingFrom = 30, frostRingTo = 140, frostRingLife = 0.25f, frostRingBright = 2.5f;
        public int frostShards = 8;
        public float frostSizeMin = 10, frostSizeMax = 22;

        [Header("Boss pieces, colours")]
        public Color spikeColour = new Color(1f, 0.3f, 0.3f);
        public Color shellColour = new Color(0.95f, 0.82f, 0.5f);
        public Color lockColour = new Color(0.7f, 0.82f, 1f);
        public Color eyeColour = new Color(0.82f, 0.5f, 1f);

        [Header("Boss pieces, flight and place")]
        public float flightMoteWidth = 110, flightArc = 180;
        public float flightMoteBright = 1.4f;
        [Tooltip("Bark chips that jump when a spike or a shell lands.")] public int placeChips = 4;
        public float placeGlowSize = 260, placeGlowLife = 0.28f, placeGlowBright = 1.2f;
        [Tooltip("How far the glow colour leans to the boss accent (0 to 1).")] public float placeAccent = 0.4f;
        public int placeGlints = 6;
        public float placeGlintRadius = 50, placeGlintSpeed = 220;

        [Header("Boss pieces, dent")]
        public int dentChips = 4;

        [Header("Boss pieces, crack")]
        [Tooltip("Bark chips thrown when a shell breaks.")] public int crackChips = 9;
        [Tooltip("Colour of the chips without the painting; their size and speed, smallest and largest, canvas px; and how much larger the painted splinter is drawn (it has empty space round it).")] public Color barkChip = new Color(0.36f, 0.25f, 0.15f);
        public Vector2 barkChipSize = new Vector2(20, 38), barkChipSpeed = new Vector2(220, 620);
        public float barkArtScale = 2.1f;
        public Vector2 crackMoteTo = new Vector2(0, 80);
        public float crackMoteLife = 0.42f, crackMoteWidth = 56, crackMoteGap = 0.09f;
        public int crackMotes = 2;
        public float crackGlowCard = 0.5f;
        [Tooltip("The two big pieces a shell breaks into: size in canvas px and seconds.")] public float shellSize = 190, shellLife = 0.45f;

        [Header("Boss pieces, clear")]
        public int clearGlints = 10;
        public float clearGlintRadius = 40, clearGlintSpeed = 300;
        public float clearGlowSize = 320, clearGlowLife = 0.3f, clearGlowBright = 2.8f;
        public float lockRingFrom = 30, lockRingTo = 190, lockRingLife = 0.28f, lockRingBright = 2.6f;
        public int lockShards = 8;
        public float lockSizeMin = 8, lockSizeMax = 18;
        public Color shackle = new Color(1f, 0.82f, 0.29f);
        public float shackleLife = 0.42f, shackleWidth = 7f;
        public float otherRingFrom = 120, otherRingTo = 40, otherRingLife = 0.3f, otherRingBright = 2.6f;
        public Color lidColour = new Color(0.835f, 0.549f, 1f);
        public float lidLife = 0.36f, lidWidth = 5f;

        [Header("Boss pieces, defuse")]
        public float defuseRingFrom = 180, defuseRingTo = 30, defuseRingLife = 0.26f, defuseRingBright = 3f;
        public Color defuseLine = new Color(1f, 0.48f, 0.48f);
        public float defuseLineLife = 0.36f, defuseLineWidth = 5f;
        public Color defuseBadge = new Color(0.69f, 0.094f, 0.094f);
        public Color defuseShard = new Color(0.604f, 0.627f, 0.69f);
        public int defuseShards = 6;
        public float defuseSizeMin = 8, defuseSizeMax = 14, defuseSpeed = 500;

        [Header("Boss pieces, free and default")]
        public float freeRingFrom = 40, freeRingTo = 190, freeRingLife = 0.3f, freeRingBright = 2.6f;
        public float freeGlowSize = 260, freeGlowLife = 0.25f, freeGlowBright = 2.4f, freeStep = 0.02f;
        public float defaultRingFrom = 30, defaultRingTo = 150, defaultRingLife = 0.3f, defaultRingBright = 2.5f;

        [Header("Spike boom")]
        public float boomGlowSize = 400, boomGlowLife = 0.3f, boomGlowBright = 3f, boomGlowDelay = 0.3f;
        public float boomCoreSize = 150, boomCoreLife = 0.14f, boomCoreBright = 4f;
        [Tooltip("Seconds the spike flares before the spear runs.")] public float boomFlare = 0.1f;
        [Tooltip("Seconds the spear takes up the column.")] public float boomRun = 0.12f;
        [Tooltip("Height of the painted thorn that flies up the column when a spike goes off, and of the one that flies in when it is placed, canvas px.")] public float boomThorn = 230, flightThorn = 170;
        public float boomZig = 22f, boomStreakWidth = 18, boomStreakLife = 0.2f;
        public float boomRingFrom = 30, boomRingTo = 220, boomRingLife = 0.3f, boomRingBright = 3f;
        public int boomSparks = 14;
        public float boomSparkSpeed = 900;
        [Tooltip("How soon the sparks on the struck hero come to rest: they get about speed / this px far.")] public float boomSettle = 3;
        public float boomCardGlow = 0.8f;
        public Color boomFrameDark = new Color(0.18f, 0.03f, 0.03f);

        [Header("Embers (Cinder Swarm board pieces)")]
        [Tooltip("Ember colour: the flight mote, rings and the fallback coal.")] public Color emberColour = new Color(1f, 0.48f, 0.16f);
        [Tooltip("Size of the ember coal on its cell (painted ember-coal cell 0), canvas px.")] public float emberCoalSize = 120;
        [Tooltip("Glow behind the coal: size, canvas px, and alpha low and high (it breathes).")] public Vector3 emberGlow = new Vector3(170, 0.35f, 0.7f);
        [Tooltip("Countdown badge: offset from the cell centre and dot size, canvas px.")] public Vector3 emberBadge = new Vector3(48, 48, 46);
        [Tooltip("Font size of the countdown number on the badge.")] public float emberBadgeFont = 28;
        [Tooltip("Badge colour, and when the ember burns next move.")] public Color emberBadgeColour = new Color(0.62f, 0.2f, 0.04f);
        public Color emberBadgeUrgent = new Color(0.9f, 0.14f, 0.05f);
        [Tooltip("Ember boom: size of the painted burst on the cell and on the hero, canvas px.")] public Vector2 emberBurst = new Vector2(220, 300);

        [Header("Root shells (Colossus root slam)")]
        [Tooltip("Size of the grove-thorn clump that grows into a root shell's cell, canvas px.")] public Vector2 rootThorn = new Vector2(110, 200);
        [Tooltip("Seconds the thorns take to grow, and to fade once the shell outline shows.")] public Vector2 rootThornTime = new Vector2(0.3f, 0.5f);

        [Header("Specials waiting their turn (primed)")]
        [Tooltip("Ring size as a share of the cell (1.1 = a little bigger than the gem's cell).")] public float primedRing = 1.1f;
        [Tooltip("Ring alpha low and high, and pulses per second.")] public Vector3 primedPulse = new Vector3(0.5f, 1f, 3f);
        [Tooltip("Order number: font size and offset from the cell centre, canvas px.")] public Vector3 primedNumber = new Vector3(34, -60, 60);
        [Tooltip("Seconds of the white flare when a waiting special fires.")] public float primedFlare = 0.1f;

        [Header("Chill (Rime Warden: one gem frosts on a quiet move)")]
        [Tooltip("The rime in the four corners of a chilled cell: seconds it lasts, size of each bloom, and its distance from the cell centre along x and y, canvas px.")] public Vector3 chillRime = new Vector3(0.4f, 84, 78);
        [Tooltip("Font size of the small Chill tag over the cell.")] public float chillTagSize = 30;

        [Header("A swap held under the finger (Show what a swap does)")]
        [Tooltip("Seconds the two gems take to slide to each other's cells.")] public float aimTime = 0.1f;
        [Range(0, 1), Tooltip("How far they lean when the swap makes no match.")] public float aimLean = 0.35f;
        [Tooltip("Peak alpha of the glow on the gems that would match.")] public float aimGlow = 0.45f;
        [Tooltip("Glow beats per second.")] public float aimPulse = 1.6f;

        [Header("Landing preview: where the gems on the board will lie")]
        [Tooltip("Seconds a swap is held before they show, and seconds they take to glide there.")] public float landDelay = 0.12f;
        public float landTime = 0.28f;
        [Range(0, 1), Tooltip("How solid the gems are, and their size next to the real ones.")] public float landAlpha = 0.7f;
        public float landScale = 0.82f;
        [Tooltip("A blast or prism the match makes: its size next to a real one, how much it pulses, and how fast.")] public Vector3 landNew = new Vector3(0.96f, 0.06f, 7f);
        [Range(0, 1), Tooltip("How dark the square under each is, and its size in canvas px (a cell is 200).")] public float landDim = 0.72f;
        public float landDimSize = 176;
    }
}
