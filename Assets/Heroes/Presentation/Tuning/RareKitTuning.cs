using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Look numbers of RareKit.cs. Defaults are the values the code used before part 8. A Vector2 named like a range
    /// (x = lowest, y = highest) is a random range, picked fresh for each effect. The style (which shapes a hero uses)
    /// stays in code.
    /// </summary>
    public sealed class RareKitTuning : TuningAsset
    {
        /// <summary>Colours and idle rate of one Rare hero. The slug is the hero name in lower case with hyphens.</summary>
        [Serializable]
        public sealed class HeroLook
        {
            public string slug = "";
            [Tooltip("The bright colour (flare cores, sparks).")] public Color hot = Color.white;
            [Tooltip("The body colour. Leave alpha at 0 to use the hero's accent colour.")] public Color mid = Color.white;
            [Tooltip("The second colour (shards, rims, dark smoke).")] public Color alt = Color.white;
            [Tooltip("Idle things spawned per second.")] public float idleRate = 1.5f;
        }

        [Header("Heroes")]
        public HeroLook[] heroes =
        {
            new HeroLook { slug = "vessa-coalheart", hot = new Color(1f, 0.93f, 0.8f), mid = new Color(1f, 0.42f, 0.1f), alt = new Color(1f, 0.62f, 0.2f), idleRate = 1.5f },
            new HeroLook { slug = "mirel-tidecall", hot = new Color(0.85f, 0.97f, 1f), mid = new Color(0.25f, 0.65f, 1f), alt = new Color(0.5f, 0.85f, 1f), idleRate = 1.6f },
            new HeroLook { slug = "thorne-mossback", hot = new Color(0.75f, 1f, 0.55f), mid = new Color(0.35f, 0.75f, 0.28f), alt = new Color(0.45f, 0.3f, 0.16f), idleRate = 0.67f },
            new HeroLook { slug = "sola-brightstep", hot = new Color(1f, 0.98f, 0.85f), mid = new Color(1f, 0.8f, 0.25f), alt = new Color(1f, 0.9f, 0.5f), idleRate = 1.5f },
            new HeroLook { slug = "wren-gloamweaver", hot = new Color(0.82f, 0.62f, 1f), mid = new Color(0.55f, 0.28f, 0.95f), alt = new Color(0.12f, 0.05f, 0.22f), idleRate = 1.2f },
        };

        [Header("Card and state")]
        [Tooltip("Half width and half height of a card in canvas pixels, as the effects see it.")] public Vector2 cardHalf = new Vector2(90, 205);
        [Tooltip("Idle rate multiplier when the hero's bar is full.")] public float readyBoost = 3f;
        [Tooltip("Idle bits thrown at once when the bar fills.")] public int readyBits = 3;
        [Tooltip("Share of the effect size kept under reduced motion.")] public float reducedScale = 0.5f;
        [Tooltip("Effect size for a light, normal and heavy hit.")] public Vector3 hitScale = new Vector3(0.6f, 1f, 1.5f);

        [Header("Ready glow behind the card")]
        public Vector2 glowSize = new Vector2(400, 560);
        public float glowBright = 2f;
        [Tooltip("How far the glow colour leans to the bright colour (0 to 1).")] public float glowMix = 0.25f;
        [Tooltip("Fade in and out speed, per second.")] public float glowFade = 4f;
        [Tooltip("How fast the ready pulse dies, per second.")] public float pulseFade = 2f;
        public float glowBase = 0.8f, glowSwing = 0.2f, glowSpeed = 3.2f, glowStill = 0.85f;
        public float glowAlpha = 0.34f, glowPulseAlpha = 0.3f;

        [Header("Ember base glow")]
        public Vector2 baseSize = new Vector2(240, 110);
        public float baseLift = 10, baseBright = 2f, baseSpeed = 1.6f, baseAlphaLow = 0.1f, baseAlphaSwing = 0.1f;

        [Header("Tide ripple")]
        public float rippleEvery = 2.5f, rippleLift = 14;
        public float rippleFrom = 24, rippleTo = 100, rippleLife = 0.9f, rippleBright = 1.6f, rippleAlpha = 0.28f;

        [Header("Idle, Ember (spark lifting off the lower edge)")]
        public float emberInset = 14, emberLift = 12;
        public Vector2 emberSize = new Vector2(7, 13), emberRise = new Vector2(130, 210), emberLife = new Vector2(1.1f, 1.7f), emberSway = new Vector2(8, 20);
        public float emberBright = 2.5f, emberShrink = 0.6f, emberBump = 0.12f;

        [Header("Idle, Tide (bubble)")]
        public float tideInset = 20;
        public Vector2 tideLift = new Vector2(10, 60), tideSize = new Vector2(10, 20), tideRise = new Vector2(110, 190), tideLife = new Vector2(2f, 2.8f), tideWobble = new Vector2(8, 16);
        public float tideBright = 1.6f, tideAlpha = 0.7f, tideMix = 0.5f, tideBump = 0.15f;

        [Header("Idle, Grove (leaf)")]
        [Tooltip("Canvas pixels below the card top where a leaf starts; the fall stops the same distance above the bottom.")] public float groveEdge = 30;
        public Vector2 groveSize = new Vector2(22, 32), groveLife = new Vector2(2.2f, 3f), groveSway = new Vector2(24, 42), groveSpin = new Vector2(-140, 140), groveMix = new Vector2(0, 0.5f);
        public float groveTilt = 25, groveAlpha = 0.85f, groveBump = 0.1f;

        [Header("Idle, Sun (glint)")]
        public float sunInsetX = 10, sunInsetY = 20;
        public Vector2 sunSize = new Vector2(30, 54), sunLife = new Vector2(0.35f, 0.55f), sunRot = new Vector2(0, 90);
        public float sunBright = 3.5f, sunFrom = 0.3f, sunGrow = 0.7f, sunSpin = 40, sunMix = 0.6f, sunBump = 0.35f;

        [Header("Idle, Dusk (violet mote)")]
        public float duskOut = 6, duskEdge = 30;
        public Vector2 duskSize = new Vector2(10, 20), duskDrift = new Vector2(130, 220), duskLife = new Vector2(2.4f, 3.4f), duskBob = new Vector2(8, 18);
        public float duskBright = 2.2f, duskAlpha = 0.8f, duskMix = 0.4f, duskBump = 0.2f;

        [Header("Cast, Ember")]
        public float emberCastMix = 0.35f, emberCastSize = 480, emberCastAdd = 120, emberCastLife = 0.36f, emberCastBright = 3.6f;
        public int emberCastCount = 24;
        public float emberCastAngle = 90, emberCastArc = 80, emberCastGravity = 100, emberCastRadius = 70, emberCastNoise = 20, emberCastDrop = 60;
        public Vector2 emberCastSpeed = new Vector2(260, 640), emberCastLifeSpan = new Vector2(0.4f, 0.75f), emberCastBit = new Vector2(8, 16);

        [Header("Cast, Tide")]
        public int tideCastCount = 22;
        public float tideCastArc = 150, tideCastDrop = 90;
        public Vector2 tideCastSpeed = new Vector2(450, 900);
        public float tideRingFrom = 30, tideRingSize = 210, tideRingAdd = 40, tideRingLife = 0.38f, tideRingBright = 3f;
        public float tideGlowSize = 300, tideGlowAdd = 100, tideGlowLife = 0.25f, tideGlowBright = 2.5f;

        [Header("Cast, Grove")]
        public int groveCastCount = 14;
        public float groveCastBright = 1.2f, groveCastInward = 230, groveCastOrbit = 320;
        public Vector2 groveCastLife = new Vector2(0.34f, 0.4f), groveCastBit = new Vector2(20, 32);
        public float groveRingMix = 0.35f, groveRingFrom = 40, groveRingSize = 190, groveRingAdd = 30, groveRingLife = 0.38f, groveRingBright = 2.2f;

        [Header("Cast, Sun")]
        public float sunStarStart = 60, sunStarBright = 4f, sunStarLife = 0.3f, sunStarFrom = 80, sunStarSize = 520, sunStarAdd = 100, sunStarTurn = 25;
        public int sunRays = 10, sunRaysReduced = 6;
        public float sunRayOffset = 9, sunRayBright = 3f, sunRayLife = 0.3f;
        public Vector2 sunRayBase = new Vector2(10, 14), sunRayLen = new Vector2(150, 240), sunRayFrom = new Vector2(30, 90);
        [Tooltip("Ray length at reduced motion is this share plus the rest times the effect size.")] public float sunRayKeep = 0.5f;
        public float sunRayWidth = 16, sunRayWidthMin = 4;
        public float sunRingFrom = 40, sunRingSize = 210, sunRingAdd = 30, sunRingLife = 0.36f, sunRingBright = 3f;

        [Header("Cast, Dusk")]
        public float duskDiscFrom = 20, duskDiscSize = 40, duskDiscLife = 0.38f, duskDiscAlpha = 0.9f;
        public float duskRadius = 150, duskRadiusAdd = 40, duskRingFrom = 24, duskRingExtra = 14, duskRingLife = 0.38f, duskRingBright = 3.4f;
        public float duskGlowScale = 2.6f, duskGlowLife = 0.3f, duskGlowBright = 3f;

        [Header("Water drops (Tide cast and hit)")]
        public Vector2 dropLife = new Vector2(0.3f, 0.55f), dropSpeed = new Vector2(350, 800), dropSize = new Vector2(8, 16);
        public float dropGravity = 1900, dropRadius = 14, dropBright = 2.5f, dropAngle = 90, dropArc = 140;

        [Header("Hit, shared")]
        [Tooltip("Canvas pixels from the card top where hits splash.")] public Vector2 hitAt = new Vector2(0, -20);

        [Header("Hit, Ember")]
        public int emberHitCount = 6;
        public float emberHitAngleA = 10, emberHitAngleB = 170, emberHitArc = 40, emberHitGravity = 1400;
        public Vector2 emberHitSpeed = new Vector2(350, 900), emberHitLife = new Vector2(0.2f, 0.4f);
        public int emberBitCount = 6;
        public Vector2 emberBitLife = new Vector2(0.35f, 0.6f), emberBitSpeed = new Vector2(80, 240), emberBitSize = new Vector2(8, 14);

        [Header("Hit, Tide")]
        public int tideHitCount = 12;
        public float tideHitAngle = 90, tideHitArc = 220;
        public Vector2 tideHitSpeed = new Vector2(250, 600);
        public float tideHitRingFrom = 16, tideHitRingSize = 100, tideHitRingAdd = 20, tideHitRingLife = 0.34f, tideHitRingBright = 2.6f, tideHitRingAlpha = 0.6f;

        [Header("Hit, Grove")]
        public int groveChips = 7;
        public float groveChipMix = 0.6f, groveChipAngle = 90, groveChipArc = 220, groveChipGravity = 1800;
        public Vector2 groveChipSize = new Vector2(9, 20), groveChipSpeed = new Vector2(250, 640), groveChipLife = new Vector2(0.3f, 0.55f);
        public int groveLeaves = 4;
        public Vector2 groveLeafSize = new Vector2(16, 26), groveLeafSpeed = new Vector2(150, 420), groveLeafLife = new Vector2(0.4f, 0.6f);
        public float groveLeafGravity = 500, groveLeafArc = 250, groveLeafAngle = 90, groveLeafSpin = 360;

        [Header("Hit, Sun")]
        public int sunHitCount = 12;
        public float sunHitAngle = 90, sunHitArc = 300, sunHitGravity = 700;
        public Vector2 sunHitSpeed = new Vector2(350, 950), sunHitLife = new Vector2(0.2f, 0.4f);
        public float sunHitGlowMix = 0.35f, sunHitGlowSize = 300, sunHitGlowAdd = 60, sunHitGlowLife = 0.14f, sunHitGlowBright = 4f;

        [Header("Hit, Dusk")]
        [Tooltip("Added to the second colour to make the smoke.")] public Color duskSmokeAdd = new Color(0.12f, 0.04f, 0.22f, 0f);
        public float duskSmokeAlpha = 0.85f;
        public int duskHitCount = 4;
        public Vector2 duskHitLife = new Vector2(0.35f, 0.6f), duskHitSize = new Vector2(60, 110), duskHitSpeed = new Vector2(120, 300);
        public float duskHitGravity = -40, duskHitGrow = 1.4f, duskHitAngle = 90, duskHitArc = 220, duskHitRadius = 20;
        public float duskHitGlowSize = 220, duskHitGlowAdd = 40, duskHitGlowLife = 0.2f, duskHitGlowBright = 2.5f;
    }
}
