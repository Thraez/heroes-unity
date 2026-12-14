using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of the boss target marker, aim line and attack beats (BossStage.cs). Defaults are the values the
    /// code used before part 8. Sizes are canvas pixels of the 1080 x 2400 design.</summary>
    public sealed class BossStageTuning : TuningAsset
    {
        [Header("Beat tails (seconds from the hit to the end of the beat)")]
        public float tailStrike = 0.36f;
        public float tailSweep = 0.42f;
        public float tailFrost = 0.5f;
        public float tailSlash = 0.54f;
        public float tailSilence = 0.43f;
        public float tailDrain = 0.7f;
        public float tailMega = 0.8f;
        public float tailFizzle = 0.25f;
        [Tooltip("Tail of any other beat, such as a piece or spike.")] public float tailOther = 0.2f;

        [Header("Marker frame")]
        [Tooltip("Half size of the marker around one card.")] public Vector2 cardHalf = new Vector2(105, 245);
        [Tooltip("Half size of the marker around a whole row (sweeps).")] public Vector2 rowHalf = new Vector2(505, 245);
        [Tooltip("Centre of the row marker.")] public Vector2 rowCentre = new Vector2(540, 325);
        [Tooltip("Canvas pixels above the boss centre where the piece-turn chip sits.")] public float pieceChipRise = 260;
        [Tooltip("Length of each bracket arm.")] public float armLength = 46;
        [Tooltip("Bracket thickness at Lock and Fire.")] public float armThick = 8;
        [Tooltip("Bracket thickness while only watching.")] public float armThickWatch = 5;
        [Tooltip("Thickness of the white core line over the bracket.")] public float coreThick = 2;
        [Tooltip("Extra distance of the second bracket pass a mega draws.")] public float megaPassGap = 12;
        [Tooltip("Pixels the brackets close in at Lock.")] public float lockInset = 6;
        [Tooltip("Extra pixels the brackets close in as Fire snaps in.")] public float fireExtraInset = 2;
        [Tooltip("Seconds the brackets take to close at Lock.")] public float lockClose = 0.12f;
        [Tooltip("Seconds Fire takes to snap in.")] public float fireSnap = 0.08f;
        [Tooltip("How much the marker swells and shrinks while locked (0.03 = 3%).")] public float lockPulse = 0.03f;
        [Tooltip("Share of the way the marker moves to its new spot each frame.")] [Range(0, 1)] public float follow = 0.35f;
        [Tooltip("Marker alpha while only watching.")] [Range(0, 1)] public float watchAlpha = 0.4f;
        [Tooltip("Shortest time over which a Fire marker fades out after the hit.")] public float fireFadeMin = 0.05f;

        [Header("Kind chip")]
        [Tooltip("Canvas pixels under the card edge where the chip sits.")] public float chipBelow = 36;
        [Tooltip("Sideways nudge of the chip text.")] public float chipTextShift = 22;
        [Tooltip("Longest the chip text counts as, in pixels.")] public float chipMaxWidth = 900;
        [Tooltip("Padding added to the chip text width for the pill and icon.")] public float chipPad = 78;
        [Tooltip("Height of the chip pill.")] public float chipHeight = 50;
        [Tooltip("Alpha of the dark pill behind the chip.")] [Range(0, 1)] public float chipBackAlpha = 0.9f;
        [Tooltip("Alpha of the chip text while only watching.")] [Range(0, 1)] public float chipDimAlpha = 0.6f;
        [Tooltip("Icon size.")] public float iconSize = 34;
        [Tooltip("Icon size on the star of a mega warning.")] public float iconSizeMega = 46;
        [Tooltip("Pixels from the pill's left end to the icon centre.")] public float iconInset = 28;

        [Header("Aim line")]
        [Tooltip("Longest the solid Fire line stays, in seconds.")] public float fireAimMax = 0.2f;
        [Tooltip("Share of the wind up that the solid Fire line stays.")] public float fireAimShare = 0.6f;
        [Tooltip("Alpha of the dashed Lock line.")] [Range(0, 1)] public float lockLineAlpha = 0.8f;
        [Tooltip("Pixels above the card top where the line ends.")] public float aimEndRise = 4;
        [Tooltip("Most pixels below the boss centre where the line starts.")] public float aimStartMax = 170;
        [Tooltip("Share of the boss size below its centre where the line starts, when that is under the max.")] public float aimStartShare = 0.3f;
        [Tooltip("Thickness of the solid line and the dashes.")] public float aimThick = 4;
        [Tooltip("Length of one dash.")] public float dashLength = 6;
        [Tooltip("Distance from the start of one dash to the next.")] public float dashPitch = 12;
        [Tooltip("Pixels per second the dashes crawl toward the card.")] public float dashSpeed = 40;
    }
}
