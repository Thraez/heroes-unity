using System;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// longshot (Lio Briarshot, Longshot). Wind-up: an arrow of briar grows on his bow and is drawn back. Release (0.62): it
    /// flies at the boss and drags a vine behind it. Impact (0.9): canes whip round the boss, pull shut and burst. Then the
    /// arrows for the next matches stand ready behind his shoulder (<see cref="ReadyArrows"/>), one for each match that
    /// will grow. When a line grows (<see cref="Grow"/>) one of them dives to the first gem, runs down the line with a vine
    /// behind it, and thorns shut round the gem at the end as it turns.
    /// Reduced motion: a line of light in place of the flights, the thorns stand and fade, the arrows fade in and out.
    /// </summary>
    public sealed class Longshot : AbilityFx
    {
        static LongshotTuning K => Tuning<LongshotTuning>.I;
        public override string Kind => "longshot";

        public override void Tick(CineShot s)
        {
            if (s.impacted) return; var k = K;
            if (s.At(0.3f, "draw")) Draw(s, k);
            if (!s.At(0.62f, "release")) return;
            s.S.Shake(1, Vector2.up);
            if (!FxArt.Usable(Briar.Arrow)) { BandShot.ToBoss(s, Tuning<BandShotTuning>.I.lio); return; }
            if (s.Calm) { KindsBKit.PathLine(s, s.Launch, s.Boss, k.sap, 0.62f, 0.88f, 40); return; }
            Vector2 a = s.Launch, b = s.Boss, mid = BandShot.Bend(a, b, 34);
            Vector2 At() => Briar.On(a, mid, b, Mathf.Lerp(s.Win(0.62f, 0.9f), Ease.InQuad(s.Win(0.62f, 0.9f)), 0.5f));
            float time = s.Real(0.62f, 0.9f);
            Fx.Trail(FxLayer.Impact, At, new TrailLook { col = k.sap, intensity = 1f, width = k.vine.x * 1.5f, end = 0.1f, tail = k.vine.y * 0.8f, longest = 900, soft = 36 }, time, 0, true);
            Fx.Trail(FxLayer.Impact, At, new TrailLook { art = "grove-vine", additive = false, intensity = 1f, width = k.vine.x, end = 0.4f, tail = k.vine.y, longest = 900, soft = 2 }, time, 0, true);
            Briar.Fly(FxLayer.Impact, At, k.arrow.y, time, 0);
            s.Emit(FxLayer.Impact, a, Leaves(14, 420));
        }

        /// <summary>The arrow on the bow: it grows out of the bud, points at the boss and is pulled back.</summary>
        static void Draw(CineShot s, LongshotTuning k)
        {
            float until = 0.62f, turn = 90; var g = Fx.Flip(s.PropLayer, Briar.Arrow, s.Prop(), k.arrow.x, 9, null, 0, 1f, 0, true, (it, gfx, p) =>
            {
                var at = s.Prop(); var way = s.Boss - at; way = way.sqrMagnitude < 1 ? Vector2.up : way.normalized; turn = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
                float grow = s.Win(0.3f, 0.42f), pull = Ease.InOutSine(s.Win(0.4f, 0.58f)), shut = s.Win(s.BandShut.x, s.BandShut.y);
                it.rt.anchoredPosition = at + way * (s.Calm ? 0 : 40 - k.draw * pull); it.rt.localRotation = Quaternion.Euler(0, 0, turn);
                it.rt.localScale = new Vector3(s.Calm ? 1 : Ease.OutBack(grow, 1.2f), s.Calm ? 1 : Mathf.Lerp(0.3f, 1, grow), 1) * Mathf.Lerp(1, k.arrow.y / k.arrow.x, shut);
                gfx.color = new Color(1, 1, 1, Mathf.Clamp01(grow * 3) * (s.t >= until ? 0 : 1));
            });
            s.Own(g);
        }

        static FxBurst Leaves(int n, float speed) => new FxBurst { count = ElementFx.Bits(n), lifeMin = 0.35f, lifeMax = 0.7f, speedMin = speed * 0.3f, speedMax = speed, sizeMin = 22, sizeMax = 46, gravity = 500, settle = 3.5f, spin = 260, real = true, additive = false }.Cols(Color.white, Color.white).Art("grove-leaf", 1f);

        public override void Impact(CineShot s, GameEvent sp)
        {
            var k = K; var way = (s.Boss - s.Launch).normalized;
            BandShot.Mark(s, Tuning<BandShotTuning>.I.lio, HeroHits.Looks.lioThorns);
            s.S.Shake(2, way); s.S.HitStop(1); s.S.PostPulse(0.4f); AbilityNotes.Show(s, sp);
            if (!s.Calm && FxArt.Usable(Briar.Snap))
            {
                var S = s.S; var at = s.Boss;
                S.After(k.shut, () => { S.Shake(3, Vector2.up); Fx.Glow(FxLayer.Impact, at, k.sap, 520, 0.24f, 0.8f); Fx.Emit(FxLayer.Impact, at, Leaves(16, 900)); }, true);
            }
            ReadyArrows.Show(s.fx, s.slot, s.preview);
        }

        /// <summary>A match grows by a gem: an arrow runs down its line and turns the gem at the end.</summary>
        internal static void Grow(HeroesFx fx, GameEvent e)
        {
            int j = e.Int("cell"), slot = e.Int("slot"); var S = FxStage.I; if (S == null || fx == null || j < 0 || j >= FightLayout.Cells || slot < 0 || slot >= 5) return;
            var k = K; int c = Mathf.Clamp(e.Int("c"), 0, 4), was = Mathf.Clamp(e.Int("from"), 0, 4); var to = HeroesFx.Cell(j);
            fx.CardGlow(slot, 0.4f);
            if (!FxArt.Usable(Briar.Snap))
            {
                BandShot.Dart(FxLayer.Travel, HeroesFx.Card(slot), to, 40, 0, 0.16f, "grove-thorn", 0, 90, () => BandShot.Burst(FxLayer.BoardFx, to, "grove-bloom", 0, 190, 0.45f));
                Fx.Glow(FxLayer.BoardFx, to, HeroesPalette.Glow(c), 230, 0.45f, 1.8f); return;
            }
            Vector2 from = ReadyArrows.Take(fx, slot); bool calm = ElementFx.Calm; float pace = CutsceneDirector.FastMode ? k.fast : 1, dive = calm ? 0 : k.fly.x * pace, run = calm ? 0.1f : k.fly.y * pace;
            Briar.Turn(to, was, c, dive + run, pace);   // from this frame on, so the match under it never shows the new gem too early
            // the event names only the last gem; the match itself follows in the same step
            Vector2? first = null; Action<GameEvent> saw = m =>
            {
                if (m.T != "match" || first != null) return; var cells = m.Ints("cells"); if (cells == null) return; bool mine = false; int far = -1;
                foreach (int b in cells) { if (b == j) mine = true; if (far < 0 || Math.Abs(b - j) > Math.Abs(far - j)) far = b; }
                if (mine && far >= 0 && far < FightLayout.Cells) first = HeroesFx.Cell(far);
            };
            var game = fx.game; if (game != null) game.Seen += saw;
            S.After(0.001f, () =>
            {
                if (game != null) game.Seen -= saw;
                var a = first ?? to; Briar.Vine(a, to, k.line.x, dive + run + k.line.y * pace, dive, run);
                if (calm) return;
                float t0 = FxClock.RealT; var mid = BandShot.Bend(from, a, 60); var way = to - a;
                if (way.sqrMagnitude > 1) mid = a - way.normalized * Mathf.Min(260, (from - a).magnitude * 0.45f);   // it comes in along the line, so it does not break its flight there
                Vector2 At() { float t = FxClock.RealT - t0; return t < dive ? Briar.On(from, mid, a, Ease.InOutSine(t / dive * 0.5f) * 2) : Vector2.Lerp(a, to, (t - dive) / run); }
                Fx.Trail(FxLayer.Travel, At, new TrailLook { col = k.sap, intensity = 1.1f, width = 62, end = 0.05f, tail = 0.2f, longest = 700, soft = 28 }, dive + run, 0, true);
                Briar.Fly(FxLayer.Travel, At, k.boardArrow, dive + run, 0);
                S.After(dive + run, () => { Fx.Emit(FxLayer.Travel, to, Leaves(8, 520)); S.Shake(1, way.normalized); }, true);
            }, true);
        }
    }

    /// <summary>The pieces of briar Longshot and Graft share: the arrow (flip-briar-arrow), thorns that shut and burst (flip-briar-snap) and a vine that runs out along a line.</summary>
    static class Briar
    {
        public const string Arrow = "flip-briar-arrow", Snap = "flip-briar-snap";
        /// <summary>Share of the snap sheet at which the canes are shut.</summary>
        const float Shut = 6f / 15f;

        public static Vector2 On(Vector2 a, Vector2 b, Vector2 c, float u) { u = Mathf.Clamp01(u); float v = 1 - u; return v * v * a + 2 * v * u * b + u * u * c; }

        /// <summary>The arrow on a moving point, turned the way the point goes. Gone when it lands.</summary>
        public static FxItem Fly(FxLayer layer, Func<Vector2> at, float width, float time, float delay)
        {
            Vector2 last = at(); bool moved = false;
            return Fx.Flip(layer, Arrow, last, width, time + 0.3f, null, 0, 1.05f, delay, true, (it, g, p) =>
            {
                var now = at(); var d = now - last; if (d.sqrMagnitude > 4) { it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); moved = true; }
                last = now; it.rt.anchoredPosition = now; it.rt.pivot = new Vector2(0.72f, 0.5f); g.color = new Color(1, 1, 1, moved && it.age < time ? 1 : 0);
            });
        }

        /// <summary>Thorns round one gem.</summary>
        public static FxItem Thorns(FxLayer layer, Vector2 at, float width, float life, float delay, bool mirror = false)
        {
            return Fx.Flip(layer, Snap, at, width, life, null, 0, 1.05f, delay, true, (it, g, p) => it.rt.localScale = new Vector3(mirror ? -1 : 1, 1, 1));
        }

        /// <summary>A gem that keeps its old colour until the arrow is there, then is held by thorns in its new one and goes with them.</summary>
        public static void Turn(Vector2 at, int was, int now, float hit, float pace)
        {
            var S = FxStage.I; var k = Tuning<LongshotTuning>.I; float life = k.thorns.y * pace, start = Mathf.Max(0, hit - 0.05f), burst = start + life * Shut; Sprite a = BoardLook.Gem(was, 0), b = BoardLook.Gem(now, 0); bool calm = ElementFx.Calm;
            if (a != null && b != null)
                S.Sprite(FxLayer.Travel, a, at, Vector2.one * 176, Color.white, FxMat.Alpha(), burst + 0.12f, (it, p) =>
                {
                    bool turned = it.age >= hit; it.img.sprite = turned ? b : a; float t = it.age - hit, gone = Ease.Win(it.age, burst, burst + 0.12f);
                    if (!calm) it.rt.localScale = Vector3.one * (turned ? 1 + 0.22f * Mathf.Exp(-t * 16) + 0.2f * gone : 1);
                    it.img.color = new Color(1, 1, 1, 1 - gone);
                }, 0, true);
            Fx.Glow(FxLayer.Travel, at, HeroesPalette.Glow(now), 300, 0.3f, 1.1f, hit);
            Thorns(FxLayer.Travel, at, k.thorns.x, life, start);
        }

        /// <summary>Graft: a vine runs out of his cell to a gem and thorns shut round it. The board shows the new colour by itself. False without the sheet.</summary>
        public static bool Graft(Vector2 from, Vector2 to, float delay, bool mirror)
        {
            var S = FxStage.I; if (S == null || !FxArt.Usable(Snap)) return false; var k = Tuning<LongshotTuning>.I; float run = 0.1f, pace = CutsceneDirector.FastMode ? k.fast : 1;
            Vine(from, to, k.line.x, delay + 0.5f * pace, delay, run); Thorns(FxLayer.Travel, to, k.thorns.x, k.thorns.y * pace * 1.2f, delay + run * 0.4f, mirror); return true;
        }

        /// <summary>A vine that runs out from one point to the other in <paramref name="run"/> seconds, stays and fades.</summary>
        public static void Vine(Vector2 from, Vector2 to, float width, float life, float delay, float run)
        {
            var S = FxStage.I; var sp = FxArt.Pick("grove-vine"); var d = to - from; if (S == null || sp == null || d.sqrMagnitude < 1) return;
            bool calm = ElementFx.Calm; float len = d.magnitude + 90; var dir = d.normalized; var start = from - dir * 60; life = Mathf.Max(0.1f, life - delay);
            var it0 = S.Sprite(FxLayer.Travel, sp, start, new Vector2(1, width), new Color(1, 1, 1, 0), FxMat.Alpha(), life, (it, p) =>
            {
                float l = calm ? len : len * Mathf.Clamp01(it.age / Mathf.Max(0.01f, run)); it.rt.sizeDelta = new Vector2(Mathf.Max(1, l), width * (1 - 0.35f * Ease.Win(p, 0.6f, 1))); it.rt.anchoredPosition = start + dir * l * 0.5f;
                it.img.color = new Color(1, 1, 1, Ease.Win(p, 0, calm ? 0.25f : 0.04f) * (1 - Ease.InQuad(Ease.Win(p, 0.55f, 1))));
            }, delay, true);
            it0.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }
    }

    /// <summary>
    /// The arrows that stand ready behind Lio's shoulder, one for each match that will still grow (Hero.Shots, read every
    /// frame, so they are never wrong for long). They grow in one after the other; the next line takes the last one. They go at
    /// once when he falls. Behind the row, so they cover no face.
    /// </summary>
    public sealed class ReadyArrows : MonoBehaviour
    {
        sealed class One { public FxItem glow; public FxItem it; public float shown; }
        static ReadyArrows me;
        HeroesFx fx; int slot; float clock, preview; readonly List<One> all = new List<One>();

        /// <summary>How many stand ready now: for tests.</summary>
        public static int Standing { get { int n = 0; if (me != null) foreach (var o in me.all) if (o.shown > 0.5f) n++; return n; } }

        public static void Show(HeroesFx fx, int slot, bool preview)
        {
            if (fx == null || fx.S == null || !FxArt.Usable(Briar.Arrow)) return;
            if (me != null && me.fx != fx) { Destroy(me.gameObject); me = null; }
            if (me == null) { me = new GameObject("Lio's arrows").AddComponent<ReadyArrows>(); me.fx = fx; }
            me.slot = slot; me.clock = 0; me.preview = preview ? 1.6f : 0;
        }

        /// <summary>The next line takes an arrow: where it leaves from. It is gone from its place at once.</summary>
        public static Vector2 Take(HeroesFx fx, int slot)
        {
            if (me == null || me.fx != fx || me.slot != slot) { Show(fx, slot, false); return HeroesFx.CardHead(slot); }
            for (int i = me.all.Count - 1; i >= 0; i--) if (me.all[i].shown > 0.1f) { me.all[i].shown = 0; me.Lay(i); return me.Place(i); }
            return HeroesFx.CardHead(slot);
        }

        /// <summary>One on each side of his head, like feathers of a fan; more stand further out.</summary>
        static float Side(int i) => (i % 2 == 0 ? 1 : -1) * (1 + 0.6f * (i / 2));

        Vector2 Place(int i) { var o = Tuning<LongshotTuning>.I.waitAt; return HeroesFx.CardHead(slot) + new Vector2(o.x * Side(i), o.y); }

        void OnDestroy() { if (me == this) me = null; }

        void LateUpdate()
        {
            if (fx == null || fx.S == null) { Destroy(gameObject); return; }
            var k = Tuning<LongshotTuning>.I; float dt = FxClock.RealDt; clock += dt; if (preview > 0) preview -= dt; var g = fx.G; int want = preview > 0 ? 2 : 0;
            if (preview <= 0 && g != null && !g.over && slot < g.team.Length && g.team[slot].Hp > 0) want = g.team[slot].Shots;
            while (all.Count < want && all.Count < 4) all.Add(new One());
            for (int i = 0; i < all.Count; i++)
            {
                var o = all[i]; bool on = i < want && clock > 0.12f + 0.14f * i; o.shown = Mathf.Clamp01(o.shown + (on ? dt / k.inOut.x : -dt / k.inOut.y));
                Lay(i);
            }
        }

        void Lay(int i)
        {
            var k = Tuning<LongshotTuning>.I; var o = all[i];
            if (o.shown <= 0) { if (o.it != null && o.it.Alive) { o.it.life = 0; o.it.go.SetActive(false); } if (o.glow != null && o.glow.Alive) { o.glow.life = 0; o.glow.go.SetActive(false); } o.it = o.glow = null; return; }
            if (o.it == null || !o.it.Alive)
            {
                var soft = FxArt.Pick("fx-glow"); if (soft == null) soft = FxTex.Get(FxShape.Glow);
                o.glow = fx.BehindFigures(fx.S.Sprite(FxLayer.Travel, soft, Place(i), new Vector2(k.waitSize * 1.25f, k.waitSize * 0.62f), Color.clear, FxMat.Add(1f), 1e5f, null, 0, true));
                o.it = fx.BehindFigures(Fx.Flip(FxLayer.Travel, Briar.Arrow, Place(i), k.waitSize, 1e5f, null, 0, 1.05f, 0, true, (it, g, p) => g.color = new Color(1, 1, 1, Mathf.Clamp01(o.shown * 2))));
                if (o.it == null) return;
            }
            bool calm = ElementFx.Calm; float up = calm ? 1 : Ease.OutBack(o.shown, 1.4f), breath = calm ? 0 : Mathf.Sin(clock * k.bob.y + i * 1.3f);
            float turn = 90 - k.waitLean * Side(i); var at = Place(i) + new Vector2(0, k.bob.x * breath - (1 - up) * 60);
            foreach (var x in new[] { o.glow, o.it }) { x.rt.anchoredPosition = at; x.rt.localRotation = Quaternion.Euler(0, 0, turn); x.rt.localScale = new Vector3(up, Mathf.Lerp(0.4f, 1, up), 1); }
            o.glow.img.color = Fx.Hdr(k.sap, k.glow * o.shown * (0.85f + 0.15f * breath));
        }
    }
}
