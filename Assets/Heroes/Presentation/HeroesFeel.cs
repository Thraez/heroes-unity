using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Game-feel numbers for the Heroes scene. Tune the asset, not the code.</summary>
    [CreateAssetMenu(menuName = "Heroes/Feel", fileName = "HeroesFeel")]
    public sealed class HeroesFeel : ScriptableObject
    {
        [Tooltip("Seconds a matched cell flashes.")] public float flashTime = 0.35f;
        [Tooltip("Seconds the ability / boss banner stays up.")] public float bannerTime = 1.2f;
        [Tooltip("Seconds a hero card flashes red when hurt.")] public float hurtFlashTime = 0.4f;
        [Tooltip("Seconds a floating number lives.")] public float floatTime = 0.9f;
        [Tooltip("Floating number rise speed, canvas pixels per second.")] public float floatSpeed = 140f;
        [Tooltip("Font size of a floating damage number.")] public float floatSize = 64f;
        [Tooltip("Font size multiplier for a big hit.")] public float bigHitScale = 1.5f;
        [Tooltip("Screen pixels a drag must travel before it counts as a swap.")] public float dragThreshold = 40f;
        [Tooltip("Longest frame time fed to the rules, so a hitch cannot skip a cutscene.")] public float maxStep = 0.1f;
    }
}
