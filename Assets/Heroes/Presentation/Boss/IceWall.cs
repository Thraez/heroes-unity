using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// The Rime Warden's ice wall (Lab 'icewall'): five pieces of ice in the gap between two rows or two columns, thin where two
    /// gems swap and thick at the corners. The rules only say when it rises and when a layer goes; this shows why.
    /// A swap across it opens a bright breach where the two gems went through and lights the ice up; every link of that chain
    /// throws light from its gems into the breach, and a layer breaks from there outwards. A chain from any other swap turns it dark. The pictures come from Tools/flipbooks/ice_wall_blender.py.
    /// </summary>
    public sealed class IceWall
    {
        public const string Sheet = "flip-ice-wall";
        const int Grown = 7;
        /// <summary>One piece of ice for each square it runs past, and how long that is.</summary>
        int Pieces => Upright ? FightLayout.Rows : Data.Gemc;
        float Unit => Upright ? FightLayout.RowStep : 200;
        float Mid => (Pieces - 1) / 2f;
        // first frame and count of each layer that goes, outermost first (the same numbers as in the Blender script)
        static readonly Vector2Int[] Break = { new Vector2Int(8, 7), new Vector2Int(15, 7), new Vector2Int(22, 8) };
        /// <summary>The frame a wall with this many layers rests on.</summary>
        public static int RestFrame(int layers) => layers >= 3 ? Grown : layers == 2 ? 14 : 21;
        static readonly Color Pale = new Color(0.85f, 0.97f, 1f), Ink = new Color(0.02f, 0.07f, 0.2f);

        readonly HeroesFx fx;
        FxStage S => fx.S;
        Game G => fx.G;
        static IceWallTuning K => Tuning<IceWallTuning>.I;
        static float Now => HeroesFx.Now;
        bool Calm => S.feel != null && S.feel.reducedMotion;
        static float Pace => CutsceneDirector.FastMode ? K.fast : 1;

        /// <summary>One square's length of ice. rest and next are sheet frames; 0 is nothing.</summary>
        sealed class Piece { public FlipGraphic ice, lit; public float at, fps; public int first, count, rest, next; public bool playing; }

        FxItem root; RectTransform body; readonly Piece[] pieces = new Piece[Data.RowsMost];
        readonly List<Image> pips = new List<Image>(), arrows = new List<Image>(), arrowEdges = new List<Image>(); Image halo, core, breach;
        int line = -1, waiting = -1, chainCracks, told, struckColour = -1, blowLeft;
        float swingAt = -1, riseAt, light, tint = 1, arrowsTo = -1, leaveAt = -1, goneAt = -1, flashAt = -9, orphan, breachAt = -9, through;
        bool swung, mine, other, otherLinks, blow; readonly List<Vector2> struck = new List<Vector2>();

        /// <summary>Layers in the picture, 0 when no wall stands (read by tests).</summary>
        public int Shown { get; private set; }
        /// <summary>How brightly it is lit, 0 to 1 (read by tests).</summary>
        public float Light => light;
        /// <summary>The last wall that fell lost all its layers to one chain.</summary>
        public bool InOneChain { get; private set; }

        /// <summary>Seconds from the event of the last layer to the boss breaking. After one chain through all three the word on the
        /// board is gone first, so it never stands beside BROKEN.</summary>
        public float BossBreaksAfter => (InOneChain ? K.strike + K.smashed + 0.05f : K.bossBreaksAfter) * Pace;

        public IceWall(HeroesFx fx) { this.fx = fx; }

        public void Reset()
        {
            Clear(); waiting = -1; swingAt = -1; told = chainCracks = 0; InOneChain = mine = other = otherLinks = blow = false; struck.Clear();
        }

        void Clear()
        {
            if (root != null && root.Alive) { root.go.SetActive(false); root.life = Mathf.Min(root.life, root.age); }
            root = null; body = null; line = -1; Shown = 0; leaveAt = goneAt = arrowsTo = -1; light = orphan = 0; tint = 1;
            pips.Clear(); arrows.Clear(); arrowEdges.Clear();
        }

        // ---- what the rules say

        /// <summary>Every rules event, before the other effects play it.</summary>
        public void Hear(GameEvent e)
        {
            switch (e.T)
            {
                case "wall":
                    if (e.Str("op") == "rise") { waiting = e.Int("line"); swingAt = -1; swung = false; }
                    else { blow = true; blowLeft = e.Int("n"); chainCracks++; if (blowLeft <= 0) InOneChain = chainCracks >= Data.WallLayers; }
                    break;
                case "swap":
                    chainCracks = 0; mine = G.res != null && G.res.Cross; other = !mine && Rules.WallUp(G); otherLinks = false;
                    if (mine && root != null && Shown > 0) Breach((HeroesFx.Cell(e.Int("a")) + HeroesFx.Cell(e.Int("b"))) / 2);
                    break;
                case "match": case "blast":
                    otherLinks |= other;   // blasts are told before the crack and matches after it, so both are always kept for this frame
                    var cells = e.Ints("cells"); if (cells != null) foreach (int j in cells) if (j >= 0 && j < FightLayout.Cells) struck.Add(HeroesFx.Cell(j));
                    if (struckColour < 0 && e.T == "match") struckColour = e.Int("c");
                    break;
            }
        }

        /// <summary>Whiteout is on its way and hits <paramref name="target"/> in <paramref name="land"/> seconds. Ice that still stands tears loose and lands with it.</summary>
        public void Landing(float land, int target)
        {
            waiting = -1; if (Shown <= 0 || root == null || leaveAt >= 0) return;
            var k = K; int left = Shown; float fly = Mathf.Min(k.fly * Pace, land * 0.8f), go = Mathf.Max(0, land - fly); leaveAt = Now + go; flashAt = leaveAt - 0.05f; goneAt = leaveAt + 0.4f;
            var to = HeroesFx.Card(Mathf.Clamp(target, 0, 4)); var r = root;
            for (int i = 0; i < Pieces; i++) Play(pieces[i], Break[3 - left], leaveAt, k.breakFps.x / Pace, 0);
            int n = Calm ? 0 : k.flying.x + k.flying.y * left;
            for (int i = 0; i < n; i++)
            {
                var from = Along((i + 0.5f) / n * Pieces - Pieces / 2f) + Scatter(20, 20); var end = to + Scatter(70, 90); var mid = Vector2.Lerp(from, end, 0.4f) + Scatter(120, 0);
                float size = Fx.Rand(46, 100), spin = Fx.Rand(-500, 500), turn = Fx.Rand(0, 360), late = go + Fx.Rand(0, fly * 0.25f), time = go + fly - late;
                S.Sprite(FxLayer.Travel, FxArt.Or("rime-shard", i % 4, FxShape.Shard, out _), from, Vector2.one * size, Color.white, FxMat.Alpha(1.25f), time, (it, p) =>
                {
                    float q = Ease.InQuad(p) * 0.7f + p * 0.3f;
                    it.rt.anchoredPosition = Vector2.Lerp(Vector2.Lerp(from, mid, q), Vector2.Lerp(mid, end, q), q);
                    it.rt.localRotation = Quaternion.Euler(0, 0, turn + spin * p); it.rt.localScale = Vector3.one * (1 + 0.35f * Mathf.Sin(p * Mathf.PI));
                }, late, true);
            }
            S.After(go, () => { if (root == r) HeroesAudio.Play(SoundId.WallCrack, 0.85f, 1, 0, 1); }, true);
            S.After(go + fly, () =>
            {
                HeroesAudio.Play(SoundId.WallBurst, 1, 0.7f + 0.1f * left, HeroesAudio.PanFor(target / 4f));
                Fx.Flip(FxLayer.Impact, "flip-ice-shatter", to, k.burst.x + k.burst.y * left, 0.55f * Pace, new Color(1, 1, 1, 0.85f), 0, 1.1f, 0, true);
                if (Calm) return;
                var b = Fx.Shards(Pale, k.light).Count(8 + 8 * left); b.sizeMin = 26; b.sizeMax = 70; Fx.Emit(FxLayer.Impact, to, b.Art("rime-shard", 1.1f));
            }, true);
        }

        static Vector2 Scatter(float x, float y) => new Vector2(Fx.Rand(-x, x), Fx.Rand(-y, y));

        // ---- every frame, after the events

        public void Tick(float dt)
        {
            if (S == null || G == null || G.boss == null) return;
            var k = K;
            Rise(k);
            if (blow) Blow(k);
            blow = false; struck.Clear(); struckColour = -1;
            if (G.res == null)
            {
                if (other && otherLinks && Rules.WallUp(G) && Shown > 0 && told < 2)
                {
                    // said twice a fight at most: the wall went dark, and this is why
                    told++; fx.game.Say("The ice held. Only a swap across it cracks it", 1.9f); arrowsTo = Now + k.arrows * 0.8f;
                }
                if (mine && chainCracks > 0 && Shown > 0 && root != null && leaveAt < 0)
                {
                    // what the whole chain left, said once and beside the ice
                    var at = Along(through); at += Upright ? new Vector2(at.x > 540 ? -190 : 190, 0) : new Vector2(0, 100); at.x = Mathf.Clamp(at.x, 230, 850);
                    fx.Numbers.Pop(Shown == 1 ? "1 layer left" : Shown + " layers left", at, Pale, 66, 1.3f, 40);
                }
                mine = other = otherLinks = false; chainCracks = 0;
            }
            if (root == null) return;
            // the rules let go of it without a blow (the fight ended, the next boss came): it melts
            bool stands = Rules.WallUp(G) && G.boss.Wall == line && !G.over; orphan = stands || leaveAt >= 0 || goneAt >= 0 ? 0 : orphan + dt;
            if (orphan > 0.5f && goneAt < 0) goneAt = Now + 0.35f;
            if (goneAt >= 0 && Now >= goneAt) { Clear(); return; }
            Draw(k, dt);
        }

        void Rise(IceWallTuning k)
        {
            if (waiting < 0) return;
            if (!Rules.WallUp(G) && !blow) { waiting = -1; return; }
            // it waits for the last attack to finish, as the warning of Whiteout does; a swap that gets there first pulls it up at once
            if (!blow)
            {
                if (swingAt < 0) { if (fx.Boss == null || !fx.Boss.MegaOn) return; swingAt = Now + k.gesture.x * Pace; }
                if (Now < swingAt) return;
                float up = k.gesture.y * Pace;
                if (!swung)
                {
                    // the Warden's own blow for its frost: it draws back, then brings the arm down as the ice comes up
                    swung = true; var v = fx.Boss.View; if (v != null) { if (v.Posed) v.Player.Attack(BossPoseId.Rage, up, true, 0); else v.Key(new BossPose { dy = -26, sy = -0.05f }, up, 0.08f, 0.3f); }
                }
                if (Now < swingAt + up) return;
            }
            Clear(); line = waiting; waiting = -1; Shown = Data.WallLayers; riseAt = Now; Build(k);
            for (int i = 0; i < Pieces; i++)
            {
                pieces[i].rest = blow ? Grown : 0;
                if (!blow) Play(pieces[i], new Vector2Int(0, Grown + 1), Now + (Calm ? 0 : Mathf.Abs(i - Mid) * k.riseStep * Pace), k.riseFps / Pace, Grown);
            }
            if (blow) return;
            HeroesAudio.Play(SoundId.WallRise); S.Shake(1); arrowsTo = Now + 0.4f + k.arrows;
            fx.game.Say("Ice wall! Swap across the ice to smash it", 2f);
            if (!Calm) for (int i = 0; i < Pieces; i++) Fx.Emit(FxLayer.BoardFx, Along(i - Mid), Fx.Glints(Pale, k.light).Count(4));
        }

        /// <summary>The two gems of a swap go through the ice here: the one place all of its chain's light goes to.</summary>
        void Breach(Vector2 at)
        {
            through = Spot(at); breachAt = Now; Fx.Glow(FxLayer.BoardFx, at, K.light, 300, 0.25f, 2.4f);
            if (!Calm) Fx.Emit(FxLayer.BoardFx, at, Fx.Shards(Pale, K.light).Count(5).Art("rime-shard", 1.1f));
        }

        /// <summary>One link hits the wall: light flies from its gems into the breach, then a layer breaks from there outwards.</summary>
        void Blow(IceWallTuning k)
        {
            if (Shown <= 0 || root == null || leaveAt >= 0) return;
            int left = blowLeft, layer = Mathf.Clamp(Data.WallLayers - 1 - left, 0, 2); Shown = left; mine = true;
            bool last = left <= 0, all = last && InOneChain;
            float hit = through;
            if (Now - breachAt > 60 || breachAt < riseAt)
            {
                // no swap was seen going through (it was pulled up by this very chain): the matched gems say where
                hit = 0; foreach (var p in struck) hit += Spot(p) / struck.Count; through = hit; breachAt = Now;
            }
            var at = Along(hit); float land = k.strike * Pace; var col = struckColour >= 0 ? Color.Lerp(HeroesPalette.Glow(struckColour), Color.white, 0.25f) : k.light;
            for (int i = 0; i < struck.Count && i < 8; i++)
            {
                Vector2 from = struck[i], to = at, d = to - from;
                var it = S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Spark), from, new Vector2(170, 60), Fx.Hdr(col, 1), FxMat.Add(2f), land + 0.05f, (x, p) =>
                {
                    float q = Mathf.Clamp01(x.age / land); x.rt.anchoredPosition = Calm ? to : Vector2.Lerp(from, to, Ease.InQuad(q)); x.img.color = Fx.Hdr(col, 1 - Mathf.Clamp01((x.age - land) / 0.05f));
                }, 0, true);
                it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
            float t0 = Now + land;
            for (int i = 0; i < Pieces; i++)
                Play(pieces[i], Break[layer], t0 + (Calm || all ? 0 : Mathf.Abs(i - Mid - hit) * k.breakStep * Pace), (last ? k.breakFps.y : k.breakFps.x) / Pace, last ? 0 : RestFrame(left));
            if (last) goneAt = t0 + 0.75f;
            flashAt = t0; int step = all ? 3 : layer; var r = root;
            var where = new List<Vector2>(); for (int i = 0; i < 10; i++) where.Add(Along(last ? (i + 0.5f) / 10f * Pieces - Pieces / 2f : Mathf.Clamp(hit + (i - 4.5f) * 0.18f, -2.5f, 2.5f)));
            var middle = Along(0);
            S.After(land, () =>
            {
                if (!r.Alive) return;
                HeroesAudio.Play(SoundId.WallCrack, 1, 1, HeroesAudio.PanFor((at.x - 140) / 800f), layer); if (last) HeroesAudio.Play(SoundId.WallShatter, all ? 0.94f : 1f, all ? 1f : 0.8f);
                var loud = k.loud[step]; S.Shake(loud.x); S.HitStop(loud.y); if (all) S.PostPulse(0.6f);
                Fx.Glow(FxLayer.BoardFx, at, k.light, 260 + 90 * step, 0.28f, 2.2f);
                if (!Calm)
                {
                    // loose shards on top of the ones in the picture: round the place that was hit, and along all of it at the last blow
                    var b = Fx.Shards(Pale, k.light).Count(k.shards[step]); b.sizeMin = 20; b.sizeMax = 36 + 12 * step; b.speedMin = 200; b.speedMax = 520 + 180 * step;
                    Fx.EmitAt(FxLayer.BoardFx, where, b.Art("rime-shard", 1.1f), k.shards[step]);
                }
                if (all) fx.Numbers.Pop("SMASHED!", new Vector2(Mathf.Clamp(middle.x, 370, 710), middle.y), Color.white, 120, k.smashed * Pace, 60);
            }, true);
        }

        static void Play(Piece p, Vector2Int frames, float at, float fps, int rest) { if (p.playing) p.rest = p.next; p.first = frames.x; p.count = frames.y; p.at = at; p.fps = fps; p.next = rest; p.playing = true; }

        // ---- the picture

        /// <summary>It stands between two columns, so it runs from top to bottom.</summary>
        bool Upright => line < Data.Gemc - 1;
        int Row => line - (Data.Gemc - 1);
        /// <summary>A place on the wall, in squares from its middle.</summary>
        Vector2 Along(float squares) => root.rt.anchoredPosition + (Upright ? new Vector2(0, -Unit * squares) : new Vector2(Unit * squares, 0));
        float Spot(Vector2 at) { var m = root.rt.anchoredPosition; return Mathf.Clamp((Upright ? m.y - at.y : at.x - m.x) / Unit, 0.1f - Pieces / 2f, Pieces / 2f - 0.1f); }

        void Build(IceWallTuning k)
        {
            var mid = Upright ? new Vector2(FightLayout.Col(line) + 100, FightLayout.BoardMid.y) : HeroesFx.Cell(Row * 5 + 2) - new Vector2(0, FightLayout.RowStep / 2);
            root = S.Group(FxLayer.BoardFx, mid, 99999f, null, 0, true); root.go.name = "IceWall"; root.rt.SetAsFirstSibling();
            var go = new GameObject("body", typeof(RectTransform)); body = (RectTransform)go.transform; body.SetParent(root.rt, false); body.sizeDelta = Vector2.zero;
            // the picture is lit from the top left; turned and flipped, it still is
            if (Upright) { body.localRotation = Quaternion.Euler(0, 0, -90); body.localScale = new Vector3(1, -1, 1); }
            halo = Kid(FxShape.Glow, Vector2.zero, new Vector2(1240, 170), FxMat.Add(1.2f));
            for (int i = 0; i < Pieces; i++) pieces[i] = new Piece();
            foreach (bool add in new[] { false, true })
                for (int i = 0; i < Pieces; i++)
                {
                    var g = Abilities.ElementFx.Part(body, Sheet, k.piece, 1); if (g == null) continue;
                    g.rectTransform.anchoredPosition = new Vector2((i - Mid) * Unit, 0); if (i % 2 == 1) g.rectTransform.localScale = new Vector3(-1, 1, 1);
                    g.Set(FxArt.Tex(Sheet), FxArt.Flip(Sheet), add, false); g.Rate = 1; if (add) g.material = FxMat.Add(1.25f);   // rate 1: Show takes a frame, not seconds
                    if (add) pieces[i].lit = g; else pieces[i].ice = g;
                }
            core = Kid(FxShape.Glow, Vector2.zero, new Vector2(1120, 34), FxMat.Add(1.6f));
            breach = Kid(FxShape.Glow, Vector2.zero, new Vector2(210, 150), FxMat.Add(2f));
            // two arrows at every crossing, one each way
            for (int i = 0; i < Pieces; i++)
                for (int s = -1; s <= 1; s += 2)
                    foreach (bool edge in new[] { true, false })
                    {
                        var im = Kid(FxShape.Chevron, Vector2.zero, Vector2.one * (edge ? 66 : 46), FxMat.Alpha(edge ? 1 : 1.3f)); im.rectTransform.localRotation = Quaternion.Euler(0, 0, s > 0 ? 180 : 0);
                        (edge ? arrowEdges : arrows).Add(im);
                    }
            // the count at its end, on the frame of the board: a dark plate and a mark for each layer
            for (int i = 0; i < Data.WallLayers; i++)
                foreach (bool edge in new[] { true, false })
                {
                    var im = Kid(FxShape.Square, new Vector2(Pieces * Unit / 2 + k.pips.z, (i - (Data.WallLayers - 1) / 2f) * k.pips.y), Vector2.one * (edge ? k.pips.x + 11 : k.pips.x), FxMat.Alpha(1)); im.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); pips.Add(im);
                }
        }

        Image Kid(FxShape shape, Vector2 at, Vector2 size, Material m)
        {
            var go = new GameObject(shape.ToString(), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); var r = (RectTransform)go.transform; r.SetParent(body, false); r.anchoredPosition = at; r.sizeDelta = size;
            var im = go.GetComponent<Image>(); im.sprite = FxTex.Get(shape); im.material = m; im.raycastTarget = false; im.color = Color.clear; return im;
        }

        /// <summary>The frame a piece shows now, and how solid it is.</summary>
        float Frame(Piece p, out float alpha)
        {
            alpha = p.rest > 0 ? 1 : 0; float f = p.rest; if (!p.playing || Now < p.at) return f;
            float t = (Now - p.at) * p.fps, end = p.count - 1; bool rises = p.first == 0, goes = p.next == 0;
            if (Calm)
            {
                // Reduced motion: one state gives way to the next under the flash, and nothing flies
                float q = Mathf.Clamp01((Now - p.at) / 0.25f); f = goes ? p.rest : p.next; alpha = rises ? q : goes ? 1 - q : 1;
                if (q >= 1) { p.rest = p.next; p.playing = false; }
                return f;
            }
            f = p.first + Mathf.Min(t, end); alpha = rises ? Mathf.Clamp01(t * 2) : goes ? 1 - Mathf.Clamp01((t - end + 1.5f) / 1.5f) : 1;
            if (t >= end) { p.rest = p.next; p.playing = false; f = p.rest; if (goes) alpha = 0; }
            return f;
        }

        void Draw(IceWallTuning k, float dt)
        {
            bool calm = Calm, last = G.boss.Timer <= 1 && leaveAt < 0; float beat = calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin((Now - riseAt) * (last ? 9f : 2.6f));
            float want = mine ? k.glow.y : other ? 0 : k.glow.x * (0.7f + 0.6f * beat) * (last ? 1.8f : 1) * (Shown == 1 ? 2.2f : 1), step = dt / Mathf.Max(0.01f, k.lightTime * Pace);
            light = Mathf.MoveTowards(light, want, step); tint = Mathf.MoveTowards(tint, other ? 0 : 1, step);
            float flash = Mathf.Clamp01(1 - Mathf.Abs(Now - flashAt) / 0.14f), fade = orphan > 0.5f || goneAt >= 0 && leaveAt < 0 && Shown > 0 ? Mathf.Clamp01((goneAt - Now) / 0.3f) : 1, seen = 0;
            for (int i = 0; i < Pieces; i++)
            {
                var p = pieces[i]; if (p.ice == null) continue;
                float f = Frame(p, out float a); a *= fade; seen = Mathf.Max(seen, a); p.ice.Show(f); p.lit.Show(f);
                // the last layer is only splinters: drawn thicker, or it looks like a line on the board
                float thick = 1 + 0.7f * Mathf.Clamp01((f - Break[1].x) / (Break[1].y - 1)); p.ice.rectTransform.localScale = p.lit.rectTransform.localScale = new Vector3((i % 2 == 1 ? -1 : 1) * Unit / 200, thick, 1);
                // while a chain from a swap across it runs, a band of light keeps running along the ice
                float run = mine && !calm ? Mathf.Clamp01(1 - Mathf.Abs(Mathf.Repeat((Now - riseAt) * 5f, 8) - 1.5f - i) / 1.2f) : 0;
                var c = Color.Lerp(k.dark, k.rest, tint); c.a = a; p.ice.color = c;
                var g = k.light; g.a = a * Mathf.Clamp01(light * 0.75f + 0.35f * run + 0.7f * flash); p.lit.color = g;
            }
            var h = k.light; h.a = seen * (light * 0.55f + flash * 0.4f); halo.color = h;
            var w = Color.Lerp(k.light, Color.white, 0.5f); w.a = seen * Mathf.Clamp01(light * 0.9f + flash) * (Shown == 1 ? 1 : 0.6f); core.color = w;
            var o = Color.white; o.a = seen * (mine ? calm ? 0.6f : 0.55f + 0.25f * Mathf.Sin(Now * 16) : Mathf.Clamp01(1 - (Now - breachAt) / 0.4f) * 0.6f) * (breachAt >= riseAt ? 1 : 0); breach.color = o; breach.rectTransform.anchoredPosition = new Vector2(through * Unit, 0);
            float show = Mathf.Clamp01((arrowsTo - Now) / 0.3f) * Mathf.Clamp01((Now - riseAt - 0.35f) / 0.25f) * (mine || Shown <= 0 || leaveAt >= 0 ? 0 : 1);
            for (int i = 0; i < arrows.Count; i++)
            {
                // a crossing with a frozen or locked gem has none: that swap can't be made
                int j = i / 2, s = i % 2 == 0 ? -1 : 1, a = Upright ? j * 5 + line : Row * 5 + j, b = a + (Upright ? 1 : 5);
                float on = Rules.FixedCell(G, a) || Rules.FixedCell(G, b) ? 0 : show;
                arrows[i].rectTransform.anchoredPosition = arrowEdges[i].rectTransform.anchoredPosition = new Vector2((j - Mid) * Unit + s * 27, s * (5 + (calm ? 0 : 9 * Mathf.Sin((Now - riseAt) * 7f))));
                arrows[i].color = new Color(1, 1, 1, on); arrowEdges[i].color = new Color(Ink.r, Ink.g, Ink.b, 0.9f * on);
            }
            for (int i = 0; i < pips.Count; i++)
            {
                Color c; if (i % 2 == 0) c = Ink; else c = i / 2 < Shown ? Color.Lerp(k.dark, Color.Lerp(k.light, Color.white, 0.35f + 0.4f * flash), tint) : new Color(0.16f, 0.22f, 0.34f);
                c.a = seen; pips[i].color = c;
            }
        }
    }
}
