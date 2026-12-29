using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// How a boss takes a plain match (Boss/BossView.PlainHit.cs): a little for a three, more for a four, most for a five, and
    /// always less than a special or a spell. Numbers with four parts are for a match
    /// of 3, of 4, of 5 and more, and for a match that sets off a special.
    /// </summary>
    public sealed class PlainHitTuning : TuningAsset
    {
        [Header("Every boss")]
        [Tooltip("Share of the boss's own motion below for a match of 3, 4, 5 and more, and a special.")] public Vector4 weight = new Vector4(0.6f, 0.8f, 1f, 1.3f);
        [Tooltip("White flash, as a share of BossStageTuning.flashSmall.")] public Vector4 flash = new Vector4(1f, 1.3f, 1.6f, 2f);
        [Tooltip("Size of the hit where the shot lands. A heavy hit has ElementFxTuning.orbHeavy.")] public Vector4 impact = new Vector4(1f, 1.1f, 1.2f, 1.3f);
        [Tooltip("Sparks of that hit, as a share of HeroesFxTuning.orbSparksSmall.")] public Vector4 sparks = new Vector4(0.6f, 0.8f, 1.1f, 1.5f);
        [Tooltip("How fast the quickest of those sparks fly, pixels a second; the slowest go six tenths as fast.")] public Vector4 sparkSpeed = new Vector4(700, 780, 860, 940);
        [Tooltip("The same for a heavy hit.")] public float sparkSpeedBig = 1100;
        [Tooltip("Smallest and largest spark, pixels, and the shortest and longest it lives, seconds.")] public Vector4 sparkLook = new Vector4(14, 24, 0.24f, 0.38f);
        [Tooltip("They start this far around the place, pixels: any closer and the painted hit covers them.")] public float sparkFrom = 75;
        [Tooltip("Seconds in which a hit takes over from the motion of the hit before it.")] public float blend = 0.05f;
        [Tooltip("Share of the motion left while a painted pose shows: while he strikes, and while he only holds it (ready to strike, dazed).")] public Vector2 posed = new Vector2(0.2f, 0.75f);
        [Tooltip("Share of the motion and the chips with Reduced motion. Nothing swings or shakes then: one small lean.")] public float calm = 0.4f;
        [Tooltip("How much quicker the motion runs with Fast effects.")] public float fast = 1.35f;

        [Header("Hollow Colossus: heavy. He is pushed down and back, stays there, and comes up slowly")]
        [Tooltip("Pixels aside and down.")] public Vector2 heavyPush = new Vector2(14, 12);
        [Tooltip("Squash and degrees.")] public Vector2 heavyGive = new Vector2(0.045f, 2.2f);
        [Tooltip("Seconds in, held, out.")] public Vector3 heavyTime = new Vector3(0.05f, 0.07f, 0.42f);
        [Tooltip("Chips of bark (a big hit throws 10).")] public Vector4 bark = new Vector4(2, 3, 5, 7);

        [Header("Rime Warden: he rings like struck ice")]
        [Tooltip("Degrees and pixels of the first swing.")] public Vector2 ringSwing = new Vector2(2.7f, 17);
        [Tooltip("Swings a second, and how fast they die away.")] public Vector2 ringBeat = new Vector2(7, 6);
        [Tooltip("Chips of ice (a big hit throws 8).")] public Vector4 ice = new Vector4(2, 3, 5, 7);

        [Header("Veil Tyrant: the robe swings under a still crown")]
        [Tooltip("Degrees of the first swing.")] public float swayDegrees = 3.7f;
        [Tooltip("How much wider the robe flares at the end of a swing.")] public float swayFlare = 0.04f;
        [Tooltip("Swings a second, and how fast they die away.")] public Vector2 swayBeat = new Vector2(1.5f, 3.2f);
        [Tooltip("How still the crown stays, 0 to 1.")] [Range(0, 1)] public float swayCrown = 1f;

        [Header("Cinder Swarm: moths fly out and gather again")]
        [Tooltip("Moths that fly out, of 34.")] public Vector4 moths = new Vector4(6, 11, 17, 24);
        [Tooltip("How far out, pixels.")] public Vector4 mothReach = new Vector4(150, 190, 230, 270);
        [Tooltip("Seconds until they turn, and until they are back.")] public Vector2 mothTime = new Vector2(0.16f, 0.5f);
        [Tooltip("How much the cloud opens as they leave; it draws together a little after.")] public float cloudOpen = 0.07f;

        /// <summary>The size to pass for a match that sets off a special.</summary>
        public const int Special = 99;
        public static float Of(Vector4 v, int n) => n >= Special ? v.w : n >= 5 ? v.z : n == 4 ? v.y : v.x;
    }
}
