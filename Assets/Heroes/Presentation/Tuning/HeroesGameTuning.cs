using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of HeroesGame.cs (boss panel, board backing, hero cards, message box, boost offer and end panel). Defaults are the values the code used before part 8. Positions are canvas pixels of the 1080 x 2400 design, from the bottom left.</summary>
    public sealed class HeroesGameTuning : TuningAsset
    {
        [Header("Screen")]
        public Color screenBack = new Color(0.07f, 0.07f, 0.12f);
        public Color statusColour = new Color(1f, 0.9f, 0.5f);
        public Vector2 statusPos = new Vector2(60, 2342);
        public Vector2 statusSize = new Vector2(820, 52);
        public float statusFont = 28;

        [Header("Boss panel")]
        public Color bossPanelColour = new Color(0.09f, 0.09f, 0.14f);
        public Vector2 bossPanelPos = new Vector2(40, 1650);
        public Vector2 bossPanelSize = new Vector2(1000, 700);
        public Vector2 bossGlowPos = new Vector2(140, 1660);
        public Vector2 bossGlowSize = new Vector2(800, 640);
        public Color bossGlowColour = new Color(0.25f, 0.28f, 0.4f, 0.5f);
        public Vector2 bossBarPos = new Vector2(60, 2284);
        public float bossBarHeight = 52;
        public Color bossBarBack = new Color(0.15f, 0.04f, 0.05f);
        [Tooltip("The ghost bar that trails the health bar.")] public Color bossBarGhost = new Color(1f, 0.85f, 0.6f, 0.8f);
        public Color bossBarFill = new Color(0.85f, 0.15f, 0.2f);
        public float bossHpFont = 34;
        public float bossHpFontMin = 22;

        [Header("Board")]
        public float boardBackGrow = 10;
        public Color boardBackColour = new Color(0.04f, 0.04f, 0.07f);
        public Color cellColour = new Color(0.08f, 0.08f, 0.12f);
        [Tooltip("Border of the selected cell.")] public Color cellSelectedColour = Color.white;
        [Tooltip("Unused since the ice redraw: the ice pane's look is in HeroesGameHudTuning (iceGlass and the fields after it).")] public Color iceFill = new Color(0.8f, 0.95f, 1f, 0.6f);
        [Tooltip("Unused since the ice redraw.")] public Color iceLabel = new Color(0.1f, 0.3f, 0.5f);
        [Tooltip("Unused since the ice redraw.")] public float iceLabelFont = 30;
        public float markFont = 64;
        public Color markBombBack = new Color(0.1f, 0.1f, 0.15f, 0.85f);
        public Color markPowerBack = new Color(1f, 1f, 1f, 0.9f);

        [Header("Hero cards")]
        public float cardY = 90;
        public Color cardDarkMix = new Color(0.1f, 0.1f, 0.15f);
        [Range(0, 1), Tooltip("How far a card goes from its colour toward the dark mix.")] public float cardDarkAmount = 0.65f;
        public Color cardDownColour = new Color(0.25f, 0.25f, 0.28f);
        [Range(0, 1)] public float cardDownAmount = 0.8f;
        public Color cardHurtColour = new Color(0.95f, 0.1f, 0.1f);
        [Range(0, 1)] public float cardHurtAmount = 0.8f;
        [Range(0, 1)] public float cardFlashAlpha = 0.9f;
        [Range(0, 1)] public float cardGlowAlpha = 0.9f;
        [Tooltip("Not used since the part 9 fix round: the hp number stays white and its edge turns to hpEdgeHurt instead.")] public Color hpLabelHurt = new Color(1f, 0.3f, 0.3f);
        [Tooltip("Canvas pixels of the dark edge round the hero hp number (eight offset copies, so a true pixel width).")] public float hpEdge = 3;
        public Color hpEdgeColour = new Color(0.04f, 0.04f, 0.07f, 1f);
        [Tooltip("Edge colour at the start of the hurt flash, fading back to hpEdgeColour.")] public Color hpEdgeHurt = new Color(0.45f, 0.04f, 0.04f, 1f);
        public float hpLabelFont = 24;
        public Color hpGhostBack = new Color(0.15f, 0.05f, 0.05f);
        public Color hpGhostFill = new Color(1f, 0.85f, 0.6f, 0.8f);
        public Color hpFill = new Color(0.3f, 0.85f, 0.35f);
        public Color chargeBack = new Color(0.08f, 0.08f, 0.15f);
        public float nameFont = 32;
        public float nameFontMin = 16;
        public float nameFontMax = 30;
        public Color shieldTextColour = new Color(0.6f, 0.85f, 1f);
        public float shieldTextFont = 30;
        public Color stateTextColour = new Color(1f, 0.6f, 0.6f);
        public float stateTextFont = 36;
        public float abilityFont = 26;
        public Color abilityTextColour = new Color(0.85f, 0.88f, 0.95f);

        [Header("Message box, offer and end panel")]
        public Vector2 bannerPos = new Vector2(40, 1385);
        public Vector2 bannerSize = new Vector2(1000, 110);
        public float bannerFont = 54;
        public float bannerFontMin = 26;
        public Color offerPanel = new Color(0.05f, 0.05f, 0.1f, 0.96f);
        public Color offerWhyColour = new Color(0.8f, 0.85f, 0.95f);
        public Color offerButton = new Color(0.25f, 0.3f, 0.5f);
        public float offerLabelFont = 48;
        [Tooltip("Seconds after the offer opens during which taps are ignored (the HTML waits 0.5).")] public float offerIgnoreSeconds = 0.5f;
        public Color endPanel = new Color(0.03f, 0.03f, 0.06f, 0.96f);
        public float endTitleFont = 96;
        public Color restartButton = new Color(0.25f, 0.5f, 0.3f);
        public float restartFont = 56;

        [Header("Boss health bar on hits (part 9)")]
        [Range(0, 1), Tooltip("Share of the boss's max health one drop must take to shake the bar.")] public float bossShakeMinShare = 0.03f;
        [Range(0, 1), Tooltip("Share at which the shake reaches its largest size.")] public float bossShakeFullShare = 0.15f;
        [Tooltip("Canvas pixels of the shake at the smallest and at the largest big hit.")] public Vector2 bossShakeAmp = new Vector2(10, 30);
        [Tooltip("Seconds the shake lasts.")] public float bossShakeTime = 0.42f;
        [Tooltip("Shakes per second.")] public float bossShakeHz = 22f;
        [Tooltip("Scale bump of the name and numbers on a big hit.")] public float bossTextPunch = 0.16f;
        [Tooltip("Seconds the white flash over the bar fill lasts.")] public float bossFlashTime = 0.2f;
        [Tooltip("Flash alpha for a big hit and for any smaller drop, 0 to 1.")] public Vector2 bossFlashAlpha = new Vector2(0.25f, 0.18f);
        [Tooltip("TMP SDF outline of the boss name and numbers (0 to 1). Off by default: it does not show at this size; bossTextEdge does the job.")] public float bossTextOutline = 0f;
        [Tooltip("Canvas pixels of the dark edge round the boss name and numbers (eight offset copies in bossTextOutlineColour).")] public float bossTextEdge = 3;
        [Tooltip("Colour of the dark edge round the boss name and numbers.")] public Color bossTextOutlineColour = new Color(0.05f, 0.02f, 0.04f, 1f);
        [Tooltip("The boss's lagging bar colour as it drains (the ghost starts at the ghost colour above).")] public Color bossGhostDrain = new Color(1f, 0.85f, 0.6f, 0.8f);
        [Tooltip("Seconds the boss's lagging bar takes to reach the drain colour.")] public float bossGhostTintTime = 0.45f;
    }
}
