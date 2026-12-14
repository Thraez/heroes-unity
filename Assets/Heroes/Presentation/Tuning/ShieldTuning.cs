using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Look numbers of Abilities/Shield.cs and ShieldSig.cs (Thorne Mossback, Bark Ward). Times are cutscene timeline
    /// seconds (0.62 release, 0.9 impact, 1.2 end), positions are canvas pixels of the 1080 x 2400 design.
    /// </summary>
    public sealed class ShieldTuning : TuningAsset
    {
        [Header("Colours")]
        [Tooltip("Rune green: seams, rings, glows.")] public Color moss = new Color(0.56f, 0.86f, 0.25f);
        [Tooltip("Pale sap green: hot flares and glints.")] public Color sap = new Color(0.86f, 1f, 0.55f);
        [Tooltip("Bark plate body.")] public Color bark = new Color(0.36f, 0.24f, 0.13f);
        [Tooltip("Lit bark: grain highlights, knots, the light line in a root.")] public Color barkLit = new Color(0.62f, 0.45f, 0.26f);
        [Tooltip("Dark bark: grain lines and the root body.")] public Color barkDark = new Color(0.2f, 0.12f, 0.06f);
        [Tooltip("Vignette and impact frame fill.")] public Color forest = new Color(0.09f, 0.23f, 0.12f);
        [Tooltip("Solid leaves (not glowing).")] public Color leaf = new Color(0.56f, 0.83f, 0.35f);
        [Tooltip("Dark side of the solid leaves.")] public Color leafDark = new Color(0.31f, 0.56f, 0.2f);
        [Tooltip("The card's own shield outline colour (HUD, #bfe6ff): the after frame fades into it.")] public Color handOff = new Color(0.75f, 0.9f, 1f);

        [Header("Band landmarks (his char image, local px of the 1000 x 1500 rect, centre origin)")]
        public Vector2 acorn = new Vector2(76, 86);
        public Vector2 runeLeft = new Vector2(-280, 145);
        public Vector2 runeRight = new Vector2(423, 154);

        [Header("Roots (grow from under the card row up the card sides)")]
        [Tooltip("Roots per card, half on each side.")] [Range(0, 8)] public int rootsPerCard = 4;
        [Tooltip("Straight pieces per root; more is smoother.")] [Range(2, 12)] public int rootSegments = 6;
        [Tooltip("Root width at the foot, canvas px.")] public float rootWidth = 40;
        [Tooltip("Root width at the tip, canvas px.")] public float rootTipWidth = 14;
        [Tooltip("Width of the soft green halo round a root, times the root width.")] public float rootHalo = 4f;
        [Tooltip("Alpha of the halo.")] [Range(0, 1)] public float rootHaloAlpha = 0.5f;
        [Tooltip("Canvas y of the root feet (under the bottom letterbox).")] public float rootFootY = -40;
        [Tooltip("Canvas px from the card centre to where the roots climb (the card is 96 px half wide).")] public float rootSide = 104;
        [Tooltip("Lowest tip height, canvas px above the card bottom.")] public float rootTipLow = 260;
        [Tooltip("Highest tip height, canvas px above the card bottom.")] public float rootTipHigh = 470;
        [Tooltip("Canvas px the roots bow outward on the way up.")] public float rootBend = 80;
        [Tooltip("Seconds a root takes to reach its tip.")] public float rootGrow = 0.2f;
        [Tooltip("Seconds of delay per card away from Thorne.")] public float rootStagger = 0.03f;
        [Tooltip("Size of the leaf on a root tip.")] public Vector2 rootLeaf = new Vector2(26, 46);

        [Header("Bark plates (ten per card, rise from below, lock round the card)")]
        [Tooltip("First plate starts rising (timeline seconds).")] public float plateFrom = 0.64f;
        [Tooltip("Seconds a plate takes to rise.")] public float plateRise = 0.18f;
        [Tooltip("Seconds of delay per card away from Thorne.")] public float plateStagger = 0.025f;
        [Tooltip("Before the lock the plates hover this much further out from the card centre (1.3 = 130%).")] public float plateSpread = 1.3f;
        [Tooltip("Scale of every plate (1 = the code layout).")] public float plateScale = 1.1f;
        [Tooltip("Canvas px of the moss rim on each plate's outer edge.")] public float plateMoss = 9;
        [Tooltip("The caster's card locks at this timeline second (the impact is at 0.9).")] public float lockAt = 0.9f;
        [Tooltip("Seconds of delay per card away from Thorne before it locks.")] public float lockStagger = 0.03f;
        [Tooltip("Seconds the plates take to slam from hover to the card.")] public float lockSnap = 0.07f;
        [Tooltip("Extra scale of a plate at the moment it locks.")] public float lockPunch = 0.18f;
        [Tooltip("Seconds the white-hot lock glow takes to fade.")] public float hotFade = 0.22f;
        [Tooltip("Roots and plates start to fade (timeline seconds).")] public float fadeFrom = 1.1f;
        [Tooltip("Roots and plates are gone (timeline seconds).")] public float fadeTo = 1.28f;

        [Header("Lock burst on each card")]
        [Tooltip("Solid leaves thrown out when a card locks.")] public int lockLeaves = 12;
        [Tooltip("Glowing leaves drifting up when a card locks.")] public int lockGlowLeaves = 8;
        [Tooltip("Bark chips thrown out when a card locks.")] public int lockChips = 8;
        [Tooltip("Largest ring radius on Thorne's card; other cards get 75% of it.")] public float lockRing = 340;

        [Header("Ward plate (the painted -fx bark ring over the whole card row)")]
        [Tooltip("Width x height of the plate before its 90 degree turn, canvas px (so x is the height on screen).")] public Vector2 wardSize = new Vector2(760, 1300);
        [Tooltip("Plate centre from the card row centre (540, 325), canvas px; puts the painted hole over the cards.")] public Vector2 wardOffset = new Vector2(40, 22);
        [Tooltip("Turn of the plate in degrees; 90 lays the tall plate along the row.")] public float wardTurn = 90;
        [Tooltip("The plate starts closing in (timeline seconds).")] public float wardIn = 0.78f;
        [Tooltip("Scale the plate closes in from.")] public float wardFrom = 1.5f;
        [Tooltip("Alpha of the plate while it closes in, before the slam.")] [Range(0, 1)] public float wardGhost = 0.55f;
        [Tooltip("Strength of the white-hot copy at the slam.")] public float wardHot = 0.9f;
        [Tooltip("The plate starts bursting outward and fading (timeline seconds).")] public float wardOutFrom = 0.99f;
        [Tooltip("The plate is gone (timeline seconds).")] public float wardOutTo = 1.12f;
        [Tooltip("Extra scale as it bursts outward.")] public float wardBurst = 0.1f;
        [Tooltip("Size of the code-drawn moss oval round the card row: an arch over the cards with its sides at the screen edges (stands alone with no painted plate).")] public Vector2 wardRing = new Vector2(1450, 740);

        [Header("Thrown bark slab (the small hit on the boss)")]
        [Tooltip("Slab size, canvas px (long side first).")] public Vector2 slabSize = new Vector2(190, 74);
        [Tooltip("The slab leaves Thorne's card (timeline seconds); it lands on the impact.")] public float slabFrom = 0.64f;
        [Tooltip("Canvas px the flight bows sideways.")] public float slabArc = 260;
        [Tooltip("Degrees the slab turns in flight.")] public float slabSpin = 540;
        [Tooltip("Extra scale it gains by the time it reaches the boss.")] public float slabGrow = 0.7f;
        [Tooltip("Length and width of the green streak behind it.")] public Vector2 slabTrail = new Vector2(300, 80);
        [Tooltip("Timeline seconds between crumbs of leaves and bark dropped in flight.")] public float slabCrumbEvery = 0.035f;
        [Tooltip("Bark shards when it breaks on the boss.")] public int bossChips = 18;
        [Tooltip("Leaves when it breaks on the boss.")] public int bossLeaves = 16;

        [Header("After frame (bridges the plates to the card's shield outline)")]
        [Tooltip("Timeline second it appears, as the plates fade.")] public float afterAt = 1.12f;
        [Tooltip("Real seconds it stays; it outlives the cutscene.")] public float afterLife = 0.8f;
        [Tooltip("Line width, canvas px.")] public float afterThick = 6;
    }
}
