using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Look numbers of the boss side of fight screen B (BossPlate.cs, the boss part of HeroesGame.Hud.cs, and the idle,
    /// lean, recoil and daze motion in Boss/BossView.cs and Boss/BossStage.cs). Defaults follow docs/mockups (layout B,
    /// with the Rush box from layout D). Positions are canvas pixels of the 1080 x 2400 design, from the bottom left; the
    /// mockup measures from the top, so canvas y = 2400 - top - height.
    /// </summary>
    public sealed class BossPlateTuning : TuningAsset
    {
        static Color H(int rgb, float a = 1f) { var c = (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); c.a = a; return c; }

        [Header("Stage line (element pill and run pill)")]
        public Vector2 stagePos = new Vector2(36, 2334);
        public float stageHeight = 44;
        public float stageGap = 14;
        public float stageFont = 27;
        public float stageSmallFont = 22;
        public float stageGemSize = 28;
        [Tooltip("How dark the element pill's fill is: the element colour mixed this far toward black.")] [Range(0, 1)] public float stagePillDark = 0.82f;
        public float stagePillAlpha = 0.8f;
        public float stageBorderAlpha = 0.6f;
        public Color runPillFill = H(0x080a14, 0.75f);
        public Color gold = H(0xe9c877);
        public Color goldLine = H(0xe9c877, 0.4f);
        public float diamondSize = 15;

        [Header("Name and health numbers")]
        public Vector2 namePos = new Vector2(36, 2270);
        public float nameFont = 46;
        public float hpFont = 38;
        public float hpSmallFont = 28;
        [Tooltip("Right edge of the health numbers. Kept left of the pause button (UiTheme pauseButtonPos, x 890 to 1040).")] public float hpRight = 872;
        public Color hpSmallColour = H(0xc9c2b3);
        [Tooltip("TMP outline width on the name and numbers.")] public float textOutline = 0.22f;
        [Tooltip("Hides the old status line at the very top (boss n/3, %, move, heroes standing), which sits under the new plate.")] public bool hideOldStatus = true;

        [Header("Health bar")]
        public Vector2 barPos = new Vector2(36, 2224);
        public Vector2 barSize = new Vector2(1008, 40);
        public Color barBack = H(0x1a0d12);
        public Color barTop = H(0xff6a5f);
        public Color barMid = H(0xd8343e);
        public Color barBottom = H(0x9b1d2a);
        public Color barGhost = H(0xf6e1b0, 0.85f);
        public Color barShine = new Color(1, 1, 1, 0.28f);
        public Color barTick = new Color(0, 0, 0, 0.45f);
        public float barTickWidth = 2;
        public Color barFrame = H(0x3a2a1c);
        public float barFrameThick = 3;
        public Color barRim = H(0xe9c877, 0.45f);
        public float barRimThick = 2;

        [Header("Daze meter")]
        public float dazeRowY = 2185;
        public float dazeIconSize = 40;
        public float dazeTrackX = 88;
        public float dazeTrackWidth = 732;
        public float dazeTrackHeight = 18;
        public Color dazeTrackBack = H(0x0a0a12, 0.85f);
        public Color dazeTrackLine = H(0xf4cc52, 0.45f);
        public Color dazeLow = H(0xa77a1e);
        public Color dazeHigh = H(0xf4cc52);
        public Color dazeTip = H(0xfff2b8);
        public Color dazeStripeA = H(0xf4cc52);
        public Color dazeStripeB = H(0xffe58f);
        public float dazeFont = 28;
        public Color sun = H(0xf4cc52);
        [Tooltip("Stripe crawl speed (px per second) on the full meter while dazed. Still with Reduced motion.")] public float dazeStripeSpeed = 40;

        [Header("Status row: one dark pill per running effect (marked, burning, gem ban, forge, ramps, Sunspot)")]
        [Tooltip("Bottom left of the row. It has the band between the daze meter (2185) and the tops of the trait, intent and Rush boxes to itself.")] public Vector2 statusPos = new Vector2(36, 2138);
        [Tooltip("The widest the row gets, and the height of a pill. A row too wide for this is scaled down to fit.")] public Vector2 statusSize = new Vector2(1008, 42);
        public float statusFont = 30;   // at 24 the gem ban line was too faint on the dark sky
        [Tooltip("Fill of a status pill: dark and nearly solid, since the boss's head is behind the row.")] public Color statusFill = H(0x0a0c16, 0.92f);
        [Tooltip("Canvas px: the picture in a pill, the space inside its ends, and the gap between two pills.")] public Vector3 statusGeom = new Vector3(32, 16, 12);
        [Tooltip("The bar across the gem of the ban pill when its own picture is missing.")] public Color statusBar = H(0xff6a5a);

        [Header("Trait box (left) and intent box (right)")]
        public Vector2 traitPos = new Vector2(36, 1960);
        public Vector2 boxSize = new Vector2(340, 170);
        public Vector2 intentPos = new Vector2(704, 1960);
        public Color boxFill = H(0x0a0c16, 0.86f);
        public Color boxLine = H(0xe9c877, 0.35f);
        public float boxLineThick = 2;
        public float boxIconSize = 44;
        public float boxTagFont = 24;
        public float boxBodyFont = 25;
        public float boxBodyFontMin = 28;
        public Color traitTag = H(0xd9b8ff);
        public Color boxBody = H(0xf4efe4);
        [Tooltip("Seconds each boss trait shows before the box moves on to the next one (when no piece is on the board).")] public float traitCycle = 7;
        public Color intentLine = H(0xff6252, 0.7f);
        public Color intentFill = H(0x2a0a0e, 0.9f);
        public Color intentTag = H(0xffb0a6);
        public Color intentSoonLine = H(0xff6a5a);
        public Color intentMegaLine = H(0xffb347, 0.85f);
        public Color intentMegaTag = H(0xffd08a);
        public Color dazedFill = H(0x2e2306, 0.92f);
        public float pipSize = 16;
        [Tooltip("Canvas px kept between the attack's name and its move dots; a name with less room than that puts the dots on a row of their own.")] public float pipTagGap = 18;
        [Tooltip("Tallest the intent box grows, downward from its top: four lines of the mega's text beside the icon, and the dots' own row.")] public float intentMaxHeight = 212;
        [Tooltip("Dots gained by a delay: canvas px they slide in from the right, seconds each takes, seconds between one and the next.")] public Vector3 pipSlide = new Vector3(60, 0.3f, 0.12f);
        public Color pipOn = H(0xff6a5a);
        public Color pipOff = H(0xff8070, 0.35f);

        [Header("Rush box (in place of the intent box)")]
        [Tooltip("Bottom left of the Rush box. It takes the intent box's place at the top right (the intent box hides during a Rush), a little wider to the left, with its bottom at canvas 2010, well above the heroes' raised props (Thorne's fist tops out near 1710). It is also drawn in front of the heroes (BossPlateFront), so a prop that reaches it never covers the text.")] public Vector2 rushPos = new Vector2(664, 2010);
        [Tooltip("Width and height: three short rows (RUSH, Free swaps, Then: and the next attack's name) at 28 px and up.")] public Vector2 rushSize = new Vector2(380, 120);
        public float rushRingSize = 92;
        public float rushRingThick = 10;
        public Color rushFill = H(0x3a2c06, 0.95f);
        public Color rushLine = H(0xf4cc52);
        public Color rushTitle = H(0xfff0b0);
        public Color rushText = H(0xf3e2b0);
        public Color rushTrack = new Color(0, 0, 0, 0.55f);
        public float rushTitleFont = 32;
        public float rushTextFont = 28;
        public float rushSecsFont = 28;
        [Tooltip("The ring pulses this fast (Hz) in its last rushLowSeconds.")] public float rushLowPulse = 4;
        public float rushLowSeconds = 1.5f;

        [Header("State icon over the boss (daze, mega break, kill)")]
        [Tooltip("Size, canvas px.")] public float stateIconSize = 100;
        [Tooltip("Canvas px over the boss's centre (1935): over the DAZED and BROKEN words, under the status row.")] public float stateIconLift = 125;
        [Tooltip("Seconds it shows: daze, mega break, kill.")] public Vector3 stateIconLife = new Vector3(0.95f, 0.9f, 1.3f);
        [Tooltip("Canvas px it drops at the end of a mega break and over a kill.")] public float stateIconFall = 110;

        [Header("Dazed tag and stars")]
        public Vector2 dazedTagCentre = new Vector2(540, 1926);
        [Tooltip("Where the dazed tag sits while a Rush shows (the Rush box covers the usual spot, and under it are the hero heads): in the trait box's place, which gives way to it. x is the least centre x; the tag stays inside the screen.")] public Vector2 dazedTagCentreRush = new Vector2(206, 2045);
        public float dazedTagHeight = 64;
        public float dazedTagFont = 32;
        public float dazedTagSmallFont = 26;
        public Color dazedTagFill = H(0x281e04, 0.9f);
        public Color dazedTagText = H(0xffe9a0);
        public float starSize = 54;
        [Tooltip("Ellipse the three stars circle on, round the boss's head (half width, half height).")] public Vector2 starOrbit = new Vector2(120, 28);
        [Tooltip("Pixels above the head point the stars circle at.")] public float starRise = 30;
        [Tooltip("Highest canvas y (up from the bottom) the star orbit centre may sit at, so the stars stay below the status row.")] public float starMaxY = 2080;
        public float starSpin = 150;
        [Tooltip("The Blender daze sheet (flip-daze) that takes the three stars' place when it is there: width, light.")] public Vector2 dazeSheet = new Vector2(300, 1.3f);
        public Color dazeTint = H(0xffe27a);

        [Header("Cast note (moved off the hero figures)")]
        [Tooltip("Bottom left of the cast note; HeroStageTuning.noteRect has the final say (its size too) and should match.")] public Vector2 notePos = new Vector2(90, 1702);

        [Header("Boss life: breathe, weight shift, lean, recoil")]
        [Tooltip("Seconds per breath.")] public float breathePeriod = 4.2f;
        [Tooltip("Height change per breath, as a share (0.018 = 1.8%), about the feet.")] public float breatheScale = 0.018f;
        [Tooltip("Seconds between weight shifts (random in this range).")] public Vector2 shiftEvery = new Vector2(3.5f, 6.5f);
        public float shiftPx = 9;
        public float shiftRot = 1.6f;
        public float shiftIn = 0.7f, shiftHold = 1.2f, shiftOut = 0.9f;
        [Tooltip("Pixels the boss leans toward its target when the strike is one move off.")] public float leanPx = 16;
        [Tooltip("Degrees it leans toward its target when the strike is one move off.")] public float leanRot = 3.5f;
        [Tooltip("Share of the full lean two moves out.")] [Range(0, 1)] public float leanFar = 0.35f;
        public float leanSpeed = 4;
        [Tooltip("Eye or core glow pulse: share up and down.")] [Range(0, 1)] public float glowPulse = 0.22f;
        public float glowPeriod = 2.6f;
        [Tooltip("Big hit recoil: lift (px), squash, degrees.")] public float recoilLift = 26;
        public float recoilSquash = 0.08f;
        public float recoilRot = 5;
        [Tooltip("Ambient element motes drifting round the boss, per second (0 = off).")] public float moteRate = 3;

        [Header("Dazed boss")]
        [Tooltip("Degrees the dazed boss tilts (positive leans left, as the mockup).")] public float dazeTilt = 5;
        [Tooltip("Seconds the tilt and grey take to come in and go.")] public float dazeEase = 0.35f;
        [Tooltip("Grey laid over a painted figure while dazed, so it loses colour.")] public Color dazeGrey = new Color(0.52f, 0.52f, 0.56f, 1f);
        [Range(0, 1)] public float dazeGreyAlpha = 0.42f;
        [Tooltip("The painting of a special level behind the boss: its tint, and which part shows (0 the top of the picture, 1 its foot).")] public Color placeTint = new Color(0.72f, 0.72f, 0.75f);
        [Range(0, 1)] public float placeTop = 0.12f;
        [Tooltip("Shows the old -break.png crack poses. Off: the daze replaces them (the files stay).")] public bool showBreakArt = false;
    }
}
