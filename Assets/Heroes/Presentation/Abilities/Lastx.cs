using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// lastx (Ione Duskward, Night Cut). Wind-up as storyboard section 4: fallen cards glow faintly, a blade glint gathers on
    /// her in the band. The payoff (pieces in <see cref="LastxSig"/>): as the band shuts the screen falls to dusk, violet
    /// over plum black, deeper the more the team is hurt. One long silver crescent is drawn across the boss (a second and a
    /// third at other angles as the team loses health), then a beat where nothing moves but a sheen running along the
    /// blade. At the hit every cut opens with violet light: a soft deep-violet glow, an added violet spill and body and a
    /// pale lilac core, thin enough that the boss shows through, the boss washed violet and dusk shards thrown along the
    /// cut. The light is gone before the captions settle. Longer cuts and more of them (three at most) the more health is
    /// lost. IF in
    /// plum and lilac, shake S4 to S6 and hit-stop H2 to H3 with <c>miss</c>; a small bonus chip shows what lost health added.
    /// </summary>
    public sealed class Lastx : AbilityFx
    {
        public override string Kind => "lastx";
        float miss;
        int cuts;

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
            cuts = LastxSig.CutCount(u, miss);
            // the dusk falls as the band shuts, under the band and the cut
            LastxSig.Dusk(s, u, miss);
            // fallen team sigils glow in the dark, alpha blended so the names and hp on the card still read through
            var g = s.G;
            if (g != null && g.team != null)
                for (int i = 0; i < g.team.Length; i++)
                {
                    if (g.team[i].Hp > 0) continue;
                    var col = HeroesPalette.Glow(g.team[i].C); var at = HeroesFx.Card(i);
                    s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Star), at, Vector2.one * u.sigilStart, Fx.Hdr(col, 0), FxMat.Alpha(), 9f, (it, p) =>
                    {
                        float k = s.Win(0.15f, 0.45f) * (1 - s.Win(0.85f, 1.0f));
                        it.rt.sizeDelta = Vector2.one * (u.sigilSize + u.sigilPulse * Mathf.Sin(s.t * u.sigilPulseSpeed));
                        it.img.color = Fx.Hdr(col, u.sigilAlpha * k);
                    }, 0, true));
                }
            // the silver cuts, laid now and drawn on the timeline from drawStart
            for (int i = 0; i < cuts; i++) LastxSig.Blade(s, u, i, miss);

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
            if (s.impacted) return;   // every beat here is wind-up; the cuts draw and hold on their own ticks
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.plum, u.vignetteMix);
            if (s.charImg != null && s.At(0.3f, "gather"))
            {
                var at = s.ToPlay(s.charImg, u.blade);
                var m = Fx.Motes(u.lilac, u.steel); m.count = u.moteCount + Mathf.RoundToInt(u.moteCountGain * miss); m.inward = u.moteInward; m.orbit = u.moteOrbit; m.lifeMin = u.moteLifeMin; m.lifeMax = u.moteLifeMax; m.sizeMin = u.moteSizeMin; m.sizeMax = u.moteSizeMax;
                s.Own(Fx.Emit(FxLayer.CineFront, at, m));
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<LastxTuning>.I;
            if (sp.Has("miss")) miss = Mathf.Clamp01((float)sp.Num("miss"));
            var at = s.Boss;
            float ang = u.cuts != null && u.cuts.Length > 0 && u.cuts[0] != null ? u.cuts[0].angle : -16f;
            var dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));

            Fx.ImpactFrame(u.plum, at, u.lilac, s.BossTargets, miss > 0.4f ? 3 : 2, miss > 0.6f, kit: true);
            s.S.Shake(4 + Mathf.RoundToInt(2 * miss), dir);
            s.S.HitStop(miss > 0.5f ? 3 : 2);
            s.S.Punch(at, u.punchMin + u.punchGain * miss);
            s.S.PostPulse(0.7f + 0.5f * miss);

            // back to front: the plate (when there is one), the boss washed violet, every cut's soft glow, then every cut's
            // added light, and the dark patch under the big number last so the number keeps its contrast
            LastxSig.Plate(s, u);
            LastxSig.BossLit(s, u);
            for (int i = 0; i < cuts; i++) LastxSig.Open(s, u, i, miss, false);
            for (int i = 0; i < cuts; i++) LastxSig.Open(s, u, i, miss, true);
            LastxSig.Backing(s, u);

            // lilac sparks and dark dusk shards thrown both ways along the first cut
            var sparks = Fx.Sparks(u.sparkCore, u.sparkGlow); sparks.count = u.sparkCount + Mathf.RoundToInt(u.sparkCountGain * miss); sparks.angle = ang; sparks.arc = u.sparkArc; sparks.speedMax = u.sparkSpeedMax; sparks.gravity = u.sparkGravity; sparks.intensity = u.sparkIntensity;
            Fx.Emit(FxLayer.Impact, at, sparks);
            var back = sparks.Clone(); back.angle = ang + 180;
            Fx.Emit(FxLayer.Impact, at, back);
            var chips = Fx.Shards(u.chipColour, u.lilac).Count(u.chipCount + Mathf.RoundToInt(u.chipCountGain * miss));
            chips.speedMax = u.shardSpeedMax;
            Fx.Emit(FxLayer.Impact, at, chips);

            if (miss > 0.05f && s.fx != null && s.fx.Numbers != null && s.sp.Hit > 0)
            {
                double mul = (s.sp.Hit + s.sp.Pow * miss) / s.sp.Hit;
                s.fx.Numbers.Pop("NIGHT CUT x" + mul.ToString("0.0"), at + u.chipOffset, u.lilac, u.chipSize, u.chipLife, u.chipRise, u.chipPop, FxLayer.Numbers, u.chipDelay);
            }
        }
    }
}
