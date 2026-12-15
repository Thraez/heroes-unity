using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// The playable Heroes scene. Builds its whole UI from code under a Canvas, runs the rules every frame and plays
    /// back the events they raise. Placeholder art: tinted white rectangles and text. The rules are only ever changed
    /// through Rules calls.
    /// </summary>
    public sealed partial class HeroesGame : MonoBehaviour
    {
        [Header("Start options")]
        [Tooltip("0 = random")] public int seed = 0;
        [Tooltip("Pick (0..2) per colour column")] public int[] team = { 1, 1, 1, 1, 1 };
        [Tooltip("-1 = the run of three, else 0..3 for one boss")] public int boss = -1;
        [Tooltip("Comma separated Lab switches, e.g. boosts")] public string lab = "";

        [Header("Wiring")]
        public Canvas canvas;
        public HeroesFeel feel;
        public FxFeel fxFeel;

        /// <summary>Boss bar width: ends 20 px left of the pause button (x 890).</summary>
        const int BossBarW = 810;
        const int W = 1080, H = 2400, N = 5, CellPitch = 200, BoardX = 40, BoardTop = 1600;

        Game g;
        public Game Game => g;
        public bool Started => g != null;
        /// <summary>True once Start has built the UI and the effects stage, so a fight can begin.</summary>
        public bool UiReady => Director != null;

        RectTransform play;
        public RectTransform PlayRect => play;
        public FxStage Fx { get; private set; }
        public HeroesFx Director { get; private set; }
        RectTransform bossLayer;
        public RectTransform BossLayer => bossLayer;
        public RectTransform HeroRect(int i) => heroes[i].bg.rectTransform;
        public RectTransform CellRect(int j) => cells[j].gem.rectTransform;
        readonly Color[] cols = new Color[5];
        readonly CellView[] cells = new CellView[25];
        readonly HeroView[] heroes = new HeroView[N];
        int selected = -1;

        // boss panel
        TextMeshProUGUI bossHpText, bossTimer, bossNext, bossLine, status;
        Bar bossBar, bossGhost;
        // overlays
        RectTransform offerPanel, endPanel;
        TextMeshProUGUI[] offerLabels = new TextMeshProUGUI[2]; TextMeshProUGUI offerWhy; float offerOpenAt;
        TextMeshProUGUI endTitle, bannerText;
        Image bannerBg;
        float bannerT; Color bannerCol;
        readonly List<Floater> floaters = new List<Floater>();

        class CellView { public Image border, gem, mark, ice, flash; public TextMeshProUGUI label; public float flashT; public Color flashCol; }
        class HeroView { public Image bg, flash, glow, portrait; public TextMeshProUGUI name, hp, charge, shield, state, ability; public Bar hpBar, chBar, ghostBar; public TextEdge hpEdge; public float hurtT; public double lastHp = -1; public bool bigHit; public Color baseCol; public Vector2 basePos; }
        class Floater { public TextMeshProUGUI t; public float age, life; public Vector2 from; }
        class Bar
        {
            public RectTransform fill;
            public void Set(double r) { r = r < 0 ? 0 : r > 1 ? 1 : r; fill.anchorMax = new Vector2((float)r, 1); }
        }

        void Start()
        {
            if (feel == null) feel = ScriptableObject.CreateInstance<HeroesFeel>();
            if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
            for (int i = 0; i < 5; i++) ColorUtility.TryParseHtmlString(Data.Cols[i].Col, out cols[i]);
            BuildUi();
            if (fxFeel == null) { var a = Resources.Load<FxAssets>("HeroesFxAssets"); if (a != null) fxFeel = a.feel; }
            fxFeel = MakeRuntimeFeel(fxFeel);
            Fx = FxStage.Create(play, fxFeel);
            Director = HeroesFx.Create(this, Fx);
            if (ShouldAutoStart()) StartGame();
        }

        /// <summary>Begins a fresh fight from the start options.</summary>
        public void StartGame() { StartWith(OptionsFromFields()); }

        /// <summary>Begins a fresh fight from full options (seed, team, boss, lab, contracts, level, rank, mode).</summary>
        public void StartWith(GameOptions o)
        {
            if (o.Seed == 0) o.Seed = Random.Range(1, int.MaxValue);
            g = Rules.NewGame(o);
            if (Fx != null) Fx.Clear();
            selected = -1; bannerT = 0; bossLastHp = -1; bossHitAge = 99f; bossShakeAge = 99f; bossFlashA = 0;
            // what a restart mid-attack would carry into the new fight: leftover step time, the boss-hit input gate and its held swap, queued messages
            stepAcc = 0; gateUntil = 0; heldOn = false; hudSay = null; hudSayT = 0; hNoteT = 0;
            foreach (var hh in heroHud) if (hh != null) { hh.pulseAt = -1; hh.wasReady = false; hh.hitAge = 99f; }
            foreach (var f in floaters) Destroy(f.t.gameObject);
            floaters.Clear();
            foreach (var h in heroes) { h.hurtT = 0; h.lastHp = -1; }
            foreach (var c in cells) c.flashT = 0;
            if (Director != null) Director.ResetFight();
            RefreshPortraits();
        }

        /// <summary>Card busts follow the fight's team (the team can change between fights).</summary>
        void RefreshPortraits()
        {
            for (int i = 0; i < heroes.Length && i < g.team.Length; i++)
            {
                var v = heroes[i]; if (v == null || v.portrait == null) continue;
                var art = HeroArtLibrary.HeroArt(g.team[i].Name);
                v.portrait.sprite = art != null ? art.bust : null;
                v.portrait.gameObject.SetActive(v.portrait.sprite != null);
            }
        }

        // ---------------------------------------------------------------- frame loop

        const float RuleStep = 1f / 60f;
        float stepAcc;

        void Update()
        {
            if (g == null || Paused) return;
            // HTML frame(): dt clamped to 0.1 s, rules stepped at a fixed 1/60 from an accumulator, and the cutscene
            // director may hold the steps (lead-in before a cast, a beat after the hit); see HeroesFx.HoldRules.
            float dt = Mathf.Min(Time.deltaTime, feel.maxStep);
            stepAcc += dt;
            if (Director != null) Director.HoldTick(dt);
            while (stepAcc >= RuleStep)
            {
                if (Director != null && Director.HoldRules()) { stepAcc = 0; break; }
                Rules.Step(g, RuleStep);
                stepAcc -= RuleStep;
            }
            foreach (var e in g.ev) { if (Director != null) Director.Play(e); Play(e); }
            g.ev.Clear();
            if (Director != null) Director.LateTick(dt);
            Tick(dt);
            Refresh();
            if (!ShowOwnEndPanel) endPanel.gameObject.SetActive(false);
        }

        /// <summary>Every rules event, after the HUD and input have heard it (the tutorial and hints listen through IFightHost).</summary>
        public event System.Action<GameEvent> Seen;

        void Play(GameEvent e)
        {
            HudSee(e);
            InputSee(e);
            Seen?.Invoke(e);
            switch (e.T)
            {
                // fall, born, shuffle, thaw, blast, special, ready, down, offer, over: the board and panels are redrawn from state each frame
            }
        }

        void Tick(float dt)
        {
            hudClock += dt; offerAge += dt; bossHitAge += dt; bossShakeAge += dt;
            if (bannerT > 0 && !MessagesWait) bannerT -= dt;   // the tutorial panel is up: the message waits for it to close
            foreach (var c in cells) if (c.flashT > 0) c.flashT -= dt;
            foreach (var h in heroes) if (h.hurtT > 0) h.hurtT -= dt;
            for (int i = floaters.Count - 1; i >= 0; i--)
            {
                var f = floaters[i]; f.age += dt;
                if (f.age >= f.life) { Destroy(f.t.gameObject); floaters.RemoveAt(i); continue; }
                var rt = f.t.rectTransform; rt.anchoredPosition = f.from + new Vector2(0, f.age * feel.floatSpeed);
                var col = f.t.color; col.a = 1f - Mathf.Clamp01((f.age / f.life - 0.5f) * 2f); f.t.color = col;
            }
        }

        /// <summary>The message box colour is dark, so the white text reads. Callers pass a tint for the text that the box ignores.</summary>
        void Banner(string text, Color col) { bannerText.text = text; bannerCol = Tuning<HeroesGameHudTuning>.I.bannerColour; bannerT = feel.bannerTime; }

        void Float(string text, Vector2 at, Color col, float scale)
        {
            var t = MakeText(play, "Float", at.x - 150, at.y - 40, 300, 80, feel.floatSize * scale, TextAlignmentOptions.Center, col);
            t.text = text; t.fontStyle = FontStyles.Bold;
            floaters.Add(new Floater { t = t, life = feel.floatTime, from = t.rectTransform.anchoredPosition });
        }

        static string KindName(string k)
        {
            if (string.IsNullOrEmpty(k)) return "?";
            return char.ToUpperInvariant(k[0]) + k.Substring(1);
        }

        // ---------------------------------------------------------------- part 9: boss bar on hits

        RectTransform bossBarRoot; Vector2 bossBarRest, bossTextRest; Image bossFlash, bossGhostFill; TextEdge bossEdge;
        double bossLastHp = -1; float bossHitAge = 99f, bossShakeAge = 99f, bossShakeAmp, bossFlashA; bool bossTextLined;
        float offerAge = 99f;

        /// <summary>
        /// A drop in the shown boss health flashes the bar fill white (only the fill, under the text). A big one (a share of max past bossShakeMinShare) also
        /// shakes the bar with its name and numbers and punches the text. The lagging bar fades from white to a pale gold
        /// as it drains. Local to the bar: no screen shake, and still under Reduced motion apart from the flash.
        /// </summary>
        void BossBarFeel(bool same, double hp, double max)
        {
            var gt = Tuning<HeroesGameTuning>.I;
            if (same && bossLastHp >= 0 && hp < bossLastHp - 0.5 && max > 0)
            {
                float share = (float)((bossLastHp - hp) / max);
                bossHitAge = 0;
                if (share >= gt.bossShakeMinShare)
                {
                    bossShakeAge = 0; bossFlashA = gt.bossFlashAlpha.x;
                    bossShakeAmp = Mathf.Lerp(gt.bossShakeAmp.x, gt.bossShakeAmp.y, Mathf.InverseLerp(gt.bossShakeMinShare, gt.bossShakeFullShare, share));
                }
                else bossFlashA = bossShakeAge < gt.bossFlashTime ? Mathf.Max(bossFlashA, gt.bossFlashAlpha.y) : gt.bossFlashAlpha.y;   // a small drop never dims a big flash still playing
            }
            bossLastHp = same ? hp : -1;
            if (!bossTextLined) bossTextLined = TextOutline(bossHpText, gt.bossTextOutline, gt.bossTextOutlineColour);
            float fq = bossHitAge / Mathf.Max(0.01f, gt.bossFlashTime);
            bossFlash.color = new Color(1, 1, 1, fq < 1 ? bossFlashA * (1f - fq) : 0f);
            bossGhostFill.color = Color.Lerp(gt.bossBarGhost, gt.bossGhostDrain, Mathf.Clamp01(bossHitAge / Mathf.Max(0.01f, gt.bossGhostTintTime)));
            float sq = bossShakeAge / Mathf.Max(0.01f, gt.bossShakeTime);
            Vector2 off = Vector2.zero; float punch = 1f;
            if (sq < 1 && !ReducedMotion)
            {
                float d = (1f - sq) * (1f - sq), w = 2f * Mathf.PI * gt.bossShakeHz * bossShakeAge;
                off = new Vector2(Mathf.Sin(w), 0.45f * Mathf.Cos(w * 1.37f)) * bossShakeAmp * d;
                punch = 1f + gt.bossTextPunch * Mathf.Sin(Mathf.PI * Mathf.Clamp01(sq * 2.5f));
            }
            bossBarRoot.anchoredPosition = bossBarRest + off;
            bossHpText.rectTransform.anchoredPosition = bossTextRest + off;
            bossHpText.rectTransform.localScale = new Vector3(punch, punch, 1);
        }

        // ---------------------------------------------------------------- redraw from state

        void Refresh()
        {
            var b = g.boss; var sh = Director.shown;
            bool same = sh.bossDef == b.D;
            var def = sh.bossDef ?? b.D;
            HudBegin();
            double max = sh.bossMax > 0 ? sh.bossMax : b.Max;
            bossBar.Set(sh.bossHp / max); bossGhost.Set(sh.bossGhost / max);
            BossBarFeel(same, sh.bossHp, max);
            // HTML 2160: the name and the numbers sit inside the bar
            bossHpText.text = "<b>" + def.Name + "</b>   " + Mathf.CeilToInt((float)System.Math.Max(0, sh.bossHp)) + " / " + Mathf.RoundToInt((float)max);
            bossEdge.Sync();   // after the text and the shake, so the dark edge follows both
            HudBoss(same, sh);
            // HTML hud(): "Boss 1/3 85% · move 4" over "5/5 heroes standing"
            status.text = (g.single ? "Single fight" : "Boss " + (g.stage + 1) + "/" + Data.Run) + " <b>" + Mathf.CeilToInt((float)(100 * b.Hp / b.Max)) + "%</b> \u00B7 move " + g.made
                + "  \u00B7  " + Rules.Living(g).Count + "/5 heroes standing";

            for (int i = 0; i < 25; i++) RefreshCell(i);
            for (int i = 0; i < N; i++) RefreshHero(i);

            bool offer = g.offer != null;
            if (offer && !offerPanel.gameObject.activeSelf) { offerOpenAt = Time.unscaledTime; offerAge = 0; }   // HTML boostOpenAt
            offerPanel.gameObject.SetActive(offer);
            if (offer)
            {
                // part 9: the offer pops in from a little smaller (taps are still ignored for the first 0.5 s, as before)
                var ht = Tuning<HeroesGameHudTuning>.I;
                float op = ReducedMotion ? 1f : Mathf.LerpUnclamped(ht.offerPopFrom, 1f, Ease.OutBack(offerAge / Mathf.Max(0.01f, ht.offerPopTime)));
                offerPanel.localScale = new Vector3(op, op, 1);
            }
            if (offer) offerWhy.text = g.offerWhy;
            if (offer)
                for (int i = 0; i < 2; i++)
                {
                    BoostDef bd = null; foreach (var x in Data.Boosts) if (x.Key == g.offer[i]) bd = x;
                    offerLabels[i].text = bd != null ? bd.Name + "\n<size=60%>" + bd.Text : g.offer[i];
                }
            endPanel.gameObject.SetActive(g.over);
            if (g.over) endTitle.text = g.won ? "VICTORY" : "DEFEAT";

            HudRefresh();
        }

        void RefreshCell(int j)
        {
            var gt = Tuning<HeroesGameTuning>.I;
            var v = cells[j]; int k = g.gems[j];
            bool has = k >= 0 && k < 5;
            v.gem.gameObject.SetActive(has);
            var bfx = Director.Board;
            v.gem.rectTransform.anchoredPosition = new Vector2(96, 96) + bfx.Offset(j);
            var gs = bfx.Scale(j); v.gem.rectTransform.localScale = new Vector3(gs.x, gs.y, 1);
            v.border.color = j == selected ? gt.cellSelectedColour : gt.cellColour;
            if (has)
            {
                int sp = g.sg[j];
                var art = BoardLook.Gem(k, sp);
                v.gem.sprite = art != null ? art : Heroes.VFX.FxTex.Get(Heroes.VFX.FxShape.Gem);
                v.gem.color = art != null ? Color.white : cols[k];
                HudCell(j, v, true, k);
                v.mark.gameObject.SetActive(sp != 0 && art == null);
                if (sp != 0 && art == null) { v.mark.color = sp == 1 ? gt.markBombBack : gt.markPowerBack; v.label.text = sp == 1 ? "B" : "P"; v.label.color = sp == 1 ? Color.white : Color.black; }
                bool ice = Director.IceShown(j);
                v.ice.gameObject.SetActive(ice);
            }
            else { v.mark.gameObject.SetActive(false); v.ice.gameObject.SetActive(false); HudCell(j, v, false, 0); }
            bool fl = v.flashT > 0;
            v.flash.gameObject.SetActive(fl);
            if (fl) { var c = v.flashCol; c.a = Mathf.Clamp01(v.flashT / feel.flashTime); v.flash.color = c; }
        }

        // HTML card drawing: with free picks and two heroes of one colour, cards show the first word (7 letters at most) so they can be told apart.
        static string ShortName(string n) { var w = n.Split(' ')[0]; return w.Length > 7 ? w.Substring(0, 7) : w; }
        bool ShortNames()
        {
            if (!g.lab.freepick) return false;
            var seen = new HashSet<int>(); foreach (var h in g.team) seen.Add(h.C);
            return seen.Count < 5;
        }

        void RefreshHero(int i)
        {
            var gt = Tuning<HeroesGameTuning>.I;
            var h = g.team[i]; var v = heroes[i]; var sh = Director.shown;
            double hpShown = sh.hp[i];
            bool down = hpShown <= 0, hush = h.Hush > 0;
            v.bg.rectTransform.anchoredPosition = v.basePos + Director.CardOffset(i);
            v.bg.rectTransform.localRotation = Quaternion.Euler(0, 0, Director.CardTilt(i));
            v.flash.color = new Color(1, 1, 1, Director.CardFlash(i) * gt.cardFlashAlpha);
            v.glow.color = Heroes.VFX.Fx.Hdr(cols[h.C], Director.CardGlowAmt(i) * gt.cardGlowAlpha);
            v.baseCol = Color.Lerp(cols[h.C], gt.cardDarkMix, gt.cardDarkAmount);
            Color bc = v.baseCol;
            if (down || hush) bc = Color.Lerp(bc, gt.cardDownColour, gt.cardDownAmount);
            float tint = Director.CardTint(i);
            if (tint > 0) bc = Color.Lerp(bc, gt.cardHurtColour, Mathf.Clamp01(tint) * gt.cardHurtAmount);
            v.bg.color = bc;
            v.name.text = ShortNames() ? ShortName(h.Name) : h.Name;
            v.hpBar.Set(hpShown / h.Max); v.ghostBar.Set(sh.ghost[i] / h.Max);
            // a drop in the shown health (so it lands with the boss beat) flashes the number red for HeroesFeel.hurtFlashTime
            if (v.lastHp >= 0 && hpShown < v.lastHp - 0.5) { v.hurtT = feel.hurtFlashTime; v.bigHit = v.lastHp - hpShown >= 0.2 * h.Max; HudHeroHit(i); }
            v.lastHp = hpShown;
            float hf = feel.hurtFlashTime > 0 ? Mathf.Clamp01(v.hurtT / feel.hurtFlashTime) : 0f;
            // the number stays white (a red number goes pink on the cream lagging bar); its dark edge goes deep red while hurt instead
            v.hp.color = Color.white;
            v.hpEdge.colour = Color.Lerp(gt.hpEdgeColour, gt.hpEdgeHurt, hf);
            v.hp.fontSize = gt.hpLabelFont * (v.bigHit ? 1f + (feel.bigHitScale - 1f) * hf : 1f);
            v.hp.text = Mathf.CeilToInt((float)System.Math.Max(0, hpShown)) + "/" + Mathf.RoundToInt((float)h.Max);
            v.chBar.Set(h.Charge / h.Need);
            v.charge.text = h.Charge >= h.Need ? "READY" : Mathf.FloorToInt((float)h.Charge) + "/" + Mathf.RoundToInt((float)h.Need);
            v.shield.text = sh.shield[i] > 0 ? "Shield " + Mathf.CeilToInt((float)sh.shield[i]) : "";
            v.ability.text = h.Sp != null ? h.Sp.Name : "";
            HudHero(i, h, v, down, hush, sh);
            v.hpEdge.Sync();   // after HudHero, which writes the revive count into the same label
        }

        // ---------------------------------------------------------------- UI building

        void BuildUi()
        {
            var root = new GameObject("HeroesUI", typeof(RectTransform));
            root.transform.SetParent(canvas.transform, false);
            var rr = (RectTransform)root.transform; rr.anchorMin = Vector2.zero; rr.anchorMax = Vector2.one; rr.offsetMin = rr.offsetMax = Vector2.zero;

            var gt = Tuning<HeroesGameTuning>.I;
            var back = Box(rr, "Back", 0, 0, 1, 1, gt.screenBack);
            back.anchorMin = Vector2.zero; back.anchorMax = Vector2.one; back.offsetMin = back.offsetMax = Vector2.zero; back.pivot = new Vector2(0.5f, 0.5f);
            var backCanvas = back.gameObject.AddComponent<Canvas>(); backCanvas.overrideSorting = true; backCanvas.sortingOrder = -10;

            var pl = new GameObject("Play", typeof(RectTransform));
            play = (RectTransform)pl.transform; play.SetParent(rr, false);
            play.anchorMin = play.anchorMax = new Vector2(0.5f, 0.5f); play.pivot = new Vector2(0.5f, 0.5f);
            play.sizeDelta = new Vector2(W, H);
            // fit the 1080x2400 design into whatever shape the canvas is
            var fit = pl.AddComponent<PlayFit>(); fit.parent = rr; fit.play = play; fit.owner = this;

            BuildBoss();
            status = MakeText(play, "Status", gt.statusPos.x, gt.statusPos.y, gt.statusSize.x, gt.statusSize.y, gt.statusFont, TextAlignmentOptions.Left, gt.statusColour);
            BuildBoard();
            BuildHeroes();
            BuildBanner();
            BuildOffer();
            BuildEnd();
        }

        sealed class PlayFit : MonoBehaviour
        {
            public RectTransform parent, play; public HeroesGame owner;
            void LateUpdate()
            {
                var s = parent.rect.size; if (s.x <= 0 || s.y <= 0) return;
                float k = Mathf.Min(s.x / W, s.y / H);
                var fx = owner != null ? owner.Fx : null;
                float z = fx != null ? fx.Zoom : 1f;
                // zoom about the focus point (play px), then add the shake offset
                Vector2 c = new Vector2(W / 2f, H / 2f), f = fx != null ? fx.Focus : c, sh = fx != null ? fx.ShakeOffset : Vector2.zero;
                play.localScale = new Vector3(k * z, k * z, 1);
                play.anchoredPosition = ((f - c) * (1 - z) + sh) * k;
            }
        }

        void BuildBoss()
        {
            var gt = Tuning<HeroesGameTuning>.I;
            Box(play, "BossPanel", gt.bossPanelPos.x, gt.bossPanelPos.y, gt.bossPanelSize.x, gt.bossPanelSize.y, gt.bossPanelColour);
            var glow = Box(play, "BossBackGlow", gt.bossGlowPos.x, gt.bossGlowPos.y, gt.bossGlowSize.x, gt.bossGlowSize.y, Color.white);
            var gi = glow.GetComponent<Image>(); gi.sprite = Heroes.VFX.FxTex.Get(Heroes.VFX.FxShape.Glow); gi.color = gt.bossGlowColour; gi.raycastTarget = false;
            var bl = new GameObject("BossLayer", typeof(RectTransform));
            bossLayer = (RectTransform)bl.transform; bossLayer.SetParent(play, false);
            bossLayer.anchorMin = Vector2.zero; bossLayer.anchorMax = Vector2.one; bossLayer.offsetMin = bossLayer.offsetMax = Vector2.zero; bossLayer.pivot = Vector2.zero;
            // the hp bar is the top row of the panel, with the name and numbers inside it (heroes.html 2156-2160)
            var bar = MakeBar(play, "BossHp", gt.bossBarPos.x, gt.bossBarPos.y, BossBarW, gt.bossBarHeight, gt.bossBarBack, gt.bossBarGhost);
            bossGhost = bar;
            var fill = MakeBar(bar.fill.parent, "Fill2", 0, 0, BossBarW, gt.bossBarHeight, new Color(0, 0, 0, 0), gt.bossBarFill);
            fill.fill.parent.GetComponent<Image>().enabled = false;
            bossBar = fill;
            bossBarRoot = bar.fill.parent as RectTransform; bossBarRest = bossBarRoot.anchoredPosition;
            bossGhostFill = bar.fill.GetComponent<Image>();
            // the hit flash lives on the red fill only (it follows the fill's width), under the name and numbers, so the text stays readable
            bossFlash = Box(fill.fill, "HitFlash", 0, 0, 0, 0, new Color(1, 1, 1, 0)).GetComponent<Image>(); bossFlash.raycastTarget = false;
            var bfr = bossFlash.rectTransform; bfr.anchorMin = Vector2.zero; bfr.anchorMax = Vector2.one; bfr.offsetMin = bfr.offsetMax = Vector2.zero;
            bossHpText = MakeText(play, "BossHpText", gt.bossBarPos.x, gt.bossBarPos.y, BossBarW, gt.bossBarHeight, gt.bossHpFont, TextAlignmentOptions.Center, Color.white);
            bossHpText.enableAutoSizing = true; bossHpText.fontSizeMin = gt.bossHpFontMin; bossHpText.fontSizeMax = gt.bossHpFont;
            bossTextRest = bossHpText.rectTransform.anchoredPosition; bossHpText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            bossTextRest += new Vector2(BossBarW * 0.5f, gt.bossBarHeight * 0.5f); bossHpText.rectTransform.anchoredPosition = bossTextRest;
            // a dark edge of bossTextEdge pixels round the name and numbers, so they read on the red fill, its flash and the pale lagging bar
            bossEdge = new TextEdge(bossHpText, gt.bossTextEdge, gt.bossTextOutlineColour);
            HudBuildBoss();
        }

        void BuildBoard()
        {
            var gt = Tuning<HeroesGameTuning>.I;
            Box(play, "BoardBack", BoardX - gt.boardBackGrow, BoardTop - 1000 - gt.boardBackGrow, 1000 + 2 * gt.boardBackGrow, 1000 + 2 * gt.boardBackGrow, gt.boardBackColour);
            // gems that fall in from above the board are clipped to the board square (heroes.html 2231, cx.clip())
            int boardY = BoardTop - 1000;
            var clip = Box(play, "BoardClip", BoardX, boardY, 1000, 1000, new Color(0, 0, 0, 0));
            clip.GetComponent<Image>().enabled = false; clip.gameObject.AddComponent<RectMask2D>();
            for (int j = 0; j < 25; j++)
            {
                int r = j / N, c = j % N;
                float x = c * CellPitch, y = 1000 - (r + 1) * CellPitch;
                var v = new CellView();
                var root = Box(clip, "Cell" + j, x + 4, y + 4, 192, 192, gt.cellColour);
                v.border = root.GetComponent<Image>();
                var ci = root.gameObject.AddComponent<CellInput>(); ci.owner = this; ci.index = j;
                v.gem = Box(root, "Gem", 8, 8, 176, 176, Color.white).GetComponent<Image>(); v.gem.raycastTarget = false;
                v.gem.sprite = Heroes.VFX.FxTex.Get(Heroes.VFX.FxShape.Gem); v.gem.rectTransform.pivot = new Vector2(0.5f, 0.5f); v.gem.rectTransform.anchoredPosition = new Vector2(96, 96);
                var mk = Box(root, "Mark", 48, 48, 96, 96, Color.black); v.mark = mk.GetComponent<Image>(); v.mark.raycastTarget = false;
                v.label = MakeText(mk, "L", 0, 0, 96, 96, gt.markFont, TextAlignmentOptions.Center, Color.white); v.label.fontStyle = FontStyles.Bold;
                var ice = Box(root, "Ice", 4, 4, 184, 184, gt.iceFill); v.ice = ice.GetComponent<Image>(); v.ice.raycastTarget = false;
                var it = MakeText(ice, "T", 0, 0, 184, 50, gt.iceLabelFont, TextAlignmentOptions.Center, gt.iceLabel); it.text = "ICE"; it.rectTransform.anchoredPosition = new Vector2(0, 0);
                v.flash = Box(root, "Flash", 8, 8, 176, 176, Color.white).GetComponent<Image>(); v.flash.raycastTarget = false;
                cells[j] = v;
                HudBuildCell(j, root, v);
            }
            HudBuildBoard();
        }

        void BuildHeroes()
        {
            var gt = Tuning<HeroesGameTuning>.I;
            for (int i = 0; i < N; i++)
            {
                var v = new HeroView(); float x = BoardX + i * CellPitch + 4;
                v.baseCol = Color.Lerp(cols[i], gt.cardDarkMix, gt.cardDarkAmount);
                var card = Box(play, "Hero" + i, x, gt.cardY, 192, 470, v.baseCol);
                v.bg = card.GetComponent<Image>(); v.bg.raycastTarget = false; v.basePos = card.anchoredPosition;
                card.pivot = new Vector2(0.5f, 0.5f); card.anchoredPosition = v.basePos = v.basePos + new Vector2(96, 235);
                var pt = Box(card, "Portrait", 0, 90, 192, 192, Color.white); v.portrait = pt.GetComponent<Image>();
                v.portrait.preserveAspect = true; v.portrait.raycastTarget = false; v.portrait.color = Color.white;
                var gl = Box(card, "Glow", -30, -30, 252, 530, Color.white); v.glow = gl.GetComponent<Image>(); v.glow.raycastTarget = false;
                v.glow.sprite = Heroes.VFX.FxTex.Get(Heroes.VFX.FxShape.Glow); v.glow.material = Heroes.VFX.FxMat.Add(2f); v.glow.color = new Color(0, 0, 0, 0);
                var stripImg = Box(card, "Strip", 0, 456, 192, 14, cols[i]).GetComponent<Image>();
                v.name = MakeText(card, "Name", 4, 390, 184, 60, gt.nameFont, TextAlignmentOptions.Center, Color.white); v.name.fontStyle = FontStyles.Bold;
                v.name.textWrappingMode = TextWrappingModes.Normal; v.name.enableAutoSizing = true; v.name.fontSizeMin = gt.nameFontMin; v.name.fontSizeMax = gt.nameFontMax;
                v.ghostBar = MakeBar(card, "HpGhost", 12, 340, 168, 30, gt.hpGhostBack, gt.hpGhostFill);
                v.hpBar = MakeBar(card, "Hp", 12, 340, 168, 30, new Color(0, 0, 0, 0), gt.hpFill);
                v.hp = MakeText(card, "HpT", 12, 340, 168, 30, gt.hpLabelFont, TextAlignmentOptions.Center, Color.white);
                v.chBar = MakeBar(card, "Ch", 12, 280, 168, 30, gt.chargeBack, cols[i]);
                v.charge = MakeText(card, "ChT", 12, 280, 168, 30, gt.hpLabelFont, TextAlignmentOptions.Center, Color.white);
                v.shield = MakeText(card, "Shield", 4, 220, 184, 44, gt.shieldTextFont, TextAlignmentOptions.Center, gt.shieldTextColour);
                v.state = MakeText(card, "State", 4, 150, 184, 60, gt.stateTextFont, TextAlignmentOptions.Center, gt.stateTextColour); v.state.fontStyle = FontStyles.Bold;
                v.ability = MakeText(card, "Ability", 4, 20, 184, 100, gt.abilityFont, TextAlignmentOptions.Center, gt.abilityTextColour);
                v.ability.textWrappingMode = TextWrappingModes.Normal;
                HudBuildHero(i, card, v); heroHud[i].strip = stripImg;
                var fl = Box(card, "Flash", 0, 0, 192, 470, Color.white); v.flash = fl.GetComponent<Image>(); v.flash.raycastTarget = false; v.flash.color = new Color(1, 1, 1, 0);
                // the hp number and its dark edge go on top of the card, above the lagging bar, the fill flash and the card flash
                v.hpEdge = new TextEdge(v.hp, gt.hpEdge, gt.hpEdgeColour);
                v.hpEdge.root.SetAsLastSibling(); v.hp.rectTransform.SetAsLastSibling();
                heroes[i] = v;
            }
        }

        void BuildBanner()
        {
            var gt = Tuning<HeroesGameTuning>.I;
            var b = Box(play, "Banner", gt.bannerPos.x, gt.bannerPos.y, gt.bannerSize.x, gt.bannerSize.y, Color.black);
            bannerBg = b.GetComponent<Image>(); bannerBg.raycastTarget = false;
            bannerText = MakeText(b, "T", 20, 0, gt.bannerSize.x - 40, gt.bannerSize.y, gt.bannerFont, TextAlignmentOptions.Center, Color.white); bannerText.fontStyle = FontStyles.Bold;
            bannerText.enableAutoSizing = true; bannerText.fontSizeMin = gt.bannerFontMin; bannerText.fontSizeMax = gt.bannerFont; bannerText.textWrappingMode = TextWrappingModes.Normal;
            b.gameObject.SetActive(false);
        }

        void BuildOffer()
        {
            var gt = Tuning<HeroesGameTuning>.I;
            offerPanel = Box(play, "Offer", 40, 780, 1000, 640, gt.offerPanel);
            offerPanel.pivot = new Vector2(0.5f, 0.5f); offerPanel.anchoredPosition = new Vector2(40 + 500, 780 + 320);   // centre pivot so the pop grows from the middle
            var t = MakeText(offerPanel, "Title", 0, 560, 1000, 80, 52, TextAlignmentOptions.Center, Color.white); t.text = "Boost: pick one";
            offerWhy = MakeText(offerPanel, "Why", 40, 470, 920, 60, 34, TextAlignmentOptions.Center, gt.offerWhyColour);
            for (int i = 0; i < 2; i++)
            {
                int idx = i; float ignoreFor = gt.offerIgnoreSeconds;
                var bt = Box(offerPanel, "Opt" + i, 60 + i * 480, 80, 440, 420, gt.offerButton);
                var btn = bt.gameObject.AddComponent<Button>(); btn.targetGraphic = bt.GetComponent<Image>();
                bt.pivot = new Vector2(0.5f, 0.5f); bt.anchoredPosition += new Vector2(220, 210); UiPress.On(btn);   // centre pivot so the press sinks in place
                btn.onClick.AddListener(() => { if (g != null && g.offer != null && Time.unscaledTime - offerOpenAt >= ignoreFor) Rules.PickBoost(g, idx); });   // HTML: clicks inside 500 ms of opening are ignored
                offerLabels[i] = MakeText(bt, "L", 20, 20, 400, 380, gt.offerLabelFont, TextAlignmentOptions.Center, Color.white);
                offerLabels[i].textWrappingMode = TextWrappingModes.Normal; offerLabels[i].raycastTarget = false;
            }
            offerPanel.gameObject.SetActive(false);
        }

        void BuildEnd()
        {
            var gt = Tuning<HeroesGameTuning>.I;
            endPanel = Box(play, "End", 140, 1000, 800, 500, gt.endPanel);
            endTitle = MakeText(endPanel, "Title", 0, 300, 800, 120, gt.endTitleFont, TextAlignmentOptions.Center, Color.white); endTitle.fontStyle = FontStyles.Bold;
            var bt = Box(endPanel, "Restart", 200, 80, 400, 150, gt.restartButton);
            var btn = bt.gameObject.AddComponent<Button>(); btn.targetGraphic = bt.GetComponent<Image>();
            btn.onClick.AddListener(StartGame);
            bt.pivot = new Vector2(0.5f, 0.5f); bt.anchoredPosition += new Vector2(200, 75); UiPress.On(btn);
            var l = MakeText(bt, "L", 0, 0, 400, 150, gt.restartFont, TextAlignmentOptions.Center, Color.white); l.text = "Restart"; l.raycastTarget = false;
            endPanel.gameObject.SetActive(false);
        }

        /// <summary>
        /// A dark edge of a true pixel width round a label: eight copies of it at offsets of that width, drawn just under it.
        /// A TMP SDF outline stays thin at small sizes; copies do not. Sync copies the text, size, position and scale, so
        /// call it each frame after the label is written and moved.
        /// </summary>
        sealed class TextEdge
        {
            static readonly Vector2[] Offs = { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1), new Vector2(-0.7071f, -0.7071f), new Vector2(0.7071f, -0.7071f), new Vector2(-0.7071f, 0.7071f), new Vector2(0.7071f, 0.7071f) };
            readonly TextMeshProUGUI src; readonly TextMeshProUGUI[] copy;
            public readonly RectTransform root;
            public float width; public Color colour;

            public TextEdge(TextMeshProUGUI src, float width, Color colour)
            {
                this.src = src; this.width = width; this.colour = colour;
                var srt = src.rectTransform;
                var go = new GameObject(src.name + "Edge", typeof(RectTransform));
                root = (RectTransform)go.transform; root.SetParent(srt.parent, false);
                root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.pivot = Vector2.zero; root.offsetMin = root.offsetMax = Vector2.zero;
                root.SetSiblingIndex(srt.GetSiblingIndex());   // takes the label's place, so the label sits just above it
                copy = new TextMeshProUGUI[Offs.Length];
                for (int i = 0; i < Offs.Length; i++)
                {
                    var t = MakeText(root, "E" + i, 0, 0, srt.sizeDelta.x, srt.sizeDelta.y, src.fontSize, src.alignment, colour);
                    if (src.font != null) t.font = src.font;
                    copy[i] = t;
                }
                Sync();
            }

            public void Sync()
            {
                var srt = src.rectTransform;
                bool on = width > 0 && src.enabled && src.gameObject.activeSelf && !string.IsNullOrEmpty(src.text);
                if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
                if (!on) return;
                var c = colour; c.a *= src.color.a;
                for (int i = 0; i < copy.Length; i++)
                {
                    var t = copy[i];
                    if (t.text != src.text) t.text = src.text;
                    t.fontStyle = src.fontStyle; t.alignment = src.alignment; t.textWrappingMode = src.textWrappingMode;
                    t.enableAutoSizing = src.enableAutoSizing; t.fontSizeMin = src.fontSizeMin; t.fontSizeMax = src.fontSizeMax;
                    if (!src.enableAutoSizing) t.fontSize = src.fontSize;
                    t.color = c;
                    var r = t.rectTransform;
                    r.anchorMin = srt.anchorMin; r.anchorMax = srt.anchorMax; r.pivot = srt.pivot; r.sizeDelta = srt.sizeDelta;
                    r.anchoredPosition = srt.anchoredPosition + Offs[i] * width;
                    r.localScale = srt.localScale; r.localRotation = srt.localRotation;
                }
            }
        }

        /// <summary>Sets a TMP outline. It makes a material instance, which fails on a text that is not live yet; returns false then, so the caller tries again next frame.</summary>
        static bool TextOutline(TMP_Text t, float w, Color c)
        {
            if (t == null || !t.gameObject.activeInHierarchy) return false;
            if (t.font == null && TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
            if (t.font == null || t.fontSharedMaterial == null) return false;
            t.outlineWidth = w; t.outlineColor = c;
            return true;
        }

        // Rect with its origin at the parent's bottom-left corner.
        static RectTransform Box(Transform parent, string name, float x, float y, float w, float h, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            go.GetComponent<Image>().color = c;
            return rt;
        }

        static TextMeshProUGUI MakeText(Transform parent, string name, float x, float y, float w, float h, float size, TextAlignmentOptions al, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.fontSize = size; t.alignment = al; t.color = c; t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        static Bar MakeBar(Transform parent, string name, float x, float y, float w, float h, Color back, Color front)
        {
            var bg = Box(parent, name, x, y, w, h, back); bg.GetComponent<Image>().raycastTarget = false;
            var fill = Box(bg, "Fill", 0, 0, 0, 0, front); fill.GetComponent<Image>().raycastTarget = false;
            fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.offsetMin = fill.offsetMax = Vector2.zero;
            return new Bar { fill = fill };
        }
    }
}
