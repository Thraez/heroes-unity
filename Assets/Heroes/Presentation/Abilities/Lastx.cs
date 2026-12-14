using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// lastx (Ione Duskward, Night Cut). Storyboard section 4, FAST column: the stage darkens in proportion to how hurt
    /// the team is (up to 70% black), fallen cards glow faintly in the dark, a blade glint gathers on her; at the cut
    /// everything goes still and a hairline of light crosses the boss (the silent beat); at impact the draw cut lands as
    /// a crescent whose width runs from a thin line at full health to a huge arc near death, IF in plum black with lilac
    /// strokes, shake S4 to S6 and hit-stop H2 to H3 with <c>miss</c>. Result: a seam of light across the boss closes,
    /// with a small bonus chip when lost health added to the cut.
    /// </summary>
    public sealed class Lastx : AbilityFx
    {
        public override string Kind => "lastx";
        static readonly Color Lilac = new Color(0.86f, 0.74f, 1f);
        static readonly Color Plum = new Color(0.06f, 0.02f, 0.09f);
        static readonly Color Steel = new Color(0.95f, 0.93f, 1f);
        static readonly Vector2 Blade = new Vector2(120, 120);
        const float CutAngle = -24f;
        float miss;

        // the team's hp does not change during the cine, so this matches the rules' miss
        static float Miss(CineShot s)
        {
            var g = s.G; if (g == null || g.team == null) return 0;
            double mx = 0, hp = 0; foreach (var x in g.team) { mx += x.Max; hp += x.Hp; }
            return mx > 0 ? Mathf.Clamp01((float)(1 - hp / mx)) : 0;
        }

        public override void Begin(CineShot s)
        {
            miss = Miss(s);
            // the dark: a screen dim that deepens with miss, lifting after the cut
            s.Own(s.S.Sprite(FxLayer.CineBack, null, s.S.size / 2, s.S.size * 1.3f, new Color(0, 0, 0, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float a = 0.7f * miss * Ease.OutQuad(s.Win(0.05f, 0.45f));
                if (s.impacted) a *= 1 - Ease.Win(s.SinceImpact, 0.05f, 0.3f);
                it.img.color = new Color(Plum.r, Plum.g, Plum.b, a);
            }, 0, true));
            // fallen team sigils glow in the dark
            var g = s.G;
            if (g != null)
                for (int i = 0; i < g.team.Length; i++)
                {
                    if (g.team[i].Hp > 0) continue;
                    var col = HeroesPalette.Glow(g.team[i].C); var at = HeroesFx.Card(i);
                    s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Star), at, Vector2.one * 120, Fx.Hdr(col, 0), FxMat.Add(2f), 9f, (it, p) =>
                    {
                        float k = s.Win(0.15f, 0.45f) * (1 - s.Win(0.85f, 1.0f));
                        it.rt.sizeDelta = Vector2.one * (110 + 20 * Mathf.Sin(s.t * 6f));
                        it.img.color = Fx.Hdr(col, 0.6f * k);
                    }, 0, true));
                }
            if (s.charImg == null) return;
            var host = s.charImg;
            // a blade glint that draws itself along the edge, longer the more the team has lost
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Streak), Vector2.zero, new Vector2(10, 10), Fx.Hdr(Steel, 0), FxMat.Add(3.5f), 9f, (it, p) =>
            {
                if (host == null) return;
                float k = Ease.OutCubic(s.Win(0.25f, 0.55f));
                float fade = 1 - s.Win(0.58f, 0.64f);
                it.rt.anchoredPosition = s.ToPlay(host, Blade);
                it.rt.localRotation = Quaternion.Euler(0, 0, 35);
                it.rt.sizeDelta = new Vector2((160 + 340 * miss) * k, 14 + 10 * miss);
                it.img.color = Fx.Hdr(Steel, k * fade);
            }, 0, true));
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Plum, 0.7f);
            if (s.charImg != null && s.At(0.3f, "gather"))
            {
                var at = s.ToPlay(s.charImg, Blade);
                var m = Fx.Motes(Lilac, Steel); m.count = 12 + Mathf.RoundToInt(16 * miss); m.inward = 260; m.orbit = 0; m.lifeMin = 0.3f; m.lifeMax = 0.4f; m.sizeMin = 6; m.sizeMax = 12;
                s.Own(Fx.Emit(FxLayer.CineFront, at, m));
            }
            if (s.At(0.62f, "beat"))
            {
                // the silent beat: one hairline of light lies across the boss along the coming cut
                var at = s.Boss;
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), at, new Vector2(10, 3), Fx.Hdr(Steel, 0), FxMat.Add(3f), 9f, (it, p) =>
                {
                    if (s.impacted) { it.img.color = Fx.Hdr(Steel, 0); return; }
                    float k = Ease.OutCubic(s.Win(0.66f, 0.86f));
                    it.rt.localRotation = Quaternion.Euler(0, 0, CutAngle);
                    it.rt.sizeDelta = new Vector2(80 + (420 + 400 * miss) * k, 3);
                    it.img.color = Fx.Hdr(Steel, 0.9f * k);
                }, 0, true));
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            if (sp.Has("miss")) miss = Mathf.Clamp01((float)sp.Num("miss"));
            var at = s.Boss;
            var dir = new Vector2(Mathf.Cos(CutAngle * Mathf.Deg2Rad), Mathf.Sin(CutAngle * Mathf.Deg2Rad));

            Fx.ImpactFrame(Plum, at, Lilac, s.BossTargets, miss > 0.4f ? 3 : 2, miss > 0.6f, kit: true);
            s.S.Shake(4 + Mathf.RoundToInt(2 * miss), dir);
            s.S.HitStop(miss > 0.5f ? 3 : 2);
            s.S.Punch(at, 1.0f + 0.6f * miss);
            s.S.PostPulse(0.7f + 0.5f * miss);

            // the cut: a crescent swept across the boss, sized by miss, with a hard white core line
            float wide = 360 + 900 * miss, tall = 60 + 300 * miss;
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), at, new Vector2(wide, tall), Fx.Hdr(Lilac, 0), FxMat.Add(3.5f), 0.3f, (it, p) =>
            {
                float k = Ease.OutExpo(Mathf.Clamp01(p * 3f));
                it.rt.localRotation = Quaternion.Euler(0, 0, CutAngle);
                it.rt.sizeDelta = new Vector2(wide * (0.3f + 0.7f * k), tall);
                it.rt.anchoredPosition = at + dir * (1 - k) * -120;
                it.img.color = Fx.Hdr(Color.Lerp(Steel, Lilac, p), 1 - Ease.InQuad(p));
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), at, new Vector2(wide, 6), Fx.Hdr(Steel, 1), FxMat.Add(4.5f), 0.14f, (it, p) =>
            {
                it.rt.localRotation = Quaternion.Euler(0, 0, CutAngle);
                it.rt.sizeDelta = new Vector2(wide * 1.1f, (6 + 10 * miss) * (1 - p));
                it.img.color = Fx.Hdr(Steel, 1 - p);
            }, 0, true));
            Fx.Glow(FxLayer.Impact, at, Lilac, 500 + 500 * miss, 0.3f, 3f, 0, 0.08f);
            var sparks = Fx.Sparks(Steel, Lilac); sparks.count = 16 + Mathf.RoundToInt(24 * miss); sparks.angle = CutAngle; sparks.arc = 40; sparks.speedMax = 1600; sparks.gravity = 400;
            Fx.Emit(FxLayer.Impact, at, sparks);
            var back = sparks.Clone(); back.angle = CutAngle + 180;
            Fx.Emit(FxLayer.Impact, at, back);

            // result: the seam of light across the boss holds, then closes from both ends
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Spark), at, new Vector2(10, 10), Fx.Hdr(Lilac, 0), FxMat.Add(3f), 9f, (it, p) =>
            {
                float since = s.SinceImpact;
                float open = Ease.Win(since, 0.03f, 0.08f) * (1 - Ease.InCubic(Ease.Win(since, 0.18f, 0.42f)));
                it.rt.localRotation = Quaternion.Euler(0, 0, CutAngle);
                it.rt.sizeDelta = new Vector2((300 + 260 * miss) * open, 10 + 18 * miss);
                it.img.color = Fx.Hdr(Color.Lerp(Steel, Lilac, 0.5f), open);
            }, 0, true));
            var chips = Fx.Shards(new Color(0.18f, 0.1f, 0.26f), Lilac).Count(6 + Mathf.RoundToInt(10 * miss));
            Fx.Emit(FxLayer.Impact, at, chips);

            if (miss > 0.05f && s.fx != null && s.fx.Numbers != null && s.sp.Hit > 0)
            {
                double mul = (s.sp.Hit + s.sp.Pow * miss) / s.sp.Hit;
                s.fx.Numbers.Pop("NIGHT CUT x" + mul.ToString("0.0"), at + new Vector2(0, -230), Lilac, 40, 0.6f, 60, 1.3f, FxLayer.Numbers, 0.12f);
            }
            Fx.Flash(Lilac, 0.15f + 0.2f * miss);
        }
    }
}
