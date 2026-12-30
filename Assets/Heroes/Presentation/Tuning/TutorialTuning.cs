using System.Collections.Generic;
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
        public string heroText = "Gems power the hero of their colour. This one attacked and gained charge.";
        [Tooltip("The same step when the hero that attacked is known. {0} is the colour, {1} the hero.")] public string heroNamedText = "Your {0} match made {1} attack. The charge bar under {1} filled a little too.";
        [Tooltip("Keep it to two lines in the panel.")] public string lineText = "This box shows who the boss hits next, and when. A red ring marks that hero.";
        public string fillText = "Keep matching until one hero's charge bar is full.";
        [Tooltip("Shown when Tap to fire is on.")] public string castTapText = "Fully charged! Tap the hero to cast.";
        [Tooltip("Shown when Tap to fire is off: full bars cast on their own.")] public string castAutoText = "Its charge bar filled, so this hero cast its ability on its own.";
        [Tooltip("When the board has a swap that matches four or more.")] public string specialSwapText = "Swap here to match four. That makes a special gem.";
        [Tooltip("When the board has no such swap.")] public string specialText = "Match four or more at once to make a special gem.";
        public string breakText = "Damage fills the daze meter. Full, the boss skips a hit and takes 50% more.";
        public string downText = "A hero falls at zero health. If all five fall, you lose.";
        [Tooltip("The same step with Wounded heroes on.")] public string woundedText = "At zero health a hero is wounded and hits at half strength. If all five are, you lose.";
        [Tooltip("Shown on the hint line when the tutorial ends.")] public string doneText = "Well done. Bring the boss's health to zero to win!";

        [Header("Buttons")]
        public string nextLabel = "Next";
        public string lastLabel = "Got it";
        public string skipLabel = "Skip tutorial";
        [Tooltip("{0} is the step, {1} the number of steps.")] public string stepLabel = "Step {0} of {1}";

        [Header("Hints (once each, the first time it happens)")]
        public string hintSpecial = "Special gem! Match it to set it off.";
        public string hintMega = "Mega soon! Deal the damage shown to stop it.";
        public string hintDown = "A hero is down. Lose all five and the fight is lost.";
        public string hintBreak = "Boss dazed! It skips its next hit.";
        public string hintBlocked = "A swap only counts if it makes a match.";
        [Tooltip("Seconds a hint stays up.")] public float hintSeconds = 3.5f;
        [Tooltip("Seconds it fades out at the end.")] public float hintFade = 0.4f;
        public float hintWidth = 1000;
        [Tooltip("Centre height of the hint pill. It covers the dazed tag (y 1916 to 1980) and stays above the hero bubbles (up to 1760) and under the trait and next-attack boxes (from 1994).")] public float hintCentreY = 1950;
        public float hintHeight = 84;
        [Tooltip("Longer lines shrink to 28.")] public float hintFont = 36;
        public float hintIcon = 48;
        public Color hintFill = new Color(0.047f, 0.055f, 0.102f, 0.94f);
        [Tooltip("The bar in the pill that runs out with the hint's time.")] public float hintBarHeight = 6;
        public Color hintBarBack = new Color(1f, 1f, 1f, 0.14f);

        [Header("Panel")]
        public float panelWidth = 1000;
        [Tooltip("Top edge of the panel when the subject is the board: over the boss, under the daze meter.")] public float panelSceneTop = 2168;
        [Tooltip("Top edge of the panel when the subject is a hero or on the boss plate: over the board, under the arrow that points at a hero.")] public float panelBoardTop = 986;
        public float stepFont = 30;
        public float lineFont = 42;
        [Tooltip("The dot of each step: across, and the space between two.")] public Vector2 stepDot = new Vector2(22, 10);
        public Color stepDotDone = new Color(1f, 0.843f, 0.369f, 0.5f);
        public Color stepDotNext = new Color(1f, 1f, 1f, 0.14f);
        [Tooltip("Width of Skip beside Next, and beside the line on steps without Next. It is as high as the other quiet buttons (MenuTuning).")] public Vector2 skipWidths = new Vector2(330, 236);

        [Header("Dim and pointers")]
        [Tooltip("Laid over everything that is not the subject.")] public Color dim = new Color(0f, 0f, 0f, 0.62f);
        [Tooltip("Ring and arrow colour.")] public Color pointer = new Color(1f, 0.843f, 0.369f, 1f);
        [Tooltip("Gap in pixels between the subject and the hole in the dim.")] public float holePad = 12;
        [Tooltip("Gap in pixels between the subject and its ring.")] public float ringPad = 18;
        public float ringThick = 8;
        [Tooltip("Swap step: gap between the two gems and the one ring round both.")] public float swapRingPad = 8;
        [Tooltip("Steps about a hero light the figure and the strip under it. Pixels added over the body rect, for the hair and the ready bubble.")] public float heroRoomTop = 70;
        [Tooltip("The same steps: gap to the hole, gap to the ring's outer edge, ring thickness. Small, so the ring stays off the next hero.")] public Vector3 heroRing = new Vector3(4, 10, 6);
        [Tooltip("Daze step: pixels added left of the meter (its icon), above and below, and right (its label).")] public Vector3 dazeRoom = new Vector3(54, 10, 226);
        [Tooltip("Daze step: gap to the ring's outer edge and its thickness. Small and still, so the ring stays off the health bar.")] public Vector2 dazeRing = new Vector2(6, 5);
        [Tooltip("Ring alpha: base and swing of its breathing.")] public Vector2 ringPulse = new Vector2(0.75f, 0.25f);
        [Tooltip("Breaths a second.")] public float ringSpeed = 1.6f;
        [Tooltip("Arrow width and height.")] public Vector2 arrowSize = new Vector2(70, 60);
        [Tooltip("Pixels the arrow bobs towards its subject.")] public float arrowBob = 12;
        [Tooltip("Seconds of one swipe shown by the hand: press, slide, lift.")] public float handPeriod = 1.5f;
        [Tooltip("Fingertip size in pixels.")] public float handSize = 74;
        [Tooltip("See-through, so the gem under the fingertip still shows.")] public Color hand = new Color(1f, 1f, 1f, 0.7f);
        [Tooltip("Size of the painted hand (ui-finger) in pixels, and where its fingertip is on the picture, 0 to 1 from the bottom left.")] public float fingerSize = 200;
        public Vector2 fingerTip = new Vector2(0.06f, 0.95f);
        [Tooltip("The dark rim round the fingertip.")] public Color handEdge = new Color(0.03f, 0.04f, 0.08f, 0.95f);
        [Tooltip("Rim width in pixels.")] public float handEdgeWidth = 7;
        [Tooltip("The faint line the fingertip leaves behind.")] public Color handTrail = new Color(1f, 1f, 1f, 0.35f);

        // Lines the tutorial shipped with before the new fight screen, and what they say now. Resources/Tuning/TutorialTuning
        // still holds the old ones, and an asset wins over the defaults above.
        static readonly Dictionary<string, string> newWords = new Dictionary<string, string>
        {
            { "Gems power the hero of their colour. This one attacked and filled its bar.", "Gems power the hero of their colour. This one attacked and gained charge." },
            { "This line shows who the boss hits next, and when. Corners mark that hero.", "This box shows who the boss hits next, and when. A red ring marks that hero." },
            { "Keep matching. Fill a hero's bar to the top.", "Keep matching until one hero's charge bar is full." },
            { "Full bar! Tap the hero to cast.", "Fully charged! Tap the hero to cast." },
            { "Its bar filled, so this hero cast its ability on its own.", "Its charge bar filled, so this hero cast its ability on its own." },
            { "Damage fills this bar. Full, the boss skips a hit and takes 50% more.", "Damage fills the daze meter. Full, the boss skips a hit and takes 50% more." },
            { "Boss broken! It skips its next hit.", "Boss dazed! It skips its next hit." },
        };

        /// <summary>A line as the game shows it: one that still has the old words gets the new ones, anything typed in the Inspector stays.</summary>
        public static string Now(string line) => line != null && newWords.TryGetValue(line, out var s) ? s : line;
    }
}
