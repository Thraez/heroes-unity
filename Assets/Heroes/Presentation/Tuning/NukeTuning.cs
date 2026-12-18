using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Nuke.cs (Vessa Coalheart, Kiln Burst). The Part 9 groups are the H1 payoff; build plan A of docs/vfx-ideas-1.md replaced its bolt start, rings, shards and ember sprites. The part 9 fix round pulled every additive brightness down to about 1, since higher
    /// clips orange to lemon yellow, and kept the fire inside the boss panel (canvas y 1650 to 2270 round a boss centre at 1935).
    /// Beat windows, shake and hit-stop strengths stay in code.</summary>
    public sealed class NukeTuning : TuningAsset
    {
        [Header("Colours")]
        public Color heat = new Color(1f, 0.353f, 0.102f);
        [Tooltip("The flat shock ring (flip-ring) under her cast sheet: width, light.")] public Vector2 slamRing = new Vector2(620, 1.1f);
        public Color whiteHot = new Color(1f, 0.93f, 0.8f);
        public Color oxblood = new Color(0.353f, 0.102f, 0.078f);
        public Color smokeColour = new Color(0.16f, 0.1f, 0.09f, 0.75f);

        [Header("Kiln core")]
        [Tooltip("Lantern on her shoulder in the character image's local pixels (1000 x 1500 rect, centre origin).")] public Vector2 lantern = new Vector2(-250, 400);
        public float coreIntensity = 3.5f;
        [Tooltip("Core size at the start, canvas pixels.")] public float coreSizeMin = 60;
        [Tooltip("Extra core size gained at full grow, canvas pixels.")] public float coreSizeGain = 420;
        [Tooltip("Share of the size that throbs.")] public float throbDepth = 0.12f;
        [Tooltip("Throb speed in radians per second.")] public float throbSpeed = 38f;
        public float coreAlphaRamp = 1.5f;
        [Tooltip("Vignette colour multiplier during the wind-up.")] public float vignetteMul = 0.6f;

        [Header("In the band (VessaBand)")]
        [Tooltip("Dark smoke puffs along the bottom of the band as it comes in.")] public int bandSmoke = 4;
        public Color bandSmokeColour = new Color(0.2f, 0.13f, 0.12f, 0.6f);
        public Vector2 bandSmokeSize = new Vector2(300, 430);
        [Tooltip("Coals pulled into the kiln while it breathes in.")] public int pullCoals = 24;
        [Tooltip("Canvas pixels round the kiln they come from.")] public float pullRadius = 320;
        [Tooltip("Degrees a second they swirl.")] public float pullOrbit = 200;
        public Vector2 pullCoalSize = new Vector2(26, 52);

        [Header("Swing (the fire strip behind the tongs)")]
        [Tooltip("Story times of the swing. It ends just before the bolt leaves.")] public Vector2 swingTime = new Vector2(0.555f, 0.61f);
        [Tooltip("The swing ends at least this far above her hands, canvas pixels.")] public float swingRise = 180;
        [Tooltip("And at least this far above the ledge the row stands on, so the swing never ends on the names and hp bars under it.")] public float startAboveLedge = 70;
        [Tooltip("How far that point lies from her hands toward the boss, sideways (0 over her hands, 1 under the boss).")] [Range(0, 1)] public float startToBoss = 0.3f;
        [Tooltip("How far the swing bows out, as a share of its length.")] public float swingBow = 0.45f;
        [Tooltip("Size of the painted ember-arc against the length of the swing.")] public float swingArtSize = 1.15f;
        public float swingArtBright = 1.5f;
        [Tooltip("Story times the arc goes out between, as the bolt leaves her figure in the row.")] public Vector2 swingGone = new Vector2(0.61f, 0.66f);
        [Tooltip("Width of the drawn strip (only without the painting).")] public float swingWidth = 120;
        [Tooltip("Sparks a second off the tongs.")] public float swingSparks = 100;
        public int swingSparksAtStart = 6;

        [Header("Flight")]
        [Tooltip("How far the flight bows off the straight line to the boss, canvas pixels.")] public float boltBow = 60;
        [Tooltip("Coals a second dropped behind the bolt.")] public float trailCoals = 60;
        public Vector2 trailCoalSize = new Vector2(24, 46);
        [Tooltip("Canvas pixels a coal starts off the bolt's line.")] public float trailCoalJitter = 34;
        [Tooltip("Canvas pixels per second squared.")] public float trailCoalFall = 520;
        [Tooltip("Width of the hot core at the bolt head, canvas pixels; kept narrow so the orange underlay shows round it.")] public float boltWidth = 44;
        [Tooltip("Brightness of the hot core (alpha blend, so it keeps its #FFD08A tint over the orange under it).")] public float boltIntensity = 1f;
        [Tooltip("Length of the hot core behind the head, canvas pixels.")] public float boltCoreLength = 240;
        [Tooltip("Core width at its tail, as a share of its width at the head.")] [Range(0, 1)] public float boltCoreTail = 0.2f;
        [Tooltip("Soft edge each side of the core, canvas pixels.")] public float boltCoreSoft = 10;
        [Tooltip("Fireball glow riding the bolt head, canvas pixels.")] public float boltHeadGlowSize = 160;
        [Tooltip("Colour of the fireball at the bolt head (#FF8A2A).")] public Color boltHeadGlowColour = new Color(1f, 0.541f, 0.165f);
        [Tooltip("Brightness of the head fireball (additive).")] public float boltHeadGlowIntensity = 1f;

        [Header("Contact mark")]
        [Tooltip("Size of the hooked mark on the boss, canvas pixels (its long side).")] public float hookSize = 640;
        [Tooltip("Seconds it is on screen (effect clock, so the hit-stop holds it).")] public float hookLife = 0.5f;
        [Tooltip("Seconds of that at full strength: past the white of the burst, so it is seen.")] public float hookHold = 0.24f;
        [Tooltip("Canvas pixels from the boss centre: back along the flight, and to the side the bolt came from, clear of the number.")] public Vector2 hookOff = new Vector2(70, 130);
        public float hookBright = 2f;
        [Tooltip("Canvas pixels the boss is pushed along the flight.")] public float bossPush = 46;
        [Tooltip("Degrees it tips the same way.")] public float bossPushTurn = 3.5f;
        public float punch = 1.4f;

        [Header("Impact particles")]
        [Tooltip("Heavy coals thrown on along the flight; they drop hard.")] public int heavyCoals = 10;
        public Vector2 heavyCoalSize = new Vector2(60, 110);
        [Tooltip("Fine sparks that hang and rise; they keep moving through the hit-stop.")] public int fineSparks = 24;
        [Tooltip("Fast streaks at the hit.")] public int hitSparks = 20;
        public float sparkSpeedMax = 1700;
        [Tooltip("Slow embers round the boss.")] public int hitEmbers = 16;
        public float emberRadius = 160;
        public float emberSpeedMax = 320;

        [Header("Smoke")]
        [Tooltip("Puffs that roll up off the boss just after the hit.")] public int afterSmoke = 8;
        [Tooltip("Coals still dropping out of the burst then.")] public int afterCoals = 6;
        public float smokeRadius = 140;
        public float smokeGravity = -260;
        public Vector2 smokeOffset = new Vector2(0, 40);
        public float flashAlpha = 0.35f;

        [Header("Part 9: bolt heat underlay")]
        [Tooltip("Colour of the heat bolt under the hot core and of the sleeve.")] public Color boltUnderColour = new Color(1f, 0.416f, 0f);
        [Tooltip("Most length of the heat sleeve stretched behind the bolt head, canvas pixels.")] public float sleeveLength = 460;
        [Tooltip("Width of the heat sleeve at the head, canvas pixels; the head end is rounded.")] public float sleeveWidth = 190;
        [Tooltip("Sleeve width at its tail, as a share of its width at the head.")] [Range(0, 1)] public float sleeveTail = 0.4f;
        [Tooltip("Soft edge each side of the sleeve, canvas pixels.")] public float sleeveSoft = 28;
        public float sleeveIntensity = 1f;
        [Range(0, 1)] public float sleeveAlpha = 0.9f;

        [Header("Part 9: painted fx plate slammed over the boss")]
        [Tooltip("Height of the plate at rest, canvas pixels; the width follows the painting.")] public float plateHeight = 600;
        [Tooltip("Width over the painting's own width; above 1 widens the plate without raising it into the HP bar or down onto the board.")] public float plateStretch = 1.25f;
        [Tooltip("Canvas pixels from the boss centre to the plate centre.")] public Vector2 plateOffset = new Vector2(0, 30);
        [Tooltip("Scale the plate starts at on the hit (held there through the hit-stop).")] public float plateFrom = 1.2f;
        [Tooltip("Seconds the plate takes to slam down to size.")] public float plateIn = 0.08f;
        [Tooltip("Extra scale the plate swells by while it fades.")] public float plateGrow = 0.05f;
        [Tooltip("Seconds the plate stays fully on before fading.")] public float plateHold = 0.16f;
        [Tooltip("Seconds the plate is on screen in all.")] public float plateLife = 0.5f;
        [Tooltip("Brightness of the painting (alpha blend); above 1 blows its centre to white over the boss and the number.")] public float plateIntensity = 1f;
        [Tooltip("Peak alpha of the plate.")] [Range(0, 1)] public float plateAlpha = 0.9f;
        [Tooltip("Radius (1 at the plate edge, as an ellipse) where the feather starts; alpha falls to 0 at the edge, so no straight edge shows.")] [Range(0, 1)] public float plateFeather = 0.6f;
        [Tooltip("Longest side of the feathered plate texture, texels.")] public int plateMaskRes = 768;
        [Tooltip("Angle of the blast in the painting, degrees from the right edge going anticlockwise; the plate turns so it lines up with the bolt.")] public float plateArtAngle = 56.3f;

        [Header("Part 9: fireball and flame tongues")]
        [Tooltip("Hot core disc, canvas pixels; alpha blended and drawn over the rest of the burst, so it shows its tint, not white.")] public float fireCoreSize = 200;
        [Tooltip("Peak alpha of the hot core disc.")] [Range(0, 1)] public float fireCoreAlpha = 0.9f;
        [Tooltip("Tint of the hot core, the contact mark and the launch flare.")] public Color fireCoreColour = new Color(1f, 0.816f, 0.541f);
        public float fireCoreLife = 0.28f;
        public float fireCoreIntensity = 1f;
        [Tooltip("Orange fire body disc behind the core, canvas pixels.")] public float fireBodySize = 380;
        public float fireBodyLife = 0.42f;
        public float fireBodyIntensity = 1.2f;
        [Tooltip("Flame tongues in all.")] public int tongueCount = 7;
        [Tooltip("How many of them fan out along the bolt's line; the rest are short and point back.")] public int tongueCone = 6;
        [Tooltip("Half the fan's spread, degrees.")] public float tongueConeSpread = 55;
        public float tongueLenMin = 380;
        public float tongueLenMax = 720;
        [Tooltip("Length of the short back tongues, canvas pixels.")] public float tongueBackLenMin = 200;
        public float tongueBackLenMax = 380;
        public float tongueWidthMin = 110;
        public float tongueWidthMax = 170;
        [Tooltip("Seconds a tongue takes to shoot out.")] public float tongueIn = 0.07f;
        [Tooltip("Seconds a tongue is on screen.")] public float tongueLife = 0.42f;
        [Tooltip("Brightness of the tongues (additive); kept at 1 since overlapping roots add up.")] public float tongueIntensity = 1f;
        [Tooltip("Canvas pixels from the boss centre to a tongue's root, out under the edge of the gold core.")] public float tongueRoot = 60;
        [Tooltip("Width of a painted flame tongue as a share of its length (the ember-tongue cell is 1 wide to 2 tall).")] public float tongueFlameAspect = 0.42f;
        [Tooltip("Degrees a painted flame tongue sways each way while it burns.")] public float tongueSway = 6f;
        [Tooltip("Size of the painted fire explosion (ember-burst) against the fire body disc; the painting's flames reach about 0.9 of its box.")] public float fireBurstScale = 1.25f;
        [Tooltip("Canvas pixels above the boss centre fire may reach (the boss panel top, under the name and HP bar).")] public float fireRoomUp = 320;
        [Tooltip("Canvas pixels below the boss centre fire may reach (the board starts under it).")] public float fireRoomDown = 270;
        [Tooltip("Canvas pixels each side of the boss centre fire may reach.")] public float fireRoomSide = 520;

        [Header("Part 9: coal shockwave")]
        public Color shockColour = new Color(1f, 0.478f, 0.118f);
        [Tooltip("Colour the shockwave and flame tongues fade to.")] public Color shockEndColour = new Color(0.722f, 0.196f, 0.102f);
        [Tooltip("Start radius, canvas pixels.")] public float shockFrom = 90;
        [Tooltip("End radius, canvas pixels.")] public float shockTo = 460;
        [Tooltip("Height over width of the wave (1 round).")] public float shockAspect = 0.6f;
        public float shockLife = 0.5f;
        [Tooltip("Brightness of the wave (alpha blend, so it stays orange over the plate).")] public float shockIntensity = 1f;
        [Tooltip("Width of the ring band, canvas pixels, the same at every size and all round the ellipse.")] public float shockWidth = 36;
        [Tooltip("Soft edge inside each side of the band, canvas pixels.")] public float shockSoft = 12;
        [Tooltip("Alpha at the start radius; falls with the radius to 0 at the end radius.")] [Range(0, 1)] public float shockAlpha = 0.85f;

        [Header("Part 9: boss lit orange")]
        public Color litColour = new Color(1f, 0.478f, 0.118f);
        [Tooltip("Seconds after the hit the orange comes on; late enough that the plate has mostly faded, since additive orange over the bright plate reads white.")] public float litDelay = 0.3f;
        [Tooltip("Seconds the orange holds at full strength.")] public float litHold = 0.5f;
        [Tooltip("Strength of the orange on the boss right after the hit.")] [Range(0, 1)] public float litAlpha = 0.55f;
        [Tooltip("Seconds the orange takes to fade off the boss after the hold.")] public float litLife = 0.6f;
        [Tooltip("Brightness of the orange (additive); above about 1.2 it clips to yellow.")] public float litIntensity = 1f;

        [Header("Part 9: backing under the damage number")]
        [Tooltip("Soft dark disc under the big number (#3A1206), so the pale number reads on the bright burst.")] public Color numberBacking = new Color(0.227f, 0.071f, 0.024f);
        [Range(0, 1)] public float numberBackingAlpha = 0.6f;
        [Tooltip("Size of the backing disc, canvas pixels.")] public Vector2 numberBackingSize = new Vector2(300, 150);
        [Tooltip("Canvas pixels from the big number's own spot (boss centre plus its offset) to the disc centre.")] public Vector2 numberBackingOffset = new Vector2(0, 25);
        [Tooltip("Seconds the backing is on screen (real time, like the number).")] public float numberBackingLife = 0.6f;
        [Tooltip("Seconds at the end of its life the backing fades over.")] public float numberBackingFade = 0.15f;

        [Header("Caption (the ability name under the burst)")]
        [Tooltip("Canvas pixels from the boss centre to the caption, below the number (which rises away from it) and the core.")] public Vector2 captionOffset = new Vector2(0, -150);
        [Tooltip("Caption text size, canvas px.")] public float captionSize = 46;
        public Color captionColour = new Color(1f, 0.86f, 0.56f);
        [Tooltip("Dark outline round the caption, so it reads on the fire.")] public Color captionOutline = new Color(0.16f, 0.04f, 0.02f, 1f);
        [Tooltip("Real seconds after the hit the caption pops, once the white flash has passed.")] public float captionDelay = 0.12f;
        [Tooltip("Real seconds the caption stays.")] public float captionLife = 1.1f;
        [Tooltip("Soft dark pill under the caption (alpha blended), canvas px.")] public Vector2 captionBackingSize = new Vector2(460, 96);
        [Range(0, 1)] public float captionBackingAlpha = 0.55f;

        [Header("Moving sheets (flip-fire-burst, flip-fire-stream, flip-dust-puff)")]
        [Tooltip("Fast effects: the sheets play this share of their time.")] [Range(0.3f, 1)] public float flipFast = 0.7f;
        [Tooltip("The fire that opens on the boss: width in canvas pixels, seconds, brightness. The cell is 256, so under 512 stays sharp.")] public Vector3 fireFlip = new Vector3(510, 0.62f, 1.15f);
        [Tooltip("The fire round the bolt's head: size of its square, length against that, brightness.")] public Vector3 boltFire = new Vector3(400, 1.1f, 1.05f);
        [Tooltip("Longest flame of the cone drawn as live fire, canvas pixels.")] public float tongueLiveMax = 435;
        public float tongueLiveLife = 0.5f;
        [Tooltip("Smoke after the hit: size against the old puffs, how many.")] public Vector2 smokeFlip = new Vector2(1.5f, 4);
    }
}
