using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Forge.cs and Abilities/ForgeSig.cs (Garro's sun-disc hammer, the strike on the
    /// board frame, and the hot metal rim that stays on the board edge while the forge Rush lasts). The beat windows stay
    /// in code. Part 10 replaced the white rings and the full-screen flash with the shock dome and sun rays, moved the big
    /// shapes to alpha blend at a brightness near 1, and added the rim and the match sparks.</summary>
    public sealed class ForgeTuning : TuningAsset
    {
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
        public Vector2 boardCentre = new Vector2(540, 1100);
        public Vector2 boardSize = new Vector2(1010, 1010);
        [Tooltip("The strike point: the middle of the board frame's bottom edge.")] public Vector2 anvil = new Vector2(540, 598);
        [Tooltip("Canvas y of the top of the hammer's arc.")] public float hammerTop = 1560;
        [Tooltip("Canvas pixels the hammer climbs.")] public float hammerRise = 220;
        [Tooltip("Canvas pixels above the strike point where the hammer group stops (half the head height puts the face on the frame).")] public float hammerStop = 75;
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

        [Header("Sun-disc hammer")]
        [Tooltip("Soft gold light round the hammer, alpha blended.")] public Vector2 auraSize = new Vector2(560, 440);
        [Range(0, 1)] public float auraAlpha = 0.4f;
        public Vector2 haftOffset = new Vector2(0, 175);
        public Vector2 haftSize = new Vector2(40, 300);
        public Vector2 headSize = new Vector2(300, 150);
        [Tooltip("The hot striking face along the bottom of the head.")] public Vector2 faceMarkOffset = new Vector2(0, -66);
        public Vector2 faceMarkSize = new Vector2(300, 20);
        [Tooltip("The hot band along the top of the head.")] public Vector2 topBandOffset = new Vector2(0, 66);
        public Vector2 topBandSize = new Vector2(300, 12);
        [Tooltip("Centre of the sun disc on the head's side.")] public Vector2 sunOffset = new Vector2(0, 0);
        [Tooltip("Diameter of the gold sun disc on the head.")] public float sunDisc = 118;
        [Tooltip("Diameter of the pale centre of the disc.")] public float sunCore = 54;
        [Tooltip("Number of rays round the disc.")] public int sunRays = 12;
        [Tooltip("Ray length from the disc centre, canvas pixels.")] public float sunRayLength = 112;
        public float sunRayWidth = 34;
        [Tooltip("Degrees per second the rays turn.")] public float sunSpin = 40;
        [Tooltip("Degrees the hammer leans at the start.")] public float tiltStart = -25;
        [Tooltip("Degrees of the small wind-back before the drop.")] public float windBack = 12;
        public float heatBase = 0.4f;
        public float heatPulse = 0.3f;
        public float heatSpeed = 20;

        [Header("Falling smear")]
        public Vector2 smearStart = new Vector2(240, 300);
        public Vector2 smearSize = new Vector2(240, 440);
        public float smearLift = 210;
        public float smearAlpha = 0.4f;

        [Header("Spark rain")]
        public Vector2 rainAt = new Vector2(540, 1680);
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
        [Tooltip("Brightness of every spark burst. Near 1 so gold and orange sparks keep their colour.")] public float sparkBright = 1.3f;
        public float glintGlowSize = 300;
        public float releaseGlowSize = 260;
        [Range(0, 1)] public float releaseGlowAlpha = 0.6f;
        public int speedLines = 16;
        public float speedLineLength = 300;
        public float speedLineReach = 1300;

        [Header("Boss hit")]
        public float bossGlowSize = 460;
        [Tooltip("Brightness of the gold glow on the boss.")] public float bossGlowBright = 1.2f;
        public int bossSparkCount = 14;

        [Header("Strike on the frame")]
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
        [Range(0, 1)] public float domeRayAlpha = 0.8f;
        [Tooltip("Seconds the rays take to reach full length.")] public float domeRayGrow = 0.1f;
        public float domeRayLife = 0.42f;
        [Tooltip("Canvas y the rays stop under (the board top, under the Rush text).")] public float domeRayTop = 1580;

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

        [Header("Hot metal rim (while the forge Rush lasts)")]
        [Tooltip("Half the side of the rim square from the board centre (the board is 1000 wide).")] public float rimHalf = 502;
        [Tooltip("Width of the metal bar. It covers the plain HUD rush frame.")] public float rimBar = 30;
        [Tooltip("Width of the hot core line down the middle of the bar.")] public float rimCore = 10;
        [Tooltip("How much hotter the core is than the bar (heat units).")] public float rimCoreLift = 0.22f;
        [Range(0, 1)] public float rimCoreAlpha = 0.85f;
        [Tooltip("Width of the soft glow round the bar.")] public float rimGlowWidth = 70;
        [Tooltip("Canvas pixels the glow sits outward of the bar, so it lights the frame and not the gems.")] public float rimGlowOut = 14;
        [Range(0, 1)] public float rimGlowAlpha = 0.5f;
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
        public Color steamColour = new Color(0.72f, 0.68f, 0.64f, 0.4f);
        public int steamPuffs = 10;
        public int steamCount = 3;
        public float steamSize = 120;

        [Header("Match sparks (while the forge Rush lasts)")]
        [Tooltip("Most spark points per match step (one per column the match touched).")] public int matchMaxPoints = 5;
        public float matchGlowSize = 200;
        [Range(0, 1)] public float matchGlowAlpha = 0.55f;
        public float matchStarSize = 120;
        public float matchLife = 0.28f;
        public int matchSparkCount = 14;
        public Vector2 matchSparkSpeed = new Vector2(350, 900);
        public Vector2 matchSparkSize = new Vector2(10, 20);
        public float matchSparkGravity = 1500;
    }
}
