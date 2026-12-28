using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of FusionFx.cs (Lab 'fuselink'): canvas pixels and seconds. The rules wait one second for the whole scene (Data.FuseStepT).</summary>
    public sealed class FusionTuning : TuningAsset
    {
        [Header("The order: pull, hush, burst, fall")]
        [Tooltip("Seconds the two gems take to meet.")] public float pull = 0.3f;
        [Tooltip("Seconds of stillness before the burst.")] public float hush = 0.08f;
        [Tooltip("Seconds after the swap when the gems fall. They need about 0.27 to land, and the next link comes at 1.0.")] public float fall = 0.72f;
        [Tooltip("The same three with Fast effects.")] public Vector3 fast = new Vector3(0.15f, 0.04f, 0.5f);

        [Header("Pull")]
        [Tooltip("How far each gem leans back before it goes, as a share of its way.")] public float leanBack = 0.14f;
        [Tooltip("The share of the pull spent on leaning back.")] public float leanShare = 0.3f;
        [Tooltip("How flat the gems are pressed as they meet, and how much taller they get.")] public Vector2 squash = new Vector2(0.5f, 0.28f);
        [Tooltip("Centre of each gem from the meeting point as they touch.")] public float touch = 46;
        [Range(0, 1)] public float dim = 0.5f;
        [Tooltip("Seconds the dark takes to go after the burst.")] public float dimOut = 0.14f;
        public float gatherWidth = 620;
        public float gatherBright = 1.1f;
        [Tooltip("The point of light that is left in the hush.")] public float coreSize = 190;
        public float coreBright = 1.5f;

        [Header("Blast + blast: the cross")]
        [Tooltip("Length of one arm's picture. Its height is 5/8 of it, and three cells of it are light.")] public float crossLength = 1240;
        public float crossLife = 0.44f;
        public float crossBright = 0.9f;
        [Tooltip("How far each arm starts behind the middle, so no seam shows.")] public float crossOverlap = 26;
        [Tooltip("Pixels a second the front runs, for the gems it takes.")] public float crossSpeed = 5200;
        [Tooltip("Shake step, stop step, light pulse. A broken mega is 5, 4, 1.")] public Vector3 crossLoud = new Vector3(4, 2, 0.35f);

        [Tooltip("Lab 'fuseleft', the blast that stays: seconds after the burst when it takes shape, and how long that takes.")] public Vector2 leave = new Vector2(0.1f, 0.18f);
        [Tooltip("The light it draws together from.")] public float leaveGlow = 300;

        [Header("Blast + prism: the rain")]
        public float rainWidth = 1150;
        public float rainLife = 0.52f;
        public float rainBright = 1.3f;
        [Tooltip("Seconds after the burst when the first gem lights up, and seconds before the fall when the last one does.")] public Vector2 rainLand = new Vector2(0.12f, 0.03f);
        [Tooltip("How long one drop of light flies at most, how high it goes over the pair, how big it is.")] public Vector3 drop = new Vector3(0.2f, 330, 95);
        [Tooltip("The splash on a gem that lights up.")] public float splash = 250;
        public Vector3 rainLoud = new Vector3(3, 1, 0.2f);

        [Header("Prism + prism: the wave")]
        [Tooltip("Half the wave's picture against the way to the farthest corner.")] public float waveReach = 0.9f;
        public float waveLife = 0.4f;
        public float waveBright = 1.1f;
        [Tooltip("The second gem's colour: how far behind it runs, and how strong.")] public Vector2 waveSecond = new Vector2(0.05f, 0.6f);
        public Vector3 waveLoud = new Vector3(4, 3, 0.45f);

        [Header("Both")]
        [Tooltip("The flash at the pair as it bursts: size, seconds, light.")] public Vector3 flash = new Vector3(520, 0.14f, 1f);
        [Tooltip("0: the gem's deep colour, 1: its light one.")] [Range(0, 1)] public float tintGlow = 0.25f;
        [Tooltip("The last gem of the burst goes at least this long before the fall.")] public float lastPop = 0.21f;
        [Tooltip("Seconds after the burst when its name shows, so the light is seen first: the cross, the board clear.")] public Vector2 nameAt = new Vector2(0.12f, 0.26f);
        public float popHeat = 0.35f;
        public int popSparks = 3;
        [Tooltip("How strong the flash on a taken gem is against a plain match: the sheet carries the light here.")] public float popFlash = 0.5f;
        [Tooltip("Volume of the gathering sound and of the first sound at the burst.")] public float gatherVolume = 0.55f;
    }
}
