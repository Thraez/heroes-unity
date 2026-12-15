using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Hex.cs and HexSig.cs (Vey Duskling, Shade Mark). Part 10 replaced the part 8
    /// scribble, thrown slash and held rune ring with the doodle, the fling, the stamp and the lasting brand.
    /// Beat windows on the cutscene timeline, shake and hit-stop strengths stay in code.</summary>
    public sealed class HexTuning : TuningAsset
    {
        [Header("Colours")]
        public Color violet = new Color(0.62f, 0.36f, 1f);
        [Tooltip("The hand lines and the hot stamp.")] public Color lilac = new Color(0.88f, 0.78f, 1f);
        [Tooltip("Where the flown copies fade to.")] public Color plum = new Color(0.36f, 0.16f, 0.62f);
        [Tooltip("Smoke puff at the stamp.")] public Color soot = new Color(0.12f, 0.06f, 0.16f);
        [Tooltip("Dark backing under the doodle and the brand, and the ink blot at the stamp.")] public Color ink = new Color(0.1f, 0.05f, 0.16f);

        [Header("Positions")]
        [Tooltip("Where the doodle is drawn, in the band figure's local pixels.")] public Vector2 stub = new Vector2(-60, 200);
        [Tooltip("Throw start, canvas pixels from the card top, used only when the band has no figure.")] public Vector2 fromOffset = new Vector2(0, 20);
        [Tooltip("Where the brand sits on the boss, as a share of the boss size from its body centre (x right, y up). On the chest: about canvas (590, 400) on the Colossus, well above the HUD lines under the boss and 250 px left of the small number column.")]
        public Vector2 brandSpot = new Vector2(0.085f, 0.1f);

        [Header("Doodle on the band")]
        [Tooltip("Canvas pixels across the mark at the lamp in his hand and as it leaves.")] public float sigilSize = 160;
        [Tooltip("Canvas pixels across.")] public float doodleSize = 300;
        [Tooltip("Degrees.")] public float doodleTilt = 20;
        [Tooltip("Canvas pixels of hand boil every other frame.")] public float doodleJitter = 3;
        [Tooltip("Timeline seconds the hand line starts and ends its sweep.")] public float drawFrom = 0.18f;
        public float drawTo = 0.46f;
        [Tooltip("Timeline seconds the violet body fills in behind the line.")] public float fillFrom = 0.26f;
        public float fillTo = 0.52f;
        [Range(0, 1)] public float doodleLineAlpha = 0.95f;
        [Range(0, 1)] public float doodleBodyAlpha = 0.92f;
        [Tooltip("Backing size as a multiple of the doodle size.")] public float doodleBackScale = 1.5f;
        [Range(0, 1)] public float doodleBackAlpha = 0.55f;
        [Tooltip("Vignette colour multiplier during the wind-up.")] public float vignetteMul = 0.35f;

        [Header("Chalk dust")]
        public float dustStepX = 120;
        public float dustStartX = -120;
        public float dustStartY = 40;
        public float dustStepY = 30;
        public int dustCount = 8;
        public float dustLifeMin = 0.3f;
        public float dustLifeMax = 0.5f;
        public float dustSpeedMin = 30;
        public float dustSpeedMax = 120;
        public float dustSizeMin = 10;
        public float dustSizeMax = 18;
        public float dustRadius = 30;
        public float dustGravity = 300;
        public float dustIntensity = 1f;

        [Header("Fling")]
        public float throwGlowSize = 260;
        public float throwGlowLife = 0.16f;
        public float throwGlowIntensity = 1f;
        [Range(0, 1)] public float throwGlowAlpha = 0.6f;
        [Tooltip("Sideways bow of the flight path, canvas pixels.")] public float arc = 140;
        [Tooltip("Spin in degrees per second.")] public float spin = 720f;
        [Tooltip("Colour of the light trail behind the flying crescent (additive, so keep it at brightness 1).")] public Color trailColour = new Color(0.69f, 0.486f, 1f);
        [Tooltip("Canvas pixels across a trail stroke when it is laid down.")] public float trailWidth = 40;
        [Tooltip("Canvas pixels across a trail stroke at the end of its life.")] public float trailTail = 8;
        [Range(0, 1)] public float trailAlpha = 0.6f;
        [Tooltip("Seconds a trail stroke lasts, real time.")] public float trailLife = 0.25f;
        [Tooltip("Chance per frame of a couple of dusk motes.")] [Range(0, 1)] public float trailDustChance = 0.3f;
        public float trailDustSizeMin = 10;
        public float trailDustSizeMax = 18;

        [Header("Stamp")]
        public float punch = 0.7f;
        public float postPulse = 0.6f;
        [Tooltip("Canvas pixels across the dark ink blot under the brand.")] public float inkSize = 320;
        [Range(0, 1)] public float inkAlpha = 0.65f;
        public float inkLife = 0.6f;
        public float stampGlowSize = 320;
        [Range(0, 1)] public float stampGlowAlpha = 0.6f;
        public float stampGlowLife = 0.25f;
        public float stampGlowIntensity = 1f;
        [Tooltip("Small crescents knocked off the brand.")] public int shardCount = 7;
        public float shardSizeMin = 56;
        public float shardSizeMax = 84;
        [Tooltip("Canvas pixels they fly out.")] public float shardDistMin = 150;
        public float shardDistMax = 230;
        [Tooltip("Degrees per second, either way.")] public float shardSpin = 540;
        public float shardLife = 0.5f;
        [Tooltip("Canvas pixels they drop by the end of their life.")] public float shardFall = 100;
        [Tooltip("Canvas pixels across the rune circle that snaps open at the stamp.")] public float runeSize = 250;
        [Tooltip("Canvas pixels across the rune circle at most, overshoot included (radius 140).")] public float runeMaxSize = 280;
        [Range(0, 1)] public float runeAlpha = 0.85f;
        public float runeLife = 0.6f;
        [Tooltip("Degrees per second the rune circles turn.")] public float runeTurn = 50f;
        public float puffAlpha = 0.6f;
        public int puffCount = 5;
        public float puffRadius = 60;
        public float puffSizeMin = 60;
        public float puffSizeMax = 110;
        public int fleckCount = 14;
        public float fleckLifeMin = 0.3f;
        public float fleckLifeMax = 0.5f;
        public float fleckSpeedMin = 300;
        public float fleckSpeedMax = 600;
        public float fleckSizeMin = 18;
        public float fleckSizeMax = 30;
        public float fleckGravity = 600;
        public float fleckSpin = 400;
        public float fleckIntensity = 1f;
        public float flashAlpha = 0.18f;

        [Header("Brand on the boss")]
        [Tooltip("Canvas pixels across the crescent once it has settled.")] public float brandSize = 150;
        [Tooltip("Degrees.")] public float brandTilt = 20;
        [Tooltip("Size at the moment of the stamp, as a multiple of brandSize.")] public float stampFrom = 1.35f;
        [Tooltip("Seconds to snap down to size.")] public float stampTime = 0.12f;
        [Tooltip("Seconds to cool from lilac to violet.")] public float coolTime = 0.35f;
        [Tooltip("Violet glow left on the brand while it cools.")] [Range(0, 1)] public float stampGlowHold = 0.35f;
        [Tooltip("Dark backing size as a multiple of the brand size.")] public float backScale = 1.55f;
        [Range(0, 1)] public float backAlpha = 0.6f;
        [Tooltip("Steady alpha of the lilac hand lines.")] [Range(0, 1)] public float edgeSteady = 0.6f;
        [Range(0, 1)] public float edgeBreath = 0.15f;
        [Tooltip("Radians per second of the slow breathing.")] public float breathSpeed = 2.6f;
        [Tooltip("Share of size the brand breathes by.")] public float breathScale = 0.03f;
        [Tooltip("Moves shown while the rules count has not landed (previews).")] public int fallbackMoves = 5;
        [Tooltip("Seconds the fallback count may stand in.")] public float grace = 1f;
        [Tooltip("Seconds the brand takes to crumble when the hex runs out.")] public float endTime = 0.45f;
        public int endDust = 14;

        [Header("Brand: moves left")]
        public int maxPips = 6;
        [Tooltip("Canvas pixels across a pip.")] public float pipSize = 18;
        [Tooltip("Canvas pixels from the brand centre to the pip arc; the lowest pip sits this far straight down.")] public float pipRadius = 112;
        [Tooltip("Degrees between pips along the arc.")] public float pipStep = 15;

        [Header("Brand: pulse on a hit")]
        [Tooltip("Hits this soon after the stamp (seconds) do not pulse: the cutscene's own hit lands with the stamp.")] public float pulseIgnore = 0.3f;
        public float pulseLife = 0.35f;
        [Tooltip("Share of size added at the top of a pulse.")] public float pulseScale = 0.25f;
        public float pulseGlowSize = 260;
        [Range(0, 1)] public float pulseGlowAlpha = 0.55f;
        [Tooltip("Canvas pixels across the rune flash.")] public float pulseRuneSize = 240;
        [Range(0, 1)] public float pulseRuneAlpha = 0.85f;
        public int pulseDust = 8;

        [Header("Brand: the rest of the hex readout")]
        [Tooltip("Seconds after the stamp the boss stage's cracked glass lines start to fade (the brand is the readout).")] public float glassFadeFrom = 0f;
        [Tooltip("Seconds they take to fade out.")] public float glassFadeTime = 0.2f;
        [Tooltip("Colour of the x1.5 chips while the boss is hexed.")] public Color chipColour = new Color(0.878f, 0.784f, 1f);
        [Tooltip("Font size the big hit's chip is raised to (its letters then stand about 56 px).")] public float chipBigSize = 76;
        [Tooltip("Chips at this font size or more count as the big hit's chip.")] public float chipBigFrom = 50;
        [Tooltip("TMP outline width of the chips (about 3 px on the big chip).")] [Range(0, 1)] public float chipOutline = 0.25f;
        public Color chipOutlineColour = new Color(0.227f, 0.102f, 0.376f);
    }
}
