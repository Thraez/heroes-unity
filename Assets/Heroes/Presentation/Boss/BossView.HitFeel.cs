using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    public abstract partial class BossView
    {
        double bendDamage;
        float bendAt, bendOut, bendBack, bendWeight;
        Vector2 bendDirection;

        internal bool DuringBendStop => bendDamage > 0 && !Calm && FxClock.Stopped && FxClock.RealT - bendAt < bendOut;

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
        internal static bool EndingsEnabled => SettingsStore.I.GetBool(HeroesSettings.Endings);
        internal void RememberEndingColour(int colour) { if (colour >= 0 && colour <= 4) endingColour = colour; }

        int endingColour = -1;
        float endingAt, endingSpan;
        bool feelStagger, feelDefeated;

        void StartEnding(bool stunned)
        {
            var k = Tuning<HitFeelTuning>.I;
            feelStagger = stunned;
            endingAt = FxClock.RealT;
            endingSpan = k.Duration(stunned ? k.stunSeconds : k.cancelSeconds);
            if (Posed)
            {
                Player.fast = CutsceneDirector.FastMode;
                Player.Hurt(true, endingSpan * (stunned ? 1f : k.cancelPoseFraction));
            }
            if (stunned) EndingRim("Stun rim", HeadPlay, HeroesPalette.Glow(Abilities.ElementFx.Light), k.stunRimSize, endingSpan);
        }

        BossPose EndingPose()
        {
            if (endingSpan <= 0 || Calm) return default;
            var k = Tuning<HitFeelTuning>.I;
            float u = Mathf.Clamp01((FxClock.RealT - endingAt) / endingSpan);
            if (feelDefeated)
            {
                if (Posed && Player.Pose == BossPoseId.Fallen) return default;
                return new BossPose { rot = k.defeatTilt * Ease.InQuad(u), dy = -k.defeatDrop * Ease.InCubic(u) };
            }
            if (u >= 1) return default;

            if (feelStagger)
            {
                float sway = Mathf.Sin(u * k.stunSwayCycles * 2 * Mathf.PI) * (1 - u);
                return new BossPose { dx = k.stunSwayPixels * sway, rot = k.stunDegrees * sway };
            }
            float dip = Ease.Bump(u, k.cancelPoseFraction);
            return new BossPose { dy = -k.cancelDrop * dip, rot = k.cancelTurn * dip };
        }

        protected void EndingRim(string name, Vector2 at, Color colour, float size, float life)
        {
            var k = Tuning<HitFeelTuning>.I;
            var item = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.RingThin), at, Vector2.one * size,
                Fx.Hdr(colour, k.endingRimAlpha), FxMat.Add(k.endingRimBright), life,
                (it, u) => { if (!Calm) it.img.color = Fx.Hdr(colour, k.endingRimAlpha * (1 - Ease.InQuad(u))); },
                real: true);
            item.go.name = name;
        }

        protected FxBurst CancelDebris(Color core, Color glow, int count, float life)
        {
            var k = Tuning<HitFeelTuning>.I;
            var b = Fx.Shards(core, glow).Count(count);
            b.lifeMin = life * k.cancelPoseFraction; b.lifeMax = life;
            b.gravity = k.materialGravity; b.spin = k.materialSpin;
            b.speedMin = k.materialSpeed.x; b.speedMax = k.materialSpeed.y;
            b.sizeMin = k.materialSize.x; b.sizeMax = k.materialSize.y;
            b.real = true;
            return b;
        }

        float DefeatFeel()
        {
            var k = Tuning<HitFeelTuning>.I;
            feelDefeated = true;
            bendDamage = 0;
            endingAt = FxClock.RealT;
            endingSpan = k.Duration(k.defeatSeconds);
            float reel = Calm ? 0f : k.Duration(k.defeatReel);
            if (Posed) PoseDie(reel);
            else
            {
                if (!root.TryGetComponent<CanvasGroup>(out var group)) group = root.gameObject.AddComponent<CanvasGroup>();
                S.Group(FxLayer.Impact, Centre, endingSpan, (_, u) => group.alpha = 1 - Ease.InQuad(u), real: true);
                S.After(reel, DefeatEcho, true);
            }
            return endingSpan;
        }

        void DefeatEcho()
        {
            var k = Tuning<HitFeelTuning>.I;
            float life = Mathf.Max(0, endingSpan - (FxClock.RealT - endingAt));
            if (life <= 0) return;
            Vector2 floor = Centre + Vector2.down * (Size * k.defeatFloorShare);
            var col = endingColour < 0 ? pal.accent : HeroesPalette.Glow(endingColour);
            var core = endingColour < 0 ? pal.second : HeroesPalette.Core(endingColour);
            EndingRim("Defeat echo", floor, col, k.defeatRimSize, life);
            if (Calm) return;

            string sheet = endingColour switch
            {
                Abilities.ElementFx.Fire => "flip-fire-burst",
                Abilities.ElementFx.Water => "flip-frost-burst",
                Abilities.ElementFx.Leaf => "flip-root-burst",
                Abilities.ElementFx.Shadow => "flip-shadow-burst",
                _ => "flip-finisher"
            };
            Fx.Flip(FxLayer.Impact, sheet, floor, k.defeatEchoSize, life,
                FxArt.Tintable(sheet) || sheet == "flip-finisher" ? col : Color.white, intensity: k.endingRimBright, real: true);
            Fx.Ring(FxLayer.Impact, floor, col, k.defeatRingStart, k.defeatRingEnd, life, k.endingRimBright, thin: true);
            var b = CancelDebris(core, col, k.defeatBits, life);
            b.gravity = k.defeatLift; b.spin = k.defeatSpin;
            if (endingColour == Abilities.ElementFx.Leaf) b.shape = FxShape.Leaf;
            else if (endingColour == Abilities.ElementFx.Water) b.shape = FxShape.Flake;
            else if (endingColour == Abilities.ElementFx.Fire) b.shape = FxShape.Spark;
            Fx.Emit(FxLayer.Impact, floor, b);
        }
    }
}
