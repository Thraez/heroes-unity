using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The kiln that stands on the ledge in front of Vessa while she gathers (flip-kiln, Tools/flipbooks/blender/kiln.py). Three
    /// doors one over the other: one more burns for each blast counted, so 0, 1, 2 or 3 reads at a glance. What it shows
    /// comes from the rules' state every frame (<c>g.ramps</c>), less the coals still on their way (<see cref="Coal"/>), so it
    /// is right after a swapped place or a boss that fell. It leaves by itself when the ramp is gone, and <see cref="Open"/>
    /// plays its last act. With Reduced motion it fades in, does not shake or hop, and its fire stands still.
    /// </summary>
    public sealed class KilnProp : MonoBehaviour
    {
        /// <summary>Width of a cell on the canvas (144 x 184). Her face starts well over the crown.</summary>
        const float Width = 196, Height = Width * 184 / 144f, DropFrom = 230;
        /// <summary>Where its foot stands against the hero's feet.</summary>
        static readonly Vector2 Foot = new Vector2(-24, -24);
        static readonly Color Heat = new Color(1f, 0.42f, 0.1f);
        /// <summary>Middle of each door and the open crown, as shares of the cell from its bottom.</summary>
        static readonly float[] Door = { 0.215f, 0.415f, 0.585f };
        const float Crown = 0.70f;

        static readonly List<KilnProp> live = new List<KilnProp>();
        HeroesFx fx; Hero hero; int slot; RectTransform rt; Image shade, glow; KilnCells body, fire; ParticleSystem embers;
        readonly float[] lit = new float[3], flare = new float[3];
        readonly List<(int n, float at)> waiting = new List<(int, float)>();   // blasts counted whose place on the board is not known yet
        int coming, shown, left = 3, openN; float age, dropFor, bump, openAge = -1, puffAge = 9, openWind, openPour, leaveAge = -1, heldTo; bool fast;

        static bool Calm => ElementFx.Calm;
        public static bool Usable => FxArt.Usable("flip-kiln");
        /// <summary>Doors that burn now.</summary>
        public int Lit => shown;
        /// <summary>Her kiln, or null when none stands (one that has opened does not count).</summary>
        public static KilnProp Of(int slot) { foreach (var k in live) if (k != null && k.slot == slot && k.openAge < 0 && k.leaveAge < 0) return k; return null; }

        /// <summary>Sets a kiln down in front of the hero, landing after <paramref name="drop"/> seconds. One that stands is kept. Null without the sheet.</summary>
        public static KilnProp Stand(HeroesFx fx, int slot, float drop)
        {
            var S = FxStage.I; if (S == null || fx == null || slot < 0 || slot >= 5 || !Usable) return null;
            var old = Of(slot); if (old != null) return old;
            var go = new GameObject("Kiln", typeof(RectTransform)); var k = go.AddComponent<KilnProp>();
            k.fx = fx; k.slot = slot; k.hero = fx.G != null && fx.G.team != null && slot < fx.G.team.Length ? fx.G.team[slot] : null;
            k.dropFor = Mathf.Max(0.01f, drop); k.heldTo = HeroesFx.Now + drop + 1.5f; k.fast = CutsceneDirector.FastMode; k.Build(S); live.Add(k);
            if (fx.game != null) fx.game.Seen += k.Saw;
            k.Draw();
            return k;
        }

        void Build(FxStage S)
        {
            rt = (RectTransform)transform; rt.SetParent(S.Layer(FxLayer.BoardFx), false); rt.SetAsFirstSibling();
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.02f); rt.sizeDelta = new Vector2(Width, Height);
            shade = Pic("Shade", new Vector2(Width * 0.95f, 44), new Vector2(0, -Height * 0.47f), FxMat.Alpha());
            glow = Pic("Glow", Vector2.one * Width * 1.9f, Vector2.zero, FxMat.Add(1f));
            body = KilnCells.Make(rt, false); fire = KilnCells.Make(rt, true);
        }

        Image Pic(string name, Vector2 size, Vector2 at, Material m)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); var r = (RectTransform)go.transform; r.SetParent(rt, false);
            r.sizeDelta = size; r.anchoredPosition = at; var i = go.GetComponent<Image>(); i.sprite = FxTex.Get(FxShape.Glow); i.material = m; i.raycastTarget = false; i.color = Color.clear;
            return i;
        }

        void OnDestroy() { live.Remove(this); if (fx != null && fx.game != null) fx.game.Seen -= Saw; }

        /// <summary>A place on the kiln in play pixels: <paramref name="up"/> is a share of its cell from the bottom.</summary>
        public Vector2 At(float up) => rt.anchoredPosition + new Vector2(0, (up - 0.02f) * Height);
        /// <summary>Where the fire leaves it.</summary>
        public Vector2 Mouth => At(Crown);

        // ------------------------------------------------------------------ the coals

        /// <summary>The rules counted a blast. Their event comes just before the blast's own, which says where it was (<see cref="Saw"/>).</summary>
        public void Coal(int n) { coming++; waiting.Add((n, HeroesFx.Now)); }

        void Saw(GameEvent e)
        {
            if (waiting.Count == 0 || e.T != "blast") return;
            int kind = e.Int("kind"), at = e.Int("at"); if ((kind != 1 && kind != 3) || at < 0 || at >= FightLayout.Cells) return;
            Fly(HeroesFx.Cell(at));
        }

        /// <summary>The heat of a blast is drawn off the board into the next cold door.</summary>
        void Fly(Vector2 from)
        {
            int n = waiting[0].n; waiting.RemoveAt(0); var S = FxStage.I; int door = Mathf.Clamp(n - 1, 0, 2);
            if (Calm) { S.After(0.12f, () => Land(door), true); return; }
            float wait = fast ? 0.03f : 0.06f, fly = (fast ? 0.22f : 0.3f) + 0.05f * Mathf.InverseLerp(1100, 200, from.y), size = 84 + 14 * n;
            // the blast's own light folds back in on its cell, and leaves as one hot coal that swings up to the kiln
            var pull = Fx.Motes(Color.white, Heat); pull.count = ElementFx.Bits(14); pull.inward = 150; pull.orbit = 160; pull.lifeMin = 0.16f; pull.lifeMax = 0.24f; pull.sizeMin = 16; pull.sizeMax = 30; pull.real = true;
            Fx.Emit(FxLayer.Travel, from, pull.Art("ember-coal", 1.2f));
            S.After(wait, () =>
            {
                float t0 = HeroesFx.Now;
                Vector2 Way()
                {
                    float p = Mathf.Clamp01((HeroesFx.Now - t0) / fly); p = 0.35f * p + 0.65f * p * p; var to = this != null && rt != null ? At(Door[door]) : from;
                    var mid = Vector2.Lerp(from, to, 0.35f) + new Vector2(from.x >= to.x ? 150 : -90, 40); float v = 1 - p;
                    return v * v * from + 2 * v * p * mid + p * p * to;
                }
                ElementFx.Body(FxLayer.Travel, ElementFx.Fire, Way, size, fly);
                var art = FxArt.Pick("ember-coal-heavy");
                S.Sprite(FxLayer.Travel, art != null ? art : FxTex.Get(FxShape.Glow), from, Vector2.one * size, art != null ? Color.white : Heat, art != null && !FxArt.Additive("ember-coal-heavy") ? FxMat.Alpha() : FxMat.Add(1.2f), fly, (it, p) =>
                {
                    it.rt.anchoredPosition = Way(); it.rt.localRotation = Quaternion.Euler(0, 0, -500 * p);
                    it.rt.localScale = Vector3.one * Mathf.Lerp(0.6f, 1, Ease.OutCubic(p * 4)) * Mathf.Lerp(1, 0.62f, Ease.InQuad(p));
                }, 0, true);
                var wake = new FxBurst { rate = fast ? 45 : 80, duration = fly, trail = true, real = true, lifeMin = 0.25f, lifeMax = 0.5f, speedMin = 20, speedMax = 90, sizeMin = 14, sizeMax = 32, radius = 14, gravity = 260 }.Cols(Color.white, Heat).Art("ember-coal", 1.2f);
                Fx.Follow(Fx.Emit(FxLayer.Travel, from, ElementFx.Alive(wake)), Way);
                S.After(fly, () => Land(door), true);
            }, true);
        }

        void Land(int door)
        {
            coming = Mathf.Max(0, coming - 1); if (this == null || openAge >= 0 || leaveAge >= 0) return;
            flare[door] = 1; bump = 1; int n = door + 1; var at = At(Door[door]);
            // the door roars: a tongue of fire out of it, coals off its sill, and the kiln jumps. The third is the loudest
            Fx.Flip(FxLayer.BoardFx, "flip-fire-burst", at, 120 + 34 * n, ElementFx.Life(0.42f), null, 0, 1f, 0, true);
            if (!Calm)
            {
                var c = new FxBurst { count = ElementFx.Bits(6 + 4 * n), lifeMin = 0.35f, lifeMax = 0.7f, speedMin = 120, speedMax = 300 + 60 * n, sizeMin = 12, sizeMax = 26, angle = 90, arc = 200, gravity = 900, real = true }.Cols(Color.white, Heat).Art("ember-coal", 1.2f);
                Fx.Emit(FxLayer.BoardFx, at, c);
            }
            if (fx != null) { fx.FigureGlow(slot, Heat, 0.5f, p => 0.8f * Ease.Bump(p, 0.2f), 1f, false, true, 1.2f); fx.CardGlow(slot, 0.4f); }
            FxStage.I.Shake(n >= 3 ? 2 : 1, Vector2.down);
        }

        // ------------------------------------------------------------------ the end

        /// <summary>The crown jumps open for a moment and falls shut again.</summary>
        public void Puff() => puffAge = 0;

        /// <summary>The crown swings open: it crouches, stands wide open after <paramref name="wind"/> seconds and pours for <paramref name="pour"/>, then goes out and sinks.</summary>
        public void Open(int n, float wind, float pour)
        {
            openN = Mathf.Clamp(n, 0, 3); shown = openN; coming = 0; waiting.Clear(); openAge = 0; openWind = Mathf.Max(0.02f, wind); openPour = Mathf.Max(0.05f, pour);
            for (int i = 0; i < openN; i++) flare[i] = 1;
        }

        void Update()
        {
            float dt = FxClock.RealDt; if (rt == null || FxStage.I == null) return;
            age += dt; puffAge += dt; bump = Mathf.Max(0, bump - dt / 0.28f);
            var g = fx != null ? fx.G : null; Ramp r = null;
            if (g != null && g.ramps != null && !g.over) foreach (var x in g.ramps) if (x.Kind == "kiln" && x.H == hero) r = x;
            if (hero != null && hero.Slot >= 0 && hero.Slot < 5) slot = hero.Slot;
            if (openAge >= 0) { openAge += dt; if (openAge > openWind + openPour) leaveAge = Mathf.Max(0, leaveAge) + dt; }
            else if (leaveAge >= 0) leaveAge += dt;
            else if (r != null) { heldTo = HeroesFx.Now + 0.12f; left = r.Left; shown = Mathf.Clamp(r.N - coming, 0, 3); }
            else if (HeroesFx.Now > heldTo) { leaveAge = 0; if (!Calm) Smoke(4); }   // she fell, or the boss did: it goes cold
            if (waiting.Count > 0 && HeroesFx.Now - waiting[0].at > 0.25f) Fly(FightLayout.BoardMid);   // no blast came with it: from the middle of the board
            for (int i = 0; i < 3; i++)
            {
                bool on = i < shown && (leaveAge < 0 || openAge >= 0 && leaveAge < 0.07f * (3 - i));
                lit[i] = Mathf.MoveTowards(lit[i], on ? 1 : 0, dt / (on ? 0.07f : 0.2f)); flare[i] = Mathf.Max(0, flare[i] - dt / 0.5f);
            }
            if (leaveAge > 0.45f) { Destroy(gameObject); return; }
            Draw();
        }

        void Smoke(int n)
        {
            var b = Fx.Smoke(new Color(0.16f, 0.12f, 0.13f, 0.7f)); b.count = ElementFx.Bits(n); b.sizeMin = 60; b.sizeMax = 110; b.radius = 26; b.lifeMin = 0.6f; b.lifeMax = 1f; b.real = true;
            Fx.Emit(FxLayer.BoardFx, Mouth, b.Art("fx-smoke", 1f));
        }

        void Draw()
        {
            bool calm = Calm; float now = calm ? 0 : age, land = calm ? 1 : Mathf.Clamp01(age / dropFor);
            var at = HeroesFx.CardFeet(slot) + Foot; float sx = 1, sy = 1, x = 0, alpha = calm ? Mathf.Clamp01(age / 0.2f) : 1;
            // it drops in, lands heavy and settles; a door that catches makes it jump the same way
            float after = age - dropFor;
            if (!calm)
            {
                at.y += DropFrom * (1 - land * land);
                float q = land >= 1 && after < 0.3f ? Mathf.Sin(after / 0.3f * Mathf.PI * 2) * (1 - after / 0.3f) : bump > 0 ? 0.6f * Mathf.Sin((1 - bump) * Mathf.PI * 2) * bump : 0;
                sy -= 0.16f * q; sx += 0.10f * q;
            }
            // the pressure in it: it trembles with every door that burns, and more when it is about to go
            if (!calm && openAge < 0 && leaveAge < 0) x = Mathf.Sin(age * 71) * (0.55f * shown + (left <= 1 ? 0.9f : 0));
            int cell = 0; float mouth = 0;
            if (shown >= 3 && openAge < 0 && (calm || Mathf.Repeat(age, 0.62f) < 0.13f)) { cell = 1; mouth = 0.35f; }   // full: the crown lifts and drops like a boiling lid
            if (openAge < 0 && puffAge < 0.42f) { cell = puffAge > 0.05f && puffAge < 0.28f ? 2 : 1; mouth = 1 - Ease.InQuad(puffAge / 0.42f); }
            if (openAge >= 0)
            {
                float w = Mathf.Clamp01(openAge / openWind), o = openAge - openWind;
                if (o < 0) { cell = w > 0.55f ? 1 : 0; mouth = 0.5f * w; if (!calm) { sy -= 0.15f * Ease.OutCubic(w); sx += 0.10f * Ease.OutCubic(w); x = Mathf.Sin(age * 90) * (1 + 1.6f * openN) * w; } }
                else
                {
                    cell = o < 0.035f ? 2 : 3; mouth = Mathf.Lerp(0.65f, 1, openN / 3f) * (leaveAge > 0 ? 1 - Mathf.Clamp01(leaveAge / 0.18f) : 1);
                    if (!calm) { float k = Mathf.Exp(-o * 9) * Mathf.Cos(o * 30); sy += 0.13f * k; sx -= 0.07f * k; if (leaveAge < 0) x = Mathf.Sin(age * 90) * 0.9f * (1 + openN); }
                }
            }
            if (leaveAge > 0) { float q = Mathf.Clamp01((leaveAge - 0.12f) / 0.33f); alpha *= 1 - q * q; if (!calm) at.y -= 34 * q * q; }
            rt.anchoredPosition = at; rt.localScale = new Vector3(sx, sy, 1);
            body.rectTransform.anchoredPosition = fire.rectTransform.anchoredPosition = new Vector2(x, 0);
            body.Clear(); body.Add(cell, 1); body.color = new Color(1, 1, 1, alpha); body.Done();
            fire.Clear(); float sum = 0;
            for (int i = 0; i < 3; i++)
            {
                if (lit[i] <= 0) continue;
                float beat = calm ? 0.95f : 0.90f + 0.10f * Mathf.Sin(age * (9 + 2 * i) + i * 2); sum += lit[i];
                Loop(4 + 4 * i, now * 9 + i * 1.7f, lit[i] * beat); if (flare[i] > 0) fire.Add(4 + 4 * i, 0.55f * flare[i] * lit[i]);
            }
            if (mouth > 0) Loop(16, now * 14, mouth);
            fire.color = new Color(1, 1, 1, alpha); fire.Done();
            float hot = sum + mouth <= 0 ? 0 : 0.05f + 0.075f * sum + 0.12f * mouth + 0.10f * Mathf.Max(flare[0], Mathf.Max(flare[1], flare[2]));
            glow.color = Fx.Hdr(Heat, hot * alpha); shade.color = new Color(0.02f, 0.01f, 0.02f, 0.75f * alpha * land);
            Embers(alpha > 0.9f && leaveAge < 0 ? shown : 0);
        }

        /// <summary>Two frames of a four-frame light, crossed over.</summary>
        void Loop(int first, float f, float a) { int w = Mathf.FloorToInt(f); float m = f - w; fire.Add(first + w % 4, a * (1 - m)); fire.Add(first + (w + 1) % 4, a * m); }

        /// <summary>Sparks that rise off the crown, more with every door.</summary>
        void Embers(int n)
        {
            if (Calm) return;
            if (embers == null)
            {
                if (n <= 0) return;
                var b = new FxBurst { rate = 10, lifeMin = 0.6f, lifeMax = 1.1f, speedMin = 30, speedMax = 90, sizeMin = 9, sizeMax = 19, angle = 90, arc = 50, radius = 34, gravity = -150, noise = 30 }.Cols(Color.white, Heat).Art("ember-coal", 1.2f);
                embers = Fx.Attach(rt, new Vector2(Width * 0.5f, Height * 0.8f), b, FxStage.Order(FxLayer.BoardFx)); if (embers == null) return;
            }
            var em = embers.emission; em.rateOverTime = n * (fast ? 2.5f : 4.5f) * FxStage.I.feel.particleScale;
            if (FxStage.I.Frozen != embers.isPaused) { if (FxStage.I.Frozen) embers.Pause(); else embers.Play(); }
        }
    }

    /// <summary>Several cells of flip-kiln laid over each other in one draw call: the doors that burn, each with its own strength.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class KilnCells : MaskableGraphic
    {
        Texture tex; FlipSheet sheet; readonly List<(int cell, float a)> cells = new List<(int, float)>();
        public override Texture mainTexture => tex != null ? tex : base.mainTexture;
        public static KilnCells Make(RectTransform parent, bool light)
        {
            var go = new GameObject(light ? "Fire" : "Body", typeof(RectTransform), typeof(CanvasRenderer)); var r = (RectTransform)go.transform; r.SetParent(parent, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var k = go.AddComponent<KilnCells>(); k.raycastTarget = false; k.tex = FxArt.Tex("flip-kiln"); k.sheet = FxArt.Flip("flip-kiln"); k.material = light ? FxMat.Add(1f) : FxMat.Alpha();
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
