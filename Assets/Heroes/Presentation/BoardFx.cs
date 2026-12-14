using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Board motion and board effects. HeroesGame reads <see cref="Offset"/> and <see cref="Scale"/> per cell when it
    /// redraws the gems. Fall: gems start fall*200 px up and drop under gravity with a small bounce, landing inside the
    /// 0.33 s resolve step. Match, clear and gravity happen in the same rules step, so pop ghosts are spawned at the
    /// matched cells in the matched colour from the event, never read back from the board.
    /// </summary>
    public sealed class BoardFx
    {
        readonly HeroesFx fx;
        public HeroesFx Host => fx;
        readonly float[] fallH = new float[25], fallT = new float[25], fallLand = new float[25];
        readonly Vector2[] swapFrom = new Vector2[25]; readonly float[] swapT = new float[25];
        readonly float[] bornT = new float[25];
        readonly bool[] prevIce = new bool[25];
        const float Gravity = 27400f, SwapTime = 0.12f, BornTime = 0.16f, Bounce = 0.08f;

        public BoardFx(HeroesFx fx) { this.fx = fx; }
        FxStage S => fx.S;

        public void Reset()
        {
            for (int j = 0; j < 25; j++) { fallH[j] = 0; fallT[j] = 99; swapT[j] = 99; bornT[j] = 99; prevIce[j] = false; }
        }

        // ------------------------------------------------------------------ read by HeroesGame

        /// <summary>Top edge of the board in play px (row 0 centre plus half a cell).</summary>
        const float BoardTop = 1600f;

        public Vector2 Offset(int j)
        {
            var o = Vector2.zero;
            if (fallH[j] > 0)
            {
                float t = fallT[j], land = fallLand[j];
                if (t < land) o.y += fallH[j] - 0.5f * Gravity * t * t;
                else if (t < land + Bounce) o.y += 14f * Mathf.Sin(Mathf.PI * (t - land) / Bounce) * Mathf.Min(1, fallH[j] / 400f);
            }
            if (swapT[j] < SwapTime) o += swapFrom[j] * (1 - Ease.OutCubic(swapT[j] / SwapTime));
            return o;
        }

        public Vector2 Scale(int j)
        {
            var s = Vector2.one;
            if (fallH[j] > 0)
            {
                float t = fallT[j] - fallLand[j];
                if (t >= 0 && t < Bounce) { float k = Mathf.Sin(Mathf.PI * t / Bounce) * Mathf.Min(1, fallH[j] / 400f); s = new Vector2(1 + 0.08f * k, 1 - 0.1f * k); }
            }
            if (bornT[j] < BornTime) s *= Mathf.Lerp(1.3f, 1f, Ease.OutBack(bornT[j] / BornTime));
            // refills fall from above the board: grow them in as they cross the top edge so none is drawn over the boss
            if (fallH[j] > 0)
            {
                float above = HeroesFx.Cell(j).y + Offset(j).y - BoardTop;
                if (above > 0) s *= Mathf.Clamp01(1 - above / 140f);
            }
            return s;
        }

        public void Tick(float dt)
        {
            for (int j = 0; j < 25; j++)
            {
                if (fallH[j] > 0) { fallT[j] += dt; if (fallT[j] > fallLand[j] + Bounce) fallH[j] = 0; }
                if (swapT[j] < 99) swapT[j] += dt;
                if (bornT[j] < 99) bornT[j] += dt;
            }
            SnapPieces();
            for (int j = 0; j < 25; j++) prevIce[j] = fx.IceShown(j);
        }

        // ------------------------------------------------------------------ events

        public void Fall(IReadOnlyList<int> fall)
        {
            if (fall == null) return;
            for (int j = 0; j < 25 && j < fall.Count; j++)
            {
                if (fall[j] <= 0) continue;
                float h = fall[j] * 200f;
                fallH[j] = h; fallT[j] = 0; fallLand[j] = Mathf.Sqrt(2 * h / Gravity);
            }
        }

        public void Swap(int a, int b)
        {
            if (a < 0 || b < 0 || a >= 25 || b >= 25) return;
            swapFrom[a] = HeroesFx.Cell(b) - HeroesFx.Cell(a); swapT[a] = 0;
            swapFrom[b] = HeroesFx.Cell(a) - HeroesFx.Cell(b); swapT[b] = 0;
        }

        public void Born(int j, int kind)
        {
            if (j < 0 || j >= 25) return;
            bornT[j] = 0;
            var c = kind == 2 ? Color.white : new Color(1f, 0.6f, 0.3f);
            Fx.Ring(FxLayer.BoardFx, HeroesFx.Cell(j), c, 40, 150, 0.3f, 3f);
            Fx.Glow(FxLayer.BoardFx, HeroesFx.Cell(j), c, 260, 0.25f, 2.5f);
            if (kind == 2) Fx.Emit(FxLayer.BoardFx, HeroesFx.Cell(j), Fx.Glints(Color.white, new Color(0.8f, 0.9f, 1f)));
        }

        /// <summary>Pop ghosts: a gem-shaped copy that swells and fades, a light core and a few sparks per cell.</summary>
        public void PopCell(int j, int c, float delay = 0, float sparks = 1f)
        {
            if (S == null || c < 0 || c > 4) return;
            var at = HeroesFx.Cell(j); var core = HeroesPalette.Core(c); var glow = HeroesPalette.Glow(c);
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Gem), at, new Vector2(176, 176), core, FxMat.Alpha(1.6f), 0.22f, (it, p) =>
            {
                it.rt.localScale = Vector3.one * (1 + 0.35f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(Color.Lerp(core, Color.white, p * 0.6f), 1 - Ease.InQuad(p));
            }, delay);
            Fx.Glow(FxLayer.BoardFx, at, glow, 220, 0.2f, 2.2f, delay);
            if (sparks > 0)
            {
                var b = Fx.Sparks(glow, core).Count(Mathf.RoundToInt(6 * sparks)); b.speedMin = 250; b.speedMax = 700; b.sizeMin = 8; b.sizeMax = 16; b.gravity = 1200;
                if (delay <= 0) Fx.Emit(FxLayer.BoardFx, at, b); else S.After(delay, () => Fx.Emit(FxLayer.BoardFx, at, b));
            }
        }

        public void Match(GameEvent e) => BoardLook.Match(this, e);
        public void Blast(GameEvent e) => BoardLook.Blast(this, e);
        public void Spell(GameEvent e) => BoardLook.Spell(this, e);
        public void FrostCrystal(int j, float delay, HeroesPalette.BossCols pal) => BoardLook.Frost(this, j, delay, pal);

        /// <summary>The plain match look (BoardLook may replace it).</summary>
        public void MatchBasic(GameEvent e)
        {
            var cells = e.Ints("cells"); int c = e.Int("c"), n = e.Int("n"), chain = e.Int("chain");
            if (cells == null) return;
            Vector2 mid = Vector2.zero; foreach (var j in cells) mid += HeroesFx.Cell(j); mid /= Mathf.Max(1, cells.Count);
            foreach (var j in cells) PopCell(j, c);
            var glow = HeroesPalette.Glow(c);
            if (n >= 4) Fx.Ring(FxLayer.BoardFx, mid, glow, 60, 200 + 40 * (n - 4), 0.3f, 2.5f);
            if (n >= 5) { Fx.Ring(FxLayer.BoardFx, mid, Color.white, 40, 320, 0.36f, 3f, true, 0.05f); S.Shake(1); }
        }

        public void BlastBasic(GameEvent e)
        {
            int at = e.Int("at"), kind = e.Int("kind"); var cells = e.Ints("cells"); var ks = e.Ints("ks");
            if (at < 0 || at >= 25) return;
            var p = HeroesFx.Cell(at);
            Fx.Glow(FxLayer.BoardFx, p, new Color(1f, 0.8f, 0.5f), 420, 0.25f, 3f);
            Fx.Ring(FxLayer.BoardFx, p, new Color(1f, 0.7f, 0.4f), 40, 420, 0.35f, 3f);
            if (cells != null)
                for (int i = 0; i < cells.Count; i++)
                {
                    int j = cells[i]; float d = Vector2.Distance(HeroesFx.Cell(j), p) / 2400f;
                    PopCell(j, ks != null && i < ks.Count ? ks[i] : 0, d, 0.6f);
                }
            S.Shake(2); S.HitStop(1);
        }

        public void SpellBasic(GameEvent e)
        {
            var cells = e.Ints("cells"); int c = e.Int("c");
            if (cells == null) return;
            var glow = HeroesPalette.Glow(c);
            for (int i = 0; i < cells.Count; i++) Fx.Glow(FxLayer.BoardFx, HeroesFx.Cell(cells[i]), glow, 300, 0.35f, 3f, i * 0.03f);
        }

        /// <summary>
        /// Special fusion (HTML fxC_fusion): the two swapped specials, drawn as white outlined squares with a cross, pull
        /// together to their midpoint, then flare white with a ring and the fusion's name over the board. The blasts it
        /// sets off arrive in the same rules step and play through <see cref="Blast"/> as usual.
        /// </summary>
        public void Fusion(int a, int b, string what)
        {
            if (S == null || a < 0 || b < 0 || a >= 25 || b >= 25) return;
            Vector2 pa = HeroesFx.Cell(a), pb = HeroesFx.Cell(b), mid = (pa + pb) / 2;
            const float Pull = 0.16f, Size = 168, Line = 7;
            foreach (var from in new[] { pa, pb })
            {
                var g = S.Group(FxLayer.BoardFx, from, Pull, null, 0, true);
                var bars = new UnityEngine.UI.Image[6];
                for (int i = 0; i < 6; i++)
                {
                    var o = new GameObject("fuse", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
                    var r = (RectTransform)o.transform; r.SetParent(g.rt, false);
                    var im = o.GetComponent<UnityEngine.UI.Image>(); im.color = Fx.Hdr(Color.white, 1); im.material = FxMat.Add(2.2f); im.raycastTarget = false;
                    bars[i] = im;
                }
                // outline: top, bottom, left, right; cross: across, down (70% of the square, as the HTML)
                bars[0].rectTransform.anchoredPosition = new Vector2(0, Size / 2); bars[0].rectTransform.sizeDelta = new Vector2(Size, Line);
                bars[1].rectTransform.anchoredPosition = new Vector2(0, -Size / 2); bars[1].rectTransform.sizeDelta = new Vector2(Size, Line);
                bars[2].rectTransform.anchoredPosition = new Vector2(-Size / 2, 0); bars[2].rectTransform.sizeDelta = new Vector2(Line, Size);
                bars[3].rectTransform.anchoredPosition = new Vector2(Size / 2, 0); bars[3].rectTransform.sizeDelta = new Vector2(Line, Size);
                bars[4].rectTransform.sizeDelta = new Vector2(Size * 0.7f, Line);
                bars[5].rectTransform.sizeDelta = new Vector2(Line, Size * 0.7f);
                var start = from;
                g.tick = (it, p) =>
                {
                    float k = Ease.InOutSine(Mathf.Clamp01(p / 0.75f));
                    it.rt.anchoredPosition = Vector2.Lerp(start, mid, k);
                    it.rt.localScale = Vector3.one * (1 - 0.25f * k);
                    float alpha = p < 0.75f ? 0.9f : 0.9f * (1 - (p - 0.75f) / 0.25f);
                    foreach (var im in bars) im.color = Fx.Hdr(Color.white, alpha);
                };
            }
            // the flare where they meet, then a ring and a few glints
            Fx.Glow(FxLayer.BoardFx, mid, Color.white, 520, 0.28f, 3.2f, Pull * 0.75f);
            Fx.Ring(FxLayer.BoardFx, mid, Color.white, 40, 360, 0.3f, 3f, false, Pull * 0.75f);
            S.After(Pull * 0.75f, () => { Fx.Emit(FxLayer.BoardFx, mid, Fx.Glints(Color.white, new Color(0.85f, 0.92f, 1f))); S.Shake(2); }, true);
            if (!string.IsNullOrEmpty(what)) S.After(0.12f, () => fx.Numbers.Stamp(what + "!", mid + new Vector2(0, 110), Color.white, 56, 1.0f), true);
        }

        public void Shuffle()
        {
            for (int j = 0; j < 25; j++) { bornT[j] = 0; Fx.Glow(FxLayer.BoardFx, HeroesFx.Cell(j), Color.white, 160, 0.25f, 1.8f, (j % 5 + j / 5) * 0.02f); }
        }

        public void Thaw()
        {
            for (int j = 0; j < 25; j++)
            {
                if (!prevIce[j]) continue;
                var b = Fx.Shards(new Color(0.8f, 0.95f, 1f), Color.white).Count(8); b.sizeMin = 12; b.sizeMax = 26;
                Fx.Emit(FxLayer.BoardFx, HeroesFx.Cell(j), b);
            }
        }

        /// <summary>A frost crystal that falls onto cell j and lands after <paramref name="delay"/> (the ice shows then).</summary>
        public void FrostBasic(int j, float delay, HeroesPalette.BossCols pal)
        {
            if (S == null || j < 0 || j >= 25) return;
            var to = HeroesFx.Cell(j); var from = fx.BossCentre;
            var col = pal != null ? pal.second : new Color(0.75f, 0.92f, 1f);
            float travel = Mathf.Min(0.22f, delay);
            Fx.Bolt(FxLayer.Travel, from, to, col, travel, 70, 0, () =>
            {
                Fx.Ring(FxLayer.BoardFx, to, col, 30, 140, 0.25f, 2.5f);
                var b = Fx.Shards(col, Color.white).Count(8); b.sizeMin = 10; b.sizeMax = 22;
                Fx.Emit(FxLayer.BoardFx, to, b);
            }, FxShape.Flake, 3f, 6, Mathf.Max(0, delay - travel), true, true);
        }

        // ------------------------------------------------------------------ boss pieces

        static Color PieceColour(string k)
        {
            switch (k)
            {
                case "spike": return new Color(1f, 0.3f, 0.3f);
                case "shell": return new Color(0.95f, 0.82f, 0.5f);
                case "lock": return new Color(0.7f, 0.82f, 1f);
                case "eye": return new Color(0.82f, 0.5f, 1f);
                default: return Color.white;
            }
        }

        /// <summary>
        /// A placed piece's flight (HTML fxA_place): a mote in the piece's colour, led by a small dart in the boss accent,
        /// arcs from the boss to the cell over <paramref name="beat"/>. HeroesFx calls it as the beat starts and runs
        /// <see cref="Piece"/> (the settle) when the beat ends.
        /// </summary>
        public void PlaceFlight(GameEvent e, float beat)
        {
            int j = e.Int("j"); if (S == null || j < 0 || j >= 25) return;
            var accent = fx.Boss.View != null ? fx.Boss.View.pal.accent : Color.white;
            var from = fx.BossCentre; var to = HeroesFx.Cell(j);
            var col = PieceColour(e.Str("k"));
            Fx.Bolt(FxLayer.Travel, from, to, col, beat, 64, 180, null, FxShape.Glow, 3f, 4, 0, false, true);
            Fx.Bolt(FxLayer.Travel, from, to, accent, beat, 34, 180, null, FxShape.Glow, 4f, 0, 0, false, true);
        }


        /// <summary>
        /// Boss piece events, one look per op (HTML fxA_place, fxA_boom and the piece ops at 299 to 304, 583, 731):
        /// place settles in, boom runs a spear up the column, dent and crack break the shell, clear lifts an eye or a lock,
        /// defuse snuffs a spike, free rings every shell and lock that was on the board.
        /// </summary>
        public void Piece(GameEvent e)
        {
            string op = e.Str("op");
            if (op == "free") { PieceFree(); return; }
            int j = e.Int("j"); if (j < 0 || j >= 25) return;
            string k = e.Str("k");
            var at = HeroesFx.Cell(j);
            var accent = fx.Boss.View != null ? fx.Boss.View.pal.accent : Color.white;
            var col = k == "" ? accent : PieceColour(k);
            switch (op)
            {
                case "place":
                    {
                        // the outline settles in from 140 percent, a ring closes on it and a few glints mark the arrival
                        Fx.Ring(FxLayer.BoardFx, at, col, 170, 50, 0.26f, 3f);
                        Fx.Glow(FxLayer.BoardFx, at, Color.Lerp(col, accent, 0.4f), 260, 0.28f, 2.6f);
                        S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Ring), at, new Vector2(176, 176), Fx.Hdr(col, 0), FxMat.Add(2.4f), 0.14f, (it, p) =>
                        {
                            it.rt.localScale = Vector3.one * Mathf.Lerp(1.4f, 1f, Ease.OutCubic(p));
                            it.img.color = Fx.Hdr(col, 0.9f * (1 - Ease.InQuad(p)));
                        });
                        var b = Fx.Glints(col, Color.white).Count(6); b.radius = 50; b.speedMax = 220;
                        Fx.Emit(FxLayer.BoardFx, at, b);
                        break;
                    }
                case "boom": SpikeBoom(j, e.Int("slot"), col); break;
                case "dent":
                    {
                        // a white crack line runs across the shell and fades over 0.42 s, four sand chips fall (HTML 2554-2556)
                        Fx.Ring(FxLayer.BoardFx, at, col, 40, 130, 0.2f, 2.4f, true);
                        PolyLine(at, 0.42f, 5f, Color.white, 4, p => new[] { new Vector2(-W4 * 0.4f, W4 * 0.3f), new Vector2(-W4 * 0.1f, 0), new Vector2(W4 * 0.1f, W4 * 0.12f), new Vector2(W4 * 0.4f, -W4 * 0.3f) }, p => 0.8f * (1 - p));
                        var chip = new Color(0.878f, 0.812f, 0.604f);
                        var b = Fx.Shards(chip, chip).Count(4); b.sizeMin = 8; b.sizeMax = 14; b.speedMax = 400;
                        Fx.Emit(FxLayer.BoardFx, at, b);
                        S.Shake(1);
                        break;
                    }
                case "crack":
                    {
                        // the shell splits: a white flash, a burst of shards and a charge mote to the hero it fed
                        Fx.Glow(FxLayer.BoardFx, at, Color.white, 360, 0.2f, 3.4f, 0, 0.1f);
                        Fx.Ring(FxLayer.BoardFx, at, col, 40, 260, 0.32f, 3f);
                        var b = Fx.Shards(col, Color.white).Count(16); b.sizeMin = 12; b.sizeMax = 28; b.speedMax = 900;
                        Fx.Emit(FxLayer.BoardFx, at, b);
                        ShellHalves(at);
                        S.Shake(1); S.HitStop(1);
                        // two gold motes, 90 ms apart, rise to the card the shell fed (HTML 2557-2561)
                        int slot = e.Int("slot");
                        if (slot >= 0 && slot < 5)
                            for (int m = 0; m < 2; m++)
                            {
                                bool last = m == 1;
                                Fx.Bolt(FxLayer.Travel, at, HeroesFx.Card(slot) + new Vector2(0, 80), new Color(1f, 0.89f, 0.48f), 0.42f, 44, 0, last ? () => fx.CardGlow(slot, 0.5f) : (System.Action)null, FxShape.Glow, 3.2f, 5, m * 0.09f, false, true);
                            }
                        break;
                    }
                case "clear":
                    {
                        // an eye closes and lifts away, a lock springs open; anything else just fades up
                        var up = Fx.Glints(col, Color.white).Count(10); up.radius = 40; up.speedMax = 300;
                        Fx.Emit(FxLayer.BoardFx, at, up);
                        Fx.Glow(FxLayer.BoardFx, at, col, 320, 0.3f, 2.8f);
                        if (k == "lock")
                        {
                            Fx.Ring(FxLayer.BoardFx, at, col, 30, 190, 0.28f, 2.6f, true);
                            var b = Fx.Shards(col, Color.white).Count(8); b.sizeMin = 8; b.sizeMax = 18;
                            Fx.Emit(FxLayer.BoardFx, at, b);
                            // the shackle springs up half a cell as it fades (HTML 2565-2567)
                            var gold = new Color(1f, 0.82f, 0.29f);
                            PolyLine(at, 0.42f, 7f, gold, 12, p =>
                            {
                                var pts = new Vector2[13]; float cy = W4 * (0.12f + 0.5f * Ease.OutCubic(p));
                                for (int i = 0; i <= 12; i++) { float a = Mathf.PI * i / 12f; pts[i] = new Vector2(Mathf.Cos(a) * W4 * 0.2f, cy + Mathf.Sin(a) * W4 * 0.2f); }
                                return pts;
                            }, p => 1 - Mathf.Clamp01((p - 0.4f) / 0.6f));
                        }
                        else if (k == "eye") EyeLids(at);
                        else Fx.Ring(FxLayer.BoardFx, at, col, 120, 40, 0.3f, 2.6f, true);
                        break;
                    }
                case "defuse":
                    {
                        // the spike cracks, the red fuse badge flies off up and right, six grey shards (HTML 2568-2570).
                        // No "Defused" stamp: the badge says it (vfx-spec.md 323).
                        Fx.Ring(FxLayer.BoardFx, at, Color.white, 180, 30, 0.26f, 3f);
                        PolyLine(at, 0.36f, 5f, new Color(1f, 0.48f, 0.48f), 4, p => new[] { new Vector2(-W4 * 0.4f, -W4 * 0.1f), new Vector2(-W4 * 0.1f, W4 * 0.15f), new Vector2(W4 * 0.1f, -W4 * 0.1f), new Vector2(W4 * 0.4f, W4 * 0.2f) }, p => 1 - p);
                        var badge = new Color(0.69f, 0.094f, 0.094f);
                        S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Dot), at, new Vector2(W4 * 0.4f, W4 * 0.4f), badge, null, 0.36f, (it, p) =>
                        {
                            it.rt.anchoredPosition = at + new Vector2(W4 * 0.24f, W4 * 0.24f + W4 * 0.5f * Ease.OutCubic(p));
                            it.img.color = new Color(badge.r, badge.g, badge.b, 1 - p);
                        });
                        var grey = new Color(0.604f, 0.627f, 0.69f);
                        var b = Fx.Shards(grey, grey).Count(6); b.sizeMin = 8; b.sizeMax = 14; b.speedMax = 500;
                        Fx.Emit(FxLayer.BoardFx, at, b);
                        break;
                    }
                default: Fx.Ring(FxLayer.BoardFx, at, col, 30, 150, 0.3f, 2.5f); break;
            }
        }

        const float W4 = 168f; // 0.84 of a 200 px cell, the HTML's w

        /// <summary>
        /// Draws a thin glowing polyline for <paramref name="life"/> seconds. <paramref name="pts"/> gives the points (relative to
        /// the cell centre) for progress p, <paramref name="alpha"/> the opacity. Used for the piece cracks, lids and shackle.
        /// </summary>
        void PolyLine(Vector2 at, float life, float width, Color col, int segs, System.Func<float, Vector2[]> pts, System.Func<float, float> alpha)
        {
            var g = S.Group(FxLayer.BoardFx, at, life, null, 0, true);
            var segsIm = new UnityEngine.UI.Image[segs];
            for (int i = 0; i < segs; i++)
            {
                var o = new GameObject("seg", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
                var r = (RectTransform)o.transform; r.SetParent(g.rt, false); r.pivot = new Vector2(0, 0.5f);
                var im = o.GetComponent<UnityEngine.UI.Image>(); im.sprite = FxTex.Get(FxShape.Streak); im.raycastTarget = false;
                im.material = FxMat.Add(2.4f); segsIm[i] = im;
            }
            g.tick = (it, p) =>
            {
                var q = pts(p); float a = alpha(p);
                for (int i = 0; i < segs; i++)
                {
                    // n points make n - 1 segments; any spare segment stays hidden
                    if (i + 1 >= q.Length) { segsIm[i].color = Fx.Hdr(col, 0); continue; }
                    var d = q[i + 1] - q[i]; var r = segsIm[i].rectTransform;
                    r.anchoredPosition = q[i]; r.sizeDelta = new Vector2(d.magnitude + width, width);
                    r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    segsIm[i].color = Fx.Hdr(col, a);
                }
            };
        }

        /// <summary>An eye clear: the two lids close over 120 ms and fade out, with a puff of motes in the boss colour (HTML 2562-2564).</summary>
        void EyeLids(Vector2 at)
        {
            var lid = new Color(0.835f, 0.549f, 1f);
            foreach (float sign in new[] { 1f, -1f })
            {
                float sg = sign;
                PolyLine(at, 0.36f, 5f, Color.Lerp(lid, Color.white, 0.5f), 10, p =>
                {
                    float k = Mathf.Clamp01(p / 0.33f); var pts = new Vector2[11];
                    for (int i = 0; i <= 10; i++)
                    {
                        float t = i / 10f; // quadratic bezier from -0.4w to +0.4w, control sg * 0.4w * (1 - k)
                        float x = Mathf.Lerp(-W4 * 0.4f, W4 * 0.4f, t);
                        float y = 2 * t * (1 - t) * sg * W4 * 0.4f * (1 - k);
                        pts[i] = new Vector2(x, y);
                    }
                    return pts;
                }, p => 1 - Mathf.Clamp01((p - 0.5f) / 0.5f));
            }
        }

        /// <summary>The shell drops away in two sand halves that slide apart, tip and fade over 0.42 s (HTML 2557-2561).</summary>
        void ShellHalves(Vector2 at)
        {
            const float W = 168f, Life = 0.42f;
            var fill = new Color(0.878f, 0.812f, 0.604f); var edge = new Color(0.478f, 0.416f, 0.227f);
            foreach (int sd in new[] { -1, 1 })
            {
                int side = sd;
                var g = S.Group(FxLayer.BoardFx, at, Life, null, 0, true);
                foreach (bool outline in new[] { true, false })
                {
                    var o = new GameObject("half", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
                    var r = (RectTransform)o.transform; r.SetParent(g.rt, false);
                    r.sizeDelta = outline ? new Vector2(W * 0.5f + 8, W * 0.8f + 8) : new Vector2(W * 0.5f, W * 0.8f);
                    var im = o.GetComponent<UnityEngine.UI.Image>(); im.sprite = FxTex.Get(FxShape.Square); im.color = outline ? edge : fill; im.raycastTarget = false;
                }
                g.tick = (it, p) =>
                {
                    float x = side * W * 0.25f * Ease.OutCubic(p);
                    float y = -W * 0.9f * p * p;
                    it.rt.anchoredPosition = at + new Vector2(x, y);
                    it.rt.localRotation = Quaternion.Euler(0, 0, -side * p * 0.9f * Mathf.Rad2Deg);
                    float a = 1 - p;
                    foreach (var im in it.rt.GetComponentsInChildren<UnityEngine.UI.Image>()) { var c = im.color; c.a = a; im.color = c; }
                };
            }
        }

        /// <summary>Every shell and lock the free event clears: the last frame's snapshot, since the rules have already removed them.</summary>
        void PieceFree()
        {
            for (int j = 0; j < 25; j++)
            {
                var k = prevPiece[j]; if (k != "shell" && k != "lock") continue;
                var col = PieceColour(k); var at = HeroesFx.Cell(j); float d = (j % 5 + j / 5) * 0.02f;
                Fx.Ring(FxLayer.BoardFx, at, col, 40, 190, 0.3f, 2.6f, false, d);
                Fx.Glow(FxLayer.BoardFx, at, col, 260, 0.25f, 2.4f, d);
            }
        }

        readonly string[] prevPiece = new string[25];

        void SnapPieces()
        {
            var g = fx.G; var arr = g != null ? g.piece : null;
            for (int j = 0; j < 25; j++) prevPiece[j] = arr != null && j < arr.Length && arr[j] != null ? arr[j].K : null;
        }

        /// <summary>
        /// Spike boom (HTML fxA_boom): the spike flares for 100 ms, a jagged red spear runs up the column to the hero's
        /// card, and an impact frame lands as it hits (S3, H2, one impact frame).
        /// </summary>
        void SpikeBoom(int j, int slot, Color col)
        {
            var at = HeroesFx.Cell(j);
            if (slot < 0 || slot >= 5) slot = j % 5;
            var top = HeroesFx.CardTop(slot);
            Fx.Glow(FxLayer.Impact, at, col, 400, 0.3f, 3f, 0, 0.3f);
            Fx.Glow(FxLayer.Impact, at, Color.white, 150, 0.14f, 4f);
            const int n = 14; const float flare = 0.1f, run = 0.12f;
            var pts = new Vector2[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float f = i / (float)n;
                float zig = i == 0 || i == n ? 0 : (i % 2 == 1 ? 1 : -1) * 22f;
                pts[i] = new Vector2(at.x + zig, Mathf.Lerp(at.y, top.y, f));
            }
            for (int i = 0; i < n; i++)
                Streak(pts[i], pts[i + 1], col, 18, 0.2f, flare + run * i / n, true);
            S.After(flare, () =>
            {
                // the frame is the struck card on the boss colour, and only when the hero really took the hit (HTML 927-935);
                // a hero already down gets a light shake and no frame
                var team = fx.G != null ? fx.G.team : null;
                bool hit = team == null || slot >= team.Length || team[slot] == null || team[slot].Hp > 0;
                var v = fx.Boss.View;
                if (hit)
                    Fx.ImpactFrame(v != null ? v.pal.outline : new Color(0.18f, 0.03f, 0.03f), top, v != null ? v.pal.accent : col, new[] { fx.CardRect(slot) }, 1);
                Fx.Ring(FxLayer.Impact, top, col, 30, 220, 0.3f, 3f);
                var b = Fx.Sparks(col, Color.white).Count(14); b.speedMax = 900;
                Fx.Emit(FxLayer.Impact, top, b);
                fx.CardGlow(slot, 0.8f);
                if (hit) { S.Shake(3); S.HitStop(2); } else S.Shake(1);
            }, true);
        }

        /// <summary>A straight bolt segment from a to b: a wide soft stroke over a thin white core that fades out.</summary>
        void Streak(Vector2 a, Vector2 b, Color col, float width, float life, float delay = 0, bool core = true)
        {
            var d = b - a; float len = d.magnitude; if (len < 1f) return;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            for (int layer = 0; layer < (core ? 2 : 1); layer++)
            {
                bool white = layer == 1;
                var it = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), a, new Vector2(len + 8, white ? width * 0.3f : width), Fx.Hdr(col, 0), FxMat.Add(white ? 3.5f : 2.4f), life, (q, p) =>
                    q.img.color = Fx.Hdr(white ? Color.white : col, 1 - Ease.InQuad(p)), delay);
                it.rt.pivot = new Vector2(0, 0.5f); it.rt.localRotation = Quaternion.Euler(0, 0, ang);
            }
        }
    }
}
