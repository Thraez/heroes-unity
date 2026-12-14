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
        [Tooltip("Seconds the shove takes to settle.")] public float shoveTime = 0.18f;
        [Tooltip("Degrees a card tilts on a heavy hit.")] public float tiltDeg = 4;
        [Tooltip("Seconds of white flash for a normal and a heavy hit (light hits do not flash).")] public Vector2 flashTime = new Vector2(1 / 60f, 2 / 60f);
        [Tooltip("Seconds of red tint for a light, normal and heavy hit.")] public Vector3 tintTime = new Vector3(0.12f, 0.2f, 0.3f);
        [Tooltip("Shards thrown for a normal and a heavy hit.")] public Vector2Int shards = new Vector2Int(12, 20);
        [Tooltip("How far the shard colour leans to white (0 to 1).")] public float shardWhite = 0.4f;
        public float shardArc = 160;
        [Tooltip("Glow size for a normal and a heavy hit.")] public Vector2 hitGlowSize = new Vector2(260, 380);
        public float hitGlowWhite = 0.5f, hitGlowLife = 0.18f, hitGlowBright = 2.5f;
        [Tooltip("Seconds of border glow that read as full.")] public float borderGlowFull = 0.5f;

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
