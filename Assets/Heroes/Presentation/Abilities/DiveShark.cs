using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Dive (Oska's piece). As she falls the water takes the shape of a shark (flip-oska-shark, made in Blender): it plunges down her
    /// column with her, a wake behind it, and shuts its jaws on each gem under her. The rules take the gems a third of a second
    /// after the fall (a blast, kind 7); the shark reads the time left from them, so the last bite meets the break. The gems come
    /// apart along a line of teeth. A gem beside her is taken by a smaller shark that leaps out of the splash at it.
    /// Reduced motion: the shark stands still over the gems and fades, the halves fade where they are.
    /// </summary>
    static class DiveShark
    {
        const string Sheet = "flip-oska-shark";
        const float Wide = 330, Nose = 0.115f;   // width of the picture on the board; how far up its cell the tip of the nose lies
        sealed class Bite { public int cell; public float turn; public bool gone, shut; public FxItem it; }
        static readonly List<Bite> bites = new List<Bite>();
        static bool Calm => FxStage.I != null && FxStage.I.feel != null && FxStage.I.feel.reducedMotion;
        static bool Shown(int j) => j >= 0 && j < FightLayout.Cells;

        /// <summary>The event comes with her last fall. False when the sheet is missing.</summary>
        public static bool Play(HeroesFx fx, Game g, GameEvent e)
        {
            var S = FxStage.I; int j = e.Int("j"); var cells = e.Ints("cells"); if (S == null || !Shown(j) || cells == null || !FxArt.Usable(Sheet)) return false;
            bites.RemoveAll(b => b.it == null || !b.it.Alive);
            var under = new List<int>(); foreach (int b in cells) if (Shown(b) && b % 5 == j % 5) under.Add(b);
            float land = Calm ? 0 : Mathf.Max(0.06f, fx.Board.LandIn(j));
            Down(S, g, j, Mathf.Clamp(e.Int("rows"), 1, 4), under, land);
            foreach (int b in cells) if (Shown(b) && b % 5 != j % 5) Side(S, g, j, b, land);
            if (Calm) return true;
            // it goes under in a splash, behind the last bite
            int low = under.Count > 0 ? under[under.Count - 1] : j; ElementFx.WaterAt(new[] { HeroesFx.Cell(low) + Vector2.down * 30 }, 180, null, false, Mathf.Max(land, Left(g)) + 0.05f, 1, FxLayer.BoardFx);
            S.After(land, () => S.Shake(2, Vector2.down), true);
            return true;
        }

        static float Left(Game g) => g.res != null ? (float)g.res.T : 0;

        // straight down through the gems under her; with none there it goes in where she lands
        static void Down(FxStage S, Game g, int j, int rows, List<int> under, float land)
        {
            var home = HeroesFx.Cell(j); float top = Mathf.Min(HeroesFx.Cell(j % 5).y, home.y + rows * FightLayout.RowStep) + 60, y1 = under.Count > 0 ? HeroesFx.Cell(under[0]).y : home.y, y2 = under.Count > 1 ? HeroesFx.Cell(under[1]).y : y1;
            float total = Mathf.Max(0.2f, Left(g)), broke = -1; bool first = under.Count < 2, calm = Calm; var mine = new List<Bite>(); foreach (int b in under) mine.Add(new Bite { cell = b, turn = Fx.Rand(-9, 9) });
            const float Out = 0.24f; float last = y2 - 74; Wake(home.x, top, () => nose, () => broke, calm); nose = top;
            var it0 = Fx.Flip(FxLayer.BoardFx, Sheet, new Vector2(home.x, calm ? y1 : top), Wide, 2.5f, null, 0, 1, 0, false, (it, f, _) =>
            {
                if (calm) { float c = Ease.Bump(Mathf.Clamp01(it.age / 0.75f), 0.25f); f.color = new Color(1, 1, 1, 0.85f * c); if (it.age > 0.75f) it.age = it.life; return; }
                if (broke < 0 && (it.age > 1.2f || (mine.Count > 0 ? mine[mine.Count - 1].gone : it.age >= land))) broke = it.age;
                float u = broke >= 0 ? 1 : under.Count == 0 ? it.age / land : 1 - Mathf.Clamp01(Left(g) / total); u = Mathf.Clamp01(u);
                float y = Mathf.Lerp(top, last, 0.75f * u + 0.25f * u * u), over = broke < 0 ? 0 : Mathf.Clamp01((it.age - broke) / Out);
                y -= 150 * Ease.OutQuad(over); nose = y; it.rt.anchoredPosition = new Vector2(home.x + 7 * Mathf.Sin(it.age * 26), y);
                // open on the way to a gem, shut on it: frames 0 to 5 are one bite, 6 to 11 the next
                float near = y1 - 74, fr = first ? Mathf.Lerp(0, 5, Ease.Win(-y, -top, -last)) : y > near ? Mathf.Lerp(0, 5, Ease.Win(-y, -top, -near)) : Mathf.Lerp(6, 11, Ease.Win(-y, -near, -last));
                f.Rate = 1; f.Show(broke < 0 ? Mathf.Min(fr, 10.99f) : under.Count < 2 ? 5 : 11);
                // it comes in under the upper edge of the board, so no tail lies over the heroes
                float tall = Wide / FxArt.Aspect(Sheet), seen = Mathf.Clamp01((HeroesFx.Cell(0).y + 104 - (y - Nose * tall)) / tall); f.Window = new Rect(0, 0, 1, seen);
                if (!first && y <= near) { first = mine[0].shut = true; Crunch(S, HeroesFx.Cell(under[0]), 1); }
                // it goes under: the picture sinks out of sight from the nose up, and thins
                f.color = new Color(1, 1, 1, Ease.Win(it.age, 0, 0.05f) * (1 - Ease.InQuad(over))); if (over > 0) it.rt.localScale = new Vector3(1 - 0.25f * over, 1 - 0.1f * over, 1);
                if (over >= 1) it.age = it.life;
            });
            if (it0 == null) return; it0.rt.pivot = new Vector2(0.5f, calm ? 0.45f : Nose); foreach (var m in mine) { m.it = it0; bites.Add(m); }
        }
        static float nose;

        // the wake down her column: a painted stream with its foam behind the shark, and drops thrown off it
        static void Wake(float x, float top, System.Func<float> at, System.Func<float> broke, bool calm)
        {
            var sp = FxArt.Pick("tide-stream"); if (sp == null || calm) return; float end = -1;
            var it0 = FxStage.I.Sprite(FxLayer.BoardFx, sp, new Vector2(x, top), new Vector2(1, 150), new Color(1, 1, 1, 0), FxMat.Alpha(), 2.5f, (it, p) =>
            {
                if (end < 0 && broke() >= 0) end = it.age; float off = end < 0 ? 0 : Mathf.Clamp01((it.age - end) / 0.22f), low = at() + 330, high = Mathf.Lerp(Mathf.Min(top + 70, HeroesFx.Cell(0).y + 100), low + 120, 0.75f * off), len = Mathf.Max(10, high - low);
                it.rt.sizeDelta = new Vector2(len, 150 * (1 + 0.25f * off)); it.rt.anchoredPosition = new Vector2(x, low + len / 2); it.img.color = new Color(1, 1, 1, 0.7f * Ease.Win(len, 60, 200) * (1 - off)); if (off >= 1) it.age = it.life;
            });
            it0.rt.localRotation = Quaternion.Euler(0, 0, -90);
            var b = Drops(26); b.count = 0; b.rate = ElementFx.Bits(60); b.duration = 0.45f; b.trail = true; b.angle = 90; b.arc = 120; b.speedMin = 120; b.speedMax = 420; Fx.Follow(Fx.Emit(FxLayer.BoardFx, new Vector2(x, top), b), () => new Vector2(x, at() + 160));
        }

        // out of the splash at a gem beside her
        static void Side(FxStage S, Game g, int j, int cell, float land)
        {
            Vector2 from = HeroesFx.Cell(j), to = HeroesFx.Cell(cell); int way = to.x > from.x ? 1 : -1; var m = new Bite { cell = cell, turn = 90 + Fx.Rand(-8, 8) }; bool calm = Calm; float total = -1, broke = -1;
            m.it = Fx.Flip(FxLayer.BoardFx, Sheet, calm ? to : from, Wide * 0.8f, 2.5f, null, way * 90, 1, calm ? 0 : land * 0.7f, false, (it, f, _) =>
            {
                if (calm) { float c = Ease.Bump(Mathf.Clamp01(it.age / 0.75f), 0.25f); f.color = new Color(1, 1, 1, 0.85f * c); if (it.age > 0.75f) it.age = it.life; return; }
                if (total < 0) total = Mathf.Max(0.1f, Left(g)); if (broke < 0 && (m.gone || it.age > 1.2f)) broke = it.age;
                float u = broke >= 0 ? 1 : 1 - Mathf.Clamp01(Left(g) / total), over = broke < 0 ? 0 : Mathf.Clamp01((it.age - broke) / 0.22f), e = Ease.InOutSine(u);
                // a low leap: up out of the water and down on the gem
                it.rt.anchoredPosition = Vector2.Lerp(from + Vector2.right * way * 20, to + Vector2.right * way * 70, e) + Vector2.up * (70 * Mathf.Sin(Mathf.PI * e) - 60 * over) + Vector2.right * way * 60 * over;
                it.rt.localRotation = Quaternion.Euler(0, 0, way * (90 + 34 * (0.5f - e) * 1.2f - 30 * over)); it.rt.localScale = Vector3.one * Mathf.Lerp(0.6f, 1, Ease.OutCubic(u * 2)); f.Rate = 1; f.Show(broke < 0 ? 5 * u : 5);
                f.color = new Color(1, 1, 1, Ease.Win(it.age, 0, 0.05f) * (1 - Ease.InQuad(over))); if (over >= 1) it.age = it.life;
            });
            if (m.it == null) return; m.it.rt.pivot = new Vector2(0.5f, calm ? 0.45f : Nose); bites.Add(m);
        }

        /// <summary>The rules take the gems: each comes apart where the teeth met. False when no shark is at them.</summary>
        public static bool Break(BoardFx b, GameEvent e)
        {
            var S = FxStage.I; var cells = e.Ints("cells"); var ks = e.Ints("ks"); if (S == null || cells == null) return false; bool any = false; int n = 0;
            for (int i = 0; i < cells.Count; i++)
            {
                int j = cells[i]; var m = bites.Find(x => x.cell == j && !x.gone); if (m == null) continue;
                any = true; m.gone = true; int c = Mathf.Clamp(ks != null && i < ks.Count ? ks[i] : 4, 0, 4); Halves(S, HeroesFx.Cell(j), c, m.turn); if (!Calm && !m.shut) Crunch(S, HeroesFx.Cell(j), 1.15f); n++;
            }
            if (!any) return false;
            for (int i = 0; i < cells.Count; i++) if (Shown(cells[i]) && b != null && !bites.Exists(x => x.cell == cells[i] && x.gone)) b.PopCell(cells[i], ks != null && i < ks.Count ? ks[i] : 4);
            if (!Calm) S.Shake(n > 1 ? 3 : 2, Vector2.down); bites.RemoveAll(x => x.gone); return true;
        }

        static FxBurst Drops(float size)
        {
            var b = new FxBurst { count = 9, lifeMin = 0.35f, lifeMax = 0.6f, speedMin = 260, speedMax = 640, sizeMin = size * 0.6f, sizeMax = size * 1.4f, angle = 90, arc = 220, gravity = 1700, additive = false, intensity = 1, shrink = true }; b.Art("tide-drop", 1, 1.8f); return b;
        }

        // the jaws meet: two rows of teeth of light snap together over the gem, chips and drops fly
        static void Crunch(FxStage S, Vector2 at, float size)
        {
            var it0 = S.Group(FxLayer.BoardFx, at, 0.2f); var m = ShieldMesh.Make(it0.rt, FxMat.Add(1.1f)); m.color = Color.white; float p = 0;
            m.build = vh =>
            {
                float gap = 46 * (1 - Ease.OutCubic(p / 0.35f)), a = 1 - Ease.InQuad(Ease.Win(p, 0.4f, 1)); var c = Fx.Hdr(new Color(0.75f, 0.97f, 1f), a);
                for (int row = -1; row <= 1; row += 2) for (int i = 0; i < 6; i++)
                {
                    float x = (i - 2.5f) * 30 * size + row * 7, bow = (1 - Mathf.Pow((i - 2.5f) / 3.2f, 2)) * 16, y = row * (gap - 5 + bow * 0.4f); int v = vh.currentVertCount; float h = (30 + bow) * size * (1 - 0.6f * Ease.Win(p, 0.5f, 1));
                    vh.AddVert(new Vector3(x - 13 * size, y + row * h), Fx.Hdr(new Color(0.2f, 0.7f, 1f), a * 0.2f), Vector4.zero); vh.AddVert(new Vector3(x + 13 * size, y + row * h), Fx.Hdr(new Color(0.2f, 0.7f, 1f), a * 0.2f), Vector4.zero); vh.AddVert(new Vector3(x, y - row * 4), c, Vector4.zero); vh.AddTriangle(v, v + 1, v + 2);
                }
            };
            it0.tick = (it, q) => { p = q; m.SetVerticesDirty(); };
            var d = Drops(26); d.count = ElementFx.Bits(9); Fx.Emit(FxLayer.BoardFx, at, d);
        }

        static void Halves(FxStage S, Vector2 at, int c, float turn)
        {
            var gem = BoardLook.Gem(c, 0); if (gem == null) return; bool calm = Calm; var rot = Quaternion.Euler(0, 0, turn); Vector2 off = rot * Vector2.up;
            var g = S.Group(FxLayer.BoardFx, at, ElementFx.Life(0.42f)); var parts = new ShieldMesh[2];
            for (int i = 0; i < 2; i++) { parts[i] = Half(g.rt, gem, 176, turn, i == 0 ? 1 : -1); parts[i].rectTransform.anchoredPosition = off * (i == 0 ? 7 : -7); }
            g.tick = (it, p) =>
            {
                for (int i = 0; i < 2; i++)
                {
                    float side = i == 0 ? 1 : -1, k = Ease.OutCubic(p); var rt = parts[i].rectTransform;
                    if (!calm) { rt.anchoredPosition = off * side * (10 + 30 * k) + Vector2.right * side * 46 * k + Vector2.down * 340 * p * p; rt.localRotation = Quaternion.Euler(0, 0, -side * 38 * k); rt.localScale = Vector3.one * (1 - 0.3f * p); }
                    parts[i].color = new Color(1, 1, 1, 1 - Ease.InQuad(Ease.Win(p, 0.4f, 1)));
                }
            };
        }

        /// <summary>One side of a gem bitten in two: its picture up to a line of teeth through the middle.</summary>
        static ShieldMesh Half(RectTransform parent, Sprite gem, float size, float turn, int side)
        {
            var m = ShieldMesh.Make(parent, FxMat.Alpha(), gem.texture); m.color = Color.white; var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(gem); var rot = Quaternion.Euler(0, 0, turn); float r = size / 2;
            m.build = vh =>
            {
                const int n = 12; float R = r * 1.42f;   // columns across the bite, in its own frame; what lies outside the picture is cut to its edge
                for (int i = 0; i <= n; i++)
                {
                    float x = Mathf.Lerp(-R, R, i / (float)n), tooth = (i % 2 == 0 ? -11 : 11) + 9 * (x * x) / (r * r); Vector2 a = Clip(rot * new Vector3(x, tooth), r), b = Clip(rot * new Vector3(x, side * R), r);
                    vh.AddVert(a, Color.white, Uv(uv, a, r)); vh.AddVert(b, Color.white, Uv(uv, b, r)); if (i == 0) continue; int v = i * 2; vh.AddTriangle(v - 2, v - 1, v + 1); vh.AddTriangle(v - 2, v + 1, v);
                }
            };
            return m;
        }
        static Vector2 Clip(Vector2 p, float r) => new Vector2(Mathf.Clamp(p.x, -r, r), Mathf.Clamp(p.y, -r, r));
        static Vector4 Uv(Vector4 uv, Vector2 p, float r) => new Vector4(Mathf.Lerp(uv.x, uv.z, p.x / (2 * r) + 0.5f), Mathf.Lerp(uv.y, uv.w, p.y / (2 * r) + 0.5f));
    }
}
