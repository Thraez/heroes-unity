using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// ban (Wren Gloamweaver, Eclipse). Storyboard section 5, FAST column: a dark thread is drawn down out of the sky to
    /// her hand; at the cut a pale corona opens over the boss and a black moon slides across it, reaching totality on
    /// the impact with a diamond-ring flare, IF 1 in plum, S4, H2. Result: a dark thread ribbon snaps taut along the
    /// board's top edge carrying the banned colour's gem, struck through, so the player sees which colour stopped
    /// falling. No ban (the extra is absent): the eclipse and hit play alone.
    /// </summary>
    public sealed class Ban : AbilityFx
    {
        public override string Kind => "ban";
        static readonly Color Corona = new Color(1f, 0.9f, 0.75f);
        static readonly Color Dusk = new Color(0.6f, 0.4f, 1f);
        static readonly Color Moon = new Color(0.03f, 0.015f, 0.05f);
        static readonly Vector2 Hand = new Vector2(60, 240);
        const float Edge = 1612;   // just above the board's top row
        Vector2 Sky(CineShot s) => s.Boss + new Vector2(0, 40);

        public override void Begin(CineShot s)
        {
            if (s.charImg == null) return;
            var host = s.charImg;
            // the thread: a thin dark-violet line pulled down from above the band to her hand
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Square), Vector2.zero, Vector2.one, Fx.Hdr(Dusk, 0), FxMat.Add(2.2f), 9f, (it, p) =>
            {
                if (host == null) return;
                var hand = s.ToPlay(host, Hand);
                float k = Ease.OutCubic(s.Win(0.15f, 0.5f));
                float fade = 1 - s.Win(0.58f, 0.64f);
                float len = 900 * k;
                it.rt.pivot = new Vector2(0.5f, 0);
                it.rt.anchoredPosition = hand;
                it.rt.localRotation = Quaternion.Euler(0, 0, 8 * Mathf.Sin(s.t * 9f));
                it.rt.sizeDelta = new Vector2(6, len);
                it.img.color = Fx.Hdr(Dusk, fade);
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 10, Fx.Hdr(Dusk, 0), FxMat.Add(2.4f), 9f, (it, p) =>
            {
                if (host == null) return;
                float k = s.Win(0.2f, 0.5f) * (1 - s.Win(0.58f, 0.64f));
                it.rt.anchoredPosition = s.ToPlay(host, Hand);
                it.rt.sizeDelta = Vector2.one * (100 + 160 * k);
                it.img.color = Fx.Hdr(Dusk, k);
            }, 0, true));
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Dusk * 0.3f, s.Win(0.15f, 0.5f));
            if (s.At(0.62f, "eclipse"))
            {
                var sky = Sky(s);
                var from = s.CardTop + new Vector2(0, 20);
                Fx.Glow(FxLayer.Impact, from, Dusk, 240, 0.18f, 3f);
                // the corona: a pale disc and a thin ring that open over the boss
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), sky, Vector2.one * 10, Fx.Hdr(Corona, 0), FxMat.Add(2.4f), 9f, (it, p) =>
                {
                    float k = Ease.OutCubic(s.Win(0.62f, 0.78f));
                    float tot = s.impacted ? Ease.Bump(Ease.Win(s.SinceImpact, 0, 0.3f), 0.15f) : 0;
                    float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, 0.2f, 0.42f) : 1;
                    it.rt.sizeDelta = Vector2.one * (560 * k + 260 * tot);
                    it.img.color = Fx.Hdr(Corona, (0.7f * k + 0.3f * tot) * fade);
                }, 0, true));
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.RingThin), sky, Vector2.one * 10, Fx.Hdr(Corona, 0), FxMat.Add(3f), 9f, (it, p) =>
                {
                    float k = Ease.OutCubic(s.Win(0.62f, 0.78f));
                    float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, 0.2f, 0.42f) : 1;
                    it.rt.sizeDelta = Vector2.one * 300 * k;
                    it.img.color = Fx.Hdr(Corona, k * fade);
                }, 0, true));
                // the moon: a black disc that slides across and covers the corona exactly at impact
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Dot), sky, Vector2.one * 290, new Color(Moon.r, Moon.g, Moon.b, 0), FxMat.Alpha(), 9f, (it, p) =>
                {
                    float u = Ease.OutCubic(s.Win(0.64f, 0.9f));
                    it.rt.anchoredPosition = sky + new Vector2(Mathf.Lerp(-360, 0, u), Mathf.Lerp(90, 0, u));
                    float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, 0.25f, 0.42f) : 1;
                    it.img.color = new Color(Moon.r, Moon.g, Moon.b, Mathf.Min(1, s.Win(0.64f, 0.7f) * 1.5f) * fade);
                }, 0, true));
                s.S.Shake(1);
            }
        }

        // held marks fade over the last frames of the shot instead of popping off when it is cut at t 1.35
        static FxItem Held(CineShot s, FxItem it)
        {
            if (it == null) return null;
            var inner = it.tick;
            it.tick = (x, p) => { inner?.Invoke(x, p); float k = 1 - s.Win(1.26f, 1.34f); if (k < 1) { var c = x.img.color; c.a *= k; x.img.color = c; } };
            return it;
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var at = s.Boss; var sky = Sky(s);
            Fx.ImpactFrame(s.shadow, at, Dusk, s.BossTargets, 1, kit: true);
            s.S.Shake(4, Vector2.down);
            s.S.HitStop(2);
            s.S.Punch(at, 0.7f);
            s.S.PostPulse(0.8f);

            // totality: the diamond ring flare on the moon's edge, and a ring of shadow rolling out
            var diamond = sky + new Vector2(105, 95);
            Fx.Glow(FxLayer.Impact, diamond, Corona, 300, 0.3f, 4f, 0, 0.1f);
            s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Star), diamond, Vector2.one * 10, Fx.Hdr(Corona, 0), FxMat.Add(4.5f), 0.36f, (it, p) =>
            {
                float k = Ease.Bump(p, 0.12f);
                it.rt.sizeDelta = Vector2.one * 340 * k;
                it.rt.localRotation = Quaternion.Euler(0, 0, 15 + p * 40);
                it.img.color = Fx.Hdr(Corona, k);
            }, 0, true)));
            Fx.Ring(FxLayer.Impact, sky, Dusk, 150, 520, 0.4f, 2.6f);
            Fx.Ring(FxLayer.Impact, at, Corona, 40, 320, 0.3f, 3f, true, 0.04f);
            var motes = Fx.Embers(Dusk, Corona); motes.count = 20; motes.radius = 160; motes.gravity = 120; motes.lifeMin = 0.4f; motes.lifeMax = 0.7f;
            Fx.Emit(FxLayer.Impact, at, motes);

            // result: the ribbon across the board's top edge with the banned gem struck through
            if (!sp.Has("ban")) { Fx.Flash(Dusk, 0.2f); return; }
            int c = Mathf.Clamp(sp.Int("ban"), 0, 4);
            var core = HeroesPalette.Core(c); var glow = HeroesPalette.Glow(c);
            var mid = new Vector2(540, Edge);
            s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), mid, new Vector2(10, 22), new Color(Moon.r, Moon.g, Moon.b, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float k = Ease.OutBack(Ease.Win(s.SinceImpact, 0.04f, 0.16f), 1.4f);
                float sag = 24 * (1 - Ease.OutCubic(Ease.Win(s.SinceImpact, 0.04f, 0.2f)));
                it.rt.anchoredPosition = mid + new Vector2(0, -sag);
                it.rt.sizeDelta = new Vector2(1000 * Mathf.Clamp01(k), 22);
                it.img.color = new Color(0.14f, 0.07f, 0.2f, 0.92f * Mathf.Clamp01(k * 2));
            }, 0, true)));
            s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), mid, new Vector2(10, 4), Fx.Hdr(Dusk, 0), FxMat.Add(2.4f), 9f, (it, p) =>
            {
                float k = Ease.OutBack(Ease.Win(s.SinceImpact, 0.04f, 0.16f), 1.4f);
                float sag = 24 * (1 - Ease.OutCubic(Ease.Win(s.SinceImpact, 0.04f, 0.2f)));
                it.rt.anchoredPosition = mid + new Vector2(0, -sag + 11);
                it.rt.sizeDelta = new Vector2(1000 * Mathf.Clamp01(k), 4);
                it.img.color = Fx.Hdr(Dusk, Mathf.Clamp01(k));
            }, 0, true)));
            // the banned gem hangs from the ribbon's centre, then the strike draws across it
            var gemAt = mid + new Vector2(0, -6);
            s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), gemAt, Vector2.one * 10, Fx.Hdr(glow, 0), FxMat.Add(2.2f), 9f, (it, p) =>
            {
                float k = Ease.OutBack(Ease.Win(s.SinceImpact, 0.08f, 0.2f), 2f);
                it.rt.sizeDelta = Vector2.one * 220 * k;
                it.img.color = Fx.Hdr(core, 0.8f * Mathf.Clamp01(k));
            }, 0, true)));
            s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Gem), gemAt, Vector2.one * 10, Fx.Hdr(core, 0), FxMat.Alpha(1.2f), 9f, (it, p) =>
            {
                float k = Ease.OutBack(Ease.Win(s.SinceImpact, 0.08f, 0.2f), 2f);
                float dim = 1 - 0.35f * Ease.Win(s.SinceImpact, 0.2f, 0.3f);
                it.rt.sizeDelta = Vector2.one * 110 * k;
                it.img.color = new Color(core.r * dim, core.g * dim, core.b * dim, Mathf.Clamp01(k));
            }, 0, true)));
            s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), gemAt, new Vector2(10, 12), Fx.Hdr(Corona, 0), FxMat.Add(3.5f), 9f, (it, p) =>
            {
                float k = Ease.OutExpo(Ease.Win(s.SinceImpact, 0.18f, 0.26f));
                it.rt.localRotation = Quaternion.Euler(0, 0, -40);
                it.rt.sizeDelta = new Vector2(170 * k, 12);
                it.img.color = Fx.Hdr(Color.Lerp(Corona, new Color(1f, 0.35f, 0.4f), 0.5f), k);
            }, 0, true)));
            s.S.After(0.18f, () => Fx.Emit(FxLayer.Impact, gemAt, Fx.Glints(Corona, glow).Count(5)), true);
            Fx.Flash(Dusk, 0.2f);
        }
    }
}
