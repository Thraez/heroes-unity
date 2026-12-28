using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// riposte (Orrin Stonevow, Shield Bash): he gives back what he blocked. The cracks the blocks struck into his shield
    /// (<see cref="OrrinShield"/>) light up one after the other in the band and grow hot as he coils. At the release (0.62) he
    /// throws a tower shield of stone and sunlight with those cracks on it: one block makes it bigger, three make it huge. It
    /// stands on the boss for a moment (0.9), splits and bursts, and leaves a crack of sun there. Then his own shield goes up
    /// (<see cref="SelfShield.Raise"/>). Fast effects: the same beats, shorter. Reduced motion: the shield fades in on the boss,
    /// nothing flies or shakes. Without the art it is Bulwark's storyboard with a bigger slam, as before.
    /// </summary>
    public sealed class Riposte : AbilityFx
    {
        public override string Kind => "riposte";
        readonly SelfShield wall = new SelfShield();
        static bool Art => FxArt.Usable(OrrinShield.Stone);
        const float Bow = 40;
        int n;

        static int Blocks(CineShot s) => s.preview ? 2 : s.hero != null ? Mathf.Clamp(s.hero.Blocks, 0, 3) : 0;
        static float Lean(CineShot s, RiposteTuning k) { var d = s.Boss - s.Launch; return (Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90) * k.lean; }

        public override void Begin(CineShot s) { wall.Begin(s); n = Blocks(s); OrrinShield.OnCast(s, n); }

        public override void Tick(CineShot s)
        {
            if (!Art) { wall.Tick(s); return; }
            if (s.t >= 0.12f && s.t < BandShot.Release) s.S.vignetteColor = Color.Lerp(Color.black, Tuning<SelfShieldTuning>.I.goldFill, s.Win(0.12f, 0.45f));
            if (s.impacted || !s.At(BandShot.Release, "release")) return;
            n = Blocks(s); Throw(s, Tuning<RiposteTuning>.I);
        }

        /// <summary>His shield flies to the boss, picking up speed, face to the viewer, with a crack of sun on it for each block.</summary>
        void Throw(CineShot s, RiposteTuning k)
        {
            Vector2 from = s.Launch, to = s.Boss; float a = BandShot.Release, b = BandShot.Hit, wide = k.ram[n];
            if (s.Calm) { KindsBKit.PathLine(s, from, to, s.core, a, b, Tuning<BandShotTuning>.I.calmLine); return; }
            s.S.Shake(1 + n / 2, Vector2.up); s.Emit(FxLayer.Impact, from, BandShot.Wake(s, Tuning<BandShotTuning>.I.puff * (1 + 0.5f * n), 1.2f, true));
            var mid = BandShot.Bend(from, to, Bow);
            Vector2 Now() { float q = s.Win(a, b), u = 0.25f * q + 0.75f * q * q, v = 1 - u; return v * v * from + 2 * v * u * mid + u * u * to; }
            s.Trail(FxLayer.Impact, Now, ElementFx.Alive(BandShot.Wake(s, k.wake.x + k.wake.y * n, 1.1f + 0.2f * n)), b);
            float turn = Lean(s, k);
            var box = s.Own(s.S.Group(FxLayer.Impact, from, 9f, null, 0, true)); var glow = FxArt.Pick("fx-glow");
            var halo = OrrinShield.Pic(box.rt, glow != null ? glow : FxTex.Get(FxShape.Glow), FxMat.Add(1.2f)); halo.rectTransform.sizeDelta = Vector2.one * wide * k.halo.x;
            var face = OrrinShield.Pic(box.rt, FxArt.Get(OrrinShield.Stone, 0), FxMat.Alpha()); face.rectTransform.sizeDelta = new Vector2(wide, wide / FxArt.Aspect(OrrinShield.Stone));
            var cracks = new Image[n];
            for (int i = 0; i < n; i++)
            {
                cracks[i] = OrrinShield.Pic(box.rt, FxArt.Get(OrrinShield.Dent, i), FxMat.Alpha(1.1f)); var rt = cracks[i].rectTransform; rt.sizeDelta = Vector2.one * wide * 0.78f;
                rt.anchoredPosition = wide * (i == 0 ? new Vector2(0, 0.02f) : i == 1 ? new Vector2(0.13f, 0.5f) : new Vector2(-0.12f, -0.47f));
            }
            box.tick = (it, p) =>
            {
                float q = s.Win(a, b), on = s.impacted ? 0 : Mathf.Clamp01(q * 12);
                it.rt.anchoredPosition = Now(); it.rt.localRotation = Quaternion.Euler(0, 0, turn + 26 * (1 - Ease.OutCubic(q * 1.6f)) * (turn < 0 ? 1 : -1));
                it.rt.localScale = Vector3.one * Mathf.Lerp(k.grow.x, 1, Ease.OutCubic(q * 1.4f)) * Mathf.Lerp(1, k.grow.y, Ease.InQuad(Ease.Win(q, 0.7f, 1)));
                face.color = new Color(1, 1, 1, on); halo.color = Fx.Hdr(k.sun, on * k.halo.y * (0.6f + 0.2f * n)); foreach (var c in cracks) c.color = new Color(1, 1, 1, on);
            };
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            if (sp != null) n = Mathf.Clamp(sp.Int("n"), 0, 3);
            if (!Art) { Old(s, sp); return; }
            AbilityNotes.Show(s, sp); if (s.S == null) return;
            var k = Tuning<RiposteTuning>.I; var S = s.S; var at = s.Boss; bool calm = s.Calm, fast = s.Fast;
            float wide = k.ram[n], stand = calm ? 0.45f : k.stand[n] * (fast ? 0.7f : 1), lean = calm ? 0 : Lean(s, k);
            // it stands on the boss, cracked through
            var size = new Vector2(wide, wide / FxArt.Aspect(OrrinShield.Stone)) * k.grow.y;
            void Still(Material mat, float life, System.Action<FxItem, float> tick) => S.Sprite(FxLayer.Impact, FxArt.Get(OrrinShield.Stone, 1), at, size, new Color(1, 1, 1, 0), mat, life, tick, 0, true).rt.localRotation = Quaternion.Euler(0, 0, lean);
            Still(FxMat.Alpha(), stand, (it, p) =>
            {
                it.img.color = new Color(1, 1, 1, calm ? Ease.Win(p, 0, 0.15f) * (1 - Ease.Win(p, 0.6f, 1)) : 1); if (calm) return;
                it.rt.localScale = Vector3.one * Mathf.Lerp(1.12f, 0.98f, Ease.OutCubic(p)); it.rt.anchoredPosition = at + new Vector2(Mathf.Sin(p * 19) * (2 + 2 * n) * (1 - p), 0);
            });
            Still(FxMat.Silhouette(1.1f, true), stand + 0.05f, (it, p) => it.img.color = Fx.Hdr(k.pale, (calm ? 0.3f : 0.75f) * (1 - Ease.OutQuad(p))));
            KindsBKit.PushBoss(s, BandShot.Arrive(s.Launch, at, Bow), Tuning<BandShotTuning>.I.push * (k.push.x + k.push.y * n), 0.4f + 0.05f * n);
            S.HitStop(n >= 2 ? 2 : 1); S.PostPulse(0.5f + 0.15f * n); S.Shake(k.shake[n], Vector2.up); S.Punch(at, 0.4f + 0.2f * n);
            ElementFx.Flash(FxLayer.Impact, at, k.flash[n] * 0.7f, 0.3f);
            // the blocks go off with it
            if (!calm) S.After(stand, () =>
            {
                if (n > 0)
                {
                    ElementFx.Flash(FxLayer.Impact, at, k.flash[n], 0.42f, 25); S.Shake(k.shake[n] - 1, Vector2.up);
                    Fx.ArtRing(FxLayer.Impact, at, k.sun, wide * 0.4f, wide * (k.ring.x + k.ring.y * n), 0.36f, 1.2f, true);
                }
                Fx.Flip(FxLayer.Impact, OrrinShield.Ram, at, wide * k.grow.y * k.burstWide, (k.burst.x + k.burst.y * n) * (fast ? 0.75f : 1), null, lean, 1, 0, true);
                var b = Fx.Shards(Color.white, Color.white).Count(Mathf.RoundToInt((k.chips.x + k.chips.y * n) * (fast ? 0.6f : 1))); b.additive = false; b.shrink = false; b.gravity = 1900; b.speedMin = 260; b.speedMax = 640 + 200 * n;
                b.sizeMin = 24; b.sizeMax = 48 + 8 * n; b.radius = wide * 0.3f; b.lifeMin = 0.45f; b.lifeMax = 0.85f; b.angle = 90; b.arc = 230; b.real = true;
                Fx.Emit(FxLayer.Impact, at, b.Art("colossus-debris", 1.1f, 1f));
            }, true);
            // and cracks of sun stay on the boss for a moment, one for each block
            for (int i = 0; i < Mathf.Max(1, n); i++)
            {
                var it0 = S.Sprite(FxLayer.Impact, FxArt.Get(OrrinShield.Dent, i), at, Vector2.one * wide * k.scar.x * (n == 0 ? 0.6f : 0.62f + 0.19f * i), new Color(1, 1, 1, 0), FxMat.Alpha(), k.scar.y * (fast || calm ? 0.7f : 1), (it, p) =>
                {
                    it.rt.localScale = Vector3.one * (calm ? 0.8f : 0.5f + 0.5f * Ease.OutCubic(p * 5)); it.img.color = new Color(1, 1, 1, 0.95f * Ease.Win(p, 0, 0.06f) * (1 - Ease.InQuad(Ease.Win(p, 0.3f, 1))));
                }, stand + 0.02f * i, true);
                it0.rt.localRotation = Quaternion.Euler(0, 0, lean + 47 * i);
            }
            SelfShield.Raise(s, fast ? k.raise * 0.6f : k.raise);
        }

        /// <summary>Without the stone shield: Bulwark's hit and a slam that grows with the blocks.</summary>
        void Old(CineShot s, GameEvent sp)
        {
            wall.Impact(s, sp); AbilityNotes.Show(s, sp); if (s.S == null) return;
            float k = sp != null ? n / 3f : s.preview ? 0.67f : 0; if (k <= 0) return;
            var u = Tuning<SelfShieldTuning>.I; var at = s.Boss;
            var chips = Fx.Shards(u.sandDark, u.sand).Count(Mathf.RoundToInt(u.bossChips * 1.5f * k)); chips.sizeMin = u.bossChipSizeMin; chips.sizeMax = u.bossChipSizeMax * (1 + 0.5f * k);
            Fx.Emit(FxLayer.Impact, at, chips);
            BandShot.Burst(FxLayer.Impact, at, "sun-flare", 0, u.bossGlowSize * (1 + 0.9f * k) * 1.2f, 0.45f, 30);
            s.S.Shake(k > 0.5f ? 5 : 4, Vector2.up); s.S.Punch(at, 0.4f + 0.6f * k);
        }

        public override float ResultShotDelay => wall.ResultShotDelay;
    }
}
