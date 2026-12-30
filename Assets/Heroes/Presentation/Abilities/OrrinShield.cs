using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// What Orrin's kit keeps on the hero row between casts, drawn from the rules' state each frame, so nothing can be left behind.
    /// The cracks: each attack he blocked (Hero.Blocks, 3 at most) strikes one crack of sunlight into the shield he is painted
    /// with. They stay with his figure through every pose until Shield Bash throws them at the boss (<see cref="Riposte"/>).
    /// Cover, his piece: while it is ready the top of a sandstone shield looks out over the ledge in front of the hero above the
    /// piece. When it takes an attack the shield slams up as the hit lands, cracks and falls to pieces, and the blow runs on as a
    /// spark into his own shield. Reduced motion: the shield fades in and out where it stands and nothing travels.
    /// </summary>
    public static class OrrinShield
    {
        internal const string Stone = "stone-shield", Dent = "sun-dent", Fall = "flip-shield-fall", Ram = "flip-shield-ram";
        /// <summary>The still's picture width against the shield's own, the falling sheet's, and the shield's height against its width.</summary>
        const float StillWide = 1.04f, FallWide = 1.95f, Tall = 1.74f;

        sealed class Crack { public RectTransform rt; public Image img, hot; public float age = 9; }
        sealed class Guard { public RectTransform rt; public Image img, hot; public float up; }

        static readonly Crack[] cracks = new Crack[3];
        static readonly Guard[] guards = new Guard[5];
        static readonly float[] coverAt = { -9, -9, -9, -9, -9 };
        static int shown, his = -1, coverFrame = -1; static float due;

        static RiposteTuning K => Tuning<RiposteTuning>.I;
        static bool Calm => FxStage.I != null && FxStage.I.feel != null && FxStage.I.feel.reducedMotion;

        /// <summary>How many cracks his shield shows now (tests).</summary>
        public static int Cracks => shown;
        /// <summary>He stands in front of his neighbours while his shield has a crack to show; without one the hero on his right hides most of it.</summary>
        public static bool InFront(int slot) => shown > 0 && slot == his;
        /// <summary>The stone shield waits in front of this hero (tests).</summary>
        public static bool Waiting(int slot) => guards[slot] != null && guards[slot].up > 0.5f;

        /// <summary>A new fight: everything goes at once.</summary>
        public static void Clear()
        {
            for (int i = 0; i < 3; i++) { if (cracks[i] != null && cracks[i].rt != null) Object.Destroy(cracks[i].rt.gameObject); cracks[i] = null; }
            for (int s = 0; s < 5; s++) { if (guards[s] != null && guards[s].rt != null) Object.Destroy(guards[s].rt.gameObject); guards[s] = null; coverAt[s] = -9; }
            shown = 0; due = 0; coverFrame = -1;
        }

        /// <summary>He blocked an attack: the crack shows when the hit lands on screen, or when the spark from a Cover reaches him.</summary>
        internal static void Blocked(HeroesFx fx, GameEvent e)
        {
            int s = e.Int("slot"); if (s < 0 || s >= 5) return;
            float wait = Mathf.Max(0, fx.shown.heroHold[s] - HeroesFx.Now);
            if (coverFrame == Time.frameCount) wait += CutsceneDirector.FastMode || Calm ? K.carry * 0.6f : K.carry;
            due = Mathf.Max(due, HeroesFx.Now + wait); FxStage.I.After(wait, () => fx.CardGlow(s, 0.8f), true);
        }

        /// <summary>Every frame from HeroesFx, on real seconds.</summary>
        public static void Tick(HeroesFx fx, float dt)
        {
            var g = fx.G; if (g == null || g.team == null || fx.game == null) return;
            Cover(fx, g, dt);
            Hero h = null; foreach (var x in g.team) if (x.Sp != null && x.Sp.Kind == "riposte" && x.Slot < 5) h = x;
            if (h == null || !FxArt.Usable(Dent)) { shown = 0; Hide(); return; }
            his = h.Slot; var shot = fx.Cine != null ? fx.Cine.Shot : null; bool mine = shot != null && shot.slot == h.Slot && shot.kind == "riposte";
            int want = mine && shot.t >= BandShot.Release && !shot.impacted ? 0 : Mathf.Min(3, h.Blocks);
            if (want < shown) shown = want;
            else if (HeroesFx.Now >= due) while (shown < want) { Make(shown); cracks[shown].age = 0; Struck(fx, h.Slot, shown); shown++; }
            var fig = fx.HeroFigure(h.Slot); if (fig == null || shown == 0) { Hide(); return; }
            for (int i = 0; i < 3; i++)
            {
                var c = cracks[i]; if (c == null || c.rt == null) continue;
                bool on = i < shown && fig.enabled; if (c.rt.gameObject.activeSelf != on) c.rt.gameObject.SetActive(on);
                if (!on) continue;
                c.age += dt; if (c.rt.parent != fig.rectTransform) c.rt.SetParent(fig.rectTransform, false);
                Lay(fx, h.Slot, i, out var share, out float wide, out var lie); var size = fig.rectTransform.rect.size;
                c.rt.anchorMin = c.rt.anchorMax = new Vector2(share.x, 1 - share.y); c.rt.anchoredPosition = Vector2.zero;
                Dress(c, wide * size.x, lie, i, h.Hp > 0 ? 1 : 0.55f, fig.color.a);
            }
        }

        static void Hide() { foreach (var c in cracks) if (c != null && c.rt != null && c.rt.gameObject.activeSelf) c.rt.gameObject.SetActive(false); }

        /// <summary>Where crack <paramref name="i"/> sits on the figure: shares of its picture, its width as a share of the picture's, and how the shield lies.</summary>
        static void Lay(HeroesFx fx, int slot, int i, out Vector2 share, out float wide, out Vector2 lie)
        {
            var k = K; var pose = fx.game.HeroPoseNow(slot); share = k.plainFace[i]; wide = 0.16f; lie = new Vector2(-8, 0.85f);
            if (pose == null) return;
            string name = pose.Value.ToString().ToLowerInvariant(); var f = k.faces[0]; foreach (var x in k.faces) if (x.pose == name) f = x;
            var canvas = Tuning<HeroPoseTuning>.I.canvas; var at = f.At(i); share = new Vector2(at.x / canvas.x, at.y / canvas.y); wide = k.dentSize.x / canvas.x; lie = f.lie;
        }

        static void Dress(Crack c, float wide, Vector2 lie, int i, float strong, float alpha)
        {
            var k = K; float q = Mathf.Clamp01(c.age / k.flare.x), hot = 1 - Ease.OutQuad(q), open = Calm ? 1 : 1 + k.flare.y * (1 - Ease.OutCubic(q));
            c.rt.localRotation = Quaternion.Euler(0, 0, lie.x); c.rt.localScale = new Vector3(lie.y * open, open, 1);
            c.img.rectTransform.sizeDelta = Vector2.one * wide; c.hot.rectTransform.sizeDelta = Vector2.one * wide * k.heat.x;
            float breath = Calm ? 0 : Mathf.Sin(HeroesFx.Now * 3.1f + i * 1.9f);
            c.img.color = new Color(1, 1, 1, alpha * Mathf.Lerp(0.6f, 1, strong)); c.hot.color = Fx.Hdr(k.sun, alpha * strong * (k.heat.y + k.heat.z * breath + k.heat.w * hot));
        }

        static void Make(int i) { if (cracks[i] == null || cracks[i].rt == null) cracks[i] = New(i, null); }

        static Crack New(int i, RectTransform parent)
        {
            var c = new Crack { rt = Node("SunCrack" + i, parent) }; c.img = Pic(c.rt, FxArt.Get(Dent, i), FxMat.Alpha());
            var glow = FxArt.Pick("fx-glow"); c.hot = Pic(c.rt, glow != null ? glow : FxTex.Get(FxShape.Glow), FxMat.Add(1.1f)); return c;
        }

        /// <summary>A crack is struck in: a few sparks off the shield.</summary>
        static void Struck(HeroesFx fx, int slot, int i)
        {
            if (Calm || fx.HeroFigure(slot) == null) return;
            Fx.Emit(FxLayer.Impact, OnShield(fx, slot, i), Sparks(CutsceneDirector.FastMode ? K.dentSparks / 2 : K.dentSparks, 380)); fx.Nudge(slot, new Vector2(0, -6), 0.16f);
        }

        static FxBurst Sparks(int n, float speed)
        {
            var b = Fx.Sparks(K.pale, K.sun).Count(n); b.lifeMin = 0.18f; b.lifeMax = 0.4f; b.speedMin = speed * 0.3f; b.speedMax = speed; b.sizeMin = 6; b.sizeMax = 13; b.gravity = 700; b.real = true; b.intensity = 1.2f; return b.Settle(4);
        }

        /// <summary>Crack <paramref name="i"/>'s place on the shield he holds now, play pixels.</summary>
        static Vector2 OnShield(HeroesFx fx, int slot, int i)
        {
            var fig = fx.HeroFigure(slot); if (fig == null) return HeroesFx.Card(slot);
            Lay(fx, slot, i, out var share, out _, out _); var r = fig.rectTransform.rect;
            return FxStage.I.Layer(FxLayer.Impact).InverseTransformPoint(fig.rectTransform.TransformPoint(new Vector2(r.xMin + share.x * r.width, r.yMax - share.y * r.height)));
        }

        // ---- the cast: the same cracks on the big figure and on the lit caster ----

        /// <summary>The cracks light up on the shield of the big figure in the band, one after the other, and once more on the lit caster until the ram leaves.</summary>
        internal static void OnCast(CineShot s, int n)
        {
            if (n <= 0 || !FxArt.Usable(Dent)) return;
            var k = K; var made = new Crack[n];
            if (s.charImg != null) s.Own(s.S.Group(s.PropLayer, Vector2.zero, 9f, (it, p) =>
            {
                for (int i = 0; i < n; i++)
                {
                    if (s.t < k.bandLight.x + k.bandLight.y * i) continue;
                    var c = made[i]; if (c == null) { c = made[i] = New(i, it.rt); c.age = 0; if (!s.Calm) s.Emit(FxLayer.CineFront, Band(s, i), Sparks(8, 520)); }
                    c.age += FxClock.RealDt; c.rt.anchoredPosition = Band(s, i);
                    Dress(c, k.dentSize.y, new Vector2(-9, 0.9f), i, 1, 1 - s.Win(s.posed ? s.BandShut.x : 0.56f, s.posed ? s.BandShut.y : 0.6f));
                }
            }, 0, true));
            if (!s.posed) return;
            var lit = new Crack[n]; var root = s.Own(s.S.Group(FxLayer.CineFront, Vector2.zero, 9f, null, 0, true));
            var u = s.full ? Tuning<HeroPoseTuning>.I.rowLit : Tuning<HeroPoseTuning>.I.rowLitFast; bool hooked = false;
            root.tick = (it, p) => { if (!hooked && s.followRow != null) { hooked = true; s.followRow += Follow; } };
            void Follow()
            {
                if (root.rt == null) return;
                var fig = s.fx.HeroFigure(s.slot); float a = s.t >= BandShot.Release ? 0 : s.Win(u.x, u.y);
                for (int i = 0; i < n; i++)
                {
                    var c = lit[i] ?? (lit[i] = New(i, root.rt)); if (c.rt == null) return;
                    c.rt.gameObject.SetActive(a > 0 && fig != null); if (a <= 0 || fig == null) continue;
                    c.age = Mathf.Lerp(0.9f, 0.4f, s.Win(u.x, BandShot.Release)) * k.flare.x;   // they grow hot as he coils
                    Lay(s.fx, s.slot, i, out var share, out float wide, out var lie); var rt = fig.rectTransform; var r = rt.rect;
                    c.rt.anchoredPosition = s.ToPlay(rt, new Vector2(r.xMin + share.x * r.width, r.yMax - share.y * r.height));
                    Dress(c, wide * r.width * rt.lossyScale.x / Mathf.Max(1e-5f, root.rt.lossyScale.x), lie, i, 1, a);
                }
            }
        }

        static Vector2 Band(CineShot s, int i) => s.BandProp() + s.ToPlay(s.charImg, CineShot.OnPicture(K.bandFace[i])) - s.ToPlay(s.charImg, CineShot.OnPicture(K.bandFace[0]));

        // ---- Cover ----

        /// <summary>The top of the stone shield looks out over the ledge in front of a hero a ready Cover will guard.</summary>
        static void Cover(HeroesFx fx, Game g, float dt)
        {
            if (!FxArt.Usable(Stone)) return;
            var k = K;
            for (int s = 0; s < 5 && s < g.team.Length; s++)
            {
                // a cover that has just been used waits on until its shield comes up for the hit
                float left = coverAt[s] - HeroesFx.Now; bool used = left <= 0 && left > -0.3f;
                bool on = left > 0 || (!used && g.hpc != null && !g.over && g.team[s].Hp > 0 && Rules.CoverOf(g, g.team[s]) != null);
                var w = guards[s]; if (w == null) { if (!on) continue; w = guards[s] = new Guard(); }
                w.up = used ? 0 : Mathf.MoveTowards(w.up, on ? 1 : 0, dt / Mathf.Max(0.01f, k.wait.z));
                if (w.rt == null)
                {
                    var front = fx.game.HeroFront(s); if (front == null) continue;
                    w.rt = Node("CoverReady", front); w.rt.SetAsFirstSibling();   // under the bubbles
                    w.img = Pic(w.rt, FxArt.Get(Stone, 0), FxMat.Alpha()); w.hot = Pic(w.rt, FxArt.Get(Stone, 0), FxMat.Silhouette(1, true));
                }
                bool show = w.up > 0; if (w.rt.gameObject.activeSelf != show) w.rt.gameObject.SetActive(show);
                if (!show) continue;
                float e = Calm ? 1 : Ease.OutBack(w.up, 1.2f), a = Calm ? w.up : 1; Rise(w.img, k.wait.x, k.wait.y * e); Rise(w.hot, k.wait.x, k.wait.y * e);
                w.rt.anchoredPosition = HeroesFx.CardFeet(s) - HeroesFx.Card(s);
                var t = k.waitTint; t.a *= a; w.img.color = t; w.hot.color = Fx.Hdr(k.sun, a * k.waitGlow * (Calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(HeroesFx.Now * 2.4f)));
            }
        }

        /// <summary>The shield stands out of the ledge by this share of its height; the rest is cut off where the ledge hides it.</summary>
        static void Rise(Image img, float wide, float share)
        {
            var size = new Vector2(wide * StillWide, wide * StillWide / FxArt.Aspect(Stone)); img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Vertical; img.fillOrigin = (int)Image.OriginVertical.Top;
            img.fillAmount = Mathf.Clamp01(share); img.rectTransform.sizeDelta = size; img.rectTransform.anchoredPosition = new Vector2(0, (share - 0.5f) * size.y);
        }

        /// <summary>His piece took an attack for the hero over it. Nothing without the art.</summary>
        internal static void Take(HeroesFx fx, GameEvent e)
        {
            var S = FxStage.I; int s = e.Int("for"), by = e.Int("slot"), j = e.Int("j"); if (S == null || s < 0 || s >= 5 || !FxArt.Usable(Stone)) return;
            var k = K; bool calm = Calm, fast = CutsceneDirector.FastMode; coverFrame = Time.frameCount;
            float land = Mathf.Max(0.02f, fx.shown.heroHold[s] - HeroesFx.Now - Tuning<HeroesFxTuning>.I.holdAfter.y), up = Mathf.Min(k.coverTime.x, land), stand = fast ? k.coverTime.z : k.coverTime.y;
            coverAt[s] = HeroesFx.Now + land - (calm ? 0 : up);
            var foot = HeroesFx.CardFeet(s); float wide = k.cover, high = wide * Tall; var chest = foot + new Vector2(0, high * 0.55f);
            // the piece sends it: light runs up the column to the ledge
            if (j >= 0 && j < FightLayout.Cells)
            {
                var at = HeroesFx.Cell(j); Fx.Glow(FxLayer.BoardFx, at, k.sun, 230, 0.35f, 1.6f);
                if (!calm) BandShot.Dart(FxLayer.BoardFx, at, foot, 0, 0, Mathf.Max(0.06f, land - up), "sun-glint", 1, 90, null);
            }
            if (calm)
            {
                Stand(S, foot, wide, 1, k.coverCalm, land * 0.5f, (it, p) => it.img.color = new Color(1, 1, 1, Ease.Win(p, 0, 0.15f) * (1 - Ease.Win(p, 0.65f, 1))));
                S.After(land, () => HeroesAudio.Play(SoundId.ShieldBlock, 1, 1, HeroesAudio.PanFor(s / 4f)), true); return;
            }
            // up out of the ledge
            float from = k.wait.y;
            Stand(S, foot, wide, 0, up, land - up, (it, p) => Rise(it.img, wide, Mathf.LerpUnclamped(from, 1, Ease.OutBack(p, 1.1f))));
            S.After(land - up * 0.7f, () => Dust(foot, fast ? 4 : 7, wide * 0.45f), true);
            // it takes the blow: cracked, pushed down, with the light of it in the seams
            // (on the screen's own layer, and last there: the boss's impact frame would cover it at the very moment it counts)
            Stand(S, foot, wide, 1, stand, land, (it, p) =>
            {
                it.rt.SetAsLastSibling();
                float q = 1 - Ease.OutCubic(p * 2); it.rt.localScale = new Vector3(1 + 0.12f * q, 1 - 0.1f * q, 1); it.rt.anchoredPosition = foot + new Vector2(5 * Mathf.Sin(p * 26) * (1 - p), 0);
            }, FxLayer.Screen);
            var hot = Stand(S, foot, wide, 1, stand + 0.06f, land, (it, p) => { it.rt.SetAsLastSibling(); it.img.color = Fx.Hdr(Color.Lerp(k.pale, k.sun, p), 0.8f * (1 - Ease.OutQuad(p))); }, FxLayer.Screen); hot.img.material = FxMat.Silhouette(1.1f, true);
            S.After(land, () =>
            {
                // behind the shield and short: a big one hid the face of the hero he stands in for
                Fx.Flip(FxLayer.Impact, "flip-light-flash", chest, wide * 2.4f, fast ? 0.16f : 0.22f, k.sun, 0, 0.8f, 0, true);
                var b = Sparks(fast ? 8 : 16, 760); b.angle = 90; b.arc = 200; Fx.Emit(FxLayer.Impact, chest, b);
                S.Shake(2, Vector2.down); S.HitStop(1); fx.Nudge(s, new Vector2(0, -8), 0.18f);
                HeroesAudio.Play(SoundId.ShieldBlock, 1, 1, HeroesAudio.PanFor(s / 4f));
                if (by >= 0 && by < 5 && by != s) BandShot.Dart(FxLayer.Numbers, chest, OnShield(fx, by, 0), 60, 0.04f, (fast ? 0.6f : 1) * k.carry, "sun-glint", 1, 84, null);
            }, true);
            // and falls to pieces
            var fallen = Fx.Flip(FxLayer.Numbers, Fall, foot + new Vector2(0, high * 0.5f + wide * 0.02f), wide * FallWide, fast ? k.fall.y : k.fall.x, null, 0, 1, land + stand, true);
            if (fallen != null) { fallen.rt.SetAsFirstSibling(); S.After(land + stand + 0.12f, () => Dust(foot, fast ? 3 : 6, wide * 0.6f), true); }
        }

        /// <summary>A still of the shield on the ledge at <paramref name="foot"/>, over the boss's blow and under every number.</summary>
        static FxItem Stand(FxStage S, Vector2 foot, float wide, int cell, float life, float delay, System.Action<FxItem, float> tick, FxLayer layer = FxLayer.Numbers)
        {
            var it = S.Group(layer, foot, life, null, delay, true); it.img = Pic(it.rt, FxArt.Get(Stone, cell), FxMat.Alpha()); Rise(it.img, wide, 1); it.img.color = Color.white; it.rt.SetAsFirstSibling();
            it.tick = tick; return it;
        }

        static void Dust(Vector2 foot, int n, float half)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var b = Fx.Smoke(Fx.Hdr(K.stone, 0.6f)).Count(n); b.arc = 50; b.angle = side > 0 ? 22 : 158; b.radius = 20; b.lifeMin = 0.3f; b.lifeMax = 0.6f;
                b.speedMin = 70; b.speedMax = 260; b.sizeMin = 36; b.sizeMax = 78; b.gravity = -40; b.Settle(3); b.real = true;
                Fx.Emit(FxLayer.Impact, foot + new Vector2(side * half, 10), b);
            }
        }

        internal static RectTransform Node(string name, RectTransform parent)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; if (parent != null) rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = Vector2.zero; rt.anchoredPosition = Vector2.zero; return rt;
        }

        internal static Image Pic(RectTransform parent, Sprite sprite, Material mat)
        {
            var img = Node("Pic", parent).gameObject.AddComponent<Image>(); img.sprite = sprite; img.material = mat; img.raycastTarget = false; img.color = new Color(1, 1, 1, 0); return img;
        }
    }
}
