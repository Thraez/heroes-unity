using System;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The pieces of Shatter (Wren's Eclipse, shattered). The gems do not go at the hit: the rules take them in the next
    /// resolve step and say so with a blast event of kind 5. So the dark shells put on the doomed gems during the
    /// wind-up are kept here, between the cutscene and that event, and <see cref="Break(BoardFx, GameEvent)"/> lets them
    /// go and plays the break. Shells are alpha blended (they darken, they never whiten) and sit on gems only.
    /// </summary>
    static class ShatterSig
    {
        static FxStage S => FxStage.I;

        sealed class Shell
        {
            public int cell; public FxItem group; public Image body, rim; public readonly List<Image> cracks = new List<Image>();
            public float shownAt = -1, crackAt = -1; public bool lit;
        }
        static readonly List<Shell> shells = new List<Shell>();
        static readonly List<Action> held = new List<Action>();
        static float pull;

        /// <summary>The colour the rules will pick: the most common on the board, ties to the lowest colour. -1 on an empty board.</summary>
        public static int Predict(Game g, List<int> cells)
        {
            cells.Clear();
            if (g == null || g.gems == null) return -1;
            int best = -1, n = 0;
            for (int c = 0; c < 5; c++) { int k = 0; foreach (var x in g.gems) if (x == c) k++; if (k > n) { n = k; best = c; } }
            if (best >= 0) for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == best) cells.Add(j);
            return best;
        }

        /// <summary>Drops every shell still held (a new cast, or a cut cutscene).</summary>
        public static void Clear()
        {
            foreach (var sh in shells) if (sh.group != null && sh.group.Alive) Object.Destroy(sh.group.go);
            shells.Clear(); pull = 0;
            var go = held.ToArray(); held.Clear();
            foreach (var let in go) let();
        }

        /// <summary>Something else that waits with the shells for the rules to take the gems (Wren's thread): called once when they go.</summary>
        public static void Hold(Action letGo) { if (letGo != null) held.Add(letGo); }

        /// <summary>How far the shells are drawn in by the thread round them, 0 to 1 of their size.</summary>
        public static void Pull(float k) { pull = Mathf.Clamp01(k); }

        /// <summary>Puts a hidden shell on each cell. <see cref="Show"/> closes one, <see cref="Crack"/> cracks them all.</summary>
        /// <remarks>
        /// With <paramref name="colour"/> (0..4) the shell is the gem's own cut as a dark silhouette, so it closes on the
        /// gem's outline; without it, the plain gem shape.
        /// </remarks>
        /// <param name="lit">The gem stays bright instead of going dark, for a board that is dark itself (under Wren's moon). Its cracks are the first frames of the sheet it breaks with.</param>
        public static void Build(IList<int> cells, ShatterTuning u, int colour = -1, bool lit = false)
        {
            Clear();
            if (S == null || cells == null) return;
            var cut = colour >= 0 && colour <= 4 ? BoardLook.Gem(colour, 0) : null; lit &= cut != null;
            foreach (int j in cells)
            {
                var at = HeroesFx.Cell(j);
                var sh = new Shell { cell = j, lit = lit };
                var g = S.Group(FxLayer.BoardFx, Vector2.zero, Mathf.Max(0.5f, u.shellMaxLife), null, 0, true);
                SiphonSig.Anchor(g.rt);
                sh.group = g;
                sh.rim = SiphonSig.Part(g.rt, FxTex.Get(FxShape.Glow), at, Vector2.one * u.rimSize, Fx.Hdr(u.rimColour, 0), FxMat.Add(1f));
                sh.body = SiphonSig.Part(g.rt, cut != null ? cut : FxTex.Get(FxShape.Gem), at, Vector2.one * u.shellSize, Fx.Hdr(u.shellColour, 0), lit ? FxMat.Alpha() : cut != null ? FxMat.Silhouette(1f, false) : FxMat.Alpha());
                float a0 = Fx.Rand(0, 180);
                int n = lit && Sheet(colour) ? 0 : Mathf.Max(0, u.cracks);
                for (int i = 0; i < n; i++)
                {
                    var c = SiphonSig.Part(g.rt, FxTex.Get(FxShape.Streak), at + new Vector2(Fx.Rand(-18, 18), Fx.Rand(-18, 18)), Vector2.zero, Fx.Hdr(u.crackColour, 0), FxMat.Alpha());
                    c.rectTransform.localRotation = Quaternion.Euler(0, 0, a0 + i * 180f / Mathf.Max(1, n) + Fx.Rand(-14, 14));
                    sh.cracks.Add(c);
                }
                float life = Mathf.Max(0.5f, u.shellMaxLife);
                g.tick = (it, p) =>
                {
                    float t = it.age;
                    float on = sh.shownAt < 0 ? 0 : Ease.OutCubic(Mathf.Clamp01((t - sh.shownAt) / Mathf.Max(0.001f, u.shellIn)));
                    // the failsafe end: fade over the last 0.3 s, so a shell never just blinks off
                    float end = 1 - Mathf.Clamp01((t - (life - 0.3f)) / 0.3f);
                    sh.body.rectTransform.sizeDelta = Vector2.one * u.shellSize * Mathf.Lerp(1.25f, 1f, on) * (1 - pull);
                    sh.body.color = lit ? new Color(1, 1, 1, sh.crackAt >= 0 && Sheet(colour) ? 0 : on * end) : Fx.Hdr(u.shellColour, u.shellAlpha * on * end);
                    sh.rim.color = Fx.Hdr(u.rimColour, u.rimAlpha * on * end);
                    float ck = sh.crackAt < 0 ? 0 : Ease.OutCubic(Mathf.Clamp01((t - sh.crackAt) / Mathf.Max(0.001f, u.crackIn)));
                    foreach (var c in sh.cracks)
                    {
                        c.rectTransform.sizeDelta = new Vector2(u.crackSize.x * ck, u.crackSize.y);
                        c.color = Fx.Hdr(u.crackColour, u.crackAlpha * ck * end);
                    }
                };
                shells.Add(sh);
            }
        }

        /// <summary>Closes the shell on every held cell whose centre is left of <paramref name="x"/> (the shadow has reached it).</summary>
        public static void Show(float x)
        {
            foreach (var sh in shells)
                if (sh.shownAt < 0 && sh.group != null && sh.group.Alive && HeroesFx.Cell(sh.cell).x <= x) sh.shownAt = sh.group.age;
        }

        /// <summary>The hit: every shell closes if it has not yet, and cracks run across it.</summary>
        public static void Crack()
        {
            foreach (var sh in shells)
            {
                if (sh.group == null || !sh.group.Alive) continue;
                if (sh.shownAt < 0) sh.shownAt = sh.group.age;
                sh.crackAt = sh.group.age;
                if (!sh.lit) continue;
                // the light runs along the cracks and the pieces strain: the sheet's first two frames, held until the break
                bool calm = S.feel != null && S.feel.reducedMotion; float turn = Fx.Rand(0, 6);
                var it0 = Fx.Flip(FxLayer.BoardFx, BreakSheet, HeroesFx.Cell(sh.cell), Tuning<ShatterTuning>.I.shatterSize, 6, null, 0, 1, 0, true, (it, g, p) =>
                {
                    if (sh.group == null || !sh.group.Alive) { it.age = it.life; g.color = Color.clear; return; }
                    if (calm) return;
                    g.Show(Mathf.Min(1, it.age / 0.25f) / Mathf.Max(1e-4f, g.Rate)); g.color = new Color(1, 1, 1, sh.group.life - sh.group.age < 0.3f ? (sh.group.life - sh.group.age) / 0.3f : 1);
                    it.rt.localRotation = Quaternion.Euler(0, 0, 1.6f * Mathf.Sin(it.age * 60 + turn) * Mathf.Min(1, it.age * 2));
                });
                if (it0 != null && (sh.cell & 1) == 1) it0.rt.localScale = new Vector3(-1, 1, 1);
            }
        }

        const string BreakSheet = "flip-dusk-shatter";
        /// <summary>The rendered break is there for this colour: a Dusk gem that cracks and flies apart.</summary>
        static bool Sheet(int colour) => colour == 4 && FxArt.Usable(BreakSheet);

        /// <summary>The rules took the gems (blast event, kind 5): the shells let go and every gem breaks at once.</summary>
        public static void Break(BoardFx b, GameEvent e)
        {
            var cells = e.Ints("cells"); var ks = e.Ints("ks");
            Break(b, cells, ks, Mathf.Clamp(e.Int("k"), 0, 4));
        }

        public static void Break(BoardFx b, IReadOnlyList<int> cells, IReadOnlyList<int> ks, int k)
        {
            Clear();
            if (S == null || cells == null || cells.Count == 0) return;
            var u = Tuning<ShatterTuning>.I;
            var spots = new List<Vector2>(cells.Count);
            int puffs = Mathf.Min(cells.Count, u.breakSmoke), puffed = 0;
            for (int i = 0; i < cells.Count; i++)
            {
                int j = cells[i]; int kc = ks != null && i < ks.Count ? ks[i] : k;
                var at = HeroesFx.Cell(j); spots.Add(at);
                bool sheet = Sheet(kc);
                if (sheet)
                {
                    var it0 = Fx.Flip(FxLayer.BoardFx, BreakSheet, at, u.shatterSize, ElementFx.Life(u.shatterLife), null, 0, 1, 0, true);
                    if (it0 != null && (j & 1) == 1) it0.rt.localScale = new Vector3(-1, 1, 1);
                }
                else if (b != null) b.PopCell(j, kc, 0, u.breakSparks);
                // a painted puff of dusk smoke where each gem was, rising a little as it thins
                // (a full board shares out its few puffs evenly)
                bool puffHere = (i + 1) * puffs / cells.Count > puffed;
                var smoke = puffHere ? FxArt.Pick("dusk-smoke", j) : null;
                if (puffHere) puffed++;
                if (smoke != null)
                {
                    float turn = Fx.Rand(-25, 25);
                    var puff = S.Sprite(FxLayer.BoardFx, smoke, at, Vector2.one * 130, new Color(1, 1, 1, 0), FxMat.Alpha(1f), 0.55f, (it, p) =>
                    {
                        it.rt.sizeDelta = Vector2.one * (130 + 90 * Ease.OutCubic(p));
                        it.rt.anchoredPosition = at + Vector2.up * 30 * p;
                        it.img.color = new Color(1, 1, 1, (sheet ? 0.4f : 0.7f) * Ease.Bump(p, 0.2f));
                    }, Fx.Rand(0, 0.06f));
                    if (puff != null) puff.rt.localRotation = Quaternion.Euler(0, 0, turn);
                }
            }
            // dark shell pieces off every gem, all in one particle system
            if (u.breakShards > 0)
            {
                var sh = Fx.Shards(u.shellColour, HeroesPalette.Core(k)).Count(u.breakShards);
                sh.speedMin = u.shardSpeedMin; sh.speedMax = u.shardSpeedMax; sh.sizeMin = u.shardSizeMin; sh.sizeMax = u.shardSizeMax; sh.gravity = u.shardGravity;
                Fx.EmitAt(FxLayer.BoardFx, spots, sh.Art("dusk-shard", 1f, 1.8f), u.breakMost);   // the drawn chips when the painting is missing
            }
            S.Shake(u.shake); S.HitStop(u.hitStop);
        }
    }
}
