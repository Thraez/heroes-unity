using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of HeroesGame.Hud.cs (boss panel, strip row, board extras, cell pieces, hero card marks). Defaults are the values the code used before part 8. Positions are canvas pixels of the 1080 x 2400 design, from the bottom left.</summary>
    public sealed class HeroesGameHudTuning : TuningAsset
    {
        static Color H(int rgb, float a = 1f) { var c = (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); c.a = a; return c; }

        [Header("Boss panel: break meter and boost tick")]
        public Vector2 breakBarPos = new Vector2(60, 2268);
        public float breakBarHeight = 10;
        public Color breakBack = new Color(0.16f, 0.14f, 0.07f);
        public Color breakFill = H(0xf2c14e);
        [Tooltip("Break meter fill while the boss is open (vulnerable).")] public Color breakFillOpen = H(0xfff2b0);
        [Tooltip("Canvas y of the boost tick under the bar.")] public float boostTickY = 2284;
        public float boostTickWidth = 6;
        public float boostTickHeight = 52;
        public Color boostTickColour = new Color(1, 1, 1, 0.55f);

        [Header("Boss panel: caption pill and tags")]
        [Tooltip("Canvas y of the caption pill and the two tag boxes when the break meter is shown.")] public float tagsYWithBreak = 2236;
        [Tooltip("Same, when the break meter is off.")] public float tagsYNoBreak = 2250;
        public float pillX = 310;
        public Vector2 pillSize = new Vector2(460, 32);
        public Color pillColour = new Color(0.05f, 0.04f, 0.08f, 0.75f);
        public Vector2 pillShapePos = new Vector2(12, 4);
        public float pillShapeSize = 24;
        [Tooltip("Caption text shift right when the element shape shows.")] public float captionShiftX = 20;
        public float captionFont = 26;
        public Color captionColour = H(0xc9b8e6);
        public float tagLeftX = 60;
        public float tagRightX = 720;
        public Vector2 tagSize = new Vector2(300, 32);
        public float tagFont = 26;
        [Tooltip("The second tag row (gem ban, forge).")] public Vector2 tagRowPos = new Vector2(60, 2200);
        public Vector2 tagRowSize = new Vector2(960, 32);
        public float tagRowOutline = 0.25f;

        [Header("Boss panel: cast note")]
        [Tooltip("Bottom left of the cast note before the stage moves it; HeroStageTuning.noteRect has the final say.")] public Vector2 notePos = new Vector2(90, 1702);
        public Vector2 noteSize = new Vector2(900, 62);
        [Tooltip("Dark backing behind the cast note, so it reads over the heroes and the boss scene.")] public Color noteColour = new Color(0.03f, 0.035f, 0.07f, 0.9f);
        public float noteFont = 34;
        [Tooltip("Smallest cast note font: the line shrinks to fit the box, never under 28.")] public float noteFontMin = 28;
        [Tooltip("Seconds the cast note fades out at its end.")] public float noteFade = 0.3f;
        [Range(0, 1), Tooltip("How far the caster colour is mixed toward white.")] public float noteWhiten = 0.35f;
        [Tooltip("Seconds a cast note stays, counted from the end of the cutscene (it waits while one plays).")] public float noteSeconds = 1.6f;

        [Header("Boss panel: next-attack line")]
        public Vector2 linePos = new Vector2(60, 1680);
        public Vector2 lineSize = new Vector2(960, 56);
        public Color linePillColour = new Color(0.04f, 0.05f, 0.1f, 0.6f);
        public float lineFont = 34;
        public float lineFontMin = 20;
        [Tooltip("Font size ceiling while the attack is about to land.")] public float lineFontSoon = 38;
        public Color lineColour = H(0xc9b8e6);
        public Color lineSoonColour = H(0xff7070);
        public Color lineMegaColour = H(0xffb347);
        [Tooltip("Canvas pixels added to the text width for the pill.")] public float linePillPad = 60;
        public float linePillMaxWidth = 1000;

        [Header("Strip row (rush bar, boss clock, notes)")]
        public Vector2 stripBarPos = new Vector2(50, 1618);
        public Vector2 stripBarSize = new Vector2(280, 24);
        public Color stripBack = H(0x26304a);
        public Color stripFill = H(0xffd24a);
        public Color rushFrozenColour = H(0xbfe6ff);
        public Color clockFill = H(0x8893aa);
        public Color clockText = H(0xaeb9d2);
        public float stripTextY = 1610;
        public float stripTextHeight = 36;
        public float stripFont = 26;
        public float stripFontMin = 16;
        public Vector2 stripMainX = new Vector2(345, 480);
        public Vector2 stripSwapX = new Vector2(50, 280);
        public Vector2 stripStashX = new Vector2(240, 600);
        public Vector2 stripBanX = new Vector2(760, 270);
        public Color swapUsedColour = H(0x7b8499);
        public Color swapReadyColour = H(0x8ee6a4);

        [Header("Rush border and next-gem preview")]
        public float rushFrameGrow = 6;
        public float rushFrameSize = 1012;
        public float rushFrameThick = 8;
        public float rushPulseBase = 0.6f;
        public float rushPulseAmp = 0.4f;
        [Tooltip("Radians per second.")] public float rushPulseSpeed = 12;
        public float previewY = 1650;
        public float previewHeight = 26;
        public float previewTileX = 40;
        public float previewTileWidth = 112;
        public Vector2 previewShapePos = new Vector2(46, 3);
        public float previewShapeSize = 20;
        [Range(0, 1)] public float previewTileAlpha = 0.2f;

        [Header("Message line")]
        public Color bannerColour = new Color(0.04f, 0.05f, 0.1f);
        [Range(0, 1)] public float bannerAlpha = 0.85f;
        [Tooltip("Seconds the message fades at its end.")] public float bannerFade = 0.3f;

        [Header("Held swap (one frame round both gems while a boss attack holds the board)")]
        public Color heldColour = new Color(1f, 0.93f, 0.66f, 1f);
        public Color heldEdgeColour = new Color(0.04f, 0.04f, 0.08f, 0.8f);
        [Tooltip("Canvas px: from a gem's centre to the frame, the line's width, and the dark edge each side of it.")] public float heldHalf = 97;
        public float heldWidth = 7, heldEdge = 3;
        public int heldCorner = 24;
        [Tooltip("Pulses per second.")] public float heldPulse = 2;

        [Header("Cells: the Sunspot's light, drawn under the gem")]
        [Tooltip("Warm glow behind the lit gem (alpha is its brightest) and its size, canvas px. A cell is 192, the gem 176.")] public Color sunGlow = new Color(1f, 0.72f, 0.2f, 0.95f);
        public float sunGlowSize = 250;
        [Tooltip("Strength of the painted rays behind the gem.")] [Range(0, 1)] public float sunRaysAlpha = 0.7f;

        [Header("Cells: ice over a frozen gem (HeroesGame.Hud BuildIce)")]
        [Tooltip("Canvas px the ice pane sits inside the 192 px cell on every side. Its corners are rounded like the cell (HeroStageTuning.cellCorner).")] public float iceInset = 5;
        [Tooltip("Fill of the pane. The alpha is low so the gem's colour reads through the ice (the old flat tile was 0.6).")] public Color iceGlass = new Color(0.72f, 0.9f, 1f, 0.1f);
        [Tooltip("Bright line on the pane's edge, and its width in canvas px.")] public Color iceRim = new Color(0.88f, 0.97f, 1f, 0.95f);
        public float iceRimWidth = 6;
        [Tooltip("Fainter line 5 px inside the rim, which gives the pane some thickness. Alpha 0 leaves it out.")] public Color iceInnerLine = new Color(0.8f, 0.95f, 1f, 0.3f);
        [Tooltip("Frost creeping in from the corners: its size in canvas px at the bottom left, bottom right, top right and top left corner (0 leaves a corner clear). Painted rime-bloom quarters when the file is there, a drawn corner of rime otherwise. Past about 65 it starts to cover the gem, whose colour the player needs to break the ice.")] public Vector4 iceFrostSizes = new Vector4(62, 44, 54, 48);
        [Tooltip("Canvas px the frost starts inside the pane's corner, so it does not poke past the rounded corner.")] public float iceFrostInset = 2;
        [Range(0, 1)] public float iceFrostAlpha = 0.9f;
        [Tooltip("The two diagonal glints: centre x and y inside the pane (from its bottom left), length and thickness, canvas px.")] public Vector4 iceGlintA = new Vector4(40, 142, 56, 9);
        public Vector4 iceGlintB = new Vector4(56, 126, 30, 5);
        [Tooltip("Degrees the glints are turned (45 runs from the lower left to the upper right).")] public float iceGlintAngle = 45;
        public Color iceGlint = new Color(1f, 1f, 1f, 0.4f);
        [Tooltip("Thaw count badge in the bottom right corner: its diameter, and its gap from the pane's right and bottom edges, canvas px.")] public float iceBadgeSize = 56;
        public Vector2 iceBadgeInset = new Vector2(7, 7);
        public Color iceBadgeFill = new Color(0.03f, 0.09f, 0.16f, 0.9f);
        public Color iceBadgeRim = new Color(0.82f, 0.95f, 1f, 1f);
        public float iceBadgeFont = 36;
        public Color iceBadgeText = Color.white;
        [Tooltip("Unused since the ice redraw (the thaw count sits on a badge now): the old corner number.")] public float iceFont = 40;
        [Tooltip("Unused since the ice redraw.")] public Color iceColour = H(0x0b2030);
        [Tooltip("Unused since the ice redraw.")] public Vector2 icePos = new Vector2(-6, 2);
        [Tooltip("Unused since the ice redraw.")] public Vector2 iceSize = new Vector2(184, 70);
        [Tooltip("Unused since the ice redraw (the three white bars are gone; glints and frost took their place).")] public Color crackColour = new Color(1f, 1f, 1f, 0.85f);

        [Header("Cells: gem dimming")]
        [Range(0, 1)] public float gemDeadAlpha = 0.35f;
        [Range(0, 1)] public float gemLockedAlpha = 0.8f;

        [Header("Cells: piece overlays")]
        public float overSize = 176;
        public Vector2 overCentre = new Vector2(96, 96);
        public Color spikeColour = H(0xff3b3b);
        public Vector2 spikeBadgePos = new Vector2(134, 136);
        public float spikeBadgeSize = 76;
        [Tooltip("Dark rim behind the spike's count, so the number stands clear of the gem and the thorns.")] public Color spikeBadgeRim = new Color(0.07f, 0.04f, 0.04f, 0.95f);
        [Tooltip("Painted spike (grove-thorn): tint (bark brown), middle of the left and right thorn and their size, as shares of the piece's square.")] public Color spikeBark = new Color(1f, 0.66f, 0.58f);
        public Vector2 spikeThornL = new Vector2(0.14f, 0.42f), spikeThornR = new Vector2(0.88f, 0.3f), spikeThornSize = new Vector2(0.46f, 0.92f);
        [Tooltip("Lump of Colossus bark between the thorns' feet: middle and size, as shares of the piece's square.")] public Vector2 spikeLump = new Vector2(0.5f, 0.2f);
        public float spikeLumpSize = 0.5f;
        public Color spikeBadgeColour = H(0xb01818);
        [Tooltip("Badge colour with one move left.")] public Color spikeBadgeUrgent = H(0xff2020);
        public float spikeFont = 52;
        public Color shellFill = H(0x4a3524, 0.6f);
        public float shellFrameThick = 10;
        public Color shellFrame = H(0x8a6238);
        public float shellInnerThick = 4;
        public Color shellInner = H(0x2e2016);
        [Header("The cage of The Missing Friend: one bar for each hit it still takes")]
        public Color cageIron = H(0x4a3a66);
        public Color cageLight = H(0x9a86c4);
        public Color cageDark = H(0x1c1430);
        [Tooltip("Width of the painted burst of the cage, of a hit on it, and how far the burst sits above the middle of the square.")] public Vector3 cageBurst = new Vector3(270, 300, 0);
        [Tooltip("Size of the painted cage against its square, and the number on its lock: centre x and y, size and font.")] public float cageArt = 1.1f;
        [Tooltip("How far up the face stands, to look out over the lock.")] public float cageFace = 12;
        public Vector4 cageCount = new Vector4(88, 14, 38, 28);
        [Tooltip("Thickness of the frame, width of a bar, width of the light on it, and what is left of a broken bar at each end (a share). Only without the painted cage.")] public Vector4 cageBars = new Vector4(15, 11, 3, 0.13f);
        public float rivetSize = 12;
        public Color rivetColour = H(0x5a4a28);
        public float shellFont = 46;
        public float shellTextHeight = 56;
        public Color shellTextColour = H(0xf6ead0);
        public float eyeFrameThick = 4;
        public Color eyeFrame = H(0xa24bff);
        public Vector2 almondSize = new Vector2(120, 46);
        public Color almondColour = H(0xf4e6ff);
        public float irisSize = 38;
        public Color irisColour = H(0x7a1fd1);
        public float pupilSize = 16;
        public float lockFrameThick = 5;
        public Color lockColour = H(0xffd24a);
        public Color lockHole = H(0x7a5a00);

        [Header("Hero cards: marks")]
        public float markDotSize = 18;
        public Vector2 markFirst = new Vector2(24, 266);
        public float markStep = 28;
        public Vector2 badgePos = new Vector2(156, 252);
        public float badgeSize = 44;
        public Color badgeColour = new Color(0.04f, 0.05f, 0.08f, 0.87f);
        public float badgeShapeSize = 30;
        [Range(0, 1)] public float marksDownAlpha = 0.5f;

        [Header("Hero cards: states")]
        public Color crossColour = H(0xff6b6b);
        public float crossLength = 110;
        public float crossThick = 9;
        public Color hushVeil = new Color(0, 0, 0, 0.67f);
        public Color hushColour = H(0xff9ac0);
        public Color hushHole = H(0x5a2038);
        public float hushFont = 26;
        public Color shieldColour = H(0xbfe6ff);
        public float shieldThick = 4;
        public Color tapColour = H(0xffe27a);
        public float tapRingThick = 5;
        public float tapFont = 30;
        [Tooltip("Pulse of the tap ring and the queued glow: base, amount, radians per second.")] public Vector3 tapPulse = new Vector3(0.6f, 0.4f, 10);
        public Color hpLowColour = H(0xff6b6b);
        public Color hpGoodColour = H(0x6fe08a);
        [Range(0, 1), Tooltip("Health share under which the bar turns to the low colour.")] public float hpLowShare = 0.3f;
        [Range(0, 1)] public float reviveBarAlpha = 0.55f;
        public Color downPortrait = new Color(0.4f, 0.4f, 0.4f, 1f);
        public Color stateLabelColour = H(0xe6ebf5);
        [Tooltip("Ability icon colour before the hero accent is mixed in.")] public Color abilityTint = new Color(0.85f, 0.88f, 0.95f);
        [Range(0, 1)] public float abilityAccentMix = 0.45f;

        [Header("Hero cards: match pulse (part 9)")]
        [Tooltip("Seconds from the match to the card pulse. The HTML waits for its match orbs (0.33 s); line this up with the orb flight in HeroesFx.")] public float matchPulseDelay = 0.33f;
        [Tooltip("Seconds the card scale bump lasts.")] public float matchPulseTime = 0.28f;
        [Tooltip("Card scale bump for a match of 3, 4 and 5 or more (0.1 = 10% bigger at the peak). The HTML uses 0.04, 0.06, 0.08.")] public Vector3 matchPulseAmp = new Vector3(0.05f, 0.07f, 0.10f);
        [Tooltip("Largest scale bump of the three middle cards, whatever the match size: they have neighbours on both sides, so a bigger bump covers their names.")] public float matchPulseMidMax = 0.05f;
        [Tooltip("The first and last cards grow from their outer edge, so the pulse and its ring stay on screen.")] public bool matchPulseEdgePivot = true;
        [Tooltip("Seconds the colour ring takes to spread out from the card.")] public float matchRingTime = 0.42f;
        [Tooltip("Canvas pixels outside the card edge where the ring starts and where it ends.")] public Vector2 matchRingGrow = new Vector2(4, 12);
        [Tooltip("Canvas pixels of ring line.")] public float matchRingThick = 9;
        [Tooltip("Ring alpha for a match of 3, 4 and 5 or more.")] public Vector3 matchRingAlpha = new Vector3(0.65f, 0.9f, 1f);
        [Range(0, 1), Tooltip("How far the ring colour goes from the hero colour toward white.")] public float matchRingWhiten = 0.3f;
        [Tooltip("Smallest match that also flashes the card white.")] public int matchFlareMin = 5;
        [Range(0, 1), Tooltip("Alpha of that white flash at its start.")] public float matchFlareAlpha = 0.35f;
        [Tooltip("Seconds of that white flash.")] public float matchFlareTime = 0.12f;

        [Header("Hero cards: ability ready (part 9)")]
        [Tooltip("Canvas pixels outside the card edge of the ready rim at rest. The card is 192 x 470, so 3 makes the rim 198 x 476 and it stays off the neighbours' names.")] public float readyRimGrow = 3;
        [Tooltip("Canvas pixels outside the card edge the rim starts at when the hero becomes ready, before it snaps in. At most readyRimGrow + 8, so the snap never reaches the next card.")] public float readyRimFrom = 11;
        [Tooltip("Canvas pixels of rim line.")] public float readyRimThick = 6;
        [Tooltip("Rim alpha pulse: base, amount, radians per second. Base plus amount stays at or under 0.9.")] public Vector3 readyRimPulse = new Vector3(0.75f, 0.15f, 7f);
        [Range(0, 1), Tooltip("How far the rim colour goes from the hero colour toward white.")] public float readyRimWhiten = 0.35f;
        [Tooltip("Seconds of the snap-in when the hero becomes ready (rim closes in, READY pops).")] public float readyPopTime = 0.35f;
        [Tooltip("Scale READY pops in from. Clamped so READY never gets wider than readyMaxWidth.")] public float readyPopScale = 1.8f;
        [Tooltip("Canvas pixels of the READY label, centred on the card over the charge bar.")] public float readyFont = 40;
        [Range(0, 1), Tooltip("How far READY goes from the hero colour toward white. 0 is the plain hero colour.")] public float readyWhiten = 0f;
        [Tooltip("Canvas pixels of the dark outline round READY (drawn as offset copies, so it is a true pixel width).")] public float readyOutline = 4;
        public Color readyOutlineColour = new Color(0.04f, 0.04f, 0.07f, 1f);
        [Tooltip("Widest READY may get while it pops, canvas pixels (the card is 192 wide).")] public float readyMaxWidth = 190;
        [Tooltip("Canvas pixels of the shine that runs along a full charge bar.")] public float chargeShineWidth = 40;
        [Tooltip("Shine runs per second.")] public float chargeShineSpeed = 1.3f;
        [Range(0, 1)] public float chargeShineAlpha = 0.5f;

        [Header("Hero cards: health drop (part 9)")]
        [Tooltip("Seconds the health fill flashes white after a drop.")] public float hpFlashTime = 0.08f;
        [Tooltip("The lagging bar colour as it drains away: warm and solid, so the lost part reads apart from the bar and the white flash.")] public Color hpGhostDrain = new Color(1f, 0.85f, 0.6f, 0.8f);
        [Tooltip("Seconds the lagging bar takes to go from its hit colour (HeroesGameTuning.hpGhostFill) to the drain colour.")] public float hpGhostTintTime = 0.45f;

        [Header("Boost offer pop (part 9)")]
        [Tooltip("Seconds the boost offer panel takes to pop in.")] public float offerPopTime = 0.3f;
        [Range(0.5f, 1)] public float offerPopFrom = 0.85f;

        [Header("What a held swap does (the plate above the finger)")]
        [Tooltip("Seconds a swap is held before the plate shows, so a quick flick never flashes it.")] public float worthDelay = 0.12f;
        [Tooltip("Seconds the plate takes to fade in or out.")] public float worthFade = 0.08f;
        [Tooltip("Canvas pixels from the centre of the higher cell up to the plate.")] public float worthLift = 112;
        public float worthBigSize = 58, worthSmallSize = 36, worthPad = 14;
        public Color worthBack = new Color(0.05f, 0.04f, 0.09f, 0.92f);
        public Color worthBigColour = new Color(1f, 0.86f, 0.42f);
    }
}
