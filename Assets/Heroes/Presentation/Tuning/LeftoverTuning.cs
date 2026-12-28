using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Setting "Leftover specials go off" (Leftovers.cs): when the last boss has fallen, the blasts and prisms still on the board
    /// go off one after another. Quieter than the last hit on purpose: no shake, no freeze, no words and no numbers.
    /// </summary>
    public sealed class LeftoverTuning : TuningAsset
    {
        [Header("When")]
        [Tooltip("Seconds after the boss starts to fall before the first one goes off.")] public float startAfter = 0.3f;
        [Tooltip("The most seconds all of them take together, the last one's light included, however many there are.")] public float most = 1.5f;
        [Tooltip("Seconds from one to the next. It gets shorter when they would not fit.")] public float gap = 0.24f;
        [Tooltip("Seconds one takes from its first light until it has left the board.")] public float each = 0.5f;
        [Tooltip("A boss that has not started to fall this many seconds after the fight was won: they stay where they are.")] public float latest = 2f;
        [Tooltip("Seconds after the win before a tap skips them. A tap meant for the board does not count.")] public float tapAfter = 0.3f;

        [Header("Sound and vibration")]
        [Tooltip("Pitch of the first one, and the highest pitch the last may reach.")] public Vector2 pitch = new Vector2(0.9f, 1.9f);
        [Tooltip("How much higher each one is than the one before (1.12 is two notes on a piano).")] public float pitchStep = 1.12f;
        [Tooltip("Volume of a blast and of a prism. The boss's fall plays at 1.")] public Vector2 volume = new Vector2(0.38f, 0.34f);
        [Tooltip("Least seconds between two sounds; with very many of them some stay silent.")] public float soundGap = 0.07f;
        [Tooltip("Vibration step of a blast and of a prism (a blast in play is 4, the boss's fall 6).")] public Vector2Int buzz = new Vector2Int(2, 3);

        [Header("Look, as a share of the same thing in play")]
        [Tooltip("Width and light of the beams of a blast.")] public Vector2 beam = new Vector2(0.62f, 0.6f);
        [Tooltip("Light of a prism's rays.")] public float ray = 0.7f;
        [Tooltip("Size and light of the flare on a prism.")] public Vector2 flare = new Vector2(0.55f, 0.5f);
        [Tooltip("Light of a gem's own flash as it breaks.")] public float flash = 0.55f;
        [Tooltip("Pieces that fly off each gem, and the most for one blast or prism.")] public Vector2Int bits = new Vector2Int(2, 20);
        [Tooltip("Most seconds a piece flies.")] public float bitLife = 0.42f;

        [Header("Reduced motion")]
        [Tooltip("Seconds in which they fade out, all at once and with nothing flying.")] public float calmFade = 0.35f;
    }
}
