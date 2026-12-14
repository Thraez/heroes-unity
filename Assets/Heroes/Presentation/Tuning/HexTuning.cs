using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Hex.cs (Vey Duskling, Shade Mark). Defaults are the values the code used before part 8.
    /// Beat windows, shake and hit-stop strengths and the held-mark fade stay in code.</summary>
    public sealed class HexTuning : TuningAsset
    {
        [Header("Colours")]
        public Color violet = new Color(0.62f, 0.36f, 1f);
        public Color lilac = new Color(0.88f, 0.78f, 1f);
        public Color soot = new Color(0.12f, 0.06f, 0.16f);

        [Header("Positions")]
        [Tooltip("The charcoal stub in the character image's local pixels.")] public Vector2 stub = new Vector2(-60, 200);
        [Tooltip("Where the mark sits on the boss, canvas pixels from its centre.")] public Vector2 flank = new Vector2(70, 30);

        [Header("Scribbled crescent")]
        public float scribbleIntensity = 2.6f;
        public float scribbleJitter = 4;
        public float scribbleTilt = 30;
        public float scribbleLength = 380;
        public float scribbleHeight = 200;
        public float scribbleAlphaRamp = 3;
        [Tooltip("Vignette colour multiplier during the wind-up.")] public float vignetteMul = 0.35f;

        [Header("Chalk dust")]
        public float dustStepX = 120;
        public float dustStartX = -120;
        public float dustStartY = 40;
        public float dustStepY = 30;
        public int dustCount = 8;
        public float dustLifeMin = 0.3f;
        public float dustLifeMax = 0.5f;
        public float dustSpeedMin = 30;
        public float dustSpeedMax = 120;
        public float dustSizeMin = 8;
        public float dustSizeMax = 16;
        public float dustRadius = 30;
        public float dustGravity = 300;
        public float dustIntensity = 2f;

        [Header("Flung crescent")]
        public Vector2 fromOffset = new Vector2(0, 20);
        public float throwGlowSize = 220;
        public float throwGlowLife = 0.16f;
        public float throwGlowIntensity = 3f;
        public Vector2 thrownSize = new Vector2(180, 96);
        public float thrownIntensity = 3.2f;
        [Tooltip("Sideways bow of the flight arc, canvas pixels.")] public float arc = 140;
        [Tooltip("Spin in degrees per second.")] public float spin = 1400f;
        public float thrownMix = 0.3f;
        public float boltLife = 0.27f;
        public float boltWidth = 50;
        public float boltIntensity = 2.4f;
        public int boltHead = 8;

        [Header("Impact burst")]
        public float punch = 0.7f;
        public float glowSize = 420;
        public float glowLife = 0.24f;
        public float glowIntensity = 3.5f;
        public float ringFrom = 30;
        public float ringTo = 260;
        public float ringLife = 0.3f;
        public float ringWidth = 3f;
        public float puffAlpha = 0.6f;
        public int puffCount = 5;
        public float puffRadius = 60;
        public float puffSizeMin = 60;
        public float puffSizeMax = 110;
        public int fleckCount = 18;
        public float fleckLifeMin = 0.3f;
        public float fleckLifeMax = 0.5f;
        public float fleckSpeedMin = 300;
        public float fleckSpeedMax = 700;
        public float fleckSizeMin = 10;
        public float fleckSizeMax = 20;
        public float fleckGravity = 600;
        public float fleckSpin = 400;
        public float fleckIntensity = 2.5f;
        public float flashAlpha = 0.18f;
        public int markPin = 5;

        [Header("Brand: dark disc")]
        public float discSize = 300;
        public float discAlpha = 0.55f;

        [Header("Brand: rune ring")]
        public float ringIntensity = 3f;
        public float ringSize = 230;
        public float ringPulse = 0.06f;
        public float ringPulseSpeed = 22f;

        [Header("Brand: runes")]
        public int runeCount = 6;
        public float runeIntensity = 3f;
        public float runeStep = 60;
        public float runeTurn = 70f;
        public float runeRadius = 115;
        public float runeSize = 34;

        [Header("Brand: crescent")]
        public float brandIntensity = 3.5f;
        public float brandTilt = 30;
        public Vector2 brandSize = new Vector2(190, 100);
        public float brandPulseBase = 0.85f;
        public float brandPulse = 0.15f;
        public float brandMix = 0.4f;
    }
}
