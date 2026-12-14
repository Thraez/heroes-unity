using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Stash.cs (Quill, Stash). Defaults are the values the code used before part 8.
    /// Timeline windows and the lift and fly times stay in code.</summary>
    public sealed class StashTuning : TuningAsset
    {
        [Header("Colours")]
        public Color ink = new Color(0.14f, 0.06f, 0.2f);
        public Color gleam = new Color(0.9f, 0.82f, 1f);
        public Color dusk = new Color(0.7f, 0.48f, 1f);
        [Tooltip("The vignette is the dusk colour times this.")] public float vignetteDim = 0.25f;
        [Tooltip("Second colour of the ink flecks.")] public Color fleckInk = new Color(0.3f, 0.15f, 0.4f);

        [Header("Glint on her hand")]
        [Tooltip("Local pixels on the 1000 x 1500 char image, centre origin.")] public Vector2 hand = new Vector2(120, 160);
        public float glintIntensity = 4f;
        [Tooltip("Degrees per second.")] public float glintSpin = 200f;
        [Tooltip("Canvas pixels at full size.")] public float glintSize = 200;

        [Header("Ink curls and motes on the hand")]
        public float curlAlpha = 0.8f;
        public int curlCount = 8;
        public float curlInward = 220;
        public float curlOrbit = 240;
        public float curlLifeMin = 0.4f;
        public float curlLifeMax = 0.5f;
        public float curlSizeMin = 50;
        public float curlSizeMax = 90;
        public float curlSizeGrow = 0.6f;
        public int moteCount = 12;
        public float moteInward = 200;
        public float moteOrbit = 240;
        public float moteLifeMin = 0.4f;
        public float moteLifeMax = 0.5f;
        public float moteSizeMin = 6;
        public float moteSizeMax = 12;

        [Header("The quill flick")]
        [Tooltip("Canvas pixels above the card top where the quill leaves.")] public Vector2 fromOffset = new Vector2(0, 20);
        [Tooltip("Canvas pixels from the boss centre where it lands.")] public Vector2 hitOffset = new Vector2(30, -20);
        public float ringR0 = 20;
        public float ringR1 = 110;
        public float ringLife = 0.18f;
        public float ringIntensity = 2.6f;
        public float quillLife = 0.27f;
        public float quillWidth = 40;
        public float quillIntensity = 4f;

        [Header("Hit on the boss")]
        public float hitGlowSize = 320;
        public float hitGlowLife = 0.2f;
        public float hitGlowIntensity = 3.5f;
        public float hitGlowPeak = 0.08f;
        public float hitRingR0 = 24;
        public float hitRingR1 = 200;
        public float hitRingLife = 0.25f;
        public float hitRingIntensity = 3f;
        public int fleckCount = 12;
        public float fleckLifeMin = 0.3f;
        public float fleckLifeMax = 0.5f;
        public float fleckSpeedMin = 300;
        public float fleckSpeedMax = 700;
        public float fleckSizeMin = 10;
        public float fleckSizeMax = 20;
        public float fleckGravity = 1200;
        public float fleckIntensity = 1f;

        [Header("The pickpocket")]
        [Tooltip("Canvas pixels from the card top where the gem lands.")] public Vector2 cardOffset = new Vector2(0, -60);
        public float cellRingR0 = 30;
        public float cellRingR1 = 110;
        public float cellRingLife = 0.2f;
        public float cellRingIntensity = 3f;
        public int cellGlintCount = 4;
        [Tooltip("Canvas pixels the gem pops up out of its cell.")] public float liftHeight = 70;
        [Tooltip("Canvas pixels above the higher of cell and card that the arc peaks.")] public float arcPeak = 260;
        public float ghostIntensity = 2.4f;
        public float ghostSize = 190;
        public float ghostAlpha = 0.8f;
        [Tooltip("Gem alpha material strength.")] public float gemMat = 1.2f;
        [Tooltip("Degrees the gem spins in flight.")] public float gemSpin = 540;
        public float gemSizeStart = 130;
        public float gemSizeEnd = 80;
        [Tooltip("Extra size at the lift pop (0.2 = 20%).")] public float gemPop = 0.2f;
        public int trailSteps = 6;
        public int trailGlintCount = 2;

        [Header("The catch")]
        public float catchGlowSize = 300;
        public float catchGlowLife = 0.22f;
        public float catchGlowIntensity = 3.5f;
        public float catchRingR0 = 120;
        public float catchRingR1 = 30;
        public float catchRingLife = 0.18f;
        public float catchRingIntensity = 3f;
        public int catchGlintCount = 6;
        public float cardGlow = 0.5f;
        [Tooltip("Canvas pixels above the card for the STASHED word.")] public Vector2 wordOffset = new Vector2(0, 120);
        public float wordSize = 40;
        public float wordLife = 0.5f;
        public float wordRise = 50;
        public float wordPop = 1.4f;
        public float refillGlowSize = 200;
        public float refillGlowLife = 0.2f;
        public float refillGlowIntensity = 2.6f;
    }
}
