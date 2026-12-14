using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Screens/UiKit.cs (button tints, backdrop dim, scroll feel, stepper and choice row widths). Defaults are the values the code used before part 8.</summary>
    public sealed class UiKitTuning : TuningAsset
    {
        [Header("Buttons")]
        public Color buttonHighlight = new Color(1.1f, 1.1f, 1.1f, 1f);
        public Color buttonPressed = new Color(0.75f, 0.75f, 0.75f, 1f);
        public Color buttonDisabled = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        [Tooltip("Seconds a button takes to change tint.")] public float buttonFade = 0.05f;
        [Tooltip("Pressed tint of a toggle row.")] public Color toggleRowPressed = new Color(0.8f, 0.8f, 0.8f, 1f);
        [Range(0, 1), Tooltip("Alpha of a switch row that is turned off for now.")] public float disabledRowAlpha = 0.5f;

        [Header("Backdrop and scrolling")]
        [Tooltip("Colour of the dim layer over a backdrop picture; its alpha comes from the screen.")] public Color backdropDim = new Color(0.03f, 0.04f, 0.07f, 1f);
        public float scrollSensitivity = 70;

        [Header("Stepper and choice rows")]
        public float stepButtonWidth = 120;
        public float stepValueWidth = 100;
        public float choiceWidth = 330;
        [Tooltip("Canvas pixels of the switch pill height. The row may be taller; the switch stays this high, centred.")] public float switchHeight = 60;
        [Tooltip("Canvas pixels of the fade at the bottom of a long scroll list, into the panel colour, so a row cut by the edge fades instead of stopping mid-line.")] public float scrollFade = 60;

        [Header("Button press (part 9)")]
        [Range(0.5f, 1), Tooltip("Scale a button sinks to while held.")] public float pressScale = 0.92f;
        [Tooltip("Spring strength pulling the button to its goal size. Higher is snappier.")] public float pressSpring = 700f;
        [Tooltip("Spring damping. Lower gives a bigger bounce past full size on release.")] public float pressDamping = 18f;
        [Tooltip("How fast a switch knob slides to its side (per second, exponential).")] public float knobSpeed = 22f;

        [Header("Screen entrance (part 9)")]
        [Tooltip("Seconds a menu screen takes to come in.")] public float enterTime = 0.32f;
        [Range(0.05f, 1), Tooltip("Share of the entrance the fade takes.")] public float enterFadeShare = 0.6f;
        [Tooltip("Canvas pixels the panel rises from below its place.")] public float enterRise = 110f;
        [Range(0.5f, 1), Tooltip("Panel scale at the start of the entrance.")] public float enterScale = 0.9f;
        [Tooltip("Overshoot of the panel scale (OutBack strength). 0 for none.")] public float enterOvershoot = 1.6f;

        [Header("Results: drawn stars and score count-up (part 9)")]
        [Tooltip("Canvas pixels of one star.")] public float starSize = 150f;
        [Tooltip("Canvas pixels between stars.")] public float starGap = 36f;
        [Tooltip("Colour of a won star.")] public Color starWon = new Color(1f, 0.84f, 0.37f, 1f);
        [Tooltip("Colour of the outline of a star not won.")] public Color starEmpty = new Color(0.68f, 0.73f, 0.82f, 0.45f);
        [Tooltip("Colour of the rays behind a won star as it lands.")] public Color starRays = new Color(1f, 0.85f, 0.35f, 1f);
        [Tooltip("Colour of the soft glow behind a landing star, under its rays.")] public Color starGlow = new Color(1f, 0.8f, 0.3f, 0.5f);
        [Tooltip("Canvas pixels across that glow at full size.")] public float starGlowSize = 220f;
        [Tooltip("Seconds after the results open before the first star pops.")] public float starFirst = 0.45f;
        [Tooltip("Seconds between star pops.")] public float starStep = 0.32f;
        [Tooltip("Seconds a star takes to pop in.")] public float starPopTime = 0.34f;
        [Tooltip("Scale a star pops in from, before it settles at 1. Kept at 1.3 or less so the stamp stays clear of the score line.")] public float starPopFrom = 1.3f;
        [Tooltip("Seconds the rays behind a landing star last.")] public float starRayTime = 0.9f;
        [Tooltip("Ray burst size as a multiple of the star size at its widest. 2.6 puts the ray tips 195 px from the star centre (150 px star).")] public float starRayScale = 2.6f;
        [Tooltip("Size of the second set of four rays (turned 45 degrees, so eight in all) against the first.")] public float starRayInner = 0.85f;
        [Tooltip("Seconds after the results open before the score starts counting.")] public float countDelay = 0.3f;
        [Tooltip("Seconds the score takes to count up.")] public float countTime = 1.1f;
        public float scoreFont = 72f;
        [Tooltip("Scale bump of the score when it lands on its value.")] public float scorePunch = 0.22f;
        [Tooltip("Seconds of that bump.")] public float scorePunchTime = 0.3f;
    }
}
