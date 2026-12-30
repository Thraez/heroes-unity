using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The seeds of Seedpod, Linnea's piece (flip-seedpod). They are drawn from the rules' state every frame and lie on their
    /// space of the board, at the foot of the tile, so the gems fall past them and still show their colour. Closed while the
    /// move that left it runs; as soon as a swap can open it (g.seeds, or g.newSeeds with the board at rest) it splits, sprouts
    /// , the tile glows, a flower opens in its top corner and now and then a petal rises from it, so it is
    /// found at a glance among any gems. A match through it ("seed") opens it as a flower, which flies to the hero and stands in front of them
    /// as a shield of petals. Fast effects: quicker. Reduced motion: it changes and fades where it lies, and the flower opens at the hero.
    /// </summary>
    public sealed class SeedBed : MonoBehaviour
    {
        const string Sheet = "flip-seedpod"; const int Grown = 7; const float Width = 188;
        sealed class Seed { public int j; public RectTransform rt; public FlipGraphic pic, flower; public Image light, frame; public float age, up, gone = -1, lift = 0.6f; public bool sprouted; }
        static SeedBed live; readonly List<Seed> seeds = new List<Seed>(); HeroesFx fx; Game game; float idle;

        /// <summary>Seeds on the board now, or only those that have sprouted (tests).</summary>
        public static int Count(bool sprouted) { int n = 0; if (live != null) foreach (var s in live.seeds) if (s.gone < 0 && (!sprouted || s.sprouted)) n++; return n; }

        /// <summary>Her piece left a seed on <paramref name="j"/>. False without the sheets, so the caller keeps its mark.</summary>
        public static bool Drop(HeroesFx fx, int j)
        {
            var S = FxStage.I; if (S == null || fx == null || j < 0 || j >= FightLayout.Cells || !FxArt.Usable(Sheet) || !Spring.Usable) return false;
            if (live != null && live.game != fx.G) { Destroy(live.gameObject); live = null; }
            if (live == null)
            {
                var go = new GameObject("SeedBed", typeof(RectTransform)); live = go.AddComponent<SeedBed>(); live.fx = fx; live.game = fx.G;
                var rt = (RectTransform)go.transform; rt.SetParent(S.Layer(FxLayer.BoardFx), false); rt.SetAsFirstSibling(); rt.anchorMin = rt.anchorMax = rt.pivot = rt.anchoredPosition = rt.sizeDelta = Vector2.zero;
                if (fx.game != null) fx.game.Seen += live.Saw;
            }
            var at = HeroesFx.Cell(j); Fx.Glow(FxLayer.BoardFx, at, Spring.Pink, 260, 0.4f, 0.8f);
            if (!ElementFx.Calm) { var p = Spring.Petals(ElementFx.Bits(9), 140, 380, 26, 48); p.real = true; Fx.Emit(FxLayer.BoardFx, at, p); }
            return true;
        }

        void OnDestroy() { if (live == this) live = null; if (fx != null && fx.game != null) fx.game.Seen -= Saw; }

        void Lay(int j)
        {
            var go = new GameObject("Seed" + j, typeof(RectTransform)); var rt = (RectTransform)go.transform; rt.SetParent(transform, false); rt.anchorMin = rt.anchorMax = Vector2.zero; rt.sizeDelta = Vector2.zero; rt.anchoredPosition = HeroesFx.Cell(j);
            var aura = UiArt.Get("piece-aura"); var s = new Seed { j = j, rt = rt, frame = Spring.Light(rt, aura != null ? 204 : 230), light = Spring.Light(rt, 150), pic = Spring.Part(rt, Sheet, Width) };
            s.flower = Spring.Part(rt, Spring.Flower, 104); s.flower.rectTransform.anchoredPosition = new Vector2(66, 66); s.flower.color = Color.clear;
            if (aura != null) s.frame.sprite = aura; s.light.rectTransform.anchoredPosition = new Vector2(0, -52); seeds.Add(s);
        }

        Seed Find(int j) { foreach (var s in seeds) if (s.j == j && s.gone < 0) return s; return null; }

        void Update()
        {
            float dt = FxClock.RealDt; var g = fx != null ? fx.G : null; if (FxStage.I == null || g == null) return;
            bool same = g == game && !g.over;
            if (same) { foreach (int j in g.newSeeds) if (Find(j) == null) Lay(j); foreach (int j in g.seeds) if (Find(j) == null) Lay(j); }
            bool rest = same && g.newSeeds.Count > 0 && Rules.CanSwap(g) && Rules.BoardFree(g);
            for (int i = seeds.Count - 1; i >= 0; i--)
            {
                var s = seeds[i]; s.age += dt; bool old = same && g.seeds.Contains(s.j), young = same && g.newSeeds.Contains(s.j);
                if (s.gone < 0 && !old && !young) s.gone = 0;
                if (s.gone >= 0) { s.gone += dt; if (s.gone > 0.25f) { Destroy(s.rt.gameObject); seeds.RemoveAt(i); continue; } }
                if ((old || rest && young) && !s.sprouted && s.age > 0.35f) { s.sprouted = true; Sprout(s.j); }
                Draw(s, dt);
            }
            idle = seeds.Count > 0 ? 0 : idle + dt; if (idle > 1) Destroy(gameObject);
        }

        static void Sprout(int j)
        {
            var at = HeroesFx.Cell(j) + new Vector2(0, -50); Fx.Glow(FxLayer.BoardFx, at, Spring.Cream, 280, 0.45f, 0.8f); HeroesAudio.Play(SoundId.BudOpen, 1.25f, 0.6f, HeroesAudio.PanFor(j % 5 / 4f)); if (ElementFx.Calm) return;
            var p = Spring.Petals(ElementFx.Bits(5), 90, 240, 20, 36); p.angle = 90; p.arc = 140; p.real = true; Fx.Emit(FxLayer.BoardFx, at, p);
        }

        static void Draw(Seed s, float dt)
        {
            bool calm = ElementFx.Calm; float grow = CutsceneDirector.FastMode ? 0.3f : 0.5f; s.up = Mathf.MoveTowards(s.up, s.sprouted ? 1 : 0, calm ? 1 : dt / grow);
            float beat = calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(s.age * 3.1f), a = calm ? Mathf.Clamp01(s.age / 0.2f) : 1, y = -52, size = 1;
            if (!calm)
            {
                // it drops onto the tile, bounces once, and shivers now and then while it is shut
                float t = s.age / 0.22f; if (t < 1) { y += 120 * (1 - t * t); a = Mathf.Clamp01(t * 4); } else if (t < 2) y += 22 * Mathf.Sin((t - 1) * Mathf.PI);
                float kick = s.up > 0 && s.up < 1 ? Mathf.Sin(s.up * Mathf.PI) : 0; size = 1 + 0.12f * kick + (s.up >= 1 ? 0.025f * beat : 0);
                float shiver = s.sprouted ? 2.2f * Mathf.Sin(s.age * 1.9f) : Mathf.Repeat(s.age, 1.4f) < 0.3f ? 5 * Mathf.Sin(s.age * 45) : 0; s.pic.rectTransform.localRotation = Quaternion.Euler(0, 0, shiver);
            }
            if (s.gone >= 0) a *= 1 - Mathf.Clamp01(s.gone / 0.15f);
            s.pic.rectTransform.anchoredPosition = new Vector2(0, y); s.pic.rectTransform.localScale = Vector3.one * size; s.pic.Show(Grown * Ease.OutQuad(s.up)); s.pic.color = new Color(1, 1, 1, a);
            s.light.color = Fx.Hdr(Color.Lerp(Spring.Pink, Spring.Cream, 0.5f * s.up), a * (0.16f + s.up * (0.24f + 0.16f * beat))); s.frame.color = Fx.Hdr(Spring.Pink, a * s.up * (0.72f + 0.4f * beat));
            float o = Mathf.Clamp01(s.up * 1.6f - 0.6f); s.flower.Show(calm ? Spring.Open : Mathf.Lerp(0, Spring.Open - 0.8f + 0.8f * beat, o)); s.flower.color = new Color(1, 1, 1, a * Mathf.Clamp01(o * 5));
            s.flower.rectTransform.localScale = Vector3.one * (calm ? 1 : Mathf.LerpUnclamped(0.3f, 1, Ease.OutBack(o))); s.flower.rectTransform.localRotation = Quaternion.Euler(0, 0, calm ? 0 : 9 * Mathf.Sin(s.age * 1.6f));
            if (calm || s.up < 1 || s.gone >= 0 || (s.lift -= dt) > 0) return;
            s.lift = 1.3f; var p = Spring.Petals(1, 60, 120, 26, 36); p.angle = 70; p.arc = 50; p.gravity = -30; p.real = true; Fx.Emit(FxLayer.BoardFx, HeroesFx.Cell(s.j) + new Vector2(60, 70), p);
        }

        // ------------------------------------------------------------------ a match went through it

        void Saw(GameEvent e)
        {
            if (e.T != "hpiece" || e.Str("op") != "seed") return; int j = e.Int("j"), slot = e.Int("slot"); if (j < 0 || j >= FightLayout.Cells || slot < 0 || slot >= 5) return;
            bool calm = ElementFx.Calm, fast = CutsceneDirector.FastMode; Vector2 from = HeroesFx.Cell(j), to = HeroesFx.CardFeet(slot) + new Vector2(0, 92);
            float open = calm ? 0 : fast ? 0.12f : 0.2f, fly = calm ? 0 : fast ? 0.2f : 0.3f, size = 250; var S = FxStage.I;
            if (!calm)
            {
                Fx.Glow(FxLayer.BoardFx, from, Spring.Pink, 360, 0.4f, 0.9f); var p0 = Spring.Petals(ElementFx.Bits(12), 200, 520, 28, 54); p0.real = true; Fx.Emit(FxLayer.BoardFx, from, p0);
                var mid = BandShot.Bend(from, to, 90);
                Vector2 Way(float q) { float v = 1 - q; return v * v * from + 2 * v * q * mid + q * q * to; }
                Fx.Flip(FxLayer.Travel, Spring.Flower, from, size, open + fly, null, 0, 1.05f, 0, true, (it, g, p) =>
                {
                    float o = Mathf.Clamp01(it.age / open), q = Ease.InOutSine((it.age - open) / fly); g.Show(Mathf.Lerp(2, Spring.Open, Ease.OutQuad(o)) / g.Rate);
                    it.rt.anchoredPosition = Way(q); it.rt.localRotation = Quaternion.Euler(0, 0, -360 * q); it.rt.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.1f, Ease.OutBack(o)) * Mathf.Lerp(1, 0.75f, q);
                });
                S.After(open, () =>
                {
                    float t0 = HeroesFx.Now; var w = Spring.Petals(0, 20, 120, 24, 46); w.rate = fast ? 50 : 90; w.duration = fly; w.trail = true; w.real = true; w.radius = 30; w.carry = 0.2f;
                    Fx.Follow(Fx.Emit(FxLayer.Travel, from, w), () => Way(Ease.InOutSine((HeroesFx.Now - t0) / fly)));
                }, true);
            }
            // the shield: the flower lands in front of the hero, under the face, stands and lets its petals go
            float land = open + fly, stand = fast ? 0.3f : 0.6f; var who = fx;
            if (calm) Fx.Flip(FxLayer.Impact, Spring.Flower, to, size, 1.2f, null, 0, 1f, 0, true);
            else Fx.Flip(FxLayer.Impact, Spring.Flower, to, size, stand + 0.5f, null, 0, 1.05f, land, true, (it, g, p) =>
            {
                float t = it.age; g.Show((t < stand ? Spring.Open : Mathf.Lerp(Spring.Open + 1, Spring.Last, (t - stand) / 0.5f)) / g.Rate); g.color = new Color(1, 1, 1, 1 - Ease.Win(p, 0.88f, 1));
                it.rt.localScale = Vector3.one * Mathf.Lerp(1.32f, 1, Ease.OutCubic(t / 0.16f)); it.rt.localRotation = Quaternion.Euler(0, 0, 8 * Mathf.Sin(t * 4)); it.rt.anchoredPosition = to + who.CardOffset(slot) * 0.6f;
            });
            S.After(land, () =>
            {
                if (who == null) return; who.CardGlow(slot, 0.6f); HeroesAudio.Play(SoundId.PetalShield, 1, 1, HeroesAudio.PanFor(slot / 4f)); who.FigureGlow(slot, Spring.Pink, 0.7f, p => 0.8f * Ease.Bump(p, 0.2f), 1.035f, true, true, 1.2f);
                if (ElementFx.Calm) return; who.Nudge(slot, new Vector2(0, -7), 0.18f); var p1 = Spring.Petals(ElementFx.Bits(10), 160, 420, 28, 50); p1.real = true; Fx.Emit(FxLayer.Impact, to, p1);
            }, true);
        }
    }
}
