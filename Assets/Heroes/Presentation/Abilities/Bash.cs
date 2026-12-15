using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// bash (Orrin Stonevow, Shield Bash, a Lab variant). Hits for 3x what is left of his own Bulwark shield, then raises
    /// it again. SelfShield's storyboard plays unchanged inside this one (the light on the shield he holds, the glint to the
    /// boss, the sunlight behind him and the two he guards), since the cast ends with the same shield back up.
    /// The hit: SelfShield's mark on the boss, and on top of it a heavier slam that grows with the shield he
    /// kept (the special event's bash over the most it can be, pow x rest): a painted
    /// sun flare that grows with it, more sandstone chips, a harder shake and a punch on the boss. A first cast (nothing kept) shows SelfShield's hit alone. A Lab preview shows
    /// the slam at half strength and pops no number. Numbers in <see cref="SelfShieldTuning"/>; the slam's own scale is
    /// the few constants below.
    /// </summary>
    public sealed class Bash : AbilityFx
    {
        public override string Kind => "bash";
        readonly SelfShield wall = new SelfShield();
        const float GlowGain = 0.8f, ChipGain = 1.5f, MinSize = 150f;

        public override void Begin(CineShot s) => wall.Begin(s);
        public override void Tick(CineShot s) => wall.Tick(s);

        public override void Impact(CineShot s, GameEvent sp)
        {
            wall.Impact(s, sp);
            AbilityNotes.Show(s, sp);
            float most = s.sp != null ? (float)(s.sp.Pow * s.sp.Rest) : 0;
            float k = sp != null && sp.Has("bash") ? (most > 0 ? Mathf.Clamp01((float)sp.Num("bash") / most) : 0) : s.preview ? 0.5f : 0;
            if (k <= 0 || s.S == null) return;

            var u = Tuning<SelfShieldTuning>.I;
            var at = s.Boss;
            float size = Mathf.Max(MinSize, u.bossGlowSize * (1 + GlowGain * k));
            var chips = Fx.Shards(u.sandDark, u.sand).Count(Mathf.RoundToInt(u.bossChips * ChipGain * k)); chips.sizeMin = u.bossChipSizeMin; chips.sizeMax = u.bossChipSizeMax * (1 + 0.5f * k);
            Fx.Emit(FxLayer.Impact, at, chips);
            BandShot.Burst(FxLayer.Impact, at, "sun-flare", 0, size * 1.2f, 0.45f, 30);
            s.S.Shake(k > 0.5f ? 5 : 4, Vector2.up);   // FxStage drops shake and punch under Reduced motion
            s.S.Punch(at, 0.4f + 0.6f * k);
        }

        public override float ResultShotDelay => wall.ResultShotDelay;
    }
}
