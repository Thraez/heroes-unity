using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// shatter (Wren Gloamweaver, Eclipse, shattered). Every gem of the most common colour breaks.
    /// Wind-up: as the band shuts (0.62 to 0.88) a tall shadow with a thin dusk edge crosses the board from left to
    /// right, and each gem of the doomed colour goes dark as the shadow reaches it: a dark shell closes over it with a
    /// dim dusk rim. The other gems come out of the shadow as they were, so the player can count what is about to go.
    /// Impact (0.9): the boss takes a light dusk hit and pale cracks run across every shell.
    /// Result: the rules take the gems in their next resolve step (a blast event of kind 5, a moment after the
    /// cutscene). Then every shell bursts at once: the gem pops in its own colour, dark pieces fly, one dusk ring opens
    /// from the middle of them, and the board drops. ShatterSig holds the shells between the two.
    /// No text is covered: everything here is on board cells and on the boss.
    /// </summary>
    public sealed class Shatter : AbilityFx
    {
        public override string Kind => "shatter";
        readonly List<int> targets = new List<int>();
        int colour = -1;
        FxItem sweep, edge;
        // the middle of the board, from the cells (FightLayout), so the shadow follows the board
        static float MidY => (HeroesFx.Cell(0).y + HeroesFx.Cell(20).y) * 0.5f;

        public override void Begin(CineShot s)
        {
            var u = Tuning<ShatterTuning>.I;
            colour = ShatterSig.Predict(s.G, targets);
            ShatterSig.Build(targets, u, colour);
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
            float xFrom = HeroesFx.Cell(0).x - u.sweepOver, xTo = HeroesFx.Cell(4).x + u.sweepOver;
            float x = Mathf.Lerp(xFrom, xTo, Ease.InOutSine(k));
            float on = s.Win(u.sweepTime.x, u.sweepTime.x + 0.04f) * (1 - s.Win(u.sweepTime.y - 0.03f, u.sweepTime.y));
            if (sweep != null && sweep.Alive) { sweep.rt.anchoredPosition = new Vector2(x, MidY + u.sweepY); sweep.img.color = Fx.Hdr(u.sweepColour, u.sweepAlpha * on); }
            if (edge != null && edge.Alive) { edge.rt.anchoredPosition = new Vector2(x + u.sweepSize.x * 0.3f, MidY + u.sweepY); edge.img.color = Fx.Hdr(u.edgeColour, u.edgeAlpha * on); }
            // a gem goes dark when the middle of the shadow reaches it
            if (k > 0) ShatterSig.Show(x);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<ShatterTuning>.I;
            // the cells the rules marked (the scan from the wind-up is the fallback for a Lab preview)
            var cells = sp != null ? sp.Ints("cells") : null;
            if (cells != null && sp.Has("from") && (sp.Int("from") != colour || cells.Count != targets.Count))
            {
                // the board changed under the wind-up (another cast landed first): shell what the rules really picked
                colour = sp.Int("from"); targets.Clear(); foreach (int j in cells) targets.Add(j);
                ShatterSig.Build(targets, u, colour);
            }
            ShatterSig.Crack();

            var boss = s.Boss;
            Fx.ImpactFrame(s.shadow, boss, s.glow, s.BossTargets, 1, kit: true);
            s.S.Shake(3, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.6f);
            s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), boss, Vector2.one * u.bossGlowSize, Fx.Hdr(s.core, u.bossGlowAlpha), FxMat.Alpha(), 0.4f, (it, p) =>
                it.img.color = Fx.Hdr(s.core, u.bossGlowAlpha * (1 - Ease.InQuad(p))));
            if (u.bossShards > 0) Fx.Emit(FxLayer.Impact, boss, Fx.Shards(u.shellColour, s.core).Count(u.bossShards));

            // a preview has no rules behind it, so nothing will take the gems: break the shells here after the same wait
            if (s.preview || sp == null)
            {
                var list = new List<int>(targets); int k = Mathf.Clamp(colour, 0, 4);
                var board = s.fx != null ? s.fx.Board : null;
                s.S.After(u.previewBreak, () => ShatterSig.Break(board, list, null, k), true);
            }
        }

        public override float ResultShotDelay => 0.5f;
    }
}
