using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// lastx (Ione Duskward, Night Cut). Dusk gathers on the blade of the scythe she holds (IoneBand); at the cut (0.62) a
    /// painted crescent of it leaves the blade, trailing dusk, and crosses the boss at the hit.
    /// Impact (0.9): one painted cut on the boss, and a painted crescent across it at another angle for each further cut the
    /// team's lost health has earned (three cuts at most, longer the more is lost), with sparks and dusk shards thrown along
    /// the first. Shake S4 to S6 and hit-stop H2 to H3 grow with <c>miss</c>; a small bonus chip shows what lost health added.
    /// Reduced motion: the flight is a line that brightens.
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
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<LastxTuning>.I;
            if (s.impacted) return;
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.plum, u.vignetteMix);
            if (s.At(0.62f, "release")) BandShot.ToBoss(s, Tuning<BandShotTuning>.I.ione);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<LastxTuning>.I;
            if (sp.Has("miss")) miss = Mathf.Clamp01((float)sp.Num("miss"));
            var at = s.Boss;
            float ang = u.cuts != null && u.cuts.Length > 0 && u.cuts[0] != null ? u.cuts[0].angle : -16f;
            var dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));

            // every cut is a violet sweep along its own line, one after the other; at three the dark behind them bursts
            var looks = HeroHits.Looks; bool sweeps = HeroHits.Has(looks.ione);
            if (sweeps)
            {
                if (cuts >= 3) HeroHits.Sheet(looks.ioneNight, at);
                HeroHits.Bits(looks.ione[0], at);
                for (int i = 0; i < cuts; i++)
                {
                    var look = LastxSig.Look(u, i);
                    var it0 = HeroHits.Sheet(looks.ione[0], at + look.offset * 0.5f, default, null, 0.07f * i, look.scale, look.flip);
                    if (it0 != null) it0.rt.localRotation = Quaternion.Euler(0, 0, look.angle);
                }
                KindsBKit.PushBoss(s, dir, Tuning<BandShotTuning>.I.push, 0.4f);
            }
            else BandShot.Mark(s, Tuning<BandShotTuning>.I.ione);
            s.S.Shake(4 + Mathf.RoundToInt(2 * miss), dir);
            s.S.HitStop(miss > 0.5f ? 3 : 2);
            s.S.Punch(at, u.punchMin + u.punchGain * miss);
            s.S.PostPulse(0.7f + 0.5f * miss);

            // one more painted crescent for every further cut, then a dark patch under the big number so it keeps its contrast
            for (int i = 1; i < cuts && !sweeps; i++)
                BandShot.Burst(FxLayer.Impact, at, "dusk-slash", 0, LastxSig.Length(u, i, miss) * 0.7f, 0.5f + 0.06f * i, u.cuts != null && i < u.cuts.Length && u.cuts[i] != null ? u.cuts[i].angle : 50f - 100f * (i - 1));
            LastxSig.Backing(s, u);

            // lilac sparks and dark dusk shards thrown both ways along the first cut
            var sparks = Fx.Sparks(u.sparkCore, u.sparkGlow); sparks.count = u.sparkCount + Mathf.RoundToInt(u.sparkCountGain * miss); sparks.angle = ang; sparks.arc = u.sparkArc; sparks.speedMax = u.sparkSpeedMax; sparks.gravity = u.sparkGravity; sparks.intensity = u.sparkIntensity; sparks.Settle(4);
            Fx.Emit(FxLayer.Impact, at, sparks);
            var back = sparks.Clone(); back.angle = ang + 180;
            Fx.Emit(FxLayer.Impact, at, back);
            var chips = Fx.Shards(u.chipColour, u.lilac).Count(u.chipCount + Mathf.RoundToInt(u.chipCountGain * miss));
            chips.speedMax = u.shardSpeedMax;
            if (!ElementFx.Live(ElementFx.Shadow)) Fx.Emit(FxLayer.Impact, at, chips);

            if (miss > 0.05f && s.fx != null && s.fx.Numbers != null && s.sp.Hit > 0)
            {
                double mul = (s.sp.Hit + s.sp.Pow * miss) / s.sp.Hit;
                s.fx.Numbers.Pop("NIGHT CUT x" + mul.ToString("0.0"), at + u.chipOffset, u.lilac, u.chipSize, u.chipLife, u.chipRise, u.chipPop, FxLayer.Numbers, u.chipDelay);
            }
        }
    }
}
