using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/DoubleStep.cs and Abilities/SolaTwin.cs (Sola's Double Step: the leap at the boss, and
    /// the copy of her in light that stands ready while the next swap is free). Sizes in canvas pixels, times in real seconds.</summary>
    public sealed class DoubleStepTuning : TuningAsset
    {
        [Header("The light copy of her")]
        [Tooltip("Tint over her painting: she stays readable and turns to sunlight.")] public Color bodyTint = new Color(1f, 0.94f, 0.8f, 0.86f);
        [Tooltip("Brightness of the tinted painting.")] public float bodyBright = 1f;
        [Tooltip("Flat pale light laid over the painting (additive): what makes it light and not a second Sola.")] public Color veil = new Color(1f, 0.86f, 0.58f, 0.2f);
        [Tooltip("The bright line round her: colour and strength, and its size next to the copy.")] public Color rim = new Color(1f, 0.93f, 0.7f, 0.75f);
        public float rimScale = 1.035f;
        [Tooltip("Soft light behind her: size and strength.")] public Vector2 halo = new Vector2(560, 0.24f);
        [Tooltip("How far her cloth and hair sway, in pixels, and how fast.")] public Vector2 sway = new Vector2(7, 2.6f);
        [Tooltip("Share of the figure at the bottom that fades out, so the cut at the hips never shows.")] public float fadeBottom = 0.3f;

        [Header("Where she stands")]
        [Tooltip("From Sola's hips: aside (away from her raised arm; the first slot goes the other way) and up. Behind the row, so no face is covered.")] public Vector2 stand = new Vector2(-84, 150);
        public float standSize = 1f;
        [Tooltip("The slow bob while she waits: pixels and speed.")] public Vector2 bob = new Vector2(7, 2.2f);
        [Tooltip("The ribbon that circles her while the next swap is free: width, height over her hips, brightness.")] public Vector3 orbit = new Vector3(330, 175, 1f);
        [Tooltip("Seconds she takes to step out of Sola, and to fade when Sola falls.")] public Vector2 outIn = new Vector2(0.4f, 0.12f);

        [Header("The free swap: down to the two gems and back into Sola")]
        [Tooltip("Seconds of each step: to the first gem, on to the second, back into Sola.")] public Vector3 steps = new Vector3(0.08f, 0.1f, 0.3f);
        [Tooltip("Her size on the gems, and as she steps back into Sola.")] public Vector2 stepSize = new Vector2(0.6f, 0.95f);
        [Tooltip("How far each step bows up.")] public Vector3 stepBow = new Vector3(60, 70, 130);
        [Tooltip("Share of the times with Fast effects.")] public float fast = 0.72f;
        [Tooltip("The twirl of light on a gem she touches: width, seconds, brightness.")] public Vector3 touch = new Vector3(290, 0.45f, 0.85f);
        [Tooltip("The twirl as she steps out of Sola, and back into her: width, seconds, brightness.")] public Vector3 turn = new Vector3(520, 0.6f, 1f);
        [Tooltip("The ribbon of light behind her as she moves: width, seconds it stays lit.")] public Vector2 trail = new Vector2(64, 0.24f);
        public Color trailGold = new Color(1f, 0.66f, 0.16f, 0.75f);
        public Color trailCoral = new Color(1f, 0.42f, 0.3f, 0.8f);

        [Header("The leap at the boss")]
        [Tooltip("Her size when she reaches the boss, and how far the leap bows to the side.")] public Vector2 leap = new Vector2(0.72f, 150);
        [Tooltip("The burst on the boss: width, seconds, brightness.")] public Vector3 burst = new Vector3(680, 0.75f, 0.75f);
        [Tooltip("Seconds she takes from the boss back to her place, and how far that leap bows up.")] public Vector2 home = new Vector2(0.5f, 190);
        [Tooltip("Seconds she stands in a Lab preview, where the rules do not run.")] public float previewStand = 1.4f;
    }
}
