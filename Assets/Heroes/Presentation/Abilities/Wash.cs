using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// wash (Mirel Tidecall, Undertow, washed). A wave washes away the bottom rows.
    /// Wind-up: as the band shuts (0.55 to 0.88) water rises over the rows about to go, with a bright surface line that
    /// bobs, so the player sees which gems will wash away and what will drop. At the release Mirel throws a spray of
    /// drops from her hands (her body centre on the stage).
    /// Impact (0.9): a light tide hit on the boss.
    /// Result: the rules take the gems in their next resolve step (a blast event of kind 6). Then the water drains into a
    /// wave that runs across those rows left to right; each gem pops as the front reaches it and throws water forward,
    /// and the rows above drop. WashSig holds the water between the two. No text is covered: board cells and the boss.
    /// </summary>
    public sealed class Wash : AbilityFx
    {
        public override string Kind => "wash";
        List<int> cells = new List<int>();

        public override void Begin(CineShot s)
        {
            var u = Tuning<WashTuning>.I;
            int rows = s.sp != null ? Mathf.Clamp((int)s.sp.Pow, 1, s.G != null ? s.G.GR : 5) : 2;
            cells = WashSig.Rows(rows, s.G != null ? s.G.GR : 5);
            WashSig.Raise(cells, () => s.impacted ? 1 : s.Win(u.riseTime.x, u.riseTime.y), u);
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;
            var u = Tuning<WashTuning>.I;
            if (s.At(0.62f, "release") && u.dropCount > 0)
            {
                var d = new FxBurst { count = u.dropCount, lifeMin = 0.35f, lifeMax = 0.6f, speedMin = u.dropSpeedMin, speedMax = u.dropSpeedMax, sizeMin = u.dropSizeMin, sizeMax = u.dropSizeMax, angle = -90, arc = 120, gravity = 1400, shape = FxShape.Dot, additive = false, intensity = 1.2f, art = "tide-drop" }.Cols(u.surface, u.water);
                Fx.Emit(FxLayer.Impact, s.Card, d);
                s.fx.FigureGlow(s.slot, u.surface, 0.35f, p => (1 - p) * 0.6f, 1f, false, true, 1.4f);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<WashTuning>.I;
            var got = sp != null ? sp.Ints("cells") : null;
            if (got != null && got.Count != cells.Count) { cells = new List<int>(got); WashSig.Raise(cells, () => 1, u); }

            var boss = s.Boss;
            Fx.ImpactFrame(s.shadow, boss, s.glow, s.BossTargets, 1, kit: true);
            s.S.Shake(3, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.6f);
            s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), boss, Vector2.one * u.bossGlowSize, Fx.Hdr(u.water, u.bossGlowAlpha), FxMat.Alpha(), 0.4f, (it, p) =>
                it.img.color = Fx.Hdr(u.water, u.bossGlowAlpha * (1 - Ease.InQuad(p))));
            if (u.bossDrops > 0)
                Fx.Emit(FxLayer.Impact, boss, new FxBurst { count = u.bossDrops, lifeMin = 0.4f, lifeMax = 0.7f, speedMin = 400, speedMax = 1000, sizeMin = 10, sizeMax = 24, gravity = 1800, shape = FxShape.Dot, additive = false, intensity = 1.2f, art = "tide-drop" }.Cols(u.surface, u.water));

            AbilityNotes.Show(s, sp);

            // a preview has no rules behind it: run the wave here after the same wait
            if (s.preview || sp == null)
            {
                var list = new List<int>(cells); var board = s.fx != null ? s.fx.Board : null; int k = s.c;
                var ks = new List<int>(); foreach (int j in list) ks.Add(s.G != null && s.G.gems != null && j < s.G.gems.Length ? s.G.gems[j] : k);
                s.S.After(u.previewWave, () => WashSig.Wave(board, list, ks), true);
            }
        }

        public override float ResultShotDelay => 0.45f;
    }
}
