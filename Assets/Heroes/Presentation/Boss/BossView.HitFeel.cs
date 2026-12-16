using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    public abstract partial class BossView
    {
        double bendDamage;
        float bendAt, bendOut, bendBack, bendWeight;
        Vector2 bendDirection;

        internal void BendOnHit(double damage, int colour, Vector2 from, Vector2 hit)
        {
            if (damage <= 0 || !FxClock.Stopped || (Player.Dead && Posed)) return;
            float now = FxClock.RealT;
            if (now < bendAt + bendOut + bendBack && damage <= bendDamage) return;

            var k = Tuning<HitFeelTuning>.I;
            bendDamage = damage;
            bendAt = now;
            bendOut = FxClock.StopLeft;
            bendBack = k.Duration(k.bendReturn);
            bendWeight = Mathf.InverseLerp(k.bendDamageShare.x, k.bendDamageShare.y, (float)(damage / System.Math.Max(1, fx.shown.bossMax)));
            bendDirection = (hit - from).normalized;
            if (bendDirection == Vector2.zero) bendDirection = Vector2.up;
            if (Calm)
            {
                var rim = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.RingThin), hit, Vector2.one * k.bendRimSize,
                    Fx.Hdr(HeroesPalette.Glow(colour), k.bendRimAlpha), FxMat.Add(1f), k.Duration(k.bendRimLife), real: true);
                rim.go.name = "Hit bend rim";
            }
        }

        BossPose BendPose()
        {
            if (bendDamage <= 0) return default;
            float age = FxClock.RealT - bendAt;
            if (age >= bendOut + bendBack) { bendDamage = 0; return default; }
            if (Calm) return default;

            var k = Tuning<HitFeelTuning>.I;
            float travel, shake = 0;
            if (age < bendOut)
            {
                float u = age / bendOut;
                travel = Ease.OutCubic(u);
                shake = Mathf.Sin(2 * Mathf.PI * k.bendShakeCycles * u) * (1 - u) * k.bendShake;
            }
            else travel = 1 - Ease.OutBack((age - bendOut) / bendBack, k.bendOvershoot);

            Vector2 across = Vector2.Perpendicular(bendDirection);
            Vector2 offset = bendDirection * (Mathf.Lerp(k.bendPixels.x, k.bendPixels.y, bendWeight) * travel) + across * shake;
            float sign = bendDirection.x < 0 ? 1f : -1f;
            return new BossPose { dx = offset.x, dy = offset.y, rot = sign * Mathf.Lerp(k.bendDegrees.x, k.bendDegrees.y, bendWeight) * travel };
        }
    }
}
