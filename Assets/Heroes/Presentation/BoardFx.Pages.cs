using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Lab 'names' (docs/dusk-boss.md): the torn pages on the board. A plain drawing in code until the paper bird has its own art: a paper frame round
    /// the square, and on its corner the gem the page wants. The page belongs to the square, so it does not ride a gem's fall.</summary>
    public sealed partial class BoardFx
    {
        static readonly Color Paper = new Color(0.97f, 0.92f, 0.78f), PageInk = new Color(0.10f, 0.05f, 0.17f);
        readonly FxItem[] pageMark = new FxItem[25];

        void UpdatePages(Game g)
        {
            for (int j = 0; j < 25; j++)
            {
                int c = Rules.PageWants(g, j);
                if (c >= 0 && (pageMark[j] == null || !pageMark[j].Alive)) pageMark[j] = PageMark(j, c);
                else if (c < 0 && pageMark[j] != null) { EndItem(pageMark[j]); pageMark[j] = null; }
            }
        }

        FxItem PageMark(int j, int c)
        {
            const float Size = 174, Width = 15, Edge = 4, Badge = 78, Over = 26; var corner = new Vector2(62, 62);
            var grp = S.Group(FxLayer.BoardFx, HeroesFx.Cell(j), 99999f, null, 0, true); var sq = FxTex.Get(FxShape.Square); float h = Size * 0.5f, lean = j % 2 == 0 ? -2.5f : 2.5f;
            var paper = new List<UnityEngine.UI.Image>(); var ink = new List<UnityEngine.UI.Image>();
            for (int layer = 0; layer < 2; layer++)
            {
                float w = layer == 0 ? Width + 2 * Edge : Width; var list = layer == 0 ? ink : paper;
                list.Add(KidImage(grp.rt, sq, new Vector2(0, h), new Vector2(Size + w + Over, w), FxMat.Alpha())); list.Add(KidImage(grp.rt, sq, new Vector2(0, -h), new Vector2(Size + w + Over, w), FxMat.Alpha()));
                list.Add(KidImage(grp.rt, sq, new Vector2(-h, 0), new Vector2(w, Size - w + Over), FxMat.Alpha())); list.Add(KidImage(grp.rt, sq, new Vector2(h, 0), new Vector2(w, Size - w + Over), FxMat.Alpha()));
            }
            var rim = KidImage(grp.rt, FxTex.Get(FxShape.Dot), corner, Vector2.one * (Badge + 26), FxMat.Alpha());
            var back = KidImage(grp.rt, FxTex.Get(FxShape.Dot), corner, Vector2.one * (Badge + 14), FxMat.Alpha());
            var gem = KidImage(grp.rt, BoardLook.Gem(c, 0), corner, Vector2.one * Badge, FxMat.Alpha());
            float born = HeroesFx.Now;
            grp.tick = (it, p) =>
            {
                bool calm = ReducedMotion, last = fx.G != null && fx.G.boss != null && fx.G.boss.Timer <= 1; float t = HeroesFx.Now - born, a = Mathf.Clamp01(t / 0.2f), q = Ease.OutCubic(Mathf.Clamp01(t / 0.4f));
                float beat = calm ? 0 : Mathf.Sin(t * (last ? 9 : 3.5f));
                it.rt.anchoredPosition = HeroesFx.Cell(j) + (calm ? Vector2.zero : new Vector2(0, 90 * (1 - q)));   // it flutters down onto the square
                it.rt.localRotation = Quaternion.Euler(0, 0, calm ? 0 : lean + 25 * (1 - q)); it.rt.localScale = Vector3.one * (calm ? 1 : Mathf.Lerp(1.4f, 1, q));
                foreach (var l in paper) l.color = new Color(Paper.r, Paper.g, Paper.b, a); foreach (var l in ink) l.color = new Color(PageInk.r, PageInk.g, PageInk.b, 0.9f * a);
                rim.color = new Color(Paper.r, Paper.g, Paper.b, a); back.color = new Color(PageInk.r, PageInk.g, PageInk.b, a); gem.color = new Color(1, 1, 1, a);
                gem.rectTransform.localScale = Vector3.one * (1 + (last ? 0.10f : 0.05f) * beat);
            };
            return grp;
        }

        /// <summary>The right gem came: the page folds up and flies to the boss, and its hero's card lights up.</summary>
        public void PageBack(int j, int slot)
        {
            var g = fx.G; if (g == null || S == null || j < 0 || slot < 0 || slot >= g.team.Length) return; int c = g.team[slot].C; var from = HeroesFx.Cell(j); var to = HeroesFx.BossHome; bool calm = ReducedMotion;
            Fx.ArtRing(FxLayer.Impact, from, HeroesPalette.Glow(c), 60, 210, 0.35f, 1.1f); fx.CardGlow(slot, 0.6f);
            S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Square), from, new Vector2(120, 120), Paper, FxMat.Alpha(), 0.5f, (it, p) =>
            {
                float q = Ease.InQuad(p); it.rt.anchoredPosition = calm ? from : Vector2.Lerp(from, to, q) + new Vector2(70 * Mathf.Sin(p * Mathf.PI), 0);
                it.rt.localRotation = Quaternion.Euler(0, 0, calm ? 0 : 200 * p); it.rt.localScale = new Vector3(Mathf.Lerp(1, 0.35f, p), Mathf.Lerp(0.8f, 0.2f, p), 1); it.img.color = new Color(Paper.r, Paper.g, Paper.b, p < 0.8f ? 1 : (1 - p) * 5);
            }, 0, true);
            if (calm) return; var b = Fx.Sparks(HeroesPalette.Glow(c), Paper).Count(10); b.Settle(4); Fx.Emit(FxLayer.Impact, from, b);
        }
    }
}
