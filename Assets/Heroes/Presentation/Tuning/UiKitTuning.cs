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
    }
}
