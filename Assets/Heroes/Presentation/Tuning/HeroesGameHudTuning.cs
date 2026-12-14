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
        public Vector2 notePos = new Vector2(190, 1742);
        public Vector2 noteSize = new Vector2(700, 52);
        public Color noteColour = new Color(0.04f, 0.05f, 0.1f, 0.8f);
        public float noteFont = 34;
        public float noteFontMin = 20;
        [Tooltip("Seconds the cast note fades out at its end.")] public float noteFade = 0.3f;
        [Range(0, 1), Tooltip("How far the caster colour is mixed toward white.")] public float noteWhiten = 0.35f;
        [Tooltip("Seconds a cast note stays.")] public float noteSeconds = 1.5f;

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

        [Header("Cells: ice and gem dimming")]
        public float iceFont = 40;
        public Color iceColour = H(0x0b2030);
        public Vector2 icePos = new Vector2(-6, 2);
        public Vector2 iceSize = new Vector2(184, 70);
        public Color crackColour = new Color(1f, 1f, 1f, 0.85f);
        [Range(0, 1)] public float gemDeadAlpha = 0.35f;
        [Range(0, 1)] public float gemLockedAlpha = 0.8f;

        [Header("Cells: piece overlays")]
        public float overSize = 176;
        public Vector2 overCentre = new Vector2(96, 96);
        public Color spikeColour = H(0xff3b3b);
        public Vector2 spikeBadgePos = new Vector2(130, 130);
        public float spikeBadgeSize = 74;
        public Color spikeBadgeColour = H(0xb01818);
        [Tooltip("Badge colour with one move left.")] public Color spikeBadgeUrgent = H(0xff2020);
        public float spikeFont = 52;
        public Color shellFill = H(0xd8c89a, 0.6f);
        public float shellFrameThick = 10;
        public Color shellFrame = H(0xf2e6bf);
        public float shellInnerThick = 4;
        public Color shellInner = H(0x8c7a4a);
        public float rivetSize = 12;
        public Color rivetColour = H(0x5a4a28);
        public float shellFont = 46;
        public float shellTextHeight = 56;
        public Color shellTextColour = H(0x3a2f14);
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
    }
}
