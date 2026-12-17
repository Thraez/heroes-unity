using System;
using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// One hit of each element, as a moving picture: fire curls up (flip-fire-burst), water breaks and falls as real drops
    /// with a ripple on the ledge, leaves spin off (flip-leaf-swirl), light flashes (flip-light-flash), shadow rises in wisps
    /// (flip-shadow-wisp). Heroes, bosses and the board share it, so a colour always hits the same way. Each call is one to
    /// three pictures and one particle system at most, however many places it has. Real time. Fast effects play it
    /// shorter with fewer bits; Reduced motion shows the peak frame, fading, and throws nothing. Numbers: ElementFxTuning.
    /// </summary>
    static class ElementFx
    {
        public const int Fire = 0, Water = 1, Leaf = 2, Light = 3, Shadow = 4;

        static FxStage S => FxStage.I;
        static ElementFxTuning K => Tuning<ElementFxTuning>.I;
        public static bool Calm => S != null && S.feel != null && S.feel.reducedMotion;
        static bool Fast => CutsceneDirector.FastMode;
        internal static float Life(float life) => Mathf.Max(0.05f, Fast ? life * K.fastLife : life);
        internal static int Bits(int n) => n <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(Fast ? n * K.fastBits : n));

        /// <summary>A hit of element <paramref name="c"/> (the colours' order: ember, tide, grove, sun, dusk), about <paramref name="size"/> px wide.</summary>
        /// <param name="behind">Set: the picture goes behind the hero figures. The small bits still fall in front.</param>
        /// <param name="bits">Throw the element's drops, leaves or sparks too. Water always does: they are the hit.</param>
        public static void Hit(int c, Vector2 at, float size, HeroesFx behind = null, float delay = 0, bool bits = true, float bright = 1, FxLayer layer = FxLayer.Impact)
        {
            if (S == null || size <= 0) return;
            var k = K;
            switch (c)
            {
                case Fire:
                    Back(behind, Fx.Flip(layer, "flip-fire-burst", at, size, Life(k.fireLife), null, Fx.Rand(-40, 40), k.fireBright * bright, delay, true) ?? Still(layer, "ember-burst", 0, at, size * 0.8f, delay));
                    if (bits) Throw(layer, at, size, "ember-coal", k.sparks, new Vector2(20, 38), 900, delay);
                    break;
                case Water: WaterAt(new[] { at }, size, behind, false, delay, 1, layer); break;
                case Leaf:
                    Back(behind, Fx.Flip(layer, "flip-leaf-swirl", at, size, Life(k.leafLife), null, 0, 1f, delay, true) ?? Still(layer, "grove-bloom", 1, at, size * 0.6f, delay));
                    if (bits) Throw(layer, at, size, "grove-leaf", k.leaves, k.leafSize, 420, delay);
                    break;
                case Light:
                    Back(behind, Fx.Flip(layer, "flip-light-flash", at, size, Life(k.lightLife), null, Fx.Rand(0, 360), k.lightBright * bright, delay, true) ?? Still(layer, "sun-flare", 0, at, size * 0.8f, delay));
                    if (bits) Throw(layer, at, size, "sun-glint", k.sparks, new Vector2(22, 44), 500, delay);
                    break;
                default: Wisps(layer, at, size, Calm ? 1 : k.wisps, 0, behind, delay, bright); break;
            }
        }

        /// <summary>The element's moving picture is there, so the drawn glow, smoke or chips that stood in for it can go.</summary>
        public static bool Live(int c) => FxArt.Usable(c == Fire ? "flip-fire-burst" : c == Water ? "tide-splash" : c == Leaf ? "flip-leaf-swirl" : c == Light ? "flip-light-flash" : "flip-shadow-wisp");

        static FxItem Back(HeroesFx fx, FxItem it) => fx != null ? fx.BehindFigures(it) : it;

        /// <summary>The still picture a sheet stands in for, when its file is missing.</summary>
        static FxItem Still(FxLayer layer, string art, int cell, Vector2 at, float width, float delay)
        {
            var sp = FxArt.Pick(art, cell); if (sp == null) return null;
            return S.Sprite(layer, sp, at, new Vector2(width, width / Mathf.Max(0.05f, FxArt.Aspect(art))), new Color(1, 1, 1, 0), FxArt.Additive(art) ? FxMat.Add(1.2f) : FxMat.Alpha(), 0.4f, (it, p) =>
            {
                it.rt.localScale = Vector3.one * (Calm ? 1 : 0.55f + 0.45f * Ease.OutCubic(p * 2.5f));
                it.img.color = new Color(1, 1, 1, Ease.Win(p, 0, 0.1f) * (1 - Ease.InQuad(Ease.Win(p, 0.35f, 1))));
            }, delay, true);
        }

        /// <summary>A flash of light where the painted sun-flare stood, about as wide. The sheet opens and dies by itself, so it needs no swell or fade on top. Null without the sheet.</summary>
        public static FxItem Flash(FxLayer layer, Vector2 at, float width, float life, float turn = 0, Color? tint = null, float delay = 0)
            => Fx.Flip(layer, "flip-light-flash", at, Mathf.Min(width * K.flashWider, K.flashMost), Life(Mathf.Max(life, K.lightLife)), tint, turn, K.lightBright, delay, true);

        /// <summary>Fire that opens where the painted ember-burst stood. Null without the sheet.</summary>
        public static FxItem Blaze(FxLayer layer, Vector2 at, float width, float life, float turn = 0, float delay = 0)
            => Fx.Flip(layer, "flip-fire-burst", at, Mathf.Min(width * K.flashWider, K.flashMost), Life(Mathf.Max(life, K.fireLife)), null, turn, K.fireBright, delay, true);

        static readonly List<FxItem> onBoard = new List<FxItem>();
        /// <summary>
        /// A light sheet on one gem (a sweep, a bolt, a flash), tinted in the gem's colour, so the gems under it can always be
        /// read. Never more than <c>boardMost</c> at once: null past that, or without the sheet, and the caller draws its glow.
        /// </summary>
        public static FxItem Gem(string sheet, Vector2 at, float width, Color tint, float turn = 0, bool mirror = false, float foot = 0.5f, float delay = 0, Action<FxItem, FlipGraphic, float> tick = null)
        {
            onBoard.RemoveAll(x => x == null || !x.Alive);
            if (onBoard.Count >= K.boardMost) return null;
            var it0 = Fx.Flip(FxLayer.BoardFx, sheet, at, width, Life(K.boardLife), tint, turn, K.boardBright, delay, true, tick); if (it0 == null) return null;
            it0.rt.pivot = new Vector2(0.5f, foot); if (mirror) it0.rt.localScale = new Vector3(-1, 1, 1);
            onBoard.Add(it0);
            return it0;
        }

        /// <summary>Dust thrown up from a point on the ledge, in <paramref name="tint"/>, its foot on the point. Null without the sheet.</summary>
        public static FxItem Dust(Vector2 foot, float width, Color tint, float life, bool left, float drift = 0, float delay = 0)
        {
            int side = left ? -1 : 1;
            var it0 = Fx.Flip(FxLayer.Impact, "flip-dust-puff", foot, width, Life(life), tint, 0, 1f, delay, true, (it, g, p) => it.rt.anchoredPosition = foot + Vector2.right * side * drift * (g.Still ? 1 : Ease.OutCubic(p)));
            if (it0 != null) { it0.rt.pivot = new Vector2(0.5f, 0.21f); it0.rt.localScale = new Vector3(side, 1, 1); }
            return it0;
        }

        /// <summary>The element's painted bits, thrown from a hit in one system. Nothing under Reduced motion.</summary>
        static void Throw(FxLayer layer, Vector2 at, float size, string art, int n, Vector2 dot, float gravity, float delay)
        {
            n = Bits(n); if (n <= 0 || Calm || !FxArt.Usable(art)) return;
            var b = new FxBurst { count = n, lifeMin = 0.4f, lifeMax = 0.75f, speedMin = size * 0.5f, speedMax = size * 1.7f, sizeMin = dot.x, sizeMax = dot.y, radius = size * 0.12f, gravity = gravity, drag = 0.03f, spin = 260, real = true };
            b.Art(art, 1.2f);
            if (art == "grove-leaf") b.Flip("flip-tumble-leaf", 1f);   // leaves that turn over as they fly; the painted leaf without the sheet
            Soon(delay, () => Fx.Emit(layer, at, b));
        }

        static void Soon(float delay, Action act) { if (delay <= 0) act(); else S.After(delay, act, true); }

        /// <summary>
        /// Water breaks at every place: the painted splash on the ledge, the moving burst (flip-water-burst) on a body, and drops that arc up and fall, all in one
        /// system, and, off the ledge, a ring that runs out flat. <paramref name="ledge"/>: the places are points on the
        /// ledge, and the crown stands on it; else the water breaks on a body and flies to all sides.
        /// </summary>
        public static void WaterAt(IList<Vector2> at, float size, HeroesFx behind, bool ledge, float delay = 0, float drops = 1, FxLayer layer = FxLayer.Impact)
        {
            if (S == null || at == null || at.Count == 0 || size <= 0) return;
            var k = K; bool calm = Calm;
            var sp = FxArt.Pick("tide-splash", ledge ? 0 : 3);
            for (int i = 0; i < at.Count; i++)
            {
                // neighbours differ a little, so five crowns do not look stamped
                float w = size * (1 + 0.08f * ((i * 2) % 3 - 1)), late = delay + (ledge ? 0.025f * i : 0); int side = i % 2 == 0 ? 1 : -1; var foot = at[i];
                // on a body the water moves: it breaks, tears and is gone while the drops still fall
                var body = ledge ? null : Fx.Flip(layer, "flip-water-burst", foot, Mathf.Min(w * k.burstWider, k.flashMost), Life(k.burstLife), null, Fx.Rand(-k.burstTurn, k.burstTurn), 1f, late, true);
                if (body != null) { if (side < 0) body.rt.localScale = new Vector3(-1, 1, 1); Back(behind, body); }
                else if (sp != null)
                {
                    var it0 = S.Sprite(layer, sp, foot, Vector2.one * w, new Color(1, 1, 1, 0), FxMat.Alpha(), calm ? 0.5f : Life(k.splashLife), (it, p) =>
                    {
                        float open = calm ? 1 : 0.5f + 0.5f * Ease.OutCubic(p * 1.6f);
                        // the crown shoots up first and then sinks while it spreads
                        it.rt.localScale = new Vector3(side * open, calm || !ledge ? open : open * (1 - 0.35f * Ease.InQuad(p)), 1);
                        it.img.color = new Color(1, 1, 1, k.splashAlpha * (calm ? Ease.Bump(p, 0.3f) : 1 - Ease.InQuad(Ease.Win(p, 0.35f, 1))));
                    }, late, true);
                    if (ledge) it0.rt.pivot = new Vector2(0.5f, 0.3f);   // the foot of the painted crown
                    Back(behind, it0);
                }
                if (ledge) Ripple(layer, foot, size * k.ripple.x, late + (calm ? 0 : 0.05f));
            }
            int n = calm ? 0 : Bits(Mathf.RoundToInt(k.drops * drops)); if (n <= 0) return;
            var speed = ledge ? k.dropSpeed : k.bodySpeed; var life = ledge ? k.dropLife : k.bodyLife;
            var b = new FxBurst
            {
                count = n, lifeMin = life.x, lifeMax = life.y, speedMin = speed.x, speedMax = speed.y, sizeMin = k.dropSize.x, sizeMax = k.dropSize.y, radius = size * 0.16f,
                angle = 90, arc = ledge ? k.dropArc.x : k.dropArc.y, gravity = k.dropGravity, upright = true, shrink = false, sizeGrow = 0.6f, additive = false, real = true
            }.Cols(k.water, k.water).Art("tide-drop", 1.15f);
            Soon(delay, () => Fx.EmitAt(layer, at, b, k.mostBits));
        }

        /// <summary>A ring that runs out flat on the ledge.</summary>
        public static FxItem Ripple(FxLayer layer, Vector2 at, float width, float delay = 0)
        {
            if (S == null || width <= 0) return null;
            var k = K; bool calm = Calm; var sp = FxArt.Pick("fx-ring"); if (sp == null) sp = FxTex.Get(FxShape.RingThin);
            return S.Sprite(layer, sp, at, new Vector2(width, width * k.ripple.y), Fx.Hdr(k.water, 0), FxMat.Add(1.1f), Life(k.rippleLife), (it, p) =>
            {
                it.rt.localScale = Vector3.one * (calm ? 0.8f : 0.25f + 0.75f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(k.water, k.ripple.z * (calm ? Ease.Bump(p, 0.3f) : Ease.Win(p, 0, 0.08f) * (1 - Ease.Win(p, 0.3f, 1))));
            }, delay, true);
        }

        /// <summary>Wisps of shadow that rise from a point, fanned round <paramref name="turn"/> degrees (0: straight up), each with its own life and width so they do not move as one.</summary>
        public static void Wisps(FxLayer layer, Vector2 at, float size, int n, float turn, HeroesFx behind = null, float delay = 0, float bright = 1, Color? tint = null)
        {
            if (S == null || size <= 0) return;
            var k = K;
            for (int i = 0; i < n; i++)
            {
                float a = turn - (i - (n - 1) / 2f) * k.wispFan, w = size * k.wispWidth * (i % 2 == 0 ? 1 : 0.82f);
                var it0 = Fx.Flip(layer, "flip-shadow-wisp", at, w, Life(k.shadowLife) * (1 - 0.12f * (i % 3)), tint, a, k.shadowBright * bright, delay + 0.03f * i, true);
                if (it0 == null) { Back(behind, Still(layer, "dusk-wisp", i, at, size * 0.4f, delay)); return; }
                it0.rt.pivot = new Vector2(0.5f, 0.1f);
                if (i % 2 == 1) it0.rt.localScale = new Vector3(-1, 1, 1);
                Back(behind, it0);
            }
        }

        /// <summary>
        /// The live body of something that flies: fire and shadow stream back from it as a moving flame, water, leaf and light
        /// draw a bright ribbon that bends along its way. Goes under the painted piece, so make it first. <paramref name="width"/>
        /// is the piece's own. Nothing under Reduced motion. Returns the item; own it when the shot owns the flight.
        /// </summary>
        public static FxItem Body(FxLayer layer, int c, Func<Vector2> point, float width, float life, float delay = 0)
        {
            if (S == null || point == null || Calm) return null;
            var k = K; life = Mathf.Max(0.05f, life);
            if (c == Fire || c == Shadow)
            {
                float w = Mathf.Clamp(width * k.tailWidth, k.tailSize.x, k.tailSize.y); Vector2 last = point(); float turn = 0; bool set = false;
                var it0 = Fx.Flip(layer, c == Fire ? "flip-fire-stream" : "flip-shadow-wisp", last, w, life, null, 0, k.tailBright, delay, true, (it, g, p) =>
                {
                    var at = point(); var d = at - last;
                    if (d.sqrMagnitude > 1) { turn = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90; set = true; last = at; }   // the tips point back along the way it came
                    it.rt.anchoredPosition = at; it.rt.localRotation = Quaternion.Euler(0, 0, turn);
                    // it grows with the speed it is dragged at, so it starts as a flicker at the prop
                    it.rt.localScale = new Vector3(0.75f + 0.25f * Ease.OutCubic(p * 3), set ? 0.4f + 0.75f * Ease.OutCubic(p * 2) : 0.3f, 1);
                });
                if (it0 != null) { it0.rt.pivot = new Vector2(0.5f, 0.2f); return it0; }
            }
            return Fx.Trail(layer, point, new TrailLook { col = HeroesPalette.Glow(c), width = Mathf.Clamp(width * k.ribbon.x, k.ribbonSize.x, k.ribbonSize.y), tail = k.ribbon.y, end = 0.05f, intensity = k.ribbon.z, soft = 12, samples = 20 }, life, delay, true);
        }

        /// <summary>A moving sheet as a part of a bigger effect, centred in <paramref name="parent"/> and clear until the caller gives it a colour. The caller runs it with Show(seconds). Null when the file is missing.</summary>
        public static FlipGraphic Part(RectTransform parent, string name, float width, float bright)
        {
            var sheet = FxArt.Flip(name); if (sheet == null || !FxArt.Usable(name)) return null;
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false); rt.sizeDelta = new Vector2(width, width / FxArt.Aspect(name));
            var g = go.AddComponent<FlipGraphic>(); bool add = FxArt.Additive(name);
            g.material = add ? FxMat.Add(bright) : FxMat.Alpha(bright); g.Set(FxArt.Tex(name), sheet, add, Calm); g.color = new Color(1, 1, 1, 0);
            return g;
        }

        /// <summary>Sets a trail recipe to run on behind its point and swirl round the path, instead of hanging where it was dropped.</summary>
        public static FxBurst Alive(FxBurst b)
        {
            var k = K; b.carry = k.carry; b.swirl = k.swirl; b.arc = Mathf.Min(b.arc, 70); b.drag = Mathf.Max(b.drag, k.drag); b.noise = Mathf.Max(b.noise, k.wander);
            return b;
        }
    }
}
