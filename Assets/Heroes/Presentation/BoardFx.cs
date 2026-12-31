using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Board motion and board effects. HeroesGame reads <see cref="Offset"/> and <see cref="Scale"/> per cell when it
    /// redraws the gems. Fall: gems start fall*200 px up and drop under gravity, stretched by their speed; on landing they
    /// squash, stretch and settle (part 9), landing inside the 0.33 s resolve step. A new special gathers the matched
    /// gems' light and slams in; a refused swap bumps and shakes back (<see cref="SwapFail"/>). All display only. Match, clear and gravity happen in the same rules step, so pop ghosts are spawned at the
    /// matched cells in the matched colour from the event, never read back from the board.
    /// </summary>
    public sealed partial class BoardFx
    {
        readonly HeroesFx fx;
        public HeroesFx Host => fx;
        readonly float[] fallH = new float[FightLayout.MostCells], fallT = new float[FightLayout.MostCells], fallLand = new float[FightLayout.MostCells];
        /// <summary>How fast the fall clock runs. Above 1 while Lab 'quickchain' shortens the step, so gems land before the next link.</summary>
        float fallRate = 1;
        readonly Vector2[] swapFrom = new Vector2[FightLayout.MostCells]; readonly float[] swapT = new float[FightLayout.MostCells];
        readonly float[] bornT = new float[FightLayout.MostCells];
        readonly bool[] prevIce = new bool[FightLayout.MostCells];
        // failed swap: direction to the other gem and the clock; a new special: gather and slam clock (99 = idle)
        readonly Vector2[] failTo = new Vector2[FightLayout.MostCells]; readonly float[] failT = new float[FightLayout.MostCells];
        readonly float[] slamT = new float[FightLayout.MostCells];
        // this frame's match groups (match events come before born in one rules step) and borns waiting for the fall
        readonly List<IReadOnlyList<int>> groups = new List<IReadOnlyList<int>>();
        readonly List<(int j, int kind, IReadOnlyList<int> group)> pendingBorn = new List<(int, int, IReadOnlyList<int>)>();
        // this frame's pop ghosts and glows by cell, so a new special's cell can drop its own pop (it would hide the special)
        readonly List<(int j, FxItem it)> pops = new List<(int, FxItem)>();
        int[] lastFall;

        public BoardFx(HeroesFx fx) { this.fx = fx; }
        FxStage S => fx.S;

        public void Reset()
        {
            for (int j = 0; j < FightLayout.Cells; j++) { fallH[j] = 0; fallT[j] = 99; swapT[j] = 99; bornT[j] = 99; prevIce[j] = false; failT[j] = 99; slamT[j] = 99; }
            groups.Clear(); pendingBorn.Clear(); pops.Clear(); lastFall = null; TideEnd(); bobCell = -1;
            ClearHint(); idleT = 0; ResetAim(); ResetReach(); ResetMove();
            ResetBlastLooks();
            nextBlastOrigin = -1; newlyPrimed = null; ResetPages();
            ClearNextLight();
            link.Clear(); tag.Clear(); leaving.Clear(); linkAt = tagAt = -9; tagRank = 0;
        }

        // ------------------------------------------------------------------ one link of a chain at a time

        // what this link's matches and blasts drew on the board, its word, and the last link's, on their way out
        readonly List<GameObject> link = new List<GameObject>(), tag = new List<GameObject>();
        readonly List<(CanvasGroup cg, float at)> leaving = new List<(CanvasGroup, float)>();
        float linkAt = -9, tagAt = -9; int tagRank;

        /// <summary>Word tags, weakest first: of two in one link only the stronger shows (<see cref="Tag"/>).</summary>
        internal const int TagSize = 1, TagBlast = 2, TagWide = 3, TagPrism = 4, TagFusion = 5, TagClear = 6;
        /// <summary>True while the first match or blast of a link draws, so things wanted once a link are drawn once.</summary>
        internal bool LinkFirst { get; private set; }

        /// <summary>
        /// Draws one match or blast of a chain link. The first one of a new link fades what the last link left on the board
        /// (its rings, bands, beams, glows and word) over linkFade, so a long chain reads as one beat after another and not
        /// as a pile. Everything a rules step sends comes in one frame, so a new moment is a new link. Particles are left to
        /// die by themselves: they live about half a second and fall off the gems.
        /// </summary>
        void Link(System.Action draw)
        {
            if (S == null) { draw(); return; }
            LinkFirst = SameLink(linkAt) == false;
            if (LinkFirst) { Leave(link); Leave(tag); tagRank = 0; linkAt = HeroesFx.Now; }
            Collect(FxLayer.BoardFx, link, draw);
        }

        static bool SameLink(float at) => HeroesFx.Now - at < 0.04f;

        /// <summary>
        /// One word on the board at a time ("x3", "Blast!", "Prism!", a fusion's name). <paramref name="rank"/> is a Tag
        /// constant: within a link a weaker word never takes the place of a stronger one; otherwise the new word takes over.
        /// </summary>
        internal void Tag(int rank, System.Action draw)
        {
            if (S == null) { draw(); return; }
            if (rank < tagRank && SameLink(tagAt)) return;
            if (SameLink(tagAt)) { foreach (var go in tag) if (go != null) UnityEngine.Object.Destroy(go); tag.Clear(); }   // the same frame: it was never seen
            else Leave(tag);
            tagRank = rank; tagAt = HeroesFx.Now;
            Collect(FxLayer.Numbers, tag, draw);
        }

        /// <summary>Runs <paramref name="draw"/> and notes every picture and text it put on <paramref name="layer"/>.</summary>
        void Collect(FxLayer layer, List<GameObject> into, System.Action draw)
        {
            var root = S.Layer(layer); int from = root.childCount;
            draw();
            for (int i = from; i < root.childCount; i++) { var go = root.GetChild(i).gameObject; if (go.GetComponent<ParticleSystem>() == null) into.Add(go); }
        }

        /// <summary>Starts the fade of <paramref name="old"/>. A piece still waiting for its delay fades too, so it never shows late.</summary>
        void Leave(List<GameObject> old)
        {
            foreach (var go in old)
            {
                if (go == null) continue;
                var cg = go.GetComponent<CanvasGroup>(); if (cg == null) cg = go.AddComponent<CanvasGroup>();
                leaving.Add((cg, HeroesFx.Now));
            }
            old.Clear();
        }

        void LeaveTick()
        {
            float fade = Mathf.Max(0.01f, Tuning<BoardLookTuning>.I.linkFade);
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                var (cg, at) = leaving[i];
                float k = cg == null ? 1 : Mathf.Clamp01((HeroesFx.Now - at) / fade);
                if (k < 1) { cg.alpha = 1 - k; continue; }
                if (cg != null) UnityEngine.Object.Destroy(cg.gameObject);
                leaving.RemoveAt(i);
            }
        }

        /// <summary>BoardLook notes each pop sprite and glow it spawns on cell j this frame.</summary>
        internal void NotePop(int j, FxItem it) { if (it != null) pops.Add((j, it)); }

        /// <summary>Removes this frame's pop ghost, flash and glow on cell j (the birth cell of a new special).</summary>
        void DropPops(int j)
        {
            foreach (var p in pops) if (p.j == j && p.it != null && p.it.go != null) UnityEngine.Object.Destroy(p.it.go);
        }

        // ------------------------------------------------------------------ read by HeroesGame

        /// <summary>Top edge of the board in play px (row 0 centre plus half a cell).</summary>

        public Vector2 Offset(int j)
        {
            var tk = Tuning<BoardFxTuning>.I;
            var o = Vector2.zero;
            if (fallH[j] > 0)
            {
                float t = Mathf.Max(0, fallT[j]), land = fallLand[j];   // under 0: it waits for High Tide's wave to pass
                if (t < land) o.y += fallH[j] - 0.5f * tk.gravity * t * t;
                else
                {
                    // a squash keeps the gem's base on the cell floor; the stretch after it lifts the top
                    o.y -= tk.gemHalf * tk.squashY * Wobble(j, tk);
                    // the small hop starts as the first squash ends
                    float h = t - land - tk.landQuarter;
                    if (h > 0 && h < tk.bounce) o.y += tk.bounceHeight * Mathf.Sin(Mathf.PI * h / tk.bounce) * Mathf.Min(1, fallH[j] / tk.bounceFullAt);
                }
            }
            else if (giveT[j] < 99) o.y -= tk.gemHalf * tk.squashY * GiveNow(j);
            o += AimOffset(j) + PushOffset(j) + TideOffset(j) + NetOffset(j) + reachLean[j];
            if (swapT[j] < tk.swapTime) o += swapFrom[j] * (1 - SwapEase(swapT[j] / tk.swapTime, tk));
            if (failT[j] < tk.failOut + tk.failBack)
            {
                o += failTo[j] * tk.failLunge * FailCurve(failT[j], tk);
                // the buzz: a fast sideways shiver across the swap line while the gems shake back, dying with it
                float u = failT[j] - tk.failOut;
                if (u > 0 && !ReducedMotion && failTo[j].sqrMagnitude > 1)
                {
                    var side = new Vector2(-failTo[j].y, failTo[j].x).normalized;
                    o += side * tk.failBuzz * Mathf.Sin(2 * Mathf.PI * tk.failBuzzHz * u) * (1 - u / tk.failBack);
                }
            }
            return o;
        }

        public Vector2 Scale(int j)
        {
            var tk = Tuning<BoardFxTuning>.I;
            if (slamT[j] < 0) return Vector2.zero;   // a new special waits for its match to burst
            var s = Vector2.one;
            if (fallH[j] > 0)
            {
                float t = fallT[j] - fallLand[j];
                if (t >= 0) { float k = Wobble(j, tk); s = new Vector2(1 + tk.squashX * k, 1 - tk.squashY * k); }
                else
                {
                    // falling: stretched along the fall by its speed
                    float k = tk.fallStretch * Mathf.Clamp01(tk.gravity * fallT[j] / tk.fallStretchAt);
                    s = new Vector2(1 - 0.5f * k, 1 + k);
                }
            }
            else if (giveT[j] < 99) { float k = GiveNow(j); s = new Vector2(1 + tk.squashX * k, 1 - tk.squashY * k); }
            if (swapT[j] < tk.swapTime && !ReducedMotion)
            {
                // stretched along the slide while it moves fastest, back to round by the overshoot
                float k = tk.swapStretch * Mathf.Sin(Mathf.PI * Mathf.Clamp01(swapT[j] / (tk.swapTime * 0.6f)));
                if (Mathf.Abs(swapFrom[j].x) > Mathf.Abs(swapFrom[j].y)) { s.x *= 1 + k; s.y *= 1 - 0.5f * k; }
                else { s.y *= 1 + k; s.x *= 1 - 0.5f * k; }
            }
            if (bornT[j] < tk.bornTime) s *= Mathf.Lerp(tk.bornFrom, 1f, Ease.OutBack(bornT[j] / tk.bornTime));
            if (slamT[j] < tk.gather + tk.slamTime)
            {
                // a new special: small while the light gathers into it, then it slams in from big
                float t = slamT[j];
                s *= t < tk.gather ? Mathf.Lerp(tk.gatherFrom, tk.gatherTo, t / tk.gather) : Mathf.LerpUnclamped(tk.slamFrom, 1f, Ease.OutBack((t - tk.gather) / tk.slamTime, ReducedMotion ? 0f : tk.slamOvershoot));
            }
            if (failT[j] < tk.failOut + tk.failBack)
            {
                // the two gems bump: squashed along the swap line while they touch
                float k = tk.failSquash * Mathf.Clamp01(FailCurve(failT[j], tk));
                if (Mathf.Abs(failTo[j].x) > Mathf.Abs(failTo[j].y)) s.x *= 1 - k; else s.y *= 1 - k;
            }
            // the idle hint: the two gems of a legal move swell softly now and then (Reduced motion: the glow only)
            if (hintOn && (j == hintA || j == hintB) && !ReducedMotion) s *= 1 + tk.hintScale * HintPulse(tk);
            // refills fall from above the board: grow them in as they cross the top edge so none is drawn over the boss
            if (fallH[j] > 0)
            {
                float above = HeroesFx.Cell(j).y + Offset(j).y - tk.boardTop;
                if (above > 0) s *= Mathf.Clamp01(1 - above / tk.edgeGrow);
            }
            return s * LiftScale(j) * NextGemScale(j) * TideScale(j) * NetScale(j);
        }

        public void Tick(float dt)
        {
            FinishBlasts();
            TickBlastLooks();
            var tk = Tuning<BoardFxTuning>.I;
            // borns of this frame: the fall event has come too, so each special is followed to the cell it fell to
            foreach (var pb in pendingBorn) { int land = LandedCell(pb.j); if (!BornLater(land, pb.kind, pb.group, pb.j)) Slam(land, pb.kind, pb.group, pb.j); }
            pendingBorn.Clear(); pops.Clear(); lastFall = null;
            // a fusion's blast and its fall come apart: what the fall needs from the blast is kept until then (FusionFx)
            if (fx.Fuse == null || fx.Fuse.Shown == null) { groups.Clear(); nextBlastOrigin = -1; newlyPrimed = null; }
            TideTick(dt); NetTick(dt);
            float settleEnd = Mathf.Max(tk.bounce + tk.landQuarter, tk.settle);
            for (int j = 0; j < FightLayout.Cells; j++)
            {
                float fdt = dt * fallRate; if (fallH[j] > 0) { fallT[j] += fdt; if (fallT[j] > fallLand[j] + settleEnd) fallH[j] = 0; }
                if (fallH[j] > 0 && fallT[j] >= fallLand[j] && fallT[j] - fdt < fallLand[j]) { Give(j); HeroesAudio.Play(SoundId.GemLand, 1, Mathf.Min(1, 0.5f + fallH[j] / 1000f), HeroesAudio.PanFor((j % 5) / 4f)); }   // first gem down this frame; the gap limit drops the rest
                if (swapT[j] < 99) swapT[j] += dt;
                if (bornT[j] < 99) bornT[j] += dt;
                if (failT[j] < 99) failT[j] += dt;
                if (slamT[j] < 99) slamT[j] += dt;
            }
            LeaveTick();
            MoveTick(dt);
            AimTick(dt);
            SnapPieces();
            for (int j = 0; j < FightLayout.Cells; j++) prevIce[j] = fx.IceShown(j);
            UpdateMarks();
            HintTick(dt, tk);
            ReachTick(dt);
        }

        // ------------------------------------------------------------------ idle hint

        float idleT, hintClock; int hintA = -1, hintB = -1; bool hintOn, hintLooked; int gemsHash;
        readonly FxItem[] hintGlow = new FxItem[2];

        /// <summary>Any board event: the player is playing, so the idle clock starts again and a shown hint goes.</summary>
        void Busy() { idleT = 0; hintLooked = false; ClearHint(); }

        void ClearHint()
        {
            hintOn = false; hintA = hintB = -1;
            for (int i = 0; i < 2; i++) { EndItem(hintGlow[i]); hintGlow[i] = null; }
        }

        /// <summary>0..1: a soft swell twice a period, then a rest, so the hint breathes rather than blinks.</summary>
        float HintPulse(BoardFxTuning tk)
        {
            float u = Mathf.Repeat(hintClock, Mathf.Max(0.3f, tk.hintPeriod)) / Mathf.Max(0.3f, tk.hintPeriod);
            return u < 0.5f ? Mathf.Pow(Mathf.Sin(u * 2 * Mathf.PI), 2) : 0f;
        }

        /// <summary>
        /// After <c>hintDelay</c> idle seconds with the board free, finds one swap that makes a match (as the rules'
        /// CountPlays does, on a copy of the gems, never the live board) and shimmers its two gems until the player acts.
        /// </summary>
        void HintTick(float dt, BoardFxTuning tk)
        {
            var g = fx.G;
            if (g == null || g.gems == null || tk.hintDelay <= 0) { ClearHint(); return; }
            int h = 17; for (int j = 0; j < g.gems.Length; j++) h = h * 31 + g.gems[j] * 7 + (g.sg != null && j < g.sg.Length ? g.sg[j] : 0);
            bool moving = false; for (int j = 0; j < FightLayout.Cells; j++) if (fallH[j] > 0 || swapT[j] < tk.swapTime || failT[j] < 99 && failT[j] < tk.failOut + tk.failBack) { moving = true; break; }
            bool free = false; try { free = Rules.CanSwap(g); } catch (System.Exception) { free = false; }
            if (!free || moving || h != gemsHash) { gemsHash = h; Busy(); return; }
            idleT += dt;
            if (hintOn) { hintClock += dt; return; }
            if (idleT < tk.hintDelay || hintLooked) return;
            hintLooked = true;
            if (!FindHint(g, out hintA, out hintB)) { hintA = hintB = -1; return; }
            hintOn = true; hintClock = 0;
            if (S == null) return;
            int k = 0;
            foreach (int j in new[] { hintA, hintB })
            {
                int c = g.gems[j], sg = g.sg != null && j < g.sg.Length ? g.sg[j] : 0;
                var sp = c >= 0 && c < 5 ? BoardLook.Gem(c, sg) : null;
                if (sp == null) { k++; continue; }
                var col = Color.Lerp(HeroesPalette.Glow(c), Color.white, tk.hintWhite); int jj = j;
                var it = S.Sprite(FxLayer.BoardFx, sp, HeroesFx.Cell(j), Vector2.one * tk.hintSize, Fx.Hdr(col, 0), FxMat.Silhouette(tk.hintBright, true), 99999f, (q, p) =>
                {
                    var sc = Scale(jj); q.rt.localScale = new Vector3(sc.x, sc.y, 1);
                    q.rt.anchoredPosition = HeroesFx.Cell(jj) + Offset(jj);
                    float fadeIn = Mathf.Clamp01(hintClock / 0.3f);
                    q.img.color = Fx.Hdr(col, tk.hintAlpha * fadeIn * (0.25f + 0.75f * HintPulse(tk)));
                }, 0, true);
                hintGlow[k++] = it;
            }
        }

        /// <summary>The first swap of two unfrozen gems that makes a match of a standing hero's colour (Rules.CountPlays), on a copy of the gems.</summary>
        static bool FindHint(Game g, out int a, out int b)
        {
            a = b = -1;
            const int W = 5; var G = (int[])g.gems.Clone();
            for (int j = 0; j < G.Length; j++)
                for (int q = 0; q < 2; q++)
                {
                    int o = q == 0 ? j + 1 : j + W;
                    if (o >= G.Length || (q == 0 && o % W == 0) || Rules.FixedCell(g, j) || Rules.FixedCell(g, o)) continue;
                    int t = G[j]; G[j] = G[o]; G[o] = t;
                    bool ok = false;
                    foreach (var x in Rules.FindGroups(g, G, g.piece, g.hpc != null ? Rules.SwappedHpc(g.hpc, j, o) : null))
                        if (g.team == null || Rules.ColourLive(g, x.K) || (g.lab != null && Rules.CanRise(g))) { ok = true; break; }
                    t = G[j]; G[j] = G[o]; G[o] = t;
                    if (ok) { a = j; b = o; return true; }
                }
            return false;
        }

        // ------------------------------------------------------------------ events

        /// <summary>The step after this link against a normal one: a link that waits 60% as long falls 1 / 0.6 as fast. 1 with the switch off.</summary>
        internal static float FallRate(Game g) => g == null || g.res == null || !g.lab.quickchain ? 1 : Mathf.Clamp((float)(Data.StepT / System.Math.Max(0.01, g.res.T)), 1, (float)(1 / Data.QuickFloor));

        public void Fall(IReadOnlyList<int> fall)
        {
            FinishBlasts();
            Busy();
            if (fall == null) return;
            var tk = Tuning<BoardFxTuning>.I; fallRate = FallRate(fx.G);
            float wait = WaitNow; var oldT = new[] { slideA >= 0 ? swapT[slideA] : 99, slideB >= 0 ? swapT[slideB] : 99 };
            for (int j = 0; j < FightLayout.Cells && j < fall.Count; j++)
            {
                if (fall[j] <= 0) continue;
                float h = fall[j] * tk.fallPerCell * FightLayout.CellScale;
                fallH[j] = h; fallT[j] = 0; fallLand[j] = Mathf.Sqrt(2 * h / tk.gravity);
                swapT[j] = 99;   // a gem falling into a swapped cell is not the swapped gem: no slide, overshoot or stretch on it
            }
            if (wait > 0) CarrySlide(fall, oldT);
            lastFall = new int[FightLayout.MostCells];
            for (int j = 0; j < FightLayout.Cells && j < fall.Count; j++) lastFall[j] = fall[j];
            HangFalls(wait * fallRate);
            if (!NetRound(fall)) TideRound(fall);
            LightNextAfterFall();
        }

        /// <summary>
        /// Landing wobble, 1 at the landing (full squash), through a stretch, dying away over <c>settle</c>; scaled by
        /// how far the gem fell. Positive squashes, negative stretches.
        /// </summary>
        float Wobble(int j, BoardFxTuning tk)
        {
            float u = fallT[j] - fallLand[j];
            if (u < 0 || u > tk.settle) return 0;
            // reduced motion: the first squash only, no stretch and no wobble after it
            if (ReducedMotion && u > tk.landQuarter) return 0;
            float amp = LandWeight(j);
            float fade = u > tk.settle * 0.7f ? 1 - (u - tk.settle * 0.7f) / (tk.settle * 0.3f) : 1;   // reach exactly 1 x 1 at the end
            return amp * fade * Mathf.Exp(-tk.landDecay * u) * Mathf.Cos(0.5f * Mathf.PI * u / tk.landQuarter);
        }

        /// <summary>Failed swap travel as a share of the lunge: out to 1 by failOut, then a dying shake back through 0.</summary>
        float FailCurve(float t, BoardFxTuning tk)
        {
            if (t < tk.failOut) return Ease.OutQuad(t / tk.failOut);
            float u = t - tk.failOut;
            if (u > tk.failBack) return 0;
            if (ReducedMotion) return 1 - Ease.OutQuad(u / tk.failBack);   // one ease back, no shake
            return Mathf.Exp(-tk.failDecay * u) * Mathf.Cos(2 * Mathf.PI * tk.failHz * u) * (1 - u / tk.failBack);
        }

        bool ReducedMotion => S != null && S.feel != null && S.feel.reducedMotion;

        /// <summary>Swap slide progress 0..1: eases out past the cell by the overshoot and settles back (plain ease under reduced motion).</summary>
        float SwapEase(float t, BoardFxTuning tk) => ReducedMotion || tk.swapOvershoot <= 0 ? Ease.OutCubic(t) : Ease.OutBack(t, tk.swapOvershoot);

        /// <summary>The cell a gem at pre-gravity cell j ended on: same column, the row whose fall count leads back to j's row.</summary>
        int LandedCell(int j)
        {
            if (lastFall == null) return j;
            int c = j % 5, r0 = j / 5;
            for (int r = 4; r >= 0; r--) { int d = r * 5 + c; if (r - lastFall[d] == r0) return d; }
            return j;
        }

        /// <summary>
        /// A swap the rules refused (no match there): the two gems lunge at each other, bump, and shake back to their
        /// cells with a small red glow where they touched. The rules never moved them, so this is display only. The game
        /// calls it where it shows "No match there".
        /// </summary>
        public void SwapFail(int a, int b)
        {
            Busy();
            if (a < 0 || b < 0 || a >= FightLayout.Cells || b >= FightLayout.Cells || a == b) return;
            var tk = Tuning<BoardFxTuning>.I;
            Vector2 pa = HeroesFx.Cell(a), pb = HeroesFx.Cell(b);
            failTo[a] = pb - pa; failT[a] = 0;
            failTo[b] = pa - pb; failT[b] = 0;
            HeroesAudio.Play(SoundId.SwapFail, 1, 1, HeroesAudio.PanFor(((pa.x + pb.x) / 2 - 140) / 800f));
            if (S == null) return;
            // drawn over the gems, not added to them, so the red stays red: a soft disc where they touch and a thin ring
            var mid = (pa + pb) / 2; var col = tk.failGlow; float life = tk.failGlowLife, size = tk.failGlowSize, ga = tk.failGlowAlpha, delay = tk.failOut * 0.4f;
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Dot), mid, Vector2.one * size, Fx.Hdr(col, 0), FxMat.Alpha(tk.failGlowBright), life, (it, p) =>
            {
                float k = Ease.Bump(p, 0.25f);
                it.rt.sizeDelta = Vector2.one * size * (0.5f + 0.5f * k);
                it.img.color = Fx.Hdr(col, ga * k);
            }, delay, true);
            BoardLook.LineRing(S, FxLayer.BoardFx, mid, col, tk.failRingFrom, tk.failRingTo, tk.failRingWidth, tk.failRingLife, tk.failRingAlpha, delay, true);
        }

        public void Swap(int a, int b)
        {
            Busy();
            if (a < 0 || b < 0 || a >= FightLayout.Cells || b >= FightLayout.Cells) return;
            float left = 1 - TakeAim(a, b);   // a held swap has slid there already: only the rest of the way is left
            swapFrom[a] = (HeroesFx.Cell(b) - HeroesFx.Cell(a)) * left; swapT[a] = 0;
            swapFrom[b] = (HeroesFx.Cell(a) - HeroesFx.Cell(b)) * left; swapT[b] = 0;
            SlideStart(a, b);
        }

        /// <summary>
        /// A new special (HTML fxC_born). The rules place it at once and gravity may drop it in the same step, so the look
        /// waits for this frame's fall event and plays in <see cref="Tick"/> on the cell the special landed on.
        /// </summary>
        public void Born(int j, int kind)
        {
            if (j < 0 || j >= FightLayout.Cells) return;
            IReadOnlyList<int> group = null;
            foreach (var gr in groups) if (gr != null && Contains(gr, j)) { group = gr; break; }
            pendingBorn.Add((j, kind, group));
        }

        static bool Contains(IReadOnlyList<int> list, int j) { for (int i = 0; i < list.Count; i++) if (list[i] == j) return true; return false; }

        /// <summary>
        /// The matched gems' light pulls into the new special's cell over <c>gather</c> seconds while the special sits
        /// small, then it slams in from big with a flash of its shape in its own colour, a painted burst and a shake (S1 blast, S2 prism plus
        /// sparks). Everything runs on real time so it meets the gem tween even through a hit-stop.
        /// </summary>
        void Slam(int j, int kind, IReadOnlyList<int> group, int from)
        {
            if (j < 0 || j >= FightLayout.Cells) return;
            var tk = Tuning<BoardFxTuning>.I;
            slamT[j] = 0;
            if (S == null) return;
            DropPops(from);
            var at = HeroesFx.Cell(j);
            var g = fx.G;
            int c = g != null && g.gems != null && j < g.gems.Length ? g.gems[j] : -1;
            int sg = kind == 2 ? 2 : 1;
            var glow = c >= 0 && c < 5 ? HeroesPalette.Glow(c) : Color.white;
            var light = Color.Lerp(glow, Color.white, 0.5f);
            // a special born from a match that feeds a live ramp: painted rings in the gem's colour, no white ones
            int dress = BoardLook.Dress(g, c);
            float gather = tk.gather;
            // the light: a bright mote from every other matched cell, accelerating into the special
            if (group != null)
                foreach (var m in group)
                {
                    if (m == from || m < 0 || m >= FightLayout.Cells) continue;
                    if (c >= 0) BoardLook.Mote(S, FxLayer.BoardFx, HeroesFx.Cell(m), at, c, glow, gather, tk.gatherMoteWidth);
                    else Fx.Bolt(FxLayer.BoardFx, HeroesFx.Cell(m), at, light, gather, tk.gatherMoteWidth, 0, null, FxShape.Glow, tk.gatherMoteBright, tk.gatherTrail, 0, true, true);
                }
            // a glow that swells at the cell as the light arrives
            // a prism takes a smaller light than a blast gem: it lands in the glow of its own match of five
            float less = kind == 2 ? Tuning<ElementFxTuning>.I.primeSize : 1;
            float g0 = tk.gatherGlowFrom * less, g1 = tk.gatherGlowTo * less;
            float fade = tk.gatherGlowFade;
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), at, Vector2.one * g0, Fx.Hdr(glow, 0), FxMat.Add(tk.gatherGlowBright), gather + fade, (it, p) =>
            {
                float t = it.age / gather;
                it.rt.sizeDelta = Vector2.one * Mathf.Lerp(g0, g1, Ease.InQuad(Mathf.Clamp01(t)));
                it.img.color = Fx.Hdr(glow, t < 1 ? 0.4f + 0.6f * t : 1 - (it.age - gather) / fade);
            }, 0, true);
            // the slam: a flash of the special's own shape in its own light (a prism's is white), shrinking with it
            var sp = BoardLook.Gem(c >= 0 ? c : 0, sg);
            float from0 = tk.slamFrom, flashLife = tk.slamFlashLife; var flashCol = kind == 2 ? light : glow;
            if (sp != null)
                S.Sprite(FxLayer.BoardFx, sp, at, Vector2.one * tk.slamFlashSize, Fx.Hdr(flashCol, 0), FxMat.Silhouette(tk.slamFlashBright, true), flashLife, (it, p) =>
                {
                    it.rt.localScale = Vector3.one * Mathf.Lerp(from0 * 1.08f, 1.02f, Ease.OutCubic(p));
                    it.img.color = Fx.Hdr(flashCol, 0.95f * (1 - Ease.InQuad(p)));
                }, gather, true);
            // the special itself, drawn a sort step above the board effects while it gathers and slams, so no glow,
            // ring or ghost covers it; it follows the cell's own offset and scale and hides once the slam has settled and
            // the slam flash and the painted burst under it have faded, so neither washes over the special
            var spc = BoardLook.Gem(c >= 0 ? c : 0, sg);
            if (spc != null && c >= 0 && c < 5)
            {
                float slammed = gather + Mathf.Max(tk.slamTime, flashLife), end = gather + Abilities.ElementFx.Life(Mathf.Max(tk.slamBurst.y, Tuning<ElementFxTuning>.I.lightLife)); end = Mathf.Max(end, slammed); float size = tk.specialSize; int jj = j;
                var copy = S.Sprite(FxLayer.BoardFx, spc, at, Vector2.one * size, Color.white, FxMat.Alpha(1f), end + 0.1f, (it, p) =>
                {
                    bool on = slamT[jj] < end; if (on && slamT[jj] >= slammed) { var n = fx.G; on = n != null && n.gems[jj] == c && n.sg[jj] == sg; }   // gone from here already: a swap, or the next link of the chain
                    it.rt.anchoredPosition = at + Offset(jj);
                    var sc = Scale(jj); it.rt.localScale = new Vector3(sc.x, sc.y, 1);
                    it.img.color = new Color(1, 1, 1, on ? 1 : 0);
                }, 0, true);
                var cv = copy.go.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = (int)FxLayer.BoardFx + tk.specialSort;
            }
            S.After(gather, () =>
            {
                var rc = kind == 2 ? glow : tk.bornColour;
                HeroesAudio.Play(SoundId.SpecialBorn, kind == 2 ? 1.12f : 1f, 1, HeroesAudio.PanFor((at.x - 140) / 800f));
                if (dress != 0)
                {
                    Fx.ArtRing(FxLayer.BoardFx, at, light, tk.slamRingFrom, Mathf.Min(240, tk.slamRingTo), tk.slamRingLife, 1f, false, 0, 1f);
                    BoardLook.DressGroup(S, dress, at, c, Tuning<BoardLookTuning>.I);
                }
                else
                {
                    // painted: a gold sun burst for a blast gem, a burst in the gem's light for a prism. No rings: they
                    // stood over the gems as clear bubbles.
                    var burst = kind == 2 ? null : FxArt.Pick("sun-flare");
                    if (burst != null && Abilities.ElementFx.Flash(FxLayer.BoardFx, at, tk.slamBurst.x, tk.slamBurst.y) != null) { }
                    else if (burst != null)
                        S.Sprite(FxLayer.BoardFx, burst, at, Vector2.zero, new Color(1, 1, 1, 0), FxMat.Add(tk.slamBurst.z), tk.slamBurst.y, (it, p) =>
                        {
                            it.rt.sizeDelta = Vector2.one * tk.slamBurst.x * (0.55f + 0.45f * Ease.OutCubic(p));
                            it.img.color = new Color(1, 1, 1, 1 - Ease.InQuad(p));
                        }, 0, true);
                    else Fx.ArtImpact(FxLayer.BoardFx, at, light, tk.slamBurst.x * 1.2f * less, tk.slamBurst.y, tk.slamBurst.z);
                }
                Fx.Glow(FxLayer.BoardFx, at, rc, tk.bornGlowSize * less, tk.bornGlowLife, tk.bornGlowBright);
                if (kind == 2)
                {
                    var b = Fx.Sparks(Color.white, light).Count(tk.prismSparks); b.speedMin = tk.prismSparkSpeed * 0.7f; b.speedMax = tk.prismSparkSpeed; b.gravity = 0; b.radius = tk.prismSparkRadius; b.Settle(tk.prismSettle);
                    Fx.Emit(FxLayer.BoardFx, at, b);
                    S.Shake(tk.prismSlamShake);
                }
                else
                {
                    S.Shake(tk.blastSlamShake);
                }
            }, true);
        }

        /// <summary>
        /// Pop ghosts: a copy of the gem itself that swells and fades (its own cut and colours, so no flat pale octagon is
        /// left on the board), a light core and a few sparks per cell. The plain gem-shaped copy is the fallback.
        /// </summary>
        public void PopCell(int j, int c, float delay = 0, float sparks = 1f)
        {
            if (S == null || c < 0 || c > 4) return;
            var tk = Tuning<BoardFxTuning>.I;
            var at = HeroesFx.Cell(j); var core = HeroesPalette.Core(c); var glow = HeroesPalette.Glow(c);
            float swell = tk.popSwell, white = tk.popWhite;
            var gem = BoardLook.Gem(c, 0);
            if (gem != null)
                S.Sprite(FxLayer.BoardFx, gem, at, new Vector2(tk.popSize, tk.popSize), Color.white, FxMat.Alpha(1f), tk.popLife, (it, p) =>
                {
                    it.rt.localScale = Vector3.one * (1 + swell * Ease.OutCubic(p));
                    it.img.color = new Color(1, 1, 1, 1 - Ease.InQuad(p));
                }, delay);
            else
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Gem), at, new Vector2(tk.popSize, tk.popSize), core, FxMat.Alpha(tk.popBright), tk.popLife, (it, p) =>
            {
                it.rt.localScale = Vector3.one * (1 + swell * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(Color.Lerp(core, Color.white, p * white), 1 - Ease.InQuad(p));
            }, delay);
            Fx.Glow(FxLayer.BoardFx, at, glow, tk.popGlowSize, tk.popGlowLife, tk.popGlowBright, delay);
            if (sparks > 0)
            {
                var b = Fx.Sparks(glow, core).Count(Mathf.RoundToInt(tk.popSparks * sparks)); b.speedMin = tk.sparkSpeedMin; b.speedMax = tk.sparkSpeedMax; b.sizeMin = tk.sparkSizeMin; b.sizeMax = tk.sparkSizeMax; b.gravity = tk.sparkGravity; b.Settle(tk.popSettle);
                if (delay <= 0) Fx.Emit(FxLayer.BoardFx, at, b); else S.After(delay, () => Fx.Emit(FxLayer.BoardFx, at, b));
            }
        }

        public void Match(GameEvent e)
        {
            Busy();
            blastLink = e.Int("chain");
            var cells = e.Ints("cells"); if (cells != null) groups.Add(cells);
            Burst(e, cells, () => { if (S != null && OneBrightBlast) MatchLook(e); else Link(() => BoardLook.Match(this, e)); });
        }
        public void Blast(GameEvent e)
        {
            int kind = e.Int("kind");
            int at = e.Int("at");
            NoteBlast(e);
            if (S != null && at >= 0 && at < fallH.Length && kind >= 1 && kind <= 4 && OneBrightBlast)
            {
                pendingBlasts.Add(e);
                return;
            }
            FinishPrimeMark(e.Int("at"), true);
            Link(() => BoardLook.Blast(this, e));
        }

        /// <summary>Remembers where a blast came from, for the light on the special that goes off next.</summary>
        internal void NoteBlast(GameEvent e)
        {
            int kind = e.Int("kind"), at = e.Int("at");
            if (at == nextLightCell) ClearNextLight();
            if (at >= 0 && at < fallH.Length && kind >= 1 && kind <= 4 && LightNextBlast)
            {
                nextBlastOrigin = at; nextBlastKind = kind; nextBlastColour = Mathf.Clamp(e.Int("k"), 0, 4);
            }
        }

        /// <summary>Where the gem now in cell j comes from in the swap that just played, as an offset from the cell (0 when it has slid there already).</summary>
        internal Vector2 SwapStart(int j) => swapT[j] < Tuning<BoardFxTuning>.I.swapTime ? swapFrom[j] : Vector2.zero;

        void FinishPrimeMark(int at, bool flare)
        {
            if (at < 0 || at >= FightLayout.Cells || primeMark[at] == null || !primeMark[at].Alive || S == null) return;
            if (flare)
            {
                var tk = Tuning<BoardFxTuning>.I;
                Fx.Glow(FxLayer.BoardFx, HeroesFx.Cell(at) + Offset(at), Color.white, 200 * tk.primedRing, Mathf.Max(0.05f, tk.primedFlare), 2f, 0, 0.3f);
            }
            EndItem(primeMark[at]); primeMark[at] = null;
        }

        public void Spell(GameEvent e) => BoardLook.Spell(this, e);
        public void FrostCrystal(int j, float delay, HeroesPalette.BossCols pal) => BoardLook.Frost(this, j, delay, pal);

        /// <summary>The plain match look (BoardLook may replace it).</summary>
        public void MatchBasic(GameEvent e)
        {
            var cells = e.Ints("cells"); int c = e.Int("c"), n = e.Int("n"), chain = e.Int("chain");
            if (cells == null) return;
            var tk = Tuning<BoardFxTuning>.I;
            Vector2 mid = Vector2.zero; foreach (var j in cells) mid += HeroesFx.Cell(j); mid /= Mathf.Max(1, cells.Count);
            foreach (var j in cells) PopCell(j, c);
            var glow = HeroesPalette.Glow(c);
            if (n >= 4) Fx.ArtRing(FxLayer.BoardFx, mid, glow, tk.matchRingFrom, tk.matchRingTo + tk.matchRingStep * (n - 4), tk.matchRingLife, tk.matchRingBright);
            if (n >= 5) { Fx.Ring(FxLayer.BoardFx, mid, Color.white, tk.bigRingFrom, tk.bigRingTo, tk.bigRingLife, tk.bigRingBright, true, tk.bigRingDelay); if (S != null) S.Shake(1); }
        }

        public void BlastBasic(GameEvent e)
        {
            int at = e.Int("at"), kind = e.Int("kind"); var cells = e.Ints("cells"); var ks = e.Ints("ks");
            if (at < 0 || at >= FightLayout.Cells) return;
            var tk = Tuning<BoardFxTuning>.I;
            var p = HeroesFx.Cell(at);
            Fx.Glow(FxLayer.BoardFx, p, tk.blastGlow, tk.blastGlowSize, tk.blastGlowLife, tk.blastGlowBright);
            Fx.Ring(FxLayer.BoardFx, p, tk.blastRing, tk.blastRingFrom, tk.blastRingTo, tk.blastRingLife, tk.blastRingBright);
            if (cells != null)
                for (int i = 0; i < cells.Count; i++)
                {
                    int j = cells[i]; float d = Vector2.Distance(HeroesFx.Cell(j), p) / tk.blastReach;
                    PopCell(j, ks != null && i < ks.Count ? ks[i] : 0, d, tk.blastSparks);
                }
            if (S != null) { S.Shake(2); S.HitStop(1); }
        }

        public void SpellBasic(GameEvent e)
        {
            var cells = e.Ints("cells"); int c = e.Int("c");
            if (cells == null) return;
            var tk = Tuning<BoardFxTuning>.I;
            var glow = HeroesPalette.Glow(c);
            for (int i = 0; i < cells.Count; i++) Fx.Glow(FxLayer.BoardFx, HeroesFx.Cell(cells[i]), glow, tk.spellGlowSize, tk.spellGlowLife, tk.spellGlowBright, i * tk.spellGlowStep);
        }

        /// <summary>
        /// Special fusion (HTML fxC_fusion): the two swapped specials, drawn as white outlined squares with a cross, pull
        /// together to their midpoint, then flare white with a ring and the fusion's name over the board. With the sheet a sweep of light on each closes on the other. The blasts it
        /// sets off arrive in the same rules step and play through <see cref="Blast"/> as usual.
        /// </summary>
        public void Fusion(int a, int b, string what)
        {
            if (S == null || a < 0 || b < 0 || a >= FightLayout.Cells || b >= FightLayout.Cells) return;
            var tk = Tuning<BoardFxTuning>.I;
            Vector2 pa = HeroesFx.Cell(a), pb = HeroesFx.Cell(b), mid = (pa + pb) / 2;
            float Pull = tk.fusePull, Size = tk.fuseSize, Line = tk.fuseLine, cross = tk.fuseCross, split = tk.fuseSplit, shrink = tk.fuseShrink, fuseA = tk.fuseAlpha;
            var flare = FxArt.Pick("sun-flare");
            // moving: a sweep of light on each special, in its own colour, closes on the other at the middle. Two blasts or two
            // prisms set off their own sheets in the same step (BoardLook.Blast), so there the fusion adds none
            var ek = Tuning<ElementFxTuning>.I; bool sheets = FxArt.Usable("flip-slash-arc"), own = what != null && (what.StartsWith("Prism + prism") || what.StartsWith("Blast + blast"));
            foreach (var from in new[] { pa, pb })
            {
                if (sheets)
                {
                    if (own) continue;
                    var gems = fx.G != null ? fx.G.gems : null; int cell = from == pa ? a : b, gem = gems != null && cell < gems.Length ? gems[cell] : -1;
                    var begin = from; float way = Mathf.Atan2(mid.y - from.y, mid.x - from.x) * Mathf.Rad2Deg;
                    Abilities.ElementFx.Gem("flip-slash-arc", from, ek.fuseSweep, gem >= 0 && gem < 5 ? HeroesPalette.Glow(gem) : tk.bornColour, way + 90, false, 0.5f, 0, (it, fg, p) =>
                        it.rt.anchoredPosition = fg.Still ? begin : Vector2.Lerp(begin, mid, Ease.InOutSine(p)));
                    continue;
                }
                if (flare != null)
                {
                    // painted: a sun burst on each special pulls in to the middle (the white outlined squares were code shapes)
                    var start0 = from; float turn = from == pa ? 0 : 22;
                    S.Sprite(FxLayer.BoardFx, flare, from, Vector2.one * Size * 1.4f, new Color(1, 1, 1, 0), FxMat.Add(1.2f), Pull, (it, p) =>
                    {
                        float k = Ease.InOutSine(Mathf.Clamp01(p / split));
                        it.rt.anchoredPosition = Vector2.Lerp(start0, mid, k);
                        it.rt.sizeDelta = Vector2.one * Size * Mathf.Lerp(1.4f, 1.9f, k); it.rt.localRotation = Quaternion.Euler(0, 0, turn + 40 * p);
                        it.img.color = new Color(1, 1, 1, p < split ? fuseA * Ease.Win(p, 0, 0.2f) : fuseA * (1 - (p - split) / (1 - split)));
                    }, 0, true);
                    continue;
                }
                var g = S.Group(FxLayer.BoardFx, from, Pull, null, 0, true);
                var bars = new UnityEngine.UI.Image[6];
                for (int i = 0; i < 6; i++)
                {
                    var o = new GameObject("fuse", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
                    var r = (RectTransform)o.transform; r.SetParent(g.rt, false);
                    var im = o.GetComponent<UnityEngine.UI.Image>(); im.color = Fx.Hdr(Color.white, 1); im.material = FxMat.Add(tk.fuseBright); im.raycastTarget = false;
                    bars[i] = im;
                }
                // outline: top, bottom, left, right; cross: across, down (70% of the square, as the HTML)
                bars[0].rectTransform.anchoredPosition = new Vector2(0, Size / 2); bars[0].rectTransform.sizeDelta = new Vector2(Size, Line);
                bars[1].rectTransform.anchoredPosition = new Vector2(0, -Size / 2); bars[1].rectTransform.sizeDelta = new Vector2(Size, Line);
                bars[2].rectTransform.anchoredPosition = new Vector2(-Size / 2, 0); bars[2].rectTransform.sizeDelta = new Vector2(Line, Size);
                bars[3].rectTransform.anchoredPosition = new Vector2(Size / 2, 0); bars[3].rectTransform.sizeDelta = new Vector2(Line, Size);
                bars[4].rectTransform.sizeDelta = new Vector2(Size * cross, Line);
                bars[5].rectTransform.sizeDelta = new Vector2(Line, Size * cross);
                var start = from;
                g.tick = (it, p) =>
                {
                    float k = Ease.InOutSine(Mathf.Clamp01(p / split));
                    it.rt.anchoredPosition = Vector2.Lerp(start, mid, k);
                    it.rt.localScale = Vector3.one * (1 - shrink * k);
                    float alpha = p < split ? fuseA : fuseA * (1 - (p - split) / (1 - split));
                    foreach (var im in bars) im.color = Fx.Hdr(Color.white, alpha);
                };
            }
            // the flare where they meet, then a ring and a few glints
            Fx.Glow(FxLayer.BoardFx, mid, Color.white, tk.fuseGlowSize, tk.fuseGlowLife, tk.fuseGlowBright, Pull * split);
            Fx.ArtRing(FxLayer.BoardFx, mid, tk.bornColour, tk.fuseRingFrom, Mathf.Min(BoardLook.PaintRingMax, tk.fuseRingTo), tk.fuseRingLife, tk.fuseRingBright, false, Pull * split);
            S.After(Pull * split, () => { Fx.Emit(FxLayer.BoardFx, mid, Fx.Glints(Color.white, tk.fuseGlint)); S.Shake(2); }, true);
            // prism + prism is the board clear and blast + blast the wide blast: each shows its own single name
            if (!string.IsNullOrEmpty(what) && !what.StartsWith("Prism + prism") && !what.StartsWith("Blast + blast")) S.After(tk.fuseNameDelay, () => Tag(TagFusion, () => fx.Numbers.Stamp(what + "!", mid + tk.fuseNameOffset, Color.white, tk.fuseNameSize, tk.fuseNameLife)), true);
        }

        public void Shuffle()
        {
            Busy();
            var tk = Tuning<BoardFxTuning>.I;
            for (int j = 0; j < FightLayout.Cells; j++) { bornT[j] = 0; Fx.Glow(FxLayer.BoardFx, HeroesFx.Cell(j), Color.white, tk.shuffleGlowSize, tk.shuffleGlowLife, tk.shuffleGlowBright, (j % 5 + j / 5) * tk.shuffleStep); }
        }

        public void Thaw()
        {
            var tk = Tuning<BoardFxTuning>.I;
            for (int j = 0; j < FightLayout.Cells; j++)
            {
                if (!prevIce[j]) continue;
                var b = Fx.Shards(tk.thawShard, Color.white).Count(tk.thawCount); b.sizeMin = tk.thawSizeMin; b.sizeMax = tk.thawSizeMax;
                b.Art("rime-shard", 1f, tk.artShardScale);   // painted ice when it is there, the drawn shard when not
                Fx.Emit(FxLayer.BoardFx, HeroesFx.Cell(j), b);
            }
        }

        /// <summary>A frost crystal that falls onto cell j and lands after <paramref name="delay"/> (the ice shows then).</summary>
        public void FrostBasic(int j, float delay, HeroesPalette.BossCols pal)
        {
            if (S == null || j < 0 || j >= FightLayout.Cells) return;
            var tk = Tuning<BoardFxTuning>.I;
            var to = HeroesFx.Cell(j); var from = fx.BossCentre;
            var col = pal != null ? pal.second : tk.frostColour;
            float travel = Mathf.Min(tk.frostTravel, delay);
            Fx.Bolt(FxLayer.Travel, from, to, col, travel, tk.frostBoltWidth, 0, () =>
            {
                Fx.ArtRing(FxLayer.BoardFx, to, col, tk.frostRingFrom, tk.frostRingTo, tk.frostRingLife, tk.frostRingBright);
                var b = Fx.Shards(col, Color.white).Count(tk.frostShards); b.sizeMin = tk.frostSizeMin; b.sizeMax = tk.frostSizeMax;
                b.Art("rime-shard", 1f, tk.artShardScale);
                Fx.Emit(FxLayer.BoardFx, to, b);
            }, FxShape.Flake, tk.frostBoltBright, 6, Mathf.Max(0, delay - travel), true, true);
        }

        // ------------------------------------------------------------------ boss pieces

        static Color PieceColour(string k)
        {
            var tk = Tuning<BoardFxTuning>.I;
            switch (k)
            {
                case "spike": return tk.spikeColour;
                case "ember": return tk.emberColour;
                case "shell": return tk.shellColour;
                case "cage": return Tuning<HeroesGameHudTuning>.I.cageLight;
                case "lock": return tk.lockColour;
                case "eye": return tk.eyeColour;
                default: return Color.white;
            }
        }

        /// <summary>
        /// A placed piece's flight (HTML fxA_place): a mote in the piece's colour, led by a small dart in the boss accent,
        /// arcs from the boss to the cell over <paramref name="beat"/>. HeroesFx calls it as the beat starts and runs
        /// <see cref="Piece"/> (the settle) when the beat ends.
        /// </summary>
        public void PlaceFlight(GameEvent e, float beat)
        {
            int j = e.Int("j"); if (S == null || j < 0 || j >= FightLayout.Cells) return;
            var tk = Tuning<BoardFxTuning>.I;
            var accent = fx.Boss.View != null ? fx.Boss.View.pal.accent : Color.white;
            var from = fx.BossCentre; var to = HeroesFx.Cell(j);
            var col = PieceColour(e.Str("k"));
            // what flies is what lands: a painted thorn for a spike or a shell, the padlock, a coal. It falls point down and
            // leans once on the way; an eye, which has no painting of its own, comes as one soft light
            string kind = e.Str("k"); bool thorn = kind == "spike" || kind == "shell";
            string name = thorn ? "grove-thorn" : kind == "lock" ? "veil-lock" : kind == "ember" ? "ember-coal" : null;
            var art = name != null ? FxArt.Pick(name, thorn ? (kind == "spike" ? 1 : 0) : j) : null;
            if (art == null)
            {
                S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), from, Vector2.one * tk.flightMoteWidth, Fx.Hdr(Color.Lerp(col, accent, tk.placeAccent), 0), FxMat.Add(tk.flightMoteBright), beat, (it, p) =>
                {
                    var q = Vector2.Lerp(from, to, p); q.y += tk.flightArc * 4 * p * (1 - p);
                    it.rt.anchoredPosition = q;
                    it.img.color = Fx.Hdr(Color.Lerp(col, accent, tk.placeAccent), Mathf.Clamp01(p / 0.1f));
                }, 0, true);
                return;
            }
            bool add = FxArt.Additive(name); var bark = thorn ? Tuning<HeroesGameHudTuning>.I.spikeBark : Color.white;
            float h = thorn ? tk.flightThorn : tk.flightThorn * 0.6f, w = h * FxArt.Aspect(name), lean = to.x < from.x ? 1 : -1;
            S.Sprite(FxLayer.Travel, art, from, new Vector2(w, h), new Color(bark.r, bark.g, bark.b, 0), add ? FxMat.Add(1.2f) : FxMat.Alpha(1f), beat, (it, p) =>
            {
                float q = Ease.InQuad(p) * 0.5f + p * 0.5f;   // it falls faster as it nears the cell
                var at = Vector2.Lerp(from, to, q); at.y += tk.flightArc * 4 * q * (1 - q);
                it.rt.anchoredPosition = at; it.rt.localRotation = Quaternion.Euler(0, 0, (thorn ? 180 : 0) + lean * 35 * (1 - q));
                it.rt.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, p);
                it.img.color = new Color(bark.r, bark.g, bark.b, Mathf.Clamp01(p / 0.1f));
            }, 0, true);
        }


        /// <summary>
        /// Boss piece events, one look per op (HTML fxA_place, fxA_boom and the piece ops at 299 to 304, 583, 731):
        /// place settles in, boom runs a spear up the column, dent and crack break the shell, clear lifts an eye or a lock,
        /// defuse snuffs a spike, free rings every shell and lock that was on the board.
        /// </summary>
        public void Piece(GameEvent e)
        {
            string op = e.Str("op");
            if (op == "free") { PieceFree(); return; }
            if (S == null) return;   // no effect stage (batchmode, tests): the dent, crack and boom below all shake and time through it
            int j = e.Int("j"); if (j < 0 || j >= FightLayout.Cells) return;
            string k = e.Str("k");
            var tk = Tuning<BoardFxTuning>.I;
            var at = HeroesFx.Cell(j);
            var accent = fx.Boss.View != null ? fx.Boss.View.pal.accent : Color.white;
            var col = k == "" ? accent : PieceColour(k);
            if (k == "cage") { Cage(at, op == "crack", e.Int("slot")); return; }
            switch (op)
            {
                case "place":
                    {
                        // a spike and a shell land as wood: bark chips and dust. A lock, an eye and a coal land with a soft light and glints
                        if (k == "spike" || k == "shell") { if (k == "spike") RootThorns(at); BarkChips(at, tk.placeChips, 0.7f); if (k == "shell" && e.Str("by") != "root") Puff(at); }
                        else Fx.Glow(FxLayer.BoardFx, at, Color.Lerp(col, accent, tk.placeAccent), tk.placeGlowSize, tk.placeGlowLife, tk.placeGlowBright);
                        if (k != "spike" && k != "shell")
                        {
                            var b = Fx.Glints(col, Color.white).Count(tk.placeGlints); b.radius = tk.placeGlintRadius; b.speedMax = tk.placeGlintSpeed;
                            Fx.Emit(FxLayer.BoardFx, at, b);
                        }
                        if (e.Str("by") == "root") RootThorns(at);
                        break;
                    }
                case "boom": if (k == "ember") EmberBoom(j, e.Int("slot"), col); else SpikeBoom(j, e.Int("slot"), col); break;
                case "spread":
                    {
                        // Lab 'spread': the fire catches the next gem, a lick of flame from the ember it came from (the coal is drawn from state)
                        int from = e.Int("from"); var src = from >= 0 && from < FightLayout.Cells ? HeroesFx.Cell(from) : at;
                        Fx.Glow(FxLayer.BoardFx, at, col, tk.placeGlowSize, tk.placeGlowLife, tk.placeGlowBright);
                        var b = Fx.Glints(col, Color.white).Count(tk.placeGlints); b.radius = tk.placeGlintRadius; b.speedMax = tk.placeGlintSpeed;
                        Fx.Emit(FxLayer.BoardFx, Vector2.Lerp(src, at, 0.6f), b);
                        break;
                    }
                case "dent":
                    {
                        // the first hit knocks a few chips of bark off the shell; the shell itself shows the crack
                        BarkChips(at, tk.dentChips, 0.8f);
                        S.Shake(1);
                        break;
                    }
                case "crack":
                    {
                        // the shell splits: two big pieces of bark fall apart, chips and a little dust fly. No flash and no ring
                        BarkChips(at, tk.crackChips, 1f); ShellHalves(at); Puff(at);
                        S.Shake(1); S.HitStop(1);
                        // the charge it held goes to the hero it fed, as small pieces of that hero's own colour (HTML 2557-2561: two motes 90 ms apart)
                        int slot = e.Int("slot");
                        if (slot >= 0 && slot < 5)
                        {
                            int hc = fx.G != null && fx.G.team != null && slot < fx.G.team.Length ? fx.G.team[slot].C : slot;
                            for (int m = 0; m < tk.crackMotes; m++)
                                BoardLook.Mote(S, FxLayer.Travel, at, HeroesFx.Card(slot) + tk.crackMoteTo, hc, HeroesPalette.Glow(hc), tk.crackMoteLife, tk.crackMoteWidth, m * tk.crackMoteGap);
                            S.After(tk.crackMoteLife + (tk.crackMotes - 1) * tk.crackMoteGap, () => fx.CardGlow(slot, tk.crackGlowCard), true);   // the card glows when the last one arrives
                        }
                        break;
                    }
                case "clear":
                    {
                        // an eye closes and lifts away, a lock springs open; anything else just fades up
                        var up = Fx.Glints(col, Color.white).Count(tk.clearGlints); up.radius = tk.clearGlintRadius; up.speedMax = tk.clearGlintSpeed;
                        Fx.Emit(FxLayer.BoardFx, at, up);
                        Fx.Glow(FxLayer.BoardFx, at, col, tk.clearGlowSize, tk.clearGlowLife, tk.clearGlowBright);
                        if (k == "lock")
                        {
                            Fx.Ring(FxLayer.BoardFx, at, col, tk.lockRingFrom, tk.lockRingTo, tk.lockRingLife, tk.lockRingBright, true);
                            var b = Fx.Shards(col, Color.white).Count(tk.lockShards); b.sizeMin = tk.lockSizeMin; b.sizeMax = tk.lockSizeMax;
                            Fx.Emit(FxLayer.BoardFx, at, b);
                            // the shackle springs up half a cell as it fades (HTML 2565-2567)
                            var gold = tk.shackle;
                            PolyLine(at, tk.shackleLife, tk.shackleWidth, gold, 12, p =>
                            {
                                var pts = new Vector2[13]; float cy = W4 * (0.12f + 0.5f * Ease.OutCubic(p));
                                for (int i = 0; i <= 12; i++) { float a = Mathf.PI * i / 12f; pts[i] = new Vector2(Mathf.Cos(a) * W4 * 0.2f, cy + Mathf.Sin(a) * W4 * 0.2f); }
                                return pts;
                            }, p => 1 - Mathf.Clamp01((p - 0.4f) / 0.6f));
                        }
                        else if (k == "eye") EyeLids(at);
                        else Fx.Ring(FxLayer.BoardFx, at, col, tk.otherRingFrom, tk.otherRingTo, tk.otherRingLife, tk.otherRingBright, true);
                        break;
                    }
                case "defuse":
                    {
                        // the spike cracks, the red fuse badge flies off up and right, six grey shards (HTML 2568-2570).
                        // No "Defused" stamp: the badge says it (vfx-spec.md 323).
                        Fx.ArtRing(FxLayer.BoardFx, at, Color.white, tk.defuseRingFrom, tk.defuseRingTo, tk.defuseRingLife, tk.defuseRingBright);
                        PolyLine(at, tk.defuseLineLife, tk.defuseLineWidth, tk.defuseLine, 4, p => new[] { new Vector2(-W4 * 0.4f, -W4 * 0.1f), new Vector2(-W4 * 0.1f, W4 * 0.15f), new Vector2(W4 * 0.1f, -W4 * 0.1f), new Vector2(W4 * 0.4f, W4 * 0.2f) }, p => 1 - p);
                        var badge = tk.defuseBadge;
                        S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Dot), at, new Vector2(W4 * 0.4f, W4 * 0.4f), badge, null, 0.36f, (it, p) =>
                        {
                            it.rt.anchoredPosition = at + new Vector2(W4 * 0.24f, W4 * 0.24f + W4 * 0.5f * Ease.OutCubic(p));
                            it.img.color = new Color(badge.r, badge.g, badge.b, 1 - p);
                        });
                        var grey = tk.defuseShard;
                        var b = Fx.Shards(grey, grey).Count(tk.defuseShards); b.sizeMin = tk.defuseSizeMin; b.sizeMax = tk.defuseSizeMax; b.speedMax = tk.defuseSpeed;
                        Fx.Emit(FxLayer.BoardFx, at, b);
                        break;
                    }
                default: Fx.Ring(FxLayer.BoardFx, at, col, tk.defaultRingFrom, tk.defaultRingTo, tk.defaultRingLife, tk.defaultRingBright); break;
            }
        }

        const float W4 = 168f; // 0.84 of a 200 px cell, the HTML's w

        /// <summary>
        /// Draws a thin glowing polyline for <paramref name="life"/> seconds. <paramref name="pts"/> gives the points (relative to
        /// the cell centre) for progress p, <paramref name="alpha"/> the opacity. Used for the piece cracks, lids and shackle.
        /// </summary>
        void PolyLine(Vector2 at, float life, float width, Color col, int segs, System.Func<float, Vector2[]> pts, System.Func<float, float> alpha)
        {
            var g = S.Group(FxLayer.BoardFx, at, life, null, 0, true);
            var segsIm = new UnityEngine.UI.Image[segs];
            for (int i = 0; i < segs; i++)
            {
                var o = new GameObject("seg", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
                var r = (RectTransform)o.transform; r.SetParent(g.rt, false); r.pivot = new Vector2(0, 0.5f);
                var im = o.GetComponent<UnityEngine.UI.Image>(); im.sprite = FxTex.Get(FxShape.Streak); im.raycastTarget = false;
                im.material = FxMat.Add(2.4f); segsIm[i] = im;
            }
            g.tick = (it, p) =>
            {
                var q = pts(p); float a = alpha(p);
                for (int i = 0; i < segs; i++)
                {
                    // n points make n - 1 segments; any spare segment stays hidden
                    if (i + 1 >= q.Length) { segsIm[i].color = Fx.Hdr(col, 0); continue; }
                    var d = q[i + 1] - q[i]; var r = segsIm[i].rectTransform;
                    r.anchoredPosition = q[i]; r.sizeDelta = new Vector2(d.magnitude + width, width);
                    r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    segsIm[i].color = Fx.Hdr(col, a);
                }
            };
        }

        /// <summary>An eye clear: the two lids close over 120 ms and fade out, with a puff of motes in the boss colour (HTML 2562-2564).</summary>
        void EyeLids(Vector2 at)
        {
            var lid = Tuning<BoardFxTuning>.I.lidColour;
            float lidLife = Tuning<BoardFxTuning>.I.lidLife, lidWidth = Tuning<BoardFxTuning>.I.lidWidth;
            foreach (float sign in new[] { 1f, -1f })
            {
                float sg = sign;
                PolyLine(at, lidLife, lidWidth, Color.Lerp(lid, Color.white, 0.5f), 10, p =>
                {
                    float k = Mathf.Clamp01(p / 0.33f); var pts = new Vector2[11];
                    for (int i = 0; i <= 10; i++)
                    {
                        float t = i / 10f; // quadratic bezier from -0.4w to +0.4w, control sg * 0.4w * (1 - k)
                        float x = Mathf.Lerp(-W4 * 0.4f, W4 * 0.4f, t);
                        float y = 2 * t * (1 - t) * sg * W4 * 0.4f * (1 - k);
                        pts[i] = new Vector2(x, y);
                    }
                    return pts;
                }, p => 1 - Mathf.Clamp01((p - 0.5f) / 0.5f));
            }
        }

        /// <summary>Painted splinters of bark (colossus-debris) thrown out of a cell and falling; plain brown shards without the painting.</summary>
        void BarkChips(Vector2 at, int n, float power)
        {
            var tk = Tuning<BoardFxTuning>.I; if (n <= 0) return;
            var b = Fx.Shards(tk.barkChip, tk.barkChip).Count(n); b.additive = false; b.intensity = 1f; b.radius = 40; b.angle = 90; b.arc = 230; b.gravity = 1700; b.spin = 320;
            b.sizeMin = tk.barkChipSize.x; b.sizeMax = tk.barkChipSize.y; b.speedMin = tk.barkChipSpeed.x * power; b.speedMax = tk.barkChipSpeed.y * power; b.lifeMin = 0.4f; b.lifeMax = 0.65f; b.shrink = false;
            Fx.Emit(FxLayer.BoardFx, at, b.Art("colossus-debris", 1f, tk.barkArtScale));
        }

        /// <summary>Lab 'friend': a hit knocks splinters off the iron. The last one bursts it, and light runs from the square to the hero's place in the row.</summary>
        void Cage(Vector2 at, bool open, int slot)
        {
            var tk = Tuning<BoardFxTuning>.I; var k = Tuning<HeroesGameHudTuning>.I; var gold = new Color(1f, 0.82f, 0.45f);
            bool art = Fx.Flip(FxLayer.BoardFx, open ? "flip-cage-break" : "flip-cage-hit", at + (open ? k.cageBurst.z * Vector2.up : Vector2.zero), (open ? k.cageBurst.x : k.cageBurst.y) * FightLayout.CellScale) != null;   // the painted one; a few drawn splinters still fly further
            var b = Fx.Shards(k.cageIron, k.cageLight).Count(open ? art ? 12 : 22 : art ? 4 : 8); b.additive = false; b.intensity = 1f; b.radius = 50; b.angle = 90; b.arc = open ? 360 : 230; b.gravity = 1700; b.spin = 420;
            b.sizeMin = 10; b.sizeMax = open ? 34 : 20; b.speedMin = open ? 300 : 160; b.speedMax = open ? 900 : 480; b.lifeMin = 0.4f; b.lifeMax = open ? 0.9f : 0.6f; b.shrink = false; Fx.Emit(FxLayer.BoardFx, at, b);
            Fx.Emit(FxLayer.BoardFx, at, Fx.Glints(gold, Color.white).Count(open ? 16 : 5)); Fx.Glow(FxLayer.BoardFx, at, gold, open ? 420 : 220, open ? 0.5f : 0.22f, open ? 1.2f : 0.7f);
            S.Shake(open ? 3 : 1); S.HitStop(open ? 2 : 1); if (!open || slot < 0 || slot >= 5) return;
            Fx.Ring(FxLayer.BoardFx, at, gold, 90, 460, 0.45f, 1.2f); int c = fx.G != null && slot < fx.G.team.Length ? fx.G.team[slot].C : slot;
            for (int m = 0; m < 5; m++) BoardLook.Mote(S, FxLayer.Travel, at, HeroesFx.Card(slot) + tk.crackMoteTo, c, HeroesPalette.Glow(c), tk.crackMoteLife, tk.crackMoteWidth * 1.3f, m * tk.crackMoteGap * 0.6f);
        }

        /// <summary>A small puff of brown dust at the foot of a cell.</summary>
        static void Puff(Vector2 at)
        {
            var d = Fx.Smoke(new Color(0.35f, 0.26f, 0.15f, 0.5f)).Count(3); d.radius = 40; d.sizeMin = 60; d.sizeMax = 100; d.lifeMin = 0.3f; d.lifeMax = 0.5f;
            Fx.Emit(FxLayer.BoardFx, at + new Vector2(0, -50), d.Art("fx-smoke", 1f));
        }

        /// <summary>The shell breaks in two big pieces of bark that slide apart, tip and fall. Nothing without the painting: the chips carry it.</summary>
        void ShellHalves(Vector2 at)
        {
            var tk = Tuning<BoardFxTuning>.I; float size = tk.shellSize;
            for (int i = 0; i < 2; i++)
            {
                var sp = FxArt.Pick("colossus-debris", i + 1); if (sp == null) return;
                float side = i == 0 ? -1 : 1;
                S.Sprite(FxLayer.BoardFx, sp, at, new Vector2(size * FxArt.Aspect("colossus-debris"), size), Color.white, FxMat.Alpha(), tk.shellLife, (it, p) =>
                {
                    it.rt.anchoredPosition = at + new Vector2(side * size * (0.16f + 0.3f * Ease.OutCubic(p)), size * (0.3f * p - 1.1f * p * p));
                    it.rt.localRotation = Quaternion.Euler(0, 0, side * (25 - 80 * p));
                    it.img.color = new Color(1, 1, 1, 1 - Ease.InQuad(Mathf.Clamp01((p - 0.5f) / 0.5f)));
                }, 0, true);
            }
        }

        /// <summary>Every shell and lock the free event clears: the last frame's snapshot, since the rules have already removed them.</summary>
        void PieceFree()
        {
            var tk = Tuning<BoardFxTuning>.I;
            for (int j = 0; j < FightLayout.Cells; j++)
            {
                var k = prevPiece[j]; if (k != "shell" && k != "lock") continue;
                var col = PieceColour(k); var at = HeroesFx.Cell(j); float d = (j % 5 + j / 5) * tk.freeStep;
                Fx.Ring(FxLayer.BoardFx, at, col, tk.freeRingFrom, tk.freeRingTo, tk.freeRingLife, tk.freeRingBright, false, d);
                Fx.Glow(FxLayer.BoardFx, at, col, tk.freeGlowSize, tk.freeGlowLife, tk.freeGlowBright, d);
            }
        }

        readonly string[] prevPiece = new string[FightLayout.MostCells];

        void SnapPieces()
        {
            var g = fx.G; var arr = g != null ? g.piece : null;
            for (int j = 0; j < FightLayout.Cells; j++) prevPiece[j] = arr != null && j < arr.Length && arr[j] != null ? arr[j].K : null;
        }

        /// <summary>
        /// Spike boom (HTML fxA_boom): the spike flares for 100 ms, a jagged red spear runs up the column to the hero's
        /// card, and an impact frame lands as it hits (S3, H2, one impact frame).
        /// </summary>
        void SpikeBoom(int j, int slot, Color col)
        {
            var at = HeroesFx.Cell(j);
            if (slot < 0 || slot >= 5) slot = j % 5;
            var top = HeroesFx.CardTop(slot);
            var tk = Tuning<BoardFxTuning>.I;
            Fx.Glow(FxLayer.Impact, at, col, tk.boomGlowSize, tk.boomGlowLife, tk.boomGlowBright, 0, tk.boomGlowDelay);
            Fx.Glow(FxLayer.Impact, at, Color.white, tk.boomCoreSize, tk.boomCoreLife, tk.boomCoreBright);
            const int n = 14; float flare = tk.boomFlare, run = tk.boomRun;
            var pts = new Vector2[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float f = i / (float)n;
                float zig = i == 0 || i == n ? 0 : (i % 2 == 1 ? 1 : -1) * tk.boomZig;
                pts[i] = new Vector2(at.x + zig, Mathf.Lerp(at.y, top.y, f));
            }
            var thorn = FxArt.Pick("grove-thorn", 2); var tail = FxArt.Pick("fx-spark", 0);
            if (thorn != null && tail != null)
            {
                // painted: the thorn itself shoots up the column on a red streak (the drawn zigzag only without it)
                var bark = Tuning<HeroesGameHudTuning>.I.spikeBark; float h = tk.boomThorn, dist = top.y - at.y;
                var tl = S.Sprite(FxLayer.Impact, tail, at, Vector2.zero, Fx.Hdr(col, 0), FxMat.Add(1.6f), run + tk.boomStreakLife, (it, p) =>
                {
                    float q = Mathf.Clamp01(it.age / run), x = Mathf.Lerp(at.x, top.x, q);
                    it.rt.anchoredPosition = new Vector2(x, at.y + dist * q); it.rt.sizeDelta = new Vector2(Mathf.Min(dist * q, h * 2.2f), h * 0.42f);
                    it.img.color = Fx.Hdr(col, 0.9f * (1 - Mathf.Clamp01((it.age - run) / tk.boomStreakLife)));
                }, flare);
                tl.rt.pivot = new Vector2(0, 0.5f); tl.rt.localRotation = Quaternion.Euler(0, 0, -90);   // the painting's head leads up
                S.Sprite(FxLayer.Impact, thorn, at, new Vector2(h * 0.5f, h), new Color(bark.r, bark.g, bark.b, 0), FxMat.Alpha(1f), run + 0.06f, (it, p) =>
                {
                    float q = Mathf.Clamp01(it.age / run);
                    it.rt.anchoredPosition = Vector2.Lerp(at, top, q);
                    it.img.color = new Color(bark.r, bark.g, bark.b, 1 - Mathf.Clamp01((it.age - run) / 0.06f));
                }, flare);
            }
            else
                for (int i = 0; i < n; i++)
                    Streak(pts[i], pts[i + 1], col, tk.boomStreakWidth, tk.boomStreakLife, flare + run * i / n, true);
            S.After(flare, () =>
            {
                // the frame is the struck card on the boss colour, and only when the hero really took the hit (HTML 927-935);
                // a hero already down gets a light shake and no frame
                var team = fx.G != null ? fx.G.team : null;
                bool hit = team == null || slot >= team.Length || team[slot] == null || team[slot].Hp > 0;
                var v = fx.Boss.View;
                if (hit)
                {
                    Fx.ImpactFrame(v != null ? v.pal.outline : tk.boomFrameDark, top, v != null ? v.pal.accent : col, null, 1, false, tk.boomFrameFill);
                    fx.FlashHero(slot);
                }
                Fx.ArtRing(FxLayer.Impact, top, col, tk.boomRingFrom, tk.boomRingTo, tk.boomRingLife, tk.boomRingBright);
                var b = Fx.Sparks(col, Color.white).Count(tk.boomSparks); b.speedMax = tk.boomSparkSpeed; b.Settle(tk.boomSettle);
                Fx.Emit(FxLayer.Impact, top, b);
                fx.CardGlow(slot, tk.boomCardGlow);
                if (hit) { S.Shake(3); S.HitStop(2); } else S.Shake(1);
            }, true);
        }

        // ------------------------------------------------------------------ embers, root shells, primed specials, chill

        readonly FxItem[] emberMark = new FxItem[FightLayout.MostCells], primeMark = new FxItem[FightLayout.MostCells];
        FxItem sunMark; int sunCell = -1; float sunLight;

        /// <summary>How brightly the Sunspot lights cell j now, 0 to 1: the board draws that light under the cell's gem.</summary>
        public float SunLight(int j) => j == sunCell && sunMark != null && sunMark.Alive ? sunLight : 0;

        static void EndItem(FxItem it) { if (it != null && it.Alive) it.life = Mathf.Min(it.life, it.age); }

        /// <summary>
        /// Per-frame marks that follow the rules state: an ember coal with its countdown badge on every shown ember piece,
        /// and a pulsing ring with its firing order on every special waiting its turn (g.prime), riding the gem's fall.
        /// </summary>
        void UpdateMarks()
        {
            var g = fx.G; if (g == null || S == null) return;
            // Dawn's Sunspot: the lit cell wears a painted sun for as long as the rules keep it lit (g.sun can end with
            // no event, on a new boss), and a recast on another cell moves it
            int lit = g.sun != null && g.sun.Cell >= 0 && g.sun.Cell < FightLayout.Cells ? g.sun.Cell : -1;
            if (sunMark != null && (lit != sunCell || !sunMark.Alive)) { EndItem(sunMark); sunMark = null; sunCell = -1; }
            // the rules light it at the cast; the mark waits for the cutscene's sun bolt to land on the cell
            var shot = fx.Cine != null ? fx.Cine.Shot : null;
            bool inFlight = shot != null && shot.sp != null && shot.sp.Kind == "sunspot" && !Abilities.Sunspot.Landed;
            if (lit >= 0 && sunMark == null && !inFlight) { sunLight = 0; sunMark = SunMark(lit); sunCell = lit; }
            int order = 0; bool marked = Rules.MarksLeft(g) > 0, roots = marked && Rules.RootsOn(g.lab, g.boss.D);
            UpdateShoot(roots ? g.boss.RootFrom : -1, roots ? g.boss.RootTo : -1);
            UpdateSparks(g); UpdatePool(g); UpdatePages(g); UpdateVault(g);
            for (int j = 0; j < FightLayout.Cells; j++)
            {
                // Lab 'counter': the squares the mega marked. They belong to the square, so they do not ride a gem's fall
                bool mark = marked && g.boss.Marks.Contains(j);
                if (mark && (megaMark[j] == null || !megaMark[j].Alive)) megaMark[j] = roots ? RootMark(j) : MegaMark(j);
                else if (!mark && megaMark[j] != null) { EndItem(megaMark[j]); megaMark[j] = null; }
                var p = g.piece != null && j < g.piece.Length ? g.piece[j] : null;
                bool ember = p != null && p.K == "ember" && fx.PieceShown(j);
                if (ember && (emberMark[j] == null || !emberMark[j].Alive)) emberMark[j] = EmberMark(j);
                else if (!ember && emberMark[j] != null) { EndItem(emberMark[j]); emberMark[j] = null; }

                bool primed = g.prime != null && j < g.prime.Length && g.prime[j] && !fx.Left.Gone(j);
                if (primed) order++;
                if (primed && (primeMark[j] == null || !primeMark[j].Alive)) primeMark[j] = PrimeMark(j);
                else if (!primed && primeMark[j] != null) { EndItem(primeMark[j]); primeMark[j] = null; }   // fell to another cell or fired (Blast flares it)
                if (primed && primeMark[j] != null) primeMark[j].f0 = order;
            }
        }

        /// <summary>
        /// The Sunspot on cell j: a gold ring round the cell's rim and a small painted sun (sun-disc) on its upper right
        /// corner with the delays still to earn on it. The light itself is drawn under the gem by the board
        /// (HeroesGame.SunCell, from <see cref="SunLight"/>), so nothing here is added over the gem's colour. The ring
        /// flares each time a match through the cell earns a delay (the count drops). Without the painting the sun is a
        /// soft gold dot.
        /// </summary>
        FxItem SunMark(int j)
        {
            const float RingSize = 212, DiscSize = 80, Pulse = 1.1f;
            var gold = new Color(1f, 0.82f, 0.32f);
            var grp = S.Group(FxLayer.BoardFx, HeroesFx.Cell(j), 99999f, null, 0, true);
            var ring = KidImage(grp.rt, FxTex.Get(FxShape.RingThin), Vector2.zero, Vector2.one * RingSize, FxMat.Alpha(1f));
            var discPos = new Vector2(72, 72);
            var discSp = FxArt.Or("sun-disc", 0, FxShape.Glow, out bool discPainted);
            var disc = KidImage(grp.rt, discSp, discPos, Vector2.one * DiscSize, discPainted ? FxMat.Alpha(1f) : FxMat.Add(1.2f));
            var go = new GameObject("sunN", typeof(RectTransform));
            var trt = (RectTransform)go.transform; trt.SetParent(grp.rt, false); trt.anchoredPosition = discPos; trt.sizeDelta = Vector2.one * DiscSize;
            var num = go.AddComponent<TMPro.TextMeshProUGUI>();
            num.fontSize = 40; num.fontStyle = TMPro.FontStyles.Bold; num.alignment = TMPro.TextAlignmentOptions.Center; num.raycastTarget = false;
            num.textWrappingMode = TMPro.TextWrappingModes.NoWrap; num.color = new Color(0.25f, 0.12f, 0.02f);
            float born = HeroesFx.Now, flareAt = -9; int uses = fx.G != null && fx.G.sun != null ? fx.G.sun.Uses : 0;
            grp.tick = (it, p) =>
            {
                var m = fx.G != null ? fx.G.sun : null;
                float t = HeroesFx.Now - born;
                if (m != null && m.Uses < uses) flareAt = HeroesFx.Now;
                if (m != null) uses = m.Uses;
                float flare = Mathf.Clamp01(1 - (HeroesFx.Now - flareAt) / 0.5f);
                float br = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2 * Pulse);
                bool last = m != null && m.Left <= 1;   // its last lit move: the light beats faster
                if (last) br = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2 * Pulse * 2.2f);
                float popIn = Ease.OutBack(Mathf.Clamp01(t / 0.3f), 2f);
                it.rt.anchoredPosition = HeroesFx.Cell(j) + Offset(j);
                it.rt.localScale = Vector3.one * Mathf.Max(0.01f, popIn);
                sunLight = Mathf.Clamp01(t / 0.3f) * (Mathf.Lerp(0.72f, 0.9f, br) + 0.1f * flare);
                ring.color = Fx.Hdr(gold, Mathf.Lerp(0.6f, 0.85f, br) + 0.15f * flare);
                ring.rectTransform.localScale = Vector3.one * (1 + 0.02f * br + 0.18f * flare);
                disc.color = discPainted ? Color.white : Fx.Hdr(gold, 0.95f);
                disc.rectTransform.localScale = Vector3.one * (1 + 0.06f * br + 0.35f * flare);
                num.text = m != null && m.Uses > 0 ? m.Uses.ToString() : "";
            };
            return grp;
        }

        readonly FxItem[] megaMark = new FxItem[FightLayout.MostCells];

        /// <summary>One square the charging mega marked (Lab 'counter'): a thick orange frame over a dark edge with a warm glow
        /// inside, dropping in from large. It beats faster on the last move before the mega lands.</summary>
        FxItem MegaMark(int j)
        {
            const float Size = 176, Width = 9, Edge = 4, Beat = 1.2f;
            var hot = new Color(1f, 0.5f, 0.12f); var pale = new Color(1f, 0.86f, 0.5f);
            var grp = S.Group(FxLayer.BoardFx, HeroesFx.Cell(j), 99999f, null, 0, true);
            var glow = KidImage(grp.rt, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * Size * 1.15f, FxMat.Add(1.1f));
            var sq = FxTex.Get(FxShape.Square); float h = Size * 0.5f; var lines = new List<UnityEngine.UI.Image>(); var edges = new List<UnityEngine.UI.Image>();
            for (int layer = 0; layer < 2; layer++)
            {
                float w = layer == 0 ? Width + 2 * Edge : Width; var list = layer == 0 ? edges : lines;
                list.Add(KidImage(grp.rt, sq, new Vector2(0, h), new Vector2(Size + w, w), FxMat.Alpha()));
                list.Add(KidImage(grp.rt, sq, new Vector2(0, -h), new Vector2(Size + w, w), FxMat.Alpha()));
                list.Add(KidImage(grp.rt, sq, new Vector2(-h, 0), new Vector2(w, Size - w), FxMat.Alpha()));
                list.Add(KidImage(grp.rt, sq, new Vector2(h, 0), new Vector2(w, Size - w), FxMat.Alpha()));
            }
            float born = HeroesFx.Now;
            grp.tick = (it, p) =>
            {
                bool calm = S.feel != null && S.feel.reducedMotion, last = fx.G != null && fx.G.boss != null && fx.G.boss.Timer <= 1;
                float t = HeroesFx.Now - born, a = Mathf.Clamp01(t / 0.2f), br = calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2 * (last ? Beat * 2.2f : Beat));
                it.rt.localScale = Vector3.one * (calm ? 1 : Mathf.Lerp(1.5f, 1f, Ease.OutBack(Mathf.Clamp01(t / 0.35f), 1.4f)));
                var c = Color.Lerp(hot, pale, br * (last ? 0.8f : 0.45f)); c.a = a;
                foreach (var l in lines) l.color = c;
                foreach (var l in edges) l.color = new Color(0.12f, 0.02f, 0.01f, 0.85f * a);
                glow.color = new Color(hot.r, hot.g, hot.b, a * Mathf.Lerp(0.14f, last ? 0.42f : 0.28f, br));
            };
            return grp;
        }

        // ---- the Colossus's roots (Lab 'roots') ----
        // The painted vine is green; this tint turns it into the brown of its body's roots.
        static readonly Color RootTint = new Color(1f, 0.62f, 0.86f), RootLight = new Color(0.72f, 0.4f, 1f);

        /// <summary>One rooted square: thorny roots round its rim, so the gem stays readable, over a violet glow that beats
        /// faster on the last move. It grows out of the middle. Without the painting it is the plain mark.</summary>
        FxItem RootMark(int j)
        {
            var vine = FxArt.Get("grove-vine", 0); if (vine == null) return MegaMark(j);
            const float Size = 168, Wide = 214, Thick = 54;
            var grp = S.Group(FxLayer.BoardFx, HeroesFx.Cell(j), 99999f, null, 0, true); float h = Size * 0.5f;
            var glow = KidImage(grp.rt, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * Size * 1.25f, FxMat.Add(1.2f));
            var lines = new List<UnityEngine.UI.Image>();
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90; var dir = new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad));
                var l = KidImage(grp.rt, vine, dir * h, new Vector2(Wide, Thick), FxMat.Alpha()); l.rectTransform.localRotation = Quaternion.Euler(0, 0, -a); lines.Add(l);
            }
            float born = HeroesFx.Now;
            grp.tick = (it, p) =>
            {
                bool calm = S.feel != null && S.feel.reducedMotion, last = fx.G != null && fx.G.boss != null && fx.G.boss.Timer <= 1;
                float t = HeroesFx.Now - born, a = Mathf.Clamp01(t / 0.15f), br = calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2 * (last ? 2.6f : 1f));
                it.rt.localScale = Vector3.one * (calm ? 1 : Mathf.Lerp(0.25f, 1f, Ease.OutBack(Mathf.Clamp01(t / 0.45f), 1.6f)));
                var c = Color.Lerp(RootTint, Color.white, last ? br * 0.35f : 0); c.a = a; foreach (var l in lines) l.color = c;
                glow.color = new Color(RootLight.r, RootLight.g, RootLight.b, a * Mathf.Lerp(0.2f, last ? 0.6f : 0.38f, br));
            };
            return grp;
        }

        // ---- Lab 'spread': the sparks that show where the fire goes next ----
        readonly List<FxItem> sparks = new List<FxItem>(); string sparkKey = "";
        /// <summary>Each ember that spreads after this move: a hot chevron on the edge it crosses, pointing at the gem it lights,
        /// and a faint glow on that gem. Drawn from state, so it rides the ember's fall and goes when the ember goes out.</summary>
        void UpdateSparks(Game g)
        {
            if (sparks.Count == 0 && sparkKey == "" && !Rules.SpreadOn(g.lab, g.boss.D)) return;
            DrawSparks(g);
        }
        void DrawSparks(Game g)
        {
            var l = Rules.SpreadOn(g.lab, g.boss.D) ? Rules.Sparks(g).FindAll(x => fx.PieceShown(x.from)) : new List<(int from, int to)>();
            string key = string.Join(";", l.ConvertAll(x => x.from + ">" + x.to));
            if (key == sparkKey && sparks.TrueForAll(x => x.Alive)) return;
            foreach (var it in sparks) EndItem(it); sparks.Clear(); sparkKey = key;
            var tk = Tuning<BoardFxTuning>.I; Color hot = tk.emberColour, pale = new Color(1f, 0.9f, 0.6f);
            foreach (var (from, to) in l)
            {
                Vector2 a = HeroesFx.Cell(from), b = HeroesFx.Cell(to), d = (b - a).normalized; float gap = (b - a).magnitude;
                var grp = S.Group(FxLayer.BoardFx, Vector2.Lerp(a, b, 0.5f), 99999f, null, 0, true);
                var glow = KidImage(grp.rt, FxTex.Get(FxShape.Glow), d * gap * 0.5f, Vector2.one * gap * 1.1f, FxMat.Add(1f));
                var chev = KidImage(grp.rt, FxTex.Get(FxShape.Chevron), Vector2.zero, Vector2.one * gap * 0.34f, FxMat.Alpha(1.4f));
                chev.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f);
                float born = HeroesFx.Now;
                grp.tick = (it, p) =>
                {
                    bool calm = S.feel != null && S.feel.reducedMotion; float t = HeroesFx.Now - born, on = Mathf.Clamp01(t / 0.3f), br = calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(t * 6f);
                    var c = Color.Lerp(hot, pale, br * 0.5f); c.a = on * Mathf.Lerp(0.8f, 1f, br); chev.color = c;
                    chev.rectTransform.anchoredPosition = d * (calm ? 0 : 6f * br);
                    glow.color = new Color(hot.r, hot.g, hot.b, on * Mathf.Lerp(0.12f, 0.3f, br));
                };
                sparks.Add(grp);
            }
        }

        FxItem shoot; int shootFrom = -1, shootTo = -1;
        // Where the next root grows: a thin root reaches out of the square it comes from and into the next, over a faint glow.
        void UpdateShoot(int from, int to)
        {
            if (shoot != null && (from != shootFrom || to != shootTo || !shoot.Alive)) { EndItem(shoot); shoot = null; }
            shootFrom = from; shootTo = to; if (shoot == null && from >= 0 && to >= 0) DrawShoot(from, to);
        }
        void DrawShoot(int from, int to)
        {
            var vine = FxArt.Get("grove-vine", 1); if (vine == null) return;
            Vector2 a = HeroesFx.Cell(from), b = HeroesFx.Cell(to), d = (b - a).normalized; float gap = (b - a).magnitude;
            var grp = S.Group(FxLayer.BoardFx, Vector2.Lerp(a, b, 0.5f), 99999f, null, 0, true);
            var glow = KidImage(grp.rt, FxTex.Get(FxShape.Glow), d * gap * 0.5f, Vector2.one * 190, FxMat.Add(1f));
            var line = KidImage(grp.rt, vine, d * gap * 0.12f, new Vector2(gap * 0.75f, 40), FxMat.Alpha()); line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            float born = HeroesFx.Now;
            grp.tick = (it, p) =>
            {
                bool calm = S.feel != null && S.feel.reducedMotion; float t = HeroesFx.Now - born, br = calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(t * 4f), on = Mathf.Clamp01((t - 0.3f) / 0.4f);
                var c = RootTint; c.a = on * Mathf.Lerp(0.65f, 0.95f, br); line.color = c;
                line.rectTransform.localScale = new Vector3(calm ? 1 : Mathf.Lerp(0.4f, 1f, Ease.OutCubic(on)) * Mathf.Lerp(0.94f, 1.04f, br), 1, 1);
                glow.color = new Color(RootLight.r, RootLight.g, RootLight.b, on * Mathf.Lerp(0.1f, 0.26f, br));
            };
            shoot = grp;
        }

        /// <summary>A root has just grown on this square: crumbs of earth and a puff of violet. The root itself is drawn from state.</summary>
        public void RootGrew(int j)
        {
            if (S == null || j < 0 || j >= FightLayout.Cells) return;
            RootThorns(HeroesFx.Cell(j));   // it breaks out of the square, then the root itself grows round it
            Fx.Glow(FxLayer.BoardFx, HeroesFx.Cell(j), RootLight, 200, 0.45f, 1.5f);
            Fx.Emit(FxLayer.BoardFx, HeroesFx.Cell(j), Fx.Glints(new Color(0.75f, 0.5f, 0.35f), RootLight).Count(8));
        }

        /// <summary>Marked squares were cleared: each one bursts, and a number over the last says how many are left.</summary>
        public void Unmarked(IReadOnlyList<int> cells, int left)
        {
            if (cells == null || cells.Count == 0 || S == null) return;
            var gold = new Color(1f, 0.72f, 0.28f); Vector2 mid = Vector2.zero;
            foreach (int j in cells) mid += HeroesFx.Cell(j) / cells.Count;
            FeatureFx.Unmark(fx, cells, fx.G != null && Rules.RootsOn(fx.G.lab, fx.G.boss.D), left == 0);
            if (left > 0) fx.Numbers.Pop(left + " left", mid, gold, 52);
        }

        /// <summary>The ember on cell j: a breathing glow, the painted coal (or a code glow), and a countdown badge.</summary>
        FxItem EmberMark(int j)
        {
            var tk = Tuning<BoardFxTuning>.I;
            var at = HeroesFx.Cell(j);
            var grp = S.Group(FxLayer.BoardFx, at, 99999f, null, 0, true);
            var glow = KidImage(grp.rt, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * tk.emberGlow.x, FxMat.Add(1.3f));
            var coalSp = FxArt.Get("ember-coal", j % 4);
            var coal = KidImage(grp.rt, coalSp != null ? coalSp : FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * tk.emberCoalSize * (coalSp != null ? 1f : 0.6f), FxMat.Add(coalSp != null ? 1.2f : 2f));
            var badgePos = new Vector2(tk.emberBadge.x, tk.emberBadge.y);
            var badge = KidImage(grp.rt, FxTex.Get(FxShape.Dot), badgePos, Vector2.one * tk.emberBadge.z, FxMat.Alpha());
            var go = new GameObject("emberN", typeof(RectTransform));
            var trt = (RectTransform)go.transform; trt.SetParent(grp.rt, false); trt.anchoredPosition = badgePos; trt.sizeDelta = Vector2.one * tk.emberBadge.z;
            var num = go.AddComponent<TMPro.TextMeshProUGUI>();
            num.fontSize = tk.emberBadgeFont; num.fontStyle = TMPro.FontStyles.Bold; num.alignment = TMPro.TextAlignmentOptions.Center; num.raycastTarget = false;
            num.textWrappingMode = TMPro.TextWrappingModes.NoWrap; num.color = Color.white;
            float born = HeroesFx.Now;
            grp.tick = (it, p) =>
            {
                var pc = fx.G != null && fx.G.piece != null && j < fx.G.piece.Length ? fx.G.piece[j] : null;
                int n = pc != null ? pc.N : 0;
                float t = HeroesFx.Now - born, br = 0.5f + 0.5f * Mathf.Sin(t * (n <= 1 ? 9f : 4f));
                float popIn = Ease.OutBack(Mathf.Clamp01(t / 0.25f), 2f);
                it.rt.localScale = Vector3.one * Mathf.Max(0.01f, popIn);
                glow.color = Fx.Hdr(tk.emberColour, Mathf.Lerp(tk.emberGlow.y, tk.emberGlow.z, br));
                coal.color = coalSp != null ? new Color(1, 1, 1, 0.85f + 0.15f * br) : Fx.Hdr(tk.emberColour, 0.9f);
                badge.color = n <= 0 ? Color.clear : n <= 1 ? tk.emberBadgeUrgent : tk.emberBadgeColour;   // Lab 'spread': no fuse, no badge
                num.text = n > 0 ? n.ToString() : "";
            };
            return grp;
        }

        /// <summary>A waiting special on cell j: a ring in its gem's colour pulsing at 3 Hz and its firing order, riding the gem.</summary>
        FxItem PrimeMark(int j)
        {
            var tk = Tuning<BoardFxTuning>.I;
            int c = fx.G != null && fx.G.gems != null && j < fx.G.gems.Length ? fx.G.gems[j] : 0;
            var col = c >= 0 && c < 5 ? HeroesPalette.Glow(c) : Color.white;
            var grp = S.Group(FxLayer.BoardFx, HeroesFx.Cell(j), 99999f, null, 0, true);
            var ringSp = FxArt.Get("fx-ring");
            var ring = KidImage(grp.rt, ringSp != null ? ringSp : FxTex.Get(FxShape.Ring), Vector2.zero, Vector2.one * 200 * tk.primedRing, FxMat.Add(ringSp != null ? 1.4f : 2f));
            var numPos = new Vector2(tk.primedNumber.y, tk.primedNumber.z);
            var go = new GameObject("primedN", typeof(RectTransform));
            var trt = (RectTransform)go.transform; trt.SetParent(grp.rt, false); trt.anchoredPosition = numPos; trt.sizeDelta = new Vector2(60, 50);
            var num = go.AddComponent<TMPro.TextMeshProUGUI>();
            num.fontSize = tk.primedNumber.x; num.fontStyle = TMPro.FontStyles.Bold; num.alignment = TMPro.TextAlignmentOptions.Center; num.raycastTarget = false;
            num.textWrappingMode = TMPro.TextWrappingModes.NoWrap; num.color = Color.white;
            DamageNumbers.Outline(num, 0.25f, new Color(0, 0, 0, 0.9f));
            float born = HeroesFx.Now;
            grp.tick = (it, p) =>
            {
                // the cell index follows the rules (gravity moves g.prime); the draw offset follows the gem's fall
                it.rt.anchoredPosition = HeroesFx.Cell(j) + Offset(j);
                float pulse = 0.5f + 0.5f * Mathf.Sin((HeroesFx.Now - born) * Mathf.PI * 2 * tk.primedPulse.z);
                if (NextLightIsOn(j))
                {
                    ring.color = Fx.Hdr(col, tk.primedPulse.x * (ReadableChains ? Tuning<HitFeelTuning>.I.chainOldRimShare : Tuning<HitFeelTuning>.I.nextOldRimShare));
                    ring.rectTransform.localScale = Vector3.one;
                }
                else
                {
                    ring.color = Fx.Hdr(col, Mathf.Lerp(tk.primedPulse.x, tk.primedPulse.y, pulse));
                    ring.rectTransform.localScale = Vector3.one * (1f + 0.04f * pulse);
                }
                num.text = it.f0 > 0 ? ((int)it.f0).ToString() : "";
            };
            return grp;
        }

        static UnityEngine.UI.Image KidImage(RectTransform parent, Sprite sp, Vector2 pos, Vector2 size, Material mat)
        {
            var o = new GameObject(sp != null ? sp.name : "kid", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
            var r = (RectTransform)o.transform; r.SetParent(parent, false); r.anchoredPosition = pos; r.sizeDelta = size;
            var im = o.GetComponent<UnityEngine.UI.Image>(); im.sprite = sp; im.material = mat; im.raycastTarget = false; im.color = new Color(1, 1, 1, 0);
            return im;
        }

        /// <summary>
        /// Ember boom: the painted ember burst on the cell, a flame running up the column to the hero's chest, and the burst
        /// again on the hero as it lands (S3 and H2 on a hit). Falls back to the spike's spear when the painting is missing.
        /// </summary>
        void EmberBoom(int j, int slot, Color col)
        {
            var burst = FxArt.Get("ember-burst");
            if (burst == null) { SpikeBoom(j, slot, col); return; }
            if (slot < 0 || slot >= 5) slot = j % 5;
            var tk = Tuning<BoardFxTuning>.I;
            var at = HeroesFx.Cell(j); var chest = HeroesFx.Card(slot);
            Burst(burst, at, tk.emberBurst.x, 0.45f, 0);
            Fx.Glow(FxLayer.Impact, at, col, tk.boomGlowSize, tk.boomGlowLife, 1.4f);
            float flare = tk.boomFlare, run = tk.boomRun;
            // the flame column: ember tongues stepping up the column, each a different cell
            var tongue0 = FxArt.Get("ember-tongue", 0);
            int steps = 7;
            for (int i = 0; i < steps; i++)
            {
                float f = (i + 0.5f) / steps; var p = Vector2.Lerp(at, chest, f);
                var sp = FxArt.Get("ember-tongue", i);
                if (sp == null) { Streak(Vector2.Lerp(at, chest, i / (float)steps), Vector2.Lerp(at, chest, (i + 1f) / steps), col, tk.boomStreakWidth, tk.boomStreakLife, flare + run * f); continue; }
                float d = flare + run * f;
                var it = S.Sprite(FxLayer.Impact, sp, p, new Vector2(96, 192), new Color(1, 1, 1, 0), FxMat.Add(1.2f), 0.35f, (q, pr) =>
                {
                    q.rt.localScale = new Vector3(1, Mathf.Lerp(0.4f, 1.1f, Ease.OutCubic(pr * 2)), 1);
                    q.img.color = new Color(1, 1, 1, 1 - Ease.InQuad(pr));
                }, d, true);
                it.rt.pivot = new Vector2(0.5f, 0f);
            }
            S.After(flare + run, () =>
            {
                var team = fx.G != null ? fx.G.team : null;
                bool hit = team == null || slot >= team.Length || team[slot] == null || team[slot].Hp > 0;
                Burst(burst, chest, tk.emberBurst.y, 0.5f, 0, true);
                var b = Fx.Embers(col, Color.white).Count(14); b.art = "ember-coal"; b.additive = true; b.intensity = 1.2f; b.core = b.glow = Color.white; b.sizeMin = 18; b.sizeMax = 34;
                Fx.Emit(FxLayer.Impact, chest, b);
                if (hit) { fx.FlashHero(slot); S.Shake(3); S.HitStop(2); } else S.Shake(1);
                fx.CardGlow(slot, tk.boomCardGlow);
            }, true);
            _ = tongue0;
        }

        /// <summary>A painted burst: pops from 60 percent to full and fades, additive at intensity 1.2, white tint.</summary>
        void Burst(Sprite sp, Vector2 at, float size, float life, float delay, bool behind = false)
        {
            // fire that moves where it can (its caller hands it the ember burst); on a hero it goes behind the figures, on a cell it stays over the board
            var live = Abilities.ElementFx.Blaze(FxLayer.Impact, at, size, life, 0, delay);
            if (live != null) { if (behind) fx.BehindFigures(live); return; }
            S.Sprite(FxLayer.Impact, sp, at, Vector2.one * size, new Color(1, 1, 1, 0), FxMat.Add(1.2f), life, (q, p) =>
            {
                q.rt.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.15f, Ease.OutCubic(p));
                q.img.color = new Color(1, 1, 1, 1 - Ease.InQuad(Ease.Win(p, 0.3f, 1)));
            }, delay, true);
        }

        /// <summary>A root shell lands: grove thorns grow up out of the cell, then fade as the shell outline takes over.</summary>
        void RootThorns(Vector2 at)
        {
            var tk = Tuning<BoardFxTuning>.I;
            float grow = Mathf.Max(0.05f, tk.rootThornTime.x), fade = Mathf.Max(0.05f, tk.rootThornTime.y), life = grow + fade;
            for (int i = 0; i < 2; i++)
            {
                var sp = FxArt.Get("grove-thorn", i * 2 + Random.Range(0, 2));
                var foot = at + new Vector2(i == 0 ? -28 : 28, -80);
                var it = S.Sprite(FxLayer.BoardFx, sp != null ? sp : FxTex.Get(FxShape.Shard), foot, tk.rootThorn, sp != null ? new Color(1, 1, 1, 0) : Fx.Hdr(new Color(0.36f, 0.25f, 0.13f), 0), FxMat.Alpha(), life, null, i * 0.05f, true);
                it.rt.pivot = new Vector2(0.5f, 0f);
                var col0 = it.img.color;
                it.tick = (q, p) =>
                {
                    float t = q.age;
                    q.rt.localScale = new Vector3(1, Mathf.Max(0.01f, Ease.OutBack(Mathf.Clamp01(t / grow), 1.6f)), 1);
                    q.img.color = new Color(col0.r, col0.g, col0.b, 1 - Ease.InQuad(Mathf.Clamp01((t - grow) / fade)));
                };
            }
            var dust = Fx.Smoke(new Color(0.35f, 0.26f, 0.15f, 0.6f)); dust.count = 4; dust.radius = 50; dust.sizeMin = 50; dust.sizeMax = 90; dust.lifeMin = 0.35f; dust.lifeMax = 0.55f;
            dust.Art("fx-smoke", 1f);   // grey painted puffs take the brown tint
            Fx.Emit(FxLayer.BoardFx, at + new Vector2(0, -60), dust);
        }

        /// <summary>Chill: rime grows in the cell's four corners and is gone in about 0.4 s (rime-bloom, or a ring at the rim
        /// without the painting), with a small Chill tag. The middle stays clear so the gem's colour reads all the way through.</summary>
        public void Chill(int j, float delay)
        {
            if (S == null || j < 0 || j >= FightLayout.Cells) return;
            var tk = Tuning<BoardFxTuning>.I;
            var at = HeroesFx.Cell(j);
            var sp = FxArt.Get("rime-bloom");
            float life = Mathf.Max(0.05f, tk.chillRime.x), size = tk.chillRime.y, off = tk.chillRime.z;
            if (sp != null)
                for (int c = 0; c < 4; c++)
                    S.Sprite(FxLayer.BoardFx, sp, at + new Vector2((c & 1) == 0 ? -off : off, c < 2 ? -off : off), Vector2.one * size, new Color(1, 1, 1, 0), FxMat.Alpha(), life, (q, p) =>
                    {
                        q.rt.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, Ease.OutCubic(Mathf.Clamp01(p / 0.5f)));
                        q.img.color = new Color(1, 1, 1, 1 - Ease.InQuad(Mathf.Clamp01((p - 0.5f) / 0.5f)));
                    }, delay, true);
            else Fx.Ring(FxLayer.BoardFx, at, new Color(0.8f, 0.93f, 1f), off, off * 1.4f, life, 1.6f, true, delay);
            if (fx.Numbers != null) S.After(delay, () => fx.Numbers.Pop("Chill", at + new Vector2(0, 70), new Color(0.85f, 0.95f, 1f), tk.chillTagSize, 0.8f, 50, 1.3f), true);
        }

        /// <summary>A straight bolt segment from a to b: a wide soft stroke over a thin white core that fades out.</summary>
        void Streak(Vector2 a, Vector2 b, Color col, float width, float life, float delay = 0, bool core = true)
        {
            var d = b - a; float len = d.magnitude; if (len < 1f) return;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            for (int layer = 0; layer < (core ? 2 : 1); layer++)
            {
                bool white = layer == 1;
                var it = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), a, new Vector2(len + 8, white ? width * 0.3f : width), Fx.Hdr(col, 0), FxMat.Add(white ? 3.5f : 2.4f), life, (q, p) =>
                    q.img.color = Fx.Hdr(white ? Color.white : col, 1 - Ease.InQuad(p)), delay);
                it.rt.pivot = new Vector2(0, 0.5f); it.rt.localRotation = Quaternion.Euler(0, 0, ang);
            }
        }
    }
}
