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
        // colours, the blade spot and the cut angle live in LastxTuning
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
            var u = Tuning<LastxTuning>.I;
            miss = Miss(s);
            // the dark: a screen dim that deepens with miss, lifting after the cut
            s.Own(s.S.Sprite(FxLayer.CineBack, null, s.S.size / 2, s.S.size * u.dimScale, new Color(0, 0, 0, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float a = u.darkMax * miss * Ease.OutQuad(s.Win(0.05f, 0.45f));
                if (s.impacted) a *= 1 - Ease.Win(s.SinceImpact, 0.05f, 0.3f);
                it.img.color = new Color(u.plum.r, u.plum.g, u.plum.b, a);
            }, 0, true));
            // fallen team sigils glow in the dark
            var g = s.G;
            if (g != null)
                for (int i = 0; i < g.team.Length; i++)
                {
                    if (g.team[i].Hp > 0) continue;
                    var col = HeroesPalette.Glow(g.team[i].C); var at = HeroesFx.Card(i);
                    s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Star), at, Vector2.one * u.sigilStart, Fx.Hdr(col, 0), FxMat.Add(u.sigilIntensity), 9f, (it, p) =>
                    {
                        float k = s.Win(0.15f, 0.45f) * (1 - s.Win(0.85f, 1.0f));
                        it.rt.sizeDelta = Vector2.one * (u.sigilSize + u.sigilPulse * Mathf.Sin(s.t * u.sigilPulseSpeed));
                        it.img.color = Fx.Hdr(col, u.sigilAlpha * k);
                    }, 0, true));
                }
            if (s.charImg == null) return;
            var host = s.charImg;
            // a blade glint that draws itself along the edge, longer the more the team has lost
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Streak), Vector2.zero, new Vector2(10, 10), Fx.Hdr(u.steel, 0), FxMat.Add(u.glintIntensity), 9f, (it, p) =>
            {
                if (host == null) return;
                float k = Ease.OutCubic(s.Win(0.25f, 0.55f));
                float fade = 1 - s.Win(0.58f, 0.64f);
                it.rt.anchoredPosition = s.ToPlay(host, u.blade);
                it.rt.localRotation = Quaternion.Euler(0, 0, u.glintTilt);
                it.rt.sizeDelta = new Vector2((u.glintLengthMin + u.glintLengthGain * miss) * k, u.glintThickMin + u.glintThickGain * miss);
                it.img.color = Fx.Hdr(u.steel, k * fade);
            }, 0, true));
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<LastxTuning>.I;
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.plum, u.vignetteMix);
            if (s.charImg != null && s.At(0.3f, "gather"))
            {
                var at = s.ToPlay(s.charImg, u.blade);
                var m = Fx.Motes(u.lilac, u.steel); m.count = u.moteCount + Mathf.RoundToInt(u.moteCountGain * miss); m.inward = u.moteInward; m.orbit = u.moteOrbit; m.lifeMin = u.moteLifeMin; m.lifeMax = u.moteLifeMax; m.sizeMin = u.moteSizeMin; m.sizeMax = u.moteSizeMax;
                s.Own(Fx.Emit(FxLayer.CineFront, at, m));
            }
            if (s.At(0.62f, "beat"))
            {
                // the silent beat: one hairline of light lies across the boss along the coming cut
                var at = s.Boss;
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), at, new Vector2(10, 3), Fx.Hdr(u.steel, 0), FxMat.Add(u.hairIntensity), 9f, (it, p) =>
                {
                    if (s.impacted) { it.img.color = Fx.Hdr(u.steel, 0); return; }
                    float k = Ease.OutCubic(s.Win(0.66f, 0.86f));
                    it.rt.localRotation = Quaternion.Euler(0, 0, u.cutAngle);
                    it.rt.sizeDelta = new Vector2(u.hairLengthMin + (u.hairLength + u.hairLengthGain * miss) * k, u.hairThick);
                    it.img.color = Fx.Hdr(u.steel, u.hairAlpha * k);
                }, 0, true));
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<LastxTuning>.I;
            if (sp.Has("miss")) miss = Mathf.Clamp01((float)sp.Num("miss"));
            var at = s.Boss;
            var dir = new Vector2(Mathf.Cos(u.cutAngle * Mathf.Deg2Rad), Mathf.Sin(u.cutAngle * Mathf.Deg2Rad));

            Fx.ImpactFrame(u.plum, at, u.lilac, s.BossTargets, miss > 0.4f ? 3 : 2, miss > 0.6f, kit: true);
            s.S.Shake(4 + Mathf.RoundToInt(2 * miss), dir);
            s.S.HitStop(miss > 0.5f ? 3 : 2);
            s.S.Punch(at, u.punchMin + u.punchGain * miss);
            s.S.PostPulse(0.7f + 0.5f * miss);

            // the cut: a crescent swept across the boss, sized by miss, with a hard white core line
            float wide = u.wideMin + u.wideGain * miss, tall = u.tallMin + u.tallGain * miss;
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Slash), at, new Vector2(wide, tall), Fx.Hdr(u.lilac, 0), FxMat.Add(u.crescentIntensity), u.crescentLife, (it, p) =>
            {
                float k = Ease.OutExpo(Mathf.Clamp01(p * 3f));
                it.rt.localRotation = Quaternion.Euler(0, 0, u.cutAngle);
                it.rt.sizeDelta = new Vector2(wide * (0.3f + 0.7f * k), tall);
                it.rt.anchoredPosition = at + dir * (1 - k) * u.crescentSlide;
                it.img.color = Fx.Hdr(Color.Lerp(u.steel, u.lilac, p), 1 - Ease.InQuad(p));
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), at, new Vector2(wide, u.coreThick), Fx.Hdr(u.steel, 1), FxMat.Add(u.coreIntensity), u.coreLife, (it, p) =>
            {
                it.rt.localRotation = Quaternion.Euler(0, 0, u.cutAngle);
                it.rt.sizeDelta = new Vector2(wide * u.coreLengthScale, (u.coreThick + u.coreThickGain * miss) * (1 - p));
                it.img.color = Fx.Hdr(u.steel, 1 - p);
            }, 0, true));
            Fx.Glow(FxLayer.Impact, at, u.lilac, u.glowSize + u.glowSizeGain * miss, u.glowLife, u.glowIntensity, 0, 0.08f);
            var sparks = Fx.Sparks(u.steel, u.lilac); sparks.count = u.sparkCount + Mathf.RoundToInt(u.sparkCountGain * miss); sparks.angle = u.cutAngle; sparks.arc = u.sparkArc; sparks.speedMax = u.sparkSpeedMax; sparks.gravity = u.sparkGravity;
            Fx.Emit(FxLayer.Impact, at, sparks);
            var back = sparks.Clone(); back.angle = u.cutAngle + 180;
            Fx.Emit(FxLayer.Impact, at, back);

            // result: the seam of light across the boss holds, then closes from both ends
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Spark), at, new Vector2(10, 10), Fx.Hdr(u.lilac, 0), FxMat.Add(u.seamIntensity), 9f, (it, p) =>
            {
                float since = s.SinceImpact;
                float open = Ease.Win(since, 0.03f, 0.08f) * (1 - Ease.InCubic(Ease.Win(since, 0.18f, 0.42f)));
                it.rt.localRotation = Quaternion.Euler(0, 0, u.cutAngle);
                it.rt.sizeDelta = new Vector2((u.seamLength + u.seamLengthGain * miss) * open, u.seamThick + u.seamThickGain * miss);
                it.img.color = Fx.Hdr(Color.Lerp(u.steel, u.lilac, 0.5f), open);
            }, 0, true));
            var chips = Fx.Shards(u.chipColour, u.lilac).Count(u.chipCount + Mathf.RoundToInt(u.chipCountGain * miss));
            Fx.Emit(FxLayer.Impact, at, chips);

            if (miss > 0.05f && s.fx != null && s.fx.Numbers != null && s.sp.Hit > 0)
            {
                double mul = (s.sp.Hit + s.sp.Pow * miss) / s.sp.Hit;
                s.fx.Numbers.Pop("NIGHT CUT x" + mul.ToString("0.0"), at + u.chipOffset, u.lilac, u.chipSize, u.chipLife, u.chipRise, u.chipPop, FxLayer.Numbers, u.chipDelay);
            }
            Fx.Flash(u.lilac, u.flashAlpha + u.flashGain * miss);
        }
    }
}
