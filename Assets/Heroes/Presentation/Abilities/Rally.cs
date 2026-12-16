using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// rally (Moss Tender, Rally). Everything before the hit runs on the cutscene timeline, so it is the same picture in
    /// the fast and the full cutscene. There is one watering can: the one she holds.
    /// Pour (0.62 to 0.89): from its spout one arc of water runs to every other standing hero on a true parabola, a painted
    /// wave head with drops close behind it on the same line, and lands on the charge bar in one small crown of water. A bud leaves with them for the boss.
    /// Impact (0.9): a light Grove hit (one painted mark, S2, H1) with leaves. Each other hero gets a "+N", a flower opening
    /// behind the figure, and its charge bar fills with a lime glow riding the running edge: drawn inside the HUD's own bar,
    /// under its text, the new part is held dark and a lime fill with a pale glint runs into it from the old level, then
    /// fades into the hero colour the HUD already shows. A hero this made ready gets a gold frame.
    /// Reduced motion: the paths show as lines and the splashes fade in; nothing flies.
    /// </summary>
    public sealed class Rally : AbilityFx
    {
        public override string Kind => "rally";
        readonly List<int> others = new List<int>();
        readonly double[] before = new double[5];
        readonly List<(float t, Vector2 at, string key)> landings = new List<(float, Vector2, string)>();
        /// <summary>Z rotation that turns a teardrop (tip up) so its tip trails a motion along <paramref name="d"/>.</summary>
        static float Trail(Vector2 d) => d.sqrMagnitude < 1e-6f ? 0 : Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg;
        int Order(CineShot s, int k) => Mathf.Max(0, Mathf.Abs(k - s.slot) - 1);

        public override void Begin(CineShot s)
        {
            var u = Tuning<RallyTuning>.I;
            var g = s.G;
            for (int i = 0; i < g.team.Length; i++)
            {
                if (i < before.Length) before[i] = g.team[i].Charge;
                if (i != s.slot && KindsBKit.Standing(g, i)) others.Add(i);
            }
        }

        /// <summary>The pour, from the spout of the can her figure in the row holds: drops to every other hero and a bud of water and leaf to the boss.</summary>
        void Pour(CineShot s, RallyTuning u)
        {
            var from = s.Launch;
            BandShot.ToBoss(s, Tuning<BandShotTuning>.I.moss);
            foreach (int k in others)
                if (s.Calm)
                {
                    var to = HeroesFx.Card(k) + KindsBKit.ChargeBar + u.landOffset;
                    KindsBKit.PathLine(s, from, to, u.lime, u.pourStart, 0.88f, Tuning<BandShotTuning>.I.calmLine * 0.6f);
                    landings.Add((0.86f, to, "land" + k));
                }
                else BuildStream(s, u, k, from);
        }

        /// <summary>One hero's water: a painted stream head and its drops, one close behind the other on one parabola from the
        /// spout down to the charge bar, so it reads as a single arc. A hero further off gets a higher one.</summary>
        void BuildStream(CineShot s, RallyTuning u, int k, Vector2 p0)
        {
            var top = HeroesFx.CardTop(k);
            float lag = Order(s, k) * u.cardLag, apex = Mathf.Max(p0.y, top.y) + u.arcRise.x + u.arcRise.y * Order(s, k);
            var p2 = HeroesFx.Card(k) + KindsBKit.ChargeBar + u.landOffset;
            for (int q = u.dropsPerCard - 1; q >= 0; q--)   // last first, so the head lies on top
            {
                float t0 = u.pourStart + lag + q * u.dropGap;
                Drop(s, u, p0, p2, apex, t0, t0 + u.dropTravel, Mathf.Lerp(u.dropSize.y, u.dropSize.x, q / Mathf.Max(1f, u.dropsPerCard - 1f)));
            }
            StreamHead(s, u, p0, p2, apex, u.pourStart + lag, u.pourStart + lag + u.dropTravel);
            landings.Add((u.pourStart + lag + u.dropTravel, p2, "land" + k));
        }

        /// <summary>The painted wave (crest to the right) that leads an arc of water, turned along the path and never upside down.</summary>
        static void StreamHead(CineShot s, RallyTuning u, Vector2 p0, Vector2 p2, float apex, float t0, float t1)
        {
            var sp = FxArt.Pick("tide-stream"); if (sp == null) return;
            float r0 = Mathf.Sqrt(Mathf.Max(1f, apex - p0.y)), r2 = Mathf.Sqrt(Mathf.Max(1f, apex - p2.y)), a = r0 / (r0 + r2), kk = (apex - p0.y) / (a * a);
            float flip = p2.x < p0.x ? -1 : 1;
            var head = s.Own(s.S.Sprite(FxLayer.Impact, sp, p0, new Vector2(u.streamWidth, u.streamWidth / FxArt.Aspect("tide-stream")), new Color(1, 1, 1, 0), FxMat.Alpha(), 8f, (x, p) =>
            {
                float w = Ease.Win(s.t, t0, t1); bool on = s.t >= t0 && s.t < t1;
                x.rt.anchoredPosition = new Vector2(Mathf.Lerp(p0.x, p2.x, w), apex - kk * (w - a) * (w - a));
                x.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-2 * kk * (w - a), p2.x - p0.x) * Mathf.Rad2Deg);
                x.rt.localScale = new Vector3(1, flip, 1) * (0.5f + 0.5f * Ease.OutCubic(w * 4));
                x.img.color = new Color(1, 1, 1, on ? Mathf.Clamp01(w * 10) : 0);
            }, 0, true));
            head.rt.pivot = new Vector2(0.85f, 0.5f);   // the crest is on the path, the tail runs back over the drops
        }

        /// <summary>
        /// A drop thrown from <paramref name="p0"/> to <paramref name="p2"/> on a true parabola (steady sideways speed, one
        /// gravity) whose top is at canvas y <paramref name="apex"/>, on the timeline from <paramref name="t0"/> to
        /// <paramref name="t1"/> and hidden outside it. A darker drop a rim wider sits behind the lime one.
        /// </summary>
        void Drop(CineShot s, RallyTuning u, Vector2 p0, Vector2 p2, float apex, float t0, float t1, float size)
        {
            // y(w) = apex - kk (w - a)^2 passes p0 at w 0 and p2 at w 1 when a = r0 / (r0 + r2), r = sqrt(height under apex)
            float r0 = Mathf.Sqrt(Mathf.Max(1f, apex - p0.y)), r2 = Mathf.Sqrt(Mathf.Max(1f, apex - p2.y));
            float a = r0 / (r0 + r2), kk = (apex - p0.y) / (a * a);
            var paint = FxArt.Pick("tide-drop", Mathf.RoundToInt(t0 * 100) % 4);
            if (paint != null)
            {
                float big = size * 2.2f;
                s.Own(s.S.Sprite(FxLayer.Impact, paint, p0, Vector2.one * big, new Color(1, 1, 1, 0), FxMat.Alpha(1f), 8f, (x, p) =>
                {
                    float w = Ease.Win(s.t, t0, t1); bool on = s.t >= t0 && s.t < t1;
                    x.rt.anchoredPosition = new Vector2(Mathf.Lerp(p0.x, p2.x, w), apex - kk * (w - a) * (w - a));
                    x.rt.localRotation = Quaternion.Euler(0, 0, Trail(new Vector2(p2.x - p0.x, -2 * kk * (w - a))));
                    x.img.color = new Color(1, 1, 1, on ? Mathf.Clamp01(w * 10) : 0);
                }, 0, true));
                return;
            }
            var rimSize = Vector2.one * (size + 2 * u.dropRimWidth);
            var it = s.Own(s.S.Sprite(FxLayer.Impact, RallySig.Drop, p0, rimSize, Fx.Hdr(u.dropRim, 0), FxMat.Alpha(1f), 8f, null, 0, true));
            var body = RallySig.Part(it.rt, RallySig.Drop, Vector2.zero, new Vector2(size, size), Fx.Hdr(u.lime, 0), FxMat.Alpha(1f));
            var shine = RallySig.Part(it.rt, RallySig.DropShine, Vector2.zero, new Vector2(size, size), Fx.Hdr(u.dropShine, 0), FxMat.Alpha(1f));
            it.tick = (x, p) =>
            {
                float w = Ease.Win(s.t, t0, t1);
                bool on = s.t >= t0 && s.t < t1;
                if (!on) { x.img.color = Fx.Hdr(u.dropRim, 0); body.color = Fx.Hdr(u.lime, 0); shine.color = Fx.Hdr(u.dropShine, 0); return; }
                x.rt.anchoredPosition = new Vector2(Mathf.Lerp(p0.x, p2.x, w), apex - kk * (w - a) * (w - a));
                x.rt.localRotation = Quaternion.Euler(0, 0, Trail(new Vector2(p2.x - p0.x, -2 * kk * (w - a))));
                float pop = 0.6f + 0.4f * Ease.OutCubic(Ease.Win(w, 0, 0.15f));
                x.rt.localScale = Vector3.one * pop;
                x.img.color = Fx.Hdr(u.dropRim, u.dropAlpha);
                body.color = Fx.Hdr(u.lime, u.dropAlpha);
                shine.color = Fx.Hdr(u.dropShine, u.dropShineAlpha);
            };
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<RallyTuning>.I;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.shade, s.Win(0.12f, 0.45f));
            if (!s.impacted && s.At(Mathf.Max(0.62f, u.pourStart), "pour")) Pour(s, u);
            foreach (var l in landings)
                if (s.At(l.t, l.key)) Splash(s.S, u, l.at);
        }

        /// <summary>A small crown of droplets thrown upward where a drop lands (the card name sits just below). Real time.</summary>
        static void Splash(FxStage S, RallyTuning u, Vector2 at)
        {
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, Vector2.one * u.landGlowSize, Fx.Hdr(u.lime, 0), FxMat.Alpha(), Mathf.Max(0.05f, u.landGlowLife), (it, p) =>
                it.img.color = Fx.Hdr(u.lime, u.landGlowAlpha * Ease.Bump(p, 0.2f)), 0, true);
            var crown = FxArt.Pick("tide-splash", 0);
            if (crown != null)
                S.Sprite(FxLayer.Impact, crown, at + new Vector2(0, 14), Vector2.one * 110, new Color(1, 1, 1, 0), FxMat.Alpha(), 0.35f, (it, p) =>
                {
                    it.rt.localScale = Vector3.one * (0.5f + 0.5f * Ease.OutCubic(p * 2));
                    it.img.color = new Color(1, 1, 1, 1 - Ease.InQuad(p));
                }, 0, true);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<RallyTuning>.I;
            var S = s.S;
            // the boss: a light Grove hit, a crown of lime drops and leaves
            var at = s.Boss;
            BandShot.Mark(s, Tuning<BandShotTuning>.I.moss, HeroHits.Looks.moss);
            S.Shake(2, Vector2.up); S.HitStop(1); S.PostPulse(0.5f);
            if (!ElementFx.Live(ElementFx.Leaf)) S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, Vector2.one * u.splashGlowSize, Fx.Hdr(u.limeDeep, 0), FxMat.Alpha(1f), u.splashGlowLife, (it, p) =>
            {
                float k = Ease.Bump(p, 0.2f);
                it.rt.sizeDelta = Vector2.one * u.splashGlowSize * (0.7f + 0.3f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(u.limeDeep, u.splashGlowAlpha * k);
            }, 0, true);
            var lv = Fx.Sparks(u.leaf, u.limeDeep); lv.shape = FxShape.Leaf; lv.stretch = false; lv.additive = false; lv.intensity = 1f;
            lv.count = u.bossLeaves; lv.angle = 90; lv.arc = 200; lv.speedMin = 250; lv.speedMax = 600; lv.gravity = 900; lv.spin = 540; lv.sizeMin = 18; lv.sizeMax = 30;
            if (!HeroHits.Has(HeroHits.Looks.moss)) Fx.Emit(FxLayer.Impact, at, s.Ruled(lv.Art("grove-leaf", 1f, 1.7f)));   // the swirl is made of leaves, and throws flowers

            // every other card: its bar filling and the gain number
            var g = s.G;
            foreach (int k in others)
            {
                float d = Order(s, k) * u.sproutStep;
                var h = g.team[k];
                double need = h.Need > 0 ? h.Need : 1;
                float was = Mathf.Clamp01((float)(before[k] / need)), now = Mathf.Clamp01((float)(h.Charge / need));
                if (now - was > 0.005f) Fill(s, u, k, was, now, d);
                int gain = Mathf.RoundToInt((float)(h.Charge - before[k]));
                if (gain > 0)
                    s.fx.Numbers.Pop("+" + gain, HeroesFx.Card(k) + new Vector2(0, -49), u.gainColour, u.gainSize, 0.9f, 90, 1.6f, FxLayer.Numbers, d + u.fillRun * 0.5f, outline: u.gainOutline);
                s.fx.CardGlow(k, u.cardGlow);
                if (!HeroHits.Behind(HeroHits.Looks.mossWatered, s.fx, k, d, k % 2 == 1)) BandShot.Open(s.fx, k, "grove-bloom", 3, 210, d, s.Calm);   // leaves turn behind each watered hero
                if (h.Charge >= h.Need && before[k] < h.Need)
                    KindsBKit.CardFrame(k, u.gold, u.readyFrameLife, u.readyFrameIntensity, 8, d + u.fillRun);
            }
        }

        /// <summary>
        /// Card k's charge bar filling from <paramref name="was"/> to <paramref name="now"/> (shares of the bar). The HUD
        /// already shows the new level, so the new part is held dark and a lime fill runs into it with a pale glint at its
        /// edge, then the lime fades into the hero colour under it. Everything is parented inside the HUD's own bar ("Ch"
        /// under the card), after its fill and before its text, so the numbers and READY stay on top; anchors in shares of
        /// the bar, so it follows any card pop. With no bar found it falls back to a 168 x 30 box on the effect layer.
        /// </summary>
        static void Fill(CineShot s, RallyTuning u, int k, float was, float now, float delay)
        {
            var S = s.S;
            var back = Tuning<HeroesGameTuning>.I.chargeBack; back.a = 1;
            float life = u.fillRun + u.fillHold + u.fillFade;
            var grp = S.Group(FxLayer.Impact, HeroesFx.Card(k) + KindsBKit.ChargeBar, life, null, delay, true);
            grp.rt.sizeDelta = new Vector2(168, 30);
            var card = s.fx.CardRect(k);
            var bar = card != null ? card.Find("Ch") as RectTransform : null;
            if (bar != null)
            {
                var old = bar.Find("RallyFill"); if (old != null) Object.Destroy(old.gameObject);
                grp.go.name = "RallyFill";
                grp.rt.SetParent(bar, false);
                grp.rt.SetAsLastSibling();
                grp.rt.anchorMin = Vector2.zero; grp.rt.anchorMax = Vector2.one; grp.rt.pivot = new Vector2(0.5f, 0.5f);
                grp.rt.offsetMin = grp.rt.offsetMax = Vector2.zero;
                grp.rt.localRotation = Quaternion.identity; grp.rt.localScale = Vector3.one;
            }
            Image Span(Color c)
            {
                var img = RallySig.Part(grp.rt, null, Vector2.zero, Vector2.zero, c, FxMat.Alpha(1f));
                var r = img.rectTransform; r.anchorMin = new Vector2(was, 0); r.anchorMax = new Vector2(was, 1); r.offsetMin = r.offsetMax = Vector2.zero;
                return img;
            }
            var mask = Span(back);
            var fill = Span(Fx.Hdr(u.lime, 0));
            var glint = RallySig.Part(grp.rt, FxTex.Get(FxShape.Glow), Vector2.zero, u.barGlintSize, Fx.Hdr(u.barGlint, 0), FxMat.Alpha(1f));
            var gr = glint.rectTransform; gr.anchorMin = gr.anchorMax = new Vector2(was, 0.5f);
            var gc = HeroesFx.Card(k) + KindsBKit.ChargeBar;
            float glowLife = u.fillRun + Mathf.Max(0.05f, u.fillGlowFade);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), gc, u.fillGlowSize, Fx.Hdr(u.lime, 0), FxMat.Alpha(1f), glowLife, (it, p) =>
            {
                float a = it.age;
                float x = Mathf.Lerp(was, now, Ease.OutCubic(Ease.Win(a, 0, u.fillRun)));
                it.rt.anchoredPosition = new Vector2(gc.x - 84f + x * 168f, gc.y);
                it.img.color = Fx.Hdr(u.lime, u.fillGlowAlpha * (1 - Ease.Win(a, u.fillRun, glowLife)));
            }, delay, true);
            grp.tick = (it, p) =>
            {
                float a = it.age;
                float run = Ease.OutCubic(Ease.Win(a, 0, u.fillRun));
                float x = Mathf.Lerp(was, now, run);
                mask.rectTransform.anchorMin = new Vector2(x, 0); mask.rectTransform.anchorMax = new Vector2(now, 1);
                mask.color = run < 1 ? back : Fx.Hdr(back, 0);
                fill.rectTransform.anchorMax = new Vector2(x, 1);
                fill.color = Fx.Hdr(u.lime, u.fillAlpha * (1 - Ease.Win(a, u.fillRun + u.fillHold, life)));
                gr.anchorMin = gr.anchorMax = new Vector2(x, 0.5f); gr.anchoredPosition = Vector2.zero;
                glint.color = Fx.Hdr(u.barGlint, u.barGlintAlpha * Ease.Win(a, 0, 0.04f) * (1 - Ease.Win(a, u.fillRun - 0.04f, u.fillRun + 0.06f)));
            };
        }

        public override float ResultShotDelay => 0.2f;
    }
}
