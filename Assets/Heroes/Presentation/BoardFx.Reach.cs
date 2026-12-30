using System;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// Touching specials reach for each other (rules switch fuselink, needs fusion): every two neighbouring special gems the
    /// rules would let you fuse lean a little toward each other, and a thin arc of light joins them, one thread in each gem's colour. It
    /// states a fact, so every pair looks alike whatever the two gems are. The arcs go when the board moves and come back when
    /// it rests. A held swap does not count as moving: the arc follows the gem. Display only.
    /// </summary>
    public sealed partial class BoardFx
    {
        // a link is known by its first cell and its direction: cell * 2 for the right neighbour, cell * 2 + 1 for the one below
        const int Reaches = 50;
        readonly List<(int a, int b)> reachPairs = new List<(int, int)>(40);
        readonly bool[] reachOn = new bool[Reaches], reachDropped = new bool[Reaches];
        readonly float[] reachK = new float[Reaches];
        readonly Vector2[] reachLean = new Vector2[FightLayout.MostCells], reachWant = new Vector2[FightLayout.MostCells];
        float reachClock, reachStill; ReachArcs reachArcs;

        static int ReachId(int a, int b) => Mathf.Min(a, b) * 2 + (Mathf.Abs(a - b) == 1 ? 0 : 1);

        /// <summary>Every pair of neighbouring specials that may fuse, each once, the lower cell first. Clears the list first.</summary>
        public static void FindReaches(Game g, List<(int a, int b)> into)
        {
            into.Clear();
            if (g?.lab == null || !g.lab.fuselink || !g.lab.fusion || g.gems == null || g.sg == null) return;
            for (int a = 0; a < g.gems.Length; a++)
            {
                if (!CanReach(g, a)) continue;
                if (a % 5 < 4 && CanReach(g, a + 1)) into.Add((a, a + 1));
                if (CanReach(g, a + 5)) into.Add((a, a + 5));
            }
        }

        static bool CanReach(Game g, int j) => j < g.gems.Length && g.sg[j] != 0 && g.gems[j] >= 0 && !Rules.FixedCell(g, j) && !(g.prime != null && g.prime[j]);

        /// <summary>Ends the link between two cells at once. It stays away until the board has moved and come to rest again.</summary>
        public void DropReach(int a, int b)
        {
            if (a < 0 || b < 0 || a >= FightLayout.Cells || b >= FightLayout.Cells || !Rules.GemAdj(a, b)) return;
            int id = ReachId(a, b); reachK[id] = 0; reachDropped[id] = true;
            if (reachArcs != null) reachArcs.Hide(id);
        }

        /// <summary>How much of the link between two cells shows, 0 to 1 (tests).</summary>
        public float ReachShown(int a, int b) => Rules.GemAdj(a, b) ? reachK[ReachId(a, b)] : 0;

        void ResetReach()
        {
            Array.Clear(reachOn, 0, Reaches); Array.Clear(reachDropped, 0, Reaches); Array.Clear(reachK, 0, Reaches);
            Array.Clear(reachLean, 0, 25); reachStill = 0;
            if (reachArcs != null) reachArcs.gameObject.SetActive(false);
        }

        bool BoardMoves(Game g)
        {
            if (!Rules.CanSwap(g)) return true;
            var tk = Tuning<BoardFxTuning>.I;
            for (int j = 0; j < FightLayout.Cells; j++)
                if (fallH[j] > 0 || swapT[j] < tk.swapTime || failT[j] < tk.failOut + tk.failBack || slamT[j] < tk.gather + tk.slamTime || bornT[j] < tk.bornTime) return true;
            return false;
        }

        void ReachTick(float dt)
        {
            var g = fx.G; if (g == null || S == null) return;
            FindReaches(g, reachPairs);
            if (reachPairs.Count == 0 && (reachArcs == null || !reachArcs.gameObject.activeSelf)) return;   // nothing to show and nothing on its way out
            var k = Tuning<ReachTuning>.I; bool calm = ReducedMotion, moves = BoardMoves(g);
            reachStill = moves ? 0 : reachStill + dt;
            if (!calm) reachClock += dt;
            if (moves) Array.Clear(reachDropped, 0, Reaches);
            Array.Clear(reachOn, 0, Reaches); Array.Clear(reachWant, 0, 25);
            if (reachStill >= k.restDelay)
                foreach (var (a, b) in reachPairs)
                {
                    int id = ReachId(a, b); if (reachDropped[id]) continue;
                    reachOn[id] = true;
                    if (calm) continue;
                    var to = (HeroesFx.Cell(b) - HeroesFx.Cell(a)).normalized * Mathf.Lerp(k.lean.x, k.lean.y, ReachBreath(id, k));
                    reachWant[a] += to; reachWant[b] -= to;
                }
            bool leaning = false;
            for (int j = 0; j < FightLayout.Cells; j++) { reachLean[j] = Vector2.MoveTowards(reachLean[j], reachWant[j], k.leanSpeed * dt); leaning |= reachLean[j] != Vector2.zero; }

            if (reachArcs == null) reachArcs = ReachArcs.Make(S.Layer(FxLayer.BoardFx), S.size, FxMat.Add(k.bright), Reaches);
            bool any = false;
            for (int id = 0; id < Reaches; id++)
            {
                float was = reachK[id];
                reachK[id] = Mathf.MoveTowards(was, reachOn[id] ? 1 : 0, dt / Mathf.Max(0.01f, reachOn[id] ? k.fadeIn : k.fadeOut));
                if (reachK[id] <= 0) { reachArcs.Hide(id); continue; }
                any = true;
                int a = id / 2, b = (id & 1) == 0 ? a + 1 : a + 5;
                ref var arc = ref reachArcs.links[id];
                if (reachOn[id]) { arc.colA = g.gems[a]; arc.colB = g.gems[b]; }   // a link on its way out keeps its colours, the gems may be new ones
                arc.a = HeroesFx.Cell(a) + Offset(a); arc.b = HeroesFx.Cell(b) + Offset(b);
                // held swaps pull a gem away or through its partner: the arc thins out as the two are not side by side any more
                float d = Vector2.Distance(arc.a, arc.b) / 200;
                float s = reachK[id]; arc.alpha = s * s * (3 - 2 * s) * Mathf.InverseLerp(0.5f, 0.8f, d) * Mathf.InverseLerp(1.6f, 1.15f, d) * (calm ? k.calmAlpha : 1);
                arc.breath = calm ? 0.5f : ReachBreath(id, k);
            }
            if (reachArcs.gameObject.activeSelf != (any || leaning)) reachArcs.gameObject.SetActive(any || leaning);
            if (any) reachArcs.Draw(reachClock, k);
        }

        /// <summary>0 to 1, slow and a little uneven, each pair in its own time.</summary>
        float ReachBreath(int id, ReachTuning k)
        {
            float t = reachClock * k.breath * 2 * Mathf.PI, at = id * 2.4f;
            return 0.5f + 0.34f * Mathf.Sin(t + at) + 0.16f * Mathf.Sin(t * 0.43f + at * 1.7f);
        }
    }

    /// <summary>All the arcs in one mesh, so nothing is made or thrown away while they live. Places are play px.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ReachArcs : MaskableGraphic
    {
        internal struct Link { public Vector2 a, b; public int colA, colB; public float alpha, breath; }
        internal Link[] links;
        const int Points = 18;
        readonly Vector2[] path = new Vector2[Points];
        float clock; ReachTuning k;

        internal static ReachArcs Make(RectTransform layer, Vector2 size, Material mat, int count)
        {
            var go = new GameObject("ReachArcs", typeof(RectTransform), typeof(CanvasRenderer)); var rt = (RectTransform)go.transform; rt.SetParent(layer, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero; rt.anchoredPosition = Vector2.zero; rt.sizeDelta = size;   // the whole play area, so nothing culls it
            rt.SetAsFirstSibling();   // under every other board effect
            var r = go.AddComponent<ReachArcs>(); r.raycastTarget = false; r.material = mat; r.links = new Link[count];
            FxMeshGuard.AddTo(go);
            return r;
        }

        internal void Hide(int id) { if (links[id].alpha <= 0) return; links[id].alpha = 0; SetVerticesDirty(); }

        internal void Draw(float time, ReachTuning tuning) { clock = time; k = tuning; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (links == null || k == null) return;
            for (int i = 0; i < links.Length; i++)
            {
                if (links[i].alpha <= 0) continue;
                // one thread in each gem's own colour, wandering round each other: one thread in both colours burnt out to white
                ref var l = ref links[i];
                Path(l, i * 7.31f); Strip(vh, l, l.colA, k.haze, k.hazeAlpha, 0, 1.2f); Strip(vh, l, l.colA, k.width, k.alpha, k.pale, 3);
                Path(l, i * 7.31f + 40); Strip(vh, l, l.colB, k.haze, k.hazeAlpha, 0, 1.2f); Strip(vh, l, l.colB, k.width, k.alpha, k.pale, 3);
            }
        }

        static float Noise(float x, float y) => Mathf.Clamp01(Mathf.PerlinNoise(x, y)) * 2 - 1;

        void Path(in Link l, float seed)
        {
            Vector2 d = (l.b - l.a).normalized, n = new Vector2(-d.y, d.x);
            // the hop: time jumps ahead for a moment, at uneven gaps, so the arc springs to another shape and wanders on from there
            float w = clock / Mathf.Max(0.05f, k.hop.x) + seed; w += 0.4f * Mathf.Sin(w * 1.7f);
            float hop = Mathf.Floor(w) + Mathf.SmoothStep(0, 1, (w - Mathf.Floor(w)) * k.hop.x / Mathf.Max(0.01f, k.hop.y));
            float slow = clock * k.speed.x + hop * 0.6f, fast = clock * k.speed.y + hop * 1.1f;
            Vector2 p = l.a + Turn(d, n, Noise(seed, slow) * k.anchorDrift) * k.anchor, q = l.b - Turn(d, n, Noise(seed + 9, slow) * k.anchorDrift) * k.anchor;
            float bow = Mathf.Clamp(Noise(seed + 17, slow) * 1.8f, -1, 1) * k.bow;
            for (int i = 0; i < Points; i++)
            {
                float u = i / (Points - 1f), env = Mathf.Sin(Mathf.PI * u);
                float kink = Noise(u * 3.2f + seed, fast) + 0.5f * Noise(u * 7.5f - seed, fast * 1.9f + 5);
                path[i] = Vector2.Lerp(p, q, u) + n * (env * (bow + kink * k.crackle));
            }
        }

        static Vector2 Turn(Vector2 d, Vector2 n, float degrees) { float r = degrees * Mathf.Deg2Rad; return d * Mathf.Cos(r) + n * Mathf.Sin(r); }

        // Three points across: clear, full, clear, so both the thread and the light round it have soft sides.
        void Strip(VertexHelper vh, in Link l, int col, float width, float alpha, float pale, float ends)
        {
            int from = vh.currentVertCount;
            Color body = Color.Lerp(HeroesPalette.Core(col), HeroesPalette.Glow(col), pale);
            for (int i = 0; i < Points; i++)
            {
                float u = i / (Points - 1f), mid = Mathf.Sin(Mathf.PI * u);
                var t = path[Mathf.Min(Points - 1, i + 1)] - path[Mathf.Max(0, i - 1)]; t = t.sqrMagnitude < 1e-6f ? Vector2.right : t.normalized;
                var n = new Vector2(-t.y, t.x) * (width * 0.5f * Mathf.Lerp(1, Mathf.Lerp(k.thinMiddle, 1, l.breath), mid));
                var c = body; c.a = alpha * l.alpha * Mathf.Clamp01(mid * ends); var e = c; e.a = 0;
                vh.AddVert(path[i] - n, e, Vector2.zero); vh.AddVert(path[i], c, Vector2.zero); vh.AddVert(path[i] + n, e, Vector2.zero);
                if (i == 0) continue;
                int v = from + i * 3;
                vh.AddTriangle(v - 3, v, v + 1); vh.AddTriangle(v - 3, v + 1, v - 2); vh.AddTriangle(v - 2, v + 1, v + 2); vh.AddTriangle(v - 2, v + 2, v - 1);
            }
        }
    }
}
