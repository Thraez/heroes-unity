using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>The Rime Warden's ice wall on the board (Boss/IceWall.cs, Lab 'icewall'). Sizes are canvas pixels.</summary>
    public sealed class IceWallTuning : TuningAsset
    {
        [Header("The wall")]
        [Tooltip("Width of one piece of wall; a square is 200 wide, so neighbours overlap a little.")] public float piece = 260;
        [Tooltip("Colour over the painted ice at rest, and while a chain from another swap runs.")] public Color rest = Color.white, dark = new Color(0.40f, 0.46f, 0.62f, 1f);
        [Tooltip("Colour of its light.")] public Color light = new Color(0.45f, 0.92f, 1f);
        [Tooltip("How brightly it glows from inside at rest and while a chain from a swap across it runs.")] public Vector2 glow = new Vector2(0.16f, 0.8f);
        [Tooltip("Seconds from dark to lit.")] public float lightTime = 0.12f;
        [Tooltip("Size, gap and rim distance of the three marks at its end that count the layers.")] public Vector3 pips = new Vector3(24, 34, 20);

        [Header("Rising")]
        [Tooltip("Seconds after Whiteout starts to charge that the boss swings, and from the swing to the wall.")] public Vector2 gesture = new Vector2(0.15f, 0.45f);
        [Tooltip("Frames a second of the rise.")] public float riseFps = 18;
        [Tooltip("Seconds between neighbouring pieces, rising and breaking.")] public float riseStep = 0.06f, breakStep = 0.035f;
        [Tooltip("Seconds the two arrows at every crossing stay after it rose.")] public float arrows = 2.2f;

        [Header("Cracking")]
        [Tooltip("Seconds the light of a matched gem takes to reach the wall.")] public float strike = 0.11f;
        [Tooltip("Frames a second of a layer that goes, and of the last one.")] public Vector2 breakFps = new Vector2(20, 17);
        [Tooltip("Shake and freeze strength of the first, second and last layer, and of the last when one chain broke all three.")]
        public Vector2Int[] loud = { new Vector2Int(1, 0), new Vector2Int(2, 1), new Vector2Int(3, 2), new Vector2Int(4, 3) };
        [Tooltip("Flying shards of the same four.")] public int[] shards = { 8, 14, 24, 40 };
        [Tooltip("Seconds from the last layer to the boss breaking, so the wall is seen to go first.")] public float bossBreaksAfter = 0.34f;

        [Tooltip("Seconds the word SMASHED! stands when one chain broke all three. The boss breaks when it is gone.")] public float smashed = 0.7f;

        [Header("Whiteout lands")]
        [Tooltip("Seconds its pieces fly to the target.")] public float fly = 0.3f;
        [Tooltip("Pieces that fly: at least, and more for each layer left.")] public Vector2Int flying = new Vector2Int(5, 4);
        [Tooltip("Width of the burst on the target: at least, and more for each layer left.")] public Vector2 burst = new Vector2(300, 90);

        [Tooltip("Every length is multiplied by this with Fast effects.")] public float fast = 0.6f;
    }
}
