using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>The Last Folio's torn pages on the board (docs/dusk-boss.md): a painted paper frame round the square, and in a ring on its corner the gem the
    /// page wants. The page belongs to the square, so it does not ride a gem's fall. Given back it folds into a bird that flies to its hero; not given back it tears.</summary>
    public sealed partial class BoardFx
    {
        static readonly Color Paper = new Color(0.97f, 0.92f, 0.78f);
        readonly FxItem[] pageMark = new FxItem[FightLayout.MostCells]; readonly bool[] pageHome = new bool[FightLayout.MostCells];

        /// <summary>A new fight: the old pages are gone already (Fx.Clear), so none of them tears on its board.</summary>
        void ResetPages() { System.Array.Clear(pageMark, 0, pageMark.Length); System.Array.Clear(pageHome, 0, pageHome.Length); }

        void UpdatePages(Game g)
        {
            for (int j = 0; j < FightLayout.Cells; j++)
            {
                int c = Rules.PageWants(g, j);
                if (c >= 0 && (pageMark[j] == null || !pageMark[j].Alive)) pageMark[j] = PageMark(j, c);
                else if (c < 0 && pageMark[j] != null) { EndItem(pageMark[j]); pageMark[j] = null; if (!pageHome[j]) Fx.Flip(FxLayer.BoardFx, "flip-page-tear", HeroesFx.Cell(j), PageSize * FightLayout.CellScale, 0, null, 0, 1f); }
                if (c >= 0) pageHome[j] = false;
            }
        }

        FxItem PageMark(int j, int c)
        {
            const float Badge = 74; var corner = new Vector2(60, 60);
            var grp = S.Group(FxLayer.BoardFx, HeroesFx.Cell(j), 99999f, null, 0, true); float lean = j % 2 == 0 ? -2.5f : 2.5f;
            var frame = FxArt.Pick("fx-page-frame"); var hoop = FxArt.Pick("fx-page-ring");
            var paper = KidImage(grp.rt, frame != null ? frame : FxTex.Get(FxShape.Ring), Vector2.zero, Vector2.one * PageSize, FxMat.Alpha());
            var rim = KidImage(grp.rt, hoop != null ? hoop : FxTex.Get(FxShape.Ring), corner, Vector2.one * (Badge + 44), FxMat.Alpha());
            var gem = KidImage(grp.rt, BoardLook.Gem(c, 0), corner, Vector2.one * Badge, FxMat.Alpha());
            float born = HeroesFx.Now;
            grp.tick = (it, p) =>
            {
                bool calm = ReducedMotion, last = fx.G != null && fx.G.boss != null && fx.G.boss.Timer <= 1; float t = HeroesFx.Now - born, a = Mathf.Clamp01(t / 0.2f), q = Ease.OutCubic(Mathf.Clamp01(t / 0.4f));
                float beat = calm ? 0 : Mathf.Sin(t * (last ? 9 : 3.5f));
                it.rt.anchoredPosition = HeroesFx.Cell(j) + (calm ? Vector2.zero : new Vector2(0, 90 * (1 - q)));   // it flutters down onto the square
                it.rt.localRotation = Quaternion.Euler(0, 0, calm ? 0 : lean + 25 * (1 - q)); it.rt.localScale = Vector3.one * FightLayout.CellScale * (calm ? 1 : Mathf.Lerp(1.4f, 1, q));
                paper.color = rim.color = new Color(1, 1, 1, a); gem.color = new Color(1, 1, 1, a);
                gem.rectTransform.localScale = Vector3.one * (1 + (last ? 0.10f : 0.05f) * beat);
            };
            return grp;
        }

        const float PageSize = 206;

        /// <summary>The right gem came: the page folds into a paper bird and flies home to its hero, whose card lights up as it lands.</summary>
        public void PageBack(int j, int slot)
        {
            var g = fx.G; if (g == null || S == null || j < 0 || slot < 0 || slot >= g.team.Length) return; var who = g.team[slot]; int c = who.C; var from = HeroesFx.Cell(j); float scale = FightLayout.CellScale; bool calm = ReducedMotion; const float Folds = 0.42f, Flies = 0.4f; pageHome[j] = true;
            Fx.ArtRing(FxLayer.Impact, from, HeroesPalette.Glow(c), 60, 210, 0.35f, 1.1f);
            S.After(calm ? 0 : Folds + Flies, () => { if (who.Hp <= 0 || !ReferenceEquals(fx.G, g)) return; fx.CardGlow(who.Slot, 0.6f); Fx.Glow(FxLayer.Impact, HeroesFx.Card(who.Slot), HeroesPalette.Glow(c), 300, 0.3f, 2.2f); }, true);
            Fx.Flip(FxLayer.Travel, "flip-page-fold", from, PageSize, Folds + Flies, null, 0, 1f, 0, true, (it, g2, p) =>
            {
                if (calm) return; float q = Mathf.Clamp01((it.age - Folds) / Flies), e = Ease.InQuad(q);
                // the hero may trade places before the bird is there; with nobody standing to fly to, it rises off the board and is gone
                bool home = who.Hp > 0; var to = home ? HeroesFx.Card(who.Slot) : from + new Vector2(0, 260); if (!home) g2.color = new Color(1, 1, 1, 1 - q);
                it.rt.anchoredPosition = Vector2.Lerp(from, to, e) + new Vector2((to.x < 540 ? 70 : -70) * Mathf.Sin(q * Mathf.PI), 0);
                it.rt.localScale = Vector3.one * (Mathf.Lerp(scale, 1, q) + 0.5f * Mathf.Sin(p * Mathf.PI));   // the bird is small in its cell, so it comes a little nearer as it leaves the board
            });
            if (calm) return; var b = Fx.Sparks(HeroesPalette.Glow(c), Paper).Count(10); b.Settle(4); Fx.Emit(FxLayer.Impact, from, b);
        }
    }
}
