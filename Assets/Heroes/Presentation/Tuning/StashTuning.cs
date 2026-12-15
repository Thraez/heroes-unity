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
        public float cardGlow = 0.5f;
        [Tooltip("Canvas pixels from the pocket centre for the STASHED word.")] public Vector2 wordOffset = new Vector2(0, 112);
        public float wordSize = 40;
        public float wordLife = 0.5f;
        public float wordRise = 50;
        public float wordPop = 1.4f;

        [Header("Signature: colours")]
        [Tooltip("Main Dusk violet of the quill and the ink circle (#9C6BFF).")] public Color violet = new Color(0.612f, 0.42f, 1f);
        [Tooltip("Pale lilac of the quill spine and the stars (#E0C8FF).")] public Color lilac = new Color(0.878f, 0.784f, 1f);
        [Tooltip("Ink body colour of the dark underlays under the trail and the circle.")] public Color inkBody = new Color(0.1f, 0.04f, 0.16f);
        [Tooltip("Violet of the pocket rim, the held glow, the dashed ring on the empty cell and the drop splash (#B07CFF).")] public Color pocketViolet = new Color(0.69f, 0.486f, 1f);
        [Tooltip("Ink of the pocket body (#1A0F2E).")] public Color pocketInk = new Color(0.102f, 0.059f, 0.18f);

        [Header("Signature: the quill")]
        [Tooltip("Canvas pixels of the quill sprite: width, length nib to tip.")] public Vector2 quillSize = new Vector2(76, 290);
        [Tooltip("Play px (origin bottom left) over the board where the thrown quill's nib waits at the hit, before it dives to the gem. Over the board so the quill never goes up to the boss.")] public Vector2 quillHover = new Vector2(540, 1040);
        [Tooltip("Canvas pixels the flight path bows out sideways at its middle.")] public float quillBow = 140;
        [Tooltip("Soft violet glow behind the feather, canvas pixels.")] public float quillGlowSize = 220;
        [Range(0, 1)] public float quillGlowAlpha = 0.45f;
        [Tooltip("Canvas pixels of ink trail behind the flying quill.")] public float quillTrailLength = 420;
        [Tooltip("Canvas pixels wide at the quill end of the trail.")] public float trailWidth = 26;
        [Range(0, 1)] public float trailAlpha = 0.9f;
        [Tooltip("Extra canvas pixels of dark ink under the violet trail, for contrast on bright art.")] public float trailUnderExtra = 12;
        [Range(0, 1)] public float trailUnderAlpha = 0.7f;
        [Tooltip("Degrees the quill leans off straight down while it draws the circle.")] public float quillLean = 35;
        [Tooltip("Seconds the quill takes from the closed circle to just above the pocket.")] public float quillToPocket = 0.2f;
        [Tooltip("Seconds the quill dips its nib into the pocket while it fades out.")] public float quillDip = 0.3f;
        [Tooltip("Canvas pixels from the pocket centre where the nib is when the dip starts (above the rim).")] public Vector2 quillDipFrom = new Vector2(34, 92);
        [Tooltip("Canvas pixels from the pocket centre where the nib ends the dip (in the ink).")] public Vector2 quillDipTo = new Vector2(24, 22);

        [Header("Signature: stars on the boss at the hit")]
        public int splatStars = 7;
        [Tooltip("Canvas pixels the stars fly: min, max.")] public Vector2 splatStarDist = new Vector2(130, 230);
        [Tooltip("Canvas pixels of the stars: min, max.")] public Vector2 splatStarSize = new Vector2(34, 60);
        public float splatStarLife = 0.5f;

        [Header("Signature: the ink circle round the gem")]
        [Tooltip("Seconds after the hit the quill takes to dive from over the board to the gem.")] public float diveTime = 0.14f;
        [Tooltip("Seconds the quill takes to draw the circle.")] public float drawTime = 0.2f;
        [Tooltip("Seconds the closed circle flares; the gem leaves when it ends.")] public float flareTime = 0.06f;
        [Tooltip("Seconds the solid circle fades as the dashed ring takes its place.")] public float circleFade = 0.15f;
        [Tooltip("Canvas pixels from the cell centre; the gems are 176 wide on a 200 pitch, so 104 sits in the gutter.")] public float circleRadius = 104;
        [Tooltip("Degrees where the stroke starts (0 = right, 90 = up).")] public float circleStart = 120;
        [Tooltip("Degrees the stroke runs clockwise; over 360 the ends overlap like a hand drawn loop.")] public float circleSweep = 385;
        [Tooltip("Canvas pixels of the violet stroke at its widest.")] public float circleWidth = 26;
        [Tooltip("Ink of the stroke: darker than the quill, so it reads as ink and not as a light.")] public Color circleInk = new Color(0.44f, 0.22f, 0.78f);
        [Tooltip("How torn the edges of the stroke are; 0 is a smooth ring.")] [Range(0, 1)] public float circleRough = 0.7f;
        [Tooltip("How much the stroke breaks up toward its end, as a brush running dry.")] [Range(0, 1)] public float circleDry = 0.95f;
        [Tooltip("Painted ink blots along the stroke: count, size in canvas pixels, alpha.")] public int circleBlots = 4;
        public float circleBlotSize = 70;
        [Range(0, 1)] public float circleBlotAlpha = 0.85f;
        [Tooltip("Extra canvas pixels of dark ink under the stroke.")] public float circleUnderExtra = 10;
        [Range(0, 1)] public float circleUnderAlpha = 0.8f;

        [Header("Signature: the empty cell")]
        [Tooltip("Board tile colour laid over the cell, so the gem the rules put there shows dimmed.")] public Color cellCover = new Color(0.105f, 0.11f, 0.16f);
        [Range(0, 1), Tooltip("How much of the cell's gem shows once the stashed gem has left (0.3 = dimmed to 30%). Before it leaves the cover is solid, so only the stashed gem shows.")] public float cellShow = 0.3f;
        [Tooltip("Canvas pixels of the cover sprite (its square fills 90%, so 200 covers a 176 gem with room).")] public float cellCoverSize = 200;
        [Range(0, 1)] public float dashAlpha = 0.4f;
        public int dashCount = 12;
        [Range(0.1f, 0.9f), Tooltip("Share of each dash slot drawn.")] public float dashFill = 0.55f;
        [Tooltip("Canvas pixels wide.")] public float dashWidth = 6;
        public float markFadeIn = 0.15f;
        [Tooltip("Seconds the dim and the dashed ring stay after the gem reaches the pocket.")] public float markHold = 0.5f;
        public float markFadeOut = 0.4f;

        [Header("Signature: flight to the pocket")]
        [Tooltip("Seconds of the arc from the cell to the pocket, starting when the circle closes.")] public float flyTime = 0.45f;
        [Tooltip("Canvas pixels the flight rises above its higher end before dropping to the pocket.")] public float flyArc = 200;
        [Tooltip("Canvas pixels of the gem on the board (the board gem size).")] public float gemBoardSize = 176;
        [Tooltip("Scale of the gem held in the pocket against its board size.")] public float gemHeldScale = 0.6f;
        [Tooltip("Extra size when the circle closes (0.1 = 10%).")] public float gemPop = 0.1f;
        [Tooltip("Violet glow under the gem in flight, as a multiple of the gem size.")] public float gemGlowScale = 1.35f;
        [Range(0, 1)] public float gemGlowAlpha = 0.5f;
        [Tooltip("Canvas pixels wide of the violet thread behind the flying gem.")] public float flyTrailWidth = 18;
        [Range(0, 1)] public float flyTrailAlpha = 0.8f;
        [Tooltip("Stars shed per second of flight.")] public float flyStarRate = 40;
        [Tooltip("Canvas pixels of the shed stars: min, max.")] public Vector2 flyStarSize = new Vector2(22, 40);
        public float flyStarLife = 0.35f;

        [Header("Signature: the pocket beside the card")]
        [Tooltip("Canvas pixels from the hero's chest (HeroesFx.Card); the pocket x is kept inside 140..940.")] public Vector2 pocketOffset = new Vector2(0, 230);
        [Tooltip("Canvas pixels across the ink pocket.")] public float pocketSize = 150;
        [Range(0, 1)] public float pocketAlpha = 0.9f;
        [Tooltip("Canvas pixels wide of the violet rim.")] public float rimWidth = 5;
        [Range(0, 1)] public float rimAlpha = 1f;
        [Tooltip("Seconds the pocket takes to open, from the moment the circle closes.")] public float pocketOpen = 0.22f;
        [Tooltip("Squash when the gem lands (0.12 = 12%).")] public float pocketSquash = 0.12f;
        [Tooltip("Sparkles in the ink, 4 to 6.")] public int pocketStars = 5;
        [Tooltip("Canvas pixels of the sparkles: min, max.")] public Vector2 pocketStarSize = new Vector2(14, 24);
        [Range(0, 1)] public float pocketStarAlpha = 0.9f;
        [Tooltip("Twinkle speed, radians per second.")] public float starTwinkle = 3.2f;
        [Tooltip("Canvas pixels the held gem bobs up and down.")] public float bob = 6;
        [Tooltip("Bobs per second.")] public float bobHz = 1.2f;
        [Tooltip("Degrees the held gem rocks.")] public float tilt = 6;
        [Tooltip("Canvas pixels across the violet glow behind the held gem (90 px radius).")] public float heldGlowSize = 180;
        [Range(0, 1)] public float heldGlowAlpha = 0.5f;
        [Tooltip("Canvas pixels of the two stars circling the held gem: x and y radius.")] public Vector2 orbitRadius = new Vector2(66, 22);
        public float orbitStarSize = 20;
        [Tooltip("Seconds per turn of the circling stars.")] public float orbitPeriod = 1.6f;
        [Range(0, 1)] public float orbitAlpha = 0.9f;
        public int catchStars = 6;
        public Vector2 catchStarDist = new Vector2(90, 160);
        public Vector2 catchStarSize = new Vector2(26, 44);
        public float catchStarLife = 0.45f;
        [Tooltip("Seconds a Lab preview holds the gem before it drops back (the rules hold no real stash there).")] public float previewHold = 1.6f;

        [Header("Signature: the drop back")]
        [Tooltip("Seconds from the pocket to the tapped cell.")] public float dropTime = 0.35f;
        [Tooltip("Canvas pixels the dropped gem rises at the middle of its fall.")] public float dropRise = 120;
        [Tooltip("Seconds the pocket takes to close once the drop starts.")] public float pocketClose = 0.25f;
        public int splashRings = 3;
        [Tooltip("Canvas pixels of each splash ring's radius: start, end.")] public Vector2 splashRadius = new Vector2(40, 120);
        [Tooltip("Seconds between the splash rings.")] public float splashGap = 0.07f;
        [Tooltip("Seconds each splash ring lives.")] public float splashLife = 0.32f;
        [Tooltip("Canvas pixels wide of a splash ring: start, end.")] public Vector2 splashWidth = new Vector2(10, 3);
        [Range(0, 1)] public float splashAlpha = 0.9f;
        public int splashStars = 4;
        public Vector2 splashStarDist = new Vector2(110, 170);

        [Header("Signature: painted plate (only when the hero has an -fx plate)")]
        [Tooltip("Canvas pixels tall, flashed behind the pocket at the catch. 190 keeps it above the card name.")] public float plateHeight = 190;
        [Range(0, 1)] public float plateAlpha = 0.5f;
        public float plateLife = 0.6f;
        [Range(0, 1), Tooltip("Share of the radius kept at full alpha before the feather.")] public float plateFeather = 0.5f;
        [Tooltip("Texels on the long side of the feathered copy.")] public int plateMaskRes = 512;
    }
}
