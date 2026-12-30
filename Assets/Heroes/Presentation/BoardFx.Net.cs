using System.Collections.Generic;
using Heroes.Presentation.Abilities;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Cast Net on the board (Pell). A net of knots and ropes opens out of his hands over the whole board while he casts; every knot
    /// is a point on a spring, so it billows and whips. At the hit the knots run in round the nearest Tide gem, a bag (flip-pell-bag)
    /// closes on each, and one rope a column hauls them down while the other gems swing out of the way and rise. The fall event of
    /// this cast has negative numbers for the gems that rose; High Tide's fall has them too, so the last cast tells them apart.
    /// Reduced motion: the gems are in their new places at once, the net and the bags stand still and fade. Without the pictures the
    /// gems still slide. Display only.
    /// </summary>
    public sealed partial class BoardFx
    {
        sealed class Net
        {
            public bool closing, sinking, landed; public float age, time; public System.Func<float> level; public Vector2 from;
            public Vector2[] home, pos, vel, goal; public bool[] rim; public readonly List<Vector2Int> ropes = new List<Vector2Int>();
            public FxItem it; public ShieldMesh glow, mesh; public float open, alpha = 1, tight; public readonly int[] fall = new int[FightLayout.MostCells];
            public readonly List<(int cell, FxItem it)> bags = new List<(int, FxItem)>(); public int color;
        }
        Net net;
        const string Rope = "pell-rope", Bag = "flip-pell-bag";

        /// <summary>Seconds from the hit until the dragged gems lie at the bottom.</summary>
        public static float NetTime(bool full) { var k = Tuning<CastNetTuning>.I; return full ? k.sink.x : k.sink.y; }

        /// <summary>He throws: the net opens out of <paramref name="from"/> over the board as <paramref name="level"/> goes from 0 to 1.</summary>
        public void NetCast(Vector2 from, int color, System.Func<float> level)
        {
            NetEnd(); if (S == null || !FxArt.Usable(Rope)) return;
            net = new Net { from = from, level = level, color = color }; BuildNet(net);
        }

        /// <summary>The hit: the net closes round the Tide gems. The fall event of the same step says which of them sink.</summary>
        public void NetClose(bool full) { if (net == null) return; net.closing = true; net.age = 0; net.time = NetTime(full); }

        void BuildNet(Net t)
        {
            var k = Tuning<CastNetTuning>.I; const int N = 10; float left = 40 - k.over, right = 1040 + k.over, low = BoardLow - k.over + 4, high = BoardHigh + k.over - 4;
            var id = new int[N + 1, N + 1]; var home = new List<Vector2>(); var rim = new List<bool>();
            for (int y = 0; y <= N; y++) for (int x = 0; x <= N; x++)
            {
                id[x, y] = -1; if ((x + y) % 2 != 0) continue;   // every second one: the ropes run slantwise and make diamonds
                id[x, y] = home.Count; home.Add(new Vector2(Mathf.Lerp(left, right, x / (float)N), Mathf.Lerp(low, high, y / (float)N))); rim.Add(x == 0 || y == 0 || x == N || y == N);
            }
            for (int y = 0; y <= N; y++) for (int x = 0; x <= N; x++)
            {
                int a = id[x, y]; if (a < 0) continue;
                if (y < N) { if (x < N) t.ropes.Add(new Vector2Int(a, id[x + 1, y + 1])); if (x > 0) t.ropes.Add(new Vector2Int(a, id[x - 1, y + 1])); }
                if ((y == 0 || y == N) && x + 2 <= N) t.ropes.Add(new Vector2Int(a, id[x + 2, y])); if ((x == 0 || x == N) && y + 2 <= N) t.ropes.Add(new Vector2Int(a, id[x, y + 2]));
            }
            t.home = home.ToArray(); t.rim = rim.ToArray(); int n = t.home.Length; t.pos = new Vector2[n]; t.vel = new Vector2[n]; t.goal = new Vector2[n];
            for (int i = 0; i < n; i++) t.pos[i] = t.goal[i] = ReducedMotion ? t.home[i] : t.from + (t.home[i] - new Vector2(540, 700)) * 0.04f;
            t.it = S.Group(FxLayer.BoardFx, new Vector2(540, 0), 99f, null, 0, true); t.it.go.name = "cast net";
            t.glow = ShieldMesh.Make(t.it.rt, FxMat.Add(1f), FxTex.Tex(FxShape.Streak)); t.mesh = ShieldMesh.Make(t.it.rt, FxMat.Alpha(), FxArt.Tex(Rope)); t.glow.color = t.mesh.color = Color.white;
            t.glow.build = vh => DrawRopes(vh, t, true); t.mesh.build = vh => { DrawRopes(vh, t, false); DrawKnots(vh, t); };
        }

        static void Quad(UnityEngine.UI.VertexHelper vh, Vector2 a, Vector2 b, Vector2 side, Color c, Vector2 u, Vector2 v)
        {
            int i = vh.currentVertCount; var o = new Vector2(540, 0); a -= o; b -= o;
            vh.AddVert(a - side, c, new Vector4(u.x, v.x)); vh.AddVert(a + side, c, new Vector4(u.x, v.y)); vh.AddVert(b + side, c, new Vector4(u.y, v.y)); vh.AddVert(b - side, c, new Vector4(u.y, v.x));
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }

        static void DrawRopes(UnityEngine.UI.VertexHelper vh, Net t, bool glow)
        {
            var k = Tuning<CastNetTuning>.I; if (t.alpha > 0.004f)
            {
                float w = k.rope.x * Mathf.Lerp(0.55f, 1, t.open) * 0.5f; var col = glow ? Fx.Hdr(k.light, k.glow.y * t.alpha) : new Color(1, 1, 1, t.alpha);
                foreach (var r in t.ropes)
                {
                    Vector2 a = t.pos[r.x], b = t.pos[r.y], d = b - a; float len = d.magnitude; if (len < 2) continue;
                    float wide = w * (t.rim[r.x] && t.rim[r.y] ? 1.4f : 1) * (glow ? k.glow.x : 1); var side = Vector2.Perpendicular(d / len) * wide; var give = d / len * w * 0.6f;
                    if (glow) Quad(vh, a, b, side, col, new Vector2(0.2f, 0.8f), new Vector2(0, 1));
                    else Quad(vh, a - give, b + give, side, col, new Vector2(0, Mathf.Min(0.98f, len / 260)), new Vector2(0.52f, 0.98f));
                }
            }
            // the rope that hauls a column down, taut from the bag to under the board
            if (!t.sinking || t.bags.Count == 0) return;
            float p = t.age / t.time, haul = Ease.Win(p, k.beats.x * 0.5f, k.beats.x) * (1 - Ease.Win(p, k.beats.z, k.beats.z + 0.12f)); if (haul <= 0.01f) return;
            for (int c = 0; c < 5; c++)
            {
                float top = float.MinValue, x = 0; foreach (var b in t.bags) if (b.cell % 5 == c && t.fall[b.cell] > 0 && b.it != null && b.it.Alive && b.it.rt.anchoredPosition.y > top) { top = b.it.rt.anchoredPosition.y; x = b.it.rt.anchoredPosition.x; }
                if (top == float.MinValue) continue;
                Vector2 a = new Vector2(x, top - 92), e = new Vector2(HeroesFx.Cell(c).x, BoardLow - 46); float len = a.y - e.y; if (len < 8) continue; float half = k.rope.y * 0.5f * (glow ? k.glow.x : 1);
                int n = Mathf.Max(1, Mathf.CeilToInt(len / 100)); var hc = glow ? Fx.Hdr(k.light, k.glow.y * 1.5f * haul) : new Color(1, 1, 1, haul);
                for (int i = 0; i < n; i++)
                {
                    Vector2 q0 = Vector2.Lerp(a, e, i / (float)n), q1 = Vector2.Lerp(a, e, (i + 1f) / n); q0.x += Hum(t, i / (float)n); q1.x += Hum(t, (i + 1f) / n);
                    if (glow) Quad(vh, q0, q1, Vector2.right * half, hc, new Vector2(0.45f, 0.55f), new Vector2(0, 1)); else Quad(vh, q0, q1, Vector2.right * half, hc, new Vector2(0, 0.42f), new Vector2(0.52f, 0.98f));
                }
            }
        }
        // a taut rope hums
        static float Hum(Net t, float u) => Mathf.Sin(Mathf.PI * u) * 7 * Mathf.Sin(t.age * 95);

        void DrawKnots(UnityEngine.UI.VertexHelper vh, Net t)
        {
            if (t.alpha <= 0.004f) return; var k = Tuning<CastNetTuning>.I; var col = new Color(1, 1, 1, t.alpha); int edge = 0;
            for (int i = 0; i < t.pos.Length; i++)
            {
                bool weight = t.rim[i] && edge++ % 2 == 0; int cell = !weight ? 0 : edge % 4 < 2 ? 1 : 2; float s = (weight ? k.knot.y : k.knot.x) * 0.5f * Mathf.Lerp(0.5f, 1, t.open);
                var up = weight && !ReducedMotion ? new Vector2(Mathf.Clamp(-t.vel[i].x / 3000, -0.8f, 0.8f), 1).normalized : Vector2.up; var side = new Vector2(up.y, -up.x) * s;
                Quad(vh, t.pos[i] - up * s, t.pos[i] + up * s, -side, col, new Vector2(0, 0), Vector2.zero);
                // the four corners of its picture (the quad runs upward, the picture lies in the lower half of the sheet)
                int v = vh.currentVertCount - 4; float u0 = cell * 0.25f + 0.004f, u1 = cell * 0.25f + 0.246f; var uv = new[] { new Vector2(u1, 0.01f), new Vector2(u0, 0.01f), new Vector2(u0, 0.49f), new Vector2(u1, 0.49f) };
                var x = new UIVertex(); for (int q = 0; q < 4; q++) { vh.PopulateUIVertex(ref x, v + q); x.uv0 = new Vector4(uv[q].x, uv[q].y); vh.SetUIVertex(x, v + q); }
            }
        }

        /// <summary>From Fall: true when this is the fall of a net, which then moves the gems itself.</summary>
        bool NetRound(IReadOnlyList<int> fall)
        {
            var g = fx.G; bool rose = false; for (int j = 0; j < FightLayout.Cells && j < fall.Count; j++) rose |= fall[j] < 0;
            bool mine = rose && (g == null || g.last == null || g.last.Kind != "hightide");
            if (!mine) { if (net != null) NetEnd(); return false; }
            TideEnd(); var k = Tuning<CastNetTuning>.I; var t = net;
            if (t == null || !t.closing) { NetEnd(); t = net = new Net { closing = true, time = NetTime(false), alpha = 0 }; }
            t.sinking = true; for (int j = 0; j < FightLayout.Cells; j++) { t.fall[j] = j < fall.Count ? fall[j] : 0; if (t.fall[j] != 0) { fallH[j] = 0; swapT[j] = 99; } }
            for (int j = 0; j < FightLayout.Cells; j++) if (t.fall[j] > 0 && g != null && g.gems[j] >= 0) t.color = g.gems[j];
            if (FxArt.Usable(Bag) && g != null) for (int j = 0; j < FightLayout.Cells; j++)
            {
                if (g.gems[j] != t.color || g.ice[j] > 0) continue; int cell = j; bool drawn = false;
                float life = ReducedMotion ? 0.7f : t.time * k.beats.z + 0.16f;
                var it0 = Fx.Flip(FxLayer.BoardFx, Bag, HeroesFx.Cell(j), k.bag, life, null, 0, 1, 0, true, (it, f, _) =>
                {
                    if (ReducedMotion) return;
                    float p = it.age / t.time, shut = Ease.Win(p, 0.04f, k.beats.x), off = Ease.Win(it.age, life - 0.16f, life);
                    f.Rate = 1; f.Show(shut * 6.99f); f.color = new Color(1, 1, 1, Ease.Win(p, 0, 0.1f) * (1 - off));
                    it.rt.anchoredPosition = HeroesFx.Cell(cell) + NetOffset(cell); it.rt.localScale = Vector3.one * (Mathf.Lerp(1.12f, 1, shut) + 0.28f * Ease.OutCubic(off));
                    if (!drawn && off > 0) { drawn = true; Drip(cell); }
                });
                t.bags.Add((j, it0));
            }
            if (ReducedMotion) t.landed = true;
            return true;
        }

        // the bag lets go and breaks into drops
        void Drip(int j)
        {
            var b = HeroBand.Recipe(Tuning<HighTideTuning>.I.spray); b.rate = 0; b.count = 5; b.gravity = 1500; b.box = new Vector2(120, 60); b.real = true; Fx.Emit(FxLayer.BoardFx, HeroesFx.Cell(j), b);
        }

        /// <summary>Where the sinking has got to: 0 at the old place, 1 at the new one. The dragged gems start with a jerk and arrive hard; the others give way softly.</summary>
        static float SinkAt(Net t, bool dragged)
        {
            var k = Tuning<CastNetTuning>.I; float p = Ease.Win(t.age / t.time, k.beats.y, k.beats.z); return dragged ? 0.35f * p + 0.65f * p * p : Ease.InOutSine(Mathf.Clamp01(p * 1.12f));
        }

        void NetTick(float dt)
        {
            var t = net; if (t == null) return; var k = Tuning<CastNetTuning>.I; t.age += dt; bool calm = ReducedMotion;
            if (!t.closing)
            {
                t.open = t.level != null ? Mathf.Clamp01(t.level()) : 0; t.alpha = Ease.Win(t.open, 0, 0.12f); if (t.age > 5) { NetEnd(); return; }
                for (int i = 0; i < t.home.Length && !calm; i++)
                {
                    // the rim flies out first and the middle follows, turning; it comes over the board from him, near side first
                    var h = t.home[i]; float mid = 1 - Mathf.Max(Mathf.Abs(h.x - 540) / 560, Mathf.Abs(h.y - (BoardLow + BoardHigh) / 2) / 560), late = 0.22f * mid + 0.14f * (BoardHigh - h.y) / 1000, q = Mathf.Clamp01((t.open - late) / (1 - 0.36f));
                    var way = h - t.from; float turn = (1 - q) * 0.9f, c = Mathf.Cos(turn), s = Mathf.Sin(turn); way = new Vector2(way.x * c - way.y * s, way.x * s + way.y * c);
                    t.goal[i] = t.from + way * Mathf.Lerp(0.05f, 1.04f, Ease.OutCubic(q)) + new Vector2(0, 26 * Mathf.Sin(t.age * 11 + h.x * 0.011f + h.y * 0.007f) * (1 - 0.5f * q));
                }
            }
            else
            {
                float p = t.age / t.time; t.open = 1; float shut = Ease.Win(p, 0.02f, k.beats.x);
                t.alpha = calm ? 1 - Ease.Win(t.age, 0.25f, 0.6f) : 1 - Ease.Win(p, k.beats.x * 0.75f, k.beats.x * 1.35f);
                if (t.home != null && !calm) for (int i = 0; i < t.home.Length; i++)
                {
                    // each knot runs in to the ring round the nearest gem that is caught
                    float best = float.MaxValue; var to = t.home[i] + Vector2.down * 60 * shut;
                    foreach (var b in t.bags) { var at = HeroesFx.Cell(b.cell) + NetOffset(b.cell); float d = (at - t.home[i]).sqrMagnitude; if (d < best) { best = d; var w = t.home[i] - at; to = at + w.normalized * Mathf.Min(w.magnitude, 84); } }
                    t.goal[i] = Vector2.Lerp(t.home[i], to, Ease.InQuad(shut));
                }
                if (!t.landed && p >= k.beats.z) NetLand(t);
                if (calm ? t.age > 0.75f : p > 1.4f) { NetEnd(); return; }
            }
            if (t.home != null && !calm)
            {
                float pull = k.spring.x * (t.closing ? 2.6f : 1.6f), brake = k.spring.y * (t.closing ? 1.7f : 1.25f), left = Mathf.Min(dt, 0.05f);
                while (left > 0)
                {
                    float h = Mathf.Min(left, 1 / 120f); left -= h;
                    for (int i = 0; i < t.pos.Length; i++) { t.vel[i] += ((t.goal[i] - t.pos[i]) * pull - t.vel[i] * brake) * h; t.pos[i] += t.vel[i] * h; }
                    // and the ropes tug at each other, so a jerk runs through the net
                    foreach (var r in t.ropes) { var d = t.pos[r.y] - t.pos[r.x]; float len = d.magnitude; if (len > 175) { var tug = d * ((len - 175) / len * 0.18f); t.pos[r.x] += tug; t.pos[r.y] -= tug; } }
                }
            }
            if (t.mesh != null) { t.mesh.SetVerticesDirty(); t.glow.SetVerticesDirty(); }
        }

        // the real gems lie down with the board's own landing: a bounce, a sound, a splash
        void NetLand(Net t)
        {
            t.landed = true; if (!t.sinking) return; var tk = Tuning<BoardFxTuning>.I; var at = new List<Vector2>();
            for (int j = 0; j < FightLayout.Cells; j++)
            {
                if (t.fall[j] <= 0) continue; fallH[j] = tk.fallPerCell * FightLayout.CellScale * Mathf.Min(2, t.fall[j]); fallLand[j] = Mathf.Sqrt(2 * fallH[j] / tk.gravity); fallT[j] = fallLand[j] - 0.0001f; at.Add(HeroesFx.Cell(j) + Vector2.down * 60);
            }
            if (at.Count == 0) return;
            if (S != null) S.Shake(2, Vector2.down);
        }

        void NetEnd()
        {
            var t = net; net = null; if (t == null) return;
            if (!t.landed && t.sinking) NetLand(t); EndItem(t.it); foreach (var b in t.bags) if (b.it != null && b.it.Alive && !ReducedMotion && !t.landed) EndItem(b.it);
        }

        /// <summary>What the net adds to a gem's place.</summary>
        Vector2 NetOffset(int j)
        {
            var t = net; if (t == null || !t.sinking || t.landed || t.fall[j] == 0) return Vector2.zero;
            bool dragged = t.fall[j] > 0; float e = SinkAt(t, dragged), rows = t.fall[j] * FightLayout.RowStep, side = Mathf.Sin(Mathf.PI * e);
            return new Vector2(dragged ? 5 * Mathf.Sin(t.age * 60) * side : (j % 2 == 0 ? 1 : -1) * Tuning<CastNetTuning>.I.pass.x * side, rows * (1 - e));
        }
        float NetScale(int j) { var t = net; return t == null || !t.sinking || t.landed || t.fall[j] >= 0 ? 1 : Mathf.Lerp(1, Tuning<CastNetTuning>.I.pass.y, Mathf.Sin(Mathf.PI * SinkAt(t, false))); }
    }
}
