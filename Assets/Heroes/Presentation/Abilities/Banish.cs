using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// banish (Wren Gloamweaver, Eclipse, banished). Every gem of her own colour breaks, and that colour stops falling for
    /// pow swaps. Shatter's storyboard aimed at her colour, then Ban's line.
    /// Wind-up: Shatter's shadow crosses the board (ShatterTuning) and shells every gem of her colour as it reaches it.
    /// Shatter itself cannot be wrapped as it is: it shells the most common colour, which is often not hers, so this class
    /// drives the same pieces (ShatterSig) with her colour. The blast event of kind 5 breaks the shells (BoardLook).
    /// Impact (0.9): the boss takes Shatter's light dusk hit and the shells crack. Ban's line ("No Dusk gems for 6 swaps")
    /// is stamped over the board between its first two rows (<see cref="LineAt"/>, read from the cells), and the HUD's
    /// ban tag carries the rest from g.ban. The shells are her gem's own cut in shadow; the break leaves painted dusk
    /// smoke and shards (ShatterSig).
    /// A Lab preview breaks the shells itself after Shatter's wait and pops no number.
    /// </summary>
    public sealed class Banish : AbilityFx
    {
        public override string Kind => "banish";
        readonly List<int> targets = new List<int>();
        FxItem sweep, edge;
        static float MidY => (HeroesFx.Cell(0).y + HeroesFx.Cell(20).y) * 0.5f;

        static void Own(Game g, int c, List<int> cells)
        {
            cells.Clear();
            if (g == null || g.gems == null) return;
            for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == c) cells.Add(j);
        }

        public override void Begin(CineShot s)
        {
            var u = Tuning<ShatterTuning>.I;
            Own(s.G, s.c, targets);
            ShatterSig.Build(targets, u, s.c);
            sweep = edge = null;
            if (s.S == null) return;
            sweep = s.Own(s.S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), new Vector2(-2000, MidY + u.sweepY), u.sweepSize, Fx.Hdr(u.sweepColour, 0), FxMat.Alpha(), 9f, null, 0, true));
            edge = s.Own(s.S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), new Vector2(-2000, MidY + u.sweepY), new Vector2(u.edgeWidth, u.sweepSize.y * 0.8f), Fx.Hdr(u.edgeColour, 0), FxMat.Alpha(), 9f, null, 0, true));
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;
            var u = Tuning<ShatterTuning>.I;
            float k = s.Win(u.sweepTime.x, u.sweepTime.y);
            float x = Mathf.Lerp(HeroesFx.Cell(0).x - u.sweepOver, HeroesFx.Cell(4).x + u.sweepOver, Ease.InOutSine(k));
            float on = s.Win(u.sweepTime.x, u.sweepTime.x + 0.04f) * (1 - s.Win(u.sweepTime.y - 0.03f, u.sweepTime.y));
            if (sweep != null && sweep.Alive) { sweep.rt.anchoredPosition = new Vector2(x, MidY + u.sweepY); sweep.img.color = Fx.Hdr(u.sweepColour, u.sweepAlpha * on); }
            if (edge != null && edge.Alive) { edge.rt.anchoredPosition = new Vector2(x + u.sweepSize.x * 0.3f, MidY + u.sweepY); edge.img.color = Fx.Hdr(u.edgeColour, u.edgeAlpha * on); }
            if (k > 0) ShatterSig.Show(x);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<ShatterTuning>.I;
            int c = Mathf.Clamp(sp != null && sp.Has("from") ? sp.Int("from") : s.c, 0, 4);
            var cells = sp != null ? sp.Ints("cells") : null;
            if (cells != null && cells.Count != targets.Count) { targets.Clear(); targets.AddRange(cells); ShatterSig.Build(targets, u, c); }
            ShatterSig.Crack();

            var boss = s.Boss;
            Fx.ImpactFrame(s.shadow, boss, s.glow, s.BossTargets, 1, kit: true);
            s.S.Shake(3, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.6f);
            s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), boss, Vector2.one * u.bossGlowSize, Fx.Hdr(s.core, u.bossGlowAlpha), FxMat.Alpha(), 0.4f, (it, p) =>
                it.img.color = Fx.Hdr(s.core, u.bossGlowAlpha * (1 - Ease.InQuad(p))));
            if (u.bossShards > 0) Fx.Emit(FxLayer.Impact, boss, Fx.Shards(u.shellColour, s.core).Count(u.bossShards));

            if (s.preview || sp == null)
            {
                var list = new List<int>(targets); var board = s.fx != null ? s.fx.Board : null;
                s.S.After(u.previewBreak, () => ShatterSig.Break(board, list, null, c), true);
            }
            BanLine(s, c);
            AbilityNotes.Show(s, sp);
        }

        // Ban's line (Ban.BanLine), with the swaps from the rules' ban when it is on, else the ability's pow.
        static void BanLine(CineShot s, int c)
        {
            var nums = s.fx != null ? s.fx.Numbers : null; if (nums == null || s.S == null) return;
            var b = Tuning<BanTuning>.I; var g = s.G;
            int swaps = g != null && g.ban != null && g.ban.C == c ? g.ban.Left : s.sp != null ? (int)s.sp.Pow : 0;
            string text = "No " + Data.Cols[c].Name + " gems" + (swaps > 0 ? " for " + swaps + (swaps == 1 ? " swap" : " swaps") : "");
            var col = Color.Lerp(HeroesPalette.Glow(c), Color.white, b.lineWhite);
            s.S.After(b.lineDelay, () => nums.Stamp(text, LineAt, col, b.lineSize, b.lineLife, b.lineOutline), true);
        }

        /// <summary>
        /// Where the ban line shows: over the board, between its first and second rows, read from the board's own cells
        /// so it moves with the layout (BanTuning.lineAt is a fixed canvas point from before the board moved down).
        /// </summary>
        internal static Vector2 LineAt => new Vector2(HeroesFx.Cell(2).x, Mathf.Lerp(HeroesFx.Cell(2).y, HeroesFx.Cell(7).y, 0.7f));

        public override float ResultShotDelay => 0.5f;
    }
}
