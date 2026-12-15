using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Frenzy.cs and Abilities/FrenzySig.cs (Sola's Quickstep: afterimages, sun burst,
    /// ribbons, clock, painted plate, and the Rush rim that stays on the board while Rush lasts). The beat windows stay in
    /// code. Part 9 H4 changed the drain, the bead sizes and dropped the thin speed lines; its fix pass moved the colours to sun gold,
    /// coral and amber near intensity 1, capped the plate middle, and reworked the rim, motes and end beat.</summary>
    public sealed class FrenzyTuning : TuningAsset
    {
        [Header("Colours")]
        public Color gold = new Color(1f, 0.82f, 0.3f);
        public Color pale = new Color(1f, 0.96f, 0.8f);
        [Tooltip("Deep amber for big shapes, so they stay gold under bloom instead of clipping to white.")] public Color amber = new Color(1f, 0.6f, 0.12f);
        [Tooltip("The coral red of her ribbons in the painted art.")] public Color coral = new Color(1f, 0.38f, 0.3f);
        [Tooltip("Frozen boss silhouette tint.")] public Color frost = new Color(0.78f, 0.84f, 0.95f);
        [Tooltip("Vignette and impact frame fill.")] public Color goldFill = new Color(0.29f, 0.2f, 0.06f);
        [Tooltip("Sun gold #FFC23A: ribbons, rays, the rim line, the clock hand. Read at intensity near 1 so it stays gold, not lemon.")] public Color sunGold = new Color(1f, 0.761f, 0.227f);
        [Tooltip("Sun amber #FF9F1C: the third ribbon and every other sun ray.")] public Color sunAmber = new Color(1f, 0.624f, 0.11f);
        [Tooltip("Coral #FF7A59 of the second ribbon.")] public Color ribbonCoral = new Color(1f, 0.478f, 0.349f);
        [Tooltip("Soft gold #FFD36B: the big faint rings, the hand glow, the light end of the motes.")] public Color softGold = new Color(1f, 0.827f, 0.42f);
        [Tooltip("Alpha of the big faint rings (boss ring, dial, hand ring), so they read as gold light and not a white circle.")] [Range(0, 1)] public float ringSoftAlpha = 0.3f;
        public float frostAlpha = 0.5f;
        public float frostFadeAlpha = 0.55f;

        [Header("World")]
        [Tooltip("Saturation drain through the wind-up; it lifts at the release so the gold payoff keeps its colour.")] public float drainBefore = -50f;
        [Tooltip("Saturation drain on the impact, which seeps back. 0 keeps the payoff in full colour.")] public float drainAfter = 0f;

        [Header("Afterimages of her card")]
        public int ghostCount = 3;
        public float ghostShift = 30;
        public float ghostShiftStep = 18;
        public float ghostAlpha = 0.22f;
        public float ghostAlphaStep = 0.05f;

        [Header("Ribbons round her card (wind-up)")]
        public Vector2 ribbonSize = new Vector2(260, 90);
        [Tooltip("Radians per second the ribbons whirl.")] public float ribbonSpin = 14f;
        public float ribbonRadiusX = 130;
        public float ribbonRadiusY = 230;

        [Header("Release")]
        [Tooltip("Size of the amber glow on her card top at the release, canvas pixels. Kept small so it does not hide her name.")] public float releaseGlowSize = 90;
        [Tooltip("Alpha of the release glow.")] [Range(0, 1)] public float releaseGlowAlpha = 0.8f;
        [Tooltip("HDR brightness of the release glow (additive, quarter steps). At 3 it burned her name to white.")] public float releaseGlowBright = 1f;
        public float releaseRingFrom = 30;
        public float releaseRingTo = 240;

        [Tooltip("HDR brightness of the release ring on her card.")] public float releaseRingBright = 1f;

        [Header("Sun burst from her card (release)")]
        [Tooltip("Rays in the burst.")] [Min(1)] public int sunRays = 10;
        [Tooltip("Longest ray, canvas pixels from the card top.")] public float sunRayLength = 760;
        [Tooltip("Ray width at its root, canvas pixels (the painted sun-ray's full width).")] public float sunRayWidth = 96;
        [Tooltip("Seconds the rays take to shoot out to full length.")] public float sunRayGrow = 0.14f;
        [Tooltip("Seconds the burst lasts (real time, the same in fast and full mode).")] public float sunLife = 0.55f;
        [Tooltip("Degrees per second the burst turns.")] public float sunSpin = 36f;
        [Tooltip("Size of the sun core glow, canvas pixels. Small and sun gold, so her name and HP read through.")] public float sunCoreSize = 90;
        [Tooltip("Size of the four point star in the core, canvas pixels.")] public float sunStarSize = 90;
        [Tooltip("Alpha of the core glow and star (alpha blended, sun gold #FFC23A).")] [Range(0, 1)] public float sunCoreAlpha = 0.8f;
        [Tooltip("HDR brightness of the rays. The rays are alpha blended, so where their roots overlap they stay gold instead of adding up to white. 1 keeps them gold.")] public float sunRayBright = 1f;

        [Header("Ribbons across the board (release to impact)")]
        [Tooltip("Seconds a ribbon head takes from her card, across the board, onto the board rim (real time).")] public float sweepTravel = 0.4f;
        [Tooltip("Seconds the ribbons take to fade once they lie on the rim.")] public float sweepFade = 0.3f;
        [Tooltip("Length of each ribbon trail, canvas pixels.")] public float sweepTrail = 820;
        [Tooltip("Samples along each ribbon strip (two vertices per sample, one continuous mesh).")] [Min(2)] public int sweepSegments = 48;
        [Tooltip("Ribbon width at the head, canvas pixels.")] public float sweepWidth = 74;
        [Tooltip("Width of the bright core line as a share of the ribbon width.")] [Range(0, 1)] public float sweepCore = 0.28f;
        [Tooltip("How fast the ribbon twists along its length (radians per canvas pixel).")] public float sweepTwist = 0.011f;
        [Tooltip("HDR brightness of the ribbon body (alpha blended, quarter steps). 1 keeps the colours true.")] public float sweepBright = 1f;
        [Tooltip("HDR brightness of the lighter core line down the ribbon middle (alpha blended, quarter steps).")] public float sweepCoreBright = 1f;
        [Tooltip("Alpha of the core line against the body.")] [Range(0, 1)] public float sweepCoreAlpha = 0.5f;
        [Tooltip("How far the core line goes from the ribbon colour toward white (0 = ribbon colour).")] [Range(0, 1)] public float sweepCoreLight = 0.35f;
        [Tooltip("Share of the board rim each ribbon wraps once it reaches it (three ribbons, 0.34 each closes the ring).")] [Range(0, 1)] public float sweepRimShare = 0.34f;

        [Header("Board glints (impact)")]
        [Tooltip("Size of the star glint on each gem, canvas pixels.")] public float glintSize = 60;
        [Tooltip("Peak alpha of each glint.")] [Range(0, 1)] public float glintAlpha = 0.8f;
        [Tooltip("HDR brightness of the glints.")] public float glintBright = 2f;
        [Tooltip("Seconds each glint lasts.")] public float glintLife = 0.32f;
        [Tooltip("Canvas pixels per second the glint wave runs out from her card.")] public float glintSpeed = 3600;

        [Header("Painted clock plate (impact, only when the hero has an -fx plate)")]
        [Tooltip("Plate width on screen, canvas pixels; the painted ring then spans the board.")] public float plateWidth = 1100;
        [Tooltip("Plate centre from the board centre, canvas pixels (the painted ring sits a little above the plate middle).")] public Vector2 plateOffset = new Vector2(0, -74);
        [Tooltip("Starting scale of the slam (1.3 = 130%).")] public float plateSlam = 1.3f;
        [Tooltip("Degrees the plate turns as it stops (the clock stops).")] public float plateSpin = -28f;
        [Tooltip("Seconds the slam takes.")] public float plateSlamTime = 0.12f;
        [Tooltip("Alpha of the plate on its painted ring (alpha blended, so the gems under the ring take the art colour and never add up to white).")] [Range(0, 1)] public float plateAlpha = 0.8f;
        [Tooltip("Alpha cap inside the middle of the plate, so the gems under it keep their colour.")] [Range(0, 1)] public float plateMidAlpha = 0.4f;
        [Tooltip("Alpha at the very centre of the plate; it rises to the mid cap at the edge of the middle.")] [Range(0, 1)] public float plateCentreAlpha = 0.2f;
        [Tooltip("Radius of the capped middle as a share of half the plate width (0.6 = the middle 60%).")] [Range(0, 1)] public float plateMid = 0.6f;
        [Tooltip("Radius, share of half the plate width, where the alpha is back to full on the painted ring.")] [Range(0, 1.5f)] public float plateRing = 0.8f;
        [Tooltip("Radius, share of half the plate width, past which the plate fades out (just past the painted ring, so the art background does not cover the card row).")] public float plateOuter = 0.97f;
        [Tooltip("Width of the fade past plateOuter, share of half the plate width.")] public float plateFade = 0.1f;
        [Tooltip("HDR brightness of the plate (alpha blended, quarter steps).")] public float plateBright = 1f;
        [Tooltip("Seconds on screen in fast mode.")] public float plateLifeFast = 0.45f;
        [Tooltip("Seconds on screen in full mode.")] public float plateLifeFull = 0.7f;

        [Header("Clock ring")]
        [Tooltip("Board centre, canvas pixels. Only x is read: y follows the board (FightLayout.BoardTop - 500), so the clock and rim wrap the board wherever it sits.")] public Vector2 boardCentre = new Vector2(540, 722);
        [Tooltip("Clock ring radius, canvas pixels (the board is 1000 wide, so 500 keeps it on the board).")] public float clockRadius = 500;
        /// <summary>The board centre this frame: boardCentre.x, and y from the board's top edge.</summary>
        public Vector2 Board => new Vector2(boardCentre.x, FightLayout.BoardTop - 500);
        public int beads = 24;
        public float beadSize = 30;
        public float majorBeadSize = 96;
        [Tooltip("Extra bead growth at the flare (0.8 = 80%).")] public float beadFlare = 0.8f;
        public float dialScale = 2.05f;
        public float dialAlpha = 0.15f;
        [Tooltip("Extra dial alpha at the flare; dialAlpha plus this stays at or under ringSoftAlpha.")] public float dialFlareAlpha = 0.15f;
        public float handLength = 0.92f;
        [Tooltip("Clock hand width at its root, canvas pixels.")] public float handWidth = 8;
        [Tooltip("HDR brightness of the gold clock hand (additive, quarter steps; above 1 it clips to lemon).")] public float handBright = 1f;
        public float handGlowSize = 120;
        [Range(0, 1)] public float handGlowAlpha = 0.5f;
        public float handRingFrom = 0.9f;
        public float handRingTo = 1.1f;

        [Header("Impact")]
        public float impactRingFrom = 50;
        public float impactRingTo = 420;
        public float impactGlowSize = 480;
        public float frostScale = 1.2f;
        [Tooltip("Shake tier of the hit (vfx-spec: a light, fast S4).")] public int impactShake = 4;

        [Header("Card afterimages")]
        public int afterCount = 3;
        public float stepOut = 34;
        [Tooltip("Alpha of the first gold afterimage of each card. Kept low: three flat card sized plates add up and wash the card row out.")] public float afterAlpha = 0.12f;
        public float afterAlphaStep = 0.03f;
        [Tooltip("HDR brightness of the card afterimages and the card frames (additive, quarter steps).")] public float afterBright = 1f;
        public float afterDelay = 0.02f;
        public float slotDelay = 0.02f;
        [Tooltip("Seconds the gold frame on each standing card lasts.")] public float frameAlpha = 0.32f;
        public int streakCount = 8;
        public float streakAngle = 180;
        public float streakArc = 20;
        public float streakSpeedMin = 900;
        public float streakSpeedMax = 1500;
        public float streakRadius = 160;
        public float streakLifeMin = 0.2f;
        public float streakLifeMax = 0.35f;

        [Header("Rush rim (stays on the board while Rush lasts)")]
        [Tooltip("Half the side of the rim square, canvas pixels from the board centre (the board is 1000 wide).")] public float rimHalf = 502;
        [Tooltip("Width of the lit countdown line, canvas pixels.")] public float rimLine = 20;
        [Tooltip("Soft glow under the lit line: its width is the line width plus this, canvas pixels, so the glow shows past the opaque line.")] public float rimGlowWidth = 40;
        [Range(0, 1)] public float rimGlowAlpha = 0.4f;
        [Tooltip("Width of the dark track under the line, canvas pixels. It covers the plain HUD rush frame.")] public float rimTrack = 24;
        [Tooltip("Colour of the dark track (the part of the clock already run out).")] public Color rimTrackColour = new Color(0.353f, 0.227f, 0.063f, 0.8f);
        [Tooltip("HDR brightness of the lit line (alpha blended, quarter steps; 1 keeps #FFC23A gold).")] public float rimBright = 1f;
        [Tooltip("Seconds the line takes to draw round the board when Rush starts.")] public float rimDrawIn = 0.3f;
        [Tooltip("Seconds the start flare takes to settle.")] public float rimFlareTime = 0.5f;
        [Tooltip("Soft glow dots along the lit line.")] [Min(4)] public int rimHaloDots = 64;
        [Tooltip("Size of each glow dot, canvas pixels.")] public float rimHaloSize = 120;
        [Tooltip("Alpha of the glow dots; 0 leaves them out (the glow strip under the line does that job now).")] [Range(0, 1)] public float rimHaloAlpha = 0f;
        [Tooltip("Hour marks round the rim; each goes out as the countdown passes it.")] [Min(1)] public int rimTicks = 12;
        [Tooltip("Size of a lit hour mark, canvas pixels.")] public float rimTickSize = 64;
        [Tooltip("Size of a spent hour mark, canvas pixels.")] public float rimTickOffSize = 18;
        [Tooltip("Size of the bright star at the head of the countdown, canvas pixels.")] public float rimHeadSize = 110;
        [Tooltip("Extra brightness on each whole second of Rush (the clock tick).")] public float rimPulse = 0.35f;
        [Tooltip("Rush seconds left when the rim turns coral and ticks twice as fast.")] public float rimWarnAt = 1.5f;
        [Tooltip("Colour of the whole rim in the last seconds of Rush (#FF6A3D), at full alpha.")] public Color rimWarnColour = new Color(1f, 0.416f, 0.239f);
        [Tooltip("Colour of the dark track in the warning, so the whole edge reads coral.")] public Color rimWarnTrack = new Color(0.45f, 0.17f, 0.09f, 0.9f);
        [Tooltip("Lit line width at the low and high end of the warning pulse, canvas pixels.")] public Vector2 rimWarnWidth = new Vector2(20, 30);
        [Tooltip("Warning pulses per Rush second.")] public float rimWarnHz = 4f;
        [Tooltip("Seconds of fake Rush in a Lab preview, where the rules do not run.")] public float rimPreviewRush = 4f;

        [Header("Rush motes (rise off the board while Rush lasts)")]
        [Tooltip("Motes per second.")] public float moteRate = 24;
        public float moteLifeMin = 1.2f;
        public float moteLifeMax = 2.1f;
        public float moteSpeedMin = 20;
        public float moteSpeedMax = 70;
        [Tooltip("Smallest mote core, canvas pixels (its soft glow is moteGlow times wider).")] public float moteSizeMin = 14;
        public float moteSizeMax = 28;
        [Tooltip("Glow size as a multiple of the core.")] public float moteGlow = 2f;
        [Tooltip("HDR brightness of the motes (alpha blended, quarter steps); 1 keeps them gold instead of white.")] public float moteBright = 1f;
        [Tooltip("Deep end of the mote colours (#FFB020); the light end is softGold.")] public Color moteDeep = new Color(1f, 0.69f, 0.125f);
        [Tooltip("Radius of the disc the motes start in, canvas pixels from the board centre.")] public float moteRadius = 470;
        [Tooltip("Upward pull, canvas pixels per second squared.")] public float moteRise = 150;
        [Tooltip("Wobble, canvas pixels.")] public float moteNoise = 26;

        [Header("Rush end beat")]
        [Tooltip("Seconds the rim takes to flare, open out and fade when Rush runs out.")] public float endLife = 0.35f;
        [Tooltip("How far the rim opens out as it fades (0.02 = 2%: 502 to 512 px, so it stays inside the board).")] public float endGrow = 0.02f;
        public float endRingFrom = 300;
        [Tooltip("Largest end ring radius, canvas pixels. 480 keeps it inside the board (x 60 to 1020), off the card names and the Strike label.")] public float endRingTo = 480;
        public float endGlowSize = 760;
        [Range(0, 1)] public float endRingAlpha = 0.9f;
        [Tooltip("HDR brightness of the end ring (additive, quarter steps; above 1 it clips to lemon).")] public float endRingBright = 1f;
        [Tooltip("Gold rays thrown from the board corners at the end (shared out over the four corners).")] [Min(4)] public int endRays = 12;
        [Tooltip("Length of each corner ray, canvas pixels.")] public float endRayLength = 160;
        [Tooltip("Width of each corner ray at its root, canvas pixels.")] public float endRayWidth = 28;
        [Tooltip("Degrees the rays of one corner fan over, centred on the corner's outward direction (see endRayLean).")] public float endRaySpread = 40;
        [Tooltip("How far each corner fan leans off the vertical toward the diagonal (1 = the true diagonal). The board reaches almost to the screen sides, so a diagonal fan would leave the frame.")] [Range(0, 1)] public float endRayLean = 0.25f;
        [Tooltip("Seconds a corner ray takes to shoot out to full length.")] public float endRayGrow = 0.07f;
        [Tooltip("Seconds a corner ray lasts.")] public float endRayLife = 0.45f;
        [Tooltip("HDR brightness of the corner rays (alpha blended) and the end card frame (additive), quarter steps.")] public float endRayBright = 1f;
        [Tooltip("Alpha of the corner rays. Across one fan the colour runs from sun gold #FFC23A to amber #FF9F1C.")] [Range(0, 1)] public float endRayAlpha = 0.9f;
    }
}
