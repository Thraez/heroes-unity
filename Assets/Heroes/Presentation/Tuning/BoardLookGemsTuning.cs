using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Look numbers of BoardLookGems.cs, the painted gem sprites. Gems are painted once and cached, so a change shows
    /// after the next play start. The outlines of the cuts stay in code.
    /// </summary>
    public sealed class BoardLookGemsTuning : TuningAsset
    {
        [Header("Ice crystal colours")]
        public Color iceCore = new Color(0.62f, 0.85f, 1f);
        public Color iceGlow = new Color(0.92f, 0.98f, 1f);
        public Color iceDark = new Color(0.12f, 0.24f, 0.4f);

        [Header("Prism colours")]
        public Color prismCore = new Color(0.85f, 0.85f, 0.95f);
        public Color prismDark = new Color(0.14f, 0.12f, 0.22f);
        [Tooltip("Saturation of the prism's rainbow table.")] public float prismTableSat = 0.22f;
        [Tooltip("How far the prism table leans to the rainbow (0 white, 1 full).")] public float prismTableMix = 0.6f;
        public float prismFacetSat = 0.55f, prismFacetLow = 0.72f, prismFacetGain = 0.28f, prismHueShift = 0.08f;

        [Header("Light and shading")]
        [Tooltip("Direction the light comes from (x right, y up); it is normalised.")] public Vector2 light = new Vector2(-0.55f, 0.83f);
        [Tooltip("Dark outline stroke: how far the dark colour goes to black (0 to 1).")] public float outlineBlack = 0.45f;
        [Tooltip("Outline width in gem units (the gem is 2 wide).")] public float outlineWidth = 0.05f;
        [Tooltip("Facet brightness swing between neighbouring crown facets on brilliant cuts.")] public float sparkleSwing = 0.1f;
        [Tooltip("How much darker the crown gets towards the rim (0.14 = 14%).")] public float crownDarken = 0.14f;
        public float tableGlow = 0.15f, tableGlowGain = 0.45f;
        public float noiseBase = 0.94f, noiseGain = 0.12f, noiseScale = 3.2f;

        [Header("Seams and rim")]
        [Tooltip("Width of crown ridges in pixels.")] public float ridgePx = 1.3f;
        [Tooltip("Width of the table edge seam in pixels.")] public float tableSeamPx = 1.2f;
        public float stepSeam = 0.7f, stepSeamPx = 1.1f;
        [Tooltip("How strongly the seams show (0 to 1).")] public float seamStrength = 0.45f;
        [Tooltip("How far the seam on a lit facet leans to white.")] public float seamLight = 0.4f;
        public float rimWidth = 0.05f, rimStrength = 0.55f;

        [Header("Specular highlights")]
        public Vector2 streakAt = new Vector2(-0.26f, 0.3f);
        public Vector2 streakSize = new Vector2(0.24f, 0.1f);
        public float streakAngle = -35f, streakStrength = 0.8f;
        public Vector2 dotAt = new Vector2(0.26f, -0.3f);
        public float dotSize = 0.07f, dotStrength = 0.55f;

        [Header("Blast mark")]
        public Color blastFuse = new Color(0.13f, 0.06f, 0.04f);
        public float blastRingAt = 0.31f, blastRingHalf = 0.035f, blastRingSoft = 0.015f, blastRingStrength = 0.9f;
        public float blastCoreRadius = 0.29f;
        public Color blastFireOuter = new Color(1f, 0.85f, 0.6f);
        public Color blastFireInner = new Color(1f, 0.97f, 0.78f);
        public float blastFireBase = 0.75f;
        [Tooltip("Plus arms start past this radius and fade out by the second.")] public float plusStart = 0.33f, plusEnd = 0.78f, plusFade = 0.2f;
        public float plusEdge = 0.075f, plusEdgeSoft = 0.015f, plusEdgeStrength = 0.75f, plusWhite = 0.045f, plusWhiteSoft = 0.015f;
        [Tooltip("How soft the blast mark is. 0 is the hard look from before 15 Dec: a white crosshair with dark edges in a dark ring, which read as a target reticle laid on the gem. Toward 1 the arms turn into tapered rays of light in the gem's own pale colour with feathered edges, the dark edge and the fuse ring fade back, and the core gets a warm halo. The plus stays: it shows the row and column the blast clears.")]
        [Range(0, 1)] public float plusSoft = 0.65f;

        [Header("Prism pip")]
        public Color pipRing = new Color(0.08f, 0.06f, 0.12f);
        public float pipRadius = 0.3f, pipRingHalf = 0.03f, pipRingSoft = 0.015f, pipRingStrength = 0.92f, pipInset = 0.02f;
        public float pipLiftBase = 0.25f, pipLiftGain = 0.7f;
        public Vector2 pipHighlightAt = new Vector2(-0.09f, 0.1f);
        public float pipHighlightSize = 0.1f, pipHighlightStrength = 0.7f;

        [Header("Prism sparkle")]
        public Vector2 sparkleAt = new Vector2(-0.3f, 0.34f);
        public float sparkleSize = 0.42f, sparkleArm = 9f, sparkleCore = 0.18f;
    }
}
