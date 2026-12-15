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

        [Header("Band landmarks (his char image, local px of the 1000 x 1500 rect, centre origin)")]
        public Vector2 acorn = new Vector2(76, 86);
        public Vector2 runeLeft = new Vector2(-280, 145);
        public Vector2 runeRight = new Vector2(423, 154);

        [Header("Roots (two curved roots per card side, climbing from under the row and bending over the top corner)")]
        [Tooltip("Roots per card, half on each side. 0: none (they read as a cage of dark arches over the figures).")] [Range(0, 8)] public int rootsPerCard = 0;
        [Tooltip("Points along each root curve; more is smoother.")] [Range(2, 32)] public int rootSegments = 16;
        [Tooltip("Root width at the foot, canvas px.")] public float rootWidth = 24;
        [Tooltip("Root width at the tip, canvas px.")] public float rootTipWidth = 3;
        [Tooltip("Not drawn since the part 9 rework (the halo blew out to white); kept so saved assets still load.")] public float rootHalo = 4f;
        [Tooltip("Not drawn since the part 9 rework; kept so saved assets still load.")] [Range(0, 1)] public float rootHaloAlpha = 0.5f;
        [Tooltip("Canvas y of the root feet: the ledge top, so the roots never cross the strips' names and hp.")] public float rootFootY = 1262;
        [Tooltip("Canvas px from the heroes' head line (FightLayout.BodyTop + 10) to where the roots curl over.")] public float rootTopLift = 0;
        [Tooltip("Canvas px from the card centre to where the roots climb (the card is 96 px half wide).")] public float rootSide = 112;
        [Tooltip("Not used since the part 9 rework; kept so saved assets still load.")] public float rootTipLow = 260;
        [Tooltip("Not used since the part 9 rework; kept so saved assets still load.")] public float rootTipHigh = 470;
        [Tooltip("Canvas px the curve's first control point (at card mid-height) sits outward of the root's foot, so the root bows out and curls over the corner.")] public float rootBend = 60;
        [Tooltip("Canvas y of that first control point, from the card centre (0 = card mid-height).")] public float rootBowY = 0;
        [Tooltip("Dark edge on each side of a root, canvas px.")] public float rootEdgePx = 2;
        [Tooltip("Root edge colour (#2B1A0E).")] public Color rootEdge = new Color(0.169f, 0.102f, 0.055f);
        [Tooltip("Canvas px above the card top of the curve's last control point: where the root turns over the corner.")] public float rootOver = 30;
        [Tooltip("Tip of the outer and the inner root: canvas px from the card centre (x) and above the card top (y).")] public Vector2 rootTipOuter = new Vector2(46, 8);
        [Tooltip("Tip of the inner root, as rootTipOuter.")] public Vector2 rootTipInner = new Vector2(74, 16);
        [Tooltip("Root colour (#4A2E1A).")] public Color rootColour = new Color(0.29f, 0.18f, 0.10f);
        [Tooltip("Seconds a root takes to reach its tip.")] public float rootGrow = 0.2f;
        [Tooltip("Seconds of delay per card away from Thorne.")] public float rootStagger = 0.03f;
        [Tooltip("Size of the leaf on a root tip (28 px wide).")] public Vector2 rootLeaf = new Vector2(28, 40);
        [Tooltip("Leaf colour on root tips and in the slab trail (#7FB24A).")] public Color tipLeaf = new Color(0.50f, 0.70f, 0.29f);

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

        [Header("Lock burst on each card")]
        [Tooltip("Solid leaves thrown out when a card locks; they fall from the card's lower part, away from the shield label.")] public int lockLeaves = 6;
        [Tooltip("Glowing leaves drifting up when a card locks, from above the shield label.")] public int lockGlowLeaves = 4;
        [Tooltip("Centre of the card's shield label line, canvas px from the card centre (the label sits near canvas y 300).")] public float labelY = -35;
        [Tooltip("Band round the shield label that the lock leaves, chips and glints keep out of, canvas px.")] public Vector2 labelBand = new Vector2(200, 50);
        [Tooltip("Bark chips thrown out when a card locks.")] public int lockChips = 8;
        [Tooltip("Largest ring radius on Thorne's card; other cards get 75% of it.")] public float lockRing = 260;
        [Tooltip("Lock ring colour and alpha (#8CC152 at 0.3, drawn at intensity 1 so it stays green).")] public Color lockRingColour = new Color(0.549f, 0.757f, 0.322f, 0.3f);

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
        [Tooltip("Canvas px the flight bows sideways.")] public float slabArc = 260;
        [Tooltip("Spin of the slab in flight, degrees per timeline second.")] public float slabSpin = 540;
        [Tooltip("Extra scale it gains by the time it reaches the boss.")] public float slabGrow = 0.25f;
        [Tooltip("Not used since the part 9 rework (the trail is leaves now); kept so saved assets still load.")] public Vector2 slabTrail = new Vector2(300, 80);
        [Tooltip("Leaves in the trail behind the slab.")] [Range(0, 12)] public int slabLeaves = 6;
        [Tooltip("Gap between trail leaves, as a fraction of the flight path.")] public float slabLeafGap = 0.05f;
        [Tooltip("Size of the first trail leaf; each one after is a little smaller.")] public Vector2 slabLeafSize = new Vector2(30, 44);
        [Tooltip("Timeline seconds between crumbs of leaves and bark dropped in flight.")] public float slabCrumbEvery = 0.035f;
        [Tooltip("Not used since the part 9 fix round (the shard particles read as confetti; the chips are bark chunks now, see hitChips); kept so saved assets still load.")] public int bossChips = 18;
        [Tooltip("Leaves when it breaks on the boss.")] public int bossLeaves = 16;

        [Header("Bark chips thrown off the boss at the hit")]
        [Tooltip("Number of big bark chips: jagged seven point chunks like the no-plate slab.")] [Range(0, 24)] public int hitChips = 14;
        [Tooltip("Boss hit ring colour and alpha (#8CC152 at 0.5, intensity 1 so it stays green).")] public Color bossRingColour = new Color(0.549f, 0.757f, 0.322f, 0.5f);
        [Tooltip("Largest radius of the boss hit ring, canvas px (300 keeps it off the board).")] public float bossRing = 300;
        [Tooltip("Chip colour (#6B4428).")] public Color hitChipColour = new Color(0.42f, 0.267f, 0.157f);
        [Tooltip("Smallest and largest chip, canvas px.")] public Vector2 hitChipSize = new Vector2(30, 50);
        [Tooltip("Shortest and longest throw, canvas px.")] public Vector2 hitChipThrow = new Vector2(200, 400);
        [Tooltip("Seconds a chip takes to reach the end of its throw.")] public float hitChipFly = 0.18f;
        [Tooltip("Seconds a chip lives in all (it drops and fades after the throw).")] public float hitChipLife = 0.6f;

        [Header("Figure rim and leaf badge (instead of the bark frames)")]
        [Tooltip("On: the old bark strips close round a card-size frame on each hero. Off: a sap rim round each hero's figure.")] public bool barkFrame = false;
        [Tooltip("Rim round each warded hero's figure: colour and alpha.")] public Color rimColour = new Color(0.62f, 0.86f, 0.36f, 0.6f);
        [Tooltip("Scale of the rim copy behind the figure (1.06 shows a thin edge).")] public float rimScale = 1.06f;
        [Tooltip("Real seconds the rim stays after a hero's lock.")] public float rimLife = 1.1f;
        [Tooltip("Small leaf inside the right end of each hp bar when the ward locks: size, canvas px. The number is the HUD's own shield label on the name row.")] public float badgeSize = 34;
        [Tooltip("Real seconds the leaf badge stays.")] public float badgeLife = 1.6f;
        [Tooltip("Canvas px from the hp bar's right end to the leaf centre (the hp number is centred, so the right 30 px are free).")] public float badgeInset = 18;
        [Tooltip("Height of the sap light that runs along the shield's share of the hp bar top, canvas px.")] public float segmentGlowHeight = 26;
        [Range(0, 1)] [Tooltip("Peak alpha of that light (additive).")] public float segmentGlowAlpha = 0.8f;
        [Tooltip("Draw the ward plate, its glow and the shove and lock rings in the game UI just under the hero figures, instead of over them.")] public bool wardBehindFigures = true;
        [Tooltip("Canvas px above the ledge for the shove ring at the release.")] public float shoveLift = 30;
        [Tooltip("Largest radius of the shove ring along the row, canvas px.")] public float shoveTo = 580;
        [Tooltip("Height over width of the shove ring (flat, so it stays on the ledge).")] public float shoveAspect = 0.14f;

        [Header("After frame (bridges the bark frame to the card's shield outline)")]
        [Tooltip("Timeline second it appears, as the frames fade.")] public float afterAt = 1.12f;
        [Tooltip("Real seconds it stays; it outlives the cutscene.")] public float afterLife = 0.8f;
        [Tooltip("Not read by any code now. Line width, canvas px.")] public float afterThick = 6;
    }
}
