using System;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// banish (Wren Gloamweaver, Eclipse), as laid out in Build plan A of docs/vfx-ideas-1.md. Every gem of her own colour
    /// breaks, and that colour stops falling for pow swaps. One gold thread tells it: drawn between her shuttle and her free
    /// hand, thrown at the board, run through every gem of her colour from left to right in step with the shadow that shells
    /// them, carried on to the boss, pulled tight, and snapped at the hit (<see cref="Thread"/>, numbers in ShatterTuning).
    /// Shatter itself cannot be wrapped as it is: it shells the most common colour, which is often not hers, so this class
    /// drives the same pieces (ShatterSig) with her colour. The blast event of kind 5 breaks the shells (BoardLook).
    /// Impact (0.9): the thread parts in the middle and its ends whip back to her and to the boss, the shells crack, and a
    /// violet contact arc lands on the boss. One loose end flies to the ban row of the boss plate and ties a knot there, with three
    /// moths after it. The line "No Dusk gems for 6 swaps" is stamped over the board between its first two rows
    /// (<see cref="LineAt"/>, read from the cells).
    /// The moon (<see cref="EclipseMoon"/>) slides over the board with the thread and covers it at the hit, its light standing out
    /// round it; only her gems shine through. When the rules take them they fly apart (flip-dusk-shatter), and the moon shrinks into
    /// the ban row of the boss plate as the sign that the colour stays away. Without the painted moon the older soft shadow crosses
    /// the board and a loose end of the thread ties a knot at the ban row.
    /// No gems of her colour: the thread snaps in her hands, and the loose piece goes straight for the boss.
    /// Fast effects: fewer particles and no moths. Reduced motion: no shadow and no whip; the thread fades in over the gems
    /// with its knots and fades as they break.
    /// A Lab preview breaks the shells itself after Shatter's wait and pops no number.
    /// </summary>
    public sealed class Banish : AbilityFx
    {
        public override string Kind => "banish";
        /// <summary>The thread stays tied to the shuttle in the band and goes over to her figure in the row by itself.</summary>
        public override bool LeavesFromRow => false;
        readonly List<int> targets = new List<int>();
        FxItem sweep, edge; Thread thread; EclipseMoon moon; bool wispy;
        static float MidY => (HeroesFx.Cell(0).y + HeroesFx.Cell(20).y) * 0.5f;

        static void Own(Game g, int c, List<int> cells)
        {
            cells.Clear();
            if (g == null || g.gems == null) return;
            for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == c) cells.Add(j);
        }

        public override void Begin(CineShot s)
        {
            var u = Tuning<ShatterTuning>.I;
            Own(s.G, s.c, targets);
            ShatterSig.Clear();
            sweep = edge = null; thread = null; wispy = false;
            moon = s.S != null ? EclipseMoon.Rise(s, u) : null;   // before the shells, so the gems it dooms shine on it
            ShatterSig.Build(targets, u, s.c, moon != null);
            if (moon != null) ShatterSig.Hold(moon.Go);
            if (s.S == null) return;
            thread = new Thread(s, u, targets);
            if (s.Calm || moon != null) return;   // no shadow sliding across the board
            sweep = s.Own(s.S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), new Vector2(-2000, MidY + u.sweepY), u.sweepSize, Fx.Hdr(u.sweepColour, 0), FxMat.Alpha(), 9f, null, 0, true));
            edge = s.Own(s.S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), new Vector2(-2000, MidY + u.sweepY), new Vector2(u.edgeWidth, u.sweepSize.y * 0.8f), Fx.Hdr(u.edgeColour, 0), FxMat.Alpha(), 9f, null, 0, true));
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;
            var u = Tuning<ShatterTuning>.I;
            float k = s.Win(u.sweepTime.x, u.sweepTime.y);
            if (s.Calm) { if (k > 0) ShatterSig.Show(float.MaxValue); return; }
            float x = Thread.SweepX(u, k);
            if (k > 0 && !wispy && moon == null) { wispy = true; Wisps(s, u); }
            float on = s.Win(u.sweepTime.x, u.sweepTime.x + 0.04f) * (1 - s.Win(u.sweepTime.y - 0.03f, u.sweepTime.y));
            if (sweep != null && sweep.Alive) { sweep.rt.anchoredPosition = new Vector2(x, MidY + u.sweepY); sweep.img.color = Fx.Hdr(u.sweepColour, u.sweepAlpha * on); }
            if (edge != null && edge.Alive) { edge.rt.anchoredPosition = new Vector2(x + u.sweepSize.x * 0.3f, MidY + u.sweepY); edge.img.color = Fx.Hdr(u.edgeColour, u.edgeAlpha * on); }
            if (k > 0) ShatterSig.Show(x);
            ShatterSig.Pull(s.Win(u.tightTime.x, u.tightTime.y) * u.tightShrink);
            if (thread == null) return;
            if (s.At(thread.Thrown, "thread.trail"))
            {
                var g = Fx.Glints(Color.white, u.threadGold);
                g.rate = u.threadGlints; g.start = 4; g.lifeMin = 0.3f; g.lifeMax = 0.6f; g.speedMin = 10; g.speedMax = 70; g.sizeMin = 18; g.sizeMax = 44; g.gravity = 140; g.radius = 10;
                s.Trail(FxLayer.Impact, () => thread.Head, g.Art("sun-glint", 1.4f, 1.3f), u.threadBoss);
            }
            if (targets.Count == 0 && s.At(u.threadNoGems - 0.03f, "thread.none")) Snap(s, u, thread.InHand, thread.HandsAlong, 8);
        }

        /// <summary>Wisps that ride the front of the shadow over the board, their tips trailing back, so it reads as living shadow and not as a dark bar.</summary>
        static void Wisps(CineShot s, ShatterTuning u)
        {
            float life = s.Real(u.sweepTime.x, u.sweepTime.y) + 0.12f; int n = Mathf.Max(0, u.edgeWisps);
            for (int i = 0; i < n; i++)
            {
                int j = i; float y = MidY + u.sweepY + u.sweepSize.y * 0.8f * (n > 1 ? i / (n - 1f) - 0.5f : 0), w = u.edgeWisp.x * (i % 2 == 0 ? 1 : 0.8f);
                var it0 = s.Own(Fx.Flip(FxLayer.BoardFx, "flip-shadow-wisp", new Vector2(-2000, y), w, life, new Color(1, 1, 1, u.edgeWisp.y), 90 + (i % 2 == 0 ? 8 : -8), 1.1f, 0, true, (it, g, p) =>
                    it.rt.anchoredPosition = new Vector2(Thread.SweepX(u, s.Win(u.sweepTime.x, u.sweepTime.y)) + u.sweepSize.x * (0.34f - 0.07f * (j % 2)), y + 14 * Mathf.Sin(it.age * 9 + j * 2))));
                if (it0 == null) return;
                it0.rt.pivot = new Vector2(0.5f, 0.1f); if (i % 2 == 1) it0.rt.localScale = new Vector3(-1, 1, 1);
            }
        }

        /// <summary>Where the thread parts: a violet cut that sweeps across it (HeroHitTuning.wrenSnap), or the painted dusk-snap (two frayed ends with a star between) laid along the thread
        /// when the file is there, with gold glints either way.</summary>
        static void Snap(CineShot s, ShatterTuning u, Vector2 at, Vector2 along, int glints)
        {
            var cut = HeroHits.Sheet(HeroHits.Looks.wrenSnap, at, along); if (cut != null) cut.rt.localRotation = Quaternion.Euler(0, 0, Level(along) + 90);   // across the thread
            var art = cut != null ? null : FxArt.Pick("dusk-snap");
            if (art != null)
            {
                var full = new Vector2(u.snapArt.x, u.snapArt.x / FxArt.Aspect("dusk-snap")); float hold = Mathf.Min(0.9f, u.snapArt.z / Mathf.Max(0.01f, u.snapArt.y));
                var it0 = s.S.Sprite(FxLayer.Impact, art, at, full, Color.white, FxMat.Add(u.snapBright), u.snapArt.y, (it, p) =>
                {
                    it.rt.sizeDelta = full * (0.7f + 0.3f * Ease.OutCubic(Mathf.Clamp01(p * 4))); it.img.color = new Color(1, 1, 1, 1 - Ease.InQuad(Ease.Win(p, hold, 1)));
                }, 0, true);
                it0.rt.localRotation = Quaternion.Euler(0, 0, Level(along));
            }
            else if (cut == null) Fx.Glow(FxLayer.Impact, at, u.threadGold, 220, 0.2f, 1.4f);
            var b = Fx.Glints(Color.white, u.threadGold).Count(glints); b.speedMin = 120; b.speedMax = 420; b.lifeMin = 0.35f; b.lifeMax = 0.6f; b.sizeMin = 24; b.sizeMax = 56; b.gravity = 500; b.real = true;
            Fx.Emit(FxLayer.Impact, at, s.Ruled(b.Art("sun-glint", 1.4f, 1.3f)));
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<ShatterTuning>.I;
            // a Lab preview's event carries made-up cells and a made-up colour; it keeps the gems the wind-up marked
            bool real = sp != null && !s.preview;
            int c = Mathf.Clamp(real && sp.Has("from") ? sp.Int("from") : s.c, 0, 4);
            var cells = real ? sp.Ints("cells") : null;
            if (cells != null && !Same(cells, targets))
            {
                targets.Clear(); targets.AddRange(cells); ShatterSig.Build(targets, u, c, moon != null); if (moon != null) { moon.Stay(); ShatterSig.Hold(moon.Go); }
                if (thread != null) { thread.Release(); thread = new Thread(s, u, targets); }
            }
            if (!s.Calm) ShatterSig.Pull(u.tightShrink);
            ShatterSig.Crack();

            var boss = s.Boss;
            var dir = thread != null ? boss - thread.LastGem : Vector2.up; dir = dir.sqrMagnitude < 1 ? Vector2.up : dir.normalized;
            s.S.Shake(3, dir); s.S.HitStop(1);
            Slash(s, u, boss, dir);
            if (!s.Calm)
            {
                s.S.PostPulse(0.6f);
                if (thread != null && targets.Count > 0) Snap(s, u, thread.Cut, thread.CutAlong, u.snapGlints);
                if (u.hitShards > 0)
                {
                    var b = Fx.Shards(u.shellColour, s.core).Count(u.hitShards); b.angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg; b.arc = 200; b.radius = 50;
                    Fx.Emit(FxLayer.Impact, boss, s.Ruled(b.Art("dusk-shard", 1f, 1.8f)));
                }
                if (!HeroHits.Has(HeroHits.Looks.wren)) ElementFx.Wisps(FxLayer.Impact, boss, u.cutWisp, 1, 0);   // shadow rises out of the cut
                // a light push the way the thread came in; the recoil that comes with the number adds to it
                var view = s.fx.Boss != null ? s.fx.Boss.View : null;
                if (view != null) view.Key(new BossPose { dx = dir.x * u.bossPush, dy = dir.y * u.bossPush * 0.5f, rot = -Mathf.Sign(dir.x) * 1.5f }, 0.05f, 0.04f, 0.35f);
            }

            if (s.preview || sp == null)
            {
                var list = new List<int>(targets); var board = s.fx != null ? s.fx.Board : null;
                s.S.After(u.previewBreak, () => ShatterSig.Break(board, list, null, c), true);
            }
            if (moon != null) { moon.Sign = s.G != null && s.G.ban != null && s.G.ban.C == c; if (targets.Count == 0) s.S.After(0.35f, moon.Go, true); }
            else if (s.G != null && s.G.ban != null && s.G.ban.C == c) TieBan(s, u, thread != null ? thread.Cut : s.Card);
            BanLine(s, c);
            AbilityNotes.Show(s, sp);
        }

        /// <summary>The angle of a direction as a line, -90 to 90, so a picture laid on it is never upside down.</summary>
        static float Level(Vector2 d) { float a = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; return a > 90 ? a - 180 : a < -90 ? a + 180 : a; }

        static bool Same(IReadOnlyList<int> a, List<int> b)
        {
            if (a.Count != b.Count) return false;
            foreach (int j in a) if (!b.Contains(j)) return false;
            return true;
        }

        /// <summary>The cut on the boss: the violet contact arc, pushing the way the thread came in. Without that file the painted
        /// dusk-slash, or a violet streak. Reduced motion fades it in place.</summary>
        static void Slash(CineShot s, ShatterTuning u, Vector2 at, Vector2 dir)
        {
            if (FxArt.Usable("fx-contact-arc"))
            {
                HeroHits.Struck(s, HeroHits.Looks.wren, at, dir, "fx-contact-arc", 3, u.contactBack, u.edgeColour, u.contact);
                return;
            }
            bool calm = s.Calm; var art = FxArt.Get("dusk-slash");
            Color col = art != null ? Color.white : u.edgeColour;
            float w = u.slashSize, h = art != null ? w / Mathf.Max(0.1f, FxArt.Aspect("dusk-slash")) : w * 0.14f;
            var it0 = s.S.Sprite(FxLayer.Impact, art != null ? art : FxTex.Get(FxShape.Streak), at, new Vector2(w, h), Fx.Hdr(col, calm ? 0 : 1), FxMat.Add(u.slashBright), calm ? 0.6f : u.slashLife, (it, p) =>
            {
                if (!calm)
                {
                    float k = Ease.OutCubic(p * 2.5f);
                    it.rt.anchoredPosition = at + dir * Mathf.Lerp(-90, 50, k); it.rt.sizeDelta = new Vector2(w * Mathf.Lerp(0.6f, 1, k), h);
                }
                it.img.color = Fx.Hdr(col, calm ? Ease.Bump(p, 0.3f) : 1 - Ease.InQuad(p));
            });
            it0.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90);
        }

        // ------------------------------------------------------------------ the rule stays

        /// <summary>
        /// One loose end flies from where the thread parted to the ban row of the boss plate (read from BossPlateTuning, where
        /// the HUD draws "No Dusk gems: 6 swaps") and ties a knot at its left end; with full effects three moths follow.
        /// Real time and not owned by the shot, so it ends the same way in the fast cutscene.
        /// </summary>
        static void TieBan(CineShot s, ShatterTuning u, Vector2 from)
        {
            var bp = Tuning<BossPlateTuning>.I;
            var tag = bp.statusPos + bp.statusSize / 2 + u.tagKnot;
            bool calm = s.Calm; float wait = u.tagDelay, fly = u.tagFly, hold = u.tagHold, size = u.knotSize * 1.3f;
            var g = s.S.Group(FxLayer.Impact, Vector2.zero, wait + fly + hold + 0.3f, null, 0, true);
            SiphonSig.Anchor(g.rt);
            var gfx = calm ? null : ThreadGfx.New(g.rt, u);
            if (gfx != null) gfx.name = "loose end";
            var knot = Knot(g.rt, tag, size); knot.color = Color.clear;
            var bend = Vector2.Lerp(from, tag, 0.5f) + new Vector2(from.x < HeroesFx.W / 2 ? -260 : 260, 0);
            g.tick = (it, _) =>
            {
                float a = Ease.Win(it.age, wait, wait + fly), gone = Ease.Win(it.age, it.life - 0.3f, it.life);
                if (gfx != null)
                {
                    gfx.Begin();
                    float head = Ease.InOutSine(a), tail = Ease.InOutSine(Mathf.Clamp01((it.age - wait - 0.1f) / fly));
                    if (head > tail)
                        for (int i = 0; i <= 14; i++)
                        {
                            float e = i / 14f, q = Mathf.Lerp(tail, head, e);
                            var d = SiphonSig.BezD(from, bend, tag, q); var side = new Vector2(-d.y, d.x).normalized;
                            gfx.Add(SiphonSig.Bez(from, bend, tag, q) + side * (14 * Mathf.Sin(e * 8 + it.age * 22) * (1 - e)), Mathf.Min(1, e * 4), e);
                        }
                    gfx.Done(1);
                }
                float tied = calm ? Ease.Win(it.age, wait, wait + 0.3f) : Ease.Win(it.age, wait + fly - 0.03f, wait + fly + 0.1f);
                knot.color = new Color(1, 1, 1, Mathf.Min(1, tied * 2) * (1 - gone));
                knot.rectTransform.sizeDelta = KnotBox(size) * (calm ? 1 : Mathf.Lerp(1.9f, 1, Ease.OutBack(tied)));
            };
            if (calm || s.Fast) return;
            var b = Tuning<BanTuning>.I;
            for (int i = 0; i < u.tagMoths; i++)
                BanSig.Moth(s, b, from, tag + new Vector2(-50 + 45 * i, i == 1 ? -34 : 26), (i - 1) * 160 + 120, 0.08f + 0.025f * i, 0.16f, b.mothSize * 0.75f, false, null);
        }

        static Sprite knotSprite;

        /// <summary>A small gold knot: the painted dusk-knot-small, or a drawn figure of eight with a dark rim.</summary>
        public static Image Knot(RectTransform parent, Vector2 at, float size, Vector2 along = default)
        {
            var art = FxArt.Pick("dusk-knot-small");
            var im = SiphonSig.Part(parent, art != null ? art : KnotSprite(), at, KnotBox(size), Color.white, FxMat.Alpha());
            if (along.sqrMagnitude > 1) im.rectTransform.localRotation = Quaternion.Euler(0, 0, Level(along));
            return im;
        }
        /// <summary>Size of a knot: the painted one is a long knot with a bit of thread each side, so it keeps that shape.</summary>
        public static Vector2 KnotBox(float size)
        {
            float a = FxArt.Usable("dusk-knot-small") ? FxArt.Aspect("dusk-knot-small") : 1;
            return new Vector2(size * Mathf.Sqrt(a), size / Mathf.Sqrt(a)) * (a > 1.01f ? 1.15f : 1);
        }

        static Sprite KnotSprite()
        {
            if (knotSprite != null) return knotSprite;
            const int N = 72, steps = 48;
            var line = new Vector2[steps + 1];   // the two loops, then a loose end to each side
            for (int i = 0; i <= steps; i++)
            {
                float t = Mathf.Lerp(-0.7f, 2 * Mathf.PI + 0.7f, (float)i / steps);
                line[i] = new Vector2(0.62f * Mathf.Sin(t) + (t < 0 ? t * 0.5f : t > 2 * Mathf.PI ? (t - 2 * Mathf.PI) * 0.5f : 0), 0.44f * Mathf.Sin(2 * t));
            }
            var px = new Color32[N * N]; var gold = new Color(1f, 0.83f, 0.42f); var rim = new Color(0.2f, 0.07f, 0.14f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var p = new Vector2((x + 0.5f) / N * 2 - 1, (y + 0.5f) / N * 2 - 1); float d = 9;
                    for (int i = 0; i < steps; i++)
                    {
                        var ab = line[i + 1] - line[i]; float q = Mathf.Clamp01(Vector2.Dot(p - line[i], ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                        d = Mathf.Min(d, (p - line[i] - ab * q).magnitude);
                    }
                    var c = Color.Lerp(gold, rim, Mathf.Clamp01((d - 0.11f) / 0.05f)); c.a = 1 - Mathf.Clamp01((d - 0.19f) / 0.05f);
                    px[y * N + x] = c;
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "banish_knot", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px); tex.Apply(false, true);
            knotSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect); knotSprite.name = "banish_knot";
            return knotSprite;
        }

        // Ban's line (Ban.BanLine), with the swaps from the rules' ban when it is on, else the ability's pow.
        static void BanLine(CineShot s, int c)
        {
            var nums = s.fx != null ? s.fx.Numbers : null; if (nums == null || s.S == null) return;
            var b = Tuning<BanTuning>.I; var g = s.G;
            int swaps = g != null && g.ban != null && g.ban.C == c ? g.ban.Left : s.sp != null ? (int)s.sp.Pow : 0;
            string text = "No " + Data.Cols[c].Name + " gems" + (swaps > 0 ? " for " + swaps + (swaps == 1 ? " swap" : " swaps") : "");
            var col = Color.Lerp(HeroesPalette.Glow(c), Color.white, b.lineWhite);
            s.S.After(b.lineDelay, () => StampLine(nums, text, col, b.lineBrief), true);   // short: the row and the boss plate say it too, and the gems under it are in play
        }

        /// <summary>The ban line on its dark bar, the same colour as the bar behind the HUD's cast note ("Healed 22%"), so it reads on
        /// the gems. The bar follows the words: their width, their pop and their fade. Ban.BanLine uses it too.</summary>
        internal static void StampLine(DamageNumbers nums, string text, Color col, float life = 0)
        {
            var S = FxStage.I; if (S == null || nums == null) return;
            var b = Tuning<BanTuning>.I;
            var line = nums.Stamp(text, LineAt, col, b.lineSize, life > 0 ? life : b.lineLife, b.lineOutline); var words = line != null ? line.data as TMPro.TextMeshProUGUI : null;
            if (words == null) return;
            var back = Tuning<HeroesGameHudTuning>.I.noteColour; float wide = words.GetPreferredValues(text).x;
            var bar = S.Sprite(FxLayer.Numbers, null, LineAt, new Vector2(wide + b.lineBarPad.x * 2, b.lineSize + b.lineBarPad.y * 2), Fx.Hdr(back, 0), FxMat.Alpha(), b.lineLife, (it, p) =>
            {
                if (words == null) { it.img.color = Fx.Hdr(back, 0); return; }
                it.rt.anchoredPosition = line.rt.anchoredPosition; it.rt.localScale = new Vector3(1, Mathf.Min(1, it.age / 0.08f), 1);
                it.img.color = Fx.Hdr(back, back.a * words.color.a);
            }, 0, true);
            int at = line.rt.GetSiblingIndex(); if (bar.rt.parent == line.rt.parent) bar.rt.SetSiblingIndex(at);   // just under the words
        }

        /// <summary>
        /// Where the ban line shows: over the board, between its first and second rows, read from the board's own cells
        /// so it moves with the layout (BanTuning.lineAt is a fixed canvas point from before the board moved down).
        /// </summary>
        internal static Vector2 LineAt => new Vector2(HeroesFx.Cell(2).x, Mathf.Lerp(HeroesFx.Cell(2).y, HeroesFx.Cell(7).y, 0.7f));

        public override float ResultShotDelay => 0.5f;
    }

    /// <summary>
    /// Wren's gold thread, from her hands to the snap. Its points: her shuttle (it slides on to her figure in the row as the
    /// band shuts, so somebody still holds it), every gem of her colour from left to right and top to bottom, and the boss.
    /// The end reaches each gem when the shadow does. It is not owned by the shot, because the knots, and under Reduced
    /// motion the thread itself, stay until the rules take the gems: ShatterSig lets it go with the shells. If the shot is
    /// cut before the hit it lets itself go.
    /// </summary>
    public sealed class Thread
    {
        readonly CineShot s; readonly ShatterTuning u; readonly FxItem group; readonly ThreadGfx gfx;
        readonly List<Vector2> nodes = new List<Vector2>(); readonly List<float> times = new List<float>();
        readonly List<Image> knots = new List<Image>();
        readonly List<Vector2> pts = new List<Vector2>(); readonly List<float> us = new List<float>(), run = new List<float>();
        readonly int gems; readonly bool calm;
        float snapAt = -1, releasedAt = -1; Vector2 hand;

        /// <summary>The end of the thread now, play px.</summary>
        public Vector2 Head { get; private set; }
        /// <summary>The last gem it runs through before the boss (her figure in the row when there is none).</summary>
        public Vector2 LastGem => gems > 0 ? nodes[gems] : HeroesFx.Card(s.slot);
        /// <summary>Where it parts: half way between the two middle gems, the gem itself when there is one, else half way to the boss.</summary>
        public Vector2 Cut => gems == 0 ? (HeroesFx.Card(s.slot) + nodes[1]) / 2 : gems == 1 ? nodes[1] : (nodes[(gems + 1) / 2] + nodes[(gems + 1) / 2 + 1]) / 2;
        /// <summary>The way the thread runs there.</summary>
        public Vector2 CutAlong => gems == 0 ? nodes[1] - HeroesFx.Card(s.slot) : nodes[(gems + 1) / 2 + 1] - nodes[(gems + 1) / 2];
        /// <summary>The way the piece between her hands runs.</summary>
        public Vector2 HandsAlong => Shuttle - Hand;
        /// <summary>Middle of the piece between her hands.</summary>
        public Vector2 InHand => (Shuttle + Hand) / 2;
        /// <summary>Story time it is thrown.</summary>
        public float Thrown => gems == 0 ? u.threadNoGems : u.threadThrow;

        /// <summary>X of the shadow's middle at sweep progress k.</summary>
        public static float SweepX(ShatterTuning u, float k) => Mathf.Lerp(HeroesFx.Cell(0).x - u.sweepOver, HeroesFx.Cell(4).x + u.sweepOver, Ease.InOutSine(k));
        /// <summary>Story time the shadow's middle reaches x (the inverse of <see cref="SweepX"/>).</summary>
        public static float SweepTime(ShatterTuning u, float x)
        {
            float f = Mathf.InverseLerp(HeroesFx.Cell(0).x - u.sweepOver, HeroesFx.Cell(4).x + u.sweepOver, x);
            return Mathf.Lerp(u.sweepTime.x, u.sweepTime.y, Mathf.Acos(1 - 2 * f) / Mathf.PI);
        }

        /// <summary>The cells in the order the thread runs through them: by column, then from the top, so it never doubles back.</summary>
        public static List<int> Order(IEnumerable<int> cells)
        {
            var list = new List<int>(cells);
            list.Sort((a, b) => a % 5 != b % 5 ? (a % 5).CompareTo(b % 5) : a.CompareTo(b));
            return list;
        }

        /// <summary>Story time the thread reaches each ordered cell: the shadow's time for that column, the gems of one column spread out before the next.</summary>
        public static List<float> Times(ShatterTuning u, List<int> ordered)
        {
            var t = new List<float>();
            for (int i = 0; i < ordered.Count;)
            {
                int n = i; while (n < ordered.Count && ordered[n] % 5 == ordered[i] % 5) n++;
                float x = HeroesFx.Cell(ordered[i]).x, from = SweepTime(u, x), step = HeroesFx.Cell(1).x - HeroesFx.Cell(0).x;
                float span = (SweepTime(u, x + step) - from) * 0.85f;
                for (int m = i; m < n; m++) t.Add(from + span * (m - i) / (n - i));
                i = n;
            }
            return t;
        }

        public Thread(CineShot s, ShatterTuning u, List<int> cells)
        {
            this.s = s; this.u = u; calm = s.Calm;
            var order = Order(cells); gems = order.Count;
            nodes.Add(Vector2.zero); times.Add(Thrown);
            foreach (int j in order) nodes.Add(HeroesFx.Cell(j));
            times.AddRange(Times(u, order));
            nodes.Add(s.Boss); times.Add(u.threadBoss);
            group = s.S.Group(FxLayer.Impact, Vector2.zero, Mathf.Max(3f, u.shellMaxLife), Tick, 0, true);
            SiphonSig.Anchor(group.rt);
            gfx = ThreadGfx.New(group.rt, u);
            for (int i = 1; i <= gems; i++) { var k = Banish.Knot(group.rt, nodes[i], u.knotSize, nodes[i + 1] - nodes[i]); k.color = Color.clear; knots.Add(k); }
            ShatterSig.Hold(Release);
        }

        /// <summary>Lets go of it: it fades and is gone.</summary>
        public void Release() { if (releasedAt < 0 && group.Alive) releasedAt = group.age; }

        Vector2 Shuttle => s.Prop(s.LaunchProp);
        Vector2 Hand
        {
            get
            {
                if (s.look != null) foreach (var p in s.look.props) if (p.name == "hand") return s.Prop("hand");
                return Shuttle + new Vector2(-380, -120);   // another hero with this kind
            }
        }

        void Tick(FxItem it, float _)
        {
            // cut before the hit (a new fight, or another cast came in early): nothing will take the gems for us
            if (!s.impacted && s.fx.Cine != null && s.fx.Cine.Shot != s) Release();
            float gone = releasedAt < 0 ? 0 : Mathf.Clamp01((it.age - releasedAt) / 0.15f);
            if (gone >= 1) { it.age = it.life; return; }
            float left = (1 - gone) * Mathf.Clamp01((it.life - it.age) / 0.3f), t = s.t;
            if (s.impacted && snapAt < 0) snapAt = it.age;

            for (int i = 0; i < knots.Count; i++)
            {
                // Reduced motion: every knot comes up together with the line
                float on = calm ? s.Win(u.sweepTime.x, u.tightTime.x) : Ease.Win(t, times[i + 1], times[i + 1] + 0.03f);
                knots[i].color = new Color(1, 1, 1, on * left);
                knots[i].rectTransform.sizeDelta = Banish.KnotBox(u.knotSize) * (calm ? 1 : Mathf.Lerp(1.8f, 1, Ease.OutCubic(on)));
            }

            gfx.Begin(); pts.Clear(); us.Clear(); run.Clear();
            if (calm) left *= Still(t); else left *= Moving(t, it.age);
            gfx.Done(left);
        }

        // ---- Reduced motion: two still lines, one after the other
        float Still(float t)
        {
            if (t < 0.62f)
            {
                Segment(Shuttle, Hand, 0, 0); Show(0, float.MaxValue, 0, 0);
                return s.Win(0.28f, 0.5f) * (1 - s.Win(0.56f, 0.62f));
            }
            Vector2 a = s.RowHold;
            for (int i = 1; i < nodes.Count; i++) { Segment(a, nodes[i], 0, 0); a = nodes[i]; }
            Show(0, float.MaxValue, 0, 0);
            // it fades as the gems break (Release); until then only a trace of it is left, so it is not drawn across the heroes; with no gem to wait for, it goes right after the hit
            return s.Win(0.64f, 0.86f) * (1 - (gems > 0 ? 0.75f : 1) * s.Win(0.95f, 1.1f));
        }

        // ---- full and Fast effects
        float Moving(float t, float age)
        {
            if (t < Thrown)
            {
                // drawn out of the shuttle to the free hand, sagging, then pulled straight until it hums
                Vector2 a = Shuttle, h = hand = Hand; float k = Ease.InOutSine(s.Win(0.22f, 0.4f)), taut = s.Win(0.4f, 0.5f);
                Head = Vector2.Lerp(a, h, k);
                if (k <= 0) return 0;
                Segment(a, Head, u.threadSag * k * (1 - taut), u.threadHum * taut * Mathf.Sin(s.clock * 70));
                if (gems > 0) { Show(0, float.MaxValue, 0, 0); return 1; }
                // nothing on the board to tie: it parts between her hands
                float part = s.Win(Thrown - 0.03f, Thrown); Halves(run[run.Count - 1] / 2, part * 0.8f);
                return 1;
            }
            if (hand == Vector2.zero) hand = Hand;   // a long frame skipped the part above
            // as the band shuts the start goes over to her figure in the row, which holds it until the snap
            Vector2 start = t < 0.62f ? Shuttle : Vector2.Lerp(s.BandLaunch, s.RowHold, Ease.InOutSine(s.Win(0.62f, s.posed ? 0.64f : 0.72f)));   // a painted pose snaps to its strike, so the thread goes with it
            float slack = 1 - Ease.InCubic(s.Win(u.tightTime.x, u.tightTime.y)), cut = 0; Vector2 from = start;
            for (int i = 0; i + 1 < nodes.Count; i++)
            {
                float k = Ease.Win(t, times[i], times[i + 1]); bool last = k < 1;
                Vector2 to = nodes[i + 1];
                if (i == 0 && last)
                {
                    // the end leaves her hand and swings out toward the first gem (or the boss)
                    var bend = (hand + to) / 2 + new Vector2(hand.x < HeroesFx.W / 2 ? u.threadSwing : -u.threadSwing, 0);
                    Head = SiphonSig.Bez(hand, bend, to, Ease.InOutSine(k)); to = Head;
                }
                else Head = to = Vector2.Lerp(from, to, k);
                float len = Vector2.Distance(from, to);
                Segment(from, to, Mathf.Min(len * 0.14f, u.threadSlack) * slack, 0);
                if (i < (gems + 1) / 2) cut = run[run.Count - 1];
                else if (i == (gems + 1) / 2 && gems != 1) cut = (cut + run[run.Count - 1]) / 2;
                if (last) break;
                from = nodes[i + 1];
            }
            if (gems == 0)
            {
                // a loose piece: its back end leaves her a little after its front
                float back = Ease.InQuad(s.Win(Thrown + 0.1f, 0.9f)); Show(run[run.Count - 1] * back, float.MaxValue, 60 * (1 - back), age * 30);
                return snapAt < 0 ? 1 : 1 - Mathf.Clamp01((age - snapAt) / 0.1f);
            }
            if (snapAt < 0) { Show(0, float.MaxValue, 0, 0); return 1; }
            float w = Mathf.Clamp01((age - snapAt) / Mathf.Max(0.05f, u.snapTime));
            if (w < 1) Halves(cut, Ease.OutCubic(w));
            return 1 - w * w;
        }

        /// <summary>Shows the thread parted at <paramref name="cut"/> px: each half has run back by <paramref name="k"/> toward its own end.</summary>
        void Halves(float cut, float k)
        {
            float whole = run[run.Count - 1], whip = u.snapWhip * Mathf.Sin(Mathf.PI * Mathf.Clamp01(k));
            Show(0, cut * (1 - k), -whip, k * 9); Show(cut + (whole - cut) * k, whole, whip, k * 9);
        }

        // ---- building: segments go into pts, Show lays a stretch of them into the mesh

        void Segment(Vector2 a, Vector2 b, float sag, float hum)
        {
            const int n = 10;
            if (pts.Count == 0) { pts.Add(a); us.Add(0); run.Add(0); }
            else { pts.Add(a); us.Add(0); run.Add(run[run.Count - 1]); }   // the picture starts again at each gem
            var d = b - a; var side = d.sqrMagnitude > 1 ? new Vector2(-d.y, d.x).normalized : Vector2.up;
            for (int i = 1; i <= n; i++)
            {
                float e = (float)i / n, belly = 4 * e * (1 - e);
                var p = Vector2.Lerp(a, b, e) + Vector2.down * sag * belly + side * hum * Mathf.Sin(e * Mathf.PI * 3) * belly;
                run.Add(run[run.Count - 1] + Vector2.Distance(pts[pts.Count - 1], p)); pts.Add(p); us.Add(e);
            }
        }

        /// <summary>Lays the stretch between two distances along the thread. A whip bends the end that is free: the far end when it is negative, the near end when positive.</summary>
        void Show(float a, float b, float whip, float phase)
        {
            if (pts.Count < 2) return;
            b = Mathf.Min(b, run[run.Count - 1]);
            if (b - a < 2) return;
            gfx.Gap();
            void Put(Vector2 p, float at, float uu, Vector2 along)
            {
                float free = whip < 0 ? b - at : at - a;
                if (whip != 0) p += new Vector2(-along.y, along.x).normalized * (Mathf.Abs(whip) * Mathf.Exp(-free / 170f) * Mathf.Sin(free / 55f + phase));
                gfx.Add(p, 1, uu);
            }
            for (int i = 1; i < pts.Count; i++)
            {
                float r0 = run[i - 1], r1 = run[i];
                if (r1 < a || r0 > b) continue;
                float seg = Mathf.Max(1e-4f, r1 - r0); var d = pts[i] - pts[i - 1];
                if (r1 - r0 < 1e-3f) { if (r0 > a) Put(pts[i], r1, us[i], i + 1 < pts.Count ? pts[i + 1] - pts[i] : d); continue; }
                if (i == 1 || r0 <= a) { float e = Mathf.Clamp01((a - r0) / seg); Put(pts[i - 1] + d * e, Mathf.Max(a, r0), Mathf.Lerp(us[i - 1], us[i], e), d); }
                float q = Mathf.Clamp01((b - r0) / seg); Put(pts[i - 1] + d * q, Mathf.Min(b, r1), Mathf.Lerp(us[i - 1], us[i], q), d);
                if (r1 >= b) break;
            }
        }
    }

    /// <summary>
    /// The thread's mesh: one or more strips in play px, a soft gold line with a glow round it. The painted dusk-thread (a
    /// strand across the middle of the picture) is laid once along every stretch when the file is there.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ThreadGfx : MaskableGraphic
    {
        static Texture2D drawn;
        readonly List<Vector2> pos = new List<Vector2>(); readonly List<float> alpha = new List<float>(), along = new List<float>(); readonly List<bool> first = new List<bool>();
        float width; Texture art; bool gap = true;
        public override Texture mainTexture => art != null ? art : Drawn();

        public static ThreadGfx New(RectTransform parent, ShatterTuning u)
        {
            var go = new GameObject("thread", typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero; rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(HeroesFx.W, HeroesFx.H);   // the play area, so nothing culls it; vertices are play px from its corner
            var g = go.AddComponent<ThreadGfx>();
            g.raycastTarget = false; g.art = FxArt.Tex("dusk-thread"); g.material = FxMat.Add(u.threadBright);
            g.width = g.art != null ? u.threadArtWidth : u.threadWidth;
            g.color = g.art != null ? Color.white : u.threadGold;
            return g;
        }

        public void Begin() { pos.Clear(); alpha.Clear(); along.Clear(); first.Clear(); gap = true; }
        /// <summary>The next point starts a new strip.</summary>
        public void Gap() { gap = true; }
        public void Add(Vector2 p, float a, float u) { pos.Add(p); alpha.Add(a); along.Add(u); first.Add(gap); gap = false; }
        public void Done(float a) { var c = color; c.a = Mathf.Clamp01(a); color = c; SetVerticesDirty(); }

        /// <summary>White across the height: a hard bright line in the middle and a faint glow out to the edge.</summary>
        static Texture2D Drawn()
        {
            if (drawn != null) return drawn;
            const int H = 64;
            drawn = new Texture2D(2, H, TextureFormat.RGBA32, false) { name = "banish_thread", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < H; y++)
            {
                float v = Mathf.Abs((y + 0.5f) / H * 2 - 1), a = Mathf.Max(1 - Mathf.SmoothStep(0, 1, (v - 0.14f) / 0.12f), 0.4f * (1 - v) * (1 - v));
                var c = new Color(1, 1, 1, a); drawn.SetPixel(0, y, c); drawn.SetPixel(1, y, c);
            }
            drawn.Apply(false, true);
            return drawn;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            int n = pos.Count;
            for (int i = 0; i < n; i++)
            {
                bool end = i + 1 >= n || first[i + 1];
                Vector2 a = first[i] ? pos[i] : pos[i - 1], b = end ? pos[i] : pos[i + 1];
                var t = b - a; if (t.sqrMagnitude < 1e-4f) t = Vector2.right;
                t.Normalize(); var nrm = new Vector2(-t.y, t.x) * (width * 0.5f);
                Color c = color; c.a *= alpha[i];
                vh.AddVert(pos[i] - nrm, c, new Vector4(along[i], 0, 0, 0));
                vh.AddVert(pos[i] + nrm, c, new Vector4(along[i], 1, 0, 0));
                if (!first[i]) { int k = i * 2; vh.AddTriangle(k - 2, k - 1, k + 1); vh.AddTriangle(k - 2, k + 1, k); }
            }
        }
    }

    /// <summary>
    /// Wren in the cutscene band: violet dust with a few gold glints over both pictures, and motes that swirl into the
    /// shuttle while the thread is drawn. The thread itself is in <see cref="Thread"/> and leaves from her hands, so the
    /// shared hand-off is off for that kind.
    /// </summary>
    public sealed class WrenBand : HeroBand
    {
        public override string Slug => "wren-gloamweaver";

        public override void Drift(CineShot s)
        {
            var k = Tuning<HeroBandTuning>.I; var u = Tuning<ShatterTuning>.I;
            var r = Recipe(HeroBandTuning.Of(k.drift, s.c)); r.rate = u.bandDust;
            s.Drift(r, k.driftEnd);
            var g = Fx.Glints(Color.white, u.threadGold).Count(u.bandGlints);
            g.box = k.driftBox; g.boxAngle = Tuning<CutsceneTuning>.I.bandRot; g.lifeMin = 0.5f; g.lifeMax = 1f; g.speedMin = 10; g.speedMax = 50; g.fadeIn = 0.3f; g.real = true;
            s.Emit(FxLayer.CineMid, CutinBeat.Has(s) && !s.Fast ? CutinBeat.Centre : Tuning<CutsceneTuning>.I.bandCentre, g.Art("sun-glint", 1.3f, 1.2f));
        }

        public override void PropTrail(CineShot s)
        {
            if (s.Calm) return;
            var u = Tuning<ShatterTuning>.I;
            var m = Recipe(HeroBandTuning.Of(Tuning<HeroBandTuning>.I.trail, s.c));
            m.count = u.bandMotes; m.rate = 0; m.orbit = 260; m.lifeMin = 0.4f; m.lifeMax = 0.6f; m.sizeMin = 18; m.sizeMax = 40;
            s.Gather(s.PropLayer, null, m, 280, 0.5f);
        }

        public override void HandOff(CineShot s) { if (s.kind != "banish") base.HandOff(s); }
    }
}
