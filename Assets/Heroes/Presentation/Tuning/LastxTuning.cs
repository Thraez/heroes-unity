using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Lastx.cs and LastxSig.cs (Ione Duskward, Night Cut). Positions are canvas pixels of
    /// the 1080 x 2400 design, y up from the bottom. "Timeline" times are cutscene story seconds (the hit is at 0.9, the
    /// shot ends at 1.35); "after the hit" times count from the hit on the same timeline. "Miss" is the share of the team's
    /// health lost (0 to 1). Shake and hit-stop tiers stay in code.</summary>
    public sealed class LastxTuning : TuningAsset
    {
        /// <summary>One silver cut across the boss. The first is always drawn; the others join as the team gets hurt.</summary>
        [Serializable]
        public sealed class CutLook
        {
            [Tooltip("Tilt of the cut in degrees (0 is level, negative falls to the right).")] public float angle;
            [Tooltip("Canvas pixels from the boss centre.")] public Vector2 offset;
            [Tooltip("Length as a share of the first cut.")] public float scale = 1;
            [Tooltip("Bulge downward instead of upward.")] public bool flip;
            [Tooltip("Miss (share of team health lost, 0 to 1) at which this cut joins.")] [Range(0, 1)] public float from;
        }

        [Header("Colours")]
        public Color lilac = new Color(0.86f, 0.74f, 1f);
        public Color plum = new Color(0.06f, 0.02f, 0.09f);
        [Tooltip("The blade glint on her in the cut-in band.")] public Color steel = new Color(0.95f, 0.93f, 1f);
        [Tooltip("Body of the dusk shards thrown from the cut.")] public Color chipColour = new Color(0.18f, 0.1f, 0.26f);

        [Header("Cuts")]
        [Tooltip("Every cut that can be drawn. The first sets the shake direction.")]
        public CutLook[] cuts =
        {
            new CutLook { angle = -16, offset = new Vector2(0, 0), scale = 1f, flip = false, from = 0f },
            new CutLook { angle = 17, offset = new Vector2(10, -145), scale = 0.86f, flip = true, from = 0.3f },
            new CutLook { angle = -2, offset = new Vector2(-10, -95), scale = 0.74f, flip = false, from = 0.6f },
        };
        // Three cuts at most, the third laid between the other two. Across the boss face (canvas x 470 to 620) the middle
        // lines sit 3 to 46 above the boss centre (first), 68 to 76 below (third) and 150 to 194 below (second), so they
        // are at least 69 px apart, and the first cut's 55 px half glow stops under the face (105 above the centre).
        [Tooltip("Blade spot on her in the character image's local pixels.")] public Vector2 blade = new Vector2(120, 120);

        [Header("Dusk")]
        [Tooltip("Dusk colour (alpha blended), #120A2A.")] public Color duskColour = new Color(0.07f, 0.04f, 0.165f);
        [Tooltip("Dusk alpha over the boss panel at full health; the cards get duskCards of it.")] [Range(0, 1)] public float duskBase = 0.45f;
        [Tooltip("Dusk alpha added at full lost health.")] [Range(0, 1)] public float duskGain = 0.15f;
        [Tooltip("Dusk alpha added for the still beat before the hit.")] [Range(0, 1)] public float duskStill = 0.07f;
        [Tooltip("Share of the boss panel's dusk alpha left over the cards (0.35 of 0.6).")] [Range(0, 1)] public float duskCards = 0.583f;
        [Tooltip("Canvas y the dusk is at full strength above (the boss panel starts at 1650).")] public float duskFullAbove = 2000;
        [Tooltip("Canvas y the dusk is at its card strength below (the hero cards end about 550).")] public float duskLowBelow = 1402;
        [Tooltip("Timeline seconds the dusk falls over.")] public Vector2 duskIn = new Vector2(0.55f, 0.7f);
        [Tooltip("Seconds after the hit the dusk lifts over.")] public Vector2 duskLift = new Vector2(0.22f, 0.44f);
        [Tooltip("Share of plum in the vignette during the wind-up.")] [Range(0, 1)] public float vignetteMix = 0.7f;
        [Tooltip("Size of the dusk as a multiple of the screen.")] public float dimScale = 1.3f;

        [Header("Silver cut (before the hit)")]
        [Tooltip("Silver of the blade body (alpha blended), #B8C4E0.")] public Color bladeSilver = new Color(0.722f, 0.769f, 0.878f);
        [Tooltip("Leading (outer) edge of the blade, alpha blended, #FFFFFF.")] public Color bladeEdge = Color.white;
        [Tooltip("Alpha of the leading edge.")] [Range(0, 1)] public float bladeEdgeAlpha = 1f;
        [Tooltip("Thickness of the leading edge, canvas pixels.")] public float bladeEdgePx = 4;
        [Tooltip("Cool light round the blade (added, brightness 1), #D8E4FF.")] public Color bladeGlow = new Color(0.847f, 0.894f, 1f);
        [Tooltip("Alpha of the light round the blade.")] [Range(0, 1)] public float bladeGlowAlpha = 0.4f;
        [Tooltip("How far the light reaches out from each side of the blade, canvas pixels.")] public float bladeGlowPx = 30;
        [Tooltip("Length of the first cut at full health, canvas pixels.")] public float bladeLength = 820;
        [Tooltip("Length added at full lost health (820 + 160 caps the first cut at 980).")] public float bladeLengthGain = 160;
        [Tooltip("Box height of the blade sprite; the belly is about a fifth of it and the bulge about 0.3 of it.")] public float bladeHeight = 220;
        [Tooltip("Box height added at full lost health.")] public float bladeHeightGain = 60;
        [Tooltip("Timeline second the first cut starts to draw.")] public float drawStart = 0.66f;
        [Tooltip("Timeline seconds between one cut and the next.")] public float drawStagger = 0.05f;
        [Tooltip("Timeline seconds one cut takes to draw across.")] public float drawTime = 0.08f;
        [Tooltip("Glint that runs along the tip of the cut as it draws.")] public Color glintColour = new Color(0.9f, 0.87f, 1f);
        [Tooltip("Size of the tip glint, canvas pixels (length along the cut, thickness).")] public Vector2 glintSize = new Vector2(150, 40);
        [Tooltip("How much the blade edge shimmers in the still beat (0 to 1).")] [Range(0, 1)] public float stillShimmer = 0.15f;
        [Tooltip("Timeline seconds the sheen glint takes to run along a drawn cut, tip to tip (it starts as that cut is drawn).")] public float sheenRun = 0.15f;
        [Tooltip("Size of the sheen glint, canvas pixels (length along the cut, thickness).")] public Vector2 sheenSize = new Vector2(190, 34);
        [Tooltip("Alpha of the sheen glint (added, brightness 1).")] [Range(0, 1)] public float sheenAlpha = 0.95f;

        [Header("Opening (at the hit)")]
        [Tooltip("Soft violet light round the open cut (alpha blended), #5A1FCC.")] public Color woundGlow = new Color(0.353f, 0.122f, 0.8f);
        [Tooltip("Alpha of the soft light.")] [Range(0, 1)] public float woundGlowAlpha = 0.5f;
        [Tooltip("Thickness of the soft light at the belly, canvas pixels.")] public float woundGlowPx = 110;
        [Tooltip("Violet light spilling out of the cut (added, brightness 1), #7A3CFF.")] public Color woundSpill = new Color(0.478f, 0.235f, 1f);
        [Tooltip("Alpha of the spill.")] [Range(0, 1)] public float woundSpillAlpha = 0.45f;
        [Tooltip("Thickness of the spill as a multiple of the body.")] public float woundSpillScale = 1.6f;
        [Tooltip("Violet body of the open cut (added, brightness 1), #9B5CFF.")] public Color woundBody = new Color(0.608f, 0.361f, 1f);
        [Tooltip("Alpha of the violet body.")] [Range(0, 1)] public float woundBodyAlpha = 0.7f;
        [Tooltip("Thickness of the violet body at the belly, canvas pixels.")] public float woundBodyPx = 40;
        [Tooltip("Pale lilac line down the middle of the open cut (added, brightness 1), #F0E6FF.")] public Color woundCore = new Color(0.941f, 0.902f, 1f);
        [Tooltip("Alpha of the middle line.")] [Range(0, 1)] public float woundCoreAlpha = 1f;
        [Tooltip("Thickness of the middle line, canvas pixels.")] public float woundCorePx = 10;
        [Tooltip("Open cut length as a multiple of the blade (1 keeps the near-death cut at 980 or less).")] public float woundLength = 1f;
        [Tooltip("Seconds after the hit the cut takes to open.")] public float openTime = 0.07f;
        [Tooltip("Share of its full thickness the cut opens from. The open cut lies on the blade's own box, so this also bends it a little; keep it near 1.")] [Range(0, 1)] public float openFrom = 0.8f;
        [Tooltip("Seconds after the hit between one cut opening and the next.")] public float openStagger = 0.03f;
        [Tooltip("Seconds after the hit the cut closes and fades out over; it is gone by the end, well before the captions settle.")] public Vector2 closeAt = new Vector2(0.16f, 0.3f);

        [Header("Boss lit violet")]
        [Tooltip("Violet laid over the boss after the hit (alpha blended copy of the boss).")] public Color litColour = new Color(0.55f, 0.33f, 0.95f);
        [Tooltip("Alpha of the violet over the boss.")] [Range(0, 1)] public float litAlpha = 0.35f;
        [Tooltip("Seconds after the hit the light holds.")] public float litHold = 0.24f;
        [Tooltip("Seconds it then fades over.")] public float litFade = 0.18f;

        [Header("Number backing")]
        [Tooltip("Soft dark patch under the big damage number, so it reads on the violet light.")] public Color backingColour = new Color(0.07f, 0.03f, 0.12f);
        [Tooltip("Alpha of the dark patch.")] [Range(0, 1)] public float backingAlpha = 0.5f;
        [Tooltip("Size of the dark patch, canvas pixels.")] public Vector2 backingSize = new Vector2(380, 180);
        [Tooltip("Canvas pixels from the boss centre (the big number sits 40 above it).")] public Vector2 backingOffset = new Vector2(0, 40);

        [Header("Painted plate (only when the hero has one)")]
        [Tooltip("Height of the -fx plate over the boss, canvas pixels.")] public float plateHeight = 600;
        [Tooltip("Alpha of the plate (alpha blended).")] [Range(0, 1)] public float plateAlpha = 0.7f;
        [Tooltip("Share of the radius where the plate starts to fade out.")] [Range(0, 1)] public float plateFeather = 0.6f;
        [Tooltip("Longest side of the feathered copy, texels.")] public int plateMaskRes = 512;
        [Tooltip("Seconds after the hit the plate fades over.")] public Vector2 plateFade = new Vector2(0.2f, 0.4f);

        [Header("Fallen sigils")]
        public float sigilStart = 120;
        public float sigilSize = 110;
        public float sigilPulse = 20;
        public float sigilPulseSpeed = 6f;
        [Tooltip("Alpha of the star over a fallen hero's card (alpha blended so the name reads through).")] [Range(0, 1)] public float sigilAlpha = 0.5f;

        [Header("Blade glint (cut-in band)")]
        public float glintIntensity = 3.5f;
        public float glintTilt = 35;
        public float glintLengthMin = 160;
        public float glintLengthGain = 340;
        public float glintThickMin = 14;
        public float glintThickGain = 10;

        [Header("Gather motes")]
        public int moteCount = 12;
        public int moteCountGain = 16;
        public float moteInward = 260;
        public float moteOrbit = 0;
        public float moteLifeMin = 0.3f;
        public float moteLifeMax = 0.4f;
        public float moteSizeMin = 6;
        public float moteSizeMax = 12;

        [Header("Impact burst")]
        public float punchMin = 1.0f;
        public float punchGain = 0.6f;
        [Tooltip("Sparks each way along the first cut at full health.")] public int sparkCount = 10;
        [Tooltip("Sparks added at full lost health.")] public int sparkCountGain = 14;
        [Tooltip("Spread of the sparks round the cut line, degrees.")] public float sparkArc = 40;
        [Tooltip("Fastest spark, canvas pixels a second.")] public float sparkSpeedMax = 1100;
        [Tooltip("Spark fall, canvas pixels a second squared.")] public float sparkGravity = 400;
        [Tooltip("Brightness of the added sparks; keep near 1 so they stay lilac.")] public float sparkIntensity = 1.2f;
        [Tooltip("Spark colour at the start.")] public Color sparkCore = new Color(0.85f, 0.8f, 1f);
        [Tooltip("Spark colour it fades to.")] public Color sparkGlow = new Color(0.6f, 0.4f, 1f);
        [Tooltip("Dusk shards at full health.")] public int chipCount = 6;
        [Tooltip("Dusk shards added at full lost health.")] public int chipCountGain = 10;
        [Tooltip("Fastest dusk shard, canvas pixels a second.")] public float shardSpeedMax = 700;

        [Header("Bonus chip")]
        [Tooltip("Canvas pixels from the boss centre. 115 below keeps it clear of the HUD's lost-health line (about 182 below) and, after its rise, of the big number (bottom about 35 below).")] public Vector2 chipOffset = new Vector2(0, -115);
        public float chipSize = 40;
        public float chipLife = 0.6f;
        public float chipRise = 30;
        public float chipPop = 1.3f;
        public float chipDelay = 0.12f;

        [Header("End")]
        [Tooltip("Timeline window every held item fades over before the shot is cut at 1.35.")] public Vector2 endFade = new Vector2(1.26f, 1.34f);
    }
}
