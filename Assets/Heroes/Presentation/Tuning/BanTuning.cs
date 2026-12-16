using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Ban.cs and Abilities/BanSig.cs (Wren's eclipse, the moths, the sealed gems and the
    /// ban line). Positions are canvas pixels of the 1080 x 2400 design. Times marked "timeline" are cutscene
    /// timeline seconds (impact at 0.9, end at 1.2), which full mode stretches on its own, so one number reads in both modes.
    /// The beat windows of the wind-up stay in code.</summary>
    public sealed class BanTuning : TuningAsset
    {
        [Header("Colours")]
        public Color corona = new Color(1f, 0.9f, 0.75f);
        public Color dusk = new Color(0.6f, 0.4f, 1f);
        [Tooltip("The black moon disc.")] public Color moon = new Color(0.03f, 0.015f, 0.05f);
        [Tooltip("How far the dusk vignette is dimmed (multiplier on dusk).")] public float vignetteDim = 0.3f;
        [Tooltip("Dust and glints the moths shed (added light, so a light colour).")] public Color moth = new Color(0.86f, 0.72f, 1f);
        [Tooltip("The drained tint laid over each banned gem (#6E5A8A).")] public Color drained = new Color(110 / 255f, 90 / 255f, 138 / 255f);
        [Tooltip("Violet of the rings: the shadow and corona rings, the landing rings and the tag ellipse (#B07CFF).")] public Color ringViolet = new Color(176 / 255f, 124 / 255f, 1f);
        [Tooltip("Alpha of the shadow, corona and landing rings.")] [Range(0, 1)] public float ringAlpha = 0.45f;
        [Tooltip("The dusk laid over the boss panel during the eclipse.")] public Color panelDusk = new Color(0.05f, 0.02f, 0.1f);

        [Header("Thread")]
        [Tooltip("Hand point on the figure, in figure pixels.")] public Vector2 hand = new Vector2(60, 240);
        public float threadLength = 900;
        public float threadWidth = 6;
        [Tooltip("Degrees the thread swings each way.")] public float threadSwing = 8;
        public float handGlowBase = 100;
        public float handGlowGain = 160;

        [Header("Eclipse")]
        [Tooltip("Canvas pixels the eclipse sits above the boss centre.")] public Vector2 skyOffset = new Vector2(0, 40);
        [Tooltip("Canvas pixels above the card top where the dusk glow starts.")] public Vector2 fromOffset = new Vector2(0, 20);
        public float fromGlowSize = 240;
        public float coronaSize = 640;
        public float coronaTotalityGain = 300;
        public float coronaAlphaBase = 0.75f;
        public float coronaAlphaTotality = 0.3f;
        [Tooltip("Corona ring diameter, canvas pixels. 420 sits off the 340 px moon so it reads as a halo, not a rim round the disc.")] public float coronaRingSize = 420;
        public float moonSize = 340;
        [Tooltip("Where the moon starts, relative to the eclipse centre.")] public Vector2 moonStart = new Vector2(-420, 110);
        [Tooltip("Alpha of the dusk over the boss panel at totality.")] [Range(0, 1)] public float duskAlpha = 0.55f;
        [Tooltip("Alpha of the dusk left over the boss panel after the hit, until the shot ends.")] [Range(0, 1)] public float duskAfter = 0.3f;
        [Tooltip("Centre of the boss scene (canvas 1262 to 2402), which the dusk and the painted plate cover.")] public Vector2 panelCentre = new Vector2(540, 1832);
        [Tooltip("Size of the boss scene the dusk covers.")] public Vector2 panelSize = new Vector2(1080, 1140);
        [Tooltip("Timeline second the gems about to be banned get a violet warning ring.")] public float markAt = 0.74f;

        [Header("Warning rings on the gems about to be banned")]
        [Tooltip("Ring colour (#B07CFF).")] public Color markRing = new Color(176 / 255f, 124 / 255f, 1f);
        [Tooltip("Ring diameter at the middle of its line, canvas pixels.")] public float markRingSize = 170;
        [Tooltip("Ring line width, canvas pixels.")] public float markRingWidth = 6;
        [Tooltip("Alpha pulses between this and 1.")] [Range(0, 1)] public float markAlphaMin = 0.5f;
        [Tooltip("Alpha pulses per second.")] public float markPulseHz = 3;
        [Tooltip("Violet glow behind each ring (#9C6BFF).")] public Color markGlow = new Color(156 / 255f, 107 / 255f, 1f);
        [Tooltip("Glow box, canvas pixels. The falloff leaves about half of it visible, so 380 shows a glow about 200 px across.")] public float markGlowSize = 380;
        [Range(0, 1)] public float markGlowAlpha = 0.35f;
        [Tooltip("Timeline seconds after the hit the rings start to fade (x) and are gone (y), as the veils land.")] public Vector2 markOut = new Vector2(0.1f, 0.16f);

        [Header("Totality")]
        [Tooltip("Diamond ring flare, relative to the eclipse centre.")] public Vector2 diamondOffset = new Vector2(120, 110);
        public float diamondGlowSize = 320;
        public float diamondStarSize = 380;
        public float diamondStarSpin = 40;
        public float shadowRingFrom = 150;
        [Tooltip("Largest radius of the shadow ring, kept off the board and the strip row.")] public float shadowRingTo = 380;
        public float coronaRingFrom = 40;
        public float coronaRingTo = 320;
        public int moteCount = 20;
        public float moteRadius = 160;
        public float moteGravity = 120;
        public float moteLifeMin = 0.4f;
        public float moteLifeMax = 0.7f;

        [Header("Crescent cut on the boss")]
        [Tooltip("Cut length and thickness, canvas pixels.")] public Vector2 cutSize = new Vector2(820, 200);
        [Tooltip("Cut tilt, degrees.")] public float cutAngle = -24;
        [Tooltip("Timeline seconds after the hit the cut takes to sweep open.")] public float cutOpen = 0.05f;
        [Tooltip("Timeline seconds after the hit the cut starts to fade (x) and is gone (y).")] public Vector2 cutFade = new Vector2(0.16f, 0.34f);
        [Tooltip("The dark body of the cut (#1A0F2A).")] public Color cutBody = new Color(26 / 255f, 15 / 255f, 42 / 255f);
        [Tooltip("The lit edge along the cut's outer side (#C9A6FF).")] public Color cutEdge = new Color(201 / 255f, 166 / 255f, 1f);
        [Tooltip("Width of the lit edge, canvas pixels.")] public float cutEdgeWidth = 6;

        [Header("Painted -fx plate over the boss panel (skipped when the hero has none)")]
        [Tooltip("Peak alpha of the plate, added over the boss panel.")] [Range(0, 1)] public float plateAlpha = 0.85f;
        [Tooltip("Canvas y the plate stops at, so its art stays under the boss HP bar (the panel itself reaches 2350).")] public float plateTop = 2260;
        [Tooltip("Plate width, canvas pixels (height follows the art).")] public float plateWidth = 1060;
        [Tooltip("Point of the plate (0..1 of its width and height) laid over the moon: the plate's dark hole.")] public Vector2 plateHole = new Vector2(0.5f, 0.57f);
        [Tooltip("Starting scale of the plate slam.")] public float plateFrom = 1.14f;

        [Header("Moths")]
        [Tooltip("Moth sprite size in flight, canvas pixels. Keep it near the 1.31 to 1 shape of the cut butterfly, which fills almost all of the sprite.")] public Vector2 mothSize = new Vector2(110, 84);
        [Tooltip("Moth sprite size once perched on a gem.")] public Vector2 perchSize = new Vector2(80, 61);
        [Tooltip("The butterfly cut from the hero's painted -fx plate for every moth, as fractions of the plate (x, y from bottom left, width, height). Zero width uses the code-drawn moth.")] public Rect mothCut = new Rect(0.78125f, 0.38542f, 0.13086f, 0.06641f);
        [Tooltip("Tint laid on the cut plate butterfly (#B07CFF). The code-drawn moth keeps its own colours.")] public Color mothTint = new Color(176 / 255f, 124 / 255f, 1f);
        [Tooltip("Rim of the code-drawn moth's wings, 3 px (#E0C8FF).")] public Color wingRim = new Color(224 / 255f, 200 / 255f, 1f);
        [Tooltip("Canvas y no moth path goes above (the boss HP bar text sits above it).")] public float mothTop = 2260;
        [Tooltip("Wings next to the body (#B07CFF).")] public Color wingInner = new Color(176 / 255f, 124 / 255f, 1f);
        [Tooltip("Wing tips and rims (#5B2E8C).")] public Color wingOuter = new Color(91 / 255f, 46 / 255f, 140 / 255f);
        [Tooltip("Moth body (#2A1838).")] public Color mothBody = new Color(42 / 255f, 24 / 255f, 56 / 255f);
        [Tooltip("Upper wing length as a multiple of the lower wing (code-drawn moth only).")] public float upperWing = 1.67f;
        [Tooltip("Soft glow under each moth (#9C6BFF).")] public Color mothGlow = new Color(156 / 255f, 107 / 255f, 1f);
        [Tooltip("Glow box under a moth of mothSize, canvas pixels (bigger moths scale it up). The glow texture falls off as the cube of the radius, so a 240 box shows about 120 px of glow.")] public float mothGlowSize = 240;
        [Tooltip("Alpha of the glow under a moth.")] [Range(0, 1)] public float mothGlowAlpha = 0.4f;
        [Tooltip("Alpha of the first trail ghost; later ghosts fade from it.")] [Range(0, 1)] public float trailAlpha = 0.35f;
        [Tooltip("Where a moth perches, from the gem centre.")] public Vector2 perch = new Vector2(52, 58);
        [Tooltip("Timeline seconds a moth takes from the moon to its gem.")] public float mothTravel = 0.1f;
        [Tooltip("Timeline seconds between moth launches (squeezed so the last leaves by mothSpread).")] public float mothStagger = 0.01f;
        [Tooltip("Timeline seconds after the hit by which the last gem moth has left.")] public float mothSpread = 0.03f;
        [Tooltip("Sideways bend of a moth's path, canvas pixels.")] public float mothBend = 260;
        [Tooltip("Wing beats per timeline second.")] public float flap = 14f;
        [Tooltip("Ghost copies drawn behind each moth as its trail.")] public int trail = 4;
        [Tooltip("Extra moths that scatter out of the moon with no target.")] public int strays = 8;
        [Tooltip("How far the stray moths fly, canvas pixels.")] public float strayReach = 420;
        [Tooltip("Timeline seconds the stray moths fly.")] public float strayTravel = 0.3f;

        [Header("Veil on the banned gems")]
        [Tooltip("Board gem size, canvas pixels (the board draws gems at 176).")] public float boardGemSize = 176;
        [Tooltip("Soft violet halo around a veiled gem, as a scale of the gem.")] public float haloScale = 1.4f;
        [Tooltip("Halo colour (#7A4FD0), added as light under the gem.")] public Color haloColour = new Color(122 / 255f, 79 / 255f, 208 / 255f);
        [Range(0, 1)] public float haloAlpha = 0.7f;
        [Tooltip("Violet outline round a veiled gem, as a scale of the gem: 1.07 of 176 leaves about 6 px each side.")] public float outlineScale = 1.07f;
        [Tooltip("Outline colour (#B07CFF).")] public Color veilOutline = new Color(176 / 255f, 124 / 255f, 1f);
        [Tooltip("Alpha of the drained tint over a veiled gem.")] [Range(0, 1)] public float drainAlpha = 0.78f;
        [Tooltip("The gem copy under the tint is first turned grey (its colour's own hue taken out), then multiplied by this, so the tint lands violet on any colour.")] public Color veilCopyTint = new Color(0.9f, 0.85f, 1f);
        [Tooltip("Timeline seconds the veil takes to settle once its moth lands.")] public float veilIn = 0.04f;

        [Header("Ban tag (strip row, right of the board top)")]
        [Tooltip("Centre of the ban line the moth trail hits: the board bottom, where the HUD shows the banned colour.")] public Vector2 tag = new Vector2(540, 237);
        [Tooltip("Width of the light bar drawn under the tag on the hit.")] public float tagBar = 250;
        [Tooltip("Timeline seconds the tag moth takes from the moon.")] public float tagTravel = 0.1f;
        [Tooltip("Size of the tag moth sprite (bigger than the gem moths).")] public Vector2 tagMothSize = new Vector2(136, 104);
        [Tooltip("Final width and height of the ellipse that opens round the tag, canvas pixels. Kept inside the screen's right edge.")] public Vector2 tagRing = new Vector2(520, 70);
        [Tooltip("Line width of the tag ellipse, canvas pixels.")] public float tagRingWidth = 4;
        [Tooltip("Alpha of the tag ellipse (#B07CFF, alpha blended).")] [Range(0, 1)] public float tagRingAlpha = 0.3f;
        [Tooltip("Timeline seconds the tag ellipse takes to open once the moth lands.")] public float tagRingOpen = 0.08f;
        [Tooltip("Where the tag moth lands, from the left end of the tag ellipse, so it never covers the tag text.")] public Vector2 tagLandOffset = new Vector2(-40, 0);
        [Tooltip("Glow box of the small burst where the tag moth lands, canvas pixels (about half of it shows).")] public float tagBurstGlow = 160;
        [Tooltip("Radius the glints of the tag moth burst spread to, canvas pixels.")] public float tagBurstReach = 60;
        [Tooltip("Peak alpha of the soft glow along the tag bar (added light over the tag text, so keep it low).")] [Range(0, 1)] public float tagGlowAlpha = 0.45f;

        [Header("Ban line (one readable line over the board's top rows)")]
        [Tooltip("Where the line shows, canvas px: over the board's top rows, clear of the strip labels (the Veil Tyrant's ban line uses the same spot).")] public Vector2 lineAt = new Vector2(540, 980);
        [Tooltip("Text size, canvas px.")] public float lineSize = 48;
        [Tooltip("The dark bar behind the line reaches this far past the words, canvas px: to each side, above and below.")] public Vector2 lineBarPad = new Vector2(26, 9);
        [Tooltip("Real seconds the line stays.")] public float lineLife = 2.2f;
        [Tooltip("The same for Wren's ban on the gems: shorter, since it lies over gems the player can use.")] public float lineBrief = 0.7f;
        [Tooltip("Real seconds after the hit the line pops, once the moths have reached the gems.")] public float lineDelay = 0.12f;
        [Tooltip("How far the banned colour's glow is lifted to white for the text (0 = the gem glow).")] [Range(0, 1)] public float lineWhite = 0.35f;
        [Tooltip("Dark outline round the text, so it reads on the gems and the sky.")] public Color lineOutline = new Color(0.08f, 0.03f, 0.14f, 1f);

        [Header("Seal on each banned gem (painted dusk-smoke and dusk-sigil; the halo and outline above are the fallback)")]
        [Tooltip("Dark violet smoke puff under the drained gem, as a scale of the gem.")] public float sealSmokeScale = 1.3f;
        [Range(0, 1)] [Tooltip("Alpha of the smoke puff (alpha blended, its colour painted in).")] public float sealSmokeAlpha = 0.85f;
        [Tooltip("The moon sigil over the drained gem, as a scale of the gem.")] public float sealScale = 1.0f;
        [Range(0, 1)] [Tooltip("Alpha of the sigil (additive, its violet painted in).")] public float sealAlpha = 0.85f;
        [Tooltip("HDR strength of the sigil.")] public float sealBright = 1.2f;
        [Tooltip("Scale the sigil drops in from as it settles.")] public float sealFrom = 1.35f;
        [Tooltip("Degrees per timeline second the sigil turns.")] public float sealSpin = 20f;

        [Header("Fade")]
        [Tooltip("Timeline window over which every held mark fades before the shot is cut at 1.35.")] public Vector2 heldFade = new Vector2(1.26f, 1.34f);
    }
}
