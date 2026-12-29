using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// A swap held under the finger (setting "Show what a swap does"): the two gems slide over to each other's cells and wait
    /// there, and the gems that would match glow. A swap the rules would refuse only leans. Letting go plays the rest of the
    /// slide; pulling back slides them home. Display only: the rules hear nothing until the finger lifts.
    /// </summary>
    public sealed partial class BoardFx
    {
        int aimA = -1, aimB = -1; float aimK, aimTo;
        readonly List<FxItem> aimGlow = new List<FxItem>();

        /// <summary>Holds a swap of cells a and b. Lights the cells given, as the board stands after the swap.</summary>
        public void Aim(int a, int b, bool works, IReadOnlyList<int> lit)
        {
            Busy(); ClearAimGlow();
            if (a != aimA || b != aimB) { aimK = 0; aimA = a; aimB = b; }
            aimTo = works ? 1 : Tuning<BoardFxTuning>.I.aimLean;
            if (!works || lit == null || S == null || fx.G == null) return;
            var g = fx.G; var tk = Tuning<BoardFxTuning>.I;
            foreach (int cell in lit)
            {
                int j = cell == a ? b : cell == b ? a : cell, c = g.gems[j];   // the gem that will stand there
                var sp = c >= 0 && c < 5 ? BoardLook.Gem(c, g.sg[j]) : null; if (sp == null) continue;
                var col = Color.Lerp(HeroesPalette.Glow(c), Color.white, tk.hintWhite); float born = HeroesFx.Now;
                aimGlow.Add(S.Sprite(FxLayer.BoardFx, sp, HeroesFx.Cell(j), Vector2.one * tk.hintSize, Fx.Hdr(col, 0), FxMat.Silhouette(tk.hintBright, true), 99999f, (q, p) =>
                {
                    var sc = Scale(j); q.rt.localScale = new Vector3(sc.x, sc.y, 1);
                    q.rt.anchoredPosition = HeroesFx.Cell(j) + Offset(j);
                    float t = HeroesFx.Now - born, beat = ReducedMotion ? 1 : 0.75f + 0.25f * Mathf.Cos(t * Mathf.PI * 2 * tk.aimPulse);
                    q.img.color = Fx.Hdr(col, tk.aimGlow * Mathf.Clamp01(t / 0.1f) * beat);
                }, 0, true));
            }
        }

        /// <summary>Setting "Landing preview": the gems the first match lets fall glide, faint, from where they are to where they will
        /// lie, each over a dark square that dims the gem there now. Cells that only new gems will fill stay as they are.</summary>
        public void AimLandings(IReadOnlyList<SwapWorth.Landing> lands, System.Func<int, GameObject> face)
        {
            if (lands == null || S == null) return; var tk = Tuning<BoardFxTuning>.I;
            foreach (var l in lands)
            {
                Vector2 a = HeroesFx.Cell(l.From), b = HeroesFx.Cell(l.To); float born = HeroesFx.Now;
                var dim = S.Group(FxLayer.BoardFx, b, 99999f, null, 0, true);
                var sq = KidImage(dim.rt, UiKit.Rounded(24), Vector2.zero, Vector2.one * tk.landDimSize, null); sq.type = UnityEngine.UI.Image.Type.Sliced;
                dim.tick = (q, p) => sq.color = new Color(0.03f, 0.04f, 0.08f, tk.landDim * Mathf.Clamp01((HeroesFx.Now - born - tk.landDelay) / Mathf.Max(0.01f, tk.landTime)));
                aimGlow.Add(dim);
            }
            foreach (var l in lands)
            {
                Vector2 a = HeroesFx.Cell(l.From), b = HeroesFx.Cell(l.To); float born = HeroesFx.Now;
                var grp = S.Group(FxLayer.BoardFx, a, 99999f, null, 0, true); var cg = grp.go.AddComponent<CanvasGroup>(); cg.alpha = 0; cg.blocksRaycasts = false;
                var from = l.Slot >= 0 && face != null ? face(l.Slot) : null;
                if (from != null)
                {
                    var copy = Object.Instantiate(from, grp.rt); var rt = (RectTransform)copy.transform;
                    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = Vector2.zero; rt.localScale = Vector3.one; rt.localRotation = Quaternion.identity;
                }
                else
                {
                    var sp = l.C >= 0 && l.C < 5 ? BoardLook.Gem(l.C, l.Sg) : null; if (sp == null) { EndItem(grp); continue; }
                    KidImage(grp.rt, sp, Vector2.zero, Vector2.one * tk.hintSize, null).color = Color.white;
                }
                grp.tick = (q, p) =>
                {
                    float t = HeroesFx.Now - born - tk.landDelay, k = ReducedMotion ? 1 : Ease.InOutSine(Mathf.Clamp01(t / Mathf.Max(0.01f, tk.landTime)));
                    cg.alpha = (l.New ? 1 : tk.landAlpha) * Mathf.Clamp01(t / 0.1f); q.rt.anchoredPosition = Vector2.Lerp(a, b, k); q.rt.localScale = Vector3.one * (l.New ? (ReducedMotion ? tk.landNew.x : tk.landNew.x + tk.landNew.y * Mathf.Sin(HeroesFx.Now * tk.landNew.z)) : tk.landScale);
                };
                aimGlow.Add(grp);
            }
        }
        /// <summary>Things drawn for a held swap: glows, and the landing preview's squares and gems (read by tests).</summary>
        public int AimDrawn => aimGlow.Count;

        /// <summary>The cell whose tile would cover the gem sliding into it (cells draw in order), or -1.</summary>
        public int AimUnder => aimA < 0 ? SlideUnder() : Mathf.Max(aimA, aimB);

        /// <summary>The finger pulled back or the swap is done: the gems slide home.</summary>
        public void AimEnd() { aimTo = 0; ClearAimGlow(); }

        /// <summary>How far a held swap of these two has slid, 0 to 1; the aim is over after this.</summary>
        float TakeAim(int a, int b)
        {
            float k = (a == aimA && b == aimB) || (a == aimB && b == aimA) ? aimK : 0;
            ResetAim(); return k;
        }

        void ResetAim() { aimA = aimB = -1; aimK = aimTo = 0; ClearAimGlow(); }
        void ClearAimGlow() { foreach (var it in aimGlow) EndItem(it); aimGlow.Clear(); }

        void AimTick(float dt)
        {
            if (aimA < 0) return;
            aimK = Mathf.MoveTowards(aimK, aimTo, dt / Mathf.Max(0.01f, Tuning<BoardFxTuning>.I.aimTime));
            if (aimTo <= 0 && aimK <= 0) ResetAim();
        }

        Vector2 AimOffset(int j)
        {
            if (aimA < 0 || (j != aimA && j != aimB)) return Vector2.zero;
            int o = j == aimA ? aimB : aimA; float k = aimK * aimK * (3 - 2 * aimK);
            return (HeroesFx.Cell(o) - HeroesFx.Cell(j)) * k;
        }
    }
}
