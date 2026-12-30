using System;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// blossom (Linnea, Full Bloom). Petals are drawn to her branch and a bud opens on it while the power builds. At the release
    /// the flower leaves for the boss in a stream of petals, and spring runs over the board: a flower opens at every
    /// crossing between the gems, one ring after the other from her column, and a flowering twig grows down both sides of the
    /// board and meets under it. At the hit the petals are drawn into a knot on the boss and burst (flip-spring-burst), and then
    /// three flowers open side by side in the middle of the twig under the board, one beat each: the matches of three that will still
    /// bloom (<see cref="SpringGarland"/>).
    /// Fast effects: all of it shorter, fewer petals. Reduced motion: a line to the boss, the twig and its buds fade in where
    /// they stand. Without the sheets: the painted white flower flies and the element's hit lands.
    /// </summary>
    public sealed class FullBloom : AbilityFx
    {
        public override string Kind => "blossom";
        const float Release = BandShot.Release, Hit = BandShot.Hit;
        static readonly BandShotTuning.Shot plain = new BandShotTuning.Shot { art = "grove-bloom", cell = 3, width = 130, spin = 300, bow = 60, wake = 90, mark = "grove-bloom", markCell = 3, markWidth = 340 };

        public override void Begin(CineShot s)
        {
            if (!Spring.Usable) return;
            // the bud on her branch opens with the power
            s.Own(Fx.Flip(s.PropLayer, Spring.Flower, s.Prop(), 190, 9f, null, 0, 1.05f, 0, true, (it, g, p) =>
            {
                float open = s.Win(0.26f, 0.56f); it.rt.anchoredPosition = s.Prop(); g.Show(Spring.Open * Ease.InOutSine(open) / g.Rate);
                it.rt.localScale = Vector3.one * (s.Calm ? 1 : Mathf.Lerp(0.7f, 1, open)); it.rt.localRotation = Quaternion.Euler(0, 0, s.Calm ? 0 : 14 * Mathf.Sin(s.clock * 2.4f));
                g.color = new Color(1, 1, 1, s.Win(0.22f, 0.3f) * (1 - (s.posed ? s.Win(Release - 0.02f, Release) : s.Win(s.BandShut.x, s.BandShut.y))));
            }));
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted || !s.At(Release, "release")) return;
            if (!Spring.Usable) { BandShot.ToBoss(s, plain); return; }
            float way = s.Real(s.t, Hit); SpringGarland.Grow(s.fx, s.hero, s.slot, way);
            Vector2 from = s.Launch, to = s.Boss; if (s.Calm) { KindsBKit.PathLine(s, from, to, Spring.Pink, Release, Hit, 40); return; }
            Spring.Run(s.slot, way, s.Fast);
            var mid = BandShot.Bend(from, to, 80);
            Vector2 At() { float q = s.Win(Release, Hit); q = 0.45f * q + 0.55f * q * q; float v = 1 - q; return v * v * from + 2 * v * q * mid + q * q * to; }
            Fx.Glow(FxLayer.Impact, from, Spring.Pink, 260, 0.3f, 0.9f); s.Emit(FxLayer.Impact, from, Spring.Petals(16, 120, 460, 28, 54));
            var wake = Spring.Petals(0, 30, 150, 26, 56); wake.rate = 150; wake.radius = 30; wake.carry = 0.25f; wake.swirl = 34; wake.lifeMin = 0.45f; wake.lifeMax = 0.85f;
            s.Trail(FxLayer.Impact, At, wake, Hit);
            s.Own(Fx.Flip(FxLayer.Impact, Spring.Flower, from, 210, 9f, null, 0, 1.05f, 0, true, (it, g, p) =>
            {
                float q = s.Win(Release, Hit); it.rt.anchoredPosition = At(); it.rt.localRotation = Quaternion.Euler(0, 0, -520 * q); it.rt.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.05f, q);
                g.Show(Mathf.Lerp(6, Spring.Open, q) / g.Rate); g.color = new Color(1, 1, 1, s.impacted ? 0 : 1);
            }));
            s.S.Shake(1, Vector2.up);
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            AbilityNotes.Show(s, sp); s.S.HitStop(1);
            if (!Spring.Usable) { BandShot.Mark(s, plain, HeroHits.Looks.linnea); s.S.Shake(3, Vector2.up); return; }
            var way = BandShot.Arrive(s.Launch, s.Boss, 80); var at = s.Boss; var S = s.S;
            HeroHits.Play(HeroHits.Looks.linnea, at, way); KindsBKit.PushBoss(s, way, Tuning<BandShotTuning>.I.push, 0.4f);
            float burst = ElementFx.Life(0.16f);   // the knot opens on the sheet's fourth frame
            Fx.Glow(FxLayer.Impact, at, Spring.Pink, 620, s.Fast ? 0.35f : 0.55f, 0.8f, burst * 0.5f); S.Shake(2, Vector2.up);
            S.After(burst, () =>
            {
                HeroesAudio.Play(SoundId.BloomBurst, 1, ElementFx.Calm ? 0.7f : 1);
                S.Shake(3, Vector2.up); S.PostPulse(0.5f); if (ElementFx.Calm) return;
                var near = Spring.Petals(ElementFx.Bits(30), 260, 900, 40, 84); near.gravity = 260; near.noise = 60; near.lifeMin = 0.8f; near.lifeMax = 1.5f; near.radius = 60; near.real = true;
                Fx.Emit(FxLayer.Impact, at, near);
            }, true);
            var twig = SpringGarland.Grow(s.fx, s.hero, s.slot, 0.01f);
            if (twig != null) twig.Bud(s.Calm ? 0 : burst + (s.Fast ? 0.04f : 0.12f), s.Fast ? 0.07f : 0.14f, s.preview);
        }

        public override float ResultShotDelay => 0.3f;
    }

    /// <summary>Linnea: petals, not leaves, are drawn to the branch, and no stream crosses the faces to the row.</summary>
    public sealed class LinneaBand : PropBand
    {
        public override string Slug => "linnea-firstbloom";
        public override void PropTrail(CineShot s)
        {
            if (!Spring.Usable) { base.PropTrail(s); return; }
            BandShot.PropLight(s, null, Spring.Pink, Tuning<BandShotTuning>.I.propGlowSize * 1.3f); if (s.Calm) return;
            var b = Spring.Petals(26, 0, 0, 26, 50); b.orbit = 170; b.lifeMin = 0.4f; b.lifeMax = 0.65f; b.noise = 0; b.gravity = 0; s.Gather(s.PropLayer, null, b, 250, 0.56f);
        }
    }

    /// <summary>What Linnea's effects share: her petal sheets (Tools/flipbooks/blender/spring_petals.py) and the ways petals move.</summary>
    static class Spring
    {
        /// <summary>The bud opens on frames 0 to <see cref="Open"/>, and its petals let go on the next one to <see cref="Last"/>.</summary>
        public const string Flower = "flip-spring-bloom", Leaf = "flip-tumble-petal";
        public const int Open = 9, Last = 19;
        public static readonly Color Pink = new Color(1f, 0.62f, 0.78f), Cream = new Color(1f, 0.9f, 0.72f);
        public static bool Usable => FxArt.Usable(Flower);

        /// <summary>Petals that turn over in the air as they go. The drag grows with the square of the speed: more than this and they stop where they start.</summary>
        public static FxBurst Petals(int n, float slow, float fast, float small, float big) => new FxBurst
        {
            count = n, lifeMin = 0.6f, lifeMax = 1.1f, speedMin = slow, speedMax = fast, sizeMin = small, sizeMax = big, gravity = 120, drag = 0.0003f, spin = 160, noise = 40, radius = 18,
            additive = false, intensity = 1f,
        }.Cols(Pink, Pink).Flip(Leaf, 1.05f);

        /// <summary>A flower that opens at a point, stands and lets its petals go: seconds for each of the three. Reduced motion: the open flower fades in and out.</summary>
        public static FxItem Blossom(FxLayer layer, Vector2 at, float width, float open, float stand, float shed, float delay = 0, int first = 0, float turn = 0, Action<FxItem> tick = null)
        {
            return Fx.Flip(layer, Flower, at, width, open + stand + shed, null, turn, 1.05f, delay, true, (it, g, p) =>
            {
                float t = it.age, f = t < open ? Mathf.Lerp(first, Open, Ease.OutQuad(t / Mathf.Max(0.01f, open))) : t < open + stand ? Open : Mathf.Lerp(Open + 1, Last, (t - open - stand) / shed);
                if (!g.Still)
                {
                    g.Show(f / g.Rate); it.rt.localScale = Vector3.one * (t < open ? Mathf.Lerp(0.55f, 1.06f, Ease.OutCubic(t / open)) : Mathf.Lerp(1.06f, 1, (t - open) / 0.1f));
                    g.color = new Color(1, 1, 1, 1 - Ease.Win(p, 0.86f, 1));
                }
                tick?.Invoke(it);
            });
        }

        /// <summary>Petals that fly from one place to another, one after the other, turning over on the way.</summary>
        public static void Fly(FxLayer layer, Vector2 from, Vector2 to, int n, float time, float size, float gap = 0.02f)
        {
            if (ElementFx.Calm) return;
            for (int i = 0; i < n; i++)
            {
                var off = new Vector2(Fx.Rand(-24, 24), Fx.Rand(-24, 24)); var mid = BandShot.Bend(from, to, Fx.Rand(-10, 70));
                float big = size * Fx.Rand(0.8f, 1.25f), skip = Fx.Rand(0, 0.5f), spin = Fx.Rand(-260, 260);
                Fx.Flip(layer, Leaf, from + off, big, time, null, 0, 1.05f, gap * i, true, (it, g, p) =>
                {
                    float q = 0.4f * p + 0.6f * p * p, v = 1 - q; it.rt.anchoredPosition = v * v * from + 2 * v * q * mid + q * q * to + off * v;
                    it.rt.localRotation = Quaternion.Euler(0, 0, spin * p); g.Show(it.age * 1.4f + skip); g.color = new Color(1, 1, 1, Ease.Win(p, 0, 0.1f) * (1 - Ease.Win(p, 0.92f, 1)));
                });
            }
        }

        /// <summary>
        /// Spring runs over the board from the hero's column: a flower opens at every crossing between four gems, where it hides
        /// none of them, and lets its petals go again. <paramref name="time"/>: seconds until the ring has crossed the board.
        /// </summary>
        public static void Run(int slot, float time, bool fast)
        {
            var S = FxStage.I; var from = HeroesFx.Cell(slot) + new Vector2(0, 100); const float far = 1100;
            for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++)
            {
                var at = (HeroesFx.Cell(r * 5 + c) + HeroesFx.Cell(r * 5 + 6 + c)) * 0.5f; float d = (at - from).magnitude / far;
                Blossom(FxLayer.BoardFx, at, 150 + 34 * Mathf.Abs(Mathf.Sin(r * 2.3f + c * 1.7f)), fast ? 0.14f : 0.24f, fast ? 0.05f : 0.16f, fast ? 0.3f : 0.5f, d * time, 0, 40 * Mathf.Sin(r * 1.9f + c * 3.1f));
            }
            // the petals the wind takes along, row by row, and a soft light with them
            for (int r = 0; r < FightLayout.Rows; r++)
            {
                var pts = new List<Vector2>(); for (int c = 0; c < 5; c++) pts.Add(HeroesFx.Cell(r * 5 + c) + new Vector2(0, 100));
                S.After(time * (r * 200f + 60) / far, () => { var b = Petals(ElementFx.Bits(2), 160, 420, 24, 46); b.angle = -90; b.arc = 120; b.real = true; Fx.EmitAt(FxLayer.BoardFx, pts, b); }, true);
            }
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), from, new Vector2(1500, 360), Color.clear, FxMat.Add(1f), time * 1.15f, (it, p) =>
            {
                it.rt.anchoredPosition = new Vector2(540, from.y - 1050 * p); it.img.color = Fx.Hdr(Color.Lerp(Cream, Pink, p), 0.34f * Ease.Bump(p, 0.3f));
            }, 0, true);
        }

        /// <summary>One frame of a sheet that its owner steps by hand; Reduced motion does not hold it on the fullest frame.</summary>
        public static FlipGraphic Part(RectTransform parent, string sheet, float width)
        {
            var go = new GameObject(sheet, typeof(RectTransform), typeof(CanvasRenderer)); var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.sizeDelta = new Vector2(width, width / FxArt.Aspect(sheet));
            var g = go.AddComponent<FlipGraphic>(); g.material = FxMat.Alpha(1); g.Set(FxArt.Tex(sheet), FxArt.Flip(sheet), false, false); g.Rate = 1; return g;
        }

        public static Image Light(RectTransform parent, float size)
        {
            var go = new GameObject("Light", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.sizeDelta = Vector2.one * size;
            var i = go.GetComponent<Image>(); i.sprite = FxTex.Get(FxShape.Glow); i.material = FxMat.Add(1f); i.raycastTarget = false; i.color = Color.clear; return i;
        }
    }

    /// <summary>
    /// The flowering twig round the board (flip-spring-twig) with three flowers in a row at the middle of its foot: an open one, lit, for
    /// each match of three that will still bloom, a small dark bud for each one used, drawn from the rules' state every frame (Hero.Blooms). When a match blooms ("bloomed") its bud lets go and its petals fly to that
    /// match, where one large flower opens with the new blast in its heart and a small one on each of the other gems. With the
    /// last one the twig draws back up the sides. It goes too when she falls. It hears the rules' events itself.
    /// </summary>
    public sealed class SpringGarland : MonoBehaviour
    {
        const string Twig = "flip-spring-twig"; const int Arm = 5, Buds = 3;
        const float Step = 200, BudWidth = 186, Apart = 168, In = 35;
        /// <summary>How far the twig grows along one side, canvas pixels: down the board, half way under it, and time for the last flowers to open.</summary>
        const float Full = Step * (Arm + 2.5f + 0.6f);
        static SpringGarland live;

        sealed class Shoot { public FlipGraphic pic, spent; public Image light; public Vector2 at; public float age = -1, wait, gone = -1; public bool shed; }
        sealed class Link { public FlipGraphic pic; public float from; }
        HeroesFx fx; Hero hero; int slot; readonly List<Link> links = new List<Link>(); readonly Shoot[] buds = new Shoot[Buds]; readonly FlipGraphic[] corners = new FlipGraphic[2];
        float reach, speed, heldTo, age; bool budding, leaving, show;
        readonly List<(int cell, int left)> open = new List<(int, int)>(); readonly int[] fall = new int[FightLayout.MostCells];

        /// <summary>Buds that stand open now (tests).</summary>
        public static int Standing { get { int n = 0; if (live != null) foreach (var b in live.buds) if (b.age >= 0 && b.gone < 0) n++; return n; } }

        /// <summary>Starts it, grown in <paramref name="time"/> seconds; one that stands is kept. Null without the sheets.</summary>
        public static SpringGarland Grow(HeroesFx fx, Hero hero, int slot, float time)
        {
            var S = FxStage.I; if (S == null || fx == null || !FxArt.Usable(Twig) || !Spring.Usable) return null;
            if (live != null && live.hero == hero && !live.leaving) { live.heldTo = Mathf.Max(live.heldTo, HeroesFx.Now + time + 1.5f); return live; }
            if (live != null) Destroy(live.gameObject);
            var go = new GameObject("SpringGarland", typeof(RectTransform)); live = go.AddComponent<SpringGarland>(); live.Build(S, fx, hero, slot, time); return live;
        }

        /// <summary>The buds come out, one after the other. <paramref name="show"/>: a Lab preview, with no rules behind it.</summary>
        public void Bud(float wait, float gap, bool show = false)
        {
            budding = true; this.show = show; heldTo = Mathf.Max(heldTo, HeroesFx.Now + wait + 3 * gap + 0.5f);
            for (int i = 0; i < Buds; i++) if (buds[i].age < 0) buds[i].wait = wait + gap * (Buds - 1 - i);
        }

        void Build(FxStage S, HeroesFx fx, Hero hero, int slot, float time)
        {
            this.fx = fx; this.hero = hero; this.slot = slot; speed = Full / Mathf.Max(0.05f, time * 1.25f); heldTo = HeroesFx.Now + time + 1.5f;
            var rt = (RectTransform)transform; rt.SetParent(S.Layer(FxLayer.BoardFx), false); rt.SetAsFirstSibling(); rt.anchorMin = rt.anchorMax = rt.pivot = rt.anchoredPosition = rt.sizeDelta = Vector2.zero;
            float top = HeroesFx.Cell(0).y + 100, low = top - FightLayout.BoardHeight - 14;
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? In : 1080 - In, m = side == 0 ? 1 : -1;
                for (int k = 0; k < Arm; k++) Add(new Vector2(x, top - Step * (k + 0.5f)), -90, new Vector3(1, m, 1), k * Step);
                for (int k = 0; k < 3 - side; k++) Add(new Vector2(540 - m * (500 - Step * (k + 0.5f)), low), 0, new Vector3(m, 1, 1), (Arm + k) * Step);
                var c = corners[side] = Spring.Part(rt, Spring.Flower, 92); c.rectTransform.anchoredPosition = new Vector2(x + 4 * m, low + 4); c.rectTransform.localRotation = Quaternion.Euler(0, 0, 30 - 70 * side); c.color = Color.clear;
            }
            // side by side, so they are counted in one look; they go from the right, so what is left is a row from the left
            var at = new[] { new Vector2(540 - Apart, low - 4), new Vector2(540, low - 10), new Vector2(540 + Apart, low - 4) };
            for (int i = 0; i < Buds; i++)
            {
                var b = buds[i] = new Shoot { at = at[i], light = Spring.Light(rt, 250), spent = Spring.Part(rt, Spring.Flower, 104), pic = Spring.Part(rt, Spring.Flower, BudWidth) };
                b.light.rectTransform.anchoredPosition = b.pic.rectTransform.anchoredPosition = b.spent.rectTransform.anchoredPosition = at[i]; b.spent.color = b.pic.color = Color.clear;
            }
            if (fx.game != null) fx.game.Seen += Saw;
        }

        void Add(Vector2 at, float turn, Vector3 scale, float from)
        {
            var g = Spring.Part((RectTransform)transform, Twig, Step + 2); g.rectTransform.anchoredPosition = at; g.rectTransform.localRotation = Quaternion.Euler(0, 0, turn); g.rectTransform.localScale = scale;
            g.color = Color.clear; links.Add(new Link { pic = g, from = from });
        }

        void OnDestroy() { if (live == this) live = null; if (fx != null && fx.game != null) fx.game.Seen -= Saw; }

        void Saw(GameEvent e)
        {
            if (e.T == "bloomed" && e.Int("slot") == slot) { if (open.Count == 0) System.Array.Clear(fall, 0, 25); open.Add((e.Int("cell"), e.Int("left"))); }
            else if (e.T == "match" && open.Count > 0) { var c = e.Ints("cells"); if (c != null) foreach (var o in open) foreach (int j in c) if (j == o.cell) { Small(c, j); break; } }
            else if (e.T == "fall" && open.Count > 0) { var f = e.Ints("fall"); if (f != null && f.Count == FightLayout.Cells) for (int j = 0; j < FightLayout.Cells; j++) fall[j] = f[j]; }
        }

        /// <summary>A small flower on each of the other gems of the match.</summary>
        static void Small(IReadOnlyList<int> cells, int but)
        {
            if (ElementFx.Calm) return; bool fast = CutsceneDirector.FastMode;
            foreach (int j in cells) if (j != but && j >= 0 && j < FightLayout.Cells) Spring.Blossom(FxLayer.BoardFx, HeroesFx.Cell(j), 176, 0.12f, 0.04f, fast ? 0.26f : 0.4f, 0, 3, Fx.Rand(-40, 40));
        }

        /// <summary>The rules place the blast before its column falls: where it lies now.</summary>
        int Landed(int j) { for (int r = 4; r >= 0; r--) { int k = r * 5 + j % 5; if (r - fall[k] == j / 5) return k; } return j; }

        void Update()
        {
            float dt = FxClock.RealDt; if (FxStage.I == null) return; age += dt;
            var g = fx != null ? fx.G : null; bool here = false; if (g != null && g.team != null && !g.over) foreach (var h in g.team) if (h == hero && h.Hp > 0) here = true;
            if (here && hero.Slot >= 0 && hero.Slot < 5) slot = hero.Slot;
            int left = here ? hero.Blooms : 0; if (show && HeroesFx.Now < heldTo) left = Buds;
            if (left > 0) heldTo = Mathf.Max(heldTo, HeroesFx.Now + 0.1f);
            foreach (var (cell, n) in open) Opens(Landed(cell), Mathf.Clamp(n, 0, Buds - 1)); open.Clear();
            leaving = HeroesFx.Now > heldTo; bool busy = false;
            foreach (var b in buds) busy |= b.age >= 0;
            if (leaving && reach <= 0 && !busy)
            {
                // she fell with matches left: it waits out of sight and grows again when she stands up (raised, or the next boss)
                if (g != null && g.team != null && !g.over && hero != null && hero.Blooms > 0) foreach (var h in g.team) if (h == hero) return;
                Destroy(gameObject); return;
            }
            if (budding) for (int i = 0; i < Buds; i++)
            {
                var b = buds[i];
                if (b.age < 0) { b.wait -= dt; if (b.wait <= 0 && left > i && !leaving) { b.age = 0; b.gone = -1; b.shed = false; Out(b); } }
                else if (b.gone < 0) { b.age += dt; if (left <= i) b.gone = 0; }
                else { b.gone += dt; if (b.gone > 0.7f) { b.age = b.gone = -1; b.wait = 0; } }
            }
            Draw(dt);
        }

        /// <summary>A bud comes out: a puff of petals and a little light.</summary>
        static void Out(Shoot b)
        {
            HeroesAudio.Play(SoundId.BudOpen, 1 + 0.12f * (b.at.x - 540) / -Apart, 0.8f);
            Fx.Glow(FxLayer.BoardFx, b.at, Spring.Pink, 300, 0.35f, 0.9f); if (ElementFx.Calm) return;
            var p = Spring.Petals(ElementFx.Bits(7), 120, 330, 24, 44); p.real = true; Fx.Emit(FxLayer.BoardFx, b.at, p);
        }

        /// <summary>A match bloomed: its bud lets go, and the flower opens under the new blast.</summary>
        void Opens(int cell, int bud)
        {
            var to = HeroesFx.Cell(cell); var b = buds[bud]; bool fast = CutsceneDirector.FastMode; float land = Tuning<BoardFxTuning>.I.gather;
            if (b.age >= 0) { b.gone = 0; b.shed = true; Spring.Fly(FxLayer.Travel, b.at, to, fast ? 4 : 7, fast ? 0.18f : 0.26f, 50); Fx.Glow(FxLayer.BoardFx, b.at, Spring.Pink, 260, 0.3f, 0.8f); }
            // the board's own burst of light goes off as the blast slams in: the flower comes over it, and the blast lies on top of both
            bool up = false;
            Spring.Blossom(FxLayer.BoardFx, to, 400, land + 0.08f, fast ? 0.14f : 0.34f, fast ? 0.34f : 0.55f, 0, 2, 20 * bud - 20, it => { if (up || it.age < land + 0.02f) return; up = true; it.rt.SetAsLastSibling(); });
            FxStage.I.After(land, () => HeroesAudio.Play(SoundId.BudOpen, 1.12f - 0.12f * bud, 1, HeroesAudio.PanFor(cell % 5 / 4f)), true);
            Fx.Glow(FxLayer.BoardFx, to, Spring.Pink, 420, 0.4f, 0.6f, land); if (ElementFx.Calm) return;
            FxStage.I.After(land, () => { var p = Spring.Petals(ElementFx.Bits(12), 200, 560, 30, 58); p.real = true; p.gravity = 260; p.radius = 40; Fx.Emit(FxLayer.BoardFx, to, p); }, true);
        }

        void Draw(float dt)
        {
            bool calm = ElementFx.Calm; reach = Mathf.MoveTowards(reach, leaving ? 0 : Full, dt * (leaving ? Full / 0.55f : calm ? Full / 0.25f : speed));
            foreach (var l in links)
            {
                float r = calm ? 1.6f : (reach - l.from) / Step; bool on = r > 0.02f;
                l.pic.color = new Color(1, 1, 1, !on ? 0 : calm ? reach / Full : 1); if (on) l.pic.Show(Mathf.Clamp(r / 1.6f * 7 - 0.6f, 0, 7));
            }
            foreach (var c in corners)
            {
                float o = calm ? reach / Full : Mathf.Clamp01((reach - (Arm - 0.1f) * Step) / Step);
                c.color = new Color(1, 1, 1, calm ? o : o > 0 ? 1 : 0); c.Show(Spring.Open * (calm ? 1 : o));
            }
            for (int i = 0; i < Buds; i++)
            {
                var b = buds[i]; float a = 0, f = 2, size = 1, lit = 0, turn = 0;
                if (b.age >= 0 && b.gone < 0)
                {
                    // it opens out of the twig, and then breathes: ready to go
                    float q = Mathf.Clamp01(b.age / 0.28f), beat = calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(age * 2.6f - i * 1.4f);
                    a = calm ? q : Mathf.Clamp01(b.age / 0.05f); size = calm ? 1 : Mathf.LerpUnclamped(0.25f, 1, Ease.OutBack(q)) * (1 + 0.035f * beat);
                    f = calm ? Spring.Open : Mathf.Lerp(0, Spring.Open - 0.6f + 0.6f * beat, q); lit = q * (0.42f + 0.2f * beat); turn = calm ? 0 : 5 * Mathf.Sin(age * 1.5f + i * 2);
                }
                else if (b.gone >= 0)
                {
                    float q = Mathf.Clamp01(b.gone / 0.6f);
                    if (calm || !b.shed) { a = 1 - q; f = 1; if (!calm) size = 1 - 0.4f * q; }   // she fell, or the fight ended: it shuts and fades
                    else { f = q < 0.25f ? Mathf.Lerp(3, Spring.Open, q / 0.25f) : Mathf.Lerp(Spring.Open + 1, Spring.Last, (q - 0.25f) / 0.75f); a = 1 - Ease.Win(q, 0.85f, 1); lit = 0.5f * (1 - q); size = 0.85f; }
                }
                // the place of one that is used: a small shut bud in shadow
                bool used = budding && !leaving && b.age < 0 && b.wait <= 0 || b.gone > 0.3f && !leaving; float was = Mathf.MoveTowards(b.spent.color.a, used ? 0.85f : 0, dt / 0.2f);
                b.spent.Show(2); b.spent.color = new Color(0.58f, 0.48f, 0.56f, was);
                b.pic.Show(f); b.pic.color = new Color(1, 1, 1, a); b.pic.rectTransform.localScale = Vector3.one * size; b.pic.rectTransform.localRotation = Quaternion.Euler(0, 0, turn); b.light.color = Fx.Hdr(Spring.Pink, lit);
            }
        }
    }
}
