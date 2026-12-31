using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Forge.cs and Abilities/ForgeSig.cs (Garro's sun-disc hammer, the strike on the
    /// board frame, and the hot metal rim that stays on the board edge while the forge Rush lasts). The beat windows stay
    /// in code. Part 10 replaced the white rings and the full-screen flash with the shock dome and sun rays, moved the big
    /// shapes to alpha blend at a brightness near 1, and added the rim and the match sparks.</summary>
    public sealed class ForgeTuning : TuningAsset
    {
        [Header("The hammer of light he throws")]
        [Tooltip("Canvas pixels across its round face.")] public float lightFace = 210;
        [Tooltip("Width and length of its haft, canvas pixels.")] public Vector2 lightHaft = new Vector2(62, 210);
        public float lightBright = 1.3f;
        [Tooltip("Middle of the hammer's face on his -figure picture, as a share of it (y from the top).")] public Vector2 faceAt = new Vector2(0.213f, 0.204f);
        [Tooltip("Half the width and height of that face, as a share of the picture.")] public Vector2 faceHalf = new Vector2(0.165f, 0.118f);
        [Tooltip("The haft on prop-hammer, as a share of it: x, y from the top, width, height.")] public Rect haftCut = new Rect(0.42f, 0.36f, 0.16f, 0.64f);

        [Header("Colours")]
        public Color gold = new Color(1f, 0.76f, 0.26f);
        public Color whiteGold = new Color(1f, 0.95f, 0.8f);
        public Color orange = new Color(1f, 0.45f, 0.12f);
        public Color iron = new Color(0.16f, 0.12f, 0.1f);
        [Tooltip("Vignette and impact frame fill (#4a3410).")] public Color goldFill = new Color(0.29f, 0.2f, 0.06f);
        public Color smokeColour = new Color(0.2f, 0.15f, 0.1f, 0.55f);
        [Tooltip("Sun amber #FF9F1C: every other sun ray and the rays round the hammer's sun disc.")] public Color amber = new Color(1f, 0.624f, 0.11f);

        [Header("Heat ramp (cold to white hot), used by the rim, the dome and the sparks")]
        [Tooltip("Heat 0: dull iron red, the rim before the strike reaches it and after it is quenched.")] public Color heatDark = new Color(0.29f, 0.086f, 0.024f);
        [Tooltip("Heat 0.3: deep red, the rim in its last seconds.")] public Color heatRed = new Color(0.76f, 0.22f, 0.055f);
        [Tooltip("Heat 0.55: forge orange #FF7A1E.")] public Color heatOrange = new Color(1f, 0.48f, 0.12f);
        [Tooltip("Heat 0.8: sun gold #FFC23A.")] public Color heatGold = new Color(1f, 0.76f, 0.23f);
        [Tooltip("Heat 1: white-gold #FFF0C8, only at the strike and the edge of the shock dome.")] public Color heatWhite = new Color(1f, 0.94f, 0.78f);

        [Header("Places (canvas pixels)")]
        [Tooltip("Board centre, canvas pixels. Only x is read: y follows the board (FightLayout.BoardTop - 500), so the dome and frame flash sit on the board.")] public Vector2 boardCentre = new Vector2(540, 722);
        /// <summary>The board centre this frame: boardCentre.x, and y from the board's top edge.</summary>
        public Vector2 Board => new Vector2(boardCentre.x, FightLayout.BoardMid.y);
        /// <summary>Half the height of the rim: rimHalf on the usual five rows.</summary>
        public float RimTall => rimHalf + (FightLayout.BoardHeight - 1000) * 0.5f;
        public Vector2 boardSize = new Vector2(1010, 1010);
        [Tooltip("The strike point: the middle of the board frame's bottom edge.")] public Vector2 anvil = new Vector2(540, 1090);
        [Tooltip("Canvas y of the top of the hammer's arc.")] public float hammerTop = 1960;
        [Tooltip("Canvas pixels the hammer climbs.")] public float hammerRise = 220;
        public float hammerX = 540;

        [Header("Frame glow under the hammer (the anvil)")]
        [Tooltip("Offset of the soft glow from the strike point. Kept above y 560 so the card names under the board stay clear.")] public Vector2 faceOffset = new Vector2(0, 40);
        public float faceWidth = 1100;
        public float faceHeight = 120;
        public float faceHitGain = 40;
        [Range(0, 1)] public float faceAlpha = 0.45f;
        public float rimWidth = 1000;
        public float rimHeight = 16;
        public float rimHitGain = 8;

        [Header("Sun-disc hammer (part 10 fix: a gold sun disc on a haft, no iron box)")]
        [Tooltip("Canvas pixels above the strike point where the disc centre stops. At the disc radius its edge just meets the frame line.")] public float discStop = 112;
        [Tooltip("Diameter of the sun disc.")] public float discSize = 220;
        [Tooltip("Width of the gold rim round the disc.")] public float discRim = 18;
        [Tooltip("Radius of the inner bronze ring, as a share of the disc radius.")] [Range(0, 1)] public float discRingAt = 0.52f;
        [Tooltip("Width of the inner bronze ring.")] public float discRingWidth = 10;
        [Tooltip("Canvas pixels of soft edge on the disc and its rings, so no hard edge shows.")] public float discFeather = 3;
        [Tooltip("Rim #FFC83A.")] public Color discRimColour = new Color(1f, 0.784f, 0.227f);
        [Tooltip("Face #FFE7A0.")] public Color discFaceColour = new Color(1f, 0.906f, 0.627f);
        [Tooltip("Inner ring #B8741A.")] public Color discRingColour = new Color(0.722f, 0.455f, 0.102f);
        [Tooltip("Rays round the disc.")] public int discRays = 8;
        [Tooltip("Radius the rays start at, under the disc.")] public float discRayRoot = 80;
        [Tooltip("Radius of the ray tips: 150 makes the sun 300 px across.")] public float discRayReach = 150;
        public float discRayWidth = 48;
        [Tooltip("Degrees per second the rays turn.")] public float sunSpin = 40;
        [Tooltip("Additive halo behind the disc, #FFD27A.")] public float haloSize = 420;
        public Color haloColour = new Color(1f, 0.824f, 0.478f);
        [Range(0, 1)] public float haloAlpha = 0.5f;
        [Tooltip("Haft above the disc.")] public Vector2 shaftSize = new Vector2(26, 300);
        public Vector2 shaftOffset = new Vector2(0, 250);
        [Tooltip("Haft wood #6B3A1A.")] public Color shaftColour = new Color(0.42f, 0.227f, 0.102f);
        [Tooltip("Gold cap on the haft end (a soft dot).")] public float capSize = 46;
        [Tooltip("Seconds the whole hammer takes to fade out after the impact (real time).")] public float headFade = 0.06f;
        [Tooltip("Degrees the hammer leans at the start.")] public float tiltStart = -25;
        [Tooltip("Degrees of the small wind-back before the drop.")] public float windBack = 12;

        [Header("Falling smear")]
        public Vector2 smearStart = new Vector2(240, 300);
        public Vector2 smearSize = new Vector2(240, 440);
        public float smearLift = 210;
        public float smearAlpha = 0.4f;

        [Header("Spark rain")]
        public Vector2 rainAt = new Vector2(540, 1540);
        public float rainRate = 40;
        public float rainDuration = 0.45f;
        public int rainCount = 1;
        public float rainRadius = 520;
        public float rainAngle = 270;
        public float rainArc = 30;
        public float rainSpeedMin = 300;
        public float rainSpeedMax = 600;
        public float rainGravity = 1400;
        public float rainLifeMin = 0.4f;
        public float rainLifeMax = 0.7f;
        public float rainSizeMin = 8;
        public float rainSizeMax = 16;
        [Tooltip("Spark rain and the in-lines at the release: short streaks, length range.")] public Vector2 fallLength = new Vector2(60, 140);
        [Tooltip("Sprite width; the streak texture tapers to a point, so 10 reads as about 6 px at the head.")] public float fallWidth = 10;
        [Tooltip("Streak colour from hot (#FFB347) to cooled (#FF6A1E) over its life.")] public Color fallHot = new Color(1f, 0.702f, 0.278f);
        public Color fallCold = new Color(1f, 0.416f, 0.118f);
        [Tooltip("Canvas y no streak goes below: the board frame line, above the card names.")] public float fallClipY = 1262;
        [Tooltip("Canvas pixels over which a streak fades out as its head reaches the clip line.")] public float fallFeather = 24;
        [Tooltip("Start distance from the strike point of the in-lines at the release (min, max).")] public Vector2 inLineReach = new Vector2(420, 1000);
        [Tooltip("Canvas pixels per second the in-lines rush toward the strike point.")] public float inLineSpeed = 1600;
        public float inLineLife = 0.3f;
        [Tooltip("Brightness of every spark burst. Near 1 so gold and orange sparks keep their colour.")] public float sparkBright = 1.3f;
        public float glintGlowSize = 300;
        public float releaseGlowSize = 260;
        [Range(0, 1)] public float releaseGlowAlpha = 0.6f;
        public int speedLines = 16;

        [Header("Boss hit")]
        public float bossGlowSize = 460;
        [Tooltip("Brightness of the gold glow on the boss.")] public float bossGlowBright = 1.2f;
        public int bossSparkCount = 14;

        [Header("Strike on the frame")]
        [Tooltip("Bloom and colour split pulse at the strike. 0: off, since the colour split doubled the card names.")] public float strikePulse = 0;
        [Tooltip("The clang: a soft white-gold to gold glow at the strike, alpha blended.")] public float strikeGlowSize = 420;
        [Range(0, 1)] public float strikeGlowAlpha = 0.85f;
        [Tooltip("The gold star at the strike (its width is 1.5 times this).")] public float strikeStarSize = 200;
        [Tooltip("Canvas pixels the clang sits above the strike point, so it stays off the card names under the frame.")] public float strikeLift = 75;
        [Tooltip("Seconds the clang glow and star last.")] public float strikeLife = 0.32f;
        public Vector2 fanOffset = new Vector2(0, 20);
        public int fanCount = 30;
        [Tooltip("Spray angle of the right fan, degrees; the left fan uses fanAngleLeft. Aimed a little up so the sparks clear the card names.")] public float fanAngleRight = 22;
        public float fanAngleLeft = 158;
        public float fanArc = 30;
        public float fanSpeedMin = 900;
        public float fanSpeedMax = 1900;
        public float fanGravity = 900;
        public float fanLifeMin = 0.35f;
        public float fanLifeMax = 0.6f;
        public float fanSizeMin = 12;
        public float fanSizeMax = 26;
        public Vector2 fountainOffset = new Vector2(0, 30);
        public int fountainCount = 30;
        public float fountainAngle = 90;
        public float fountainArc = 70;
        public float fountainSpeedMin = 700;
        public float fountainSpeedMax = 1500;
        public float fountainGravity = 1600;
        public float fountainLifeMin = 0.4f;
        public float fountainLifeMax = 0.65f;
        public Vector2 smokeOffset = new Vector2(0, 180);
        public int smokeCount = 6;
        public float smokeRadius = 160;
        public float smokeLifeMin = 0.4f;
        public float smokeLifeMax = 0.6f;
        public float smokeGravity = -200;

        [Header("Shock dome (the white-gold shock ring, upper half only so it stays off the cards)")]
        [Tooltip("Starting radius, canvas pixels.")] public float domeFrom = 60;
        [Tooltip("End radius, canvas pixels. With domeAspect it stops near the board top.")] public float domeTo = 1080;
        [Tooltip("Height over width of the dome.")] public float domeAspect = 0.92f;
        [Tooltip("Band thickness at the start and at the end, canvas pixels.")] public Vector2 domeThick = new Vector2(110, 40);
        [Tooltip("Seconds the dome takes to open out.")] public float domeLife = 0.5f;
        [Range(0, 1)] public float domeAlpha = 0.92f;
        [Tooltip("Share of the band, from its outer edge, that is white-gold; the rest runs gold to orange inward.")] [Range(0, 1)] public float domeHot = 0.3f;
        [Tooltip("Sun rays fanning up from the strike.")] public int domeRays = 14;
        [Tooltip("Longest ray, canvas pixels; each ray is also cut at the board edge.")] public float domeRayLength = 900;
        public float domeRayWidth = 64;
        [Tooltip("Seconds the rays take to reach full length.")] public float domeRayGrow = 0.1f;
        [Tooltip("Ray colour at the root (#FFC24A) and at the tip (#FF8A2A).")] public Color rayRoot = new Color(1f, 0.761f, 0.29f);
        public Color rayTip = new Color(1f, 0.541f, 0.165f);
        [Range(0, 1)] public float rayPeakAlpha = 0.7f;
        [Tooltip("Seconds the rays live, so they are gone by impact + 0.35 s.")] public float rayLife = 0.32f;
        [Tooltip("Canvas y the rays stop under (the board top, under the Rush text).")] public float domeRayTop = 2050;

        [Header("Painted -fx plate (only when the hero has one)")]
        public float plateWidth = 1000;
        [Range(0, 1)] public float plateAlpha = 0.6f;
        [Tooltip("Share of the radius where the feather starts.")] [Range(0, 1)] public float plateFeather = 0.55f;
        public float plateLife = 0.6f;
        public float plateSlam = 1.25f;

        [Header("Card frames")]
        [Tooltip("Seconds the clang takes to reach the first card.")] public float frameDelay = 0.03f;
        [Tooltip("Extra seconds per 200 canvas pixels away from the strike.")] public float frameDelayPer200 = 0.025f;
        [Tooltip("Seconds each card frame flares and fades.")] public float frameLife = 0.45f;
        public float frameBright = 1.2f;
        [Tooltip("Strike card frame colour #FFC83A at alpha 0.6, additive at brightness frameGlow.")] public Color frameColour = new Color(1f, 0.784f, 0.227f, 0.6f);
        public float frameGlow = 1f;

        [Header("Hot metal rim (while the forge Rush lasts)")]
        [Tooltip("Half the side of the rim square from the board centre (the board is 1000 wide).")] public float rimHalf = 502;
        [Tooltip("Width of the metal bar. It covers the plain HUD rush frame.")] public float rimBar = 30;
        [Tooltip("Width of the hot core line down the middle of the bar.")] public float rimCore = 10;
        [Tooltip("How much hotter the core is than the bar (heat units).")] public float rimCoreLift = 0.22f;
        [Range(0, 1)] public float rimCoreAlpha = 0.85f;
        [Tooltip("Width of the soft glow round the bar.")] public float rimGlowWidth = 70;
        [Tooltip("Canvas pixels the glow sits outward of the bar, so it lights the frame and not the gems.")] public float rimGlowOut = 14;
        [Range(0, 1)] public float rimGlowAlpha = 0.5f;
        [Tooltip("Breathing of the glow: its alpha runs between this share and 1.")] [Range(0, 1)] public float rimBreathLow = 0.7f;
        [Tooltip("Breaths per second.")] public float rimBreathHz = 2;
        [Tooltip("Strip width of the pale inner line down the bar (the strip shows about 0.7 of it, so 6 reads as 4 px).")] public float rimLine = 6;
        [Tooltip("Pale inner line #FFF3C0.")] public Color rimLineColour = new Color(1f, 0.953f, 0.753f);
        [Range(0, 1)] public float rimLineAlpha = 0.9f;
        [Tooltip("Strip width of the additive band outside the bar (shows about 30 px).")] public float rimBand = 43;
        [Tooltip("Canvas pixels the band centre sits outward of the bar centre line.")] public float rimBandOut = 30;
        [Tooltip("Band colour #FF8A2A.")] public Color rimBandColour = new Color(1f, 0.541f, 0.165f);
        [Range(0, 1)] public float rimBandAlpha = 0.3f;
        [Tooltip("Samples per edge.")] public int rimSamples = 36;
        [Tooltip("Seconds the heat takes to run from the strike round both sides to the top.")] public float rimRunTime = 0.32f;
        [Tooltip("Seconds a stretch of the rim stays white-gold after the heat reaches it.")] public float rimFlashTime = 0.6f;
        [Tooltip("Heat of the rim at the start of Rush (0.8 is gold).")] [Range(0, 1)] public float rimHeatStart = 0.84f;
        [Tooltip("Heat when the warning starts (0.55 is orange).")] [Range(0, 1)] public float rimHeatEnd = 0.6f;
        [Tooltip("Seconds of Rush left when the rim starts cooling to red and flickering.")] public float rimWarnAt = 1.5f;
        [Tooltip("Heat at the very end of Rush (0.3 is deep red).")] [Range(0, 1)] public float rimWarnHeat = 0.32f;
        [Tooltip("Flicker of the heat in the warning (heat units).")] public float rimFlicker = 0.12f;
        [Tooltip("Flickers per second in the warning.")] public float rimFlickerHz = 7;
        [Tooltip("Slow heat waves moving along the metal (heat units).")] public float rimShimmer = 0.09f;
        [Tooltip("Heat a match adds to the whole rim for a moment.")] public float rimMatchFlare = 0.16f;
        [Tooltip("Seconds that flare takes to fade.")] public float rimFlareTime = 0.3f;
        [Tooltip("Sparks per second thrown off the hot edge.")] public float rimSparkRate = 16;
        public Vector2 rimSparkSize = new Vector2(30, 8);
        public Vector2 rimSparkSpeed = new Vector2(140, 340);
        public float rimSparkGravity = 700;
        public Vector2 rimSparkLife = new Vector2(0.3f, 0.55f);
        [Tooltip("Sparks per frame at each running heat head.")] public int rimHeadSparks = 2;
        [Tooltip("Fake Rush seconds in a Lab preview, where the rules never set Rush.")] public float rimPreviewRush = 6;
        [Tooltip("Seconds of the quench at the end of Rush.")] public float endLife = 0.55f;
        [Tooltip("Steam #E8EEF5; alpha is steamAlpha.")] public Color steamTint = new Color(0.91f, 0.933f, 0.961f);
        [Range(0, 1)] public float steamAlpha = 0.5f;
        [Tooltip("Steam puffs on each edge of the rim.")] public int steamPerSide = 6;
        [Tooltip("Visible puff size range, canvas pixels.")] public Vector2 steamVisible = new Vector2(120, 200);
        [Tooltip("Sprite size over visible size: the smoke texture fades out toward its edge.")] public float steamTexScale = 1.8f;
        [Tooltip("Canvas pixels a puff rises over its life.")] public float steamRise = 150;
        public float steamLife = 0.8f;

        [Header("Match sparks (while the forge Rush lasts)")]
        [Tooltip("Most cells that get forge sparks per match step.")] public int matchMaxCells = 10;
        [Tooltip("Sprite size of the cell glow; the glow texture fades fast, so 300 reads as about 200 px.")] public float cellGlowSize = 300;
        [Tooltip("Cell glow #FF8A2A.")] public Color cellGlowColour = new Color(1f, 0.541f, 0.165f);
        [Range(0, 1)] public float cellGlowAlpha = 0.7f;
        public float matchStarSize = 120;
        public float matchLife = 0.28f;
        [Tooltip("Sparks per cell (min, max).")] public Vector2Int cellSparks = new Vector2Int(10, 14);
        [Tooltip("Spark sprite size; the dot texture shows about 0.75 of it, so 11 to 19 reads as 8 to 14 px.")] public Vector2 cellSparkSize = new Vector2(11, 19);
        public Vector2 cellSparkSpeed = new Vector2(300, 550);
        public float cellSparkGravity = 1200;
        public float cellSparkLife = 0.35f;
        [Tooltip("Spark colours, hot #FFE7A0 and cooled #FF6A1E.")] public Color cellSparkHot = new Color(1f, 0.906f, 0.627f);
        public Color cellSparkCold = new Color(1f, 0.416f, 0.118f);
        [Tooltip("Brightness of the cell sparks; 1 keeps the colour.")] public float cellSparkBright = 1f;
    }
}
