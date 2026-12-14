using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// rally (Moss Tender, Rally). Storyboard section 6, FAST column: a rallying banner of light rises over the caster's
    /// card and pulses three horn-call rings outward (0.28, 0.4, 0.52) while green seed motes gather. At the cut a volley
    /// of seed streams arcs from the banner to every other standing hero's charge bar. Impact: a small clod hits the boss
    /// (S2, H1); each other card's charge bar flares along its length, three up-chevrons climb the card and a leaf burst
    /// pops at the bar, and any bar this filled gets a gold ready ring. The caster's own bar is visibly left alone.
    /// </summary>
    public sealed class Rally : AbilityFx
    {
        public override string Kind => "rally";
        static readonly Color Leaf = new Color(0.42f, 0.86f, 0.4f);
        static readonly Color Spring = new Color(0.82f, 1f, 0.6f);
        static readonly Color Gold = new Color(1f, 0.86f, 0.42f);
        static readonly Color Soil = new Color(0.32f, 0.22f, 0.12f);
        readonly List<int> others = new List<int>();
        readonly List<FxItem> streams = new List<FxItem>();

        Vector2 BannerAt(CineShot s) => s.CardTop + new Vector2(0, 120);

        public override void Begin(CineShot s)
        {
            var g = s.G;
            for (int i = 0; i < g.team.Length; i++) if (i != s.slot && KindsBKit.Standing(g, i)) others.Add(i);
            // the banner: a tall pennant of light that unfurls above the card and sways
            var at = BannerAt(s);
            var grp = s.Own(s.S.Group(FxLayer.Impact, at, 9f, null, 0, true));
            var pole = KindsBKit.Child(grp.rt, null, new Vector2(0, 0), new Vector2(8, 10), Fx.Hdr(Spring, 0), FxMat.Add(2.5f));
            var cloth = KindsBKit.Child(grp.rt, FxShape.Wedge, new Vector2(4, 60), new Vector2(10, 70), Fx.Hdr(Leaf, 0), FxMat.Add(2.2f));
            cloth.rectTransform.pivot = new Vector2(0, 0.5f);
            var halo = KindsBKit.Child(grp.rt, FxShape.Glow, new Vector2(0, 40), Vector2.one * 10, Fx.Hdr(Leaf, 0), FxMat.Add(1.6f));
            halo.transform.SetAsFirstSibling();
            grp.tick = (it, p) =>
            {
                float up = Ease.OutBack(s.Win(0.12f, 0.36f), 1.6f);
                float fade = 1 - s.Win(0.9f, 1.1f);
                float sway = Mathf.Sin(s.t * 11f) * 6f;
                pole.rectTransform.sizeDelta = new Vector2(8, 200 * up);
                pole.rectTransform.anchoredPosition = new Vector2(0, 100 * up - 100);
                cloth.rectTransform.anchoredPosition = new Vector2(4, 200 * up - 140);
                cloth.rectTransform.sizeDelta = new Vector2(150 * Ease.OutCubic(s.Win(0.2f, 0.42f)), 70 + 6 * Mathf.Sin(s.t * 17f));
                cloth.rectTransform.localRotation = Quaternion.Euler(0, 0, sway);
                halo.rectTransform.sizeDelta = Vector2.one * 340 * up;
                float a = Mathf.Clamp01(up) * fade;
                pole.color = Fx.Hdr(Spring, a); cloth.color = Fx.Hdr(Color.Lerp(Leaf, Spring, 0.3f + 0.3f * Mathf.Sin(s.t * 9f)), a); halo.color = Fx.Hdr(Leaf, 0.5f * a);
            };
        }

        public override void Tick(CineShot s)
        {
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, new Color(0.09f, 0.23f, 0.12f), s.Win(0.12f, 0.45f));
            var at = BannerAt(s) + new Vector2(60, 60);
            // three horn calls, each a ring and a brief card glow
            for (int i = 0; i < 3; i++)
                if (s.At(0.28f + 0.12f * i, "horn" + i))
                {
                    s.Own(Fx.Ring(FxLayer.Impact, at, i == 2 ? Spring : Leaf, 30, 260 + 60 * i, 0.4f, 2.4f, i != 2));
                    s.Own(Fx.Glow(FxLayer.Impact, at, Spring, 200, 0.2f, 2.5f));
                    s.fx.CardGlow(s.slot, 0.3f);
                }
            if (s.At(0.2f, "seeds"))
            {
                var m = Fx.Motes(Leaf, Spring); m.count = 20; m.inward = 240; m.orbit = 180; m.sizeMin = 8; m.sizeMax = 16; m.lifeMin = 0.4f; m.lifeMax = 0.5f;
                s.Own(Fx.Emit(FxLayer.Impact, at, m));
            }

            if (s.At(0.62f, "release"))
            {
                Fx.Glow(FxLayer.Impact, at, Spring, 360, 0.22f, 3f);
                Fx.Ring(FxLayer.Impact, at, Gold, 30, 220, 0.25f, 3f);
                foreach (int k in others)
                {
                    var to = HeroesFx.Card(k) + KindsBKit.ChargeBar;
                    float dist = Mathf.Abs(to.x - at.x);
                    for (int q = 0; q < 3; q++)
                    {
                        // fast cut: a 3-seed volley per hero, all landing on the impact
                        float delay = q * 0.03f, time = 0.26f - delay;
                        streams.Add(s.Own(Fx.Bolt(FxLayer.Impact, at, to + new Vector2((q - 1) * 30, 0), q == 1 ? Spring : Leaf, time, q == 1 ? 46 : 34, 120 + 0.25f * dist + 30 * q, null, FxShape.Glow, 3f, 9, delay, false, true)));
                    }
                }
                if (others.Count == 0) Fx.Ring(FxLayer.Impact, s.Card, Leaf, 40, 300, 0.35f, 2f);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            foreach (var b in streams) if (b != null && b.Alive) Object.Destroy(b.go);
            // the boss: a light clod hit
            var at = s.Boss;
            Fx.ImpactFrame(new Color(0.09f, 0.23f, 0.12f), at, Spring, s.BossTargets, 1, false, 0.6f, kit: true);
            s.S.Shake(2, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.5f);
            Fx.Glow(FxLayer.Impact, at, Spring, 420, 0.25f, 2.8f);
            Fx.Ring(FxLayer.Impact, at, Leaf, 40, 320, 0.3f, 2.5f);
            Fx.Emit(FxLayer.Impact, at, Fx.Shards(Soil, new Color(0.5f, 0.36f, 0.2f)).Count(12));
            var dust = Fx.Smoke(new Color(0.3f, 0.22f, 0.12f, 0.55f)); dust.count = 5; dust.lifeMin = 0.4f; dust.lifeMax = 0.6f;
            Fx.Emit(FxLayer.Impact, at, dust);

            // the star: every other bar surges
            var g = s.G;
            foreach (int k in others)
            {
                var c = HeroesFx.Card(k); var bar = c + KindsBKit.ChargeBar;
                float d = 0.02f * Mathf.Abs(k - s.slot);
                // a surge along the bar, left to right
                s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), bar, new Vector2(40, 60), Fx.Hdr(Spring, 0), FxMat.Add(3f), 0.32f, (it, p) =>
                {
                    float x = Mathf.Lerp(-84, 84, Ease.OutCubic(p));
                    it.rt.anchoredPosition = bar + new Vector2(x, 0);
                    it.rt.sizeDelta = new Vector2(90 + 80 * p, 70);
                    it.img.color = Fx.Hdr(Spring, 1 - Ease.InQuad(p));
                }, d, true);
                s.S.Sprite(FxLayer.Impact, null, bar, new Vector2(176, 38), Fx.Hdr(Leaf, 0), FxMat.Add(2.4f), 0.35f, (it, p) =>
                    it.img.color = Fx.Hdr(Leaf, 0.7f * Ease.Bump(p, 0.2f)), d, true);
                // up-chevrons climbing the card
                for (int q = 0; q < 3; q++)
                {
                    float qd = d + q * 0.06f;
                    var from = c + new Vector2(0, -170);
                    s.S.Group(FxLayer.Impact, from, 0.4f, null, qd, true).tick = Chevron(from, q == 0 ? Gold : Spring);
                }
                var burst = Fx.Sparks(Leaf, Spring); burst.shape = FxShape.Leaf; burst.stretch = false; burst.count = 10; burst.angle = 90; burst.arc = 150;
                burst.speedMin = 200; burst.speedMax = 520; burst.gravity = 700; burst.spin = 540; burst.sizeMin = 12; burst.sizeMax = 22; burst.intensity = 2f;
                Fx.Emit(FxLayer.Impact, bar, burst);
                s.fx.CardGlow(k, 0.5f);
                var h = g.team[k];
                if (h.Charge >= h.Need)
                {
                    // this one is now full: a gold ready ring and frame
                    Fx.Ring(FxLayer.Impact, c, Gold, 60, 260, 0.4f, 3f, true, d + 0.1f);
                    s.Own(KindsBKit.CardFrame(k, Gold, 0.4f, 2.8f, 8, d + 0.1f));
                }
            }
        }

        static System.Action<FxItem, float> Chevron(Vector2 from, Color col)
        {
            UnityEngine.UI.Image a = null, b = null;
            return (it, p) =>
            {
                if (a == null)
                {
                    a = KindsBKit.Child(it.rt, null, new Vector2(-26, 0), new Vector2(70, 16), Fx.Hdr(col, 0), FxMat.Add(2.8f), 35);
                    b = KindsBKit.Child(it.rt, null, new Vector2(26, 0), new Vector2(70, 16), Fx.Hdr(col, 0), FxMat.Add(2.8f), -35);
                }
                it.rt.anchoredPosition = from + Vector2.up * 360 * Ease.OutCubic(p);
                float al = Ease.Bump(p, 0.2f);
                a.color = b.color = Fx.Hdr(col, al);
            };
        }

        public override float ResultShotDelay => 0.15f;
    }
}
