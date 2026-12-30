using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// The Cinder Swarm loose over the board (Lab 'lure'): painted moths circling one square, squares on fire and one square of
    /// water. The rules only say where it goes; this shows why. The moment a swap is made, arrows run from the swarm to the
    /// swapped gems, a few moths dart all the way there and the rest fly one square that way, and the square they left catches
    /// fire. Over the water they go under and a wave puts the fires out. The fire and the water are two pictures each, one behind the
    /// gem and one in front, so its colour stays clear. They come from Tools/flipbooks/lure_blender.py.
    /// </summary>
    public sealed class LureFx
    {
        public const string Sheet = "flip-lure";
        /// <summary>Frames of one loop, and where each loop starts (the same numbers as in the Blender script).</summary>
        public const int Loop = 12, FireBack = 0, FireFront = 12, Pool = 24, Lip = 36;
        static readonly float[] WingShare = { 1f, 0.74f, 0.59f, 0.3f }; static readonly int[] Flap = { 0, 1, 0, 2 };
        static readonly Color Foam = new Color(0.55f, 0.93f, 1f), Ink = new Color(0.10f, 0.02f, 0.02f);

        readonly HeroesFx fx;
        FxStage S => fx.S;
        Game G => fx.G;
        static LureTuning K => Tuning<LureTuning>.I;
        static float Now => HeroesFx.Now;
        bool Calm => S.feel != null && S.feel.reducedMotion;
        static float Pace => CutsceneDirector.FastMode ? K.fast : 1;

        /// <summary>One square with fire or water: the picture behind the gem and the one in front.</summary>
        sealed class Square { public FlipGraphic back, front; public int cell = -1, first; public float on, lit = float.MaxValue, outAt = float.MaxValue; public bool water; }
        sealed class Moth { public Image body, glow; public float a, r, spin, wob, size, k, phase, up, leave, goes = -1; public Vector2 at, dir = Vector2.up; public bool scout; }

        readonly Square[] fires = new Square[FightLayout.MostCells]; Square well; readonly List<Moth> moths = new List<Moth>(); FxItem root; Image stepBack, stepArrow, heat, cooling;
        int waiting = -1, waitingWell = -1, at = -1; float openAt = -1, landAt = -1, flyAt = -9, flyFor = 1, scoutsTo = -1, sinkAt = -1, leaveAt = -1, goneAt = -1, orphan, seen = 1, flareAt = -9, held;
        Vector2 from, to, bait; int leaveCol = -1;

        /// <summary>The square the swarm is drawn over, -1 when it is not on the board (read by tests).</summary>
        /// <summary>The moths are drawn over the board: from the dive out of the boss until the last one is gone.</summary>
        public bool Out => root != null && root.Alive;
        public int At => root != null && root.Alive && sinkAt < 0 && leaveAt < 0 ? at : -1;
        /// <summary>The square with the water in the picture, or -1.</summary>
        public int Well => well != null && well.on > 0 && well.outAt == float.MaxValue ? well.cell : -1;
        /// <summary>How many squares burn in the picture.</summary>
        public int Burning { get { int n = 0; foreach (var q in fires) if (q != null && q.on > 0.5f && q.outAt == float.MaxValue) n++; return n; } }
        /// <summary>Something of it is on the board.</summary>
        public bool Shown => root != null && root.Alive;
        /// <summary>The middle of the moths, for tests: where the eye sees the swarm.</summary>
        public Vector2 Middle { get { var m = Vector2.zero; int n = 0; foreach (var q in moths) if (!q.scout) { m += q.at; n++; } return n > 0 ? m / n : m; } }

        /// <summary>Seconds from the swap that drowns it to the boss breaking: it goes under first, and the word on the board is gone.</summary>
        public float BossBreaksAfter => (K.sink.x + K.word + 0.1f) * Pace;

        public LureFx(HeroesFx fx) { this.fx = fx; }

        public void Reset() { waiting = waitingWell = -1; openAt = landAt = -1; Clear(); }

        void Clear()
        {
            if (root != null && root.Alive) { root.go.SetActive(false); root.life = Mathf.Min(root.life, root.age); }
            root = null; moths.Clear(); stepBack = stepArrow = null; at = leaveCol = -1; sinkAt = leaveAt = goneAt = scoutsTo = -1; orphan = held = 0; seen = 1;
            foreach (var q in fires) Hide(q); Hide(well);
            foreach (var im in new[] { heat, cooling }) if (im != null) im.gameObject.SetActive(false);
        }

        static void Hide(Square q) { if (q == null) return; q.on = 0; q.lit = q.outAt = float.MaxValue; if (q.back != null) q.back.gameObject.SetActive(false); if (q.front != null) q.front.gameObject.SetActive(false); }

        // ---- what the rules say

        /// <summary>Every rules event, before the other effects play it.</summary>
        public void Hear(GameEvent e)
        {
            if (e.T == "swap") { bait = (HeroesFx.Cell(e.Int("a")) + HeroesFx.Cell(e.Int("b"))) / 2; return; }
            if (e.T == "stash" && e.Has("cell")) { bait = HeroesFx.Cell(e.Int("cell")); return; }
            if (e.T != "swarm") return;
            string op = e.Str("op");
            if (op == "land") { waiting = e.Int("at"); waitingWell = e.Int("well"); openAt = landAt = -1; return; }
            int was = e.Int("from"), now = e.Int("at");
            // a swap that comes before it is down brings it down at once
            if (waiting >= 0 || At < 0) { int w = waitingWell >= 0 ? waitingWell : G.boss.Well; waiting = waitingWell = -1; Clear(); Water(w); Build(was, false); }
            Follow(op, was, now);
        }

        /// <summary>Wildfire is on its way and lands in <paramref name="land"/> seconds. The fires flare up and run up their columns to the heroes.</summary>
        public void Landing(float land, IReadOnlyList<int> cols, float stagger)
        {
            waiting = waitingWell = -1; if (At < 0 || cols == null) return;
            var k = K; leaveAt = Now + land; leaveCol = at % 5; goneAt = leaveAt + 0.7f; flareAt = Now; if (well != null) well.outAt = Now + land * 0.5f;
            foreach (int c in cols)
            {
                int low = at % 5 == c ? at / 5 : -1; foreach (var q in fires) if (q != null && q.cell % 5 == c && q.lit <= Now && q.outAt == float.MaxValue) low = Mathf.Max(low, q.cell / 5);
                float hit = land + stagger * c;
                for (int r = low; r >= 0; r--)
                {
                    int j = r * 5 + c; float when = Mathf.Max(0, hit - (r + 1) * k.climb * Pace);
                    var it = Fx.Flip(FxLayer.BoardFx, "flip-fire-stream", HeroesFx.Cell(j) + new Vector2(0, 30), k.flames, 0.42f * Pace, new Color(1, 1, 1, 0.9f), 0, 1.3f, when, true); if (it != null && r % 2 == 1) it.rt.localScale = new Vector3(-1, 1, 1);
                    if (!Calm) S.After(when, () => Fx.Emit(FxLayer.BoardFx, HeroesFx.Cell(j), Fx.Embers(k.light, k.light).Count(6)), true);
                }
            }
            foreach (var q in fires) if (q != null && q.lit < float.MaxValue && q.cell >= 0) q.outAt = Mathf.Min(q.outAt, leaveAt + stagger * (q.cell % 5) + 0.12f);
            HeroesAudio.Play(SoundId.SwarmFly, 0.8f, 1, HeroesAudio.PanFor(leaveCol / 4f));
        }

        // ---- every frame, after the events

        public void Tick(float dt)
        {
            if (S == null || G == null || G.boss == null) return;
            var k = K; Come(k);
            if (root == null) return;
            bool loose = Rules.SwarmOut(G) && !G.over; orphan = loose || sinkAt >= 0 || leaveAt >= 0 ? 0 : orphan + dt;
            // the rules let go of it without a word (the fight ended, the next boss came): it burns out
            if (orphan > 0.5f && goneAt < 0) { goneAt = Now + 0.4f; foreach (var q in fires) if (q != null) q.outAt = Mathf.Min(q.outAt, Now); if (well != null) well.outAt = Mathf.Min(well.outAt, Now); }
            if (goneAt >= 0 && Now >= goneAt) { Clear(); return; }
            foreach (var q in fires) Draw(q, k, dt); Draw(well, k, dt);
            Lean(k, dt); Fly(k, dt);
        }

        void Come(LureTuning k)
        {
            if (waiting < 0) return;
            if (!Rules.SwarmOut(G)) { waiting = waitingWell = -1; return; }
            // it waits for the last attack to finish, as the warning of Wildfire does
            if (openAt < 0) { if (fx.Boss == null || !fx.Boss.MegaOn) return; openAt = Now + k.open.x * Pace; landAt = openAt + k.open.y * Pace; Clear(); }
            if (Now >= openAt && waitingWell >= 0)
            {
                Water(waitingWell); var w = HeroesFx.Cell(waitingWell); waitingWell = -1;
                Fx.Ring(FxLayer.BoardFx, w, Foam, 40, 130, 0.35f, 1.2f, true); if (!Calm) Fx.Emit(FxLayer.BoardFx, w, Drops(10, 420)); HeroesAudio.Play(SoundId.SwarmDrown, 1.5f, 0.35f, HeroesAudio.PanFor((w.x - 140) / 800f));
            }
            if (Now < landAt) return;
            int j = waiting; waiting = -1; Build(j, true); var v = fx.Boss.View; if (v != null) { if (v.Posed) v.Player.Attack(BossPoseId.Rage, 0.25f * Pace, true, 0); else v.Key(new BossPose { dy = 26, sy = 0.05f }, 0.25f, 0.08f, 0.3f); }
            HeroesAudio.Play(SoundId.SwarmFly, 0.85f, 1); fx.game.Say("It follows your swaps. Lead it into the water!", 2.6f);
        }

        /// <summary>The player swapped: the swarm sees it and goes that way.</summary>
        void Follow(string op, int was, int now)
        {
            var k = K; bool drown = op == "drown"; from = Center; to = HeroesFx.Cell(now); if (now != at) Warm(now); at = now; flyAt = Now; flyFor = (drown ? k.sink.x : k.fly) * Pace; flareAt = Now; held = 0;
            scoutsTo = Now + k.scouts.y * Pace; for (int i = 0; i < moths.Count; i++) moths[i].scout = !Calm && i < k.scouts.x;
            HeroesAudio.Play(SoundId.SwarmFly, drown ? 1.1f : Fx.Rand(0.96f, 1.06f), op == "stay" ? 0.4f : 0.75f, HeroesAudio.PanFor((to.x - 140) / 800f));
            // what it saw: a spark on the swap, and arrows running there from the swarm
            Fx.Ring(FxLayer.BoardFx, bait, k.light, 24, 84, 0.3f, 2.2f); Fx.Glow(FxLayer.BoardFx, bait, k.light, 170, 0.3f, 1.2f);
            var d = bait - from; float len = d.magnitude; int n = Mathf.FloorToInt((len - 40) / k.arrows.x); float turn = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            for (int i = 0; i < n; i++)
            {
                var p = from + d / len * (40 + (i + 0.5f) * k.arrows.x);
                foreach (bool edge in new[] { true, false })
                {
                    var it = S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Chevron), p, Vector2.one * (edge ? 74 : 52), Color.clear, FxMat.Alpha(edge ? 1 : 1.4f), k.arrows.y * Pace, (x, q) =>
                    {
                        var c = edge ? Ink : Color.Lerp(k.light, Color.white, 0.45f); c.a = Mathf.Clamp01(q / 0.15f) * Mathf.Clamp01((1 - q) / 0.45f); x.img.color = c;
                    }, Calm ? 0 : i * 0.025f * Pace, true);
                    it.rt.localRotation = Quaternion.Euler(0, 0, turn);
                }
            }
            if (was != now) Light(was);
            if (drown) Drown(k, now);
        }

        void Light(int j)
        {
            var q = fires[j] ??= new Square(); if (q.cell == j && q.lit < float.MaxValue && q.outAt == float.MaxValue) return;
            Place(q, j, false); q.lit = Now + 0.05f; var c = HeroesFx.Cell(j);
            if (!Calm) Fx.Emit(FxLayer.BoardFx, c, Fx.Embers(K.light, new Color(1, 0.3f, 0.05f)).Count(14));
        }

        void Water(int j) { well ??= new Square { water = true }; Place(well, j, true); well.lit = Now; }

        void Drown(LureTuning k, int j)
        {
            var c = HeroesFx.Cell(j); float t = k.sink.x * Pace; sinkAt = Now + t; goneAt = sinkAt + 1.3f * Pace; var r = root; well.outAt = goneAt - 0.35f;
            foreach (var m in moths) m.scout = false;
            foreach (var q in fires)
            {
                if (q == null || q.lit == float.MaxValue) continue;
                var p = HeroesFx.Cell(q.cell); q.outAt = sinkAt + 0.06f + (p - c).magnitude / Mathf.Max(1, k.wave) * Pace; float when = q.outAt - Now;
                Fx.Flip(FxLayer.BoardFx, "flip-smoke", p + new Vector2(0, 40), 290, 0.7f * Pace, new Color(0.86f, 0.95f, 1f, 0.85f), 0, 1f, when, true);
                if (!Calm) S.After(when, () => Fx.Emit(FxLayer.BoardFx, p, Drops(7, 360)), true);
            }
            S.After(t, () =>
            {
                if (r == null || !r.Alive) return;
                HeroesAudio.Play(SoundId.SwarmDrown, 1, 1, HeroesAudio.PanFor((c.x - 140) / 800f)); S.Shake(k.loud.x); S.HitStop(k.loud.y); S.PostPulse(0.6f);
                Fx.Flip(FxLayer.BoardFx, "flip-pool-splash", c + new Vector2(0, k.splash * 0.14f), k.splash, 0.8f * Pace, Color.white, 0, 1.15f, 0, true);
                Fx.Glow(FxLayer.BoardFx, c, Foam, 420, 0.22f, 1.3f);
                // the wave that puts the fires out
                for (int i = 0; i < 3; i++) Fx.Ring(FxLayer.BoardFx, c, Fx.Hdr(Foam, 0.75f - 0.2f * i), 60, 900 - 170 * i, 0.6f * Pace, 1.1f, true, i * 0.08f * Pace);
                if (!Calm) Fx.Emit(FxLayer.BoardFx, c, Drops(34, 1150));
                fx.Numbers.Pop("DROWNED!", new Vector2(Mathf.Clamp(c.x, 370, 710), c.y > HeroesFx.Cell(10).y - 10 ? c.y - 190 : c.y + 270), Color.white, 124, k.word * Pace, 60);
            }, true);
        }

        static FxBurst Drops(int n, float speed)
        {
            var b = Fx.Shards(Foam, Foam).Count(n); b.sizeMin = 22; b.sizeMax = 52; b.speedMin = speed * 0.4f; b.speedMax = speed; b.angle = 90; b.arc = 150; b.spin = 60; b.lifeMin = 0.45f; b.lifeMax = 0.8f; return b.Art("tide-drop", 1.1f);
        }

        // ---- the squares

        void Place(Square q, int j, bool water)
        {
            q.cell = j; q.on = 0; q.outAt = float.MaxValue; q.first = (int)Fx.Rand(0, Loop - 0.01f); var gem = fx.game.CellRect(j); var cell = (RectTransform)gem.parent;
            if (q.back == null) { q.back = Make(cell); q.front = Make(cell); if (q.back == null || q.front == null) return; }
            foreach (var g in new[] { q.back, q.front }) { g.transform.SetParent(cell, false); g.rectTransform.anchoredPosition = Vector2.zero; g.gameObject.SetActive(true); g.color = Color.clear; }
            q.back.transform.SetSiblingIndex(gem.GetSiblingIndex()); q.front.transform.SetSiblingIndex(gem.GetSiblingIndex() + 1);
        }

        static FlipGraphic Make(RectTransform cell)
        {
            var g = Abilities.ElementFx.Part(cell, Sheet, K.square, 1); if (g == null) return null;
            g.Set(FxArt.Tex(Sheet), FxArt.Flip(Sheet), false, false); g.Rate = 1; return g;   // rate 1: Show takes a frame, not seconds
        }

        void Draw(Square q, LureTuning k, float dt)
        {
            if (q == null || q.back == null || q.lit == float.MaxValue) return;
            bool off = Now >= q.outAt; q.on = Mathf.MoveTowards(q.on, off ? 0 : Now >= q.lit ? 1 : 0, dt / Mathf.Max(0.01f, (off ? k.burn.y : k.burn.x) * Pace));
            if (off && q.on <= 0) { Hide(q); return; }
            // whole frames only: the sheet holds four loops, and the last frame of one must not turn into the first of the next
            int f = Calm ? 3 : (int)(Now * k.fps + q.first) % Loop; q.back.Show((q.water ? Pool : FireBack) + f); q.front.Show((q.water ? Lip : FireFront) + f);
            float grow = Calm ? 1 : Ease.OutBack(q.on, 1.6f), flare = leaveAt >= 0 && !q.water ? 0.25f * Mathf.Clamp01(1 - (leaveAt - Now) / 0.6f) : 0; var c = q.water ? k.water : k.fire; c.a = Mathf.Clamp01(q.on * 2.5f);
            q.back.color = q.front.color = c;
            // fire grows up from its foot, water opens from its middle
            var s = q.water ? new Vector3(grow, grow, 1) : new Vector3(1, Mathf.Max(0.05f, grow) * (1 + flare), 1); var p = new Vector2(0, q.water ? 0 : -(1 - s.y) * k.square * 0.37f);
            foreach (var g in new[] { q.back, q.front }) { g.rectTransform.localScale = s; g.rectTransform.anchoredPosition = p; }
        }

        // ---- the moths

        void Build(int j, bool dive)
        {
            var k = K; at = j; from = to = HeroesFx.Cell(j); flyAt = Now - 9; flyFor = 0.01f; root = S.Group(FxLayer.BoardFx, Vector2.zero, 99999f, null, 0, true); root.go.name = "Swarm"; root.rt.SetAsFirstSibling();
            Warm(j);
            stepBack = Kid(FxTex.Get(FxShape.Chevron), FxMat.Alpha(1)); stepArrow = Kid(FxTex.Get(FxShape.Chevron), FxMat.Alpha(1.4f));
            var outline = FxArt.Usable("cinder-moth-glow") ? FxArt.Get("cinder-moth-glow") : FxTex.Get(FxShape.Glow); float tall = FxArt.Usable("cinder-moth-glow") ? 1 / FxArt.Aspect("cinder-moth-glow") : 1;
            for (int i = 0; i < k.moths; i++)
            {
                float share = (i + 0.5f) / k.moths; var m = new Moth
                {
                    a = share * Mathf.PI * 2 + Fx.Rand(-0.25f, 0.25f), r = Fx.Rand(k.orbit.x, k.orbit.y), spin = Fx.Rand(k.turns.x, k.turns.y) * Mathf.PI * 2 * (i % 5 == 4 ? -1 : 1), wob = Fx.Rand(0, 6.28f),
                    size = Mathf.Lerp(k.size.x, k.size.y, Mathf.Pow(Fx.Rand(0, 1), 1.5f)), k = Fx.Rand(k.follow.x, k.follow.y), phase = Fx.Rand(0, 4), leave = dive ? Now + share * k.dive.x * Pace : 0
                };
                m.glow = Kid(outline, FxMat.Add(k.bright.y)); m.body = Kid(null, FxMat.Alpha(k.bright.x)); m.glow.rectTransform.sizeDelta = new Vector2(m.size * 1.22f, m.size * 1.22f * tall);
                float cell = m.size * 1.1f; m.body.rectTransform.sizeDelta = new Vector2(cell, cell / FxArt.Aspect("cinder-moth", 4)); m.body.rectTransform.pivot = new Vector2(0.5f, 0.73f);
                m.at = dive && !Calm ? fx.BossCentre + new Vector2(Fx.Rand(-130, 130), Fx.Rand(-60, 110)) : from + Place(m, 1); m.up = dive && !Calm ? 0 : 1; moths.Add(m);
            }
        }

        /// <summary>The ground under the gem on this square turns hot: that is where the swarm is. The square before it cools down.</summary>
        void Warm(int j)
        {
            (heat, cooling) = (cooling, heat); var gem = fx.game.CellRect(j); var cell = (RectTransform)gem.parent;
            if (heat == null) { var go = new GameObject("heat", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); heat = go.GetComponent<Image>(); heat.sprite = UiKit.Rounded(28); heat.type = Image.Type.Sliced; heat.material = FxMat.Alpha(1.1f); heat.raycastTarget = false; heat.rectTransform.sizeDelta = Vector2.one * 184; }
            heat.transform.SetParent(cell, false); heat.rectTransform.anchoredPosition = Vector2.zero; heat.transform.SetSiblingIndex(gem.GetSiblingIndex()); heat.color = Color.clear; heat.gameObject.SetActive(true);
        }

        Image Kid(Sprite sp, Material mat)
        {
            var go = new GameObject("moth", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); var r = (RectTransform)go.transform; r.SetParent(root.rt, false); r.anchorMin = r.anchorMax = Vector2.zero;
            var im = go.GetComponent<Image>(); im.sprite = sp; im.material = mat; im.raycastTarget = false; im.color = Color.clear; return im;
        }

        /// <summary>A moth's place round the middle: a square track with round corners, so it runs along the edges and not over the gem.</summary>
        static Vector2 Place(Moth m, float wide)
        {
            float c = Mathf.Cos(m.a), s = Mathf.Sin(m.a), q = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 4) + Mathf.Pow(Mathf.Abs(s), 4), -0.25f), r = (m.r + 9 * Mathf.Sin(m.a * 3 + m.wob)) * wide; return new Vector2(c, s) * q * r;
        }

        Vector2 Center { get { float t = Mathf.Clamp01((Now - flyAt) / flyFor); return Vector2.Lerp(from, to, 1 - (1 - t) * (1 - t)); } }   // fast off the mark: it answers the swap at once

        void Fly(LureTuning k, float dt)
        {
            bool calm = Calm; var mid = Center + leanBy; float speed = calm ? 0.15f : 1, flare = Mathf.Clamp01(1 - (Now - flareAt) / 0.5f), wide = 1;
            bool under = sinkAt >= 0 && Now >= sinkAt; float down = under ? Mathf.Clamp01((Now - sinkAt) / (k.sink.y * Pace)) : 0;
            bool gone = leaveAt >= 0 && Now >= leaveAt - 0.16f; float off = gone ? Mathf.Clamp01((Now - leaveAt + 0.16f) / 0.22f) : 0;
            if (leaveAt >= 0) { wide = Mathf.Lerp(1, 0.6f, 1 - Mathf.Clamp01((leaveAt - Now) / 0.5f)); speed *= 2; }
            if (gone) mid = Vector2.Lerp(to, HeroesFx.Card(leaveCol), Ease.InQuad(off));
            seen = Mathf.MoveTowards(seen, orphan > 0.5f ? 0 : 1, dt * 3);
            foreach (var m in moths)
            {
                m.a += m.spin * dt * speed * (1 + 1.5f * flare + 3 * down); bool sent = m.scout && Now < scoutsTo; float show;
                var want = sent ? bait + Place(m, 0.42f) : mid + Place(m, wide * (1 - down)); var old = m.at;
                if (m.leave > Now) { m.up = 0; continue; }
                if (m.leave > 0)
                {
                    // out of the boss and down, on a bend, each at its own time
                    float t = Mathf.Clamp01((Now - m.leave) / (k.dive.y * Pace)); if (m.goes < 0) { m.goes = 1; m.dir = m.at; }
                    var a = m.dir; var bend = (a + want) / 2 + new Vector2((m.phase - 2) * 130, 60); float q = t * t * (3 - 2 * t); m.at = calm ? want : Vector2.Lerp(Vector2.Lerp(a, bend, q), Vector2.Lerp(bend, want, q), q); m.up = Mathf.Clamp01(t * 6); if (t >= 1) { m.leave = 0; m.dir = Vector2.up; }
                }
                else m.at = calm ? want : Vector2.Lerp(m.at, want, 1 - Mathf.Exp(-(sent ? 24 : under || gone ? 30 : m.k) * dt / Pace));
                show = m.up * seen * (1 - Mathf.Clamp01((down - 0.55f) / 0.45f)) * (1 - Mathf.Clamp01((off - 0.7f) / 0.3f)); if (calm && Now - flyAt < 0.25f) show *= Mathf.Clamp01((Now - flyAt) / 0.25f);
                var v = m.at - old; float turn = v.sqrMagnitude > 0.05f ? Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - 90 : m.body.rectTransform.localEulerAngles.z; var rot = Quaternion.Euler(0, 0, turn);
                int f = calm ? 1 : Flap[(int)(Now * 15 + m.phase) & 3]; float size = (1 - 0.65f * down) * (sent ? 1.12f : 1);
                var br = m.body.rectTransform; br.anchoredPosition = m.at; br.localRotation = rot; br.localScale = Vector3.one * size; m.body.sprite = FxArt.Get("cinder-moth", f);
                var gr = m.glow.rectTransform; gr.anchoredPosition = m.at; gr.localRotation = rot; gr.localScale = new Vector3(WingShare[f] * size, size, 1);
                var c = Color.Lerp(k.tint, new Color(0.25f, 0.45f, 0.75f), down); c.a = show; m.body.color = c; var l = Color.Lerp(k.light, Foam, down); l.a = show * Mathf.Clamp01(k.glow * (0.75f + 0.5f * flare)); m.glow.color = l;
            }
            bool last = G.boss.Timer <= 1 && sinkAt < 0; float beat = calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(Now * (last ? 10 : 3)); int up = 0; foreach (var m in moths) if (m.leave <= Now) up++;
            var h = k.heat; float there = Mathf.Clamp01((Now - flyAt) / flyFor); h.a *= seen * (0.75f + 0.25f * beat + (last ? 0.1f : 0)) * up / Mathf.Max(1, moths.Count) * (1 - down) * (1 - off) * there; heat.color = h;
            if (cooling != null) { var o = cooling.color; o.a = Mathf.MoveTowards(o.a, 0, dt * 3); cooling.color = o; if (o.a <= 0) cooling.gameObject.SetActive(false); }
        }

        // ---- a swap is held: it leans that way and an arrow shows the square it would go to

        /// <summary>How far the swarm's middle is pulled toward its next square. The moths themselves wander too much to read it from them.</summary>
        public Vector2 LeanBy => leanBy;
        Vector2 leanBy;
        void Lean(LureTuning k, float dt)
        {
            int next = -1; if (sinkAt < 0 && leaveAt < 0 && Now - flyAt > flyFor && fx.game.HeldSwap(out int a, out int b)) next = Rules.SwarmStep(at, a, b); bool goes = next >= 0 && next != at;
            var here = HeroesFx.Cell(at); var d = goes ? (HeroesFx.Cell(next) - here).normalized : Vector2.zero; held = Mathf.MoveTowards(held, goes ? 1 : 0, dt / 0.12f);
            leanBy = Calm ? Vector2.zero : Vector2.Lerp(leanBy, d * k.lean, 1 - Mathf.Exp(-14 * dt));
            if (goes)
            {
                var rot = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); var p = here + (HeroesFx.Cell(next) - here) * 0.62f + d * (Calm ? 0 : 7 * Mathf.Sin(Now * 9));
                foreach (var im in new[] { stepBack, stepArrow }) { im.rectTransform.anchoredPosition = p; im.rectTransform.localRotation = rot; }
                stepBack.rectTransform.sizeDelta = Vector2.one * 104; stepArrow.rectTransform.sizeDelta = Vector2.one * 78; stepArrow.color = next == Well ? Foam : Color.Lerp(k.light, Color.white, 0.4f); stepBack.color = Ink;
            }
            var c = stepArrow.color; c.a = held; stepArrow.color = c; c = stepBack.color; c.a = held; stepBack.color = c; stepBack.transform.SetAsLastSibling(); stepArrow.transform.SetAsLastSibling();
        }
    }
}
