using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Pell's Cast Net (Abilities/CastNet.cs, BoardFx.Net.cs). Seconds are real; canvas px.</summary>
    public sealed class CastNetTuning : TuningAsset
    {
        [Header("The net at the boss")]
        [Tooltip("Story time he gathers it on his staff, and lets go.")] public Vector2 gather = new Vector2(0.3f, 0.6f);
        [Tooltip("Width of the bundle on the staff, as it leaves him, and spread before the boss.")] public Vector3 width = new Vector3(330, 260, 780);
        [Tooltip("How far its path bows, and degrees it turns on the way.")] public Vector2 fly = new Vector2(70, 60);
        [Tooltip("Seconds it slaps shut round the boss, stays, and goes.")] public Vector3 shut = new Vector3(0.24f, 0.22f, 0.2f);

        [Header("The net over the board")]
        [Tooltip("Thickness of its ropes, and of the rope that hauls a column down.")] public Vector2 rope = new Vector2(17, 24);
        [Tooltip("Size of a knot, and of the corks and shells on its rim.")] public Vector2 knot = new Vector2(26, 54);
        [Tooltip("How far it lies over the edge of the board.")] public float over = 34;
        [Tooltip("The springs of its knots: how hard they pull, how much they brake.")] public Vector2 spring = new Vector2(520, 24);
        [Tooltip("The soft light under every rope: how much wider, how strong.")] public Vector2 glow = new Vector2(3.2f, 0.34f);
        public Color light = new Color(0.25f, 0.8f, 1f);

        [Header("After the hit: it closes and drags the gems down")]
        [Tooltip("Seconds until the gems lie at the bottom, with full effects and short.")] public Vector2 sink = new Vector2(0.62f, 0.4f);
        [Tooltip("Shares of that time: the net has closed round the gems, they start down, they are there.")] public Vector3 beats = new Vector3(0.3f, 0.2f, 0.94f);
        [Tooltip("Width of the bag round a gem.")] public float bag = 262;
        [Tooltip("How far a rising gem swings out of the way, and its size as it passes.")] public Vector2 pass = new Vector2(46, 0.86f);

        [Header("The heal: light rises from the matches")]
        [Tooltip("Seconds the light takes to a hero, and from one hero to the next.")] public Vector2 rise = new Vector2(0.34f, 0.04f);
        [Tooltip("Size of the bloom behind a hero with no match, and what each match adds.")] public Vector2 bloom = new Vector2(0.95f, 0.22f);
        [Tooltip("Light over the figure with no match, and what each match adds.")] public Vector2 figure = new Vector2(0.28f, 0.14f);
    }
}
