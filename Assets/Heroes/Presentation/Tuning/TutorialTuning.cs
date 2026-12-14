using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The first-fight tutorial and the hints after it (Screens/TutorialCoach.cs, TutorialOverlay.cs, TutorialGate.cs): the
    /// fight it runs, every line it says, and where its panel, pointers and hint line sit. Positions are canvas pixels of the
    /// 1080 x 2400 design, measured from the bottom left. Keep each line short: one or two lines in the panel.
    /// </summary>
    public sealed class TutorialTuning : TuningAsset
    {
        [Header("The tutorial fight")]
        [Tooltip("Seed of the guided fight, so the first board is always the same.")] public int seed = 7;
        [Tooltip("Boss of the guided fight: 0 Colossus, 1 Warden, 2 Tyrant, 3 Swarm. The Colossus is the slowest.")] public int boss = 0;
        [Tooltip("Hero pick (0 to 2) per colour for the guided fight.")] public int[] team = { 1, 1, 1, 1, 1 };
        [Tooltip("Fights after the first launch that still show hints (the guided fight counts as one).")] public int hintFights = 5;
        [Tooltip("Seconds a step may wait for the board to settle before it is skipped, so the player is never stuck.")] public float stepWaitLimit = 10f;

        [Header("Step lines")]
        public string swapText = "Swipe these two gems to line up three.";
        public string heroText = "Your match made this hero attack and fill its bar.";
        public string lineText = "This line shows who the boss hits next, and when.";
        public string fillText = "Keep matching. Fill a hero's bar to the top.";
        [Tooltip("Shown when Tap to fire is on.")] public string castTapText = "Full bar! Tap the hero to cast.";
        [Tooltip("Shown when Tap to fire is off: full bars cast on their own.")] public string castAutoText = "A full bar casts the hero's ability on its own.";
        [Tooltip("When the board has a swap that matches four or more.")] public string specialSwapText = "Swap here to match four. That makes a special gem.";
        [Tooltip("When the board has no such swap.")] public string specialText = "Match four or more at once to make a special gem.";
        public string breakText = "Damage fills this break bar. Full, the boss skips a hit.";
        public string downText = "Heroes fall at zero health. Lose all five and you lose.";
        [Tooltip("Shown on the hint line when the tutorial ends.")] public string doneText = "Well done. Now beat the boss!";

        [Header("Buttons")]
        public string nextLabel = "Next";
        public string lastLabel = "Got it";
        public string skipLabel = "Skip tutorial";
        [Tooltip("{0} is the step, {1} the number of steps.")] public string stepLabel = "Step {0} of {1}";

        [Header("Hints (once each, the first time it happens)")]
        public string hintSpecial = "Special gem! Match it to set it off.";
        public string hintMega = "Mega coming! Deal the damage shown to break it.";
        public string hintDown = "A hero is down. Lose all five and the fight is lost.";
        public string hintBreak = "Boss broken! It skips its next hit.";
        public string hintBlocked = "A swap only counts if it makes a match.";
        [Tooltip("Seconds a hint stays up.")] public float hintSeconds = 3.5f;
        [Tooltip("Seconds it fades out at the end.")] public float hintFade = 0.4f;
        [Tooltip("Centre height of the hint line: over the boss, clear of the next-attack line (y 1680 to 1736).")] public float hintY = 1960;
        public float hintWidth = 1000;

        [Header("Panel")]
        [Tooltip("Panel centre when the subject is the board or the cards: over the boss, under the health bar and pause button.")] public float panelTopY = 2010;
        [Tooltip("Panel centre when the subject is in the boss panel or the cards row: over the dimmed board.")] public float panelMidY = 1180;
        public float panelWidth = 1000;

        [Header("Dim and pointers")]
        [Tooltip("Laid over everything that is not the subject.")] public Color dim = new Color(0f, 0f, 0f, 0.62f);
        [Tooltip("Ring and arrow colour.")] public Color pointer = new Color(1f, 0.843f, 0.369f, 1f);
        [Tooltip("Gap in pixels between the subject and the hole in the dim.")] public float holePad = 12;
        [Tooltip("Gap in pixels between the subject and its ring.")] public float ringPad = 18;
        public float ringThick = 8;
        [Tooltip("Ring alpha: base and swing of its breathing.")] public Vector2 ringPulse = new Vector2(0.75f, 0.25f);
        [Tooltip("Breaths a second.")] public float ringSpeed = 1.6f;
        [Tooltip("Arrow width and height.")] public Vector2 arrowSize = new Vector2(70, 60);
        [Tooltip("Pixels the arrow bobs towards its subject.")] public float arrowBob = 12;
        [Tooltip("Seconds of one swipe shown by the hand: press, slide, lift.")] public float handPeriod = 1.5f;
        [Tooltip("Fingertip size in pixels.")] public float handSize = 74;
        public Color hand = new Color(1f, 1f, 1f, 0.95f);
        public Color handEdge = new Color(0.08f, 0.1f, 0.16f, 0.9f);
        [Tooltip("The faint line the fingertip leaves behind.")] public Color handTrail = new Color(1f, 1f, 1f, 0.35f);
    }
}
