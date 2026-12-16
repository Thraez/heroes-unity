using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// The painted poses of a boss view. A view calls <see cref="UsePoses"/> at the end of Build; with the art there the same
    /// images (figure, hit flash, daze veil) then swap picture, pivot and size with the pose, and the parts that glow ask
    /// <see cref="EyeLocal"/> and <see cref="TipAt"/> where the eye and the striking hand are.
    /// </summary>
    public abstract partial class BossView
    {
        struct PoseImage { public Image im; public Sprite sp; public Vector2 pivot, size; }

        /// <summary>False forces the single figure with the drawn arms (tests).</summary>
        public static bool UsePoseArt = true;

        BossPoseArt poseArt; BossPoseTuning.Look look; RectTransform poseHolder; Vector2 poseHome; float poseUnit;
        readonly List<PoseImage> poseImages = new List<PoseImage>();
        Image handGlow; FxItem front; float attackPush;

        public BossPosePlayer Player { get; } = new BossPosePlayer();
        /// <summary>True when this boss has its painted poses, so the drawn arms, fists, hooks and swords stay away.</summary>
        public bool Posed => poseArt != null;
        public BossPoseId PoseNow => Posed ? Player.Pose : BossPoseId.Base;
        /// <summary>A painted pose other than the base shows.</summary>
        protected bool PoseMoved => Posed && Player.Pose != BossPoseId.Base;
        /// <summary>The pose of the attack that is starting; set by <see cref="PoseAim"/>.</summary>
        public BossPoseId AttackPose { get; private set; } = BossPoseId.Strike;

        /// <summary>
        /// Brings the poses in. <paramref name="holder"/> is the painted holder with its pivot on the anchor of the canvases (feet
        /// or core), <paramref name="home"/> that point in body px, <paramref name="unit"/> body px for one pixel of the library figure.
        /// </summary>
        protected void UsePoses(RectTransform holder, Vector2 home, float unit, params Image[] images)
        {
            var k = Tuning<BossPoseTuning>.I;
            look = UsePoseArt && holder != null ? k.Find(BossName) : null; if (look == null) return;
            poseArt = BossPoseArt.Load(look.slug); if (poseArt == null) return;
            root.gameObject.AddComponent<PoseOwner>().gone = () => { poseArt?.Free(); poseArt = null; };   // a scene that closes never calls Destroy()
            poseHolder = holder; poseHome = home; poseUnit = unit / Mathf.Max(0.01f, look.scale);
            foreach (var im in images) Keep(im);
            foreach (var im in dazeVeils) Keep(im);
            Player.k = k.motion;
            handGlow = Part("HandGlow", FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.zero, null, FxMat.Add(1.5f), holder, new Color(1, 1, 1, 0));
        }

        void Keep(Image im) { if (im != null) poseImages.Add(new PoseImage { im = im, sp = im.sprite, pivot = im.rectTransform.pivot, size = im.rectTransform.sizeDelta }); }

        float PoseScale(BossPoseId p) { var f = look.At(p); return f != null && f.scale > 0 ? f.scale : 1; }
        Vector2 PoseMove(BossPoseId p) { var f = look.At(p); return f != null ? f.move : Vector2.zero; }

        /// <summary>A canvas point of a pose, from the holder's pivot, before the figure's own motion.</summary>
        Vector2 OnHolder(BossPoseId p, Vector2 canvasPoint)
        {
            var d = canvasPoint - poseArt.At(p).anchor;
            return new Vector2(d.x, -d.y) * (poseUnit * PoseScale(p)) + PoseMove(p);
        }

        /// <summary>The eye or core of the pose that shows, body px from the body centre.</summary>
        protected Vector2 EyeLocal => poseHome + OnHolder(PoseNow, poseArt.At(PoseNow).eye);
        /// <summary>The striking hand or tip of the pose that shows, body px from the body centre.</summary>
        protected Vector2 TipLocal => poseHome + OnHolder(PoseNow, HandOf(PoseNow));

        /// <summary>The striking hand on the canvas: its point in the data, or the place the tuning gives (a raised sword whose tip is behind the health bar).</summary>
        Vector2 HandOf(BossPoseId p) { var f = look.At(p); return f != null && f.glow.sqrMagnitude > 1 ? f.glow : poseArt.At(p).tip; }

        /// <summary>The eye of the pose that shows, or <paramref name="old"/> in the base pose and without poses.</summary>
        protected Vector2 EyeOr(Vector2 old) => PoseMoved ? EyeLocal : old;
        /// <summary>The striking hand of the pose that shows, or <paramref name="old"/> in the base pose and without poses.</summary>
        protected Vector2 TipOr(Vector2 old) => PoseMoved ? TipLocal : old;
        /// <summary>0 once it lies on the floor: the lights in its eyes and core are out.</summary>
        protected float Lit => PoseNow == BossPoseId.Fallen ? 0 : 1;

        /// <summary>Play px of the striking hand in pose <paramref name="p"/>: where an attack leaves from, known before the pose shows.</summary>
        public Vector2 TipAt(BossPoseId p)
            => Centre + poseHome + OnHolder(p, HandOf(p)) + new Vector2(p == AttackPose ? attackPush : 0, 0);
        /// <summary>Where the blow that is starting leaves from.</summary>
        protected Vector2 StrikeFrom => TipAt(AttackPose);
        /// <summary>Seconds before the hit that the strike pose snaps in.</summary>
        protected float StrikeLead => Player.k.lead;

        /// <summary>BossStage, before <see cref="Attack"/>: which pose this attack strikes in and how far it lunges toward the hero.</summary>
        internal void PoseAim(string kind, int target, bool sweep, bool mega)
        {
            if (!Posed) return;
            AttackPose = BossPosePlayer.For(kind, sweep, mega); attackPush = 0;
            if (AttackPose != BossPoseId.Strike || target < 0 || target > 4) return;
            var m = Player.k; attackPush = Mathf.Clamp((HeroesFx.Card(target).x - Centre.x) * m.lunge.x, -m.lunge.y, m.lunge.y);
        }

        /// <summary>BossStage, after <see cref="Attack"/>: the poses run to the hit, <paramref name="land"/> seconds away.</summary>
        internal void PoseAttack(bool row, float land)
        {
            if (!Posed) return;
            Player.fast = CutsceneDirector.FastMode; Player.calm = Calm;
            Player.Attack(AttackPose, land, row, attackPush);
        }

        /// <summary>BossStage, every frame: it acts on the next move.</summary>
        internal void PoseArm(bool on) { if (Posed) Player.Arm(on); }

        /// <summary>A short flinch: the player's ability hit, the last link of a long chain, or (longer) a break.</summary>
        public bool Flinch(bool broken = false)
        {
            if (!Posed) return false;
            Player.fast = CutsceneDirector.FastMode; return Player.Hurt(broken);
        }

        /// <summary>First thing in Tick: the pose and its motion for this frame. Returns what it adds to the body.</summary>
        BossPose StepPose(float dt)
        {
            if (!Posed) return default;
            Player.calm = Calm; Player.fast = CutsceneDirector.FastMode;
            Player.Step(dt, FxClock.Stopped);
            if (Player.Changed) ShowPose();
            return new BossPose { dx = Player.X, dy = Player.Y, sx = Player.SX - 1, sy = Player.SY - 1, rot = Player.Lean };
        }

        /// <summary>How much of the old body keys (rears, stomps, sinks) is left: the poses do that work while one shows.</summary>
        float KeyShare => !PoseMoved ? 1 : Player.Dead ? 0 : 0.2f;

        /// <summary>The fall, in place of the fade: it reels, goes down in its own dust and lies there until the next boss comes.</summary>
        void PoseDie(float reel = -1)
        {
            Player.fast = CutsceneDirector.FastMode; Player.calm = Calm;
            Player.Die(reel); Player.Step(0);
            if (Player.Changed) ShowPose();
        }

        void ShowPose()
        {
            var p = Player.Pose;
            foreach (var pi in poseImages)
            {
                if (pi.im == null) continue;
                var rt = pi.im.rectTransform;
                if (p == BossPoseId.Base) { pi.im.sprite = pi.sp; rt.pivot = pi.pivot; rt.sizeDelta = pi.size; rt.anchoredPosition = Vector2.zero; continue; }
                var a = poseArt.At(p).anchor; var c = poseArt.Canvas;
                pi.im.sprite = poseArt.Get(p); rt.pivot = new Vector2(a.x / c.x, 1 - a.y / c.y);
                rt.sizeDelta = c * (poseUnit * PoseScale(p)); rt.anchoredPosition = PoseMove(p);
            }
            var k = Tuning<BossPoseTuning>.I;
            DropFront();
            if (p == BossPoseId.Strike || p == BossPoseId.Rage)
            {
                if (Player.Before == BossPoseId.Windup && !Calm)
                {
                    Vector2 a = TipAt(BossPoseId.Windup), b = TipAt(p), d = b - a;
                    PoseSmear.Play(fx, false, a, (a + b) / 2 + new Vector2(-d.y, d.x) * (d.x >= 0 ? 0.22f : -0.22f), b, k.smear.x, k.smear.y, k.smear.z, look.light, look.cool);
                }
                Front(k.frontBelow);
            }
            else if (p == BossPoseId.Fallen)
            {
                if (feelDefeated) DefeatEcho(); else Fell(k);
            }
            PoseShown(p);
        }

        /// <summary>The pose on screen changed, after the images did.</summary>
        protected virtual void PoseShown(BossPoseId p) { }

        void DropFront() { if (front != null && front.Alive) Object.Destroy(front.go); front = null; }

        /// <summary>
        /// The low part of a blow (the claws, the sword's point, the hook) comes in front of the hero row: a copy of the figure,
        /// cut off above <paramref name="below"/>, that follows it until the pose changes. The figure itself is behind the heroes.
        /// </summary>
        void Front(float below)
        {
            var src = poseImages.Count > 0 ? poseImages[0].im : null; if (src == null) return;
            var it = S.Sprite(FxLayer.Impact, src.sprite, Vector2.zero, src.rectTransform.sizeDelta, Color.white, null, 5f, null, 0, true);
            front = it; var layer = it.rt.parent; it.rt.SetAsFirstSibling();
            it.img.type = Image.Type.Filled; it.img.fillMethod = Image.FillMethod.Vertical; it.img.fillOrigin = (int)Image.OriginVertical.Bottom;
            void Follow()
            {
                if (it.go == null) return;
                if (src == null) { Object.Destroy(it.go); return; }
                var s = src.rectTransform; it.rt.pivot = s.pivot; it.rt.sizeDelta = s.sizeDelta;
                it.rt.position = s.position; it.rt.rotation = s.rotation;
                Vector3 a = s.lossyScale, b = layer.lossyScale; it.rt.localScale = new Vector3(a.x / Mathf.Max(1e-5f, b.x), a.y / Mathf.Max(1e-5f, b.y), 1);
                float tall = Mathf.Max(1, s.sizeDelta.y * it.rt.localScale.y);
                it.img.fillAmount = Mathf.Clamp01((below - (it.rt.anchoredPosition.y - s.pivot.y * tall)) / tall);
            }
            it.tick = (i, p) => Follow(); Follow();
        }

        /// <summary>It hits the floor: dust along its whole length and a shake.</summary>
        void Fell(BossPoseTuning k)
        {
            var floor = Centre + new Vector2(0, -Size / 2 + 40);
            for (int s = -1; s <= 1; s += 2) Abilities.ElementFx.Dust(floor + new Vector2(s * k.dust * 0.22f, 0), k.dust * 0.7f, k.dustColour, 1f + 0.1f * s, false);
            Fx.Emit(FxLayer.Impact, floor, Fx.Smoke(k.dustColour).Count(10));
            S.Shake(5, Vector2.down);
        }

        /// <summary>Last thing in Tick, after the view placed its parts: the holder's old spring lean gives way to the pose, and the hand glows.</summary>
        void EndPose()
        {
            if (!Posed || poseHolder == null) return;
            if (PoseMoved) { poseHolder.localRotation = Quaternion.identity; poseHolder.localScale = Vector3.one; }
            handGlow.enabled = Player.Pose == BossPoseId.Windup;
            if (!handGlow.enabled) return;
            var k = Tuning<BossPoseTuning>.I;
            float beat = Calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(time * (Player.Attacking ? 22 : 4));
            handGlow.rectTransform.anchoredPosition = OnHolder(BossPoseId.Windup, HandOf(BossPoseId.Windup));
            handGlow.rectTransform.sizeDelta = Vector2.one * ((Player.Attacking ? k.handGlow.y : k.handGlow.x) * (0.9f + 0.2f * beat));
            handGlow.color = Fx.Hdr(look.light, k.handAlpha * (0.6f + 0.4f * beat) * (Player.Attacking ? 1 : Mathf.Clamp01(Player.Since / 0.15f)));
        }

        /// <summary>The blow crosses from the hand to <paramref name="to"/> in the two frames before the hit, and fades after it.</summary>
        protected void Streak(Vector2 to, float land, float size = 1)
        {
            var k = Tuning<BossPoseTuning>.I; var dark = new Color(look.cool.r * 0.25f, look.cool.g * 0.25f, look.cool.b * 0.25f, 0.6f);
            Gash(FxLayer.Travel, StrikeFrom, to, k.streak.x * size, look.light, dark, k.streak.y, Mathf.Max(0, land - StrikeLead), StrikeLead, 0.05f, 0.16f);
        }

        sealed class PoseOwner : MonoBehaviour { public System.Action gone; void OnDestroy() { gone?.Invoke(); } }

        void FreePoses()
        {
            if (poseArt == null) return;
            DropFront();
            foreach (var pi in poseImages) if (pi.im != null) pi.im.sprite = pi.sp;
            poseArt.Free(); poseArt = null;
        }
    }
}
