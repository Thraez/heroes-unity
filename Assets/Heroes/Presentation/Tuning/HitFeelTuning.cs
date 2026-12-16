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
        public float starSize = 168f;
        public float starBright = 1.8f;
        public float starRingFrom = 58f;
        public float starRingTo = 155f;
        public float starRingStep = 22f;
        public float starRingMax = 420f;
        public float starRingBright = 1.4f;
        public float starTrackingWindow = 1.5f;
        public float starSmallRing = 0.64f;
        public float starSmallBits = 0.35f;
        public float starSmallAlpha = 0.5f;

        [Header("Next special")]
        public float nextLightSeconds = 0.3f;
        public float nextLightGrace = 0.06f;
        public float nextRimSize = 176f;
        public float nextRimBright = 1.55f;
        public float nextRimAlpha = 0.85f;
        public float nextSqueeze = 0.85f;
        public float nextOldRimShare = 0.25f;

        public float Duration(float seconds) => CutsceneDirector.FastMode ? seconds * fastDuration : seconds;
    }
}
