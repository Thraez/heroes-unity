using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// riposte (Orrin Stonevow, Shield Bash). Bulwark's storyboard (<see cref="SelfShield"/>), and on top of its hit a slam that
    /// grows with the attacks he blocked since his last cast (the special event's n of cap).
    /// </summary>
    public sealed class Riposte : AbilityFx
    {
        public override string Kind => "riposte";
        readonly SelfShield wall = new SelfShield();

        public override void Begin(CineShot s) => wall.Begin(s);
        public override void Tick(CineShot s) => wall.Tick(s);

        public override void Impact(CineShot s, GameEvent sp)
        {
            wall.Impact(s, sp); AbilityNotes.Show(s, sp); if (s.S == null) return;
            float k = sp != null ? Mathf.Clamp01(sp.Int("n") / Mathf.Max(1f, sp.Int("cap"))) : s.preview ? 0.67f : 0; if (k <= 0) return;
            var u = Tuning<SelfShieldTuning>.I; var at = s.Boss;
            var chips = Fx.Shards(u.sandDark, u.sand).Count(Mathf.RoundToInt(u.bossChips * 1.5f * k)); chips.sizeMin = u.bossChipSizeMin; chips.sizeMax = u.bossChipSizeMax * (1 + 0.5f * k);
            Fx.Emit(FxLayer.Impact, at, chips);
            BandShot.Burst(FxLayer.Impact, at, "sun-flare", 0, u.bossGlowSize * (1 + 0.9f * k) * 1.2f, 0.45f, 30);
            s.S.Shake(k > 0.5f ? 5 : 4, Vector2.up); s.S.Punch(at, 0.4f + 0.6f * k);
        }

        public override float ResultShotDelay => wall.ResultShotDelay;
    }
}
