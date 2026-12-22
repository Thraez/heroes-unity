using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Mirel's High Tide (Abilities/HighTide.cs, BoardFx.Tide.cs) and of her piece, Buoy
    /// (Abilities/BuoyWater.cs). Seconds are real; canvas px.</summary>
    public sealed class HighTideTuning : TuningAsset
    {
        [Header("Before the hit: water gathers under the bottom row")]
        [Tooltip("Story time the water starts to come up, and is up.")] public Vector2 swellAt = new Vector2(0.62f, 0.88f);
        [Tooltip("Its crest over the bottom edge of the board, at the start and when it is up.")] public Vector2 swellCrest = new Vector2(-60, 62);
        [Tooltip("How far it lifts the gems of that row, and how far they bob.")] public Vector2 swellLift = new Vector2(16, 5);

        [Header("After the hit: the wave carries the row up")]
        [Tooltip("Seconds from the bottom to over the top edge.")] public float rise = 0.46f;
        [Tooltip("Seconds the gems take to drop into the top row, and the wave to sink.")] public Vector2 pour = new Vector2(0.17f, 0.3f);
        [Tooltip("With short cutscenes all of it takes this share of the time.")] [Range(0.3f, 1)] public float fastShare = 0.62f;
        [Tooltip("How high the crest gets over the top edge of the board, and how far it sinks back.")] public Vector2 top = new Vector2(70, 170);
        [Tooltip("The picture: width (5 of its 6 metres are the board), and how far its middle lies under the crest.")] public Vector2 wave = new Vector2(1200, 56);
        [Range(0, 1)] public float waveAlpha = 0.97f;
        [Tooltip("Frames of the sheet: at the swell, over the top, and at the end.")] public Vector3 frames = new Vector3(1, 7, 11);
        [Tooltip("Soft edge of the water beside a column that stays still, and how far the crest drops there.")] public Vector2 shore = new Vector2(72, 110);
        [Tooltip("A gem on the crest: how far its middle is over the crest, its size, and degrees it rocks.")] public Vector3 rider = new Vector3(52, 0.92f, 9);
        [Tooltip("How far the crest of the picture stands over or under its middle height in each column, once it is up.")] public float[] crestOf = { -52, 25, 52, -36, 20 };
        [Tooltip("Drops off the crest on the way up, and as the gems land in the top row: a count a column.")] public HeroBandTuning.Motes spray = new HeroBandTuning.Motes { art = "tide-drop", tint = new Color(0.31f, 0.765f, 1f), bright = 1.1f, perSecond = 3, size = new Vector2(20, 46), life = new Vector2(0.35f, 0.6f), speed = new Vector2(180, 520), angle = 90, arc = 90, spin = 0, wobble = 0, upright = true };
        public float sprayFall = 1500;

        [Header("The heal: the wave comes up behind the heroes")]
        [Tooltip("Width of the water behind the figures, and seconds it is there.")] public Vector2 healWave = new Vector2(1300, 0.75f);
        [Tooltip("Its middle against the ledge: where it starts, how high it gets.")] public Vector2 healRise = new Vector2(-150, 350);
        [Range(0, 1)] [Tooltip("Sea blue over each figure, as a share of Undertow's: the water behind them says the rest, and the faces stay clear.")] public float healTint = 0.25f;
        [Tooltip("Seconds from one hero to the next, out from the middle.")] public float healStep = 0.035f;

        [Header("Buoy: her piece reaches the bottom row")]
        [Tooltip("The splash she sits in: width, seconds, and how far under the middle of the gem.")] public Vector3 crown = new Vector3(350, 0.62f, 34);
        [Tooltip("She bobs: canvas px, bobs a second, seconds.")] public Vector3 bob = new Vector3(15, 2.4f, 1f);
        [Tooltip("The ring of water that rolls out to the heroes: seconds to the farthest, thickness at the start and there.")] public Vector3 ring = new Vector3(0.42f, 46, 96);
        [Range(0, 1)] public float ringAlpha = 0.85f;
        [Tooltip("Each hero as it arrives: canvas px it lifts, seconds up and down.")] public Vector2 lift = new Vector2(9, 0.32f);
        public Color sea = new Color(0.25f, 0.75f, 1f);
    }
}
