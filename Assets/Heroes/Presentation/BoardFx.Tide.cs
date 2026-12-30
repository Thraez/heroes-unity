using System.Collections.Generic;
using Heroes.Presentation.Abilities;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// High Tide on the board (Mirel). A fall event with a negative number says that gem went over the top: a wave
    /// (flip-tide-surge) lifts it off the bottom row, carries it up in front of the board on its crest and drops it into the top
    /// row, while every gem under the wave falls one cell as the crest has passed it. Columns that did not turn stay dry. Every
    /// other fall plays as before. Reduced motion or no sheet: the gems are in their new places at once, with still water at
    /// both ends of the columns when the sheet is there. Display only.
    /// </summary>
    public sealed partial class BoardFx
    {
        sealed class Tide
        {
            public readonly bool[] on = new bool[5]; public bool swell = true, landed; public float age, level, pace = 1; public FxItem wave; public ShieldMesh mesh; public float frame, alpha, crest;
            public readonly FxItem[] rider = new FxItem[5];
        }
        Tide tide;
        const string Surge = "flip-tide-surge";
        int bobCell = -1; float bobAge;

        static float BoardLow => FightLayout.BoardTop - FightLayout.BoardHeight;
        static float BoardHigh => FightLayout.BoardTop;
        /// <summary>True when the wave can play: the sheet is there and things may move.</summary>
        public bool TideRuns => S != null && !ReducedMotion && FxArt.Usable(Surge);
        /// <summary>The wave is on its way up now.</summary>
        public bool TideOn => tide != null && !tide.swell;
        /// <summary>Real seconds from the fall event until the crest is at the top edge of the board, where the heroes stand.</summary>
        public static float TideRise(bool full) { var k = Tuning<HighTideTuning>.I; return k.rise * (full ? 1 : k.fastShare); }

        /// <summary>Before the hit: water comes up under the bottom row of these columns; <paramref name="level"/> (0 to 1) says how far.</summary>
        public void TideSwell(IReadOnlyList<int> cols, System.Func<float> level)
        {
            TideEnd(); if (!TideRuns || cols == null || cols.Count == 0) return;
            tide = new Tide(); foreach (int c in cols) if (c >= 0 && c < 5) tide.on[c] = true;
            BuildWave(tide); var t = tide; var each = t.wave.tick;
            t.wave.tick = (it, p) => { if (t.swell) t.level = level(); each(it, p); };
        }

        void BuildWave(Tide t)
        {
            var k = Tuning<HighTideTuning>.I; var sheet = FxArt.Flip(Surge); float W = k.wave.x, H = W / FxArt.Aspect(Surge);
            t.wave = S.Group(FxLayer.BoardFx, new Vector2(540, 0), 99f, null, 0, true);
            t.mesh = ShieldMesh.Make(t.wave.rt, FxMat.Alpha(), FxArt.Tex(Surge)); t.mesh.color = Color.white;
            t.mesh.build = vh =>
            {
                int a = Mathf.Clamp(Mathf.FloorToInt(t.frame), 0, sheet.frames - 1), b = Mathf.Min(a + 1, sheet.frames - 1);
                FlipSheet.Weights(t.frame - a, false, out float wa, out float wb);
                Sheet(vh, t, sheet.Uv(a), W, H, t.alpha * wa); if (b != a) Sheet(vh, t, sheet.Uv(b), W, H, t.alpha * wb);
            };
            t.wave.tick = (it, p) => { it.rt.anchoredPosition = new Vector2(540, t.crest - Tuning<HighTideTuning>.I.wave.y); t.mesh.SetVerticesDirty(); };
        }

        // the picture in upright strips, each as wet as its place in the row of columns
        static void Sheet(UnityEngine.UI.VertexHelper vh, Tide t, Rect uv, float W, float H, float alpha)
        {
            if (alpha <= 0.003f) return;
            const int n = 60; var k = Tuning<HighTideTuning>.I; int v0 = vh.currentVertCount;
            for (int i = 0; i <= n; i++)
            {
                float u = (float)i / n, x = (u - 0.5f) * W, wet = Wet(t, x + 500, k.shore.x), y = -k.shore.y * (1 - wet) * (1 - wet); var col = new Color(1, 1, 1, alpha * Mathf.Sqrt(wet));   // the crest rounds off before the water thins, so a lone column is a swell and not a post
                vh.AddVert(new Vector3(x, -H / 2 + y), col, new Vector4(uv.x + u * uv.width, uv.yMin)); vh.AddVert(new Vector3(x, H / 2 + y), col, new Vector4(uv.x + u * uv.width, uv.yMax));
                if (i == 0) continue;
                int v = v0 + i * 2; vh.AddTriangle(v - 2, v - 1, v + 1); vh.AddTriangle(v - 2, v + 1, v);
            }
        }

        // 1 inside a column that turns, 0 inside one that stays, soft on the wet side of the line between them; x from the board's left edge
        static float Wet(Tide t, float x, float soft)
        {
            int c = Mathf.Clamp(Mathf.FloorToInt(x / 200), 0, 4); if (!t.on[c]) return 0;
            float w = 1, l = x - c * 200;
            if (c > 0 && !t.on[c - 1]) w = Mathf.Min(w, l / soft); if (c < 4 && !t.on[c + 1]) w = Mathf.Min(w, (200 - l) / soft);
            return Mathf.SmoothStep(0, 1, w);
        }

        /// <summary>The crest's height t seconds after the wave set off.</summary>
        static float CrestAt(HighTideTuning k, float t, float pace)
        {
            float u = Mathf.Clamp01(t / (k.rise * pace)), go = Mathf.Lerp(u * u, Ease.InOutSine(u), 0.6f);
            float y = Mathf.Lerp(BoardLow + k.swellCrest.y, BoardHigh + k.top.x, go);
            return y - k.top.y * Ease.InQuad(Ease.Win(t, k.rise * pace, (k.rise + k.pour.y) * pace));
        }

        /// <summary>From Fall: the gems with a negative number ride the wave, the others in their columns wait for it to pass.</summary>
        void TideRound(IReadOnlyList<int> fall)
        {
            bool any = false; for (int c = 0; c < 5 && c < fall.Count; c++) any |= fall[c] < 0;
            if (!any) { TideEnd(); return; }
            var k = Tuning<HighTideTuning>.I;
            if (!TideRuns)
            {
                TideEnd(); if (S == null || !FxArt.Usable(Surge)) return;
                // nothing travels: still water over the row they left and the row they are in
                foreach (float y in new[] { HeroesFx.Cell(FightLayout.LowRow).y, HeroesFx.Cell(0).y })
                {
                    var still = new Tide { swell = false, frame = 6, crest = y - 20 }; for (int c = 0; c < 5; c++) still.on[c] = fall[c] < 0;
                    BuildWave(still); var it0 = still.wave; it0.life = 0.7f; var move = it0.tick; it0.tick = (it, p) => { still.alpha = 0.85f * Ease.Bump(p, 0.3f); move(it, p); };
                }
                return;
            }
            var t = tide; if (t == null || !t.swell) { TideEnd(); t = tide = new Tide(); }
            t.swell = false; t.age = 0; t.landed = false; var shot = fx.Cine != null ? fx.Cine.Shot : null; t.pace = shot != null && shot.full ? 1 : k.fastShare;
            var tk = Tuning<BoardFxTuning>.I;
            for (int c = 0; c < 5; c++)
            {
                t.on[c] = fall[c] < 0; if (!t.on[c]) continue;
                int low = FightLayout.LowRow + c; var home = HeroesFx.Cell(low);
                var it0 = S.Group(FxLayer.BoardFx, home, 99f, null, 0, true); if (fx.game != null) fx.game.GemCopy(low, it0.rt); t.rider[c] = it0;
                for (int r = 1; r < FightLayout.Rows; r++)
                {
                    // the gem that drops into this row starts as the crest has gone by
                    int j = r * 5 + c; float wait = 0, y = HeroesFx.Cell(j).y + 40; while (wait < k.rise * t.pace && CrestAt(k, wait, t.pace) < y) wait += 0.01f;
                    if (fallH[j] > 0) fallT[j] = -wait;
                }
            }
            if (t.wave == null) BuildWave(t); else t.wave.rt.SetAsLastSibling();   // the water in front of the gems it carries
            var spray = Spray(k);
            for (int i = 0; i < 3; i++)
            {
                float at = k.rise * t.pace * (0.15f + 0.38f * i), y = CrestAt(k, at, t.pace);
                S.After(at, () => { if (tide != t) return; var pts = new List<Vector2>(); for (int c = 0; c < 5; c++) if (t.on[c]) pts.Add(new Vector2(HeroesFx.Cell(c).x, y)); Fx.EmitAt(FxLayer.BoardFx, pts, spray, 24); }, true);
            }
        }

        static FxBurst Spray(HighTideTuning k) { var b = HeroBand.Recipe(k.spray); b.rate = 0; b.gravity = k.sprayFall; b.box = new Vector2(170, 30); b.real = true; return b; }

        void TideTick(float dt)
        {
            if (bobCell >= 0) { bobAge += dt; if (bobAge > Tuning<HighTideTuning>.I.bob.z) bobCell = -1; }
            var t = tide; if (t == null) return;
            if (t.wave == null || !t.wave.Alive) { TideEnd(); return; }
            var k = Tuning<HighTideTuning>.I; t.age += dt;
            if (t.swell)
            {
                t.crest = BoardLow + Mathf.Lerp(k.swellCrest.x, k.swellCrest.y, t.level); t.alpha = k.waveAlpha * Mathf.Clamp01(t.level * 3);
                t.frame = Mathf.Lerp(0, k.frames.x, 0.5f + 0.5f * Mathf.Sin(t.age * 7)); if (t.age > 4) TideEnd();   // a cast that was cut
                return;
            }
            float rise = k.rise * t.pace, drop = k.pour.x * t.pace, sink = k.pour.y * t.pace;
            t.crest = CrestAt(k, t.age, t.pace); t.alpha = k.waveAlpha * (1 - Ease.InQuad(Ease.Win(t.age, rise + sink * 0.35f, rise + sink)));
            t.frame = t.age < rise ? Mathf.Lerp(k.frames.x, k.frames.y, t.age / rise) : Mathf.Lerp(k.frames.y, k.frames.z, (t.age - rise) / sink);
            for (int c = 0; c < 5; c++)
            {
                var it = t.rider[c]; if (it == null || !it.Alive) continue;
                Vector2 low = HeroesFx.Cell(FightLayout.LowRow + c), to = HeroesFx.Cell(c); float bob = Mathf.Sin(t.age * 16 + c * 1.9f), on = Mathf.Clamp01(t.age / (rise * 0.3f));
                float y = Mathf.Max(low.y + TideLift(k, c, 1), CrestAt(k, Mathf.Min(t.age, rise), t.pace) + k.rider.x + (k.crestOf.Length > c ? k.crestOf[c] * Mathf.Clamp01(0.4f + t.age / rise) : 0) + 12 * bob * on), q = Ease.Win(t.age, rise, rise + drop);
                it.rt.anchoredPosition = new Vector2(to.x + 8 * bob * on * (1 - q), Mathf.Lerp(y, to.y, Ease.InQuad(q)));
                it.rt.localRotation = Quaternion.Euler(0, 0, k.rider.z * Mathf.Sin(t.age * 13 + c * 2.3f) * on * (1 - q)); it.rt.localScale = Vector3.one * Mathf.Lerp(Mathf.Lerp(1, k.rider.y, on), 1, q);
            }
            if (!t.landed && t.age >= rise + drop)
            {
                // the real gems take over with the board's own landing
                t.landed = true; var tk = Tuning<BoardFxTuning>.I; var at = new List<Vector2>();
                for (int c = 0; c < 5; c++)
                {
                    if (!t.on[c]) continue;
                    EndItem(t.rider[c]); t.rider[c] = null; fallH[c] = tk.fallPerCell * FightLayout.CellScale; fallLand[c] = Mathf.Sqrt(2 * fallH[c] / tk.gravity); fallT[c] = fallLand[c] - 0.0001f; at.Add(HeroesFx.Cell(c) + Vector2.down * 50);
                }
                Fx.EmitAt(FxLayer.BoardFx, at, Spray(k), 24);
            }
            if (t.age >= rise + sink) TideEnd();
        }

        /// <summary>Takes the wave and what it carries away; the gems lie where the rules have them.</summary>
        void TideEnd()
        {
            var t = tide; tide = null; if (t == null) return;
            EndItem(t.wave); foreach (var r in t.rider) EndItem(r);
        }

        static float TideLift(HighTideTuning k, int c, float level) => (k.swellLift.x + k.swellLift.y * Mathf.Sin(HeroesFx.Now * 7 + c * 1.4f)) * level;

        /// <summary>What the water adds to a gem's place: the bottom row rises with the swell, and a buoyed piece bobs.</summary>
        Vector2 TideOffset(int j)
        {
            var o = Vector2.zero; var k = Tuning<HighTideTuning>.I;
            if (tide != null && tide.swell && j >= FightLayout.LowRow && tide.on[j - FightLayout.LowRow]) o.y += TideLift(k, j - FightLayout.LowRow, tide.level);
            if (j == bobCell && bobAge > 0) o.y += k.bob.x * Mathf.Sin(2 * Mathf.PI * k.bob.y * bobAge) * (1 - bobAge / k.bob.z);
            return o;
        }

        /// <summary>0 while the gem of this top cell still rides the wave.</summary>
        float TideScale(int j) => j < 5 && tide != null && !tide.swell && !tide.landed && tide.on[j] ? 0 : 1;

        /// <summary>The gem on j bobs on water, <paramref name="delay"/> seconds from now. Nothing with Reduced motion.</summary>
        public void Bob(int j, float delay) { if (!ReducedMotion) { bobCell = j; bobAge = -delay; } }

        /// <summary>Seconds until the gem on j lies still: the rest of its fall or of its swap.</summary>
        public float LandIn(int j)
        {
            if (j < 0 || j >= FightLayout.Cells) return 0; if (fallH[j] > 0) return Mathf.Max(0, fallLand[j] - fallT[j]);
            return Mathf.Max(0, Tuning<BoardFxTuning>.I.swapTime - swapT[j]);
        }
    }
}
