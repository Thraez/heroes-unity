using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Bosses
{
    /// <summary>
    /// The Hollow Colossus (Grove). Art direction section 3: a huge hollow trunk of a body with a splintered crown, one
    /// oversized bark arm, no head, a single glowing knot for an eye. Dead bark and moss outside; rot-violet light inside
    /// the hollow and the knot. Strike: the knot swivels to the card, the arm rears and a giant bark fist drops down that
    /// column. Sweep: the arm swings flat across the row shedding splinters. Mega (Hollow Crush): the arm tears back like
    /// a drawn root with moss burning, then a fist 1.5 cards wide.
    /// </summary>
    public sealed class Colossus : BossView
    {
        public override string BossName => "The Hollow Colossus";

        static readonly Color Bark = new Color(0.30f, 0.24f, 0.18f), BarkDark = new Color(0.13f, 0.10f, 0.08f);
        static readonly Color Moss = new Color(0.36f, 0.56f, 0.22f), MossLit = new Color(0.56f, 0.83f, 0.37f);
        static readonly Color Rot = new Color(0.76f, 0.36f, 1f);   // #c25bff
        static Sprite trunkSp, armSp, fistSp;

        Image trunk, trunkFlash, arm, armFlash, rotLight, eye, eyeCore, aura;
        RectTransform armRt; float armRot, armTarget, armVel; Vector2 eyeOff;
        ParticleSystem leaves;
        float megaGlow;
        static readonly Vector2 Shoulder = new Vector2(120, 120), EyeAt = new Vector2(10, 150), Hollow = new Vector2(-20, 10);

        protected override void Build()
        {
            if (trunkSp == null) Paint();
            aura = Part("Aura", FxTex.Get(FxShape.Glow), new Vector2(0, 10), new Vector2(760, 640), null, FxMat.Add(1.3f), null, Fx.Hdr(new Color(0.25f, 0.4f, 0.15f), 0.55f));
            Part("Shadow", FxTex.Get(FxShape.Glow), new Vector2(10, -270), new Vector2(520, 90), null, FxMat.Alpha(), null, new Color(0, 0, 0, 0.7f));
            rotLight = Part("RotLight", FxTex.Get(FxShape.Glow), Hollow, new Vector2(260, 330), null, FxMat.Add(2.6f), null, Fx.Hdr(Rot, 0.9f));
            trunk = Part("Trunk", trunkSp, new Vector2(-20, -20), new Vector2(390, 520));
            trunkFlash = Part("TrunkFlash", trunkSp, new Vector2(-20, -20), new Vector2(390, 520), null, FxMat.Silhouette(2f), null, new Color(1, 1, 1, 0));
            // the hollow's inner glow sits over the dark cavity painted into the trunk
            Part("HollowGlow", FxTex.Get(FxShape.Glow), Hollow + new Vector2(0, -30), new Vector2(150, 200), null, FxMat.Add(3f), null, Fx.Hdr(Rot, 0.8f));
            eye = Part("Knot", FxTex.Get(FxShape.Glow), EyeAt, new Vector2(120, 120), null, FxMat.Add(3f), null, Fx.Hdr(Rot, 1));
            eyeCore = Part("KnotCore", FxTex.Get(FxShape.Dot), EyeAt, new Vector2(30, 30), null, FxMat.Add(4f), null, Fx.Hdr(new Color(1f, 0.85f, 1f), 1));
            arm = Part("Arm", armSp, Shoulder, new Vector2(240, 480), new Vector2(0.5f, 0.92f));
            armRt = arm.rectTransform;
            armFlash = Part("ArmFlash", armSp, Vector2.zero, new Vector2(240, 480), null, FxMat.Silhouette(2f), armRt, new Color(1, 1, 1, 0));
            armFlash.rectTransform.anchorMin = armFlash.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            Targets = new[] { trunk.rectTransform, armRt };

            var lf = Fx.Embers(MossLit, Moss); lf.shape = FxShape.Leaf; lf.rate = 2.5f; lf.gravity = 90; lf.speedMin = 10; lf.speedMax = 50; lf.sizeMin = 14; lf.sizeMax = 22;
            lf.lifeMin = 2.5f; lf.lifeMax = 3.5f; lf.spin = 200; lf.additive = false; lf.intensity = 1f; lf.radius = 120; lf.noise = 30;
            leaves = Fx.Attach(body, new Vector2(-20, Size / 2 + 230), lf, 2);
        }

        // ------------------------------------------------------------------ painting (once per run)

        static void Paint()
        {
            // trunk: tapered hollow cylinder with a splintered crown, roots, a broken branch stub, a dark hollow and a knot
            var tp = new BossPaint(300, 400);
            Vector2[] body =
            {
                new Vector2(-0.56f, -0.80f), new Vector2(-0.50f, -0.2f), new Vector2(-0.44f, 0.45f), new Vector2(-0.47f, 0.62f), new Vector2(-0.36f, 0.95f),
                new Vector2(-0.27f, 0.66f), new Vector2(-0.16f, 0.88f), new Vector2(-0.06f, 0.64f), new Vector2(0.05f, 0.99f), new Vector2(0.14f, 0.62f),
                new Vector2(0.26f, 0.82f), new Vector2(0.34f, 0.58f), new Vector2(0.45f, 0.70f), new Vector2(0.42f, 0.4f), new Vector2(0.50f, -0.2f), new Vector2(0.58f, -0.80f),
            };
            BossPaint.Sdf trunkSdf = p =>
            {
                float d = BossPaint.Poly(p, body);
                d = BossPaint.Smooth(d, BossPaint.Capsule(p, new Vector2(-0.42f, -0.72f), new Vector2(-0.72f, -0.98f), 0.12f, 0.03f), 0.06f);
                d = BossPaint.Smooth(d, BossPaint.Capsule(p, new Vector2(0.42f, -0.72f), new Vector2(0.72f, -0.98f), 0.12f, 0.03f), 0.06f);
                d = BossPaint.Smooth(d, BossPaint.Capsule(p, new Vector2(-0.1f, -0.8f), new Vector2(-0.2f, -0.99f), 0.12f, 0.03f), 0.05f);
                d = BossPaint.Smooth(d, BossPaint.Capsule(p, new Vector2(-0.4f, 0.22f), new Vector2(-0.72f, 0.42f), 0.1f, 0.035f), 0.05f);
                return d;
            };
            tp.Fill(trunkSdf, (p, d, n) =>
            {
                float grain = BossPaint.Fbm(new Vector2(p.x * 16, p.y * 2.2f), 4, 3);
                float crack = Mathf.Abs(Mathf.Sin(p.x * 38 + BossPaint.Fbm(p * 5, 3, 9) * 7));
                float tex = grain * 0.8f - (crack < 0.12f ? 0.35f : 0);
                var c = BossPaint.Lit(Bark, tex, d, n, 0.09f, new Color(0.55f, 0.75f, 0.4f), 0.014f);
                // moss: on upward-facing edges, the crown and the roots, broken up by noise
                float m = BossPaint.Fbm(p * 7, 4, 21) + Mathf.Max(0, n.y) * 0.45f * Mathf.Clamp01(1 + d / 0.1f) + (p.y < -0.72f ? 0.25f : 0) + (p.y > 0.55f ? 0.2f : 0);
                if (m > 0.72f) c = Color.Lerp(c, Color.Lerp(Moss, MossLit, BossPaint.Fbm(p * 20, 2, 5)) * (0.8f + 0.4f * Mathf.Max(0, n.y)), Mathf.Clamp01((m - 0.72f) * 8));
                return c;
            });
            // the hollow: a dark cavity whose depths glow rot violet
            BossPaint.Sdf hollow = p => BossPaint.Ellipse(p, new Vector2(-0.02f, -0.02f), new Vector2(0.2f, 0.3f)) + BossPaint.Fbm(p * 9, 3, 4) * 0.05f;
            tp.Fill(hollow, (p, d, n) =>
            {
                float depth = Mathf.Clamp01(-d / 0.16f);
                var c = Color.Lerp(new Color(0.08f, 0.05f, 0.06f), new Color(0.42f, 0.17f, 0.55f), depth * Mathf.Clamp01(0.4f - p.y * 1.2f));
                if (d > -0.025f) c = Color.Lerp(c, new Color(0.45f, 0.36f, 0.25f), 0.6f);   // lit inner lip
                return c;
            }, 0.01f);
            // the knot: rings of bark around the eye
            tp.Fill(p => BossPaint.Ellipse(p, new Vector2(0.15f, 0.43f), new Vector2(0.13f, 0.11f)), (p, d, n) =>
            {
                float ring = Mathf.Abs(Mathf.Sin(((p - new Vector2(0.15f, 0.43f)).magnitude) * 90));
                var c = BossPaint.Lit(BarkDark, ring * 0.6f, d, n, 0.05f);
                return c;
            });
            trunkSp = tp.ToSprite("colossus_trunk", new Vector2(0.5f, 0.5f));

            // arm: shoulder, upper arm, forearm, a huge fist with moss on the knuckles, splinters along the bark
            var ap = new BossPaint(200, 400);
            BossPaint.Sdf armSdf = p =>
            {
                float d = BossPaint.Capsule(p, new Vector2(0, 0.84f), new Vector2(0.06f, 0.1f), 0.19f, 0.15f);
                d = BossPaint.Smooth(d, BossPaint.Capsule(p, new Vector2(0.06f, 0.1f), new Vector2(0f, -0.5f), 0.16f, 0.22f), 0.05f);
                d = BossPaint.Smooth(d, BossPaint.Box(p, new Vector2(0, -0.74f), new Vector2(0.32f, 0.22f), 0.1f), 0.06f);
                for (int i = 0; i < 4; i++) d = BossPaint.Smooth(d, BossPaint.Circle(p, new Vector2(-0.24f + i * 0.16f, -0.94f), 0.09f), 0.03f);
                d = BossPaint.Union(d, BossPaint.Poly(p, new[] { new Vector2(0.17f, 0.5f), new Vector2(0.4f, 0.62f), new Vector2(0.2f, 0.38f) }));
                d = BossPaint.Union(d, BossPaint.Poly(p, new[] { new Vector2(-0.15f, -0.2f), new Vector2(-0.36f, -0.12f), new Vector2(-0.17f, -0.34f) }));
                return d;
            };
            BossPaint.Shade armShade = (p, d, n) =>
            {
                float grain = BossPaint.Fbm(new Vector2(p.x * 14, p.y * 2.6f), 4, 7);
                var c = BossPaint.Lit(Bark, grain, d, n, 0.08f, new Color(0.55f, 0.75f, 0.4f), 0.014f);
                float m = BossPaint.Fbm(p * 8, 4, 31) + (p.y < -0.62f ? 0.3f : 0) + (p.y > 0.7f ? 0.25f : 0) + Mathf.Max(0, n.y) * 0.3f;
                if (m > 0.74f) c = Color.Lerp(c, Color.Lerp(Moss, MossLit, BossPaint.Fbm(p * 22, 2, 2)), Mathf.Clamp01((m - 0.74f) * 8));
                return c;
            };
            ap.Fill(armSdf, armShade);
            armSp = ap.ToSprite("colossus_arm", new Vector2(0.5f, 0.92f));

            // the falling fist used for strikes: fist and forearm stump only
            var fp = new BossPaint(256, 256);
            fp.Fill(p =>
            {
                float d = BossPaint.Box(p, new Vector2(0, -0.2f), new Vector2(0.62f, 0.45f), 0.2f);
                for (int i = 0; i < 4; i++) d = BossPaint.Smooth(d, BossPaint.Circle(p, new Vector2(-0.45f + i * 0.3f, -0.62f), 0.18f), 0.05f);
                d = BossPaint.Smooth(d, BossPaint.Capsule(p, new Vector2(0, 0.2f), new Vector2(0, 0.98f), 0.42f, 0.32f), 0.08f);
                return d;
            }, armShade);
            fistSp = fp.ToSprite("colossus_fist", new Vector2(0.5f, 0.5f));
        }

        // ------------------------------------------------------------------ motion

        protected override void TickParts(float dt)
        {
            // the arm springs toward its target angle (attacks set armTarget), with a slow idle sway
            float idle = 2.5f * Mathf.Sin(time * 1.3f);
            float k = 120f, damp = 16f;
            armVel += ((armTarget + idle) - armRot) * k * dt - armVel * damp * dt;
            armRot += armVel * dt;
            armRt.localRotation = Quaternion.Euler(0, 0, armRot);
            trunkFlash.color = new Color(1, 1, 1, flash * 0.8f); armFlash.color = new Color(1, 1, 1, flash * 0.8f);
            float pulse = 0.85f + 0.15f * Mathf.Sin(time * 2.2f);
            rotLight.color = Fx.Hdr(Rot, (0.7f + 0.6f * megaGlow) * pulse);
            rotLight.rectTransform.localScale = Vector3.one * (1 + 0.5f * megaGlow);
            eye.rectTransform.anchoredPosition = EyeAt + new Vector2(0, Size / 2) + eyeOff;
            eyeCore.rectTransform.anchoredPosition = EyeAt + new Vector2(0, Size / 2) + eyeOff * 1.6f;
            megaGlow = Mathf.MoveTowards(megaGlow, 0, dt * 0.5f);
        }

        public override void Telegraph(string kind, int target, bool locked)
        {
            Vector2 want = Vector2.zero;
            if (locked && target >= 0 && target < 5) want = (HeroesFx.Card(target) - Centre).normalized * 12;
            eyeOff = Vector2.Lerp(eyeOff, want, 0.15f);
            float pulse = locked ? 1 + 0.25f * Mathf.Sin(HeroesFx.Now * 12) : 1;
            eye.rectTransform.localScale = Vector3.one * pulse;
        }

        public override void MegaCharge(float charge, float cracks) { megaGlow = Mathf.Max(megaGlow, 0.3f + 0.7f * charge); }

        public override void Hit(double d, bool big, int c)
        {
            base.Hit(d, big, c);
            armVel += big ? -260 : -80;
            if (big) Fx.Emit(FxLayer.Impact, Centre + new Vector2(0, 150), Fx.Shards(Bark, Moss).Count(10));
        }

        public override float Attack(string kind, int target, bool sweep, bool mega)
        {
            if (sweep || kind == "sweep") return Sweep(mega);
            return Strike(target, mega);
        }

        float Strike(int target, bool mega)
        {
            if (target < 0 || target > 4) target = 2;
            float rear = mega ? 0.35f : 0.18f, travel = mega ? 0.15f : 0.16f, land = rear + travel;
            var at = HeroesFx.CardTop(target);
            // knot swivels, trunk rears, arm comes up overhead
            eyeOff = (HeroesFx.Card(target) - Centre).normalized * 16;
            Key(new BossPose { dy = mega ? 30 : 18, sy = mega ? 0.06f : 0.03f, rot = target < 2 ? 4 : target > 2 ? -4 : 0 }, rear * 0.8f, rear * 0.2f, 0.4f);
            armTarget = mega ? 165 : 140;
            S.After(rear, () => { armTarget = -10; Key(new BossPose { dy = -14, sy = -0.06f }, 0.06f, 0.05f, 0.3f); }, true);
            if (mega)
            {
                fx.S.Sprite(FxLayer.Back, null, S.size / 2, S.size * 1.3f, new Color(0, 0, 0, 0), FxMat.Alpha(), 1.2f, (it, p) => it.img.color = new Color(0, 0, 0, 0.6f * Ease.Bump(p, 0.35f)), 0, true);
                megaGlow = 1;
                var burn = Fx.Embers(MossLit, new Color(0.9f, 1f, 0.5f)); burn.count = 40; burn.radius = 160;
                Fx.Emit(FxLayer.Impact, BodyToPlay(Shoulder), burn);
            }
            // the giant fist drops down the slot's column onto the card
            float w = mega ? 330 : 220;
            var from = new Vector2(at.x, 1520);
            S.Sprite(FxLayer.Travel, fistSp, from, new Vector2(w, w), Color.white, null, travel, (it, p) =>
            {
                it.rt.anchoredPosition = Vector2.Lerp(from, at + new Vector2(0, w * 0.3f), Ease.InQuad(p));
                it.img.color = new Color(1, 1, 1, Mathf.Clamp01(p * 4));
                it.rt.localRotation = Quaternion.Euler(0, 0, 180);
            }, rear, true);
            Fx.Bolt(FxLayer.Travel, from, at, Moss, travel, w * 0.7f, 0, null, FxShape.Glow, 2f, 6, rear, false, true);
            S.After(land, () =>
            {
                Land(at, mega ? 2 : 1);
                Fx.Ring(FxLayer.Impact, at, MossLit, 40, mega ? 420 : 260, 0.35f, 3f, false, 0, 0.35f);
                var sp = Fx.Shards(Bark, Moss).Count(mega ? 24 : 12); sp.angle = 90; sp.arc = 150;
                Fx.Emit(FxLayer.Impact, at, sp);
                Fx.Emit(FxLayer.Impact, at, Fx.Smoke(new Color(0.25f, 0.22f, 0.16f, 0.6f)).Count(6));
                if (mega) { Fx.ImpactFrame(new Color(0.09f, 0.16f, 0.08f), at, Rot, new[] { fx.CardRect(target) }, 3, true); S.Shake(5, Vector2.down); S.HitStop(4); S.PostPulse(0.8f); }
            }, true);
            return land;
        }

        float Sweep(bool mega)
        {
            float rear = 0.22f, travel = 0.16f, land = rear + travel;
            Key(new BossPose { dy = 26, sy = 0.04f, rot = -6 }, rear, 0.05f, 0.4f);
            armTarget = 100;
            S.After(rear, () => { armTarget = -70; S.After(0.35f, () => armTarget = 0, true); }, true);
            // a flat moss-green arc crosses the hero row left to right, shedding splinters
            float y = 560;
            S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Slash), new Vector2(-200, y), new Vector2(520, 200), Fx.Hdr(MossLit, 1), FxMat.Add(2.6f), travel + 0.2f, (it, p) =>
            {
                float k = Mathf.Clamp01(it.age / travel);
                it.rt.anchoredPosition = new Vector2(Mathf.Lerp(-200, 1280, Ease.OutQuad(k)), y - 20 * k);
                it.img.color = Fx.Hdr(MossLit, 1 - Ease.InQuad(Mathf.Clamp01((it.age - travel) / 0.2f)));
            }, rear, true);
            for (int s = 0; s < 5; s++)
            {
                int k = s; float t = land + 0.045f * s;
                S.After(t, () =>
                {
                    var at = HeroesFx.CardTop(k);
                    Fx.Glow(FxLayer.Impact, at, MossLit, 260, 0.18f, 2.5f);
                    var sp = Fx.Shards(Bark, Moss).Count(8); sp.angle = 0; sp.arc = 120; Fx.Emit(FxLayer.Impact, at, sp);
                    if (k == 0) { S.HitStop(1); S.Shake(3, Vector2.right); }
                }, true);
            }
            return land;
        }
    }
}
