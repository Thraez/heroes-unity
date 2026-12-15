using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Nuke.cs (Vessa Coalheart, Kiln Burst). The Part 9 groups are the H1 payoff. The part 9 fix round pulled every additive brightness down to about 1, since higher
    /// clips orange to lemon yellow, and kept the fire inside the boss panel (canvas y 1650 to 2270 round a boss centre at 1935).
    /// Beat windows, shake and hit-stop strengths stay in code.</summary>
    public sealed class NukeTuning : TuningAsset
    {
        [Header("Colours")]
        public Color heat = new Color(1f, 0.353f, 0.102f);
        public Color whiteHot = new Color(1f, 0.93f, 0.8f);
        public Color oxblood = new Color(0.353f, 0.102f, 0.078f);
        public Color chipColour = new Color(0.25f, 0.1f, 0.06f);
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

        [Header("Heat motes")]
        public int moteCount = 24;
        public float moteInward = 320;
        public float moteOrbit = 260;
        public float moteLifeMin = 0.4f;
        public float moteLifeMax = 0.5f;
        public float moteSizeMin = 10;
        public float moteSizeMax = 20;

        [Header("Release")]
        [Tooltip("Canvas pixels from the casting hero's chest (HeroesFx.Card).")] public Vector2 muzzleOffset = new Vector2(0, 0);
        public float muzzleGlowSize = 420;
        public float muzzleGlowLife = 0.22f;
        public float muzzleGlowIntensity = 4f;
        public float muzzleRingFrom = 30;
        public float muzzleRingTo = 200;
        public float muzzleRingLife = 0.25f;
        [Tooltip("Brightness of the ring round her card (additive; above about 1.2 the orange clips to yellow).")] public float muzzleRingWidth = 1f;
        [Tooltip("Ring round her card at the release: Vessa orange.")] public Color muzzleRingColour = new Color(1f, 0.541f, 0.165f);
        public int sprayCount = 16;
        public float sprayAngle = 90;
        public float sprayArc = 70;
        public float sprayGravity = 600;
        [Tooltip("Seconds the bolt flies.")] public float boltLife = 0.27f;
        [Tooltip("Width of the hot core at the bolt head, canvas pixels; kept narrow so the orange underlay shows round it.")] public float boltWidth = 44;
        [Tooltip("Arc height of the bolt path, canvas pixels.")] public float boltTrail = 60;
        [Tooltip("Brightness of the hot core (alpha blend, so it keeps its #FFD08A tint over the orange under it).")] public float boltIntensity = 1f;
        [Tooltip("Unused since the part 9 round 3 fix (the core is a tapered ribbon now).")] public int boltHead = 14;
        [Tooltip("Length of the hot core behind the head, canvas pixels.")] public float boltCoreLength = 240;
        [Tooltip("Core width at its tail, as a share of its width at the head.")] [Range(0, 1)] public float boltCoreTail = 0.2f;
        [Tooltip("Soft edge each side of the core, canvas pixels.")] public float boltCoreSoft = 10;
        [Tooltip("Fireball glow riding the bolt head, canvas pixels.")] public float boltHeadGlowSize = 160;
        [Tooltip("Colour of the fireball at the bolt head (#FF8A2A).")] public Color boltHeadGlowColour = new Color(1f, 0.541f, 0.165f);
        [Tooltip("Brightness of the head fireball (additive).")] public float boltHeadGlowIntensity = 1f;

        [Header("Impact glows")]
        [Tooltip("Hot glow at the hit, canvas pixels; drawn in the fire core colour.")] public float whiteGlowSize = 420;
        [Tooltip("Alpha of the hot glow; capped so the stacked additive layers do not blow the centre to white.")] [Range(0, 1)] public float whiteGlowAlpha = 0.7f;
        public float whiteGlowLife = 0.35f;
        public float whiteGlowIntensity = 1.2f;
        public float heatGlowSize = 800;
        public float heatGlowLife = 0.5f;
        public float heatGlowIntensity = 2.2f;
        [Tooltip("Alpha of the wide heat glow at the hit.")] [Range(0, 1)] public float heatGlowAlpha = 0.5f;
        public float punch = 1.4f;

        [Header("Impact rings")]
        [Tooltip("Canvas pixels the ground ring sits below the boss. At -170 it was centred on the caption (captionOffset -150) and circled it; -30 keeps the flat ring (half height 60 at groundTo 200) above the caption, inside the fireball.")] public Vector2 groundOffset = new Vector2(0, -30);
        public float groundFrom = 60;
        [Tooltip("End radius of the ground ring. 200 keeps it inside the fireball; at 380 with groundFlat it was a flat 760 px ellipse round the caption.")] public float groundTo = 200;
        public float groundLife = 0.45f;
        [Tooltip("Brightness of the ground ring (additive).")] public float groundWidth = 1.2f;
        public float groundFlat = 0.3f;
        public float whiteRingFrom = 50;
        [Tooltip("End radius of the hot ring; 200 keeps it inside the fireball.")] public float whiteRingTo = 200;
        public float whiteRingLife = 0.35f;
        [Tooltip("Brightness of the hot ring (additive), drawn in the fire core colour.")] public float whiteRingWidth = 1.2f;
        public float heatRingFrom = 40;
        public float heatRingTo = 260;
        public float heatRingLife = 0.35f;
        [Tooltip("Brightness of the orange ring (additive), drawn in the shockwave colour.")] public float heatRingWidth = 1.2f;

        [Header("Impact particles")]
        public int sparkCount = 36;
        public float sparkSpeedMax = 1700;
        public int emberCount = 40;
        public float emberRadius = 160;
        public float emberSpeedMax = 320;
        [Tooltip("Kit triangle chips; 0 since the jagged burning shards replace them.")] public int chipCount = 0;

        [Header("Smoke")]
        public int smokeCount = 12;
        public float smokeRadius = 140;
        public float smokeGravity = -260;
        public Vector2 smokeOffset = new Vector2(0, 40);
        public int smokeEmberCount = 20;
        public float flashAlpha = 0.35f;

        [Header("Part 9: bolt heat underlay and ember trail")]
        [Tooltip("Unused since the part 9 round 3 fix (the underlay is the tapered sleeve now).")] public float boltUnderSize = 360;
        [Tooltip("Unused since the part 9 round 3 fix (the sleeve uses sleeveIntensity).")] public float boltUnderIntensity = 0.9f;
        [Tooltip("Colour of the heat bolt under the hot core and of the sleeve.")] public Color boltUnderColour = new Color(1f, 0.416f, 0f);
        [Tooltip("Unused since the part 9 round 3 fix.")] public int boltUnderTrail = 12;
        [Tooltip("Most length of the heat sleeve stretched behind the bolt head, canvas pixels.")] public float sleeveLength = 460;
        [Tooltip("Width of the heat sleeve at the head, canvas pixels; the head end is rounded.")] public float sleeveWidth = 190;
        [Tooltip("Sleeve width at its tail, as a share of its width at the head.")] [Range(0, 1)] public float sleeveTail = 0.4f;
        [Tooltip("Soft edge each side of the sleeve, canvas pixels.")] public float sleeveSoft = 28;
        public float sleeveIntensity = 1f;
        [Range(0, 1)] public float sleeveAlpha = 0.9f;
        [Tooltip("Embers dropped from the bolt every frame it flies.")] public int trailEmbersPerFrame = 3;
        public float trailEmberSizeMin = 14;
        public float trailEmberSizeMax = 22;
        [Tooltip("Seconds a trail ember lives.")] public float trailEmberLifeMin = 0.45f;
        public float trailEmberLifeMax = 0.8f;
        [Tooltip("Canvas pixels a trail ember starts off the bolt's line.")] public float trailEmberJitter = 34;
        [Tooltip("Random speed a trail ember drifts off with, canvas pixels per second.")] public float trailEmberDrift = 140;
        [Tooltip("Gravity on trail embers, canvas pixels per second squared.")] public float trailEmberFall = 520;
        public float trailEmberIntensity = 1.1f;
        [Tooltip("Colour an ember starts at.")] public Color emberHot = new Color(1f, 0.702f, 0.278f);
        [Tooltip("Colour an ember cools to before it goes out.")] public Color emberCold = new Color(0.878f, 0.275f, 0.102f);
        [Tooltip("Colour embers cool to before they go out.")] public Color coolColour = new Color(0.55f, 0.08f, 0.03f);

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
        [Tooltip("Tint of the hot core, the hot glow and the hot ring.")] public Color fireCoreColour = new Color(1f, 0.816f, 0.541f);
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

        [Header("Part 9: burning shards")]
        public int shardCount = 18;
        [Tooltip("Shard long side, canvas pixels; the short side is this over shardAspect.")] public float shardSizeMin = 18;
        public float shardSizeMax = 34;
        [Tooltip("Long side over short side of a jagged shard.")] public float shardAspect = 1.8f;
        [Tooltip("Glowing edge round a shard, canvas pixels each side.")] public float shardRim = 3;
        [Tooltip("Edge colour once cooled (#FF5A1A).")] public Color shardRimColour = new Color(1f, 0.353f, 0.102f);
        [Tooltip("Edge colour at the spawn (#FF6A1E).")] public Color shardRimHot = new Color(1f, 0.416f, 0.118f);
        [Tooltip("Body colour at the spawn (#FFE0A0).")] public Color shardHotColour = new Color(1f, 0.878f, 0.627f);
        [Tooltip("Brightness of the edge glow (additive).")] public float shardRimIntensity = 1f;
        [Tooltip("Seconds at the end of a shard's life the body and edge fade out over.")] public float shardRimFade = 0.2f;
        [Tooltip("Seconds at the end of a shard's life it shows as dark coal with a glowing edge.")] public float shardCoolTime = 0.5f;
        [Tooltip("Seconds from the spawn a shard stays hot (#FFE0A0 body) before it starts to cool.")] public float shardHotHold = 0.45f;
        [Tooltip("Launch speed, canvas pixels per second.")] public float shardSpeedMin = 250;
        public float shardSpeedMax = 450;
        [Tooltip("Launch directions, degrees (0 right, 90 up); 0 to 360 throws them all round.")] public float shardAngleMin = 0;
        public float shardAngleMax = 360;
        [Tooltip("Canvas pixels per second squared.")] public float shardGravity = 900;
        [Tooltip("Most spin, degrees per second.")] public float shardSpin = 720;
        public float shardLifeMin = 1.15f;
        public float shardLifeMax = 1.4f;
        [Tooltip("Canvas pixels from the boss centre a shard can start.")] public float shardSpawn = 60;
        [Tooltip("Body brightness (alpha blend), so a cooled shard reads dark.")] public float shardIntensity = 1f;
        [Tooltip("Colour a shard cools to (#3A1408).")] public Color coalColour = new Color(0.227f, 0.078f, 0.031f);
        [Tooltip("Glow round a hot shard, as a multiple of its long side.")] public float shardHaloSize = 2.4f;
        public float shardHaloIntensity = 1f;

        [Header("Part 9: falling embers")]
        public int fallCount = 28;
        [Tooltip("Canvas pixels round the boss centre they start in.")] public float fallRadius = 200;
        [Tooltip("Upward kick, canvas pixels per second.")] public float fallUpMin = 100;
        public float fallUpMax = 450;
        [Tooltip("Sideways kick each way, canvas pixels per second.")] public float fallSide = 300;
        [Tooltip("Canvas pixels per second squared.")] public float fallGravity = 500;
        public float fallLifeMin = 1.0f;
        public float fallLifeMax = 1.5f;
        public float fallSizeMin = 10;
        public float fallSizeMax = 22;
        public float fallIntensity = 1.2f;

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
    }
}
