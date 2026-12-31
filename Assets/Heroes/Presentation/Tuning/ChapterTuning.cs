using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The chapter page (Screens/ChapterScreen.cs): the path of fights, the card of the chosen fight, and the one line a
    /// fight shows when its new thing first appears (Screens/TutorialCoach.cs). Sizes are canvas pixels of the 1080 x 2400 design.
    /// </summary>
    public sealed class ChapterTuning : TuningAsset
    {
        static Color H(int rgb, float a = 1f) { var c = (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); c.a = a; return c; }

        [Header("The path")]
        [Tooltip("Size of a boss picture on the path.")] public float face = 116;
        [Tooltip("Size of the next fight's picture.")] public float faceNext = 146;
        [Tooltip("How far the path swings to each side of the middle.")] public float swing = 250;
        [Tooltip("How much of a swing one step makes. 0.5 goes from side to side.")] public float turn = 0.36f;
        [Tooltip("Space above the first and under the last fight.")] public float pathEnds = 84;
        [Tooltip("Width of the words beside a picture, and the gap to it.")] public Vector2 words = new Vector2(430, 26);
        [Tooltip("How far the words move up where the way on starts under them, and down where the way here ends over them, so the dots do not run through the stars.")] public Vector2 wordsOff = new Vector2(18, 8);
        public float nameFont = 36;
        public float star = 34;
        [Tooltip("The special level: how far from the middle of the page, and how far under the fight that opens it; the size of its picture; the dots of its side trail.")] public Vector2 special = new Vector2(330, -20);
        public float specialFace = 112;
        public int specialDots = 3;
        [Tooltip("The same on the forking path: at the edge, level with its fight, with its words between the two.")] public Vector2 specialFork = new Vector2(446, 0);
        [Tooltip("The dots between two fights: their size and the space from one to the next.")] public Vector2 dot = new Vector2(12, 30);
        [Tooltip("Dots of the way already walked, and of the way ahead.")] public Color dotDone = H(0xe9c877);
        public Color dotAhead = H(0x8a7444, 0.55f);
        [Tooltip("The round number on a picture.")] public float badge = 48;
        public Color badgeFill = H(0x0a0d18, 0.95f);
        [Tooltip("The light round the next fight: how far it reaches, how strong, and how much and how often it breathes (Reduced motion: still).")] public float glowReach = 74;
        public Color glow = H(0xe9c877, 0.55f);
        public Vector2 glowBreathe = new Vector2(0.18f, 0.5f);
        [Tooltip("The gold ring round the picked fight: how thick, and how far off the picture.")] public Vector2 ring = new Vector2(6, 10);
        [Tooltip("The colour of the hard fight's mark and ring.")] public Color hard = H(0xff6e5a);
        [Range(0, 1), Tooltip("Strength of the words of a fight that is not open yet.")] public float lockedInk = 0.55f;

        [Header("A fork: two bosses, one to choose")]
        [Tooltip("How far each of the two bosses sits from the middle, and where a plain fight sits on a page with forks.")] public Vector2 forkX = new Vector2(280, 0);
        [Tooltip("How far a plain fight that follows a plain one steps aside on that page, and how much further off the words of a plain fight stand, so the dots do not run through its stars.")] public Vector2 forkAside = new Vector2(150, 44);
        [Tooltip("Size of the check on a boss that was beaten.")] public float forkCheck = 44;
        [Range(0, 1), Tooltip("Strength of the trail through the way not taken.")] public float forkPassed = 0.45f;
        [Tooltip("The two halves of the card: the picture, the question, the space between them and inside, and the least height of the question.")] public float forkFace = 104;
        public float forkFont = 32;
        public float forkGap = 18, forkPad = 20, forkAsk = 84;

        [Header("The card of the picked fight")]
        public float cardPad = 30;
        public float cardFace = 132;
        public float cardNameFont = 46;
        public float cardLineFont = 34;
        [Tooltip("The least height of the line that says what is new, so the card does not jump between fights.")] public float cardLineHeight = 88;

        [Header("Heroes on the path")]
        [Tooltip("Size of the face of a hero a fight brings, and of each of the faces of a choice.")] public Vector2 joinFace = new Vector2(92, 74);
        [Tooltip("Gap from the fight's picture to that face, and how far the faces of a choice lie apart.")] public Vector2 joinGap = new Vector2(16, 40);
        [Tooltip("Size of the faces on the card of the picked fight and on the star line.")] public float joinCardFace = 76;
        [Tooltip("Height of the bar on the star line.")] public float starBar = 18;

        [Tooltip("Tint of the picture of a hero not won yet on the team page, and the least height of that card.")] public Color notWon = new Color(0.26f, 0.27f, 0.34f, 1);
        public float notWonHeight = 250;

        [Header("A hero joins (Screens/JoinScreen.cs)")]
        [Tooltip("Seconds until the hero stands, the flash, the words are in, the buttons answer. Keep the last under 2.")] public Vector4 joinTime = new Vector4(0.35f, 0.85f, 1.35f, 1.7f);
        [Tooltip("The middle of the cheering hero, from the middle of the page's top edge, and their size.")] public Vector2 joinFigure = new Vector2(0, -900);
        public Vector2 joinFigureSize = new Vector2(1080, 1260);
        [Tooltip("The cheering picture ends at the waist: where it has gone into the dark, from the top edge, and how tall that fade is.")] public Vector2 joinFigureFoot = new Vector2(1490, 420);
        [Tooltip("Height of the splash, and of the fade at its foot.")] public float joinSplash = 1620;
        public float joinFade = 620;
        [Tooltip("How much bigger the splash starts.")] public float joinZoom = 1.16f;
        public int joinRays = 14;
        [Tooltip("Strength of the hard rays behind the hero. The rising light in front of them carries the picture.")] public float joinRayAlpha = 0.12f;
        [Tooltip("The light that rises behind the cheering hero: its middle from the middle of the page's top edge, its size, and its strength.")] public Vector2 joinLight = new Vector2(0, -770);
        public float joinLightSize = 1700, joinLightAlpha = 0.9f;
        public int joinSparks = 26;
        [Tooltip("Side edge of the words and buttons, and the foot of the words over the bottom edge.")] public float joinSide = 70;
        public float joinWordsY = 330;
        public float joinNameFont = 104;
        public float joinTextFont = 38;

        [Header("Choose a hero (Screens/ChoiceScreen.cs)")]
        public float choiceGap = 18;
        [Tooltip("Height of the picture on a card, and the side edge of the words.")] public float choicePicture = 1100;
        public float choiceFont = 34;
        public float choicePad = 22;
        [Tooltip("Tint of the heroes not picked, once one is.")] public Color choiceDim = new Color(0.45f, 0.45f, 0.5f, 1);
        [Tooltip("Least height of the box about the picked hero, so the cards do not jump.")] public float choiceAbout = 350;

        [Header("The Heroes page and the page of one hero (Screens/HeroesScreen.cs)")]
        [Tooltip("Height of a hero's card, and of the words at its foot.")] public float heroesCard = 388;
        public float heroesWords = 122;
        public float heroesGap = 14;
        public float heroesGem = 40;
        [Tooltip("Tint of the picture of a hero not won yet.")] public Color heroesNotWon = new Color(0.36f, 0.37f, 0.44f, 1);
        [Tooltip("Top of the words over the bottom edge, so the name stands still from hero to hero, and the sizes of the name and the text.")] public float heroWordsY = 905;
        public float heroNameFont = 84;
        public float heroTextFont = 34;
        [Tooltip("Seconds a turn to the next hero takes, and how far the picture comes in from the side. Reduced motion: at once.")] public Vector2 heroTurn = new Vector2(0.22f, 140);
        [Range(0, 1), Tooltip("Share of the screen's width a swipe has to cover.")] public float heroSwipe = 0.12f;

        [Header("The strip on the results of a won fight (Screens/ResultsScreen.cs)")]
        [Tooltip("Size of the won fight, of the next one, and of the hero it brings.")] public Vector3 stripFace = new Vector3(92, 116, 80);
        [Tooltip("Size of the check on the won fight.")] public float stripCheck = 44;
        [Tooltip("Dots between the two.")] public int stripDots = 4;
        [Tooltip("Seconds the check takes to land, after the last star, and how big it starts.")] public Vector2 stripStamp = new Vector2(0.28f, 2.2f);

        [Header("The line in the fight")]
        [Tooltip("Seconds the line stays after the thing it is about was done, or was on screen, before it fades.")] public float teachSeconds = 7f;
        [Tooltip("How long the board must be calm with the new thing on it before the line comes up: normally, and for the boss's huge attack, whose banner goes first.")] public Vector2 teachWait = new Vector2(0.25f, 1.6f);
        [Tooltip("The start line (swap) stays until the first swap, and at least this long.")] public float teachLeast = 1.5f;
        [Tooltip("Share of the charge bar the second fullest hero needs before the line about two bars comes up.")] public float teachBars = 0.45f;
        [Tooltip("Share of health at or under which a hero counts as hurt for the line about heals.")] public float teachHurt = 0.7f;
        [Tooltip("How far the line about the boss's next attack sits under its usual place, so it does not cover that box.")] public float teachLower = 64;
        [Tooltip("Gap from the thing to its ring, and the ring's thickness.")] public Vector2 teachRing = new Vector2(12, 7);
    }
}
