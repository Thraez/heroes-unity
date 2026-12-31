using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of DamageNumbers.cs. Defaults are the values the code used before part 8.</summary>
    public sealed class DamageNumbersTuning : TuningAsset
    {
        /// <summary>One kind of popped number: where it sits, how big, how long, how far it rises, how big it starts.</summary>
        [Serializable]
        public sealed class PopLook
        {
            [Tooltip("Canvas pixels from the anchor (boss centre or stack spot).")] public Vector2 offset;
            [Tooltip("Font size in canvas pixels.")] public float size = 58;
            [Tooltip("Seconds on screen.")] public float life = 0.9f;
            [Tooltip("Canvas pixels it rises while fading out.")] public float rise = 70;
            [Tooltip("Starting scale of the pop (1.5 = 150%).")] public float popFrom = 1.5f;
        }

        [Header("Every popped number")]
        [Tooltip("Width of the text box in canvas pixels.")] public float boxWidth = 900;
        [Tooltip("Box height as a multiple of the font size.")] public float boxHeightPerSize = 1.4f;
        [Tooltip("Default edge colour of a number.")] public Color outlineColour = new Color(0.05f, 0.03f, 0.06f, 1f);
        [Tooltip("Seconds the pop takes to settle from its start scale to 100%.")] public float popTime = 0.1f;
        [Tooltip("Seconds of fade and rise at the end of a number's life.")] public float fadeTime = 0.5f;
        [Tooltip("Shortest time a number holds before it fades.")] public float minHold = 0.1f;

        [Header("Finisher underlay (dark halo behind big numbers)")]
        public Color underlayColour = new Color(0.03f, 0.01f, 0.03f, 0.6f);
        public float underlayDilate = 0.4f;
        public float underlaySoftness = 0.4f;

        [Header("Boss hits, big")]
        [Tooltip("The big total on the boss. Its row: it starts with its foot near canvas 1868, over the cast note (HeroStageTuning.noteRect, top 1822), and after its rise its top is near 2123, under the boss status row (BossPlateTuning.statusPos, 2140). The offset is from the boss centre (y 1935); it was (0, 40), which ended on the status row.")] public PopLook bigNumber = new PopLook { offset = new Vector2(0, -15), size = 150, life = 1.1f, rise = 150, popFrom = 1.8f };
        public PopLook bigChip = new PopLook { offset = new Vector2(0, -122), size = 56, life = 1.1f, rise = 60, popFrom = 1.5f };   // under the big number, so it stays below canvas 2000
        [Tooltip("Edge width of the big number.")] public float bigOutline = 0.28f;

        [Header("Boss hits, small (they only add to the running total)")]
        [Tooltip("Elements on: a hit with the colour that beats the boss reads bigger by this share and in weakColour; one the boss resists reads smaller by resistScale and in resistColour.")] public float weakScale = 1.3f, resistScale = 0.78f;
        public Color weakColour = new Color(1f, 0.82f, 0.25f);
        public Color resistColour = new Color(0.78f, 0.8f, 0.86f);
        [Tooltip("Small word beside a weak or resisted hit (empty: none), its size, and its offset from a small number, canvas px: to the left, so it never meets the next number in the column (64 px apart) and stays on screen (on the right its K was cut off). On a big hit it sits above the number.")] public string weakWord = "WEAK", resistWord = "resist";
        public float elementWordSize = 30;

        [Header("Multiplier chip")]
        [Tooltip("Colour of the x1.5 style chip next to a boss hit.")] public Color chipColour = new Color(1f, 0.89f, 0.48f);

        [Header("Running total")]
        [Tooltip("Seconds without a hit before the total starts again.")] public float totalReset = 1.4f;
        [Tooltip("Pop timer set by each hit, seconds.")] public float totalPopTime = 0.12f;
        [Tooltip("Extra scale at the start of the total pop (0.25 = 25%).")] public float totalPopScale = 0.25f;
        [Tooltip("Centre of the running total, right of the boss: under the intent box (its foot is near 2030) and over the cast note (HeroStageTuning.noteRect, top 1822). It grows upward from here.")] public Vector2 totalAt = new Vector2(840, 1862);
        public Vector2 totalBox = new Vector2(420, 80);
        public float totalLife = 2.0f;
        [Tooltip("Font size of the total on the first link, and the most it grows to.")] public Vector2 totalSizes = new Vector2(58, 94);
        [Tooltip("Font size it gains with every further link.")] public float totalSizeStep = 7;
        [Tooltip("Canvas pixels of its dark edge (8 offset copies).")] public float totalEdge = 4;
        [Tooltip("The jump of the total as a chain ends: extra scale at chainStampFrom links, more per link after, and its seconds. Reduced motion: none.")] public Vector2 totalEndPunch = new Vector2(0.3f, 0.12f);
        public float totalEndTime = 0.26f;
        [Tooltip("Seconds over which the total fades out at the end of its life.")] public float totalFade = 0.4f;

        [Header("Hero hits: where the numbers sit (off the faces)")]
        [Tooltip("Canvas pixels above HeroesFx.CardFeet (the ledge top, where the figure meets the name strip) where a damage number's baseline starts: low on the body, clear of the name.")] public float heroStartLift = 14;
        [Tooltip("Canvas pixels the second alternating row of numbers and badges starts above the first, so neighbours hit together do not run into each other.")] public float heroRowLift = 44;
        [Tooltip("Canvas pixels above HeroesFx.CardFeet for the centre of a shield badge or the word blocked when no damage number shows.")] public float heroBlockLift = 56;
        [Tooltip("Canvas pixels a hero's number, badge or the word blocked moves to the right while it rises, so it ends beside the head. The same side for every hero: mirrored, two neighbours' numbers would share one gap.")] public float heroDrift = 58;
        [Tooltip("Canvas pixels under HeroesFx.CardHead (the middle of the head) where a rising number, badge or word stops: its top never passes this, so it ends at the chin, not on the face. heroDamage.rise and heroShield.rise are the most it rises; a number with a shield badge over it rises only as far as the badge can.")] public float heroHeadClear = 90;
        [Tooltip("Top of a number's digits above its text-box centre, as a share of the font size (the cap height less baselineShare).")] public float heroCapTop = 0.38f;

        [Header("Hero card hits")]
        [Tooltip("Unused since the numbers moved off the faces (heroBlockLift and heroRowLift place the badges now).")] public Vector2 heroRows = new Vector2(-120, -80);
        [Tooltip("Unused since the numbers moved off the faces: CardTop less 140 was play y 1454, on the face (heroStartLift places the baseline now).")] public float heroBaseline = -140;
        [Tooltip("Unused since the numbers moved off the faces (heroRowLift).")] public float heroRowStep = 40;
        [Tooltip("Baseline to text-box centre as a share of the font size (centre-aligned TextMeshPro text), so every size gets the same baseline.")] public float baselineShare = 0.345f;
        public float heroSizeHeavy = 72;
        public float heroSizeLight = 58;
        public PopLook heroDamage = new PopLook { size = 58, life = 0.95f, rise = 110, popFrom = 1.6f };
        public Color heroDamageColour = new Color(1f, 0.32f, 0.3f);
        public PopLook heroShield = new PopLook { size = 40, life = 0.95f, rise = 110, popFrom = 1.4f };
        [Tooltip("Canvas pixels the shield badge's centre sits above the damage number's centre.")] public float heroShieldStep = 70;
        public Color shieldColour = new Color(0.65f, 0.85f, 1f);
        public float blockedSize = 40;
        [Tooltip("Charge bar lost, shown as -0.4. Offset from the hero's chest (canvas 1562): -274 is the charge segment row (canvas 1288) it describes.")] public PopLook barLost = new PopLook { offset = new Vector2(0, -274), size = 36, life = 0.9f, rise = 40, popFrom = 1.2f };
        public Color barLostColour = new Color(1f, 0.62f, 0.3f);
        [Tooltip("Charge losses below this are not shown.")] public float barLostMin = 0.05f;

        [Header("Hero card hits, part 9 (heroes.html fxB_num)")]
        [Tooltip("Font size of a number from a boss mega.")] public float heroSizeMega = 84;
        [Tooltip("Size of the down chevron left of a damage number, as a share of the font size.")] public float chevronSize = 0.5f;
        [Tooltip("Gap between the chevron and the number, as a share of the font size.")] public float chevronGap = 0.34f;
        [Tooltip("Canvas pixels of dark edge round the chevron.")] public float chevronEdge = 8;
        [Tooltip("Hexagon size behind a blocked number, as a multiple of the font size; it grows for wide numbers.")] public float hexPerSize = 2.1f;
        [Tooltip("Hexagon size as a multiple of the number's text width, when that is bigger.")] public float hexPerWidth = 1.5f;
        public Color hexFill = new Color(0.05f, 0.04f, 0.08f, 0.82f);
        public float hexEdgeBright = 1.6f;
        [Tooltip("Font size of the shield-blocked number in its hexagon.")] public float hexNumberSize = 46;
        [Tooltip("Font size of the 0 when the shield took the whole hit.")] public float fullBlockSize = 42;
        [Tooltip("Font size of the word blocked above a full block's hexagon, canvas px.")] public float blockedWordSize = 30;
        [Tooltip("Canvas pixels between the top of the hexagon and the word blocked.")] public float blockedGap = 4;
        [Tooltip("TextMeshPro outline width of the word blocked (0 to 1); 0.5 is about 4 canvas px of dark edge at 30 px.")] public float blockedOutline = 0.5f;
        [Tooltip("Canvas pixels of the dark edge drawn as 8 offset copies behind small words (blocked, the bar loss), so it shows over bright gems.")] public float smallEdge = 3;
        [Tooltip("Canvas pixels of the dark edge (8 offset copies) round a hero's damage number and DOWN, so they hold over bright boss effects such as the Cinder fire.")] public float heroEdge = 4;
        [Tooltip("Canvas pixels every label keeps from the edges of the play area: a label that would cross it (a WEAK word at the right edge) is moved inside.")] public float playMargin = 24;
        [Tooltip("Shown instead of the number when the hit downs the hero. Offset is from the card's top edge centre; the alternating rows do not apply.")] public PopLook down = new PopLook { offset = new Vector2(0, 40), size = 64, life = 1.2f, rise = 110, popFrom = 1.7f };
        [Tooltip("TextMeshPro character spacing of DOWN (negative is tighter), so it fits inside its own card.")] public float downSpacing = -3;
        public Color downColour = new Color(1f, 0.35f, 0.35f);
        public Color downEdge = new Color(1f, 1f, 1f);
        public float downOutline = 0.3f;

        [Header("Heal")]
        public PopLook heal = new PopLook { offset = new Vector2(0, -60), size = 50, life = 0.9f, rise = 160, popFrom = 1.4f };
        public Color healColour = new Color(0.45f, 1f, 0.5f);

        [Header("Chain counter")]
        [Tooltip("Where the foot of the number stands, play px: left of the boss, over the cast note (HeroStageTuning.noteRect, top 1822) and under the trait box (its foot is near 1960).")] public Vector2 chainFoot = new Vector2(215, 1832);
        [Tooltip("Canvas pixels of the number's dark edge (8 offset copies behind it).")] public float chainEdge = 5;
        [Tooltip("Font size per chain level 0 to 5: each link reads bigger.")] public float[] chainSizes = { 72, 72, 72, 92, 114, 136 };
        [Tooltip("Font size added per link past 5, for four links.")] public float chainSizePast = 8;
        [Tooltip("Font size of the word CHAIN over the number.")] public float chainWordSize = 34;
        [Tooltip("Colour per chain level 0 to 5.")] public Color[] chainColours = { new Color(0.9f, 0.92f, 0.96f), new Color(0.9f, 0.92f, 0.96f), new Color(0.9f, 0.92f, 0.96f), new Color(1f, 0.82f, 0.29f), new Color(1f, 0.6f, 0.24f), new Color(1f, 0.42f, 0.29f) };
        public float chainLife = 0.8f;
        public float chainRise = 0;
        [Tooltip("Seconds the counter's bump takes to its peak. Reduced motion: no bump.")] public float chainPunchRise = 0.07f;
        [Tooltip("Chain counter punch settle: how fast the wobble dies (per second) and its swings per second.")] public Vector2 chainPunchSettle = new Vector2(14f, 5f);

        [Tooltip("The bump each link gives the counter: extra scale per link so far.")] public float chainStepPunch = 0.09f;
        [Tooltip("Chains of this many steps and up end on one stamp of the final count.")] public int chainStampFrom = 3;
        [Tooltip("That stamp: size against the counter's own, more per link past chainStampFrom, its punch (peak scale, more per link), and seconds on screen.")] public float chainStampSize = 1.12f;
        public float chainStampStep = 0.05f;
        public Vector2 chainStampPunch = new Vector2(1.35f, 0.1f);
        public float chainStampLife = 1.1f;
        [Tooltip("Colour of the counter at chain 1 and 2 (chainColours starts at 3).")] public Color chainLowColour = new Color(1f, 0.93f, 0.62f);
        [Tooltip("Dark plate behind the chain counter and the x2, +15% tags: its colour. Below, how much wider (x, in font sizes) and how tall (y, in font sizes) it is than the label, and the painted flare round it as a multiple of the plate.")] public Color plateColour = new Color(0.05f, 0.04f, 0.09f, 0.88f);
        public Vector2 platePad = new Vector2(0.7f, 1.2f), plateFlare = new Vector2(1.6f, 2.1f);

        [Header("Combo meter (Lab 'combo')")]
        [Tooltip("Centre of the pot, right of the boss: the move's plain damage.")] public Vector2 comboPotAt = new Vector2(770, 1862);
        [Tooltip("Foot of the multiplier, right of the pot.")] public Vector2 comboMulAt = new Vector2(955, 1832);
        [Tooltip("The most the multiplier bumps on a link, so it stays on the screen and off the pot.")] public float comboMaxBump = 1.14f;
        [Tooltip("The multiplier's size against the chain counter's.")] public float comboMulSize = 0.62f;
        [Tooltip("Seconds the pot and the multiplier stand side by side after the last shot, then seconds of the slide into the pot.")] public float comboHold = 0.14f;
        public float comboSlam = 0.14f;
        [Tooltip("Size of the total after the slam at two links, and more per link after.")] public Vector2 comboEndSize = new Vector2(92, 9);
        [Tooltip("The burst on the boss: its size at two links, and more per link after.")] public Vector2 comboBurst = new Vector2(260, 50);

        [Header("Rings behind the chain counter (flip-count-small, -mid, -big, -loop)")]
        [Tooltip("Width in play px of the small ring, the middle one, the big one and the one that turns on.")] public Vector4 countRing = new Vector4(330, 380, 430, 320);
        [Tooltip("Chain link from which each comes: small, middle, big, and the turning one.")] public Vector4 countRingFrom = new Vector4(3, 5, 8, 5);
        [Tooltip("Brightness of the three, and strength of the turning one.")] public Vector2 countRingLight = new Vector2(1.8f, 0.9f);
        [Header("Chain burst (end of a chain of 5 and up, behind the counter)")]
        [Tooltip("Chain link from which the burst plays.")] public int chainBurstFrom = 5;
        [Tooltip("The painted burst (fx-impact): size, size per link past chainBurstFrom (for four), seconds and brightness.")] public float chainBurstSize = 420;
        public float chainBurstStep = 40, chainBurstLife = 0.32f, chainBurstBright = 1.2f;

        [Header("Stamp (mega names, BROKEN)")]
        public float stampRise = 20;
        [Tooltip("Dark edge round a stamped word, as a share of its size (3 to 7 canvas px).")] public float stampEdge = 0.06f;
        public float stampPopFrom = 1.4f;
    }
}
