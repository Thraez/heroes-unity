using UnityEngine;

namespace Heroes.VFX
{
    /// <summary>
    /// Effect tuning: shake and hit-stop tiers, bloom and post values, particle caps. Distances are canvas pixels on the
    /// 1080 x 2400 design (about 2.9 times the 375 px prototype numbers in docs/vfx-spec.md). Tune the asset, not the code.
    /// </summary>
    [CreateAssetMenu(menuName = "Heroes/Fx Feel", fileName = "FxFeel")]
    public sealed class FxFeel : ScriptableObject
    {
        [Header("Shake (canvas px), tiers S0 to S6")]
        public float[] shake = { 0f, 9f, 14f, 26f, 35f, 46f, 52f };
        [Tooltip("Shake decay, canvas px per second.")] public float shakeDecay = 115f;
        [Tooltip("Frames a directional shake leans along its push before going random.")] public int shakeLeanFrames = 2;
        [Tooltip("Share of the shake used while it leans along its push (heroes.html: 60%).")] [Range(0, 1)] public float shakeLean = 0.6f;

        [Header("Hit-stop (seconds), tiers H0 to H5")]
        public float[] hitStop = { 0f, 0.033f, 0.06f, 0.09f, 0.12f, 0.14f };

        [Header("Camera punch")]
        [Tooltip("Zoom added by a punch, as a fraction (0.06 = 6% closer).")] public float punchZoom = 0.06f;
        [Tooltip("Seconds the punch takes to go in.")] public float punchIn = 0.06f;
        [Tooltip("Seconds the punch takes to come back.")] public float punchOut = 0.22f;

        [Header("Post")]
        [Tooltip("Bloom intensity at rest.")] public float bloomBase = 0.9f;
        [Tooltip("Bloom threshold. Above 1 keeps plain white UI from glowing; HDR effects go well past it.")] public float bloomThreshold = 1.05f;
        [Tooltip("Bloom scatter.")] [Range(0, 1)] public float bloomScatter = 0.72f;
        [Tooltip("Bloom intensity added at an ability impact.")] public float bloomImpact = 2.2f;
        [Tooltip("Seconds a bloom pulse takes to fade.")] public float bloomFade = 0.35f;
        [Tooltip("Chromatic aberration peak at an impact.")] public float chromaImpact = 0.6f;
        [Tooltip("Seconds the chromatic split takes to fade.")] public float chromaFade = 0.12f;
        [Tooltip("Vignette while a cutscene runs.")] public float cineVignette = 0.42f;

        [Header("Flashes")]
        [Tooltip("Most full-screen flashes per second (photosensitivity cap).")] public int flashesPerSecond = 3;
        [Tooltip("Seconds a colour flash takes to fade.")] public float flashFade = 0.12f;

        [Header("Budget")]
        [Tooltip("Most particle systems alive at once; the oldest one-shot is cut when a new one would pass it.")] public int maxSystems = 48;
        [Tooltip("Multiplier on every particle count (low mode can set 0.5).")] public float particleScale = 1f;
        [Tooltip("Reduced motion: no shake, no punch, no slow-mo.")] public bool reducedMotion = false;
    }
}
