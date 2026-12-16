using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// forge (Garro Sunhammer, Sunforge), heavier and slower than frenzy. There is one real hammer, the one on his shoulder;
    /// what flies is its light.
    /// Wind-up: sunlight gathers on its head (GarroBand). At the cut (0.62) a golden copy of it is thrown, turns over in the air and
    /// comes down on the middle of the board's top edge at the hit, while a spark off it goes for the boss.
    /// Impact (0.9): one painted mark on the boss; on the board a painted flare and a fan of sunlight behind the heroes
    /// (ForgeSig.Strike), sparks spraying sideways and up, and from then on the board frame is a bar of
    /// hot metal for as long as the forge Rush lasts: matches throw forge sparks and make it flare, and it is quenched in
    /// steam when Rush ends. Every standing hero gets a forge-gold edge (matches hit harder now).
    /// Reduced motion: the two paths show as lines that brighten; nothing flies.
    /// </summary>
    public sealed class Forge : AbilityFx
    {
        public override string Kind => "forge";

        public override void Begin(CineShot s)
        {
            // the strike point warms up under the falling hammer: one soft glow on the board's top edge, nothing on him
            var u = Tuning<ForgeTuning>.I; var at = Anvil(u);
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, new Vector2(10, u.faceHeight), Fx.Hdr(u.gold, 0), FxMat.Alpha(1f), 9f, (it, p) =>
            {
                float grow = Ease.OutCubic(s.Win(0.66f, 0.88f));
                it.rt.sizeDelta = new Vector2(u.faceWidth * 0.5f * grow, u.faceHeight);
                it.img.color = Fx.Hdr(u.gold, u.faceAlpha * grow * (1 - s.Win(0.95f, 1.1f)));
            }, 0, true));
        }

        /// <summary>Where the hammer comes down: the middle of the board's top edge, from the fight's layout.</summary>
        public static Vector2 Anvil(ForgeTuning u) => new Vector2(u.anvil.x, FightLayout.BoardTop);

        public override void Tick(CineShot s)
        {
            var u = Tuning<ForgeTuning>.I; var k = Tuning<BandShotTuning>.I;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.goldFill, s.Win(0.12f, 0.45f));
            if (!s.impacted && s.At(0.62f, "release"))
            {
                // the hammer's light leaves the one he holds: lobbed over the row, it turns over and comes down head first on the board's edge, and a spark off it goes for the boss
                ForgeSig.Throw(s, Anvil(u), u);
                BandShot.Throw(s, k.garroSpark, s.Launch, s.Boss, 0.62f, 0.9f, false);
                s.S.Shake(1, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<ForgeTuning>.I; Color Gold = u.gold, WhiteGold = u.whiteGold, Orange = u.orange, GoldFill = u.goldFill; var Anvil = Forge.Anvil(u);
            // the boss: one painted mark; the rest of the weight lands on the board
            var at = s.Boss;
            BandShot.Mark(s, Tuning<BandShotTuning>.I.garroSpark, HeroHits.Looks.garro);
            if (!ElementFx.Live(ElementFx.Light)) Fx.Glow(FxLayer.Impact, at, Gold, u.bossGlowSize, 0.3f, u.bossGlowBright);
            var bs = ForgeSig.Sparks(u, Gold, Orange); bs.count = u.bossSparkCount; Fx.Emit(FxLayer.Impact, at, bs);

            // the star: the sun-disc hammer strikes the board frame
            s.S.Shake(6, Vector2.down); s.S.HitStop(3); s.S.Punch(Anvil, 1.1f);
            // the colour split of a post pulse doubled the card names at the strike shot, so it is off by default
            if (u.strikePulse > 0) s.S.PostPulse(u.strikePulse);
            ForgeSig.Plate(s);
            ForgeSig.Strike(s, Anvil);
            for (int side = 0; side < 2; side++)
            {
                var fan = ForgeSig.Sparks(u, WhiteGold, Orange); fan.count = u.fanCount; fan.angle = side == 0 ? u.fanAngleRight : u.fanAngleLeft; fan.arc = u.fanArc; fan.speedMin = u.fanSpeedMin; fan.speedMax = u.fanSpeedMax; fan.gravity = u.fanGravity; fan.lifeMin = u.fanLifeMin; fan.lifeMax = u.fanLifeMax;
                fan.sizeMin = u.fanSizeMin; fan.sizeMax = u.fanSizeMax;
                Fx.Emit(FxLayer.Impact, Anvil + u.fanOffset, fan);
            }
            var up = ForgeSig.Sparks(u, Gold, Orange); up.count = u.fountainCount; up.angle = u.fountainAngle; up.arc = u.fountainArc; up.speedMin = u.fountainSpeedMin; up.speedMax = u.fountainSpeedMax; up.gravity = u.fountainGravity; up.lifeMin = u.fountainLifeMin; up.lifeMax = u.fountainLifeMax;
            Fx.Emit(FxLayer.Impact, Anvil + u.fountainOffset, up);
            var smoke = Fx.Smoke(u.smokeColour); smoke.count = u.smokeCount; smoke.radius = u.smokeRadius; smoke.lifeMin = u.smokeLifeMin; smoke.lifeMax = u.smokeLifeMax; smoke.gravity = u.smokeGravity;
            Fx.Emit(FxLayer.Impact, Anvil + u.smokeOffset, smoke);

            // the board frame turns to hot metal for as long as the forge Rush lasts
            ForgeSig.StartRim(s.fx, s.slot, s.preview);

            // forge-gold frames stamped on every standing card, travelling out along the row from the strike
            var g = s.G;
            for (int i = 0; i < g.team.Length; i++)
            {
                if (!KindsBKit.Standing(g, i)) continue;
                var c = HeroesFx.Card(i);
                float d = u.frameDelay + u.frameDelayPer200 * Mathf.Abs(c.x - Anvil.x) / 200f;
                KindsBKit.CardFrame(i, u.frameColour, u.frameLife, u.frameGlow, 10, d);   // not owned: the fast cut comes before the far frames finish
                s.fx.CardGlow(i, 0.5f);
            }
        }

        public override float ResultShotDelay => 0.15f;
    }
}
