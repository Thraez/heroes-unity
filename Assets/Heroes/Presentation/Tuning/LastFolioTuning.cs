using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of The Last Folio (Boss/LastFolio.cs), the bird of torn paper. Points on the art are pixels of last-folio-figure.png from its top left.</summary>
    public sealed class LastFolioTuning : TuningAsset
    {
        [Header("Painted figure")]
        [Tooltip("Pixels of the source image.")] public Vector2 image = new Vector2(1024, 1536);
        [Tooltip("Pixel row its feet stand on.")] public float feetRow = 1340;
        [Tooltip("Height it is drawn at, body pixels.")] public float artH = 650;
        [Tooltip("Its bright eye, and the light in its chest.")] public Vector2 eye = new Vector2(585, 285), chest = new Vector2(590, 560);
        [Tooltip("Top of its head.")] public Vector2 head = new Vector2(560, 190);
        [Tooltip("Size of the glow on the eye and on the chest, body pixels.")] public Vector2 eyeGlow = new Vector2(46, 30);
        public float chestGlow = 200;
        [Tooltip("Light in the chest: at rest, and how much a charging mega adds.")] public Vector2 chestLight = new Vector2(0.22f, 0.4f);
        [Tooltip("Aura behind it.")] public float auraAlpha = 0.45f;

        [Header("Backdrop (-bg)")]
        public Color bgTint = new Color(0.95f, 0.9f, 1f, 1f);
        [Tooltip("Play pixels the backdrop is cropped to.")] public Vector2 bgSize = new Vector2(1080, 1140);
        [Tooltip("Play pixels from the boss centre.")] public Vector2 bgOffset = new Vector2(0, -103);
        [Tooltip("Source image row of the bottom of the crop.")] public float bgBottomRow = 1468;

        [Header("Cut-in band (-cutin)")]
        [Tooltip("Seconds it lasts, snaps open in and closes in.")] public Vector3 cutinTime = new Vector3(0.6f, 0.08f, 0.12f);
        [Tooltip("Width and height, canvas pixels, and how far above the boss centre.")] public Vector3 cutinBand = new Vector3(1080, 300, 20);
        [Tooltip("Height of the eye in the picture, from the bottom, 0 to 1.")] public float cutinEyeV = 0.6f;
        [Tooltip("Share of the width shown, start of the pan and how far it pans.")] public Vector3 cutinCrop = new Vector3(0.92f, 0.08f, 0.06f);

        [Header("Talon rake (one hero)")]
        [Tooltip("Seconds it rears up, and seconds the talons take across.")] public Vector2 rakeTime = new Vector2(0.28f, 0.06f);
        [Tooltip("Length, width and gap of the three cuts, pixels.")] public Vector3 rake = new Vector3(330, 54, 74);
        [Tooltip("Width of the painted cuts (flip-folio-claw).")] public float clawSize = 560;
        [Tooltip("Smallest and largest tumbling scrap, pixels.")] public Vector2 scrapSize = new Vector2(30, 76);
        [Tooltip("Paper scraps torn loose.")] public int rakeScraps = 12;

        [Header("Wing beat (the whole team)")]
        [Tooltip("Seconds until the wind reaches the first hero.")] public float gustLand = 0.4f;
        [Tooltip("Width of the painted front of pages (flip-folio-gust). The next three are for the drawn one, when that file is missing.")] public float gustSize = 620;
        [Tooltip("Paper feathers the wind carries, and their smallest and largest size, pixels.")] public Vector3 gust = new Vector3(26, 34, 84);
        [Tooltip("How far they trail behind the front, and how high the wind is, pixels.")] public Vector2 gustSpread = new Vector2(420, 380);
        [Tooltip("Width of the arc of wind at the front, and its alpha.")] public Vector2 gustArc = new Vector2(520, 0.75f);

        [Header("Final Page (everyone whose page is open)")]
        [Tooltip("Seconds it gathers, and seconds the ink takes to the heroes.")] public Vector2 pageTime = new Vector2(0.4f, 0.1f);
        [Tooltip("Width of the pages pulled in while it gathers, and of those thrown out when it is stopped.")] public float gatherSize = 900, burstSize = 1000;
        [Tooltip("Width of the ink splash on a hero.")] public float pageInk = 420;
        [Tooltip("Paper scraps on each hero.")] public int pageScraps = 14;
    }
}
