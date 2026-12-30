using System;
using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The spirit of Fang, Halda's pale eel. The eel itself is painted on her shoulders in every pose and never leaves them, so what
    /// flies is see-through, made of water and light: it comes out of the lamp in the painted eel's jaw and pours back into it.
    /// The picture (flip-fang: laid out straight, tail to snout) is bent along the path the head has swum, in a wave that runs
    /// down to the tail, so it swims at any length. What lies before the start of the path has not come out yet, and what lies
    /// past its end has gone under or home. It is drawn twice: thin dark water, and the light in it.
    /// Two uses: her piece (<see cref="Bite"/>, <see cref="Snap"/>) and the eel in her Fathom Drop.
    /// </summary>
    sealed class FangEel
    {
        const string Sheet = "flip-fang";
        static readonly Color Water = new Color(0.12f, 0.42f, 0.62f), Light = new Color(0.5f, 0.92f, 1f), Drop = new Color(0.55f, 0.8f, 0.85f), DropDark = new Color(0.22f, 0.45f, 0.55f);
        public static bool Usable => FxArt.Usable(Sheet);

        readonly List<Vector2> pts = new List<Vector2>(); readonly List<float> dist = new List<float>();
        FxItem item; ShieldMesh water, light; Image glow; bool flip; Vector2 startOff, endOff;
        /// <summary>Where the path starts and ends now, for an end that is tied to the painted eel, which moves with her poses. Null: it stays.</summary>
        public Func<Vector2> leaves, home;
        /// <summary>How far along the path the snout is, canvas px.</summary>
        public float head;
        /// <summary>0 shut on the lamp, 1 wide open.</summary>
        public float jaw;
        public float alpha = 1, size = 620, sway = 26;
        /// <summary>0 to 1: the light of a gem in its jaw.</summary>
        public float carry;
        public float Length => dist.Count > 0 ? dist[dist.Count - 1] : 0;
        public FxItem Item => item;

        /// <summary>An eel on a smooth path through these points. <paramref name="tick"/> sets its head, jaw and alpha each frame.</summary>
        public static FangEel Swim(FxLayer layer, float life, float size, Action<FangEel, FxItem> tick, params Vector2[] through)
        {
            var S = FxStage.I; if (S == null || !Usable || through.Length < 2) return null;
            var e = new FangEel { size = size, sway = size * 0.045f }; e.Path(through);
            e.item = S.Group(layer, Vector2.zero, life, null, 0, true); e.item.go.name = "fang";
            e.water = ShieldMesh.Make(e.item.rt, FxMat.Alpha(), FxArt.Tex(Sheet)); e.water.color = Color.white; e.water.build = vh => e.Build(vh, Water, 0.42f);
            e.light = ShieldMesh.Make(e.item.rt, FxMat.Add(1.25f), FxArt.Tex(Sheet)); e.light.color = Color.white; e.light.build = vh => e.Build(vh, Light, 0.62f);
            e.glow = KindsBKit.Child(e.item.rt, FxShape.Glow, Vector2.zero, Vector2.one * size * 0.42f, Color.clear, FxMat.Add(0.9f));
            e.flip = through[through.Length - 1].x < through[0].x;
            e.item.tick = (it, p) => { tick(e, it); e.Lay(); };
            tick(e, e.item); e.Lay();
            return e;
        }

        void Path(Vector2[] p)
        {
            for (int i = 0; i < p.Length - 1; i++)
            {
                Vector2 a = i > 0 ? p[i - 1] : 2 * p[0] - p[1], b = p[i], c = p[i + 1], d = i + 2 < p.Length ? p[i + 2] : 2 * c - b;
                for (int k = i == 0 ? 0 : 1; k <= 24; k++)
                {
                    float t = k / 24f; var q = 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
                    dist.Add(pts.Count == 0 ? 0 : dist[dist.Count - 1] + (q - pts[pts.Count - 1]).magnitude); pts.Add(q);
                }
            }
        }

        /// <summary>How far along the path its point number <paramref name="i"/> is.</summary>
        public float Mark(int i) => dist[Mathf.Min(i * 24, dist.Count - 1)];

        Vector2 At(float s)
        {
            float far = Length > 0 ? s / Length : 0;
            return Spot(s) + startOff * Mathf.SmoothStep(0, 1, 1 - far / 0.35f) + endOff * Mathf.SmoothStep(0, 1, (far - 0.6f) / 0.4f);
        }

        Vector2 Spot(float s)
        {
            int n = pts.Count - 1;
            if (s <= 0) return pts[0] + (pts[0] - pts[1]).normalized * -s;
            if (s >= dist[n]) return pts[n] + (pts[n] - pts[n - 1]).normalized * (s - dist[n]);
            int lo = 0, hi = n; while (hi - lo > 1) { int m = (lo + hi) / 2; if (dist[m] <= s) lo = m; else hi = m; }
            return Vector2.Lerp(pts[lo], pts[hi], (s - dist[lo]) / Mathf.Max(0.001f, dist[hi] - dist[lo]));
        }

        void Lay()
        {
            float s = head - size * 0.04f; bool lit = s > 0 && s < Length; water.SetVerticesDirty(); light.SetVerticesDirty();
            startOff = leaves != null ? leaves() - pts[0] : Vector2.zero; endOff = home != null ? home() - pts[pts.Count - 1] : Vector2.zero;
            glow.rectTransform.anchoredPosition = At(s); glow.color = Fx.Hdr(Color.Lerp(Light, Color.white, 0.3f * carry), lit ? (0.5f + 0.7f * carry) * alpha : 0);
            glow.rectTransform.sizeDelta = Vector2.one * size * (0.42f + 0.1f * carry);
        }

        void Build(VertexHelper vh, Color tint, float share)
        {
            float alpha = this.alpha * share; var sheet = FxArt.Flip(Sheet); if (alpha <= 0.003f || sheet == null) return;
            if (jaw > 0.25f) { Strip(vh, sheet.Uv(jaw > 0.7f ? 7 : 6), alpha, tint); return; }
            float f = item.age * 14; int a = Mathf.FloorToInt(f); FlipSheet.Weights(f - a, false, out float wa, out float wb);
            Strip(vh, sheet.Uv(a % 6), alpha * wa, tint); if (wb > 0) Strip(vh, sheet.Uv((a + 1) % 6), alpha * wb, tint);
        }

        void Strip(VertexHelper vh, Rect uv, float a, Color tint)
        {
            const int n = 44; float half = size / FxArt.Aspect(Sheet) * 0.5f; int side = flip ? -1 : 1;
            float from = Mathf.Max(0, 1 - head / size), to = Mathf.Min(1, 1 - (head - Length) / size); if (to <= from) return;
            for (int i = 0; i <= n; i++)
            {
                float u = Mathf.Lerp(from, to, i / (float)n), s = head - size * (1 - u), d = 14;
                Vector2 p = At(s), way = (At(s + d) - At(s - d)).normalized, up = new Vector2(-way.y, way.x) * side;
                // the wave is strongest at the tail and gone at the jaw
                float free = Mathf.Pow(1 - u, 1.1f), w = u * 11 - item.age * 17; p += up * sway * free * Mathf.Sin(w);
                if (sway > 0) way = Rotate(way, side * Mathf.Cos(w) * free * 0.42f); up = new Vector2(-way.y, way.x) * side;
                // the tail is only a trace, and thin places run through the body like light through water
                float body = Mathf.Lerp(0.12f, 1, Mathf.SmoothStep(0, 1, u / 0.5f)) * (0.74f + 0.26f * Mathf.Sin(u * 15 - item.age * 13));
                var c = new Color(tint.r, tint.g, tint.b, a * body * Mathf.Clamp01((Length - s) / (home != null ? 130 : 30) + (home != null ? 0 : 0.2f))); int v = vh.currentVertCount;
                vh.AddVert(p - up * half, c, new Vector4(uv.x + u * uv.width, uv.yMin)); vh.AddVert(p + up * half, c, new Vector4(uv.x + u * uv.width, uv.yMax));
                if (i > 0) { vh.AddTriangle(v - 2, v - 1, v + 1); vh.AddTriangle(v - 2, v + 1, v); }
            }
        }

        static Vector2 Rotate(Vector2 v, float r) { float c = Mathf.Cos(r), s = Mathf.Sin(r); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }

        /// <summary>The lamp in the painted eel's jaw as she stands on this frame; a hero without poses gives the head.</summary>
        internal static Vector2 Painted(HeroesFx fx, int slot) => fx.game != null && fx.game.HeroTipNow(slot, out var at) ? at : HeroesFx.CardHead(slot);

        /// <summary>A soft light on her shoulder, where the spirit leaves the painted eel or comes home to it.</summary>
        internal static void Shoulder(HeroesFx fx, int slot, float life, float strength, float size = 300)
        {
            if (slot < 0 || slot >= 5) return;
            FxStage.I.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), Painted(fx, slot), Vector2.one * size, Fx.Hdr(Light, 0), FxMat.Add(1f), life, (it, p) =>
            {
                it.rt.anchoredPosition = Painted(fx, slot); it.img.color = Fx.Hdr(Light, strength * Ease.Bump(p, 0.25f));
                if (!ElementFx.Calm) it.rt.localScale = Vector3.one * (0.75f + 0.25f * Ease.OutCubic(p));
            }, 0, true);
        }

        /// <summary>Bubbles that stay behind along its way for <paramref name="time"/> seconds.</summary>
        internal void Wake(Vector2 from, float time)
        {
            var b = new FxBurst { lifeMin = 0.35f, lifeMax = 0.7f, speedMin = 20, speedMax = 90, sizeMin = 12, sizeMax = 30, gravity = -120, upright = true, additive = true, trail = true, duration = time, rate = ElementFx.Bits(16) / 0.34f, real = true }.Cols(new Color(0.6f, 0.9f, 0.95f), new Color(0.3f, 0.6f, 0.7f)).Art("tide-bubble", 1f);
            Fx.Follow(Fx.Emit(FxLayer.Travel, from, b), () => At(head - 60));
        }

        // ------------------------------------------------------------------ her piece

        static int hitSlot = -1, prey = -1; static float hitAt, hitIn; static FxItem hunter; static bool missed;

        /// <summary>
        /// Fang, the piece: a light runs from its cell to the eel on her shoulders, and the spirit shoots out of that at the boss with
        /// its jaw open, bites, turns in a loop and goes down for the lowest Tide gem. The rules break that gem on their next step, so
        /// the way there takes what is left of this one. The gem goes under and the spirit carries its light home, up over the
        /// board to the painted eel, with bubbles behind it: that way is for the eye only, and nothing waits for it. The number of the bite waits for the teeth (<see cref="TakeHit"/>). Reduced motion: the eel fades in with
        /// its teeth in the boss and out again. False: no sheet, nothing drawn.
        /// </summary>
        public static bool Bite(HeroesFx fx, GameEvent e, Game g)
        {
            int j = e.Int("j"), slot = e.Int("slot"), to = e.Has("to") ? e.Int("to") : -1; var S = FxStage.I;
            if (fx == null || S == null || !Usable || j < 0 || j >= FightLayout.Cells) return false;
            bool calm = ElementFx.Calm; Vector2 cell = HeroesFx.Cell(j), from = Painted(fx, slot), boss = fx.BossCentre + new Vector2(0, -40), den = to >= 0 && to < FightLayout.Cells ? HeroesFx.Cell(to) : cell;
            float bite = calm ? 0.08f : 0.13f; const float hold = 0.05f, swim = 0.34f;   // the teeth stay in for a moment; the way home
            hitSlot = slot; hitAt = HeroesFx.Now; hitIn = bite; prey = to; missed = false;
            fx.CardGlow(slot, 0.5f); Shoulder(fx, slot, 0.4f, 0.75f);
            if (calm)
            {
                var still = Swim(FxLayer.Impact, 0.7f, 560, (x, it) => { x.head = x.Length; x.sway = 0; x.alpha = Ease.Bump(it.age / it.life, 0.2f); }, boss + new Vector2(-330, -470), boss + new Vector2(-250, -200), boss);
                hunter = still?.item; S.After(bite, () => Teeth(fx, boss, Vector2.up), true); return true;
            }
            int s = from.x <= boss.x ? 1 : -1; if (Mathf.Abs(from.x - boss.x) < 60) s = den.x > from.x ? 1 : -1;
            BoardLook.Mote(S, FxLayer.Travel, cell, from, 1, Light, 0.1f, 60);
            float total = -1; bool bitten = false, back_ = false; int way = from.x >= den.x ? 1 : -1;
            // up in a bow, round behind the bite, down on the other side to the gem, and up again to her shoulder
            var path = new List<Vector2> { from, Vector2.Lerp(from, boss, 0.5f) + new Vector2(-70 * s, 0), boss, boss + new Vector2(150 * s, 95), boss + new Vector2(265 * s, -60) };
            if (to >= 0) { path.Add(Vector2.Lerp(boss, den, 0.5f) + new Vector2(150 * s, 0)); path.Add(den + new Vector2(0, 40)); path.Add(den + new Vector2(30 * way, -30)); path.Add(den + new Vector2(110 * way, 60)); path.Add(Vector2.Lerp(den, from, 0.5f) + new Vector2(60 * way, 0)); }
            path.Add(from);
            var eel = Swim(FxLayer.Impact, 1.6f, 560, (x, it) =>
            {
                float there = x.Mark(2);
                // the step's own time is set after the event, so it is read on the first frame
                if (total < 0 && it.age > 0) total = it.age + (g.res != null ? Mathf.Clamp((float)g.res.T, bite + 0.1f, 0.5f) : 0.34f);
                float end = total < 0 ? 0.33f : total, t = it.age, prey_ = x.Mark(to >= 0 ? 6 : 4), out_ = Mathf.Clamp01(t / bite), back = Mathf.Clamp01((t - bite - hold) / (end - bite - hold));
                x.head = t < bite ? there * Mathf.Lerp(out_, Ease.OutCubic(out_), 0.35f) : t < end ? Mathf.Lerp(there, prey_, Mathf.Lerp(back, Ease.InQuad(back), 0.4f)) : prey_ + (x.Length + 30 - prey_) * Mathf.Lerp((t - end) / swim, Ease.InOutSine(Mathf.Clamp01((t - end) / swim)), t < end + swim ? 0.6f : 0); x.carry = to >= 0 && !missed ? Mathf.Clamp01((t - end) / 0.08f) : 0;
                x.jaw = t > bite * 0.3f && t < bite || t > end - 0.1f && t < end ? 1 : 0; x.alpha = Mathf.Clamp01(t / 0.03f);
                if (!back_ && x.head >= x.Length) { back_ = true; Shoulder(fx, slot, 0.5f, 0.95f, 340); }
                if (!bitten && t >= bite) { bitten = true; Teeth(fx, boss, (boss - from).normalized); }
                if (x.head - x.size > x.Length) it.age = it.life;
            }, path.ToArray());
            if (eel == null) return false;
            hunter = eel.item; eel.leaves = eel.home = () => Painted(fx, slot); eel.Wake(from, 0.72f);
            return true;
        }

        /// <summary>Seconds the boss hit of a bite that has just set off waits for the teeth; 0 for any other hit.</summary>
        internal static float TakeHit(GameEvent e)
        {
            if (hitSlot < 0 || e == null) return 0; int s = hitSlot; float since = HeroesFx.Now - hitAt;
            if (since < 0 || since > 0.1f) { hitSlot = -1; return 0; }
            if (e.Int("slot") != s) return 0;
            hitSlot = -1; return hitIn;
        }

        /// <summary>The rules take the gem the eel went for (blast, kind 7, marked fang): it goes under with it. False: some other blast.</summary>
        internal static bool Snap(BoardFx b, GameEvent e)
        {
            var cells = e.Ints("cells"); var ks = e.Ints("ks"); if (!e.Bool("fang") || cells == null || prey < 0 || hunter == null || !hunter.Alive) return false;
            if (cells.Count == 0) { prey = -1; missed = true; return true; }   // something else broke that gem first (Afterimage in the same step): it comes home with nothing
            if (!cells.Contains(prey)) return false;
            var at = HeroesFx.Cell(prey); int own = prey; prey = -1; bool calm = ElementFx.Calm; Hole(at, 0.42f);
            for (int i = 0; i < cells.Count; i++)
            {
                int c = Mathf.Clamp(ks != null && i < ks.Count ? ks[i] : 1, 0, 4); var gem = BoardLook.Gem(c, 0);
                if (cells[i] != own || gem == null) { b?.PopCell(cells[i], c); continue; }
                // caught in the jaw and pulled down after it
                FxStage.I.Sprite(FxLayer.BoardFx, gem, at, Vector2.one * 176, Color.white, FxMat.Alpha(), 0.26f, (it, q) =>
                {
                    if (!calm) { it.rt.localScale = Vector3.one * Mathf.Lerp(1, 0.2f, Ease.InQuad(q)); it.rt.localRotation = Quaternion.Euler(0, 0, 80 * q * q); }
                    it.img.color = new Color(1 - 0.6f * q, 1 - 0.45f * q, 1 - 0.3f * q, 1 - Ease.InQuad(Ease.Win(q, 0.6f, 1)));
                }, 0, true);
            }
            if (calm) return true;
            Fx.Emit(FxLayer.Impact, at, Wet(9, 240, 620, 90, 130)); FxStage.I.Shake(1, Vector2.down);
            return true;
        }

        static FxBurst Wet(int n, float slow, float quick, float angle, float arc) => new FxBurst { count = ElementFx.Bits(n), lifeMin = 0.32f, lifeMax = 0.65f, speedMin = slow, speedMax = quick, sizeMin = 14, sizeMax = 38, angle = angle, arc = arc, gravity = 1800, upright = true, additive = false, real = true }.Cols(Drop, DropDark).Art("tide-drop", 1f);

        /// <summary>A round hole of the deep in one cell that opens and shuts: where the eel takes its gem under.</summary>
        static void Hole(Vector2 at, float life)
        {
            if (!FxArt.Usable(FathomDrop.Deep)) return;
            var g = FxStage.I.Group(FxLayer.BoardFx, at, life, null, 0, true); var sheet = FxArt.Flip(FathomDrop.Deep); float open = 0, a = 1, turn = 0; int f = 0; bool calm = ElementFx.Calm;
            var m = ShieldMesh.Make(g.rt, FxMat.Alpha(), FxArt.Tex(FathomDrop.Deep)); m.color = Color.white;
            m.build = vh =>
            {
                const int n = 28; var uv = sheet.Uv(f); float r = 92 * open;
                vh.AddVert(Vector3.zero, new Color(1, 1, 1, a), uv.center);
                for (int ring = 0; ring < 2; ring++) for (int i = 0; i < n; i++)
                {
                    float w = 2 * Mathf.PI * i / n, k = ring == 0 ? 0.82f : 1; var way = new Vector2(Mathf.Cos(w), Mathf.Sin(w));
                    vh.AddVert(way * r * k * (1 + 0.05f * Mathf.Sin(w * 5 + turn)), new Color(1, 1, 1, ring == 0 ? a : 0), uv.center + new Vector2(way.x * uv.width, way.y * uv.height) * 0.48f * k);
                }
                for (int i = 0; i < n; i++) { int q = (i + 1) % n; vh.AddTriangle(0, 1 + q, 1 + i); vh.AddTriangle(1 + i, 1 + q, 1 + n + q); vh.AddTriangle(1 + i, 1 + n + q, 1 + n + i); }
            };
            g.tick = (it, p) => { open = calm ? 1 : Ease.OutBack(Ease.Win(p, 0, 0.25f), 1.2f) * (1 - Ease.InQuad(Ease.Win(p, 0.65f, 1))); a = calm ? Ease.Bump(p, 0.3f) : 1; turn = it.age * 9; f = Mathf.FloorToInt(it.age * 16) % 8; m.SetVerticesDirty(); };
            g.tick(g, 0);
        }

        /// <summary>The bite: two rows of pale teeth that shut on each other, dark water and a small jolt.</summary>
        static void Teeth(HeroesFx fx, Vector2 at, Vector2 way)
        {
            var S = FxStage.I; bool calm = ElementFx.Calm; float shut = 0, a = 0;
            var g = S.Group(FxLayer.Impact, at, 0.22f, null, 0, true); var m = ShieldMesh.Make(g.rt, FxMat.Alpha()); m.color = Color.white; g.rt.localScale = Vector3.one * 0.62f; g.rt.localRotation = Quaternion.Euler(0, 0, -12 * Mathf.Sign(way.x + 0.01f));
            m.build = vh =>
            {
                // a dark edge first, the teeth over it: curved, long in the middle, the lower row between the upper ones
                for (int pass = 0; pass < 2; pass++) for (int side = -1; side <= 1; side += 2) for (int i = 0; i < (side > 0 ? 6 : 5); i++)
                {
                    float x = (i - (side > 0 ? 2.5f : 2f)) * 46, u = x / 130, edge = pass == 0 ? 5 : 0, gap = Mathf.Lerp(95, 0, shut), root = 92 - 34 * u * u + gap, end = -14 + 26 * u * u + gap;
                    var c = pass == 0 ? new Color(0.02f, 0.07f, 0.11f, 0.85f * a) : new Color(0.96f, 1f, 0.94f, a); int v = vh.currentVertCount;
                    for (int n = 0; n <= 6; n++)
                    {
                        float f = n / 6f, wide = (15 * Mathf.Sqrt(1 - f * f * 0.98f) * (0.55f + 0.45f * Mathf.Min(1, f * 4 + 0.2f)) + edge) * (1 - 0.12f * Mathf.Abs(u)), bow = x * (1 - 0.16f * f * f), y = Mathf.Lerp(root + edge, end - edge * 1.6f, f) * side;
                        var shade = pass == 0 ? c : Color.Lerp(new Color(0.5f, 0.72f, 0.74f, a), c, Mathf.Min(1, f * 1.8f)); vh.AddVert(new Vector3(bow - wide, y), shade, Vector4.zero); vh.AddVert(new Vector3(bow + wide, y), c, Vector4.zero);
                        if (n > 0) { int q = v + n * 2; vh.AddTriangle(q - 2, q - 1, q + 1); vh.AddTriangle(q - 2, q + 1, q); }
                    }
                }
            };
            g.tick = (it, p) => { shut = calm ? 1 : Ease.OutCubic(Mathf.Clamp01(it.age / 0.06f)); a = Mathf.Clamp01(it.age / 0.03f) * (1 - Ease.InQuad(Ease.Win(p, 0.35f, 1))); m.SetVerticesDirty(); };
            g.tick(g, 0);
            HeroesAudio.Play(SoundId.FangBite);
            if (calm) return;
            Fx.Emit(FxLayer.Impact, at, Wet(14, 260, 760, 90, 300)); S.Shake(2, way); S.HitStop(1);
            var view = fx.Boss != null ? fx.Boss.View : null; if (view != null) view.Key(new BossPose { dx = way.x * 26, dy = 16, rot = -Mathf.Sign(way.x + 0.01f) * 2.5f }, 0.04f, 0.05f, 0.25f);
        }
    }
}
