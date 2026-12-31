using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The Sealed Vault's marks: a gold square is one of the nine that open the next lock, a blue one belongs to the hourglass that holds
    /// the door open. They belong to the square, so they do not ride a gem's fall, and each goes when it is cleared.
    /// </summary>
    public sealed partial class BoardFx
    {
        readonly FxItem[] vaultMark = new FxItem[FightLayout.MostCells]; readonly bool[] vaultSand = new bool[FightLayout.MostCells]; int vaultGot = -1;

        /// <summary>Play px of the middle of the hourglass, or of where it stood last.</summary>
        public Vector2 SandAt { get; private set; } = new Vector2(540, 900);

        void UpdateVault(Game g)
        {
            var v = g.vault; int dealt = 0; if (v == null) { if (vaultGot >= 0) { vaultGot = -1; for (int j = 0; j < vaultMark.Length; j++) { EndItem(vaultMark[j]); vaultMark[j] = null; } } return; }
            bool fresh = vaultGot != v.Got; vaultGot = v.Got; if (v.Glass.Count > 1) SandAt = HeroesFx.Cell(v.Glass[v.Glass.Count / 2]);
            for (int j = 0; j < FightLayout.Cells; j++)
            {
                bool sand = v.Glass.Contains(j), on = !g.over && (sand || v.Area.Contains(j));
                if (vaultMark[j] != null && (!on || vaultSand[j] != sand)) { EndItem(vaultMark[j]); vaultMark[j] = null; }
                if (on && (vaultMark[j] == null || !vaultMark[j].Alive)) { vaultMark[j] = VaultMark(j, sand, fresh ? Tuning<VaultTuning>.I.deal.y + Tuning<VaultTuning>.I.deal.x * dealt++ : 0); vaultSand[j] = sand; }
            }
        }

        FxItem VaultMark(int j, bool sand, float wait)
        {
            var k = Tuning<VaultTuning>.I; var col = sand ? k.sand : k.gold; var grp = S.Group(FxLayer.BoardFx, HeroesFx.Cell(j), 99999f, null, 0, true); float size = k.frame * FightLayout.CellScale;
            var glow = KidImage(grp.rt, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * size * 1.25f, FxMat.Add(1.1f));
            var art = UiArt.Get("vault-cell"); var frame = KidImage(grp.rt, art != null ? art : FxTex.Get(FxShape.Square), Vector2.zero, Vector2.one * size, FxMat.Alpha()); var shine = KidImage(grp.rt, art != null ? art : FxTex.Get(FxShape.Square), Vector2.zero, Vector2.one * size, FxMat.Silhouette(1f));
            TMPro.TextMeshProUGUI num = null;
            if (sand)
            {
                var go = new GameObject("sandN", typeof(RectTransform)); var rt = (RectTransform)go.transform; rt.SetParent(grp.rt, false); rt.anchoredPosition = k.sandAt * FightLayout.CellScale; rt.sizeDelta = new Vector2(120, 80);
                num = go.AddComponent<TMPro.TextMeshProUGUI>(); num.fontSize = k.sandText; num.fontStyle = TMPro.FontStyles.Bold; num.alignment = TMPro.TextAlignmentOptions.Center; num.raycastTarget = false; num.outlineWidth = 0.35f; num.outlineColor = new Color32(4, 18, 40, 255);
            }
            float born = HeroesFx.Now + wait;
            grp.tick = (it, p) =>
            {
                var g = fx.G; bool calm = S.feel != null && S.feel.reducedMotion, last = g != null && g.boss != null && g.boss.Timer <= 1; float t = HeroesFx.Now - born, a = Mathf.Clamp01(t / 0.18f);
                float br = calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(HeroesFx.Now * Mathf.PI * 2 * (last ? k.beat.y : k.beat.x));
                it.rt.localScale = Vector3.one * (calm ? 1 : Mathf.Lerp(1.35f, 1f, Ease.OutBack(Mathf.Clamp01(t / 0.3f), 1.4f)));
                glow.color = new Color(col.r, col.g, col.b, a * Mathf.Lerp(k.light.x, k.light.y, br));
                frame.color = new Color(1, 1, 1, a); shine.color = new Color(col.r, col.g, col.b, a * (0.55f + 0.3f * br));
                if (num != null) { var v = g != null ? g.vault : null; bool here = v != null && v.Glass.Count > 0 && v.Glass[v.Glass.Count / 2] == j; num.text = here ? "+" + v.Extra : ""; num.color = new Color(0.85f, 0.97f, 1f, a); }
            };
            return grp;
        }
    }
}
