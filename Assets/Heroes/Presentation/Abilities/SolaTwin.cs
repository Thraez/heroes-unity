using System;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The copy of Sola in sunlight (Double Step). It stands behind her for as long as the next swap is free
    /// (Rules.FreeSwapReady, read every frame, so it is never wrong for long), with a ribbon of light circling it. The free
    /// swap takes it: it leaps down, sets a foot on each of the two gems and steps back into Sola. When the move ends and
    /// the next free swap opens it steps out of her again. When she falls it goes at once. It is her own painting, in other
    /// poses, tinted, with a rim: never drawn in front of the row while it stands.
    /// Reduced motion: it fades in and out on its place, and the two gems and Sola light up instead of the leaps.
    /// Numbers in DoubleStepTuning; the two moving sheets are flip-sun-step and flip-sun-orbit.
    /// </summary>
    public sealed class SolaTwin : MonoBehaviour
    {
        enum Is { Away, StepsOut, Stands, Leaps, Goes }

        /// <summary>One leap: from where it is to a point, on a bow. <see cref="along"/> gives 0 to 1 when the story clock and not the time drives it.</summary>
        sealed class Leg { public Func<Vector2> to; public float time, bow, size, end = 1; public Vector2 side; public HeroPose pose; public Func<float> along; public Action done; }

        static SolaTwin one;
        /// <summary>True while the copy stands ready: for tests.</summary>
        public static bool Standing => one != null && (one.now == Is.Stands || one.now == Is.StepsOut);
        /// <summary>True while any of it is on screen.</summary>
        public static bool Shown => one != null && one.now != Is.Away;

        HeroesFx fx; int slot = -1; string slug; Is now; float age, clock, alpha, size = 1, preview; bool calm;
        RectTransform rt; LivingFigure body, veil, rim; Image halo; FxItem orbit;
        Vector2 at, from; float fromSize, fromAlpha; HeroPose pose = HeroPose.Follow;
        readonly Queue<Leg> legs = new Queue<Leg>(); Leg leg;

        static DoubleStepTuning K => Tuning<DoubleStepTuning>.I;
        static float Pace => CutsceneDirector.FastMode ? K.fast : 1;

        static SolaTwin Get(HeroesFx fx, int slot)
        {
            if (fx == null || fx.S == null || slot < 0 || slot >= 5) return null;
            if (one == null || one.fx != fx) { if (one != null) Destroy(one.gameObject); one = Build(fx); }
            one.slot = slot; one.slug = fx.G != null && slot < fx.G.team.Length ? HeroArtLibrary.Slug(fx.G.team[slot].Name) : null;
            return one;
        }

        static SolaTwin Build(HeroesFx fx)
        {
            var go = new GameObject("Sola's light", typeof(RectTransform)); var t = go.AddComponent<SolaTwin>(); t.fx = fx; t.rt = (RectTransform)go.transform;
            t.Seat(FxLayer.Travel, false);
            t.halo = KindsBKit.Child(t.rt, FxShape.Glow, Vector2.zero, Vector2.one * K.halo.x, Color.clear, FxMat.Add(1f));
            var soft = FxArt.Pick("fx-glow"); if (soft != null) t.halo.sprite = soft;
            t.rim = t.Part("Rim", FxMat.Silhouette(1f, true)); t.body = t.Part("Body", FxMat.Alpha(K.bodyBright)); t.veil = t.Part("Veil", FxMat.Silhouette(1f, true));
            go.SetActive(true); t.Paint(0);
            return t;
        }

        LivingFigure Part(string name, Material mat)
        {
            var f = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(LivingFigure)).GetComponent<LivingFigure>();
            f.rectTransform.SetParent(rt, false); f.material = mat; f.raycastTarget = false; f.keepBorder = true;
            return f;
        }

        /// <summary>Behind the row, or on a layer over the board.</summary>
        void Seat(FxLayer layer, bool behind)
        {
            var parent = behind && fx.game != null && fx.game.HeroBackLayer != null ? fx.game.HeroBackLayer : fx.S.Layer(layer);
            if (rt.parent != parent) rt.SetParent(parent, false); rt.SetAsLastSibling();
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f); rt.localScale = Vector3.one;
        }

        void OnDestroy() { if (one == this) one = null; }

        // ------------------------------------------------------------------ what the ability asks for

        /// <summary>The release of the cast: it leaves Sola and leaps at the boss, there exactly at the hit; then it comes back and stands.</summary>
        public static void Leap(CineShot s)
        {
            var t = Get(s.fx, s.slot); if (t == null || s.Calm) return;   // calm: LateUpdate fades it in when the free swap opens
            var k = K; var boss = s.Boss; t.legs.Clear(); t.leg = null; t.mid = false; t.clock = 0;
            t.preview = s.preview ? k.previewStand : 0;
            t.at = t.Hips(); t.size = 1; t.alpha = 0; t.Seat(FxLayer.Impact, false);
            // it stays a little under and beside the middle of the boss, clear of the number
            t.legs.Enqueue(new Leg { to = () => boss + new Vector2(s.slot < 2 ? -70 : 70, -40), time = s.Real(0.62f, 0.9f), along = () => s.impacted ? 1 : s.Win(0.62f, 0.9f), size = k.leap.x, bow = k.leap.y, side = Vector2.right * (s.slot < 2 ? -1 : 1), pose = HeroPose.Strike });
            t.legs.Enqueue(new Leg { to = () => t.Mid(t.Home(), k.standSize), time = k.home.x * Pace, size = k.standSize, bow = k.home.y, side = Vector2.up, pose = HeroPose.Cheer, done = () => t.Land() });
            t.Next(); t.Ribbon(FxLayer.Impact, s.Real(0.62f, 0.9f) + k.home.x * Pace);
        }

        /// <summary>The free swap was made on cells a and b (below 0: not known): it takes the copy with it.</summary>
        public static void Use(HeroesFx fx, int slot, int a, int b)
        {
            var t = Get(fx, slot); if (t == null) return;
            var k = K; bool cells = a >= 0 && a < FightLayout.Cells && b >= 0 && b < FightLayout.Cells; t.calm = Calm;
            if (t.calm || !cells)
            {
                if (cells) { Touch(a, 0); Touch(b, 0.08f); }
                t.Goes(); Into(fx, slot, 0.12f); return;
            }
            if (t.now == Is.Away) { t.at = t.Home(); t.size = k.standSize; t.alpha = 1; }   // the swap came before it had stepped out
            t.legs.Clear(); t.Seat(FxLayer.Travel, false); float p = Pace;
            t.legs.Enqueue(new Leg { to = () => HeroesFx.Cell(a), time = k.steps.x * p, size = k.stepSize.x, bow = k.stepBow.x, side = Vector2.up, pose = HeroPose.Strike, done = () => Touch(a, 0) });
            t.legs.Enqueue(new Leg { to = () => HeroesFx.Cell(b), time = k.steps.y * p, size = k.stepSize.x, bow = k.stepBow.y, side = a / 5 == b / 5 ? Vector2.up : Vector2.right, pose = HeroPose.Cheer, done = () => Touch(b, 0) });
            t.legs.Enqueue(new Leg { to = () => t.Mid(t.Hips(), k.stepSize.y), time = k.steps.z * p, size = k.stepSize.y, bow = k.stepBow.z, side = Vector2.right * (HeroesFx.Cell(b).x < HeroesFx.Card(slot).x ? -1 : 1), pose = HeroPose.Follow, end = 0.35f, done = () => { t.Away(); Into(fx, slot, 0); } });
            t.Next(); t.Ribbon(FxLayer.Travel, (k.steps.x + k.steps.y + k.steps.z) * p);
        }

        /// <summary>The next free swap has opened. It would step out by itself; the cast and tests call this for the moment itself.</summary>
        public static void Ready(HeroesFx fx, int slot) { var t = Get(fx, slot); if (t != null && t.now != Is.Leaps) t.StepOut(); }

        static bool Calm => ElementFx.Calm;

        // ------------------------------------------------------------------ the pictures round it

        /// <summary>A twirl of light on a gem it touches: it links the free swap to her.</summary>
        static void Touch(int j, float delay, float big = 1)
        {
            var k = K; var at = HeroesFx.Cell(j);
            var it = Twirl(FxLayer.BoardFx, at + new Vector2(0, -34 * big), new Vector3(k.touch.x * big, k.touch.y, k.touch.z), delay, j % 2 == 1);
            if (it == null) Fx.Ring(FxLayer.BoardFx, at, k.trailGold, 30, 110, 0.3f, 1.2f, true, delay);
            Fx.Glow(FxLayer.BoardFx, at, k.trailGold, 210, 0.3f, 0.8f, delay);
            if (Calm) return;
            var b = Fx.Glints(Color.white, k.trailGold).Count(CutsceneDirector.FastMode ? 3 : 6); b.speedMin = 60; b.speedMax = 260; b.sizeMin = 20; b.sizeMax = 42; b.gravity = 300; b.lifeMin = 0.3f; b.lifeMax = 0.5f; b.radius = 50;
            Fx.Emit(FxLayer.BoardFx, at, b.Art("sun-glint", 1.2f, 1.2f));
        }

        /// <summary>Light Feet, her piece: a free step leaves a ribbon of light from the old cell to the new one, and a twirl opens where she lands. False: the sheet is missing.</summary>
        public static bool LightStep(HeroesFx fx, int j)
        {
            if (fx == null || !FxArt.Usable("flip-sun-step")) return false;
            var k = K; int old = -1;
            // the rules have let go of the swap by now (it made no match), so the slide of her gem says where she came from
            var slide = fx.Board.Offset(j); if (slide.sqrMagnitude > 1) old = j + (Mathf.Abs(slide.x) > Mathf.Abs(slide.y) ? (slide.x > 0 ? 1 : -1) : slide.y > 0 ? -5 : 5);
            if (!Calm && old >= 0 && old < FightLayout.Cells)
            {
                Vector2 a = HeroesFx.Cell(old), b = HeroesFx.Cell(j), side = Vector2.Perpendicular(b - a) * 0.34f; float t0 = HeroesFx.Now, time = 0.24f * Pace;
                Func<Vector2> way(float s) => () => { float q = Ease.OutQuad((HeroesFx.Now - t0) / time); return Vector2.Lerp(a, b, q) + side * (s * Mathf.Sin(Mathf.PI * q)); };
                Fx.Trail(FxLayer.Travel, way(1), new TrailLook { col = k.trailGold, intensity = 1f, width = k.trail.x, end = 0.05f, tail = 0.4f, soft = 18 }, time, 0, true);
                Fx.Trail(FxLayer.Travel, way(-1), new TrailLook { col = k.trailCoral, intensity = 1f, width = k.trail.x * 0.75f, end = 0.05f, tail = 0.45f, soft = 14 }, time, 0, true);
            }
            Touch(j, Calm ? 0 : 0.14f * Pace, 1.35f); return true;
        }

        /// <summary>flip-sun-step with its foot on a point. Null when the sheet is missing.</summary>
        public static FxItem Twirl(FxLayer layer, Vector2 at, Vector3 look, float delay = 0, bool mirror = false)
        {
            var it = Fx.Flip(layer, "flip-sun-step", at, look.x, ElementFx.Life(look.y), null, 0, look.z, delay, true); if (it == null) return null;
            it.rt.pivot = new Vector2(0.5f, 0.34f); if (mirror) it.rt.localScale = new Vector3(-1, 1, 1);
            return it;
        }

        /// <summary>It is back in Sola: she lights up, and the twirl opens behind her.</summary>
        static void Into(HeroesFx fx, int slot, float delay)
        {
            var k = K; fx.CardGlow(slot, 0.6f);
            fx.BehindFigures(Twirl(FxLayer.Travel, HeroesFx.Card(slot), k.turn, delay));
            fx.FigureGlow(slot, k.rim, 0.45f, p => 1 - Ease.OutQuad(p), 1.05f, true, true, 1.2f, delay);
            fx.FigureGlow(slot, k.trailGold, 0.35f, p => 0.25f * (1 - p), 1f, false, true, 1f, delay);
        }

        /// <summary>Two ribbons of light behind it while it moves, gold over coral.</summary>
        void Ribbon(FxLayer layer, float time)
        {
            var k = K; if (Calm) return;
            Vector2 Off(float w) => at + new Vector2(0, w * Mathf.Sin(clock * 24 + w));
            Fx.Trail(layer, () => Off(-26), new TrailLook { col = k.trailCoral, additive = true, intensity = 1f, width = k.trail.x * 0.6f, end = 0.05f, tail = k.trail.y * 1.15f, longest = 900, soft = 14 }, time, 0, true);
            Fx.Trail(layer, () => Off(18), new TrailLook { col = k.trailGold, additive = true, intensity = 1f, width = k.trail.x, end = 0.05f, tail = k.trail.y, longest = 900, soft = 24 }, time, 0, true);
            rt.SetAsLastSibling();
        }

        // ------------------------------------------------------------------ places

        /// <summary>Sola's hips on this frame, play pixels.</summary>
        Vector2 Hips()
        {
            var fig = fx.HeroFigure(slot); if (fig == null) return HeroesFx.CardFeet(slot);
            return fx.S.Layer(FxLayer.Impact).InverseTransformPoint(fig.rectTransform.position);
        }

        /// <summary>Its place behind the row: from where Sola's hips are at rest, so it does not follow her poses about.</summary>
        Vector2 Home()
        {
            var k = K; var stand = k.stand; if (slot == 0) stand.x = -stand.x;
            return new Vector2(FightLayout.Col(slot), HeroesFx.CardFeet(slot).y + 20) + stand;
        }

        /// <summary>The middle of the figure when its hips are at a point: the leaps aim this at gems, the boss and Sola.</summary>
        Vector2 Mid(Vector2 hips, float scale) => hips + new Vector2(0, MidUp * scale);
        const float MidUp = 170;

        /// <summary>Play pixels for one pixel of the painted canvas, as the row draws her.</summary>
        float Unit(HeroPose p)
        {
            var k = Tuning<HeroPoseTuning>.I; var look = HeroPoseLook.Find(slug); var fig = fx.HeroFigure(slot); if (look == null || fig == null) return 0;
            var shows = fx.game != null ? fx.game.HeroPoseNow(slot) : null; var pt = shows != null ? look.At(shows.Value) : null; var want = look.At(p);
            return fig.rectTransform.sizeDelta.x / k.canvas.x / (pt != null ? Mathf.Max(0.01f, pt.scale) : 1) * (want != null ? want.scale : 1);
        }

        // ------------------------------------------------------------------ the frame

        void StepOut()
        {
            if (now == Is.Stands || now == Is.StepsOut) return;
            legs.Clear(); leg = null; now = Is.StepsOut; age = 0; calm = Calm; pose = HeroPose.Follow; size = K.standSize; from = Hips(); clock = 0;
            Seat(FxLayer.Travel, true);
            if (!calm) fx.BehindFigures(Twirl(FxLayer.Travel, Home() + new Vector2(0, 110), K.turn, 0));
            Seat(FxLayer.Travel, true); fx.CardGlow(slot, 0.4f);
        }

        /// <summary>Back from the boss: it settles on its place behind the row.</summary>
        void Land()
        {
            now = Is.Stands; age = 0; pose = HeroPose.Follow; size = K.standSize; leg = null; clock = 0;
            fx.BehindFigures(Twirl(FxLayer.Travel, Home() + new Vector2(0, 110), K.turn)); Seat(FxLayer.Travel, true);
        }

        void Goes() { if (now == Is.Away || now == Is.Goes) return; legs.Clear(); leg = null; DropOrbit(); now = Is.Goes; age = 0; fromAlpha = alpha; }
        void Away() { legs.Clear(); leg = null; now = Is.Away; alpha = 0; Paint(0); DropOrbit(); }
        void DropOrbit() { orbit = null; }   // its own tick lets it fade with the copy

        void Next()
        {
            if (legs.Count == 0) { leg = null; return; }
            leg = legs.Dequeue(); if (now != Is.Leaps) DropOrbit(); now = Is.Leaps; age = 0;
            // a leap runs from middle to middle, so it turns about its waist and not about its feet
            if (!mid) { at = Mid(at, size); mid = true; }
            from = at; fromSize = size; fromAlpha = alpha; pose = leg.pose;
        }
        bool mid;   // while it leaps, `at` is the middle of the figure and not its hips

        void LateUpdate()
        {
            if (fx == null || fx.S == null) { Destroy(gameObject); return; }
            float dt = FxClock.RealDt; age += dt; clock += dt; var g = fx.G; var k = K; calm = Calm;
            if (preview > 0 && now == Is.Stands) preview -= dt;
            bool up = g != null && !g.over && slot >= 0 && slot < g.team.Length && g.team[slot].Hp > 0 && g.team[slot].Sp.Kind == "doublestep";
            bool want = preview > 0 || up && Rules.FreeSwapReady(g);
            if (now == Is.Leaps)
            {
                if (!up && preview <= 0 && g != null && leg != null && leg.along == null) { mid = false; at -= new Vector2(0, MidUp * size); Goes(); }
                else Fly();
            }
            else if (want && (now == Is.Away || now == Is.Goes)) StepOut();
            else if (!want && (now == Is.Stands || now == Is.StepsOut)) Goes();

            if (now != Is.Leaps && mid) mid = false;
            float lean = 0;
            switch (now)
            {
                case Is.Away: return;
                case Is.StepsOut:
                    {
                        float q = Mathf.Clamp01(age / Mathf.Max(0.01f, k.outIn.x * Pace));
                        at = calm ? Home() : Vector2.LerpUnclamped(from, Home(), Ease.OutBack(q, 1.1f)); alpha = calm ? q : Mathf.Clamp01(q * 2.2f);
                        if (q >= 1) { now = Is.Stands; age = 0; clock = 0; }
                        break;
                    }
                case Is.Stands: at = Home(); alpha = 1; break;
                case Is.Goes:
                    alpha = fromAlpha * (1 - Mathf.Clamp01(age / Mathf.Max(0.01f, k.outIn.y)));
                    if (alpha <= 0) { Away(); return; }
                    break;
                case Is.Leaps: lean = Lean; break;
            }
            if (now == Is.Stands && orbit == null && !calm) Orbit();
            float bob = now == Is.Stands && !calm ? k.bob.x * Mathf.Sin(clock * k.bob.y) : 0;
            rt.anchoredPosition = at - (mid ? new Vector2(0, MidUp * size) : Vector2.zero) + new Vector2(0, bob);
            rt.localScale = Vector3.one * size; rt.localRotation = Quaternion.Euler(0, 0, lean);
            Paint(alpha);
        }

        float Lean => leg == null ? 0 : Mathf.Clamp((leg.to().x - from.x) * -0.05f, -16, 16) * Mathf.Sin(Mathf.PI * Along());
        float Along() => leg.along != null && age < leg.time * 4 ? leg.along() : Mathf.Clamp01(age / Mathf.Max(0.01f, leg.time));

        void Fly()
        {
            if (leg == null) { Goes(); return; }
            float q = Along(), e = leg.along != null ? Ease.InQuad(q) : Ease.InOutSine(q); var to = leg.to();
            at = Vector2.Lerp(from, to, e) + leg.side * leg.bow * Mathf.Sin(Mathf.PI * e);
            size = Mathf.Lerp(fromSize, leg.size, e); alpha = Mathf.Min(1, fromAlpha + age / 0.06f) * Mathf.Lerp(1, leg.end, Ease.InQuad(q));
            if (q < 1) return;
            var done = leg.done; bool last = legs.Count == 0;
            if (last) { mid = false; at -= new Vector2(0, MidUp * size); }
            done?.Invoke();
            if (now == Is.Leaps && !last) Next();
        }

        void Orbit()
        {
            var k = K; FxItem mine = null; float left = 1;
            mine = orbit = fx.BehindFigures(Fx.Flip(FxLayer.Travel, "flip-sun-orbit", Home() + new Vector2(0, k.orbit.y), k.orbit.x, 1e5f, null, 0, k.orbit.z, 0, true, (it, g, p) =>
            {
                bool kept = this != null && (mine == null || orbit == mine); if (!kept) left -= FxClock.RealDt / Mathf.Max(0.01f, k.outIn.y);
                if (left <= 0) { it.age = it.life; g.color = Color.clear; return; }
                g.color = Fx.Hdr(Color.white, left * Mathf.Clamp01(it.age / 0.2f));
                if (kept) it.rt.anchoredPosition = rt.anchoredPosition + new Vector2(0, k.orbit.y * size);
            }));
            if (orbit != null) orbit.rt.localRotation = Quaternion.Euler(0, 0, -8);
        }

        void Paint(float a)
        {
            bool on = a > 0.004f; if (body.gameObject.activeSelf != on) foreach (var o in new Component[] { body, veil, rim, halo }) o.gameObject.SetActive(on);
            if (!on) return;
            var k = K; var pk = Tuning<HeroPoseTuning>.I; var sp = slug != null && HeroPoseArt.Loaded(slug, pose) ? HeroPoseArt.Get(slug, pose) : null; float u = sp != null ? Unit(pose) : 0;
            var fig = fx.HeroFigure(slot);
            foreach (var f in new[] { rim, body, veil })
            {
                var r = f.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.anchoredPosition = Vector2.zero;
                if (u > 0) { f.sprite = sp; r.pivot = new Vector2(pk.hips.x / pk.canvas.x, 1 - pk.hips.y / pk.canvas.y); r.sizeDelta = pk.canvas * u; }
                else if (fig != null) { f.sprite = fig.sprite; r.pivot = fig.rectTransform.pivot; r.sizeDelta = fig.rectTransform.rect.size; }   // a hero without poses: her own figure
                f.sway = calm ? 0 : k.sway.x; f.time = clock * k.sway.y; f.fadeBottom = k.fadeBottom;
            }
            rim.rectTransform.localScale = Vector3.one * k.rimScale;
            float breath = calm ? 1 : 0.9f + 0.1f * Mathf.Sin(clock * 3.2f);
            body.color = Fx.Hdr(k.bodyTint, k.bodyTint.a * a); veil.color = Fx.Hdr(k.veil, k.veil.a * a * breath); rim.color = Fx.Hdr(k.rim, k.rim.a * a * breath);
            halo.rectTransform.anchoredPosition = new Vector2(0, MidUp); halo.color = Fx.Hdr(k.rim, k.halo.y * a * breath);
            rim.SetVerticesDirty(); body.SetVerticesDirty(); veil.SetVerticesDirty();
        }
    }
}
