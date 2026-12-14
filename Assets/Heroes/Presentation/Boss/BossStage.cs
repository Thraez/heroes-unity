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
        RectTransform megaRoot; Image breakRing; Image[] dots; TextMeshProUGUI megaName; bool megaWas;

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
            switch (kind) { case "strike": return 0.36f; case "sweep": return 0.42f; case "frost": return 0.5f; case "slash": return 0.54f; case "silence": return 0.43f; case "drain": return 0.7f; case "mega": return 0.8f; case "fizzle": return 0.25f; default: return 0.2f; }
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
            View.Tick(dt);
            var b = G.boss;
            bool live = !G.over && !InTransition && b.D == fx.shown.bossDef;
            if (beatOn && HeroesFx.Now >= beat.end) beatOn = false;
            int tg = Rules.BossTarget(G);
            bool sweepy = b.Kind == "sweep" || b.Kind == "frost" || b.Kind == "drain" || (b.Kind == "mega" && b.D.Mega.Kind == "sweep");
            bool locked = b.Timer <= 1;
            View.Telegraph(b.Kind, tg, locked && live);
            UpdateMarker(live && b.Kind != "piece", tg, sweepy, locked, b);
            UpdateAim();
            bool mega = live && b.Kind == "mega" && !b.Broken;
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
            // while a beat shows, the marker stays on that attack in Fire; otherwise it shows the next plan
            bool fire = beatOn && HeroesFx.Now < beat.end && beat.kind != "fizzle" && beat.kind != "piece" && !InTransition;
            bool on = fire || planOn;
            int target = fire ? beat.target : tg;
            bool row = fire ? beat.sweep : sweepy;
            marker.gameObject.SetActive(on && (row || (target >= 0 && target < 5)));
            if (!marker.gameObject.activeSelf) return;
            string state = fire ? "fire" : locked ? "lock" : "watch";
            if (state != markState) { markState = state; markStateAt = HeroesFx.Now; }
            float el = HeroesFx.Now - markStateAt;
            Vector2 c = row ? new Vector2(540, 325) : HeroesFx.Card(target);
            Vector2 half = row ? new Vector2(505, 245) : new Vector2(105, 245);
            // Lock closes 6 px over 120 ms and pulses at 3 Hz; Fire snaps in over 80 ms (HTML fxDrawMarker)
            float inset = state == "watch" ? 0 : state == "lock" ? -6 * Mathf.Min(1, el / 0.12f) : -6 - 2 * Mathf.Min(1, el / 0.08f);
            float pulse = state == "lock" ? 1 + 0.03f * Mathf.Sin(HeroesFx.Now * Mathf.PI * 6) : 1;
            marker.anchoredPosition = Vector2.Lerp(marker.anchoredPosition == Vector2.zero ? c : marker.anchoredPosition, c, 0.35f);
            marker.localScale = Vector3.one * pulse;
            // alpha: Watch is dim, Lock and Fire full, and a Fire fades out after the hit
            float a = state == "watch" ? 0.4f : 1f;
            if (fire && HeroesFx.Now > beat.hit) a *= Mathf.Clamp01(1 - (HeroesFx.Now - beat.hit) / Mathf.Max(0.05f, beat.end - beat.hit));
            var col = Fx.Hdr(View.pal.accent, a);
            float arm = 46, th = state == "watch" ? 5 : 8;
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
                ch.sizeDelta = new Vector2(arm, 2); ch.anchoredPosition = corner + hr;
                cv.sizeDelta = new Vector2(2, arm); cv.anchoredPosition = corner + vr;
                var wc = state == "watch" ? new Color(1, 1, 1, 0) : Fx.Hdr(Color.white, a);
                cores[k * 2].color = wc; cores[k * 2 + 1].color = wc;
            }
            string kindKey = fire ? beat.kind : b.Kind == "mega" ? "mega" : b.Kind;
            string kind = fire ? (beat.mega ? b.D.Mega.Name : char.ToUpperInvariant(beat.kind[0]) + beat.kind.Substring(1))
                : b.Kind == "mega" ? b.D.Mega.Name : char.ToUpperInvariant(b.Kind[0]) + b.Kind.Substring(1);
            chip.text = (state == "lock" ? "NEXT  " : "") + kind.ToUpperInvariant();
            chip.color = state == "watch" ? new Color(1, 1, 1, 0.6f) : Color.Lerp(View.pal.accent, Color.white, 0.5f) * new Color(1, 1, 1, a);
            // under the card: above it sits the next-gem preview pill
            var chipAt = new Vector2(0, -(half.y + 36));
            chip.rectTransform.anchoredPosition = chipAt + new Vector2(22, 0);
            float pw = Mathf.Min(900, chip.preferredWidth) + 78;
            chipBack.rectTransform.sizeDelta = new Vector2(pw, 50); chipBack.rectTransform.anchoredPosition = chipAt;
            chipBack.color = new Color(0.05f, 0.04f, 0.08f, 0.9f * a);
            chipIcon.sprite = IconFor(kindKey, out float fill);
            chipIcon.type = fill < 1 ? Image.Type.Filled : Image.Type.Simple;
            if (fill < 1) { chipIcon.fillMethod = Image.FillMethod.Radial360; chipIcon.fillOrigin = 2; chipIcon.fillAmount = fill; }
            chipIcon.rectTransform.localRotation = Quaternion.Euler(0, 0, fill < 1 ? fill * 180f : 0);
            chipIcon.rectTransform.anchoredPosition = chipAt + new Vector2(-pw / 2 + 28, 0);
            chipIcon.color = Color.Lerp(View.pal.accent, Color.white, 0.3f) * new Color(1, 1, 1, state == "watch" ? 0.6f : a);

            // aim line: dashed at Lock, solid early in Fire; none for a row, a piece or a spike
            float fireAim = beatOn ? Mathf.Min(0.2f, 0.6f * Mathf.Max(0, beat.hit - beat.t0)) : 0;
            bool lineFire = fire && !row && HeroesFx.Now < beat.t0 + fireAim + 0.001f;
            bool lineLock = !fire && state == "lock" && !row;
            if (lineFire || lineLock)
            {
                aimOn = true; aimFire = lineFire; aimCol = lineFire ? Color.white : View.pal.accent;
                aimA = lineFire ? 1 : 0.8f;
                aimTo = c + new Vector2(0, half.y + 4);
            }
        }

        void UpdateAim()
        {
            aimRoot.gameObject.SetActive(aimOn);
            if (!aimOn) return;
            var from = fx.BossCentre + new Vector2(0, -Mathf.Min(170, View.Size * 0.3f));
            var d = aimTo - from; float len = d.magnitude; if (len < 1) { aimRoot.gameObject.SetActive(false); return; }
            aimRoot.anchoredPosition = from;
            aimRoot.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            aimSolid.gameObject.SetActive(aimFire);
            if (aimFire) { aimSolid.rectTransform.anchoredPosition = Vector2.zero; aimSolid.rectTransform.sizeDelta = new Vector2(len, 4); aimSolid.color = Fx.Hdr(aimCol, aimA); }
            float crawl = Mathf.Repeat(HeroesFx.Now * 40f, 12f);   // dash 6, gap 6, crawling toward the card
            for (int i = 0; i < aimDashes.Length; i++)
            {
                float x = i * 12f + crawl - 12f;
                bool show = !aimFire && x >= 0 && x + 6 <= len;
                aimDashes[i].gameObject.SetActive(show);
                if (!show) continue;
                aimDashes[i].rectTransform.anchoredPosition = new Vector2(x, 0); aimDashes[i].rectTransform.sizeDelta = new Vector2(6, 4);
                aimDashes[i].color = Fx.Hdr(aimCol, aimA);
            }
        }

        void BuildMega()
        {
            var go = new GameObject("MegaRing", typeof(RectTransform));
            megaRoot = (RectTransform)go.transform; megaRoot.SetParent(S.Layer(FxLayer.BoardFx), false);
            megaRoot.anchorMin = megaRoot.anchorMax = Vector2.zero; megaRoot.anchoredPosition = HeroesFx.BossHome;
            var r = new GameObject("break", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rrt = (RectTransform)r.transform; rrt.SetParent(megaRoot, false); rrt.sizeDelta = Vector2.one * 600;
            breakRing = r.GetComponent<Image>(); breakRing.sprite = FxTex.Get(FxShape.RingThin); breakRing.type = Image.Type.Filled;
            breakRing.fillMethod = Image.FillMethod.Radial360; breakRing.fillOrigin = 2; breakRing.material = FxMat.Add(3f); breakRing.raycastTarget = false;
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

        void UpdateMega(bool on, float charge, float cracks, BossState b)
        {
            if (on && !megaWas)
                fx.Numbers.Stamp(b.D.Mega.Name.ToUpperInvariant(), fx.BossCentre + new Vector2(0, 60), Color.Lerp(View.pal.accent, Color.white, 0.5f), 84, 1.2f, View.pal.outline);
            megaWas = on;
            megaRoot.gameObject.SetActive(on);
            if (!fx.Cine.Active) { bool warn = on && b.Timer <= 1; S.vignetteHold = warn ? 0.25f : 0; if (warn) S.vignetteColor = View.pal.accent * 0.5f; }
            if (!on) return;
            int n = Mathf.Clamp(b.D.Mega.T, 1, dots.Length), lit = Mathf.Clamp(b.D.Mega.T - b.Timer + 1, 0, n);
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i].gameObject.SetActive(i < n);
                float a = Mathf.PI / 2 + Mathf.PI * 2 * i / n;
                dots[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 300;
                dots[i].color = i < lit ? Fx.Hdr(View.pal.second, 1) : new Color(1, 1, 1, 0.25f);
            }
            breakRing.fillAmount = cracks; breakRing.color = Fx.Hdr(Color.white, 0.9f);
            megaName.text = b.D.Mega.Name + "  <size=70%>in " + b.Timer + "</size>   <size=60%>BREAK " + Mathf.RoundToInt(cracks * 100) + "%</size>";
            megaName.color = Color.Lerp(View.pal.accent, Color.white, 0.4f);
        }
    }
}
