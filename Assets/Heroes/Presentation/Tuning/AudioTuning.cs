using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Sound numbers for Audio/HeroesAudio.cs and Audio/SoundBank.cs: a volume per sound group, the match chain scale, and
    /// the limits that keep a big chain from stacking into noise. The player's own Sound and Music volume settings scale
    /// on top of these. The scale and loop lengths are read once when the clips are built (start of Play mode).
    /// </summary>
    public sealed class AudioTuning : TuningAsset
    {
        [Header("Group volumes (0 to 1, before the player's Sound volume)")]
        [Tooltip("Swap, failed swap, gem land, specials, blasts, prism, board clear, orbs reaching a card.")] [Range(0, 1)] public float boardVolume = 0.7f;
        [Tooltip("Match chimes.")] [Range(0, 1)] public float matchVolume = 0.8f;
        [Tooltip("Ability ready chime and the cast voice of each element.")] [Range(0, 1)] public float abilityVolume = 0.8f;
        [Tooltip("Telegraph ticks, boss strikes, mega warning and impact, break, death.")] [Range(0, 1)] public float bossVolume = 0.85f;
        [Tooltip("Hero hurt, shield block, down, revive, heal.")] [Range(0, 1)] public float heroVolume = 0.75f;
        [Tooltip("Menu clicks, back, screen open.")] [Range(0, 1)] public float uiVolume = 0.6f;
        [Tooltip("Win fanfare, loss sting, results stars.")] [Range(0, 1)] public float resultVolume = 0.85f;
        [Tooltip("Music loops, before the player's Music volume. Kept low: the music sits under everything.")] [Range(0, 1)] public float musicVolume = 0.35f;

        [Header("Match chain scale")]
        [Tooltip("Pitch of chain step 0, Hz (523.25 is C5).")] public float matchBaseHz = 523.25f;
        [Tooltip("Semitones above the base for chain steps 0 to 7. Default is the major pentatonic, so any two steps sound fine together.")]
        public int[] matchScale = { 0, 2, 4, 7, 9, 12, 14, 16 };
        [Tooltip("Chain level that plays step 0. Chain 1 is the first match of a move.")] public int chainForFirstStep = 1;
        [Tooltip("Random pitch spread of the frequent board sounds, as a ratio (0.02 = 2%), so repeats do not sound robotic. Matches stay in tune.")] public float pitchJitter = 0.025f;

        [Header("Limits")]
        [Tooltip("AudioSources in the pool. When all are busy the oldest quiet one is reused.")] public int poolSize = 24;
        [Tooltip("Most copies of one sound playing at once.")] public int maxSame = 3;
        [Tooltip("Most match chimes playing at once.")] public int maxSameMatch = 4;
        [Tooltip("Seconds that must pass before the same sound plays again; closer calls are dropped.")] public float minGap = 0.04f;
        [Tooltip("Minimum gap for match chimes, gem lands and orbs, which arrive in bursts.")] public float minGapBurst = 0.06f;
        [Tooltip("Sum of playing voice volumes above which everything is turned down to fit (a soft master limiter).")] public float limiterThreshold = 1.6f;
        [Tooltip("Seconds for the limiter to let the volume back up after a loud burst.")] public float limiterRelease = 0.35f;

        [Header("Ducking")]
        [Tooltip("Music level while a big sound plays (mega impact, boss break and death, win, loss, board clear).")] [Range(0, 1)] public float duckMusicTo = 0.45f;
        [Tooltip("Other sounds' level while a big sound plays.")] [Range(0, 1)] public float duckSoundsTo = 0.75f;
        [Tooltip("Seconds a duck holds before easing back.")] public float duckHold = 0.6f;
        [Tooltip("Seconds to ease back after the hold.")] public float duckRelease = 0.6f;

        [Header("Music")]
        [Tooltip("Seconds of the crossfade between loops.")] public float musicFade = 1.5f;
        [Tooltip("Music level while the game is paused.")] [Range(0, 1)] public float pausedMusicLevel = 0.5f;
        [Tooltip("Seconds of the fight loop. Each loop is built once at start; whole seconds keep its slow pulse seamless.")] public float fightLoopSeconds = 32;
        [Tooltip("Seconds of the menu loop.")] public float menuLoopSeconds = 32;
        [Tooltip("Seconds of the tense loop for a mega charge.")] public float megaLoopSeconds = 16;

        [Header("Fast effects")]
        [Tooltip("With Fast effects on, ability cast voices fade out after this many seconds (the cutscene is 1.2 s).")] public float fastCastSeconds = 0.7f;
        [Tooltip("Seconds of that fade.")] public float fastCastFade = 0.2f;
    }
}
