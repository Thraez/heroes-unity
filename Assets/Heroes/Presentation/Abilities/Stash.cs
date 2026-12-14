using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// stash (Quill Marrow, Stash). Storyboard section 5, FAST column: ink curls gather on her hand with a sly glint; at
    /// the cut a quill flicks off the card in a quick, thin streak to the boss; a small hit (IF 1 in plum, S3, H1, a few
    /// ink flecks). The real beat is the pickpocket: the chosen gem's ghost pops up out of its cell, spins, and is
    /// flicked in a high arc into her card, which winks and stamps "STASHED"; the cell gets a refill glint. With no free
    /// gem (no <c>cell</c> extra) only the jab plays.
    /// </summary>
    public sealed class Stash : AbilityFx
    {
        public override string Kind => "stash";
        static readonly Color Ink = new Color(0.14f, 0.06f, 0.2f);
        static readonly Color Gleam = new Color(0.9f, 0.82f, 1f);
        static readonly Color Dusk = new Color(0.7f, 0.48f, 1f);
        static readonly Vector2 Hand = new Vector2(120, 160);
        FxItem quill;

        public override void Begin(CineShot s)
        {
            if (s.charImg == null) return;
            var host = s.charImg;
            // a sly glint that winks twice on her hand
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Star), Vector2.zero, Vector2.one * 10, Fx.Hdr(Gleam, 0), FxMat.Add(4f), 9f, (it, p) =>
            {
                if (host == null) return;
                float k = Ease.Bump(s.Win(0.3f, 0.4f), 0.3f) + Ease.Bump(s.Win(0.46f, 0.56f), 0.3f);
                it.rt.anchoredPosition = s.ToPlay(host, Hand);
                it.rt.localRotation = Quaternion.Euler(0, 0, s.t * 200f);
                it.rt.sizeDelta = Vector2.one * 200 * k;
                it.img.color = Fx.Hdr(Gleam, Mathf.Clamp01(k));
            }, 0, true));
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Dusk * 0.25f, s.Win(0.15f, 0.5f));
            if (s.charImg != null && s.At(0.16f, "ink"))
            {
                var at = s.ToPlay(s.charImg, Hand);
                var curls = Fx.Smoke(new Color(Ink.r, Ink.g, Ink.b, 0.8f)); curls.count = 8; curls.inward = 220; curls.orbit = 240; curls.lifeMin = 0.4f; curls.lifeMax = 0.5f; curls.sizeMin = 50; curls.sizeMax = 90; curls.gravity = 0; curls.sizeGrow = 0.6f;
                s.Own(Fx.Emit(FxLayer.CineFront, at, curls));
                var m = Fx.Motes(Dusk, Gleam); m.count = 12; m.inward = 200; m.orbit = 240; m.lifeMin = 0.4f; m.lifeMax = 0.5f; m.sizeMin = 6; m.sizeMax = 12;
                s.Own(Fx.Emit(FxLayer.CineFront, at, m));
            }

            if (s.At(0.62f, "release"))
            {
                // the quill: a thin fast streak, no flare to speak of, a flick rather than a shot
                var from = s.CardTop + new Vector2(0, 20);
                Fx.Ring(FxLayer.Impact, from, Dusk, 20, 110, 0.18f, 2.6f, true);
                quill = s.Own(Fx.Bolt(FxLayer.Impact, from, s.Boss + new Vector2(30, -20), Gleam, 0.27f, 40, -90, null, FxShape.Spark, 4f, 10, 0, true, true));
                s.S.Shake(1, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            if (quill != null && quill.Alive) Object.Destroy(quill.go);
            var at = s.Boss + new Vector2(30, -20);
            Fx.ImpactFrame(s.shadow, at, Dusk, s.BossTargets, 1, kit: true);
            s.S.Shake(3, Vector2.up);
            s.S.HitStop(1);
            s.S.PostPulse(0.5f);
            Fx.Glow(FxLayer.Impact, at, Gleam, 320, 0.2f, 3.5f, 0, 0.08f);
            Fx.Ring(FxLayer.Impact, at, Dusk, 24, 200, 0.25f, 3f, true);
            var flecks = new FxBurst { count = 12, lifeMin = 0.3f, lifeMax = 0.5f, speedMin = 300, speedMax = 700, sizeMin = 10, sizeMax = 20, gravity = 1200, shape = FxShape.Dot, additive = false, intensity = 1f }.Cols(Ink, new Color(0.3f, 0.15f, 0.4f));
            Fx.Emit(FxLayer.Impact, at, flecks);

            if (!sp.Has("cell")) return;
            int j = sp.Int("cell");
            if (j < 0 || j >= 25) return;
            var cell = HeroesFx.Cell(j);
            var card = s.CardTop + new Vector2(0, -60);
            var core = HeroesPalette.Core(s.c);
            // the lift: a ghost of the gem pops up out of its cell (the board already shows the refill underneath)
            Fx.Ring(FxLayer.Impact, cell, Gleam, 30, 110, 0.2f, 3f, true);
            Fx.Emit(FxLayer.Impact, cell, Fx.Glints(Gleam, Dusk).Count(4));
            const float lift = 0.08f, fly = 0.24f;
            float peak = Mathf.Max(cell.y, card.y) + 260;
            Vector2 Path(float since)
            {
                if (since < lift) return cell + new Vector2(0, 70 * Ease.OutCubic(since / lift));
                float u = Mathf.Clamp01((since - lift) / fly);
                var a = cell + new Vector2(0, 70);
                var mid = new Vector2((a.x + card.x) / 2, peak);
                return Vector2.Lerp(Vector2.Lerp(a, mid, u), Vector2.Lerp(mid, card, u), u);
            }
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), cell, Vector2.one * 10, Fx.Hdr(Dusk, 0), FxMat.Add(2.4f), 9f, (it, p) =>
            {
                float since = s.SinceImpact;
                float gone = since > lift + fly ? 0 : 1;
                it.rt.anchoredPosition = Path(since);
                it.rt.sizeDelta = Vector2.one * 190;
                it.img.color = Fx.Hdr(Dusk, 0.8f * gone);
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Gem), cell, Vector2.one * 10, core, FxMat.Alpha(1.2f), 9f, (it, p) =>
            {
                float since = s.SinceImpact;
                float gone = since > lift + fly ? 0 : 1;
                float u = Mathf.Clamp01((since - lift) / fly);
                it.rt.anchoredPosition = Path(since);
                it.rt.localRotation = Quaternion.Euler(0, 0, -540 * Ease.InQuad(u));
                it.rt.sizeDelta = Vector2.one * Mathf.Lerp(130, 80, u) * (since < lift ? 1 + 0.2f * Ease.Bump(since / lift, 0.5f) : 1);
                it.img.color = new Color(core.r, core.g, core.b, gone);
            }, 0, true));
            // a sparkle trail behind the flicked gem
            for (int i = 0; i < 6; i++)
            {
                float when = lift + fly * (i + 0.5f) / 6f;
                s.S.After(when, () => Fx.Emit(FxLayer.Impact, Path(when), Fx.Glints(Gleam, Dusk).Count(2)), true);
            }
            // the catch: the card winks, a ring snaps shut on it, and the word lands
            s.S.After(lift + fly, () =>
            {
                Fx.Glow(FxLayer.Impact, card, Gleam, 300, 0.22f, 3.5f);
                Fx.Ring(FxLayer.Impact, card, Dusk, 120, 30, 0.18f, 3f, true);
                Fx.Emit(FxLayer.Impact, card, Fx.Glints(Gleam, Dusk).Count(6));
                if (s.fx != null) { s.fx.CardGlow(s.slot, 0.5f); if (s.fx.Numbers != null) s.fx.Numbers.Pop("STASHED", card + new Vector2(0, 120), Gleam, 40, 0.5f, 50, 1.4f); }
            }, true);
            // the refill under the old cell gets its own small glint so the swap reads
            s.S.After(0.1f, () => Fx.Glow(FxLayer.Impact, cell, Gleam, 200, 0.2f, 2.6f), true);
        }
    }
}
