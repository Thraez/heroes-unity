using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Look numbers of Abilities/HealX.cs (Mirel Tidecall, Undertow). Times are on the cutscene timeline (0 at the cast,
    /// 0.9 at the hit, 1.2 at the end), so the same values serve the fast and the full cutscene. Positions and sizes are
    /// canvas pixels of the 1080 x 2400 design.
    /// </summary>
    public sealed class HealXTuning : TuningAsset
    {
        [Header("Colours")]
        [Tooltip("Deep Tide blue: droplet bodies, the wave body, the card fill.")] public Color sea = new Color(0.18f, 0.62f, 1f);
        [Tooltip("Foam white-blue: droplet rims, the wave crest, spray and bubbles.")] public Color foam = new Color(0.82f, 0.97f, 1f);
        [Tooltip("Heal green-aqua for the plus glyphs on the cards.")] public Color mend = new Color(0.55f, 1f, 0.78f);

        [Header("Wind-up: droplets lift off every Tide gem")]
        [Tooltip("Timeline seconds the first droplet starts to lift.")] public float liftAt = 0.12f;
        [Tooltip("Timeline seconds the droplets are fully up.")] public float liftDone = 0.45f;
        [Tooltip("Canvas pixels a droplet rises above its gem.")] public float liftHeight = 46;
        [Tooltip("Droplet size on the gem as it starts to lift, canvas pixels.")] public float dropStart = 24;
        [Tooltip("Size a droplet grows by once fully lifted, canvas pixels.")] public float dropGrow = 46;
        [Tooltip("Extra swell just before the release (0.3 = 30% bigger).")] public float dropSwell = 0.3f;
        [Tooltip("Soft halo behind each droplet, as a multiple of the droplet size.")] public float haloScale = 2.2f;
        [Range(0, 1)] [Tooltip("Halo alpha.")] public float haloAlpha = 0.55f;

        [Header("Release: droplets stream in arcs to the cards")]
        [Tooltip("Timeline seconds the droplets leave the board.")] public float releaseAt = 0.62f;
        [Tooltip("Timeline seconds every droplet lands on a card (all together, fast cut).")] public float landAt = 0.88f;
        [Tooltip("Canvas pixels the arc bows up above the straight line.")] public float arcLift = 180;
        [Tooltip("Canvas pixels the arc bows out to the side, away from the board centre.")] public float arcBow = 140;
        [Tooltip("Trailing droplets behind each head.")] public int trail = 4;
        [Tooltip("Timeline seconds between trailing droplets.")] public float trailLag = 0.018f;
        [Tooltip("Size of each trailing droplet against the one before it.")] public float trailShrink = 0.78f;
        [Tooltip("Head droplet size in flight, canvas pixels.")] public float streamSize = 62;

        [Header("Water crescent to the boss")]
        [Tooltip("Timeline seconds the crescent leaves the caster's card (it lands on the hit at 0.9).")] public float crescentAt = 0.66f;
        [Tooltip("Crescent size as it leaves the card (width, height), canvas pixels.")] public Vector2 crescentFrom = new Vector2(300, 80);
        [Tooltip("Crescent size as it reaches the boss (width, height), canvas pixels.")] public Vector2 crescentTo = new Vector2(640, 170);
        [Tooltip("Canvas pixels the crescent's path bows to the side.")] public float crescentBow = 220;
        [Tooltip("Fading copies trailing the crescent.")] public int crescentEchoes = 3;
        [Tooltip("Size of the crescent that cuts across the boss on the hit (width, height), canvas pixels.")] public Vector2 slashSize = new Vector2(940, 250);
        [Tooltip("Real seconds the cut across the boss stays.")] public float slashLife = 0.45f;
        [Tooltip("Water drops that fall off the boss on the hit.")] public int bossDrops = 26;

        [Header("The wave across the card row")]
        [Tooltip("Timeline seconds the wave front enters at the left edge.")] public float waveAt = 0.88f;
        [Tooltip("Timeline seconds the wave front leaves past the right edge (the wave has faded by then).")] public float waveEnd = 1.14f;
        [Tooltip("Canvas x of the wave front when it starts.")] public float waveFromX = -40;
        [Tooltip("Canvas x of the wave front when it ends.")] public float waveToX = 1500;
        [Tooltip("Canvas y of the wave's middle (the card row centre is 325).")] public float waveY = 320;
        [Tooltip("Wave size (width, height), canvas pixels.")] public Vector2 waveSize = new Vector2(900, 620);
        [Range(0, 1)] [Tooltip("Alpha of the code-drawn wave body.")] public float bodyAlpha = 0.8f;
        [Range(0, 1)] [Tooltip("Alpha of the code-drawn wave body under the painted wave, when the hero has one.")] public float bodyUnderPlate = 0.45f;
        [Range(0, 1)] [Tooltip("Alpha of the painted wave (the bottom of the hero's -fx plate).")] public float plateAlpha = 0.95f;
        [Range(0.1f, 1)] [Tooltip("Part of the -fx plate, from the bottom, used as the wave.")] public float plateCrop = 0.42f;
        [Tooltip("Timeline seconds before the end the wave starts to fade.")] public float waveFade = 0.14f;

        [Header("Each card as the wave reaches it")]
        [Tooltip("Real seconds the blue fill stays on a card.")] public float fillLife = 1.0f;
        [Range(0, 1)] [Tooltip("Alpha of the blue fill.")] public float fillAlpha = 0.45f;
        [Range(0, 1)] [Tooltip("How high the water rises up the card (1 = the full card).")] public float fillLevel = 0.85f;
        [Tooltip("Ring bubbles rising per card at one Tide gem; more gems add up to bubblesPerTen more.")] public int bubbles = 10;
        [Tooltip("Extra ring bubbles per card at ten or more Tide gems.")] public int bubblesPerTen = 12;
        [Tooltip("Spray drops thrown up off the crest at each card.")] public int spray = 12;
        [Tooltip("Plus glyphs rising per card at ten or more Tide gems (at least one).")] public int plusMax = 3;
    }
}
