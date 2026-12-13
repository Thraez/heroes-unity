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
        RectTransform marker; Image[] corners; TextMeshProUGUI chip;
        // mega ring
        RectTransform megaRoot; Image breakRing; Image[] dots; TextMeshProUGUI megaName; bool megaWas;

        public BossStage(HeroesFx fx) { this.fx = fx; }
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
            if (kind == "piece") { View.Key(new BossPose { dy = 12 }, 0.1f, 0.05f, 0.2f); return 0.2f; }
            return View.Attack(kind, target, sweep, mega);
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
            int tg = Rules.BossTarget(G);
            bool sweepy = b.Kind == "sweep" || b.Kind == "frost" || b.Kind == "drain" || (b.Kind == "mega" && b.D.Mega.Kind == "sweep");
            bool locked = b.Timer <= 1;
            View.Telegraph(b.Kind, tg, locked && live);
            UpdateMarker(live && b.Kind != "piece", tg, sweepy, locked, b);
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
            corners = new Image[8];
            for (int i = 0; i < 8; i++)
            {
                var c = new GameObject("c", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)c.transform; rt.SetParent(marker, false);
                corners[i] = c.GetComponent<Image>(); corners[i].material = FxMat.Add(2f); corners[i].raycastTarget = false;
            }
            var t = new GameObject("chip", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.rectTransform.SetParent(marker, false); t.rectTransform.sizeDelta = new Vector2(400, 50);
            t.fontSize = 30; t.alignment = TextAlignmentOptions.Center; t.fontStyle = FontStyles.Bold; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
            DamageNumbers.Outline(t, 0.2f, Color.black);
            chip = t;
        }

        void UpdateMarker(bool on, int tg, bool sweepy, bool locked, BossState b)
        {
            marker.gameObject.SetActive(on && (sweepy || (tg >= 0 && tg < 5)));
            if (!marker.gameObject.activeSelf) return;
            Vector2 c = sweepy ? new Vector2(540, 325) : HeroesFx.Card(tg);
            Vector2 half = sweepy ? new Vector2(505, 245) : new Vector2(105, 245);
            float pulse = locked ? 1 + 0.03f * Mathf.Sin(HeroesFx.Now * Mathf.PI * 6) : 1;
            float inset = locked ? -8 : 0;
            marker.anchoredPosition = Vector2.Lerp(marker.anchoredPosition == Vector2.zero ? c : marker.anchoredPosition, c, 0.35f);
            marker.localScale = Vector3.one * pulse;
            var col = Fx.Hdr(View.pal.accent, locked ? 1f : 0.4f);
            float arm = 46, th = locked ? 8 : 5;
            for (int k = 0; k < 4; k++)
            {
                float sx = (k & 1) == 0 ? -1 : 1, sy = (k & 2) == 0 ? -1 : 1;
                var corner = new Vector2(sx * (half.x + inset), sy * (half.y + inset));
                var h = corners[k * 2].rectTransform; var v = corners[k * 2 + 1].rectTransform;
                h.sizeDelta = new Vector2(arm, th); h.anchoredPosition = corner + new Vector2(-sx * arm / 2, 0);
                v.sizeDelta = new Vector2(th, arm); v.anchoredPosition = corner + new Vector2(0, -sy * arm / 2);
                corners[k * 2].color = col; corners[k * 2 + 1].color = col;
            }
            string kind = b.Kind == "mega" ? b.D.Mega.Name : char.ToUpperInvariant(b.Kind[0]) + b.Kind.Substring(1);
            chip.text = (locked ? "NEXT  " : "") + kind.ToUpperInvariant();
            chip.color = locked ? Color.Lerp(View.pal.accent, Color.white, 0.5f) : new Color(1, 1, 1, 0.6f);
            // under the card: above it sits the next-gem preview pill
            chip.rectTransform.anchoredPosition = new Vector2(0, -(half.y + 30));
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
