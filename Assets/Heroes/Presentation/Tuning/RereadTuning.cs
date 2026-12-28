using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Reread.cs (Quill's Reread and his piece Ditto). Sizes in canvas pixels, times in real seconds unless a line says story time.</summary>
    public sealed class RereadTuning : TuningAsset
    {
        [Header("The ink")]
        [Tooltip("The ink itself.")] public Color ink = new Color(0.075f, 0.04f, 0.13f);
        [Tooltip("The edge of the ink when there is nobody to copy.")] public Color dusk = new Color(0.72f, 0.45f, 1f);
        [Tooltip("How far the edge goes from the strong colour of the element to its pale one.")] [Range(0, 1)] public float pale = 0.2f;
        [Tooltip("Width of the line he writes, and seconds a place of it stays wet.")] public Vector2 line = new Vector2(30, 0.42f);
        [Tooltip("The writing: how far it runs to the side, how high the loops are, and how many.")] public Vector3 script = new Vector3(300, 46, 3.4f);

        [Header("The ally drawn in ink")]
        [Tooltip("Where its hips stand: x from the middle of the screen towards Quill, y over the heroes' feet.")] public Vector2 stand = new Vector2(190, 330);
        [Tooltip("Its size against the figure in the row, as it stands and as it strikes.")] public Vector2 size = new Vector2(1.15f, 1.32f);
        [Tooltip("Story time: it starts to rise, stands, starts its strike.")] public Vector3 beats = new Vector3(0.6f, 0.72f, 0.78f);
        [Tooltip("How far it goes at the boss with the strike.")] public float lunge = 130;
        [Tooltip("Seconds it stays after the hit, and seconds it takes to run out.")] public Vector2 stay = new Vector2(0.24f, 0.3f);
        [Tooltip("How much of its own paint shows through the ink.")] [Range(0, 1)] public float paint = 0.8f;
        [Tooltip("Size of the bright edge against the figure, and its strength.")] public Vector2 edge = new Vector2(1.045f, 1f);
        [Tooltip("Width of the ink that wells up under it.")] public float well = 520;

        [Header("What the ink becomes")]
        [Tooltip("The splash on the boss: width, seconds.")] public Vector2 splash = new Vector2(560, 0.52f);
        [Tooltip("The ally's own hit inside the splash: size against the real one, and seconds after the splash.")] public Vector2 again = new Vector2(0.8f, 0.05f);
        [Tooltip("Ink that runs to a hero it heals or shields: seconds until it leaves, seconds on the way, width.")] public Vector3 run = new Vector3(0.06f, 0.2f, 20);
        [Tooltip("Ink that wells up behind a healed hero: width, seconds.")] public Vector2 heal = new Vector2(300, 0.66f);
        [Tooltip("Ink that shuts round a shielded hero: width, seconds.")] public Vector2 shield = new Vector2(430, 0.42f);

        [Header("Ditto")]
        [Tooltip("The gem in ink that flies again: size, seconds on the way.")] public Vector2 gem = new Vector2(150, 0.3f);
        [Tooltip("Splash where the piece was and on the boss: width of each, seconds.")] public Vector3 dittoSplash = new Vector3(300, 460, 0.46f);
    }
}
