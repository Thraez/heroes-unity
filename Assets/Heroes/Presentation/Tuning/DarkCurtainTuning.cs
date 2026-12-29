using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>The Veil Tyrant's dark curtains on the board (Boss/DarkCurtain.cs, Lab 'curtain'). Sizes are canvas pixels.</summary>
    public sealed class DarkCurtainTuning : TuningAsset
    {
        [Header("The cloth")]
        [Tooltip("Width of a curtain; a square is 200 wide.")] public float width = 236;
        [Tooltip("How far the cloth is moved down, so it stays clear of the ability names over the board.")] public float down = 36;
        [Tooltip("The cloth's height, as a part of the picture's own.")] public float tall = 0.97f;
        [Tooltip("How dark the squares behind it are.")] public float shade = 0.10f;
        [Tooltip("Frames a second: falling open, swaying, tearing down.")] public Vector3 fps = new Vector3(15, 7, 13);
        [Tooltip("Seconds after Void Verdict starts to charge that the first curtain falls, and between the two.")] public Vector2 start = new Vector2(0.35f, 0.18f);

        [Header("The heroes behind it")]
        [Tooltip("Colour of a hero's face in the dark.")] public Color silhouette = new Color(0.05f, 0.015f, 0.07f);
        [Tooltip("Colour of the eyes.")] public Color eyes = new Color(0.93f, 0.95f, 1f);
        [Tooltip("Distance between the eyes, height over the middle of the piece, and size of one.")] public Vector2 eyeAt = new Vector2(23, 6), eyeSize = new Vector2(36, 17);
        [Tooltip("Size of the ring in the gem's colour round a hidden hero.")] public float ring = 188;
        [Tooltip("Size of the arrows out, and how far from the hero they stand.")] public Vector2 arrow = new Vector2(58, 96);

        [Header("Coming out")]
        [Tooltip("Seconds the light takes from the hero's gem to the hero.")] public float fly = 0.32f;
        [Tooltip("How far the cloth is thrown aside, and for how long.")] public Vector2 swing = new Vector2(30, 0.6f);

        [Header("The Tyrant")]
        [Tooltip("How much of him is seen while he hides.")] public float ghost = 0.13f;
        [Tooltip("Where his eyes are from the middle of his stage, the distance between them, and their size.")] public Vector2 bossEyes = new Vector2(0, 12); public float bossEyeGap = 52; public Vector2 bossEyeSize = new Vector2(78, 32);
        [Tooltip("Seconds from the last hero coming out to the boss breaking: the curtains are seen to tear first.")] public float bossBreaksAfter = 0.42f;
        [Tooltip("Every length is multiplied by this with Fast effects.")] public float fast = 0.6f;
    }
}
