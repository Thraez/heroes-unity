using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// nuke (Vessa Coalheart, Kiln Burst). Storyboard section 4, FAST column: the kiln lantern on her shoulder flares
    /// white-hot while heat motes spiral in under an ember vignette; at the cut one slow white-orange bolt with a long
    /// trail and a muzzle flare crosses to the boss; impact frame in oxblood with the boss as a white silhouette, S6 shake,
    /// H3 hit-stop, a ground shock ring, rays, 36 sparks, then smoke rolling up off the boss. One bolt, one number.
    /// This is the quality bar the other kinds follow.
    /// </summary>
    public sealed class Nuke : AbilityFx
    {
        public override string Kind => "nuke";
        static readonly Color Heat = new Color(1f, 0.353f, 0.102f);   // #ff5a1a
        static readonly Color WhiteHot = new Color(1f, 0.93f, 0.8f);
        static readonly Color Oxblood = new Color(0.353f, 0.102f, 0.078f); // #5a1a14
        // the lantern on her shoulder, in the char image's local px (1000 x 1500 rect, centre origin)
        static readonly Vector2 Lantern = new Vector2(-250, 400);
        FxItem bolt, core;

        public override void Begin(CineShot s)
        {
            // the kiln core: grows and throbs on the lantern, follows the band art
            if (s.charImg != null)
            {
                var host = s.charImg;
                core = s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 10, Fx.Hdr(WhiteHot, 0), FxMat.Add(3.5f), 9f, (it, p) =>
                {
                    if (host == null) return;
                    it.rt.anchoredPosition = s.ToPlay(host, Lantern);
                    float grow = Ease.OutCubic(s.Win(0.12f, 0.58f));
                    float throb = 1 + 0.12f * Mathf.Sin(s.t * 38f) * grow;
                    float fade = 1 - s.Win(0.6f, 0.68f);
                    it.rt.sizeDelta = Vector2.one * (60 + 420 * grow) * throb;
                    it.img.color = Fx.Hdr(Color.Lerp(Heat, WhiteHot, grow), fade * Mathf.Min(1, grow * 1.5f));
                }, 0, true));
            }
        }

        public override void Tick(CineShot s)
        {
            if (s.charImg != null && s.At(0.18f, "motes"))
            {
                var at = s.ToPlay(s.charImg, Lantern);
                var m = Fx.Motes(Heat, WhiteHot); m.count = 24; m.inward = 320; m.orbit = 260; m.lifeMin = 0.4f; m.lifeMax = 0.5f; m.sizeMin = 10; m.sizeMax = 20;
                s.Own(Fx.Emit(FxLayer.CineFront, at, m));
            }
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Heat * 0.6f, s.Win(0.15f, 0.5f));

            if (s.At(0.62f, "release"))
            {
                // muzzle flare off the casting card, then one slow bolt to the boss
                var from = s.CardTop + new Vector2(0, 20);
                Fx.Glow(FxLayer.Impact, from, WhiteHot, 420, 0.22f, 4f);
                Fx.Ring(FxLayer.Impact, from, Heat, 30, 200, 0.25f, 3f);
                var spray = Fx.Sparks(Heat, WhiteHot); spray.count = 16; spray.angle = 90; spray.arc = 70; spray.gravity = 600;
                Fx.Emit(FxLayer.Impact, from, spray);
                bolt = s.Own(Fx.Bolt(FxLayer.Impact, from, s.Boss, WhiteHot, 0.27f, 150, 60, null, FxShape.Glow, 4.5f, 14, 0, true, true));
                s.S.Shake(2, Vector2.up);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            if (bolt != null && bolt.Alive) Object.Destroy(bolt.go);
            var at = s.Boss;
            Fx.ImpactFrame(Oxblood, at, WhiteHot, s.BossTargets, 2, kit: true);
            s.S.Shake(6, Vector2.up);
            s.S.HitStop(3);
            s.S.Punch(at, 1.4f);
            s.S.PostPulse(1f);

            Fx.Glow(FxLayer.Impact, at, WhiteHot, 900, 0.35f, 4f, 0, 0.08f);
            Fx.Glow(FxLayer.Impact, at, Heat, 1300, 0.5f, 2.2f, 0, 0.1f);
            // ground shock ring (flattened) plus two round rings 60 ms apart
            Fx.Ring(FxLayer.Impact, at + new Vector2(0, -170), Heat, 60, 700, 0.45f, 3f, false, 0, 0.3f);
            Fx.Ring(FxLayer.Impact, at, WhiteHot, 50, 520, 0.35f, 3.5f);
            Fx.Ring(FxLayer.Impact, at, Heat, 40, 440, 0.35f, 3f, true, 0.06f);

            var sparks = Fx.Sparks(WhiteHot, Heat); sparks.count = 36; sparks.speedMax = 1700;
            Fx.Emit(FxLayer.Impact, at, sparks);
            var embers = Fx.Embers(Heat, WhiteHot); embers.count = 40; embers.radius = 160; embers.speedMax = 320;
            Fx.Emit(FxLayer.Impact, at, embers);
            var chips = Fx.Shards(new Color(0.25f, 0.1f, 0.06f), Heat).Count(14);
            Fx.Emit(FxLayer.Impact, at, chips);
            // result: smoke rolls up off the boss
            s.S.After(0.1f, () =>
            {
                var smoke = Fx.Smoke(new Color(0.16f, 0.1f, 0.09f, 0.75f)); smoke.count = 12; smoke.radius = 140; smoke.gravity = -260;
                Fx.Emit(FxLayer.Impact, at + new Vector2(0, 40), smoke);
                Fx.Emit(FxLayer.Impact, at, Fx.Embers(Heat, WhiteHot).Count(20));
            });
            Fx.Flash(Heat, 0.35f);
        }
    }
}
