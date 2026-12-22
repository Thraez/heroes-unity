using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Numbers for Haptics.cs (vibration on a phone). Six steps, the same ladder as shake and sound in
    /// docs/design-guidelines.md: each is a length in milliseconds and a strength from 1 to 255. Big things are rare and strong.
    /// </summary>
    public sealed class HapticsTuning : TuningAsset
    {
        [Header("The six steps: 1 barely, 2 low, 3 medium, 4 high, 5 very high, 6 exceptional")]
        [Tooltip("Length of each step, in milliseconds.")] public int[] ms = { 8, 12, 18, 26, 40, 70 };
        [Tooltip("Strength of each step, 1 to 255 (phones without strength control just buzz for the length).")] public int[] strength = { 30, 55, 90, 130, 180, 255 };

        [Header("Limits")]
        [Tooltip("Seconds that must pass after a pulse starts before another may start. Anything closer is dropped.")] public float minGap = 0.08f;

        [Header("Refused swap: two light ticks as one pattern")]
        [Tooltip("Length of each tick in milliseconds, and its strength.")] public Vector2Int tick = new Vector2Int(10, 55);
        [Tooltip("Silence between the two ticks, in milliseconds.")] public int tickGap = 45;

        [Header("Which step what earns")]
        [Tooltip("Step of a match of 3, of 4, and of 5 or more.")] public Vector3Int match = new Vector3Int(2, 3, 4);
        [Tooltip("Chain links that reach step 2, 3 and 4. The step stops rising there, however long the chain.")] public Vector3Int chain = new Vector3Int(2, 4, 6);
        [Tooltip("Step of a hit on a hero, and of a boss mega landing.")] public Vector2Int hit = new Vector2Int(3, 5);

        public int Ms(int step) => ms[Mathf.Clamp(step, 1, ms.Length) - 1];
        public int Strength(int step) => Mathf.Clamp(strength[Mathf.Clamp(step, 1, strength.Length) - 1], 1, 255);

        /// <summary>Step of a match: its size, lifted by how far into a chain it is (link 1 is the match alone).</summary>
        public int MatchStep(int size, int link)
        {
            int s = size >= 5 ? match.z : size == 4 ? match.y : match.x;
            int c = link >= chain.z ? 4 : link >= chain.y ? 3 : link >= chain.x ? 2 : 0;
            return Mathf.Max(s, c);
        }
    }
}
