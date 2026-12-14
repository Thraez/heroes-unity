using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// siphon (Pell Shoreling, Siphon). Storyboard section 4, FAST column: a thin water thread beads up at the reed pipe
    /// and wavers out toward the boss; at the cut the pipe jabs, a fast cyan needle pierces the boss with the thread
    /// trailing behind it; IF 1 in navy with cyan strokes, S5, H2, a droplet splash; then the thread reverses and life
    /// streams flow from the wound down to every living card, landing as green heal motes and a card glow.
    /// </summary>
    public sealed class Siphon : AbilityFx
    {
        public override string Kind => "siphon";
        static readonly Color Water = new Color(0.36f, 0.78f, 1f);
        static readonly Color Foam = new Color(0.8f, 0.96f, 1f);
        static readonly Color Life = new Color(0.45f, 1f, 0.6f);
        static readonly Vector2 Pipe = new Vector2(-120, 260);
        const int Beads = 16;
        FxItem needle;

        static Vector2 Curve(Vector2 a, Vector2 b, float bend, float u)
        {
            var mid = (a + b) / 2 + Vector2.Perpendicular((b - a).normalized) * bend;
            return Vector2.Lerp(Vector2.Lerp(a, mid, u), Vector2.Lerp(mid, b, u), u);
        }

        public override void Begin(CineShot s)
        {
            // the thread: a chain of beads that grows out of the pipe toward the boss, wavering like a stream
            var host = s.charImg;
            for (int i = 0; i < Beads; i++)
            {
                int n = i; float u = (float)i / (Beads - 1);
                s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 30, Fx.Hdr(Water, 0), FxMat.Add(2.4f), 9f, (it, p) =>
                {
                    var a = host != null ? s.ToPlay(host, Pipe) : s.CardTop;
                    if (s.t >= 0.62f) a = s.CardTop + new Vector2(0, 20);
                    var b = s.Boss;
                    float reach = s.t < 0.62f ? 0.45f * Ease.OutCubic(s.Win(0.18f, 0.58f)) : Ease.OutCubic(s.Win(0.62f, 0.86f));
                    // every bead sits at its share of the reached length, so the thread grows out of the pipe
                    float show = reach > 0.01f ? 1 : 0;
                    float wave = Mathf.Sin(s.t * 18f - n * 0.8f) * 24f * (1 - u * 0.5f);
                    it.rt.anchoredPosition = Curve(a, b, 120 + wave, u * reach);
                    float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, 0.02f, 0.1f) : 1;
                    float twinkle = 0.7f + 0.3f * Mathf.Sin(s.t * 25f + n);
                    it.rt.sizeDelta = Vector2.one * (22 + 14 * twinkle);
                    it.img.color = Fx.Hdr(Color.Lerp(Water, Foam, twinkle * 0.5f), 0.85f * show * fade);
                }, 0, true));
            }
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.charImg != null && s.At(0.2f, "bead"))
            {
                var at = s.ToPlay(s.charImg, Pipe);
                var m = Fx.Motes(Water, Foam); m.count = 16; m.inward = 200; m.orbit = -180; m.lifeMin = 0.35f; m.lifeMax = 0.45f; m.sizeMin = 8; m.sizeMax = 16;
                s.Own(Fx.Emit(FxLayer.CineFront, at, m));
                s.Own(Fx.Glow(FxLayer.CineFront, at, Foam, 200, 0.3f, 3f, 0, 0.4f));
            }
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Water * 0.35f, s.Win(0.15f, 0.5f));

            if (s.At(0.62f, "release"))
            {
                // the jab: a thin fast needle, straight, no arc
                var from = s.CardTop + new Vector2(0, 20);
                Fx.Glow(FxLayer.Impact, from, Foam, 240, 0.16f, 3.5f);
                Fx.Ring(FxLayer.Impact, from, Water, 20, 140, 0.2f, 3f, true);
                needle = s.Own(Fx.Bolt(FxLayer.Impact, from, s.Boss, Foam, 0.27f, 46, 0, null, FxShape.Spark, 4.5f, 12, 0, true, true));
                s.S.Shake(1, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            if (needle != null && needle.Alive) Object.Destroy(needle.go);
            var at = s.Boss;
            Fx.ImpactFrame(s.shadow, at, Water, s.BossTargets, 1, kit: true);
            s.S.Shake(5, Vector2.up);
            s.S.HitStop(2);
            s.S.Punch(at, 0.9f);
            s.S.PostPulse(0.7f);

            Fx.Glow(FxLayer.Impact, at, Foam, 520, 0.25f, 3.5f, 0, 0.08f);
            Fx.Ring(FxLayer.Impact, at, Water, 40, 340, 0.3f, 3f);
            Fx.Ring(FxLayer.Impact, at, Foam, 30, 240, 0.3f, 3f, true, 0.05f);
            var splash = new FxBurst { count = 30, lifeMin = 0.35f, lifeMax = 0.6f, speedMin = 400, speedMax = 1000, sizeMin = 10, sizeMax = 22, gravity = 2000, drag = 0.05f, shape = FxShape.Dot, intensity = 2.5f }.Cols(Foam, Water);
            Fx.Emit(FxLayer.Impact, at, splash);

            // result: life streams from the wound to each living card, a little staggered left to right
            var team = s.G.team;
            for (int i = 0; i < team.Length; i++)
            {
                if (team[i].Hp <= 0) continue;
                int slot = i;
                // hold the bar (and its + number) until this card's stream lands
                if (s.fx != null) s.fx.HoldHero(slot, 0.27f + 0.03f * Mathf.Abs(slot - s.slot));
                var to = HeroesFx.CardTop(slot) + new Vector2(0, -40);
                float d0 = 0.05f + 0.03f * Mathf.Abs(slot - s.slot);
                float bend = (to.x < at.x ? 1 : -1) * 120;
                for (int k = 0; k < 3; k++)
                {
                    float delay = d0 + k * 0.035f;
                    bool lead = k == 0;
                    var wound = at + new Vector2(Fx.Rand(-30, 30), Fx.Rand(-40, 0));
                    Fx.Bolt(FxLayer.Impact, wound, to, k == 1 ? Water : Life, 0.2f, lead ? 46 : 30, bend, lead ? () =>
                    {
                        Fx.Glow(FxLayer.Impact, to, Life, 260, 0.25f, 3f);
                        Fx.Ring(FxLayer.Impact, to, Life, 30, 150, 0.25f, 2.5f, true);
                        var motes = Fx.Embers(Life, Foam); motes.count = 12; motes.radius = 60; motes.gravity = -320; motes.lifeMin = 0.35f; motes.lifeMax = 0.6f;
                        Fx.Emit(FxLayer.Impact, to, motes);
                        if (s.fx != null) s.fx.CardGlow(slot, 0.45f);
                    } : (System.Action)null, FxShape.Glow, 3f, 7, delay, false, true);
                }
            }
            Fx.Flash(Water, 0.22f);
        }
    }
}
