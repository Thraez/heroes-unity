using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The column Thorne's Gate Slam splits. It lies over the real cells: the dark behind the board with sap light in it, each cell's
    /// stone in two halves that part like the leaves of a gate, and a copy of each gem that jumps and goes in the splinters
    /// (flip-gate-split, a rigid body simulation). A blast or a prism stays lit in the open gate until the rules set it off. When the
    /// rules have taken the gems the halves slam shut under copies of the falling ones. A gem in a shell and its stone do not move.
    /// </summary>
    sealed class GateRift
    {
        sealed class Leaf { public int cell; public RectTransform left, right, gem; public CanvasGroup gemA; public bool special, burst; public float at; public Vector2 home; }
        readonly List<Leaf> leaves = new List<Leaf>(); readonly List<(RectTransform rt, int j)> fresh = new List<(RectTransform, int)>();
        FxItem item; RectTransform falling; CanvasGroup all; Image light, front; HeroesFx fx; BoardFx board; bool calm, full, slammed; int shutFrames; float age, shutAt = -1; Vector2 mid;
        const float Apart = 62;
        static readonly Color Dark = new Color(0.035f, 0.04f, 0.045f);
        public bool Alive => item != null && item.Alive;
        /// <summary>Seconds from one gem to the next.</summary>
        public float Step { get; private set; }

        public static GateRift Open(CineShot s, int col, IReadOnlyList<int> cells)
        {
            var r = new GateRift { fx = s.fx, calm = s.Calm, full = s.full, Step = s.Calm ? 0 : s.full ? 0.06f : 0.042f, mid = new Vector2(FightLayout.Col(col), FightLayout.BoardMid.y) };
            r.item = s.S.Group(FxLayer.Impact, Vector2.zero, 99, null, 0, true); r.item.go.name = "gate rift"; var root = r.item.rt; root.SetAsFirstSibling(); r.all = root.gameObject.AddComponent<CanvasGroup>();
            var g = s.G; var stone = UiArt.Cell; int n = 0;
            foreach (int j in cells) if (j >= 0 && j < FightLayout.Cells) KindsBKit.Child(root, null, HeroesFx.Cell(j), new Vector2(200, FightLayout.RowStep), Dark, FxMat.Alpha());
            r.light = KindsBKit.Child(root, FxShape.Glow, r.mid, new Vector2(150, 1180), Color.clear, FxMat.Add(0.9f));
            foreach (int j in cells)
            {
                if (j < 0 || j >= FightLayout.Cells) continue;
                var x = new Leaf { cell = j, home = HeroesFx.Cell(j), at = r.Step * n++, special = g != null && g.sg[j] != 0 };
                x.left = Half(root, stone, x.home, 0); x.right = Half(root, stone, x.home, 1); r.leaves.Add(x);
            }
            foreach (var x in r.leaves) { x.gem = r.Gem(x.cell); if (x.gem != null) { x.gem.anchoredPosition = x.home; x.gemA = x.gem.gameObject.AddComponent<CanvasGroup>(); } }
            // the new gems come in at the top edge of the board, not over the bars above it
            r.falling = KindsBKit.Child(root, null, r.mid, new Vector2(200, FightLayout.BoardHeight), Color.clear, null).rectTransform; r.falling.gameObject.AddComponent<RectMask2D>();
            r.front = KindsBKit.Child(root, FxShape.Glow, r.mid, new Vector2(330, 150), Color.clear, FxMat.Add(1.1f));
            r.item.tick = (it, q) => r.Tick(it.age); r.Tick(0); return r;
        }

        static RectTransform Half(RectTransform root, Sprite stone, Vector2 at, int side)
        {
            var img = KindsBKit.Child(root, null, at, new Vector2(194, FightLayout.RowStep - 6), Color.white, FxMat.Alpha()); if (stone != null) img.sprite = stone; else { img.sprite = FxTex.Get(FxShape.Glow); img.color = Tuning<HeroesGameTuning>.I.cellColour; }
            img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Horizontal; img.fillOrigin = side; img.fillAmount = 0.5f; return img.rectTransform;
        }

        RectTransform Gem(int j, RectTransform into = null) { var rt = fx.game != null ? fx.game.GemCopy(j, into ?? item.rt) : null; if (rt != null) rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); return rt; }

        public void End() { if (Alive) { item.go.SetActive(false); Object.Destroy(item.go); } item = null; }

        /// <summary>The rules have taken the gems.</summary>
        public void Shut(BoardFx b) { if (shutAt >= 0) return; board = b; shutAt = age; }

        void Tick(float now)
        {
            age = now; if (shutAt < 0 && age > 2.4f) Shut(fx.Board);   // the blast never came
            float close = shutAt < 0 ? -1 : age - shutAt, shutIn = calm ? 0.24f : full ? 0.26f : 0.2f, run = Step * Mathf.Max(1, leaves.Count - 1);
            all.alpha = calm ? Mathf.Clamp01(age / 0.12f) * (close < 0 ? 1 : 1 - Mathf.Clamp01(close / shutIn)) : 1;
            foreach (var x in leaves)
            {
                float t = age - x.at, open = calm ? 0 : t <= 0 ? 0 : Ease.OutBack(Mathf.Clamp01(t / 0.13f), 1.3f); if (close >= 0) open *= 1 - Ease.InCubic(Mathf.Clamp01(close / shutIn));
                Lean(x.left, x.home, -1, open); Lean(x.right, x.home, 1, open);
                if (!calm && !x.burst && t >= 0) { x.burst = true; Burst(x); }
                if (x.gem == null) continue;
                if (close >= 0) { x.gemA.alpha = 0; continue; }
                if (calm) { x.gemA.alpha = x.special ? 1 : 1 - Mathf.Clamp01((age - 0.12f) / 0.25f); continue; }
                float jump = t <= 0 ? 0 : Mathf.Clamp01(t / 0.12f);
                // a blast or a prism takes the blow and stays: it goes off by the rules, not here
                if (x.special) { x.gem.localScale = Vector3.one * (1 + 0.16f * Mathf.Sin(Mathf.PI * jump)); x.gem.anchoredPosition = x.home + new Vector2(0, 10 * Mathf.Sin(age * 50) * (t > 0 ? Mathf.Clamp01(1 - t / 0.3f) : 0)); continue; }
                x.gem.localScale = new Vector3(1 + 0.24f * jump, 1 - 0.5f * jump * jump, 1); x.gemA.alpha = 1 - Ease.InQuad(jump);
            }
            float lit = calm ? Mathf.Clamp01(age / 0.1f) * 0.5f : Mathf.Clamp01(age / Mathf.Max(0.05f, run)); if (close >= 0) lit *= 1 - Mathf.Clamp01(close / (shutIn * 0.8f));
            float breath = calm ? 1 : 0.86f + 0.14f * Mathf.Sin(age * 21); light.color = Fx.Hdr(Color.Lerp(GateSlam.Gold, GateSlam.Sap, Mathf.Clamp01(age * 3)), 0.75f * lit * breath);
            // the front of the shock runs down ahead of the splinters
            float q = run > 0 ? age / (run + Step) : 1; var top = leaves.Count > 0 ? leaves[0].home.y : mid.y; var low = leaves.Count > 0 ? leaves[leaves.Count - 1].home.y : mid.y;
            front.rectTransform.anchoredPosition = new Vector2(mid.x, Mathf.Lerp(top + 60, low - 60, Mathf.Clamp01(q))); front.color = calm ? Color.clear : Fx.Hdr(Color.Lerp(Color.white, GateSlam.Gold, 0.5f), 0.9f * (1 - Ease.Win(q, 0.85f, 1.5f)));
            if (close < 0) return;
            // the new gems lie under the picture, so copies of them fall in front of it; the cells show them a frame after the event
            if (++shutFrames == 2) foreach (var x in leaves) { var c = Gem(x.cell, falling); if (c != null) fresh.Add((c, x.cell)); }
            if (board != null) foreach (var (rt, j) in fresh) { rt.anchoredPosition = HeroesFx.Cell(j) - mid + board.Offset(j); var k = board.Scale(j); rt.localScale = new Vector3(k.x, k.y, 1); }
            if (!slammed && close >= shutIn) { slammed = true; if (!calm) FxStage.I.Shake(1, Vector2.right); }
            if (close >= shutIn + 0.04f) { item.life = 0; End(); }
        }

        static void Lean(RectTransform rt, Vector2 home, int side, float open)
        {
            rt.anchoredPosition = home + new Vector2(side * Apart * open, 0); rt.localRotation = Quaternion.Euler(0, 0, -side * 2.5f * open); rt.localScale = new Vector3(1 - 0.42f * open, 1, 1);
        }

        void Burst(Leaf x)
        {
            var it = Fx.Flip(FxLayer.Impact, GateSlam.Split, x.home, 460, full ? 0.56f : 0.42f, null, 0, 1f, 0, true); if (it != null && x.cell / 5 % 2 == 1) it.rt.localScale = new Vector3(-1, 1, 1);
            if (it == null) Fx.Emit(FxLayer.Impact, x.home, BarkPlates.Chips(5, 480));
        }
    }
}
