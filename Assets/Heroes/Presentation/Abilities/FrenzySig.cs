using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Sola Brightstep's signature payoff for Quickstep (frenzy), part 9 H4. Built from code shapes so it stands on its own;
    /// the painted -fx clock plate is an extra layer when the hero has one.
    /// Release: a sun burst of rays from her card, and three ribbons (gold, coral, amber) that sweep across the board and
    /// wrap the board edge between them. Impact: the painted clock slams over the board and stops, and a wave of glints
    /// runs over every gem from her card. Rush: a gold rim round the board carries the countdown (it unwinds with g.rush,
    /// so it pauses with the rules while a cascade resolves), hour marks go out one by one, motes rise off the board, and
    /// when Rush runs out the rim flares, opens out and fades in 0.35 s.
    /// </summary>
    public static class FrenzySig
    {
        // ------------------------------------------------------------------ release: sun burst

        /// <summary>A burst of sun rays from <paramref name="at"/>, real time (the same in fast and full mode).</summary>
        public static void SunBurst(CineShot s, Vector2 at)
        {
            var S = s.S; var u = Tuning<FrenzyTuning>.I;
            Color gold = u.gold, amber = u.amber, pale = u.pale;
            int n = Mathf.Max(1, u.sunRays); float len = u.sunRayLength, w = u.sunRayWidth, grow = Mathf.Max(0.01f, u.sunRayGrow), life = u.sunLife, spin = u.sunSpin;
            var g = s.Own(S.Group(FxLayer.Impact, Vector2.zero, life, null, 0, true));
            Anchor(g.rt);
            var rays = new List<(Image img, float ang, float k, Color col)>();
            for (int i = 0; i < n; i++)
            {
                float ang = 90 + i * 360f / n + Fx.Rand(-6, 6);
                // longer upward (over the board), shorter down (the cards and the letterbox are there)
                float up = Mathf.Max(0, Mathf.Sin(ang * Mathf.Deg2Rad));
                float k = (0.5f + 0.5f * up) * (i % 2 == 0 ? 1f : 0.72f);
                var img = Part(g.rt, FxShape.Wedge, at, new Vector2(0, w), Fx.Hdr(gold, 0), FxMat.Add(2.4f));
                img.rectTransform.pivot = new Vector2(0, 0.5f);
                rays.Add((img, ang, k, i % 2 == 0 ? amber : gold));
            }
            var core = Part(g.rt, FxShape.Glow, at, Vector2.one * u.sunCoreSize, Fx.Hdr(amber, 0), FxMat.Add(2.5f));
            var star = Part(g.rt, FxShape.Star, at, Vector2.one * u.sunStarSize, Fx.Hdr(pale, 0), FxMat.Add(3f));
            float coreSize = u.sunCoreSize, starSize = u.sunStarSize;
            g.tick = (it, p) =>
            {
                float a = it.age;
                float out_ = Ease.OutCubic(a / grow);
                float fade = 1 - Ease.InQuad(Ease.Win(p, 0.5f, 1));
                foreach (var r in rays)
                {
                    var rt = r.img.rectTransform;
                    rt.anchoredPosition = at;
                    rt.localRotation = Quaternion.Euler(0, 0, r.ang + spin * a);
                    rt.sizeDelta = new Vector2(len * r.k * out_, w * (1 - 0.35f * p));
                    r.img.color = Fx.Hdr(r.col, fade);
                }
                float bump = Ease.Bump(p, 0.12f);
                core.rectTransform.sizeDelta = Vector2.one * coreSize * (0.7f + 0.3f * bump);
                core.color = Fx.Hdr(amber, 0.85f * bump);
                star.rectTransform.localRotation = Quaternion.Euler(0, 0, 45 * p);
                star.rectTransform.sizeDelta = Vector2.one * starSize * (0.5f + 0.5f * Ease.OutBack(Ease.Win(p, 0, 0.2f)));
                star.color = Fx.Hdr(pale, fade);
            };
        }

        // ------------------------------------------------------------------ release: ribbons across the board

        /// <summary>
        /// Three ribbons from <paramref name="from"/> (her card top) that sweep across the board in S curves and wrap the
        /// board edge, a third of the rim each, arriving as the impact lands. Real time.
        /// </summary>
        public static void Ribbons(CineShot s, Vector2 from)
        {
            var u = Tuning<FrenzyTuning>.I;
            Vector2 c = u.boardCentre; float h = u.rimHalf;
            // board-relative waypoints (-1..1 of half the board) for each ribbon, then the rim point it enters at
            var ways = new[]
            {
                new[] { new Vector2(0.55f, -0.6f), new Vector2(-0.45f, -0.05f), new Vector2(0.3f, 0.55f) },
                new[] { new Vector2(-0.15f, -0.75f), new Vector2(-0.6f, 0.15f), new Vector2(0.45f, 0.2f) },
                new[] { new Vector2(0.85f, -0.25f), new Vector2(0.15f, 0.4f), new Vector2(-0.55f, 0.05f) },
            };
            var cols = new[] { u.gold, u.coral, u.amber };
            float share = u.sweepRimShare;
            for (int r = 0; r < 3; r++)
            {
                float enter = r / 3f;
                var pts = new List<Vector2> { from };
                foreach (var w in ways[r]) pts.Add(c + w * h * 0.95f);
                int steps = 14;
                for (int i = 0; i <= steps; i++) pts.Add(Perim(c, h, enter + share * i / steps, out _));
                Ribbon(s, new Path(Smooth(pts, 6)), cols[r], r * 0.035f, r * 1.7f);
            }
        }

        static void Ribbon(CineShot s, Path path, Color col, float delay, float phase)
        {
            var S = s.S; var u = Tuning<FrenzyTuning>.I;
            int n = Mathf.Max(2, u.sweepSegments);
            float travel = Mathf.Max(0.05f, u.sweepTravel), fadeT = Mathf.Max(0.01f, u.sweepFade), trail = u.sweepTrail, width = u.sweepWidth, coreK = u.sweepCore, twist = u.sweepTwist;
            Color pale = u.pale;
            float seg = trail / n;
            var g = s.Own(S.Group(FxLayer.Impact, Vector2.zero, travel + fadeT, null, delay, true));
            Anchor(g.rt);
            var body = new Image[n]; var core = new Image[n];
            for (int i = 0; i < n; i++) body[i] = Part(g.rt, null, Vector2.zero, Vector2.zero, Fx.Hdr(col, 0), FxMat.Alpha(1.7f));
            for (int i = 0; i < n; i++) core[i] = Part(g.rt, null, Vector2.zero, Vector2.zero, Fx.Hdr(pale, 0), FxMat.Add(2.6f));
            g.tick = (it, p) =>
            {
                float a = it.age;
                float head = path.Length * Ease.OutQuad(a / travel);
                float fade = 1 - Ease.InQuad(Mathf.Clamp01((a - travel) / fadeT));
                for (int i = 0; i < n; i++)
                {
                    float d = head - i * seg;
                    if (d < 0) { body[i].color = core[i].color = Fx.Hdr(col, 0); continue; }
                    path.Sample(d, out var pos, out var tan);
                    float k = 1 - (float)i / n;
                    float twistK = 0.4f + 0.6f * Mathf.Abs(Mathf.Cos(d * twist + phase));
                    float wd = Mathf.Max(2, width * Mathf.Pow(k, 0.6f) * twistK);
                    float ang = Mathf.Atan2(tan.y, tan.x) * Mathf.Rad2Deg;
                    var b = body[i].rectTransform; b.anchoredPosition = pos; b.localRotation = Quaternion.Euler(0, 0, ang); b.sizeDelta = new Vector2(seg * 1.35f, wd);
                    var cr = core[i].rectTransform; cr.anchoredPosition = pos; cr.localRotation = b.localRotation; cr.sizeDelta = new Vector2(seg, Mathf.Max(1, wd * coreK));
                    float al = fade * (0.35f + 0.65f * k);
                    body[i].color = Fx.Hdr(col, al);
                    core[i].color = Fx.Hdr(pale, al * 0.8f);
                }
            };
        }

        // ------------------------------------------------------------------ impact: painted plate and glints

        /// <summary>The painted -fx clock plate slammed over the board, turning to a stop. Does nothing with no plate.</summary>
        public static void Plate(CineShot s)
        {
            var sp = s.art != null ? s.art.fx : null;
            if (sp == null) return;
            var u = Tuning<FrenzyTuning>.I;
            float w = u.plateWidth, hgt = w * sp.rect.height / Mathf.Max(1, sp.rect.width);
            var at = u.boardCentre + u.plateOffset;
            float slam = u.plateSlam, spin = u.plateSpin, slamT = Mathf.Max(0.01f, u.plateSlamTime), alpha = u.plateAlpha;
            float life = s.full ? u.plateLifeFull : u.plateLifeFast;
            // not owned: in fast mode the shot is cut 0.45 s after the hit and the plate should finish its own fade
            s.S.Sprite(FxLayer.Impact, sp, at, new Vector2(w, hgt) * slam, new Color(1, 1, 1, 0), FxMat.Add(1.3f), life, (it, p) =>
            {
                float k = Ease.OutCubic(it.age / slamT);
                it.rt.sizeDelta = new Vector2(w, hgt) * Mathf.Lerp(slam, 1f, k);
                it.rt.localRotation = Quaternion.Euler(0, 0, spin * (1 - k));
                float a = Ease.Win(it.age, 0, 0.04f) * (1 - Ease.InQuad(Ease.Win(p, 0.45f, 1)));
                it.img.color = new Color(1, 1, 1, alpha * a);
            }, 0, true);
        }

        /// <summary>A wave of star glints over every gem, running out from <paramref name="from"/>. Real time.</summary>
        public static void Glints(CineShot s, Vector2 from)
        {
            var u = Tuning<FrenzyTuning>.I;
            float size = u.glintSize, life = u.glintLife, speed = Mathf.Max(1, u.glintSpeed);
            Color pale = u.pale, gold = u.gold;
            for (int j = 0; j < 25; j++)
            {
                var at = HeroesFx.Cell(j);
                float d = Vector2.Distance(at, from) / speed;
                float spin = Fx.Rand(-30, 30);
                s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Star), at, Vector2.zero, Fx.Hdr(pale, 0), FxMat.Add(3.2f), life, (it, p) =>
                {
                    float k = Ease.Bump(p, 0.25f);
                    it.rt.sizeDelta = Vector2.one * size * k;
                    it.rt.localRotation = Quaternion.Euler(0, 0, 45 * p + spin);
                    it.img.color = Fx.Hdr(Color.Lerp(pale, gold, p), k);
                }, d, true);
                s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, Vector2.one * size * 1.2f, Fx.Hdr(gold, 0), FxMat.Add(1.8f), life * 1.3f, (it, p) =>
                    it.img.color = Fx.Hdr(gold, 0.5f * Ease.Bump(p, 0.2f)), d, true);
            }
        }

        // ------------------------------------------------------------------ the Rush rim

        static Rim current;

        /// <summary>
        /// True while the Rush rim is on the board. Hook wanted in HeroesGame.Hud (track J3): hide the plain rush frame
        /// (hRushF) while this is true, so only one frame shows.
        /// </summary>
        public static bool RimShowing => current != null && current.Alive;

        /// <summary>
        /// Starts the Rush rim for the caster in <paramref name="slot"/>, or flares the one already running (a second cast).
        /// It follows fx.G.rush on its own and is not tied to the cutscene, which ends long before Rush does. A preview runs
        /// a fake countdown, since the rules never set Rush there.
        /// </summary>
        public static void StartRim(HeroesFx fx, int slot, bool preview)
        {
            if (fx == null || fx.G == null || FxStage.I == null) return;
            if (current != null && current.Alive && current.game == fx.G && !current.ending && current.preview == preview) { current.Flare(); return; }
            if (current != null) current.Kill();
            current = new Rim(fx, slot, preview);
        }

        sealed class Rim
        {
            readonly HeroesFx fx; public readonly Game game; readonly int slot; public readonly bool preview;
            readonly FxItem item; ParticleSystem motes;
            readonly Image[] track = new Image[5], lit = new Image[5], halo, ticks; readonly bool[] tickOn;
            readonly Image head, headGlow;
            float top, last = -1, flareAt, fakeLeft;
            public bool ending; float endAge;
            public bool Alive => item != null && item.Alive;

            public Rim(HeroesFx fx, int slot, bool preview)
            {
                this.fx = fx; game = fx.G; this.slot = slot; this.preview = preview;
                var u = Tuning<FrenzyTuning>.I; var S = FxStage.I;
                fakeLeft = u.rimPreviewRush;
                item = S.Group(FxLayer.BoardFx, Vector2.zero, 1e6f, null, 0, true);
                Anchor(item.rt);
                for (int i = 0; i < 5; i++) track[i] = Part(item.rt, null, Vector2.zero, Vector2.zero, u.rimTrackColour, null);
                halo = new Image[Mathf.Max(4, u.rimHaloDots)];
                for (int i = 0; i < halo.Length; i++) halo[i] = Part(item.rt, FxShape.Glow, Vector2.zero, Vector2.one * u.rimHaloSize, Fx.Hdr(u.gold, 0), FxMat.Add(1.8f));
                for (int i = 0; i < 5; i++) { lit[i] = Part(item.rt, null, Vector2.zero, Vector2.zero, Fx.Hdr(u.gold, 0), FxMat.Add(u.rimBright)); lit[i].rectTransform.pivot = new Vector2(0, 0.5f); }
                for (int i = 0; i < 5; i++) track[i].rectTransform.pivot = new Vector2(0, 0.5f);
                ticks = new Image[Mathf.Max(1, u.rimTicks)]; tickOn = new bool[ticks.Length];
                for (int i = 0; i < ticks.Length; i++) { ticks[i] = Part(item.rt, FxShape.Star, Vector2.zero, Vector2.zero, Fx.Hdr(u.pale, 0), FxMat.Add(3f)); tickOn[i] = true; }
                headGlow = Part(item.rt, FxShape.Glow, Vector2.zero, Vector2.one * u.rimHeadSize * 1.8f, Fx.Hdr(u.amber, 0), FxMat.Add(2.4f));
                head = Part(item.rt, FxShape.Star, Vector2.zero, Vector2.one * u.rimHeadSize, Fx.Hdr(u.pale, 0), FxMat.Add(3.2f));
                var b = new FxBurst
                {
                    rate = u.moteRate, lifeMin = u.moteLifeMin, lifeMax = u.moteLifeMax, speedMin = u.moteSpeedMin, speedMax = u.moteSpeedMax,
                    count = Mathf.CeilToInt(u.moteRate * u.moteLifeMax) + 8, sizeMin = u.moteSizeMin, sizeMax = u.moteSizeMax, radius = u.moteRadius, gravity = -u.moteRise, noise = u.moteNoise, intensity = 3f, shape = FxShape.Dot,
                }.Cols(u.pale, u.gold);
                motes = Fx.Attach(item.rt, u.boardCentre, b, FxStage.Order(FxLayer.BoardFx));
                item.tick = (it, p) => Tick(it);
                item.done = _ => current = current == this ? null : current;
            }

            public void Flare() { flareAt = item.age; var g = fx.G; if (g != null) top = Mathf.Max(top, (float)g.rush); }

            public void Kill()
            {
                if (motes != null) Object.Destroy(motes.gameObject);
                if (item != null && item.go != null) Object.Destroy(item.go);
                if (current == this) current = null;
            }

            float Left(float dt)
            {
                if (preview) { if (item.age > 0.6f) fakeLeft = Mathf.Max(0, fakeLeft - dt); return fakeLeft; }
                return (float)game.rush;
            }

            void Tick(FxItem it)
            {
                var u = Tuning<FrenzyTuning>.I;
                var g = fx != null ? fx.G : null;
                if (g != game || game.over) { Kill(); return; }
                float left = Left(FxClock.RealDt);
                if (!ending)
                {
                    if (preview && top <= 0) top = u.rimPreviewRush;
                    top = Mathf.Max(top, left);
                    if (top <= 0) { Kill(); return; }
                    if (left <= 0)
                    {
                        // a natural run-out comes down a frame at a time; a jump from high to 0 is a reset (next boss)
                        if (last >= 0 && last > 0.25f) { Kill(); return; }
                        End(u);
                    }
                    last = left;
                }
                float age = it.age;
                float f = ending ? 1 : Mathf.Clamp01(left / Mathf.Max(0.01f, top));
                float draw = Ease.OutCubic(age / Mathf.Max(0.01f, u.rimDrawIn));
                float litF = Mathf.Min(f, draw);
                float flare = 1 - Ease.OutCubic((age - flareAt) / Mathf.Max(0.01f, u.rimFlareTime));
                bool warn = !ending && left < u.rimWarnAt;
                float warnK = ending ? 0 : Ease.InOutSine(1 - Mathf.Clamp01(left / Mathf.Max(0.01f, u.rimWarnAt)));
                float phase = (warn ? left * 2 : left) % 1f;
                float tick = Mathf.Pow(phase, 4);
                Color col = Color.Lerp(u.gold, u.coral, warnK);
                float alpha = Mathf.Clamp01(0.75f + u.rimPulse * tick + 0.25f * flare);
                float half = u.rimHalf, thick = u.rimLine * (1 + 0.8f * flare + 0.3f * tick);
                if (ending)
                {
                    endAge += FxClock.RealDt;
                    float k = Mathf.Clamp01(endAge / Mathf.Max(0.01f, u.endLife));
                    half *= 1 + u.endGrow * Ease.OutCubic(k);
                    col = Color.Lerp(u.pale, u.gold, k);
                    alpha = 1 - Ease.InQuad(k);
                    thick = u.rimLine * (1.8f - 0.8f * k);
                    if (k >= 1) { Kill(); return; }
                }
                var c = u.boardCentre;
                float P = 8 * half;
                // the five straight runs clockwise from twelve: top right half, right, bottom, left, top left half
                for (int i = 0; i < 5; i++)
                {
                    float u0 = Run0(i), u1 = Run1(i);
                    var a = Perim(c, half, u0, out var dir);
                    float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    var tr = track[i].rectTransform;
                    tr.anchoredPosition = a - dir * u.rimTrack * 0.5f; tr.localRotation = Quaternion.Euler(0, 0, ang);
                    tr.sizeDelta = new Vector2((u1 - u0) * P + u.rimTrack, u.rimTrack);
                    var tc = u.rimTrackColour; tc.a *= ending ? alpha : Mathf.Clamp01(draw * 2); track[i].color = tc;
                    float len = Mathf.Clamp(litF, u0, u1) - u0;
                    var lr = lit[i].rectTransform;
                    lr.anchoredPosition = a - dir * thick * 0.5f; lr.localRotation = tr.localRotation;
                    lr.sizeDelta = new Vector2(len > 0 ? len * P + thick : 0, thick);
                    lit[i].color = Fx.Hdr(col, len > 0 ? alpha : 0);
                }
                for (int i = 0; i < halo.Length; i++)
                {
                    float uu = (i + 0.5f) / halo.Length;
                    halo[i].rectTransform.anchoredPosition = Perim(c, half, uu, out _);
                    halo[i].color = Fx.Hdr(col, uu < litF ? u.rimHaloAlpha * alpha * (1 + flare) : 0);
                }
                for (int i = 0; i < ticks.Length; i++)
                {
                    float uu = (float)i / ticks.Length;
                    var pos = Perim(c, half, uu, out _);
                    bool on = uu < litF || ending;
                    if (tickOn[i] && !on && age > u.rimDrawIn && !ending)
                    {
                        // the hour mark goes out with a small pop: the clock ticking off
                        Fx.Glow(FxLayer.BoardFx, pos, col, u.rimTickSize * 2.4f, 0.3f, 3f);
                        Fx.Ring(FxLayer.BoardFx, pos, col, 8, u.rimTickSize, 0.3f, 2.5f);
                    }
                    tickOn[i] = on;
                    var tr = ticks[i].rectTransform; tr.anchoredPosition = pos;
                    tr.sizeDelta = Vector2.one * (on ? u.rimTickSize * (1 + 0.3f * tick + 0.5f * flare) : u.rimTickOffSize);
                    tr.localRotation = Quaternion.Euler(0, 0, on ? 45 * tick : 45);
                    ticks[i].color = on ? Fx.Hdr(Color.Lerp(u.pale, col, 0.4f), alpha) : Fx.Hdr(u.amber, 0.45f);
                }
                bool showHead = !ending && litF > 0 && draw >= 1;
                var hp = Perim(c, half, litF, out _);
                head.rectTransform.anchoredPosition = headGlow.rectTransform.anchoredPosition = hp;
                head.rectTransform.localRotation = Quaternion.Euler(0, 0, -age * 90);
                head.rectTransform.sizeDelta = Vector2.one * u.rimHeadSize * (1 + 0.25f * tick);
                head.color = Fx.Hdr(Color.Lerp(u.pale, col, 0.3f), showHead ? 1 : 0);
                headGlow.color = Fx.Hdr(Color.Lerp(u.amber, col, warnK), showHead ? 0.7f + 0.3f * tick : 0);
            }

            void End(FrenzyTuning u)
            {
                ending = true; endAge = 0;
                var c = u.boardCentre;
                // the end beat: the whole rim flares pale, opens out and fades; a ring and a soft glow leave the board;
                // the corners throw glints and her card gets a gold frame
                Fx.Ring(FxLayer.BoardFx, c, u.gold, u.endRingFrom, u.endRingTo, 0.45f, 2.6f, true);
                Fx.Glow(FxLayer.BoardFx, c, u.amber, u.endGlowSize, 0.35f, 1.6f, 0, 0.1f);
                float h = u.rimHalf;
                foreach (var d in new[] { new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, -1), new Vector2(-1, 1) })
                {
                    var gl = Fx.Glints(u.pale, u.gold); gl.count = 6;
                    Fx.Emit(FxLayer.BoardFx, c + d * h, gl);
                }
                if (!preview && KindsBKit.Standing(game, slot)) KindsBKit.CardFrame(slot, u.gold, 0.4f, 3f, 8);
                if (motes != null)
                {
                    motes.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    motes.transform.SetParent(FxStage.I.Layer(FxLayer.BoardFx), true);
                    Object.Destroy(motes.gameObject, u.moteLifeMax + 0.2f);
                    motes = null;   // they drift on after the rim is gone; Kill must not cut them
                }
            }
        }

        // ------------------------------------------------------------------ geometry

        // fractions of the rim where each straight run starts and ends (clockwise from twelve, a square of side 2h)
        static float Run0(int i) => i == 0 ? 0 : (1 + 2 * (i - 1)) / 8f;
        static float Run1(int i) => i == 4 ? 1 : (1 + 2 * i) / 8f;

        /// <summary>A point on the rim square at fraction <paramref name="t"/> clockwise from twelve, and the way round there.</summary>
        static Vector2 Perim(Vector2 c, float h, float t, out Vector2 dir)
        {
            t -= Mathf.Floor(t);
            float d = t * 8 * h;
            if (d < h) { dir = Vector2.right; return c + new Vector2(d, h); }
            d -= h;
            if (d < 2 * h) { dir = Vector2.down; return c + new Vector2(h, h - d); }
            d -= 2 * h;
            if (d < 2 * h) { dir = Vector2.left; return c + new Vector2(h - d, -h); }
            d -= 2 * h;
            if (d < 2 * h) { dir = Vector2.up; return c + new Vector2(-h, -h + d); }
            d -= 2 * h;
            dir = Vector2.right; return c + new Vector2(-h + d, h);
        }

        static List<Vector2> Smooth(List<Vector2> pts, int per)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 p0 = pts[Mathf.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(pts.Count - 1, i + 2)];
                for (int k = 0; k < per; k++)
                {
                    float t = k / (float)per, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3));
                }
            }
            o.Add(pts[pts.Count - 1]);
            return o;
        }

        /// <summary>A polyline walked by distance.</summary>
        sealed class Path
        {
            readonly List<Vector2> pts; readonly float[] cum;
            public readonly float Length;
            public Path(List<Vector2> p)
            {
                pts = p; cum = new float[p.Count];
                for (int i = 1; i < p.Count; i++) cum[i] = cum[i - 1] + Vector2.Distance(p[i - 1], p[i]);
                Length = cum[p.Count - 1];
            }
            public void Sample(float d, out Vector2 pos, out Vector2 tan)
            {
                d = Mathf.Clamp(d, 0, Length);
                int i = 1;
                while (i < cum.Length - 1 && cum[i] < d) i++;
                float span = Mathf.Max(0.0001f, cum[i] - cum[i - 1]);
                pos = Vector2.Lerp(pts[i - 1], pts[i], (d - cum[i - 1]) / span);
                tan = (pts[i] - pts[i - 1]).normalized;
                if (tan.sqrMagnitude < 0.5f) tan = Vector2.right;
            }
        }

        /// <summary>Makes a group's children use play px: anchored at the layer's bottom left.</summary>
        static void Anchor(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero; rt.anchoredPosition = Vector2.zero;
        }

        /// <summary>A child image in play px under an anchored group.</summary>
        static Image Part(RectTransform parent, FxShape? shape, Vector2 pos, Vector2 size, Color col, Material mat)
        {
            var go = new GameObject("part", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.sprite = shape.HasValue ? FxTex.Get(shape.Value) : null; img.color = col; img.material = mat; img.raycastTarget = false;
            return img;
        }
    }
}
