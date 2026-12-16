using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Look numbers of Abilities/Shield.cs and ShieldSig.cs (Thorne Mossback, Bark Ward). Times are cutscene timeline
    /// seconds (0.62 release, 0.9 impact, 1.2 end), positions are canvas pixels of the 1080 x 2400 design (y up, so the
    /// card row sits at y 90 to 560 and the board's bottom gem row ends near y 600).
    /// </summary>
    public sealed class ShieldTuning : TuningAsset
    {
        [Header("Colours")]
        [Tooltip("Rune green: seams, rings, glows.")] public Color moss = new Color(0.56f, 0.86f, 0.25f);
        [Tooltip("Pale sap green: hot flares and glints.")] public Color sap = new Color(0.86f, 1f, 0.55f);
        [Tooltip("Bark: chips thrown at each lock.")] public Color bark = new Color(0.36f, 0.24f, 0.13f);
        [Tooltip("Lit bark: chip highlights.")] public Color barkLit = new Color(0.62f, 0.45f, 0.26f);
        [Tooltip("Not read by any code now. Dark bark: the darker chips on the boss.")] public Color barkDark = new Color(0.2f, 0.12f, 0.06f);
        [Tooltip("Vignette and impact frame fill.")] public Color forest = new Color(0.09f, 0.23f, 0.12f);
        [Tooltip("Solid leaves (not glowing).")] public Color leaf = new Color(0.56f, 0.83f, 0.35f);
        [Tooltip("Dark side of the solid leaves.")] public Color leafDark = new Color(0.31f, 0.56f, 0.2f);
        [Tooltip("The card's own shield outline colour (HUD, #bfe6ff): the after frame fades into it.")] public Color handOff = new Color(0.75f, 0.9f, 1f);

        [Header("Roots along the ledge")]
        [Tooltip("Points along each root curve; more is smoother.")] [Range(2, 32)] public int rootSegments = 16;
        [Tooltip("Root width at the foot, canvas px.")] public float rootWidth = 24;
        [Tooltip("Root width at the tip, canvas px.")] public float rootTipWidth = 3;
        [Tooltip("Dark edge on each side of a root, canvas px.")] public float rootEdgePx = 2;
        [Tooltip("Root edge colour (#2B1A0E).")] public Color rootEdge = new Color(0.169f, 0.102f, 0.055f);
        [Tooltip("Root colour (#4A2E1A).")] public Color rootColour = new Color(0.29f, 0.18f, 0.10f);
        [Tooltip("Size of the leaf on a root tip (28 px wide).")] public Vector2 rootLeaf = new Vector2(28, 40);
        [Tooltip("Leaf colour on root tips (#7FB24A).")] public Color tipLeaf = new Color(0.50f, 0.70f, 0.29f);

        [Header("Bark frame (four tapered bark strips round each card, closing bottom up)")]
        [Tooltip("Frame rectangle round the card centre, canvas px (the HUD shield outline is 198 x 476).")] public Vector2 frameSize = new Vector2(198, 336);
        [Tooltip("Strip width at its base (middle of the bottom and top, foot of the sides), canvas px.")] public float frameBase = 22;
        [Tooltip("Strip width at the corners, canvas px.")] public float frameTip = 10;
        [Tooltip("Dark edge round each strip, canvas px.")] public float frameEdgePx = 3;
        [Tooltip("Moss line on the outer side of each strip, canvas px.")] public float frameMossPx = 4;
        [Tooltip("Sine wobble across the strip, canvas px.")] public float frameWobble = 3;
        [Tooltip("Wobble wavelength along the strip, canvas px.")] public float frameWave = 70;
        [Tooltip("Seconds each side takes to close: bottom, left, right, top, ending on the card's lock.")] public float frameSide = 0.06f;
        [Tooltip("Strip body (#6B4428).")] public Color frameBark = new Color(0.42f, 0.267f, 0.157f);
        [Tooltip("Strip edge (#2B1A0E).")] public Color frameEdge = new Color(0.169f, 0.102f, 0.055f);
        [Tooltip("Moss line outside the strip (#8CC152).")] public Color frameMoss = new Color(0.549f, 0.757f, 0.322f);
        [Tooltip("Sap tint over the strips at the lock (#E8F5B0).")] public Color coverTint = new Color(0.91f, 0.96f, 0.69f);
        [Tooltip("Peak alpha of the sap tint (normal blend, never additive, so it cannot blow out).")] [Range(0, 1)] public float coverAlpha = 0.45f;
        [Tooltip("Canvas px below the card top kept clear of the tint (name and HP bar; the HP bar sits about 115 px down).")] public float coverTop = 60;
        [Tooltip("Not used since the part 9 rework (the plates are now the bark frame); kept so saved assets still load.")] public float plateFrom = 0.64f;
        [Tooltip("Not used since the part 9 rework; kept so saved assets still load.")] public float plateRise = 0.18f;
        [Tooltip("Not used since the part 9 rework; kept so saved assets still load.")] public float plateStagger = 0.025f;
        [Tooltip("Not used since the part 9 rework; kept so saved assets still load.")] public float plateSpread = 1.3f;
        [Tooltip("Not used since the part 9 rework; kept so saved assets still load.")] public float plateScale = 1.1f;
        [Tooltip("Not used since the part 9 rework; kept so saved assets still load.")] public float plateMoss = 9;
        [Tooltip("The caster's card locks at this timeline second (the impact is at 0.9).")] public float lockAt = 0.9f;
        [Tooltip("Seconds of delay per card away from Thorne before it locks.")] public float lockStagger = 0.03f;
        [Tooltip("Seconds the frame takes to settle after its lock swell.")] public float lockSnap = 0.12f;
        [Tooltip("Extra strip width at the moment a card locks (0.18 = 18%).")] public float lockPunch = 0.18f;
        [Tooltip("Seconds the sap tint takes to fade after the lock.")] public float hotFade = 0.22f;
        [Tooltip("Roots and frames start to fade (timeline seconds).")] public float fadeFrom = 1.1f;
        [Tooltip("Roots and frames are gone (timeline seconds).")] public float fadeTo = 1.28f;

        [Header("Ward plate (the painted -fx bark ring over the whole card row)")]
        [Tooltip("Width x height of the plate before its turn, canvas px (so x is the height on screen).")] public Vector2 wardSize = new Vector2(760, 1300);
        [Tooltip("Plate centre from the card row centre (540, 325), canvas px; puts the painted hole over the cards.")] public Vector2 wardOffset = new Vector2(40, 22);
        [Tooltip("Turn of the plate in degrees, rounded to a quarter turn; 90 lays the tall plate along the row.")] public float wardTurn = 90;
        [Tooltip("Canvas y where the plate's top has faded to nothing (the bottom gem row ends near 600).")] public float wardTopY = 1620;
        [Tooltip("Canvas px over which the plate's top fades out below wardTopY.")] public float wardFeather = 120;
        [Tooltip("Canvas y of the ledge: the plate is gone below it, so the swirl stays off the hero strips.")] public float wardBottomY = 1262;
        [Tooltip("Canvas px over which the plate's bottom fades in above wardBottomY.")] public float wardBottomFeather = 24;
        [Tooltip("The plate starts closing in (timeline seconds).")] public float wardIn = 0.78f;
        [Tooltip("Scale the plate closes in from.")] public float wardFrom = 1.5f;
        [Tooltip("Alpha of the plate while it closes in, before the slam.")] [Range(0, 1)] public float wardGhost = 0.55f;
        [Tooltip("Strength of the hot copy at the slam.")] public float wardHot = 0.9f;
        [Tooltip("The plate starts bursting outward and fading (timeline seconds).")] public float wardOutFrom = 1.2f;
        [Tooltip("The plate is gone (timeline seconds).")] public float wardOutTo = 1.32f;
        [Tooltip("Alpha of the plate inside the card row rectangle. Behind the figures it only shows in the gaps between them, so it stays high; over them (wardBehindFigures off) 0.35 kept names and portraits clear.")] [Range(0, 1)] public float wardCardAlpha = 0.8f;
        [Tooltip("Canvas px outside the card row over which the plate comes back to full alpha.")] public float wardCardSoft = 16;
        [Tooltip("Seconds of the whole-plate pulse (arch included) at the last card's lock.")] public float wardPulse = 0.25f;
        [Tooltip("Part of the pulse spent rising to its peak (0..1).")] [Range(0.05f, 0.95f)] public float wardPulseRise = 0.4f;
        [Tooltip("Peak alpha of the whole plate in the pulse.")] [Range(0, 1)] public float wardPulsePeak = 0.85f;
        [Tooltip("Canvas px over which the top of the whole plate fades out in the pulse.")] public float wardPulseFeather = 120;
        [Tooltip("Extra scale as it bursts outward.")] public float wardBurst = 0.1f;
        [Tooltip("Size of the code-drawn moss oval round the card row, drawn only with no painted plate; its top stays under the board and near the card tops at the outer cards.")] public Vector2 wardRing = new Vector2(1700, 520);
        [Tooltip("Alpha of the moss oval line (intensity 1, so it stays a soft green line).")] [Range(0, 1)] public float wardRingAlpha = 0.45f;

        [Header("Thrown bark slab (the small hit on the boss)")]
        [Tooltip("Slab size, canvas px.")] public Vector2 slabSize = new Vector2(260, 180);
        [Tooltip("Part of the painted -fx plate cut for the slab, as fractions of the plate (x, y from bottom left, width, height): the top arc.")] public Rect slabCut = new Rect(0.381f, 0.873f, 0.254f, 0.117f);
        [Tooltip("Soft rim of the cut slab, as a fraction of its half size.")] [Range(0.01f, 1)] public float slabFeather = 0.3f;
        [Tooltip("Slab colour with no painted plate: a jagged seven point bark chunk (#6B4428).")] public Color slabBark = new Color(0.42f, 0.267f, 0.157f);
        [Tooltip("The slab leaves Thorne's card (timeline seconds); it lands on the impact.")] public float slabFrom = 0.64f;
        [Tooltip("The slab starts at least this far above the ledge, canvas pixels, so it never crosses the names and hp bars.")] public float slabAboveLedge = 90;
        [Tooltip("Canvas px the flight bows sideways.")] public float slabArc = 260;
        [Tooltip("Spin of the slab in flight, degrees per timeline second.")] public float slabSpin = 540;
        [Tooltip("Extra scale it gains by the time it reaches the boss.")] public float slabGrow = 0.25f;

        [Header("Figure rim and leaf badge (instead of the bark frames)")]
        [Tooltip("On: the old bark strips close round a card-size frame on each hero. Off: a sap rim round each hero's figure.")] public bool barkFrame = false;
        [Tooltip("Rim round each warded hero's figure: colour and alpha.")] public Color rimColour = new Color(0.62f, 0.86f, 0.36f, 0.6f);
        [Tooltip("Scale of the rim copy behind the figure (1.03 is a thin line of light).")] public float rimScale = 1.03f;
        [Tooltip("Real seconds the rim stays after a hero's lock.")] public float rimLife = 0.8f;
        [Tooltip("Small leaf inside the right end of each hp bar when the ward locks: size, canvas px. The number is the HUD's own shield label on the name row.")] public float badgeSize = 34;
        [Tooltip("Real seconds the leaf badge stays.")] public float badgeLife = 1.6f;
        [Tooltip("Canvas px from the hp bar's right end to the leaf centre (the hp number is centred, so the right 30 px are free).")] public float badgeInset = 18;
        [Tooltip("Height of the sap light that runs along the shield's share of the hp bar top, canvas px.")] public float segmentGlowHeight = 26;
        [Range(0, 1)] [Tooltip("Peak alpha of that light (additive).")] public float segmentGlowAlpha = 0.8f;
        [Tooltip("Draw the ward plate and its glow in the game UI just under the hero figures, instead of over them.")] public bool wardBehindFigures = true;

        [Header("After frame (bridges the bark frame to the card's shield outline)")]
        [Tooltip("Timeline second it appears, as the frames fade.")] public float afterAt = 1.12f;
        [Tooltip("Real seconds it stays; it outlives the cutscene.")] public float afterLife = 0.8f;
        [Tooltip("Not read by any code now. Line width, canvas px.")] public float afterThick = 6;

        [Header("Build plan A (15 Dec): the band. Where a tooltip says a count, \"per second\" is how many in all")]
        [Tooltip("Slow sap over the eyes and the band, a second (none with Fast effects).")] public HeroBandTuning.Motes sapDrift = new HeroBandTuning.Motes { art = "fx-glow", tint = new Color(0.86f, 1f, 0.55f), bright = 1.1f, perSecond = 10, atStart = 4, size = new Vector2(16, 36), life = new Vector2(0.8f, 1.3f), speed = new Vector2(30, 80), angle = -90, arc = 40, wobble = 10 };
        [Tooltip("A few leaves with it, a second.")] public HeroBandTuning.Motes leafDrift = new HeroBandTuning.Motes { art = "grove-leaf", bright = 1f, perSecond = 3, atStart = 2, size = new Vector2(34, 58), life = new Vector2(0.8f, 1.2f), speed = new Vector2(50, 120), angle = -70, arc = 40, wobble = 20, spin = 90 };
        [Tooltip("Leaves that spiral into the acorn: a count.")] public HeroBandTuning.Motes acornPull = new HeroBandTuning.Motes { art = "grove-leaf", bright = 1f, perSecond = 18, size = new Vector2(30, 56), life = new Vector2(0.34f, 0.44f), wobble = 0, spin = 240 };
        [Tooltip("How far out those leaves start, canvas pixels.")] public float acornRadius = 300;
        [Tooltip("How fast they spiral, degrees a second.")] public float acornSwirl = 220;
        [Tooltip("Dust colour at the fists.")] public Color dust = new Color(0.62f, 0.5f, 0.34f, 0.8f);
        [Tooltip("Size of the dust puff at each fist.")] public Vector2 fistDust = new Vector2(460, 230);
        public float fistDustLife = 0.45f;
        [Tooltip("Bark that jumps at each fist: a count a fist.")] public HeroBandTuning.Motes fistBark = new HeroBandTuning.Motes { art = "", bright = 1f, perSecond = 6, size = new Vector2(22, 50), life = new Vector2(0.4f, 0.65f), speed = new Vector2(420, 900), angle = 90, arc = 110, wobble = 0, spin = 420 };
        [Tooltip("Canvas pixels the band jolts as the fists land.")] public float bandJolt = 18;
        [Tooltip("Story time the blow reaches the ledge: the dust and the bark jump at his feet in the row, as the band gets out of the way.")] public float dustAt = 0.68f;
        [Tooltip("Canvas pixels each puff lies to the side of his feet.")] public float dustSide = 85;

        [Header("Build plan A: the roots and the slab")]
        [Tooltip("Story time the two root fronts reach the ends of the ledge.")] public float rootsDone = 0.86f;
        [Tooltip("Canvas pixels above the heroes' feet the roots run.")] public float rootLift = 12;
        [Tooltip("How much they rise and dip on the way.")] public float rootWave = 22;
        [Tooltip("Canvas pixels from the screen side where a root ends.")] public float rootMargin = 40;
        [Tooltip("The painted grove-ward-ground behind the figures, under the roots: its width on the ledge, canvas pixels. It takes the place of the drawn moss glow.")] public float groundWide = 1180;
        [Tooltip("Its height against the painting's own shape: lower, so the ring lies flat and its back stays under the heads.")] public float groundFlat = 0.55f;
        [Range(0, 1)] public float groundAlpha = 0.9f;
        [Tooltip("The painted grove-bark-ridge that comes up in front of each warded hero: its width, canvas pixels. Its foot stands on the ledge; a hero's column is 216 wide, so 250 makes one wall.")] public float ridgeWide = 250;
        [Tooltip("Story seconds a ridge takes to come up; it stands at the hero's lock.")] public float ridgeRise = 0.06f;
        [Tooltip("Dirt thrown up at the two fronts, a second, shared by both.")] public HeroBandTuning.Motes rootDirt = new HeroBandTuning.Motes { art = "", bright = 1f, perSecond = 40, size = new Vector2(8, 20), life = new Vector2(0.25f, 0.45f), speed = new Vector2(160, 360), angle = 90, arc = 70, wobble = 0, spin = 0 };
        [Tooltip("Leaves left in the air behind the slab, a second.")] public HeroBandTuning.Motes slabTrailLeaves = new HeroBandTuning.Motes { art = "grove-leaf", bright = 1f, perSecond = 40, atStart = 2, size = new Vector2(30, 58), life = new Vector2(0.35f, 0.6f), speed = new Vector2(30, 130), angle = -90, arc = 200, wobble = 0, spin = 260 };
        [Tooltip("Reduced motion: thickness of the line from his fist to the boss.")] public float calmLine = 46;

        [Header("Build plan A: the hit and the locks")]
        [Tooltip("Size of the one contact shape on the boss, canvas pixels.")] public float contactSize = 620;
        public float contactLife = 0.45f;
        [Tooltip("Seconds it stays at full strength.")] public float contactHold = 0.2f;
        public float contactBright = 1.7f;
        [Tooltip("Canvas pixels it stands back from the middle of the boss, toward where the slab came from, clear of the number.")] public float contactBack = 120;
        [Tooltip("How far the one frame of the hit darkens the screen. Low, so the heroes stay in view.")] [Range(0, 1)] public float frameFill = 0.3f;
        [Tooltip("Canvas pixels the boss gives way, and real seconds it takes to come back.")] public float bossPush = 34;
        public float bossPushBack = 0.6f;
        [Tooltip("Heavy bark off the boss: a count.")] public HeroBandTuning.Motes hitBark = new HeroBandTuning.Motes { art = "", bright = 1f, perSecond = 12, size = new Vector2(40, 84), life = new Vector2(0.5f, 0.8f), speed = new Vector2(420, 950), angle = 90, arc = 220, wobble = 0, spin = 380 };
        [Tooltip("Slow leaves off the boss: a count.")] public HeroBandTuning.Motes hitLeaves = new HeroBandTuning.Motes { art = "grove-leaf", bright = 1f, perSecond = 8, size = new Vector2(34, 62), life = new Vector2(0.8f, 1.2f), speed = new Vector2(120, 340), angle = 90, arc = 300, wobble = 0, spin = 160 };
        [Tooltip("Chips off each ward as it locks: a count a hero.")] public HeroBandTuning.Motes lockBark = new HeroBandTuning.Motes { art = "", bright = 1f, perSecond = 4, size = new Vector2(16, 34), life = new Vector2(0.35f, 0.55f), speed = new Vector2(180, 420), angle = 90, arc = 180, wobble = 0, spin = 360 };
        [Tooltip("Leaves off each ward as it locks: a count a hero.")] public HeroBandTuning.Motes lockLeaf = new HeroBandTuning.Motes { art = "grove-leaf", bright = 1f, perSecond = 2, size = new Vector2(24, 42), life = new Vector2(0.5f, 0.8f), speed = new Vector2(100, 260), angle = 90, arc = 160, wobble = 0, spin = 240 };
        [Tooltip("Each hero as its ward locks: canvas pixels it dips, real seconds down and up.")] public Vector2 lockDip = new Vector2(6, 0.16f);
        [Tooltip("Reduced motion: seconds between one ward and the next, out from Thorne.")] public float calmStagger = 0.06f;

        [Header("Build plan A: after (full effects only)")]
        [Tooltip("Story time the last leaves fall.")] public float settleAt = 1.05f;
        [Tooltip("Canvas pixels above the ledge they start.")] public float settleHeight = 130;
        [Tooltip("Leaves that settle on the ledge: a count.")] public HeroBandTuning.Motes settleLeaves = new HeroBandTuning.Motes { art = "grove-leaf", bright = 1f, perSecond = 10, size = new Vector2(26, 46), life = new Vector2(0.9f, 1.3f), speed = new Vector2(70, 130), angle = -90, arc = 40, wobble = 16, spin = 90 };

        [Header("Moving sheets (flip-dust-puff, flip-leaf-swirl)")]
        [Tooltip("Dust at each foot as the blow reaches the ledge: width, seconds.")] public Vector2 dustFlip = new Vector2(440, 0.75f);
        [Tooltip("Leaves that swirl up round each warded hero as the ward locks: width, seconds, strength.")] public Vector3 lockSwirl = new Vector3(250, 0.95f, 0.95f);
    }
}
