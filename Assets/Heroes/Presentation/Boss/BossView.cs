using System;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>An additive body pose: offset (px), scale and rotation (degrees).</summary>
    public struct BossPose
    {
        public float dx, dy, sx, sy, rot;
        public static BossPose Zero => default;
        public static BossPose operator +(BossPose a, BossPose b) => new BossPose { dx = a.dx + b.dx, dy = a.dy + b.dy, sx = a.sx + b.sx, sy = a.sy + b.sy, rot = a.rot + b.rot };
        public static BossPose operator *(BossPose a, float k) => new BossPose { dx = a.dx * k, dy = a.dy * k, sx = a.sx * k, sy = a.sy * k, rot = a.rot * k };
        public static BossPose Move(float dx, float dy) => new BossPose { dx = dx, dy = dy };
        public static BossPose Squash(float sx, float sy) => new BossPose { sx = sx, sy = sy };
    }

    /// <summary>
    /// A code-built boss. Subclass per boss in Presentation/Boss (found by reflection through <see cref="BossName"/>,
    /// which must equal <c>BossDef.Name</c>). The base gives a root at the boss centre, a posed body, a keyframed pose
    /// track (<see cref="Key"/>), idle breathing and default reactions. Subclasses paint parts in <see cref="Build"/> and
    /// play their own attacks in <see cref="Attack"/>, returning the seconds until the hit lands (the director holds the
    /// hero bars and numbers until then).
    /// </summary>
    public abstract partial class BossView
    {
        public abstract string BossName { get; }
        public HeroesFx fx; public BossDef D; public HeroesPalette.BossCols pal;
        public RectTransform root, body;
        public Vector2 Centre; public float Size;
        public RectTransform[] Targets { get; protected set; }
        protected float time;
        /// <summary>0..1 white hit flash, decays; subclasses tint parts with it.</summary>
        protected float flash;
        /// <summary>Seconds of hit flash left (heroes.html bossFlash): 0.3 after a big hit, 0.08 after a small one. While it
        /// runs, <see cref="flash"/> is at least min(1, 4 x the seconds left), so a big hit stays full white for 50 ms and
        /// fades over 250 ms, and a small one is a faint 80 ms blink.</summary>
        float flashLeft;
        protected FxStage S => fx.S;
        protected Game G => fx.G;

        struct PoseKey { public BossPose p; public float start, inT, hold, outT; }
        readonly List<PoseKey> keys = new List<PoseKey>();

        public void Init(HeroesFx fx, RectTransform parent, BossDef d, Vector2 centre, float size)
        {
            this.fx = fx; D = d; pal = HeroesPalette.Boss(d.Name); Centre = centre; Size = size;
            var go = new GameObject("Boss_" + BossName, typeof(RectTransform));
            root = (RectTransform)go.transform; root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = Vector2.zero; root.pivot = new Vector2(0.5f, 0.5f); root.anchoredPosition = centre; root.sizeDelta = Vector2.one * size;
            var b = new GameObject("Body", typeof(RectTransform));
            body = (RectTransform)b.transform; body.SetParent(root, false); body.sizeDelta = Vector2.one * size;
            body.pivot = new Vector2(0.5f, 0f); body.anchoredPosition = new Vector2(0, -size / 2);   // pose about the feet
            Build(); HangPlace();
            if (Targets == null) Targets = new[] { body };
            AmbientMotes();
        }

        protected abstract void Build();

        /// <summary>A special level has a place of its own: its painting takes the frame of the boss's backdrop, a little lower in the picture, where its sides are.</summary>
        void HangPlace()
        {
            string place = fx != null && fx.game != null ? fx.game.Place : null; var sp = string.IsNullOrEmpty(place) ? null : UiArt.Get("ui-place-" + place); var t = root.Find("Backdrop"); var im = t != null ? t.GetComponent<RawImage>() : null;
            if (sp != null && im != null) HangPicture(im, sp);
        }
        /// <summary>Shows a place's painting in a backdrop, cropped to its frame.</summary>
        protected static void HangPicture(RawImage im, Sprite sp)
        {
            var k = Tuning<BossPlateTuning>.I; var tex = sp.texture; var tr = sp.textureRect; var size = im.rectTransform.sizeDelta;
            float h = Mathf.Min(1, size.y / (size.x * tr.height / tr.width)), y = (1 - h) * (1 - k.placeTop); im.texture = tex; im.color = k.placeTint;
            im.uvRect = new Rect(tr.x / tex.width, (tr.y + y * tr.height) / tex.height, tr.width / tex.width, h * tr.height / tex.height);
        }

        static Texture2D bgShadeTex;
        /// <summary>Lays the mockup's shade over a full-width backdrop (docs/mockups mockup.css, colour 080a14): alpha 0.85 to 0
        /// over the top 26 percent, 0 to 0.9 over the bottom 20, so the painting melts into the name plate above and the hero
        /// row below. It copies the backdrop's rect and sits right over it.</summary>
        protected void AddBackdropShade(RectTransform bg)
        {
            if (bgShadeTex == null)
            {
                const int n = 128; var c = new Color32(0x08, 0x0a, 0x14, 255);
                bgShadeTex = new Texture2D(1, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                for (int i = 0; i < n; i++)
                {
                    float v = (i + 0.5f) / n;   // 0 at the bottom
                    float a = v > 0.74f ? 0.85f * (v - 0.74f) / 0.26f : v < 0.20f ? 0.9f * (0.20f - v) / 0.20f : 0f;
                    bgShadeTex.SetPixel(0, i, new Color(c.r / 255f, c.g / 255f, c.b / 255f, a));
                }
                bgShadeTex.Apply(false, false);
            }
            var go = new GameObject("BackdropShade", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rt = (RectTransform)go.transform; rt.SetParent(bg.parent, false); rt.SetSiblingIndex(bg.GetSiblingIndex() + 1);
            rt.anchorMin = rt.anchorMax = bg.anchorMin; rt.pivot = bg.pivot; rt.sizeDelta = bg.sizeDelta; rt.anchoredPosition = bg.anchoredPosition;
            var ri = go.GetComponent<RawImage>(); ri.texture = bgShadeTex; ri.raycastTarget = false;
        }

        /// <summary>Adds a pose that eases in, holds and eases out, starting after <paramref name="delay"/>.</summary>
        public void Key(BossPose p, float inT, float hold, float outT, float delay = 0) => keys.Add(new PoseKey { p = p, start = time + delay, inT = inT, hold = hold, outT = outT });

        protected virtual BossPose Idle(float t) => new BossPose { dy = 5 * Mathf.Sin(t * 1.7f), sy = 0.012f * Mathf.Sin(t * 1.7f), rot = 0.6f * Mathf.Sin(t * 0.9f) };

        // ------------------------------------------------------------------ life (fight screen B): breathe, weight shift,
        // lean toward the target, daze tilt and grey. BossStage sets the goals each frame; numbers in BossPlateTuning.

        /// <summary>1 while the boss is dazed (the break), eased in and out. Read by subclasses to dim their glows.</summary>
        public float Daze { get; private set; }
        /// <summary>Set by BossStage each frame: 1 when dazed, else 0.</summary>
        public float DazeGoal;
        /// <summary>Set by BossStage each frame: -1, 0 or 1 times how close the strike is (0..1), toward the target's side.</summary>
        public float LeanGoal;
        float lean, shiftAt = 2.5f; ParticleSystem motes;
        readonly List<Image> dazeVeils = new List<Image>();
        /// <summary>True with Reduced motion: no breathe, shift or lean (the daze tilt still shows, as a held pose).</summary>
        protected bool Calm => fx != null && fx.S != null && fx.S.feel != null && fx.S.feel.reducedMotion;
        /// <summary>Old -break.png crack poses: off by default, the daze replaces them (BossPlateTuning.showBreakArt).</summary>
        public static bool BreakArt => Tuning<BossPlateTuning>.I.showBreakArt;
        /// <summary>A slow pulse (about 1, up and down by glowPulse) for eye or core glows; still with Reduced motion, dimmed while dazed.</summary>
        protected float LifeGlow
        {
            get
            {
                var k = Tuning<BossPlateTuning>.I;
                float p = Calm ? 1f : 1f + k.glowPulse * Mathf.Sin(time * Mathf.PI * 2f / Mathf.Max(0.2f, k.glowPeriod));
                return p * (1f - 0.45f * Daze);
            }
        }
        /// <summary>The head (or core) in body px from the body centre: where the daze stars circle. Views override it.</summary>
        protected virtual Vector2 HeadLocal => new Vector2(0, Size * 0.36f);
        /// <summary>The head point in play px, following the pose.</summary>
        public Vector2 HeadPlay => BodyToPlay(PoseMoved ? EyeLocal + new Vector2(0, 60) : HeadLocal);

        /// <summary>
        /// A grey silhouette copy over a painted figure that fades in while dazed, so the boss loses its colour. Made in
        /// Build right after the figure, in the same parent, so it follows the figure's lean.
        /// </summary>
        protected Image DazeVeil(Image figure)
        {
            if (figure == null) return null;
            var src = figure.rectTransform;
            var go = new GameObject(figure.name + "DazeVeil", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(src.parent, false); rt.SetSiblingIndex(src.GetSiblingIndex() + 1);
            rt.anchorMin = src.anchorMin; rt.anchorMax = src.anchorMax; rt.pivot = src.pivot; rt.sizeDelta = src.sizeDelta;
            rt.anchoredPosition = src.anchoredPosition; rt.localRotation = src.localRotation; rt.localScale = src.localScale;
            var im = go.GetComponent<Image>(); im.sprite = figure.sprite; im.material = FxMat.Silhouette(1f); im.raycastTarget = false; im.color = new Color(1, 1, 1, 0);
            im.preserveAspect = figure.preserveAspect;
            dazeVeils.Add(im);
            return im;
        }

        /// <summary>It is alive: it breathes and shifts its weight. A door does neither.</summary>
        protected virtual bool Breathes => true;

        /// <summary>Breathe, weight shifts, lean toward the target and the daze tilt, added on top of the pose.</summary>
        BossPose Life(float dt)
        {
            var k = Tuning<BossPlateTuning>.I;
            Daze = Mathf.MoveTowards(Daze, Mathf.Clamp01(DazeGoal), dt / Mathf.Max(0.01f, k.dazeEase));
            var p = new BossPose();
            if (!Calm)
            {
                float ph = time * Mathf.PI * 2f / Mathf.Max(0.5f, k.breathePeriod);
                p.sy += k.breatheScale * Mathf.Sin(ph); p.sx -= k.breatheScale * 0.35f * Mathf.Sin(ph);
                if (time >= shiftAt)
                {
                    shiftAt = time + UnityEngine.Random.Range(k.shiftEvery.x, Mathf.Max(k.shiftEvery.x, k.shiftEvery.y));
                    if (Daze < 0.5f && Mathf.Abs(lean) < 0.2f)
                    {
                        float s = UnityEngine.Random.value < 0.5f ? -1f : 1f;
                        Key(new BossPose { dx = s * k.shiftPx, rot = -s * k.shiftRot, sy = -0.008f }, k.shiftIn, k.shiftHold, k.shiftOut);
                    }
                }
                lean = Mathf.Lerp(lean, Mathf.Clamp(LeanGoal, -1f, 1f) * (1f - Daze), 1f - Mathf.Exp(-dt * k.leanSpeed));
                p.dx += lean * k.leanPx; p.rot -= lean * k.leanRot;
            }
            else lean = 0;
            p.rot += Daze * k.dazeTilt;
            var grey = new Color(k.dazeGrey.r, k.dazeGrey.g, k.dazeGrey.b, k.dazeGreyAlpha * Daze);
            for (int i = 0; i < dazeVeils.Count; i++)
            {
                var v = dazeVeils[i]; if (v == null) continue;
                v.enabled = Daze > 0.001f;
                if (v.enabled) v.color = grey;
            }
            return p;
        }

        /// <summary>Slow motes in the boss's colours drifting up round it, so the scene is never still (off at rate 0).</summary>
        void AmbientMotes()
        {
            var k = Tuning<BossPlateTuning>.I;
            if (k.moteRate <= 0 || body == null) return;
            var b = Fx.Embers(Color.Lerp(pal.accent, Color.white, 0.35f), pal.second);
            b.rate = k.moteRate; b.lifeMin = 2.6f; b.lifeMax = 4f; b.speedMin = 12; b.speedMax = 40; b.gravity = -18; b.noise = 26;
            b.radius = Size * 0.42f; b.sizeMin = 5; b.sizeMax = 11; b.intensity = 1.4f; b.angle = 90; b.arc = 120;
            motes = Fx.Attach(body, new Vector2(Size / 2, Size * 0.45f), b, 2);
        }

        /// <summary>Stops the ambient motes (death and the move to the next boss): a CanvasGroup fade does not hide particles.</summary>
        public void StopLife()
        {
            if (motes != null) motes.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            DazeGoal = 0; LeanGoal = 0;
        }

        public void Tick(float dt)
        {
            time += dt; if (flash > 0) flash = Mathf.Max(0, flash - dt * 8);
            if (flashLeft > 0) { flashLeft = Mathf.Max(0, flashLeft - dt); flash = Mathf.Max(flash, Mathf.Min(1, flashLeft * 4)); }
            var pose = StepPose(dt); StepCracks(dt);
            var p = Idle(time) * KeyShare + (Breathes ? Life(dt) : BossPose.Zero) + pose;
            for (int i = keys.Count - 1; i >= 0; i--)
            {
                var k = keys[i]; float t = time - k.start;
                if (t < 0) continue;
                if (t > k.inT + k.hold + k.outT) { keys.RemoveAt(i); continue; }
                float w = t < k.inT ? Ease.OutCubic(t / Mathf.Max(0.001f, k.inT)) : t < k.inT + k.hold ? 1 : 1 - Ease.InOutSine((t - k.inT - k.hold) / Mathf.Max(0.001f, k.outT));
                p += k.p * (w * KeyShare);
            }
            p += BendPose() + EndingPose() + StepPlain(dt);
            body.anchoredPosition = new Vector2(p.dx, -Size / 2 + p.dy);
            body.localScale = new Vector3(1 + p.sx, 1 + p.sy, 1);
            body.localRotation = Quaternion.Euler(0, 0, p.rot);
            TickParts(dt);
            EndPose();
        }

        protected virtual void TickParts(float dt) { }

        /// <summary>A sprite part under <paramref name="parent"/> (the body by default), positioned in body px from its centre.</summary>
        protected Image Part(string name, Sprite sp, Vector2 pos, Vector2 size, Vector2? pivot = null, Material mat = null, RectTransform parent = null, Color? col = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent != null ? parent : body, false);
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f); rt.sizeDelta = size;
            rt.anchorMin = rt.anchorMax = parent == null ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = parent == null ? pos + new Vector2(0, Size / 2) : pos;
            var im = go.GetComponent<Image>(); im.sprite = sp; im.material = mat; im.raycastTarget = false; im.color = col ?? Color.white;
            return im;
        }

        /// <summary>Play px of a point given in body px from the body centre (follows the pose).</summary>
        /// A late effect step can outlive its boss (the next boss of a run has come in): then the point is the stage middle, off the old body.
        protected Vector2 BodyToPlay(Vector2 local) => body == null ? new Vector2(540, 1960) : (Vector2)S.Layer(FxLayer.Impact).InverseTransformPoint(body.TransformPoint(local + new Vector2(0, Size / 2)));

        // ------------------------------------------------------------------ reactions

        public virtual void Hit(double d, bool big, int c)
        {
            var k = Tuning<BossStageTuning>.I;
            flashLeft = Mathf.Max(flashLeft, big ? k.flashBig : k.flashSmall);
            flash = Mathf.Max(flash, Mathf.Min(1, flashLeft * 4));
            LastHitAt = HeroesFx.Now; LastHitBig = big;
            // a big hit knocks the body up and back with a squash and a turn (fight screen B: a visible recoil); smaller with Reduced motion
            var rk = Tuning<BossPlateTuning>.I; float rs = Calm ? 0.5f : 1f;
            Key(big ? new BossPose { dy = rk.recoilLift * rs, sx = rk.recoilSquash * 0.6f * rs, sy = -rk.recoilSquash * rs, rot = (UnityEngine.Random.value < 0.5f ? -1f : 1f) * UnityEngine.Random.Range(0.6f, 1f) * rk.recoilRot * rs }
                    : new BossPose { dy = 5, sy = -0.02f }, 0.04f, big ? 0.07f : 0.02f, big ? 0.38f : 0.15f);
        }

        /// <summary>Plays the attack and returns seconds until it lands on the cards.</summary>
        /// <summary>The heroes a whole-team attack hits, one bit each. Lab 'lure': only those over a burning column.</summary>
        public int AtkCols = 31;
        public abstract float Attack(string kind, int target, bool sweep, bool mega);

        /// <summary>Per frame: the planned attack (<paramref name="locked"/> when it fires after the next move).</summary>
        public virtual void Telegraph(string kind, int target, bool locked) { }
        /// <summary>Colour of the boss stage's wash over the marked card (part 9). The accent unless a boss picks its own.</summary>
        public virtual Color TelegraphWash => pal.accent;
        /// <summary>Colour of the boss stage's mega charge glow over the boss (part 9). The accent unless a boss picks its own.</summary>
        public virtual Color ChargeGlowColour => pal.accent;
        /// <summary>Share of the boss stage's mega charge glow this boss keeps, so a painted figure is not washed out (part 9).</summary>
        public virtual float ChargeGlowShare => 1f;
        /// <summary>Per frame while a mega is planned: 0..1 charge and 0..1 break progress.</summary>
        public virtual void MegaCharge(float charge, float cracks) { }
        // the three big moments each move the body their own way: the mega break drops it at once, the daze rocks it side to
        // side, the kill is one long fall
        public virtual void OnMegaBreak()
        {
            if (EndingsEnabled) { StartEnding(false); return; }
            Key(new BossPose { dy = -44, sy = -0.16f, rot = 5 }, 0.04f, 0.32f, 0.5f);
            Flinch(true);
        }
        public virtual void OnFizz() { Key(new BossPose { dy = 10, sy = 0.05f }, 0.2f, 0.05f, 0.3f); }
        public virtual void OnBreak()
        {
            if (EndingsEnabled) { StartEnding(true); return; }
            Key(new BossPose { dy = -14, sy = -0.04f }, 0.08f, 0.45f, 0.3f); Flinch(true);
            if (Calm) return;
            Key(new BossPose { rot = -7 }, 0.08f, 0.02f, 0.14f);
            Key(new BossPose { rot = 6 }, 0.1f, 0.02f, 0.14f, 0.2f);
            Key(new BossPose { rot = -4 }, 0.1f, 0.02f, 0.16f, 0.42f);
        }

        /// <summary>Death: returns its length in seconds. With painted poses it falls and lies there; without, it sinks and fades.</summary>
        public virtual float Die()
        {
            if (EndingsEnabled) return DefeatFeel();
            if (Posed) PoseDie(); else Sink();
            Fx.Emit(FxLayer.Impact, Centre, Fx.Shards(pal.accent, pal.second).Count(30));
            if (!Posed) Fx.Emit(FxLayer.Impact, Centre, Fx.Smoke(new Color(0.15f, 0.13f, 0.12f, 0.8f)).Count(14).Settle(1.5f));   // a painted boss falls in its own dust
            Fx.ImpactFrame(pal.outline, Centre, pal.accent, Targets, 3, true);
            S.Shake(5); S.PostPulse(1f);
            return 1.2f;
        }

        /// <summary>The old way out, for a boss without painted poses: it sinks and fades.</summary>
        void Sink()
        {
            // a stagger, then further and further down: the three poses add up, so the fall gathers speed
            Key(new BossPose { dy = -14, sy = -0.03f, rot = 2 }, 0.25f, 2f, 0.01f);
            Key(new BossPose { dy = -46, sy = -0.05f, rot = 3 }, 0.45f, 2f, 0.01f, 0.25f);
            Key(new BossPose { dy = -90, sy = -0.07f, rot = 6 }, 0.6f, 2f, 0.01f, 0.5f);
            var cg = root.gameObject.GetComponent<CanvasGroup>(); if (cg == null) cg = root.gameObject.AddComponent<CanvasGroup>();
            S.Group(FxLayer.Screen, Vector2.zero, 1.0f, (it, p) => { if (cg != null) cg.alpha = 1 - Ease.InQuad(p); }, 0.2f, true);
        }

        /// <summary>Entrance after a boss swap.</summary>
        public virtual void Enter()
        {
            Key(new BossPose { dy = -120, sy = -0.2f }, 0.001f, 0.001f, 0.5f);
            Fx.Ring(FxLayer.Impact, Centre + new Vector2(0, -Size * 0.4f), pal.accent, 60, 600, 0.6f, 3f, false, 0.1f, 0.3f);
            Fx.Glow(FxLayer.Impact, Centre, pal.second, 900, 0.5f, 2.5f);
            S.Shake(3);
        }

        /// <summary>Strike landing helper: the target card reacts (numbers come from the hurt events).</summary>
        protected void Land(Vector2 at, int weight)
        {
            // over the head, not on the face: a 320 to 520 px glow at brightness 3 on the card top washed the struck face out
            var tk = Tuning<HeroesFxTuning>.I;
            HeroGlow(at + new Vector2(0, tk.landGlowLift), Color.Lerp(pal.accent, Color.white, 0.4f), weight >= 2 ? tk.landGlow.y : tk.landGlow.x, 0.2f, tk.landGlow.z);
            S.Shake(weight >= 2 ? 5 : 2, Vector2.down); S.HitStop(weight >= 2 ? 4 : 2);
            StrikeFrame(at);
        }

        /// <summary>Colour and seconds of the SILENCED plate BossStage.Hush puts on a silenced hero's name strip.</summary>
        public virtual Color HushColour => pal.second;
        public virtual float HushLife => 1.1f;

        /// <summary>The attack being played, set by BossStage just before <see cref="Attack"/> (read only for subclasses).</summary>
        public string AtkKind { get; internal set; }
        public int AtkTarget { get; internal set; } = -1;
        public bool AtkMega { get; internal set; }
        /// <summary>
        /// The guard hero's slot when a guard (Orrin) takes this strike for a neighbour, else -1. <see cref="AtkTarget"/> stays
        /// the slot that was aimed at; a view that draws a shot bends it into this slot at 70% of the travel
        /// (<see cref="GuardPath"/>). Set by BossStage just before <see cref="Attack"/>.
        /// </summary>
        public int AtkGuard { get; internal set; } = -1;
        /// <summary>The struck hero's figure as impact-frame targets (null when it has none), so the frame shows who is hit.</summary>
        protected RectTransform[] HeroTargets(int slot)
        {
            var f = fx != null ? fx.HeroFigure(slot) : null;
            return f != null ? new[] { f.rectTransform } : null;
        }
        /// <summary>
        /// The glow where a hit lands on a hero, by the round 5 rule (HeroesFx.FigureCoverMax): drawn on the Back layer, behind
        /// the hero figures, so it lights round the struck hero. On the Impact layer it washed chests and faces white or peach.
        /// </summary>
        /// <summary>Moves an effect behind the hero figures and in front of the boss scene (HeroesFx.BehindFigures).</summary>
        protected FxItem Behind(FxItem it) => fx != null ? fx.BehindFigures(it) : it;
        protected void HeroGlow(Vector2 at, Color col, float size, float life = 0.3f, float bright = 3f, float delay = 0, float peak = 0.15f)
            => Fx.Glow(FxLayer.Back, at, col, size, life, bright, delay, peak);
        /// <summary>Fill alpha for boss-on-hero impact frames: lighter than the default 0.95, so the stage still reads.</summary>
        protected const float HeroFrameFill = 0.75f;
        /// <summary>An impact frame on struck heroes (<paramref name="figs"/>, from <see cref="HeroTargets"/>): the struck figures
        /// show over the ink in their own colours (HeroesFx.HeroImpactFrame), not as white cut-outs.</summary>
        protected void HeroFrame(Color fill, Vector2 at, Color stroke, RectTransform[] figs, int frames, bool inverse = false)
        {
            if (fx != null) fx.HeroImpactFrame(fill, at, stroke, figs, frames, inverse, HeroFrameFill);
            else Fx.ImpactFrame(fill, at, stroke, null, frames, inverse, HeroFrameFill);
        }
        /// <summary>Seconds between neighbouring heroes of a Sweep (HeroesFx times the hurts by the same number).</summary>
        protected static float RowStep => Tuning<HeroesFxTuning>.I.sweepStep;
        /// <summary>Play x of a sweep's front <paramref name="t"/> seconds after the attack began: on hero s at land + step * s.</summary>
        protected static float RowX(float t, float land, float step) => HeroesFx.Card(0).x + (t - land) * (HeroesFx.Card(1).x - HeroesFx.Card(0).x) / Mathf.Max(0.01f, step);

        /// <summary>
        /// The one tall painted front of a Sweep: picture <paramref name="sp"/> at <paramref name="size"/> canvas px (before
        /// <paramref name="turn"/>), in front of the hero figures, crossing the row left to right at the hits' own pace, from off
        /// the left edge to off the right one. Its leading edge, <paramref name="lead"/> px right of the picture's middle, is on
        /// hero s as that hero is hit. It is meant to lie over a figure, so it goes past HeroesFx.FigureCoverMax on purpose:
        /// each hero is under it for about 0.15 s, and under the cap nobody could tell that a sweep had happened (judge 9, fix 4).
        /// </summary>
        protected FxItem RowFront(Sprite sp, Vector2 size, float turn, float lead, float y, Color col, Material mat, float land, float step, bool behind = false, float sway = 0)
        {
            if (sp == null || S == null) return null;
            float speed = (HeroesFx.Card(1).x - HeroesFx.Card(0).x) / Mathf.Max(0.01f, step), across = Mathf.Abs(turn) > 45 ? size.y : size.x;
            float from = Mathf.Max(0, land - (HeroesFx.Card(0).x + 60) / speed);   // the edge is 60 px off the left side of the screen
            float life = (1080 + across * 0.5f + lead + 60) / speed;
            var it0 = S.Sprite(FxLayer.Travel, sp, new Vector2(-600, y), size, new Color(col.r, col.g, col.b, 0), mat, life, (it, p) =>
            {
                float x = RowX(from + it.age, land, step) - lead;
                it.rt.anchoredPosition = new Vector2(x, y + sway * Mathf.Sin(it.age * 16));
                it.rt.localRotation = Quaternion.Euler(0, 0, turn + sway * 0.25f * Mathf.Sin(it.age * 11));
                it.img.color = new Color(col.r, col.g, col.b, col.a * Mathf.Clamp01(it.age / 0.04f));
            }, from, true);
            return behind ? Behind(it0) : it0;
        }

        /// <summary>
        /// One clear cut: the painted streak (fx-spark, its fat head leading) runs from <paramref name="a"/> to <paramref name="b"/>
        /// in <paramref name="run"/> seconds over a dark line of the same length, stays for <paramref name="hold"/> and thins out in
        /// <paramref name="fade"/>. The dark line is what makes it read over a pale figure, where light alone shows nothing.
        /// </summary>
        protected void Gash(FxLayer layer, Vector2 a, Vector2 b, float width, Color light, Color dark, float bright, float delay, float run, float hold, float fade)
        {
            var d = b - a; float len = d.magnitude, ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 180;
            var art = FxArt.Pick("fx-spark", UnityEngine.Random.Range(0, 4));
            for (int i = 0; i < 2; i++)
            {
                bool lit = i == 1; float w = lit ? width : width * 1.5f;
                S.Sprite(layer, lit && art != null ? art : FxTex.Get(FxShape.Streak), a, new Vector2(0, w), new Color(1, 1, 1, 0), lit ? FxMat.Add(bright) : FxMat.Alpha(), run + hold + fade, (it, p) =>
                {
                    float e = Ease.OutQuad(Mathf.Clamp01(it.age / run)), gone = Mathf.Clamp01((it.age - run - hold) / fade);
                    it.rt.anchoredPosition = a + d * e * 0.5f; it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                    it.rt.sizeDelta = new Vector2(len * e, w * (1 - 0.7f * gone));
                    it.img.color = lit ? Fx.Hdr(light, 1 - Ease.InQuad(gone)) : new Color(dark.r, dark.g, dark.b, dark.a * (1 - gone));
                }, delay, true);
            }
        }

        /// <summary>Hero <paramref name="s"/> is pushed along as the sweep's front passes it, and swings back.</summary>
        protected void RowPush(int s) { if (fx != null) fx.Nudge(s, Tuning<BossStageTuning>.I.rowPush, Tuning<BossStageTuning>.I.rowPushTime); }

        /// <summary>The slot a strike really lands on: the guard's when a guard takes it for <paramref name="target"/>, else the target.</summary>
        protected int HitSlot(int target) => AtkGuard >= 0 && AtkGuard < 5 && AtkGuard != target ? AtkGuard : target;
        /// <summary>Real time (HeroesFx.Now) of the last <see cref="Hit"/>, and whether it was big. Read by the hex overlay.</summary>
        public float LastHitAt { get; private set; } = -9;
        public bool LastHitBig { get; private set; }

        /// <summary>
        /// A point on a shot's straight path from <paramref name="a"/> to <paramref name="aim"/> at <paramref name="q"/> (0..1).
        /// With a guard it runs to 70% of the way, then bends into <paramref name="guard"/> (heroes.html fxA_pos).
        /// </summary>
        public static Vector2 GuardPath(Vector2 a, Vector2 aim, Vector2 guard, bool bend, float q)
        {
            if (!bend) return Vector2.Lerp(a, aim, q);
            var b = Vector2.Lerp(a, aim, 0.7f);
            return q < 0.7f ? Vector2.Lerp(a, b, q / 0.7f) : Vector2.Lerp(b, guard, (q - 0.7f) / 0.3f);
        }
        float lastStrikeFrame = -9;

        /// <summary>
        /// A plain strike lands with a 2 frame impact frame, like FX_T strike in the HTML (ifr 2). Slashes and megas play
        /// their own frames in the subclass, sweeps have none, so only "strike" gets it here. The time check keeps a
        /// subclass that lands twice from stacking two frames.
        /// </summary>
        void StrikeFrame(Vector2 at)
        {
            if (AtkKind != "strike" || AtkMega) return;
            if (HeroesFx.Now - lastStrikeFrame < 0.25f) return;
            lastStrikeFrame = HeroesFx.Now;
            int slot = AtkGuard >= 0 && AtkGuard < 5 ? AtkGuard : AtkTarget;   // a guarded strike lands on the guard's card
            HeroFrame(pal.outline, at, pal.accent, HeroTargets(slot), 2);
            if (slot >= 0 && slot < 5 && fx != null) fx.FlashHero(slot);
        }

        // ------------------------------------------------------------------ pinned status marks (polish E19)

        FxItem burnPin, hexPin;

        /// <summary>
        /// Hands a cutscene's burn sigil or hex crescent to the boss after the shot: a small mark on a lower flank that
        /// follows the body pose and shows the moves left (flame notches for burn from the longest <c>g.burns</c> Left,
        /// pips for hex from <c>g.hex</c>). It goes away by itself when the rules count reaches 0, or when the game is
        /// replaced. For a short grace window the rules count may not have landed yet, so <paramref name="fallback"/>
        /// shows instead (previews and showcases).
        /// </summary>
        public void PinMark(string kind, int fallback)
        {
            bool burn = kind == "burn";
            if (!burn && kind != "hex") return;
            var old = burn ? burnPin : hexPin;
            if (old != null && old.Alive) UnityEngine.Object.Destroy(old.go);
            var game = G;
            var main = burn ? new Color(1f, 0.42f, 0.16f) : new Color(0.62f, 0.36f, 1f);
            var lit = burn ? new Color(1f, 0.78f, 0.42f) : new Color(0.88f, 0.78f, 1f);
            var side = new Vector2(burn ? -0.3f : 0.3f, -0.08f) * Size; // mid flank, clear of the strike telegraph under the boss
            var glow = FxTex.Get(FxShape.Glow); var core = FxTex.Get(burn ? FxShape.Star : FxShape.Slash); var pipTex = FxTex.Get(burn ? FxShape.Leaf : FxShape.Dot);
            const int MaxPips = 6;
            var halo = new Image[1]; var mark = new Image[1]; var pips = new Image[MaxPips];
            RectTransform kid(string n, Sprite sp, Color c, float add, out Image im)
            {
                var go = new GameObject(n, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var r = (RectTransform)go.transform; r.pivot = new Vector2(0.5f, 0.5f); r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                im = go.GetComponent<Image>(); im.sprite = sp; im.material = FxMat.Add(add); im.raycastTarget = false; im.color = Fx.Hdr(c, 0);
                return r;
            }
            var pin = S.Group(FxLayer.Impact, BodyToPlay(side), 3600f, (it, p) =>
            {
                int n = 0;
                if (game == fx.G && root != null) n = burn ? MaxLeft(game) : game.hex;
                if (n <= 0 && it.age < 0.8f) n = fallback;
                if (n <= 0 || root == null) { UnityEngine.Object.Destroy(it.go); return; }
                it.rt.anchoredPosition = BodyToPlay(side);
                float k = Ease.OutBack(Mathf.Clamp01(it.age / 0.18f), 2f);
                float flick = burn ? 0.85f + 0.15f * Mathf.PerlinNoise(it.age * 12f, 2.3f) : 0.9f + 0.1f * Mathf.Sin(it.age * 4f);
                halo[0].rectTransform.sizeDelta = Vector2.one * 110 * k * flick; halo[0].color = Fx.Hdr(main, 0.55f * Mathf.Clamp01(k));
                mark[0].rectTransform.sizeDelta = (burn ? new Vector2(52, 52) : new Vector2(78, 42)) * k;
                mark[0].rectTransform.localRotation = Quaternion.Euler(0, 0, burn ? 45 + it.age * 20f : 30);
                mark[0].color = Fx.Hdr(Color.Lerp(main, lit, 0.3f), Mathf.Clamp01(k));
                for (int i = 0; i < MaxPips; i++)
                {
                    var im = pips[i]; bool on = i < Mathf.Min(n, MaxPips);
                    float x = (i - (Mathf.Min(n, MaxPips) - 1) * 0.5f) * 22f;
                    im.rectTransform.anchoredPosition = new Vector2(x, -44);
                    im.rectTransform.sizeDelta = burn ? new Vector2(16, 30 * flick) : new Vector2(11, 11);
                    im.color = Fx.Hdr(main, on ? Mathf.Clamp01(k) : 0);
                }
            }, 0, true);
            kid("Halo", glow, main, 1.2f, out halo[0]).SetParent(pin.rt, false);
            kid("Mark", core, main, 1.4f, out mark[0]).SetParent(pin.rt, false);
            for (int i = 0; i < MaxPips; i++) kid("Pip" + i, pipTex, main, 1.4f, out pips[i]).SetParent(pin.rt, false);
            if (burn) burnPin = pin; else hexPin = pin;
        }

        static int MaxLeft(Game g) { int m = 0; foreach (var b in g.burns) if (b.Left > m) m = b.Left; return m; }

        public void Destroy() { FreePoses(); if (root != null) UnityEngine.Object.Destroy(root.gameObject); }
    }

    /// <summary>Stand-in for bosses without a view yet: an aura and a glowing core in the boss colours.</summary>
    public sealed class PlaceholderBoss : BossView
    {
        public override string BossName => "*";
        Image core;
        protected override void Build()
        {
            Part("Aura", FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * Size * 1.2f, null, FxMat.Add(1.4f), null, Fx.Hdr(pal.accent, 0.6f));
            Part("Body", FxTex.Get(FxShape.Gem), Vector2.zero, Vector2.one * Size * 0.6f, null, null, null, pal.body);
            core = Part("Core", FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * Size * 0.3f, null, FxMat.Add(3f), null, Fx.Hdr(pal.second, 1));
        }
        protected override void TickParts(float dt) { core.rectTransform.localScale = Vector3.one * (1 + 0.1f * Mathf.Sin(time * 3) + flash * 0.3f); }
        public override float Attack(string kind, int target, bool sweep, bool mega)
        {
            Key(new BossPose { dy = 20, sy = 0.06f }, 0.15f, 0.05f, 0.3f);
            float land = 0.34f;
            if (sweep || kind == "sweep" || kind == "drain") { float step = kind == "sweep" ? RowStep : 0.045f; for (int s = 0; s < 5; s++) { int k = s; S.After(land + step * s, () => Land(HeroesFx.CardTop(k), mega ? 2 : 1), true); } }
            else if (target >= 0) { Fx.Bolt(FxLayer.Travel, Centre, HeroesFx.CardTop(target), pal.accent, 0.16f, 90, 0, () => Land(HeroesFx.CardTop(target), mega ? 2 : 1), FxShape.Glow, 3f, 6, 0.18f, false, true); }
            return land;
        }
    }
}
