using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// nukex (Oska Deepfang, Riptide). Storyboard section 4, FAST column: a riptide swirl of tooth-shaped glints spins up
    /// on her in the portrait; as the band shuts every Tide gem on the board flares in turn (20 ms apart) and a tooth of
    /// light peels off each one, spiralling into a staggered stream that converges on the boss. The last tooth owns the
    /// impact: IF in navy with pale cyan strokes, a crashing wave crest, shake and hit-stop that climb with n (S4 H2 for
    /// a thin board up to S6 H3 for a flooded one). Result: foam drops back onto the cards and they glow green with the
    /// team heal. n = 0 still lands as a thin hit.
    /// </summary>
    public sealed class Nukex : AbilityFx
    {
        public override string Kind => "nukex";
        static readonly Color Deep = new Color(0.16f, 0.52f, 1f);
        static readonly Color Crest = new Color(0.75f, 0.95f, 1f);
        static readonly Color Life = new Color(0.45f, 1f, 0.6f);
        static readonly Vector2 Maw = new Vector2(0, 180);
        const int MaxTeeth = 12;
        readonly List<int> cells = new List<int>();
        readonly List<FxItem> teeth = new List<FxItem>();

        // the board is frozen during the cine, so this is the n the rules will count
        void Scan(CineShot s)
        {
            cells.Clear();
            var g = s.G; if (g == null || g.gems == null) return;
            for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == s.c) cells.Add(j);
        }

        public override void Begin(CineShot s)
        {
            Scan(s);
            if (s.charImg == null) return;
            var host = s.charImg;
            // the riptide: a ring of tooth glints spinning faster and tighter around her
            int count = 8;
            for (int i = 0; i < count; i++)
            {
                float a0 = i * 360f / count;
                s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Shard), Vector2.zero, Vector2.one * 40, Fx.Hdr(Crest, 0), FxMat.Add(3f), 9f, (it, p) =>
                {
                    if (host == null) return;
                    float k = Ease.OutCubic(s.Win(0.12f, 0.55f));
                    float fade = 1 - s.Win(0.58f, 0.66f);
                    float ang = a0 + s.t * (200 + 500 * k);
                    float r = 330 - 170 * k;
                    var off = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad) * 0.55f) * r;
                    it.rt.anchoredPosition = s.ToPlay(host, Maw) + off;
                    it.rt.localRotation = Quaternion.Euler(0, 0, ang + 90);
                    it.rt.sizeDelta = new Vector2(34, 54) * (0.7f + 0.5f * k);
                    it.img.color = Fx.Hdr(Color.Lerp(Deep, Crest, k), Mathf.Min(1, k * 2) * fade);
                }, 0, true));
            }
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 10, Fx.Hdr(Deep, 0), FxMat.Add(2.2f), 9f, (it, p) =>
            {
                if (host == null) return;
                float k = s.Win(0.12f, 0.55f) * (1 - s.Win(0.58f, 0.66f));
                it.rt.anchoredPosition = s.ToPlay(host, Maw);
                it.rt.sizeDelta = Vector2.one * (150 + 420 * k);
                it.img.color = Fx.Hdr(Deep, 0.8f * k);
            }, 0, true));
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Deep * 0.45f, s.Win(0.15f, 0.5f));
            if (s.At(0.58f, "scan")) Scan(s);

            // every Tide gem flares in turn, then a tooth peels off it and spirals into the boss, all landing by 0.9
            int shown = Mathf.Min(cells.Count, MaxTeeth);
            for (int i = 0; i < shown; i++)
            {
                // spread evenly when n is above the cap so the whole board takes part
                int j = cells[shown == cells.Count ? i : Mathf.RoundToInt(i * (cells.Count - 1) / (float)Mathf.Max(1, shown - 1))];
                float flareAt = 0.6f + i * 0.02f;
                if (s.At(flareAt, "flare" + i))
                {
                    var at = HeroesFx.Cell(j);
                    s.Own(Fx.Glow(FxLayer.Impact, at, Crest, 230, 0.2f, 3.5f, 0, 0.25f));
                    s.Own(Fx.Ring(FxLayer.Impact, at, Deep, 30, 120, 0.22f, 3f, true));
                    float travel = Mathf.Max(0.12f, 0.9f - flareAt - 0.03f);
                    float side = at.x < 540 ? -1 : 1;
                    var tooth = Fx.Bolt(FxLayer.Impact, at, s.Boss + new Vector2(Fx.Rand(-50, 50), Fx.Rand(-40, 40)), Crest, travel, 54, 140 * side, null, FxShape.Shard, 4f, 8, 0, true, true);
                    teeth.Add(s.Own(tooth));
                }
            }
            if (shown == 0 && s.At(0.62f, "thin"))
            {
                // no Tide gems: a single thin drip from the card so the hit still has a source
                teeth.Add(s.Own(Fx.Bolt(FxLayer.Impact, s.CardTop, s.Boss, Deep, 0.27f, 40, 60, null, FxShape.Glow, 3f, 6, 0, true, true)));
            }
            if (s.At(0.62f, "rel")) s.S.Shake(shown >= 6 ? 2 : 1, Vector2.up);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            foreach (var t in teeth) if (t != null && t.Alive) Object.Destroy(t.go);
            teeth.Clear();
            int n = sp.Has("n") ? sp.Int("n") : cells.Count;
            float w = Mathf.Clamp01(n / 10f);   // 0 thin .. 1 flooded
            var at = s.Boss;

            Fx.ImpactFrame(s.shadow, at, Crest, s.BossTargets, n >= 6 ? 2 : 1, kit: true);
            s.S.Shake(n >= 8 ? 6 : n >= 4 ? 5 : 4, Vector2.down);
            s.S.HitStop(n >= 8 ? 3 : 2);
            s.S.Punch(at, 0.8f + 0.6f * w);
            s.S.PostPulse(0.6f + 0.4f * w);

            Fx.Glow(FxLayer.Impact, at, Crest, 500 + 500 * w, 0.32f, 4f, 0, 0.08f);
            Fx.Glow(FxLayer.Impact, at, Deep, 800 + 600 * w, 0.45f, 2.2f, 0, 0.1f);
            // the wave crest: a flattened ring that crashes outward plus a curling arc over the top of the boss
            Fx.Ring(FxLayer.Impact, at + new Vector2(0, -150), Deep, 60, 420 + 360 * w, 0.45f, 3f, false, 0, 0.35f);
            Fx.Ring(FxLayer.Impact, at, Crest, 40, 300 + 240 * w, 0.32f, 3.5f, true);
            var curl = s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), at + new Vector2(0, 60), new Vector2(500, 220), Fx.Hdr(Crest, 0), FxMat.Add(3f), 0.32f, (it, p) =>
            {
                float k = Ease.OutCubic(p);
                it.rt.sizeDelta = new Vector2(500 + 500 * w, 200 + 120 * w) * (0.6f + 0.6f * k);
                it.rt.anchoredPosition = at + new Vector2(0, 60 + 80 * k);
                it.img.color = Fx.Hdr(Color.Lerp(Crest, Deep, k), 1 - Ease.InQuad(p));
            });
            var spray = new FxBurst { count = 20 + Mathf.RoundToInt(30 * w), lifeMin = 0.4f, lifeMax = 0.7f, speedMin = 500, speedMax = 1200 + 500 * w, sizeMin = 12, sizeMax = 26, angle = 90, arc = 200, gravity = 2200, drag = 0.04f, shape = FxShape.Dot, intensity = 2.5f }.Cols(Crest, Deep);
            Fx.Emit(FxLayer.Impact, at, spray);
            Fx.Emit(FxLayer.Impact, at, Fx.Shards(Crest, Deep).Count(8 + Mathf.RoundToInt(10 * w)));

            // result: foam falls back onto the living cards, which glow green with the heal
            var team = s.G.team;
            for (int i = 0; i < team.Length; i++)
            {
                if (team[i].Hp <= 0) continue;
                int slot = i;
                // hold the bar (and its + number) until the foam reaches this card
                if (s.fx != null) s.fx.HoldHero(slot, 0.22f + 0.03f * i);
                var card = HeroesFx.CardTop(slot);
                s.S.After(0.1f + 0.03f * i, () =>
                {
                    var foam = new FxBurst { count = 10, lifeMin = 0.3f, lifeMax = 0.45f, speedMin = 100, speedMax = 260, sizeMin = 14, sizeMax = 28, angle = -90, arc = 50, radius = 70, gravity = 1400, shape = FxShape.Dot, intensity = 2f }.Cols(Crest, Deep);
                    Fx.Emit(FxLayer.Impact, card + new Vector2(0, 160), foam);
                    Fx.Glow(FxLayer.Impact, card, Life, 260, 0.3f, 2.8f, 0.12f);
                    var motes = Fx.Embers(Life, Crest); motes.count = 6 + Mathf.RoundToInt(10 * w); motes.radius = 60; motes.gravity = -300; motes.lifeMin = 0.35f; motes.lifeMax = 0.55f;
                    Fx.Emit(FxLayer.Impact, card, motes);
                    if (s.fx != null) s.fx.CardGlow(slot, 0.45f);
                }, true);
            }
            Fx.Flash(Deep, 0.2f + 0.2f * w);
        }
    }
}
