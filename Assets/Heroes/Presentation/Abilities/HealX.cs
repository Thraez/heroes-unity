using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// healx (Mirel Tidecall, Undertow). Storyboard section 6, FAST column: every Tide gem on the board lifts a glowing
    /// droplet that bobs and swells through the wind-up under a deep-sea vignette; at the cut each droplet arcs down onto a
    /// hero card (one per gem, so the count reads as n) and a ripple ring rolls over the boss. Impact: a light Tide hit on
    /// the boss (S2, H1), then the droplets land together: a splash ring, a water pillar and rising plus glyphs on every
    /// standing card, all scaled by n. With no Tide gems it still plays a thin ripple so the cast reads.
    /// </summary>
    public sealed class HealX : AbilityFx
    {
        public override string Kind => "healx";
        static readonly Color Sea = new Color(0.18f, 0.62f, 1f);      // Tide core, a touch deeper
        static readonly Color Foam = new Color(0.82f, 0.97f, 1f);
        static readonly Color Mend = new Color(0.55f, 1f, 0.78f);     // heal green-aqua for the plus glyphs
        readonly List<int> cells = new List<int>();
        readonly List<FxItem> drops = new List<FxItem>();
        readonly List<FxItem> bolts = new List<FxItem>();
        int n;

        public override void Begin(CineShot s)
        {
            var g = s.G;
            for (int j = 0; j < g.gems.Length && j < 25; j++) if (g.gems[j] == s.c) cells.Add(j);
            n = cells.Count;
            for (int i = 0; i < cells.Count; i++)
            {
                int j = cells[i]; var home = HeroesFx.Cell(j); float ph = i * 0.73f;
                // a droplet that lifts off its gem from 0.12, bobs, and swells toward the cut
                drops.Add(s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), home, Vector2.one * 10, Fx.Hdr(Foam, 0), FxMat.Add(3f), 9f, (it, p) =>
                {
                    float up = Ease.OutCubic(s.Win(0.12f + 0.02f * (j % 5), 0.45f));
                    float bob = Mathf.Sin(s.t * 9f + ph) * 8f * up;
                    float swell = 1 + 0.35f * s.Win(0.4f, 0.6f);
                    it.rt.anchoredPosition = home + new Vector2(0, 46 * up + bob);
                    it.rt.sizeDelta = Vector2.one * (30 + 60 * up) * swell;
                    float a = up * (s.t < 0.62f ? 1 : 0);
                    it.img.color = Fx.Hdr(Color.Lerp(Sea, Foam, 0.5f + 0.5f * Mathf.Sin(s.t * 14f + ph)), a);
                }, 0, true)));
            }
        }

        public override void Tick(CineShot s)
        {
            var g = s.G;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Sea * 0.45f, s.Win(0.12f, 0.45f));
            if (s.At(0.14f, "lift"))
            {
                // each gem gives a small splash as its droplet lifts
                foreach (int j in cells)
                {
                    var at = HeroesFx.Cell(j);
                    s.Own(Fx.Ring(FxLayer.Impact, at, Foam, 20, 90, 0.35f, 2f, true));
                    var sp = Fx.Glints(Foam, Sea); sp.count = 3; sp.sizeMin = 18; sp.sizeMax = 30;
                    s.Own(Fx.Emit(FxLayer.Impact, at, sp));
                }
            }
            if (s.At(0.3f, "hum") && n > 0)
            {
                // the caster's card answers the board: a soft tide glow on it
                s.Own(Fx.Glow(FxLayer.Impact, s.Card, Sea, 260, 0.6f, 1.8f, 0, 0.5f));
                s.fx.CardGlow(s.slot, 0.6f);
            }

            if (s.At(0.62f, "release"))
            {
                var targets = new List<int>();
                for (int i = 0; i < g.team.Length; i++) if (KindsBKit.Standing(g, i)) targets.Add(i);
                if (targets.Count == 0) targets.Add(s.slot);
                for (int i = 0; i < cells.Count; i++)
                {
                    var from = HeroesFx.Cell(cells[i]) + new Vector2(0, 46);
                    int tgt = targets[i % targets.Count];
                    var to = HeroesFx.Card(tgt) + new Vector2(Fx.Rand(-50, 50), Fx.Rand(40, 140));
                    // fast cut: all land together at the impact, so every bolt takes the same 0.26 s
                    bolts.Add(s.Own(Fx.Bolt(FxLayer.Impact, from, to, Foam, 0.26f, 46, 140 + 30 * (i % 3), null, FxShape.Glow, 3f, 8, 0, true, true)));
                }
                // the boss gets a ripple ring off the cast
                Fx.Ring(FxLayer.Impact, s.Boss, Foam, 40, 380, 0.4f, 2f, true);
                Fx.Ring(FxLayer.Impact, s.Boss, Sea, 30, 300, 0.4f, 2f, true, 0.07f);
                Fx.Glow(FxLayer.Impact, s.CardTop, Foam, 300, 0.2f, 3f);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            foreach (var b in bolts) if (b != null && b.Alive) Object.Destroy(b.go);
            int count = sp != null ? sp.Int("n") : n;
            if (count <= 0) count = n;
            float k = Mathf.Clamp01(count / 10f);   // 0 with no gems, 1 at ten or more

            // a light Tide hit on the boss: blue fill frame of one beat, a splash ring and spray
            var at = s.Boss;
            Fx.ImpactFrame(s.shadow, at, Foam, s.BossTargets, 1, false, 0.6f, kit: true);
            s.S.Shake(2, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.5f);
            Fx.Glow(FxLayer.Impact, at, Foam, 520, 0.28f, 3f);
            Fx.Ring(FxLayer.Impact, at, Sea, 40, 360, 0.35f, 2.5f);
            var spray = Fx.Sparks(Foam, Sea); spray.count = 18; spray.gravity = 1400; spray.shape = FxShape.Dot; spray.stretch = true; spray.speedMax = 1000;
            Fx.Emit(FxLayer.Impact, at, spray);

            // the star: water lands on every standing card
            var g = s.G;
            for (int i = 0; i < g.team.Length; i++)
            {
                if (!KindsBKit.Standing(g, i)) continue;
                var c = HeroesFx.Card(i); var top = HeroesFx.CardTop(i);
                float d = 0.03f * Mathf.Abs(i - s.slot);   // ripple outward from the caster
                Fx.Ring(FxLayer.Impact, c + new Vector2(0, 60), Foam, 30, 150 + 60 * k, 0.4f, 2.5f, false, d);
                Fx.Ring(FxLayer.Impact, c + new Vector2(0, -170), Sea, 30, 160, 0.4f, 2f, true, d, 0.3f);
                KindsBKit.Pillar(c + new Vector2(0, -200), Color.Lerp(Sea, Mend, 0.4f), 120 + 60 * k, 420 + 160 * k, 0.45f, 2.2f, d);
                Fx.Glow(FxLayer.Impact, c, Mend, 300 + 120 * k, 0.4f, 1.8f, d, 0.2f);
                var splash = Fx.Sparks(Foam, Sea); splash.count = 8 + Mathf.RoundToInt(10 * k); splash.angle = 90; splash.arc = 80; splash.speedMin = 300; splash.speedMax = 700;
                splash.gravity = 1800; splash.shape = FxShape.Dot; splash.sizeMin = 8; splash.sizeMax = 16; splash.lifeMax = 0.6f;
                Fx.Emit(FxLayer.Impact, top, splash);
                var motes = Fx.Embers(Mend, Foam); motes.count = 6 + Mathf.RoundToInt(10 * k); motes.radius = 70; motes.gravity = -300; motes.lifeMin = 0.5f; motes.lifeMax = 0.8f;
                Fx.Emit(FxLayer.Impact, c, motes);
                int plus = 1 + Mathf.RoundToInt(2 * k);
                for (int q = 0; q < plus; q++)
                    KindsBKit.Plus(c + new Vector2(Fx.Rand(-50, 50), Fx.Rand(-40, 100)), Mend, 34 + 10 * k, 0.45f, 110, d + q * 0.06f);
                s.fx.CardGlow(i, 0.5f);
            }
            Fx.Flash(Sea, 0.12f + 0.12f * k);
        }

        public override float ResultShotDelay => 0.18f;
    }
}
