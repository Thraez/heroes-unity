using System.Globalization;
using UnityEngine;
using TMPro;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// Every colour, font size, spacing, corner and panel size the menu screens use. Make one with Assets, Create, Heroes, UI Theme,
    /// name it UiTheme and put it in a Resources folder; the screens then use it. Without the asset the same defaults come from code.
    /// All sizes are in canvas pixels of the 1080 x 2400 design, so a touch target of 128 is about 5% of the screen height.
    /// </summary>
    [CreateAssetMenu(menuName = "Heroes/UI Theme", fileName = "UiTheme")]
    public sealed class UiTheme : ScriptableObject
    {
        static Color C(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

        [Header("Colours (HTML palette)")]
        public Color scrim = C(0, 0, 0, 205);
        [Tooltip("Modal panel fill (#1b2336).")] public Color panel = C(0x1b, 0x23, 0x36);
        [Tooltip("Modal panel border (#43517a).")] public Color panelEdge = C(0x43, 0x51, 0x7a);
        [Tooltip("Card and row fill (#161d2c).")] public Color card = C(0x16, 0x1d, 0x2c);
        [Tooltip("Card border (#34405e).")] public Color cardEdge = C(0x34, 0x40, 0x5e);
        [Tooltip("Selected card fill (#2a3552).")] public Color cardSelected = C(0x2a, 0x35, 0x52);
        [Tooltip("Plain button fill (#232c42).")] public Color button = C(0x23, 0x2c, 0x42);
        public Color buttonEdge = C(0x43, 0x51, 0x7a);
        [Tooltip("Main action button fill (#236a3f).")] public Color buttonGo = C(0x23, 0x6a, 0x3f);
        public Color buttonGoEdge = C(0x58, 0xc3, 0x82);
        public Color text = C(0xd5, 0xde, 0xef);
        [Tooltip("Muted text (#aeb9d2).")] public Color textMuted = C(0xae, 0xb9, 0xd2);
        [Tooltip("Accent (#ffd75e): wants, bonds, feats, new best.")] public Color accent = C(0xff, 0xd7, 0x5e);
        public Color danger = C(0xff, 0x70, 0x70);
        public Color toggleOn = C(0x3f, 0xb8, 0x6a);
        public Color toggleOff = C(0x3a, 0x45, 0x62);
        public Color knob = C(0xf2, 0xf5, 0xfb);
        [Tooltip("Pause button fill (#151a2a).")] public Color pauseFill = C(0x15, 0x1a, 0x2a);
        [Tooltip("Pause button rim (#e9c877 at alpha 0.35).")] public Color pauseRim = new Color32(0xe9, 0xc8, 0x77, 89);
        [Tooltip("Pause button rim width in canvas px.")] public float pauseRimWidth = 2;

        [Header("Element and rarity colours")]
        [Tooltip("Off: use the colours from the rules data (Data.Cols, Data.Rar).")] public bool overrideGameColours;
        public Color[] elementColours = new Color[5];
        public Color[] rarityColours = new Color[4];
        [Tooltip("Boss name colours in rules order: Colossus, Warden, Tyrant, Swarm. These are the HTML boss tints.")]
        public Color[] bossNameColours = { C(0x8f, 0xd4, 0x5e), C(0xbf, 0xe6, 0xff), C(0xd9, 0xa9, 0x3e), C(0xff, 0xc4, 0x6b) };

        [Header("Font")]
        [Tooltip("The game's font (Alegreya Sans Medium). Heroes, Setup, Font (FontSetup.Build) makes it and also sets it as the TextMesh Pro default, so every label uses it; the old font is its fallback.")]
        public TMP_FontAsset font;
        [Tooltip("Bold face (Alegreya Sans Bold), used through the font's weight table for bold text.")] public TMP_FontAsset fontBold;

        [Header("Font sizes")]
        public float fontTitle = 64;
        public float fontHeading = 44;
        public float fontBody = 38;
        public float fontSmall = 32;
        public float fontHelp = 30;
        public float fontButton = 46;

        [Header("Spacing and sizes (1080 x 2400 canvas pixels)")]
        public float spacing = 18;
        public float padding = 36;
        public float sectionGap = 28;
        public float corner = 30;
        public float cardCorner = 22;
        public float borderWidth = 4;
        [Min(110), Tooltip("Smallest height of a button. Keep at 110 or more so every target is easy to hit.")] public float buttonHeight = 128;
        [Min(110)] public float rowHeight = 130;
        public float modalWidth = 1000;
        public float modalHeight = 2200;
        public Vector2 toggleSize = new Vector2(150, 84);
        public float bustSize = 170;
        [Range(1, 3), Tooltip("Hero cards side by side on the team screen. 1 reads best on a phone.")] public int heroesPerRow = 1;
        [Tooltip("Pause button: a small square in the top right, off the boss plate numbers.")] public Vector2 pauseSize = new Vector2(64, 64);
        [Tooltip("Pause button top right corner, canvas px from the bottom left: screen x 980 to 1044, y 16 to 80 from the top.")] public Vector2 pausePos = new Vector2(1044, 2384);
        public float pauseGlyph = 30;

        [Header("Behaviour")]
        [Tooltip("Seconds after the fight ends before the results screen opens (the HTML waits 1.1).")] public float resultsDelay = 1.1f;
        [Tooltip("After a win: seconds the team cheers before the results screen opens, a tap skips the rest; and the most seconds it waits in all.")] public Vector2 resultsCheer = new Vector2(1.8f, 4.5f);
        [Tooltip("After a win: seconds of cheer before a tap opens the results. While the boss still falls no tap counts.")] public float resultsTap = 0.6f;
        [Tooltip("Shown for a won star. The default font may lack the star glyph, so the default is plain.")] public string starFull = "*";
        public string starEmpty = "-";

        static UiTheme cached; static bool tried;
        /// <summary>The theme asset in Resources, or one built from the code defaults.</summary>
        public static UiTheme I
        {
            get
            {
                if (cached == null && !tried) { tried = true; cached = Resources.Load<UiTheme>("UiTheme"); }
                if (cached == null) { cached = CreateInstance<UiTheme>(); cached.hideFlags = HideFlags.DontSave; }
                return cached;
            }
        }
        public static void ClearCache() { cached = null; tried = false; }

        /// <summary>
        /// Gives a label the theme font when one is set (labels made without a font take the TextMesh Pro default, which
        /// FontSetup points at the same font, so this is only needed where a label had another font set).
        /// </summary>
        public static void UseFont(TMP_Text t) { if (t != null && I.font != null && t.font != I.font) t.font = I.font; }

#if !UNITY_EDITOR
        // In a player the theme font becomes the default before any label is made. The editor gets the same from
        // FontSetup, which writes the TextMesh Pro settings once, so Play mode never changes that asset.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void DefaultFont() { var f = I.font; if (f != null && TMP_Settings.defaultFontAsset != f) TMP_Settings.defaultFontAsset = f; }
#endif

        public static Color Hex(string s) { return ColorUtility.TryParseHtmlString(s, out var c) ? c : Color.white; }

        public Color Element(int i)
        {
            i = Mathf.Clamp(i, 0, Data.Cols.Length - 1);
            if (overrideGameColours && elementColours != null && i < elementColours.Length && elementColours[i].a > 0) return elementColours[i];
            return Hex(Data.Cols[i].Col);
        }

        public Color Rarity(int r)
        {
            r = Mathf.Clamp(r, 0, Data.Rar.Length - 1);
            if (overrideGameColours && rarityColours != null && r < rarityColours.Length && rarityColours[r].a > 0) return rarityColours[r];
            return Hex(Data.Rar[r].Col);
        }

        /// <summary>The colour a boss name is drawn in (the HTML bossTint name).</summary>
        public Color BossName(int bossIndex)
        {
            if (bossNameColours != null && bossIndex >= 0 && bossIndex < bossNameColours.Length && bossNameColours[bossIndex].a > 0) return bossNameColours[bossIndex];
            return Hex(bossIndex >= 0 && bossIndex < Data.Bosses.Length ? Data.Bosses[bossIndex].Eye : "#ffffff");
        }

        public string Stars(int n) { var sb = new System.Text.StringBuilder(); for (int i = 0; i < 3; i++) sb.Append(i < n ? starFull : starEmpty); return sb.ToString(); }

        public static string Fmt(double v) { return v.ToString("0.####", CultureInfo.InvariantCulture); }
    }
}
