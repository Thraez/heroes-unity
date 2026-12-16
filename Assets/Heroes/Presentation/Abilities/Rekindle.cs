using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// rekindle (Brann Ashward, Rekindle, banked). Raises the fallen and heals the rest; healing a hero has no room for
    /// becomes a shield. Revive's fire, aimed at the hero figures on the stage.
    /// Wind-up: the fallen heroes smoulder (a dim coal tint over each figure) while embers gather in the lantern Brann holds
    /// (BrannBand). At the cut (0.62) a coal leaves the lantern for every other hero and one for the boss; each trails
    /// embers and lands at the hit.
    /// Impact (0.9): one painted ember burst on the boss. Each fallen hero hops up in front of a painted burst and a flame,
    /// with a gold tint over the figure. The standing get a smaller flame behind them, an amber tint and a few motes.
    /// The banked: a beat later an amber edge hardens round each hero that had healing to spare, the picture of the shield
    /// its bar now shows. The banked slots come from the rules' event.
    /// Nothing is drawn over a figure but the two tints. Reduced motion: lines that brighten in place of the coals.
    /// </summary>
    public sealed class Rekindle : AbilityFx
    {
        public override string Kind => "rekindle";
        /// <summary>False for the old revive, which is the same picture without the banked shields.</summary>
        internal bool banks = true;
        readonly List<int> fallen = new List<int>(), standing = new List<int>();

        public override void Begin(CineShot s)
        {
            // read who is down now: by the impact the rules have already raised them
            fallen.Clear(); standing.Clear();
            var g = s.G; var r = Tuning<ReviveTuning>.I; var u = Tuning<RekindleTuning>.I;
            for (int i = 0; i < g.team.Length; i++) { if (KindsBKit.Downed(g, i)) fallen.Add(i); else if (KindsBKit.Standing(g, i)) standing.Add(i); }
            if (s.S == null) return;
            var col = new Color(r.coal.r, r.coal.g, r.coal.b, 1);
            foreach (int i in fallen)
                s.Own(s.fx.FigureGlow(i, col, 1.2f, p => u.smoulderAlpha * Ease.OutQuad(s.Win(0.08f, 0.3f)) * (1 - s.Win(0.88f, 0.94f)), 1f, false, false, 1f, 0, true));
        }

        public override void Tick(CineShot s)
        {
            var r = Tuning<ReviveTuning>.I; var k = Tuning<BandShotTuning>.I;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, r.deep * r.vignetteDim, s.Win(0.12f, 0.45f));
            if (s.impacted || !s.At(0.62f, "release")) return;
            BandShot.ToBoss(s, k.brann);
            foreach (int i in fallen) BandShot.Throw(s, k.brannEmber, s.Launch, HeroesFx.Card(i), BandShot.Release, BandShot.Hit, false);
            foreach (int i in standing) if (i != s.slot) BandShot.Throw(s, k.brannEmber, s.Launch, HeroesFx.Card(i), BandShot.Release, BandShot.Hit, false);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var r = Tuning<ReviveTuning>.I; var u = Tuning<RekindleTuning>.I; var k = Tuning<BandShotTuning>.I;
            s.S.Shake(3, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.7f);
            BandShot.Mark(s, k.brann, HeroHits.Looks.brann);

            Color gold = new Color(r.gold.r, r.gold.g, r.gold.b, 1), heal = new Color(r.heal.r, r.heal.g, r.heal.b, 1);
            for (int q = 0; q < fallen.Count; q++)
            {
                int i = fallen[q]; float d = q * r.columnStagger;
                ReviveSig.Hop(s, i, d, r);
                BandShot.Open(s.fx, i, "ember-burst", 0, k.brannRise.x, d, s.Calm);
                Motes(i, u.healMotes, r);
                s.fx.FigureGlow(i, gold, 0.7f, p => 0.7f * Ease.Bump(p, 0.2f), 1f, false, true, 1.6f, d);
            }
            // loose embers rise round everyone he raised, in one system; where they cannot fly the painted flame stands
            var risen = new List<Vector2>(); foreach (int i in fallen) risen.Add(HeroesFx.CardFeet(i) + Vector2.up * 30);
            if (risen.Count > 0) HeroHits.Bits(HeroHits.Looks.brannRaised, risen);
            foreach (int i in standing)
            {
                if (!HeroHits.Behind(HeroHits.Looks.brannHealed, s.fx, i, 0, i % 2 == 1)) BandShot.Open(s.fx, i, "ember-tongue", i, k.brannRise.y, 0, s.Calm);
                s.fx.FigureGlow(i, heal, u.healLife, p => u.healTint * Ease.Bump(p, 0.25f), 1f, false, true, 1.3f);
                Motes(i, u.healMotes, r);
            }
            if (!banks) return;

            // the banked shields: an amber edge hardens round each hero with healing to spare
            var banked = sp != null ? sp.Ints("banked") : null;
            var list = new List<int>();
            if (banked != null) list.AddRange(banked);
            else if (s.preview) list.AddRange(standing);
            var shell = new Color(u.shell.r, u.shell.g, u.shell.b, 1);
            foreach (int i in list)
                s.fx.FigureGlow(i, shell, u.shellLife, p => u.shellAlpha * Mathf.Clamp01(p / 0.12f) * (1 - Ease.InQuad(Mathf.Clamp01((p - 0.5f) / 0.5f))), u.shellScale, true, true, 1.2f, u.shellDelay);
            AbilityNotes.Show(s, sp);
        }

        static void Motes(int slot, int n, ReviveTuning r)
        {
            var body = HeroesFx.Card(slot); var size = FightLayout.BodySize;
            for (int m = 0; m < n; m++)
                ReviveSig.Mote(body + new Vector2(Fx.Rand(-size.x * 0.4f, size.x * 0.4f), Fx.Rand(-size.y * 0.4f, 0)), Fx.Rand(120, 220), Fx.Rand(-20, 20), Fx.Rand(8, 14), Fx.Rand(0.5f, 0.8f), r.moteHot, r.coal, Fx.Rand(0, 0.15f));
        }

        public override float ResultShotDelay => 0.3f;
    }
}
