using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Sizes and colours of the menu parts in Screens/UiParts.cs and the page, panel and sheet bases in Screens/MenuScreen.cs.
    /// Defaults follow docs/mockups/menus/README.md. Sizes are canvas pixels of the 1080 x 2400 design. Keep text at 28 or
    /// more and tap targets at 96 or more. Element lists run Ember, Tide, Grove, Sun, Dusk.
    /// </summary>
    public sealed class MenuTuning : TuningAsset
    {
        static Color H(int rgb, float a = 1f) { var c = (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); c.a = a; return c; }

        [Header("Shared colours")]
        [Tooltip("Section headers, stepper values, icons, the edge of a row that is on.")] public Color gold = H(0xe9c877);
        [Tooltip("Rim of a card that is not chosen.")] public Color goldDim = H(0x8a7444);
        [Tooltip("Gold line round panels and buttons.")] public Color rim = H(0xe9c877, 0.55f);
        [Tooltip("Fainter gold line, inside a code-drawn panel.")] public Color rimSoft = H(0xe9c877, 0.25f);
        [Tooltip("Titles, row labels and big numbers.")] public Color white = H(0xffffff);
        [Tooltip("Body text.")] public Color ink = H(0xf4efe4);
        [Tooltip("Help lines, subtitles, labels of rows that are off.")] public Color ink2 = H(0xc9c2b3);
        [Tooltip("The quietest text: counts, stat labels, a feat not done.")] public Color ink3 = H(0x8f8a80);
        [Tooltip("Text on gold and on element colours.")] public Color darkInk = H(0x1d1405);
        [Tooltip("Gold gradient of the main button, the chosen option and the New best pill: top, middle, bottom.")] public Color goldTop = H(0xffe6a3);
        public Color goldMid = H(0xe9c877);
        public Color goldBottom = H(0xb88a34);
        [Tooltip("Bright line round gold pieces.")] public Color goldEdge = H(0xfff0c0);
        [Tooltip("Element colours on the menus.")] public Color[] elements = { H(0xff7a52), H(0x52aaff), H(0x62d474), H(0xf4cc52), H(0xb08cff) };
        [Tooltip("Dark tone of each element, behind element pills and portraits.")] public Color[] elementDarks = { H(0x5a1e12), H(0x0f2c52), H(0x14401d), H(0x4d3c0c), H(0x2e1c52) };

        [Header("Page background and scrim")]
        [Tooltip("Colour behind everything on a full page.")] public Color pageBase = H(0x0a0d18);
        [Tooltip("Multiplies the painted ui-menu-bg. White shows it as painted.")] public Color paintedBgTint = new Color(0.72f, 0.72f, 0.74f, 1f);
        [Tooltip("Multiplies the boss picture used when there is no painted background.")] public Color bossBgTint = new Color(0.42f, 0.42f, 0.45f, 1f);
        [Tooltip("Dark fade from the top edge, so the title reads over the candles.")] public Color topShade = H(0x060810, 0.8f);
        public float topShadeHeight = 420;
        [Tooltip("Dark fade from the bottom edge, behind the buttons there.")] public Color bottomShade = H(0x060810, 0.7f);
        public float bottomShadeHeight = 520;
        [Tooltip("Colour over the screen behind a panel.")] public Color scrim = H(0x060810, 0.78f);
        [Tooltip("Scrim strength on the results screen.")] public float scrimResults = 0.84f;

        [Header("Page layout")]
        [Tooltip("Space at the left and right edge of a full page.")] public float pageSide = 36;
        public float pageTop = 44;
        public float pageBottom = 36;
        [Tooltip("Space between the parts of a page.")] public float pageGap = 20;

        [Header("Panel (ui-panel)")]
        public float panelWidth = 1000;
        [Tooltip("Height of a panel that scrolls.")] public float panelTallHeight = 2328;
        public float panelCorner = 28;
        public float panelPad = 40;
        [Tooltip("Space between the parts of a panel.")] public float panelGap = 14;
        public Color panelTop = H(0x1b2134, 0.98f);
        public Color panelBottom = H(0x111524, 0.98f);
        [Tooltip("The middle colour of the painted ui-panel. The fade at the end of a scrolling list goes to this colour, so change it with the art.")] public Color panelArtColour = H(0x111317);
        [Tooltip("Width of a sheet, the small panel over a page.")] public float sheetWidth = 960;
        [Tooltip("The most height the scrolling part of a sheet takes.")] public float sheetMaxList = 1500;

        [Header("Type")]
        public float titleFont = 60;
        public float subtitleFont = 30;
        public float bodyFont = 30;
        [Tooltip("The smallest text on any menu.")] public float smallFont = 28;
        public float sectionFont = 28;
        [Tooltip("Letter spacing of section headers, in hundredths of the letter size.")] public float sectionSpacing = 14;
        public float sectionHeight = 58;

        [Header("Buttons (ui-button)")]
        public float primaryHeight = 136;
        public float primaryFont = 48;
        public float buttonHeight = 120;
        public float buttonFont = 40;
        [Tooltip("Height of a button in a tight row, and of the quiet text button.")] public float buttonSmallHeight = 110;
        public float buttonSmallFont = 34;
        public float quietFont = 32;
        public float buttonCorner = 20;
        public float buttonIcon = 44;
        public float buttonIconGap = 14;
        [Tooltip("Side of a square icon button.")] public float iconButtonSize = 110;
        public Color buttonTop = H(0x232a42);
        public Color buttonBottom = H(0x181d30);
        [Tooltip("The grey of the painted ui-button. Tints are divided by it, so the button comes out in the colour asked for.")] [Range(0.3f, 1f)] public float buttonArtGrey = 0.85f;
        [Tooltip("Corner radius of the painted ui-button in its own pixels; scales the art to the corner above.")] public float buttonArtCorner = 23;
        [Tooltip("Soft light round the main button.")] public Color primaryGlow = H(0xe9c877, 0.3f);
        public float glowSize = 26;
        [Tooltip("Text and icon of a button that loses something, such as Restart.")] public Color dangerInk = H(0xffb4a8);
        public Color dangerRim = H(0xff6e5a, 0.55f);
        [Range(0, 1), Tooltip("Alpha of a part that cannot be used now.")] public float disabledAlpha = 0.5f;

        [Header("List rows")]
        public float rowMinHeight = 116;
        public float rowCorner = 18;
        public float rowSidePad = 24;
        public float rowLabelFont = 36;
        public float rowHelpFont = 28;
        public float rowIcon = 56;
        public float rowChevron = 40;
        [Tooltip("Row fill on a code-drawn panel.")] public Color rowFill = H(0x0a0d18, 0.55f);
        [Tooltip("Row fill on the painted panel, which is nearly black: lighter, so the rows still stand out.")] public Color rowFillOnArt = H(0x232a42, 0.55f);
        public Color rowLine = new Color(1, 1, 1, 0.09f);
        [Tooltip("Width of the gold bar on the left edge of a row that is on.")] public float rowBarWidth = 6;
        public Color rowPressed = new Color(0.8f, 0.8f, 0.8f, 1f);

        [Header("Switch, stepper, choice")]
        public Vector2 switchSize = new Vector2(120, 64);
        public float switchKnob = 52;
        public Color switchOff = H(0x262c42);
        public Color switchOffLine = new Color(1, 1, 1, 0.2f);
        public Color switchOnTop = H(0xf2d68c);
        public Color switchOnBottom = H(0xc99a3e);
        public Color knobOff = H(0x8f8a80);
        public Color knobOn = H(0xfffaf0);
        public float stepKey = 96;
        public float stepValueWidth = 84;
        public float stepValueFont = 46;
        public float choiceHeight = 96;
        public float choiceFont = 30;
        public Color choiceWell = new Color(0, 0, 0, 0.4f);

        [Header("Pill (ui-pill)")]
        public float pillHeight = 52;
        public float pillFont = 28;
        public float pillGem = 34;
        public Color pillFill = H(0x080a14, 0.75f);
        public Color pillLine = H(0xe9c877, 0.4f);
        [Range(0, 1), Tooltip("Strength of the coloured line round an element pill.")] public float pillElementLine = 0.6f;

        [Header("Card (ui-card-frame)")]
        public float cardCorner = 24;
        public float cardRim = 3;
        public Color cardTop = H(0x1b2134);
        public Color cardBottom = H(0x12162a);
        [Tooltip("How far the painted card frame is scaled down: 1.6 makes its 13 px gold rim 8 px wide.")] public float cardArtScale = 1.6f;
        [Tooltip("Width of the painted card rim after scaling. The card's content starts inside it.")] public float cardArtRim = 9;
        [Tooltip("Width of the coloured left edge.")] public float cardEdge = 10;
        [Range(0, 1), Tooltip("Strength of the light round a chosen card.")] public float cardGlow = 0.5f;
        public float ribbonHeight = 48;

        [Header("Stats, stars, portraits, bars")]
        public float statFont = 40;
        public Color statTile = new Color(0, 0, 0, 0.38f);
        public float miniStar = 36;
        public float miniStarGap = 4;
        public Color starEmptyFill = H(0x2a2f44);
        public Color starEmptyLine = H(0x6a6f84);
        public float portraitRing = 4;
        [Tooltip("Laid over a greyed portrait (a fallen hero).")] public Color portraitGrey = H(0x3a3d48, 0.62f);
        public Color barBack = new Color(0, 0, 0, 0.5f);
        public float barHeight = 28;

        [Header("Boss select")]
        public float bossCardHeight = 376;
        public float runCardHeight = 300;
        public float bossCardGap = 22;
        [Tooltip("Share of the card's width the boss painting takes.")] [Range(0.2f, 1f)] public float bossCardPicture = 0.6f;
        [Tooltip("Which height of each boss painting stays in view, 0 the top, 1 the bottom. In the order of the bosses.")] public float[] bossCardFocus = { 0.28f, 0.3f, 0.2f, 0.28f };
        [Range(0, 1), Tooltip("Strength of the words on a boss card that is not open yet.")] public float lockedCard = 0.7f;
        [Tooltip("Tint of the picture on that card.")] public Color lockedPicture = new Color(0.36f, 0.37f, 0.44f, 1);
        [Tooltip("Space from the left and top of a boss card to its text.")] public float bossCardPad = 36;
        public float bossCardPadTop = 26;
        [Tooltip("Width of the text on a boss card, kept off the bright part of the painting.")] public float bossCardTextWidth = 560;
        public float runCardTextWidth = 430;
        public float bossCardNameFont = 46;
        [Tooltip("Size of each boss picture on the run card.")] public float runBust = 150;
        [Tooltip("Space right of the run card's pictures and best line, where the arrow sits.")] public float runSide = 136;
        public float cardArrow = 96;
        public Color cardArrowFill = H(0x0a0d18, 0.8f);
        [Tooltip("The check on a picked boss card, on its gold disc.")] public Color markInk = H(0x1a1206);

        [Header("Results: the fight's echo (longest chain, embers)")]
        [Tooltip("Seconds the longest chain takes to count up, after the score has landed.")] public float resChainTime = 0.4f;
        [Tooltip("The record stamp: seconds it takes to land, the scale it lands from, its size in canvas px.")] public float resStampTime = 0.28f;
        public float resStampFrom = 1.8f, resLaurelSize = 54;
        [Tooltip("Size of the painted laurel beside the New best pill of the score.")] public float resScoreLaurel = 104;
        [Tooltip("Embers in the boss's colour behind the stars of a win (UI pictures). 0 for none.")] public int resEmbers = 12;
        [Tooltip("The last ember starts this many seconds in, and each one drifts for this long.")] public Vector2 resEmberTime = new Vector2(1.1f, 1.8f);
        [Tooltip("Smallest and largest ember, canvas px.")] public Vector2 resEmberSize = new Vector2(16, 34);
        [Tooltip("Width they spread over and height they rise, canvas px, from the foot of the stars.")] public Vector2 resEmberArea = new Vector2(760, 330);

        [Header("Results, pause and settings")]
        [Tooltip("Space between the parts of the results panel.")] public float resGap = 14;
        [Tooltip("Space above the first part and under the last one of the results panel.")] public float resPad = 38;
        public float verdictFont = 96;
        [Tooltip("Letter spacing of VICTORY and DEFEAT, in hundredths of the letter size.")] public float verdictSpacing = 14;
        public Color verdictWinTop = H(0xfff0c0);
        public Color verdictWinBottom = H(0xe9c877);
        public Color verdictLossTop = H(0xffc2b8);
        public Color verdictLossBottom = H(0xff7a68);
        [Tooltip("Height of the boss picture.")] public float resArtHeight = 330;
        [Tooltip("How far the star row reaches up over the foot of the boss picture.")] public float resStarOverlap = 40;
        [Tooltip("Size of the middle star against the other two.")] public float resMiddleStar = 1.14f;
        public float resRuleIcon = 34;
        public float resHeadFont = 40;
        [Tooltip("Height of one hero's damage row, and its picture.")] public float dmgRowHeight = 80;
        public float dmgFace = 70;
        public float dmgNameFont = 32;
        public float dmgNameWidth = 130;
        public float dmgValueFont = 34;
        public float dmgValueWidth = 130;
        [Tooltip("Width of Top hitter, Fell or Benched at the end of a damage row.")] public float dmgTagWidth = 130;
        [Tooltip("The boss's health left, on a loss.")] public Color bossLeftFill = H(0xe0393e);
        public float bossLeftHeight = 40;
        public Color featFill = H(0x3c2e0a, 0.45f);
        public Color featRim = H(0xe9c877, 0.4f);
        public float featStar = 44;
        [Tooltip("Width of the Close button of the Settings panel against Reset to defaults beside it.")] public float settingsCloseShare = 1.4f;

        [Header("Boss info")]
        [Tooltip("Height of the painting with the name on it.")] public float infoArtHeight = 430;
        [Tooltip("Which height of each boss painting stays in view, 0 the top, 1 the bottom. In the order of the bosses.")] public float[] infoArtFocus = { 0.34f, 0.2f, 0.05f, 0.22f };
        [Tooltip("Width of the rim of the painted ui-panel. The painting starts inside it.")] public float panelArtRim = 10;
        public float infoPad = 30;
        [Tooltip("Space between the lines.")] public float infoGap = 10;
        public float infoIcon = 56;
        public float infoNameFont = 32;
        [Tooltip("The \"More\" mark on the bottom edge of a page that scrolls.")] public float infoMoreHeight = 52;
        public float infoMoreWidth = 168;
        public float infoMoreIcon = 32;
        public Color infoMoreFill = H(0x0a0d18, 0.95f);
        [Tooltip("Name and icon of a board action or piece.")] public Color boardInk = H(0xe7c9ff);
        public float chipHeight = 96;
        public float chipIcon = 44;
        public Color chipFill = H(0x3c0a0c, 0.55f);
        public Color chipRim = H(0xff6252, 0.5f);
        public Color chipInk = H(0xffd0c8);
        public Color chipMegaFill = H(0x5a0e12, 0.8f);
        public Color chipMegaRim = H(0xff5a4a);

        [Header("Team pick")]
        [Tooltip("Corner of the small flat panels (the boss bar and the team strip).")] public float boxCorner = 22;
        [Tooltip("Space between the parts of the team screen.")] public float teamGap = 16;
        public float vsHeight = 130;
        [Tooltip("Boss pictures in the boss bar. Each opens that boss's info, so keep it 96 or more.")] public float vsFace = 104;
        public float vsNameFont = 38;
        public float vsChangeWidth = 230;
        [Tooltip("The small i on a boss picture: its disc and the icon in it.")] public float infoBadge = 40;
        public float infoBadgeIcon = 30;
        public Color infoBadgeFill = H(0x0a0d18, 0.9f);
        public float tabHeight = 140;
        public float tabCorner = 18;
        public float tabGem = 44;
        public float tabNameFont = 30;
        public Color tabTop = H(0x0a0d18, 0.75f);
        public Color tabBottom = H(0x0a0d18, 0.85f);
        public Color tabLine = new Color(1, 1, 1, 0.12f);
        [Tooltip("The triangle under the open tab.")] public float tabPointer = 34;
        [Tooltip("The least height of a hero card. Wants, Bond or a long sentence make it higher.")] public float heroCardHeight = 340;
        public float heroCardGap = 16;
        public float heroBustWidth = 320;
        [Tooltip("Where the text of a hero card starts.")] public float heroTextLeft = 330;
        public float heroTextRight = 24;
        public float heroNameFont = 44;
        public float heroAbilityFont = 36;
        public float heroStar = 32;
        [Tooltip("Multiplies the picture of a hero that is not on the team.")] public Color heroNotPicked = new Color(0.8f, 0.8f, 0.82f, 1f);
        [Tooltip("Common, Rare, Epic, Legendary.")] public Color[] rarities = { H(0xa7b0c2), H(0x5fb4ff), H(0xc07bff), H(0xffb02e) };
        public float stripFace = 128;
        [Tooltip("Width of the outer ring that marks a slot of the strip.")] public float stripMark = 5;
        [Tooltip("How far that ring stands off the picture.")] public float stripMarkGap = 9;

        [Header("Lab")]
        [Tooltip("The section chips under the title. Keep them 96 or higher.")] public float labChipHeight = 96;
        public float labChipGap = 12;
        public float labChipFont = 30;
        public Color labChipFill = H(0x0a0d18, 0.7f);
        public Color labChipRim = H(0xe9c877, 0.3f);
        [Tooltip("Fill of the chip of the section in view.")] public Color labChipOnFill = H(0x46340a, 0.75f);
        [Tooltip("Ability name on a cutscene preview button. The kind sits under it in the smallest text.")] public float labPreviewFont = 32;
    }
}
