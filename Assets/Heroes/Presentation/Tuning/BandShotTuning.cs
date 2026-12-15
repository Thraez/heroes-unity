using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// What the twelve heroes without a storyboard of their own plate throw, and the mark it leaves (Abilities/BandShot.cs):
    /// Brann, Dawn, Garro, Ione, Lio, Moss, Orrin, Oska, Pell, Pyra, Quill and Vey. Every piece is painted art from
    /// Resources/VFX; it leaves the prop of the hero's own figure in the row at story time 0.62 and lands at 0.90.
    /// </summary>
    public sealed class BandShotTuning : TuningAsset
    {
        /// <summary>One thrown piece and its mark.</summary>
        [Serializable]
        public sealed class Shot
        {
            [Tooltip("Painted piece that flies; empty: only its wake of particles flies.")] public string art = "";
            [Tooltip("Cell of a sheet.")] public int cell;
            [Tooltip("Width of the piece as it is painted, canvas pixels; the height follows the picture.")] public float width = 160;
            [Tooltip("Size at the prop, as a share of the width; it grows to full size over grow.")] [Range(0.1f, 1)] public float from = 0.45f;
            [Tooltip("Share of the flight it takes to grow to full size.")] [Range(0.1f, 1)] public float grow = 0.33f;
            [Tooltip("Above 0: added light laid over the piece, this many times its width across, in the mark's tint. For a dark piece that should glow.")] public float glow;
            [Tooltip("Direction the painted piece points: 0 right, 90 up. It is turned so this leads along the flight.")] public float facing;
            [Tooltip("Degrees a story second it turns instead of pointing along the flight; 0 points.")] public float spin;
            public float bright = 1.2f;
            [Tooltip("How far the path bows sideways, canvas pixels. It bows away from the middle of the screen.")] public float bow = 90;
            [Tooltip("Above 0: it is lobbed up and over instead, its path pulled toward this far above the higher end, canvas pixels (it rises to about half of it).")] public float lift;
            [Tooltip("Particles a second left along the path (the element's own, HeroBandTuning.trail).")] public float wake = 110;
            [Tooltip("Size of those particles against the band's trail.")] public float wakeSize = 1.2f;

            [Tooltip("Painted mark it leaves on the boss; empty: none.")] public string mark = "fx-contact-hook";
            public int markCell;
            public Color markTint = Color.white;
            [Tooltip("Width of the mark as it is painted, canvas pixels.")] public float markWidth = 420;
            [Tooltip("Degrees added to the way the piece flew.")] public float markTurn;
            public float markBright = 1.3f;
        }

        static Color C(float r, float g, float b) => new Color(r, g, b);

        [Header("Ember")]
        public Shot pyra = new Shot { art = "ember-coal-heavy", width = 240, spin = 420, from = 0.3f, grow = 0.9f, glow = 1.15f, bow = 40, wake = 170, wakeSize = 2f, mark = "fx-contact-wedge", markTint = C(1f, 0.55f, 0.18f), markWidth = 540 };
        [Tooltip("Brann: the ember that goes to the boss.")]
        public Shot brann = new Shot { art = "ember-coal-heavy", cell = 2, width = 80, spin = 300, bow = 70, wake = 110, mark = "ember-burst", markWidth = 300, markBright = 1.1f };
        [Tooltip("The ember that goes to each hero of the team.")]
        public Shot brannEmber = new Shot { art = "ember-coal-heavy", width = 52, spin = 300, bow = 60, wake = 70, mark = "" };
        [Tooltip("Width of the painted burst behind a raised hero, and of the flame behind one who was standing.")] public Vector2 brannRise = new Vector2(380, 190);
        [Header("Tide")]
        public Shot oska = new Shot { art = "tide-crescent", width = 250, bow = 60, wake = 110, wakeSize = 1.4f, mark = "fx-contact-arc", markTint = C(0.45f, 0.85f, 1f), markWidth = 250 };
        public Shot pell = new Shot { art = "tide-stream", width = 340, from = 0.3f, bow = 80, wake = 120, wakeSize = 1.3f, mark = "fx-contact-wedge", markTint = C(0.45f, 0.8f, 1f), markWidth = 380 };
        [Header("Grove")]
        public Shot lio = new Shot { art = "grove-thorn", cell = 0, width = 70, facing = 90, bow = 60, wake = 60, mark = "fx-contact-hook", markTint = C(0.55f, 1f, 0.4f), markWidth = 400 };
        public Shot moss = new Shot { art = "grove-bloom", cell = 1, width = 96, spin = 200, bow = 100, wake = 70, mark = "fx-contact-wedge", markTint = C(0.6f, 1f, 0.4f), markWidth = 320 };
        [Header("Sun")]
        public Shot dawn = new Shot { art = "sun-flare", width = 150, spin = 160, bow = 0, wake = 120, mark = "fx-contact-wedge", markTint = C(1f, 0.82f, 0.35f), markWidth = 380 };
        public Shot garro = new Shot { art = "prop-hammer", width = 270, spin = 643, bow = 0, lift = 380, wake = 130, mark = "" };
        [Tooltip("Garro: the spark that goes to the boss while the hammer flies to the board.")]
        public Shot garroSpark = new Shot { art = "sun-glint", cell = 3, width = 120, spin = 300, bow = 60, wake = 100, mark = "fx-contact-wedge", markTint = C(1f, 0.72f, 0.28f), markWidth = 360 };
        public Shot orrin = new Shot { art = "sun-glint", cell = 1, width = 120, spin = 240, bow = 80, wake = 130, mark = "fx-contact-arc", markTint = C(1f, 0.78f, 0.35f), markWidth = 250 };
        [Header("Dusk")]
        public Shot vey = new Shot { mark = "fx-contact-hook", markTint = C(0.75f, 0.5f, 1f), markWidth = 360 };
        public Shot ione = new Shot { art = "dusk-slash", width = 300, facing = 90, bow = 70, wake = 90, mark = "fx-contact-hook", markTint = C(0.78f, 0.55f, 1f), markWidth = 460 };
        [Tooltip("Quill: the nib of dusk that goes to the boss.")]
        public Shot quill = new Shot { art = "dusk-shard", cell = 0, width = 180, facing = 60, bow = 90, wake = 110, mark = "fx-contact-hook", markTint = C(0.75f, 0.5f, 1f), markWidth = 380 };
        [Tooltip("The smaller one that waits over the board and rings the stolen gem.")]
        public Shot quillBoard = new Shot { art = "dusk-shard", cell = 0, width = 90, facing = 60, bow = 90, wake = 70, mark = "" };

        [Header("All of them")]
        [Tooltip("Real seconds the mark stays, fade included.")] public float markLife = 0.9f;
        [Tooltip("Width of the line shown in place of the flight with Reduced motion.")] public float calmLine = 40;
        [Tooltip("Particles drawn into the prop while the power builds.")] public int gather = 22;
        [Tooltip("Canvas pixels round the prop they come from.")] public float gatherRadius = 190;
        [Tooltip("Particles that jump off the prop at the release.")] public int puff = 12;
        [Tooltip("Canvas pixels the boss is pushed along the flight.")] public float push = 22;

        [Header("Lio: the string and the sap on the painted bow")]
        public float stringWidth = 5;
        [Range(0, 1)] public float stringAlpha = 0.75f;
        public Color sap = new Color(0.75f, 1f, 0.45f);
        [Tooltip("Canvas pixels the string shivers after the shot.")] public float stringShiver = 10;
        public float sapSize = 130;

        [Header("Pell: the drops over the band")]
        [Tooltip("Area they fill, canvas pixels: the staff's side of his face.")] public Vector2 pellDriftBox = new Vector2(360, 600);
        [Tooltip("How far that area lies from the middle of the band toward the staff, canvas pixels.")] public float pellDriftShift = 350;
        [Tooltip("Share of the Tide drift he gets, since the area is smaller.")] [Range(0, 1)] public float pellDriftShare = 0.5f;

        [Header("Oska: drops round the axe head")]
        public int swirlDrops = 7;
        public float swirlDropSize = 46;
        [Tooltip("Canvas pixels from the axe head, at the start and when the power is built.")] public Vector2 swirlRadius = new Vector2(150, 80);
        [Tooltip("Turns a story second.")] public float swirlTurns = 2.2f;

        [Header("Garro and Orrin: what opens behind the figures")]
        [Tooltip("Width of the fan of sunlight over the struck board edge (sun-dome).")] public float strikeDome = 900;
        public float strikeFlare = 300;
        [Tooltip("Width of the fan of sunlight behind Orrin as his guard goes up.")] public float guardDome = 460;
        [Tooltip("Orrin: width of the wall of lit stone that rises from the ledge in front of him (cut from his -fx picture).")] public float wallWide = 290;
        [Tooltip("Tallest it stands, as a share of the way from the ledge to his head, so it stays under his face.")] [Range(0.2f, 1)] public float wallTop = 0.62f;
        [Tooltip("Share of that picture the wall is, from the bottom: where it starts and ends.")] public Vector2 wallCut = new Vector2(0.035f, 0.48f);
        public float wallBright = 1.35f;
        [Tooltip("Width of the fan of sunlight in front of it as it rises.")] public float wallFlash = 420;
        [Tooltip("Real seconds it rises, and stays in all.")] public Vector2 wallTime = new Vector2(0.18f, 1.1f);
        [Tooltip("Real seconds the gold edge round him and the two he guards stays lit.")] public float guardLife = 1.1f;

        [Header("Glow on a prop while the power builds")]
        public float propGlowSize = 170;
        [Range(0, 1)] public float propGlowAlpha = 0.6f;
    }
}
