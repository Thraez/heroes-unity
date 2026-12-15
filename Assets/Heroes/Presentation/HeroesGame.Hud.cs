using System.Collections.Generic;
using System.Globalization;
using Heroes.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// The fight HUD that the HTML draws on its canvas: boss boost tick, break meter, caption pill, status tags, the
    /// next-attack line, the strip row, hero card badges and states, board dimming, piece overlays, the next-gem
    /// preview row and the message line. Plain code-built uGUI like the rest of HeroesGame. Everything is drawn from
    /// state (and the director's shown values); nothing here writes to the rules.
    /// </summary>
    public sealed partial class HeroesGame
    {
        /// <summary>True while input is gated behind a boss beat (Input.cs): gems drop to 80% alpha.</summary>
        public bool InputHeld => GateHeld;

        // Parts of the screen the tutorial points at (through IFightHost.PartRect).
        /// <summary>The next-attack line: its dark pill while it shows, else the full line box.</summary>
        public RectTransform BossLinePart => hLinePill != null && hLinePill.gameObject.activeSelf ? hLinePill : bossLine != null ? bossLine.rectTransform : null;
        /// <summary>The break meter under the health bar (hidden when Break meter is off).</summary>
        public RectTransform BreakBarPart => hBrk != null ? hBrk.fill.parent as RectTransform : null;
        /// <summary>A board cell's square (it does not move with the gem tweens).</summary>
        public RectTransform CellPart(int j) => j >= 0 && j < cells.Length && cells[j] != null ? cells[j].border.rectTransform : null;
        /// <summary>The board square that clips the gems.</summary>
        public RectTransform BoardPart => cells[0] != null ? cells[0].border.rectTransform.parent as RectTransform : null;
        /// <summary>Set by the tutorial while its panel is up: the message line hides and its time stops until this is false.</summary>
        public bool MessagesWait;
        /// <summary>True while the message line has a toast up or queued.</summary>
        public bool MessageShowing => bannerT > 0 || hudSay != null;

        // ------------------------------------------------------------------ small uGUI helpers

        sealed class HFrame
        {
            public RectTransform root; readonly Image[] e = new Image[4];
            public HFrame(Transform parent, string name, float x, float y, float w, float h, float t, Color c)
            {
                root = HNode(parent, name, x, y, w, h);
                e[0] = HBox(root, "B", 0, 0, w, t, c).GetComponent<Image>();
                e[1] = HBox(root, "T", 0, h - t, w, t, c).GetComponent<Image>();
                e[2] = HBox(root, "L", 0, 0, t, h, c).GetComponent<Image>();
                e[3] = HBox(root, "R", w - t, 0, t, h, c).GetComponent<Image>();
            }
            public void Set(Color c) { for (int i = 0; i < 4; i++) e[i].color = c; }
            public void Show(bool on) { if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on); }
        }

        sealed class CellHud
        {
            public RectTransform over;
            public GameObject spike, shell, eye, lockG;
            public Image spikeBadge; public TextMeshProUGUI spikeN, shellN, iceN;
        }

        sealed class HeroHud
        {
            public Image strip, chFill, hpFill, badgeShape;
            public GameObject cross, lockG, tapG;
            public HFrame shieldF, tapF;
            public TextMeshProUGUI lockT, tapT;
            public Image[] rar = new Image[4];
            public CanvasGroup marks;
            // part 9 feel: match pulse ring, ready rim, charge shine, the lagging bar fill
            public Image ring, rim, shine, ghostFill;
            // READY: its own label centred on the card over the charge bar, with dark copies behind it as a pixel-true outline
            public RectTransform ready; public TextMeshProUGUI readyT; public TextMeshProUGUI[] readyLine;
            public float pulseAt = -1, pulseAmp, ringAlpha; public bool flare;
            public float readyAt = -1; public bool wasReady;
            public float hitAge = 99f;
        }

        /// <summary>Seconds of fight shown so far (stops while paused). Drives the card pulses and the boss bar shake.</summary>
        float hudClock;

        // A rounded hollow frame, 9-sliced, so one sprite draws a ring of any size around a card.
        static Sprite ringSprite;
        const int RingTexThick = 8;
        static Sprite RingSprite()
        {
            if (ringSprite != null) return ringSprite;
            const int S = 64; const float R = 22f;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "HudRing", hideFlags = HideFlags.DontSave };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    float cx = Mathf.Clamp(fx, R, S - R), cy = Mathf.Clamp(fy, R, S - R);
                    float d = R - Mathf.Sqrt((fx - cx) * (fx - cx) + (fy - cy) * (fy - cy));   // distance inside the rounded edge
                    float a = Mathf.Clamp01(d + 0.5f) * Mathf.Clamp01(RingTexThick - d + 0.5f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            ringSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(R + 2, R + 2, R + 2, R + 2));
            ringSprite.hideFlags = HideFlags.DontSave;
            return ringSprite;
        }

        static Image HRing(Transform card, string name, float thick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(card, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f); rt.offsetMin = rt.offsetMax = Vector2.zero;
            var im = go.GetComponent<Image>(); im.sprite = RingSprite(); im.type = Image.Type.Sliced; im.raycastTarget = false;
            im.pixelsPerUnitMultiplier = RingTexThick / Mathf.Max(1f, thick);
            go.SetActive(false);
            return im;
        }

        static void HGrow(Image im, float by) { var rt = im.rectTransform; rt.offsetMin = new Vector2(-by, -by); rt.offsetMax = new Vector2(by, by); }

        bool ReducedMotion => fxFeel != null && fxFeel.reducedMotion;

        /// <summary>Starts the card pulse for a match of n gems on slot, after the match pulse delay. A stronger pulse that is still playing is kept (heroes.html fxC_pulse).</summary>
        public void PulseCard(int slot, int n)
        {
            if (slot < 0 || slot >= N || heroHud[slot] == null) return;
            var k = Tuning<HeroesGameHudTuning>.I; var hh = heroHud[slot];
            float amp = n >= 5 ? k.matchPulseAmp.z : n == 4 ? k.matchPulseAmp.y : k.matchPulseAmp.x;
            if (slot > 0 && slot < N - 1) amp = Mathf.Min(amp, k.matchPulseMidMax);   // middle cards have neighbours on both sides
            if (hh.pulseAt >= 0 && hudClock - hh.pulseAt < k.matchPulseTime && hh.pulseAmp > amp) return;
            hh.pulseAt = hudClock + k.matchPulseDelay; hh.pulseAmp = amp;
            hh.ringAlpha = n >= 5 ? k.matchRingAlpha.z : n == 4 ? k.matchRingAlpha.y : k.matchRingAlpha.x;
            hh.flare = n >= k.matchFlareMin;
        }

        readonly CellHud[] cellHud = new CellHud[25];
        readonly HeroHud[] heroHud = new HeroHud[N];
        readonly bool[] colLive = new bool[5];
        bool lockDim;
        string hudSay; float hudSayT;

        // boss panel parts
        Bar hBrk; Image hBrkFill; RectTransform hBoost, hPill; Image hPillShape;
        TextMeshProUGUI hCaption, hTagL, hTagR, hTagB;
        // cast note under the boss (heroes.html 1651-1664)
        RectTransform hLinePill, hNoteBox; TextMeshProUGUI hNoteText; float hNoteT, hNoteLife;
        // strip row
        Bar hStripBar; Image hStripFill, hStripBack; GameObject hStripBarRoot;
        TextMeshProUGUI hStripText, hSwapText, hStashText, hBanText;
        // board extras
        HFrame hRushF;
        readonly Image[] hPrevBg = new Image[5], hPrevShape = new Image[5];
        RectTransform hPrevRoot;

        static RectTransform HNode(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        static RectTransform HBox(Transform parent, string name, float x, float y, float w, float h, Color c)
        {
            var rt = Box(parent, name, x, y, w, h, c); rt.GetComponent<Image>().raycastTarget = false; return rt;
        }

        /// <summary>A bar of length len centred at (cx, cy), turned by angle degrees.</summary>
        static RectTransform HBar(Transform parent, string name, float cx, float cy, float len, float thick, float angle, Color c)
        {
            var rt = HBox(parent, name, cx, cy, len, thick, c);
            rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = new Vector2(cx, cy); rt.localRotation = Quaternion.Euler(0, 0, angle);
            return rt;
        }

        static Image HDot(Transform parent, string name, float cx, float cy, float w, float h, Color c)
        {
            var rt = HBox(parent, name, cx, cy, w, h, c); rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = new Vector2(cx, cy);
            var im = rt.GetComponent<Image>(); im.sprite = Heroes.VFX.FxTex.Get(Heroes.VFX.FxShape.Dot); return im;
        }

        static Color HHex(string hex, float a = 1f) { ColorUtility.TryParseHtmlString(hex, out var c); c.a = a; return c; }

        // The five colour shapes, drawn once into small sprites: Ember triangle, Tide drop, Grove tilted square, Sun star, Dusk hexagon.
        static readonly Sprite[] shapeSprites = new Sprite[5];
        static Sprite HudShape(int c)
        {
            c = Mathf.Clamp(c, 0, 4);
            if (shapeSprites[c] != null) return shapeSprites[c];
            var pts = new List<Vector2>();
            switch (c)
            {
                case 0: pts.Add(new Vector2(0.5f, 0.95f)); pts.Add(new Vector2(0.95f, 0.12f)); pts.Add(new Vector2(0.05f, 0.12f)); break;
                case 1:
                    pts.Add(new Vector2(0.5f, 0.97f));
                    for (int a = 20; a >= -200; a -= 20) pts.Add(new Vector2(0.5f + 0.34f * Mathf.Cos(a * Mathf.Deg2Rad), 0.36f + 0.34f * Mathf.Sin(a * Mathf.Deg2Rad)));
                    break;
                case 2:
                    for (int i = 0; i < 4; i++) { float an = (45 + 90 * i + 10) * Mathf.Deg2Rad; pts.Add(new Vector2(0.5f + 0.46f * Mathf.Cos(an), 0.5f + 0.46f * Mathf.Sin(an))); }
                    break;
                case 3:
                    for (int i = 0; i < 16; i++) { float an = i * Mathf.PI / 8 + Mathf.PI / 2, r = i % 2 == 0 ? 0.48f : 0.22f; pts.Add(new Vector2(0.5f + r * Mathf.Cos(an), 0.5f + r * Mathf.Sin(an))); }
                    break;
                default:
                    for (int i = 0; i < 6; i++) { float an = i * Mathf.PI / 3; pts.Add(new Vector2(0.5f + 0.46f * Mathf.Cos(an), 0.5f + 0.46f * Mathf.Sin(an))); }
                    break;
            }
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "HudShape" + c };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < 2; sy++) for (int sx = 0; sx < 2; sx++) if (InPoly(pts, (x + 0.25f + 0.5f * sx) / S, (y + 0.25f + 0.5f * sy) / S)) hit++;
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(hit * 63));
                }
            tex.SetPixels32(px); tex.Apply();
            return shapeSprites[c] = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100);
        }

        static bool InPoly(List<Vector2> p, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = p.Count - 1; i < p.Count; j = i++)
                if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) inside = !inside;
            return inside;
        }

        static string First(string name) { int i = name.IndexOf(' '); return i > 0 ? name.Substring(0, i) : name; }
        string FirstOf(int slot) => g != null && slot >= 0 && slot < g.team.Length ? First(g.team[slot].Name) : "a hero";

        // ------------------------------------------------------------------ messages

        /// <summary>The message line: centred text at 40% height on the banner, fades over its last 0.3 s.</summary>
        public void Say(string text, float seconds = 1.2f)
        {
            if (bannerText == null) return;
            bannerText.text = text; bannerCol = Tuning<HeroesGameHudTuning>.I.bannerColour; bannerT = seconds;
        }

        /// <summary>Hears one rules event (called at the top of Play) and queues the message the HTML would say.</summary>
        void HudSee(GameEvent e)
        {
            if (g == null) return;
            string s = null; float t = 1.2f;
            switch (e.T)
            {
                case "places": s = FirstOf(e.Int("a")) + " and " + FirstOf(e.Int("b")) + " swap places"; t = 0.9f; break;
                case "fusion":
                    {
                        // prism + prism clears the board and BOARD CLEAR is its stamp, so no fusion message for it
                        string what = e.Str("what") ?? "";
                        if (!what.StartsWith("Prism + prism", System.StringComparison.OrdinalIgnoreCase)) { s = what + "!"; t = 1.1f; }
                        break;
                    }
                case "megabreak": s = "Mega broken!"; t = 1.3f; break;
                case "megafizz": s = "The mega fizzles"; t = 1.1f; break;
                case "break": s = e.Bool("mega") ? "Break! The mega is cancelled" : "Break! The boss skips its attack"; t = 1.5f; break;
                case "drainall": s = "Every bar drained"; t = 1.0f; break;
                case "hush": s = FirstOf(e.Int("slot")) + " is silenced"; t = 1.1f; break;
                case "revive": s = FirstOf(e.Int("slot")) + " is back up"; t = 1.1f; break;
                case "down": s = FirstOf(e.Int("slot")) + " is down"; t = 1.1f; break;
                case "boost":
                    foreach (var x in Data.Boosts) if (x.Key == e.Str("k")) s = x.Name + "!";
                    t = 0.9f; break;
                case "shuffle": s = "No plays left: gems reshuffled"; t = 0.9f; break;
                case "rushend": s = "Rush over"; t = 0.8f; break;
                case "unban": s = Data.Cols[Mathf.Clamp(e.Int("c"), 0, 4)].Name + " gems fall again"; t = 0.9f; break;
                case "special": CastNote(e); break;
                case "match": if (e.Bool("alive")) PulseCard(e.Int("slot"), e.Int("n")); break;
                case "piece":
                    {
                        string op = e.Str("op"), k = e.Str("k");
                        if (op == "place") { s = "The boss placed " + (k == "eye" ? "an eye" : "a " + k); t = 1.1f; }
                        else if (op == "defuse") { s = "Spike defused"; t = 0.9f; }
                        else if (op == "crack") { s = "Shell cracked: +2 charge"; t = 1.0f; }
                        else if (op == "free") { s = "The board was stuck: shells and locks fell away"; t = 1.2f; }
                        break;
                    }
            }
            // Applied in HudRefresh, after Play has run, so this wins over the older one-word banner.
            if (s != null) { hudSay = s; hudSayT = t; }
        }

        // ------------------------------------------------------------------ cast note

        /// <summary>The one line the HTML shows after a cast ("Rush! Swap fast", "Boss burning", "Healed 24% (3 gems)"). Null when the kind has none.</summary>
        public static string CastNoteText(GameEvent e)
        {
            int n = e.Int("n"); string k = e.Str("kind");
            switch (k)
            {
                case "healx": return "Healed " + JsMath.Round(8.0 * n) + "% (" + n + " gems)";
                case "revive": return "Team rekindled";
                case "shield": return "Team shielded";
                case "stun": return "Boss dazzled";
                case "burn": return "Boss burning";
                case "hex": return "Boss marked";
                case "frenzy": return "Rush! Swap fast";
                case "forge": return "Rush! Boss frozen, +50%";
                case "rally": return "Bars rallied";
                case "siphon": return "Team siphons";
                case "nukex": return n + " " + Data.Cols[Mathf.Clamp(e.Int("c"), 0, 4)].Name + " gems, healed " + JsMath.Round(4.0 * n) + "%";
                case "lastx": return "+" + JsMath.Round(100.0 * e.Num("miss")) + "% for lost health";
                case "ban": return e.Has("ban") ? "No " + Data.Cols[Mathf.Clamp(e.Int("ban"), 0, 4)].Name + " gems" : null;
                case "convert": return e.Has("from") ? Data.Cols[Mathf.Clamp(e.Int("from"), 0, 4)].Name + " turns " + Data.Cols[Mathf.Clamp(e.Int("c"), 0, 4)].Name : null;
                case "shatter": return e.Has("from") ? Data.Cols[Mathf.Clamp(e.Int("from"), 0, 4)].Name + " shattered" : null;
                case "feed": return e.Has("from") && e.Has("to") ? Data.Cols[Mathf.Clamp(e.Int("from"), 0, 4)].Name + " turns " + Data.Cols[Mathf.Clamp(e.Int("to"), 0, 4)].Name : null;
                default: return null;
            }
        }

        void CastNote(GameEvent e)
        {
            string s = CastNoteText(e);
            if (string.IsNullOrEmpty(s) || hNoteText == null) return;
            Note(s, cols[Mathf.Clamp(e.Int("c"), 0, 4)], Tuning<HeroesGameHudTuning>.I.noteSeconds);
        }

        /// <summary>Shows the cast note line under the boss in the caster's colour for a while. Public so a test can show one.</summary>
        public void Note(string text, Color col, float seconds)
        {
            if (hNoteText == null) return;
            hNoteText.text = text; hNoteText.color = Color.Lerp(col, Color.white, Tuning<HeroesGameHudTuning>.I.noteWhiten); hNoteT = hNoteLife = seconds;
        }

        // ------------------------------------------------------------------ builders (called from the Build* methods)

        void HudBuildBoss()
        {
            var k = Tuning<HeroesGameHudTuning>.I;
            // break meter under the health bar
            hBrk = MakeBar(play, "BossBreak", k.breakBarPos.x, k.breakBarPos.y, BossBarW, k.breakBarHeight, k.breakBack, k.breakFill);
            hBrkFill = hBrk.fill.GetComponent<Image>(); hBrk.fill.parent.gameObject.SetActive(false);
            // boost tick at 50% of the bar
            hBoost = HBox(play, "BossBoostTick", 60 + BossBarW * (float)Data.BoostAt[0] - k.boostTickWidth * 0.5f, k.boostTickY, k.boostTickWidth, k.boostTickHeight, k.boostTickColour); hBoost.gameObject.SetActive(false);
            // caption pill with the element shape, tags to either side
            hPill = HBox(play, "BossPill", k.pillX, k.tagsYWithBreak, k.pillSize.x, k.pillSize.y, k.pillColour);
            hPillShape = HBox(hPill, "Shape", k.pillShapePos.x, k.pillShapePos.y, k.pillShapeSize, k.pillShapeSize, Color.white).GetComponent<Image>(); hPillShape.gameObject.SetActive(false);
            hCaption = MakeText(hPill, "Caption", 0, 0, k.pillSize.x, k.pillSize.y, k.captionFont, TextAlignmentOptions.Center, k.captionColour);
            hTagL = MakeText(play, "BossTagL", k.tagLeftX, k.tagsYWithBreak, k.tagSize.x, k.tagSize.y, k.tagFont, TextAlignmentOptions.Left, Color.white); hTagL.fontStyle = FontStyles.Bold;
            hTagR = MakeText(play, "BossTagR", k.tagRightX, k.tagsYWithBreak, k.tagSize.x, k.tagSize.y, k.tagFont, TextAlignmentOptions.Right, Color.white); hTagR.fontStyle = FontStyles.Bold;
            // second tag row for the effects that last on the team: gem ban and forge
            hTagB = MakeText(play, "BossTagB", k.tagRowPos.x, k.tagRowPos.y, k.tagRowSize.x, k.tagRowSize.y, k.tagFont, TextAlignmentOptions.Center, Color.white); hTagB.fontStyle = FontStyles.Bold;
            hTagB.outlineWidth = k.tagRowOutline; hTagB.outlineColor = new Color32(0, 0, 0, 255);
            // the cast note: a dark pill with one line, low in the boss panel above the next-attack line
            hNoteBox = HBox(play, "CastNote", k.notePos.x, k.notePos.y, k.noteSize.x, k.noteSize.y, k.noteColour);
            hNoteText = MakeText(hNoteBox, "T", 0, 0, k.noteSize.x, k.noteSize.y, k.noteFont, TextAlignmentOptions.Center, Color.white); hNoteText.fontStyle = FontStyles.Bold;
            hNoteText.enableAutoSizing = true; hNoteText.fontSizeMin = k.noteFontMin; hNoteText.fontSizeMax = k.noteFont;
            hNoteBox.gameObject.SetActive(false);
            // the next-attack line, one row at the foot of the boss panel
            // a dark pill behind it so the text reads over the painted boss art (like the cast note)
            hLinePill = HBox(play, "BossLinePill", k.linePos.x, k.linePos.y, k.lineSize.x, k.lineSize.y, k.linePillColour); hLinePill.gameObject.SetActive(false);
            bossLine = MakeText(play, "BossLine", k.linePos.x, k.linePos.y, k.lineSize.x, k.lineSize.y, k.lineFont, TextAlignmentOptions.Center, k.lineColour);
            bossLine.fontStyle = FontStyles.Bold; bossLine.enableAutoSizing = true; bossLine.fontSizeMin = k.lineFontMin; bossLine.fontSizeMax = k.lineFont;

            // strip row between boss and board (y 1608 to 1648)
            hStripBar = MakeBar(play, "StripBar", k.stripBarPos.x, k.stripBarPos.y, k.stripBarSize.x, k.stripBarSize.y, k.stripBack, k.stripFill);
            hStripBack = hStripBar.fill.parent.GetComponent<Image>(); hStripFill = hStripBar.fill.GetComponent<Image>();
            hStripBarRoot = hStripBar.fill.parent.gameObject; hStripBarRoot.SetActive(false);
            hStripText = StripText("StripText", k.stripMainX.x, k.stripMainX.y, TextAlignmentOptions.Left);
            hSwapText = StripText("StripSwap", k.stripSwapX.x, k.stripSwapX.y, TextAlignmentOptions.Left);
            hStashText = StripText("StripStash", k.stripStashX.x, k.stripStashX.y, TextAlignmentOptions.Center);
            hBanText = StripText("StripBan", k.stripBanX.x, k.stripBanX.y, TextAlignmentOptions.Right);
        }

        TextMeshProUGUI StripText(string name, float x, float w, TextAlignmentOptions al)
        {
            var k = Tuning<HeroesGameHudTuning>.I;
            var t = MakeText(play, name, x, k.stripTextY, w, k.stripTextHeight, k.stripFont, al, Color.white); t.fontStyle = FontStyles.Bold;
            t.enableAutoSizing = true; t.fontSizeMin = k.stripFontMin; t.fontSizeMax = k.stripFont; return t;
        }

        void HudBuildBoard()
        {
            var k = Tuning<HeroesGameHudTuning>.I;
            hRushF = new HFrame(play, "RushBorder", BoardX - k.rushFrameGrow, BoardTop - 1000 - k.rushFrameGrow, k.rushFrameSize, k.rushFrameSize, k.rushFrameThick, k.stripFill); hRushF.Show(false);
            // next-gem preview row above the board, just over the strip row (the boss line moved up to make room)
            hPrevRoot = HNode(play, "Preview", 0, k.previewY, W, k.previewHeight); hPrevRoot.gameObject.SetActive(false);
            for (int c = 0; c < N; c++)
            {
                float x = BoardX + c * CellPitch + k.previewTileX;
                hPrevBg[c] = HBox(hPrevRoot, "Tile" + c, x, 0, k.previewTileWidth, k.previewHeight, Color.white).GetComponent<Image>();
                hPrevShape[c] = HBox(hPrevRoot, "Shape" + c, x + k.previewShapePos.x, k.previewShapePos.y, k.previewShapeSize, k.previewShapeSize, Color.white).GetComponent<Image>();
            }
        }

        /// <summary>Sawtooth outline for the spike piece (heroes.html 2267-2270): 12 teeth a side, 0.07 of the cell deep. Each tooth is two short bars forming a point.</summary>
        static void HSawFrame(Transform parent, float w, Color c)
        {
            const int teeth = 12; float depth = w * 0.07f, step = w / teeth, len = Mathf.Sqrt(step * step / 4f + depth * depth), ang = Mathf.Atan2(depth, step / 2f) * Mathf.Rad2Deg;
            var root = HNode(parent, "Saw", 0, 0, w, w);
            for (int side = 0; side < 4; side++)
                for (int i = 0; i < teeth; i++)
                    for (int h = 0; h < 2; h++)
                    {
                        // along the bottom edge, pointing inward; then rotate the point about the centre for the other sides
                        float x0 = i * step + h * step / 2f, x1 = x0 + step / 2f;
                        float y0 = h == 0 ? 0 : depth, y1 = h == 0 ? depth : 0;
                        Vector2 a = new Vector2(x0, y0), b = new Vector2(x1, y1), m = (a + b) / 2f;
                        Vector2 mid = Rot(m - new Vector2(w / 2f, w / 2f), side * 90f) + new Vector2(w / 2f, w / 2f);
                        HBar(root, "T", mid.x, mid.y, len, 5, (h == 0 ? ang : -ang) + side * 90f, c);
                    }
        }

        static Vector2 Rot(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad, cs = Mathf.Cos(r), sn = Mathf.Sin(r);
            return new Vector2(v.x * cs - v.y * sn, v.x * sn + v.y * cs);
        }

        void HudBuildCell(int j, RectTransform root, CellView v)
        {
            var k = Tuning<HeroesGameHudTuning>.I;
            var ch = new CellHud(); cellHud[j] = ch;
            // ice: the thaw count in the corner and a few cracks
            var it = v.ice.GetComponentInChildren<TextMeshProUGUI>(true);
            if (it != null)
            {
                ch.iceN = it; it.alignment = TextAlignmentOptions.BottomRight; it.fontSize = k.iceFont; it.fontStyle = FontStyles.Bold; it.color = k.iceColour;
                it.rectTransform.anchoredPosition = k.icePos; it.rectTransform.sizeDelta = k.iceSize;
            }
            var icn = v.ice.rectTransform; var crack = k.crackColour;
            HBar(icn, "Crack1", 60, 120, 70, 4, -40, crack); HBar(icn, "Crack2", 90, 100, 60, 4, 60, crack); HBar(icn, "Crack3", 120, 125, 70, 4, 20, crack);
            // piece overlays follow the gem's own tween
            ch.over = HNode(root, "Over", 8, 8, k.overSize, k.overSize); ch.over.pivot = new Vector2(0.5f, 0.5f); ch.over.anchoredPosition = k.overCentre;
            var o = ch.over; float w = k.overSize;
            // spike: red frame with a fuse badge
            ch.spike = HNode(o, "Spike", 0, 0, w, w).gameObject;
            HSawFrame(ch.spike.transform, w, k.spikeColour);
            ch.spikeBadge = HDot(ch.spike.transform, "Badge", k.spikeBadgePos.x, k.spikeBadgePos.y, k.spikeBadgeSize, k.spikeBadgeSize, k.spikeBadgeColour);
            ch.spikeN = MakeText(ch.spikeBadge.transform, "N", 0, 0, k.spikeBadgeSize, k.spikeBadgeSize, k.spikeFont, TextAlignmentOptions.Center, Color.white); ch.spikeN.fontStyle = FontStyles.Bold;
            // shell: sand frame, rivets, hits left
            ch.shell = HNode(o, "Shell", 0, 0, w, w).gameObject;
            HBox(ch.shell.transform, "Fill", 0, 0, w, w, k.shellFill);
            new HFrame(ch.shell.transform, "F", 0, 0, w, w, k.shellFrameThick, k.shellFrame);
            new HFrame(ch.shell.transform, "F2", k.shellFrameThick, k.shellFrameThick, w - 2 * k.shellFrameThick, w - 2 * k.shellFrameThick, k.shellInnerThick, k.shellInner);
            foreach (var uv in new[] { new Vector2(0.14f, 0.14f), new Vector2(0.86f, 0.14f), new Vector2(0.14f, 0.86f), new Vector2(0.86f, 0.86f) })
                HDot(ch.shell.transform, "Rivet", w * uv.x, w * uv.y, k.rivetSize, k.rivetSize, k.rivetColour);
            ch.shellN = MakeText(ch.shell.transform, "N", 0, k.shellFrameThick, w, k.shellTextHeight, k.shellFont, TextAlignmentOptions.Center, k.shellTextColour); ch.shellN.fontStyle = FontStyles.Bold;
            // eye: purple almond with a pupil in a purple frame
            ch.eye = HNode(o, "Eye", 0, 0, w, w).gameObject;
            new HFrame(ch.eye.transform, "F", 0, 0, w, w, k.eyeFrameThick, k.eyeFrame);
            HDot(ch.eye.transform, "Almond", w * 0.5f, w * 0.78f, k.almondSize.x, k.almondSize.y, k.almondColour);
            HDot(ch.eye.transform, "Iris", w * 0.5f, w * 0.78f, k.irisSize, k.irisSize, k.irisColour);
            HDot(ch.eye.transform, "Pupil", w * 0.5f, w * 0.78f, k.pupilSize, k.pupilSize, Color.black);
            // lock: gold frame and padlock
            ch.lockG = HNode(o, "Lock", 0, 0, w, w).gameObject;
            new HFrame(ch.lockG.transform, "F", 0, 0, w, w, k.lockFrameThick, k.lockColour);
            new HFrame(ch.lockG.transform, "Shackle", 127 - 17, 53, 34, 34, k.lockFrameThick, k.lockColour);
            HBox(ch.lockG.transform, "Body", 127 - 30, 7, 60, 46, k.lockColour);
            HDot(ch.lockG.transform, "Hole", 127, 30, 8, 8, k.lockHole);
            ch.spike.SetActive(false); ch.shell.SetActive(false); ch.eye.SetActive(false); ch.lockG.SetActive(false);
            // keep the flash on top of the overlays
            v.flash.rectTransform.SetAsLastSibling();
        }

        void HudBuildHero(int i, RectTransform card, HeroView v)
        {
            var k = Tuning<HeroesGameHudTuning>.I;
            var hh = new HeroHud(); heroHud[i] = hh;
            // rarity gems and colour-shape badge, top of the portrait square
            var marks = HNode(card, "Marks", 0, 0, 192, 470); hh.marks = marks.gameObject.AddComponent<CanvasGroup>(); hh.marks.blocksRaycasts = false;
            for (int r = 0; r < 4; r++)
            {
                var d = HBox(marks, "Rar" + r, k.markFirst.x + r * k.markStep, k.markFirst.y - 8, k.markDotSize, k.markDotSize, Color.white); d.pivot = new Vector2(0.5f, 0.5f); d.anchoredPosition = new Vector2(k.markFirst.x + r * k.markStep, k.markFirst.y); d.localRotation = Quaternion.Euler(0, 0, 45);
                hh.rar[r] = d.GetComponent<Image>();
            }
            HDot(marks, "Badge", k.badgePos.x, k.badgePos.y, k.badgeSize, k.badgeSize, k.badgeColour);
            hh.badgeShape = HDot(marks, "BadgeShape", k.badgePos.x, k.badgePos.y, k.badgeShapeSize, k.badgeShapeSize, Color.white);
            // red cross when down
            hh.cross = HNode(card, "Cross", 0, 0, 192, 470).gameObject;
            HBar(hh.cross.transform, "A", 96, 186, k.crossLength, k.crossThick, 45, k.crossColour); HBar(hh.cross.transform, "B", 96, 186, k.crossLength, k.crossThick, -45, k.crossColour);
            // silenced: dark veil, padlock, moves left
            hh.lockG = HNode(card, "Silenced", 0, 0, 192, 470).gameObject;
            HBox(hh.lockG.transform, "Veil", 0, 90, 192, 192, k.hushVeil);
            new HFrame(hh.lockG.transform, "Shackle", 80, 206, 32, 30, 6, k.hushColour);
            HBox(hh.lockG.transform, "Body", 68, 164, 56, 46, k.hushColour);
            HDot(hh.lockG.transform, "Hole", 96, 187, 9, 9, k.hushHole);
            hh.lockT = MakeText(hh.lockG.transform, "T", 0, 100, 192, 60, k.hushFont, TextAlignmentOptions.Center, k.hushColour); hh.lockT.fontStyle = FontStyles.Bold;
            hh.lockT.textWrappingMode = TextWrappingModes.Normal;
            // outlines: shield (pale blue) and tap-fire ring (gold)
            hh.shieldF = new HFrame(card, "ShieldOutline", -3, -3, 198, 476, k.shieldThick, k.shieldColour); hh.shieldF.Show(false);
            hh.tapF = new HFrame(card, "TapRing", -8, -8, 208, 486, k.tapRingThick, k.tapColour); hh.tapF.Show(false);
            hh.tapG = HNode(card, "Tap", 0, 0, 192, 470).gameObject;
            hh.tapT = MakeText(hh.tapG.transform, "T", 0, 94, 192, 40, k.tapFont, TextAlignmentOptions.Center, k.tapColour); hh.tapT.text = "TAP"; hh.tapT.fontStyle = FontStyles.Bold;
            hh.cross.SetActive(false); hh.lockG.SetActive(false); hh.tapG.SetActive(false);
            hh.chFill = v.chBar.fill.GetComponent<Image>(); hh.hpFill = v.hpBar.fill.GetComponent<Image>();
            hh.ghostFill = v.ghostBar.fill.GetComponent<Image>();
            // part 9: the match ring and the ready rim sit just outside the card; the shine runs inside the charge bar
            hh.rim = HRing(card, "ReadyRim", k.readyRimThick);
            hh.ring = HRing(card, "MatchRing", k.matchRingThick);
            var sh = HBox(v.chBar.fill.parent, "Shine", 0, 0, k.chargeShineWidth, 30, Color.white);
            hh.shine = sh.GetComponent<Image>(); hh.shine.sprite = Heroes.VFX.FxTex.Get(Heroes.VFX.FxShape.Glow); sh.gameObject.SetActive(false);
            // READY sits centred on the card (x 96) over the charge bar (y 280 to 310), above the bar text, and pops from that centre
            hh.ready = HNode(card, "Ready", 0, 0, 192, 60); hh.ready.pivot = new Vector2(0.5f, 0.5f); hh.ready.anchoredPosition = new Vector2(96, 295);
            var offs = new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1), new Vector2(-0.7071f, -0.7071f), new Vector2(0.7071f, -0.7071f), new Vector2(-0.7071f, 0.7071f), new Vector2(0.7071f, 0.7071f) };
            hh.readyLine = new TextMeshProUGUI[offs.Length];
            for (int o = 0; o < offs.Length; o++)
            {
                var lt = MakeText(hh.ready, "Line" + o, 0, 0, 192, 60, k.readyFont, TextAlignmentOptions.Center, k.readyOutlineColour);
                lt.rectTransform.anchoredPosition = offs[o] * k.readyOutline; lt.text = "READY"; lt.fontStyle = FontStyles.Bold; hh.readyLine[o] = lt;
            }
            hh.readyT = MakeText(hh.ready, "T", 0, 0, 192, 60, k.readyFont, TextAlignmentOptions.Center, Color.white); hh.readyT.text = "READY"; hh.readyT.fontStyle = FontStyles.Bold;
            hh.ready.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ per frame

        /// <summary>Start of Refresh: the per-frame facts the cells share.</summary>
        void HudBegin()
        {
            for (int c = 0; c < 5; c++) colLive[c] = Rules.ColourLive(g, c);
            lockDim = !Rules.CanSwap(g) || InputHeld;
        }

        /// <summary>The boss panel: boost tick, break meter, caption, tags and the next-attack line.</summary>
        void HudBoss(bool same, Shown sh)
        {
            var k = Tuning<HeroesGameHudTuning>.I;
            var b = g.boss; var D = sh.bossDef ?? b.D; var lab = g.lab;
            hBoost.gameObject.SetActive(lab.boosts);
            bool brk = lab.@break;
            hBrk.fill.parent.gameObject.SetActive(brk);
            if (brk)
            {
                hBrk.Set(g.vuln > 0 ? 1 : (b.BrkMax > 0 ? b.Brk / b.BrkMax : 0));
                hBrkFill.color = g.vuln > 0 ? k.breakFillOpen : k.breakFill;
            }
            float sy = brk ? k.tagsYWithBreak : k.tagsYNoBreak;
            hPill.anchoredPosition = new Vector2(k.pillX, sy); hTagL.rectTransform.anchoredPosition = new Vector2(k.tagLeftX, sy); hTagR.rectTransform.anchoredPosition = new Vector2(k.tagRightX, sy);
            string sub = g.single ? "Single fight" : "Boss " + (sh.stage + 1) + " of " + Data.Run;
            if (lab.elements)
            {
                var cd = Data.Cols[D.El];
                hPillShape.gameObject.SetActive(true); hPillShape.sprite = HudShape(D.El); hPillShape.color = HHex(cd.Col);
                hCaption.rectTransform.anchoredPosition = new Vector2(k.captionShiftX, 0);
                hCaption.text = "<color=" + cd.Col + ">" + cd.Name + "</color> <color=#c9b8e6>· " + sub + "</color>";
            }
            else
            {
                hPillShape.gameObject.SetActive(false); hCaption.rectTransform.anchoredPosition = Vector2.zero;
                hCaption.text = sub;
            }
            // status tags: first at the left, the rest at the right
            string l = "", r = ""; int n = 0;
            if (g.vuln > 0) Tag(ref l, ref r, ref n, "Open +50%", "#ffe27a");
            if (g.hex > 0) Tag(ref l, ref r, ref n, "Marked " + g.hex + (g.hex > 1 ? " moves" : " move"), Data.Cols[4].Col);
            if (g.burns.Count > 0) Tag(ref l, ref r, ref n, "Burning", Data.Cols[0].Col);
            hTagL.text = l; hTagR.text = r;
            // team effects that last as long as the rules keep them: ban while g.ban is set, forge while the forge rush runs
            string bt = "";
            if (g.ban != null) bt = "<color=" + Data.Cols[g.ban.C].Col + ">No " + Data.Cols[g.ban.C].Name + " gems: " + g.ban.Left + (g.ban.Left == 1 ? " swap" : " swaps") + "</color>";
            if (g.forge && g.rush > 0) bt += (bt.Length > 0 ? "   " : "") + "<color=" + Data.Cols[3].Col + ">Forge +50%</color>";
            hTagB.text = bt;
            hPill.gameObject.SetActive(true);

            // next-attack line
            var cine = Director != null ? Director.Cine : null;
            if (!same || g.over || (cine != null && cine.Active)) { bossLine.text = ""; hLinePill.gameObject.SetActive(false); return; }
            bossLine.text = BossLineText(b, D, out bool soon);
            string flying = BossStage.InFlight;   // the attack whose beat is showing replaces the next plan (heroes.html fxBossLine)
            if (flying != null) { bossLine.text = flying; soon = true; }
            bossLine.color = soon ? k.lineSoonColour : b.Kind == "mega" ? k.lineMegaColour : k.lineColour;
            bossLine.fontSizeMax = soon ? k.lineFontSoon : k.lineFont;
            bool has = !string.IsNullOrEmpty(bossLine.text);
            hLinePill.gameObject.SetActive(has);
            if (has)
            {
                float pw = Mathf.Min(k.linePillMaxWidth, bossLine.GetPreferredValues(bossLine.text, 2000f, k.lineSize.y).x + k.linePillPad);
                hLinePill.sizeDelta = new Vector2(pw, k.lineSize.y); hLinePill.anchoredPosition = new Vector2((W - pw) / 2f, k.linePos.y);
            }
        }

        static void Tag(ref string l, ref string r, ref int n, string text, string hex)
        {
            string s = "<color=" + hex + ">" + text + "</color>";
            if (n == 0) l = s; else r = r.Length > 0 ? r + "  " + s : s;
            n++;
        }

        string BossLineText(BossState b, BossDef D, out bool soon)
        {
            var M = D.Mega; int tg = Rules.BossTarget(g);
            string nm = tg >= 0 && tg < N ? FirstOf(tg) : "a hero";
            double md = JsMath.Round(D.Strike * M.Mul * System.Math.Pow(D.Grow, b.N) * g.dmgMul * (M.Kind == "sweep" ? D.Sweep / D.Strike : 1));
            string who;
            switch (b.Kind)
            {
                case "sweep": who = "Sweep on the whole team"; break;
                case "frost": who = "Frost on the board"; break;
                case "strike": who = "Strike on " + nm; break;
                case "silence": who = "Silence on " + nm; break;
                case "slash": who = "Slash on " + nm + " and its column"; break;
                case "drain": who = "Drain on every bar"; break;
                case "piece": who = "Places " + (b.Pk == "spike" ? "a spike (3 moves)" : b.Pk == "shell" ? "a shell" : b.Pk == "eye" ? "an eye (faster mega)" : "a lock"); break;
                case "mega":
                    {
                        int need = (int)System.Math.Ceiling(System.Math.Max(0, b.MegaNeed - b.Mdmg));
                        who = b.Broken ? "Mega broken, it fizzles" : "Mega: " + (long)md + (M.Kind == "sweep" ? " each" : " on " + nm) + ", " + need + " damage breaks it";
                        break;
                    }
                default: who = KindName(b.Kind); break;
            }
            int n = System.Math.Max(0, b.Timer); soon = n <= 1;
            bool rush = g.rush > 0, megaMoves = b.Kind == "mega" && !rush && g.mode != "timed";
            string when;
            if (megaMoves) when = n <= 0 ? " now" : n == 1 ? " after this move" : " in " + n + " moves";
            else if (rush) when = g.frozen ? ": frozen" : ": waits for the rush";
            else if (n <= 0) when = " now";
            else if (g.mode == "timed") when = " in " + System.Math.Max(0, (n - 1) * Data.TickS + Data.TickS - g.tickT).ToString("0.0", CultureInfo.InvariantCulture) + " s";
            else when = n == 1 ? " after this move" : " in " + n + " moves";
            if (megaMoves) return b.Broken ? "Mega broken, it fizzles" + when : "Mega" + when + ": " + who.Substring(6);
            return who + when;
        }

        /// <summary>The strip row, rush border, preview row and the message line.</summary>
        void HudRefresh()
        {
            var ht = Tuning<HeroesGameHudTuning>.I;
            bool rush = g.rush > 0, timed = g.mode == "timed", over = g.over;
            // rush bar / boss clock
            bool bar = rush || (timed && !over);
            hStripBarRoot.SetActive(bar);
            if (rush)
            {
                var c = g.frozen ? ht.rushFrozenColour : ht.stripFill;
                hStripBar.Set(g.rush / 6.0); hStripFill.color = c; hStripBack.color = ht.stripBack;
                hStripText.color = c;
                hStripText.text = "Rush " + g.rush.ToString("0.0", CultureInfo.InvariantCulture) + "s: free swaps" + (g.frozen ? ", boss frozen" : ", hit every second");
            }
            else if (timed && !over)
            {
                hStripBar.Set(g.tickT / Data.TickS); hStripFill.color = ht.clockFill; hStripBack.color = ht.stripBack;
                hStripText.color = ht.clockText; hStripText.text = "boss clock";
            }
            else hStripText.text = "";
            if (g.lab.swapplaces && !over && !rush && !timed) { hSwapText.text = g.spUsed ? "Swap places used" : "Swap places ready"; hSwapText.color = g.spUsed ? ht.swapUsedColour : ht.swapReadyColour; }
            else hSwapText.text = "";
            if (g.stash.HasValue) { hStashText.text = "Stash held: tap a gem to place it"; hStashText.color = HHex(Data.Cols[g.stash.Value].Col); }
            else hStashText.text = "";
            if (g.ban != null) { hBanText.text = "No " + Data.Cols[g.ban.C].Name + ": " + g.ban.Left + " swaps"; hBanText.color = HHex(Data.Cols[g.ban.C].Col); }
            else hBanText.text = "";

            // rush border
            hRushF.Show(rush);
            if (rush) { var c = g.frozen ? ht.rushFrozenColour : ht.stripFill; c.a = ht.rushPulseBase + ht.rushPulseAmp * Mathf.Sin((float)g.t * ht.rushPulseSpeed); hRushF.Set(c); }

            // next-gem preview row
            bool pv = g.next != null;
            hPrevRoot.gameObject.SetActive(pv);
            if (pv)
                for (int c = 0; c < N; c++)
                {
                    int k = Mathf.Clamp(g.next[c], 0, 4); var col = cols[k];
                    hPrevBg[c].color = new Color(col.r, col.g, col.b, ht.previewTileAlpha);
                    hPrevShape[c].sprite = HudShape(k); hPrevShape[c].color = col;
                }

            // cast note
            if (hNoteT > 0) hNoteT -= Time.deltaTime;
            bool noteOn = hNoteT > 0 && !g.over;
            hNoteBox.gameObject.SetActive(noteOn);
            if (noteOn) { float na = Mathf.Clamp01(hNoteT / ht.noteFade); hNoteBox.GetComponent<Image>().color = new Color(ht.noteColour.r, ht.noteColour.g, ht.noteColour.b, ht.noteColour.a * na); var nc = hNoteText.color; nc.a = na; hNoteText.color = nc; }

            // message line: a queued toast wins, then fade over the last 0.3 s
            if (hudSay != null) { Say(hudSay, hudSayT); hudSay = null; }
            float f = Mathf.Clamp01(bannerT / ht.bannerFade);
            bannerBg.gameObject.SetActive(bannerT > 0 && !MessagesWait);
            var bc = bannerCol; bc.a = ht.bannerAlpha * f; bannerBg.color = bc;
            bannerText.color = new Color(1, 1, 1, f);
        }

        void HudCell(int j, CellView v, bool has, int k)
        {
            var ch = cellHud[j]; if (ch == null) return;
            var ht = Tuning<HeroesGameHudTuning>.I;
            ch.over.gameObject.SetActive(has);
            if (!has) return;
            var bfx = Director.Board;
            ch.over.anchoredPosition = ht.overCentre + bfx.Offset(j);
            var gs = bfx.Scale(j); ch.over.localScale = new Vector3(gs.x, gs.y, 1);
            // dead colour 35%, board locked 80%
            bool dead = !colLive[k] && !g.lab.revive;
            var gc = v.gem.color; gc.a = dead ? ht.gemDeadAlpha : lockDim ? ht.gemLockedAlpha : 1f; v.gem.color = gc;
            if (v.ice.gameObject.activeSelf && ch.iceN != null) ch.iceN.text = g.ice[j] > 0 ? g.ice[j].ToString() : "";
            // pieces: hidden until the director's placement beat lands (PieceShown)
            var p = g.piece != null && Director.PieceShown(j) ? g.piece[j] : null;
            string pk = p != null ? p.K : null;
            ch.spike.SetActive(pk == "spike"); ch.shell.SetActive(pk == "shell"); ch.eye.SetActive(pk == "eye"); ch.lockG.SetActive(pk == "lock");
            if (pk == "spike") { ch.spikeN.text = p.N.ToString(); ch.spikeBadge.color = p.N <= 1 ? ht.spikeBadgeUrgent : ht.spikeBadgeColour; }
            else if (pk == "shell") ch.shellN.text = p.N == 1 ? "x1" : "x2";
        }

        // Idle motion and accent from the hero's Inspector asset (HeroAsset bob, breathe, accent). Still when down or
        // with reduced motion on; the portrait's rest position is read once from the card layout.
        readonly Vector2[] portraitRest = new Vector2[N]; readonly bool[] portraitRestSet = new bool[N];
        void HudIdle(int i, Hero h, HeroView v, bool down)
        {
            var k = Tuning<HeroesGameHudTuning>.I;
            var ha = HeroesCatalog.I != null ? HeroesCatalog.I.Hero(h.Name) : null;
            if (v.ability != null) v.ability.color = ha != null ? Color.Lerp(k.abilityTint, ha.accent, k.abilityAccentMix) : k.abilityTint;
            if (v.portrait == null) return;
            var rt = v.portrait.rectTransform;
            if (!portraitRestSet[i]) { portraitRest[i] = rt.anchoredPosition; portraitRestSet[i] = true; }
            bool still = down || ha == null || (fxFeel != null && fxFeel.reducedMotion);
            float t = Time.time * (ha != null ? ha.bobSpeed : 0f) * 2f * Mathf.PI + i * 1.3f;
            float bob = still ? 0f : ha.bobAmplitude * Mathf.Sin(t);
            float br = still ? 1f : 1f + ha.breatheScale * Mathf.Sin(t * 0.5f);
            rt.anchoredPosition = portraitRest[i] + new Vector2(0, bob);
            rt.localScale = new Vector3(br, br, 1);
        }

        void HudHero(int i, Hero h, HeroView v, bool down, bool hush, Shown sh)
        {
            var hh = heroHud[i]; if (hh == null) return;
            var k = Tuning<HeroesGameHudTuning>.I;
            Color col = cols[h.C];
            hh.strip.color = col;
            // rarity gems and colour-shape badge, dimmed when down
            hh.marks.alpha = down ? k.marksDownAlpha : 1f;
            var rc = HHex(Data.Rar[Mathf.Clamp(h.R, 0, 3)].Col);
            for (int r = 0; r < 4; r++) { hh.rar[r].gameObject.SetActive(r <= h.R); hh.rar[r].color = rc; }
            hh.badgeShape.sprite = HudShape(h.C); hh.badgeShape.color = col;
            // down: red cross and grey portrait
            hh.cross.SetActive(down);
            if (v.portrait != null) v.portrait.color = down ? k.downPortrait : Color.white;
            HudIdle(i, h, v, down);
            // health bar, or the revive bar on a downed card when revive is on
            if (down && g.lab.revive)
            {
                v.hpBar.Set(h.Rev / Data.RevNeed); v.ghostBar.Set(0);
                hh.hpFill.color = new Color(col.r, col.g, col.b, k.reviveBarAlpha);
                v.hp.text = Mathf.FloorToInt((float)h.Rev) + "/" + (int)Data.RevNeed;
            }
            else hh.hpFill.color = h.Max > 0 && sh.hp[i] / h.Max < k.hpLowShare ? k.hpLowColour : k.hpGoodColour;
            // charge bar: full when queued or held, in the hero colour (part 9: no longer white, so READY and the shine read on it)
            bool held = g.lab.tapfire && !down && !hush && h.Charge >= h.Need;   // a silenced hero cannot fire (Rules.CanFire), so no TAP ring
            bool full = h.Queued || held;
            hh.chFill.color = col;
            if (full) v.chBar.Set(1);
            // a queued hero (or one held for a tap) pulses its glow while it waits, like heroes.html 2189
            if (full && !down) v.glow.color = Heroes.VFX.Fx.Hdr(col, Mathf.Max(Director.CardGlowAmt(i), 0.45f + 0.25f * Mathf.Sin((float)g.t * 10f)) * 0.9f);
            // tap-fire ring and label
            float pulse = k.tapPulse.x + k.tapPulse.y * Mathf.Sin((float)g.t * k.tapPulse.z);
            hh.tapF.Show(held); hh.tapG.SetActive(held);
            if (held) { var rcol = k.tapColour; rcol.a = pulse; hh.tapF.Set(rcol); hh.tapT.color = rcol; }
            // shield outline
            hh.shieldF.Show(sh.shield[i] > 0);
            // silenced
            hh.lockG.SetActive(hush && !down);
            if (hush && !down) hh.lockT.text = "silenced\n" + h.Hush + (h.Hush > 1 ? " moves" : " move");
            // state label: only the bench is named (down shows the cross, silence the padlock)
            v.state.text = h.Bench ? "benched" : "";
            v.state.color = k.stateLabelColour;
            HudFeel(i, h, v, down, !down && (full || h.Charge >= h.Need), col);
        }

        /// <summary>
        /// Part 9 card feel, drawn from state and the HUD clock: the scale bump, colour ring and flash when the card's colour
        /// matches; the ready rim that snaps in and breathes while the ability waits, with READY popping and a shine running
        /// along the full charge bar; the health fill flashing white on a drop over the warm lagging bar.
        /// </summary>
        void HudFeel(int i, Hero h, HeroView v, bool down, bool ready, Color col)
        {
            var hh = heroHud[i]; var k = Tuning<HeroesGameHudTuning>.I; bool still = ReducedMotion;
            var card = v.bg.rectTransform; bool front = false;
            // match pulse: scale bump, ring spreading out, white flash for the biggest matches
            float sc = 1f;
            if (hh.pulseAt >= 0)
            {
                float a = hudClock - hh.pulseAt;
                float q = a / Mathf.Max(0.01f, k.matchPulseTime), rq = a / Mathf.Max(0.01f, k.matchRingTime), fq = a / Mathf.Max(0.01f, k.matchFlareTime);
                if (q > 0 && q < 1 && !still && !down) sc = 1f + hh.pulseAmp * Mathf.Sin(Mathf.PI * q);
                bool ringOn = rq > 0 && rq < 1 && !down;
                hh.ring.gameObject.SetActive(ringOn);
                if (ringOn)
                {
                    HGrow(hh.ring, Mathf.Lerp(k.matchRingGrow.x, k.matchRingGrow.y, Heroes.VFX.Ease.OutCubic(rq)));
                    var rc = Color.Lerp(col, Color.white, k.matchRingWhiten); rc.a = hh.ringAlpha * (1f - Heroes.VFX.Ease.InQuad(rq)); hh.ring.color = rc;
                    front = true;
                }
                if (hh.flare && fq > 0 && fq < 1 && !down) { var fc = v.flash.color; fc.a = Mathf.Max(fc.a, k.matchFlareAlpha * (1f - fq)); v.flash.color = fc; }
                if (a > Mathf.Max(k.matchPulseTime, Mathf.Max(k.matchRingTime, k.matchFlareTime))) { hh.pulseAt = -1; hh.ring.gameObject.SetActive(false); }
            }
            else hh.ring.gameObject.SetActive(false);
            card.localScale = new Vector3(sc, sc, 1);
            // the first and last cards grow from their outer edge (the card pivot stays in the middle for the director's tilt and aim)
            if (sc != 1f && k.matchPulseEdgePivot && (i == 0 || i == N - 1)) card.anchoredPosition += new Vector2((i == 0 ? 1f : -1f) * card.rect.width * 0.5f * (sc - 1f), 0);
            if (sc > 1f) front = true;

            // ready: the rim snaps in from wide, then breathes; READY pops; a shine runs along the full charge bar
            if (ready && !hh.wasReady) hh.readyAt = hudClock;
            hh.wasReady = ready;
            hh.rim.gameObject.SetActive(ready);
            hh.shine.gameObject.SetActive(ready);
            hh.ready.gameObject.SetActive(ready);   // on before its width is read below
            if (ready)
            {
                float pq = Mathf.Clamp01((hudClock - hh.readyAt) / Mathf.Max(0.01f, k.readyPopTime));
                float pop = still ? 1f : Heroes.VFX.Ease.OutCubic(pq);
                HGrow(hh.rim, Mathf.Lerp(k.readyRimFrom, k.readyRimGrow, pop));
                var rc = Color.Lerp(col, Color.white, k.readyRimWhiten);
                rc.a = pq < 1 ? Mathf.Lerp(Mathf.Min(1f, k.readyRimPulse.x + k.readyRimPulse.y), k.readyRimPulse.x, pq) : k.readyRimPulse.x + k.readyRimPulse.y * Mathf.Sin((hudClock - hh.readyAt - k.readyPopTime) * k.readyRimPulse.z);
                hh.rim.color = rc;
                if (pq < 1) front = true;
                // READY pops from its centre; the start scale is capped so it never gets wider than readyMaxWidth (the card is 192)
                var rcol = Color.Lerp(col, Color.white, k.readyWhiten); rcol.a = 1f; hh.readyT.color = rcol;
                float wide = hh.readyT.preferredWidth + 2f * k.readyOutline;
                float cap = wide > 1f ? Mathf.Max(1f, k.readyMaxWidth / wide) : 1f;
                float cs = still ? 1f : Mathf.LerpUnclamped(Mathf.Min(k.readyPopScale, cap), 1f, Heroes.VFX.Ease.OutBack(pq));
                cs = Mathf.Min(cs, cap);
                hh.ready.localScale = new Vector3(cs, cs, 1);
                float run = Mathf.Repeat((hudClock - hh.readyAt) * k.chargeShineSpeed, 1f);
                var sr = hh.shine.rectTransform; sr.anchoredPosition = new Vector2(run * (168f - k.chargeShineWidth), 0);
                hh.shine.color = new Color(1, 1, 1, k.chargeShineAlpha * Mathf.Sin(Mathf.PI * run));
            }
            v.charge.enabled = !ready;
            v.charge.rectTransform.localScale = Vector3.one;

            // health drop: the fill flashes white briefly, the lagging bar goes from its hit colour to its drain colour (both warm by default)
            hh.hitAge += Time.deltaTime;
            if (!(down && g.lab.revive))
            {
                float hf = 1f - Mathf.Clamp01(hh.hitAge / Mathf.Max(0.01f, k.hpFlashTime));
                if (hf > 0) hh.hpFill.color = Color.Lerp(hh.hpFill.color, Color.white, hf);
            }
            hh.ghostFill.color = Color.Lerp(Tuning<HeroesGameTuning>.I.hpGhostFill, k.hpGhostDrain, Mathf.Clamp01(hh.hitAge / Mathf.Max(0.01f, k.hpGhostTintTime)));

            // a card that grows past its slot draws over its neighbours (cards are consecutive children of the play rect)
            if (front)
            {
                int last = card.GetSiblingIndex();
                for (int j = 0; j < N; j++) if (heroes[j] != null) last = Mathf.Max(last, heroes[j].bg.rectTransform.GetSiblingIndex());
                if (card.GetSiblingIndex() != last) card.SetSiblingIndex(last);
            }
        }

        /// <summary>Called when a hero's shown health drops: restarts the white flash and the lagging bar tint.</summary>
        void HudHeroHit(int i) { if (i >= 0 && i < N && heroHud[i] != null) heroHud[i].hitAge = 0; }
    }
}
