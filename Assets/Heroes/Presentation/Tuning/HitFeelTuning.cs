using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Canvas pixels, degrees and seconds for the four optional hit feel tests.</summary>
    public sealed class HitFeelTuning : TuningAsset
    {
        [Range(0.1f, 1f)] public float fastDuration = 0.65f;

        [Header("Boss bend")]
        public Vector2 bendPixels = new Vector2(25f, 40f);
        public Vector2 bendDegrees = new Vector2(2f, 4f);
        public Vector2 bendDamageShare = new Vector2(0.025f, 0.15f);
        public float bendReturn = 0.2f;
        public float bendShake = 3f;
        public float bendShakeCycles = 2f;
        public float bendOvershoot = 1.15f;
        public float bendRimSize = 185f;
        public float bendRimAlpha = 0.75f;
        public float bendRimLife = 0.18f;

        [Header("One bright blast")]
        [Min(2)] public int starFromLink = 3;
        public float starFade = 0.12f;
        [Range(0f, 1f)] public float starOldAlpha = 0.33f;
        public float starLife = 0.26f;
        public float starTailLife = 0.38f;
        public float starSize = 168f;
        public float starBright = 1.8f;
        public float starRingFrom = 58f;
        public float starRingTo = 155f;
        public float starRingStep = 22f;
        public float starRingMax = 420f;
        public float starRingBright = 1.4f;
        [Tooltip("Readable chains: the ring of the newest blast is a thin one, this bright and this big against the plain one.")] public float chainRingBright = 0.8f;
        [Range(0f, 1f)] public float chainRingSize = 0.8f;
        public float starTrackingWindow = 1.5f;
        public float starSmallRing = 0.64f;
        public float starSmallBits = 0.35f;
        public int starSmallParticleCap = 24;
        public float starSmallAlpha = 0.5f;

        [Header("Next special")]
        public float nextLightSeconds = 0.3f;
        [Tooltip("Readable chains: the spark that runs to the next special, play pixels.")] public Vector2 chainSparkSize = new Vector2(170, 46);
        [Tooltip("Readable chains: longest flight of the spark, and the time the lit special keeps before it fires, seconds.")] public float chainSparkMax = 0.17f;
        public float chainSparkHold = 0.11f;
        [Tooltip("Readable chains: how bright the next special's own rim stays under the new one. The plain next-light look dims it.")] public float chainOldRimShare = 1f;
        public float nextLightGrace = 8f;   // the rim ends when the special fires; this is only the longest it may wait, under a cutscene
        public float nextRimSize = 176f;
        public float nextRimBright = 1.55f;
        public float nextRimAlpha = 0.85f;
        public float nextSqueeze = 0.85f;
        public float nextOldRimShare = 0.25f;

        [Header("Boss endings")]
        public float stunSeconds = 0.6f;
        public float stunDegrees = 8f;
        public float stunSwayCycles = 1.65f;
        public float stunSwayPixels = 16f;
        public float stunRimSize = 130f;
        public float cancelSeconds = 0.72f;
        public float cancelPoseFraction = 0.65f;
        public float cancelDrop = 42f;
        public float cancelTurn = 5f;
        public float cancelRimSize = 148f;
        public float endingRimAlpha = 0.8f;
        public float endingRimBright = 1.3f;
        public float materialGravity = 920f;
        public Vector2 materialSpeed = new Vector2(90f, 290f);
        public Vector2 materialSize = new Vector2(18f, 52f);
        public float materialSpin = 270f;
        public int barkCount = 18;
        public int dustCount = 9;
        public float barkStartWidth = 72f;
        public float barkTravel = 235f;
        public float barkFall = 200f;
        public float barkAngle = -74f;
        public float barkArc = 41f;
        public float barkDustWidth = 260f;
        public float barkDustDelay = 0.35f;
        public float rimeLine = 300f;
        public float rimeLineWidth = 26f;
        public int rimeSegments = 5;
        public float rimeFragmentDrop = 230f;
        public float rimeFragmentSide = 45f;
        public float rimeFragmentTurn = 41f;
        public float rimeSheetSize = 320f;
        public float rimeSheetDelay = 0.16f;
        public Vector2 latchBodySize = new Vector2(160f, 138f);
        public float latchShackleSize = 138f;
        public float latchOpening = 60f;
        public float latchTurn = 60f;
        public float latchDrop = 190f;
        public int mothCountPerSide = 14;
        public float mothGap = 48f;
        public float mothArc = 28f;
        public float mothSize = 44f;
        public Vector2 mothSpeed = new Vector2(150f, 470f);

        public float defeatSeconds = 1.25f;
        public float defeatReel = 0.32f;
        public float defeatFloorShare = 0.4f;
        public float defeatRimSize = 270f;
        public float defeatEchoSize = 410f;
        public float defeatRingStart = 90f;
        public float defeatRingEnd = 310f;
        public float defeatDrop = 142f;
        public float defeatTilt = 13f;
        public int defeatBits = 20;
        public float defeatLift = -150f;
        public float defeatSpin = 160f;

        public float Duration(float seconds) => CutsceneDirector.FastMode ? seconds * fastDuration : seconds;
    }
}
