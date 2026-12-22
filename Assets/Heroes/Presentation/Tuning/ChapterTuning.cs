using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The chapter page (Screens/ChapterScreen.cs): the path of fights, the card of the chosen fight, and the one line a
    /// fight shows when its new thing first appears (Screens/TutorialCoach.cs). Sizes are canvas pixels of the 1080 x 2400 design.
    /// </summary>
    public sealed class ChapterTuning : TuningAsset
    {
        static Color H(int rgb, float a = 1f) { var c = (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); c.a = a; return c; }

        [Header("The path")]
        [Tooltip("Size of a boss picture on the path.")] public float face = 116;
        [Tooltip("Size of the next fight's picture.")] public float faceNext = 146;
        [Tooltip("How far the path swings to each side of the middle.")] public float swing = 250;
        [Tooltip("How much of a swing one step makes. 0.5 goes from side to side.")] public float turn = 0.36f;
        [Tooltip("Space above the first and under the last fight.")] public float pathEnds = 84;
        [Tooltip("Width of the words beside a picture, and the gap to it.")] public Vector2 words = new Vector2(430, 26);
        public float nameFont = 36;
        public float star = 34;
        [Tooltip("The dots between two fights: their size and the space from one to the next.")] public Vector2 dot = new Vector2(12, 30);
        [Tooltip("Dots of the way already walked, and of the way ahead.")] public Color dotDone = H(0xe9c877);
        public Color dotAhead = H(0x8a7444, 0.55f);
        [Tooltip("The round number on a picture.")] public float badge = 48;
        public Color badgeFill = H(0x0a0d18, 0.95f);
        [Tooltip("The light round the next fight: how far it reaches, how strong, and how much and how often it breathes (Reduced motion: still).")] public float glowReach = 74;
        public Color glow = H(0xe9c877, 0.55f);
        public Vector2 glowBreathe = new Vector2(0.18f, 0.5f);
        [Tooltip("The gold ring round the picked fight: how thick, and how far off the picture.")] public Vector2 ring = new Vector2(6, 10);
        [Tooltip("The colour of the hard fight's mark and ring.")] public Color hard = H(0xff6e5a);
        [Range(0, 1), Tooltip("Strength of the words of a fight that is not open yet.")] public float lockedInk = 0.55f;

        [Header("The card of the picked fight")]
        public float cardPad = 30;
        public float cardFace = 132;
        public float cardNameFont = 46;
        public float cardLineFont = 34;
        [Tooltip("The least height of the line that says what is new, so the card does not jump between fights.")] public float cardLineHeight = 88;

        [Header("The line in the fight")]
        [Tooltip("Seconds the line stays after the thing it is about was done, or was on screen, before it fades.")] public float teachSeconds = 7f;
        [Tooltip("How long the board must be calm with the new thing on it before the line comes up: normally, and for the boss's huge attack, whose banner goes first.")] public Vector2 teachWait = new Vector2(0.25f, 1.6f);
        [Tooltip("The start line (swap) stays until the first swap, and at least this long.")] public float teachLeast = 1.5f;
        [Tooltip("Gap from the thing to its ring, and the ring's thickness.")] public Vector2 teachRing = new Vector2(12, 7);
    }
}
