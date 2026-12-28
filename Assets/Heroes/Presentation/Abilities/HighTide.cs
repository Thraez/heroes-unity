using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// hightide (Mirel, High Tide). Her band, the conch, the blade and the hit on the boss are Undertow's (<see cref="HealX"/> without
    /// its drops). New is the board: water comes up under the bottom row while the blade flies, and at the hit one wave
    /// (flip-tide-surge, BoardFx.Tide.cs) lifts that row, carries it up over the board and pours it in at the top. The same water
    /// comes up behind the heroes as it reaches their ledge, and each shows its heal then. A column that cannot turn stays dry.
    /// Reduced motion: still water at both ends of the columns, the heroes light up at once. Without the sheet it is Undertow.
    /// </summary>
    public sealed class HighTide : AbilityFx
    {
        public override string Kind => "hightide";
        readonly HealX water = new HealX();
        bool own;

        public override void Begin(CineShot s)
        {
            own = FxArt.Usable("flip-tide-surge"); water.Dry = own; water.Begin(s); if (!own || s.preview) return;
            // the rules turn a column with nothing fixed in it; nothing on the board moves before the hit
            var g = s.G; var cols = new List<int>(); int rows = Mathf.Min(5, g.GR);
            for (int c = 0; c < 5; c++) { bool stuck = false; for (int r = 0; r < rows; r++) stuck |= Rules.FixedCell(g, r * 5 + c); if (!stuck) cols.Add(c); }
            var k = Tuning<HighTideTuning>.I; s.fx.Board.TideSwell(cols, () => s.impacted ? 1 : Ease.InOutSine(s.Win(k.swellAt.x, k.swellAt.y)));
        }

        public override void Tick(CineShot s) => water.Tick(s);

        public override void Impact(CineShot s, GameEvent sp)
        {
            water.Impact(s, sp); AbilityNotes.Show(s, sp); if (!own) return;
            var k = Tuning<HighTideTuning>.I; var g = s.G; bool calm = s.Calm;
            var cols = sp != null ? sp.Ints("cols") : null; bool turned = cols != null && cols.Count > 0;
            float at = calm ? 0 : turned ? BoardFx.TideRise(s.full) * 0.92f : 0.12f, life = k.healWave.y * (s.full ? 1 : 0.75f);
            if (!calm)
            {
                float ledge = HeroesFx.CardFeet(0).y; var from = new Vector2(540, ledge + k.healRise.x);
                var it0 = Fx.Flip(FxLayer.Impact, "flip-tide-surge", from, k.healWave.x, life, null, 0, 1, at - 0.05f, true, (it, f, p) =>
                {
                    it.rt.anchoredPosition = from + Vector2.up * (k.healRise.y - k.healRise.x) * (p < 0.4f ? Ease.OutCubic(p / 0.4f) : 1 - 0.6f * Ease.InQuad((p - 0.4f) / 0.6f));
                    var col = f.color; col.a *= 1 - Ease.Win(p, 0.6f, 1); f.color = col;
                });
                s.fx.BehindFigures(it0);
            }
            // Lab 'tideheal': from every match the turn made a drop flies to each standing hero, as the wave's own heal reaches them
            var made = sp != null ? sp.Ints("from") : null;
            if (made != null) foreach (int j in made) for (int i = 0; i < g.team.Length && i < 5; i++)
                    if (KindsBKit.Standing(g, i)) BandShot.Dart(FxLayer.Travel, HeroesFx.Cell(j), HeroesFx.Card(i), 40, Mathf.Max(0, at + k.healStep * Mathf.Abs(i - 2) - 0.3f), 0.34f, "tide-drop", 3, 120, null);
            for (int i = 0; i < g.team.Length && i < 5; i++)
            {
                if (!KindsBKit.Standing(g, i)) continue;
                int slot = i; float there = calm ? 0 : at + k.healStep * Mathf.Abs(i - 2);
                if (there > 0) s.fx.HoldHero(i, there + 0.02f);
                if (calm) HealX.Wash(s, Tuning<HealXTuning>.I, i, k.healTint); else s.S.After(there, () => HealX.Wash(s, Tuning<HealXTuning>.I, slot, k.healTint), true);
            }
        }

        public override float ResultShotDelay => 0.3f;
    }
}
