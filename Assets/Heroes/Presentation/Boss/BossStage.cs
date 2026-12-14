using System;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// Owns the boss view and everything around it that is the same for every boss: the target marker (watch and lock
    /// brackets, whole-row bracket for sweeps), the mega charge ring with its break meter, silence and drain fallbacks,
    /// and the death-then-entrance transition when g.boss changes.
    /// </summary>
    public sealed class BossStage
    {
        readonly HeroesFx fx;
        public BossView View { get; private set; }
        public bool InTransition { get; private set; }
        public bool Dead { get; private set; }
        RectTransform parent;
        static Dictionary<string, Type> views;

        // marker
        RectTransform marker; Image[] corners, cores; TextMeshProUGUI chip; Image chipBack, chipIcon;
        // aim line from the boss to the marked card: a solid bar at Fire, crawling dashes at Lock
        RectTransform aimRoot; Image aimSolid; Image[] aimDashes;
        string markState = ""; float markStateAt;
        // the beat that is showing (HTML fxPinBeat): set by Attack and Fizz, read by the marker and InFlight
        struct Beat { public string kind; public int target; public bool sweep, mega; public float t0, hit, end; }
        Beat beat; bool beatOn;
        static BossStage current;
        // mega ring
        RectTransform megaRoot, ringRoot, crackRoot; Image[] dots; TextMeshProUGUI megaName; bool megaWas;
        LinePool ringTrack, ringFill, ringCore, crackDark, crackWhite;
        float ringShown, megaOnAt, tickDt;
        // the second bracket pass a mega draws 12 px outside the first, and the moves-left number on the chip star
        Image[] corners2; TextMeshProUGUI chipNum;
        Vector2 markerLast, markerHalf; float markerLastAt = -9;
        // the boss's dark edge colour for the mega name stamp (heroes.html FXA_DK)
        static readonly Dictionary<string, Color> StampEdge = new Dictionary<string, Color>
        {
            { "The Hollow Colossus", new Color32(0x17, 0x3a, 0x20, 255) }, { "The Rime Warden", new Color32(0x10, 0x26, 0x4a, 255) },
            { "The Veil Tyrant", new Color32(0x4a, 0x34, 0x10, 255) }, { "The Cinder Swarm", new Color32(0x5a, 0x1a, 0x14, 255) },
        };

        public BossStage(HeroesFx fx) { this.fx = fx; current = this; }

        /// <summary>
        /// The label of the attack whose beat is showing ("Strike on Mira!", "Hollow Crush!", "The mega fizzles"), worded like
        /// heroes.html fxBossLine, or null when no beat is showing. Read only: the HUD decides whether to show it.
        /// </summary>
        public static string InFlight => current != null ? current.FlightLabel() : null;

        static readonly Dictionary<string, string> KindName = new Dictionary<string, string>
        { { "strike", "Strike" }, { "sweep", "Sweep" }, { "frost", "Frost" }, { "slash", "Slash" }, { "silence", "Silence" }, { "drain", "Drain" }, { "spike", "Spike" } };
        // seconds from the hit to the end of the beat (FX_T end minus hit)
        static float Tail(string kind)
        {
            var t = Tuning<BossStageTuning>.I;
            switch (kind) { case "strike": return t.tailStrike; case "sweep": return t.tailSweep; case "frost": return t.tailFrost; case "slash": return t.tailSlash; case "silence": return t.tailSilence; case "drain": return t.tailDrain; case "mega": return t.tailMega; case "fizzle": return t.tailFizzle; default: return t.tailOther; }
        }

        string FlightLabel()
        {
            if (!beatOn || HeroesFx.Now >= beat.end) return null;
            if (beat.kind == "fizzle") return "The mega fizzles";
            if (beat.kind == "piece") return "The boss places a piece";
            if (beat.kind == "mega") return (G.boss.D.Mega.Name ?? "Mega") + "!";
            string nm = "";
            if (!beat.sweep && beat.target >= 0 && beat.target < G.team.Length) { nm = G.team[beat.target].Name ?? ""; int i = nm.IndexOf(' '); if (i > 0) nm = nm.Substring(0, i); }
            string k = KindName.TryGetValue(beat.kind, out var n) ? n : "Attack";
            return k + (beat.sweep || nm.Length == 0 ? "!" : " on " + nm + "!");
        }

        /// <summary>
        /// Lab preview: plays the beats of a boss attack on the current view without touching the rules. kind is strike,
        /// sweep, open (the mega opening) or piece. False when there is no fight or no view.
        /// </summary>
        public static bool PreviewAttack(string kind)
        {
            var st = current;
            if (st == null || st.View == null || st.fx == null || st.fx.G == null || st.InTransition) return false;
            switch (kind)
            {
                case "strike": st.Attack("strike", 2, false, false); return true;
                case "sweep": st.Attack("sweep", -1, true, false); return true;
                case "open": st.Attack("mega", 2, st.G.boss.D.Mega.Kind == "sweep", true); return true;
                case "piece": st.Attack("piece", -1, false, false); return true;
            }
            return false;
        }
        FxStage S => fx.S;
        Game G => fx.G;

        public static BossView Make(string bossName)
        {
            if (views == null)
            {
                views = new Dictionary<string, Type>();
                foreach (var t in typeof(BossView).Assembly.GetTypes())
                    if (!t.IsAbstract && typeof(BossView).IsAssignableFrom(t) && t != typeof(PlaceholderBoss))
                        try { views[((BossView)Activator.CreateInstance(t)).BossName] = t; } catch (Exception e) { Debug.LogException(e); }
            }
            return views.TryGetValue(bossName, out var ty) ? (BossView)Activator.CreateInstance(ty) : new PlaceholderBoss();
        }
        public static bool Has(string bossName) { Make(bossName); return views.ContainsKey(bossName); }

        public void Reset()
        {
            if (parent == null) parent = fx.game.BossLayer;
            Swap(G.boss.D);
            InTransition = false; Dead = false;
            if (marker == null) BuildMarker();
            if (megaRoot == null) BuildMega();
        }

        void Swap(BossDef d)
        {
            View?.Destroy();
            View = Make(d.Name);
            View.Init(fx, parent, d, HeroesFx.BossHome, 560);
        }

        public void BeginTransition()
        {
            InTransition = true;
            fx.shown.SetBoss(0, fx.shown.bossMax);
            float len = View != null ? View.Die() : 0.5f;
            S.After(len, () =>
            {
                Swap(G.boss.D);
                fx.shown.bossDef = G.boss.D; fx.shown.stage = G.stage; fx.shown.bossHp = fx.shown.bossGhost = G.boss.Hp; fx.shown.bossMax = G.boss.Max;
                View.Enter();
                fx.Numbers.Stamp(G.boss.D.Name.ToUpperInvariant(), new Vector2(540, 1500), Color.Lerp(View.pal.accent, Color.white, 0.4f), 70, 1.3f, View.pal.outline);
                InTransition = false;
            }, true);
        }

        public void Die() { if (Dead) return; Dead = true; View?.Die(); }

        public float Attack(string kind, int target, bool sweep, bool mega)
        {
            if (View == null) return 0.3f;
            View.AtkKind = kind; View.AtkTarget = target; View.AtkMega = mega;
            float land;
            if (kind == "piece") { View.Key(new BossPose { dy = 12 }, 0.1f, 0.05f, 0.2f); land = 0.2f; }
            else land = View.Attack(kind, target, sweep, mega);
            bool row = sweep || kind == "sweep" || kind == "frost" || kind == "drain";
            float t0 = HeroesFx.Now;
            beat = new Beat { kind = mega ? "mega" : kind, target = target, sweep = row, mega = mega, t0 = t0, hit = t0 + land, end = t0 + land + Tail(mega ? "mega" : kind) };
            beatOn = true;
            return land;
        }

        public void OnHit(double d) { }

        public void Hush(int slot, float delay)
        {
            var col = View != null ? View.pal.second : new Color(0.8f, 0.4f, 0.7f);
            S.After(delay + 0.05f, () =>
            {
                Fx.Ring(FxLayer.Impact, HeroesFx.Card(slot), col, 160, 60, 0.35f, 3f);
                fx.Numbers.Pop("SILENCED", HeroesFx.Card(slot) + new Vector2(0, 40), col, 36, 1.1f, 30, 1.5f);
            }, true);
        }

        public void DrainAll(float delay)
        {
            var col = View != null ? View.pal.accent : Color.yellow;
            S.After(delay, () => { for (int s = 0; s < 5; s++) Fx.Bolt(FxLayer.Travel, HeroesFx.Card(s) + new Vector2(0, -150), fx.BossCentre, col, 0.3f, 40, 80, null, FxShape.Glow, 2.5f, 8, s * 0.04f, false, true); }, true);
        }

        public void MegaBreak()
        {
            View?.OnMegaBreak();
            Fx.ImpactFrame(View != null ? View.pal.outline : Color.black, fx.BossCentre, Color.white, View?.Targets, 2);
            S.HitStop(3); S.Shake(4);
            var b = Fx.Shards(Color.white, View != null ? View.pal.accent : Color.white).Count(16); b.radius = 300;
            Fx.Emit(FxLayer.Impact, fx.BossCentre, b);
            fx.Numbers.Stamp("BROKEN", fx.BossCentre, Color.white, 110, 1.0f);
            DropBrackets();
        }

        // the marker's four corner pairs fall off the card after a break: dy = 630 t^2 + 50 t, dx = +-100 t (HTML values x 2.1)
        void DropBrackets()
        {
            if (View == null || HeroesFx.Now - markerLastAt > 1f) return;
            Vector2 at = markerLast, half = markerHalf;
            var col = View.pal.accent;
            for (int k = 0; k < 4; k++)
            {
                float sx = (k & 1) == 0 ? -1 : 1, sy = (k & 2) == 0 ? -1 : 1;
                var corner = at + new Vector2(sx * half.x, sy * half.y);
                for (int j = 0; j < 2; j++)
                {
                    bool horiz = j == 0; float arm = 46, th = 8;
                    var off = horiz ? new Vector2(-sx * arm / 2, 0) : new Vector2(0, -sy * arm / 2);
                    var start = corner + off; float dir = sx;
                    S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Square), start, horiz ? new Vector2(arm, th) : new Vector2(th, arm), col, FxMat.Add(2f), 0.8f, (i, p) =>
                    {
                        float t = p * 0.8f;
                        i.rt.anchoredPosition = start + new Vector2(dir * 100f * t, -(630f * t * t + 50f * t));
                        i.img.color = Fx.Hdr(col, 1 - p);
                    }, 0, true);
                }
            }
        }

        public void Fizz()
        {
            float now = HeroesFx.Now;
            beat = new Beat { kind = "fizzle", target = -1, t0 = now, hit = now, end = now + Tail("fizzle") }; beatOn = true;
            View?.OnFizz();
            var b = Fx.Motes(new Color(0.5f, 0.5f, 0.5f), new Color(0.7f, 0.7f, 0.7f)).Count(12); b.inward = 0; b.speedMin = 40; b.speedMax = 120; b.intensity = 1f;
            Fx.Emit(FxLayer.Impact, fx.BossCentre, b);
            fx.Numbers.Pop("fizzle", fx.BossCentre + new Vector2(0, 120), new Color(0.7f, 0.7f, 0.75f), 40);
        }

        public void Break(bool mega) { View?.OnBreak(); fx.Numbers.Stamp("STAGGER", fx.BossCentre + new Vector2(0, 160), Color.white, 72, 0.9f); }

        // ------------------------------------------------------------------ per frame

        public void Tick(float dt)
        {
            if (View == null) return;
            View.Tick(dt); tickDt = dt;
            var b = G.boss;
            bool live = !G.over && !InTransition && b.D == fx.shown.bossDef;
            if (beatOn && HeroesFx.Now >= beat.end) beatOn = false;
            int tg = Rules.BossTarget(G);
            bool sweepy = b.Kind == "sweep" || b.Kind == "frost" || b.Kind == "drain" || (b.Kind == "mega" && b.D.Mega.Kind == "sweep");
            bool locked = b.Timer <= 1;
            View.Telegraph(b.Kind, tg, locked && live);
            UpdateMarker(live && !(b.Kind == "mega" && b.Broken), tg, sweepy, locked, b);
            UpdateAim();
            // the warning waits for the previous attack's beat to finish; a charge that is already running stays on
            bool mega = live && b.Kind == "mega" && !b.Broken && (megaWas || !beatOn);
            float charge = mega ? Mathf.Clamp01(1f - (b.Timer - 1f) / Mathf.Max(1, b.D.Mega.T)) : 0;
            float cracks = mega && b.MegaNeed > 0 ? Mathf.Clamp01((float)(b.Mdmg / b.MegaNeed)) : 0;
            if (mega) View.MegaCharge(charge, cracks);
            UpdateMega(mega, charge, cracks, b);
        }

        void BuildMarker()
        {
            var go = new GameObject("Marker", typeof(RectTransform));
            marker = (RectTransform)go.transform; marker.SetParent(S.Layer(FxLayer.BoardFx), false);
            marker.anchorMin = marker.anchorMax = Vector2.zero; marker.pivot = new Vector2(0.5f, 0.5f);
            corners = new Image[8]; cores = new Image[8];
            for (int i = 0; i < 8; i++)
            {
                var c = new GameObject("c", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)c.transform; rt.SetParent(marker, false);
                corners[i] = c.GetComponent<Image>(); corners[i].material = FxMat.Add(2f); corners[i].raycastTarget = false;
            }
            // the white core line that shows at Lock and Fire, drawn over the coloured stroke
            for (int i = 0; i < 8; i++)
            {
                var c = new GameObject("core", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)c.transform; rt.SetParent(marker, false);
                cores[i] = c.GetComponent<Image>(); cores[i].material = FxMat.Add(2.5f); cores[i].raycastTarget = false;
            }
            corners2 = new Image[8];
            for (int i = 0; i < 8; i++)
            {
                var c = new GameObject("c2", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)c.transform; rt.SetParent(marker, false);
                corners2[i] = c.GetComponent<Image>(); corners2[i].material = FxMat.Add(2f); corners2[i].raycastTarget = false;
            }
            var bk = new GameObject("chipBack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            ((RectTransform)bk.transform).SetParent(marker, false);
            chipBack = bk.GetComponent<Image>(); chipBack.sprite = FxTex.Get(FxShape.Square); chipBack.material = FxMat.Alpha(); chipBack.raycastTarget = false;
            var ic = new GameObject("chipIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            ((RectTransform)ic.transform).SetParent(marker, false); ((RectTransform)ic.transform).sizeDelta = Vector2.one * 34;
            chipIcon = ic.GetComponent<Image>(); chipIcon.material = FxMat.Alpha(); chipIcon.raycastTarget = false;
            var t = new GameObject("chip", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.rectTransform.SetParent(marker, false); t.rectTransform.sizeDelta = new Vector2(400, 50);
            t.fontSize = 30; t.alignment = TextAlignmentOptions.Center; t.fontStyle = FontStyles.Bold; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
            DamageNumbers.Outline(t, 0.2f, Color.black);
            chip = t;
            var nm = new GameObject("chipNum", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            nm.rectTransform.SetParent(marker, false); nm.rectTransform.sizeDelta = new Vector2(60, 40);
            nm.fontSize = 26; nm.alignment = TextAlignmentOptions.Center; nm.fontStyle = FontStyles.Bold; nm.raycastTarget = false; nm.textWrappingMode = TextWrappingModes.NoWrap;
            nm.color = new Color(0.08f, 0.05f, 0.1f, 1f);
            chipNum = nm;

            var ar = new GameObject("Aim", typeof(RectTransform));
            aimRoot = (RectTransform)ar.transform; aimRoot.SetParent(S.Layer(FxLayer.BoardFx), false);
            aimRoot.anchorMin = aimRoot.anchorMax = Vector2.zero; aimRoot.pivot = new Vector2(0, 0.5f);
            var sol = new GameObject("solid", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var srt = (RectTransform)sol.transform; srt.SetParent(aimRoot, false); srt.anchorMin = srt.anchorMax = new Vector2(0, 0.5f); srt.pivot = new Vector2(0, 0.5f);
            aimSolid = sol.GetComponent<Image>(); aimSolid.sprite = FxTex.Get(FxShape.Square); aimSolid.material = FxMat.Add(3f); aimSolid.raycastTarget = false;
            aimDashes = new Image[120];
            for (int i = 0; i < aimDashes.Length; i++)
            {
                var d = new GameObject("dash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var drt = (RectTransform)d.transform; drt.SetParent(aimRoot, false); drt.anchorMin = drt.anchorMax = new Vector2(0, 0.5f); drt.pivot = new Vector2(0, 0.5f);
                aimDashes[i] = d.GetComponent<Image>(); aimDashes[i].sprite = FxTex.Get(FxShape.Square); aimDashes[i].material = FxMat.Add(2.5f); aimDashes[i].raycastTarget = false;
            }
            aimRoot.gameObject.SetActive(false);
        }

        // aim line request, filled by UpdateMarker and drawn by UpdateAim
        bool aimOn, aimFire; Vector2 aimTo; Color aimCol; float aimA;

        Sprite IconFor(string k, out float fill)
        {
            fill = 1;
            switch (k)
            {
                case "strike": return FxTex.Get(FxShape.Shard);
                case "sweep": fill = 0.3f; return FxTex.Get(FxShape.RingThin);
                case "frost": return FxTex.Get(FxShape.Flake);
                case "slash": return FxTex.Get(FxShape.Slash);
                case "silence": return FxTex.Get(FxShape.Ring);
                case "drain": return FxTex.Get(FxShape.Dot);
                case "mega": return FxTex.Get(FxShape.Star);
                default: return FxTex.Get(FxShape.Gem);   // piece and spike
            }
        }

        void UpdateMarker(bool planOn, int tg, bool sweepy, bool locked, BossState b)
        {
            aimOn = false;
            var tk = Tuning<BossStageTuning>.I;
            // while a beat shows, the marker stays on that attack in Fire; otherwise it shows the next plan
            bool fire = beatOn && HeroesFx.Now < beat.end && beat.kind != "fizzle" && beat.kind != "piece" && !InTransition;
            // a piece turn has no card chosen: only the kind chip shows, above the boss
            bool pieceTurn = !fire && planOn && b.Kind == "piece";
            bool on = fire || planOn;
            int target = fire ? beat.target : tg;
            bool row = fire ? beat.sweep : sweepy;
            marker.gameObject.SetActive(on && (pieceTurn || row || (target >= 0 && target < 5)));
            if (!marker.gameObject.activeSelf) return;
            bool isMega = fire ? beat.mega : b.Kind == "mega";
            string state = fire ? "fire" : locked ? "lock" : "watch";
            if (state != markState) { markState = state; markStateAt = HeroesFx.Now; }
            float el = HeroesFx.Now - markStateAt;
            Vector2 c = pieceTurn ? fx.BossCentre + new Vector2(0, tk.pieceChipRise) : row ? tk.rowCentre : HeroesFx.Card(target);
            Vector2 half = row ? tk.rowHalf : tk.cardHalf;
            markerLast = c; markerHalf = half; markerLastAt = HeroesFx.Now;
            // Lock closes 6 px over 120 ms and pulses at 3 Hz; Fire snaps in over 80 ms (HTML fxDrawMarker)
            float inset = state == "watch" ? 0 : state == "lock" ? -tk.lockInset * Mathf.Min(1, el / tk.lockClose) : -tk.lockInset - tk.fireExtraInset * Mathf.Min(1, el / tk.fireSnap);
            float pulse = state == "lock" ? 1 + tk.lockPulse * Mathf.Sin(HeroesFx.Now * Mathf.PI * 6) : 1;
            marker.anchoredPosition = pieceTurn ? c : Vector2.Lerp(marker.anchoredPosition == Vector2.zero ? c : marker.anchoredPosition, c, tk.follow);
            marker.localScale = Vector3.one * pulse;
            // alpha: Watch is dim, Lock and Fire full, and a Fire fades out after the hit
            float a = state == "watch" && !pieceTurn ? tk.watchAlpha : 1f;
            if (fire && HeroesFx.Now > beat.hit) a *= Mathf.Clamp01(1 - (HeroesFx.Now - beat.hit) / Mathf.Max(tk.fireFadeMin, beat.end - beat.hit));
            var col = Fx.Hdr(View.pal.accent, pieceTurn ? 0 : a);
            float arm = tk.armLength, th = state == "watch" ? tk.armThickWatch : tk.armThick;
            for (int k = 0; k < 4; k++)
            {
                float sx = (k & 1) == 0 ? -1 : 1, sy = (k & 2) == 0 ? -1 : 1;
                var corner = new Vector2(sx * (half.x + inset), sy * (half.y + inset));
                var hr = new Vector2(-sx * arm / 2, 0); var vr = new Vector2(0, -sy * arm / 2);
                var h = corners[k * 2].rectTransform; var v = corners[k * 2 + 1].rectTransform;
                h.sizeDelta = new Vector2(arm, th); h.anchoredPosition = corner + hr;
                v.sizeDelta = new Vector2(th, arm); v.anchoredPosition = corner + vr;
                corners[k * 2].color = col; corners[k * 2 + 1].color = col;
                var ch = cores[k * 2].rectTransform; var cv = cores[k * 2 + 1].rectTransform;
                ch.sizeDelta = new Vector2(arm, tk.coreThick); ch.anchoredPosition = corner + hr;
                cv.sizeDelta = new Vector2(tk.coreThick, arm); cv.anchoredPosition = corner + vr;
                var wc = state == "watch" || pieceTurn ? new Color(1, 1, 1, 0) : Fx.Hdr(Color.white, a);
                cores[k * 2].color = wc; cores[k * 2 + 1].color = wc;
                // a mega doubles the brackets: a second pass 12 px out
                var corner2 = new Vector2(sx * (half.x + inset + tk.megaPassGap), sy * (half.y + inset + tk.megaPassGap));
                var h2 = corners2[k * 2].rectTransform; var v2 = corners2[k * 2 + 1].rectTransform;
                h2.sizeDelta = new Vector2(arm, th); h2.anchoredPosition = corner2 + hr;
                v2.sizeDelta = new Vector2(th, arm); v2.anchoredPosition = corner2 + vr;
                var c2 = isMega && !pieceTurn ? col : new Color(1, 1, 1, 0);
                corners2[k * 2].color = c2; corners2[k * 2 + 1].color = c2;
            }
            string kindKey = fire ? beat.kind : b.Kind == "mega" ? "mega" : b.Kind;
            string kind = pieceTurn ? PieceName(b.Pk) : fire ? (beat.mega ? b.D.Mega.Name : char.ToUpperInvariant(beat.kind[0]) + beat.kind.Substring(1))
                : b.Kind == "mega" ? b.D.Mega.Name : char.ToUpperInvariant(b.Kind[0]) + b.Kind.Substring(1);
            chip.text = (state == "lock" ? "NEXT  " : "") + kind.ToUpperInvariant();
            bool dim = state == "watch" && !pieceTurn;
            chip.color = dim ? new Color(1, 1, 1, tk.chipDimAlpha) : Color.Lerp(View.pal.accent, Color.white, 0.5f) * new Color(1, 1, 1, a);
            // under the card: above it sits the next-gem preview pill
            var chipAt = pieceTurn ? Vector2.zero : new Vector2(0, -(half.y + tk.chipBelow));
            chip.rectTransform.anchoredPosition = chipAt + new Vector2(tk.chipTextShift, 0);
            float pw = Mathf.Min(tk.chipMaxWidth, chip.preferredWidth) + tk.chipPad;
            chipBack.rectTransform.sizeDelta = new Vector2(pw, tk.chipHeight); chipBack.rectTransform.anchoredPosition = chipAt;
            chipBack.color = new Color(0.05f, 0.04f, 0.08f, tk.chipBackAlpha * a);
            chipIcon.sprite = IconFor(kindKey, out float fill);
            chipIcon.rectTransform.sizeDelta = Vector2.one * (isMega && !fire && !pieceTurn ? tk.iconSizeMega : tk.iconSize);
            chipIcon.type = fill < 1 ? Image.Type.Filled : Image.Type.Simple;
            if (fill < 1) { chipIcon.fillMethod = Image.FillMethod.Radial360; chipIcon.fillOrigin = 2; chipIcon.fillAmount = fill; }
            chipIcon.rectTransform.localRotation = Quaternion.Euler(0, 0, fill < 1 ? fill * 180f : 0);
            chipIcon.rectTransform.anchoredPosition = chipAt + new Vector2(-pw / 2 + tk.iconInset, 0);
            chipIcon.color = Color.Lerp(View.pal.accent, Color.white, 0.3f) * new Color(1, 1, 1, dim ? tk.chipDimAlpha : a);
            // the moves left before the mega, dark on the star
            bool num = isMega && !fire && !pieceTurn;
            chipNum.gameObject.SetActive(num);
            if (num) { chipNum.text = b.Timer.ToString(); chipNum.rectTransform.anchoredPosition = chipIcon.rectTransform.anchoredPosition; }

            // aim line: dashed at Lock, solid early in Fire; none for a row, a piece or a spike
            float fireAim = beatOn ? Mathf.Min(tk.fireAimMax, tk.fireAimShare * Mathf.Max(0, beat.hit - beat.t0)) : 0;
            bool lineFire = fire && !row && HeroesFx.Now < beat.t0 + fireAim + 0.001f;
            bool lineLock = !fire && state == "lock" && !row && !pieceTurn;
            if (lineFire || lineLock)
            {
                aimOn = true; aimFire = lineFire; aimCol = lineFire ? Color.white : View.pal.accent;
                aimA = lineFire ? 1 : tk.lockLineAlpha;
                aimTo = c + new Vector2(0, half.y + tk.aimEndRise);
            }
        }

        static string PieceName(string pk)
        {
            switch (pk) { case "spike": return "Spike"; case "shell": return "Shell"; case "eye": return "Eye"; case "lock": return "Lock"; default: return "Piece"; }
        }

        void UpdateAim()
        {
            aimRoot.gameObject.SetActive(aimOn);
            if (!aimOn) return;
            var tk = Tuning<BossStageTuning>.I;
            var from = fx.BossCentre + new Vector2(0, -Mathf.Min(tk.aimStartMax, View.Size * tk.aimStartShare));
            var d = aimTo - from; float len = d.magnitude; if (len < 1) { aimRoot.gameObject.SetActive(false); return; }
            aimRoot.anchoredPosition = from;
            aimRoot.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            aimSolid.gameObject.SetActive(aimFire);
            if (aimFire) { aimSolid.rectTransform.anchoredPosition = Vector2.zero; aimSolid.rectTransform.sizeDelta = new Vector2(len, tk.aimThick); aimSolid.color = Fx.Hdr(aimCol, aimA); }
            float crawl = Mathf.Repeat(HeroesFx.Now * tk.dashSpeed, tk.dashPitch);   // dash 6, gap 6, crawling toward the card
            for (int i = 0; i < aimDashes.Length; i++)
            {
                float x = i * tk.dashPitch + crawl - tk.dashPitch;
                bool show = !aimFire && x >= 0 && x + tk.dashLength <= len;
                aimDashes[i].gameObject.SetActive(show);
                if (!show) continue;
                aimDashes[i].rectTransform.anchoredPosition = new Vector2(x, 0); aimDashes[i].rectTransform.sizeDelta = new Vector2(tk.dashLength, tk.aimThick);
                aimDashes[i].color = Fx.Hdr(aimCol, aimA);
            }
        }

        /// <summary>A pool of thin rotated bars used as line segments; lazily grown, the unused tail is hidden each frame.</summary>
        sealed class LinePool
        {
            readonly List<Image> items = new List<Image>(); readonly RectTransform parent; readonly Material mat; int n;
            public LinePool(RectTransform parent, Material mat) { this.parent = parent; this.mat = mat; }
            public void Begin() { n = 0; }
            public void Add(Vector2 p, Vector2 q, float w, Color col)
            {
                if (n == items.Count)
                {
                    var go = new GameObject("seg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    var rt = (RectTransform)go.transform; rt.SetParent(parent, false); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                    var im = go.GetComponent<Image>(); im.sprite = FxTex.Get(FxShape.Square); im.material = mat; im.raycastTarget = false;
                    items.Add(im);
                }
                var it = items[n++]; it.gameObject.SetActive(true);
                var d = q - p; float len = d.magnitude;
                it.rectTransform.anchoredPosition = (p + q) * 0.5f;
                it.rectTransform.sizeDelta = new Vector2(len + w * 0.5f, w);
                it.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                it.color = col;
            }
            public void End() { for (int i = n; i < items.Count; i++) if (items[i].gameObject.activeSelf) items[i].gameObject.SetActive(false); }
        }

        // the charge ring: an ellipse of 610 x 430 px (heroes.html fxA_ring: rx 1.45, ry 1.02 cells), top first, clockwise
        const float RingRx = 305, RingRy = 215, RingGap = 0.14f;
        static Vector2 RingPt(float a) => new Vector2(Mathf.Cos(a) * RingRx, -Mathf.Sin(a) * RingRy);

        void BuildMega()
        {
            var go = new GameObject("MegaRing", typeof(RectTransform));
            megaRoot = (RectTransform)go.transform; megaRoot.SetParent(S.Layer(FxLayer.BoardFx), false);
            megaRoot.anchorMin = megaRoot.anchorMax = Vector2.zero; megaRoot.anchoredPosition = HeroesFx.BossHome;
            ringRoot = NewRoot("ring"); crackRoot = NewRoot("cracks");
            ringTrack = new LinePool(ringRoot, FxMat.Alpha()); ringFill = new LinePool(ringRoot, FxMat.Alpha()); ringCore = new LinePool(ringRoot, FxMat.Add(1.5f));   // plain blend so the ring reads in the boss accent, not washed to white
            crackDark = new LinePool(crackRoot, FxMat.Alpha()); crackWhite = new LinePool(crackRoot, FxMat.Alpha());
            dots = new Image[8];
            for (int i = 0; i < dots.Length; i++)
            {
                var d = new GameObject("dot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var drt = (RectTransform)d.transform; drt.SetParent(megaRoot, false); drt.sizeDelta = Vector2.one * 34;
                dots[i] = d.GetComponent<Image>(); dots[i].sprite = FxTex.Get(FxShape.Star); dots[i].material = FxMat.Add(3f); dots[i].raycastTarget = false;
            }
            var t = new GameObject("name", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.rectTransform.SetParent(megaRoot, false); t.rectTransform.sizeDelta = new Vector2(800, 70); t.rectTransform.anchoredPosition = new Vector2(0, -300);
            t.fontSize = 46; t.alignment = TextAlignmentOptions.Center; t.fontStyle = FontStyles.Bold | FontStyles.Italic; t.raycastTarget = false; DamageNumbers.Outline(t, 0.2f, Color.black);
            megaName = t;
            megaRoot.gameObject.SetActive(false);
        }

        RectTransform NewRoot(string name)
        {
            var g = new GameObject(name, typeof(RectTransform)); var rt = (RectTransform)g.transform; rt.SetParent(megaRoot, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = Vector2.zero; return rt;
        }

        void UpdateMega(bool on, float charge, float cracks, BossState b)
        {
            if (on && !megaWas)
            {
                megaOnAt = HeroesFx.Now; ringShown = 0;
                // the stamp lands 0.12 s after the band's white pop, in the accent with the boss's dark edge
                var name = b.D.Mega.Name.ToUpperInvariant(); var v = View;
                var edge = StampEdge.TryGetValue(b.D.Name, out var ec) ? ec : v.pal.outline;
                S.After(0.12f, () =>
                {
                    if (View != v || v == null) return;
                    var it = fx.Numbers.Stamp(name, fx.BossCentre + new Vector2(0, 60), v.pal.accent, 84, 1.2f, edge);
                    if (it != null && it.data is TMP_Text tt) tt.outlineWidth = 0.3f;
                }, true);
            }
            megaWas = on;
            megaRoot.gameObject.SetActive(on);
            if (!fx.Cine.Active) { bool warn = on && b.Timer <= 1; S.vignetteHold = warn ? 0.25f : 0; if (warn) S.vignetteColor = View.pal.accent * 0.5f; }
            if (!on) return;
            int total = Mathf.Max(1, b.D.Mega.T);
            float target = Mathf.Clamp(total - (b.Timer - 1), 0, total);
            ringShown += (target - ringShown) * Mathf.Clamp01(tickDt / 0.16f);
            if (Mathf.Abs(target - ringShown) < 0.01f) ringShown = target;
            float reveal = Mathf.Clamp01((HeroesFx.Now - megaOnAt) / 0.3f);
            var acc = View.pal.accent;
            DrawRing(total, ringShown, reveal, acc);
            DrawCracks(cracks);
            int n = Mathf.Clamp(total, 1, dots.Length), lit = Mathf.Clamp(total - b.Timer + 1, 0, n);
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i].gameObject.SetActive(i < n);
                // one dot at the middle of each segment, on the ellipse
                float a = -Mathf.PI / 2 + Mathf.PI * 2 * (i + 0.5f) / n;
                dots[i].rectTransform.anchoredPosition = RingPt(a);
                dots[i].color = i < lit ? Fx.Hdr(View.pal.second, 1) : new Color(1, 1, 1, 0.25f);
            }
            megaName.text = b.D.Mega.Name + "  <size=70%>in " + b.Timer + "</size>   <size=60%>BREAK " + Mathf.RoundToInt(cracks * 100) + "%</size>";
            megaName.color = Color.Lerp(View.pal.accent, Color.white, 0.4f);
        }

        // one arc segment per move: a dim track, then the filled part in the accent with a white core
        void DrawRing(int total, float fill, float reveal, Color acc)
        {
            ringTrack.Begin(); ringFill.Begin(); ringCore.Begin();
            float per = Mathf.PI * 2 / total;
            for (int i = 0; i < total; i++)
            {
                if (i * per / (Mathf.PI * 2) > reveal) continue;
                float a0 = -Mathf.PI / 2 + i * per + RingGap / 2, a1 = a0 + per - RingGap, f = Mathf.Clamp01(fill - i);
                Arc(ringTrack, a0, a1, 4, Fx.Hdr(acc, 0.4f));
                if (f > 0)
                {
                    float am = a0 + (a1 - a0) * f;
                    Arc(ringFill, a0, am, 10, Fx.Hdr(acc, 1f));
                    Arc(ringCore, a0, am, 4, Fx.Hdr(Color.white, 0.6f));
                }
            }
            ringTrack.End(); ringFill.End(); ringCore.End();
        }

        static void Arc(LinePool pool, float a0, float a1, float w, Color col)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt((a1 - a0) / 0.1f));
            var prev = RingPt(a0);
            for (int k = 1; k <= steps; k++) { var q = RingPt(Mathf.Lerp(a0, a1, (float)k / steps)); pool.Add(prev, q, w, col); prev = q; }
        }

        // five cracks run inward from the ring; their length is the break damage so far (heroes.html fxA_ring)
        static readonly float[] CrackAng = { -1.25f, 0.25f, 1.45f, 2.55f, 3.85f };
        void DrawCracks(float crack)
        {
            crackDark.Begin(); crackWhite.Begin();
            if (crack > 0.02f)
            {
                for (int i = 0; i < CrackAng.Length; i++)
                {
                    float a = CrackAng[i], len = crack * 130f * (i % 2 == 1 ? 0.8f : 1f);
                    float nx = -Mathf.Cos(a), ny = -Mathf.Sin(a), tx = -ny, ty = nx;   // inward, in HTML screen axes (y down)
                    var start = new Vector2(Mathf.Cos(a) * RingRx, Mathf.Sin(a) * RingRy);
                    var prev = start;
                    for (int k = 1; k <= 5; k++)
                    {
                        float u = k / 5f, j = ((k * 7 + i * 3) % 5 - 2) * 5f;
                        var q = start + new Vector2(nx * len * u + tx * j, ny * len * u + ty * j);
                        crackDark.Add(new Vector2(prev.x, -prev.y), new Vector2(q.x, -q.y), 8, new Color(0.1f, 0.07f, 0.13f, 1f));
                        crackWhite.Add(new Vector2(prev.x, -prev.y), new Vector2(q.x, -q.y), 3, Color.white);
                        prev = q;
                    }
                }
            }
            crackDark.End(); crackWhite.End();
        }
    }
}
