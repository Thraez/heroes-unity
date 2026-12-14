using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// hex (Vey Duskling, Shade Mark). Storyboard section 5, FAST column: a charcoal stub scribbles a violet crescent in
    /// the air, shedding chalk dust; at the cut the crescent is flung, spinning, to the boss's flank; IF 1 in plum with
    /// lilac strokes, S4, H2; then the mark brands the boss: the crescent inside a slowly turning rune ring, pulsing, with
    /// an "x1.5" chip. Light and cursed rather than heavy: the brand is the payoff, not the blast.
    /// </summary>
    public sealed class Hex : AbilityFx
    {
        public override string Kind => "hex";
        static readonly Color Violet = new Color(0.62f, 0.36f, 1f);
        static readonly Color Lilac = new Color(0.88f, 0.78f, 1f);
        static readonly Color Soot = new Color(0.12f, 0.06f, 0.16f);
        static readonly Vector2 Stub = new Vector2(-60, 200);
        static readonly Vector2 Flank = new Vector2(70, 30);
        FxItem thrown;

        public override void Begin(CineShot s)
        {
            if (s.charImg == null) return;
            var host = s.charImg;
            // the scribbled crescent: draws on left to right with a jitter, like a stub dragged through the air
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Slash), Vector2.zero, Vector2.one * 10, Fx.Hdr(Violet, 0), FxMat.Add(2.6f), 9f, (it, p) =>
            {
                if (host == null) return;
                float k = Ease.OutCubic(s.Win(0.18f, 0.48f));
                float fade = 1 - s.Win(0.6f, 0.64f);
                var jit = (Time.frameCount & 1) == 0 ? new Vector2(Fx.Rand(-4, 4), Fx.Rand(-4, 4)) : Vector2.zero;
                it.rt.anchoredPosition = s.ToPlay(host, Stub) + jit;
                it.rt.localRotation = Quaternion.Euler(0, 0, 30);
                it.rt.sizeDelta = new Vector2(380 * k, 200);
                it.img.color = Fx.Hdr(Color.Lerp(Lilac, Violet, k), Mathf.Min(1, k * 3) * fade);
            }, 0, true));
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Violet * 0.35f, s.Win(0.15f, 0.5f));
            if (s.charImg != null)
                for (int i = 0; i < 3; i++)
                    if (s.At(0.22f + i * 0.09f, "dust" + i))
                    {
                        var at = s.ToPlay(s.charImg, Stub) + new Vector2(-120 + 120 * i, 40 - 30 * i);
                        var dust = new FxBurst { count = 8, lifeMin = 0.3f, lifeMax = 0.5f, speedMin = 30, speedMax = 120, sizeMin = 8, sizeMax = 16, radius = 30, gravity = 300, shape = FxShape.Dot, intensity = 2f }.Cols(Lilac, Violet);
                        s.Own(Fx.Emit(FxLayer.CineFront, at, dust));
                    }

            if (s.At(0.62f, "release"))
            {
                // the flung crescent: spins end over end on a shallow arc to the flank
                var from = s.CardTop + new Vector2(0, 20);
                var to = s.Boss + Flank;
                Fx.Glow(FxLayer.Impact, from, Lilac, 220, 0.16f, 3f);
                thrown = s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), from, new Vector2(180, 96), Fx.Hdr(Violet, 1), FxMat.Add(3.2f), 9f, (it, p) =>
                {
                    float u = Ease.InQuad(s.Win(0.62f, 0.9f)) * 0.6f + s.Win(0.62f, 0.9f) * 0.4f;
                    var pos = Vector2.Lerp(from, to, u); pos.x += 140 * 4 * u * (1 - u);
                    it.rt.anchoredPosition = pos;
                    it.rt.localRotation = Quaternion.Euler(0, 0, -s.t * 1400f);
                    it.img.color = Fx.Hdr(Color.Lerp(Violet, Lilac, 0.3f), 1);
                }, 0, true));
                s.Own(Fx.Bolt(FxLayer.Impact, from, to, Violet, 0.27f, 50, 0, null, FxShape.Glow, 2.4f, 8, 0, true, true));
                s.S.Shake(1, Vector2.up);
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
            if (thrown != null && thrown.Alive) Object.Destroy(thrown.go);
            var at = s.Boss;
            var mark = at + Flank;
            Fx.ImpactFrame(s.shadow, mark, Lilac, s.BossTargets, 1, kit: true);
            s.S.Shake(4, Vector2.up);
            s.S.HitStop(2);
            s.S.Punch(mark, 0.7f);
            s.S.PostPulse(0.6f);

            Fx.Glow(FxLayer.Impact, mark, Lilac, 420, 0.24f, 3.5f, 0, 0.08f);
            Fx.Ring(FxLayer.Impact, mark, Violet, 30, 260, 0.3f, 3f);
            var puff = Fx.Smoke(new Color(Soot.r, Soot.g, Soot.b, 0.6f)); puff.count = 5; puff.radius = 60; puff.sizeMin = 60; puff.sizeMax = 110;
            Fx.Emit(FxLayer.Impact, mark, puff);
            var flecks = new FxBurst { count = 18, lifeMin = 0.3f, lifeMax = 0.5f, speedMin = 300, speedMax = 700, sizeMin = 10, sizeMax = 20, gravity = 600, shape = FxShape.Moth, spin = 400, intensity = 2.5f }.Cols(Lilac, Violet);
            Fx.Emit(FxLayer.Impact, mark, flecks);

            // result: the brand. A rune ring turns around the crescent and both pulse; it holds to the end of the shot
            s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), mark, Vector2.one * 10, Fx.Hdr(Soot, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float k = Ease.OutCubic(Ease.Win(s.SinceImpact, 0.02f, 0.12f));
                it.rt.sizeDelta = Vector2.one * 300 * k;
                it.img.color = new Color(Soot.r, Soot.g, Soot.b, 0.55f * k);
            }, 0, true)));
            s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.RingThin), mark, Vector2.one * 10, Fx.Hdr(Violet, 0), FxMat.Add(3f), 9f, (it, p) =>
            {
                float since = s.SinceImpact;
                float k = Ease.OutBack(Ease.Win(since, 0.04f, 0.16f), 1.8f);
                float pulse = 1 + 0.06f * Mathf.Sin(since * 22f);
                it.rt.sizeDelta = Vector2.one * 230 * k * pulse;
                it.img.color = Fx.Hdr(Violet, Mathf.Clamp01(k));
            }, 0, true)));
            // runes: six small marks around the ring, turning slowly
            for (int i = 0; i < 6; i++)
            {
                int n = i;
                s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(i % 2 == 0 ? FxShape.Star : FxShape.Shard), mark, Vector2.one * 10, Fx.Hdr(Lilac, 0), FxMat.Add(3f), 9f, (it, p) =>
                {
                    float since = s.SinceImpact;
                    float k = Ease.OutBack(Ease.Win(since, 0.08f + 0.02f * n, 0.18f + 0.02f * n), 2f);
                    float ang = n * 60 + since * 70f;
                    it.rt.anchoredPosition = mark + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * 115;
                    it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                    it.rt.sizeDelta = Vector2.one * 34 * k;
                    it.img.color = Fx.Hdr(Lilac, Mathf.Clamp01(k));
                }, 0, true)));
            }
            s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), mark, Vector2.one * 10, Fx.Hdr(Violet, 0), FxMat.Add(3.5f), 9f, (it, p) =>
            {
                float since = s.SinceImpact;
                float k = Ease.OutBack(Ease.Win(since, 0f, 0.1f), 2.2f);
                float pulse = 0.85f + 0.15f * Mathf.Sin(since * 22f);
                it.rt.localRotation = Quaternion.Euler(0, 0, 30);
                it.rt.sizeDelta = new Vector2(190, 100) * k;
                it.img.color = Fx.Hdr(Color.Lerp(Violet, Lilac, 0.4f), Mathf.Clamp01(k) * pulse);
            }, 0, true)));
            // the x1.5 chip comes from DamageNumbers.BossHit while hex is on, so no second one here
            Fx.Flash(Violet, 0.18f);
            // the held mark fades at t 1.26 to 1.34; the boss keeps a small one with the moves left (E19)
            var view = s.fx.Boss.View;
            s.S.After(Mathf.Max(0.02f, 1.26f - s.t), () => { if (view != null) view.PinMark("hex", 5); }, true);
        }
    }
}
