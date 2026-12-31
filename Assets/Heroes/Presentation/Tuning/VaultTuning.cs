using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of The Sealed Vault (Boss/SealedVault.cs and BoardFx.Vault.cs). Points on the door are pixels of the 1024 px painting from its top left.</summary>
    public sealed class VaultTuning : TuningAsset
    {
        [Header("The door")]
        [Tooltip("Width it is drawn at, body pixels, and its middle.")] public float door = 640;
        public Vector2 doorAt = new Vector2(0, -10);
        [Tooltip("Middle of the five sockets, across, and the row they stand in.")] public float[] sockets = { 203, 358, 511, 664, 818 };
        public float socketRow = 516;
        [Tooltip("Width of a lock, in pixels of the painting.")] public float lockSize = 142;
        [Tooltip("How bright the keyhole of the next lock gets as its squares go, 0 to 1.")] public float keyhole = 0.7f;
        [Tooltip("A lock opens this long after its last square is cleared, so its light can arrive; it swells by this much and settles in this time.")] public Vector3 open = new Vector3(0.34f, 0.5f, 0.35f);
        [Tooltip("Width of the burst on a lock, of the light when the door opens, and of the glow in the open door.")] public Vector3 burst = new Vector3(380, 1050, 900);
        [Tooltip("Where a lock's line is said, from the middle of the door.")] public Vector2 say = new Vector2(0, 130);
        [Tooltip("The door waits this long after the last lock before it opens.")] public float doorWait = 0.8f;

        [Header("The place, for Free play")]
        public Vector2 bgSize = new Vector2(1080, 1140);
        public Vector2 bgOffset = new Vector2(0, -103);

        [Header("Marked squares")]
        [Tooltip("The frame round a square, and the light in it at rest and at its brightest.")] public float frame = 196;
        public Vector2 light = new Vector2(0.05f, 0.13f);
        public Color gold = new Color(1f, 0.76f, 0.28f), sand = new Color(0.36f, 0.86f, 1f);
        [Tooltip("Beats a second, and on the last move.")] public Vector2 beat = new Vector2(0.7f, 2.2f);
        [Tooltip("New squares come one after another, this far apart, after this wait.")] public Vector2 deal = new Vector2(0.035f, 0.3f);
        [Tooltip("The count on the hourglass squares: letter size, and its place in the square.")] public float sandText = 60;
        public Vector2 sandAt = new Vector2(48, -52);
        [Tooltip("Size of the light that flies from a cleared square, and its time.")] public Vector2 mote = new Vector2(46, 0.32f);
    }
}
