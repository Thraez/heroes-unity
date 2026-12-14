using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The Overgrowth payoff pieces (part 10, Lio Briarshot, convert), drawn in code so the ability reads with no painted
    /// art: a thorn arrow (wood shaft, thorn head, leaf fletching) that lobs from Lio's card and sticks in the board, a
    /// ring of thorns where it lands, a thorny lash from there to the boss, and the growth wave: vines race from the arrow
    /// cell to cell along a tree over the converted gems, coil round each old gem, squeeze it out, and a Grove flower opens
    /// where it was and falls away to show the Grove gem the board already holds.
    /// Bodies are alpha blended in the element's own greens and bark browns so they keep their colour; only the small
    /// light at a flower's heart is additive, at brightness 1. Everything after the hit runs on the effect clock (hit-stop
    /// and the pause freeze it) and is not owned by the shot, so it plays out whole in the fast cutscene too. The lash runs
    /// on real time so it is seen during the hit-stop.
    /// Private kit pieces live here (a soft ribbon mesh, a petal and a thorn sprite, a feathered plate copy) because the
    /// kit has no line of fixed pixel width and no petal or thorn shape.
    /// </summary>
    static class ConvertSig
    {
        static FxStage S => FxStage.I;

        static float Deg(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
        static Vector2 Bez(Vector2 a, Vector2 b, Vector2 c, float u) { float v = 1 - u; return v * v * a + 2 * v * u * b + u * u * c; }
        static Vector2 BezD(Vector2 a, Vector2 b, Vector2 c, float u) => 2 * (1 - u) * (b - a) + 2 * u * (c - b);
        static float Pop(float age, float start, float len) => Ease.OutBack(Mathf.Clamp01((age - start) / Mathf.Max(0.001f, len)), 1.6f);
        static float Fade(float age, float start, float len) => 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((age - start) / Mathf.Max(0.001f, len)));
        static bool Reduced => S != null && S.feel != null && S.feel.reducedMotion;

        // ------------------------------------------------------------------ the arrow

        /// <summary>
        /// The arrow's lob: from the card <paramref name="from"/> up past the board and down into <paramref name="to"/>,
        /// bowed to one side so the dive reads. Returns the curve's control point.
        /// </summary>
        public static Vector2 LobControl(Vector2 from, Vector2 to, ConvertTuning u)
        {
            float side = to.x >= 540 ? -u.arrowSide : u.arrowSide;
            return new Vector2((from.x + to.x) * 0.5f + side, Mathf.Max(from.y, to.y) + u.arrowLob);
        }

        /// <summary>
        /// Builds the thorn arrow under a group, tip at the group's origin and pointing along +x, so the caller only moves
        /// and turns the group. Returns the parts (tinted alpha by the caller through <see cref="ArrowAlpha"/>).
        /// </summary>
        public static List<Image> Arrow(RectTransform parent, ConvertTuning u)
        {
            var parts = new List<Image>();
            float shaft = u.arrowShaft.x, head = u.arrowHead.x;
            // a soft Grove light round the head, under everything else, so the point reads from across the board
            var glow = Part(parent, FxTex.Get(FxShape.Glow), new Vector2(-head * 0.5f, 0), Vector2.one * u.arrowGlowSize, Fx.Hdr(u.arrowGlowColour, u.arrowGlowAlpha), FxMat.Alpha());
            parts.Add(glow);
            // fletching: leaves trailing from the tail, fanned back and stepped along it (one straight back, the rest to
            // either side)
            int nl = Mathf.Max(1, u.arrowLeaves);
            for (int i = 0; i < nl; i++)
            {
                float side = nl == 1 ? 0 : (i / (float)(nl - 1)) * 2 - 1;   // -1 .. 1
                var f = Part(parent, FxTex.Get(FxShape.Leaf), new Vector2(-head - shaft + u.arrowFletch * (0.3f + 0.25f * Mathf.Abs(side)) - u.arrowFletch * 0.2f * (1 - Mathf.Abs(side)), side * u.arrowFletch * 0.24f), Vector2.one * u.arrowFletch, u.arrowFletchColour, FxMat.Alpha());
                f.rectTransform.localRotation = Quaternion.Euler(0, 0, 180 - side * 32);
                parts.Add(f);
            }
            var sh = Part(parent, null, new Vector2(-head - shaft * 0.5f + 4, 0), new Vector2(shaft, u.arrowShaft.y), u.arrowShaftColour, FxMat.Alpha());
            parts.Add(sh);
            // a thin lighter grain line along the top of the shaft so it reads as wood on the dark board
            parts.Add(Part(parent, null, new Vector2(-head - shaft * 0.5f + 4, u.arrowShaft.y * 0.22f), new Vector2(shaft * 0.9f, Mathf.Max(2, u.arrowShaft.y * 0.15f)), Color.Lerp(u.arrowShaftColour, Color.white, 0.25f), FxMat.Alpha()));
            // the thorn head: the thorn sprite lies along +x with its base at the shaft end
            var h = Part(parent, Thorn, new Vector2(-head, 0), new Vector2(u.arrowHead.y, head), u.arrowHeadColour, FxMat.Alpha(), new Vector2(0.5f, 0));
            h.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
            parts.Add(h);
            return parts;
        }

        /// <summary>Sets every part's alpha to <paramref name="a"/>; the head light (part 0) keeps its own share of it.</summary>
        public static void ArrowAlpha(List<Image> parts, float a)
        {
            var u = Tuning<ConvertTuning>.I;
            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i]; if (p == null) continue;
                var c = p.color; c.a = i == 0 ? a * u.arrowGlowAlpha : a; p.color = c;
            }
        }

        /// <summary>
        /// A soft green streak behind the flying arrow, laid along the lob it has flown (head first). Real time, owned by
        /// the shot through its group.
        /// </summary>
        public static Ribbon Trail(RectTransform parent, ConvertTuning u)
        {
            var r = NewRibbon(parent, FxMat.Alpha(), 14, 4);
            r.color = Fx.Hdr(u.arrowTrailColour, u.arrowTrailAlpha);
            return r;
        }

        public static void LayTrail(Ribbon r, Vector2 a, Vector2 c, Vector2 b, float e, float len, float width)
        {
            int n = r.pos.Length;
            float span = Mathf.Max(0.001f, len / Mathf.Max(1, (b - a).magnitude + (c - a).magnitude));
            for (int i = 0; i < n; i++)
            {
                float k = (float)i / (n - 1);
                float uu = Mathf.Max(0, e - span * k);
                r.pos[i] = Bez(a, c, b, uu);
                r.wid[i] = width * (1 - 0.8f * k);
                r.alpha[i] = (1 - k) * Mathf.Clamp01(e / 0.08f);
            }
            r.count = n; r.SetVerticesDirty();
        }

        /// <summary>
        /// The arrow stuck in the board after the hit: tip at <paramref name="at"/>, quivering and dying down, then fading.
        /// Effect clock, not owned.
        /// </summary>
        public static void Stuck(Vector2 at, float angle, ConvertTuning u)
        {
            if (S == null) return;
            var g = S.Group(FxLayer.Impact, at, u.stuckLife);
            var parts = Arrow(g.rt, u);
            bool calm = Reduced;
            g.rt.localRotation = Quaternion.Euler(0, 0, angle);
            g.tick = (it, p) =>
            {
                float t = it.age;
                float q = calm ? 0 : u.quiverDeg * Mathf.Sin(t * u.quiverHz * 2 * Mathf.PI) * Mathf.Exp(-t * u.quiverDecay);
                it.rt.localRotation = Quaternion.Euler(0, 0, angle + q);
                ArrowAlpha(parts, Fade(t, u.stuckLife - u.stuckFade, u.stuckFade));
            };
        }

        // ------------------------------------------------------------------ landing and the lash

        /// <summary>A ring of thorns springing out of the board where the arrow lands, with leaves and bark chips thrown.</summary>
        public static void LandBurst(Vector2 at, ConvertTuning u)
        {
            if (S == null) return;
            var g = S.Group(FxLayer.Impact, Vector2.zero, u.landLife);
            Anchor(g.rt);
            int n = Mathf.Max(3, u.landThorns);
            var thorns = new List<(Image img, float ang, float len)>();
            float a0 = Fx.Rand(0, 360);
            for (int i = 0; i < n; i++)
            {
                float ang = a0 + i * 360f / n + Fx.Rand(-10, 10);
                float len = u.landThornLength * Fx.Rand(0.75f, 1.1f);
                var img = Part(g.rt, Thorn, at + Dir(ang) * u.landThornFrom, new Vector2(u.landThornWidth, 0), u.thornColour, FxMat.Alpha(), new Vector2(0.5f, 0));
                img.rectTransform.localRotation = Quaternion.Euler(0, 0, ang - 90);
                thorns.Add((img, ang, len));
            }
            g.tick = (it, p) =>
            {
                float k = Pop(it.age, 0, 0.08f), a = Fade(it.age, u.landLife * 0.55f, u.landLife * 0.45f);
                foreach (var (img, ang, len) in thorns)
                {
                    img.rectTransform.sizeDelta = new Vector2(u.landThornWidth, len * k);
                    img.color = Fx.Hdr(u.thornColour, a);
                }
            };
            var leaves = new FxBurst { count = u.landLeafCount, lifeMin = 0.4f, lifeMax = 0.7f, speedMin = 220, speedMax = 520, sizeMin = 22, sizeMax = 36, gravity = 700, spin = 500, shape = FxShape.Leaf, additive = false, intensity = 1f, shrink = false, radius = 20 }.Cols(u.petalColour, u.vineLight);
            leaves.end = new Color(u.vineLight.r, u.vineLight.g, u.vineLight.b, 0);
            Fx.Emit(FxLayer.Impact, at, leaves);
            var chips = new FxBurst { count = u.chipCount, lifeMin = 0.35f, lifeMax = 0.6f, speedMin = 260, speedMax = 600, sizeMin = 16, sizeMax = 28, gravity = 1400, spin = 720, shape = FxShape.Shard, additive = false, intensity = 1f, shrink = false, radius = 16 }.Cols(u.chipColour, Color.Lerp(u.chipColour, Color.black, 0.3f));
            Fx.Emit(FxLayer.Impact, at, chips);
        }

        /// <summary>
        /// A thorny bramble whipped from the arrow up to the boss: full length in a few frames of real time (so it shows
        /// through the hit-stop), held, then pulled back towards the board as it fades.
        /// </summary>
        public static void Lash(Vector2 from, Vector2 to, ConvertTuning u)
        {
            if (S == null) return;
            float life = u.lashGrow + u.lashHold + u.lashFade;
            var g = S.Group(FxLayer.Impact, Vector2.zero, life, null, 0, true);
            Anchor(g.rt);
            var d = to - from; var nrm = new Vector2(-d.y, d.x).normalized;
            var c = (from + to) * 0.5f + nrm * (to.x >= from.x ? -u.lashBow : u.lashBow);
            float len = d.magnitude * 1.1f;
            const int n = 24;
            var body = NewRibbon(g.rt, FxMat.Alpha(), n, u.vineSoft); body.color = u.vineDark;
            var stripe = NewRibbon(g.rt, FxMat.Alpha(), n, 2); stripe.color = u.vineLight;
            var thorns = new List<(Image img, float at, float side)>();
            int nt = Mathf.Max(0, Mathf.FloorToInt(len / Mathf.Max(10, u.lashThornEvery)));
            for (int i = 1; i <= nt; i++)
            {
                var img = Part(g.rt, Thorn, from, u.lashThornSize, u.thornColour, FxMat.Alpha(), new Vector2(0.5f, 0));
                thorns.Add((img, Mathf.Clamp01(i / (float)(nt + 1)), i % 2 == 0 ? 1 : -1));
            }
            g.tick = (it, p) =>
            {
                float t = it.age;
                float reach = Ease.OutCubic(Mathf.Clamp01(t / Mathf.Max(0.001f, u.lashGrow)));
                float back = Mathf.Clamp01((t - u.lashGrow - u.lashHold) / Mathf.Max(0.001f, u.lashFade));
                float e = reach * (1 - 0.6f * Ease.InQuad(back));
                float a = 1 - Ease.InQuad(back);
                for (int i = 0; i < n; i++)
                {
                    float k = (float)i / (n - 1), uu = e * k;
                    var pp = Bez(from, c, to, uu);
                    body.pos[i] = stripe.pos[i] = pp;
                    float w = Mathf.Lerp(u.lashWidth, u.lashTipWidth, k);
                    body.wid[i] = w; stripe.wid[i] = Mathf.Max(3, w * 0.24f);
                    float top = LashTop(pp.y, u);
                    body.alpha[i] = a * top; stripe.alpha[i] = a * 0.9f * top;
                }
                body.count = stripe.count = n; body.SetVerticesDirty(); stripe.SetVerticesDirty();
                foreach (var (img, at, side) in thorns)
                {
                    bool on = at <= e;
                    var pos = Bez(from, c, to, Mathf.Min(at, 1));
                    var tan = BezD(from, c, to, Mathf.Min(at, 1)).normalized;
                    var nn = new Vector2(-tan.y, tan.x) * side;
                    float w = Mathf.Lerp(u.lashWidth, u.lashTipWidth, at / Mathf.Max(0.001f, e));
                    img.rectTransform.anchoredPosition = pos + nn * w * 0.35f;
                    img.rectTransform.localRotation = Quaternion.Euler(0, 0, Deg(nn * 0.8f + tan * 0.6f) - 90);
                    img.color = Fx.Hdr(u.thornColour, on ? a * LashTop(pos.y, u) : 0);
                }
            };
        }

        /// <summary>The lash's alpha share at canvas height <paramref name="y"/>: 1 over the board, easing down to
        /// <c>lashTopAlpha</c> over the 60 px above <c>lashFadeY</c>, so it stays faint over the boss label and number.</summary>
        static float LashTop(float y, ConvertTuning u) => Mathf.Lerp(1, u.lashTopAlpha, Mathf.SmoothStep(0, 1, Mathf.Clamp01((y - u.lashFadeY) / 60f)));

        /// <summary>
        /// The boss's share of the hit: thorns burst out all round it in a mid green that shows on a dark backdrop, a soft
        /// Grove light (alpha blended, so it tints and never whites out) and leaves thrown. Stays inside the boss panel.
        /// </summary>
        public static void BossThorns(Vector2 at, ConvertTuning u)
        {
            if (S == null) return;
            float life = 0.5f;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, Vector2.one * u.bossGlowSize, Fx.Hdr(u.petalColour, u.bossGlowAlpha), FxMat.Alpha(), life, (it, p) =>
                it.img.color = Fx.Hdr(u.petalColour, u.bossGlowAlpha * (1 - Ease.InQuad(p))));
            var g = S.Group(FxLayer.Impact, Vector2.zero, life);
            Anchor(g.rt);
            int n = Mathf.Max(3, u.bossThorns);
            var list = new List<(Image img, float len)>();
            float a0 = Fx.Rand(0, 360);
            for (int i = 0; i < n; i++)
            {
                float ang = a0 + i * 360f / n + Fx.Rand(-8, 8);
                var dir = Dir(ang);
                // thorns pointing down are shortened and start nearer, so the ring stays off the label under the boss
                float down = Mathf.Lerp(1, u.bossThornDown, Mathf.Max(0, -dir.y));
                var img = Part(g.rt, Thorn, at + dir * u.bossThornFrom * down, new Vector2(u.bossThornWidth, 0), u.bossThornColour, FxMat.Alpha(), new Vector2(0.5f, 0));
                img.rectTransform.localRotation = Quaternion.Euler(0, 0, ang - 90);
                list.Add((img, Mathf.Min(90, u.bossThornLength * Fx.Rand(0.8f, 1.1f)) * down));
            }
            g.tick = (it, p) =>
            {
                float k = Pop(it.age, 0, 0.07f), a = Fade(it.age, life * 0.5f, life * 0.5f);
                foreach (var (img, len) in list) { img.rectTransform.sizeDelta = new Vector2(u.bossThornWidth, len * k); img.color = Fx.Hdr(u.bossThornColour, a); }
            };
        }

        // ------------------------------------------------------------------ the growth wave

        sealed class Node { public int cell = -1; public Vector2 pos; public int parent = -1; public float arrive; public bool target; }

        /// <summary>
        /// The overgrowth: vines from <paramref name="land"/> (the arrow cell) reach every converted cell along a nearest
        /// neighbour tree, so the wave runs outward from the arrow. At each cell a vine coils round a copy of the old gem
        /// (drawn on the board layer, under the cutscene dim like the real gems), squeezes it out, and a Grove flower opens
        /// over the Grove gem and falls away. The whole wave is fitted inside <c>waveMax</c> seconds so every old gem is
        /// gone before the board starts to resolve matches after the cutscene.
        /// </summary>
        public static void Overgrowth(int land, IList<int> cells, int old, int[] sg, int[] ice, ConvertTuning u)
        {
            if (S == null || cells == null || cells.Count == 0) return;
            // ---- the tree: Prim's on cell centres, rooted at the arrow
            var nodes = new List<Node>();
            var root = new Node { cell = land, pos = HeroesFx.Cell(land), target = false };
            nodes.Add(root);
            var left = new List<int>();
            foreach (var j in cells) { if (j == land) root.target = true; else left.Add(j); }
            float speed = Mathf.Max(100, u.vineSpeed);
            while (left.Count > 0)
            {
                int bi = 0, bp = 0; float bd = float.MaxValue;
                for (int i = 0; i < left.Count; i++)
                {
                    var q = HeroesFx.Cell(left[i]);
                    for (int k = 0; k < nodes.Count; k++) { float d = (nodes[k].pos - q).sqrMagnitude; if (d < bd) { bd = d; bi = i; bp = k; } }
                }
                var nd = new Node { cell = left[bi], pos = HeroesFx.Cell(left[bi]), parent = bp, target = true };
                nd.arrive = nodes[bp].arrive + Mathf.Sqrt(bd) / speed;
                nodes.Add(nd); left.RemoveAt(bi);
            }
            float last = 0; foreach (var nd in nodes) last = Mathf.Max(last, nd.arrive);
            float fit = last > u.waveMax ? u.waveMax / last : 1;
            foreach (var nd in nodes) nd.arrive *= fit;
            last *= fit;

            float bloomEnd = last + u.coilTime + u.openTime + u.bloomHold + u.bloomFade;
            float vineGone = last + u.coilTime + u.vineHold + u.vineFade;
            float life = Mathf.Max(bloomEnd, vineGone) + 0.05f;

            // ---- old gems, on the board layer under the dim, so they match their neighbours until the vine takes them
            var board = S.Group(FxLayer.BoardFx, Vector2.zero, life);
            Anchor(board.rt);
            var oldGems = new List<(Image img, Vector2 home, float at)>();
            if (old >= 0)
                foreach (var nd in nodes)
                {
                    if (!nd.target) continue;
                    int j = nd.cell;
                    if (ice != null && j < ice.Length && ice[j] > 0) continue;
                    int s = sg != null && j < sg.Length ? sg[j] : 0;
                    var sp = BoardLook.Gem(old, s);
                    var img = Part(board.rt, sp != null ? sp : FxTex.Get(FxShape.Gem), nd.pos, Vector2.one * u.oldGemSize * u.oldGemScale, sp != null ? Color.white : HeroesPalette.Core(old), null);
                    img.preserveAspect = true;
                    oldGems.Add((img, nd.pos, nd.arrive + u.coilTime));
                }
            bool calm = Reduced;
            board.tick = (it, p) =>
            {
                float t = it.age;
                foreach (var (img, home, at) in oldGems)
                {
                    if (img == null) continue;
                    float k = Mathf.Clamp01((t - at) / Mathf.Max(0.001f, u.squeezeTime));
                    // a shiver as the coil closes, then squeezed small and gone
                    float shiver = calm || t < at - u.coilTime || k >= 1 ? 0 : 3 * Mathf.Sin(t * 120);
                    img.rectTransform.localScale = Vector3.one * Mathf.Lerp(1, 0.5f, Ease.InQuad(k));
                    img.rectTransform.anchoredPosition = home + new Vector2(shiver, 0);
                    img.color = new Color(img.color.r, img.color.g, img.color.b, 1 - k);
                    if (k >= 1 && img.gameObject.activeSelf) img.gameObject.SetActive(false);
                }
            };

            // ---- vines, coils and flowers above the dim
            var g = S.Group(FxLayer.Impact, Vector2.zero, life);
            Anchor(g.rt);
            var vines = new List<Vine>();
            var coils = new List<Coil>();
            var flowers = new List<Flower>();
            var pins = new List<Pin>();
            int idx = 0;
            for (int i = 1; i < nodes.Count; i++)
            {
                var nd = nodes[i]; var pa = nodes[nd.parent];
                var dir = (nd.pos - pa.pos).normalized;
                // from the parent's coil (or from the arrow itself when the arrow cell is not converted) to the child's coil
                var a = pa.target ? pa.pos + dir * u.coilRadius * 0.7f : pa.pos;
                var b = nd.pos - dir * u.coilRadius * 0.7f;
                var v = new Vine { a = a, b = b, start = pa.arrive, dur = Mathf.Max(0.01f, nd.arrive - pa.arrive), side = idx++ % 2 == 0 ? 1 : -1 };
                v.body = NewRibbon(g.rt, FxMat.Alpha(), 16, u.vineSoft); v.body.color = u.vineDark;
                v.stripe = NewRibbon(g.rt, FxMat.Alpha(), 16, 1.5f); v.stripe.color = u.vineLight;
                vines.Add(v);
                // thorns and leaves along it, each popping out as the tip passes
                float len = (b - a).magnitude;
                int nt = Mathf.FloorToInt(len / Mathf.Max(10, u.vineThornEvery));
                for (int k = 1; k <= nt; k++)
                {
                    float f = k / (float)(nt + 1);
                    pins.Add(new Pin { vine = v, at = f, side = k % 2 == 0 ? 1 : -1, leaf = false, img = Part(g.rt, Thorn, a, Vector2.zero, u.thornColour, FxMat.Alpha(), new Vector2(0.5f, 0)) });
                }
                int nl = Mathf.FloorToInt(len / Mathf.Max(10, u.vineLeafEvery));
                for (int k = 1; k <= nl; k++)
                {
                    float f = (k - 0.5f) / nl;
                    pins.Add(new Pin { vine = v, at = f, side = k % 2 == 0 ? -1 : 1, leaf = true, img = Part(g.rt, FxTex.Get(FxShape.Leaf), a, Vector2.zero, u.petalColour, FxMat.Alpha()) });
                }
            }
            foreach (var nd in nodes)
            {
                if (!nd.target) continue;
                var cl = new Coil { at = nd.pos, start = nd.arrive, a0 = Fx.Rand(0, 360), spin = Fx.Rand(0, 1) < 0.5f ? 1 : -1 };
                cl.body = NewRibbon(g.rt, FxMat.Alpha(), 40, u.vineSoft); cl.body.color = u.vineDark;
                cl.stripe = NewRibbon(g.rt, FxMat.Alpha(), 40, 1.5f); cl.stripe.color = u.vineLight;
                for (int k = 0; k < Mathf.Max(0, u.coilLeaves); k++)
                    cl.leaves.Add(Part(g.rt, FxTex.Get(FxShape.Leaf), nd.pos, Vector2.zero, u.petalColour, FxMat.Alpha()));
                coils.Add(cl);
            }
            // flowers last, so they sit over the coils
            foreach (var nd in nodes)
            {
                if (!nd.target) continue;
                var fl = new Flower { at = nd.pos, start = nd.arrive + u.coilTime, a0 = Fx.Rand(0, 60) };
                int np = Mathf.Max(3, u.petals);
                for (int k = 0; k < np; k++) fl.outer.Add(Part(g.rt, Petal, nd.pos, Vector2.zero, u.petalColour, FxMat.Alpha(), new Vector2(0.5f, 0)));
                for (int k = 0; k < np; k++) fl.inner.Add(Part(g.rt, Petal, nd.pos, Vector2.zero, u.petalTipColour, FxMat.Alpha(), new Vector2(0.5f, 0)));
                fl.light = Part(g.rt, FxTex.Get(FxShape.Glow), nd.pos, Vector2.zero, Fx.Hdr(u.petalTipColour, 0), FxMat.Add(1f));
                fl.pollen = Part(g.rt, FxTex.Get(FxShape.Dot), nd.pos, Vector2.zero, u.pollenColour, FxMat.Alpha());
                flowers.Add(fl);
                var cell = nd.pos; float when = fl.start;
                var burst = new FxBurst { count = u.cellLeafCount, lifeMin = u.cellLeafLifeMin, lifeMax = u.cellLeafLifeMax, speedMin = u.cellLeafSpeedMin, speedMax = u.cellLeafSpeedMax, sizeMin = u.cellLeafSizeMin, sizeMax = u.cellLeafSizeMax, gravity = u.cellLeafGravity, shape = FxShape.Leaf, spin = u.cellLeafSpin, intensity = u.cellLeafIntensity, additive = false, shrink = false, radius = 30 }.Cols(u.petalColour, u.vineLight);
                burst.end = new Color(u.vineLight.r, u.vineLight.g, u.vineLight.b, 0);
                S.After(when, () => Fx.Emit(FxLayer.Impact, cell, burst));
            }

            float vineFadeAt = last + u.coilTime + u.vineHold;
            g.tick = (it, p) =>
            {
                float t = it.age;
                float va = Fade(t, vineFadeAt, u.vineFade);
                foreach (var v in vines) v.Lay(t, va, u);
                foreach (var pin in pins) pin.Lay(t, va, u);
                foreach (var cl in coils) cl.Lay(t, va, u);
                foreach (var fl in flowers) fl.Lay(t, u);
            };
        }

        sealed class Vine
        {
            public Vector2 a, b; public float start, dur, side; public Ribbon body, stripe;
            public float Grow(float t) => Mathf.Clamp01((t - start) / dur);
            /// <summary>A point on the vine at share f of its length: a straight run with a sideways S of wobble.</summary>
            public Vector2 At(float f, ConvertTuning u)
            {
                var d = b - a; var n = new Vector2(-d.y, d.x).normalized;
                return a + d * f + n * side * u.vineWobble * Mathf.Sin(f * Mathf.PI * 2) * 0.6f + n * side * u.vineWobble * 0.4f * Mathf.Sin(f * Mathf.PI);
            }
            public Vector2 Tan(float f, ConvertTuning u) { var p0 = At(Mathf.Max(0, f - 0.02f), u); var p1 = At(Mathf.Min(1, f + 0.02f), u); var d = p1 - p0; return d.sqrMagnitude > 1e-6f ? d.normalized : (b - a).normalized; }
            public void Lay(float t, float alpha, ConvertTuning u)
            {
                float g = Grow(t);
                int n = body.pos.Length;
                if (g <= 0 || alpha <= 0) { body.count = stripe.count = 0; body.SetVerticesDirty(); stripe.SetVerticesDirty(); return; }
                float len = (b - a).magnitude * g;
                for (int i = 0; i < n; i++)
                {
                    float k = (float)i / (n - 1), f = g * k;
                    body.pos[i] = stripe.pos[i] = At(f, u);
                    // tapered at the growing tip over its last 40 px
                    float tip = Mathf.Clamp01((len * (1 - k)) / 40f);
                    float w = u.vineWidth * (0.35f + 0.65f * tip);
                    body.wid[i] = w; stripe.wid[i] = u.vineStripe * (0.3f + 0.7f * tip);
                    body.alpha[i] = alpha; stripe.alpha[i] = alpha * 0.9f;
                }
                body.count = stripe.count = n; body.SetVerticesDirty(); stripe.SetVerticesDirty();
            }
        }

        sealed class Pin
        {
            public Vine vine; public float at, side; public bool leaf; public Image img;
            public void Lay(float t, float alpha, ConvertTuning u)
            {
                if (img == null) return;
                float pass = vine.start + vine.dur * at;
                float k = t < pass ? 0 : Ease.OutBack(Mathf.Clamp01((t - pass) / 0.07f), 1.8f);
                var pos = vine.At(at, u); var tan = vine.Tan(at, u);
                var nn = new Vector2(-tan.y, tan.x) * side;
                if (leaf)
                {
                    img.rectTransform.anchoredPosition = pos + nn * (u.vineWidth * 0.3f + u.vineLeafSize * 0.3f * k);
                    img.rectTransform.localRotation = Quaternion.Euler(0, 0, Deg(nn + tan * 0.7f));
                    img.rectTransform.sizeDelta = Vector2.one * u.vineLeafSize * k;
                    img.color = Fx.Hdr(u.petalColour, alpha);
                }
                else
                {
                    img.rectTransform.anchoredPosition = pos + nn * u.vineWidth * 0.3f;
                    img.rectTransform.localRotation = Quaternion.Euler(0, 0, Deg(nn + tan * 0.55f) - 90);
                    img.rectTransform.sizeDelta = new Vector2(u.vineThornSize.x, u.vineThornSize.y * k);
                    img.color = Fx.Hdr(u.thornColour, alpha);
                }
            }
        }

        sealed class Coil
        {
            public Vector2 at; public float start, a0, spin; public Ribbon body, stripe; public readonly List<Image> leaves = new List<Image>();
            Vector2 Spiral(float f, float squeeze, ConvertTuning u)
            {
                float ang = a0 + spin * f * u.coilTurns * 360f;
                float r = Mathf.Lerp(u.coilRadius, u.coilTightRadius, f) * (1 - 0.18f * squeeze);
                // a little in and out so it reads as a vine wound over the gem, not a ring
                r += 6 * Mathf.Sin(f * Mathf.PI * 6);
                return at + Dir(ang) * r;
            }
            public void Lay(float t, float alpha, ConvertTuning u)
            {
                float g = Mathf.Clamp01((t - start) / Mathf.Max(0.001f, u.coilTime));
                float sq = Mathf.Clamp01((t - start - u.coilTime) / Mathf.Max(0.001f, u.squeezeTime));
                int n = body.pos.Length;
                if (g <= 0 || alpha <= 0) { body.count = stripe.count = 0; body.SetVerticesDirty(); stripe.SetVerticesDirty(); foreach (var l in leaves) if (l != null) l.color = Fx.Hdr(u.petalColour, 0); return; }
                for (int i = 0; i < n; i++)
                {
                    float k = (float)i / (n - 1), f = g * k;
                    body.pos[i] = stripe.pos[i] = Spiral(f, Ease.OutQuad(sq), u);
                    float tip = Mathf.Clamp01((1 - k) * g * 6);
                    body.wid[i] = u.coilWidth * (0.35f + 0.65f * tip); stripe.wid[i] = u.vineStripe * 0.8f * (0.3f + 0.7f * tip);
                    body.alpha[i] = alpha; stripe.alpha[i] = alpha * 0.9f;
                }
                body.count = stripe.count = n; body.SetVerticesDirty(); stripe.SetVerticesDirty();
                for (int i = 0; i < leaves.Count; i++)
                {
                    var l = leaves[i]; if (l == null) continue;
                    float f = (i + 0.6f) / (leaves.Count + 0.2f);
                    float k = g < f ? 0 : Ease.OutBack(Mathf.Clamp01((t - start - f * u.coilTime) / 0.06f), 1.8f);
                    var p0 = Spiral(f, Ease.OutQuad(sq), u);
                    var outv = (p0 - at).normalized;
                    l.rectTransform.anchoredPosition = p0 + outv * u.vineLeafSize * 0.35f * k;
                    l.rectTransform.localRotation = Quaternion.Euler(0, 0, Deg(outv));
                    l.rectTransform.sizeDelta = Vector2.one * u.vineLeafSize * k;
                    l.color = Fx.Hdr(u.petalColour, alpha);
                }
            }
        }

        sealed class Flower
        {
            public Vector2 at; public float start, a0; public readonly List<Image> outer = new List<Image>(), inner = new List<Image>(); public Image light, pollen;
            public void Lay(float t, ConvertTuning u)
            {
                float open = t < start ? 0 : Ease.OutBack(Mathf.Clamp01((t - start) / Mathf.Max(0.001f, u.openTime)), 1.5f);
                float openIn = t < start + 0.03f ? 0 : Ease.OutBack(Mathf.Clamp01((t - start - 0.03f) / Mathf.Max(0.001f, u.openTime)), 1.5f);
                float fadeAt = start + u.openTime + u.bloomHold;
                float f = Mathf.Clamp01((t - fadeAt) / Mathf.Max(0.001f, u.bloomFade));
                // a hard end as well, so no flower is left over the board when the next cascade starts
                if (t - start >= u.bloomLife) f = 1;
                float a = u.petalAlpha * (1 - Ease.InQuad(f));
                float drift = u.petalDrift * Ease.OutQuad(f);
                const float swell = 1;   // no swell: the flower stays inside its cell (petalBase + drift + petal length)
                int n = outer.Count;
                for (int i = 0; i < n; i++)
                {
                    float ang = a0 + i * 360f / n + 12 * f;
                    var d = Dir(ang);
                    var o = outer[i];
                    o.rectTransform.anchoredPosition = at + d * (u.petalBase + drift);
                    o.rectTransform.localRotation = Quaternion.Euler(0, 0, ang - 90);
                    o.rectTransform.sizeDelta = new Vector2(u.petalSize.x * Mathf.Min(1.2f, open), u.petalSize.y * open) * swell;
                    o.color = Fx.Hdr(u.petalColour, open > 0 ? a : 0);
                    float angI = ang + 180f / n;
                    var di = Dir(angI);
                    var r = inner[i];
                    r.rectTransform.anchoredPosition = at + di * (u.petalBase * 0.6f + drift * 0.6f);
                    r.rectTransform.localRotation = Quaternion.Euler(0, 0, angI - 90);
                    r.rectTransform.sizeDelta = new Vector2(u.petalSize.x * u.innerPetalScale * Mathf.Min(1.2f, openIn), u.petalSize.y * u.innerPetalScale * openIn) * swell;
                    r.color = Fx.Hdr(u.petalTipColour, openIn > 0 ? a : 0);
                }
                float lk = Mathf.Clamp01(open);
                light.rectTransform.anchoredPosition = at;
                light.rectTransform.sizeDelta = Vector2.one * u.bloomGlowSize * (0.6f + 0.4f * lk);
                light.color = Fx.Hdr(u.petalTipColour, u.bloomGlowAlpha * lk * (1 - f));
                pollen.rectTransform.anchoredPosition = at;
                pollen.rectTransform.sizeDelta = Vector2.one * u.pollenSize * openIn * (1 - 0.5f * f);
                pollen.color = Fx.Hdr(u.pollenColour, openIn > 0 ? a : 0);
            }
        }

        // ------------------------------------------------------------------ marked gems (wind-up)

        /// <summary>
        /// Four thorns closing on a gem that is about to turn, tips pointing in. Driven by the shot's timeline (owned by
        /// the caller), so it fits the fast and the full cutscene alike.
        /// </summary>
        public static FxItem MarkThorns(CineShot s, Vector2 at, float delay, ConvertTuning u)
        {
            if (S == null) return null;
            var g = S.Group(FxLayer.Impact, Vector2.zero, 9f, null, 0, true);
            Anchor(g.rt);
            var list = new List<(Image img, float ang)>();
            int n = Mathf.Max(1, u.markThorns);
            float a0 = 45;
            for (int i = 0; i < n; i++)
            {
                float ang = a0 + i * 360f / n;
                list.Add((Part(g.rt, Thorn, at, Vector2.zero, u.markColour, FxMat.Alpha(), new Vector2(0.5f, 0)), ang));
            }
            g.tick = (it, p) =>
            {
                float k = Ease.OutCubic(s.Win(0.7f + delay, 0.8f + delay));
                float a = k * (1 - s.Win(0.9f, 0.93f));
                float r = Mathf.Lerp(u.markFrom, u.markTo, k);
                foreach (var (img, ang) in list)
                {
                    var d = Dir(ang);
                    img.rectTransform.anchoredPosition = at + d * r;
                    img.rectTransform.localRotation = Quaternion.Euler(0, 0, ang + 90);   // base out, tip towards the gem
                    img.rectTransform.sizeDelta = new Vector2(u.markThornSize.x, u.markThornSize.y * Mathf.Max(0.2f, k));
                    img.color = Fx.Hdr(u.markColour, a * u.markAlpha);
                }
            };
            return g;
        }

        // ------------------------------------------------------------------ painted plate (extra layer when it exists)

        /// <summary>
        /// The hero's painted -fx plate, feathered to a soft ellipse, laid over the board under the vines at the hit and
        /// faded out. Kept inside the board (centre and size in tuning) so it never covers the cards or the boss bar.
        /// </summary>
        public static void Plate(Sprite plate, ConvertTuning u)
        {
            if (S == null || plate == null) return;
            var soft = Feathered(plate, u.plateFeather, 512);
            if (soft == null) return;
            float aspect = plate.rect.height > 0 ? plate.rect.width / plate.rect.height : 1;
            var size = aspect >= 1 ? new Vector2(u.plateSize, u.plateSize / aspect) : new Vector2(u.plateSize * aspect, u.plateSize);
            float life = u.plateIn + u.plateHold + u.plateFade;
            S.Sprite(FxLayer.Impact, soft, u.plateCentre, size * 0.9f, new Color(1, 1, 1, 0), FxMat.Alpha(), life, (it, p) =>
            {
                float t = it.age;
                float k = Ease.OutCubic(Mathf.Clamp01(t / Mathf.Max(0.001f, u.plateIn)));
                it.rt.sizeDelta = size * (0.9f + 0.1f * k + 0.04f * p);
                it.img.color = new Color(1, 1, 1, u.plateAlpha * k * Fade(t, u.plateIn + u.plateHold, u.plateFade));
            });
        }

        static readonly Dictionary<Sprite, Sprite> feathered = new Dictionary<Sprite, Sprite>();

        /// <summary>A copy of the sprite with a radial alpha mask: full inside <paramref name="from"/> of the radius, 0 at the edge.</summary>
        static Sprite Feathered(Sprite src, float from, int res)
        {
            if (feathered.TryGetValue(src, out var done)) return done;
            Sprite sp = null;
            RenderTexture rt = null; var prev = RenderTexture.active;
            try
            {
                var r = src.textureRect; var tex = src.texture;
                float scale = Mathf.Min(1, res / Mathf.Max(1f, Mathf.Max(r.width, r.height)));
                int w = Mathf.Max(8, Mathf.RoundToInt(r.width * scale)), h = Mathf.Max(8, Mathf.RoundToInt(r.height * scale));
                rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(tex, rt, new Vector2(r.width / tex.width, r.height / tex.height), new Vector2(r.x / tex.width, r.y / tex.height));
                RenderTexture.active = rt;
                var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { name = src.name + "_grove_soft", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                outTex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                var px = outTex.GetPixels32();
                float span = Mathf.Max(0.001f, 1 - from);
                for (int y = 0; y < h; y++)
                {
                    float dy = ((y + 0.5f) / h - 0.5f) * 2;
                    for (int x = 0; x < w; x++)
                    {
                        float dx = ((x + 0.5f) / w - 0.5f) * 2;
                        float m = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - from) / span));
                        int i = y * w + x;
                        px[i].a = (byte)Mathf.RoundToInt(px[i].a * m);
                    }
                }
                outTex.SetPixels32(px); outTex.Apply(false, true);
                sp = Sprite.Create(outTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
                sp.name = outTex.name;
            }
            catch (System.Exception) { sp = null; }
            finally
            {
                RenderTexture.active = prev;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
            }
            feathered[src] = sp;
            return sp;
        }

        // ------------------------------------------------------------------ shapes

        static Sprite petal, thorn;

        /// <summary>A petal standing on its base (bottom middle), rounded to a soft point, lighter towards the tip with a darker vein.</summary>
        public static Sprite Petal => petal != null ? petal : petal = Make("grove_petal", 64, 128, PetalPx);
        /// <summary>A thorn standing on its base (bottom middle), curving a little, with a light ridge.</summary>
        public static Sprite Thorn => thorn != null ? thorn : thorn = Make("grove_thorn", 64, 96, ThornPx);

        delegate Color PxFn(float u, float v, int w, int h);

        static Sprite Make(string name, int w, int h, PxFn fn)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = fn((x + 0.5f) / w, (y + 0.5f) / h, w, h);
            tex.SetPixels32(px); tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = name;
            return sp;
        }

        static Color PetalPx(float u, float v, int w, int h)
        {
            // half width along the petal: narrow at the base, widest past the middle, rounding to a soft point
            float hw = 0.47f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(v * 0.92f + 0.04f)), 0.7f) * (0.55f + 0.45f * Mathf.SmoothStep(0, 1, v * 1.6f));
            float d = (hw - Mathf.Abs(u - 0.5f)) * w;   // texels inside the edge
            float a = Mathf.Clamp01(d / 1.5f + 0.5f) * Mathf.Clamp01((v - 0.01f) * h / 2f);
            float lum = 0.68f + 0.32f * Mathf.SmoothStep(0, 1, v);
            float vein = 0.2f * Mathf.Exp(-Mathf.Pow(Mathf.Abs(u - 0.5f) / 0.035f, 2)) * (1 - Mathf.SmoothStep(0.6f, 0.95f, v));
            float rim = 0.12f * Mathf.Clamp01(1 - d / 3f);   // a slightly lighter lip on the edge
            float l = Mathf.Clamp01(lum - vein + rim);
            return new Color(l, l, l, a);
        }

        static Color ThornPx(float u, float v, int w, int h)
        {
            float c = 0.5f + 0.1f * v * v;                     // the spine bends a little to one side
            float hw = 0.44f * Mathf.Pow(1 - v, 1.4f);
            float d = (hw - Mathf.Abs(u - c)) * w;
            float a = Mathf.Clamp01(d / 1.2f + 0.5f) * Mathf.Clamp01((1 - v) * h / 1.5f);
            float ridge = hw > 0.001f ? 1 - Mathf.Clamp01(Mathf.Abs(u - c + 0.25f * hw) / Mathf.Max(0.001f, hw)) : 0;
            float l = 0.72f + 0.28f * ridge;
            return new Color(l, l, l, a);
        }

        // ------------------------------------------------------------------ private mesh and image helpers

        /// <summary>
        /// A ribbon through points in play px: per point a width and an alpha; four vertices across, so the solid middle
        /// has a soft edge <c>soft</c> px wide inside each side. The width stays fixed in canvas pixels whatever the shape.
        /// </summary>
        public sealed class Ribbon : MaskableGraphic
        {
            [System.NonSerialized] public Vector2[] pos; [System.NonSerialized] public float[] wid; [System.NonSerialized] public float[] alpha;
            [System.NonSerialized] public int count; [System.NonSerialized] public float soft;

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                int n = count;
                if (pos == null || n < 2) return;
                var tint = color;
                for (int i = 0; i < n; i++)
                {
                    Vector2 a = pos[Mathf.Max(0, i - 1)], b = pos[Mathf.Min(n - 1, i + 1)];
                    var t = b - a;
                    if (t.sqrMagnitude < 1e-6f) t = Vector2.right;
                    t.Normalize();
                    var nrm = new Vector2(-t.y, t.x);
                    float h = wid[i] * 0.5f, s = Mathf.Min(soft, h);
                    var c = tint; c.a *= Mathf.Clamp01(alpha[i]);
                    var e = c; e.a = 0;
                    vh.AddVert(pos[i] - nrm * h, e, Vector4.zero);
                    vh.AddVert(pos[i] - nrm * (h - s), c, Vector4.zero);
                    vh.AddVert(pos[i] + nrm * (h - s), c, Vector4.zero);
                    vh.AddVert(pos[i] + nrm * h, e, Vector4.zero);
                }
                for (int i = 0; i < n - 1; i++)
                {
                    int k = i * 4, m = (i + 1) * 4;
                    for (int j = 0; j < 3; j++) { vh.AddTriangle(k + j, m + j, m + j + 1); vh.AddTriangle(k + j, m + j + 1, k + j + 1); }
                }
            }
        }

        static Ribbon NewRibbon(RectTransform parent, Material mat, int cap, float soft)
        {
            var go = new GameObject("vine", typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            Anchor(rt);
            rt.sizeDelta = new Vector2(1080, 2400);   // the play area, so nothing culls it; vertices are play px from its corner
            var rb = go.AddComponent<Ribbon>();
            rb.raycastTarget = false; rb.material = mat;
            rb.pos = new Vector2[cap]; rb.wid = new float[cap]; rb.alpha = new float[cap]; rb.count = 0; rb.soft = soft;
            return rb;
        }

        public static void Anchor(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero; rt.anchoredPosition = Vector2.zero;
        }

        /// <summary>A child image in play px (or local px) under a group, with its own pivot.</summary>
        static Image Part(RectTransform parent, Sprite sp, Vector2 pos, Vector2 size, Color col, Material mat, Vector2? pivot = null)
        {
            var go = new GameObject(sp != null ? sp.name : "part", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = pivot ?? new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.sprite = sp; img.color = col; img.material = mat; img.raycastTarget = false;
            return img;
        }
    }
}
