using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// feed (Lio Briarshot, Overgrowth, fed). The convert storyboard with one change of meaning: the most common colour
    /// turns into the colour of the strongest ally (highest attack, ties to the left-most), not into Grove.
    /// Wind-up and hit are convert's: the bow, the thorn arrow that dives into the gems about to turn, the lash to the
    /// boss. The thorn marks on those gems lean to the ally's colour, so the player sees who is fed before the hit.
    /// Result: the growth wave runs out from the arrow as before, but every flower opens in the ally's colour over the
    /// ally's gem, and a vine runs from the arrow down to just above the fed ally's card, where one large flower in that
    /// colour opens and the card lights up (FeedSig). The wave and the vine run on the effect and real clocks, so they
    /// play out whole in the fast cutscene as well. Convert stays as it was for any hero still on the old kind.
    /// </summary>
    public class Feed : AbilityFx
    {
        public override string Kind => "feed";
        protected readonly List<int> targets = new List<int>();
        readonly List<FxItem> marks = new List<FxItem>();
        protected int from = -1, to = 2, ally = -1;
        protected int land = 12;
        FxItem arrow;
        Vector2 arrowA, arrowC, arrowB;

        /// <summary>The look of the thorn marks on the gems about to turn (feed leans them to the fed ally's colour).</summary>
        protected virtual ConvertTuning MarkTuning() => FeedSig.Tuned(to);

        // the board is frozen during the cine: this is the colour and the cells the rules will pick
        protected virtual void Scan(CineShot s)
        {
            targets.Clear(); from = -1; ally = -1; to = s.c;
            var g = s.G; if (g == null || g.gems == null) return;
            ally = FeedSig.Ally(g, s.slot);
            if (ally >= 0) to = g.team[ally].C;
            int n = 0;
            for (int c = 0; c < 5; c++)
            {
                if (c == to) continue;
                int k = 0; foreach (var x in g.gems) if (x == c) k++;
                if (k > n) { n = k; from = c; }
            }
            if (from >= 0) for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == from) targets.Add(j);
            land = Centre(targets);
        }

        // the converted cell nearest the middle of them all, so the wave spreads out evenly; the board centre with none
        protected static int Centre(List<int> cells)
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
            if (s.charImg == null) return;
            var u = Tuning<ConvertTuning>.I; Color Leaf = u.leaf, Sap = u.sap;
            var host = s.charImg;
            // the drawn bow: a green arc that bends tighter as the string pulls back
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Slash), Vector2.zero, Vector2.one * 10, Fx.Hdr(Leaf, 0), FxMat.Add(2.6f), 9f, (it, p) =>
            {
                if (host == null) return;
                float k = Ease.OutCubic(s.Win(0.15f, 0.55f));
                float fade = 1 - s.Win(0.6f, 0.65f);
                it.rt.anchoredPosition = s.ToPlay(host, u.bow);
                it.rt.localRotation = Quaternion.Euler(0, 0, 90);
                it.rt.sizeDelta = new Vector2(u.bowLength, u.bowBase + u.bowGain * k);
                it.img.color = Fx.Hdr(Color.Lerp(Leaf, Sap, k), Mathf.Min(1, k * 2) * fade);
            }, 0, true));
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;   // every beat here is wind-up or release
            var u = Tuning<ConvertTuning>.I; Color Leaf = u.leaf, Sap = u.sap;
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Leaf * u.vignetteDim, s.Win(0.15f, 0.5f));
            if (s.charImg != null && s.At(0.2f, "leaves"))
            {
                var m = Fx.Motes(Leaf, Sap); m.shape = FxShape.Leaf; m.count = u.leafCount; m.inward = u.leafInward; m.orbit = u.leafOrbit; m.lifeMin = u.leafLifeMin; m.lifeMax = u.leafLifeMax; m.sizeMin = u.leafSizeMin; m.sizeMax = u.leafSizeMax; m.spin = u.leafSpin;
                s.Own(Fx.Emit(FxLayer.CineFront, s.ToPlay(s.charImg, u.bow), m));
            }
            if (s.At(0.58f, "scan")) Scan(s);

            if (s.At(0.62f, "release"))
            {
                var src = s.CardTop + u.srcOffset;
                s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), src, Vector2.one * u.srcGlowSize, Fx.Hdr(Leaf, u.srcGlowAlpha), FxMat.Alpha(), 0.2f, (it, p) =>
                    it.img.color = Fx.Hdr(Leaf, u.srcGlowAlpha * (1 - Ease.InQuad(p))));
                var snap = new FxBurst { count = u.snapCount, lifeMin = u.snapLifeMin, lifeMax = u.snapLifeMax, speedMin = u.snapSpeedMin, speedMax = u.snapSpeedMax, sizeMin = u.snapSizeMin, sizeMax = u.snapSizeMax, angle = 90, arc = u.snapArc, gravity = u.snapGravity, shape = FxShape.Leaf, spin = u.snapSpin, additive = false, intensity = 1f, shrink = false }.Cols(u.petalColour, u.vineLight);
                snap.end = new Color(u.vineLight.r, u.vineLight.g, u.vineLight.b, 0);
                Fx.Emit(FxLayer.Impact, src, snap);
                arrow = s.Own(Flight(s, src, HeroesFx.Cell(land), u));
                s.S.Shake(1, Vector2.up);
            }
            // thorns close in on every gem about to turn, in a quick ripple, as the band shuts
            if (s.At(0.7f, "mark") && from >= 0)
            {
                var ut = MarkTuning();
                for (int i = 0; i < targets.Count; i++)
                    marks.Add(s.Own(ConvertSig.MarkThorns(s, HeroesFx.Cell(targets[i]), ut.markStagger * i, ut)));
            }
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
            // who is fed: the rules say so on the event (the scan is the fallback for a Lab preview)
            if (sp != null && sp.Has("to")) { to = Mathf.Clamp(sp.Int("to"), 0, 4); ally = sp.Has("ally") ? sp.Int("ally") : -1; }
            else if (!s.preview) ally = -1;   // a real cast where nothing turned feeds nobody
            var u = FeedSig.Tuned(to); Color Leaf = u.leaf;
            if (arrow != null && arrow.Alive) Object.Destroy(arrow.go);
            foreach (var m in marks) if (m != null && m.Alive) Object.Destroy(m.go);
            marks.Clear();

            // the cells the rules turned (the scan is the fallback for a Lab preview)
            var cells = sp != null ? sp.Ints("cells") : null;
            var list = new List<int>();
            if (cells != null) foreach (var j in cells) list.Add(j); else if (s.preview) list.AddRange(targets);
            int old = sp != null && sp.Has("from") ? sp.Int("from") : from;
            var landAt = HeroesFx.Cell(land);

            // the painted plate first, so everything else draws over it
            if (s.art != null && s.art.fx != null) ConvertSig.Plate(s.art.fx, u);

            // the boss: a short impact frame, thorns and a lash from the arrow
            var boss = s.Boss;
            Fx.ImpactFrame(s.shadow, boss, Leaf, s.BossTargets, 1, kit: true);
            s.S.Shake(4, Vector2.up);
            s.S.HitStop(2);
            s.S.PostPulse(0.7f);
            ConvertSig.BossThorns(boss, u);
            ConvertSig.Lash(landAt, boss - new Vector2(0, u.lashBelowBoss), u);
            var hitLeaves = new FxBurst { count = u.hitLeafCount, lifeMin = u.hitLeafLifeMin, lifeMax = u.hitLeafLifeMax, speedMin = u.hitLeafSpeedMin, speedMax = u.hitLeafSpeedMax, sizeMin = u.hitLeafSizeMin, sizeMax = u.hitLeafSizeMax, gravity = u.hitLeafGravity, shape = FxShape.Leaf, spin = u.hitLeafSpin, additive = false, intensity = 1f, shrink = false }.Cols(u.petalColour, u.vineLight);
            hitLeaves.end = new Color(u.vineLight.r, u.vineLight.g, u.vineLight.b, 0);
            Fx.Emit(FxLayer.Impact, boss, hitLeaves);

            // the board: the arrow sticks where it dived, thorns spring up round it, and the growth wave runs out from it
            var dir = BezD(arrowA, arrowC, arrowB, 1);
            float angle = dir.sqrMagnitude > 1e-4f ? Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg : -90;
            ConvertSig.LandBurst(landAt, u);
            ConvertSig.Overgrowth(land, list, old, s.G != null ? s.G.sg : null, s.G != null ? s.G.ice : null, u);
            ConvertSig.Stuck(landAt, angle, u);
            // the feed: a vine from the arrow to the fed ally's card and a flower in that ally's colour on it
            if (ally >= 0 && ally != s.slot) FeedSig.Vine(s.fx, landAt, ally, to, u);
        }
    }
}
