using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Look and timing numbers of HeroesFx.cs, the effects director. Defaults are the values the code used before part 8.
    /// Hold lengths that the rules or the cutscene count stay in code.
    /// </summary>
    public sealed class HeroesFxTuning : TuningAsset
    {
        [Header("Card hit")]
        [Tooltip("Canvas pixels a card shoves for a light, normal and heavy hit.")] public Vector3 shovePx = new Vector3(8, 16, 26);
        [Tooltip("Seconds the whole shove lasts: out in shoveIn, then a squared fall back (heroes.html: 300 ms).")] public float shoveTime = 0.3f;
        [Tooltip("Degrees a card tilts on a heavy hit.")] public float tiltDeg = 4;
        [Tooltip("Seconds of white flash for a normal and a heavy hit (light hits do not flash).")] public Vector2 flashTime = new Vector2(1 / 60f, 2 / 60f);
        [Tooltip("Seconds of red tint for a light, normal and heavy hit.")] public Vector3 tintTime = new Vector3(0.12f, 0.2f, 0.3f);
        [Tooltip("Shards thrown for a normal and a heavy hit.")] public Vector2Int shards = new Vector2Int(6, 10);
        [Tooltip("How far the shard colour leans to white (0 to 1).")] public float shardWhite = 0.4f;
        [Tooltip("Degrees the shards spread round the hit direction. Narrow, so they stay on the struck card.")] public float shardArc = 50;
        [Tooltip("Shard speed range, canvas px per second. With shardLife this keeps them inside the card (about 80 px sideways at most).")] public Vector2 shardSpeed = new Vector2(150, 300);
        [Tooltip("Shard life range, seconds.")] public Vector2 shardLife = new Vector2(0.25f, 0.4f);
        [Tooltip("Shard size range, canvas px.")] public Vector2 shardSize = new Vector2(12, 16);
        [Tooltip("Shard fall, canvas px per second squared.")] public float shardGravity = 600;
        [Tooltip("Glow size for a normal and a heavy hit. Kept small enough that, from hitGlowLift over the card top, it does not light the hero name.")] public Vector2 hitGlowSize = new Vector2(220, 300);
        public float hitGlowWhite = 0.5f, hitGlowLife = 0.18f, hitGlowBright = 1.5f;
        [Tooltip("Canvas pixels above CardTop where the hit glow sits: above the head, where the hit comes from. It was -130, right on the face.")] public float hitGlowLift = 80;
        [Tooltip("Seconds of border glow that read as full.")] public float borderGlowFull = 0.5f;

        [Header("Card hit, part 9 (heroes.html fxB_cardPose)")]
        [Tooltip("Seconds the shove takes to reach full size. This part runs on real time, so a hit-stop holds the card at full shove.")] public float shoveIn = 0.05f;
        [Tooltip("Shove and tilt are multiplied by this when a shield took part of the hit.")] [Range(0, 1)] public float shieldShove = 0.5f;
        [Tooltip("Seconds the white flash fades after its full frames.")] public float flashFade = 0.08f;
        [Tooltip("White amount at the start of the flash fade.")] [Range(0, 1)] public float flashFadeFrom = 0.6f;
        [Tooltip("Seconds a heavy hit's crack stays on the card.")] public float crackLife = 0.4f;
        [Tooltip("Seconds the crack takes to run from the top of the card to the bottom.")] public float crackGrow = 0.08f;
        [Tooltip("Canvas pixels: width of the dark crack core, and of the light edge drawn behind it (1 px shows each side).")] public Vector2 crackWidth = new Vector2(4, 6);
        [Tooltip("Light edge of the crack; alpha is its opacity.")] public Color crackColour = new Color(1f, 0.89f, 0.85f, 0.7f);
        [Tooltip("Dark core of the crack.")] public Color crackDark = new Color(0.15f, 0.1f, 0.1f, 1f);
        [Tooltip("Canvas pixels under the card top where the crack starts, below the name and hp bar.")] public float crackTopInset = 60;
        [Tooltip("On: a hit also washes the whole card white (CardFlash, the HUD's flash overlay), which hides the name and hp. Off: the hit mark below shows on the portrait and the card edge only.")] public bool cardFlashWhole = false;

        [Header("Card hit mark (part 9 round 3: portrait flash and red edge instead of a whole-card wash)")]
        [Header("Status plate (polish round 5): SILENCED and the like on a small plate on the hero's name strip, off the face")]
        [Tooltip("Width and height of the plate in canvas pixels.")] public Vector2 statusPlateSize = new Vector2(150, 34);
        [Tooltip("Canvas pixels from the centre of the hero's name row to the plate's centre.")] public Vector2 statusPlateOffset = new Vector2(0, 0);
        [Tooltip("Font size of the word on the plate.")] public float statusPlateFont = 24;
        [Tooltip("Fill of the plate; alpha is its opacity.")] public Color statusPlateColour = new Color(0.07f, 0.05f, 0.09f, 0.92f);
        [Tooltip("Canvas pixels of the coloured edge round the plate (in the word's colour).")] public float statusPlateEdge = 2;
        [Tooltip("Outline colour of the word on the plate.")] public Color statusPlateOutline = new Color(0.06f, 0.03f, 0.06f, 1f);

        [Header("Board action lines (veil, root slam, frost): a short stamp naming what the boss did to the board")]
        [Tooltip("Where the line shows, canvas px: over the board's top rows, clear of the heroes and the intent box.")] public Vector2 boardLineAt = new Vector2(540, 980);
        public Color boardLineColour = new Color(1f, 0.92f, 0.8f);
        public float boardLineSize = 46;
        [Tooltip("Seconds the line stays.")] public float boardLineLife = 1.4f;
        [Tooltip("On: a hit also draws the old card box (red edge round the body rect and a white portrait rect). Off: the hero's figure flashes white and takes a red tint instead.")] public bool hitMarkBox = false;
        [Tooltip("Red rim drawn behind the struck hero's figure (its silhouette, a little bigger, additive) for the hit's tintTime; alpha is its peak opacity.")] public Color hitTintColour = new Color(1f, 0.353f, 0.29f, 0.8f);
        [Tooltip("Seconds the hit mark lasts (normal and heavy hits).")] public float hitMarkLife = 0.12f;
        [Tooltip("Colour flash laid over a struck hero's figure (additive); alpha is its strength, capped at HeroesFx.FigureCoverMax (0.25).")] public Color hitFigureFlash = new Color(1f, 0.6f, 0.5f, 0.22f);
        [Tooltip("Seconds the colour flash on a struck figure lasts, capped at HeroesFx.FigureFlashMaxLife (0.095).")] public float hitFigureFlashLife = 0.08f;
        [Tooltip("BossView.Land: the glow where a boss hit lands, lifted this many canvas pixels above the card top so it sits over the head, not the face.")] public float landGlowLift = 90;
        [Tooltip("BossView.Land glow: size for a normal and a heavy hit (was 320 and 520 on the card top), and brightness (was 3).")] public Vector3 landGlow = new Vector3(260, 380, 2f);
        [Tooltip("Share of hitMarkLife at full strength before it fades.")] [Range(0, 1)] public float hitMarkHold = 0.6f;
        [Tooltip("Colour of the flash over the portrait rect (flareOffset, flareSize); alpha is its opacity. Skipped with Reduced motion.")] public Color hitFlashColour = new Color(1f, 1f, 1f, 0.3f);
        [Tooltip("Colour of the border drawn just inside the card edge; alpha is its opacity.")] public Color hitBorderColour = new Color(1f, 0.3f, 0.3f, 0.9f);
        [Tooltip("Canvas pixels wide the red hit border is.")] public float hitBorderWidth = 6;
        [Tooltip("How far the crack zigzags sideways, as a share of the card width.")] public float crackWander = 0.42f;

        [Header("Downed card pose")]
        [Tooltip("Degrees a downed card leans. heroes.html uses 8 on a square card; the tall Unity card would then cover its neighbours' corners.")] public float downTilt = 3;
        [Tooltip("Canvas pixels a downed card drops.")] public float downDrop = 17;
        [Tooltip("Seconds a card takes to fall into the down pose, and to stand up again.")] public float downPoseTime = 0.3f;

        [Header("Match orbs: gems to the hero card")]
        [Tooltip("Off: match hits fly straight from the gems to the boss, as before part 9.")] public bool orbViaCard = true;
        [Tooltip("Seconds after the match before the orbs leave the gems.")] public float orbDelay = 0.03f;
        [Tooltip("Seconds the orbs fly from the gems to the card (heroes.html: 300 ms).")] public float orbToCard = 0.3f;
        [Tooltip("Seconds the bolt flies from the card to the boss (heroes.html: 180 ms).")] public float cardToBoss = 0.18f;
        [Tooltip("Canvas pixels from the card centre where the orbs land (the portrait).")] public Vector2 orbCardOffset = new Vector2(0, -50);
        [Tooltip("The one painted shot a match sends to its hero: size for a match of 3, of 4, of 5 and more.")] public Vector3 shotSize = new Vector3(110, 135, 165);
        [Tooltip("The shot from the hero to the boss: size for a small and for a big hit.")] public Vector2 shotBoss = new Vector2(120, 175);
        [Tooltip("Painted streak behind a shot: length and width as a multiple of the shot's size, brightness and alpha.")] public Vector2 shotTail = new Vector2(2.6f, 0.62f);
        public float shotTailBright = 1.4f;
        [Range(0, 1)] public float shotTailAlpha = 0.9f;
        [Tooltip("Small pieces chasing a shot (one per further gem of the match): the most of them, their size against the shot's, and how far behind each flies (share of the flight).")] public int shotBitsMax = 4;
        [Range(0, 1)] public float shotBitSize = 0.5f, shotBitLag = 0.07f;
        [Tooltip("Orb colour for a hero who is down.")] public Color orbDeadColour = new Color(0.53f, 0.58f, 0.67f);

        [Header("Card pulse when the orbs land")]
        [Tooltip("Seconds of the scale bump CardScale reports.")] public float pulseTime = 0.22f;
        [Tooltip("Scale bump for a match of 3, 4 and 5 or more (0.04 = 4%).")] public Vector3 pulseScale = new Vector3(0.04f, 0.06f, 0.08f);
        [Tooltip("Glow size at the landing point for a match of 3, 4 and 5 or more.")] public Vector3 pulseGlowSize = new Vector3(200, 240, 280);
        public float pulseGlowLife = 0.24f, pulseGlowBright = 1.4f;
        [Tooltip("Seconds of card border glow on landing.")] public float pulseBorder = 0.35f;
        [Tooltip("Sparks thrown on landing. They start within landSparkRadius of the portrait centre and move at most landSparkSpeed.y times landSparkLife.y, so they stay inside the card.")] public int landSparks = 6;
        [Tooltip("Canvas pixels: spark size.")] public float landSparkSize = 12;
        public float landSparkRadius = 30;
        [Tooltip("Spark speed range, canvas px per second.")] public Vector2 landSparkSpeed = new Vector2(40, 120);
        [Tooltip("Spark life range, seconds.")] public Vector2 landSparkLife = new Vector2(0.25f, 0.35f);
        [Tooltip("Seconds of flare over the portrait for matches of 5 and up.")] public float pulseFlareLife = 0.42f;
        [Tooltip("Alpha of the portrait flare at its start.")] [Range(0, 1)] public float pulseFlareFrom = 0.35f;
        [Tooltip("Canvas pixels from the card centre to the portrait centre, where the flare sits.")] public Vector2 flareOffset = new Vector2(0, -48);
        [Tooltip("Canvas pixels: the portrait rect the flare covers.")] public Vector2 flareSize = new Vector2(176, 186);
        [Tooltip("How far the flare colour leans from the hero colour to white (0 to 1).")] [Range(0, 1)] public float flareWhite = 0.5f;
        [Tooltip("Feel pass, ready burst: seconds the white glint takes along the charge row, its size (canvas px) and brightness.")] public float readyGlintRun = 0.14f;
        public Vector2 readyGlintSize = new Vector2(90, 60);
        public float readyGlintBright = 2.2f;
        [Tooltip("Ready burst: the row flare's size (canvas px), seconds and brightness.")] public Vector3 readyRowGlow = new Vector3(260, 0.26f, 1.6f);
        [Tooltip("Ready burst: sparks off the charge row, and their speed range (px per second).")] public int readySparks = 12;
        public Vector2 readySparkSpeed = new Vector2(160, 420);
        [Tooltip("How soon they come to rest: they get about speed / this px far.")] public float readySettle = 1.5f;
        [Tooltip("Ready burst: seconds of the rim glow behind the figure (it was a flash over it) and its peak alpha.")] public Vector2 readyFigureFlash = new Vector2(0.3f, 0.6f);
        [Tooltip("Feel pass: the hero's figure pulses (an added light silhouette over it) as the orbs land: peak alpha for a match of 3 and of 4. A match of 5 has the flare instead.")] public Vector2 figurePulse = new Vector2(0.18f, 0.25f);
        [Tooltip("Seconds of that figure pulse, how far its colour leans to white (0 to 1), and its brightness.")] public Vector3 figurePulseLook = new Vector3(0.24f, 0.35f, 1.1f);

        [Header("Chain feel (heroes.html fxC_chain)")]
        [Tooltip("Shake tier for chain 2 and 3, and for chain 4 and up.")] public Vector2Int chainShake = new Vector2Int(1, 2);
        [Tooltip("Chain step from which the chain also hit-stops H1.")] public int chainStopFrom = 4;

        [Header("Hit timing")]
        [Tooltip("Seconds between neighbouring cards when a sweep hits the team.")] public float sweepStagger = 0.045f;
        [Tooltip("The same for a boss's Sweep attack, which every boss draws as one tall painted front crossing the row at this pace: five heroes in 0.32 s, slow enough to see it pass each one. sweepStagger stays for drains and megas.")] public float sweepStep = 0.08f;
        [Tooltip("Seconds the team bars wait after a sweep or drain lands, and after a single hit.")] public Vector2 holdAfter = new Vector2(0.25f, 0.05f);
        [Tooltip("Seconds a hit on a card that is not the target lands later (guard).")] public float guardLag = 0.05f;
        [Tooltip("Ribbons that rise over a healed hero's card (flip-heal-rise): width, seconds (0: its own 0.8 s), light, and px up from the card's middle.")] public Vector4 healRise = new Vector4(240, 0, 1.2f, 10);
        [Tooltip("Seconds round a healer's own heal-bloom on a card (before it starts, after it starts) when the plain heal ribbons stay off that card.")] public Vector2 healRiseQuiet = new Vector2(0.5f, 2.5f);
        [Tooltip("A hit that uses up a hero's last shield breaks it (flip-shield-break): width, seconds with Fast effects (its own 0.8 s otherwise), light, and px up from the body's middle.")] public Vector4 shieldBreak = new Vector4(260, 0.5f, 1.3f, 20);
        [Tooltip("Seconds after the attack lands that a cutscene still counts the beat as busy.")] public float beatFollow = 0.15f;

        [Header("Boss hit orb")]
        public float orbTravel = 0.32f;
        public Vector2 orbJitterX = new Vector2(-80, 80), orbJitterY = new Vector2(-40, 60);
        public float orbArc = 160;
        [Tooltip("Hero coloured glow where the bolt lands on the boss, canvas px, for a big and a small hit.")] public float orbGlowBig = 320, orbGlowSmall = 240, orbGlowLife = 0.2f, orbGlowBright = 1.2f;
        public int orbSparksBig = 24, orbSparksSmall = 10;
        public int bigShake = 2;
        [Tooltip("Sideways spread of a hit number that has no match orb, canvas pixels each way.")] public float plainJitter = 60;

        [Header("Frost")]
        [Tooltip("Seconds after the attack lands before the first crystal lands.")] public float frostLead = 0.12f;
        [Tooltip("Seconds between crystals.")] public float frostStep = 0.06f;

        [Header("Guard, ready, revive and other card rings")]
        public float guardGlow = 0.6f, guardRingFrom = 30, guardRingTo = 160, guardRingLife = 0.3f, guardRingBright = 2.5f;
        public Color teamupColour = new Color(1f, 0.89f, 0.48f);
        public float teamupFlash = 0.22f, teamupFlashLife = 0.12f, teamupRingFrom = 40, teamupRingTo = 230, teamupRingLife = 0.6f, teamupRingBright = 2.5f;
        public float readyGlow = 0.8f, readyRingFrom = 60, readyRingTo = 190, readyRingLife = 0.4f, readyRingBright = 2.5f;
        public float unhushRingFrom = 40, unhushRingTo = 190, unhushRingLife = 0.5f, unhushRingBright = 2.5f;
        public float placesRingFrom = 40, placesRingTo = 200, placesRingLife = 0.5f, placesRingBright = 2.2f;
        public float reviveRingFrom = 40, reviveRingTo = 260, reviveRingLife = 0.5f, reviveRingBright = 3f;
        public int reviveEmbers = 24;

        [Header("Hero goes down")]
        public float downDelay = 0.05f;
        public Color downSmoke = new Color(0.2f, 0.2f, 0.24f, 0.8f);
        public Color downRing = new Color(0.6f, 0.6f, 0.65f);
        public float downRingFrom = 40, downRingTo = 220, downRingLife = 0.4f, downRingBright = 1.2f;
        public Color downFrame = new Color(0.05f, 0.04f, 0.08f);
        public int downStop = 4, downShake = 4;

        [Header("Ban lifted")]
        public Vector2 unbanAt = new Vector2(540, 1360);
        public float unbanRingFrom = 80, unbanRingTo = 620, unbanRingLife = 0.5f, unbanRingBright = 2.2f;
        public float unbanGlowSize = 900, unbanGlowLife = 0.4f, unbanGlowBright = 1.2f;

        [Header("Rush band")]
        public Color rushColour = new Color(1f, 0.5f, 0.3f);
        public int rushShake = 3;
        [Tooltip("Canvas pixels above the card centre.")] public float rushLift = 60;
        public Vector2 rushSize = new Vector2(700, 260);
        public float rushFromX = -300, rushToX = 1380, rushBright = 2.5f, rushLife = 0.25f;

        [Header("Next boss")]
        public float nextFlash = 0.3f, nextFlashLife = 0.3f;
        public Color nextRing = new Color(0.435f, 0.88f, 0.54f);
        public float nextRingFrom = 40, nextRingTo = 220, nextRingLife = 0.8f, nextRingBright = 2.2f;

        [Header("Loss")]
        [Tooltip("Seconds after the killing hit before the screen drains to grey even if the beat is still busy.")] public float lossFailsafe = 2.5f;
        public float lossDrain = 0.6f;

        [Header("Piece placement")]
        [Tooltip("Seconds a placed piece flies before it settles.")] public float placeBeat = 0.22f;
    }
}
