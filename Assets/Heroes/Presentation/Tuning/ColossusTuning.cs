using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of the painted Hollow Colossus (Colossus.cs). Defaults are the values the code used before part 8.
    /// Points are normalised image points: u from the left, v from the bottom of the 1024x1536 painting.</summary>
    public sealed class ColossusTuning : TuningAsset
    {
        [Header("Figure placement")]
        [Tooltip("Width of the painted figure and break pose in body pixels.")] public float artW = 400;
        [Tooltip("Height of the painted figure and break pose in body pixels.")] public float artH = 600;
        [Tooltip("Image row (v from the bottom) of the lowest solid pixel of the standing figure; sits on the floor.")] public float figFeetV = 0.0423f;
        [Tooltip("Same for the break pose, which sags lower.")] public float brkFeetV = 0.0840f;

        [Header("Landmarks, standing figure")]
        [Tooltip("Knot eye centre.")] public Vector2 figEye = new Vector2(0.586f, 0.779f);
        [Tooltip("Hollow centre.")] public Vector2 figHollow = new Vector2(0.611f, 0.578f);
        [Tooltip("Shoulder of the big arm.")] public Vector2 figShoulder = new Vector2(0.293f, 0.740f);
        [Tooltip("Crown splinters, where the leaves fall from.")] public Vector2 figCrown = new Vector2(0.586f, 0.928f);

        [Header("Landmarks, break pose")]
        [Tooltip("Knot eye in the break pose.")] public Vector2 brkEye = new Vector2(0.750f, 0.608f);
        [Tooltip("Split hollow in the break pose.")] public Vector2 brkHollow = new Vector2(0.527f, 0.492f);

        [Header("Break")]
        [Tooltip("Seconds the break pose stays after a mega break.")] public float breakHold = 1.6f;

        [Header("Backdrop (-bg)")]
        [Tooltip("Multiply tint of the backdrop painting: lower is darker.")] public Color bgTint = new Color(0.42f, 0.36f, 0.48f, 1f);
        [Tooltip("Size of the backdrop panel in play pixels. 1140 tall and 103 down (was 1000 and 33): the backdrop reaches the ledge top at 1262 now that the hero row sits 140 px lower; the crop row moved 133 rows down with it, so the painting keeps its place behind the boss.")] public Vector2 bgSize = new Vector2(1080, 1140);
        [Tooltip("Play pixels from the boss centre to the backdrop centre.")] public Vector2 bgOffset = new Vector2(0, -103);
        [Tooltip("Row of the painting (pixels from the top of 1536) at the bottom edge of the crop, where the feet stand.")] public float bgBottomRow = 1465f;

        [Header("Glows on the painted figure")]
        [Tooltip("Size of the rot light behind the hollow.")] public Vector2 rotLightSize = new Vector2(210, 300);
        [Tooltip("Size of the glow inside the hollow.")] public Vector2 hollowGlowSize = new Vector2(120, 180);
        [Tooltip("Brightness of the hollow glow.")] public float hollowGlowIntensity = 0.35f;
        [Tooltip("Size of the knot eye glow.")] public Vector2 eyeSize = new Vector2(96, 96);
        [Tooltip("Size of the bright core of the knot eye.")] public Vector2 eyeCoreSize = new Vector2(22, 22);
        [Tooltip("Size of the rim glow behind the figure.")] public Vector2 auraSize = new Vector2(720, 760);
        [Tooltip("Position of the rim glow in body pixels.")] public Vector2 auraPos = new Vector2(0, 0);
        [Tooltip("Colour of the rim glow.")] public Color auraColour = new Color(0.32f, 0.16f, 0.42f);
        [Tooltip("Brightness of the rim glow.")] public float auraIntensity = 0.5f;

        [Header("Cutin band (-cutin)")]
        [Tooltip("Seconds the band stays.")] public float cutinLife = 0.6f;
        [Tooltip("Height of the band fully open, in play pixels.")] public float cutinHeight = 300f;
        [Tooltip("Seconds the band takes to snap open.")] public float cutinOpen = 0.08f;
        [Tooltip("Seconds the band takes to close.")] public float cutinClose = 0.12f;
        [Tooltip("Painting row (pixels from the top of 1024) of the bright eye the crop centres on.")] public float cutinEyeRow = 415f;
        [Tooltip("Share of the painting width that shows.")] public float cutinWidthShare = 0.92f;
        [Tooltip("Where the slow pan starts, as a share of the painting width.")] public float cutinPanStart = 0.02f;
        [Tooltip("How far the pan travels over the band's life, as a share of the painting width.")] public float cutinPanSpan = 0.06f;
        [Tooltip("Brightness of the top and bottom edge lines.")] public float cutinEdgeIntensity = 0.9f;
        [Tooltip("Peak brightness of the white pop when the band opens.")] public float cutinPopIntensity = 0.7f;
        [Tooltip("Seconds the white pop fades over.")] public float cutinPopFade = 0.12f;

        [Header("Wind-up: the shoulder gathers while an attack is locked (part 9)")]
        [Tooltip("Degrees the arm spring lifts while a strike is locked; the painted figure leans back with it.")] public float lockLiftStrike = 60;
        [Tooltip("Degrees the arm spring draws back while a sweep is locked.")] public float lockLiftSweep = 70;
        [Tooltip("Colour of the glow gathering at the big arm's shoulder (part 9 fix: #B060FF, drawn at intensity 1 so it stays violet).")] public Color gatherColour = new Color(0.69f, 0.376f, 1f);
        [Tooltip("Share of white in the small core of the shoulder glow (part 9 fix: was all white).")] [Range(0, 1)] public float gatherCoreWhite = 0.4f;
        [Tooltip("Size of the shoulder glow at rest of the wind-up.")] public float gatherSize = 190;
        [Tooltip("Size the shoulder glow adds when fully wound up.")] public float gatherGrow = 230;
        [Tooltip("Peak brightness of the shoulder glow.")] [Range(0, 1)] public float gatherAlpha = 0.9f;
        [Tooltip("Size of the white core of the shoulder glow as a share of the glow's size.")] [Range(0, 1)] public float gatherCoreShare = 0.3f;
        [Tooltip("Material brightness of the shoulder glow and the lock burst. Above 1 the violet clips to white.")] public float gatherIntensity = 1f;
        [Tooltip("Size of the burst at the shoulder on the frame the marker locks.")] public float lockBurstSize = 480;
        [Tooltip("Motes pulled into the shoulder when the marker locks.")] public int lockMotes = 18;
        [Tooltip("Extra scale of the knot eye when it flares (lock and release).")] public float eyeFlare = 0.9f;
        [Tooltip("Size of the green flash at the shoulder as the arm lets go.")] public float releaseGlow = 420;

        [Header("The bark arm: a root from the shoulder to the fist (part 9)")]
        [Tooltip("Arm width at the shoulder for a strike.")] public float rootWidthStrike = 58;
        [Tooltip("Arm width at the shoulder for Hollow Crush.")] public float rootWidthMega = 92;
        [Tooltip("Arm width at the wrist for a strike.")] public float rootWristStrike = 34;
        [Tooltip("Arm width at the wrist for Hollow Crush.")] public float rootWristMega = 56;
        [Tooltip("Pixels of dark outline added around the bark.")] public float rootOutline = 12;
        [Tooltip("Width of the dark rot seam down the arm.")] public float rootCore = 6;
        [Tooltip("Colour of the rot seam (#3A1A4A); its alpha is the seam's opacity.")] public Color rootSeam = new Color(0.227f, 0.102f, 0.290f, 0.8f);
        [Tooltip("Bark streaks running along the arm beside the seam.")] [Range(0, 3)] public int rootStreaks = 3;
        [Tooltip("Colour of the bark streaks (#8A6A4A).")] public Color rootStreak = new Color(0.541f, 0.416f, 0.290f, 1f);
        [Tooltip("Width of one bark streak.")] public float rootStreakWidth = 3;
        [Tooltip("Knots along the arm (part 9 fix).")] [Range(0, 6)] public int rootKnots = 5;
        [Tooltip("Pixels a knot bulges past the arm on each side (part 9 fix).")] public float knotBulge = 12;
        [Tooltip("Side twigs off the arm, each with leaves (part 9 fix).")] [Range(0, 2)] public int rootTwigs = 2;
        [Tooltip("Shortest and longest side twig, in pixels (part 9 fix).")] public Vector2 twigLen = new Vector2(40, 70);
        [Tooltip("Width of a side twig (part 9 fix).")] public float twigWidth = 8;
        [Tooltip("Size of a leaf on a twig (part 9 fix).")] public Vector2 twigLeaf = new Vector2(30, 18);
        [Tooltip("Width of the dark shadow edge down one side of the arm (part 9 fix).")] public float rootShadowWidth = 4;
        [Tooltip("Colour of the shadow edge (#4A3220) (part 9 fix).")] public Color rootShadow = new Color(0.290f, 0.196f, 0.125f, 1f);
        [Tooltip("Shortest and longest bark streak dash, in pixels; the gaps are as long again (part 9 fix: streaks were solid rails).")] public Vector2 streakDash = new Vector2(20, 50);
        [Tooltip("Bark colour of the arm.")] public Color rootBark = new Color(0.42f, 0.32f, 0.22f);
        [Tooltip("Outline colour of the arm.")] public Color rootDark = new Color(0.09f, 0.06f, 0.05f);
        [Tooltip("Pixels the overhand arm rises above the shoulder before it comes down the column.")] public float rootArc = 80;
        [Tooltip("Pixels the arm ripples sideways while it moves.")] public float rootWobble = 9;
        [Tooltip("Seconds the fist takes to reach from the shoulder to the top of the column (inside the wind-up).")] public float reachTime = 0.12f;
        [Tooltip("Seconds the fist stays in the crater before the arm pulls back.")] public float retractHold = 0.1f;
        [Tooltip("Seconds the arm takes to pull back into the shoulder.")] public float retractTime = 0.26f;
        [Tooltip("Canvas y where the fist starts its drop down the column (just under the boss panel).")] public float fistStartY = 1960;
        [Tooltip("Canvas y (up from the bottom) of the fist centre when it lands: 500 is the top third of the card, screen row 1900.")] public float fistLandY = 1420;

        [Tooltip("Sideways px and degrees the trunk leans back before a sweep; it swings the other way, further, as the fist comes in.")] public Vector2 sweepLean = new Vector2(44, 6);

        [Header("Slash: three claws rake the hero and run on down the gem column")]
        [Tooltip("Size of the hand, length of the thorn claws under it, and how far the stroke slants across the hero, each side of the middle, canvas px.")] public float clawHand = 210;
        public float clawLength = 170, clawSlant = 46;
        [Tooltip("Bark brown over the painted green thorns.")] public Color clawTint = new Color(1f, 0.74f, 0.62f);
        [Tooltip("Between two claw marks, and the width and light of one mark (at 1.5 and above it turns white).")] public float clawGap = 52, clawMark = 34, clawBright = 1.4f;
        [Tooltip("Seconds the marks take to run down the column, and seconds they stay before they thin out.")] public float clawRun = 0.14f, clawHold = 0.28f;

        [Header("Fist and impact (part 9)")]
        [Tooltip("Fist size for a strike.")] public float fistStrike = 270;
        [Tooltip("Outline colour of the fist and its knuckles (#4A3220).")] public Color fistOutline = new Color(0.290f, 0.196f, 0.125f, 1f);
        [Tooltip("Colour of the rim glow around the fist; its alpha is the glow's opacity.")] public Color fistRim = new Color(0.76f, 0.36f, 1f, 0.5f);
        [Tooltip("Fist size for Hollow Crush. The drawn fist is about 0.7 of this wide and 0.9 tall: 335 gives about 235 x 300 (part 9 fix: was 420).")] public float fistMega = 335;
        [Tooltip("Share of the fist height, from the top, that carries moss (part 9 fix).")] [Range(0, 1)] public float fistMossTop = 0.25f;
        [Tooltip("How far the moss edge wanders up and down, in fist units (part 9 fix).")] public float fistMossRagged = 0.12f;
        [Tooltip("Size of the fist that sweeps the row, canvas px (the painting fills about 0.7 of it across the knuckles, so 410 stands 290 tall).")] public float clubSweep = 410;
        [Tooltip("Length of the forearm behind that fist, canvas px, and its width as a share of the fist's size (0.6 matches the painted wrist).")] public float sweepArmLength = 320, sweepArmWide = 0.6f;
        [Tooltip("Canvas y of the sweep club as it crosses the cards.")] public float clubY = 1420;
        [Tooltip("Fading copies trailing the fist as it drops.")] public int trailCopies = 4;
        [Tooltip("Seconds between trail copies.")] public float trailGap = 0.05f;
        [Tooltip("Ground cracks from a strike.")] public int cracksStrike = 6;
        [Tooltip("Ground cracks from Hollow Crush.")] public int cracksMega = 10;
        [Tooltip("Ground cracks per card from a sweep.")] public int cracksSweep = 3;
        [Tooltip("Shortest and longest crack of a strike, in pixels.")] public Vector2 crackLenStrike = new Vector2(70, 120);
        [Tooltip("Shortest and longest crack of Hollow Crush, in pixels.")] public Vector2 crackLenMega = new Vector2(90, 150);
        [Tooltip("Shortest and longest crack of a sweep, in pixels.")] public Vector2 crackLenSweep = new Vector2(40, 80);
        [Tooltip("Crack width of a strike (the mega is 1.5 times).")] public float crackWidth = 11;
        [Tooltip("Canvas y band (up from the bottom) the cracks stay inside: along the ledge at the heroes' feet (ledge top 1262), so no crack lies over a figure.")] public Vector2 crackArtY = new Vector2(1255, 1305);
        [Tooltip("Half width the cracks stay inside around the card centre (the mega is 1.6 times).")] public float crackArtHalfW = 88;
        [Tooltip("Colour of the glowing crack seam (#C8A0FF); its alpha is the seam's opacity.")] public Color crackSeam = new Color(0.784f, 0.627f, 1f, 0.7f);
        [Tooltip("Opacity of the dark line under each crack.")] [Range(0, 1)] public float crackDarkAlpha = 0.7f;
        [Tooltip("Seconds the cracks stay, fading over the last 40%.")] public float crackLife = 0.9f;
        [Tooltip("Rot-violet embers rising from the crater after a strike (twice for the mega).")] public int aftermathEmbers = 12;

        [Header("Sweep arc (part 9 fix)")]
        [Tooltip("Colour of the arc and glow that ride the sweep front (#9AD27A); its alpha is the most the wisps and the front glow show over the figures (never above 0.25).")] public Color sweepArc = new Color(0.604f, 0.824f, 0.478f, 0.35f);
        [Tooltip("Soft puffs in the sweep's wake, drawn behind the hero figures, and the canvas pixels between them along the wake.")] public int sweepPuffs = 9;
        public float sweepPuffGap = 62;
        [Tooltip("Canvas pixels the puffs and wisps scatter above and below the club's height, so the wake has a ragged edge.")] public float sweepPuffSpread = 60;
        [Tooltip("Brightness of the puff nearest the front; it falls to nothing along the wake.")] [Range(0, 1)] public float sweepPuffAlpha = 0.55f;
        [Tooltip("Unused since the wisps became soft streaks (sweepStreaks): five blunt wedges stacked behind the fist read as a grey box on the struck hero.")] public int sweepWisps = 5;
        [Tooltip("Soft streaks of light drawn in front of the figures in the sweep's wake. Each fades to nothing on every side.")] public int sweepStreaks = 3;
        [Tooltip("Brightness of those streaks as a share of the most a figure may be covered (sweepArc alpha, never above 0.25).")] [Range(0, 1)] public float sweepStreakAlpha = 0.7f;
        [Tooltip("Canvas pixels the front end of a streak trails behind the sweep front, least and most. The fist rides 30 px behind the front and its wrist ends about 140 px behind it, so the least keeps the streaks off the wrist.")] public Vector2 sweepStreakBack = new Vector2(170, 330);

        [Header("Fist: the wrist of the painted fist")]
        [Tooltip("Where the painted fist's flat-cut wrist is: its distance from the fist's centre as a share of the fist's size (the cut is near the top edge of colossus-fist.png). The arm ends here.")] [Range(0, 0.5f)] public float fistWristAt = 0.46f;
        [Tooltip("Width of the cut as a share of the fist's size. Sizes the bark knot that rounds the cut off.")] [Range(0.1f, 1)] public float fistWristWide = 0.4f;
        [Tooltip("Colour of the bark knot under the cut.")] public Color cuffColour = new Color(0.17f, 0.125f, 0.1f, 1f);
        [Tooltip("Opacity of the soft shade drawn over the cut line, which fades the fist's cut edge into the knot.")] [Range(0, 1)] public float cuffShade = 0.7f;

        [Header("Hit flash and charge on the figure (part 9 fix: the mega lock bleached it white)")]
        [Tooltip("Colour of the hit flash over the figure (#B060FF; was white).")] public Color flashTint = new Color(0.69f, 0.376f, 1f);
        [Tooltip("Most alpha the hit flash reaches over the figure.")] [Range(0, 1)] public float flashCap = 0.5f;
        [Tooltip("Material brightness of the hit flash (was 2).")] public float flashIntensity = 1f;
        [Tooltip("Most alpha of the rot light behind the hollow, however charged (was unbounded at brightness 2.6).")] [Range(0, 1)] public float rotLightMax = 0.75f;
        [Tooltip("Extra scale of the rot light at a full mega glow (was 0.5).")] public float rotLightGrow = 0.25f;
        [Tooltip("Material brightness of the charge cracks drawn on the figure (was 3, which clipped them to white).")] public float chargeCrackIntensity = 1.2f;
        [Tooltip("Material brightness of the green break cracks on the figure (was 2.5).")] public float splitCrackIntensity = 1.3f;
        [Tooltip("Colour of the boss stage's mega charge glow over this boss (#B060FF).")] public Color chargeGlowColour = new Color(0.69f, 0.376f, 1f);
        [Tooltip("Share of the boss stage's mega charge glow this boss keeps (the glow runs at brightness 2, so 0.5 here is alpha 0.5 at brightness 1 at most).")] [Range(0, 1)] public float chargeGlowShare = 0.5f;
        [Tooltip("Colour of the boss stage's card wash under this boss's marker (#B060FF).")] public Color washColour = new Color(0.69f, 0.376f, 1f);

        [Header("Lock telegraph: the root crack in the gap above the cards (part 9 fix)")]
        [Tooltip("Canvas y of the crack at the screen edge; the gap between the board and the cards is about 562 to 590.")] public float teleCrackY0 = 1270;
        [Tooltip("Canvas y of the crack where it reaches the marked card.")] public float teleCrackYEnd = 1265;
        [Tooltip("Pixels the crack zigzags up and down (part 9 fix: was 4).")] public float teleCrackWobble = 2;
        [Tooltip("Canvas x the crack starts from at the screen edge on the right (the left start mirrors it) (part 9 fix: was off screen at 1110).")] public float teleCrackStartX = 1040;
        [Tooltip("Width of the crack line (part 9 fix: was 3 to 8 and pulsing).")] public float teleCrackWidth = 6;
        [Tooltip("Colour of the crack (#B060FF); its alpha is the crack's opacity (part 9 fix).")] public Color teleCrackColour = new Color(0.69f, 0.376f, 1f, 0.8f);
        [Tooltip("Share of the crack drawn per second as it crawls to the card (part 9 fix: was 3.2, so it was half drawn when the lock shot was taken; 10 draws it whole in 6 frames).")] public float teleCrackSpeed = 10f;
        [Tooltip("Material brightness of the crack, the sweep line and their glows. Above about 1.3 the violet clips to white (part 9 fix: was 1.2).")] public float teleIntensity = 1f;

        [Header("Painted debris, dust and sweep trail (15 Dec art)")]
        [Tooltip("The painted bark piece is this many times the size of the drawn shard it replaces (it has empty space round it).")] public float debrisScale = 2.1f;
        [Tooltip("Width of a dust puff where the fist lands, canvas pixels; the mega is half as wide again, a sweep hit 0.7 of it.")] public float dustWidth = 230;
        [Tooltip("The flat shock ring (flip-ring) that runs out on the ledge where the fist lands, behind the figures: width for a strike and a mega, brightness.")] public Vector3 slamRing = new Vector3(460, 680, 1.1f);
        [Tooltip("Seconds the dust hangs, and its strength.")] public float dustLife = 0.8f;
        [Range(0, 1)] public float dustAlpha = 0.75f;
        [Tooltip("Length of the painted trail behind the sweeping arm, canvas pixels, and its light. It is drawn behind the heroes.")] public float trailWidth = 900, trailBright = 1.2f;
        [Tooltip("Strength of the copy of that trail drawn over the heroes as the fist passes.")] [Range(0, 1)] public float trailFront = 0.4f;

        [Header("Rolling dust (flip-dust-puff)")]
        [Tooltip("Width of a puff against dustWidth (the cloud fills 70 percent of its cell), seconds.")] public Vector2 dustFlip = new Vector2(1.45f, 0.85f);
        [Tooltip("Width of the dust that bursts out of the body when its mega is broken.")] public float breakDust = 512;
    }
}
