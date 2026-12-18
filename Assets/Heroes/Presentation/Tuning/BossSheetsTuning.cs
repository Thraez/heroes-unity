using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Where the flipbook sheets play in the bosses' attacks and deaths (Boss/BossSheets.cs). Sizes are canvas
    /// pixels. Each look is size, seconds and light; brightness stays near 1 so nothing turns white.</summary>
    public sealed class BossSheetsTuning : TuningAsset
    {
        [Tooltip("Every length is multiplied by this with Fast effects.")] public float fast = 0.7f;

        [Tooltip("Seconds a slash or bolt waits after the hit, so the white impact frame does not swallow it.")] public float afterImpact = 0.1f;

        [Header("Every boss")]
        public Vector3 death = new Vector3(820, 0.95f, 1.15f);
        [Tooltip("Seconds after the death starts, so the burst follows the impact frame.")] public float deathDelay = 0.1f;
        [Tooltip("The boss's own burst on a mega break, when flip-counter-break is missing: width, seconds, light.")] public Vector3 megaBreak = new Vector3(620, 0.6f, 1f);
        [Tooltip("The shell that cracks and bursts on a mega break (flip-counter-break), in the boss's accent: width, seconds, light.")] public Vector3 counterBreak = new Vector3(760, 0.9f, 1.2f);
        [Tooltip("The swirl behind a boss that charges its big attack: size at the start, size when full, light.")] public Vector3 charge = new Vector3(380, 760, 0.9f);
        [Tooltip("How strong the swirl is at the start and when full.")] public Vector2 chargeAlpha = new Vector2(0.12f, 0.45f);
        [Tooltip("The charge that draws in and snaps on the big attack (flip-gather), behind the boss: width, the frame it snaps on, light.")] public Vector3 gather = new Vector3(600, 19, 1f);

        [Header("Hollow Colossus")]
        [Tooltip("Roots that burst from the ledge where the fist lands.")] public Vector3 roots = new Vector3(430, 0.8f, 1f);
        public float rootsMega = 1.35f;
        [Tooltip("From the feet to the middle of the sheet, as a share of its size.")] public float rootsLift = 0.3f;

        [Header("Rime Warden")]
        public Vector3 frostMega = new Vector3(620, 0.6f, 1f);
        public Vector3 slash = new Vector3(520, 0.45f, 1.1f);
        public float slashTurn = 35f;
        public Color slashTint = new Color(0.62f, 0.86f, 1f, 0.9f);

        [Header("Veil Tyrant")]
        public Vector3 bolt = new Vector3(820, 0.6f, 1.2f);
        [Tooltip("From the hero's feet to the middle of the bolt, as a share of its height.")] public float boltLift = 0.42f;
        public Color boltTint = new Color(1f, 0.8f, 0.36f, 0.95f);

        [Header("Cinder Swarm")]
        public Vector3 wildfire = new Vector3(760, 0.8f, 0.9f);
        public float wildfireLift = 130;
    }
}
