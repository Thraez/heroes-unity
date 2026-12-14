using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of Abilities/Shield.cs (Thorne, Bark Ward). Defaults are the values the code used before part 8.
    /// Timeline windows stay in code.</summary>
    public sealed class ShieldTuning : TuningAsset
    {
        /// <summary>One bark plate: where it locks on the card, its size and its angle.</summary>
        [Serializable]
        public sealed class PlateLook
        {
            [Tooltip("Canvas pixels from the card centre where the plate locks.")] public Vector2 at;
            [Tooltip("Canvas pixels.")] public Vector2 size;
            [Tooltip("Degrees at rest.")] public float rot;
        }

        [Header("Colours")]
        [Tooltip("Rune green from the art.")] public Color moss = new Color(0.56f, 0.86f, 0.25f);
        public Color sap = new Color(0.86f, 1f, 0.55f);
        public Color bark = new Color(0.36f, 0.24f, 0.13f);
        public Color barkLit = new Color(0.55f, 0.39f, 0.22f);
        [Tooltip("Vignette and impact frame colour (#173a20).")] public Color forest = new Color(0.09f, 0.23f, 0.12f);
        [Tooltip("Dust colour of the shove.")] public Color dust = new Color(0.3f, 0.24f, 0.14f, 0.6f);

        [Header("Landmarks on his image")]
        [Tooltip("Local pixels on the 1000 x 1500 char image, centre origin.")] public Vector2 acorn = new Vector2(76, 86);
        public Vector2 runeL = new Vector2(-280, 145);
        public Vector2 runeR = new Vector2(423, 154);

        [Header("Kindle glows")]
        public float runeSize = 220;
        public float runeIntensity = 2.2f;
        public float acornSize = 320;
        public float acornIntensity = 3.2f;
        [Tooltip("Canvas pixels added to every glow.")] public float kindleBase = 40;
        [Tooltip("Throb amount of the glow.")] public float throb = 0.1f;
        [Tooltip("Share of the colour blend towards sap.")] public float kindleBlend = 0.6f;

        [Header("Leaf motes into the acorn")]
        public int moteCount = 22;
        public float moteInward = 300;
        public float moteOrbit = 200;
        public float moteSizeMin = 14;
        public float moteSizeMax = 26;
        public float moteLifeMin = 0.4f;
        public float moteLifeMax = 0.5f;

        [Header("Card frame pulse")]
        public float pulseLife = 0.35f;
        public float pulseIntensity = 2.2f;
        public float pulseThick = 6;
        public float pulseGlow = 0.4f;

        [Header("Shove shockwave")]
        [Tooltip("Canvas pixels below the caster card.")] public Vector2 footOffset = new Vector2(0, -200);
        public float ringR0 = 40;
        public float ringR1 = 620;
        public float ringLife = 0.4f;
        public float ringIntensity = 2.5f;
        public float ringAspect = 0.22f;
        public float glowSize = 320;
        public float glowLife = 0.22f;
        public float glowIntensity = 3f;
        public int dustCount = 6;
        public float dustRadius = 80;
        public float dustSizeMin = 60;
        public float dustSizeMax = 110;
        public float dustLifeMin = 0.4f;
        public float dustLifeMax = 0.6f;

        [Header("Bark plates")]
        public PlateLook[] plates =
        {
            new PlateLook { at = new Vector2(-98, -158), size = new Vector2(46, 165), rot = -4 },
            new PlateLook { at = new Vector2(-102, 4), size = new Vector2(50, 165), rot = 3 },
            new PlateLook { at = new Vector2(-98, 164), size = new Vector2(46, 155), rot = -2 },
            new PlateLook { at = new Vector2(98, -158), size = new Vector2(46, 165), rot = 4 },
            new PlateLook { at = new Vector2(102, 4), size = new Vector2(50, 165), rot = -3 },
            new PlateLook { at = new Vector2(98, 164), size = new Vector2(46, 155), rot = 2 },
            new PlateLook { at = new Vector2(-48, 238), size = new Vector2(106, 40), rot = 2 },
            new PlateLook { at = new Vector2(48, 238), size = new Vector2(106, 40), rot = -3 },
            new PlateLook { at = new Vector2(-48, -238), size = new Vector2(106, 44), rot = -2 },
            new PlateLook { at = new Vector2(48, -238), size = new Vector2(106, 44), rot = 3 },
        };
        [Tooltip("Plates start this far sideways, as a multiple of their lock x.")] public float startSpreadX = 1.6f;
        [Tooltip("Canvas pixels below the card the plates start.")] public float startBelow = 330;
        [Tooltip("Extra canvas pixels below, per row step of three.")] public float startRowStep = 40;
        [Tooltip("Degrees of spin the plates lose while rising.")] public float spin = 70;
        public float startScale = 0.6f;
        public float punch = 0.18f;
        public float grainWidth = 0.4f;
        public float grainHeight = 0.8f;
        public float seamScale = 1.5f;
        public float seamIntensity = 2.2f;
        public float leafSize = 26;
        public float leafIntensity = 2f;
        public float bodyAlpha = 0.95f;
        public float grainAlpha = 0.7f;
        public float seamBase = 0.35f;
        public float leafBase = 0.4f;

        [Header("Boss shove")]
        public float bossGlowSize = 560;
        public float bossGlowLife = 0.3f;
        public float bossGlowIntensity = 3f;
        public float bossRingR0 = 50;
        public float bossRingR1 = 460;
        public float bossRingLife = 0.38f;
        public float bossRingIntensity = 3f;
        public Vector2 lowRingOffset = new Vector2(0, -160);
        public float lowRingR1 = 560;
        public float lowRingLife = 0.4f;
        public float lowRingIntensity = 2.5f;
        public float lowRingAspect = 0.3f;
        public int chipCount = 10;
        public int leafCount = 14;
        public float leafRadius = 120;
        public float leafSpin = 360;
        public float leafSizeMin = 14;
        public float leafSizeMax = 24;
        public float leafLifeMin = 0.5f;
        public float leafLifeMax = 0.8f;

        [Header("Ward lock on each card")]
        public float lockFrameLife = 0.4f;
        public float lockFrameIntensity = 3f;
        public float lockFrameThick = 10;
        public float lockGlowSize = 360;
        public float lockGlowLife = 0.35f;
        public float lockGlowIntensity = 1.8f;
        public float lockGlowPeak = 0.15f;
        public int glintCount = 4;
        public float glintRadius = 150;
        public float glintSpeedMax = 40;
        public float glintSizeMin = 34;
        public float glintSizeMax = 54;
        public int sparkCount = 10;
        public float sparkSpeedMin = 200;
        public float sparkSpeedMax = 500;
        public float sparkGravity = 500;
        public float sparkSpin = 540;
        public float sparkRadius = 90;
        public float sparkIntensity = 2f;
        public float sparkSizeMin = 14;
        public float sparkSizeMax = 22;
        public float cardGlow = 0.5f;
        public float flashAlpha = 0.15f;
    }
}
