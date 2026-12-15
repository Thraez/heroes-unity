using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// forge (Garro Sunhammer, Sunforge). Storyboard section 7, FAST column, heavier and slower than frenzy: sparks rain
    /// down over the board while the board frame's bottom edge glows like an anvil and a sun-disc hammer (a gold sun disc
    /// with eight rays and a halo, on a wooden haft) climbs to the top of its arc over the board. At the cut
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
        int rainDone;

        public override void Begin(CineShot s)
        {
            rainDone = 0;
            var u = Tuning<ForgeTuning>.I; Color Gold = u.gold, WhiteGold = u.whiteGold, Orange = u.orange; Vector2 Anvil = u.anvil; float HammerTop = u.hammerTop;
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

            // the sun-disc hammer: an additive gold halo, a wooden haft with a gold cap, eight turning rays and a gold sun
            // disc (rim, pale face, bronze inner ring) drawn as one soft-edged mesh, so no hard edge shows. It rises to the
            // top of its arc, holds, then drops onto the frame and fades out in headFade seconds after the impact.
            var grp = s.Own(s.S.Group(FxLayer.Impact, new Vector2(u.hammerX, HammerTop - u.hammerRise), 9f, null, 0, true));
            var halo = KindsBKit.Child(grp.rt, FxShape.Glow, Vector2.zero, Vector2.one * u.haloSize, Fx.Hdr(u.haloColour, 0), FxMat.Add(1f));
            var haft = KindsBKit.Child(grp.rt, null, u.shaftOffset, u.shaftSize, Fx.Hdr(u.shaftColour, 0), FxMat.Alpha());
            var cap = KindsBKit.Child(grp.rt, FxShape.Dot, u.shaftOffset + new Vector2(0, u.shaftSize.y * 0.5f), Vector2.one * u.capSize, Fx.Hdr(u.discRimColour, 0), FxMat.Alpha(1f));
            int nr = Mathf.Max(1, u.discRays);
            var rays = new Image[nr];
            for (int i = 0; i < nr; i++)
            {
                rays[i] = KindsBKit.Child(grp.rt, FxShape.Wedge, Vector2.zero, new Vector2(Mathf.Max(1, u.discRayReach - u.discRayRoot), u.discRayWidth), Fx.Hdr(u.discRimColour, 0), FxMat.Alpha(1f));
                rays[i].rectTransform.pivot = new Vector2(0, 0.5f);
            }
            var disc = ForgeSig.SunDisc(grp.rt, u);
            // the painted prop-hammer (alpha, white, head at the top of the painting) replaces the code haft, cap, rays and disc
            // when it is there: turned head down like the code hammer, pivot on the head, so the head lands where the disc did
            var paint = FxArt.Get("prop-hammer"); Image prop = null;
            if (paint != null)
            {
                const float propH = 220f;
                haft.enabled = cap.enabled = disc.enabled = false;
                foreach (var r in rays) r.enabled = false;
                prop = KindsBKit.Child(grp.rt, null, Vector2.zero, new Vector2(propH * FxArt.Aspect("prop-hammer"), propH), new Color(1, 1, 1, 0), FxMat.Alpha());
                prop.sprite = paint; prop.rectTransform.pivot = new Vector2(0.5f, 0.83f); prop.rectTransform.anchoredPosition = Vector2.zero;
                prop.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
            }
            float spin = u.sunSpin, hitAge = -1;
            grp.tick = (it, p) =>
            {
                float rise = Ease.OutCubic(s.Win(0.4f, 0.62f));   // late, so it climbs as the band shuts
                float drop = Ease.InCubic(s.Win(0.66f, 0.9f));
                float headY = Mathf.Lerp(HammerTop - u.hammerRise, HammerTop, rise);
                float y = Mathf.Lerp(headY, Anvil.y + u.discStop, drop);
                float tilt = Mathf.Lerp(u.tiltStart, 0, rise) + u.windBack * (1 - drop) * s.Win(0.6f, 0.66f) * (1 - s.Win(0.66f, 0.72f));   // a small wind-back before the drop
                it.rt.anchoredPosition = new Vector2(u.hammerX, y);
                it.rt.localRotation = Quaternion.Euler(0, 0, tilt);
                // the fade after the impact runs on real time from the first impacted frame, so a held story clock cannot keep it
                if (s.impacted && hitAge < 0) hitAge = it.age;
                float gone = hitAge >= 0 ? Mathf.Clamp01((it.age - hitAge) / Mathf.Max(0.001f, u.headFade)) : 0;
                float a = s.Win(0.4f, 0.5f) * (1 - gone);
                haft.color = Fx.Hdr(u.shaftColour, a);
                cap.color = Fx.Hdr(u.discRimColour, a);
                disc.color = new Color(1, 1, 1, a);
                if (prop != null) prop.color = new Color(1, 1, 1, a);
                for (int i = 0; i < rays.Length; i++)
                {
                    float ang = i * 360f / rays.Length + spin * s.t;
                    rays[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * u.discRayRoot;
                    rays[i].rectTransform.localRotation = Quaternion.Euler(0, 0, ang);
                    rays[i].color = Fx.Hdr(u.discRimColour, a);
                }
                // the halo goes in the last part of the drop, so its soft edge never lies over the card names
                halo.color = Fx.Hdr(u.haloColour, a * u.haloAlpha * (1 - s.Win(0.86f, 0.9f)));
            };
            hammer = grp;
        }

        public override void Tick(CineShot s)
        {
            var u = Tuning<ForgeTuning>.I; Color Gold = u.gold, WhiteGold = u.whiteGold, GoldFill = u.goldFill; Vector2 Anvil = u.anvil; float HammerTop = u.hammerTop;
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, GoldFill, s.Win(0.12f, 0.45f));
            // sparks rain from above the board through the wind-up: short orange streaks, cut at the frame line
            if (s.t >= 0.18f)
            {
                int due = Mathf.Min(Mathf.CeilToInt(u.rainRate * u.rainDuration), Mathf.FloorToInt((s.t - 0.18f) * u.rainRate) + 1);
                for (; rainDone < due; rainDone++)
                {
                    var at = u.rainAt + new Vector2(Fx.Rand(-u.rainRadius, u.rainRadius), Fx.Rand(-60f, 60f));
                    float ang = (u.rainAngle + Fx.Rand(-u.rainArc, u.rainArc) * 0.5f) * Mathf.Deg2Rad, sp = Fx.Rand(u.rainSpeedMin, u.rainSpeedMax);
                    s.Own(ForgeSig.Streak(u, at, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * sp, u.rainGravity, Fx.Rand(u.rainLifeMin, u.rainLifeMax)));
                }
            }
            if (s.At(0.6f, "glint")) s.Own(Fx.Glow(FxLayer.Impact, new Vector2(u.hammerX, HammerTop), Gold, u.glintGlowSize, 0.2f, 1f));
            if (s.At(0.62f, "release"))
            {
                // small and alpha blended: a big white glow here burned Garro's name and HP on his card
                s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), s.CardTop, Vector2.one * u.releaseGlowSize, Fx.Hdr(u.amber, 0), FxMat.Alpha(1f), 0.2f, (it, p) =>
                    it.img.color = Fx.Hdr(u.amber, u.releaseGlowAlpha * Ease.Bump(p, 0.2f)), 0, true);
                // in-lines: short orange streaks rushing at the strike point from the upper half only, cut at the frame
                // line (the kit's speed lines came from every side and crossed the card names)
                for (int i = 0; i < u.speedLines; i++)
                {
                    float ang = Fx.Rand(20f, 160f) * Mathf.Deg2Rad; var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    s.Own(ForgeSig.Streak(u, Anvil + dir * Fx.Rand(u.inLineReach.x, u.inLineReach.y), -dir * u.inLineSpeed, 0, u.inLineLife));
                }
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
            s.S.Shake(6, Vector2.down); s.S.HitStop(3); s.S.Punch(Anvil, 1.1f);
            // the colour split of a post pulse doubled the card names at the strike shot, so it is off by default
            if (u.strikePulse > 0) s.S.PostPulse(u.strikePulse);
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
                KindsBKit.CardFrame(i, u.frameColour, u.frameLife, u.frameGlow, 10, d);   // not owned: the fast cut comes before the far frames finish
                s.fx.CardGlow(i, 0.5f);
            }
        }

        public override float ResultShotDelay => 0.15f;
    }
}
