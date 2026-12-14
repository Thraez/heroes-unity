using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// stun (Dawn Kestrel, Glare). Storyboard section 5, FAST column: a brass mirror catches the sun and a four-point
    /// flare builds behind her with turning lens rays under a white-gold vignette; at the cut a hard beam of light
    /// snaps from the card to the boss's eyes and holds; impact is a blinding white-gold flash, IF in gold with the boss
    /// as a white silhouette, S4, H2, and the boss reels back. Result: a ring of sun pips circles over its head (dazed)
    /// and a "+N MOVES" chip tells the player its attack was pushed back.
    /// </summary>
    public sealed class Stun : AbilityFx
    {
        public override string Kind => "stun";
        static readonly Color Gold = new Color(1f, 0.82f, 0.3f);
        static readonly Color White = new Color(1f, 0.98f, 0.9f);
        static readonly Vector2 Mirror = new Vector2(80, 260);
        FxItem beam, beamCore;

        public override void Begin(CineShot s)
        {
            if (s.charImg == null) return;
            var host = s.charImg;
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 10, Fx.Hdr(Gold, 0), FxMat.Add(2.2f), 9f, (it, p) =>
            {
                if (host == null) return;
                float k = Ease.InQuad(s.Win(0.1f, 0.58f)) * (1 - s.Win(0.6f, 0.66f));
                it.rt.anchoredPosition = s.ToPlay(host, Mirror);
                it.rt.sizeDelta = Vector2.one * (200 + 700 * k);
                it.img.color = Fx.Hdr(Gold, 0.85f * k);
            }, 0, true));
            // lens rays: two crossed flares turning against each other
            for (int i = 0; i < 2; i++)
            {
                float dirn = i == 0 ? 1 : -1;
                s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Star), Vector2.zero, Vector2.one * 10, Fx.Hdr(White, 0), FxMat.Add(3.5f), 9f, (it, p) =>
                {
                    if (host == null) return;
                    float k = Ease.InQuad(s.Win(0.12f, 0.58f)) * (1 - s.Win(0.6f, 0.66f));
                    it.rt.anchoredPosition = s.ToPlay(host, Mirror);
                    it.rt.localRotation = Quaternion.Euler(0, 0, dirn * s.t * 60f + (dirn < 0 ? 45 : 0));
                    it.rt.sizeDelta = Vector2.one * (120 + 560 * k) * (dirn < 0 ? 0.7f : 1f);
                    it.img.color = Fx.Hdr(White, k);
                }, 0, true));
            }
        }

        static void Stretch(FxItem it, Vector2 a, Vector2 b, float width)
        {
            var d = b - a;
            it.rt.pivot = new Vector2(0, 0.5f);
            it.rt.anchoredPosition = a;
            it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            it.rt.sizeDelta = new Vector2(d.magnitude, width);
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;   // every beat here is wind-up or release
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, Gold * 0.6f, s.Win(0.15f, 0.55f));
            if (s.charImg != null && s.At(0.4f, "glint"))
                s.Own(Fx.Emit(FxLayer.CineFront, s.ToPlay(s.charImg, Mirror), Fx.Glints(White, Gold)));

            if (s.At(0.62f, "release"))
            {
                // the beam: snaps out from the card to the boss in 60 ms and holds, thickening toward impact
                var from = s.CardTop + new Vector2(0, 20);
                Fx.Glow(FxLayer.Impact, from, White, 360, 0.2f, 4f);
                Fx.Emit(FxLayer.Impact, from, Fx.Glints(White, Gold));
                beam = s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), from, Vector2.one, Fx.Hdr(Gold, 0), FxMat.Add(2.4f), 9f, (it, p) =>
                {
                    float reach = Ease.OutExpo(s.Win(0.62f, 0.68f));
                    float w = 70 + 60 * s.Win(0.68f, 0.9f);
                    Stretch(it, from, Vector2.Lerp(from, s.Boss, reach), w);
                    float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, 0.02f, 0.12f) : 1;
                    it.img.color = Fx.Hdr(Gold, 0.9f * fade);
                }, 0, true));
                beamCore = s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Square), from, Vector2.one, Fx.Hdr(White, 0), FxMat.Add(4f), 9f, (it, p) =>
                {
                    float reach = Ease.OutExpo(s.Win(0.62f, 0.68f));
                    float flick = 0.8f + 0.2f * Mathf.PerlinNoise(s.t * 40f, 0.5f);
                    Stretch(it, from, Vector2.Lerp(from, s.Boss, reach), (8 + 8 * s.Win(0.68f, 0.9f)) * flick);
                    float fade = s.impacted ? 1 - Ease.Win(s.SinceImpact, 0f, 0.08f) : 1;
                    it.img.color = Fx.Hdr(White, fade);
                }, 0, true));
                s.S.Shake(2, Vector2.up);
            }
            if (s.At(0.68f, "strike"))
            {
                // where the beam meets the boss it burns a hot spot that grows to impact
                s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Star), s.Boss, Vector2.one * 10, Fx.Hdr(White, 0), FxMat.Add(4f), 9f, (it, p) =>
                {
                    float k = s.Win(0.68f, 0.9f) * (s.impacted ? 0 : 1);
                    it.rt.sizeDelta = Vector2.one * (120 + 260 * k);
                    it.rt.localRotation = Quaternion.Euler(0, 0, s.t * 120f);
                    it.img.color = Fx.Hdr(White, Mathf.Min(1, k * 2));
                }, 0, true));
            }
        }

        // held marks fade over the last frames of the shot instead of popping off when it is cut at t 1.35
        static FxItem Held(CineShot s, FxItem it)
        {
            if (it == null) return null;
            var inner = it.tick;
            it.tick = (x, p) => { inner?.Invoke(x, p); float k = 1 - s.Win(1.26f, 1.34f); if (k < 1) { var c = x.img.color; c.a *= k; x.img.color = c; } };
            return it;
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var at = s.Boss;
            Fx.ImpactFrame(s.shadow, at, Gold, s.BossTargets, 2, kit: true);
            s.S.Shake(4, Vector2.up);
            s.S.HitStop(2);
            s.S.Punch(at, 0.8f);
            s.S.PostPulse(1f);
            // the boss reels: rocks back hard and wobbles off-balance
            var view = s.fx != null && s.fx.Boss != null ? s.fx.Boss.View : null;
            if (view != null)
            {
                view.Key(new BossPose { dy = 26, rot = 9, sx = -0.04f, sy = 0.05f }, 0.06f, 0.08f, 0.18f);
                view.Key(new BossPose { rot = -6, dx = -10 }, 0.1f, 0.04f, 0.2f, 0.26f);
            }

            Fx.Glow(FxLayer.Impact, at, White, 1100, 0.3f, 4f, 0, 0.06f);
            Fx.Glow(FxLayer.Impact, at, Gold, 1500, 0.45f, 2f, 0, 0.1f);
            Fx.Ring(FxLayer.Impact, at, White, 50, 480, 0.3f, 3.5f, true);
            Fx.Ring(FxLayer.Impact, at, Gold, 40, 360, 0.35f, 3f, false, 0.05f);
            Fx.Emit(FxLayer.Impact, at, Fx.Glints(White, Gold).Count(12));
            var rays = Fx.Sparks(White, Gold); rays.count = 22; rays.gravity = 0; rays.speedMin = 900; rays.speedMax = 1600; rays.lifeMax = 0.4f;
            Fx.Emit(FxLayer.Impact, at, rays);

            // result: the dazed ring, sun pips circling over its head
            var halo = at + new Vector2(0, 240);
            const int pips = 5;
            for (int i = 0; i < pips; i++)
            {
                int n = i;
                s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Star), halo, Vector2.one * 10, Fx.Hdr(Gold, 0), FxMat.Add(3.5f), 9f, (it, p) =>
                {
                    float since = s.SinceImpact;
                    float k = Ease.OutBack(Ease.Win(since, 0.08f, 0.2f), 2f);
                    float ang = n * 360f / pips + since * 420f;
                    float front = Mathf.Sin(ang * Mathf.Deg2Rad);   // the near half of the ellipse is bigger and brighter
                    it.rt.anchoredPosition = halo + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad) * 150, front * 36);
                    it.rt.sizeDelta = Vector2.one * (46 - 14 * front) * k;
                    it.rt.localRotation = Quaternion.Euler(0, 0, since * 300f);
                    it.img.color = Fx.Hdr(Color.Lerp(Gold, White, 0.3f), Mathf.Clamp01(k) * (0.75f - 0.25f * front));
                }, 0, true)));
            }
            s.Own(Held(s, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.RingThin), halo, Vector2.one * 10, Fx.Hdr(Gold, 0), FxMat.Add(2.4f), 9f, (it, p) =>
            {
                float k = Ease.OutCubic(Ease.Win(s.SinceImpact, 0.08f, 0.2f));
                it.rt.sizeDelta = new Vector2(320, 80) * k;
                it.img.color = Fx.Hdr(Gold, 0.6f * k);
            }, 0, true)));
            if (s.fx != null && s.fx.Numbers != null)
                s.fx.Numbers.Pop("+" + Mathf.RoundToInt((float)s.sp.Pow) + " MOVES", halo + new Vector2(0, -70), Gold, 46, 0.55f, 40, 1.5f, FxLayer.Numbers, 0.14f);
            Fx.Flash(White, 0.6f);
        }
    }
}
