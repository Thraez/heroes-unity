using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// selfshield (Orrin Stonevow, Bulwark). Storyboard section 6, FAST column: a dusty sun haze gathers on his own card
    /// only while sandstone grit drifts in. At the cut two sandstone pillars drop either side of his card (small thuds at
    /// 0.76 and 0.83), then a heavy sun-carved slab falls from high above and slams onto the card at the impact: dust
    /// rolls out along the floor, gold rays burst through the cracks round the slab, a flattened ground ring. The boss
    /// takes a gold-fill shield bash (one beat, S3, H1). Neighbour cards get only a faint brass outline (his guard
    /// passive): every other card stays untouched, which is the point.
    /// </summary>
    public sealed class SelfShield : AbilityFx
    {
        public override string Kind => "selfshield";
        static readonly Color Sun = new Color(1f, 0.78f, 0.3f);
        static readonly Color SunWhite = new Color(1f, 0.95f, 0.78f);
        static readonly Color Sand = new Color(0.72f, 0.58f, 0.38f);
        static readonly Color SandDark = new Color(0.46f, 0.35f, 0.2f);
        static readonly Color Brass = new Color(0.85f, 0.62f, 0.3f);
        static readonly Color GoldFill = new Color(0.29f, 0.2f, 0.06f);   // #4a3410

        public override void Begin(CineShot s)
        {
            // sun haze on his card, growing through the wind-up
            var c = s.Card;
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), c, Vector2.one * 10, Fx.Hdr(Sun, 0), FxMat.Add(1.8f), 9f, (it, p) =>
            {
                float grow = Ease.OutCubic(s.Win(0.15f, 0.6f));
                float flick = 1 + 0.06f * Mathf.Sin(s.t * 30f);
                it.rt.sizeDelta = new Vector2(320, 520) * (0.5f + 0.5f * grow) * flick;
                it.img.color = Fx.Hdr(Sun, 0.8f * grow * (1 - s.Win(0.88f, 0.95f)));
            }, 0, true));
        }

        /// <summary>A falling stone block (body, lighter face, carved sun) that lands on <paramref name="land"/> at <paramref name="t1"/>.</summary>
        void Slab(CineShot s, Vector2 land, Vector2 size, float t0, float t1, float fallH, bool carved)
        {
            var grp = s.Own(s.S.Group(FxLayer.Impact, land + Vector2.up * fallH, 9f, null, 0, true));
            var shadow = KindsBKit.Child(grp.rt, FxShape.Glow, new Vector2(0, -size.y * 0.5f), new Vector2(size.x * 1.6f, 60), new Color(0, 0, 0, 0), FxMat.Alpha());
            var body = KindsBKit.Child(grp.rt, FxShape.Square, Vector2.zero, size, new Color(SandDark.r, SandDark.g, SandDark.b, 0), FxMat.Alpha());
            var face = KindsBKit.Child(grp.rt, FxShape.Square, new Vector2(0, 4), size * 0.84f, new Color(Sand.r, Sand.g, Sand.b, 0), FxMat.Alpha());
            UnityEngine.UI.Image sun = null, crack1 = null, crack2 = null;
            if (carved)
            {
                sun = KindsBKit.Child(grp.rt, FxShape.Star, new Vector2(0, 20), Vector2.one * size.x * 0.75f, Fx.Hdr(Sun, 0), FxMat.Add(2.6f));
                crack1 = KindsBKit.Child(grp.rt, FxShape.Streak, new Vector2(-30, -50), new Vector2(110, 14), Fx.Hdr(SunWhite, 0), FxMat.Add(3f), 115);
                crack2 = KindsBKit.Child(grp.rt, FxShape.Streak, new Vector2(35, -10), new Vector2(90, 12), Fx.Hdr(SunWhite, 0), FxMat.Add(3f), -60);
            }
            grp.tick = (it, p) =>
            {
                float k = Ease.InQuad(s.Win(t0, t1));                       // accelerates into the card
                float landed = s.t >= t1 ? s.t - t1 : -1;
                float squash = landed >= 0 ? 1 - 0.08f * (1 - Ease.OutCubic(Mathf.Clamp01(landed / 0.1f))) : 1;
                it.rt.anchoredPosition = land + Vector2.up * fallH * (1 - k);
                it.rt.localScale = new Vector3(2 - squash, squash, 1);
                float a = (s.t >= t0 ? 1 : 0) * (1 - s.Win(1.1f, 1.32f));
                body.color = new Color(SandDark.r, SandDark.g, SandDark.b, a);
                face.color = new Color(Sand.r, Sand.g, Sand.b, a);
                shadow.color = new Color(0, 0, 0, 0.45f * a * k);
                if (carved)
                {
                    float burst = landed >= 0 ? 1 - Ease.OutCubic(Mathf.Clamp01(landed / 0.35f)) : 0;
                    float lit = 0.35f + 0.65f * burst;
                    sun.color = Fx.Hdr(Color.Lerp(Sun, SunWhite, burst), a * lit);
                    crack1.color = crack2.color = Fx.Hdr(SunWhite, a * (landed >= 0 ? 0.5f + 0.5f * burst : 0));
                }
            };
        }

        public override void Tick(CineShot s)
        {
            if (s.t >= 0.12f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, GoldFill, s.Win(0.12f, 0.45f));
            if (s.At(0.2f, "grit"))
            {
                var m = Fx.Motes(Sand, Sun); m.count = 18; m.shape = FxShape.Square; m.inward = 220; m.orbit = 90; m.sizeMin = 6; m.sizeMax = 12; m.lifeMin = 0.4f; m.lifeMax = 0.5f; m.intensity = 2f;
                s.Own(Fx.Emit(FxLayer.Impact, s.Card, m));
            }
            if (s.At(0.62f, "release"))
            {
                var c = s.Card;
                Fx.Glow(FxLayer.Impact, s.CardTop, SunWhite, 300, 0.2f, 3f);
                Slab(s, c + new Vector2(-100, -40), new Vector2(54, 330), 0.62f, 0.76f, 700, false);
                Slab(s, c + new Vector2(100, -40), new Vector2(54, 330), 0.66f, 0.83f, 700, false);
                Slab(s, c + new Vector2(0, 10), new Vector2(200, 300), 0.7f, 0.9f, 900, true);
            }
            if (s.At(0.76f, "thudL")) Thud(s, s.Card + new Vector2(-100, -205), false);
            if (s.At(0.83f, "thudR")) Thud(s, s.Card + new Vector2(100, -205), false);
        }

        void Thud(CineShot s, Vector2 at, bool big)
        {
            var dust = Fx.Smoke(new Color(0.55f, 0.44f, 0.28f, big ? 0.7f : 0.5f)); dust.count = big ? 10 : 4; dust.radius = big ? 120 : 40;
            dust.sizeMin = big ? 80 : 50; dust.sizeMax = big ? 150 : 80; dust.lifeMin = 0.35f; dust.lifeMax = big ? 0.6f : 0.45f; dust.gravity = -60;
            dust.angle = 90; dust.arc = 160; dust.speedMin = big ? 150 : 80; dust.speedMax = big ? 420 : 200;
            Fx.Emit(FxLayer.Impact, at, dust);
            var grit = Fx.Shards(SandDark, Sand).Count(big ? 12 : 5); grit.angle = 90; grit.arc = 140; grit.sizeMin = 8; grit.sizeMax = 18; grit.speedMax = big ? 800 : 500;
            Fx.Emit(FxLayer.Impact, at, grit);
            s.S.Shake(big ? 3 : 1, Vector2.down);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            // the boss: a gold-fill shield bash, light
            var at = s.Boss;
            Fx.ImpactFrame(GoldFill, at, SunWhite, s.BossTargets, 1, kit: true);
            s.S.HitStop(1); s.S.PostPulse(0.6f);
            Fx.Glow(FxLayer.Impact, at, Sun, 520, 0.3f, 3f);
            Fx.Ring(FxLayer.Impact, at, SunWhite, 50, 420, 0.35f, 3f);
            var chips = Fx.Shards(SandDark, Sand).Count(10);
            Fx.Emit(FxLayer.Impact, at, chips);

            // the star: the slab lands on his card
            var c = s.Card;
            Thud(s, c + new Vector2(0, -200), true);
            s.S.Punch(c, 0.5f);
            Fx.Ring(FxLayer.Impact, c + new Vector2(0, -205), Sun, 60, 420, 0.4f, 2.8f, false, 0, 0.25f);
            Fx.Ring(FxLayer.Impact, c, SunWhite, 60, 260, 0.3f, 3f, true);
            Fx.Glow(FxLayer.Impact, c, SunWhite, 520, 0.3f, 3.2f, 0, 0.1f);
            // gold rays through the cracks
            for (int i = 0; i < 9; i++)
            {
                float ang = 90 + (i - 4) * 22 + Fx.Rand(-6, 6);
                float len = Fx.Rand(260, 420);
                s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), c + new Vector2(0, 20), new Vector2(len, 34), Fx.Hdr(Sun, 0), FxMat.Add(2.8f), 0.38f, (it, p) =>
                {
                    float grow = Ease.OutCubic(Ease.Win(p, 0, 0.3f));
                    it.rt.pivot = new Vector2(0, 0.5f);
                    it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                    it.rt.sizeDelta = new Vector2(len * grow, 34 * (1 - 0.6f * p));
                    it.img.color = Fx.Hdr(Color.Lerp(SunWhite, Sun, p), 1 - Ease.InQuad(p));
                }, 0, true);
            }
            var sparks = Fx.Sparks(SunWhite, Sun); sparks.count = 16; sparks.angle = 90; sparks.arc = 140; sparks.speedMax = 1000;
            Fx.Emit(FxLayer.Impact, c, sparks);
            s.fx.CardGlow(s.slot, 0.6f);
            // the guard passive: a faint brass outline on the neighbours, nothing more
            for (int d = -1; d <= 1; d += 2)
                if (KindsBKit.Standing(s.G, s.slot + d)) s.Own(KindsBKit.CardFrame(s.slot + d, Brass, 0.45f, 1.5f, 4, 0.08f));
        }

        public override float ResultShotDelay => 0.15f;
    }
}
