using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Look numbers of Abilities/Ban.cs and Abilities/BanSig.cs (Wren Gloamweaver, Eclipse). Positions are canvas pixels of
    /// the 1080 x 2400 design; times marked "timeline" are cutscene timeline seconds (impact at 0.9, end at 1.2), which
    /// the full mode stretches on its own, so the same numbers read in fast and full mode.
    /// </summary>
    public sealed class BanTuning : TuningAsset
    {
        [Header("Colours")]
        [Tooltip("Pale corona light around the moon and the diamond ring flare.")] public Color corona = new Color(1f, 0.9f, 0.75f);
        [Tooltip("Dusk violet: threads, rings, the veil halo.")] public Color dusk = new Color(0.6f, 0.4f, 1f);
        [Tooltip("The black moon and the dark side of the crescent cut.")] public Color moon = new Color(0.03f, 0.015f, 0.05f);
        [Tooltip("Moth wings (additive, so this is a light colour).")] public Color moth = new Color(0.86f, 0.72f, 1f);
        [Tooltip("The drained colour laid over each banned gem.")] public Color drained = new Color(0.3f, 0.27f, 0.38f);

        [Header("Wind-up thread")]
        [Tooltip("Point on the portrait (local to the char art) where the thread reaches her hand.")] public Vector2 hand = new Vector2(60, 240);
        [Tooltip("Canvas pixels the thread grows down to.")] public float threadLength = 900;
        [Tooltip("Thread width, canvas pixels.")] public float threadWidth = 6;

        [Header("Eclipse over the boss")]
        [Tooltip("Canvas pixels above the boss centre where the moon and corona sit.")] public float skyAbove = 40;
        [Tooltip("Corona glow diameter at full size.")] public float coronaSize = 640;
        [Tooltip("Corona grows by this much at totality.")] public float coronaTotality = 300;
        [Tooltip("Thin corona ring diameter.")] public float coronaRing = 360;
        [Tooltip("Moon disc diameter.")] public float moonSize = 340;
        [Tooltip("Where the moon starts its slide, relative to the corona centre.")] public Vector2 moonFrom = new Vector2(-420, 110);
        [Tooltip("Dusk laid over the boss panel as the moon covers the light (alpha at totality).")] [Range(0, 1)] public float duskAlpha = 0.55f;
        [Tooltip("Dusk left over the boss panel after the hit, until the shot ends.")] [Range(0, 1)] public float duskAfter = 0.3f;
        [Tooltip("Visible boss panel under the top letterbox: centre.")] public Vector2 panelCentre = new Vector2(540, 1910);
        [Tooltip("Visible boss panel under the top letterbox: size.")] public Vector2 panelSize = new Vector2(1000, 520);

        [Header("Hit: diamond ring and crescent cut")]
        [Tooltip("Diamond ring flare position from the corona centre.")] public Vector2 diamond = new Vector2(120, 110);
        [Tooltip("Diamond ring star size.")] public float diamondSize = 380;
        [Tooltip("Crescent cut length and thickness across the boss.")] public Vector2 cutSize = new Vector2(820, 200);
        [Tooltip("Crescent cut tilt, degrees.")] public float cutAngle = -24;
        [Tooltip("Timeline seconds after the hit the cut takes to sweep open.")] public float cutOpen = 0.05f;
        [Tooltip("Timeline seconds after the hit the cut starts to fade, and is gone.")] public Vector2 cutFade = new Vector2(0.16f, 0.34f);

        [Header("Painted -fx plate over the boss panel (skipped when the hero has none)")]
        [Tooltip("Peak alpha of the plate, added over the boss panel.")] [Range(0, 1)] public float plateAlpha = 0.85f;
        [Tooltip("Plate width, canvas pixels (height follows the art).")] public float plateWidth = 1060;
        [Tooltip("Point of the plate (0..1 of its width and height) laid over the moon: the plate's dark hole.")] public Vector2 plateHole = new Vector2(0.5f, 0.57f);
        [Tooltip("Starting scale of the plate slam.")] public float plateFrom = 1.14f;

        [Header("Moths")]
        [Tooltip("Moth size in flight, canvas pixels.")] public Vector2 mothSize = new Vector2(78, 62);
        [Tooltip("Moth size once perched on a gem.")] public Vector2 perchSize = new Vector2(58, 46);
        [Tooltip("Where a moth perches, from the gem centre.")] public Vector2 perch = new Vector2(52, 58);
        [Tooltip("Timeline seconds a moth takes from the moon to its gem.")] public float mothTravel = 0.14f;
        [Tooltip("Timeline seconds between moth launches.")] public float mothStagger = 0.012f;
        [Tooltip("Timeline seconds after the hit the first moth leaves.")] public float mothFirst = 0.02f;
        [Tooltip("Sideways bend of a moth's path, canvas pixels.")] public float mothBend = 260;
        [Tooltip("Wing beats per timeline second.")] public float flap = 6f;
        [Tooltip("Ghost copies drawn behind each moth as its trail.")] public int trail = 4;
        [Tooltip("Extra moths that scatter out of the moon with no target.")] public int strays = 8;
        [Tooltip("How far the stray moths fly, canvas pixels.")] public float strayReach = 420;

        [Header("Veil on the banned gems")]
        [Tooltip("Board gem size, canvas pixels (the board draws gems at 176).")] public float gemSize = 176;
        [Tooltip("Violet halo around a veiled gem, as a scale of the gem.")] public float haloScale = 1.16f;
        [Tooltip("Alpha of the drained colour over a veiled gem.")] [Range(0, 1)] public float drainAlpha = 0.78f;
        [Tooltip("Timeline seconds the veil takes to settle once its moth lands.")] public float veilIn = 0.06f;
        [Tooltip("Timeline second the banned gems get a warning ring, before the hit.")] public float markAt = 0.72f;

        [Header("Ban tag (strip row, right of the board top)")]
        [Tooltip("Centre of the ban tag text the moth trail hits.")] public Vector2 tag = new Vector2(925, 1628);
        [Tooltip("Width of the light bar drawn under the tag on the hit.")] public float tagBar = 250;
        [Tooltip("Timeline seconds the tag moth takes from the moon.")] public float tagTravel = 0.12f;
        [Tooltip("Size of the tag moth (bigger than the gem moths).")] public Vector2 tagMothSize = new Vector2(104, 82);

        [Header("Thread ribbon along the board top")]
        [Tooltip("Canvas y of the ribbon, just above the board's top row.")] public float edge = 1612;
        [Tooltip("Ribbon left and right ends, canvas x (it stops where the ban tag starts).")] public Vector2 ribbonX = new Vector2(40, 790);
        [Tooltip("Canvas x of the banned gem hanging from the ribbon.")] public float ribbonGemX = 415;
        [Tooltip("Size of the banned gem on the ribbon.")] public float ribbonGem = 110;

        [Header("Fade")]
        [Tooltip("Timeline window over which every held mark fades before the shot is cut at 1.35.")] public Vector2 heldFade = new Vector2(1.26f, 1.34f);
    }
}
