using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Frenzy.cs and Abilities/FrenzySig.cs (Sola's Quickstep: afterimages, sun burst,
    /// ribbons, clock, painted plate, and the Rush rim that stays on the board while Rush lasts). The beat windows stay in
    /// code. Part 9 H4 changed the drain, the bead sizes and dropped the thin speed lines.</summary>
    public sealed class FrenzyTuning : TuningAsset
    {
        [Header("Colours")]
        public Color gold = new Color(1f, 0.82f, 0.3f);
        public Color pale = new Color(1f, 0.96f, 0.8f);
        [Tooltip("Deep amber for big shapes, so they stay gold under bloom instead of clipping to white.")] public Color amber = new Color(1f, 0.6f, 0.12f);
        [Tooltip("The coral red of her ribbons in the painted art.")] public Color coral = new Color(1f, 0.38f, 0.3f);
        [Tooltip("Frozen boss silhouette tint.")] public Color frost = new Color(0.78f, 0.84f, 0.95f);
        [Tooltip("Vignette and impact frame fill.")] public Color goldFill = new Color(0.29f, 0.2f, 0.06f);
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
        public float releaseGlowSize = 320;
        public float releaseRingFrom = 30;
        public float releaseRingTo = 240;

        [Header("Sun burst from her card (release)")]
        [Tooltip("Rays in the burst.")] [Min(1)] public int sunRays = 14;
        [Tooltip("Longest ray, canvas pixels from the card top.")] public float sunRayLength = 760;
        [Tooltip("Ray width at its root, canvas pixels.")] public float sunRayWidth = 66;
        [Tooltip("Seconds the rays take to shoot out to full length.")] public float sunRayGrow = 0.14f;
        [Tooltip("Seconds the burst lasts (real time, the same in fast and full mode).")] public float sunLife = 0.55f;
        [Tooltip("Degrees per second the burst turns.")] public float sunSpin = 36f;
        [Tooltip("Size of the sun core glow, canvas pixels.")] public float sunCoreSize = 460;
        [Tooltip("Size of the four point star in the core, canvas pixels.")] public float sunStarSize = 340;

        [Header("Ribbons across the board (release to impact)")]
        [Tooltip("Seconds a ribbon head takes from her card, across the board, onto the board rim (real time).")] public float sweepTravel = 0.4f;
        [Tooltip("Seconds the ribbons take to fade once they lie on the rim.")] public float sweepFade = 0.3f;
        [Tooltip("Length of each ribbon trail, canvas pixels.")] public float sweepTrail = 820;
        [Tooltip("Pieces per ribbon (more is smoother).")] [Min(2)] public int sweepSegments = 24;
        [Tooltip("Ribbon width at the head, canvas pixels.")] public float sweepWidth = 74;
        [Tooltip("Width of the bright core line as a share of the ribbon width.")] [Range(0, 1)] public float sweepCore = 0.28f;
        [Tooltip("How fast the ribbon twists along its length (radians per canvas pixel).")] public float sweepTwist = 0.011f;
        [Tooltip("Share of the board rim each ribbon wraps once it reaches it (three ribbons, 0.34 each closes the ring).")] [Range(0, 1)] public float sweepRimShare = 0.34f;

        [Header("Board glints (impact)")]
        [Tooltip("Size of the star glint on each gem, canvas pixels.")] public float glintSize = 150;
        [Tooltip("Seconds each glint lasts.")] public float glintLife = 0.32f;
        [Tooltip("Canvas pixels per second the glint wave runs out from her card.")] public float glintSpeed = 3600;

        [Header("Painted clock plate (impact, only when the hero has an -fx plate)")]
        [Tooltip("Plate width on screen, canvas pixels; the painted ring then spans the board.")] public float plateWidth = 1100;
        [Tooltip("Plate centre from the board centre, canvas pixels (the painted ring sits a little above the plate middle).")] public Vector2 plateOffset = new Vector2(0, -74);
        [Tooltip("Starting scale of the slam (1.3 = 130%).")] public float plateSlam = 1.3f;
        [Tooltip("Degrees the plate turns as it stops (the clock stops).")] public float plateSpin = -28f;
        [Tooltip("Seconds the slam takes.")] public float plateSlamTime = 0.12f;
        [Range(0, 1)] public float plateAlpha = 0.95f;
        [Tooltip("Seconds on screen in fast mode.")] public float plateLifeFast = 0.45f;
        [Tooltip("Seconds on screen in full mode.")] public float plateLifeFull = 0.7f;

        [Header("Clock ring")]
        public Vector2 boardCentre = new Vector2(540, 1100);
        public float clockRadius = 540;
        public int beads = 24;
        public float beadSize = 30;
        public float majorBeadSize = 96;
        [Tooltip("Extra bead growth at the flare (0.8 = 80%).")] public float beadFlare = 0.8f;
        public float dialScale = 2.05f;
        public float dialAlpha = 0.35f;
        public float dialFlareAlpha = 0.65f;
        public float handLength = 0.92f;
        public float handWidth = 26;
        public float handGlowSize = 220;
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
        public float afterAlpha = 0.32f;
        public float afterAlphaStep = 0.07f;
        public float afterDelay = 0.02f;
        public float slotDelay = 0.02f;
        public float frameAlpha = 0.32f;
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
        [Tooltip("Width of the lit countdown line, canvas pixels.")] public float rimLine = 14;
        [Tooltip("Width of the dark track under the line, canvas pixels. It covers the plain HUD rush frame.")] public float rimTrack = 24;
        [Tooltip("Colour of the dark track (the part of the clock already run out).")] public Color rimTrackColour = new Color(0.22f, 0.14f, 0.04f, 0.9f);
        [Tooltip("HDR brightness of the lit line.")] public float rimBright = 2.6f;
        [Tooltip("Seconds the line takes to draw round the board when Rush starts.")] public float rimDrawIn = 0.3f;
        [Tooltip("Seconds the start flare takes to settle.")] public float rimFlareTime = 0.5f;
        [Tooltip("Soft glow dots along the lit line.")] [Min(4)] public int rimHaloDots = 64;
        [Tooltip("Size of each glow dot, canvas pixels.")] public float rimHaloSize = 120;
        [Range(0, 1)] public float rimHaloAlpha = 0.32f;
        [Tooltip("Hour marks round the rim; each goes out as the countdown passes it.")] [Min(1)] public int rimTicks = 12;
        [Tooltip("Size of a lit hour mark, canvas pixels.")] public float rimTickSize = 64;
        [Tooltip("Size of a spent hour mark, canvas pixels.")] public float rimTickOffSize = 18;
        [Tooltip("Size of the bright star at the head of the countdown, canvas pixels.")] public float rimHeadSize = 110;
        [Tooltip("Extra brightness on each whole second of Rush (the clock tick).")] public float rimPulse = 0.35f;
        [Tooltip("Rush seconds left when the rim turns coral and ticks twice as fast.")] public float rimWarnAt = 1.5f;
        [Tooltip("Seconds of fake Rush in a Lab preview, where the rules do not run.")] public float rimPreviewRush = 4f;

        [Header("Rush motes (rise off the board while Rush lasts)")]
        [Tooltip("Motes per second.")] public float moteRate = 24;
        public float moteLifeMin = 1.2f;
        public float moteLifeMax = 2.1f;
        public float moteSpeedMin = 20;
        public float moteSpeedMax = 70;
        public float moteSizeMin = 18;
        public float moteSizeMax = 40;
        [Tooltip("Radius of the disc the motes start in, canvas pixels from the board centre.")] public float moteRadius = 470;
        [Tooltip("Upward pull, canvas pixels per second squared.")] public float moteRise = 150;
        [Tooltip("Wobble, canvas pixels.")] public float moteNoise = 26;

        [Header("Rush end beat")]
        [Tooltip("Seconds the rim takes to flare, open out and fade when Rush runs out.")] public float endLife = 0.35f;
        [Tooltip("How far the rim opens out as it fades (0.06 = 6%).")] public float endGrow = 0.07f;
        public float endRingFrom = 420;
        public float endRingTo = 780;
        public float endGlowSize = 760;
    }
}
