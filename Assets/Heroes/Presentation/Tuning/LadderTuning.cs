using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Setting "Loudness ladder": one table for how loud each kind of moment is, from a match of 3 at the bottom to a kill at
    /// the top. Most of it turns the low steps down, so the high ones stand out. Off, nothing here is read.
    /// </summary>
    public sealed class LadderTuning : TuningAsset
    {
        [Header("Every shake, freeze and flash in the game, by its strength")]
        [Tooltip("Share kept of each shake strength, S0 to S6.")] public float[] shake = { 1, 0.4f, 0.65f, 0.9f, 1.05f, 1.2f, 1.35f };
        [Tooltip("Share kept of each freeze strength, H0 to H5.")] public float[] stop = { 1, 0.4f, 0.8f, 1f, 1.15f, 1.3f };
        [Tooltip("Share kept of a flash of strength 0.4 and of strength 1.")] public Vector2 pulse = new Vector2(0.5f, 1.2f);

        [Header("Matches")]
        [Tooltip("Sparks, shards and swell of a match of 3, 4, 5 and more in the first link (1 = as now).")] public Vector3 match = new Vector3(0.45f, 0.8f, 1.15f);
        [Tooltip("Volume of the chime for a match of 3, 4, 5 and more in the first link.")] public Vector3 chime = new Vector3(0.5f, 0.75f, 1f);
        [Tooltip("What each further link of a chain adds to both, and the most they reach.")] public Vector2 link = new Vector2(0.18f, 1.3f);
        [Tooltip("Shake and freeze strength of a match of 5 and more.")] public Vector2Int five = new Vector2Int(3, 1);

        [Header("Chains, broken megas, kills")]
        [Tooltip("Chain link 2 shakes at strength 1; each further link is one stronger, up to this.")] public int chainMost = 5;
        [Tooltip("The link from which a chain freezes; each further link is one stronger, up to 3.")] public int chainStopFrom = 4;
        [Tooltip("Shake, freeze of a broken mega.")] public Vector2Int mega = new Vector2Int(5, 4);
        [Tooltip("Shake, freeze of a kill.")] public Vector2Int kill = new Vector2Int(6, 5);

        static float Step(Vector3 v, int n) => n >= 5 ? v.z : n == 4 ? v.y : v.x;
        float With(float v, int chain) => Mathf.Min(Mathf.Max(v, link.y), v + link.x * Mathf.Max(0, chain - 1));
        public float Match(int n, int chain) => With(Step(match, n), chain);
        public float Chime(int n, int chain) => With(Step(chime, n), chain);
        public Vector2Int Chain(int n) => new Vector2Int(Mathf.Clamp(n - 1, 0, chainMost), n >= chainStopFrom ? Mathf.Min(3, n - chainStopFrom + 1) : 0);

        /// <summary>The table while the setting is on, else null.</summary>
        public static LadderTuning On => SettingsStore.I.GetBool(HeroesSettings.Ladder) ? Tuning<LadderTuning>.I : null;
    }
}
