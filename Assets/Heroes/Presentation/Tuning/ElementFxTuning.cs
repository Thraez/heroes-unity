using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The moving pictures of the five elements (Abilities/ElementFx.cs): how a hit of fire, water, leaf, light and shadow
    /// looks on a boss, a hero or a board cell, and the live body of anything that flies. The sheets are in Resources/VFX
    /// (flip-*); docs/flipbook-plan.md says where each one is used.
    /// </summary>
    public sealed class ElementFxTuning : TuningAsset
    {
        [Header("Every element")]
        [Tooltip("Fast effects: every sheet plays this share of its time.")] [Range(0.3f, 1)] public float fastLife = 0.65f;
        [Tooltip("Fast effects: share of the drops, leaves and sparks.")] [Range(0.1f, 1)] public float fastBits = 0.5f;
        [Tooltip("Most drops, leaves or sparks one call throws, however many places it has.")] public int mostBits = 70;

        [Header("Fire")]
        public float fireLife = 0.6f;
        public float fireBright = 1.15f;

        [Header("Water: the painted splash for its first frames, then real drops")]
        [Tooltip("Seconds the painted splash shows. Short: it is the moment the water breaks, and the drops carry on.")] public float splashLife = 0.3f;
        [Range(0, 1)] public float splashAlpha = 0.95f;
        [Tooltip("Drops thrown up at each place.")] public int drops = 14;
        [Tooltip("Drop size as painted, canvas pixels; the drop fills about half of it.")] public Vector2 dropSize = new Vector2(16, 42);
        [Tooltip("Speed the drops leave the ledge with, canvas pixels a second. Speed squared over twice the gravity is how high they rise: 560 and 1700 make 92.")] public Vector2 dropSpeed = new Vector2(220, 560);
        [Tooltip("Speed the drops leave a body with (the boss, a chest).")] public Vector2 bodySpeed = new Vector2(160, 620);
        [Tooltip("Seconds a drop off a body lives: longer than the burst, so it is seen to fall.")] public Vector2 bodyLife = new Vector2(0.5f, 0.9f);
        [Tooltip("On a body the moving burst: its width against the painted splash, seconds, degrees it may be turned either way.")] public float burstWider = 1.1f;
        public float burstLife = 0.42f, burstTurn = 25;
        public float dropGravity = 1700;
        [Tooltip("Seconds a drop lives.")] public Vector2 dropLife = new Vector2(0.42f, 0.72f);
        [Tooltip("Degrees the drops spread over, straight up in the middle: off the ledge, off a body.")] public Vector2 dropArc = new Vector2(105, 300);
        [Tooltip("The ring that runs out flat on the ledge: width against the splash, height against its own width, alpha.")] public Vector3 ripple = new Vector3(1.15f, 0.22f, 0.7f);
        public float rippleLife = 0.5f;
        public Color water = new Color(0.45f, 0.82f, 1f);

        [Header("Leaf")]
        public float leafLife = 0.95f;
        [Tooltip("Painted leaves thrown with the swirl.")] public int leaves = 5;
        public Vector2 leafSize = new Vector2(26, 48);

        [Header("Light")]
        public float lightLife = 0.5f;
        [Tooltip("The sheet's core is white already, so it stays under 1.")] public float lightBright = 0.9f;

        [Header("Shadow")]
        public float shadowLife = 0.75f;
        [Tooltip("Wisps that rise from the hit, fanned out.")] public int wisps = 3;
        [Tooltip("Degrees between two of them.")] public float wispFan = 38;
        [Tooltip("Width of one against the size of the hit.")] public float wispWidth = 0.85f;
        public float shadowBright = 1.15f;

        [Header("Sparks thrown with fire and light")]
        public int sparks = 8;

        [Header("The live body of a thrown piece")]
        [Tooltip("Share of the flight's speed the trail's particles keep, so they run on behind the piece.")] [Range(0, 1)] public float carry = 0.4f;
        [Tooltip("Canvas pixels the trail swings to either side of the path, so it swirls.")] public float swirl = 20;
        [Tooltip("How soon the trail's particles come to rest: they run on for about speed / this px.")] public float settle = 7;
        [Tooltip("Canvas pixels the particles wander.")] public float wander = 60;
        [Tooltip("Fire and shadow: width of the flame that streams back from the piece, against the piece.")] public float tailWidth = 2.4f;
        [Tooltip("Least and most width of that flame, canvas pixels. The cell is 256.")] public Vector2 tailSize = new Vector2(150, 480);
        public float tailBright = 1.1f;
        [Tooltip("Water, leaf and light: the bright ribbon behind the piece. Width against the piece, seconds a place stays lit, brightness.")] public Vector3 ribbon = new Vector3(0.3f, 0.16f, 1.1f);
        [Tooltip("Least and most width of that ribbon, canvas pixels.")] public Vector2 ribbonSize = new Vector2(14, 46);

        [Header("An orb that flies from a match to its hero or the boss")]
        [Tooltip("Width of the hit it leaves, canvas pixels.")] public float orbHit = 190;

        [Header("Special gems on the board: one or two light sheets in the gem's colour, over in a moment")]
        [Tooltip("Most of these sheets on the board at once; the rest of a blast keeps its beams and glows.")] public int boardMost = 2;
        [Tooltip("What opens on a blast gem of each colour (ember, tide, grove, sun, dusk). Light only: a painted cut-out would cover gems.")]
        public string[] blastSheet = { "flip-fire-burst", "flip-slash-arc", "flip-slash-arc", "flip-light-flash", "flip-shadow-wisp" };
        [Tooltip("Degrees it is turned, by colour: the tide sweeps flat, the grove sweeps upright.")] public float[] blastTurn = { 0, 0, 80, 0, 0 };
        [Tooltip("Width of it on a blast gem, and of the two that cross on a wide blast, canvas pixels. A cell is 200.")] public Vector2 blastSweep = new Vector2(270, 400);
        [Tooltip("The colour's painted bits (coal, drop, leaf, glint, shard) on every cell a blast takes: how many a cell, and at most in all.")] public Vector2Int blastBits = new Vector2Int(2, 28);
        [Tooltip("Width of the bolt on a gem a prism takes (two of them get one), its foot on the gem.")] public float prismBolt = 240;
        [Tooltip("Width of the two sweeps that close on each other when two special gems fuse.")] public float fuseSweep = 230;
        [Tooltip("Width of the flash when two prisms clear the board.")] public float clearFlash = 460;
        [Tooltip("Seconds any of them lasts. Short: the new gems land 0.12 to 0.27 s after a clear.")] public float boardLife = 0.3f;
        public float boardBright = 1.15f;
        [Tooltip("The light over a match of five and where its prism lands, against the size it used to have. At 1 it was a white blob over four cells.")] [Range(0, 1)] public float primeSize = 0.5f;

        [Header("Memory")]
        [Tooltip("Seconds after the fight until its sheets are let go (FlipLoader).")] public float freeAfter = 6;

        [Header("The twelve heroes' shots (BandShot)")]
        [Tooltip("Size of the element's hit against the painted mark's width, then the smallest and the largest, canvas pixels.")] public Vector3 markHit = new Vector3(1.05f, 300, 480);
        [Tooltip("Share of a shot's wake particles kept once it has a live body.")] [Range(0, 1)] public float wakeShare = 0.7f;
        [Tooltip("Share of a hit's drops that break off where water lands on a hero.")] [Range(0, 1)] public float landDrops = 0.4f;
        [Tooltip("How much bigger a heavy link's hit on the boss is.")] public float orbHeavy = 1.4f;

        [Header("Where a sheet stands in for a painted flare or burst")]
        [Tooltip("The sheets start small and fill 85 percent of their cell, so they are drawn this much wider than the painting was.")] public float flashWider = 1.15f;
        [Tooltip("Widest a sheet is drawn, canvas pixels: twice its cell.")] public float flashMost = 512;
    }
}
