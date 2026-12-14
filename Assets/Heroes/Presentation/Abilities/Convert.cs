using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// convert (Lio Briarshot, Overgrowth). Storyboard section 5, FAST column: the bow draws up in the portrait while
    /// leaves spiral in; as the band shuts the target gems flash their old colour once (the player sees what is about
    /// to change) and a thin vine arrow leaves the card; at impact the arrow hits the boss (IF 1 in forest fill, S4,
    /// H2) and growth sweeps the board outward from the caster's card, cell by cell by distance: each converted cell
    /// bursts into a ring of leaves and a Grove flare as its gem flips. The board is the payoff here, not the boss.
    /// </summary>
    public sealed class Convert : AbilityFx
    {
        public override string Kind => "convert";
        static readonly Color Leaf = new Color(0.4f, 0.9f, 0.4f);
        static readonly Color Sap = new Color(0.82f, 1f, 0.6f);
        static readonly Color Bark = new Color(0.2f, 0.14f, 0.08f);
        static readonly Vector2 Bow = new Vector2(-40, 220);
        readonly List<int> targets = new List<int>();
        int from = -1;
        FxItem arrow;

        // the board is frozen during the cine: this is the colour and the cells the rules will pick
        void Scan(CineShot s)
        {
            targets.Clear(); from = -1;
            var g = s.G; if (g == null || g.gems == null) return;
            int n = 0;
            for (int c = 0; c < 5; c++)
            {
                if (c == s.c) continue;
                int k = 0; foreach (var x in g.gems) if (x == c) k++;
                if (k > n) { n = k; from = c; }
            }
            if (from >= 0) for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == from) targets.Add(j);
        }

        public override void Begin(CineShot s)
        {
            Scan(s);
            if (s.charImg == null) return;
            var host = s.charImg;
            // the drawn bow: a green arc that bends tighter as the string pulls back
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Slash), Vector2.zero, Vector2.one * 10, Fx.Hdr(Leaf, 0), FxMat.Add(2.6f), 9f, (it, p) =>
            {
                if (host == null) return;
                float k = Ease.OutCubic(s.Win(0.15f, 0.55f));
                float fade = 1 - s.Win(0.6f, 0.65f);
                it.rt.anchoredPosition = s.ToPlay(host, Bow);
                it.rt.localRotation = Quaternion.Euler(0, 0, 90);
                it.rt.sizeDelta = new Vector2(520, 120 + 160 * k);
                it.img.color = Fx.Hdr(Color.Lerp(Leaf, Sap, k), Mathf.Min(1, k * 2) * fade);
            }, 0, true));
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Leaf * 0.35f, s.Win(0.15f, 0.5f));
            if (s.charImg != null && s.At(0.2f, "leaves"))
            {
                var m = Fx.Motes(Leaf, Sap); m.shape = FxShape.Leaf; m.count = 18; m.inward = 300; m.orbit = 200; m.lifeMin = 0.4f; m.lifeMax = 0.5f; m.sizeMin = 16; m.sizeMax = 28; m.spin = 300;
                s.Own(Fx.Emit(FxLayer.CineFront, s.ToPlay(s.charImg, Bow), m));
            }
            if (s.At(0.58f, "scan")) Scan(s);

            if (s.At(0.62f, "release"))
            {
                var src = s.CardTop + new Vector2(0, 20);
                Fx.Glow(FxLayer.Impact, src, Sap, 240, 0.16f, 3f);
                var snap = new FxBurst { count = 10, lifeMin = 0.3f, lifeMax = 0.5f, speedMin = 200, speedMax = 500, sizeMin = 14, sizeMax = 24, angle = 90, arc = 120, gravity = 600, shape = FxShape.Leaf, spin = 500, intensity = 2f }.Cols(Leaf, Sap);
                Fx.Emit(FxLayer.Impact, src, snap);
                arrow = s.Own(Fx.Bolt(FxLayer.Impact, src, s.Boss, Sap, 0.27f, 44, 40, null, FxShape.Leaf, 3.5f, 12, 0, true, true));
                s.S.Shake(1, Vector2.up);
            }
            // the marked gems flash their old colour once, in a quick ripple, as the band shuts
            if (s.At(0.7f, "mark") && from >= 0)
            {
                var old = HeroesPalette.Glow(from);
                for (int i = 0; i < targets.Count; i++)
                {
                    var at = HeroesFx.Cell(targets[i]);
                    float delay = 0.012f * i;
                    s.Own(Fx.Ring(FxLayer.Impact, at, old, 40, 92, 0.18f, 2.6f, true, delay));
                    s.Own(Fx.Glow(FxLayer.Impact, at, old, 170, 0.14f, 2.4f, delay, 0.3f));
                }
                // board wind-up: a vine runner races out from the caster's column along the lower edge of every row
                // that holds a target, both ways, nearest row first, all reaching the board edge by the impact
                var rows = new HashSet<int>(); foreach (var j in targets) rows.Add(j / 5);
                var origin = s.CardTop;
                foreach (int r in rows)
                {
                    float y = HeroesFx.Cell(r * 5).y - 96;
                    float d0 = 0.012f * (4 - r);   // row 4 is the bottom row, nearest the cards
                    var a = new Vector2(origin.x, y);
                    foreach (float endX in new[] { 50f, 1030f })
                    {
                        if (Mathf.Abs(endX - a.x) < 120) continue;
                        float time = 0.07f + 0.08f * Mathf.Abs(endX - a.x) / 900f;
                        s.Own(Fx.Bolt(FxLayer.Impact, a, new Vector2(endX, y), Leaf, time, 26, 0, null, FxShape.Leaf, 2.4f, 10, d0, false, true));
                    }
                }
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            if (arrow != null && arrow.Alive) Object.Destroy(arrow.go);
            var at = s.Boss;
            Fx.ImpactFrame(s.shadow, at, Leaf, s.BossTargets, 1, kit: true);
            s.S.Shake(4, Vector2.up);
            s.S.HitStop(2);
            s.S.PostPulse(0.7f);
            Fx.Glow(FxLayer.Impact, at, Sap, 420, 0.25f, 3.5f, 0, 0.08f);
            Fx.Ring(FxLayer.Impact, at, Leaf, 30, 280, 0.3f, 3f);
            var hitLeaves = new FxBurst { count = 16, lifeMin = 0.35f, lifeMax = 0.6f, speedMin = 300, speedMax = 800, sizeMin = 16, sizeMax = 30, gravity = 900, shape = FxShape.Leaf, spin = 600, intensity = 2f }.Cols(Leaf, Sap);
            Fx.Emit(FxLayer.Impact, at, hitLeaves);

            // the sweep: growth spreads from the caster's card, each cell flipping when the wave reaches it
            var cells = sp.Ints("cells");
            var list = new List<int>();
            if (cells != null) foreach (var j in cells) list.Add(j); else list.AddRange(targets);
            if (list.Count == 0) { Fx.Flash(Leaf, 0.18f); return; }
            var origin = s.CardTop + new Vector2(0, 100);
            float far = 0; foreach (var j in list) far = Mathf.Max(far, Vector2.Distance(origin, HeroesFx.Cell(j)));
            var grove = HeroesPalette.Glow(s.c);
            int old = sp.Has("from") ? sp.Int("from") : from;
            var board = s.fx != null ? s.fx.Board : null;
            foreach (var j in list)
            {
                var cell = HeroesFx.Cell(j); int jj = j;
                float delay = 0.04f + 0.2f * Vector2.Distance(origin, cell) / Mathf.Max(1, far);
                s.S.After(delay, () =>
                {
                    // the board redraws the gem as Grove at once; a ghost of the old gem swells and sheds off it here
                    if (board != null && old >= 0) board.PopCell(jj, old, 0, 0.5f);
                    Fx.Glow(FxLayer.Impact, cell, grove, 240, 0.22f, 3f, 0, 0.2f);
                    Fx.Ring(FxLayer.Impact, cell, Leaf, 20, 110, 0.24f, 2.8f, true);
                    var burst = new FxBurst { count = 7, lifeMin = 0.3f, lifeMax = 0.5f, speedMin = 160, speedMax = 380, sizeMin = 14, sizeMax = 24, gravity = 500, shape = FxShape.Leaf, spin = 600, intensity = 2f }.Cols(Leaf, Sap);
                    Fx.Emit(FxLayer.Impact, cell, burst);
                }, true);
            }
            var dust = Fx.Smoke(new Color(Bark.r, Bark.g, Bark.b, 0.4f)); dust.count = 4; dust.radius = 80; dust.sizeMin = 60; dust.sizeMax = 100;
            Fx.Emit(FxLayer.Impact, at, dust);
            Fx.Flash(Leaf, 0.18f);
        }
    }
}
