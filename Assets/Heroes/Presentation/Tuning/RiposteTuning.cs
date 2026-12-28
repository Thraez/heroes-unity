using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Orrin's Shield Bash (Abilities/Riposte.cs) and of what stands by it all fight: the sun cracks on
    /// his own shield and the stone shield of his piece Cover (Abilities/OrrinShield.cs). Seconds are real, sizes canvas pixels.</summary>
    public sealed class RiposteTuning : TuningAsset
    {
        /// <summary>Three places on his painted shield, pixels of the pose canvas (1536 x 1792, from its top left), and how the shield lies.</summary>
        [System.Serializable]
        public sealed class Face
        {
            public string pose = "base";
            [Tooltip("Where the first, the second and the third crack sit.")] public Vector2 a, b, c;
            [Tooltip("Degrees the shield leans, and how narrow it is seen (1 is from the front).")] public Vector2 lie = new Vector2(0, 1);
            public Vector2 At(int i) => i == 0 ? a : i == 1 ? b : c;
        }
        static Face F(string pose, float ax, float ay, float bx, float by, float cx, float cy, float lean, float wide) => new Face { pose = pose, a = new Vector2(ax, ay), b = new Vector2(bx, by), c = new Vector2(cx, cy), lie = new Vector2(lean, wide) };

        [Header("The cracks on the shield he holds, one for each block")]
        public Face[] faces =
        {
            F("base", 1097, 1262, 1150, 1050, 1045, 1430, -11, 0.85f), F("windup", 705, 1195, 790, 1010, 645, 1060, -12, 0.95f), F("strike", 1135, 620, 1150, 420, 1115, 830, -4, 0.5f),
            F("strike2", 1122, 1000, 1100, 780, 1135, 1230, 3, 0.8f), F("follow", 1060, 1400, 965, 1290, 1155, 1290, 0, 1), F("hurt", 1100, 1145, 1145, 925, 1050, 1360, -14, 0.85f),
            F("down", 1120, 1685, 1215, 1560, 1330, 1600, -52, 0.8f), F("cheer", 1140, 640, 1120, 420, 1135, 880, 2, 0.6f),
        };
        [Tooltip("Shares of the picture for the big figure of the cast band, and for a figure without poses.")] public Vector2[] bandFace = { new Vector2(0.83f, 0.425f), new Vector2(0.62f, 0.6f), new Vector2(0.7f, 0.33f) }, plainFace = { new Vector2(0.89f, 0.52f), new Vector2(0.92f, 0.43f), new Vector2(0.86f, 0.61f) };
        [Tooltip("Width of one crack: pixels of the pose canvas, and play pixels in the band.")] public Vector2 dentSize = new Vector2(300, 250);
        [Tooltip("The heat over a crack: its width against the crack's, how strong it stands, how much it breathes, how strong it flares when it is new.")] public Vector4 heat = new Vector4(1.15f, 0.34f, 0.14f, 0.95f);
        [Tooltip("Seconds a new crack flares, and how much bigger it starts.")] public Vector2 flare = new Vector2(0.45f, 0.9f);
        [Tooltip("Sparks as a crack is struck in.")] public int dentSparks = 9;
        [Tooltip("Story seconds the cracks light up one after the other in the band, and the step between them.")] public Vector2 bandLight = new Vector2(0.2f, 0.07f);

        [Header("The ram: his shield on its way to the boss")]
        [Tooltip("Its width with 0, 1, 2 and 3 blocks in it.")] public float[] ram = { 150, 200, 250, 305 };
        [Tooltip("Its size as it leaves his hand, and how much it swells just before the hit.")] public Vector2 grow = new Vector2(0.42f, 1.12f);
        [Tooltip("Share of the way to the boss's angle it leans.")] [Range(0, 1)] public float lean = 0.4f;
        [Tooltip("Particles a second behind it, with 0 blocks and more for each.")] public Vector2 wake = new Vector2(110, 60);
        [Tooltip("Light round it: width against the shield's, strength.")] public Vector2 halo = new Vector2(2.5f, 0.5f);

        [Header("The hit")]
        [Tooltip("Seconds the shield stands cracked on the boss before it bursts, with 0, 1, 2 and 3 blocks.")] public float[] stand = { 0.04f, 0.07f, 0.09f, 0.12f };
        [Tooltip("Seconds the burst takes, and more for each block.")] public Vector2 burst = new Vector2(0.42f, 0.05f);
        [Tooltip("Width of the burst's picture against the shield's. The shield is a third of it.")] public float burstWide = 2.7f;
        [Tooltip("How far the ring of light runs against the shield's width: with 0 blocks, and more for each.")] public Vector2 ring = new Vector2(1, 0.2f);
        [Tooltip("The flash behind the burst with 0, 1, 2 and 3 blocks.")] public float[] flash = { 330, 520, 720, 980 };
        [Tooltip("The sun crack it leaves on the boss: width against the shield's, seconds.")] public Vector2 scar = new Vector2(2.3f, 0.75f);
        [Tooltip("Broken stone thrown off the boss: with 0 blocks, and more for each.")] public Vector2Int chips = new Vector2Int(7, 7);
        [Tooltip("Shake with 0, 1, 2 and 3 blocks.")] public int[] shake = { 3, 3, 4, 5 };
        [Tooltip("How far the boss is pushed against a plain hit, and more for each block.")] public Vector2 push = new Vector2(1, 0.7f);
        [Tooltip("Seconds after the hit his own shield goes up.")] public float raise = 0.24f;
        public Color sun = new Color(1f, 0.74f, 0.28f), pale = new Color(1f, 0.93f, 0.7f), stone = new Color(0.8f, 0.62f, 0.44f);

        [Header("Cover: the stone shield in front of the hero over his piece")]
        [Tooltip("Width of the shield.")] public float cover = 128;
        [Tooltip("Seconds it takes to come up, and how long it stands after the hit, with full and with Fast effects.")] public Vector3 coverTime = new Vector3(0.13f, 0.2f, 0.11f);
        [Tooltip("Seconds it takes to fall to pieces, with full and with Fast effects.")] public Vector2 fall = new Vector2(0.62f, 0.44f);
        [Tooltip("Reduced motion: seconds it stands there.")] public float coverCalm = 0.9f;
        [Tooltip("Seconds the block takes to reach his own shield.")] public float carry = 0.3f;
        [Tooltip("While Cover is ready its top looks out over the ledge: width, share of its height that shows, seconds it takes to come and go.")] public Vector3 wait = new Vector3(104, 0.36f, 0.28f);
        [Tooltip("Its paint while it waits, and the strength of the light that breathes on it.")] public Color waitTint = new Color(0.9f, 0.86f, 0.84f, 1);
        [Range(0, 1)] public float waitGlow = 0.3f;
    }
}
