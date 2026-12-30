using System;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Lab 'fuselink': two special gems fused, as an event of its own. The rules settle a fusion in one step and then wait
    /// a second (Data.FuseStepT). This plays that second: the two gems pull together, a very short hush, the burst, and
    /// then the gems fall.
    ///
    /// Only the picture is late. <see cref="Before"/> copies the fight just before the step, the fusion's events are kept
    /// in <see cref="Take"/>, and the screen is drawn from the copy (<see cref="Shown"/>) until <see cref="Tick"/> lets the
    /// events go: those of the burst at the burst, the rest with the fall. Neither the fight nor the clock is touched.
    /// Without a copy (the switch is off, or an event played by hand) nothing here runs and the old look plays.
    /// </summary>
    public sealed class FusionFx
    {
        enum Kind { Cross, Rain, Wave }

        readonly HeroesFx fx;
        readonly List<GameEvent> atBurst = new List<GameEvent>(), atFall = new List<GameEvent>();
        readonly List<(float t, int j)> landings = new List<(float, int)>();
        readonly bool[] hidden = new bool[FightLayout.MostCells];
        Game before;
        bool playing, burst, falling;
        Kind kind; int a, b, colA, colB; float t, burstAt, fallAt = -1; Vector2 mid;

        internal FusionFx(HeroesFx fx) { this.fx = fx; }

        /// <summary>The fight as the screen shows it, while it is behind the rules. Null: the fight itself.</summary>
        internal Game Shown { get; private set; }
        /// <summary>The scene runs, from the swap to the fall.</summary>
        public bool Playing => playing;
        /// <summary>A hero's cutscene waits for this: the scene runs and the gems have not landed.</summary>
        public bool Busy => playing || t < fallAt + 0.27f;
        /// <summary>Cell j is empty on the screen: its gem is in the pull, or the burst took it.</summary>
        internal bool Hidden(int j) => j >= 0 && j < FightLayout.Cells && hidden[j];

        FxStage S => fx.S;
        bool Calm => S.feel != null && S.feel.reducedMotion;

        internal void Reset()
        {
            before = null; Shown = null; playing = burst = falling = false; t = 0; fallAt = -1;
            atBurst.Clear(); atFall.Clear(); landings.Clear(); Array.Clear(hidden, 0, 25);
        }

        /// <summary>Every frame before the rules step: keeps the fight as it is while a fusion waits for its step.</summary>
        internal void Before(Game g)
        {
            before = null;
            if (g != null && g.lab != null && g.lab.fuselink && !g.over && g.res != null && g.res.Fuse) before = Heroes.Logic.Bots.GameCopy.Of(g);
        }

        /// <summary>True: the event is kept here and comes out of <see cref="Tick"/> later.</summary>
        internal bool Take(GameEvent e)
        {
            if (e.T == "fusion" && before != null && !playing)
            {
                try { Begin(e); }
                catch (Exception ex) { Debug.LogException(ex); playing = false; Shown = null; Array.Clear(hidden, 0, 25); return false; }
            }
            if (!playing) return false;
            if (e.T == "fuseleft") left = e.Int("j");
            if (e.T == "born" || e.T == "fall") falling = true;
            // a hero's cast that the fusion set off joins the burst: its own beat has begun
            (falling && e.T != "cine" ? atFall : atBurst).Add(e);
            return true;
        }

        void Begin(GameEvent e)
        {
            var k = Tuning<FusionTuning>.I; string what = e.Str("what") ?? "";
            a = e.Int("a"); b = e.Int("b"); colA = Mathf.Clamp(before.gems[a], 0, 4); colB = Mathf.Clamp(before.gems[b], 0, 4);
            kind = what.StartsWith("Prism +") ? Kind.Wave : what.EndsWith("prism") ? Kind.Rain : Kind.Cross;
            bool fast = HeroesGame.FastFx; float pull = fast ? k.fast.x : k.pull;
            burstAt = pull + (fast ? k.fast.y : k.hush); fallAt = Mathf.Max(burstAt + 0.1f, fast ? k.fast.z : k.fall);
            mid = (HeroesFx.Cell(a) + HeroesFx.Cell(b)) / 2; t = 0; left = -1; playing = true; burst = falling = false;
            atBurst.Clear(); atFall.Clear(); landings.Clear(); Array.Clear(hidden, 0, 25);
            Shown = before; before = null; hidden[a] = hidden[b] = true; fx.Board.DropReach(a, b);
            Pull(k, pull);
        }

        /// <summary>Runs the scene and gives the events back to <paramref name="play"/>.</summary>
        internal void Tick(float dt, Action<GameEvent> play)
        {
            if (!playing) { if (t < 99) t += dt; return; }
            if (t > 0 && !burst && t >= burstAt) Burst(play);
            while (burst && landings.Count > 0 && t >= landings[0].t) { Land(landings[0].j); landings.RemoveAt(0); }
            if (burst && t >= fallAt) Fall(play);
            t += dt;
        }

        void Burst(Action<GameEvent> play)
        {
            burst = true; var k = Tuning<FusionTuning>.I;
            try { Open(k); } catch (Exception ex) { Debug.LogException(ex); }
            if (kind == Kind.Rain) return;   // here the burst turns gems; the first blast, its hits and the fall come together after it
            foreach (var e in atBurst) if (e.T == "blast" || e.T == "match") { Hide(e.Ints("cells")); if (e.T == "blast") Hide(e.Int("at")); }
            // health, the boss and the bars are the fight's own from here; the board still waits for the fall
            var g = fx.G;
            if (g.over) Shown = null;
            else
            {
                var old = Shown; var n = Heroes.Logic.Bots.GameCopy.Of(g); n.team = g.team; n.boss = g.boss;
                n.gems = old.gems; n.sg = old.sg; n.ice = old.ice; n.prime = old.prime; n.piece = old.piece; n.hpc = old.hpc; Shown = n;
            }
            Release(atBurst, play);
        }

        void Fall(Action<GameEvent> play)
        {
            Shown = null; landings.Clear();
            if (left >= 0) atFall.RemoveAll(e => e.T == "born" && e.Int("j") == left);   // it is on the screen already
            // the fight's last fusion leaves no fall: the gems it took stay away
            if (!fx.G.over) Array.Clear(hidden, 0, 25);
            Release(atBurst, play); Release(atFall, play); playing = false;   // last, so the old look of a fusion stays away
            if (fx.G.over) foreach (int j in new[] { a, b }) hidden[j] = true;
        }

        static void Release(List<GameEvent> list, Action<GameEvent> play)
        {
            var all = list.ToArray(); list.Clear();
            foreach (var e in all) { try { play(e); } catch (Exception ex) { Debug.LogException(ex); } }
        }

        void Hide(int j) { if (j >= 0 && j < FightLayout.Cells) hidden[j] = true; }
        void Hide(IReadOnlyList<int> cells) { if (cells != null) foreach (int j in cells) Hide(j); }

        /// <summary>The wide cross and the board clear, in place of BoardLook.Blast: true when this drew it.</summary>
        internal bool Blast(GameEvent e)
        {
            if (!playing || kind == Kind.Rain || e.Int("at") != b || e.Int("kind") != (kind == Kind.Cross ? 3 : 4)) return false;
            var k = Tuning<FusionTuning>.I; var cells = e.Ints("cells"); var ks = e.Ints("ks"); fx.Board.NoteBlast(e);
            if (cells == null || ks == null) return true;
            float R = WaveHalf(k), edge = k.waveLife * 0.6f;   // the wave's front is at the picture's edge after 12 of its 20 frames
            for (int i = 0; i < cells.Count && i < ks.Count; i++)
            {
                float d = Vector2.Distance(HeroesFx.Cell(cells[i]), HeroesFx.Cell(b));
                float wait = kind == Kind.Cross ? Mathf.Max(0, d - 150) / k.crossSpeed : Mathf.Max(0, (d / R - 0.3f) / 0.7f) * edge;
                if (Calm) wait = 0;
                BoardLook.Pop(fx.Board, S, cells[i], Mathf.Clamp(ks[i], 0, 4), Mathf.Min(wait, fallAt - burstAt - k.lastPop), k.popHeat, k.popSparks, flashMul: k.popFlash);
            }
            return true;
        }

        // ------------------------------------------------------------------ the picture

        void Pull(FusionTuning k, float pull)
        {
            var sq = BoardLook.Square; bool calm = Calm;
            // the board goes dark under the pair. The heroes and the boss stay as they are
            S.Sprite(FxLayer.BoardFx, null, sq.center, sq.size, new Color(0, 0, 0, 0), FxMat.Alpha(1), burstAt + k.dimOut, (it, _) =>
                it.img.color = new Color(0, 0, 0, k.dim * (it.age < burstAt ? Ease.InOutSine(Mathf.Clamp01(it.age / pull)) : 1 - Mathf.Clamp01((it.age - burstAt) / k.dimOut))), 0, true);
            var gather = calm ? null : Gather(k, pull);
            float size = Tuning<BoardLookTuning>.I.gemSize;
            foreach (int j in new[] { a, b })
            {
                int c = j == a ? colA : colB; Vector2 from = HeroesFx.Cell(j) + fx.Board.Offset(j), way = (from - mid).normalized;
                if (way == Vector2.zero) way = j == a ? Vector2.left : Vector2.right;
                bool flat = Mathf.Abs(way.x) > Mathf.Abs(way.y); var to = mid + way * k.touch;
                void Lay(FxItem it, float alpha, float white)
                {
                    float p = Mathf.Clamp01(it.age / pull);
                    if (calm) { it.rt.anchoredPosition = HeroesFx.Cell(j); it.img.color = new Color(1, 1, 1, white >= 0 ? 0 : 1 - p); return; }
                    // back a little, then in, faster and faster
                    float q = p < k.leanShare ? -k.leanBack * Ease.OutCubic(p / k.leanShare) : Mathf.Lerp(-k.leanBack, 1, Mathf.Pow((p - k.leanShare) / (1 - k.leanShare), 2.6f));
                    it.rt.anchoredPosition = Vector2.LerpUnclamped(from, to, q);
                    // long while it flies, pressed flat as it meets the other
                    float hit = Mathf.Clamp01((p - 0.86f) / 0.14f), fly = Mathf.Clamp01((p - k.leanShare) / 0.4f) * (1 - hit) * 0.16f;
                    float along = 1 + fly - k.squash.x * hit, over = 1 - fly * 0.6f + k.squash.y * hit;
                    float shrink = it.age > pull ? 1 - Mathf.Clamp01((it.age - pull) / Mathf.Max(0.01f, (burstAt - pull) * 0.45f)) : 1;
                    if (it.age > pull) it.rt.anchoredPosition = Vector2.Lerp(mid, to, shrink);
                    it.rt.localScale = new Vector3(flat ? along : over, flat ? over : along, 1) * shrink;
                    if (white >= 0) it.img.color = Fx.Hdr(Color.Lerp(HeroesPalette.Glow(c), Color.white, 0.35f), white * Ease.InQuad(Mathf.Clamp01((p - 0.35f) / 0.65f)));
                }
                var sp = BoardLook.Gem(c, Shown.sg[j]);
                var body = S.Sprite(FxLayer.BoardFx, sp, from, Vector2.one * size, Color.white, FxMat.Alpha(1), burstAt, (it, _) => Lay(it, 1, -1), 0, true);
                var hot = S.Sprite(FxLayer.BoardFx, sp, from, Vector2.one * size, new Color(1, 1, 1, 0), FxMat.Silhouette(1.15f, false), burstAt, (it, _) => Lay(it, 1, 0.92f), 0, true);
                Lay(body, 1, -1); Lay(hot, 1, 0.92f);
            }
            if (!calm)
                // the hush: one still point of light, and nothing else moves
                S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), mid, Vector2.one * k.coreSize, new Color(1, 1, 1, 0), FxMat.Add(k.coreBright), burstAt - pull * 0.8f + 0.05f, (it, _) =>
                {
                    float u = Mathf.Clamp01(it.age / (pull * 0.2f)); it.rt.sizeDelta = Vector2.one * k.coreSize * Mathf.Lerp(1.5f, 1, u);
                    it.img.color = Fx.Hdr(Color.Lerp(Color.Lerp(HeroesPalette.Glow(colA), HeroesPalette.Glow(colB), 0.5f), Color.white, 0.5f), u);
                }, pull * 0.8f, true);
            HeroesAudio.Play(SoundId.GemSwap, HeroesGame.FastFx ? 0.8f : 0.6f, k.gatherVolume, HeroesAudio.PanFor((mid.x - 140) / 800f));
        }

        /// <summary>Light drawn in from all round. The sheet snaps shut on its frame 19, which is put on the moment the gems touch.</summary>
        FxItem Gather(FusionTuning k, float pull)
        {
            var sheet = FxArt.Flip("flip-gather"); if (sheet == null) return null;
            var tint = Color.Lerp(HeroesPalette.Glow(colA), HeroesPalette.Glow(colB), 0.5f);
            return Fx.Flip(FxLayer.BoardFx, "flip-gather", mid, k.gatherWidth, pull * sheet.End / 19f, tint, 0, k.gatherBright, 0, true);
        }

        void Open(FusionTuning k)
        {
            Color ga = Tint(k, colA), gb = Tint(k, colB); var p = HeroesFx.Cell(b); bool calm = Calm;
            var loud = kind == Kind.Cross ? k.crossLoud : kind == Kind.Rain ? k.rainLoud : k.waveLoud;
            if (!calm)
            {
                S.Shake((int)loud.x); S.HitStop((int)loud.y); S.PostPulse(loud.z);
                Fx.Glow(FxLayer.BoardFx, kind == Kind.Cross ? p : mid, Color.Lerp(Color.Lerp(ga, gb, 0.5f), Color.white, 0.45f), k.flash.x, k.flash.y, k.flash.z);
            }
            if (kind == Kind.Cross)
            {
                for (int i = 0; i < 4; i++) Arm(k, p, i * 90, i % 2 == 0 ? ga : gb, i >= 2);
                void Name() => fx.Board.Tag(BoardFx.TagWide, () => BoardLook.Stamp(fx, OnBoard(p) - (left >= 0 && left < 5 ? 2 * (HeroesFx.Cell(0) - HeroesFx.Cell(5)) : Vector2.zero), "Wide blast!", ga));
                if (calm) Name(); else S.After(k.nameAt.x, Name);
                Leave(k);
            }
            else if (kind == Kind.Wave)
            {
                float w = 2 * WaveHalf(k);
                Cut(Fx.Flip(FxLayer.BoardFx, "flip-fuse-wave", p, w, k.waveLife, ga, 0, k.waveBright), p, w, w, 0, 1);
                Cut(Fx.Flip(FxLayer.BoardFx, "flip-fuse-wave", p, w, k.waveLife, new Color(gb.r, gb.g, gb.b, k.waveSecond.y), 180, k.waveBright, k.waveSecond.x), p, w, w, 180, 1);
                // its name comes when the wave has gone by, not over it
                if (calm) BoardLook.ClearName(fx.Board); else S.After(k.nameAt.y, () => BoardLook.ClearName(fx.Board));
            }
            else
            {
                var at = mid + new Vector2(0, k.rainWidth * 0.118f);   // the fountain leaves its picture at 0.382 of the height
                Cut(Fx.Flip(FxLayer.BoardFx, "flip-fuse-rain", at, k.rainWidth, k.rainLife, Color.Lerp(Shown.sg[a] == 1 ? ga : gb, Color.white, 0.25f), 0, k.rainBright), at, k.rainWidth, k.rainWidth, 0, 1);
                Drops(k);
                fx.Board.Tag(BoardFx.TagFusion, () => BoardLook.Stamp(fx, OnBoard(mid), "Blast + prism!", ga));
                HeroesAudio.Play(SoundId.Prism, 1, 1, HeroesAudio.PanFor((mid.x - 140) / 800f));
            }
        }

        /// <summary>Lab 'fuseleft': the cell of the blast this fusion leaves behind, or -1.</summary>
        int left = -1;

        /// <summary>The blast that stays: the light the cross came out of draws together and is a gem again, alone on the emptied cells, until it falls with the rest.</summary>
        void Leave(FusionTuning k)
        {
            int j = left; if (j < 0) return;
            int c = Mathf.Clamp(Shown.gems[j], 0, 4); var at = HeroesFx.Cell(j); float from = Calm ? 0 : k.leave.x, grow = k.leave.y, life = fallAt - burstAt; var sp = BoardLook.Gem(c, 1); var glow = HeroesPalette.Glow(c);
            float size = Tuning<BoardLookTuning>.I.gemSize;
            if (!Calm)
                S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), at, Vector2.one * k.leaveGlow, Fx.Hdr(glow, 0), FxMat.Add(1.6f), life, (it, _) =>
                {
                    float u = Mathf.Clamp01(it.age / (from + grow)); it.rt.sizeDelta = Vector2.one * k.leaveGlow * Mathf.Lerp(1.5f, 0.75f, Ease.InOutSine(u));
                    it.img.color = Fx.Hdr(Color.Lerp(Color.white, glow, u), Mathf.Lerp(1, 0.35f, u) * Mathf.Clamp01((life - it.age) / 0.08f));
                }, 0, true);
            void Lay(FxItem it, bool white)
            {
                float u = Mathf.Clamp01((it.age - from) / grow), s = Calm ? 1 : u <= 0 ? 0 : 1 + 2.7f * Mathf.Pow(u - 1, 3) + 1.7f * Mathf.Pow(u - 1, 2);   // out past its size, then back
                it.rt.localScale = Vector3.one * Mathf.Max(0, s);
                it.img.color = white ? Fx.Hdr(Color.Lerp(glow, Color.white, 0.6f), Calm ? 0 : 1 - Ease.InQuad(u)) : new Color(1, 1, 1, Calm ? Mathf.Clamp01(it.age / grow) : u > 0 ? 1 : 0);
            }
            Lay(S.Sprite(FxLayer.BoardFx, sp, at, Vector2.one * size, new Color(1, 1, 1, 0), FxMat.Alpha(1), life, (it, _) => Lay(it, false), 0, true), false);
            Lay(S.Sprite(FxLayer.BoardFx, sp, at, Vector2.one * size, new Color(1, 1, 1, 0), FxMat.Silhouette(1.15f, false), life, (it, _) => Lay(it, true), 0, true), true);
        }

        /// <summary>Where a name can stand whole when the pair is at the side of the board.</summary>
        static Vector2 OnBoard(Vector2 at) => new Vector2(Mathf.Clamp(at.x, 260, 820), at.y);

        /// <summary>The gem's colour for light that adds up: its glow alone goes white where two pictures lie over each other.</summary>
        static Color Tint(FusionTuning k, int c) => Color.Lerp(HeroesPalette.Core(c), HeroesPalette.Glow(c), k.tintGlow);

        /// <summary>Half the width of the wave's picture: it starts at the pair and must reach the farthest corner.</summary>
        float WaveHalf(FusionTuning k)
        {
            var sq = BoardLook.Square; var p = HeroesFx.Cell(b);
            return k.waveReach * new Vector2(Mathf.Max(p.x - sq.xMin, sq.xMax - p.x), Mathf.Max(p.y - sq.yMin, sq.yMax - p.y)).magnitude;
        }

        void Arm(FusionTuning k, Vector2 p, float turn, Color col, bool flip)
        {
            float w = k.crossLength, h = w * 160 / 256f; Vector2 dir = Quaternion.Euler(0, 0, turn) * Vector2.right, at = p + dir * (w / 2 - k.crossOverlap);
            Cut(Fx.Flip(FxLayer.BoardFx, "flip-fuse-cross", at, w, k.crossLife, col, turn, k.crossBright), at, w, h, turn, flip ? -1 : 1);
        }

        /// <summary>Turns the picture over when <paramref name="up"/> is -1, and cuts it off at the edge of the board, so no light lies on a hero or on the boss.</summary>
        static void Cut(FxItem it, Vector2 at, float w, float h, float turn, int up)
        {
            if (it == null || !(it.data is FlipGraphic g)) return;
            var sq = BoardLook.Square; Vector2 x = Quaternion.Euler(0, 0, turn) * Vector2.right, y = Quaternion.Euler(0, 0, turn) * Vector2.up * up;
            it.rt.localScale = new Vector3(1, up, 1);
            float Room(Vector2 d) => Mathf.Abs(d.x) > 0.5f ? (d.x > 0 ? sq.xMax - at.x : at.x - sq.xMin) : (d.y > 0 ? sq.yMax - at.y : at.y - sq.yMin);
            float x0 = Mathf.Clamp01(0.5f - Room(-x) / w), x1 = Mathf.Clamp01(0.5f + Room(x) / w), y0 = Mathf.Clamp01(0.5f - Room(-y) / h), y1 = Mathf.Clamp01(0.5f + Room(y) / h);
            g.Window = Rect.MinMaxRect(x0, y0, x1, y1);
        }

        /// <summary>One drop of light for each gem that turns into a blast: up over the pair, down on its gem, one after the other.</summary>
        void Drops(FusionTuning k)
        {
            var turned = new List<int>();
            foreach (var e in atBurst)
            {
                if (e.T == "primed" && e.Ints("cells") != null) foreach (int j in e.Ints("cells")) Turned(turned, j);
                if (e.T == "blast") Turned(turned, e.Int("at"));
            }
            var m = mid; turned.Sort((x, y) => Vector2.Distance(HeroesFx.Cell(x), m).CompareTo(Vector2.Distance(HeroesFx.Cell(y), m)));
            float first = burstAt + k.rainLand.x, last = fallAt - k.rainLand.y; var col = HeroesPalette.Glow(Shown.sg[a] == 1 ? colA : colB); var sq = BoardLook.Square;
            for (int i = 0; i < turned.Count; i++)
            {
                int j = turned[i]; float land = turned.Count < 2 ? (first + last) / 2 : Mathf.Lerp(first, last, i / (turned.Count - 1f));
                landings.Add((land, j)); if (Calm) continue;
                float fly = Mathf.Min(k.drop.x, land - burstAt), size = k.drop.z; Vector2 to = HeroesFx.Cell(j), top = new Vector2(Mathf.Lerp(mid.x, to.x, 0.55f), Mathf.Min(sq.yMax - 40, Mathf.Max(mid.y, to.y) + k.drop.y));
                S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), mid, Vector2.one, Fx.Hdr(col, 0), FxMat.Add(2.4f), fly, (it, p) =>
                {
                    float q = p * p * 0.5f + p * 0.5f, o = 1 - q; var at = o * o * mid + 2 * o * q * top + q * q * to; var v = 2 * o * (top - mid) + 2 * q * (to - top);
                    it.rt.anchoredPosition = at; it.rt.sizeDelta = new Vector2(size * (1.5f + 2.2f * q), size); it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
                    it.img.color = Fx.Hdr(Color.Lerp(col, Color.white, 0.4f), Mathf.Clamp01(p / 0.15f));
                }, land - fly - burstAt, true);
            }
        }

        void Turned(List<int> list, int j) { if (j >= 0 && j < FightLayout.Cells && !hidden[j] && Shown.sg[j] == 0 && !list.Contains(j)) list.Add(j); }

        /// <summary>A drop lands: the gem on the screen is a blast from now on, as it is in the rules already.</summary>
        void Land(int j)
        {
            var k = Tuning<FusionTuning>.I; if (Shown == null) return;
            Shown.sg[j] = 1; int c = Mathf.Clamp(Shown.gems[j], 0, 4); var at = HeroesFx.Cell(j);
            if (Calm) return;
            Fx.Flip(FxLayer.BoardFx, "flip-chain-1", at, k.splash, 0, HeroesPalette.Glow(c), j * 67 % 360, 1.2f);
            S.Sprite(FxLayer.BoardFx, BoardLook.Gem(c, 1), at, Vector2.one * Tuning<BoardLookTuning>.I.gemSize, Color.white, FxMat.Silhouette(1.2f, false), 0.16f, (it, p) =>
            {
                it.rt.localScale = Vector3.one * (1 + 0.14f * (1 - p)); it.img.color = Fx.Hdr(Color.Lerp(HeroesPalette.Glow(c), Color.white, 1 - p * 3), 0.8f * (1 - Ease.InQuad(p)));
            }, 0, true);
        }
    }
}
