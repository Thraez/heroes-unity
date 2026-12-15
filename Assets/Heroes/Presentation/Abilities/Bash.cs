using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// bash (Orrin Stonevow, Shield Bash, a Lab variant). Hits for 3x what is left of his own Bulwark shield, then raises
    /// it again. SelfShield's storyboard plays unchanged inside this one (the haze, the grit, the tower shield dropping on
    /// his card, the wings to his neighbours), since the cast ends with the same shield back up.
    /// The hit: SelfShield's light gold-fill bash on the boss, and on top of it a heavier slam that grows with the shield he
    /// kept (the special event's bash over the most it can be, pow x rest): a wider sun glow, more sandstone chips, a
    /// painted impact burst, a harder shake and a punch on the boss. A first cast (nothing kept) shows SelfShield's hit alone. A Lab preview shows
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
            Fx.Glow(FxLayer.Impact, at, u.sun, size, u.bossGlowLife * (1 + 0.5f * k), Mathf.Min(1f, u.bossGlowIntensity * (0.5f + 0.5f * k)));
            var chips = Fx.Shards(u.sandDark, u.sand).Count(Mathf.RoundToInt(u.bossChips * ChipGain * k)); chips.sizeMin = u.bossChipSizeMin; chips.sizeMax = u.bossChipSizeMax * (1 + 0.5f * k);
            Fx.Emit(FxLayer.Impact, at, chips);
            // a painted impact burst in his gold under the chips (null when the painting is missing: the glow carries it)
            Fx.ArtImpact(FxLayer.Impact, at, u.sun, size * 1.2f, 0.3f, 1.2f, 0, -1, 0.5f + 0.5f * k);
            s.S.Shake(k > 0.5f ? 5 : 4, Vector2.up);   // FxStage drops shake and punch under Reduced motion
            s.S.Punch(at, 0.4f + 0.6f * k);
        }

        public override float ResultShotDelay => wall.ResultShotDelay;
    }
}
