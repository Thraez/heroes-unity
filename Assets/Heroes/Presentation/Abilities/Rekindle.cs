using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// rekindle (Brann Ashward, Rekindle, banked). Raises the fallen and heals the rest; healing a hero has no room for
    /// becomes a shield. Revive's fire, aimed at the hero figures on the stage.
    /// Wind-up: the fallen heroes smoulder (a dim coal tint over each figure). Brann's lantern (the painted prop-lantern
    /// when it is there) lifts above his head with a warm halo, and at the cut a band of lantern light sweeps along the
    /// heroes left to right; each fallen hero it crosses catches with a coal glow and sparks (revive's catch).
    /// Impact (0.9): a small ember flare on the boss. Each fallen hero hops up through revive's glow column and rising
    /// embers from its feet on the ledge, with a gold tint over the figure. The standing get an amber tint and a few motes.
    /// The banked: a beat later an amber shell hardens round each hero that had healing to spare (a rim behind the
    /// figure and a ring), the picture of the shield its bar now shows. The banked slots come from the rules' event.
    /// No text is covered: the light over the figures is additive and the strips on the ledge stay clear.
    /// </summary>
    public sealed class Rekindle : AbilityFx
    {
        public override string Kind => "rekindle";
        readonly List<int> fallen = new List<int>(), standing = new List<int>();
        readonly HashSet<int> caught = new HashSet<int>();
        FxItem lantern, halo, sweep;

        public override void Begin(CineShot s)
        {
            fallen.Clear(); standing.Clear(); caught.Clear(); lantern = halo = sweep = null;
            var g = s.G; var r = Tuning<ReviveTuning>.I; var u = Tuning<RekindleTuning>.I;
            for (int i = 0; i < g.team.Length; i++) { if (KindsBKit.Downed(g, i)) fallen.Add(i); else if (KindsBKit.Standing(g, i)) standing.Add(i); }
            if (s.S == null) return;
            foreach (int i in fallen)
            {
                var col = new Color(r.coal.r, r.coal.g, r.coal.b, 1);
                s.Own(s.fx.FigureGlow(i, col, 1.2f, p => u.smoulderAlpha * Ease.OutQuad(s.Win(0.08f, 0.3f)) * (1 - s.Win(0.88f, 0.94f)), 1f, false, false, 1f, 0, true));
            }
            var art = FxArt.Get("prop-lantern");
            halo = s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), HeroesFx.CardHead(s.slot), Vector2.one * u.haloSize, Fx.Hdr(r.gold, 0), FxMat.Add(1.5f), 9f, null, 0, true));
            lantern = s.Own(s.S.Sprite(FxLayer.Impact, art != null ? art : FxTex.Get(FxShape.Glow), HeroesFx.CardHead(s.slot), Vector2.one * u.lanternSize, art != null ? new Color(1, 1, 1, 0) : Fx.Hdr(r.emberHot, 0), art != null ? FxMat.Alpha() : FxMat.Add(2f), 9f, null, 0, true));
            sweep = s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), new Vector2(-2000, HeroesFx.Card(0).y), u.sweepSize, Fx.Hdr(r.gold, 0), FxMat.Add(1.4f), 9f, null, 0, true));
        }

        public override void Tick(CineShot s)
        {
            var r = Tuning<ReviveTuning>.I; var u = Tuning<RekindleTuning>.I; var g = s.G;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, r.deep * r.vignetteDim, s.Win(0.12f, 0.45f));
            // the lantern: lifts above Brann's head from 0.5, bobs, flares at the release and at the hit, then fades
            float lift = Ease.OutBack(s.Win(0.5f, 0.64f), 1.3f), la = s.Win(0.5f, 0.55f) * (1 - s.Win(0.98f, 1.1f));
            var at = HeroesFx.CardHead(s.slot) + u.lanternOffset * lift + new Vector2(0, 6 * Mathf.Sin(s.t * 5f));
            float flare = Mathf.Clamp01(Mathf.Max(1 - Mathf.Abs(s.t - 0.66f) / 0.08f, 1 - Mathf.Abs(s.t - 0.92f) / 0.1f));
            if (lantern != null && lantern.Alive) { lantern.rt.anchoredPosition = at; lantern.img.color = lantern.img.sprite == FxTex.Get(FxShape.Glow) ? Fx.Hdr(r.emberHot, la) : new Color(1, 1, 1, la); }
            if (halo != null && halo.Alive) { halo.rt.anchoredPosition = at; halo.img.color = Fx.Hdr(r.gold, u.haloAlpha * la * (0.6f + 0.4f * flare)); }

            // the band of light along the heroes
            int n = Mathf.Max(1, g.team.Length);
            float xFrom = HeroesFx.Card(0).x - u.sweepOver, xTo = HeroesFx.Card(n - 1).x + u.sweepOver;
            float xs = Mathf.Lerp(xFrom, xTo, Ease.InOutSine(s.Win(u.sweepTime.x, u.sweepTime.y)));
            float on = s.Win(u.sweepTime.x, u.sweepTime.x + 0.04f) * (1 - s.Win(u.sweepTime.y - 0.02f, u.sweepTime.y + 0.04f));
            if (sweep != null && sweep.Alive) { sweep.rt.anchoredPosition = new Vector2(xs, HeroesFx.Card(0).y); sweep.img.color = Fx.Hdr(r.gold, u.sweepAlpha * on); }
            if (on > 0 && !s.impacted)
                foreach (int i in fallen)
                    if (xs >= HeroesFx.Card(i).x && caught.Add(i)) ReviveSig.Catch(HeroesFx.Card(i), r);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var r = Tuning<ReviveTuning>.I; var u = Tuning<RekindleTuning>.I;
            var boss = s.Boss;
            Fx.ImpactFrame(s.shadow, boss, r.ember, s.BossTargets, 1, false, 0.7f, kit: true);
            s.S.Shake(3, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.7f);
            ReviveSig.BossFlare(boss, r);

            Color gold = new Color(r.gold.r, r.gold.g, r.gold.b, 1), heal = new Color(r.heal.r, r.heal.g, r.heal.b, 1);
            for (int q = 0; q < fallen.Count; q++)
            {
                int i = fallen[q]; float d = q * r.columnStagger; var feet = HeroesFx.CardFeet(i) + r.columnBase;
                ReviveSig.Hop(s, i, d, r);
                ReviveSig.Rise(feet, d, r);
                ReviveSig.Column(feet, 1f, d, r);
                s.fx.FigureGlow(i, gold, 0.7f, p => 0.7f * Ease.Bump(p, 0.2f), 1f, false, true, 1.6f, d);
            }
            if (fallen.Count == 0) ReviveSig.Rise(HeroesFx.CardFeet(s.slot) + r.columnBase, 0, r, r.aloneScale);
            foreach (int i in standing)
            {
                s.fx.FigureGlow(i, heal, u.healLife, p => u.healTint * Ease.Bump(p, 0.25f), 1f, false, true, 1.3f);
                var body = HeroesFx.Card(i); var size = FightLayout.BodySize;
                for (int m = 0; m < u.healMotes; m++)
                    ReviveSig.Mote(body + new Vector2(Fx.Rand(-size.x * 0.4f, size.x * 0.4f), Fx.Rand(-size.y * 0.4f, 0)), Fx.Rand(120, 220), Fx.Rand(-20, 20), Fx.Rand(8, 14), Fx.Rand(0.5f, 0.8f), r.moteHot, r.coal, Fx.Rand(0, 0.15f));
            }

            // the banked shields: an amber shell hardens round each hero with healing to spare
            var banked = sp != null ? sp.Ints("banked") : null;
            var list = new List<int>();
            if (banked != null) list.AddRange(banked);
            else if (s.preview) list.AddRange(standing);
            var shell = new Color(u.shell.r, u.shell.g, u.shell.b, 1);
            foreach (int i in list)
            {
                float d = u.shellDelay;
                s.fx.FigureGlow(i, shell, u.shellLife, p => u.shellAlpha * Mathf.Clamp01(p / 0.12f) * (1 - Ease.InQuad(Mathf.Clamp01((p - 0.5f) / 0.5f))), u.shellScale, true, true, 2f, d);
                Fx.Ring(FxLayer.Impact, HeroesFx.Card(i), u.shell, u.shellRing.x * 0.5f, u.shellRing.y * 0.5f, u.shellRingLife, 2f, true, d, 1.3f);
            }
            AbilityNotes.Show(s, sp);
        }

        public override float ResultShotDelay => 0.3f;
    }
}
