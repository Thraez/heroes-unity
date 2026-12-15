using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of CutinBeat.cs (the eyes close-up that opens a painted cutscene). Defaults are the values the code
    /// used before part 8. The per-hero colour and eye table stays in code (it builds colours from hex text).</summary>
    public sealed class CutinBeatTuning : TuningAsset
    {
        [Header("Times (story seconds; full effects stretch 0 to 0.3 over 0.95 real seconds)")]
        [Tooltip("The eyes start to snap in.")] public float timeIn = 0f;
        [Tooltip("The eyes are gone.")] public float timeOut = 0.2f;
        [Tooltip("How long the snap in and the snap out each take.")] public float snap = 0.04f;
        [Tooltip("The eye glint starts.")] public float glint = 0.11f;
        [Tooltip("The hero band starts to slide in, a little before the eyes are gone.")] public float shotStart = 0.17f;
        [Tooltip("The hero band has settled. The figure then has until 0.6 to act.")] public float slideEnd = 0.3f;

        [Header("Band")]
        [Tooltip("Slant of the band in radians (it rises to the right).")] public float angle = 0.13f;
        [Tooltip("Band width as a multiple of the play width.")] public float widthScale = 1.7f;
        [Tooltip("Band height as a multiple of the play height, at most.")] public float heightOfScreen = 0.3f;
        [Tooltip("Band height as a multiple of the play width, at most.")] public float heightOfWidth = 0.62f;
        [Tooltip("Band centre height as a share of the play height from the bottom.")] [Range(0, 1)] public float centreY = 0.6f;
        [Tooltip("Size of the dim behind the band as a multiple of the screen.")] public float dimScale = 1.3f;
        [Tooltip("Peak alpha of the black dim.")] [Range(0, 1)] public float dimAlpha = 0.5f;
        [Tooltip("Seconds the dim and the group live in timeline time.")] public float life = 0.4f;

        [Header("Speed lines along the band (length, thickness and reach are in CutsceneTuning)")]
        [Tooltip("How many in all, half above and half below.")] public int lines = 6;
        [Range(0, 1)] public float linesAlpha = 0.5f;

        [Header("Plate framing")]
        [Tooltip("Plate zoom at the start of the hold.")] public float zoomStart = 1.04f;
        [Tooltip("Extra zoom gained over the hold.")] public float zoomGain = 0.07f;
        [Tooltip("Sideways drift over the hold, in phone pixels.")] public float driftPx = 6;
        [Tooltip("Alpha of the colour smear while the band snaps in.")] public float smearAlpha = 0.35f;
        [Tooltip("How far the smear slides, as a share of the play width.")] public float smearSlide = 0.5f;

        [Header("Frame")]
        [Tooltip("Colour edge thickness, phone pixels.")] public float edgePx = 5;
        [Tooltip("White line thickness, phone pixels.")] public float linePx = 1.5f;

        [Header("Eye glints")]
        [Tooltip("Story seconds the glint lasts: its peak falls just before the band leaves.")] public float glintTime = 0.1f;
        [Tooltip("Smallest glint radius as a share of the play width.")] public float glintMin = 0.05f;
        [Tooltip("Extra glint radius at the peak as a share of the play width.")] public float glintGain = 0.09f;
        public float glowMat = 2f;
        public float starMat = 2.5f;
        public float coreMat = 3f;
        public float glowScale = 1.4f;
        public float starScale = 2f;
        public float coreScale = 0.9f;

        [Header("Heroes with no table entry")]
        [Tooltip("The point framed on the band, as a share of the plate (y from the top).")] public Vector2 fallbackEye = new Vector2(0.5f, 0.4f);
        public Vector2 fallbackEyeLeft = new Vector2(0.38f, 0.4f);
        public Vector2 fallbackEyeRight = new Vector2(0.62f, 0.4f);
    }
}
