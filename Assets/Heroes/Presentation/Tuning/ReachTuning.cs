using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Special gems that touch reach for each other (switch fuselink, BoardFx.Reach.cs): the lean and the arc of light.
    /// Sizes in canvas px, times in seconds.</summary>
    public sealed class ReachTuning : TuningAsset
    {
        [Header("Lean")]
        [Tooltip("How far a gem leans toward the other one, at rest and at the top of its breath.")] public Vector2 lean = new Vector2(2.5f, 9f);
        [Tooltip("Breaths per second. A second, slower beat runs over it so no two breaths are alike.")] public float breath = 0.42f;
        [Tooltip("The fastest a gem moves into or out of its lean, px per second.")] public float leanSpeed = 45;

        [Header("Coming and going")]
        [Tooltip("The board has been still this long before the arcs come back.")] public float restDelay = 0.12f;
        public float fadeIn = 0.45f;
        [Tooltip("The arcs are gone this fast when something on the board moves.")] public float fadeOut = 0.12f;

        [Header("Arc")]
        [Tooltip("How far from the middle of each gem the arc starts.")] public float anchor = 56;
        [Tooltip("The ends wander this many degrees round the gem.")] public float anchorDrift = 24;
        [Tooltip("Thickness of the two threads, one in the colour of each gem.")] public float width = 8f;
        [Tooltip("Thickness of the soft light round each thread.")] public float haze = 46;
        [Tooltip("How far the whole arc bows to one side and back.")] public float bow = 30;
        [Tooltip("Small kinks that run through the arc.")] public float crackle = 10;
        [Tooltip("How fast the bow wanders and how fast the kinks run.")] public Vector2 speed = new Vector2(0.7f, 2.4f);
        [Tooltip("Now and then the arc lets go of its shape and finds a new one: seconds between two (uneven), and how long it takes.")] public Vector2 hop = new Vector2(0.8f, 0.13f);
        [Tooltip("What is left of the thickness in the middle when the gems breathe out.")] [Range(0, 1)] public float thinMiddle = 0.45f;
        [Tooltip("How pale the thread is: 0 the gem's own colour, 1 its light colour.")] [Range(0, 1)] public float pale = 0.12f;
        [Range(0, 1)] public float alpha = 1f;
        [Range(0, 1)] public float hazeAlpha = 0.3f;
        public float bright = 1.25f;

        [Header("Reduced motion")]
        [Tooltip("Strength of the still arc.")] [Range(0, 1)] public float calmAlpha = 0.5f;
    }
}
