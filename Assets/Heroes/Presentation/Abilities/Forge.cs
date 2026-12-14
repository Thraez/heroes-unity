using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// forge (Garro Sunhammer, Sunforge). Storyboard section 7, FAST column, heavier and slower than frenzy: sparks rain
    /// down over the board while an anvil of light forms along its lower edge and a glowing sun-hammer climbs to the top
    /// of its arc over the board. At the cut the hammer drops, accelerating, and strikes the anvil rim on the impact: a
    /// white-gold clang flash, a wide flattened anvil ring, sparks spraying sideways across the whole board and up in a
    /// fountain, the board frame turning into a glowing rim that cools from white-gold to orange, and a forge-gold frame
    /// stamped on every standing card (matches hit harder now). The boss takes a light gold hit (S3, H1, punch on the
    /// anvil rather than the boss).
    /// </summary>
    public sealed class Forge : AbilityFx
    {
        public override string Kind => "forge";
        FxItem hammer;

        public override void Begin(CineShot s)
        {
            var u = Tuning<ForgeTuning>.I; Color Gold = u.gold, WhiteGold = u.whiteGold, Orange = u.orange, Iron = u.iron, GoldFill = u.goldFill; Vector2 Anvil = u.anvil; float HammerTop = u.hammerTop;
            // the anvil of light: a wide face and a hot rim line growing out from the middle
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), Anvil + u.faceOffset, Vector2.one * 10, Fx.Hdr(Gold, 0), FxMat.Add(1.6f), 9f, (it, p) =>
            {
                float grow = Ease.OutCubic(s.Win(0.15f, 0.55f));
                float hit = s.impacted ? 1 - Ease.OutCubic(Mathf.Clamp01(s.SinceImpact / 0.3f)) : 0;
                it.rt.sizeDelta = new Vector2(u.faceWidth * grow, u.faceHeight + u.faceHitGain * hit);
                it.img.color = Fx.Hdr(Color.Lerp(Gold, WhiteGold, hit), (0.5f + 0.5f * hit) * grow * (1 - s.Win(1.1f, 1.3f)));
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.Impact, null, Anvil, new Vector2(10, 12), Fx.Hdr(Gold, 0), FxMat.Add(3f), 9f, (it, p) =>
            {
                float grow = Ease.OutCubic(s.Win(0.2f, 0.58f));
                float hit = s.impacted ? 1 - Ease.OutCubic(Mathf.Clamp01(s.SinceImpact / 0.35f)) : 0;
                it.rt.sizeDelta = new Vector2(u.rimWidth * grow, u.rimHeight + u.rimHitGain * hit);
                it.img.color = Fx.Hdr(Color.Lerp(Color.Lerp(Gold, Orange, s.Win(0.95f, 1.25f)), WhiteGold, hit), grow * (1 - s.Win(1.1f, 1.3f)));
            }, 0, true));

            // the sun-hammer: a glowing head and haft that rises to the top of its arc, holds, then drops onto the rim
            var grp = s.Own(s.S.Group(FxLayer.Impact, new Vector2(u.hammerX, HammerTop - u.hammerRise), 9f, null, 0, true));
            var aura = KindsBKit.Child(grp.rt, FxShape.Glow, new Vector2(0, 0), u.auraSize, Fx.Hdr(Gold, 0), FxMat.Add(1.8f));
            var haft = KindsBKit.Child(grp.rt, null, u.haftOffset, u.haftSize, new Color(Iron.r, Iron.g, Iron.b, 0), FxMat.Alpha());
            var head = KindsBKit.Child(grp.rt, null, Vector2.zero, u.headSize, new Color(Iron.r, Iron.g, Iron.b, 0), FxMat.Alpha());
            var face = KindsBKit.Child(grp.rt, null, u.faceMarkOffset, u.faceMarkSize, Fx.Hdr(WhiteGold, 0), FxMat.Add(3.5f));
            var sun = KindsBKit.Child(grp.rt, FxShape.Star, u.sunOffset, u.sunSize, Fx.Hdr(Gold, 0), FxMat.Add(3f));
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
                float heat = Mathf.Max(drop, u.heatBase + u.heatPulse * Mathf.Sin(s.t * u.heatSpeed) * rise);
                haft.color = new Color(Iron.r, Iron.g, Iron.b, a); head.color = new Color(Iron.r, Iron.g, Iron.b, a);
                face.color = Fx.Hdr(WhiteGold, a * heat);
                sun.color = Fx.Hdr(Color.Lerp(Gold, WhiteGold, drop), a * (0.6f + 0.4f * heat));
                aura.color = Fx.Hdr(Gold, a * (0.35f + 0.4f * drop));
            };
            hammer = grp;
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<ForgeTuning>.I; Color Gold = u.gold, WhiteGold = u.whiteGold, Orange = u.orange, Iron = u.iron, GoldFill = u.goldFill; Vector2 Anvil = u.anvil; float HammerTop = u.hammerTop;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, GoldFill, s.Win(0.12f, 0.45f));
            if (s.At(0.18f, "rain"))
            {
                // sparks rain from above the board through the wind-up
                var rain = Fx.Sparks(WhiteGold, Gold); rain.rate = u.rainRate; rain.duration = u.rainDuration; rain.count = u.rainCount; rain.radius = u.rainRadius; rain.angle = u.rainAngle; rain.arc = u.rainArc;
                rain.speedMin = u.rainSpeedMin; rain.speedMax = u.rainSpeedMax; rain.gravity = u.rainGravity; rain.lifeMin = u.rainLifeMin; rain.lifeMax = u.rainLifeMax; rain.sizeMin = u.rainSizeMin; rain.sizeMax = u.rainSizeMax;
                s.Own(Fx.Emit(FxLayer.Impact, u.rainAt, rain));
            }
            if (s.At(0.6f, "glint")) s.Own(Fx.Glow(FxLayer.Impact, new Vector2(u.hammerX, HammerTop), WhiteGold, u.glintGlowSize, 0.2f, 3f));
            if (s.At(0.62f, "release"))
            {
                Fx.Glow(FxLayer.Impact, s.CardTop, WhiteGold, u.releaseGlowSize, 0.2f, 3f);
                s.Own(Fx.SpeedLines(FxLayer.Impact, Anvil, Gold, u.speedLines, 0.28f, u.speedLineLength, u.speedLineReach, 2f));
            }
            // a falling-hammer smear in the last part of the drop
            if (s.t >= 0.74f && s.t < 0.9f && hammer != null && hammer.Alive && s.Once("smear"))
            {
                var y0 = hammer.rt.anchoredPosition.y;
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), new Vector2(u.hammerX, y0), u.smearStart, Fx.Hdr(Gold, 0), FxMat.Add(2f), 9f, (it, p) =>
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
            var u = Tuning<ForgeTuning>.I; Color Gold = u.gold, WhiteGold = u.whiteGold, Orange = u.orange, Iron = u.iron, GoldFill = u.goldFill; Vector2 Anvil = u.anvil; float HammerTop = u.hammerTop;
            // the boss: a heavy gold impact frame (storyboard IF 2), the rest of the weight lands on the anvil
            var at = s.Boss;
            Fx.ImpactFrame(GoldFill, at, WhiteGold, s.BossTargets, 2, false, 0.85f, kit: true);
            Fx.Glow(FxLayer.Impact, at, Gold, u.bossGlowSize, 0.3f, 2.6f);
            Fx.Ring(FxLayer.Impact, at, Gold, u.bossRingFrom, u.bossRingTo, 0.35f, 2.6f);
            var bs = Fx.Sparks(WhiteGold, Gold); bs.count = u.bossSparkCount; Fx.Emit(FxLayer.Impact, at, bs);

            // the star: the hammer strikes the anvil
            s.S.Shake(6, Vector2.down); s.S.HitStop(3); s.S.Punch(Anvil, 1.1f); s.S.PostPulse(1f);
            Fx.Glow(FxLayer.Impact, Anvil, WhiteGold, u.strikeGlowSize, 0.28f, 4f, 0, 0.08f);
            Fx.Ring(FxLayer.Impact, Anvil, WhiteGold, u.ringAFrom, u.ringATo, 0.45f, 3.2f, false, 0, 0.22f);
            Fx.Ring(FxLayer.Impact, Anvil, Gold, u.ringBFrom, u.ringBTo, 0.4f, 2.8f, true, 0.06f, 0.3f);
            Fx.Ring(FxLayer.Impact, Anvil + u.ringCOffset, WhiteGold, u.ringCFrom, u.ringCTo, 0.3f, 3.2f);
            for (int side = 0; side < 2; side++)
            {
                var fan = Fx.Sparks(WhiteGold, Gold); fan.count = u.fanCount; fan.angle = side == 0 ? u.fanAngleRight : u.fanAngleLeft; fan.arc = u.fanArc; fan.speedMin = u.fanSpeedMin; fan.speedMax = u.fanSpeedMax; fan.gravity = u.fanGravity; fan.lifeMin = u.fanLifeMin; fan.lifeMax = u.fanLifeMax;
                Fx.Emit(FxLayer.Impact, Anvil + u.fanOffset, fan);
            }
            var up = Fx.Sparks(WhiteGold, Orange); up.count = u.fountainCount; up.angle = u.fountainAngle; up.arc = u.fountainArc; up.speedMin = u.fountainSpeedMin; up.speedMax = u.fountainSpeedMax; up.gravity = u.fountainGravity; up.lifeMin = u.fountainLifeMin; up.lifeMax = u.fountainLifeMax;
            Fx.Emit(FxLayer.Impact, Anvil + u.fountainOffset, up);
            var smoke = Fx.Smoke(u.smokeColour); smoke.count = u.smokeCount; smoke.radius = u.smokeRadius; smoke.lifeMin = u.smokeLifeMin; smoke.lifeMax = u.smokeLifeMax; smoke.gravity = u.smokeGravity;
            Fx.Emit(FxLayer.Impact, Anvil + u.smokeOffset, smoke);
            Fx.Flash(Gold, 0.3f);
            BuildRim(s);

            // forge-gold frames stamped on every standing card
            var g = s.G;
            for (int i = 0; i < g.team.Length; i++)
            {
                if (!KindsBKit.Standing(g, i)) continue;
                var c = HeroesFx.Card(i);
                float d = u.frameDelay + u.frameDelayPer200 * Mathf.Abs(c.x - Anvil.x) / 200f;     // the clang travels out along the row
                s.Own(KindsBKit.CardFrame(i, Gold, u.frameAlpha, 3f, 10, d));
                Fx.Glow(FxLayer.Impact, HeroesFx.CardTop(i), WhiteGold, u.cardGlowSize, 0.25f, 3f, d);
                var gl = Fx.Glints(WhiteGold, Gold); gl.count = u.glintCount; gl.radius = u.glintRadius; gl.sizeMin = u.glintSizeMin; gl.sizeMax = u.glintSizeMax;
                Fx.Emit(FxLayer.Impact, HeroesFx.CardTop(i), gl);
                s.fx.CardGlow(i, 0.5f);
            }
        }

        void BuildRim(CineShot s)
        {
            var u = Tuning<ForgeTuning>.I; Color Gold = u.gold, WhiteGold = u.whiteGold, Orange = u.orange, Iron = u.iron, GoldFill = u.goldFill; Vector2 Anvil = u.anvil; float HammerTop = u.hammerTop;
            Vector2 BoardC = u.boardCentre, BoardSize = u.boardSize;
            // the board frame as a glowing rim, cooling from white-gold to dull orange, then fading before the shot ends
            var grp = s.Own(s.S.Group(FxLayer.Impact, BoardC, 9f, null, 0, true));
            var half = BoardSize / 2; float th = u.rimThickness;
            var bars = new Image[]
            {
                KindsBKit.Child(grp.rt, null, new Vector2(0, half.y), new Vector2(BoardSize.x + th, th), Fx.Hdr(WhiteGold, 0), FxMat.Add(3f)),
                KindsBKit.Child(grp.rt, null, new Vector2(0, -half.y), new Vector2(BoardSize.x + th, th), Fx.Hdr(WhiteGold, 0), FxMat.Add(3f)),
                KindsBKit.Child(grp.rt, null, new Vector2(half.x, 0), new Vector2(th, BoardSize.y + th), Fx.Hdr(WhiteGold, 0), FxMat.Add(3f)),
                KindsBKit.Child(grp.rt, null, new Vector2(-half.x, 0), new Vector2(th, BoardSize.y + th), Fx.Hdr(WhiteGold, 0), FxMat.Add(3f)),
            };
            var glow = KindsBKit.Child(grp.rt, FxShape.RingThin, Vector2.zero, BoardSize * u.rimGlowScale, Fx.Hdr(Gold, 0), FxMat.Add(1.5f));
            grp.tick = (it, p) =>
            {
                float since = s.SinceImpact;
                float cool = Mathf.Clamp01(since / 0.35f);
                float a = Ease.OutCubic(Mathf.Clamp01(since / 0.05f)) * (1 - s.Win(1.12f, 1.32f));
                var col = cool < 0.5f ? Color.Lerp(WhiteGold, Gold, cool * 2) : Color.Lerp(Gold, Orange, cool * 2 - 1);
                foreach (var b in bars) b.color = Fx.Hdr(col, a);
                glow.color = Fx.Hdr(col, u.rimGlowAlpha * a * (1 - cool));
                it.rt.localScale = Vector3.one * (1 + u.rimPulse * (1 - Ease.OutCubic(cool)));
            };
        }

        public override float ResultShotDelay => 0.15f;
    }
}
