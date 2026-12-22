using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of the Discoveries page and the ribbon in the fight (Screens/DiscoveriesScreen.cs, DiscoveryRibbon.cs).
    /// Only read while the setting "Discoveries" is on.</summary>
    public sealed class DiscoveriesTuning : TuningAsset
    {
        [Header("Cards")]
        [Tooltip("Height of one card in canvas pixels.")] public float cardHeight = 500;
        [Tooltip("Space between two cards, side to side and row to row.")] public float cardGap = 24;
        [Tooltip("Height of the picture box at the top of a card.")] public float pictureHeight = 250;
        [Tooltip("Size of the name on a found card.")] public float nameFont = 40;
        [Tooltip("Size of a round portrait in the picture.")] public float portrait = 168;
        [Tooltip("Size of a round portrait when the picture holds three or more things.")] public float portraitMany = 122;
        [Tooltip("Size of a gem in the picture.")] public float gem = 150;
        [Tooltip("Colour of an unfound picture: a dark shape of the same picture.")] public Color shape = new Color(0.02f, 0.02f, 0.04f, 1f);
        [Tooltip("Colour of the box behind the picture.")] public Color pictureBack = new Color(0.07f, 0.08f, 0.12f, 1f);
        [Tooltip("Width of the loop picture in the box, as a share of the box height.")] public float loopSize = 1.15f;
        [Tooltip("Seconds a tapped card plays its picture.")] public float playSeconds = 3.2f;

        [Header("Ribbon in the fight")]
        [Tooltip("Seconds the ribbon stays up.")] public float ribbonSeconds = 2f;
        [Tooltip("Seconds it takes to slide in and to leave.")] public float ribbonSlide = 0.18f;
        [Tooltip("Where the ribbon sits: 0 to 1 across, and 0 to 1 up from the bottom of the frame. It covers no hero face, boss plate or board.")] public Vector2 ribbonAt = new Vector2(0.5f, 0.783f);
        [Tooltip("Width and height of the ribbon.")] public Vector2 ribbonSize = new Vector2(560, 84);
    }
}
