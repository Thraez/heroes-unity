using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Bosses
{
    /// <summary>
    /// The Sealed Vault stands where a boss would (Rules.StartVault): a round door with five locks in a row. A cleared square sends its
    /// light to the next lock, whose keyhole brightens; a full one opens. The last one opens the door. The squares are BoardFx.Vault.cs.
    /// </summary>
    public sealed class SealedVault : BossView
    {
        public override string BossName => Rules.VaultName;
        static VaultTuning K => Tuning<VaultTuning>.I;

        Image door, open, white, glow; readonly Image[] shut = new Image[5], lit = new Image[5]; readonly float[] openAt = { -1, -1, -1, -1, -1 };
        float doorAt = -1, charge, shutAt = -1; int keys = 5;

        protected override bool Breathes => false;
        protected override BossPose Idle(float t) => BossPose.Zero;

        Vector2 Socket(int n) { var k = K; float s = k.door / 1024; return k.doorAt + new Vector2((k.sockets[Slot(n)] - 512) * s, (512 - k.socketRow) * s); }
        // Fewer than five locks stand in the middle sockets.
        int Slot(int n) => Mathf.Clamp(n + (5 - keys) / 2, 0, 4);
        /// <summary>Play px of a lock, 0 the first.</summary>
        public Vector2 LockAt(int n) => BodyToPlay(Socket(Mathf.Clamp(n, 0, keys - 1)));

        protected override void Build()
        {
            pal = new HeroesPalette.BossCols { slug = pal.slug, body = new Color(0.16f, 0.2f, 0.3f), accent = K.gold, second = new Color(1f, 0.93f, 0.7f), outline = new Color(0.05f, 0.06f, 0.12f), rim = K.gold };
            var k = K; var v = fx != null && fx.G != null ? fx.G.vault : null; keys = v != null ? Mathf.Clamp(v.Keys, 1, 5) : 5; BuildBg();
            Part("Shadow", FxTex.Get(FxShape.Glow), new Vector2(0, -k.door * 0.47f), new Vector2(k.door * 1.1f, 120), null, FxMat.Alpha(), null, new Color(0, 0, 0, 0.8f));
            Part("Aura", FxTex.Get(FxShape.Glow), k.doorAt, Vector2.one * k.door * 1.45f, null, FxMat.Add(1.1f), null, Fx.Hdr(k.gold, 0.12f));
            var size = Vector2.one * k.door; open = Part("Open", UiArt.Get("vault-door-open"), k.doorAt, size); open.enabled = false; door = Part("Door", UiArt.Get("vault-door"), k.doorAt, size);
            for (int i = 0; i < keys; i++)
            {
                var at = Socket(i); var s = Vector2.one * k.lockSize * k.door / 1024; shut[i] = Part("Lock" + i, UiArt.Get("vault-lock"), at, s); lit[i] = Part("Lit" + i, UiArt.Get("vault-lock-open"), at, s, null, null, null, new Color(1, 1, 1, 0));
            }
            white = Part("White", FxTex.Get(FxShape.Glow), k.doorAt, size * 1.5f, null, FxMat.Add(2.2f), null, new Color(1, 1, 1, 0));
            Targets = new[] { door.rectTransform };
        }

        void BuildBg()
        {
            var sp = UiArt.Get("ui-place-vault"); if (sp == null) return; var k = K; var go = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rt = (RectTransform)go.transform; rt.SetParent(root, false); rt.SetAsFirstSibling(); rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = k.bgSize; rt.anchoredPosition = k.bgOffset;
            var im = go.GetComponent<RawImage>(); im.raycastTarget = false; HangPicture(im, sp); AddBackdropShade(rt);
        }

        protected override void TickParts(float dt)
        {
            if (door == null) return; var k = K; var v = fx.G != null ? fx.G.vault : null; if (v == null) return;
            for (int i = 0; i < keys; i++) if (openAt[i] < 0 && v.Got > i) openAt[i] = time + k.open.x;   // the rules say so; the light is on its way
            int next = 0; while (next < keys && openAt[next] >= 0 && time >= openAt[next]) next++;
            float goal = v.Got > next ? 1 : 1 - v.Area.Count / (float)(Data.VaultSide * Data.VaultSide); charge = Mathf.MoveTowards(charge, goal, dt * 1.6f);
            for (int i = 0; i < keys; i++)
            {
                bool on = openAt[i] >= 0 && time >= openAt[i]; float t = on ? time - openAt[i] : 0;
                if (on && t - dt < 0) { charge = 0; Burst(i); }
                float beat = Calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(time * 4), a = on ? 1 : i == next ? charge * k.keyhole * (0.8f + 0.2f * beat) : 0;
                float pop = on ? 1 + k.open.y * (1 - Ease.OutCubic(Mathf.Clamp01(t / k.open.z))) : 1; var side = open.enabled ? 0 : 1;
                lit[i].color = new Color(1, 1, 1, a * side); shut[i].color = new Color(1, 1, 1, side * (on ? 0 : 1)); lit[i].rectTransform.localScale = shut[i].rectTransform.localScale = Vector3.one * (Calm ? 1 : pop);
            }
            if (doorAt >= 0)
            {
                float t = time - doorAt; open.enabled = t >= 0.12f; door.enabled = !open.enabled; white.color = Fx.Hdr(Color.white, t < 0.12f ? t / 0.12f : 0.95f * Mathf.Exp(-(t - 0.12f) * 3.2f));
                float s = Calm ? 1 : 1 + 0.06f * Mathf.Exp(-Mathf.Max(0, t - 0.12f) * 5); open.rectTransform.localScale = Vector3.one * s;
            }
            else if (shutAt >= 0) door.color = Color.Lerp(Color.white, new Color(0.42f, 0.44f, 0.55f), Mathf.Clamp01((time - shutAt) / 0.5f));
        }

        void Burst(int n)
        {
            var at = LockAt(n); var k = K; var gold = k.gold; if (Fx.Flip(FxLayer.Impact, "flip-vault-lock", at, k.burst.x) == null) Fx.Ring(FxLayer.Impact, at, gold, 40, 300, 0.4f, 1.5f);
            Fx.Glow(FxLayer.Impact, at, gold, 340, 0.45f, 1.5f); Fx.Emit(FxLayer.Impact, at, Fx.Glints(gold, Color.white).Count(14)); Fx.Emit(FxLayer.Impact, at, Fx.Sparks(gold, Color.white).Count(10));
            HeroesAudio.Play(SoundId.BudOpen); Haptics.Hit(3); S.Shake(3, Vector2.up); S.HitStop(2); Key(new BossPose { dy = -8, sy = -0.012f }, 0.03f, 0.03f, 0.25f);
        }

        /// <summary>Nothing of the vault attacks.</summary>
        public override float Attack(string kind, int target, bool sweep, bool mega) => 0.2f;

        /// <summary>The last lock is open: light, and the door stands open.</summary>
        public override float Die()
        {
            var k = K; doorAt = time; var at = BodyToPlay(k.doorAt); HeroesAudio.Play(SoundId.WallBurst); Haptics.Hit(6);
            S.After(0.1f, () =>
            {
                Fx.Flip(FxLayer.Impact, "flip-vault-burst", at, k.burst.y); Fx.Ring(FxLayer.Impact, at, k.gold, 200, 1300, 0.7f, 2f); Fx.Emit(FxLayer.Impact, at, Fx.Glints(k.gold, Color.white).Count(40)); S.Shake(5); S.PostPulse(1f);
                Fx.Flip(FxLayer.Impact, "flip-vault-glow", at, k.burst.z, 2.6f);
            }, true);
            return 1.5f;
        }

        /// <summary>The moves are up: it drops into its frame and goes dark.</summary>
        public void Shut()
        {
            shutAt = time; HeroesAudio.Play(SoundId.WallRise); S.Shake(6, Vector2.down); S.HitStop(4); Haptics.Hit(5); Key(new BossPose { dy = -26, sy = -0.02f }, 0.05f, 0.06f, 0.35f);
            var b = Fx.Smoke(new Color(0.3f, 0.26f, 0.22f, 0.6f)).Count(12); b.radius = 260; Fx.Emit(FxLayer.Impact, BodyToPlay(new Vector2(0, -K.door * 0.45f)), b);
        }

        /// <summary>One "vault" event of the rules.</summary>
        public static void Play(HeroesFx fx, GameEvent e)
        {
            var k = K; var v = fx.G != null ? fx.G.vault : null; if (v == null) return; var view = fx.Boss.View as SealedVault; var S = fx.S;
            switch (e.Str("op"))
            {
                case "clear":
                    {
                        // before the key is counted: the lock these squares are for
                        var to = view != null ? view.LockAt(e.Int("left") == 0 ? v.Got - 1 : v.Got) : fx.BossCentre; int n = 0; bool cast = e.Str("why") == "cast";
                        foreach (int j in e.Ints("cells"))
                        {
                            var at = HeroesFx.Cell(j); Fx.Glow(FxLayer.BoardFx, at, k.gold, cast ? 300 : 210, 0.3f, cast ? 1.4f : 0.9f); if (cast) Fx.Ring(FxLayer.BoardFx, at, k.gold, 60, 230, 0.3f, 1.3f);
                            BoardLook.Mote(S, FxLayer.Travel, at, to, 3, k.gold, k.mote.y, k.mote.x, 0.03f * n++);
                        }
                        break;
                    }
                case "key":
                    // said beside the door: the board is full of marks
                    if (e.Int("n") < v.Keys) { int by = v.Key; S.After(k.open.x, () => fx.Numbers.Stamp("LOCK OPEN  +" + by, fx.BossCentre + k.say, Color.Lerp(k.gold, Color.white, 0.35f), 62, 1.1f), true); }
                    fx.shown.bossHold = Mathf.Max(fx.shown.bossHold, HeroesFx.Now + k.open.x + k.doorWait); break;
                case "sand": foreach (int j in e.Ints("cells")) { var at = HeroesFx.Cell(j); Fx.Glow(FxLayer.BoardFx, at, k.sand, 210, 0.3f, 1f); Fx.Emit(FxLayer.BoardFx, at, Fx.Glints(k.sand, Color.white).Count(6)); } break;
                case "extend":
                    HeroesAudio.Play(SoundId.HeroOut); fx.Numbers.Stamp("+" + e.Int("by") + " MOVES", fx.Board.SandAt, Color.Lerp(k.sand, Color.white, 0.3f), 92, 1.1f);
                    for (int i = 0; i < 6; i++) BoardLook.Mote(S, FxLayer.Travel, fx.Board.SandAt, fx.BossCentre + new Vector2(300, 120), 1, k.sand, k.mote.y * 1.4f, k.mote.x, 0.04f * i);
                    break;
                case "shut": if (view != null) view.Shut(); break;
            }
        }
    }
}
