using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Look numbers of Boss/CinderSwarm.cs. The painted path groups (figure, backdrop, cut-in band, break pose) come
    /// first; the rest are the part 9 attack beats: the wind-up knot on the figure, the moth streams with their burning
    /// ribbons, impacts and the cinders after, the sweep band, and Wildfire's -fx plate (the vortex on the boss and the
    /// wall of moths across the row). Distances are canvas pixels of the 1080 x 2400 design. The rules own when hits
    /// land; nothing here moves a hit.
    /// </summary>
    public sealed class CinderSwarmTuning : TuningAsset
    {
        [Header("Painted figure")]
        [Tooltip("Width of the figure and break images in body pixels.")] public float artW = 460;
        [Tooltip("Height of the figure and break images in body pixels.")] public float artH = 690;
        [Tooltip("Hive core in the figure image: u from the left, v from the bottom.")] public Vector2 figCoreUV = new Vector2(0.497f, 0.505f);
        [Tooltip("Last ember in the break image: u from the left, v from the bottom.")] public Vector2 brkCoreUV = new Vector2(0.490f, 0.590f);

        [Header("Backdrop (-bg)")]
        [Tooltip("Multiply tint of the backdrop painting. Lower is darker.")] public Color bgTint = new Color(0.5f, 0.4f, 0.38f, 1f);
        [Tooltip("Size of the backdrop in play pixels. 1140 tall and 103 down (was 1000 and 33): the backdrop reaches the ledge top at 1262 now that the hero row sits 140 px lower; the crop row moved 133 rows down with it, so the painting keeps its place behind the boss.")] public Vector2 bgSize = new Vector2(1080, 1140);
        [Tooltip("Backdrop centre in play pixels from the boss panel centre.")] public Vector2 bgOffset = new Vector2(0, -103);
        [Tooltip("Row in the 1536 row backdrop image where the crop ends, counted from the top.")] public float bgCropRow = 1465f;
        [Tooltip("Rows in the backdrop image (the image height the crop was read against).")] public float bgImageRows = 1536f;

        [Header("Cut-in band (-cutin)")]
        [Tooltip("Big moth's head in the cut-in image, v from the bottom.")] public float cutinHeadV = 1f - 465f / 1024f;
        [Tooltip("Seconds the band stays.")] public float cutinLife = 0.6f;
        [Tooltip("Canvas pixels the band centre sits above the boss centre. At 32 the band's bottom edge clears the mega warning label by about 12 px.")] public float cutinAbove = 32;
        [Tooltip("Band height when fully open, canvas pixels. At 420 its top edge is above the mega charge ring, so the ring's lit top segment no longer pokes out, and its bottom edge stays above the mega warning label.")] public float cutinHeight = 420;
        [Tooltip("Seconds the band takes to snap open.")] public float cutinOpen = 0.08f;
        [Tooltip("Seconds the band takes to close.")] public float cutinClose = 0.12f;
        [Tooltip("Share of the image width the band shows (0 to 1).")] public float cutinCropW = 0.92f;
        [Tooltip("Pan start, u from the left.")] public float cutinPanStart = 0.02f;
        [Tooltip("How far the pan moves over the life of the band, in u.")] public float cutinPanDist = 0.06f;

        [Header("Break pose")]
        [Tooltip("Seconds the break pose stays after a mega break.")] public float breakHold = 1.6f;
        [Tooltip("Seconds between code ember bursts over the break pose.")] public float brokenEmberGap = 0.12f;
        [Tooltip("Strength of the code core glow while the break pose shows (1 is full).")] public float brokenGlow = 0.45f;

        /// <summary>One stream of coal moths: a lead moth, followers on the same path, and the burning ribbon behind them.</summary>
        [Serializable]
        public sealed class StreamLook
        {
            [Tooltip("Lead moth wingspan, canvas pixels.")] public float leadSize = 112;
            [Tooltip("Moths following the lead on the same path.")] [Range(0, 24)] public int followers = 3;
            [Tooltip("Smallest follower wingspan, canvas pixels.")] public float followerSize = 70;
            [Tooltip("Largest follower wingspan, canvas pixels.")] public float followerSizeMax = 90;
            [Tooltip("Seconds each follower trails the one before it.")] public float followerLag = 0.03f;
            [Tooltip("Canvas pixels the followers weave to each side of the path.")] public float followerSpread = 34;
            [Tooltip("Longest time in seconds the whole pack of followers trails behind the lead. With many followers the lag between them shrinks to fit, so the stream flies as one swarm instead of a line that is still leaving when the lead lands.")] public float followerTrail = 0.1f;
            [Tooltip("Ribbon length behind the lead, as a fraction of the whole path.")] [Range(0, 1)] public float trailLength = 0.55f;
            [Tooltip("Ribbon width at the lead, canvas pixels; it tapers to a third at the tail.")] public float trailWidth = 40;
            [Tooltip("Width of the white core down the middle of the ribbon at the lead, canvas pixels.")] public float trailCore = 10;
            [Tooltip("Ribbon colour at the tail.")] public Color trailTail = new Color(1f, 0.478f, 0.102f, 1f);
            [Tooltip("Ribbon colour at the lead.")] public Color trailHead = new Color(1f, 0.816f, 0.376f, 1f);
            [Tooltip("Seconds the ribbon takes to burn down after the lead lands.")] public float trailLinger = 0.26f;
            [Tooltip("Ribbon brightness.")] [Range(0, 1)] public float trailAlpha = 0.85f;
            [Tooltip("Pieces the ribbon is drawn with; more is smoother.")] [Range(2, 32)] public int segments = 16;
        }

        [Header("Wind-up on the figure (while the attack is locked)")]
        [Tooltip("Canvas pixels from the hive core to the glowing knot when there is no target to gather over (fallback).")] public float knotDistance = 150;
        [Tooltip("Canvas pixels above the target's head point where the moths gather into the knot before a strike. At 250 the knot (about 170 px across) clears the Strike bubble over the head.")] public float knotAbove = 250;
        [Tooltip("How far the knot moves from the hive core toward the target's column (0 stays on the core's x, 1 right over the target).")] [Range(0, 1)] public float knotReach = 0.9f;
        [Tooltip("How unevenly the moths leave the cloud for the knot: 0 all at once, 1 the last ones arrive only when the gather is complete.")] [Range(0, 1)] public float knotStagger = 0.6f;
        [Tooltip("Size of the knot glow, canvas pixels.")] public float knotGlowSize = 320;
        [Tooltip("Knot glow brightness at full lean.")] [Range(0, 1)] public float knotGlowAlpha = 0.55f;
        [Tooltip("Radius of the clump of moths in the knot, canvas pixels (about 170 px across at 70 with the length below).")] public float knotRadius = 70;
        [Tooltip("Canvas pixels the clump stretches along the line to the target card.")] public float knotLength = 60;
        [Tooltip("How much the gathered moths grow at full lean (0.4 is 40 percent bigger).")] public float knotMothGrow = 0.4f;
        [Tooltip("Glow brightness under each gathered moth at full lean, as the travelling moths' glow.")] [Range(0, 1)] public float knotMothGlow = 0.7f;
        [Tooltip("Opacity of the ember colour layer on each gathered moth at full lean (see mothLight).")] [Range(0, 1)] public float knotMothLight = 0.2f;
        [Tooltip("Size of the glow under the flat sheet the moths form before a sweep.")] public Vector2 sheetGlowSize = new Vector2(760, 190);
        [Tooltip("Canvas pixels the sheet sits below the hive core.")] public float sheetBelow = 150;
        [Tooltip("Sheet glow brightness at full spread.")] [Range(0, 1)] public float sheetGlowAlpha = 0.7f;
        [Tooltip("Pulses per second of the wind-up glow (radians per second of the sine).")] public float windupPulse = 18f;
        [Tooltip("How much the painted cloud thins while its moths gather into the knot or sheet (0 none, 1 gone).")] [Range(0, 1)] public float figureDimOnWindup = 0.3f;
        [Tooltip("Seconds between the small bursts of motes pulled into the knot.")] public float windupMoteEvery = 0.09f;
        [Tooltip("Motes per burst.")] public int windupMotes = 4;

        [Header("Travelling moths (streams and bands)")]
        [Tooltip("Colour of the additive glow behind every travelling moth.")] public Color mothGlow = new Color(1f, 0.69f, 0.251f, 1f);
        [Tooltip("Glow size as a multiple of the moth's wingspan.")] public float mothGlowScale = 1.8f;
        [Tooltip("Glow brightness.")] [Range(0, 1)] public float mothGlowAlpha = 0.85f;
        [Tooltip("Strength of the glow material; above 1 it blooms, too high and it turns white.")] public float mothGlowBright = 1.5f;
        [Tooltip("Opacity of the flat mothGlow colour laid over each travelling moth, so the dark painted wings read ember gold (#FFB040) instead of black. Alpha blended, so stacked moths never add up to white.")] [Range(0, 1)] public float mothLight = 0.55f;
        [Tooltip("Strength of that colour layer (1 is the flat colour).")] public float mothLightBright = 1.5f;
        [Tooltip("Brightness boost of the painted moth itself, so its ember edges read over the board (1 is as painted).")] public float mothBright = 1.4f;
        [Tooltip("Narrowest a flapping moth gets, as a share of its wingspan.")] [Range(0, 1)] public float flapMin = 0.8f;
        [Tooltip("Brightness boost of the ribbons (1 is flat colour).")] public float trailBright = 1.4f;

        [Header("Impact glows (capped so cards stay readable)")]
        [Tooltip("Ember orange for the impact glows and rings on the cards.")] public Color emberOrange = new Color(1f, 0.541f, 0.165f, 1f);
        [Tooltip("Highest brightness of an impact glow, ring or band front on a card.")] [Range(0, 1)] public float impactAlphaCap = 0.5f;
        [Tooltip("Strength of those glows' material. The shader multiplies colour by it and by alpha, so at 1 the cap is the real brightness.")] public float impactBright = 1f;

        [Header("Strike: three moth streams")]
        [Tooltip("Canvas pixels between the three streams at the middle of their paths.")] public float strikeSpacing = 120;
        public StreamLook strikeStream = new StreamLook { leadSize = 112, followers = 15, followerSize = 64, followerSizeMax = 92, followerLag = 0.03f, followerSpread = 46, followerTrail = 0.1f, trailLength = 0.5f, trailWidth = 28, trailCore = 0, trailLinger = 0.22f, trailAlpha = 0.5f, segments = 16 };
        [Tooltip("Canvas pixels the outer streams bow out to each side.")] public float strikeBend = 120;
        [Tooltip("Size of the hot flash on the knot as the moths are thrown.")] public float strikeReleaseGlow = 360;
        [Tooltip("Brightness of that flash.")] [Range(0, 1)] public float strikeReleaseAlpha = 0.7f;
        [Tooltip("Strength of that flash's material; kept low so it stays ember gold, not white.")] public float strikeReleaseBright = 1.5f;
        [Tooltip("Canvas pixels every strike stream bows out to the side, away from the screen middle, so the moths fly a curve from the knot down to the chest.")] public float strikeCurve = 130;
        [Tooltip("Length of the painted cinder-trail behind each lead moth, canvas pixels.")] public float trailArtLength = 200;
        [Tooltip("Brightness of the painted cinder-trail (additive, white tint).")] [Range(0, 1)] public float trailArtAlpha = 0.8f;

        [Header("Strike: impact and aftermath")]
        [Tooltip("Size of the hot flash on the card.")] public float strikeFlare = 440;
        [Tooltip("Brightness of that flash and of the contact star (never above impactAlphaCap).")] [Range(0, 1)] public float strikeFlareAlpha = 0.5f;
        [Tooltip("Canvas pixels below CardTop (y 540) where the flash and star sit. Cards span y 90 to 560, so the top third (403 to 560) centres at 482.")] public float strikeFlareDrop = 58;
        [Tooltip("Size of the four-point star at contact.")] public float strikeStar = 360;
        [Tooltip("Accent shards off the card (vfx-spec: 12).")] public int strikeShards = 12;
        [Tooltip("Small moth shapes that scatter off the card after the hit.")] public int strikeMothBits = 8;
        [Tooltip("Size of the burn glow left on the struck card.")] public Vector2 scorchSize = new Vector2(300, 190);
        [Tooltip("Seconds the burn glow stays.")] public float scorchLife = 0.7f;
        [Tooltip("Cinders per second rising off a struck card.")] public float emberRate = 40;
        [Tooltip("Seconds the cinders keep rising.")] public float emberTime = 0.5f;
        [Tooltip("Smoke puffs after a strike.")] public int smokeCount = 4;
        [Tooltip("Seconds the struck hero's hp bar waits after the impact (HeroesFx.HoldHero), so the burst reads before the number drops.")] public float strikeHold = 0.12f;
        [Tooltip("Size of the painted ember-burst on the struck chest at its largest, canvas pixels.")] public float burstSize = 380;
        [Tooltip("Brightness of the ember-burst (additive, white tint).")] [Range(0, 1)] public float burstAlpha = 0.8f;
        [Tooltip("Seconds the ember-burst lasts.")] public float burstLife = 0.3f;
        [Tooltip("Ember scorch rim behind the struck figure (HeroesFx.FigureGlow, behind, additive): peak alpha.")] [Range(0, 1)] public float figureScorchAlpha = 0.6f;
        [Tooltip("Seconds that scorch glow takes to fade.")] public float figureScorchLife = 0.6f;

        [Header("Sweep: the swarm pours off the left edge")]
        public StreamLook pourStream = new StreamLook { leadSize = 88, followers = 1, followerSize = 60, followerSizeMax = 70, followerLag = 0.03f, followerSpread = 24, trailLength = 0.5f, trailWidth = 30, trailCore = 8, trailLinger = 0.2f, trailAlpha = 0.7f, segments = 12 };
        [Tooltip("Streams that pour from the swarm to the left edge before the band.")] public int pourCount = 8;

        [Header("Sweep: the band across the row")]
        [Tooltip("Canvas y of the band's middle (card tops are at 540).")] public float bandY = 1420;
        [Tooltip("Canvas pixels the band spreads above and below its middle.")] public float bandSpread = 150;
        [Tooltip("The sweep's front: the painted flame crescent (ember-arc), width and height in canvas px, and its strength over the figures.")] public Vector2 sweepArc = new Vector2(700, 470);
        [Range(0, 1)] public float sweepArcAlpha = 0.75f;
        [Tooltip("Moths in the band.")] public int bandCount = 34;
        [Tooltip("Smallest band moth, canvas pixels.")] public float bandMothMin = 64;
        [Tooltip("Largest band moth, canvas pixels.")] public float bandMothMax = 100;
        [Tooltip("Width of the ember glow the band drags behind its front, canvas pixels.")] public float bandUnderglowWidth = 620;
        [Tooltip("Height of that glow, canvas pixels.")] public float bandUnderglowHeight = 180;
        [Tooltip("Brightness of that glow. It lies on the chests, so keep it low (0.25) or the struck heroes wash to flat gold.")] [Range(0, 1)] public float bandUnderglowAlpha = 0.25f;
        [Tooltip("Width of the hot front, canvas pixels.")] public float bandFrontWidth = 300;
        [Tooltip("Height of the hot front as a multiple of bandSpread. 1.6 (was 2.6) keeps it from the ledge to the chests, off the faces.")] public float bandFrontTall = 1.6f;
        [Tooltip("Brightness of the glow behind each band moth (the travelling streams use mothGlowAlpha). About five overlap on a hero, so at mothGlowAlpha 0.85 and strength 1.5 they summed to flat gold; 0.2 leaves a warm haze.")] [Range(0, 1)] public float bandMothGlowAlpha = 0.2f;
        [Tooltip("Moth shapes that scatter off each card as the band passes.")] public int sweepMothBits = 5;
        [Tooltip("Seconds the burn glow stays on each swept card.")] public float sweepScorchLife = 0.55f;
        [Tooltip("Cinders per second rising off each swept card.")] public float sweepEmberRate = 26;
        [Tooltip("Seconds those cinders keep rising.")] public float sweepEmberTime = 0.35f;

        [Header("Wildfire: two beat wind-up")]
        [Tooltip("Seconds of each of the two wind-up beats: the vortex gathers, then it tightens into the sun. The hit lands 0.15 s after the second.")] public float wildBeat = 0.3f;
        [Tooltip("Peak alpha of the ember rim on every hero Wildfire will hit, during the wind-up.")] [Range(0, 1)] public float wildMarkAlpha = 0.8f;
        [Tooltip("Scale of that rim copy behind each figure (1.07 shows an edge).")] public float wildMarkScale = 1.03f;
        [Tooltip("Size of the flat ring that pops on the ledge under each marked hero on each beat (width, height), canvas pixels.")] public Vector2 wildMarkRing = new Vector2(240, 70);

        [Header("Wildfire: the -fx plate as a vortex on the boss (wind-up)")]
        [Tooltip("Plate height at scale 1, canvas pixels.")] public float vortexHeight = 820;
        [Tooltip("Plate scale when the wind-up starts.")] public float vortexScaleFrom = 2.2f;
        [Tooltip("Plate scale at the release, when the swarm is crushed into the sun. Keep it at 1.7 or more: the painting's right and bottom borders are hard cuts and must stay outside the panel clip at every angle.")] public float vortexScaleTo = 1.7f;
        [Tooltip("Degrees the plate turns over the wind-up (negative is clockwise).")] public float vortexSpin = -160;
        [Tooltip("Plate opacity at full.")] [Range(0, 1)] public float vortexAlpha = 0.95f;
        [Tooltip("Brightness of the additive copy that makes the plate glow.")] [Range(0, 1)] public float vortexGlowAlpha = 0.35f;
        [Tooltip("Seconds the vortex takes to burst outward and vanish at the release.")] public float vortexBurst = 0.12f;
        [Tooltip("The dark eye of the -fx painting, as a point of the image (u from the left, v from the bottom); the plate turns about it.")] public Vector2 vortexEyeUV = new Vector2(0.25f, 0.52f);
        [Tooltip("Colour of the white-hot sun the swarm crushes into (#FFB040).")] public Color sunColour = new Color(1f, 0.69f, 0.251f, 1f);
        [Tooltip("Size of the sun glow on the painted path, canvas pixels.")] public float sunSize = 480;
        [Tooltip("Sun glow brightness.")] [Range(0, 1)] public float sunAlpha = 0.65f;
        [Tooltip("Strength of the sun glow material; capped so the sun stays gold, not a white disc.")] public float sunBright = 1.5f;
        [Tooltip("White core of the sun as a share of its size.")] [Range(0, 1)] public float sunCoreShare = 0.3f;
        [Tooltip("White core brightness.")] [Range(0, 1)] public float sunCoreAlpha = 0.6f;
        [Tooltip("How much the code core glows (halo, heat, spark) fade as the painted swarm heats into the sun, so they do not stack the sun to white (1 gone at full heat).")] [Range(0, 1)] public float coreHushOnHeat = 0.8f;
        [Tooltip("Brightness of the telegraph pulse on the core while a mega charges.")] [Range(0, 1)] public float megaMarkAlpha = 0.25f;
        [Tooltip("The boss panel the vortex is clipped to, canvas pixels. 860 tall with panelAbove 135 puts its bottom about 300 px under the boss centre, so with the 180 px fade the vortex is gone by the hero head line instead of lying over the faces.")] public Vector2 panelSize = new Vector2(1080, 860);
        [Tooltip("Canvas pixels the panel centre sits above the boss centre.")] public float panelAbove = 135;

        [Header("Wildfire: the moths dive")]
        public StreamLook wildStream = new StreamLook { leadSize = 112, followers = 1, followerSize = 70, followerSizeMax = 90, followerLag = 0.025f, followerSpread = 30, trailLength = 0.6f, trailWidth = 36, trailCore = 8, trailLinger = 0.24f, trailAlpha = 0.8f, segments = 10 };
        [Tooltip("Diving streams, spread over the five cards.")] public int wildDives = 13;

        [Header("Wildfire: the -fx plate as a wall of moths across the row (travel)")]
        [Tooltip("Wall height on screen, canvas pixels. The painting is turned a quarter clockwise, so this is its width; the wall is 1.5 times as long.")] public float wallHeight = 520;
        [Tooltip("Canvas y of the wall's middle, on the hero row. Its top and bottom are feathered 120 px, so its lower edge stays off the top gem row (board top 1082).")] public float wallY = 1340;
        [Tooltip("Canvas pixels the wall's leading edge runs ahead of the hit front.")] public float wallLead = 40;
        [Tooltip("Wall opacity.")] [Range(0, 1)] public float wallAlpha = 0.75f;
        [Tooltip("Brightness of the additive copy behind the wall.")] [Range(0, 1)] public float wallGlowAlpha = 0.2f;
        [Tooltip("Brightness of the front code flame column. About three columns overlap on a card, so 0.25 keeps their sum near a 0.35 tint and the names stay readable.")] [Range(0, 1)] public float wallColumnAlpha = 0.25f;
        [Tooltip("Strength of the code flame column material.")] public float wallColumnBright = 1f;
        [Tooltip("Brightness of the code flame columns when the painted wall runs in front of them (1 without the plate).")] [Range(0, 1)] public float codeWallUnderPlate = 0.55f;
        [Tooltip("Canvas pixels before the left screen edge over which the wall fades out, so its trailing border (a hard edge of the painting) never shows.")] public float wallTrailFade = 150;

        [Header("Wildfire: the painted wall rising from the ledge (ember-wall)")]
        [Tooltip("Height the painted fire wall rises to above the ledge top, canvas pixels. 260 puts its top at canvas 1512 with the 70 px feather, so the flames stop at the chests and the faces (1500 to 1604) stay clear.")] public float wallRise = 260;
        [Tooltip("Height of the wall drawn behind the hero figures, as a multiple of wallRise. Behind the figures it covers no face, so it can stand taller: 1.5 shows its flame tips between the heads and shoulders.")] public float wallBackTall = 1.5f;
        [Tooltip("Height of the low flames drawn in front of the figures, as a multiple of wallRise. They lick over the hips, capped at the figure cover strength (0.25), so the heroes keep their own colours.")] [Range(0, 1)] public float wallFrontTall = 0.5f;
        [Tooltip("Width of each wall piece; one per hero plus one between each pair, so neighbours overlap.")] public float wallSegWidth = 330;
        [Tooltip("Seconds a piece takes to rise.")] public float wallRiseTime = 0.14f;
        [Tooltip("Seconds a piece starts rising before the hit on its hero.")] public float wallRiseLead = 0.06f;
        [Tooltip("Seconds a piece lives.")] public float wallLife = 0.7f;
        [Tooltip("Wall brightness (additive, white tint).")] [Range(0, 1)] public float wallArtAlpha = 0.7f;
        [Tooltip("Strength of the wall material; 1 to 1.5 keeps the painting orange.")] public float wallArtBright = 1.0f;
        [Tooltip("Feather on each wall piece (sides, top and bottom), canvas pixels: the soft top and no hard line at the ledge.")] public Vector2 wallFeather = new Vector2(70, 70);

        [Header("Wildfire: the burning row (impact and aftermath)")]
        [Tooltip("Radius the fire ring on each card grows to, canvas pixels.")] public float burnRing = 260;
        [Tooltip("Brightness of the ember glow on each card as the wall hits it.")] [Range(0, 1)] public float burnGlowAlpha = 0.3f;
        [Tooltip("Moth shapes that scatter off each card.")] public int burnMothBits = 7;
        [Tooltip("Seconds each card burns after its hit.")] public float burnLife = 0.75f;
        [Tooltip("Flame tongues per card.")] public int flamesPerCard = 4;
        [Tooltip("Flame tongue size, canvas pixels (width, height).")] public Vector2 flameSize = new Vector2(74, 170);
        [Tooltip("Canvas pixels between flame tongues.")] public float flameGap = 42;
        [Tooltip("Canvas y the flames rise from (cards span about 90 to 560).")] public float flameBaseY = 1262;
        [Tooltip("Flame brightness; kept under 1 so the hp bars read through.")] [Range(0, 1)] public float flameAlpha = 0.45f;
        [Tooltip("Flame colour at the root.")] public Color flameRoot = new Color(1f, 0.36f, 0.08f, 1f);
        [Tooltip("Flame colour at the flicker peak.")] public Color flameTip = new Color(1f, 0.541f, 0.165f, 1f);
        [Tooltip("Strength of the flame material; kept low so the tongues stay orange, not white.")] public float flameBright = 1.2f;
        [Tooltip("Cinders per second rising off each burning card.")] public float burnEmberRate = 30;

        [Header("Painted moths")]
        [Tooltip("Size of a painted cinder-moth cell as a share of the moth's wingspan (the cell has room round the wings).")] public float paintedMothScale = 1.2f;
        [Tooltip("Strength of the painted outline of fire (cinder-moth-glow) on the moths that are about to strike and on those in flight.")] [Range(0, 1)] public float outlineAlpha = 0.8f;
        [Tooltip("Shortest and longest painted cinder-trail behind a lead moth, canvas pixels. It is as long as the part of the path trailLength names, inside these.")] public Vector2 trailArtSpan = new Vector2(240, 460);

        [Header("Moving fire (the flip-fire sheets)")]
        [Tooltip("Fast effects: the moving sheets play this share of their time.")] [Range(0.3f, 1)] public float flipFast = 0.7f;
        [Tooltip("The burst on a struck chest: width against burstSize (the sheet starts small and fills 85 percent of its cell), seconds, brightness.")] public Vector3 burstFlip = new Vector3(1.2f, 0.55f, 1.15f);
        [Tooltip("Flames in the wall behind the heroes.")] public int wallFlames = 7;
        [Range(0, 1)] public float wallFlameAlpha = 0.85f;
        public float wallFlameBright = 1.1f;
        [Tooltip("Flames behind each burning hero, and small ones in front at the hips.")] public int burnBack = 2;
        public int burnFront = 1;
        [Tooltip("Size of one flame's square, canvas pixels; the flame fills 85 percent of the height and under half the width.")] public float burnFlame = 270;
        [Tooltip("Canvas pixels between the outer flames of one hero.")] public float burnSpread = 130;
        [Range(0, 1)] public float burnAlpha = 0.8f;
    }
}
