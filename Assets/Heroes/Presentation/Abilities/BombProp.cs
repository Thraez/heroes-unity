using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Tamsin's iron charge on the boss while her count runs (flip-bomb, Tools/flipbooks/blender/bomb.py). The dial on its front
    /// says how many moves are left and the fuse is that long, two parts and a red band for each move. Its size and the heat in its
    /// cracks say how hard the hit in it is, from 9 to 20 of her attacks, and so do the embers up its left side, one more lit for each attack,
    /// and the number beside them ("15x"); the heroes stand in front of its foot, so nothing is told there. A better hit is counted up: ember after ember, with a tick each. What it shows comes from the rules' state every
    /// frame (<c>g.ramps</c>), less a harder hit still on its way to the boss (<see cref="Feed"/>). It moves with the boss's body, low on it, so
    /// no eye is covered, and stands behind the heroes. It drops off by itself when the ramp is gone; <see cref="Blow"/> plays
    /// its last moment. Reduced motion: it fades in, does not swing or shake, and its spark stands still.
    /// </summary>
    public sealed class BombProp : MonoBehaviour
    {
        const string Sheet = "flip-bomb";
        /// <summary>Width of its cell (160 x 192) on the canvas for a hit of 9 and of 20. The ball is two thirds of it.</summary>
        static readonly Vector2 Wide = new Vector2(212, 300);
        /// <summary>Where the dial sits on the boss, shares of the boss's size from its middle. A bigger bomb hangs lower (<see cref="Sink"/>), so its spark stays under the eyes.</summary>
        static readonly Vector2 Place = new Vector2(0.02f, -0.17f); const float Sink = 0.055f;
        /// <summary>The dial, the neck, and the lit end of a fuse of 0 to 6 parts, in shares of the cell from its lower left (bomb.py prints them).</summary>
        static readonly Vector2 Dial = new Vector2(0.5f, 0.318f);
        static readonly Vector2[] Tips = { new Vector2(0.5f, 0.70f), new Vector2(0.495f, 0.850f), new Vector2(0.619f, 0.906f), new Vector2(0.759f, 0.895f), new Vector2(0.864f, 0.817f), new Vector2(0.894f, 0.702f), new Vector2(0.850f, 0.589f) };
        internal static readonly Color Hot = new Color(1f, 0.55f, 0.2f), Heat = new Color(1f, 0.35f, 0.08f);

        static readonly List<BombProp> live = new List<BombProp>();
        HeroesFx fx; Hero hero; int slot; RectTransform rt, spark; Image glow, sparkGlow; SheetCells body, fuse, fire, star; ShieldMesh gauge; TextMeshProUGUI digit, plate; string held; bool plateLined; float count = 9, gauged, countAt; ParticleSystem bits;
        Vector2 from; float flyFor, age, heldTo, len = 6, size = 9, punch, tick, flare, swing, swingV, blowAge = -1, blowFor, dropAge = -1; int left = 3, shown = 9, coming, fedAt, fed; bool landed, fast, lined; string said;

        static bool Calm => ElementFx.Calm;
        public static bool Usable => FxArt.Usable(Sheet);
        /// <summary>How hard a hit is, 0 at nine attacks and 1 at twenty.</summary>
        public static float Share(float n) => Mathf.Clamp01((n - 9) / 11f);
        /// <summary>The number of attacks it shows.</summary>
        public int Shown => shown;
        public int Left => left;
        /// <summary>Where it hangs now, play px.</summary>
        public Vector2 At => rt != null ? rt.anchoredPosition : Vector2.zero;

        /// <summary>Her bomb, or null when none hangs (one that goes off or falls does not count).</summary>
        public static BombProp Of(int slot) { foreach (var k in live) if (k != null && k.slot == slot && k.blowAge < 0 && k.dropAge < 0) return k; return null; }

        /// <summary>A new fight: the bombs of the old one are gone at once with their sparks, without falling off.</summary>
        public static void Clear() { foreach (var k in live) if (k != null) { k.gameObject.SetActive(false); Destroy(k.gameObject); } live.Clear(); }

        /// <summary>Throws a bomb from a point (play px) to the boss, where it lands after <paramref name="fly"/> seconds. One that hangs there is kept. Null without the sheet.</summary>
        public static BombProp Throw(HeroesFx fx, int slot, Vector2 from, float fly)
        {
            var S = FxStage.I; if (S == null || fx == null || slot < 0 || slot >= 5 || !Usable) return null;
            var old = Of(slot); if (old != null) return old;
            var go = new GameObject("Bomb", typeof(RectTransform)); var k = go.AddComponent<BombProp>();
            k.fx = fx; k.slot = slot; k.hero = fx.G != null && fx.G.team != null && slot < fx.G.team.Length ? fx.G.team[slot] : null;
            k.from = from; k.flyFor = Mathf.Max(0.01f, fly); k.heldTo = HeroesFx.Now + fly + 1.5f; k.fast = CutsceneDirector.FastMode; k.Build(S); live.Add(k);
            k.Draw(0);
            return k;
        }

        void Build(FxStage S)
        {
            rt = (RectTransform)transform; rt.SetParent(S.Layer(FxLayer.Impact), false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Dial; rt.sizeDelta = new Vector2(Wide.x, Wide.x * 1.2f);
            glow = Pic(rt, "Glow", 1.7f, Dial); fuse = SheetCells.Make(rt, Sheet, false); body = SheetCells.Make(rt, Sheet, false); fire = SheetCells.Make(rt, Sheet, true);
            var d = new GameObject("Count", typeof(RectTransform)); var r = (RectTransform)d.transform; r.SetParent(rt, false); r.anchorMin = r.anchorMax = Dial; r.sizeDelta = new Vector2(120, 90);
            digit = d.AddComponent<TextMeshProUGUI>(); digit.fontSize = 66; digit.fontStyle = FontStyles.Bold; digit.alignment = TextAlignmentOptions.Center; digit.raycastTarget = false; digit.textWrappingMode = TextWrappingModes.NoWrap; digit.overflowMode = TextOverflowModes.Overflow;
            gauge = ShieldMesh.Make(rt, FxMat.Alpha()); gauge.color = Color.white; gauge.build = Gauge; var gr = gauge.rectTransform; gr.anchorMin = gr.anchorMax = Dial;
            var w = new GameObject("Saved hit", typeof(RectTransform)); var wr = (RectTransform)w.transform; wr.SetParent(rt, false); wr.anchorMin = wr.anchorMax = Dial; wr.sizeDelta = new Vector2(160, 60);
            plate = w.AddComponent<TextMeshProUGUI>(); plate.fontSize = 56; plate.fontStyle = FontStyles.Bold; plate.alignment = TextAlignmentOptions.Center; plate.raycastTarget = false; plate.textWrappingMode = TextWrappingModes.NoWrap; plate.overflowMode = TextOverflowModes.Overflow;
            var s = new GameObject("Spark", typeof(RectTransform)); spark = (RectTransform)s.transform; spark.SetParent(rt, false); spark.sizeDelta = new Vector2(112, 112 * 1.2f);
            sparkGlow = Pic(spark, "Light", 1.5f, Vector2.one * 0.5f); star = SheetCells.Make(spark, Sheet, true);
        }

        static Image Pic(RectTransform parent, string name, float size, Vector2 at)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); var r = (RectTransform)go.transform; r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = at; r.sizeDelta = Vector2.one * parent.sizeDelta.x * size; var i = go.GetComponent<Image>(); i.sprite = FxTex.Get(FxShape.Glow); i.material = FxMat.Add(1f); i.raycastTarget = false; i.color = Color.clear;
            return i;
        }

        void OnDestroy() => live.Remove(this);

        const int Embers = 12; const float Arc = 90;
        static Color Ember(float q) => q < 0.5f ? Color.Lerp(new Color(1f, 0.84f, 0.42f), new Color(1f, 0.58f, 0.18f), q * 2) : Color.Lerp(new Color(1f, 0.58f, 0.18f), new Color(1f, 0.27f, 0.12f), q * 2 - 1);

        // twelve embers in a bow up the left side of the ball, from its foot to the neck: 9 attacks light the first, 20 all of them; the one that just caught is white and larger
        void Gauge(VertexHelper vh)
        {
            if (gauged <= 0.01f) return;
            // shade behind the number, so it reads on any boss
            var mid = new Vector2(-(Arc + 78), -22); int o = vh.currentVertCount; var dark = new Color(0.05f, 0.02f, 0.03f, 0.6f * gauged); var clear = dark; clear.a = 0; vh.AddVert(mid, dark, Vector4.zero);
            for (int i = 0; i <= 20; i++)
            {
                float w = i * Mathf.PI / 10; var way = new Vector2(Mathf.Cos(w) * 78, Mathf.Sin(w) * 44); vh.AddVert(mid + way * 0.5f, dark, Vector4.zero); vh.AddVert(mid + way, clear, Vector4.zero); if (i == 0) continue;
                int q = o + 1 + i * 2; vh.AddTriangle(o, q - 2, q); vh.AddTriangle(q - 2, q - 1, q + 1); vh.AddTriangle(q - 2, q + 1, q);
            }
            for (int i = 0; i < Embers; i++)
            {
                float on = Mathf.Clamp01(count - 8 - i), fresh = on > 0 && count < shown - 0.02f && count - 8 - i < 1.6f ? 1 : 0, w = Mathf.Lerp(236, 112, i / (Embers - 1f)) * Mathf.Deg2Rad, tall = 15 + 6 * on + 7 * fresh, half = 0.078f + 0.02f * fresh;
                var lit = Color.Lerp(Ember(i / (Embers - 1f)), Color.white, 0.7f * fresh);
                Bar(vh, w, half + 0.022f, Arc - 4, Arc + tall + 4, new Color(0.10f, 0.03f, 0.02f, 0.9f * gauged)); Bar(vh, w, half, Arc, Arc + tall, Color.Lerp(new Color(0.36f, 0.22f, 0.17f, 0.95f * gauged), new Color(lit.r, lit.g, lit.b, gauged), on));
            }
        }

        static void Bar(VertexHelper vh, float w, float half, float lo, float hi, Color c)
        {
            int v = vh.currentVertCount; Vector2 a = new Vector2(Mathf.Cos(w - half), Mathf.Sin(w - half)), b = new Vector2(Mathf.Cos(w + half), Mathf.Sin(w + half));
            vh.AddVert(a * lo, c, Vector4.zero); vh.AddVert(a * hi, c, Vector4.zero); vh.AddVert(b * hi, c, Vector4.zero); vh.AddVert(b * lo, c, Vector4.zero); vh.AddTriangle(v, v + 1, v + 2); vh.AddTriangle(v, v + 2, v + 3);
        }

        // ------------------------------------------------------------------ what happens to it

        /// <summary>A harder hit went into it: it takes the heat in, swells and says how many attacks it holds now. It shows when that hit lands: the hit's own event comes after this one and says when. <paramref name="whole"/>: a whole swap was kept (Lab 'countswap'), and the number says so.</summary>
        public void Feed(int n, bool whole, Color col)
        {
            coming++; int frame = fedAt = Time.frameCount; fed = n;
            FxStage.I.After(0.001f, () => FxStage.I.After(Mathf.Max(0.001f, Mathf.Max(fx.LinkLand, fx.shown.bossHold) - HeroesFx.Now), () =>
            {
                coming = Mathf.Max(0, coming - 1); if (frame == fedAt && n < fed) return;   // several hits of one moment: only the hardest shows
                if (this == null || rt == null || blowAge >= 0 || dropAge >= 0 || n < shown || (n == shown && !whole)) return;
                shown = n; countAt = HeroesFx.Now + (fast ? 0.2f : 0.45f); flare = 1; punch = Calm ? 0 : 1; swingV += 160; float t = Share(n); var at = At;
                var behind = Fx.Flip(FxLayer.Impact, "flip-fire-burst", at, 300 + 170 * t, ElementFx.Life(0.45f), null, 30 * n, 0.8f, 0, true); if (behind != null) { fx.BehindFigures(behind); rt.SetAsLastSibling(); }
                if (!Calm)
                {
                    // the light of the hit that landed is drawn into it
                    var m = Fx.Motes(Color.white, col); m.count = ElementFx.Bits(14 + Mathf.RoundToInt(12 * t)); m.inward = 210; m.orbit = 140; m.lifeMin = 0.2f; m.lifeMax = 0.34f; m.sizeMin = 16; m.sizeMax = 34; m.real = true; Fx.Emit(FxLayer.Impact, at, m);
                }
                fx.Numbers.Pop((whole ? "Kept " : "") + n + "x", at + new Vector2(whole ? -270 : -150, 34), Color.Lerp(new Color(1f, 0.86f, 0.5f), new Color(1f, 0.5f, 0.16f), t), 58 + 26 * t, ElementFx.Life(1f), 46, 1.7f, FxLayer.Numbers, 0, new Color(0.26f, 0.05f, 0.02f));
                HeroesAudio.Play(SoundId.OrbArrive, 0.8f - 0.25f * t, 0.8f);
            }, true), true);
        }

        /// <summary>Its count is over: the last of the fuse burns down, it swells and shakes for <paramref name="wind"/> seconds and is gone.</summary>
        public void Blow(int n, float wind) { shown = n; coming = 0; blowAge = 0; blowFor = Mathf.Max(0.02f, wind); flare = 1; }

        /// <summary>Nothing holds it any more: it goes out and falls off the boss.</summary>
        public void Drop()
        {
            if (dropAge >= 0 || blowAge >= 0) return; dropAge = 0;
            var b = Fx.Smoke(new Color(0.2f, 0.17f, 0.18f, 0.7f)); b.count = ElementFx.Bits(4); b.sizeMin = 40; b.sizeMax = 80; b.radius = 10; b.lifeMin = 0.5f; b.lifeMax = 0.9f; b.real = true;
            Fx.Emit(FxLayer.BoardFx, Tip(), b.Art("fx-smoke", 1f));
        }

        /// <summary>The lit end of the fuse, play px.</summary>
        Vector2 Tip() { var r = rt.rect; var p = TipShare(len); return rt.anchoredPosition + (Vector2)(rt.localRotation * Vector3.Scale(new Vector2(r.xMin + p.x * r.width, r.yMin + p.y * r.height), rt.localScale)); }
        static Vector2 TipShare(float l) { l = Mathf.Clamp(l, 0, 6); int i = Mathf.Min(5, Mathf.FloorToInt(l)); return Vector2.Lerp(Tips[i], Tips[i + 1], l - i); }

        void Land()
        {
            landed = true; var layer = fx.game != null ? fx.game.HeroBackLayer : null; if (layer != null) rt.SetParent(layer, false);
            punch = Calm ? 0 : 1; swingV = 260;
        }

        void Update()
        {
            float dt = FxClock.RealDt; if (rt == null || FxStage.I == null) return;
            age += dt; if (!landed && age >= flyFor) Land();
            var g = fx != null ? fx.G : null; Ramp r = null;
            if (g != null && g.ramps != null && !g.over) foreach (var x in g.ramps) if (x.Kind == "countdown" && x.H == hero) r = x;
            if (hero != null && hero.Slot >= 0 && hero.Slot < 5) slot = hero.Slot;
            if (blowAge >= 0) { blowAge += dt; if (blowAge >= blowFor) { Destroy(gameObject); return; } }
            else if (dropAge >= 0) { dropAge += dt; if (dropAge > (Calm ? 0.35f : 0.62f)) { Destroy(gameObject); return; } }
            else if (r != null)
            {
                heldTo = HeroesFx.Now + 0.12f; if (coming == 0 && r.N != shown) { shown = r.N; }
                int now = Mathf.Clamp(r.Left, 1, 9); if (now < left) Tick(now); left = now;
            }
            else if (HeroesFx.Now > heldTo) Drop();
            // the fuse burns down a move at a time, fast, then smoulders
            float want = blowAge >= 0 ? 0 : Mathf.Min(6, left * 2); len = Calm ? want : Mathf.MoveTowards(len, want, dt * (blowAge >= 0 ? Mathf.Max(6, 2.4f / blowFor) : fast ? 7 : 4.6f));
            // once the fire of that hit has cleared the count runs up to it, so a better swap is seen going in
            int whole = Mathf.FloorToInt(count + 0.001f); count = Calm || blowAge >= 0 || count > shown ? shown : HeroesFx.Now < countAt ? count : Mathf.MoveTowards(count, shown, dt * (fast ? 30 : 18)); gauged = landed ? Mathf.MoveTowards(gauged, 1, dt / 0.2f) : 0;
            if (Mathf.FloorToInt(count + 0.001f) > whole && blowAge < 0) { flare = Mathf.Max(flare, 0.55f); HeroesAudio.Play(SoundId.FuseTick, 0.9f + 0.05f * (count - 9), 0.7f); }
            size = Mathf.Lerp(size, count, 1 - Mathf.Exp(-dt * 14)); punch = Mathf.Max(0, punch - dt / 0.34f); tick = Mathf.Max(0, tick - dt / 0.4f); flare = Mathf.Max(0, flare - dt / 0.6f);
            if (Calm) swing = 0; else { swingV += (-150 * swing - 7 * swingV) * dt; swing += swingV * dt; }
            Draw(dt);
        }

        /// <summary>A move has gone: the dial steps down and the spark runs.</summary>
        void Tick(int now)
        {
            tick = 1; swingV += now == 1 ? 190 : 120; HeroesAudio.Telegraph(now <= 1 ? 2 : 1);
            if (Calm) return;
            var s = Fx.Sparks(Color.white, Hot); s.count = ElementFx.Bits(12); s.angle = 90; s.arc = 200; s.speedMin = 120; s.speedMax = 420; s.gravity = 1100; s.sizeMin = 8; s.sizeMax = 16; s.lifeMin = 0.25f; s.lifeMax = 0.5f; s.real = true; s.Settle(3); Fx.Emit(FxLayer.BoardFx, Tip(), s);
        }

        void Draw(float dt)
        {
            bool calm = Calm; float t = Share(size); var home = HexSig.Spot(fx, Place - new Vector2(0, Sink * t)); float wide = Mathf.Lerp(Wide.x, Wide.y, t) / Wide.x, sx = 1, sy = 1, alpha = 1, turn = -7 + swing, x = 0; var at = home;
            float q = Mathf.Clamp01(age / flyFor);
            if (!landed && !calm)
            {
                // the lob: up over the heroes, end over end, growing out of her hand
                float e = 0.35f * q + 0.65f * q * q * (3 - 2 * q), v = 1 - e; var mid = new Vector2(Mathf.Lerp(from.x, home.x, 0.45f), Mathf.Max(from.y, home.y) + 330);
                at = v * v * from + 2 * v * e * mid + e * e * home; turn = -7 + (from.x < home.x ? 1 : -1) * 400 * (1 - e); wide *= Mathf.Lerp(0.5f, 1, Ease.OutCubic(q * 1.6f)) * (1 + 0.18f * Mathf.Sin(q * Mathf.PI));
            }
            else if (!landed) alpha = q;
            if (punch > 0) { float w = Mathf.Sin((1 - punch) * Mathf.PI * 2.2f) * punch; sx += 0.17f * w; sy -= 0.17f * w; wide *= 1 + 0.10f * punch * punch; }
            if (tick > 0) at.y += calm ? 0 : 16 * Mathf.Sin(tick * Mathf.PI);
            bool last = left <= 1 && landed; float beat = calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(age * (last ? 15 : 6)), hot = Mathf.Lerp(0.16f, 0.95f, t) * (0.82f + 0.18f * beat) + 0.6f * flare;
            if (!calm && landed) { x = Mathf.Sin(age * 83) * (1.4f * t + (last ? 1.2f : 0)); turn += 1.6f * Mathf.Sin(age * 1.9f); if (last) wide *= 1 + 0.025f * beat; }
            if (blowAge >= 0) { float w = Mathf.Clamp01(blowAge / blowFor); hot = Mathf.Max(hot, w * 1.5f); if (!calm) { wide *= 1 - 0.10f * Mathf.Sin(Mathf.Min(1, w * 1.8f) * Mathf.PI) + 0.30f * w * w * w; x = Mathf.Sin(age * 95) * (2 + 6 * w); } }
            if (dropAge >= 0) { float w = calm ? 0 : dropAge; at.y += 60 * w - 1500 * w * w; at.x += 90 * w; turn -= 200 * w; alpha *= 1 - Mathf.Clamp01((dropAge - (calm ? 0 : 0.3f)) / 0.3f); hot *= 0.3f; }
            rt.anchoredPosition = at + new Vector2(x, 0); rt.localRotation = Quaternion.Euler(0, 0, turn); rt.localScale = new Vector3(wide * sx, wide * sy, 1);
            var white = new Color(1, 1, 1, alpha); int parts = Mathf.Clamp(Mathf.CeilToInt(len - 0.35f), 0, 6);
            fuse.Clear(); if (parts > 0) fuse.Add(2 + parts, 1); fuse.color = white; fuse.Done();
            body.Clear(); body.Add(0, 1); body.color = white; body.Done();
            float pulse = calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(age * 5.3f + 1); fire.Clear(); fire.Add(1, hot * (0.35f + 0.65f * pulse)); fire.Add(2, hot * (1 - 0.65f * pulse)); fire.color = white; fire.Done();
            glow.color = Fx.Hdr(Heat, (0.13f + 0.30f * t + 0.10f * beat * (last ? 1 : 0.3f) + 0.35f * flare) * alpha);
            // the dial: the moves left, white for a moment as it steps
            string say = blowAge >= 0 ? "0" : left.ToString(); if (say != said) { digit.text = said = say; lined = false; }
            if (!lined) lined = DamageNumbers.Outline(digit, 0.24f, new Color(0.30f, 0.05f, 0.01f));
            var c = Color.Lerp(last || blowAge >= 0 ? new Color(1f, 0.44f, 0.22f) : new Color(1f, 0.83f, 0.42f), Color.white, Mathf.Max(tick, 0.45f * (last ? beat : 0))); c.a = alpha * (landed ? 1 : 0); digit.color = c;
            digit.rectTransform.localRotation = Quaternion.Euler(0, 0, landed ? -turn * 0.6f : 0); digit.rectTransform.localScale = Vector3.one * (1 + 0.55f * tick * tick);
            // the saved hit, upright beside the ball
            gauge.color = new Color(1, 1, 1, alpha * (blowAge >= 0 ? 1 - Mathf.Clamp01(blowAge / blowFor * 2) : 1)); gauge.SetVerticesDirty(); gauge.rectTransform.localRotation = Quaternion.Euler(0, 0, -turn * 0.6f);
            int now = Mathf.FloorToInt(count + 0.001f); string hit = now + "x"; if (hit != held) { plate.text = held = hit; plateLined = false; }
            if (!plateLined) plateLined = DamageNumbers.Outline(plate, 0.28f, new Color(0.20f, 0.03f, 0.01f));
            var pc = Color.Lerp(Ember(t), Color.white, 0.6f * flare); pc.a = alpha * gauged * (blowAge >= 0 ? 1 - Mathf.Clamp01(blowAge / blowFor * 2) : 1); plate.color = pc;
            var up = Quaternion.Euler(0, 0, -turn); plate.rectTransform.localRotation = up; plate.rectTransform.anchoredPosition = up * new Vector2(-(Arc + 78), -6); plate.rectTransform.localScale = Vector3.one * (1 + 0.3f * flare * flare);
            Spark(alpha, calm);
        }

        void Spark(float alpha, bool calm)
        {
            var p = TipShare(len); spark.anchorMin = spark.anchorMax = p; bool burns = blowAge < 0 && len > Mathf.Min(6, left * 2) + 0.02f, lit = dropAge < 0;
            int f = calm ? 0 : Mathf.FloorToInt(age * 17); float s = (burns || blowAge >= 0 || !landed ? 1.35f : 0.92f) * (calm ? 1 : 0.88f + 0.12f * Mathf.Sin(age * 41));
            spark.localScale = Vector3.one * s / Mathf.Sqrt(Mathf.Max(0.3f, rt.localScale.y)); star.rectTransform.localRotation = Quaternion.Euler(0, 0, calm ? 0 : f * 67);
            star.Clear(); if (lit) star.Add(9 + f % 3, 1); star.color = new Color(1, 1, 1, alpha); star.Done(); sparkGlow.color = Fx.Hdr(Hot, lit ? 0.34f * alpha : 0);
            if (calm) return;
            if (bits == null)
            {
                var b = new FxBurst { rate = 12, lifeMin = 0.25f, lifeMax = 0.55f, speedMin = 60, speedMax = 210, sizeMin = 6, sizeMax = 13, angle = 90, arc = 260, gravity = 620, radius = 4 }.Cols(Color.white, Hot);
                bits = Fx.Attach(spark, spark.sizeDelta * 0.5f, b, FxStage.Order(FxLayer.BoardFx)); if (bits == null) return;
            }
            var em = bits.emission; em.rateOverTime = (!lit ? 0 : burns || !landed ? 70 : 12) * (fast ? 0.6f : 1) * FxStage.I.feel.particleScale;
            if (FxStage.I.Frozen != bits.isPaused) { if (FxStage.I.Frozen) bits.Pause(); else bits.Play(); }
        }
    }

    /// <summary>Several cells of one flipbook laid over each other in one draw call, each with its own strength.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SheetCells : MaskableGraphic
    {
        Texture tex; FlipSheet sheet; readonly List<(int cell, float a)> cells = new List<(int, float)>();
        public override Texture mainTexture => tex != null ? tex : base.mainTexture;
        /// <summary>Fills its parent. <paramref name="light"/>: these cells are bright on nothing and add up.</summary>
        public static SheetCells Make(RectTransform parent, string name, bool light)
        {
            var go = new GameObject(light ? "Light" : "Cut-out", typeof(RectTransform), typeof(CanvasRenderer)); var r = (RectTransform)go.transform; r.SetParent(parent, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var k = go.AddComponent<SheetCells>(); k.raycastTarget = false; k.tex = FxArt.Tex(name); k.sheet = FxArt.Flip(name); k.material = light ? FxMat.Add(1.1f) : FxMat.Alpha();
            return k;
        }
        public void Clear() => cells.Clear();
        public void Add(int cell, float a) { if (a > 0.004f) cells.Add((cell, Mathf.Min(1, a))); }
        public void Done() => SetVerticesDirty();
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (sheet == null) return; var r = GetPixelAdjustedRect();
            foreach (var (cell, a) in cells)
            {
                var uv = sheet.Uv(cell); Color c = color; c.a *= a; int i = vh.currentVertCount;
                vh.AddVert(new Vector3(r.xMin, r.yMin), c, new Vector2(uv.xMin, uv.yMin)); vh.AddVert(new Vector3(r.xMin, r.yMax), c, new Vector2(uv.xMin, uv.yMax));
                vh.AddVert(new Vector3(r.xMax, r.yMax), c, new Vector2(uv.xMax, uv.yMax)); vh.AddVert(new Vector3(r.xMax, r.yMin), c, new Vector2(uv.xMax, uv.yMin));
                vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
            }
        }
    }
}
