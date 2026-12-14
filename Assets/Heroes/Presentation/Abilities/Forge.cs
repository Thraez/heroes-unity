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
        static readonly Color Gold = new Color(1f, 0.76f, 0.26f);
        static readonly Color WhiteGold = new Color(1f, 0.95f, 0.8f);
        static readonly Color Orange = new Color(1f, 0.45f, 0.12f);
        static readonly Color Iron = new Color(0.16f, 0.12f, 0.1f);
        static readonly Color GoldFill = new Color(0.29f, 0.2f, 0.06f);   // #4a3410
        static readonly Vector2 BoardC = new Vector2(540, 1100);
        static readonly Vector2 BoardSize = new Vector2(1010, 1010);
        static readonly Vector2 Anvil = new Vector2(540, 594);             // the rim, just under the bottom row of gems
        const float HammerTop = 1560;
        FxItem hammer;

        public override void Begin(CineShot s)
        {
            // the anvil of light: a wide face and a hot rim line growing out from the middle
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), Anvil + new Vector2(0, -30), Vector2.one * 10, Fx.Hdr(Gold, 0), FxMat.Add(1.6f), 9f, (it, p) =>
            {
                float grow = Ease.OutCubic(s.Win(0.15f, 0.55f));
                float hit = s.impacted ? 1 - Ease.OutCubic(Mathf.Clamp01(s.SinceImpact / 0.3f)) : 0;
                it.rt.sizeDelta = new Vector2(1200 * grow, 200 + 120 * hit);
                it.img.color = Fx.Hdr(Color.Lerp(Gold, WhiteGold, hit), (0.5f + 0.5f * hit) * grow * (1 - s.Win(1.1f, 1.3f)));
            }, 0, true));
            s.Own(s.S.Sprite(FxLayer.Impact, null, Anvil, new Vector2(10, 12), Fx.Hdr(Gold, 0), FxMat.Add(3f), 9f, (it, p) =>
            {
                float grow = Ease.OutCubic(s.Win(0.2f, 0.58f));
                float hit = s.impacted ? 1 - Ease.OutCubic(Mathf.Clamp01(s.SinceImpact / 0.35f)) : 0;
                it.rt.sizeDelta = new Vector2(980 * grow, 10 + 10 * hit);
                it.img.color = Fx.Hdr(Color.Lerp(Color.Lerp(Gold, Orange, s.Win(0.95f, 1.25f)), WhiteGold, hit), grow * (1 - s.Win(1.1f, 1.3f)));
            }, 0, true));

            // the sun-hammer: a glowing head and haft that rises to the top of its arc, holds, then drops onto the rim
            var grp = s.Own(s.S.Group(FxLayer.Impact, new Vector2(540, HammerTop - 220), 9f, null, 0, true));
            var aura = KindsBKit.Child(grp.rt, FxShape.Glow, new Vector2(0, 0), new Vector2(520, 420), Fx.Hdr(Gold, 0), FxMat.Add(1.8f));
            var haft = KindsBKit.Child(grp.rt, null, new Vector2(0, 150), new Vector2(34, 260), new Color(Iron.r, Iron.g, Iron.b, 0), FxMat.Alpha());
            var head = KindsBKit.Child(grp.rt, null, Vector2.zero, new Vector2(260, 130), new Color(Iron.r, Iron.g, Iron.b, 0), FxMat.Alpha());
            var face = KindsBKit.Child(grp.rt, null, new Vector2(0, -50), new Vector2(250, 26), Fx.Hdr(WhiteGold, 0), FxMat.Add(3.5f));
            var sun = KindsBKit.Child(grp.rt, FxShape.Star, new Vector2(0, 5), new Vector2(150, 150), Fx.Hdr(Gold, 0), FxMat.Add(3f));
            grp.tick = (it, p) =>
            {
                float rise = Ease.OutCubic(s.Win(0.4f, 0.62f));   // late, so it climbs as the band shuts
                float drop = Ease.InCubic(s.Win(0.66f, 0.9f));
                float headY = Mathf.Lerp(HammerTop - 220, HammerTop, rise);
                float y = Mathf.Lerp(headY, Anvil.y + 65, drop);
                float tilt = Mathf.Lerp(-25, 0, rise) + 12 * (1 - drop) * s.Win(0.6f, 0.66f) * (1 - s.Win(0.66f, 0.72f));   // a small wind-back before the drop
                it.rt.anchoredPosition = new Vector2(540, y);
                it.rt.localRotation = Quaternion.Euler(0, 0, tilt);
                float a = s.Win(0.4f, 0.5f) * (1 - s.Win(1.0f, 1.15f));
                float heat = Mathf.Max(drop, 0.4f + 0.3f * Mathf.Sin(s.t * 20f) * rise);
                haft.color = new Color(Iron.r, Iron.g, Iron.b, a); head.color = new Color(Iron.r, Iron.g, Iron.b, a);
                face.color = Fx.Hdr(WhiteGold, a * heat);
                sun.color = Fx.Hdr(Color.Lerp(Gold, WhiteGold, drop), a * (0.6f + 0.4f * heat));
                aura.color = Fx.Hdr(Gold, a * (0.35f + 0.4f * drop));
            };
            hammer = grp;
        }

        public override void Tick(CineShot s)
        {
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, GoldFill, s.Win(0.12f, 0.45f));
            if (s.At(0.18f, "rain"))
            {
                // sparks rain from above the board through the wind-up
                var rain = Fx.Sparks(WhiteGold, Gold); rain.rate = 40; rain.duration = 0.45f; rain.count = 1; rain.radius = 520; rain.angle = 270; rain.arc = 30;
                rain.speedMin = 300; rain.speedMax = 600; rain.gravity = 1400; rain.lifeMin = 0.4f; rain.lifeMax = 0.7f; rain.sizeMin = 8; rain.sizeMax = 16;
                s.Own(Fx.Emit(FxLayer.Impact, new Vector2(540, 1680), rain));
            }
            if (s.At(0.6f, "glint")) s.Own(Fx.Glow(FxLayer.Impact, new Vector2(540, HammerTop), WhiteGold, 300, 0.2f, 3f));
            if (s.At(0.62f, "release"))
            {
                Fx.Glow(FxLayer.Impact, s.CardTop, WhiteGold, 300, 0.2f, 3f);
                s.Own(Fx.SpeedLines(FxLayer.Impact, Anvil, Gold, 16, 0.28f, 300, 1300, 2f));
            }
            // a falling-hammer smear in the last part of the drop
            if (s.t >= 0.74f && s.t < 0.9f && hammer != null && hammer.Alive && s.Once("smear"))
            {
                var y0 = hammer.rt.anchoredPosition.y;
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), new Vector2(540, y0), new Vector2(240, 300), Fx.Hdr(Gold, 0), FxMat.Add(2f), 9f, (it, p) =>
                {
                    if (hammer == null || !hammer.Alive) { it.img.color = Fx.Hdr(Gold, 0); return; }
                    var hy = hammer.rt.anchoredPosition.y;
                    it.rt.anchoredPosition = new Vector2(540, hy + 200);
                    it.rt.sizeDelta = new Vector2(220, 420);
                    it.img.color = Fx.Hdr(Gold, s.impacted ? 0 : 0.45f);
                }, 0, true));
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            // the boss: a heavy gold impact frame (storyboard IF 2), the rest of the weight lands on the anvil
            var at = s.Boss;
            Fx.ImpactFrame(GoldFill, at, WhiteGold, s.BossTargets, 2, false, 0.85f, kit: true);
            Fx.Glow(FxLayer.Impact, at, Gold, 460, 0.3f, 2.6f);
            Fx.Ring(FxLayer.Impact, at, Gold, 40, 360, 0.35f, 2.6f);
            var bs = Fx.Sparks(WhiteGold, Gold); bs.count = 14; Fx.Emit(FxLayer.Impact, at, bs);

            // the star: the hammer strikes the anvil
            s.S.Shake(6, Vector2.down); s.S.HitStop(3); s.S.Punch(Anvil, 1.1f); s.S.PostPulse(1f);
            Fx.Glow(FxLayer.Impact, Anvil, WhiteGold, 700, 0.28f, 4f, 0, 0.08f);
            Fx.Ring(FxLayer.Impact, Anvil, WhiteGold, 60, 900, 0.45f, 3.2f, false, 0, 0.22f);
            Fx.Ring(FxLayer.Impact, Anvil, Gold, 40, 640, 0.4f, 2.8f, true, 0.06f, 0.3f);
            Fx.Ring(FxLayer.Impact, Anvil + new Vector2(0, 40), WhiteGold, 30, 260, 0.3f, 3.2f);
            for (int side = 0; side < 2; side++)
            {
                var fan = Fx.Sparks(WhiteGold, Gold); fan.count = 30; fan.angle = side == 0 ? 12 : 168; fan.arc = 36; fan.speedMin = 900; fan.speedMax = 1900; fan.gravity = 1300; fan.lifeMin = 0.35f; fan.lifeMax = 0.6f;
                Fx.Emit(FxLayer.Impact, Anvil + new Vector2(0, 20), fan);
            }
            var up = Fx.Sparks(WhiteGold, Orange); up.count = 26; up.angle = 90; up.arc = 70; up.speedMin = 700; up.speedMax = 1500; up.gravity = 1600; up.lifeMin = 0.4f; up.lifeMax = 0.6f;
            Fx.Emit(FxLayer.Impact, Anvil + new Vector2(0, 30), up);
            var smoke = Fx.Smoke(new Color(0.2f, 0.15f, 0.1f, 0.55f)); smoke.count = 6; smoke.radius = 160; smoke.lifeMin = 0.4f; smoke.lifeMax = 0.6f; smoke.gravity = -200;
            Fx.Emit(FxLayer.Impact, Anvil + new Vector2(0, 40), smoke);
            Fx.Flash(Gold, 0.3f);
            BuildRim(s);

            // forge-gold frames stamped on every standing card
            var g = s.G;
            for (int i = 0; i < g.team.Length; i++)
            {
                if (!KindsBKit.Standing(g, i)) continue;
                var c = HeroesFx.Card(i);
                float d = 0.03f + 0.025f * Mathf.Abs(c.x - Anvil.x) / 200f;     // the clang travels out along the row
                s.Own(KindsBKit.CardFrame(i, Gold, 0.4f, 3f, 10, d));
                Fx.Glow(FxLayer.Impact, HeroesFx.CardTop(i), WhiteGold, 220, 0.25f, 3f, d);
                var gl = Fx.Glints(WhiteGold, Gold); gl.count = 3; gl.radius = 60; gl.sizeMin = 40; gl.sizeMax = 64;
                Fx.Emit(FxLayer.Impact, HeroesFx.CardTop(i), gl);
                s.fx.CardGlow(i, 0.5f);
            }
        }

        void BuildRim(CineShot s)
        {
            // the board frame as a glowing rim, cooling from white-gold to dull orange, then fading before the shot ends
            var grp = s.Own(s.S.Group(FxLayer.Impact, BoardC, 9f, null, 0, true));
            var half = BoardSize / 2; float th = 14;
            var bars = new Image[]
            {
                KindsBKit.Child(grp.rt, null, new Vector2(0, half.y), new Vector2(BoardSize.x + th, th), Fx.Hdr(WhiteGold, 0), FxMat.Add(3f)),
                KindsBKit.Child(grp.rt, null, new Vector2(0, -half.y), new Vector2(BoardSize.x + th, th), Fx.Hdr(WhiteGold, 0), FxMat.Add(3f)),
                KindsBKit.Child(grp.rt, null, new Vector2(half.x, 0), new Vector2(th, BoardSize.y + th), Fx.Hdr(WhiteGold, 0), FxMat.Add(3f)),
                KindsBKit.Child(grp.rt, null, new Vector2(-half.x, 0), new Vector2(th, BoardSize.y + th), Fx.Hdr(WhiteGold, 0), FxMat.Add(3f)),
            };
            var glow = KindsBKit.Child(grp.rt, FxShape.RingThin, Vector2.zero, BoardSize * 1.5f, Fx.Hdr(Gold, 0), FxMat.Add(1.5f));
            grp.tick = (it, p) =>
            {
                float since = s.SinceImpact;
                float cool = Mathf.Clamp01(since / 0.35f);
                float a = Ease.OutCubic(Mathf.Clamp01(since / 0.05f)) * (1 - s.Win(1.12f, 1.32f));
                var col = cool < 0.5f ? Color.Lerp(WhiteGold, Gold, cool * 2) : Color.Lerp(Gold, Orange, cool * 2 - 1);
                foreach (var b in bars) b.color = Fx.Hdr(col, a);
                glow.color = Fx.Hdr(col, 0.3f * a * (1 - cool));
                it.rt.localScale = Vector3.one * (1 + 0.025f * (1 - Ease.OutCubic(cool)));
            };
        }

        public override float ResultShotDelay => 0.15f;
    }
}
