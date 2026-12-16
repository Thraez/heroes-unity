using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of the hero-piece mode (HeroesGame.Pieces.cs and HeroPieceFx.cs): the face medallion on a hero's
    /// gem, the links between pieces side by side, the passive auras, the waiting medallion over a column and the power
    /// effects. Sizes are canvas px.</summary>
    public sealed class HeroPieceTuning : TuningAsset
    {
        [Header("Medallion on the gem")]
        [Tooltip("Diameter of the round face window. The gem is 176, so its colour still shows round the medallion.")] public float face = 112;
        [Tooltip("Width of the rim in the element colour round the face.")] public float rim = 8;
        [Tooltip("Rim colour: the element colour mixed this far toward white.")] [Range(0, 1)] public float rimWhiten = 0.25f;
        [Tooltip("Width of the painted frame (piece-frame) as a multiple of the face: its hole is 0.64 of it, so 1.45 laps a few px over the face's edge.")] public float frameSize = 1.45f;
        [Tooltip("The painted clasp (piece-link) reaches this many canvas px over each of the two frames it joins.")] public float claspReach = 26;
        [Tooltip("Face backing: the element colour times this, behind the bust.")] [Range(0, 1)] public float backDim = 0.35f;
        [Tooltip("Bust size as a multiple of the face window: above 1 zooms in on the face.")] public float bustZoom = 1.9f;
        [Tooltip("Where the face is on the bust image, 0 to 1 from the bottom left. This point lands in the middle of the window.")] public Vector2 bustFace = new Vector2(0.52f, 0.7f);
        [Tooltip("A hero with no bust shows its stage figure: figure height as a multiple of the face window.")] public float figureZoom = 4.2f;
        [Tooltip("Figure only: how far under the measured head top the face middle sits, as a share of the figure height.")] public float figureFaceDrop = 0.07f;
        [Tooltip("Font size of the initial shown when a hero has no bust.")] public float initialFont = 64;
        [Tooltip("Medallion of a downed hero or a frozen passive: the face is darkened to this.")] public Color offTint = new Color(0.45f, 0.45f, 0.5f, 1f);

        [Header("Pulse when the power goes off")]
        [Tooltip("Seconds of the pulse on the medallion.")] public float pulseTime = 0.4f;
        [Tooltip("Extra scale at the peak of a pulse; a team-up pulse uses the second value.")] public Vector2 pulseScale = new Vector2(0.22f, 0.36f);
        [Tooltip("Seconds of the ghost medallion that pops where a cleared piece stood.")] public float ghostTime = 0.45f;
        [Tooltip("Ghost medallion grows from 1 to this scale as it fades.")] public float ghostGrow = 1.7f;

        [Header("Links between pieces side by side")]
        [Tooltip("Thickness of the link bar.")] public float linkWidth = 16;
        public Color linkColour = new Color(1f, 0.9f, 0.55f, 1f);
        [Tooltip("Link alpha: low and high of its slow breathing.")] public Vector2 linkAlpha = new Vector2(0.5f, 0.85f);
        [Tooltip("Breaths per second.")] public float linkBreath = 0.8f;
        [Tooltip("Seconds a link flares after its pair goes off together.")] public float linkFlare = 0.6f;

        [Header("Passive auras")]
        [Tooltip("Alpha of the aura frame on a marked cell: low and high of its breathing.")] public Vector2 auraAlpha = new Vector2(0.35f, 0.6f);
        [Tooltip("Breaths per second.")] public float auraBreath = 0.6f;
        [Tooltip("Soft glow width of the aura frame.")] public int auraGlow = 10;
        [Tooltip("Size of Light Feet's ready ring round Sola's medallion, as a multiple of the medallion.")] public float readyRing = 1.25f;

        [Header("Waiting medallion over the column")]
        [Tooltip("Diameter of the small face shown while a piece waits to come back.")] public float waitSize = 72;
        [Tooltip("Offset from the top edge of the board at the hero's column. Positive y is up, onto the ledge.")] public Vector2 waitOffset = new Vector2(0, 18);
        [Tooltip("Pixels it bobs up and down, and bobs per second.")] public Vector2 waitBob = new Vector2(5, 1.2f);
        [Tooltip("Alpha of the waiting medallion.")] [Range(0, 1)] public float waitAlpha = 0.9f;

        [Header("Drop-in when a piece comes back")]
        [Tooltip("Seconds of the drop.")] public float dropTime = 0.38f;
        [Tooltip("Pixels above its cell the medallion starts.")] public float dropHeight = 170;

        [Header("Power effects")]
        [Tooltip("Seconds the one-line note stays up for a piece power. A note from an ability is never replaced by one.")] public float noteSeconds = 1.3f;
        [Tooltip("Width of the painted burst on a cell a power touched (a cell is 216 wide).")] public float burstSize = 220;
        [Tooltip("How bright that burst is: its colour is added light, so at 1 a pale element nears white.")] [Range(0, 1)] public float burstBright = 0.8f;
        [Tooltip("Who did it (Temper, Stonefall, Ditto): the thread of light from the hero to its cell, seconds and width.")] public float threadTime = 0.2f, threadWidth = 44;
        [Tooltip("And how far the hero leans into it, play pixels.")] public float threadNudge = 16;
        [Tooltip("Seconds of a cell burst.")] public float cellRingLife = 0.4f;
        [Tooltip("Glow size on a cell a power changed.")] public float cellGlow = 230;
        [Tooltip("Seconds a power's mote takes to fly to a hero or the boss.")] public float moteTime = 0.35f;
        [Tooltip("Seconds of a glow on a hero's figure (heal, guard, charge).")] public float figureGlowTime = 0.5f;
        [Tooltip("Moth: its size on the board, play pixels.")] public Vector2 mothSize = new Vector2(190, 145);
        [Tooltip("Moth: seconds of its flight to the blast (the rules fire the blast 0.33 s after the gems start to fall), and of the flutter when there is none.")] public Vector2 mothTime = new Vector2(0.3f, 0.6f);
        [Tooltip("Moth: wing beats a second, and how far its path bows, play pixels.")] public Vector2 mothFlap = new Vector2(9, 90);
        [Tooltip("Hook, Graft and Scythe draw a painted strip between cells: its thickness for the water and the vine, and for Scythe's blade.")] public Vector2 stripWidth = new Vector2(96, 150);
        [Tooltip("Seconds of a painted strip.")] public float stripTime = 0.42f;
        [Tooltip("Stonefall: seconds after the rules' fall until the dust and the crack show, so they land with the gem.")] public float stoneLand = 0.22f;
        [Tooltip("Stonefall: width of the crack for a fall of one row, and what each more row adds.")] public Vector2 stoneCrack = new Vector2(210, 45);
        [Tooltip("Joint hit: the burst in the group's middle. Only the second number is used: its width.")] public Vector2 jointRing = new Vector2(60, 420);
        public Color healColour = new Color(0.55f, 1f, 0.6f, 1f);
        public Color guardColour = new Color(0.75f, 0.6f, 0.35f, 1f);
        [Tooltip("Guard rim behind the guarded hero's figure: the shield colour of the hero strips (#BFE6FF), its peak brightness, and the size of the rim copy (1 = the figure's own size, so a little over 1 shows as a soft edge).")] public Color guardRimColour = new Color(0.749f, 0.902f, 1f, 1f);
        [Range(0, 1)] public float guardRimAlpha = 0.7f;
        public float guardRimScale = 1.07f;
        [Tooltip("Guard glint on the guarded hero's chest: canvas pixels from the body middle, size, seconds, and brightness (never above the figure cover cap).")] public Vector2 guardGlintAt = new Vector2(46, 30);
        public float guardGlintSize = 110;
        public float guardGlintTime = 0.22f;
        [Range(0, 1)] public float guardGlintAlpha = 0.2f;
        public Color chargeColour = new Color(1f, 0.85f, 0.35f, 1f);
    }
}
