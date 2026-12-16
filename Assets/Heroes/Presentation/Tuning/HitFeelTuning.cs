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

        public float Duration(float seconds) => CutsceneDirector.FastMode ? seconds * fastDuration : seconds;
    }
}
