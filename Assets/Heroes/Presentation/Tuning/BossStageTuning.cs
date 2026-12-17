using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of the boss target marker, aim line and attack beats (BossStage.cs). Defaults are the values the
    /// code used before part 8. Sizes are canvas pixels of the 1080 x 2400 design.</summary>
    public sealed class BossStageTuning : TuningAsset
    {
        [Header("Beat tails (seconds from the hit to the end of the beat)")]
        public float tailStrike = 0.36f;
        public float tailSweep = 0.6f;
        public float tailFrost = 0.5f;
        public float tailSlash = 0.54f;
        public float tailSilence = 0.43f;
        public float tailDrain = 0.7f;
        public float tailMega = 0.8f;
        public float tailFizzle = 0.25f;
        [Tooltip("Tail of any other beat, such as a piece or spike.")] public float tailOther = 0.2f;

        [Header("Marker frame")]
        [Tooltip("Half size of the marker around one card.")] public Vector2 cardHalf = new Vector2(105, 245);
        [Tooltip("Half size of the marker around a whole row (sweeps).")] public Vector2 rowHalf = new Vector2(505, 245);
        [Tooltip("Centre of the row marker.")] public Vector2 rowCentre = new Vector2(540, 325);
        [Tooltip("Canvas pixels above the boss centre where the piece-turn chip sits.")] public float pieceChipRise = 260;
        [Tooltip("Length of each bracket arm.")] public float armLength = 46;
        [Tooltip("Bracket thickness at Lock and Fire.")] public float armThick = 8;
        [Tooltip("Bracket thickness while only watching.")] public float armThickWatch = 5;
        [Tooltip("Thickness of the white core line over the bracket.")] public float coreThick = 2;
        [Tooltip("Extra distance of the second bracket pass a mega draws.")] public float megaPassGap = 12;
        [Tooltip("Pixels the brackets close in at Lock.")] public float lockInset = 6;
        [Tooltip("Extra pixels the brackets close in as Fire snaps in.")] public float fireExtraInset = 2;
        [Tooltip("Seconds the brackets take to close at Lock.")] public float lockClose = 0.12f;
        [Tooltip("Seconds Fire takes to snap in.")] public float fireSnap = 0.08f;
        [Tooltip("How much the marker swells and shrinks while locked (0.03 = 3%).")] public float lockPulse = 0.03f;
        [Tooltip("Share of the way the marker moves to its new spot each frame.")] [Range(0, 1)] public float follow = 0.35f;
        [Tooltip("Marker alpha while only watching, at the top of its pulse (part 9 fix: was 0.4; Lock is 1).")] [Range(0, 1)] public float watchAlpha = 0.6f;
        [Tooltip("Shortest time over which a Fire marker fades out after the hit.")] public float fireFadeMin = 0.05f;

        [Header("Kind chip")]
        [Tooltip("Canvas pixels under the card edge where the chip sits.")] public float chipBelow = 36;
        [Tooltip("Sideways nudge of the chip text.")] public float chipTextShift = 22;
        [Tooltip("Longest the chip text counts as, in pixels.")] public float chipMaxWidth = 900;
        [Tooltip("Padding added to the chip text width for the pill and icon.")] public float chipPad = 78;
        [Tooltip("Height of the chip pill.")] public float chipHeight = 50;
        [Tooltip("Canvas x range the chip centre is kept inside (part 9 fix), so the chip on an end card stays on screen.")] public Vector2 chipClampX = new Vector2(120, 960);
        [Tooltip("Pixels the chip pill keeps clear of the screen edges (part 9 fix).")] public float chipEdgePad = 8;
        [Tooltip("Alpha of the dark pill behind the chip.")] [Range(0, 1)] public float chipBackAlpha = 0.9f;
        [Tooltip("Alpha of the chip text while only watching.")] [Range(0, 1)] public float chipDimAlpha = 0.6f;
        [Tooltip("Icon size.")] public float iconSize = 34;
        [Tooltip("Icon size on the star of a mega warning.")] public float iconSizeMega = 46;
        [Tooltip("Pixels from the pill's left end to the icon centre.")] public float iconInset = 28;

        [Header("Aim line")]
        [Tooltip("Longest the solid Fire line stays, in seconds.")] public float fireAimMax = 0.2f;
        [Tooltip("Share of the wind up that the solid Fire line stays.")] public float fireAimShare = 0.6f;
        [Tooltip("Alpha of the dashed Lock line.")] [Range(0, 1)] public float lockLineAlpha = 0.8f;
        [Tooltip("Pixels above the card top where the line ends.")] public float aimEndRise = 4;
        [Tooltip("Most pixels below the boss centre where the line starts.")] public float aimStartMax = 170;
        [Tooltip("Share of the boss size below its centre where the line starts, when that is under the max.")] public float aimStartShare = 0.3f;
        [Tooltip("Thickness of the dashes of the locked line (part 9: was 4).")] public float aimThick = 7;
        [Tooltip("Length of one dash (part 9: was 6).")] public float dashLength = 14;
        [Tooltip("Distance from the start of one dash to the next (part 9: was 12).")] public float dashPitch = 24;
        [Tooltip("Pixels per second the dashes crawl toward the card (part 9: was 40).")] public float dashSpeed = 110;

        [Header("Urgency: the marker as the attack nears (part 9)")]
        [Tooltip("Pulses per second of a watching marker three or more moves out.")] public float watchPulseFar = 0.7f;
        [Tooltip("Pulses per second of a watching marker two moves out.")] public float watchPulseNear = 1.6f;
        [Tooltip("Share of the watching alpha that pulses (0 = steady).")] [Range(0, 1)] public float watchPulseDepth = 0.45f;
        [Tooltip("Bracket thickness while locked (the last move before the hit).")] public float lockArmThick = 12;
        [Tooltip("Bracket arm length while locked.")] public float lockArmLength = 64;
        [Tooltip("Size of the flat coloured wash over the marked card (part 9 fix: the card, was a 250 x 560 soft glow).")] public Vector2 cardWashSize = new Vector2(192, 470);
        [Tooltip("Size of the flat wash over the whole row while a sweep is locked (part 9 fix: was 1080 x 560).")] public Vector2 rowWashSize = new Vector2(992, 470);
        [Tooltip("Peak alpha of the card wash while locked (part 9 fix: was 0.34 additive; now a flat alpha fill).")] [Range(0, 1)] public float cardWashAlpha = 0.46f;
        [Tooltip("Share of the locked wash peak at the bottom of its 3 Hz throb, so Lock never dips below the watch peak.")] [Range(0, 1)] public float cardWashLow = 0.7f;
        [Tooltip("Peak brightness of the row wash while locked.")] [Range(0, 1)] public float rowWashAlpha = 0.2f;
        [Tooltip("Alpha of the wash at the top of its pulse while only watching, two moves out (part 9 fix: was 0.08).")] [Range(0, 1)] public float watchWashAlpha = 0.32f;
        [Tooltip("Alpha of the watch wash at the bottom of its pulse (part 9 fix).")] [Range(0, 1)] public float watchWashMin = 0.18f;
        [Tooltip("Seconds between the bracket pings that ripple out of a locked marker.")] public float pingPeriod = 0.66f;
        [Tooltip("Pixels a ping travels outward before it fades.")] public float pingGrow = 40;
        [Tooltip("Starting alpha of a ping.")] [Range(0, 1)] public float pingAlpha = 0.9f;
        [Tooltip("Extra scale the marker jumps by when the countdown drops a step, easing back.")] public float stepPunch = 0.14f;
        [Tooltip("Seconds the countdown punch takes to settle.")] public float stepPunchTime = 0.3f;
        [Tooltip("Scale of the kind chip while locked.")] public float chipLockScale = 1.18f;
        [Tooltip("Size of the glow that pops on the card when Fire snaps in.")] public float fireFlashSize = 420;
        [Tooltip("Seconds the Fire pop lasts.")] public float fireFlashLife = 0.22f;

        [Header("Urgency: the aim line while locked (part 9)")]
        [Tooltip("Thickness of the soft glow under the locked line.")] public float aimGlowThick = 22;
        [Tooltip("Brightness of the soft glow under the locked line.")] [Range(0, 1)] public float aimGlowAlpha = 0.22f;
        [Tooltip("Size of the bright bead that runs down the locked line.")] public float beadSize = 54;
        [Tooltip("Seconds a bead takes from the boss to the card.")] public float beadTime = 0.55f;
        [Tooltip("Thickness of the solid Fire line.")] public float fireAimThick = 9;
        [Tooltip("Canvas y (up from the bottom) of the board's bottom edge. The aim line is full strength only below it, in the gap between the board and the card; above it, over the board cells and the warning label, it fades.")] public float aimFullBelowY = 2000;
        [Tooltip("Share of its alpha the aim line keeps over the board and the warning label.")] [Range(0, 1)] public float aimDimAlpha = 0.35f;
        [Tooltip("Pixels over which the aim line blends from full to faded at the board edge.")] public float aimDimSoft = 16;

        [Header("Guard chip and bend (Orrin)")]
        [Tooltip("Shield chip size, the small hex with an arrow inside the marked card's top corner on the guard's side (part 9 fix: was 72).")] public float guardChipSize = 56;
        [Tooltip("Canvas y of the shield chip (part 9 fix: 520 is screen row 1880, inside the card top; was 330).")] public float guardChipY = 1520;
        [Tooltip("Canvas pixels from the marked card's centre to the chip centre, toward the guard (part 9 fix).")] public float guardChipFromCentre = 62;
        [Tooltip("Colour of the chip rim, the arrow and the shield flare.")] public Color guardColour = new Color(0.75f, 0.9f, 1f);
        [Tooltip("Seconds the chip takes to fade after the guarded hit lands.")] public float guardChipFade = 0.5f;
        [Tooltip("Size of the hex flare on the guard card where the shot bends in (part 9 fix: was 330).")] public float guardFlareSize = 140;
        [Tooltip("Colour of the hex flare (part 9 fix: #B060FF, was the pale guard colour).")] public Color guardFlareColour = new Color(0.69f, 0.376f, 1f);
        [Tooltip("Peak alpha of the hex flare (part 9 fix).")] [Range(0, 1)] public float guardFlareAlpha = 0.5f;
        [Tooltip("Material brightness of the hex flare (part 9 fix: was 2.6, which clipped it to white).")] public float guardFlareIntensity = 1f;
        [Tooltip("Seconds the flare starts before the hit.")] public float guardFlareLead = 0.04f;
        [Tooltip("Seconds the flare lasts.")] public float guardFlareLife = 0.4f;

        [Header("Hex and vulnerable: cracked glass on the boss")]
        [Tooltip("Reach of the cracks as a share of the boss size.")] public float glassReach = 0.42f;
        [Tooltip("Alpha of the cracks while the boss is hexed or vulnerable.")] [Range(0, 1)] public float glassSteady = 0.5f;
        [Tooltip("Seconds the cracks flare bright after a hit lands on a hexed or vulnerable boss.")] public float glassFlash = 0.26f;
        [Tooltip("Width of the white crack line (part 9 fix: was 5).")] public float glassWidth = 4;
        [Tooltip("Width of the dark line under it.")] public float glassShadow = 12;
        [Tooltip("Glow colour of the cracks while hexed.")] public Color glassHex = new Color(0.62f, 0.36f, 1f);
        [Tooltip("Glow colour of the cracks while only vulnerable (after a break).")] public Color glassVuln = new Color(1f, 0.78f, 0.35f);

        [Header("Boss flash")]
        [Tooltip("Seconds of white flash on the boss after a big hit.")] public float flashBig = 0.3f;
        [Tooltip("Seconds of white flash on the boss after a small hit.")] public float flashSmall = 0.08f;

        [Header("Mega charge")]
        [Tooltip("Size of the accent glow on the boss that steps up with each charged segment.")] public float chargeGlowSize = 760;
        [Tooltip("Glow at the start of the charge.")] public float chargeGlowBase = 0.12f;
        [Tooltip("Glow added by a full charge.")] public float chargeGlowStep = 0.5f;
        [Tooltip("Scale on the glow so the painted boss stays readable under it.")] [Range(0, 1)] public float chargeGlowScale = 0.6f;
        [Tooltip("Motes per 0.7 s drifting inward at the start of the charge.")] public float motesMin = 6;
        [Tooltip("Motes per 0.7 s drifting inward when fully charged.")] public float motesMax = 20;
        [Tooltip("Seconds a mote takes to reach the boss.")] public float moteLife = 0.7f;
        [Tooltip("Mote size.")] public float moteSize = 16;
        [Tooltip("Seconds the ring cracks stay thick after a hit grows them.")] public float crackFlash = 0.25f;

        [Header("Angry boss (the fight went past RulesTuning.rageAfter moves)")]
        [Tooltip("Moves of anger until the glow is at its strongest.")] public float angerFullAt = 15;
        [Tooltip("Colour of the glow behind the boss when it has just turned angry.")] public Color angerFrom = new Color(0.95f, 0.08f, 0.04f);
        [Tooltip("Colour at its strongest.")] public Color angerTo = new Color(1f, 0.16f, 0.05f);
        [Tooltip("Size of the glow at the start and at its strongest.")] public Vector2 angerSize = new Vector2(900, 1300);
        [Tooltip("Strength of the glow at the start and at its strongest.")] public Vector2 angerAlpha = new Vector2(0.9f, 1f);
        [Tooltip("Beats per second of the glow at the start and at its strongest.")] public Vector2 angerBeat = new Vector2(0.7f, 1.8f);
        [Tooltip("How much of the glow each beat takes away.")] [Range(0, 1)] public float angerDip = 0.35f;
        [Tooltip("Sparks rising round the boss per second, at the start and at its strongest.")] public Vector2 angerSparks = new Vector2(5, 22);
        [Tooltip("Size of a spark.")] public float angerSparkSize = 15;

        [Header("Lock telegraph on the hero (layout B)")]
        [Tooltip("Red rim round the locked target's figure: colour (alpha is ignored, see lockRimAlpha).")] public Color lockRimColour = new Color(1f, 0.25f, 0.22f, 1f);
        [Tooltip("Rim alpha low and high; it pulses between them.")] public Vector2 lockRimAlpha = new Vector2(0.5f, 0.9f);
        [Tooltip("Pulses per second of the rim and the strip glow.")] public float lockRimHz = 2f;
        [Tooltip("Push a Sweep's front gives each hero as it passes (right and up, canvas px), and the seconds out and back.")] public Vector2 rowPush = new Vector2(34, 8);
        public float rowPushTime = 0.3f;
        [Tooltip("Scale of the rim copy behind the figure (1.06 shows an edge).")] public float lockRimScale = 1.03f;
        [Tooltip("Red glow under the locked target's strip: size, canvas px (centred on the strip).")] public Vector2 lockStripGlow = new Vector2(260, 220);
        [Tooltip("Peak alpha of the strip glow.")] [Range(0, 1)] public float lockStripAlpha = 0.55f;
        [Tooltip("When the locked target changes (the Colossus strikes whoever hurt it most, so a big hit can move its aim), a red line runs from the old hero's head to the new one's: seconds it lives.")] public float jumpLife = 0.5f;
        [Tooltip("Seconds that line takes to reach the new hero.")] public float jumpDraw = 0.15f;
        [Tooltip("Thickness of that line, canvas px.")] public float jumpThick = 10f;
        [Tooltip("Size of the glow that pops on the new target when the line reaches it, canvas px.")] public float jumpPop = 260f;
        [Tooltip("Band (bottom, top) where the aim line is not drawn, canvas px above the target's body top (FightLayout.BodyTop), so it never runs through the Strike bubble over its head.")] public Vector2 aimSkipBand = new Vector2(20, 115);
    }
}
