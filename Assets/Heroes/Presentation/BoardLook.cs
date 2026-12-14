using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The board's look: match pops by size and chain, blast kinds, spell, frost crystals and the gem sprites. BoardFx
    /// and HeroesGame call these hooks; the Basic versions in BoardFx are the plain fallback.
    /// Match, clear and gravity happen in one rules step, so every pop is spawned at the event's cells in the event's
    /// colours, never read back from the board. Cell pops stay under about 0.18 s of stagger because new gems land
    /// 0.12 to 0.27 s after a clear.
    /// </summary>
    public static class BoardLook
    {
        const float Sweep = 4400f;          // px/s a blast wave travels; 800 px of board in 0.18 s
        const float MaxStagger = 0.18f;
        static readonly Vector2 GemSize = new Vector2(176, 176);
        // board edges in play px (cells 140..940 x 700..1500, 200 px each)
        const float BoardL = 40, BoardR = 1040, BoardB = 600, BoardT = 1600;

        // ================================================================== match

        public static void Match(BoardFx b, GameEvent e)
        {
            var fx = b.Host; var S = fx != null ? fx.S : null; var cells = e.Ints("cells");
            if (S == null || cells == null || cells.Count == 0) { b.MatchBasic(e); return; }
            int c = Mathf.Clamp(e.Int("c"), 0, 4), n = Mathf.Max(cells.Count, e.Int("n")), chain = Mathf.Max(1, e.Int("chain")), slot = e.Int("slot");
            bool alive = !e.Has("alive") || e.Bool("alive");
            float heat = Mathf.Clamp01((chain - 1) / 4f);                 // chain 1 = 0, chain 5+ = 1
            var core = HeroesPalette.Core(c); var glow = HeroesPalette.Glow(c);
            var hot = Color.Lerp(glow, Color.white, 0.55f * heat);
            var mid = Centroid(cells);

            for (int i = 0; i < cells.Count; i++)
            {
                float d = Vector2.Distance(HeroesFx.Cell(cells[i]), mid) / 200f * 0.014f;
                Pop(S, cells[i], c, d, heat, n >= 5 ? 8 : 6, 0.32f + 0.05f * Mathf.Min(n - 3, 3));
                if (n == 3) Fx.Ring(FxLayer.BoardFx, HeroesFx.Cell(cells[i]), hot, 40, 118, 0.2f, 2f + heat, true, d);
            }

            if (n == 4)
            {
                Fx.Ring(FxLayer.BoardFx, mid, glow, 60, 310, 0.34f, 2.5f + heat);
                Fx.Ring(FxLayer.BoardFx, mid, Color.white, 40, 220, 0.22f, 2.5f, true);
                Fx.Glow(FxLayer.BoardFx, mid, core, 440, 0.24f, 2.4f);
                var burst = Fx.Sparks(glow, core).Count(26); burst.radius = 70; burst.speedMin = 600; burst.speedMax = 1300; burst.sizeMin = 10; burst.sizeMax = 20; burst.lifeMin = 0.3f; burst.lifeMax = 0.6f; burst.gravity = 900;
                Fx.Emit(FxLayer.BoardFx, mid, burst);
            }
            else if (n >= 5)
            {
                Fx.Glow(FxLayer.BoardFx, mid, Color.white, 560, 0.26f, 4f, 0, 0.1f);
                Fx.Glow(FxLayer.BoardFx, mid, glow, 760, 0.36f, 2.4f, 0, 0.15f);
                Flare(S, mid, Color.Lerp(Color.white, glow, 0.25f), 760, 0.3f, 3.5f);
                Fx.Ring(FxLayer.BoardFx, mid, glow, 80, 430, 0.4f, 3f);
                Fx.Ring(FxLayer.BoardFx, mid, Color.white, 40, 340, 0.28f, 3.5f, true);
                var burst = Fx.Sparks(Color.white, glow).Count(40); burst.radius = 90; burst.speedMin = 700; burst.speedMax = 1600; burst.lifeMin = 0.35f; burst.lifeMax = 0.7f;
                Fx.Emit(FxLayer.BoardFx, mid, burst);
                S.Shake(1); S.HitStop(1); S.PostPulse(0.2f);
            }

            if (chain >= 3) S.HitStop(1);
            if (chain >= 2)
            {
                // cascade: a ring per step and a streak toward the colour's hero; brighter and longer as the chain climbs
                Fx.Ring(FxLayer.BoardFx, mid, hot, 50, 180 + 30 * Mathf.Min(chain, 6), 0.3f, 2.2f + 0.8f * heat, true, 0.03f);
                if (alive && slot >= 0 && slot < 5)
                {
                    Streak(S, mid, HeroesFx.Card(slot), hot, Mathf.Min(chain, 6), heat);
                    fx.CardGlow(slot, 0.2f + 0.06f * Mathf.Min(chain, 6));
                }
            }
        }

        /// <summary>
        /// One cleared gem: a copy of its sprite swells and fades while a lit silhouette of it flashes over the top, a
        /// soft core glow and a few sparks. <paramref name="heat"/> 0..1 whitens the flash (chain escalation).
        /// </summary>
        static void Pop(FxStage S, int j, int c, float delay, float heat, int sparks, float swell = 0.35f, Color? tint = null)
        {
            if (j < 0 || j >= 25 || c < 0 || c > 4) return;
            var at = HeroesFx.Cell(j); var sp = Gem(c, 0);
            // the board cleared the gem already: hold a still copy until the wave reaches it
            if (delay > 0.03f) S.Sprite(FxLayer.BoardFx, sp, at, GemSize, Color.white, FxMat.Alpha(1f), delay); var core = HeroesPalette.Core(c); var glow = HeroesPalette.Glow(c);
            var flash = tint ?? Color.Lerp(glow, Color.white, 0.25f + 0.6f * heat);
            S.Sprite(FxLayer.BoardFx, sp, at, GemSize, Color.white, FxMat.Alpha(1f), 0.2f, (it, p) =>
            {
                it.rt.localScale = Vector3.one * (1 + swell * Ease.OutCubic(p));
                it.img.color = new Color(1, 1, 1, 1 - Ease.InQuad(p));
            }, delay);
            S.Sprite(FxLayer.BoardFx, sp, at, GemSize, Fx.Hdr(flash, 0), FxMat.Silhouette(2f + heat, true), 0.17f, (it, p) =>
            {
                it.rt.localScale = Vector3.one * (1 + swell * 1.25f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(flash, 0.9f * Ease.Bump(p, 0.2f));
            }, delay);
            Fx.Glow(FxLayer.BoardFx, at, glow, 210 + 40 * heat, 0.2f, 2f + 0.6f * heat, delay);
            if (sparks > 0)
            {
                var bu = Fx.Sparks(glow, core).Count(sparks); bu.speedMin = 250; bu.speedMax = 760; bu.sizeMin = 8; bu.sizeMax = 16; bu.gravity = 1200; bu.lifeMin = 0.3f; bu.lifeMax = 0.55f;
                if (delay <= 0) Fx.Emit(FxLayer.BoardFx, at, bu); else S.After(delay, () => Fx.Emit(FxLayer.BoardFx, at, bu));
            }
        }

        /// <summary>A comet streak from <paramref name="from"/> heading toward <paramref name="target"/>; it travels a short way and fades.</summary>
        static void Streak(FxStage S, Vector2 from, Vector2 target, Color col, int chain, float heat)
        {
            var dir = target - from; if (dir.sqrMagnitude < 1) return; dir.Normalize();
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 180;   // the texture's fat root leads
            float travel = Mathf.Min(520, 220 + 50 * chain), len = 150 + 50 * chain;
            var tex = FxTex.Get(FxShape.Streak);
            for (int layer = 0; layer < 2; layer++)
            {
                bool coreLine = layer == 1;
                var it0 = S.Sprite(FxLayer.Travel, tex, from, new Vector2(len, 44), Fx.Hdr(col, 0), FxMat.Add(coreLine ? 3.5f : 2.2f + heat), 0.28f, (it, p) =>
                {
                    it.rt.anchoredPosition = from + dir * travel * Ease.OutCubic(p);
                    it.rt.sizeDelta = new Vector2(len * (0.35f + 0.65f * Ease.Bump(p, 0.35f)), (coreLine ? 16 : 46) * (1 - 0.5f * p));
                    it.img.color = Fx.Hdr(coreLine ? Color.white : col, 1 - Ease.InQuad(p));
                }, 0.02f);
                it0.rt.pivot = new Vector2(0, 0.5f); it0.rt.localRotation = Quaternion.Euler(0, 0, ang);
            }
        }

        /// <summary>A four-point star flare that turns a little and fades.</summary>
        static void Flare(FxStage S, Vector2 at, Color col, float size, float life, float intensity, float delay = 0, bool real = false)
        {
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Star), at, Vector2.one * size, Fx.Hdr(col, 0), FxMat.Add(intensity), life, (it, p) =>
            {
                it.rt.localRotation = Quaternion.Euler(0, 0, 20 * p);
                it.rt.sizeDelta = Vector2.one * size * (0.6f + 0.5f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(col, Ease.Bump(p, 0.12f));
            }, delay, real);
        }

        // ================================================================== blast

        /// <summary>
        /// Rules kinds: 1 the row plus the column through <c>at</c> (blast gem), 2 every gem of colour <c>k</c> (prism),
        /// 3 a cross three rows and three columns wide (blast + blast), 4 the whole board (prism + prism). The origin gem
        /// is already gone, so it gets its own flash.
        /// </summary>
        public static void Blast(BoardFx b, GameEvent e)
        {
            var fx = b.Host; var S = fx != null ? fx.S : null;
            int at = e.Int("at"), kind = e.Int("kind"), k = Mathf.Clamp(e.Int("k"), 0, 4);
            if (S == null || at < 0 || at >= 25 || kind < 1 || kind > 4) { b.BlastBasic(e); return; }
            var cells = e.Ints("cells"); var ks = e.Ints("ks");
            var p = HeroesFx.Cell(at);
            var fire = new Color(1f, 0.62f, 0.3f); var kg = HeroesPalette.Glow(k);
            int count = cells != null ? cells.Count : 0;

            switch (kind)
            {
                case 1:
                    {
                        var col = Color.Lerp(fire, kg, 0.35f);
                        Fx.Glow(FxLayer.BoardFx, p, Color.white, 360, 0.2f, 3.5f, 0, 0.1f);
                        Fx.Ring(FxLayer.BoardFx, p, col, 40, 200, 0.26f, 3f);
                        for (int a = 0; a < 4; a++) Beam(S, p, a * 90, EdgeDist(p, a), col, 74);
                        S.Shake(2); S.HitStop(1);
                        Stamp(fx, p, "Blast!", col);
                        break;
                    }
                case 3:
                    {
                        var col = Color.Lerp(fire, Color.white, 0.2f);
                        Fx.Glow(FxLayer.BoardFx, p, Color.white, 720, 0.28f, 4f, 0, 0.1f);
                        Flare(S, p, new Color(1f, 0.9f, 0.7f), 1100, 0.34f, 3.5f);
                        Fx.Ring(FxLayer.BoardFx, p, col, 60, 560, 0.42f, 3f);
                        Band(S, new Vector2((BoardL + BoardR) / 2, p.y), new Vector2(BoardR - BoardL + 80, 620), true, col);
                        Band(S, new Vector2(p.x, (BoardB + BoardT) / 2), new Vector2(620, BoardT - BoardB + 80), false, col);
                        for (int a = 0; a < 4; a++) Beam(S, p, a * 90, EdgeDist(p, a), Color.Lerp(col, Color.white, 0.3f), 120);
                        S.Shake(4); S.HitStop(2); S.PostPulse(0.35f);
                        Frame(fx, p, col, 1);
                        Stamp(fx, p, "Wide blast!", col);
                        break;
                    }
                case 2:
                    {
                        // prism: a white-rainbow burst at the prism, then a quick ray to each gem of colour k
                        Fx.Glow(FxLayer.BoardFx, p, Color.white, 420, 0.3f, 3.5f, 0, 0.12f);
                        for (int r = 0; r < 3; r++) Fx.Ring(FxLayer.BoardFx, p, Color.HSVToRGB(r / 3f, 0.45f, 1f), 40, 200 + 70 * r, 0.32f, 2.6f, true, r * 0.04f);
                        Flare(S, p, Color.white, 520, 0.3f, 3.5f);
                        for (int i = 0; i < count; i++)
                        {
                            int j = cells[i]; var to = HeroesFx.Cell(j);
                            float t = Mathf.Min(MaxStagger, 0.05f + Vector2.Distance(to, p) / 5600f);
                            var hue = Color.HSVToRGB(Mathf.Repeat(i / (float)Mathf.Max(1, count) + 0.05f, 1), 0.4f, 1f);
                            Fx.Bolt(FxLayer.Travel, p, to, Color.Lerp(hue, kg, 0.3f), t, 42, 0, null, FxShape.Star, 3f, 5, 0, false);
                        }
                        S.Shake(3); S.HitStop(2);
                        Stamp(fx, p, "Prism!", kg);
                        break;
                    }
                case 4:
                    {
                        // both prisms: the whole board goes white from the centre out in a rainbow wave
                        Fx.Glow(FxLayer.BoardFx, new Vector2((BoardL + BoardR) / 2, (BoardB + BoardT) / 2), Color.white, 1500, 0.3f, 1.6f, 0, 0.1f);
                        Fx.Glow(FxLayer.BoardFx, p, Color.white, 900, 0.32f, 4f, 0, 0.1f);
                        Flare(S, p, Color.white, 1300, 0.4f, 3.5f);
                        Fx.Ring(FxLayer.BoardFx, p, Color.white, 80, 1300, 0.5f, 3f);
                        for (int r = 0; r < 3; r++) Fx.Ring(FxLayer.BoardFx, p, Color.HSVToRGB(r / 3f + 0.1f, 0.5f, 1f), 60, 900 + 150 * r, 0.45f, 2.4f, true, 0.03f + r * 0.04f);
                        var burst = Fx.Glints(Color.white, new Color(0.85f, 0.9f, 1f)).Count(14); burst.radius = 300; burst.speedMax = 260;
                        Fx.Emit(FxLayer.BoardFx, p, burst);
                        S.Shake(5); S.HitStop(4); S.PostPulse(0.6f);
                        Frame(fx, p, Color.white, 2);
                        Stamp(fx, p, "Board clear!", Color.white);
                        break;
                    }
            }

            // cell pops, staggered by distance from the origin; sparks on every other cell to stay inside the system budget
            for (int i = 0; i < count; i++)
            {
                int j = cells[i]; int kc = ks != null && i < ks.Count ? ks[i] : k;
                var cp = HeroesFx.Cell(j); float dist = Vector2.Distance(cp, p);
                float delay = kind == 2 ? Mathf.Min(MaxStagger, 0.05f + dist / 5600f) : Mathf.Min(MaxStagger, dist / Sweep);
                Color? tint = null;
                if (kind == 4) tint = Color.HSVToRGB(Mathf.Repeat(dist / 1100f, 1), 0.35f, 1f);
                else if (kind == 2) tint = Color.white;
                int sparks = kind == 4 ? 0 : (i & 1) == 0 ? 6 : 0;
                Pop(S, j, kc, delay, 0.5f, sparks, 0.4f, tint);
            }
        }

        /// <summary>An impact frame for a heavy blast (HTML fxImpactFrame n 1 or 2), stroked in the blast colour.</summary>
        static void Frame(HeroesFx fx, Vector2 p, Color stroke, int frames)
        {
            Fx.ImpactFrame(new Color(0.16f, 0.06f, 0.03f), p, stroke, fx.Boss.View != null ? fx.Boss.View.Targets : null, frames);
        }

        /// <summary>The blast's name stamped over its origin (HTML text "Blast!", "Wide blast!", "Prism!", "Board clear!").</summary>
        static void Stamp(HeroesFx fx, Vector2 p, string text, Color edge)
        {
            fx.Numbers.Stamp(text, p + new Vector2(0, 70), Color.white, text == "Board clear!" ? 64 : 48, 0.9f, Color.Lerp(edge, Color.black, 0.45f));
        }

        /// <summary>Distance from p to the board edge in direction a*90 degrees (0 right, 1 up, 2 left, 3 down).</summary>
        static float EdgeDist(Vector2 p, int a) => a == 0 ? BoardR - p.x : a == 1 ? BoardT - p.y : a == 2 ? p.x - BoardL : p.y - BoardB;

        /// <summary>A tapered beam from p out to the board edge: the tip runs out at the sweep speed with a glint on it, then the beam thins and fades.</summary>
        static void Beam(FxStage S, Vector2 p, float angDeg, float len, Color col, float width)
        {
            if (len < 20) return;
            var dir = new Vector2(Mathf.Cos(angDeg * Mathf.Deg2Rad), Mathf.Sin(angDeg * Mathf.Deg2Rad));
            float run = len / Sweep, life = run + 0.2f;
            var tex = FxTex.Get(FxShape.Streak);
            for (int layer = 0; layer < 2; layer++)
            {
                bool coreLine = layer == 1;
                var b = S.Sprite(FxLayer.BoardFx, tex, p, new Vector2(1, width), Fx.Hdr(col, 0), FxMat.Add(coreLine ? 3.5f : 2.4f), life, (it, t) =>
                {
                    float g = Mathf.Clamp01(it.age / run), fade = Ease.Win(it.age, run * 0.6f, life);
                    it.rt.sizeDelta = new Vector2(Mathf.Max(1, (len + 60) * g), (coreLine ? width * 0.32f : width) * (1 - 0.7f * fade));
                    it.img.color = Fx.Hdr(coreLine ? Color.white : col, 1 - fade);
                });
                b.rt.pivot = new Vector2(0, 0.5f); b.rt.localRotation = Quaternion.Euler(0, 0, angDeg);
            }
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Star), p, Vector2.one * 150, Fx.Hdr(Color.white, 0), FxMat.Add(3.5f), run + 0.06f, (it, t) =>
            {
                float g = Mathf.Clamp01(it.age / run);
                it.rt.anchoredPosition = p + dir * len * g;
                it.img.color = Fx.Hdr(Color.Lerp(Color.white, col, 0.3f), 1 - Ease.Win(it.age, run, run + 0.06f));
            });
        }

        /// <summary>A soft wide band across the board (the wide cross), opening along its long axis.</summary>
        static void Band(FxStage S, Vector2 centre, Vector2 size, bool horizontal, Color col)
        {
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), centre, size, Fx.Hdr(col, 0), FxMat.Add(1.8f), 0.36f, (it, p) =>
            {
                float g = Ease.OutCubic(Mathf.Clamp01(p / 0.4f));
                it.rt.sizeDelta = horizontal ? new Vector2(size.x * g * 1.4f, size.y * (1 - 0.4f * p)) : new Vector2(size.x * (1 - 0.4f * p), size.y * g * 1.4f);
                it.img.color = Fx.Hdr(col, 0.7f * (1 - Ease.InQuad(p)));
            });
        }

        // ================================================================== spell

        /// <summary>
        /// Spell shapes (lab switch): square Mend heals its hero, L Bolt is an extra hit and the boss waits a move, T Ward
        /// shields every hero. It fires on the same cells in the same frame as its match, so it starts a beat later.
        /// </summary>
        public static void Spell(BoardFx b, GameEvent e)
        {
            var fx = b.Host; var S = fx != null ? fx.S : null; var cells = e.Ints("cells");
            string shape = e.Str("shape");
            if (S == null || cells == null || cells.Count == 0 || (shape != "square" && shape != "L" && shape != "T")) { b.SpellBasic(e); return; }
            int c = Mathf.Clamp(e.Int("c"), 0, 4), slot = Mathf.Clamp(e.Int("slot"), 0, 4);
            var glow = HeroesPalette.Glow(c); var core = HeroesPalette.Core(c);
            var mid = Centroid(cells);
            // the shape's cells light in a quick trace so the player sees which shape cast
            var order = new List<int>(cells); order.Sort();   // reading order, top row first
            for (int i = 0; i < order.Count; i++)
            {
                var cp = HeroesFx.Cell(order[i]);
                S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Square), cp, new Vector2(180, 180), Fx.Hdr(glow, 0), FxMat.Add(1.8f), 0.32f, (it, p) =>
                    it.img.color = Fx.Hdr(glow, 0.45f * Ease.Bump(p, 0.25f)), 0.06f + i * 0.025f);
            }

            if (shape == "square")
            {
                var heal = Color.Lerp(glow, new Color(0.6f, 1f, 0.7f), 0.5f);
                Fx.Glow(FxLayer.BoardFx, mid, heal, 520, 0.4f, 2.2f, 0.08f);
                var leaves = Fx.Embers(heal, Color.white).Count(18); leaves.shape = FxShape.Leaf; leaves.radius = 150; leaves.gravity = -420; leaves.sizeMin = 14; leaves.sizeMax = 26; leaves.spin = 180; leaves.lifeMin = 0.6f; leaves.lifeMax = 1f;
                S.After(0.08f, () => Fx.Emit(FxLayer.BoardFx, mid, leaves));
                var to = HeroesFx.CardTop(slot);
                Fx.Bolt(FxLayer.Travel, mid, to, heal, 0.32f, 60, 140, () =>
                {
                    Fx.Ring(FxLayer.Impact, HeroesFx.Card(slot), heal, 60, 230, 0.4f, 2.5f);
                    Fx.Glow(FxLayer.Impact, to, heal, 320, 0.3f, 2.4f);
                    var up = Fx.Embers(heal, Color.white).Count(16); up.radius = 80;
                    Fx.Emit(FxLayer.Impact, HeroesFx.Card(slot), up);
                    if (fx != null) fx.CardGlow(slot, 0.6f);
                }, FxShape.Glow, 3f, 8, 0.12f);
            }
            else if (shape == "L")
            {
                // a near-instant jagged bolt to the boss (its extra hit number shows at once), then a slowing ring on the boss
                var to = fx.BossCentre;
                S.After(0.06f, () => Lightning(S, mid, to, Color.Lerp(glow, Color.white, 0.3f)));
                Fx.Glow(FxLayer.Impact, to, Color.white, 360, 0.2f, 3.5f, 0.1f, 0.1f);
                Fx.Glow(FxLayer.Impact, to, glow, 520, 0.3f, 2.5f, 0.1f);
                S.After(0.1f, () =>
                {
                    var sp = Fx.Sparks(Color.white, glow).Count(22);
                    Fx.Emit(FxLayer.Impact, to, sp);
                });
                Fx.Ring(FxLayer.Impact, to, Color.Lerp(glow, Color.white, 0.5f), 240, 90, 0.5f, 2.2f, true, 0.2f);
                Fx.Ring(FxLayer.Impact, to, Color.Lerp(glow, Color.white, 0.5f), 300, 110, 0.5f, 1.8f, true, 0.3f);
            }
            else
            {
                // Ward: a shield pulse on the shape, then a ray to every standing hero that rings its card
                var gold = Color.Lerp(glow, HeroesPalette.Glow(3), 0.5f);
                Fx.Ring(FxLayer.BoardFx, mid, gold, 60, 280, 0.4f, 2.6f, false, 0.06f);
                Fx.Ring(FxLayer.BoardFx, mid, Color.white, 40, 200, 0.3f, 3f, true, 0.06f);
                Flare(S, mid, Color.Lerp(gold, Color.white, 0.4f), 480, 0.3f, 3f, 0.06f);
                var g = fx.G;
                for (int s = 0; s < 5; s++)
                {
                    if (g == null || g.team == null || s >= g.team.Length || g.team[s].Hp <= 0) continue;
                    int si = s; var to = HeroesFx.CardTop(s);
                    Fx.Bolt(FxLayer.Travel, mid, to, gold, 0.26f + 0.03f * s, 44, 80 * (s - 2), () =>
                    {
                        Fx.Ring(FxLayer.Impact, to, gold, 40, 170, 0.34f, 2.6f);
                        Fx.Ring(FxLayer.Impact, to, Color.white, 30, 120, 0.24f, 3f, true);
                        fx.CardGlow(si, 0.5f);
                    }, FxShape.Star, 3f, 6, 0.12f);
                }
            }
        }

        /// <summary>A jagged lightning line from a to b made of short glowing segments that flicker out.</summary>
        static void Lightning(FxStage S, Vector2 a, Vector2 b, Color col)
        {
            const int segs = 7;
            var pts = new Vector2[segs + 1]; var dir = b - a; var nrm = new Vector2(-dir.y, dir.x).normalized;
            for (int i = 0; i <= segs; i++) pts[i] = Vector2.Lerp(a, b, i / (float)segs) + (i == 0 || i == segs ? Vector2.zero : nrm * Fx.Rand(-70, 70));
            var tex = FxTex.Get(FxShape.Dot);
            for (int i = 0; i < segs; i++)
            {
                var p0 = pts[i]; var p1 = pts[i + 1]; var d = p1 - p0; float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                for (int layer = 0; layer < 2; layer++)
                {
                    bool coreLine = layer == 1;
                    var it0 = S.Sprite(FxLayer.Travel, tex, (p0 + p1) / 2, new Vector2(d.magnitude + 20, coreLine ? 10 : 34), Fx.Hdr(col, 0), FxMat.Add(coreLine ? 4f : 2.6f), 0.22f, (it, p) =>
                    {
                        float flick = p < 0.5f ? 1 : ((int)(p * 20) & 1) == 0 ? 0.8f : 0.3f;
                        it.img.color = Fx.Hdr(coreLine ? Color.white : col, flick * (1 - Ease.InQuad(p)));
                    });
                    it0.rt.localRotation = Quaternion.Euler(0, 0, ang);
                }
            }
        }

        // ================================================================== frost

        static readonly Color IceCol = new Color(0.75f, 0.92f, 1f);

        /// <summary>
        /// An ice crystal flies from the boss on an arc, spinning to face its flight, and lands on cell j exactly at
        /// <paramref name="delay"/> (real seconds, matching HideIce) with a frost ring, shards and glints.
        /// </summary>
        public static void Frost(BoardFx b, int j, float delay, HeroesPalette.BossCols pal)
        {
            var fx = b.Host; var S = fx != null ? fx.S : null;
            if (S == null || j < 0 || j >= 25) return;
            var to = HeroesFx.Cell(j); var from = fx.BossCentre;
            var tint = pal != null ? Color.Lerp(pal.second, IceCol, 0.5f) : IceCol;
            if (delay < 0.04f) { FrostLand(S, to, tint); return; }
            float travel = Mathf.Min(0.34f, delay), start = delay - travel;
            float arc = 110;
            Vector2 Pos(float t) { float e = Ease.InQuad(t) * 0.6f + t * 0.4f; var q = Vector2.Lerp(from, to, e); q.y += arc * 4 * e * (1 - e); return q; }
            // trail (Bolt eases the same way, so the crystal rides its head); its arrival is the landing
            Fx.Bolt(FxLayer.Travel, from, to, tint, travel, 44, arc, () => FrostLand(S, to, tint), FxShape.Flake, 2.4f, 8, start, true, true);
            S.Sprite(FxLayer.Travel, BoardLookGems.Ice(), from, new Vector2(64, 104), Color.white, FxMat.Alpha(1.25f), travel, (it, p) =>
            {
                var at = Pos(p); var v = Pos(Mathf.Min(1, p + 0.02f)) - Pos(Mathf.Max(0, p - 0.02f));
                it.rt.anchoredPosition = at;
                if (v.sqrMagnitude > 0.01f) it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg + 90);
                it.rt.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.15f, p);
            }, start, true);
        }

        static void FrostLand(FxStage S, Vector2 to, Color tint)
        {
            Fx.Glow(FxLayer.BoardFx, to, Color.white, 220, 0.18f, 3f);
            Fx.Ring(FxLayer.BoardFx, to, tint, 40, 130, 0.3f, 2.2f);
            Fx.Ring(FxLayer.BoardFx, to, Color.white, 30, 160, 0.26f, 3f, true);
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Flake), to, Vector2.one * 200, Fx.Hdr(IceCol, 0), FxMat.Add(2.2f), 0.35f, (it, p) =>
            {
                it.rt.localRotation = Quaternion.Euler(0, 0, 30 * p);
                it.rt.sizeDelta = Vector2.one * (150 + 80 * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(IceCol, Ease.Bump(p, 0.1f));
            }, 0, true);
            var sh = Fx.Shards(IceCol, Color.white).Count(10); sh.sizeMin = 10; sh.sizeMax = 22; sh.angle = 90; sh.arc = 220; sh.speedMin = 300; sh.speedMax = 800; sh.gravity = 1800;
            Fx.Emit(FxLayer.BoardFx, to, sh);
            var gl = Fx.Glints(Color.white, IceCol).Count(3); gl.radius = 60; gl.sizeMin = 26; gl.sizeMax = 44;
            Fx.Emit(FxLayer.BoardFx, to, gl);
        }

        // ================================================================== gems

        /// <summary>The gem sprite for colour c (0..4) and special sg (0 plain, 1 blast, 2 prism); null keeps the flat placeholder.</summary>
        public static Sprite Gem(int c, int sg) => BoardLookGems.Get(c, sg);

        // ================================================================== helpers

        static Vector2 Centroid(IReadOnlyList<int> cells)
        {
            var m = Vector2.zero; foreach (var j in cells) m += HeroesFx.Cell(j);
            return m / Mathf.Max(1, cells.Count);
        }
    }
}
