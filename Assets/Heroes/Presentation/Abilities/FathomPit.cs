using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The hole in the board (Halda's Fathom Drop). It lies over the real cells: black water, then a copy of each flagstone and each
    /// gem, so at first nothing looks changed. The whole floor sags under the weight, holds its breath and slams through, and a crown of
    /// water stands up along the edge. The stones break off from where the eel went under outward; once the rules have
    /// dropped new gems in, copies of those fall over the closing floor until it is whole, and then all of it goes. A gem in a shell
    /// stays, and so does its stone.
    /// </summary>
    sealed class FathomPit
    {
        sealed class Stone { public int cell; public RectTransform slab, gem; public CanvasGroup slabA, gemA; public Image light, streak; public bool tide, stays; public float at, turn; public Vector2 home; }
        readonly List<Stone> stones = new List<Stone>(); readonly List<(RectTransform rt, int j)> fresh = new List<(RectTransform, int)>();
        FxItem item; CanvasGroup all; ShieldMesh water; Image lip; HeroesFx fx; BoardFx board; Vector2 mid, size; bool calm, full; int shutFrames;
        float age, giveAt = -1, shutAt = -1, crackAt = -1, drag = 0.4f, hush; bool slammed; Image core; int down, tides, rim;
        static readonly Color Back = new Color(0.055f, 0.058f, 0.105f);   // the board between its cells
        public bool Alive => item != null && item.Alive;

        public static FathomPit Open(CineShot s, IReadOnlyList<int> cells)
        {
            var p = new FathomPit { fx = s.fx, calm = s.Calm, full = s.full }; WashSig.Bounds(cells, out p.mid, out p.size);
            // over the dimmed stage, under everything else on that layer: the lamp lights the floor as it breaks
            p.item = s.S.Group(FxLayer.Impact, Vector2.zero, 99, null, 0, true); p.item.go.name = "fathom pit"; var root = p.item.rt; root.SetAsFirstSibling(); p.all = root.gameObject.AddComponent<CanvasGroup>();
            p.water = ShieldMesh.Make(root, FxMat.Alpha(), FxArt.Tex(FathomDrop.Deep)); p.water.color = Color.white; p.water.build = p.Water;
            var g = s.G; var cell = UiArt.Cell;
            foreach (int j in cells)
            {
                if (j < 0 || j >= FightLayout.Cells) continue;
                var st = new Stone { cell = j, home = HeroesFx.Cell(j), turn = Fx.Rand(-1f, 1f), stays = g != null && g.piece[j] != null && (g.piece[j].K == "shell" || g.piece[j].K == "cage") };
                st.tide = !st.stays && g != null && g.gems[j] == s.c; st.at = (st.home - p.mid).magnitude * 0.00028f + Fx.Rand(0, 0.03f);
                st.slab = KindsBKit.Child(root, null, st.home, new Vector2(200, FightLayout.RowStep), Back, FxMat.Alpha()).rectTransform; st.slabA = st.slab.gameObject.AddComponent<CanvasGroup>();
                var face = KindsBKit.Child(st.slab, null, Vector2.zero, Vector2.one * 192, Color.white, FxMat.Alpha()); if (cell != null) face.sprite = cell; else face.color = Tuning<HeroesGameTuning>.I.cellColour;
                p.stones.Add(st); if (st.tide) p.tides++;
            }
            // what the deep has swallowed glows in the middle of the hole, a step brighter with each Tide gem
            p.core = KindsBKit.Child(root, FxShape.Glow, p.mid, new Vector2(420, 210), Color.clear, FxMat.Add(1f));
            p.rim = root.childCount - 1;   // under the glow, over the stones
            var edge = FxArt.Pick("fathom-lip");
            if (edge != null) { p.lip = KindsBKit.Child(root, null, new Vector2(p.mid.x, p.mid.y + p.size.y / 2 - 26), new Vector2(p.size.x, 74), Color.clear, FxMat.Alpha()); p.lip.sprite = edge; }
            foreach (var st in p.stones)
            {
                if (st.tide)
                {
                    st.streak = KindsBKit.Child(root, FxShape.Glow, st.home, new Vector2(10, 60), Color.clear, FxMat.Add(0.9f));
                    st.light = KindsBKit.Child(root, FxShape.Glow, st.home, Vector2.one * 290, Color.clear, FxMat.Add(0.85f));
                }
                st.gem = p.Gem(st.cell); if (st.gem != null) { st.gem.anchoredPosition = st.home; st.gemA = st.gem.gameObject.AddComponent<CanvasGroup>(); }
            }
            p.item.tick = (it, q) => p.Step(it.age); p.Step(0);
            return p;
        }

        RectTransform Gem(int j)
        {
            var rt = fx.game != null ? fx.game.GemCopy(j, item.rt) : null; if (rt != null) rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            return rt;
        }

        public void End() { if (Alive) { item.go.SetActive(false); Object.Destroy(item.go); } item = null; }

        /// <summary>The eel has gone under: cracks run out from there and the stones jump.</summary>
        public void Crack(CineShot s)
        {
            if (crackAt >= 0) return;
            crackAt = age; var S = s.S; var art = FxArt.Pick("fx-crack"); var c = Color.Lerp(FathomDrop.Lamp, FathomDrop.Cold, 0.35f) * 0.6f;
            if (art != null) for (int i = 0; i < 2; i++)
            {
                float w = 760 - 200 * i;
                S.Sprite(FxLayer.Impact, art, mid, new Vector2(w, w * art.rect.height / art.rect.width), Fx.Hdr(c, 0), FxMat.Add(0.7f), 0.24f, (it, p) =>
                {
                    it.rt.localScale = Vector3.one * (calm ? 1 : Mathf.Lerp(0.35f, 1, Ease.OutCubic(Mathf.Clamp01(p * 3)))); it.img.color = Fx.Hdr(c, Ease.Win(p, 0, 0.06f) * (1 - Ease.InQuad(Ease.Win(p, 0.3f, 1))));
                }, 0, true).rt.localRotation = Quaternion.Euler(0, 0, 20 + 75 * i);
            }
            if (calm) return;
            S.Shake(2, Vector2.down);
            var d = new FxBurst { count = 12, lifeMin = 0.4f, lifeMax = 0.7f, speedMin = 200, speedMax = 620, sizeMin = 16, sizeMax = 40, angle = 90, arc = 160, radius = 40, gravity = 1700, spin = 300, additive = false, real = true }.Cols(new Color(0.42f, 0.5f, 0.6f), new Color(0.22f, 0.27f, 0.36f)).Art("fx-dust", 1f);
            Fx.Emit(FxLayer.Impact, mid, s.Ruled(d));
        }

        /// <summary>The floor goes. The Tide gems are down in <paramref name="wait"/> seconds; returns how many there are.</summary>
        public int Give(float wait) { if (giveAt < 0) giveAt = age; hush = calm ? 0 : full ? 0.09f : 0.05f; drag = Mathf.Max(0.12f, wait - 0.04f - hush); int n = 0; foreach (var st in stones) if (st.tide) n++; return n; }

        /// <summary>The rules have taken the gems: the stones come up again.</summary>
        public void Shut(BoardFx b) { if (shutAt >= 0) return; if (giveAt < 0) giveAt = age - 1; board = b; shutAt = age; }

        // the floor hits the water: the one heavy beat on the board
        void Slam()
        {
            slammed = true; if (calm) return;
            var S = FxStage.I; S.Shake(full ? 4 : 3, Vector2.down); Vector2 foot = mid - new Vector2(0, size.y * 0.46f); float k = tides / 10f;
            // it rises along the edge of the hole, over the stones and under the gems, so the Tide gems are seen going round inside it;
            // it stands only as high as the row above and is gone in half a second, so the gems over the hole stay readable
            var crown = Fx.Flip(FxLayer.Impact, FathomDrop.Crown, foot, size.x * 1.55f, ElementFx.Life(0.56f), Color.white, 0, 1, 0, true, (it, g, p) => it.rt.localScale = new Vector3(1, Mathf.Lerp(0.55f, 0.68f, k), 1));
            if (crown != null) { crown.rt.pivot = new Vector2(0.5f, 0.12f); crown.rt.SetParent(item.rt, false); crown.rt.SetSiblingIndex(rim); }
            var rock = new FxBurst { count = ElementFx.Bits(16), lifeMin = 0.4f, lifeMax = 0.75f, speedMin = 420, speedMax = 980, sizeMin = 18, sizeMax = 52, angle = 90, arc = 110, radius = 260, gravity = 2600, spin = 420, additive = false, real = true }.Cols(new Color(0.5f, 0.58f, 0.7f), new Color(0.24f, 0.29f, 0.4f)).Art("fx-dust", 1f);
            Fx.Emit(FxLayer.Impact, mid, rock);
            var drops = new FxBurst { count = ElementFx.Bits(20 + 2 * tides), lifeMin = 0.4f, lifeMax = 0.75f, speedMin = 500, speedMax = 1250, sizeMin = 14, sizeMax = 40, angle = 90, arc = 90, radius = 320, gravity = 2800, upright = true, additive = false, real = true }.Cols(new Color(0.85f, 0.98f, 1f), new Color(0.3f, 0.6f, 0.72f)).Art("tide-drop", 1f);
            Fx.Emit(FxLayer.Impact, mid, drops);
        }

        // round the middle and in; the hole is seen at a slant, so the way round is a flat oval
        Vector2 Spiral(Vector2 home, float k, float turns)
        {
            var o = home - mid; o.y *= 2.2f; float w = turns * 2 * Mathf.PI * k, r = 1 - Ease.InQuad(k); var q = new Vector2(o.x * Mathf.Cos(w) - o.y * Mathf.Sin(w), o.x * Mathf.Sin(w) + o.y * Mathf.Cos(w)) * r; q.y /= 2.2f;
            return mid + new Vector2(0, -16 * k) + q;
        }

        static float Along(float q) => Mathf.Lerp(q, Ease.InQuad(q), 0.5f);

        void Step(float now)
        {
            age = now; all.alpha = Mathf.Clamp01(age / 0.06f); water.SetVerticesDirty(); if (giveAt >= 0 && shutAt < 0 && age - giveAt > 2.6f) Shut(fx.Board);   // the blast never came
            // t runs from the slam; before it the floor sags in one piece and holds still
            float t = giveAt < 0 ? -1 : age - giveAt - hush, close = shutAt < 0 ? -1 : age - shutAt, shutIn = calm ? 0.25f : full ? 0.3f : 0.26f;
            if (giveAt >= 0 && t >= 0 && !slammed && close < 0) Slam();
            float sag = calm || giveAt < 0 || slammed ? 0 : 20 * Ease.OutCubic(Mathf.Clamp01((age - giveAt) / Mathf.Max(0.01f, hush * 0.6f))); down = 0;
            foreach (var st in stones)
            {
                if (st.stays) { if (st.gem != null && close >= 0) st.gem.gameObject.SetActive(false); continue; }
                if (close >= 0) Up(st, Mathf.Clamp01((close - st.at * 0.5f) / (shutIn * 0.72f)));
                else Down(st, t < 0 ? 0 : Mathf.Clamp01((t - st.at * 0.6f) / (calm ? 0.14f : full ? 0.4f : 0.3f)), crackAt < 0 || calm ? 0 : Mathf.Clamp01((age - crackAt - st.at * 0.5f) / 0.08f));
                if (sag > 0) { st.slab.anchoredPosition -= new Vector2(0, sag); st.slab.localScale *= 0.985f; }
                if (st.gem == null) continue;
                if (close >= 0) { st.gemA.alpha *= 0.7f; if (st.tide) st.light.color = st.streak.color = Color.clear; }
                else { if (st.tide) Drag(st, t); else Sink(st, t); if (sag > 0) st.gem.anchoredPosition -= new Vector2(0, sag); }
            }
            float glow = close >= 0 ? 1 - Mathf.Clamp01(close / 0.12f) : t < 0 ? 0 : 1 - Ease.Win(t, drag + 0.04f, drag + 0.24f);
            core.color = Fx.Hdr(Color.Lerp(FathomDrop.Cold, Color.white, 0.4f * down / 10f), (down > 0 ? 0.3f + 0.09f * down : 0) * glow); core.rectTransform.sizeDelta = new Vector2(320, 150) * (1 + 0.11f * down);
            if (lip != null) lip.color = new Color(1, 1, 1, t < 0 ? 0 : Mathf.Clamp01((t - 0.03f) / 0.1f) * (close < 0 ? 1 : 1 - Mathf.Clamp01(close / (shutIn * 0.6f))));
            if (close < 0) return;
            // the new gems lie under the picture, so copies of them fall in front of it; the cells show them a frame after the event
            if (++shutFrames == 2) foreach (var st in stones) { var c = st.stays ? null : Gem(st.cell); if (c != null) fresh.Add((c, st.cell)); }
            if (board != null) foreach (var (rt, j) in fresh) { rt.anchoredPosition = HeroesFx.Cell(j) + board.Offset(j); var s = board.Scale(j); rt.localScale = new Vector3(s.x, s.y, 1); }
            if (close >= shutIn + 0.04f) { if (!calm) FxStage.I.Shake(1, Vector2.up); item.life = 0; End(); }
        }

        // back up out of the dark, a little too high, and home
        void Up(Stone st, float c)
        {
            st.slab.anchoredPosition = st.home; st.slabA.alpha = Mathf.Clamp01(c * 1.6f);
            st.slab.localRotation = Quaternion.Euler(0, 0, calm ? 0 : st.turn * 10 * (1 - c)); st.slab.localScale = Vector3.one * (calm ? 1 : Mathf.LerpUnclamped(0.55f, 1, Ease.OutBack(c, 1.4f)));
        }

        void Down(Stone st, float k, float jolt)
        {
            if (calm) { st.slabA.alpha = 1 - k; return; }
            st.slab.anchoredPosition = Vector2.Lerp(st.home, Spiral(st.home, k, 0.16f), 0.75f * Ease.InQuad(k)) + new Vector2(0, jolt * (1 - k) * 7 * st.turn); st.slabA.alpha = 1 - Ease.Win(k, 0.4f, 0.95f);
            st.slab.localRotation = Quaternion.Euler(k * 38 * Mathf.Sign(st.turn), 0, st.turn * (3 * jolt + 46 * k * k)); st.slab.localScale = Vector3.one * Mathf.Lerp(1 - 0.03f * jolt, 0.3f, Ease.InQuad(k));
        }

        // a Tide gem: first its light, then the pull, and a streak of light on the water behind it
        void Drag(Stone st, float t)
        {
            float lit = crackAt < 0 ? 0 : Mathf.Clamp01((age - crackAt - st.at * 0.6f) / 0.12f), q = t < 0 ? 0 : Mathf.Clamp01((t - st.at * 0.7f) / Mathf.Max(0.1f, drag - st.at * 0.7f));
            if (q >= 0.94f) down++;
            var p = calm ? st.home : Spiral(st.home, Along(q), 0.42f); st.gem.anchoredPosition = p; st.gemA.alpha = 1 - Ease.Win(q, calm ? 0.3f : 0.86f, 1);
            st.gem.localScale = Vector3.one * (calm ? 1 : Mathf.Lerp(1, 0.16f, Ease.InQuad(q)) * (1 + 0.06f * lit * (1 - q))); st.gem.localRotation = Quaternion.Euler(0, 0, calm ? 0 : 200 * q * q);
            st.light.rectTransform.anchoredPosition = p; st.light.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(300, 120, q); st.light.color = Fx.Hdr(Color.Lerp(FathomDrop.Cold, Color.white, 0.6f * q), 0.85f * lit * (1 - Ease.Win(q, 0.92f, 1)));
            if (calm) return;
            var tail = Spiral(st.home, Mathf.Max(0, Along(q) - 0.2f), 0.42f) - p; float len = tail.magnitude; var sr = st.streak.rectTransform; sr.sizeDelta = new Vector2(len * 1.7f, Mathf.Lerp(90, 30, q)); sr.anchoredPosition = p + tail * 0.5f;
            if (len > 1) sr.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-tail.y, -tail.x) * Mathf.Rad2Deg);
            st.streak.color = Fx.Hdr(FathomDrop.Cold, len > 6 ? 0.8f * (1 - Ease.Win(q, 0.94f, 1)) : 0);
        }

        // any other gem: the stone falls away under it, it floats a moment, and goes under
        void Sink(Stone st, float t)
        {
            float q = t < 0 ? 0 : Mathf.Clamp01((t - st.at - 0.05f) / (calm ? 0.34f : full ? 0.72f : 0.5f)); st.gemA.alpha = 1 - Mathf.Lerp(q, Ease.InQuad(q), 0.35f); if (calm) return;
            st.gem.anchoredPosition = Vector2.Lerp(st.home, Spiral(st.home, q, 0.2f), 0.85f); st.gem.localScale = Vector3.one * Mathf.Lerp(1, 0.34f, Along(q)); st.gem.localRotation = Quaternion.Euler(0, 0, st.turn * 60 * q);
        }

        void Water(VertexHelper vh)
        {
            if (giveAt < 0 && crackAt < 0) return;
            var sheet = FxArt.Flip(FathomDrop.Deep); float f = calm ? 0 : age * 11; int n = Mathf.FloorToInt(f);
            Quad(vh, sheet.Uv(n % sheet.frames), 1); if (f > n) Quad(vh, sheet.Uv((n + 1) % sheet.frames), f - n);
        }

        void Quad(VertexHelper vh, Rect uv, float alpha)
        {
            Vector2 lo = mid - size / 2, hi = mid + size / 2; var c = new Color(1, 1, 1, alpha); int v = vh.currentVertCount; float x = uv.width * 0.004f, y = uv.height * 0.01f;
            vh.AddVert(new Vector3(lo.x, lo.y), c, new Vector2(uv.xMin + x, uv.yMin + y)); vh.AddVert(new Vector3(lo.x, hi.y), c, new Vector2(uv.xMin + x, uv.yMax - y));
            vh.AddVert(new Vector3(hi.x, hi.y), c, new Vector2(uv.xMax - x, uv.yMax - y)); vh.AddVert(new Vector3(hi.x, lo.y), c, new Vector2(uv.xMax - x, uv.yMin + y));
            vh.AddTriangle(v, v + 1, v + 2); vh.AddTriangle(v, v + 2, v + 3);
        }
    }
}
