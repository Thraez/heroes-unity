using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>The Cinder Swarm loose over the board (Boss/LureFx.cs, Lab 'lure'). Sizes are canvas pixels.</summary>
    public sealed class LureTuning : TuningAsset
    {
        [Header("The squares")]
        [Tooltip("Width of the pictures of fire and water; a square is 200 wide.")] public float square = 260;
        [Tooltip("Frames a second of fire and water.")] public float fps = 12;
        [Tooltip("Colour over the painted fire and water.")] public Color fire = new Color(0.94f, 0.90f, 0.88f), water = new Color(0.90f, 0.95f, 1f);
        [Tooltip("Seconds a fire takes to catch and to go out.")] public Vector2 burn = new Vector2(0.28f, 0.22f);

        [Header("The swarm")]
        [Tooltip("How many moths.")] public int moths = 14;
        [Tooltip("Smallest and largest moth, wing to wing.")] public Vector2 size = new Vector2(82, 126);
        [Tooltip("How far from the middle of the square they circle, nearest and farthest.")] public Vector2 orbit = new Vector2(88, 112);
        [Tooltip("Turns a second round the square, slowest and fastest.")] public Vector2 turns = new Vector2(0.28f, 0.55f);
        [Tooltip("How closely a moth follows its place in the swarm, slowest and fastest. Slow ones make the tail of a flight.")] public Vector2 follow = new Vector2(9, 26);
        [Tooltip("Colour of its light.")] public Color light = new Color(1f, 0.52f, 0.14f);
        [Tooltip("Strength of the outline of fire round each moth.")] public float glow = 1f;
        [Tooltip("How bright the painted moths are, and their outline.")] public Vector2 bright = new Vector2(1.9f, 1.9f);
        [Tooltip("Colour over the painted moths: hot, or they read as dry leaves.")] public Color tint = new Color(1f, 0.62f, 0.34f);
        [Tooltip("The hot ground under the gem it circles: colour and strength.")] public Color heat = new Color(0.95f, 0.24f, 0.03f, 0.6f);

        [Header("Coming down")]
        [Tooltip("Seconds after Wildfire starts to charge that the water opens, and from there to the first moth leaving the boss.")] public Vector2 open = new Vector2(0.1f, 0.35f);
        [Tooltip("Seconds between the first and the last moth, and of one moth's flight.")] public Vector2 dive = new Vector2(0.45f, 0.5f);

        [Header("Following a swap")]
        [Tooltip("Seconds of the flight to the next square.")] public float fly = 0.34f;
        [Tooltip("How many moths dart all the way to the swapped gems, and the seconds they stay before they turn back.")] public Vector2 scouts = new Vector2(4, 0.5f);
        [Tooltip("Pixels between the arrows from the swarm to the swap, and the seconds each one shows.")] public Vector2 arrows = new Vector2(74, 0.5f);
        [Tooltip("Pixels it leans toward its next square while a swap is held.")] public float lean = 46;

        [Header("Drowning")]
        [Tooltip("Seconds of the flight into the water, and that the moths take to go under.")] public Vector2 sink = new Vector2(0.28f, 0.34f);
        [Tooltip("Width of the splash.")] public float splash = 560;
        [Tooltip("Pixels a second the wave runs over the board, putting out the fires.")] public float wave = 1500;
        [Tooltip("Seconds the word DROWNED! stands. The boss breaks when it is gone.")] public float word = 0.65f;
        [Tooltip("Shake and freeze strength of the splash. The boss breaking after it is the louder one.")] public Vector2Int loud = new Vector2Int(3, 2);

        [Header("Wildfire lands")]
        [Tooltip("Seconds the fire takes from one row to the next as it runs up a column.")] public float climb = 0.035f;
        [Tooltip("Width of the flames that run up.")] public float flames = 360;

        [Tooltip("Every length is multiplied by this with Fast effects.")] public float fast = 0.6f;
    }
}
