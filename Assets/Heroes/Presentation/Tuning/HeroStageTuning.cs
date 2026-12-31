using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Look numbers of the fight screen layout B, "heroes on stage" (HeroStage.cs): the board position, the stone ledge,
    /// the hero upper bodies standing behind it, the strip under each hero, the Rush bar and the ability bar. Positions
    /// are canvas pixels of the 1080 x 2400 design, from the bottom left. Every other system finds a hero through
    /// FightLayout, which reads these numbers.
    /// </summary>
    public sealed class HeroStageTuning : TuningAsset
    {
        static Color H(int rgb, float a = 1f) { var c = (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); c.a = a; return c; }

        [Header("Screen layout (canvas y from the bottom)")]
        [Tooltip("Top edge of the 5 x 5 board. The board is 1000 tall, so it runs from boardTop - 1000 up to here. 1082 (was 1222): the ability bar under the board is gone, so the board, the ledge and the hero row all sit 140 px lower and the boss scene is 140 px taller. Every stage y in this file moved by the same 140.")] public float boardTop = 1082;
        [Tooltip("Ledge bottom and top. The ledge runs along the top edge of the board and hides the cut at the heroes' hips.")] public Vector2 ledgeY = new Vector2(1098, 1262);
        [Tooltip("Canvas y of the hip line: the bottom of each hero's visible box. A little under the ledge top, so the cut stays hidden.")] public float hipLine = 1232;
        [Tooltip("Canvas y where every hero's head starts, so the heads line up. 342 px over the ledge top: the figures keep the size they had at 1744 over a ledge at 1402 (11% smaller than the first stage, so the row of five is less crowded).")] public float headLine = 1604;
        [Tooltip("Width of the box each figure is laid out in (no clipping: arms and robes may overlap the neighbours a little).")] public float clipWidth = 250;
        [Tooltip("Canvas y of the bottom edge of a figure image at scale 1. 26 px under the ledge top: room for the biggest lean (14 px up and a 4 degree turn), so the cut never shows.")] public float figureFoot = 1236;
        [Tooltip("Most a figure slides sideways so its head sits over its column, canvas px.")] public float headCentreMax = 40;
        [Tooltip("Room above the head line inside the figure box, for hair, hats and the lean.")] public float clipAbove = 100;
        [Tooltip("The body rect every effect aims at: width and height; its top sits 10 px under the head line. 344 tall keeps its bottom near the ledge top (1250 to 1594).")] public Vector2 bodySize = new Vector2(200, 344);
        [Tooltip("Canvas pixels the head point sits under the head line.")] public float headDrop = 60;
        [Tooltip("The boss scene runs from this canvas y to the top of the screen. The ledge top, by default.")] public float sceneBottom = 1262;

        [Header("Hero art")]
        [Tooltip("Height of a bust from Portraits, canvas px (square art). Its top is on the head line, less bustDrop.")] public float bustSize = 380;
        [Tooltip("Canvas px a bust sits under the head line, so the torn bottom edge of the art stays behind the ledge even while the hero leans.")] public float bustDrop = 12;
        [Tooltip("Share of a figure image shown from its top when the hero has no entry in the crop table: 1 = the whole image (new hips-up art).")] [Range(0.2f, 1f)] public float figureCropDefault = 1f;
        [Tooltip("Per-hero crop of the figure image: the share from the top that is shown. Empty now: all 17 heroes have hips-up art.")]
        public CropRow[] figureCrop = new CropRow[0];
        [Tooltip("Per-hero figure measurements, read off the PNGs (Art/Cutscenes/<slug>/<slug>-figure.png, 1024 x 1536): headTop is the share from the image top where the hair or hood starts (props and tall hats above it are left out), headX the share from the left of the head centre, scale a size multiplier (1 = head top on the head line, image bottom on figureFoot; it only grows, since smaller would show the cut), nudge canvas px added to the stage slide only (Thorne, Orrin, Garro, Lio, Sola and Wren are nudged so no raised arm, shield or hammer covers a neighbour's face; the default team and the Brann, Pell, Lio, Garro, Ione team were checked with a mock-up of the row built with the FitFigure maths).")]
        public FigureRow[] figures =
        {
            new FigureRow { hero = "Brann Ashward", headTop = 0.08f, headX = 0.46f },
            new FigureRow { hero = "Dawn Kestrel", headTop = 0.07f, headX = 0.43f },
            new FigureRow { hero = "Garro Sunhammer", headTop = 0.12f, headX = 0.62f, nudge = 23 },
            new FigureRow { hero = "Ione Duskward", headTop = 0.06f, headX = 0.42f },
            new FigureRow { hero = "Lio Briarshot", headTop = 0.12f, headX = 0.40f, nudge = -20 },
            new FigureRow { hero = "Mirel Tidecall", headTop = 0.15f, headX = 0.46f },
            new FigureRow { hero = "Moss Tender", headTop = 0.10f, headX = 0.43f },
            new FigureRow { hero = "Orrin Stonevow", headTop = 0.12f, headX = 0.37f, nudge = -31 },
            new FigureRow { hero = "Oska Deepfang", headTop = 0.13f, headX = 0.50f },
            new FigureRow { hero = "Pell Shoreling", headTop = 0.05f, headX = 0.47f },
            new FigureRow { hero = "Pyra Flint", headTop = 0.05f, headX = 0.45f },
            new FigureRow { hero = "Quill Marrow", headTop = 0.20f, headX = 0.43f },
            new FigureRow { hero = "Sola Brightstep", headTop = 0.15f, headX = 0.32f, nudge = -5 },
            new FigureRow { hero = "Thorne Mossback", headTop = 0.28f, headX = 0.52f, nudge = 25 },
            new FigureRow { hero = "Vessa Coalheart", headTop = 0.07f, headX = 0.48f },
            new FigureRow { hero = "Vey Duskling", headTop = 0.12f, headX = 0.50f },
            new FigureRow { hero = "Tamsin Slowfuse", headTop = 0.07f, headX = 0.59f },
            new FigureRow { hero = "Halda Fathombell", headTop = 0.06f, headX = 0.51f },
            new FigureRow { hero = "Linnea Firstbloom", headTop = 0.05f, headX = 0.53f },
            new FigureRow { hero = "Wren Gloamweaver", headTop = 0.12f, headX = 0.56f, nudge = 5 },
        };
        [Tooltip("The point on a figure that lights up as its ability charges, as shares of the image from its left and from its top. Measured on the PNGs: Vessa's kiln door, Mirel's conch, the acorn on Thorne's necklace, the sun bangle on Sola's raised wrist (her bells hang by her face), Wren's shuttle. A hero not listed has no such light.")]
        public PropRow[] props =
        {
            new PropRow { hero = "Vessa Coalheart", at = new Vector2(0.195f, 0.385f) },
            new PropRow { hero = "Mirel Tidecall", at = new Vector2(0.86f, 0.12f) },
            new PropRow { hero = "Thorne Mossback", at = new Vector2(0.642f, 0.555f) },
            new PropRow { hero = "Sola Brightstep", at = new Vector2(0.742f, 0.142f) },
            new PropRow { hero = "Wren Gloamweaver", at = new Vector2(0.875f, 0.56f) },
        };
        [Tooltip("Size of the prop light, canvas px.")] public float propGlowSize = 96;
        [Tooltip("Strength of the prop light with a nearly full bar, and once the ability is ready.")] public Vector2 propAlpha = new Vector2(0.45f, 0.75f);
        [Tooltip("Head top share used for a hero missing from the table.")] [Range(0, 0.5f)] public float headTopDefault = 0.08f;
        [Tooltip("Soft dark gradient behind the hero row so the figures read against the scene: alpha at the ledge, height in px.")] public Vector2 rowShade = new Vector2(0.72f, 430);
        public Color rowShadeColour = H(0x06070d);

        [Header("Ledge")]
        public Color ledgeFace = H(0x1d1a22);
        public Color ledgeFaceLow = H(0x0e0d13);
        public Color ledgeTop = H(0x4a4250);
        [Tooltip("Height of the lit top surface of the ledge.")] public float ledgeTopHeight = 14;
        public Color ledgeTrim = H(0xc9a24e);
        public float ledgeTrimThick = 3;

        [Header("Strip under each hero (canvas y)")]
        [Tooltip("Name row: centre y, height.")] public Vector2 nameRow = new Vector2(1224, 38);
        public float nameFont = 34;
        public float gemSize = 30;
        [Tooltip("Hp bar: bottom y, height, width.")] public Vector3 hpBar = new Vector3(1160, 40, 184);
        public float hpFontBig = 32;
        [Tooltip("Size of the max hp next to the current hp, as a share of the big size.")] [Range(0.3f, 1f)] public float hpFontSmallShare = 0.875f;
        public Color hpBack = H(0x14101a, 0.92f);
        public Color hpGood = H(0x5fd36e);
        public Color hpMid = H(0xf2b33d);
        public Color hpLow = H(0xff5a4e);
        [Tooltip("Health shares where the bar turns amber and red.")] public Vector2 hpBreaks = new Vector2(0.5f, 0.25f);
        public Color hpFrame = H(0x8a7240);
        public Color shieldColour = H(0xbfe6ff);
        [Tooltip("Shield amount label at the right end of the name row: font size and colour.")] public float shieldLabelFont = 26;
        public Color shieldLabelColour = H(0xf4cc52);
        [Tooltip("Charge segments: bottom y, height, gap between segments.")] public Vector3 segRow = new Vector3(1136, 18, 4);
        [Tooltip("Charge per segment.")] public float segCharge = 2;
        [Tooltip("Empty charge segment: a dark grey fill with a lighter 1 px rim.")] public Color segOff = H(0x3a3944, 1f);
        public Color segRim = H(0x8d8a9e, 0.9f);
        [Tooltip("Full charge bar pulse: how far the segments go toward white, radians per second.")] public Vector2 segPulse = new Vector2(0.45f, 6f);
        [Tooltip("Charge sweep (feel pass): seconds the fill waits for the match orbs to land, then seconds it takes to sweep up. Reduced motion: the fill jumps.")] public Vector2 chargeSweep = new Vector2(0.3f, 0.18f);
        [Tooltip("Segment tick: seconds a segment the sweep completes flashes white, and how much taller it pops (0.5 = 50%).")] public Vector2 segTick = new Vector2(0.22f, 0.5f);
        [Tooltip("Ability name: bottom y, height, font.")] public Vector3 abilityRow = new Vector3(1098, 34, 28);
        [Tooltip("Smallest font the strip texts shrink to (name and ability).")] public float stripFontMin = 28;
        [Range(0, 1), Tooltip("How far the ability name goes from the element colour toward white.")] public float abilityWhiten = 0.15f;
        [Range(0, 1)] public float stripDownAlpha = 0.55f;

        [Header("States on the figure")]
        public Color downTint = new Color(0.55f, 0.55f, 0.60f, 0.85f);
        [Tooltip("Canvas px a fallen hero slides down behind the ledge (at most about 100: the ledge is 164 px deep, and past that the image's cut foot would show on the board), and its tilt in degrees. The effects director adds its own card drop and lean (HeroesFxTuning downDrop 17, downTilt 3) on top.")] public Vector2 downPose = new Vector2(95, 6);
        [Tooltip("Health share under which a hero shows as wounded.")] [Range(0, 1)] public float woundBelow = 0.25f;
        [Tooltip("A wounded hero: canvas px it sags (which also keeps the figure's foot behind the ledge while it tilts) and its tilt in degrees. Reduced motion keeps the dim without the tilt.")] public Vector2 woundPose = new Vector2(8, 3);
        [Tooltip("Colour of a hero that fights on at 0 health (Lab: Wounded heroes).")] public Color woundedStayTint = new Color(0.62f, 0.55f, 0.6f, 1f);
        [Tooltip("Multiplied into a wounded hero's colours: a little dimmer, still clearly on its feet.")] public Color woundTint = new Color(0.8f, 0.76f, 0.8f, 1f);
        [Tooltip("Size of a downed hero's figure (1 = full size). A downed hero is drawn in front of its neighbours, so it shrinks to keep off their faces.")] [Range(0.5f, 1f)] public float downScale = 0.82f;
        public Color hushTint = new Color(0.55f, 0.45f, 0.68f, 1f);
        public Color benchTint = new Color(0.45f, 0.45f, 0.5f, 0.7f);
        [Tooltip("Unused since polish round 5: a hit no longer tints the whole figure (HeroesFx.FigureFlash and the rim behind it say hit).")] public Color hurtTint = new Color(1f, 0.35f, 0.3f, 1f);
        [Tooltip("Unused since polish round 5: the figure flash strength is HeroesFxTuning.hitFigureFlash, capped at HeroesFx.FigureCoverMax.")] [Range(0, 1)] public float flashAlpha = 0.55f;
        public Color targetColour = H(0xff4a3d);
        [Tooltip("The glowing ring under the hero the boss aims at: width and height, canvas px. Its light fades out at the edge, so it is larger than it looks.")] public Vector2 targetRingSize = new Vector2(350, 130);
        [Tooltip("Strength of that ring: low and high of its slow pulse, and the light it is drawn with.")] public Vector2 targetRingAlpha = new Vector2(0.5f, 0.9f);
        public float targetRingBright = 1.3f;
        public Color readyColour = H(0x7dff9a);
        [Tooltip("Ring round the hero where it meets the ledge: width, height (the painted rings are 256 x 96).")] public Vector2 ringSize = new Vector2(300, 100);
        [Tooltip("Canvas px the ring centre sits over the ledge top. The back half is drawn behind the figure, the front half on the ledge in front of it (under the strip).")] public float ringLift = 0;
        [Tooltip("Canvas px the lowest bubble sits over the head line.")] public float bubbleLift = 40;
        [Tooltip("Seconds after a boss attack's beat ends before the next-plan bubble (\"Strike in 2\") and its target ring come back.")] public float planBubbleGrace = 0.35f;
        [Tooltip("Bubble over a hero: height (one line), font.")] public Vector2 bubble = new Vector2(52, 28);
        [Tooltip("Bubble width cap and height when the text wraps to two lines.")] public Vector2 bubbleWrap = new Vector2(196, 72);
        [Tooltip("Smallest bubble font.")] public float bubbleFontMin = 28;
        [Tooltip("Bubbles stay between these screen x values.")] public Vector2 bubbleScreenX = new Vector2(12, 1068);
        [Tooltip("Rim round the strike bubble: width px.")] public float bubbleTargetRim = 3;
        public Color bubbleTargetRimColour = H(0xffb0a6);
        [Tooltip("Thin rim of the hero hp bar (code drawn, so it does not crowd the numbers): colour, width px.")] public Color hpRim = H(0xc9a24e, 0.9f);
        public float hpRimWidth = 2;
        public Color bubbleReadyText = H(0x0d1a10);
        public Color bubbleTarget = H(0x8e1c18, 0.95f);
        [Tooltip("Ready bubble fill when a hero has no element colour of its own; the real colour is the hero's element colour.")] public Color bubbleReady = H(0x62d474, 0.96f);
        public Color bubbleHush = H(0x4a2a5e, 0.95f);
        public Color bubbleBench = H(0x30333d, 0.95f);
        [Tooltip("Shield glow behind the figure: alpha.")] [Range(0, 1)] public float shieldGlow = 0.5f;
        [Tooltip("Ready silhouette behind the figure: base alpha, pulse amount, radians per second.")] public Vector3 readyGlow = new Vector3(0.6f, 0.25f, 5f);
        [Tooltip("Scale of the element-coloured silhouette behind a ready hero (its alpha is the ready glow above).")] public float readySilhouetteScale = 1.06f;

        [Header("Motion")]
        [Tooltip("Breathe: scale on y (0.008 = 0.8%, was 1.5%: the owner found the bobbing off), seconds per breath.")] public Vector2 breathe = new Vector2(0.008f, 3.8f);
        [Tooltip("Spread of the breath period between heroes (0.25 = up to 12% faster or slower), so they stay out of step.")] public float breatheSpread = 0.25f;
        [Tooltip("Lean toward the boss when the hero's colour matches: canvas px up, degrees toward the middle, seconds.")] public Vector3 lean = new Vector3(10, 3, 0.45f);
        [Tooltip("Seconds from the match to the lean (the match orbs fly first and land at 0.33 s, so the lean starts as they arrive).")] public float leanDelay = 0.3f;

        [Header("Boss clock and notes bar (a slim row under the board; the Rush box is on the boss plate)")]
        [Tooltip("The chains over the hero in the cage (Lab friend): width, height, and how far their foot is above the ledge.")] public Vector3 chains = new Vector3(230, 307, 22);
        [Tooltip("x, y, width, height. Under the board, as wide as the board: its top (62) stays under the board frame, which ends at 64.")] public Vector4 rushRect = new Vector4(40, 6, 1000, 56);
        public Color rushBack = H(0x1a1508, 0.95f);
        public Color rushRim = H(0xd9a93e);
        public Color rushFill = H(0xffd24a);
        public Color rushFrozen = H(0xbfe6ff);
        public float rushTitleFont = 34;
        public float rushSubFont = 24;

        [Header("Tapped hero panel (shows for a few seconds after a tap on a hero)")]
        [Tooltip("x, y, width, height. An overlay on the lower boss scene: over two stacked hero bubbles (their tops reach about 1760) and the cast note (to 1764), under the dazed tag (1916) and the trait and next-attack boxes (1994). Nothing under it is tapped but the boss, and the boss tap is off while it shows.")] public Vector4 abilityRect = new Vector4(22, 1764, 1036, 160);
        public Color panelBack = H(0x10131d, 0.96f);
        public Color panelRim = H(0x8a7240);
        public Color panelRimReady = H(0x58c382);
        public float abilityNameFont = 40;
        public float abilityWhoFont = 28;
        [Tooltip("Portrait at the left of the ability bar (the hero's figure cut to head and shoulders): x, width, how far it rises out of the top of the frame (10: the dazed tag is just above), its bottom inset.")] public Vector4 portrait = new Vector4(16, 210, 10, 10);
        [Tooltip("Portrait size as a share of the stage figure's size. 1.125 keeps the portrait the size it had before the stage figures shrank 11%.")] public float portraitScale = 1.125f;
        [Tooltip("Canvas px the portrait's head top sits under the top of its window.")] public float portraitHeadGap = 6;
        [Tooltip("Name plate at the top left of the panel, with the ability name on the same row to its right: height, font.")] public Vector2 namePlate = new Vector2(40, 28);
        public Color namePlateFill = H(0x07080d, 0.85f);
        public float abilityTextFont = 28;
        [Tooltip("Smallest font of the ability text.")] public float abilityTextFontMin = 28;
        [Tooltip("Tap to fire button: width, height.")] public Vector2 fireButton = new Vector2(180, 90);
        public Color fireButtonColour = H(0x7fe39a);
        public Color fireButtonText = H(0x0d2a17);

        [Header("Board frame and cells")]
        public Color boardRim = H(0xd9a93e);
        [Tooltip("Board rim during a Rush: colour (#f4cc52), thickness px, glow size px and glow alpha.")] public Color rushBoardRim = H(0xf4cc52);
        public float rushBoardRimThick = 4;
        public float rushBoardGlow = 40;
        [Range(0, 1)] public float rushBoardGlowAlpha = 0.5f;
        public float boardRimThick = 5;
        [Tooltip("Corner radius of the code-drawn cells.")] public float cellCorner = 14;

        [Header("Moved panels (were placed for the old card row)")]
        [Tooltip("Message line: x, y, width, height. Over the board's top rows.")] public Vector4 bannerRect = new Vector4(40, 860, 1000, 110);
        [Tooltip("Cast note: x, y, width, height. Its own row, 1766 to 1822: over two stacked hero bubbles (their tops reach about 1760), under the running damage total (DamageNumbersTuning.totalAt, glyphs from about 1842) and the big boss number (its foot is near 1868). Drawn in front of the heroes and of the effects. While the tapped hero panel is open (abilityRect, from 1764) the note sits notePanelGap under the panel. It was 90, 1702, 900, 62, which two stacked bubbles ran into.")] public Vector4 noteRect = new Vector4(90, 1766, 900, 56);
        [Tooltip("Canvas px between the cast note and the tapped hero panel above it, while that panel is open.")] public float notePanelGap = 6;
        [Tooltip("The cast note is sorted this far over the Impact effect layer (50), so an ability's effect on the boss does not cover the line that says what it did. Keep it under 10: damage numbers (60) and screen flashes (70) stay in front.")] [Range(1, 9)] public int noteSortOverImpact = 5;
        [Tooltip("Next-gem preview row: y, height. Along the board's top edge.")] public Vector2 previewRow = new Vector2(1082, 16);

        [Serializable]
        public sealed class CropRow { public string hero; [Range(0.2f, 1f)] public float show = 0.55f; }

        [Serializable]
        public sealed class FigureRow { public string hero; [Range(0, 0.5f)] public float headTop = 0.08f; [Range(0, 1)] public float headX = 0.5f; [Range(1f, 1.5f)] public float scale = 1f; public float nudge; }

        [Serializable]
        public sealed class PropRow { public string hero; public Vector2 at; }

        /// <summary>The marked prop point of this hero's figure; false when it has none.</summary>
        public bool PropFor(string hero, out Vector2 at)
        {
            at = Vector2.zero;
            if (props != null) foreach (var r in props) if (r != null && r.hero == hero) { at = r.at; return true; }
            return false;
        }

        /// <summary>The measurements of this hero's figure image (a default row when the hero is not in the table).</summary>
        public FigureRow FigureFor(string hero)
        {
            if (figures != null) foreach (var r in figures) if (r != null && r.hero == hero) return r;
            return new FigureRow { hero = hero, headTop = headTopDefault };
        }

        /// <summary>Share of the figure image shown from its top for this hero.</summary>
        public float CropFor(string hero)
        {
            if (figureCrop != null) foreach (var r in figureCrop) if (r != null && r.hero == hero) return r.show;
            return figureCropDefault;
        }
    }
}
