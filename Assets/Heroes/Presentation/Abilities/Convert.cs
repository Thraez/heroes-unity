using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// convert (Lio Briarshot, Overgrowth). Storyboard section 5, part 10 payoff.
    /// Wind-up: the bow draws up in the portrait while leaves spiral in. As the band shuts, thorns close in on every gem
    /// of the colour about to turn, and Lio looses a thorn arrow (wood shaft, thorn head, leaf fletching) that lobs up from
    /// the card and dives into the middle of those gems, landing on the hit.
    /// Impact (0.9): the arrow sticks in the board and quivers, a ring of thorns springs out round it, and a thorny lash
    /// whips from it to the boss (IF 1 in forest fill, S4, H2), which bursts with thorns and leaves.
    /// Result: vines race out from the arrow cell to cell, coil round each old gem, squeeze it out, and a Grove flower
    /// opens where it was and falls away to show the Grove gem, in a wave outward from the arrow. The wave runs on the
    /// effect clock and is not owned by the shot, so it plays out whole in the fast cutscene as well.
    /// Code-drawn only (Lio has no painted plates yet); if an -fx plate is added to the art library it shows feathered
    /// over the board under the vines.
    /// </summary>
    public sealed class Convert : AbilityFx
    {
        public override string Kind => "convert";
        readonly List<int> targets = new List<int>();
        readonly List<FxItem> marks = new List<FxItem>();
        int from = -1;
        int land = 12;
        FxItem arrow;
        Vector2 arrowA, arrowC, arrowB;

        // the board is frozen during the cine: this is the colour and the cells the rules will pick
        void Scan(CineShot s)
        {
            targets.Clear(); from = -1;
            var g = s.G; if (g == null || g.gems == null) return;
            int n = 0;
            for (int c = 0; c < 5; c++)
            {
                if (c == s.c) continue;
                int k = 0; foreach (var x in g.gems) if (x == c) k++;
                if (k > n) { n = k; from = c; }
            }
            if (from >= 0) for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == from) targets.Add(j);
            land = Centre(targets);
        }

        // the converted cell nearest the middle of them all, so the wave spreads out evenly; the board centre with none
        static int Centre(List<int> cells)
        {
            if (cells.Count == 0) return 12;
            var m = Vector2.zero; foreach (var j in cells) m += HeroesFx.Cell(j); m /= cells.Count;
            int best = cells[0]; float bd = float.MaxValue;
            foreach (var j in cells) { float d = (HeroesFx.Cell(j) - m).sqrMagnitude; if (d < bd) { bd = d; best = j; } }
            return best;
        }

        public override void Begin(CineShot s)
        {
            Scan(s);
            marks.Clear(); arrow = null;
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;   // every beat here is wind-up or release
            var u = Tuning<ConvertTuning>.I; Color Leaf = u.leaf;
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Leaf * u.vignetteDim, s.Win(0.15f, 0.5f));
            if (s.At(0.58f, "scan")) Scan(s);

            if (s.At(0.62f, "release"))
            {
                var src = s.Launch;   // the prop of the caster's figure in the row
                s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), src, Vector2.one * u.srcGlowSize, Fx.Hdr(Leaf, u.srcGlowAlpha), FxMat.Alpha(), 0.2f, (it, p) =>
                    it.img.color = Fx.Hdr(Leaf, u.srcGlowAlpha * (1 - Ease.InQuad(p))));
                var snap = new FxBurst { count = u.snapCount, lifeMin = u.snapLifeMin, lifeMax = u.snapLifeMax, speedMin = u.snapSpeedMin, speedMax = u.snapSpeedMax, sizeMin = u.snapSizeMin, sizeMax = u.snapSizeMax, angle = 90, arc = u.snapArc, gravity = u.snapGravity, shape = FxShape.Leaf, spin = u.snapSpin, additive = false, intensity = 1f, shrink = false }.Cols(u.petalColour, u.vineLight);
                snap.end = new Color(u.vineLight.r, u.vineLight.g, u.vineLight.b, 0);
                Fx.Emit(FxLayer.Impact, src, s.Ruled(snap.Art("grove-leaf", 1f, 1.4f)));
                if (s.Calm)
                {
                    // Reduced motion: the path as a line, then the thorn standing in the board; nothing flies
                    arrowA = src; arrowB = HeroesFx.Cell(land); arrowC = ConvertSig.LobControl(arrowA, arrowB, u);
                    KindsBKit.PathLine(s, src, arrowB, Leaf, 0.62f, 0.9f, Tuning<BandShotTuning>.I.calmLine);
                }
                else arrow = s.Own(Flight(s, src, HeroesFx.Cell(land), u));
                s.S.Shake(1, Vector2.up);
            }
            // thorns close in on every gem about to turn, in a quick ripple, as the band shuts
            if (s.At(0.7f, "mark") && from >= 0)
                for (int i = 0; i < targets.Count; i++)
                    marks.Add(s.Own(ConvertSig.MarkThorns(s, HeroesFx.Cell(targets[i]), u.markStagger * i, u)));
        }

        /// <summary>
        /// The arrow in flight, placed from the shot's timeline (0.62 to 0.9), so it lands on the hit in the fast and
        /// the full cutscene alike: a lob up past the board and a dive into the landing cell, turned along its path, with
        /// a green streak behind it.
        /// </summary>
        FxItem Flight(CineShot s, Vector2 a, Vector2 b, ConvertTuning u)
        {
            arrowA = a; arrowB = b; arrowC = ConvertSig.LobControl(a, b, u);
            var host = s.S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true);
            ConvertSig.Anchor(host.rt);
            var trail = ConvertSig.Trail(host.rt, u);
            var body = s.S.Group(FxLayer.Impact, a, 9f, null, 0, true);
            body.rt.SetParent(host.rt, true);
            body.rt.anchorMin = body.rt.anchorMax = Vector2.zero;
            var parts = ConvertSig.Arrow(body.rt, u);
            Vector2 A = a, B = b, C = arrowC;
            host.tick = (it, p) =>
            {
                float k = s.Win(0.62f, 0.9f);
                float e = k * 0.75f + 0.25f * k * k;   // a touch faster into the dive
                var at = Bez(A, C, B, e);
                var d = BezD(A, C, B, Mathf.Max(0.01f, e));
                body.rt.anchoredPosition = at;
                body.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                ConvertSig.ArrowAlpha(parts, Mathf.Clamp01(k * 12));
                ConvertSig.LayTrail(trail, A, C, B, e, u.arrowTrailLength, u.arrowTrailWidth);
            };
            return host;
        }

        static Vector2 Bez(Vector2 a, Vector2 b, Vector2 c, float t) { float v = 1 - t; return v * v * a + 2 * v * t * b + t * t * c; }
        static Vector2 BezD(Vector2 a, Vector2 b, Vector2 c, float t) => 2 * (1 - t) * (b - a) + 2 * t * (c - b);

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<ConvertTuning>.I; Color Leaf = u.leaf;
            if (arrow != null && arrow.Alive) Object.Destroy(arrow.go);
            foreach (var m in marks) if (m != null && m.Alive) Object.Destroy(m.go);
            marks.Clear();

            // the cells the rules turned (the scan is the fallback for a Lab preview)
            var cells = sp != null ? sp.Ints("cells") : null;
            var list = new List<int>();
            if (cells != null) foreach (var j in cells) list.Add(j); else list.AddRange(targets);
            int old = sp != null && sp.Has("from") ? sp.Int("from") : from;
            var landAt = HeroesFx.Cell(land);

            // the painted plate first, so everything else draws over it
            if (s.art != null && s.art.fx != null) ConvertSig.Plate(s.art.fx, u);

            // the boss: one painted cut along the lash, thorns and the lash from the arrow
            var boss = s.Boss;
            var shot = Tuning<BandShotTuning>.I.lio; var whip = (boss - landAt).normalized;
            BandShot.Mark(s, shot, boss, whip, HeroHits.Looks.lio); KindsBKit.PushBoss(s, whip, Tuning<BandShotTuning>.I.push, 0.4f);
            s.S.Shake(4, Vector2.up);
            s.S.HitStop(2);
            s.S.PostPulse(0.7f);
            if (!HeroHits.Has(HeroHits.Looks.lio)) ConvertSig.BossThorns(boss, u);   // the roots come up under it instead
            ConvertSig.Lash(landAt, boss - new Vector2(0, u.lashBelowBoss), u);
            var hitLeaves = new FxBurst { count = u.hitLeafCount, lifeMin = u.hitLeafLifeMin, lifeMax = u.hitLeafLifeMax, speedMin = u.hitLeafSpeedMin, speedMax = u.hitLeafSpeedMax, sizeMin = u.hitLeafSizeMin, sizeMax = u.hitLeafSizeMax, gravity = u.hitLeafGravity, shape = FxShape.Leaf, spin = u.hitLeafSpin, additive = false, intensity = 1f, shrink = false }.Cols(u.petalColour, u.vineLight);
            if (ElementFx.Live(ElementFx.Leaf)) hitLeaves.count = Mathf.Max(1, hitLeaves.count / 2);   // the swirl brings its own
            hitLeaves.end = new Color(u.vineLight.r, u.vineLight.g, u.vineLight.b, 0);
            Fx.Emit(FxLayer.Impact, boss, s.Ruled(hitLeaves.Art("grove-leaf", 1f, 1.4f)));

            // the board: the arrow sticks where it dived, thorns spring up round it, and the growth wave runs out from it
            var dir = BezD(arrowA, arrowC, arrowB, 1);
            float angle = dir.sqrMagnitude > 1e-4f ? Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg : -90;
            ConvertSig.LandBurst(landAt, u);
            ConvertSig.Overgrowth(land, list, old, s.G != null ? s.G.sg : null, s.G != null ? s.G.ice : null, u);
            ConvertSig.Stuck(landAt, angle, u);
        }
    }
}
