using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// revive (Brann Ashward, Rekindle; Ember, Legendary). Part 10 payoff, after the cut-in band: during the band the
    /// portraits of the fallen cards smoulder as dim coal and a few embers drift off them. Brann's lantern lifts to just
    /// above his card as the name card slides out (0.6), with an additive halo, and at the cut (0.64 to 0.88) an additive
    /// beam from it sweeps a band of warm light along the card row from left to right; each fallen card the light
    /// crosses catches: a coal glow pulses twice on its portrait and sparks are thrown up. At the hit each fallen card
    /// hops up, gets a flame crown, an ember shock, a warm wash on the portrait and an additive glow column standing on its card top with round embers rising through it; the living get a
    /// feathered amber glow round the card edge and a few rising motes (the heal number reads on top). The boss takes a
    /// small ember flare. With nobody down the column rises on Brann's own card so the cast still reads. Shapes and
    /// helpers are in <see cref="ReviveSig"/>; numbers in <see cref="ReviveTuning"/>. No text is covered: the column
    /// starts at the card top, above the name, and the light over text is additive.
    /// </summary>
    public sealed class Revive : AbilityFx
    {
        public override string Kind => "revive";
        readonly List<int> fallen = new List<int>();
        readonly List<int> standing = new List<int>();
        float[] caughtT = new float[0];
        ReviveSig.LanternRig lantern;
        ReviveSig.Beam beam;
        FxItem sweep;

        public override void Begin(CineShot s)
        {
            // read who is down now: by the impact the rules have already raised them
            var u = Tuning<ReviveTuning>.I;
            var g = s.G;
            caughtT = new float[g.team.Length];
            for (int i = 0; i < g.team.Length; i++)
            {
                caughtT[i] = -1;
                if (KindsBKit.Downed(g, i)) fallen.Add(i);
                else if (KindsBKit.Standing(g, i)) standing.Add(i);
            }
            if (s.S == null) return;
            var times = caughtT;
            foreach (int i in fallen)
            {
                int slot = i; var at = HeroesFx.Card(i) + u.portraitOffset; float ph = i * 1.7f;
                Color coal = u.coal, deep = u.deep, gold = u.gold;
                float dimA = u.coalDimAlpha, hotA = u.coalHotAlpha, glintA = u.coalGlintAlpha, flick = u.coalFlicker, catchT = Mathf.Max(0.01f, u.coalCatchTime);
                float Heat() => times[slot] < 0 ? 0 : Ease.OutQuad(Mathf.Clamp01((s.t - times[slot]) / catchT));
                float Flicker() => 1 - flick * (0.5f + 0.5f * Mathf.Sin(s.t * 23f + ph) * Mathf.Sin(s.t * 7.3f + ph * 2));
                float Shown() => Ease.OutQuad(s.Win(0.08f, 0.3f)) * (1 - s.Win(0.9f, 0.96f));
                // the dim coal on the portrait, flaring when the light reaches it (the after-hit coal takes over at 0.9)
                s.Own(s.S.Sprite(FxLayer.Impact, ReviveSig.CoalBody, at, Vector2.one * u.coalSize, Fx.Hdr(coal, 0), FxMat.Alpha(1f), 9f, (it, p) =>
                {
                    float h = Heat();
                    it.img.color = Fx.Hdr(Color.Lerp(coal, deep, h), Mathf.Lerp(dimA, hotA, h) * Flicker() * Shown());
                }, 0, true));
                s.Own(s.S.Sprite(FxLayer.Impact, ReviveSig.CoalVeins, at, Vector2.one * u.coalSize, Fx.Hdr(deep, 0), FxMat.Add(1f), 9f, (it, p) =>
                {
                    float h = Heat();
                    it.img.color = Fx.Hdr(Color.Lerp(deep, gold, h), Mathf.Lerp(0.25f, glintA, h) * Flicker() * Shown());
                }, 0, true));
            }
            // the sweep pieces first (the beam puts itself at the bottom of the layer), then the lantern over them
            beam = ReviveSig.NewBeam(s, u, u.gold);
            sweep = s.Own(s.S.Sprite(FxLayer.Impact, ReviveSig.Band, new Vector2(-500, u.sweepY), u.sweepSize, Fx.Hdr(u.gold, 0), FxMat.Alpha(1f), 9f, null, 0, true));
            lantern = ReviveSig.Lantern(s, u);
            ReviveSig.Pose(lantern, u, s.Card + u.lanternFrom, 0.7f, 0, 0, 0, 0);
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<ReviveTuning>.I;
            var g = s.G;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.deep * u.vignetteDim, s.Win(0.12f, 0.45f));
            if (s.At(0.14f, "smoulder"))
                foreach (int i in fallen)
                {
                    // a few embers drift off the dim coals while the band plays
                    var e = Fx.Embers(u.deep, u.coal); e.rate = u.smoulderRate; e.duration = 0.5f; e.radius = 70; e.gravity = -260;
                    e.lifeMin = 0.5f; e.lifeMax = 0.8f; e.sizeMin = 6; e.sizeMax = 12; e.intensity = 1f;
                    s.Own(Fx.Emit(FxLayer.Impact, HeroesFx.Card(i) + u.columnBase, e));
                }

            // the sweep: left of the first card to right of the last
            int n = Mathf.Max(1, g.team.Length);
            float xFrom = HeroesFx.Card(0).x - u.sweepOver, xTo = HeroesFx.Card(n - 1).x + u.sweepOver;
            float run = Ease.InOutSine(s.Win(u.sweepTime.x, u.sweepTime.y));
            float xs = Mathf.Lerp(xFrom, xTo, run);
            float on = s.Win(u.sweepTime.x, u.sweepTime.x + 0.04f) * (1 - s.Win(u.sweepTime.y - 0.02f, u.sweepTime.y + 0.04f));

            // the lantern: lifts, bobs, leans after the light, flares at the release and at the hit, then goes
            var home = s.Card;
            float lift = s.Win(u.lanternLift.x, u.lanternLift.y);
            var centre = home + Vector2.Lerp(u.lanternFrom, u.lanternTo, Ease.OutBack(lift, 1.3f)) + new Vector2(0, 6 * Mathf.Sin(s.t * 5f));
            float la = s.Win(u.lanternLift.x, u.lanternLift.x + 0.04f) * (1 - s.Win(u.lanternOut.x, u.lanternOut.y));
            float lean = on > 0 ? -u.lanternTilt * Mathf.Clamp((xs - centre.x) / 400f, -1, 1) * on : 0;
            float glow = Mathf.Clamp01(Mathf.Max(1 - Mathf.Abs(s.t - 0.7f) / 0.08f, 1 - Mathf.Abs(s.t - 0.92f) / 0.1f));
            float flick = 0.5f + 0.5f * Mathf.Sin(s.t * 29f) * Mathf.Sin(s.t * 11f);
            ReviveSig.Pose(lantern, u, centre, 0.7f + 0.3f * Ease.OutCubic(lift), lean, la, glow, flick);

            if (sweep != null && sweep.Alive)
            {
                sweep.rt.anchoredPosition = new Vector2(xs, u.sweepY);
                sweep.img.color = Fx.Hdr(u.gold, u.sweepAlpha * on);
            }
            if (beam != null && lantern != null)
                beam.Set(lantern.Mouth(u), new Vector2(xs, u.beamFootY), u.beamWidth.x, u.beamWidth.y, u.beamAlpha.x * on * la, u.beamAlpha.y * on * la);

            // a fallen card catches when the light reaches it
            if (on > 0 && !s.impacted)
                foreach (int i in fallen)
                {
                    var c = HeroesFx.Card(i);
                    if (xs < c.x || caughtT[i] >= 0) continue;
                    caughtT[i] = s.t;
                    ReviveSig.Catch(c + u.portraitOffset, u);
                }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<ReviveTuning>.I;
            // the boss: a small ember flare (Rekindle hits for little)
            var at = s.Boss;
            Fx.ImpactFrame(s.shadow, at, u.ember, s.BossTargets, 1, false, 0.7f, kit: true);
            s.S.Shake(3, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.7f);
            ReviveSig.BossFlare(at, u);
            var ash = Fx.Smoke(u.ash); ash.count = u.ashCount; ash.lifeMin = 0.5f; ash.lifeMax = 0.7f;
            Fx.Emit(FxLayer.Impact, at, ash);

            // the star: a glow column on each fallen card, left to right
            if (fallen.Count > 0)
                for (int q = 0; q < fallen.Count; q++)
                {
                    int i = fallen[q]; var c = HeroesFx.Card(i); float d = q * u.columnStagger;
                    ReviveSig.Wash(c + u.portraitOffset, d, u);
                    ReviveSig.Hop(s, i, d, u);
                    var foot = HeroesFx.CardFeet(i) + u.columnBase;
                    ReviveSig.Rise(foot, d, u);
                    ReviveSig.Column(foot, 1f, d, u);
                }
            else
            {
                var foot = HeroesFx.CardFeet(s.slot) + u.columnBase;
                ReviveSig.Rise(foot, 0, u, u.aloneScale);
                ReviveSig.Column(foot, u.aloneScale, 0, u);
            }

            // a soft amber heal on everyone still standing
            foreach (int i in standing)
            {
                if (fallen.Count == 0 && i == s.slot) continue;
                ReviveSig.Heal(HeroesFx.Card(i), u.healDelay, u);
            }
        }

        public override float ResultShotDelay => 0.2f;
    }
}
