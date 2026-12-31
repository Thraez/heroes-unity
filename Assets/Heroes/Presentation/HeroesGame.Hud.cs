using System.Collections.Generic;
using System.Globalization;
using Heroes.Logic;
using Heroes.VFX;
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
        /// <summary>The next-attack line: the intent box (or the Rush box while a Rush runs).</summary>
        public RectTransform BossLinePart => PlateIntentPart != null ? PlateIntentPart : bossLine != null ? bossLine.rectTransform : null;
        /// <summary>The boss's element pill, with the colour it is weak to.</summary>
        public RectTransform BossElementPart => plElPill;
        /// <summary>The daze meter under the health bar (hidden when Break meter is off).</summary>
        public RectTransform BreakBarPart => PlateDazePart;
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
            /// <summary>The top bar goes up and the sides grow; the root is moved by its owner.</summary>
            public void Taller(float more) { e[1].rectTransform.anchoredPosition += new Vector2(0, more); foreach (int i in new[] { 2, 3 }) e[i].rectTransform.sizeDelta += new Vector2(0, more); }
            public void Show(bool on) { if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on); }
        }

        sealed class CellHud
        {
            public RectTransform over;
            public GameObject spike, shell, eye, lockG, cage; public GameObject[] bars; public Image cageArt; public TextMeshProUGUI cageN;
            public Image spikeBadge; public TextMeshProUGUI spikeN, shellN, iceN;
        }

        /// <summary>Seconds of fight shown so far (stops while paused). Drives the card pulses and the boss bar shake.</summary>
        float hudClock;

        bool ReducedMotion => fxFeel != null && fxFeel.reducedMotion;

        readonly CellHud[] cellHud = new CellHud[FightLayout.MostCells];
        readonly bool[] colLive = new bool[5];
        bool lockDim;
        string hudSay; float hudSayT;

        // boss panel parts (the plate itself is in BossPlate.cs)
        RectTransform hBoost;
        // cast note under the boss (heroes.html 1651-1664)
        RectTransform hLinePill, hNoteBox; TextMeshProUGUI hNoteText; float hNoteT, hNoteLife, hNoteCineGap;
        // strip row
        Bar hStripBar; Image hStripFill, hStripBack; GameObject hStripBarRoot;
        TextMeshProUGUI hStripText, hSwapText, hStashText, hBanText;
        // board extras
        HFrame hRushF; Image hRushGlow;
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

        static readonly WordBook firstNames = new WordBook(name => { int i = name.IndexOf(' '); return i > 0 ? name.Substring(0, i) : name; });
        static string First(string name) => firstNames[name];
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
                case "megabreak":
                    if (e.Bool("wall") || e.Bool("lure") || e.Bool("curtain") || e.Bool("names")) break;   // the ice wall, the drowned swarm and the dark curtains: BROKEN and the dazed tag say it
                    s = e.Bool("counter") && g.boss != null && Rules.RootsOn(g.lab, g.boss.D) ? "The last root is gone! It drops its arm, dazed" : e.Bool("counter") ? "Countered! The boss is dazed" : "Mega broken!"; t = 1.3f; break;
                case "megafizz": s = e.Bool("embers") ? "No embers left! Wildfire fizzles, the swarm is dazed" : "The mega fizzles"; t = e.Bool("embers") ? 1.3f : 1.1f; break;
                case "rage": s = "The boss is angry: it hits harder every move"; t = 2f; break;
                case "break": s = e.Bool("mega") ? "Break! The mega is cancelled" : Rules.MarksLeft(g) > 0 || Rules.WallUp(g) || Rules.SwarmOut(g) || Rules.CurtainsUp(g) || Rules.PagesOut(g) ? "Dazed! The mega is held back" : "Dazed! The boss skips its attack"; t = 1.5f; break;
                case "drainall":
                    {
                        double share = g.boss != null && g.boss.D != null ? g.boss.D.DrainAll : 0;
                        s = share > 0 ? "Every bar lost " + JsMath.Round(share * 100) + "%" : "Every bar drained"; t = 1.2f; break;
                    }
                case "hush":
                    {
                        int slot = e.Int("slot"), mv = slot >= 0 && slot < g.team.Length ? g.team[slot].Hush : 0;
                        s = FirstOf(slot) + " is silenced" + (mv > 0 ? ": no charge for " + mv + (mv == 1 ? " move" : " moves") : ""); t = 1.4f; break;
                    }
                case "veil":
                    {
                        int n = e.Int("swaps");
                        string what = "no " + Data.Cols[Mathf.Clamp(e.Int("c"), 0, 4)].Name + " gems for " + n + (n == 1 ? " swap" : " swaps");
                        s = FirstTime("veil") ? "Veil: " + what + " (the fullest bar's colour)" : "Veil: " + what; t = 1.4f; break;
                    }
                case "frost":
                    // chill: on a move with no attack one gem ices over; said once a fight, since it comes nearly every move
                    if (e.Bool("chill") && FirstTime("chill"))
                    {
                        int thaw = g.boss != null && g.boss.D != null ? g.boss.D.ChillThaw : 0;
                        s = "Chill: one gem iced" + (thaw > 0 ? " for " + thaw + (thaw == 1 ? " move" : " moves") : "") + " on every quiet move"; t = 1.5f;
                    }
                    break;
                case "revive": s = FirstOf(e.Int("slot")) + " is back up"; t = 1.1f; break;
                case "freed": s = FirstOf(e.Int("slot")) + " is free!"; t = 1.6f; break;
                case "down": s = FirstOf(e.Int("slot")) + (g.lab.wounded ? " is wounded: half strength" : " is down"); t = g.lab.wounded ? 1.5f : 1.1f;
                    if (Director != null && Director.S != null && Director.DownIn > 0.05f) { string say = s; float len = t; var fight = g; s = null; Director.S.After(Director.DownIn, () => { if (ReferenceEquals(g, fight)) { hudSay = say; hudSayT = len; } }, true); }   // with the blow, not before it
                    break;
                case "boost":
                    foreach (var x in Data.Boosts) if (x.Key == e.Str("k")) s = x.Name + "!";
                    t = 0.9f; break;
                case "vault":
                    if (e.Str("op") == "shut") { s = "Out of moves: the vault is shut for good"; t = 2f; }
                    break;
                case "shuffle": s = "No plays left: gems reshuffled"; t = 0.9f; break;
                case "rushend": s = "Rush over"; t = 0.8f; break;
                case "unban": s = Data.Cols[Mathf.Clamp(e.Int("c"), 0, 4)].Name + " gems fall again"; t = 0.9f; break;
                case "special": CastNote(e); break;
                case "match": if (e.Bool("alive") || e.Bool("wounded")) PulseCard(e.Int("slot"), e.Int("n"), e.Int("chain")); break;
                case "piece":
                    {
                        string op = e.Str("op"), k = e.Str("k");
                        string by = e.Str("by");
                        if (k == "cage") { if (op == "dent") { int left = e.Int("left"); s = left == 1 ? "The cage is about to break" : "The cage cracks: " + left + " more"; t = 1.0f; } }
                        else if (op == "place" && by == "root")
                        {
                            // a slam places a shell or two in one batch: the first one's line stays (a queued line is this batch's)
                            string who = FirstOf(e.Int("j") % N);
                            if (FirstTime("root")) { s = "Roots on " + who + "'s column: shells grow over gems"; t = 1.6f; }
                            else if (hudSay == null) { s = "Roots on " + who + "'s column"; t = 1.2f; }
                        }
                        else if (op == "place" && k == "ember")
                        {
                            // a sweep lights two at once: the first one's line stays (a queued line is this batch's)
                            if (FirstTime("ember")) { s = "Ember lit: clear it in " + Data.EmberFuse + " moves or it burns the hero above"; t = 1.8f; }
                            else if (hudSay == null) { s = "The boss lit an ember"; t = 1.1f; }
                        }
                        else if (op == "place") { s = "The boss placed " + Article(k) + " " + k; t = 1.1f; }
                        else if (op == "defuse") { s = k == "ember" ? "Ember put out" : "Spike defused"; t = 0.9f; }
                        else if (op == "crack") { s = "Shell cracked: +" + Data.ShellCharge.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + " charge"; t = 1.0f; }
                        else if (op == "free") { s = "The board was stuck: shells and locks fell away"; t = 1.2f; }
                        break;
                    }
            }
            // Applied in HudRefresh, after Play has run, so this wins over the older one-word banner.
            if (s != null) { hudSay = s; hudSayT = t; }
        }

        // toasts said once a fight (the first root slam, ember, chill and veil): which ones this fight has shown
        readonly HashSet<string> toastSeen = new HashSet<string>(); Game toastGame;

        /// <summary>True the first time a toast key comes up in this fight, false after (a new fight starts over).</summary>
        bool FirstTime(string key)
        {
            if (!ReferenceEquals(g, toastGame)) { toastGame = g; toastSeen.Clear(); }
            return toastSeen.Add(key);
        }

        /// <summary>"a" or "an" for a word ("an ember", "an eye", "a spike").</summary>
        static string Article(string word) => !string.IsNullOrEmpty(word) && "aeiouAEIOU".IndexOf(word[0]) >= 0 ? "an" : "a";

        // ------------------------------------------------------------------ cast note

        /// <summary>The cast note without a fight to read numbers from (the hero's own numbers are left out).</summary>
        public static string CastNoteText(GameEvent e) => CastNoteText(e, null, null);

        /// <summary>
        /// The one line that says what a cast did, with its numbers, in plain words ("All heroes shielded 65", "Mirel healed
        /// the team 40% (5 gems)", "Boss attack delayed 2 moves"). The numbers are the caster's own (h.Sp, 10% more for an
        /// amount ability when bonded, as the rules do). fallen names the heroes a revive raised. Null when the kind needs no
        /// line (a plain big hit: its damage number says it).
        /// </summary>
        public static string CastNoteText(GameEvent e, Game g, string fallen = null)
        {
            int n = e.Int("n"), slot = e.Int("slot"); string k = e.Str("kind");
            Hero h = g != null && slot >= 0 && slot < g.team.Length ? g.team[slot] : null;
            SpDef sp = h != null ? h.Sp : null;
            double pow = sp != null ? sp.Pow : 0;
            if (h != null && g.lab.bonds && Data.IsAmtPow(k) && Rules.BondedWith(g, h)) pow *= 1.1;
            string who = h != null ? First(h.Name) : null;
            string ShareText(double share) => JsMath.Round(share * 100) + "%";
            string Moves(double m) { int i = (int)m; return i + (i == 1 ? " move" : " moves"); }
            string ColName(string key) => Data.Cols[Mathf.Clamp(e.Int(key), 0, 4)].Name;
            if (h != null && e.Has("board"))
            {
                // Lab 'boardcast': what the cast found on the board
                int found = e.Ints("board").Count; string more = JsMath.Round(100 * e.Num("boardAdd")).ToString(System.Globalization.CultureInfo.InvariantCulture) + "%";
                if (k == "nuke") return who + " hit " + more + " harder: " + found + (found == 1 ? " blast" : " blasts") + " on the board";
                if (k == "shield") return "All heroes shielded " + JsMath.Round(pow * (1 + e.Num("boardAdd"))) + ", " + more + " more: the piece sits low";
            }
            switch (k)
            {
                case "healx":
                    {
                        string amt = sp != null ? ShareText(pow * n) : JsMath.Round(8.0 * n) + "%";
                        return (who != null ? who + " healed the team " : "Healed ") + amt + " (" + n + (n == 1 ? " gem)" : " gems)");
                    }
                case "revive":
                    {
                        string rest = sp != null ? "team healed " + ShareText(sp.Rest) : "team healed";
                        if (!string.IsNullOrEmpty(fallen)) return fallen + " back up, " + rest;
                        return sp != null ? "Team healed " + ShareText(sp.Rest) : "Team rekindled";
                    }
                case "shield": return sp != null ? "All heroes shielded " + JsMath.Round(pow) : "Team shielded";
                case "selfshield":
                    if (sp == null) return "Shielded";
                    return who + " shielded " + JsMath.Round(pow) + (h.Passive == "guard" ? ", guards its neighbours" : "");
                case "stun": return sp != null ? "Boss attack delayed " + Moves(pow) : "Boss attack delayed";
                case "burn": return "Boss burns for 4 moves";
                case "hex": return sp != null ? "Boss takes 50% more damage for " + Moves(pow) : "Boss takes 50% more damage";
                case "frenzy": return sp != null ? "Rush: the boss waits " + JsMath.Round(sp.Pow) + " s" : "Rush! Swap fast";
                case "forge": return sp != null ? "Rush: the boss waits " + JsMath.Round(sp.Pow) + " s, gem hits +50%" : "Rush! Boss frozen, +50%";
                case "rally": return sp != null ? "Every other hero +" + ShareText(pow) + " charge" : "Bars rallied";
                case "siphon": return sp != null ? "Team heals " + ShareText(pow) + " of the hit" : "Team siphons";
                case "nukex": return n + " " + ColName("c") + " gems, healed " + (sp != null ? ShareText(sp.Heal * n) : JsMath.Round(4.0 * n) + "%");
                case "lastx": return "+" + JsMath.Round(100.0 * e.Num("miss")) + "% for lost health";
                case "ban":
                    {
                        if (!e.Has("ban")) return null;
                        int sw = sp != null ? (int)sp.Pow : 0;
                        return "No " + ColName("ban") + " gems" + (sw > 0 ? " for " + sw + (sw == 1 ? " swap" : " swaps") : "");
                    }
                case "convert": return e.Has("from") ? ColName("from") + " turns " + ColName("c") : null;
                case "stash": return e.Has("cell") ? ColName("c") + " gem stashed: tap any gem to drop it" : null;
                case "shatter": return e.Has("from") ? ColName("from") + " shattered" : null;
                case "feed": return e.Has("from") && e.Has("to") ? ColName("from") + " turns " + ColName("to") : null;
                default: return null;
            }
        }

        void CastNote(GameEvent e)
        {
            // a revive names the heroes the player saw down (the shown state still has them down when the event arrives)
            string fallen = null;
            if (e.Str("kind") == "revive" && Director != null && Director.shown != null)
            {
                var names = new List<string>();
                for (int i = 0; i < g.team.Length && i < Director.shown.hp.Length; i++) if (!g.team[i].Bench && Director.shown.hp[i] <= 0) names.Add(First(g.team[i].Name));
                if (names.Count > 0) fallen = names.Count == 1 ? names[0] : string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[names.Count - 1];
            }
            if (e.Has("board") && Director != null) { if (pieceFx == null) pieceFx = new HeroPieceFx(Director); pieceFx.BoardCast(e.Int("slot"), e.Int("c"), e.Ints("board")); }
            string s = CastNoteText(e, g, fallen);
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
            // the stage line, health bar, daze meter, status tags, trait and intent boxes are the boss plate (BossPlate.cs),
            // built at the end of this method; the boost tick sits on its bar
            // the cast note: a dark pill with one line, low in the boss panel above the next-attack line
            hNoteBox = HBox(play, "CastNote", k.notePos.x, k.notePos.y, k.noteSize.x, k.noteSize.y, k.noteColour);
            hNoteText = MakeText(hNoteBox, "T", 0, 0, k.noteSize.x, k.noteSize.y, k.noteFont, TextAlignmentOptions.Center, Color.white); hNoteText.fontStyle = FontStyles.Bold;
            hNoteText.enableAutoSizing = true; hNoteText.fontSizeMin = k.noteFontMin; hNoteText.fontSizeMax = k.noteFont;
            hNoteBox.gameObject.SetActive(false);
            // the next-attack line; PlateBuild moves it into the intent box, which is its pill now
            bossLine = MakeText(play, "BossLine", k.linePos.x, k.linePos.y, k.lineSize.x, k.lineSize.y, k.lineFont, TextAlignmentOptions.Center, k.lineColour);
            bossLine.fontStyle = FontStyles.Bold; bossLine.enableAutoSizing = true; bossLine.fontSizeMin = k.lineFontMin; bossLine.fontSizeMax = k.lineFont;
            PlateBuild();
            var pk = Tuning<BossPlateTuning>.I;
            hBoost = HBox(plBar, "BossBoostTick", pk.barSize.x * (float)Data.BoostAt[0] - k.boostTickWidth * 0.5f, -4, k.boostTickWidth, pk.barSize.y + 8, k.boostTickColour); hBoost.gameObject.SetActive(false);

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
            // the Rush rim: a thin gold line with a soft glow round it (layout B numbers live in HeroStageTuning)
            var rk = Tuning<HeroStageTuning>.I; float gl = Mathf.Max(1f, rk.rushBoardGlow);
            hRushGlow = Img(play, "RushGlow", BoardX - k.rushFrameGrow - gl, BoardTop - 1000 - k.rushFrameGrow - gl, k.rushFrameSize + 2 * gl, k.rushFrameSize + 2 * gl, new Color(1, 1, 1, 0), SoftFrameSprite(24, Mathf.RoundToInt(gl)), true);
            hRushGlow.raycastTarget = false; hRushGlow.gameObject.SetActive(false);
            hRushF = new HFrame(play, "RushBorder", BoardX - k.rushFrameGrow, BoardTop - 1000 - k.rushFrameGrow, k.rushFrameSize, k.rushFrameSize, rk.rushBoardRimThick, rk.rushBoardRim); hRushF.Show(false);
            // next-gem preview row above the board, just over the strip row (the boss line moved up to make room)
            var sk = Tuning<HeroStageTuning>.I;
            hPrevRoot = HNode(play, "Preview", 0, sk.previewRow.x, W, sk.previewRow.y); hPrevRoot.gameObject.SetActive(false);
            // layout B: the cast note sits just over the heads (HudBuildBoss made it, this only moves it)
            if (hNoteBox != null) { hNoteBox.anchoredPosition = new Vector2(sk.noteRect.x, sk.noteRect.y); hNoteBox.sizeDelta = new Vector2(sk.noteRect.z, sk.noteRect.w); hNoteText.rectTransform.sizeDelta = hNoteBox.sizeDelta; }
            for (int c = 0; c < N; c++)
            {
                float x = BoardX + c * CellPitch + k.previewTileX;
                hPrevBg[c] = HBox(hPrevRoot, "Tile" + c, x, 0, k.previewTileWidth, sk.previewRow.y, Color.white).GetComponent<Image>();
                hPrevShape[c] = HBox(hPrevRoot, "Shape" + c, x + k.previewShapePos.x, k.previewShapePos.y, k.previewShapeSize, k.previewShapeSize, Color.white).GetComponent<Image>();
            }
            // the swap the game took and holds: one rounded frame round both gems, a dark edge under a bright line
            hHeld = HNode(play, "HeldSwap", 0, 0, 10, 10);
            foreach (bool edge in new[] { true, false })
            {
                var im = PImg(hHeld, edge ? "Edge" : "Line", 0, 0, 0, 0, PlRound(k.heldCorner, Mathf.RoundToInt(edge ? k.heldWidth + 2 * k.heldEdge : k.heldWidth)), edge ? k.heldEdgeColour : k.heldColour);
                var r = im.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; float g0 = edge ? k.heldEdge : 0; r.offsetMin = new Vector2(-g0, -g0); r.offsetMax = new Vector2(g0, g0);
                if (!edge) hHeldLine = im;
            }
            hHeld.gameObject.SetActive(false);
            PieceBuildBoard();   // hero-piece links over the cells (HeroesGame.Pieces.cs)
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

        /// <summary>
        /// The spike piece: two painted thorns (grove-thorn, in spikeBark) that root at the cell's lower corners and curl in
        /// over the gem's sides, and a lump of the Colossus's own bark between their feet. The gem's middle stays clear, since
        /// its colour is what breaks the spike. False when a painting is missing.
        /// </summary>
        static bool HThorns(Transform parent, float w, HeroesGameHudTuning k)
        {
            var left = Heroes.VFX.FxArt.Pick("grove-thorn", 0); var right = Heroes.VFX.FxArt.Pick("grove-thorn", 1); var lump = Heroes.VFX.FxArt.Pick("colossus-debris", 1);
            if (left == null || right == null || lump == null) return false;
            var root = HNode(parent, "Thorns", 0, 0, w, w);
            void Part(string name, Sprite sp, Vector2 at, Vector2 size, bool flip, Color c)
            {
                var rt = HBox(root, name, at.x * w, at.y * w, size.x * w, size.y * w, c); rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = at * w;
                var im = rt.GetComponent<Image>(); im.sprite = sp; im.raycastTarget = false;
                if (flip) rt.localScale = new Vector3(-1, 1, 1);
            }
            Part("Bark", lump, k.spikeLump, Vector2.one * k.spikeLumpSize, false, Color.white);
            Part("ThornL", left, k.spikeThornL, k.spikeThornSize, false, k.spikeBark);
            Part("ThornR", right, k.spikeThornR, k.spikeThornSize * 0.9f, true, k.spikeBark);
            return true;
        }

        static Vector2 Rot(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad, cs = Mathf.Cos(r), sn = Mathf.Sin(r);
            return new Vector2(v.x * cs - v.y * sn, v.x * sn + v.y * cs);
        }

        // The frost in the four corners of an iced cell. Painted: the four quarters of rime-bloom (its crystals spread from
        // the centre, so each quarter spreads from one corner). Without the painting: one drawn corner of streaky rime, turned.
        static readonly Sprite[] iceFrostArt = new Sprite[4]; static bool iceFrostTried;
        static Sprite IceFrost(int corner, out bool painted)
        {
            if (!iceFrostTried)
            {
                iceFrostTried = true;
                var tex = Heroes.VFX.FxArt.Tex("rime-bloom");
                if (tex != null)
                {
                    float hw = tex.width * 0.5f, hh = tex.height * 0.5f;
                    // corner 0 bottom left, 1 bottom right, 2 top right, 3 top left: each takes the quarter that points into the cell
                    var rects = new[] { new Rect(hw, hh, hw, hh), new Rect(0, hh, hw, hh), new Rect(0, 0, hw, hh), new Rect(hw, 0, hw, hh) };
                    for (int i = 0; i < 4; i++)
                    {
                        iceFrostArt[i] = Sprite.Create(tex, rects[i], new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                        iceFrostArt[i].name = "rime-bloom-q" + i; iceFrostArt[i].hideFlags = HideFlags.DontSave;
                    }
                }
            }
            painted = iceFrostArt[corner & 3] != null;
            if (painted) return iceFrostArt[corner & 3];
            // drawn: rime thick in the bottom left corner, thinning along streaks that fan out from it
            return MakeSprite("IceFrost", 64, 64, (x, y) =>
            {
                float r = Mathf.Sqrt(x * x + y * y) / 62f, th = Mathf.Atan2(y, x);
                float streak = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(th * 9f + 0.6f)) * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(th * 23f)));
                float f = Mathf.Clamp01(1f - r / streak);
                return f * Mathf.Sqrt(f);
            }, Vector4.zero);
        }

        /// <summary>A soft streak of light, long along x, fading at both ends and across (the glints on the ice).</summary>
        static Sprite GlintSprite() => MakeSprite("IceGlint", 64, 16, (x, y) =>
        {
            float v = 1f - Mathf.Abs(y / 8f - 1f), u = Mathf.Sin(Mathf.PI * Mathf.Clamp01(x / 64f));
            return v * v * Mathf.Sqrt(u);
        }, Vector4.zero);

        /// <summary>
        /// The ice over a frozen gem, built once per cell and only shown while the cell is iced (HeroesGame.RefreshCell):
        /// a thin pale pane rounded like the cell, so the gem's colour reads through it, frost creeping in from the four
        /// corners only (the middle stays clear: the player breaks the ice by matching the gem's colour), two faint glints, a
        /// bright rim with a fainter line inside it for thickness, and the thaw count on a
        /// small dark badge in the bottom right corner. Every part is a still image: nothing here moves, so it costs
        /// nothing per frame and Reduced motion needs no special case.
        /// </summary>
        void BuildIce(CellView v, CellHud ch, HeroesGameHudTuning k)
        {
            float inset = k.iceInset, s = 192 - 2 * inset;
            int corner = Mathf.Max(2, Mathf.RoundToInt(Tuning<HeroStageTuning>.I.cellCorner));
            var pane = v.ice.rectTransform; pane.anchoredPosition = new Vector2(inset, inset); pane.sizeDelta = new Vector2(s, s);
            v.ice.sprite = RoundSprite(corner); v.ice.type = Image.Type.Sliced; v.ice.color = k.iceGlass;
            // frost: bottom left, bottom right, top right, top left, each its own size; a little inside the rounded corner
            for (int c = 0; c < 4; c++)
            {
                float fs = Mathf.Min(s, c == 0 ? k.iceFrostSizes.x : c == 1 ? k.iceFrostSizes.y : c == 2 ? k.iceFrostSizes.z : k.iceFrostSizes.w);
                if (fs <= 1) continue;
                var sp = IceFrost(c, out bool painted);
                float cx = (c == 0 || c == 3) ? k.iceFrostInset + fs * 0.5f : s - k.iceFrostInset - fs * 0.5f;
                float cy = (c == 0 || c == 1) ? k.iceFrostInset + fs * 0.5f : s - k.iceFrostInset - fs * 0.5f;
                var f = Img(pane, "Frost" + c, 0, 0, fs, fs, painted ? new Color(1, 1, 1, k.iceFrostAlpha) : new Color(k.iceRim.r, k.iceRim.g, k.iceRim.b, k.iceFrostAlpha * 0.85f), sp);
                f.rectTransform.pivot = new Vector2(0.5f, 0.5f); f.rectTransform.anchoredPosition = new Vector2(cx, cy);
                if (!painted) f.rectTransform.localRotation = Quaternion.Euler(0, 0, 90f * c);   // the drawn corner is the bottom left one
            }
            // glints: a long and a short streak of light across the upper left, as on a pane of glass
            var gs = GlintSprite();
            foreach (var gl in new[] { k.iceGlintA, k.iceGlintB })
            {
                if (gl.z <= 1) continue;
                var im = Img(pane, "Glint", 0, 0, gl.z, gl.w, k.iceGlint, gs);
                im.rectTransform.pivot = new Vector2(0.5f, 0.5f); im.rectTransform.anchoredPosition = new Vector2(gl.x, gl.y);
                im.rectTransform.localRotation = Quaternion.Euler(0, 0, k.iceGlintAngle);
            }
            // the inner line, then the bright rim on the pane's edge
            if (k.iceInnerLine.a > 0.001f && corner > 6)
                Img(pane, "Inner", 5, 5, s - 10, s - 10, k.iceInnerLine, FrameSprite(corner - 4, 2), true);
            Img(pane, "Rim", 0, 0, s, s, k.iceRim, FrameSprite(corner, Mathf.Max(1, Mathf.RoundToInt(k.iceRimWidth))), true);
            // thaw count: a small dark disc with a pale ring, bottom right
            float bs = k.iceBadgeSize, bx = s - k.iceBadgeInset.x - bs, by = k.iceBadgeInset.y;
            var badge = Img(pane, "Badge", bx, by, bs, bs, k.iceBadgeFill, CircleSprite());
            Img(badge.transform, "Ring", 0, 0, bs, bs, k.iceBadgeRim, CircleRingSprite());
            ch.iceN = MakeText(badge.transform, "T", 0, 0, bs, bs, k.iceBadgeFont, TextAlignmentOptions.Center, k.iceBadgeText); ch.iceN.fontStyle = FontStyles.Bold;
        }

        /// <summary>
        /// Puts the cast note on its own small canvas, sorted in front of the fight's effect layers up to Impact and under
        /// the damage numbers and screen flashes. The note says what an ability just did ("Burning 5 moves"), and the
        /// ability's own effect on the boss used to be drawn over it. Called once the heroes and the plate are built; the
        /// holder is always on (the note box under it is switched on and off), so its sorting holds.
        /// </summary>
        void NoteToFront()
        {
            if (hNoteBox == null) return;
            var holder = HNode(play, "CastNoteFront", 0, 0, W, H);
            var cv = holder.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = (int)Heroes.VFX.FxLayer.Impact + Tuning<HeroStageTuning>.I.noteSortOverImpact;
            hNoteBox.SetParent(holder, false);
        }

        void HudBuildCell(int j, RectTransform root, CellView v)
        {
            var k = Tuning<HeroesGameHudTuning>.I;
            var ch = new CellHud(); cellHud[j] = ch;
            BuildIce(v, ch, k);
            // piece overlays follow the gem's own tween
            ch.over = HNode(root, "Over", 8, 8, k.overSize, k.overSize); ch.over.pivot = new Vector2(0.5f, 0.5f); ch.over.anchoredPosition = k.overCentre;
            var o = ch.over; float w = k.overSize;
            // spike: painted bark thorns (the red saw frame only without the paintings) and a fuse badge on a dark rim
            ch.spike = HNode(o, "Spike", 0, 0, w, w).gameObject;
            if (!HThorns(ch.spike.transform, w, k)) HSawFrame(ch.spike.transform, w, k.spikeColour);
            HDot(ch.spike.transform, "BadgeRim", k.spikeBadgePos.x, k.spikeBadgePos.y, k.spikeBadgeSize + 12, k.spikeBadgeSize + 12, k.spikeBadgeRim);
            ch.spikeBadge = HDot(ch.spike.transform, "Badge", k.spikeBadgePos.x, k.spikeBadgePos.y, k.spikeBadgeSize, k.spikeBadgeSize, k.spikeBadgeColour);
            ch.spikeN = MakeText(ch.spikeBadge.transform, "N", 0, 0, k.spikeBadgeSize, k.spikeBadgeSize, k.spikeFont, TextAlignmentOptions.Center, Color.white); ch.spikeN.fontStyle = FontStyles.Bold;
            // shell: bark frame, rivets, hits left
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
            PieceBuildCell(j, root, ch.over);   // hero-piece medallion and aura (HeroesGame.Pieces.cs)
            BuildCage(ch, o, w, k);   // over the medallion: the hero looks out between the bars
            // keep the flash on top of the overlays
            v.flash.rectTransform.SetAsLastSibling();
        }

        // Lab 'friend': an iron frame with one upright bar for each hit it takes. A broken bar leaves its two ends.
        static readonly int[] BarOrder = { 2, 4, 0, 3, 1 };   // the middle one goes first, so the face comes clear
        static void BuildCage(CellHud ch, RectTransform o, float w, HeroesGameHudTuning k)
        {
            ch.cage = HNode(o, "Cage", 0, 0, w, w).gameObject; var t = ch.cage.transform; ch.bars = new GameObject[0];
            var art = UiArt.Get("piece-cage");
            if (art != null)
            {
                float s = w * k.cageArt; ch.cageArt = Img(t, "Art", (w - s) / 2, (w - s) / 2, s, s, Color.white, art); float d = k.cageCount.z;
                HDot(t, "CountRim", k.cageCount.x, k.cageCount.y, d + 6, d + 6, k.cageLight); HDot(t, "Count", k.cageCount.x, k.cageCount.y, d, d, k.cageDark);
                ch.cageN = MakeText(t, "N", k.cageCount.x - d / 2, k.cageCount.y - d / 2, d, d, k.cageCount.w, TextAlignmentOptions.Center, Color.white); ch.cageN.fontStyle = FontStyles.Bold; ch.cage.SetActive(false); return;
            }
            float f = k.cageBars.x, b = k.cageBars.y; ch.bars = new GameObject[Data.CageHits];   // without the painting
           
            void Bar(Transform p, float x, float y, float h) { HBox(p, "Dark", x - 2, y, b + 4, h, k.cageDark); HBox(p, "Iron", x, y, b, h, k.cageIron); HBox(p, "Light", x + 2, y, k.cageBars.z, h, k.cageLight); }
            for (int i = 0; i < ch.bars.Length; i++)
            {
                float x = f + (w - 2 * f) * (i + 0.5f) / ch.bars.Length - b / 2, end = w * k.cageBars.w; Bar(t, x, f, end); Bar(t, x, w - f - end, end);
                var whole = HNode(t, "Bar" + i, 0, 0, w, w); Bar(whole, x, f, w - 2 * f); ch.bars[i] = whole.gameObject;
            }
            new HFrame(t, "Edge", -2, -2, w + 4, w + 4, f + 4, k.cageDark); new HFrame(t, "Frame", 0, 0, w, w, f, k.cageIron); new HFrame(t, "Shine", 3, 3, w - 6, w - 6, k.cageBars.z, k.cageLight);
            ch.cage.SetActive(false);
        }

        // ------------------------------------------------------------------ per frame

        /// <summary>Start of Refresh: the per-frame facts the cells share.</summary>
        void HudBegin()
        {
            for (int c = 0; c < 5; c++) colLive[c] = Rules.ColourLive(g, c);
            lockDim = !Rules.CanSwap(g) || InputHeld;
        }

        /// <summary>The boss panel: the plate (BossPlate.cs), the boost tick, and the next-attack line in the intent box.</summary>
        void HudBoss(bool same, Shown sh)
        {
            var k = Tuning<HeroesGameHudTuning>.I; var pk = Tuning<BossPlateTuning>.I;
            var b = g.boss; var D = sh.bossDef ?? b.D; var lab = g.lab;
            PlateRefresh(same, sh, D);
            hBoost.gameObject.SetActive(lab.boosts);

            // next-attack line, inside the intent box; while dazed it says so, and a Rush shows the Rush box instead
            var cine = Director != null ? Director.Cine : null;
            bool lineOn = same && !g.over && !(cine != null && cine.Active);
            bool soon = false;
            if (!lineOn || g.rush > 0) bossLine.text = "";
            else if (g.vuln > 0)
            {
                int n = DazedMoves();
                bossLine.text = "Dazed " + n + (n == 1 ? " move" : " moves") + ": hits x" + Num(Data.BrkVuln) + ", skips its next attack";
                bossLine.color = pk.dazedTagText;
            }
            else
            {
                bossLine.text = BossLineText(b, D, out soon);
                string flying = BossStage.InFlight;   // the attack whose beat is showing replaces the next plan (heroes.html fxBossLine)
                if (flying != null) { bossLine.text = flying; soon = true; }
                bossLine.color = soon ? k.lineSoonColour : b.Kind == "mega" ? k.lineMegaColour : pk.boxBody;
            }
            PlateIntent(lineOn && !string.IsNullOrEmpty(bossLine.text), soon, b, D);
        }

        /// <summary>The next-attack sentence. ignoreRush words it as if no Rush ran (the Rush box's "Then:" line).</summary>
        string BossLineText(BossState b, BossDef D, out bool soon, bool ignoreRush = false)
        {
            // an attack that is not a mega says only its kind (which piece, for a piece), its hero and its wait
            if (b.Kind == "mega" || g.mode == "timed") return BossLineWords(b, D, out soon, ignoreRush);
            soon = System.Math.Max(0, b.Timer) <= 1;
            int at = Rules.BossTarget(g);
            if (saidLine.New((b.Kind, b.Pk, at, at >= 0 && at < g.team.Length ? g.team[at] : null, b.Timer + 100 * Rules.HeroesBehind(g) + (Rules.PagesOut(g) ? 1000 * b.Pages.Count : 0), g.rush > 0 && !ignoreRush, g.frozen))) saidLine.text = BossLineWords(b, D, out soon, ignoreRush);
            return saidLine.text;
        }
        Said<(string, string, int, Hero, int, bool, bool)> saidLine;

        string BossLineWords(BossState b, BossDef D, out bool soon, bool ignoreRush)
        {
            var M = D.Mega; int tg = Rules.BossTarget(g);
            string nm = tg >= 0 && tg < N ? FirstOf(tg) : "a hero";
            double md = JsMath.Round(D.Strike * M.Mul * Rules.BossPower(g) * g.dmgMul * (M.Kind == "sweep" ? D.Sweep / D.Strike : 1));
            string who;
            switch (b.Kind)
            {
                case "door": who = "The door shuts"; break;
                case "sweep": who = "Sweep on the whole team"; break;
                case "frost": who = "Frost on the board"; break;
                case "strike": who = "Strike on " + nm; break;
                case "silence": who = "Silence on " + nm; break;
                case "slash": who = "Slash on " + nm + " and its column"; break;
                case "drain": who = "Drain on every bar"; break;
                case "piece": who = "Places " + (b.Pk == "spike" ? "a spike (" + Data.PieceFuse + " moves)" : b.Pk == "shell" ? "a shell" : b.Pk == "eye" ? "an eye (faster mega)" : "a lock"); break;
                case "mega":
                    {
                        int need = (int)System.Math.Ceiling(System.Math.Max(0, b.MegaNeed - b.Mdmg));
                        int marks = Rules.MarksLeft(g);
                        if (Rules.SpreadOn(g.lab, b.D))
                        {
                            // Lab 'spread': the live share the embers left add up to
                            int pct = (int)JsMath.Round(Rules.EmberShare(g) * 100);
                            who = pct <= 0 ? "Mega: no embers left, it fizzles" : "Mega: takes " + pct + "% of everyone's health. Put out the embers!";
                            break;
                        }
                        if (Rules.SwarmOut(g))
                        {
                            // Lab 'lure': whom the fire on the board would hit now, and the one way to stop it
                            var burnt = new List<string>(); for (int c = 0; c < N; c++) if (g.team[c].Hp > 0 && Rules.Burning(g, c)) burnt.Add(FirstOf(c));
                            string all = burnt.Count == 0 ? "no one yet" : burnt.Count >= 4 ? burnt.Count + " heroes" : string.Join(", ", burnt);
                            who = "Mega: burns " + all + ". Lead the swarm into the water!";
                            break;
                        }
                        if (Rules.CurtainsUp(g))
                        {
                            // Lab 'curtain': how many it hits, and the way out
                            int inside = Rules.HeroesBehind(g); who = "Mega: hits the " + (inside == 1 ? "hero" : inside + " heroes") + " in the dark. Pull them out!"; break;
                        }
                        if (Rules.PagesOut(g))
                        {
                            // Lab 'names': whom it hits, and the way out
                            var taken = new List<string>(); foreach (int s in b.PageOf) if (g.team[s].Hp > 0) taken.Add(FirstOf(s));
                            who = "Mega: hits " + (taken.Count == 0 ? "no one" : string.Join(", ", taken)) + ". Swap their gems onto the pages!"; break;
                        }
                        if (Rules.WallUp(g))
                        {
                            // Lab 'icewall': what the layers left would cost, and the one way to break them
                            double part = Data.CounterHit * need / b.MegaNeed;
                            who = "Mega: " + (part >= 1 ? "fells " + nm : "takes " + (int)JsMath.Round(part * 100) + "% of " + nm + "'s health") + ". Swap across the ice!";
                            break;
                        }
                        if (marks > 0)
                        {
                            double share = M.Kind == "sweep" ? Data.CounterSweep * marks / b.MegaNeed : Data.CounterHit * marks / b.MegaNeed;
                            string cost = share >= 1 ? (M.Kind == "sweep" ? "fells everyone" : "fells " + nm) : "takes " + (int)JsMath.Round(share * 100) + "% of " + (M.Kind == "sweep" ? "everyone's" : nm + "'s") + " health";
                            who = "Mega: " + cost + ". Clear the " + (Rules.RootsOn(g.lab, b.D) ? "roots!" : "marks!");
                            break;
                        }
                        who = b.Broken ? "Mega broken, it fizzles" : "Mega: " + (long)md + (M.Kind == "sweep" ? " each" : " on " + nm) + ", " + need + " damage breaks it";
                        break;
                    }
                default: who = KindName(b.Kind); break;
            }
            int n = System.Math.Max(0, b.Timer); soon = n <= 1;
            bool rush = g.rush > 0 && !ignoreRush, megaMoves = b.Kind == "mega" && !rush && g.mode != "timed";
            string when;
            if (megaMoves) when = n <= 0 ? " now" : n == 1 ? " after this move" : " in " + n + " moves";
            else if (rush) when = g.frozen ? ": frozen" : ": waits for the rush";
            else if (n <= 0) when = " now";
            else if (g.mode == "timed") when = " in " + System.Math.Max(0, (n - 1) * Data.TickS + Data.TickS - g.tickT).ToString("0.0", CultureInfo.InvariantCulture) + " s";
            else when = n == 1 ? " after this move" : " in " + n + " moves";
            if (megaMoves) return b.Broken ? "Mega broken, it fizzles" + when : "Mega" + when + ": " + who.Substring(6);
            return who + when;
        }

        RectTransform hHeld; Image hHeldLine;

        /// <summary>
        /// While the boss's attack plays the game takes a swap and holds it until the gate opens. Both of its gems wear one
        /// shared frame for that time, so the player sees the swap was taken. It carries information, so Reduced motion
        /// keeps it, without the pulse.
        /// </summary>
        void HeldRefresh(HeroesGameHudTuning k)
        {
            bool on = heldOn && heldA >= 0 && heldA < FightLayout.Cells && heldB >= 0 && heldB < FightLayout.Cells;
            if (hHeld.gameObject.activeSelf != on) hHeld.gameObject.SetActive(on);
            if (!on) return;
            Vector2 a = HeroesFx.Cell(heldA), b = HeroesFx.Cell(heldB), half = Vector2.one * k.heldHalf;
            hHeld.anchoredPosition = Vector2.Min(a, b) - half; hHeld.sizeDelta = Vector2.Max(a, b) + half - hHeld.anchoredPosition;
            var c = k.heldColour; if (!ReducedMotion) c.a *= 0.8f + 0.2f * Mathf.Sin(hudClock * Mathf.PI * 2 * k.heldPulse);
            hHeldLine.color = c;
        }

        /// <summary>The rush and ability bars, rush border, preview row, cast note and the message line.</summary>
        void HudRefresh()
        {
            var ht = Tuning<HeroesGameHudTuning>.I;
            bool rush = g.rush > 0, timed = g.mode == "timed", over = g.over;
            // layout B: the Rush countdown, boss clock and short notes live in the bar over the ability bar (HeroStage.cs);
            // the old strip row between boss and board stays hidden
            hStripBarRoot.SetActive(false); hStripText.text = ""; hSwapText.text = ""; hStashText.text = ""; hBanText.text = "";
            RefreshRushBar();
            RefreshAbilityBar();
            HeldRefresh(ht);

            // rush border
            hRushF.Show(rush); hRushGlow.gameObject.SetActive(rush);
            if (rush)
            {
                // gold in every Rush (frozen or not): the pale blue read as a shield, not a Rush
                var sk = Tuning<HeroStageTuning>.I; var c = sk.rushBoardRim;
                float pulse = ht.rushPulseBase + ht.rushPulseAmp * Mathf.Sin((float)g.t * ht.rushPulseSpeed);
                c.a = pulse; hRushF.Set(c);
                c.a = sk.rushBoardGlowAlpha * pulse; hRushGlow.color = c;
            }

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

            // cast note: waits while a cutscene plays (its caption sits in the same band), then shows for noteSeconds
            // (the shot lingers 0.15 s after Active turns off while its name card slides out, so the note waits 0.2 s more)
            var noteCine = Director != null ? Director.Cine : null;
            if (noteCine != null && noteCine.Active) hNoteCineGap = 0.2f; else if (hNoteCineGap > 0) hNoteCineGap -= Time.deltaTime;
            bool cineOn = hNoteCineGap > 0;
            if (hNoteT > 0 && !cineOn) hNoteT -= Time.deltaTime;
            bool noteOn = hNoteT > 0 && !g.over && !cineOn;
            hNoteBox.gameObject.SetActive(noteOn);
            // its own row over the bubbles; while the tapped hero panel is open (it covers that row) the note sits just under the panel
            if (noteOn)
            {
                var nk = Tuning<HeroStageTuning>.I; bool panel = abBar != null && abBar.gameObject.activeSelf;
                hNoteBox.anchoredPosition = new Vector2(nk.noteRect.x, panel ? nk.abilityRect.y - nk.noteRect.w - nk.notePanelGap : nk.noteRect.y);
            }
            if (noteOn) { float na = Mathf.Clamp01(hNoteT / ht.noteFade); hNoteBox.GetComponent<Image>().color = new Color(ht.noteColour.r, ht.noteColour.g, ht.noteColour.b, ht.noteColour.a * na); var nc = hNoteText.color; nc.a = na; hNoteText.color = nc; }

            // message line: a queued toast wins, then fade over the last 0.3 s
            if (hudSay != null) { Say(hudSay, hudSayT); hudSay = null; }
            float f = Mathf.Clamp01(bannerT / ht.bannerFade);
            bannerBg.gameObject.SetActive(bannerT > 0 && !MessagesWait);
            // the ice wall crosses the rows the message sits on: the words go over it
            bool iced = Director != null && (Director.Wall != null && Director.Wall.Shown > 0 || Director.Lure != null && Director.Lure.Shown);
            if (bannerBg.gameObject.activeInHierarchy && bannerOver.overrideSorting != iced) { bannerOver.overrideSorting = iced; if (iced) bannerOver.sortingOrder = (int)FxLayer.BoardFx + 5; }
            var bc = bannerCol; bc.a = ht.bannerAlpha * f; bannerBg.color = bc;
            bannerText.color = new Color(1, 1, 1, f);
        }

        /// <summary>
        /// The Sunspot's light on its cell: a soft warm glow and the painted rays, both UNDER the gem, so the gem in front
        /// keeps its own colour (they used to be added over it and bloomed it to a white disc). Made the first time a cell
        /// is lit; <paramref name="light"/> 0 hides it. The rim ring, the small sun and its count are BoardFx.SunMark.
        /// </summary>
        void SunCell(int j, CellView v, float light)
        {
            if (light <= 0.001f) { if (v.sun != null && v.sun.gameObject.activeSelf) v.sun.gameObject.SetActive(false); return; }
            var k = Tuning<HeroesGameHudTuning>.I;
            if (v.sun == null)
            {
                var root = v.gem.rectTransform.parent; float s = k.sunGlowSize;
                v.sun = Img(root, "SunGlow", 96 - s / 2, 96 - s / 2, s, s, k.sunGlow, FxTex.Get(FxShape.Glow)); v.sun.raycastTarget = false;
                v.sun.rectTransform.SetSiblingIndex(v.gem.rectTransform.GetSiblingIndex());
                var sp = FxArt.Or("sun-flare", 0, FxShape.Star, out bool painted);
                v.sunRays = Img(v.sun.transform, "Rays", 0, 0, s, s, painted ? Color.white : k.sunGlow, sp); v.sunRays.raycastTarget = false;
                v.sunRays.material = FxMat.Add(1f); v.sunRays.rectTransform.pivot = new Vector2(0.5f, 0.5f); v.sunRays.rectTransform.anchoredPosition = new Vector2(s / 2, s / 2);
            }
            v.sun.gameObject.SetActive(true);
            var c = k.sunGlow; c.a *= Mathf.Clamp01(light); v.sun.color = c;
            var rc = v.sunRays.color; rc.a = k.sunRaysAlpha * Mathf.Clamp01(light); v.sunRays.color = rc;
            v.sunRays.rectTransform.localRotation = Quaternion.Euler(0, 0, ReducedMotion ? 0 : HeroesFx.Now * 14f);
        }

        void HudCell(int j, CellView v, bool has, int k)
        {
            var ch = cellHud[j]; if (ch == null) return;
            var ht = Tuning<HeroesGameHudTuning>.I;
            ch.over.gameObject.SetActive(has);
            if (!has) return;
            var bfx = Director.Board;
            ch.over.anchoredPosition = ht.overCentre + bfx.Offset(j) / FightLayout.CellScale;
            var gs = bfx.Scale(j); ch.over.localScale = new Vector3(gs.x, gs.y, 1);
            // dead colour 35%, board locked 80%
            bool dead = !colLive[k] && !Rules.CanRise(g);
            var gc = v.gem.color; gc.a = dead ? ht.gemDeadAlpha : lockDim ? ht.gemLockedAlpha : 1f; v.gem.color = gc;
            if (ch.iceN != null) ch.iceN.text = g.ice[j] > 0 ? g.ice[j].ToString() : "";
            // pieces: hidden until the director's placement beat lands (PieceShown)
            var p = g.piece != null && Director.PieceShown(j) ? g.piece[j] : null;
            string pk = p != null ? p.K : null;
            ch.spike.SetActive(pk == "spike"); ch.shell.SetActive(pk == "shell"); ch.eye.SetActive(pk == "eye"); ch.lockG.SetActive(pk == "lock");
            if (pk == "spike") { ch.spikeN.text = p.N.ToString(); ch.spikeBadge.color = p.N <= 1 ? ht.spikeBadgeUrgent : ht.spikeBadgeColour; }
            else if (pk == "shell") ch.shellN.text = p.N == 1 ? "x1" : "x2";
            bool caged = pk == "cage"; if (ch.cage.activeSelf != caged) ch.cage.SetActive(caged);
            if (caged) { var under = v.gem.color; under.a = 0; v.gem.color = under; }   // the gem it stands on is only there for the rules
            if (caged && ch.cageN != null) { ch.cageN.text = p.N.ToString(); var art = p.N <= 2 ? UiArt.Get("piece-cage-cracked") : null; if (art == null) art = UiArt.Get("piece-cage"); if (ch.cageArt.sprite != art) ch.cageArt.sprite = art; }
            if (caged) for (int i = 0; i < ch.bars.Length; i++) { bool stands = System.Array.IndexOf(BarOrder, i) >= ch.bars.Length - p.N; if (ch.bars[i].activeSelf != stands) ch.bars[i].SetActive(stands); }
            PieceCell(j, v);   // hero-piece medallion (HeroesGame.Pieces.cs)
        }

    }
}
