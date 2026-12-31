using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Frenzy.cs and Abilities/FrenzySig.cs (Sola's Quickstep: the dance in the band, the
    /// ribbons, the clock, the painted plate, and the Rush rim that stays on the board while Rush lasts). The beat windows
    /// stay in code.</summary>
    public sealed class FrenzyTuning : TuningAsset
    {
        [Header("Colours")]
        [Tooltip("Deep amber for big shapes, so they stay gold under bloom instead of clipping to white.")] public Color amber = new Color(1f, 0.6f, 0.12f);
        [Tooltip("The coral red of her ribbons in the painted art.")] public Color coral = new Color(1f, 0.38f, 0.3f);
        [Tooltip("Frozen boss silhouette tint.")] public Color frost = new Color(0.78f, 0.84f, 0.95f);
        [Tooltip("Vignette and impact frame fill.")] public Color goldFill = new Color(0.29f, 0.2f, 0.06f);
        [Tooltip("Sun gold #FFC23A: ribbons, rays, the rim line, the clock hand. Read at intensity near 1 so it stays gold, not lemon.")] public Color sunGold = new Color(1f, 0.761f, 0.227f);
        [Tooltip("Sun amber #FF9F1C: the third ribbon and every other sun ray.")] public Color sunAmber = new Color(1f, 0.624f, 0.11f);
        [Tooltip("Coral #FF7A59 of the second ribbon.")] public Color ribbonCoral = new Color(1f, 0.478f, 0.349f);
        [Tooltip("Soft gold #FFD36B: the big faint rings and the hand glow.")] public Color softGold = new Color(1f, 0.827f, 0.42f);
        [Tooltip("Alpha of the big faint rings (dial, hand ring), so they read as gold light and not a white circle.")] [Range(0, 1)] public float ringSoftAlpha = 0.3f;
        public float frostAlpha = 0.5f;
        public float frostFadeAlpha = 0.55f;

        [Header("World")]
        [Tooltip("Saturation drain through the wind-up; it lifts at the release so the gold payoff keeps its colour.")] public float drainBefore = -50f;
        [Tooltip("Story times the colour drains over: only in the last beat before the release, so she is seen in full colour.")] public Vector2 drainTime = new Vector2(0.55f, 0.61f);
        [Tooltip("Saturation drain on the impact, which seeps back. 0 keeps the payoff in full colour.")] public float drainAfter = 0f;

        [Header("Ribbons across the board (release to impact)")]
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
        public Vector2 Board => new Vector2(boardCentre.x, FightLayout.BoardMid.y);
        /// <summary>Half the height of the rim: rimHalf on the usual five rows.</summary>
        public float RimTall => rimHalf + (FightLayout.BoardHeight - 1000) * 0.5f;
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
        public float frostScale = 1.2f;

        [Header("Gold rim on each hero")]
        public float slotDelay = 0.02f;
        [Tooltip("Seconds the gold frame on each standing card lasts.")] public float frameAlpha = 0.32f;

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

        [Header("Build plan A (15 Dec): the dance and the release")]
        [Tooltip("Glints off her wrist and her bells while she dances, a second for each trail (one trail with Fast effects).")] public HeroBandTuning.Motes bellTrail = new HeroBandTuning.Motes { art = "sun-glint", tint = new Color(1f, 0.82f, 0.42f), bright = 1.2f, perSecond = 20, atStart = 0, size = new Vector2(26, 58), life = new Vector2(0.3f, 0.55f), speed = new Vector2(20, 80), angle = -90, arc = 140, wobble = 0, spin = 60 };
        [Tooltip("Height of each of her two hops, canvas pixels.")] public float danceHop = 50;
        [Tooltip("Real seconds the first gold silhouette is behind her; the second is twice that.")] public float echoDelay = 0.06f;
        [Tooltip("Alpha of the first silhouette; the second has half.")] [Range(0, 1)] public float echoAlpha = 0.55f;
        [Tooltip("The soft sun flare where the ribbons leave her wrist: size, alpha, real seconds.")] public float flareSize = 560;
        [Range(0, 1)] public float flareAlpha = 0.7f;
        public float flareLife = 0.34f;
        [Tooltip("Real seconds between one ribbon and the next.")] public float ribbonGap = 0.012f;
        [Tooltip("Glints behind each ribbon's leading end, a second.")] public HeroBandTuning.Motes headTrail = new HeroBandTuning.Motes { art = "sun-glint", tint = new Color(1f, 0.82f, 0.42f), bright = 1.2f, perSecond = 25, atStart = 1, size = new Vector2(34, 72), life = new Vector2(0.3f, 0.5f), speed = new Vector2(20, 90), angle = -90, arc = 180, wobble = 0, spin = 60 };
        [Tooltip("Width of the painted knot and bell at each ribbon's leading end (sun-ribbon-tip, when that file is there).")] public float ribbonTip = 240;
        [Tooltip("How far behind the middle of that picture the drawn ribbon starts, as a share of its width: under the painted tails, so the knot and the bell lead alone.")] public float ribbonTipBack = 0.3f;
        [Tooltip("The contact mark of her small hit on the boss: long side in canvas pixels, seconds on screen, seconds at full strength, brightness.")] public Vector4 contact = new Vector4(480, 0.4f, 0.18f, 1.6f);
        [Tooltip("Canvas pixels it stands back from the middle of the boss, toward her, clear of the number.")] public float contactBack = 120;
        [Tooltip("Reduced motion: size of the glow on her wrist.")] public float calmGlow = 320;
        [Tooltip("Reduced motion: thickness of the line from her wrist to the board.")] public float calmLine = 40;

        [Header("Build plan A: time stops, then Rush")]
        [Tooltip("Glints that hang over the board at the stop: a count. Keep the two life numbers the same, so they all fall together.")] public HeroBandTuning.Motes hangGlints = new HeroBandTuning.Motes { art = "sun-glint", tint = new Color(1f, 0.82f, 0.42f), bright = 1.3f, perSecond = 24, size = new Vector2(44, 92), life = new Vector2(0.7f, 0.7f), speed = Vector2.zero, wobble = 0, spin = 0 };
        [Tooltip("Real seconds they hang before they fall.")] public float hangTime = 0.12f;
        [Tooltip("Pull once they fall, canvas pixels a second squared.")] public float hangFall = 1900;
        [Tooltip("Glints off the leading end of the Rush rim, a second. They stop while the clock waits for a cascade.")] public HeroBandTuning.Motes rimTrail = new HeroBandTuning.Motes { art = "sun-glint", tint = new Color(1f, 0.82f, 0.42f), bright = 1.1f, perSecond = 10, atStart = 0, size = new Vector2(28, 54), life = new Vector2(0.5f, 0.9f), speed = new Vector2(20, 80), angle = -90, arc = 160, wobble = 0, spin = 60 };

        [Header("Moving sheet (flip-light-flash)")]
        [Tooltip("Width of the flash where the ribbons leave her wrist, canvas pixels.")] public float flareFlip = 430;
    }
}
