using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// forge (Garro Sunhammer, Sunforge). Storyboard section 7, FAST column, heavier and slower than frenzy: sparks rain
    /// down over the board while the board frame's bottom edge glows like an anvil and a sun-disc hammer (an iron head with
    /// a gold sun and its rays on the side, a hot striking face) climbs to the top of its arc over the board. At the cut
    /// the hammer drops, accelerating, and strikes the middle of the frame's bottom edge on the impact. Part 10 payoff
    /// (ForgeSig): a white-gold clang and star on the strike, a shock dome and sun rays opening up over the board (never
    /// down over the cards), sparks spraying sideways and up in a fountain, and from then on the board frame is a bar of
    /// hot metal for as long as the forge Rush lasts: matches throw forge sparks and make it flare, and it is quenched in
    /// steam when Rush ends. Every standing card gets a forge-gold frame (matches hit harder now). The boss takes a light
    /// gold hit (S3, H1, punch on the frame rather than the boss). No full-screen flash: the impact frame is the only one.
    /// </summary>
    public sealed class Forge : AbilityFx
    {
        public override string Kind => "forge";
        FxItem hammer;

        public override void Begin(CineShot s)
        {
            var u = Tuning<ForgeTuning>.I; Color Gold = u.gold, WhiteGold = u.whiteGold, Orange = u.orange, Iron = u.iron; Vector2 Anvil = u.anvil; float HammerTop = u.hammerTop;
            // the anvil: a soft gold glow over the frame's bottom edge and a hot line along it, both alpha blended and kept
            // above the card names
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), Anvil + u.faceOffset, Vector2.one * 10, Fx.Hdr(Gold, 0), FxMat.Alpha(1f), 9f, (it, p) =>
            {
                float grow = Ease.OutCubic(s.Win(0.15f, 0.55f));
                float hit = s.impacted ? 1 - Ease.OutCubic(Mathf.Clamp01(s.SinceImpact / 0.3f)) : 0;
                it.rt.sizeDelta = new Vector2(u.faceWidth * grow, u.faceHeight + u.faceHitGain * hit);
                it.img.color = Fx.Hdr(Color.Lerp(Gold, WhiteGold, 0.5f * hit), u.faceAlpha * (0.6f + 0.4f * hit) * grow * (1 - s.Win(1.0f, 1.2f)));
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.Impact, null, Anvil, new Vector2(10, 12), Fx.Hdr(Gold, 0), FxMat.Alpha(1f), 9f, (it, p) =>
            {
                float grow = Ease.OutCubic(s.Win(0.2f, 0.58f));
                float hit = s.impacted ? 1 - Ease.OutCubic(Mathf.Clamp01(s.SinceImpact / 0.35f)) : 0;
                it.rt.sizeDelta = new Vector2(u.rimWidth * grow, u.rimHeight + u.rimHitGain * hit);
                // it hands over to the hot metal rim (ForgeSig), which starts at the impact
                it.img.color = Fx.Hdr(Color.Lerp(Color.Lerp(Gold, Orange, s.Win(0.3f, 0.6f) * 0.5f), WhiteGold, hit), grow * (1 - s.Win(0.95f, 1.05f)));
            }, 0, true));

            // the sun-disc hammer: haft, iron head with a hot face and top band, and a gold sun with turning rays on its
            // side. It rises to the top of its arc, holds, then drops onto the frame
            var grp = s.Own(s.S.Group(FxLayer.Impact, new Vector2(u.hammerX, HammerTop - u.hammerRise), 9f, null, 0, true));
            var aura = KindsBKit.Child(grp.rt, FxShape.Glow, Vector2.zero, u.auraSize, Fx.Hdr(Gold, 0), FxMat.Alpha(1f));
            var haft = KindsBKit.Child(grp.rt, null, u.haftOffset, u.haftSize, new Color(Iron.r, Iron.g, Iron.b, 0), FxMat.Alpha());
            var head = KindsBKit.Child(grp.rt, null, Vector2.zero, u.headSize, new Color(Iron.r, Iron.g, Iron.b, 0), FxMat.Alpha());
            var band = KindsBKit.Child(grp.rt, null, u.topBandOffset, u.topBandSize, Fx.Hdr(Orange, 0), FxMat.Alpha(1f));
            var face = KindsBKit.Child(grp.rt, null, u.faceMarkOffset, u.faceMarkSize, Fx.Hdr(Gold, 0), FxMat.Alpha(1f));
            int nr = Mathf.Max(1, u.sunRays);
            var rays = new Image[nr];
            for (int i = 0; i < nr; i++)
            {
                rays[i] = KindsBKit.Child(grp.rt, FxShape.Wedge, u.sunOffset, new Vector2(u.sunRayLength * (i % 2 == 0 ? 1f : 0.8f), u.sunRayWidth), Fx.Hdr(Gold, 0), FxMat.Alpha(1f), i * 360f / nr);
                rays[i].rectTransform.pivot = new Vector2(0, 0.5f);
            }
            var disc = KindsBKit.Child(grp.rt, FxShape.Dot, u.sunOffset, Vector2.one * u.sunDisc, Fx.Hdr(Gold, 0), FxMat.Alpha(1f));
            var discCore = KindsBKit.Child(grp.rt, FxShape.Dot, u.sunOffset, Vector2.one * u.sunCore, Fx.Hdr(WhiteGold, 0), FxMat.Alpha(1f));
            Color amber = u.amber; float spin = u.sunSpin;
            grp.tick = (it, p) =>
            {
                float rise = Ease.OutCubic(s.Win(0.4f, 0.62f));   // late, so it climbs as the band shuts
                float drop = Ease.InCubic(s.Win(0.66f, 0.9f));
                float headY = Mathf.Lerp(HammerTop - u.hammerRise, HammerTop, rise);
                float y = Mathf.Lerp(headY, Anvil.y + u.hammerStop, drop);
                float tilt = Mathf.Lerp(u.tiltStart, 0, rise) + u.windBack * (1 - drop) * s.Win(0.6f, 0.66f) * (1 - s.Win(0.66f, 0.72f));   // a small wind-back before the drop
                it.rt.anchoredPosition = new Vector2(u.hammerX, y);
                it.rt.localRotation = Quaternion.Euler(0, 0, tilt);
                float a = s.Win(0.4f, 0.5f) * (1 - s.Win(1.0f, 1.15f));
                float heat = Mathf.Clamp01(Mathf.Max(drop, u.heatBase + u.heatPulse * Mathf.Sin(s.t * u.heatSpeed) * rise));
                haft.color = new Color(Iron.r, Iron.g, Iron.b, a); head.color = new Color(Iron.r, Iron.g, Iron.b, a);
                face.color = Fx.Hdr(Color.Lerp(Orange, WhiteGold, heat), a);
                band.color = Fx.Hdr(Color.Lerp(Orange, Gold, heat), a * 0.9f);
                disc.color = Fx.Hdr(Gold, a);
                discCore.color = Fx.Hdr(Color.Lerp(Gold, WhiteGold, 0.4f + 0.6f * heat), a);
                for (int i = 0; i < rays.Length; i++)
                {
                    rays[i].rectTransform.localRotation = Quaternion.Euler(0, 0, i * 360f / rays.Length + spin * s.t);
                    rays[i].color = Fx.Hdr(i % 2 == 0 ? Gold : amber, a);
                }
                aura.color = Fx.Hdr(Gold, a * u.auraAlpha * (0.6f + 0.4f * drop));
            };
            hammer = grp;
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<ForgeTuning>.I; Color Gold = u.gold, WhiteGold = u.whiteGold, GoldFill = u.goldFill; Vector2 Anvil = u.anvil; float HammerTop = u.hammerTop;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, GoldFill, s.Win(0.12f, 0.45f));
            if (s.At(0.18f, "rain"))
            {
                // sparks rain from above the board through the wind-up
                var rain = ForgeSig.Sparks(u, WhiteGold, Gold); rain.rate = u.rainRate; rain.duration = u.rainDuration; rain.count = u.rainCount; rain.radius = u.rainRadius; rain.angle = u.rainAngle; rain.arc = u.rainArc;
                rain.speedMin = u.rainSpeedMin; rain.speedMax = u.rainSpeedMax; rain.gravity = u.rainGravity; rain.lifeMin = u.rainLifeMin; rain.lifeMax = u.rainLifeMax; rain.sizeMin = u.rainSizeMin; rain.sizeMax = u.rainSizeMax;
                s.Own(Fx.Emit(FxLayer.Impact, u.rainAt, rain));
            }
            if (s.At(0.6f, "glint")) s.Own(Fx.Glow(FxLayer.Impact, new Vector2(u.hammerX, HammerTop), Gold, u.glintGlowSize, 0.2f, 1f));
            if (s.At(0.62f, "release"))
            {
                // small and alpha blended: a big white glow here burned Garro's name and HP on his card
                s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), s.CardTop, Vector2.one * u.releaseGlowSize, Fx.Hdr(u.amber, 0), FxMat.Alpha(1f), 0.2f, (it, p) =>
                    it.img.color = Fx.Hdr(u.amber, u.releaseGlowAlpha * Ease.Bump(p, 0.2f)), 0, true);
                s.Own(Fx.SpeedLines(FxLayer.Impact, Anvil, Gold, u.speedLines, 0.28f, u.speedLineLength, u.speedLineReach, 1.2f));
            }
            // a falling-hammer smear in the last part of the drop
            if (s.t >= 0.74f && s.t < 0.9f && hammer != null && hammer.Alive && s.Once("smear"))
            {
                var y0 = hammer.rt.anchoredPosition.y;
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), new Vector2(u.hammerX, y0), u.smearStart, Fx.Hdr(Gold, 0), FxMat.Alpha(1f), 9f, (it, p) =>
                {
                    if (hammer == null || !hammer.Alive) { it.img.color = Fx.Hdr(Gold, 0); return; }
                    var hy = hammer.rt.anchoredPosition.y;
                    it.rt.anchoredPosition = new Vector2(u.hammerX, hy + u.smearLift);
                    it.rt.sizeDelta = u.smearSize;
                    it.img.color = Fx.Hdr(Gold, s.impacted ? 0 : u.smearAlpha);
                }, 0, true));
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<ForgeTuning>.I; Color Gold = u.gold, WhiteGold = u.whiteGold, Orange = u.orange, GoldFill = u.goldFill; Vector2 Anvil = u.anvil;
            // the boss: a heavy gold impact frame (storyboard IF 2), the rest of the weight lands on the frame
            var at = s.Boss;
            Fx.ImpactFrame(GoldFill, at, WhiteGold, s.BossTargets, 2, false, 0.85f, kit: true);
            Fx.Glow(FxLayer.Impact, at, Gold, u.bossGlowSize, 0.3f, u.bossGlowBright);
            var bs = ForgeSig.Sparks(u, Gold, Orange); bs.count = u.bossSparkCount; Fx.Emit(FxLayer.Impact, at, bs);

            // the star: the sun-disc hammer strikes the board frame
            s.S.Shake(6, Vector2.down); s.S.HitStop(3); s.S.Punch(Anvil, 1.1f); s.S.PostPulse(1f);
            ForgeSig.Plate(s);
            ForgeSig.Dome(s, Anvil);
            ForgeSig.Clang(s, Anvil);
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
                KindsBKit.CardFrame(i, Gold, u.frameLife, u.frameBright, 10, d);   // not owned: the fast cut comes before the far frames finish
                s.fx.CardGlow(i, 0.5f);
            }
        }

        public override float ResultShotDelay => 0.15f;
    }
}
