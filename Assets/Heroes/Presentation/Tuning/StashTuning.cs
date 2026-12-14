using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Stash.cs (Quill, Stash). The Signature groups are the part 10 payoff (StashSig.cs).
    /// Timeline windows of the wind-up stay in code.</summary>
    public sealed class StashTuning : TuningAsset
    {
        [Header("Colours")]
        public Color ink = new Color(0.14f, 0.06f, 0.2f);
        public Color gleam = new Color(0.9f, 0.82f, 1f);
        public Color dusk = new Color(0.7f, 0.48f, 1f);
        [Tooltip("The vignette is the dusk colour times this.")] public float vignetteDim = 0.25f;
        [Tooltip("Second colour of the ink flecks.")] public Color fleckInk = new Color(0.3f, 0.15f, 0.4f);

        [Header("Glint on her hand")]
        [Tooltip("Local pixels on the 1000 x 1500 char image, centre origin.")] public Vector2 hand = new Vector2(120, 160);
        public float glintIntensity = 4f;
        [Tooltip("Degrees per second.")] public float glintSpin = 200f;
        [Tooltip("Canvas pixels at full size.")] public float glintSize = 200;

        [Header("Ink curls and motes on the hand")]
        public float curlAlpha = 0.8f;
        public int curlCount = 8;
        public float curlInward = 220;
        public float curlOrbit = 240;
        public float curlLifeMin = 0.4f;
        public float curlLifeMax = 0.5f;
        public float curlSizeMin = 50;
        public float curlSizeMax = 90;
        public float curlSizeGrow = 0.6f;
        public int moteCount = 12;
        public float moteInward = 200;
        public float moteOrbit = 240;
        public float moteLifeMin = 0.4f;
        public float moteLifeMax = 0.5f;
        public float moteSizeMin = 6;
        public float moteSizeMax = 12;

        [Header("The quill flick")]
        [Tooltip("Canvas pixels above the card top where the quill leaves.")] public Vector2 fromOffset = new Vector2(0, 20);
        [Tooltip("Canvas pixels from the boss centre where it lands.")] public Vector2 hitOffset = new Vector2(30, -20);
        [Tooltip("Seconds the quill takes to reach the boss (real time, ends at the hit).")] public float quillLife = 0.27f;

        [Header("Hit on the boss: ink flecks")]
        public int fleckCount = 12;
        public float fleckLifeMin = 0.3f;
        public float fleckLifeMax = 0.5f;
        public float fleckSpeedMin = 300;
        public float fleckSpeedMax = 700;
        public float fleckSizeMin = 10;
        public float fleckSizeMax = 20;
        public float fleckGravity = 1200;
        public float fleckIntensity = 1f;

        [Header("The catch")]
        [Tooltip("Canvas pixels from the card top; the STASHED word sits at this plus wordOffset.")] public Vector2 cardOffset = new Vector2(0, -60);
        public float cardGlow = 0.5f;
        [Tooltip("Canvas pixels above cardOffset for the STASHED word.")] public Vector2 wordOffset = new Vector2(0, 120);
        public float wordSize = 40;
        public float wordLife = 0.5f;
        public float wordRise = 50;
        public float wordPop = 1.4f;

        [Header("Signature: colours")]
        [Tooltip("Main Dusk violet of the quill, the ink circle, the rims and the glows (#9C6BFF).")] public Color violet = new Color(0.612f, 0.42f, 1f);
        [Tooltip("Pale lilac of the quill spine and the stars (#E0C8FF).")] public Color lilac = new Color(0.878f, 0.784f, 1f);
        [Tooltip("Deep plum of the swirl inside the pocket (#5B2E8C).")] public Color plum = new Color(0.357f, 0.18f, 0.549f);
        [Tooltip("Ink body colour of the blots, the pocket and the dark underlays.")] public Color inkBody = new Color(0.1f, 0.04f, 0.16f);

        [Header("Signature: the quill")]
        [Tooltip("Canvas pixels of the quill sprite: width, length nib to tip.")] public Vector2 quillSize = new Vector2(76, 290);
        [Tooltip("Canvas pixels the flight path bows out sideways at its middle.")] public float quillBow = 140;
        [Tooltip("Soft violet glow behind the feather, canvas pixels.")] public float quillGlowSize = 220;
        [Range(0, 1)] public float quillGlowAlpha = 0.45f;
        [Tooltip("Canvas pixels of ink trail behind the flying quill.")] public float quillTrailLength = 420;
        [Tooltip("Canvas pixels wide at the quill end of the trail.")] public float trailWidth = 26;
        [Range(0, 1)] public float trailAlpha = 0.9f;
        [Tooltip("Extra canvas pixels of dark ink under the violet trail, for contrast on bright art.")] public float trailUnderExtra = 12;
        [Range(0, 1)] public float trailUnderAlpha = 0.7f;
        [Tooltip("Degrees the quill leans off straight down while it draws the circle.")] public float quillLean = 35;

        [Header("Signature: ink splat on the boss")]
        [Tooltip("Canvas pixels across the blot. 280 keeps its body between the cast note (y 1794) and the boss tags (y 2236).")] public float splatSize = 280;
        [Tooltip("Seconds of the blot.")] public float splatLife = 0.6f;
        [Range(0, 1)] public float splatAlpha = 0.85f;
        [Range(0, 1)] public float splatRimAlpha = 0.95f;
        public int splatStars = 7;
        [Tooltip("Canvas pixels the stars fly: min, max.")] public Vector2 splatStarDist = new Vector2(130, 230);
        [Tooltip("Canvas pixels of the stars: min, max.")] public Vector2 splatStarSize = new Vector2(34, 60);
        public float splatStarLife = 0.5f;

        [Header("Signature: the ink circle round the gem")]
        [Tooltip("Seconds after the hit the quill takes to dive from the boss to the gem.")] public float diveTime = 0.14f;
        [Tooltip("Seconds the quill takes to draw the circle.")] public float drawTime = 0.2f;
        [Tooltip("Seconds the closed circle flares before the quill flicks away.")] public float flareTime = 0.06f;
        [Tooltip("Seconds of the quill's flick away.")] public float quillOffTime = 0.12f;
        [Tooltip("Canvas pixels from the cell centre; the gems are 176 wide on a 200 pitch, so 104 sits in the gutter.")] public float circleRadius = 104;
        [Tooltip("Degrees where the stroke starts (0 = right, 90 = up).")] public float circleStart = 120;
        [Tooltip("Degrees the stroke runs clockwise; over 360 the ends overlap like a hand drawn loop.")] public float circleSweep = 385;
        [Tooltip("Canvas pixels of the violet stroke at its widest.")] public float circleWidth = 20;
        [Tooltip("Extra canvas pixels of dark ink under the stroke.")] public float circleUnderExtra = 10;
        [Range(0, 1)] public float circleUnderAlpha = 0.8f;

        [Header("Signature: lift and flight")]
        [Tooltip("Seconds after the hit the gem lifts out of the circle.")] public float liftAt = 0.42f;
        [Tooltip("Seconds of the lift.")] public float liftTime = 0.1f;
        [Tooltip("Canvas pixels the gem lifts.")] public float liftRise = 80;
        [Tooltip("Seconds of the flight to the pocket.")] public float flyTime = 0.36f;
        [Tooltip("Canvas pixels the flight rises above its start before dropping to the card.")] public float flyArc = 200;
        [Tooltip("Canvas pixels of the gem on the board (the board gem size).")] public float gemBoardSize = 176;
        [Tooltip("Canvas pixels of the gem held in the pocket.")] public float gemHeldSize = 116;
        [Tooltip("Extra size when the circle closes (0.1 = 10%).")] public float gemPop = 0.1f;
        [Tooltip("Violet glow under the gem, as a multiple of the gem size.")] public float gemGlowScale = 1.35f;
        [Range(0, 1)] public float gemGlowAlpha = 0.5f;
        [Tooltip("Canvas pixels wide of the violet thread behind the flying gem.")] public float flyTrailWidth = 18;
        [Range(0, 1)] public float flyTrailAlpha = 0.8f;
        [Tooltip("Stars shed per second of flight.")] public float flyStarRate = 40;
        [Tooltip("Canvas pixels of the shed stars: min, max.")] public Vector2 flyStarSize = new Vector2(22, 40);
        public float flyStarLife = 0.35f;

        [Header("Signature: the pocket on the card")]
        [Tooltip("Canvas pixels from the card centre: on the portrait, clear of the name, hp and charge lines above and the ability name below.")] public Vector2 pocketOffset = new Vector2(0, -45);
        [Tooltip("Canvas pixels of the ink pocket. The card is 192 wide; 170 tall keeps it between y 195 and 365.")] public Vector2 pocketSize = new Vector2(196, 170);
        [Range(0, 1)] public float pocketAlpha = 0.94f;
        [Range(0, 1)] public float pocketInnerAlpha = 0.7f;
        [Range(0, 1)] public float pocketRimAlpha = 0.95f;
        public float pocketGlowSize = 230;
        [Range(0, 1)] public float pocketGlowAlpha = 0.35f;
        [Tooltip("Seconds the pocket takes to open.")] public float pocketOpen = 0.22f;
        [Tooltip("Squash when the gem lands (0.12 = 12%).")] public float pocketSquash = 0.12f;
        public int pocketStars = 6;
        [Tooltip("Canvas pixels of the twinkling stars in the ink: min, max.")] public Vector2 pocketStarSize = new Vector2(16, 30);
        [Range(0, 1)] public float pocketStarAlpha = 0.9f;
        [Tooltip("Twinkle speed, radians per second.")] public float starTwinkle = 3.2f;
        [Tooltip("Canvas pixels the held gem bobs up and down.")] public float bob = 6;
        [Tooltip("Bobs per second.")] public float bobHz = 1.1f;
        [Tooltip("Degrees the held gem rocks.")] public float tilt = 6;
        [Tooltip("Canvas pixels of the two stars circling the held gem: x and y radius.")] public Vector2 orbitRadius = new Vector2(72, 26);
        public float orbitStarSize = 22;
        [Tooltip("Seconds per turn of the circling stars.")] public float orbitPeriod = 1.6f;
        [Range(0, 1)] public float orbitAlpha = 0.9f;
        [Tooltip("Canvas pixels the pocket moves while the hero has a shield, so the Shield label above it stays clear.")] public Vector2 shieldDrop = new Vector2(0, -22);
        [Tooltip("Pocket scale while the hero has a shield.")] public float shieldScale = 0.85f;
        public int catchStars = 6;
        public Vector2 catchStarDist = new Vector2(90, 160);
        public Vector2 catchStarSize = new Vector2(26, 44);
        public float catchStarLife = 0.45f;
        [Tooltip("Seconds a Lab preview holds the gem before it drops back (the rules hold no real stash there).")] public float previewHold = 1.6f;

        [Header("Signature: the drop back")]
        [Tooltip("Seconds from the pocket to the cell.")] public float dropTime = 0.3f;
        [Tooltip("Canvas pixels the dropped gem rises at the middle of its fall.")] public float dropRise = 120;
        public float splashSize = 230;
        public float splashLife = 0.45f;
        [Range(0, 1)] public float splashAlpha = 0.8f;
        public int splashStars = 6;
        public Vector2 splashStarDist = new Vector2(110, 190);
        public int splashFlecks = 8;

        [Header("Signature: painted plate (only when the hero has an -fx plate)")]
        [Tooltip("Canvas pixels tall, flashed behind the pocket at the catch.")] public float plateHeight = 300;
        [Range(0, 1)] public float plateAlpha = 0.5f;
        public float plateLife = 0.6f;
        [Range(0, 1), Tooltip("Share of the radius kept at full alpha before the feather.")] public float plateFeather = 0.5f;
        [Tooltip("Texels on the long side of the feathered copy.")] public int plateMaskRes = 512;
    }
}
