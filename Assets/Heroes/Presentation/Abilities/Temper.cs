using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// temper (Garro Sunhammer, Sunforge, struck). Forges up to 3 Sun gems into blasts.
    /// Wind-up: forge's, played by a <see cref="Forge"/> storyboard inside this one: the spark rain, the anvil glow on the
    /// board's top edge and the sun-disc hammer that climbs and drops onto it at the hit.
    /// Impact (0.9): a gold hit on the boss and forge's clang and shock dome at the strike point, but no hot rim and no
    /// gold card frames, because temper gives no Rush. Then one spark per forged gem flies from the strike point to its
    /// gem, a beat apart, and lands with a hot glow, a ring and a spray of sparks; the gem already wears its blast mark
    /// (the rules set it at the hit and the board plays its born slam). The cells come from the rules' event; a Lab
    /// preview scans the plain Sun gems instead. No text is covered: the board and the boss.
    /// </summary>
    public sealed class Temper : AbilityFx
    {
        public override string Kind => "temper";
        readonly Forge wind = new Forge();

        public override void Begin(CineShot s) => wind.Begin(s);
        public override void Tick(CineShot s) => wind.Tick(s);

        public override void Impact(CineShot s, GameEvent sp)
        {
            var f = Tuning<ForgeTuning>.I; var u = Tuning<TemperTuning>.I;
            var anvil = f.anvil;
            var boss = s.Boss;
            Fx.ImpactFrame(f.goldFill, boss, f.whiteGold, s.BossTargets, 1, false, 0.85f, kit: true);
            Fx.Glow(FxLayer.Impact, boss, f.gold, u.bossGlowSize, 0.3f, f.bossGlowBright);
            s.S.Shake(5, Vector2.down); s.S.HitStop(2); s.S.Punch(anvil, 1f);
            ForgeSig.Clang(s, anvil);
            ForgeSig.Dome(s, anvil);
            var up = ForgeSig.Sparks(f, f.whiteGold, f.orange); up.count = f.fountainCount / 2; up.angle = f.fountainAngle; up.arc = f.fountainArc; up.speedMin = f.fountainSpeedMin; up.speedMax = f.fountainSpeedMax; up.gravity = f.fountainGravity;
            Fx.Emit(FxLayer.Impact, anvil + f.fountainOffset, up);

            // the forged cells: the rules say which; a preview scans the plain Sun gems
            var cells = new List<int>();
            var got = sp != null ? sp.Ints("cells") : null;
            if (got != null) cells.AddRange(got);
            else if (s.G != null && s.G.gems != null)
            {
                int want = s.sp != null ? Mathf.Max(0, (int)s.sp.Pow) : 3;
                for (int j = 0; j < s.G.gems.Length && cells.Count < want; j++) if (s.G.gems[j] == s.c && s.G.sg[j] == 0) cells.Add(j);
            }
            for (int i = 0; i < cells.Count; i++)
            {
                var at = HeroesFx.Cell(cells[i]); float d = i * u.stagger;
                Fx.Bolt(FxLayer.BoardFx, anvil, at, u.spark, u.flight, u.headSize, (at.x < anvil.x ? 1 : -1) * u.arc, () => Land(at, u, f), FxShape.Star, 3f, 10, d, false, true);
            }
            AbilityNotes.Show(s, sp);
        }

        static void Land(Vector2 at, TemperTuning u, ForgeTuning f)
        {
            var S = FxStage.I; if (S == null) return;
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), at, Vector2.one * u.glowSize, Fx.Hdr(u.heat, 0), FxMat.Add(1.6f), u.glowLife, (it, p) =>
                it.img.color = Fx.Hdr(u.heat, u.glowAlpha * Ease.Bump(p, 0.15f)), 0, true);
            Fx.Ring(FxLayer.BoardFx, at, u.spark, u.ring.x * 0.5f, u.ring.y * 0.5f, u.ringLife, 2.5f, true);
            var sp = ForgeSig.Sparks(f, f.whiteGold, f.orange); sp.count = u.sparkCount;
            Fx.Emit(FxLayer.BoardFx, at, sp);
            S.Shake(1, Vector2.down);
        }

        public override float ResultShotDelay => 0.45f;
    }
}
