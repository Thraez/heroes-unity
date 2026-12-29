using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// wall (Thorne, Living Wall). The cast: his runes and the acorn light up, and at the release he throws a whole bark plate
    /// that bursts on the boss. At the hit a vine runs out along the ledge from him, and a root climbs every column to show
    /// where the shield will come from. The vine stays while the wall lives.
    /// Each match after that sends a root up from its lowest gem in the column, and where it reaches the hero a bark plate
    /// grows for each gem that counted, three at most (<see cref="BarkPlates"/>).
    /// Fast effects: the roots and plates are quicker and the chips fewer. Reduced motion: no roots and no throw; the vine and
    /// the plates fade in.
    /// </summary>
    public sealed class LivingWall : AbilityFx
    {
        public override string Kind => "wall";
        readonly Shield ward = new Shield();   // only its windup: the runes and the acorn

        static BandShotTuning.Shot Slab()
        {
            var t = Tuning<BandShotTuning>.I.moss;
            return new BandShotTuning.Shot { art = FxArt.Usable("bark-plate") ? "bark-plate" : "grove-ward-chip", width = 200, spin = 420, bow = 70, wake = 90, mark = t.mark, markTint = t.markTint, markWidth = t.markWidth };
        }
        public override void Begin(CineShot s) => ward.Begin(s);
        public override void Tick(CineShot s)
        {
            if (s.impacted || !s.At(0.62f, "release")) return;
            BandShot.ToBoss(s, Slab()); s.S.Shake(1, Vector2.up);
        }
        public override void Impact(CineShot s, GameEvent sp)
        {
            BandShot.Mark(s, Slab(), HeroHits.Looks.thorne); s.S.Shake(3, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.5f); AbilityNotes.Show(s, sp);
            if (!s.Calm) { BarkPlates.Burst(FxLayer.Impact, s.Boss, 250, s.Fast ? 0.4f : 0.55f, 0, true); Fx.Emit(FxLayer.Impact, s.Boss, BarkPlates.Chips(s.Fast ? 9 : 16, 620)); }
            // out from him, one column after the other
            for (int i = 0; i < 5; i++) if (KindsBKit.Standing(s.G, i)) BarkPlates.Root(i, 4, 0.12f + 0.07f * Mathf.Abs(i - s.slot), s.Fast ? 0.045f : 0.06f, 0.9f);
        }

        /// <summary>The rules shielded the heroes over a match: a root runs up each of those columns and the plates grow where it arrives.</summary>
        internal static void Grow(HeroesFx fx, GameEvent e)
        {
            var S = FxStage.I; var to = e.Ints("to"); if (S == null || fx == null || fx.G == null || to == null) return;
            bool fast = CutsceneDirector.FastMode, calm = S.feel != null && S.feel.reducedMotion;
            foreach (int slot in to)
            {
                if (slot < 0 || slot >= 5) continue;
                int low = -1; var gems = new List<Vector2>();
                foreach (int j in BarkPlates.lastMatch) if (j % 5 == slot) { low = Mathf.Max(low, j / 5); gems.Add(HeroesFx.Cell(j)); }
                float step = fast ? 0.035f : 0.05f, wait = low < 0 || calm ? 0 : 0.04f + step * (low + 0.6f);
                if (low >= 0 && !calm)
                {
                    BarkPlates.Root(slot, low, 0.04f, step, 1);
                    var chips = BarkPlates.Chips(fast ? 2 : 4, 330); chips.sizeMin *= 0.7f; chips.sizeMax *= 0.7f; S.After(0.04f, () => Fx.EmitAt(FxLayer.BoardFx, gems, chips), true);
                }
                BarkPlates.Expect(slot, wait);
                int at = slot; S.After(wait, () => fx.CardGlow(at, 0.5f), true);
                if (!FxArt.Usable("bark-plate")) BandShot.Burst(FxLayer.Impact, HeroesFx.Card(slot) + new Vector2(0, -50), "grove-bark-ridge", 0, 190, 0.9f, 0, 1f);
            }
        }
    }

    /// <summary>
    /// The bark plates that stand in front of a hero while it has shield from Gate Slam or Living Wall, drawn from the rules' state each
    /// frame (the "gate" and "wall" sources in Hero.ShSrc), so a spent, lost or cleared shield can never leave one behind. One plate is one
    /// matched gem's shield; when more is stored than three gems gave, the three plates share it. A plate that lost some shows
    /// its cracks, one with little left has holes, and one that is used up bursts. They stand low, from the ledge to the chest,
    /// under every face. A hit takes them when it lands on screen, not when the rules counted it.
    /// Also the vine along the ledge while the wall lives, the root up a column, and the big plate of Thorne's Bark.
    /// </summary>
    public static class BarkPlates
    {
        const string Still = "bark-plate", Sheet = "flip-bark-plate", Climb = "flip-bark-root";
        /// <summary>Frames of the sheet: it grows to <see cref="Whole"/> and bursts from the next one to the last.</summary>
        const int Whole = 9, Last = 23;
        /// <summary>Picture width against the plate's own width, and how far the still's middle lies over the plate's.</summary>
        const float StillWide = 1.12f, StillUp = 0.07f, SheetWide = 1.72f;
        /// <summary>Width of a plate, play pixels.</summary>
        const float Size = 134;
        // the middle one stands in front, the other two lean out behind it: place against the ledge under the hero, lean, size
        static readonly Vector2[] place = { new Vector2(0, 60), new Vector2(-62, 88), new Vector2(62, 88) };
        static readonly float[] lean = { 0, 13, -13 }, big = { 1, 0.92f, 0.92f };

        sealed class Plate
        {
            public RectTransform rt; public Image img, hot; public FxItem grow; public int stage = -1; public float jolt = 9, heat, shown;
        }
        sealed class Wall { public RectTransform root; public readonly Plate[] plates = new Plate[3]; public double val, unit; public float due; }
        static readonly Wall[] walls = new Wall[5];
        /// <summary>Cells of the last match: its shield event comes right after it and does not name them.</summary>
        internal static readonly List<int> lastMatch = new List<int>();

        static bool Calm => FxStage.I != null && FxStage.I.feel != null && FxStage.I.feel.reducedMotion;
        static readonly Color sap = new Color(0.62f, 1f, 0.2f), lit = new Color(1f, 0.9f, 0.6f);

        /// <summary>HeroesFx calls it for every match.</summary>
        public static void Match(IReadOnlyList<int> cells) { lastMatch.Clear(); if (cells != null) lastMatch.AddRange(cells); }

        /// <summary>New shield for this hero shows only <paramref name="wait"/> seconds from now, when its root is up.</summary>
        internal static void Expect(int slot, float wait) { var w = walls[slot] ?? (walls[slot] = new Wall()); w.due = Mathf.Max(w.due, HeroesFx.Now + wait); }

        /// <summary>How many plates stand in front of this hero now (tests).</summary>
        public static int Standing(int slot) { int n = 0; var w = walls[slot]; if (w != null) foreach (var p in w.plates) if (p != null && p.stage >= 0) n++; return n; }

        /// <summary>A new fight: everything goes at once.</summary>
        public static void Clear()
        {
            for (int s = 0; s < 5; s++) { if (walls[s] != null && walls[s].root != null) Object.Destroy(walls[s].root.gameObject); walls[s] = null; }
            if (vine != null) Object.Destroy(vine.gameObject); vine = null; reach = 0; lastMatch.Clear();
        }

        /// <summary>Every frame from HeroesFx, on real seconds.</summary>
        public static void Tick(HeroesFx fx, float dt)
        {
            var g = fx.G; if (g == null || g.team == null || fx.game == null || !FxArt.Usable(Still)) return;
            Ramp live = null; foreach (var r in g.ramps) if (r.Kind == "wall") live = r;
            Vine(fx, live, dt); double slam = 0; foreach (var h in g.team) if (h != null && h.Sp != null && h.Sp.Kind == "gate") slam = h.Sp.Pow;   // what one gem of a Gate Slam gives
            for (int s = 0; s < 5 && s < g.team.Length; s++)
            {
                double val = 0; if (g.team[s].Hp > 0) foreach (var src in g.team[s].ShSrc) if (src.Key == "wall" || src.Key == "gate") val += src.Val;
                var w = walls[s]; if (w == null) { if (val <= 0) continue; w = walls[s] = new Wall(); }
                if (val > w.val + 0.01 && HeroesFx.Now >= w.due)
                {
                    double per = live != null && live.Per > 0 ? live.Per : slam > 0 ? slam : w.unit > 0 ? w.unit : 12;
                    w.unit = System.Math.Max(per, val / 3); w.val = val; Show(fx, s, w, false);
                }
                else if (val < w.val - 0.01 && HeroesFx.Now >= fx.shown.heroHold[s]) { w.val = val; Show(fx, s, w, true); }
                Move(fx, s, w, dt);
            }
        }

        /// <summary>0 whole, 1 cracked, 2 nearly gone, -1 none.</summary>
        static int Stage(Wall w, int i) { double left = (w.val - i * w.unit) / w.unit; return left <= 0.01 ? -1 : left < 0.45 ? 2 : left < 0.97 ? 1 : 0; }

        static void Show(HeroesFx fx, int s, Wall w, bool hit)
        {
            var front = fx.game.HeroFront(s); if (front == null) return;
            if (w.root == null)
            {
                w.root = Node("BarkPlates", front); w.root.SetAsFirstSibling();   // under the bubbles
                foreach (int i in new[] { 1, 2, 0 })
                {
                    var p = w.plates[i] = new Plate { rt = Node("Plate" + i, w.root) };
                    p.img = Pic(p.rt, FxMat.Alpha()); p.hot = Pic(p.rt, FxMat.Add(1.1f)); p.rt.gameObject.SetActive(false);
                }
            }
            bool fast = CutsceneDirector.FastMode; int turn = 0; var feet = HeroesFx.CardFeet(s);
            for (int i = 2; i >= 0; i--)
            {
                var p = w.plates[i]; int now = Stage(w, i), was = p.stage; if (now == was) continue;
                p.stage = now; var at = feet + place[i];
                if (now < 0)
                {
                    // used up: it bursts where it stood
                    float d = 0.05f * turn++; bool gone = false; if (p.grow != null && p.grow.Alive) p.grow.life = 0; p.grow = null;
                    if (!Calm) { gone = Over(Burst(FxLayer.Numbers, at, Size * big[i], fast ? 0.42f : 0.6f, d, true, lean[i], i == 2)) != null; Fx.Emit(FxLayer.Impact, at, Chips(fast ? 4 : 7, 420)); }
                    p.shown = gone ? 0 : p.shown; if (gone) p.rt.gameObject.SetActive(false);
                    continue;
                }
                p.img.sprite = p.hot.sprite = FxArt.Get(Still, now); p.rt.gameObject.SetActive(true); p.heat = hit ? 0.55f : 1;
                if (was < 0) Rise(p, i, fast ? 0.2f : 0.3f, Calm ? 0 : 0.05f * (2 - i));
                else p.jolt = 0;
                if (hit && !Calm) Fx.Emit(FxLayer.Impact, at, Chips(fast ? 3 : 6, 380));
            }
            if (!hit) fx.Nudge(s, new Vector2(0, -5), 0.16f);
        }

        /// <summary>The splinters come up and lock into the plate; the still takes over from the last frame of it.</summary>
        static void Rise(Plate p, int i, float time, float delay)
        {
            p.shown = 0; p.jolt = 9;
            var it = Calm ? null : Fx.Flip(FxLayer.Impact, Sheet, Vector2.zero, Size * SheetWide, time + 0.02f, null, 0, 1f, delay, true, (x, g, q) => g.Show(Mathf.Min(Whole, q * (Whole + 0.8f)) / g.Rate));
            p.grow = it; if (it == null) return;
            it.rt.SetParent(p.rt, false); it.rt.anchorMin = it.rt.anchorMax = new Vector2(0.5f, 0.5f); it.rt.anchoredPosition = Vector2.zero;
            it.done += _ => { if (p.grow == it) { p.grow = null; p.shown = 1; p.heat = 1; } };
        }

        static void Move(HeroesFx fx, int s, Wall w, float dt)
        {
            if (w.root == null) return;
            bool calm = Calm; var off = calm ? Vector2.zero : fx.CardOffset(s); var foot = HeroesFx.CardFeet(s) - HeroesFx.Card(s);
            for (int i = 0; i < 3; i++)
            {
                var p = w.plates[i]; if (!p.rt.gameObject.activeSelf) continue;
                p.jolt += dt; p.heat = Mathf.MoveTowards(p.heat, 0, dt / 0.35f);
                bool growing = p.grow != null && p.grow.Alive; float want = p.stage < 0 || growing ? 0 : 1;
                p.shown = growing ? 0 : calm || p.stage < 0 ? Mathf.MoveTowards(p.shown, want, dt / 0.25f) : 1;
                if (p.stage < 0 && p.shown <= 0) { p.rt.gameObject.SetActive(false); continue; }
                float kick = calm || p.jolt > 0.35f ? 0 : Mathf.Sin(p.jolt * 60) * (1 - p.jolt / 0.35f), sway = calm ? 0 : Mathf.Sin(HeroesFx.Now * 1.7f + s * 1.3f + i * 0.8f);
                float side = i == 2 ? -1 : 1, size = big[i] * (1 + 0.05f * Mathf.Abs(kick) + 0.05f * p.heat * (calm ? 0 : 1));
                p.rt.anchoredPosition = foot + place[i] + off * 0.6f + new Vector2(5 * kick, 1.2f * sway);
                p.rt.localRotation = Quaternion.Euler(0, 0, lean[i] + 3 * kick + 0.5f * sway); p.rt.localScale = new Vector3(size * side, size, 1);
                float dry = p.stage == 2 ? 0.74f : p.stage == 1 ? 0.9f : 1; p.img.color = new Color(dry, dry, dry, p.shown);   // a spent plate dries out
                // a whole one keeps a little light of its own, or its moss is lost against the figures; a new or struck one flares
                p.hot.color = Fx.Hdr(Color.Lerp(lit, sap, p.heat), (0.26f * (p.stage == 0 ? 1 : p.stage == 1 ? 0.6f : 0.25f) + 0.5f * p.heat) * p.shown);
            }
        }

        static RectTransform Node(string name, RectTransform parent)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = Vector2.zero; rt.anchoredPosition = Vector2.zero; return rt;
        }

        static Image Pic(RectTransform parent, Material mat)
        {
            var rt = Node("Pic", parent); var img = rt.gameObject.AddComponent<Image>(); img.material = mat; img.raycastTarget = false; img.color = new Color(1, 1, 1, 0);
            rt.sizeDelta = new Vector2(Size * StillWide, Size * StillWide / FxArt.Aspect(Still)); rt.anchoredPosition = new Vector2(0, Size * StillUp); return img;
        }

        // ---- one-shots ----

        /// <summary>A plate of <paramref name="size"/> bursts at a point. Null without the sheet.</summary>
        internal static FxItem Burst(FxLayer layer, Vector2 at, float size, float life, float delay, bool real, float turn = 0, bool flip = false)
        {
            var it = Fx.Flip(layer, Sheet, at, size * SheetWide, life, null, turn, 1f, delay, real, (x, g, p) => { g.Show((Whole + 1 + p * (Last - Whole - 1)) / g.Rate); });
            if (it != null && flip) it.rt.localScale = new Vector3(-1, 1, 1);
            return it;
        }

        /// <summary>Lays a picture over the dust and debris of the boss's hit but under every number: it goes to the bottom of the numbers' layer.</summary>
        static FxItem Over(FxItem it) { if (it != null) it.rt.SetAsFirstSibling(); return it; }

        /// <summary>Splinters of bark, thrown up and falling.</summary>
        internal static FxBurst Chips(int n, float speed)
        {
            var b = Fx.Shards(Color.white, Color.white).Count(n); b.additive = false; b.shrink = false; b.gravity = 1500; b.speedMin = speed * 0.35f; b.speedMax = speed; b.angle = 90; b.arc = 200;
            b.sizeMin = 30; b.sizeMax = 62; b.lifeMin = 0.35f; b.lifeMax = 0.65f; b.radius = 34; b.real = true;
            return b.Art("grove-ward-chip", 1f, 1f);
        }

        /// <summary>
        /// A root climbs column <paramref name="col"/> from row <paramref name="low"/> to the ledge, <paramref name="step"/> seconds a cell. The
        /// sheet is one cell of it: a cell starts when the wave has crossed the one below, five of its sixteen frames.
        /// </summary>
        internal static void Root(int col, int low, float delay, float step, float alpha)
        {
            if (Calm) return;
            for (int r = low, n = 0; r >= 0; r--, n++)
            {
                var it = Fx.Flip(FxLayer.BoardFx, Climb, HeroesFx.Cell(r * 5 + col), 104, step * 16 / 5f, new Color(1, 1, 1, alpha), 0, 1.15f, delay + step * n, true);
                if (it == null) return;
                it.rt.sizeDelta = new Vector2(112, 201);   // a hair over the cell, so no line shows between two
            }
        }

        // ---- the vine along the ledge ----

        static RectTransform vine; static readonly List<Image> links = new List<Image>(); static float reach, from;
        const float Link = 330, Thin = 74;

        /// <summary>It runs out from Thorne both ways when the wall starts, and draws back to him when the last move is spent.</summary>
        static void Vine(HeroesFx fx, Ramp live, float dt)
        {
            if (live == null && reach <= 0) { if (vine != null && vine.gameObject.activeSelf) vine.gameObject.SetActive(false); return; }
            if (vine == null)
            {
                var play = fx.game.HeroFront(0); if (play == null || !FxArt.Usable("grove-vine")) return;
                vine = Node("BarkVine", (RectTransform)play.parent); vine.anchorMin = vine.anchorMax = Vector2.zero; vine.SetSiblingIndex(play.GetSiblingIndex()); links.Clear();
                for (int i = 0; i < 8; i++)
                {
                    var img = Pic(vine, FxMat.Alpha()); img.sprite = FxArt.Get("grove-vine"); img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Horizontal; img.fillOrigin = 0;
                    img.rectTransform.sizeDelta = new Vector2(Link, Thin); links.Add(img);
                }
            }
            if (live != null) from = HeroesFx.Card(live.H.Slot).x;
            vine.gameObject.SetActive(true); vine.anchoredPosition = new Vector2(from, HeroesFx.CardFeet(0).y + 4);
            bool calm = Calm; reach = calm ? (live != null ? 1000 : 0) : Mathf.MoveTowards(reach, live != null ? 1000 : 0, dt * (live != null ? 2200 : 2800));
            for (int i = 0; i < links.Count; i++)
            {
                int side = i % 2 == 0 ? 1 : -1, k = i / 2; var img = links[i]; var rt = img.rectTransform;
                rt.localScale = new Vector3(side, 1, 1); rt.anchoredPosition = new Vector2(side * (k + 0.5f) * Link, 0);
                img.fillAmount = Mathf.Clamp01(reach / Link - k); img.color = new Color(0.86f, 0.86f, 0.86f, 1);
            }
        }

        // ---- Bark, Thorne's piece ----

        /// <summary>
        /// Bark halved a hit on this hero: a root runs up from his piece, one big plate locks in front of the hero just before the
        /// hit lands, takes it with a flare, and bursts. <paramref name="cell"/> is his piece, or -1.
        /// </summary>
        public static void Guard(HeroesFx fx, int slot, int cell, float land)
        {
            var S = FxStage.I; if (S == null || !FxArt.Usable(Still)) return;
            bool calm = Calm, fast = CutsceneDirector.FastMode; const float size = 168; var at = HeroesFx.CardFeet(slot) + new Vector2(0, 84);
            float up = Mathf.Min(0.16f, land), hold = fast ? 0.14f : 0.26f; land = Mathf.Max(land, 0.02f);
            if (cell >= 0 && cell % 5 == slot) Root(slot, cell / 5, 0, Mathf.Clamp(land / (cell / 5 + 1.5f), 0.02f, 0.05f), 1);
            float start = land - up;
            if (up > 0.03f && !calm) Over(Fx.Flip(FxLayer.Numbers, Sheet, at, size * SheetWide, up, null, 0, 1f, start, true, (x, g, q) => g.Show(Mathf.Min(Whole, q * (Whole + 0.5f)) / g.Rate)));
            var box = new Vector2(size * StillWide, size * StillWide / FxArt.Aspect(Still)); var mid = at + new Vector2(0, size * StillUp);
            float life = calm ? land + 0.9f : hold, when = calm ? 0 : land;   // Reduced motion: it stands from now until well after the hit, and only fades
            Over(S.Sprite(FxLayer.Numbers, FxArt.Get(Still, 0), mid, box, Fx.Hdr(sap, 0), FxMat.Add(1.2f), calm ? 0.7f : life + 0.1f, (it, p) =>
            {
                it.rt.localScale = Vector3.one * (calm ? 1 : 1 + 0.35f * Ease.OutCubic(p)); it.img.color = Fx.Hdr(sap, 0.75f * (calm ? Ease.Bump(p, 0.3f) : 1 - Ease.OutQuad(p)));
            }, land, true));
            Over(S.Sprite(FxLayer.Numbers, FxArt.Get(Still, calm ? 0 : 1), mid, box, Color.white, FxMat.Alpha(), life, (it, p) =>
            {
                it.rt.localScale = Vector3.one * (calm ? 1 : 1 + 0.16f * (1 - Ease.OutCubic(Mathf.Min(1, p * 1.6f)))); it.rt.anchoredPosition = mid + (calm ? Vector2.zero : new Vector2(0, -10 * Ease.Bump(p, 0.2f)));
                it.img.color = new Color(1, 1, 1, calm ? Ease.Win(p, 0, 0.12f) * (1 - Ease.InQuad(Ease.Win(p, 0.65f, 1))) : 1);
            }, when, true));
            if (calm) return;
            Over(Burst(FxLayer.Numbers, at, size, fast ? 0.42f : 0.6f, land + hold, true));
            S.After(land, () => Fx.Emit(FxLayer.Impact, at, Chips(fast ? 6 : 12, 560)), true);
        }
    }
}
