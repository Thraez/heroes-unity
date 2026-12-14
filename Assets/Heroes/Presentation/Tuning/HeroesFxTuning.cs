using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Look and timing numbers of HeroesFx.cs, the effects director. Defaults are the values the code used before part 8.
    /// Hold lengths that the rules or the cutscene count stay in code.
    /// </summary>
    public sealed class HeroesFxTuning : TuningAsset
    {
        [Header("Card hit")]
        [Tooltip("Canvas pixels a card shoves for a light, normal and heavy hit.")] public Vector3 shovePx = new Vector3(8, 16, 26);
        [Tooltip("Seconds the whole shove lasts: out in shoveIn, then a squared fall back (heroes.html: 300 ms).")] public float shoveTime = 0.3f;
        [Tooltip("Degrees a card tilts on a heavy hit.")] public float tiltDeg = 4;
        [Tooltip("Seconds of white flash for a normal and a heavy hit (light hits do not flash).")] public Vector2 flashTime = new Vector2(1 / 60f, 2 / 60f);
        [Tooltip("Seconds of red tint for a light, normal and heavy hit.")] public Vector3 tintTime = new Vector3(0.12f, 0.2f, 0.3f);
        [Tooltip("Shards thrown for a normal and a heavy hit.")] public Vector2Int shards = new Vector2Int(12, 20);
        [Tooltip("How far the shard colour leans to white (0 to 1).")] public float shardWhite = 0.4f;
        public float shardArc = 160;
        [Tooltip("Glow size for a normal and a heavy hit.")] public Vector2 hitGlowSize = new Vector2(260, 380);
        public float hitGlowWhite = 0.5f, hitGlowLife = 0.18f, hitGlowBright = 2.5f;
        [Tooltip("Seconds of border glow that read as full.")] public float borderGlowFull = 0.5f;

        [Header("Card hit, part 9 (heroes.html fxB_cardPose)")]
        [Tooltip("Seconds the shove takes to reach full size. This part runs on real time, so a hit-stop holds the card at full shove.")] public float shoveIn = 0.05f;
        [Tooltip("Shove and tilt are multiplied by this when a shield took part of the hit.")] [Range(0, 1)] public float shieldShove = 0.5f;
        [Tooltip("Seconds the white flash fades after its full frames.")] public float flashFade = 0.08f;
        [Tooltip("White amount at the start of the flash fade.")] [Range(0, 1)] public float flashFadeFrom = 0.6f;
        [Tooltip("Seconds a heavy hit's crack stays on the card.")] public float crackLife = 0.4f;
        [Tooltip("Seconds the crack takes to run from the top of the card to the bottom.")] public float crackGrow = 0.08f;
        [Tooltip("Canvas pixels: width of the bright crack line and of its dark edge.")] public Vector2 crackWidth = new Vector2(5, 11);
        public Color crackColour = new Color(1f, 0.89f, 0.85f);
        public Color crackDark = new Color(0.05f, 0.03f, 0.05f, 0.85f);
        public float crackBright = 2.5f;
        [Tooltip("How far the crack zigzags sideways, as a share of the card width.")] public float crackWander = 0.42f;

        [Header("Downed card pose")]
        [Tooltip("Degrees a downed card leans. heroes.html uses 8 on a square card; the tall Unity card would then cover its neighbours' corners.")] public float downTilt = 3;
        [Tooltip("Canvas pixels a downed card drops.")] public float downDrop = 17;
        [Tooltip("Seconds a card takes to fall into the down pose, and to stand up again.")] public float downPoseTime = 0.3f;

        [Header("Match orbs: gems to the hero card")]
        [Tooltip("Off: match hits fly straight from the gems to the boss, as before part 9.")] public bool orbViaCard = true;
        [Tooltip("Seconds after the match before the orbs leave the gems.")] public float orbDelay = 0.03f;
        [Tooltip("Seconds the orbs fly from the gems to the card (heroes.html: 300 ms).")] public float orbToCard = 0.3f;
        [Tooltip("Seconds the bolt flies from the card to the boss (heroes.html: 180 ms).")] public float cardToBoss = 0.18f;
        [Tooltip("Canvas pixels from the card centre where the orbs land (the portrait).")] public Vector2 orbCardOffset = new Vector2(0, -50);
        [Tooltip("Orb size for a match of 3, and of 4.")] public Vector2 orbGemSize = new Vector2(70, 92);
        [Tooltip("Size of the one bright orb five or more gems merge into.")] public float orbMergeSize = 150;
        [Tooltip("Share of the flight spent gathering five or more gems into one orb.")] [Range(0, 1)] public float orbMergeAt = 0.4f;
        public float orbGemBright = 3f;
        public int orbGemTrail = 6;
        [Tooltip("Orb colour for a hero who is down.")] public Color orbDeadColour = new Color(0.53f, 0.58f, 0.67f);

        [Header("Card pulse when the orbs land")]
        [Tooltip("Seconds of the scale bump CardScale reports.")] public float pulseTime = 0.22f;
        [Tooltip("Scale bump for a match of 3, 4 and 5 or more (0.04 = 4%).")] public Vector3 pulseScale = new Vector3(0.04f, 0.06f, 0.08f);
        [Tooltip("Glow size at the landing point for a match of 3, 4 and 5 or more.")] public Vector3 pulseGlowSize = new Vector3(260, 340, 440);
        public float pulseGlowLife = 0.24f, pulseGlowBright = 3f;
        [Tooltip("Seconds of card border glow on landing.")] public float pulseBorder = 0.35f;
        [Tooltip("Seconds the outline ring takes to grow off a card (matches of 4 and up).")] public float pulseRingLife = 0.32f;
        [Tooltip("Canvas pixels the outline ring grows past the card edge.")] public float pulseRingGrow = 46;
        [Tooltip("Canvas pixels wide the outline ring is.")] public float pulseRingWidth = 9;
        public float pulseRingBright = 2.5f;
        [Tooltip("Seconds of white flare over the card for matches of 5 and up.")] public float pulseFlareLife = 0.42f;
        [Tooltip("White amount at the start of the flare.")] [Range(0, 1)] public float pulseFlareFrom = 0.5f;

        [Header("Chain feel (heroes.html fxC_chain)")]
        [Tooltip("Shake tier for chain 2 and 3, and for chain 4 and up.")] public Vector2Int chainShake = new Vector2Int(1, 2);
        [Tooltip("Chain step from which the chain also hit-stops H1.")] public int chainStopFrom = 4;

        [Header("Hit timing")]
        [Tooltip("Seconds between neighbouring cards when a sweep hits the team.")] public float sweepStagger = 0.045f;
        [Tooltip("Seconds the team bars wait after a sweep or drain lands, and after a single hit.")] public Vector2 holdAfter = new Vector2(0.25f, 0.05f);
        [Tooltip("Seconds a hit on a card that is not the target lands later (guard).")] public float guardLag = 0.05f;
        [Tooltip("Seconds after the attack lands that a cutscene still counts the beat as busy.")] public float beatFollow = 0.15f;

        [Header("Boss hit orb")]
        public float orbTravel = 0.32f;
        public Vector2 orbJitterX = new Vector2(-80, 80), orbJitterY = new Vector2(-40, 60);
        public float orbWidth = 50, orbWidthStep = 10, orbArc = 160, orbBright = 3f;
        public float orbGlowBig = 320, orbGlowSmall = 200, orbGlowLife = 0.2f, orbGlowBright = 3f;
        public int orbSparksBig = 24, orbSparksSmall = 10;
        public int bigShake = 2;
        [Tooltip("Sideways spread of a hit number that has no match orb, canvas pixels each way.")] public float plainJitter = 60;

        [Header("Frost")]
        [Tooltip("Seconds after the attack lands before the first crystal lands.")] public float frostLead = 0.12f;
        [Tooltip("Seconds between crystals.")] public float frostStep = 0.06f;

        [Header("Guard, ready, revive and other card rings")]
        public float guardGlow = 0.6f, guardRingFrom = 30, guardRingTo = 160, guardRingLife = 0.3f, guardRingBright = 2.5f;
        public Color teamupColour = new Color(1f, 0.89f, 0.48f);
        public float teamupFlash = 0.22f, teamupFlashLife = 0.12f, teamupRingFrom = 40, teamupRingTo = 230, teamupRingLife = 0.6f, teamupRingBright = 2.5f;
        public float readyGlow = 0.8f, readyRingFrom = 60, readyRingTo = 190, readyRingLife = 0.4f, readyRingBright = 2.5f;
        public float unhushRingFrom = 40, unhushRingTo = 190, unhushRingLife = 0.5f, unhushRingBright = 2.5f;
        public float placesRingFrom = 40, placesRingTo = 200, placesRingLife = 0.5f, placesRingBright = 2.2f;
        public float reviveRingFrom = 40, reviveRingTo = 260, reviveRingLife = 0.5f, reviveRingBright = 3f;
        public int reviveEmbers = 24;

        [Header("Hero goes down")]
        public float downDelay = 0.05f;
        public Color downSmoke = new Color(0.2f, 0.2f, 0.24f, 0.8f);
        public Color downRing = new Color(0.6f, 0.6f, 0.65f);
        public float downRingFrom = 40, downRingTo = 220, downRingLife = 0.4f, downRingBright = 1.2f;
        public Color downFrame = new Color(0.05f, 0.04f, 0.08f);
        public int downStop = 4, downShake = 4;

        [Header("Ban lifted")]
        public Vector2 unbanAt = new Vector2(540, 1500);
        public float unbanRingFrom = 80, unbanRingTo = 620, unbanRingLife = 0.5f, unbanRingBright = 2.2f;
        public float unbanGlowSize = 900, unbanGlowLife = 0.4f, unbanGlowBright = 1.2f;

        [Header("Rush band")]
        public Color rushColour = new Color(1f, 0.5f, 0.3f);
        public int rushShake = 3;
        [Tooltip("Canvas pixels above the card centre.")] public float rushLift = 60;
        public Vector2 rushSize = new Vector2(700, 260);
        public float rushFromX = -300, rushToX = 1380, rushBright = 2.5f, rushLife = 0.25f;

        [Header("Next boss")]
        public float nextFlash = 0.3f, nextFlashLife = 0.3f;
        public Color nextRing = new Color(0.435f, 0.88f, 0.54f);
        public float nextRingFrom = 40, nextRingTo = 220, nextRingLife = 0.8f, nextRingBright = 2.2f;

        [Header("Loss")]
        [Tooltip("Seconds after the killing hit before the screen drains to grey even if the beat is still busy.")] public float lossFailsafe = 2.5f;
        public float lossDrain = 0.6f;

        [Header("Piece placement")]
        [Tooltip("Seconds a placed piece flies before it settles.")] public float placeBeat = 0.22f;
    }
}
