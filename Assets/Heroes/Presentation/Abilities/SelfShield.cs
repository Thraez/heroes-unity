using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// selfshield (Orrin Stonevow, Bulwark). There is one shield: the one he holds. Sunlight gathers on it while the power
    /// builds (OrrinBand); at the cut (0.62) a painted glint leaves it and strikes the boss at the hit.
    /// Impact (0.9): his shield's edge swings across the boss in gold and stone chips fly. On his side a fan of sunlight
    /// opens behind him and a gold edge lights round his figure, with a little dust at his feet (the painted wall that rose in front of him looked like a toy castle and is gone). While his guard passive holds (above 30%
    /// health) the light runs on to each standing neighbour and opens behind them too: they are guarded. The shield on his
    /// health bar carries the state on. Reduced motion: the flight is a line that brightens, the fans fade in.
    /// </summary>
    public sealed class SelfShield : AbilityFx
    {
        public override string Kind => "selfshield";

        public override void Tick(CineShot s)
        {
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Tuning<SelfShieldTuning>.I.goldFill, s.Win(0.12f, 0.45f));
            if (!s.impacted && s.At(0.62f, "release")) BandShot.ToBoss(s, Tuning<BandShotTuning>.I.orrin);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<SelfShieldTuning>.I;
            BandShot.Mark(s, Tuning<BandShotTuning>.I.orrin, HeroHits.Looks.orrin);
            s.S.HitStop(1); s.S.PostPulse(0.6f);
            var chips = Fx.Shards(u.sandDark, u.sand).Count(u.bossChips); chips.sizeMin = u.bossChipSizeMin; chips.sizeMax = u.bossChipSizeMax;
            if (!ElementFx.Live(ElementFx.Light)) Fx.Emit(FxLayer.Impact, s.Boss, chips);
            Raise(s, 0);
            s.S.Shake(3, Vector2.down);
        }

        /// <summary>His own shield goes up <paramref name="wait"/> seconds from now, and the light runs on to the neighbours he guards. Shield Bash ends with it too.</summary>
        internal static void Raise(CineShot s, float wait)
        {
            var u = Tuning<SelfShieldTuning>.I; var k = Tuning<BandShotTuning>.I;
            Guard(s, s.slot, wait);
            BandShot.Open(s.fx, s.slot, "sun-dome", 0, k.guardDome, wait, s.Calm);
            for (int side = -1; side <= 1; side += 2)
            {
                var grit = Fx.Shards(u.sandDark, u.sand).Count(u.chipCount); grit.angle = side > 0 ? 35 : 145; grit.arc = u.chipArc; grit.sizeMin = u.chipSizeMin; grit.sizeMax = u.chipSizeMax; grit.speedMin = u.chipSpeedMin; grit.speedMax = u.chipSpeedMax;
                var foot = HeroesFx.CardFeet(s.slot) + new Vector2(side * u.dustSpread, 0); s.S.After(wait, () => Fx.Emit(FxLayer.Impact, foot, grit), true);
            }
            s.S.Punch(s.Card, 0.5f);

            // the guard passive holds above 30% health (Rules.cs, guard)
            if (s.hero == null || s.hero.Passive != "guard" || s.hero.Hp <= 0 || s.hero.Hp <= s.hero.Max * 0.3) return;
            for (int d = -1; d <= 1; d += 2)
            {
                int n = s.slot + d;
                if (!KindsBKit.Standing(s.G, n)) continue;
                BandShot.Carry(s, s.Card, n, 40, wait + 0.05f, 0.2f, "sun-dome", 0, k.guardDome * 0.75f);
                Guard(s, n, wait + 0.25f);
            }
        }

        /// <summary>A gold edge round a guarded hero, behind the figure.</summary>
        static void Guard(CineShot s, int slot, float delay)
        {
            var k = Tuning<BandShotTuning>.I;
            s.fx.FigureGlow(slot, k.orrin.markTint, k.guardLife, p => 0.7f * Mathf.Clamp01(p / 0.12f) * (1 - Ease.InQuad(Ease.Win(p, 0.45f, 1))), 1.03f, true, true, 1.1f, delay);
        }

        public override float ResultShotDelay => 0.15f;
    }
}
