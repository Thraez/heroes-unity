using System;
using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Bosses
{
    /// <summary>
    /// The Cinder Swarm (Ember). Art direction section 3: no single body, a cloud of coal moths around a small burning
    /// hive core; charcoal, ember orange and spark yellow; many small triangles in a loose shape that keeps changing
    /// between a ring, a cloud and a wave. A restless fire with no patience, so everything here is quick and twitchy.
    /// Strike: three moths dive at one card on spread arcs, 50 ms apart. Sweep: the swarm pours off the left edge and
    /// sheets across the hero row as a band of moths, one card every 45 ms. Mega (Wildfire): the swarm crushes into a
    /// tight white-hot sun on the core, then every moth dives at once and a wall of flame crosses the row.
    /// </summary>
    public sealed class CinderSwarm : BossView
    {
        public override string BossName => "The Cinder Swarm";

        const int N = 34;                         // moths in the cloud
        const float CardStep = 200f / 0.045f;     // px/s: a row front over card s at land + 0.045 s
        static readonly Vector2 CoreHome = new Vector2(0, 40);
        /// <summary>The burning core, body px: where the painted pose that shows has it.</summary>
        Vector2 CoreAt => EyeOr(CoreHome);
        Vector2 coreWas = CoreHome;
        const float MothSpan = 0.95f;             // the painted moth's wing tips reach 0.95 of its sprite's half width
        const float DotSolid = 0.775f;            // FxShape.Dot is half opaque at 0.775 of its radius: a quad h tall reads 0.775h wide
        static Sprite coreSp, mothSp;

        Image aura, coreHalo, core, coreFlash, coreHeat, coreSpark, knotGlow, sheetGlow;
        float nextWindMote;
        RectTransform glowRt, swarmRt;
        Image[] moth, mothGlow, mothLit;
        ParticleSystem stream;
        System.Random rnd;

        /// <summary>Use the painted art from <see cref="HeroArtLibrary"/> when it is there. False forces the code-painted body
        /// (tests flip it for a fallback capture). Each slot is checked on its own, so a missing bg or cutin just drops that part.</summary>
        public static bool UseArt = true;

        // ------------------------------------------------------------------ painted art
        // The figure and break images are 1024x1536 cut-outs of a soft glowing cloud, drawn at ArtW x ArtH body px with the hive
        // core pinned on CoreAt (a swarm has no feet, so the core is the anchor). Landmarks are normalized image points (u from
        // the left, v from the bottom) read off the art. The break pose scatters the moths and leaves a small ember, so it has
        // its own core point and the code embers carry it.
        // Numbers for the painted path (figure size and landmarks, backdrop, cut-in band, break timing) live in CinderSwarmTuning.

        HeroArtLibrary.Entry art; bool painted, showBroken, dead; float brokenUntil = -1, megaSeen = -9, nextBrokenEmber, awayFrac;
        RectTransform holder; Image figure, brokenImg, artFlash; RawImage bgImg;
        /// <summary>The daze stars circle above the burning core.</summary>
        protected override Vector2 HeadLocal => CoreAt + new Vector2(0, 150);
        /// <summary>True when the painted figure replaces the code body (art found and <see cref="UseArt"/> on).</summary>
        public bool Painted => painted;

        // telegraph markers (live under the board fx layer, owned by this view): tether from the core to the target card, a
        // lock ring and glow on the card, a pulse on the core, and a line along the hero row for a sweep
        RectTransform tele; Image tether, cardGlow, cardRing, coreMark, sweepLine, sweepGlow;
        string teleKind = ""; int teleTarget = -1; bool teleLocked; float teleSeen = -9, strikeP, sweepP, megaP, lastDt = 0.016f;

        // per moth state (positions are body px from the body centre)
        Vector2[] mp, mv, jit, jitGoal, cloudOff;
        float[] jitT, ang, rad, spin, phase, size, rotA, away;

        // shape goals: Telegraph and MegaCharge set the goals every frame, TickParts eases toward them
        Vector2 leanDir = Vector2.down;
        // the strike knot: body px, over the target's column above its head (KnotLocal), and the slot it gathers over
        Vector2 knotLocal = CoreHome + Vector2.down * 150; int knotSlot = -1;
        float vortexA, vortexAt = -9;   // Wildfire's painted vortex: the code moths fade out under it
        float leanW, leanGoal, sheetW, sheetGoal, tight, tightGoal, heat, heatGoal, flare, scatter, stun, buzz;
        bool dying; float dieT;

        protected override void Build()
        {
            if (coreSp == null) Paint(pal);
            var k = Tuning<CinderSwarmTuning>.I;
            rnd = new System.Random(3171);
            art = UseArt ? HeroArtLibrary.BossArt(BossName) : null;
            painted = art != null && art.figure != null;
            if (painted && art.bg != null) BuildBg(k);
            aura = Part("Aura", FxTex.Get(FxShape.Glow), CoreAt, new Vector2(720, 600), null, FxMat.Add(1.3f), null, Fx.Hdr(pal.accent, painted ? 0.3f : 0.45f));
            if (painted)
            {
                // one holder on the core so the painted cloud sways and swells about it; made right after the aura so the halo,
                // moths and sparks draw over the painting
                var hg = new GameObject("Painted", typeof(RectTransform));
                holder = (RectTransform)hg.transform; holder.SetParent(body, false);
                holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0f); holder.pivot = new Vector2(0.5f, 0.5f);
                holder.sizeDelta = Vector2.zero; holder.anchoredPosition = CoreAt + new Vector2(0, Size / 2);
                figure = Part("Figure", art.figure, Vector2.zero, new Vector2(k.artW, k.artH), k.figCoreUV, null, holder);
                DazeVeil(figure);   // greys the figure while dazed (BossView)
                if (art.broken != null && BreakArt)   // the daze replaced the scattered break pose (fight screen B); the file stays
                {
                    brokenImg = Part("Broken", art.broken, Vector2.zero, new Vector2(k.artW, k.artH), k.brkCoreUV, null, holder);
                    brokenImg.enabled = false;
                }
                artFlash = Part("FigureFlash", art.figure, Vector2.zero, new Vector2(k.artW, k.artH), k.figCoreUV, FxMat.Silhouette(2f), holder, new Color(1, 1, 1, 0));
            }
            coreHalo = Part("CoreHalo", FxTex.Get(FxShape.Glow), CoreAt, new Vector2(380, 380), null, FxMat.Add(2.4f), null, Fx.Hdr(pal.accent, 0.8f));
            glowRt = Container("MothGlows");
            core = Part("Core", coreSp, CoreAt, new Vector2(200, 220));
            coreFlash = Part("CoreFlash", coreSp, CoreAt, new Vector2(200, 220), null, FxMat.Silhouette(2f), null, new Color(1, 1, 1, 0));
            coreHeat = Part("CoreHeat", FxTex.Get(FxShape.Glow), CoreAt + new Vector2(0, -10), new Vector2(170, 170), null, FxMat.Add(3f), null, Fx.Hdr(pal.second, 0.35f));
            coreSpark = Part("CoreSpark", FxTex.Get(FxShape.Dot), CoreAt + new Vector2(0, -10), new Vector2(38, 38), null, FxMat.Add(4f), null, Fx.Hdr(Color.Lerp(pal.second, Color.white, 0.5f), 1));
            // wind-up glows under the moths: the knot they gather into before a strike, the flat sheet before a sweep
            // ember orange at a low strength: at 2.8 in the spark yellow it washed the gathered moths lemon
            knotGlow = Part("KnotGlow", FxTex.Get(FxShape.Glow), CoreAt, Vector2.one * 300, null, FxMat.Add(MothArt ? 1.3f : 2.8f), null, Fx.Hdr(pal.second, 0));
            sheetGlow = Part("SheetGlow", FxTex.Get(FxShape.Glow), CoreAt, new Vector2(700, 180), null, FxMat.Add(2.4f), null, Fx.Hdr(pal.accent, 0));
            swarmRt = Container("Swarm");
            // an ember colour layer over each cloud moth, lit while the moths gather into the strike knot, so the clump reads
            // as glowing moths instead of dark specks (alpha blended: stacked moths never add up to white)
            var litRt = Container("MothLights");
            var litMat = FxMat.Silhouette(Mathf.Max(1f, Tuning<CinderSwarmTuning>.I.mothLightBright));

            moth = new Image[N]; mothGlow = new Image[N]; mothLit = new Image[N];
            mp = new Vector2[N]; mv = new Vector2[N]; jit = new Vector2[N]; jitGoal = new Vector2[N]; cloudOff = new Vector2[N];
            jitT = new float[N]; ang = new float[N]; rad = new float[N]; spin = new float[N]; phase = new float[N]; size = new float[N]; rotA = new float[N]; away = new float[N];
            for (int i = 0; i < N; i++)
            {
                ang[i] = Mathf.PI * 2 * i / N + R(-0.15f, 0.15f);
                rad[i] = R(150, 235);
                spin[i] = R(0.9f, 1.6f) * (i % 5 == 0 ? -1 : 1);
                phase[i] = R(0, 10);
                size[i] = R(45, 69);   // 1.5x: at 30 to 46 px they did not read over the painting
                float ca = R(0, Mathf.PI * 2), cr = Mathf.Sqrt(R(0.05f, 1f)) * 240;
                cloudOff[i] = new Vector2(Mathf.Cos(ca) * cr, Mathf.Sin(ca) * cr * 0.75f + 30);
                mp[i] = CoreAt + new Vector2(Mathf.Cos(ang[i]), Mathf.Sin(ang[i])) * rad[i];
                // painted moths are dark: a soft glow behind at 1.4 (the art list's 1 to 1.5), not the 2.4 the code moths used
                mothGlow[i] = Part("Glow" + i, FxTex.Get(FxShape.Glow), mp[i], Vector2.one * size[i] * 1.7f, null, FxMat.Add(MothArt ? 1.4f : 2.4f), glowRt, Fx.Hdr(pal.accent, 0.8f));
                moth[i] = Part("Moth" + i, mothSp, mp[i], Vector2.one * size[i], null, null, swarmRt);
                mothLit[i] = Part("MothLit" + i, Outlined ? FxArt.Get("cinder-moth-glow") : mothSp, mp[i], Vector2.one * size[i], null, Outlined ? FxMat.Add(1.2f) : litMat, litRt, new Color(1, 1, 1, 0));
            }
            if (painted) { core.enabled = false; coreFlash.enabled = false; }   // the painting has its own hive core
            Targets = painted ? new[] { figure.rectTransform, swarmRt } : new[] { core.rectTransform, swarmRt };
            BuildTele();

            // rising sparks off the core
            var em = Fx.Embers(pal.second, pal.accent); em.rate = 16; em.radius = 70; em.gravity = -140; em.speedMin = 20; em.speedMax = 90;
            em.sizeMin = 5; em.sizeMax = 11; em.lifeMin = 0.7f; em.lifeMax = 1.3f; em.noise = 50; em.intensity = 2.2f;
            stream = Fx.Attach(body, CoreAt + new Vector2(Size / 2, Size / 2), em, 2);   // Attach anchors at the body's bottom-left
            UsePoses(holder, CoreHome, k.artH / 1536f, figure, artFlash);
        }

        RectTransform Container(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(body, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f); rt.sizeDelta = Vector2.zero; rt.anchoredPosition = new Vector2(0, Size / 2);
            return rt;
        }

        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        // ------------------------------------------------------------------ painting (once per run)

        static void Paint(HeroesPalette.BossCols pal)
        {
            // the core: a lumpy coal hive, honeycombed, its cells burning hotter toward the middle, a crown of coal shards
            var cp = new BossPaint(200, 220);
            var rim = Color.Lerp(pal.accent, pal.second, 0.35f);
            BossPaint.Sdf hive = p =>
            {
                float d = BossPaint.Ellipse(p, new Vector2(0, -0.08f), new Vector2(0.74f, 0.82f)) + (BossPaint.Fbm(p * 4.5f, 3, 11) - 0.5f) * 0.12f;
                d = BossPaint.Smooth(d, BossPaint.Ellipse(p, new Vector2(0, -0.78f), new Vector2(0.3f, 0.16f)), 0.1f);   // drip at the bottom
                return d;
            };
            cp.Fill(hive, (p, d, n) =>
            {
                var c = BossPaint.Lit(pal.body, BossPaint.Fbm(p * 9, 3, 5), d, n, 0.12f, rim, 0.025f);
                float w = HexEdge(p + new Vector2(0.05f, 0.02f), 0.2f);
                float heat = Mathf.Clamp01(1.15f - (p - new Vector2(0, -0.1f)).magnitude * 1.35f);
                if (w > 0.02f && d < -0.07f)
                {
                    float depth = Mathf.Clamp01((w - 0.02f) / 0.05f);
                    var cell = Color.Lerp(Color.Lerp(pal.outline, pal.accent, heat), pal.second, Mathf.Clamp01((heat - 0.55f) * 2.2f));
                    c = Color.Lerp(pal.body * 0.55f, cell, 0.3f + 0.7f * depth);
                }
                c.a = 1;
                return c;
            }, 0.012f);
            Vector2[][] shards =
            {
                new[] { new Vector2(-0.42f, 0.5f), new Vector2(-0.55f, 0.95f), new Vector2(-0.22f, 0.62f) },
                new[] { new Vector2(-0.12f, 0.66f), new Vector2(0.02f, 1.0f), new Vector2(0.16f, 0.66f) },
                new[] { new Vector2(0.24f, 0.6f), new Vector2(0.58f, 0.9f), new Vector2(0.44f, 0.46f) },
            };
            foreach (var sh in shards)
            {
                var s = sh;
                cp.Fill(p => BossPaint.Poly(p, s), (p, d, n) =>
                {
                    var c = BossPaint.Lit(pal.body * 1.3f, BossPaint.Fbm(p * 14, 2, 3), d, n, 0.05f, rim, 0.02f);
                    c.a = 1; return c;
                }, 0.012f);
            }
            coreSp = cp.ToSprite("cinder_core", new Vector2(0.5f, 0.5f));

            // a coal moth, head up: delta wings with ember edges and spark-yellow eye spots
            var mp = new BossPaint(64, 64);
            Vector2[] wingL = { new Vector2(-0.04f, 0.38f), new Vector2(-0.95f, -0.05f), new Vector2(-0.62f, -0.62f), new Vector2(-0.06f, -0.28f) };
            Vector2[] wingR = { new Vector2(0.04f, 0.38f), new Vector2(0.06f, -0.28f), new Vector2(0.62f, -0.62f), new Vector2(0.95f, -0.05f) };
            BossPaint.Shade wingShade = (p, d, n) =>
            {
                var c = BossPaint.Lit(pal.body * 1.4f, BossPaint.Fbm(p * 6, 2, 8), d, n, 0.08f);
                c = Color.Lerp(c, pal.accent, Mathf.Clamp01(1 + d / 0.14f) * 0.9f);
                float eye = Mathf.Min((p - new Vector2(-0.5f, -0.14f)).magnitude, (p - new Vector2(0.5f, -0.14f)).magnitude);
                if (eye < 0.12f) c = Color.Lerp(pal.outline, pal.second, Mathf.Clamp01((0.12f - eye) / 0.05f));
                c.a = 1; return c;
            };
            mp.Fill(p => BossPaint.Poly(p, wingL), wingShade, 0.03f);
            mp.Fill(p => BossPaint.Poly(p, wingR), wingShade, 0.03f);
            mp.Fill(p => BossPaint.Capsule(p, new Vector2(0, 0.55f), new Vector2(0, -0.72f), 0.13f, 0.05f), (p, d, n) =>
            {
                var c = BossPaint.Lit(pal.body, 0.4f, d, n, 0.06f, pal.accent, 0.04f);
                c.a = 1; return c;
            }, 0.03f);
            mothSp = mp.ToSprite("cinder_moth", new Vector2(0.5f, 0.5f));
        }

        /// <summary>Distance (units) from p to the nearest wall of a pointy hex grid with cell width s; 0 on a wall.</summary>
        static float HexEdge(Vector2 p, float s)
        {
            var q = p / s; var r = new Vector2(1f, 1.7320508f); var h = r * 0.5f;
            var a = Mod(q, r) - h; var b = Mod(q - h, r) - h;
            var g = a.sqrMagnitude < b.sqrMagnitude ? a : b;
            var ag = new Vector2(Mathf.Abs(g.x), Mathf.Abs(g.y));
            float hd = Mathf.Max(Vector2.Dot(ag, new Vector2(0.5f, 0.8660254f)), ag.x);
            return (0.5f - hd) * s;
        }
        static Vector2 Mod(Vector2 v, Vector2 m) => new Vector2(v.x - m.x * Mathf.Floor(v.x / m.x), v.y - m.y * Mathf.Floor(v.y / m.y));

        // ------------------------------------------------------------------ motion

        protected override BossPose Idle(float t) =>
            new BossPose { dy = 7 * Mathf.Sin(t * 2.3f) + 2.5f * Mathf.Sin(t * 9.7f), sy = 0.015f * Mathf.Sin(t * 4.6f), rot = 1.2f * Mathf.Sin(t * 1.9f) + 0.6f * Mathf.Sin(t * 7.3f) };

        Vector2 Form(int i, float t)
        {
            float u = (float)i / (N - 1) * 2 - 1;
            float a = ang[i] + t * spin[i];
            var ring = CoreAt + new Vector2(Mathf.Cos(a) * rad[i], Mathf.Sin(a) * rad[i] * 0.62f);
            var cloud = CoreAt + BossPaint.Rot(cloudOff[i], t * 20f) + new Vector2(0, 12 * Mathf.Sin(t * 3 + phase[i]));
            var wave = CoreAt + new Vector2(u * 280 + 16 * Mathf.Sin(t * 2.4f + phase[i]), 60 * Mathf.Sin(u * 4.2f + t * 5.5f) - 20);
            // idle: the swarm reshapes every 2.4 s, ring to cloud to wave and round again
            float cyc = t / 2.4f; int f = Mathf.FloorToInt(cyc) % 3; float w = Mathf.SmoothStep(0, 1, Mathf.Clamp01((cyc - Mathf.Floor(cyc) - 0.65f) / 0.35f));
            Vector2 A = f == 0 ? ring : f == 1 ? cloud : wave, B = f == 0 ? cloud : f == 1 ? wave : ring;
            var p = Vector2.Lerp(A, B, w);
            if (leanW > 0.001f)
            {
                // a fist: the moths leave the body and gather into a tight knot over the locked hero, above its head (knotLocal),
                // stretched along the line from the core; about 170 px across at the defaults (knotRadius 70, knotLength 60).
                // Each moth leaves on its own share of the gather (knotStagger), so the stream of moths reads, not a jump.
                var kt = Tuning<CinderSwarmTuning>.I;
                float fa = ang[i] * 1.7f + t * 9f;
                var fist = knotLocal + leanDir * (kt.knotLength * 0.5f * u) + new Vector2(Mathf.Cos(fa), Mathf.Sin(fa)) * (kt.knotRadius * (0.45f + 0.55f * Mathf.Abs(Mathf.Sin(phase[i]))));
                float st = Mathf.Clamp01(kt.knotStagger), gw = Mathf.Clamp01(leanW * (1 + st) - phase[i] / 10f * st);
                p = Vector2.Lerp(p, fist, Ease.InOutSine(gw));
            }
            if (sheetW > 0.001f)
            {
                var sheet = CoreAt + new Vector2(u * 310, -150 + 22 * Mathf.Sin(t * 9 + phase[i] * 3));
                p = Vector2.Lerp(p, sheet, sheetW);
            }
            if (tight > 0.001f)
            {
                float sa = ang[i] + t * 7f * Mathf.Sign(spin[i]);
                float rr = (40 + 50 * Mathf.Abs(Mathf.Sin(phase[i]))) * (1 - 0.45f * tight);
                var sun = CoreAt + new Vector2(Mathf.Cos(sa), Mathf.Sin(sa)) * rr;
                p = Vector2.Lerp(p, sun, tight);
            }
            return p;
        }

        protected override void TickParts(float dt)
        {
            var tk = Tuning<CinderSwarmTuning>.I;
            float t = time, e = 1 - Mathf.Exp(-dt * 14);
            // the gather into the strike knot runs over about half a second so the moths are seen leaving the body; letting go is quick
            leanW = Mathf.Lerp(leanW, leanGoal, leanGoal > leanW ? 1 - Mathf.Exp(-dt * 5) : e); sheetW = Mathf.Lerp(sheetW, sheetGoal, e);
            if (knotSlot >= 0 && knotSlot < 5)
            {
                knotLocal = KnotLocal(knotSlot);
                var kd = knotLocal - CoreAt; leanDir = kd.sqrMagnitude > 1 ? kd.normalized : Vector2.down;
            }
            tight = Mathf.Lerp(tight, tightGoal, 1 - Mathf.Exp(-dt * 10)); heat = Mathf.Lerp(heat, heatGoal, e);
            tightGoal = Mathf.MoveTowards(tightGoal, 0, dt * 0.8f); heatGoal = Mathf.MoveTowards(heatGoal, 0, dt * 0.8f);
            flare = Mathf.MoveTowards(flare, 0, dt * 1.6f); scatter = Mathf.MoveTowards(scatter, 0, dt * 1.4f); stun = Mathf.MoveTowards(stun, 0, dt * 0.8f);
            if (dying) dieT += dt;

            lastDt = dt;
            int awayN = 0;
            float underPlate = HeroesFx.Now - vortexAt < 0.1f ? vortexA : 0;
            float jitAmp = (1 - 0.6f * tight) * (1 + stun + 0.6f * buzz), k = 320f, damp = 22f;
            float sdt = Mathf.Min(dt, 1f / 30f);   // explicit spring: a long frame would fling the moths
            bool mothArt = MothArt; var pk = Tuning<PlainHitTuning>.I; MothsOut = 0;
            for (int i = 0; i < N; i++)
            {
                var m = moth[i]; var gl = mothGlow[i];
                if (away[i] > 0)
                {
                    // out on an attack: hidden, parked on the core so it bursts back out of it
                    away[i] -= dt; awayN++;
                    m.enabled = gl.enabled = mothLit[i].enabled = false;
                    mp[i] = CoreAt; float a0 = R(0, Mathf.PI * 2); mv[i] = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 500;
                    continue;
                }
                m.enabled = gl.enabled = mothLit[i].enabled = true;
                // twitch: every 0.08 to 0.35 s each moth darts to a new offset
                jitT[i] -= dt;
                if (jitT[i] <= 0) { jitT[i] = R(0.08f, 0.35f); float ja = R(0, Mathf.PI * 2), jr = R(6, 28); jitGoal[i] = new Vector2(Mathf.Cos(ja), Mathf.Sin(ja)) * jr; }
                jit[i] = Vector2.Lerp(jit[i], jitGoal[i], 1 - Mathf.Exp(-dt * 25));
                var goal = Form(i, t) + jit[i] * jitAmp;
                var outward = (goal - CoreAt).sqrMagnitude > 1 ? (goal - CoreAt).normalized : Vector2.up;
                float peel = Peel(pk, i); if (peel > 0) { MothsOut++; goal += outward * (peel * PlainHitTuning.Of(pk.mothReach, PlainSize) * (Calm ? pk.calm : 1)); }
                goal += outward * scatter * 220 + Vector2.down * 90 * stun;
                if (dying) goal = CoreAt + outward * (300 + 900 * dieT);
                mv[i] += (goal - mp[i]) * k * sdt - mv[i] * damp * sdt;
                mp[i] += mv[i] * sdt;

                var rt = m.rectTransform;
                rt.anchoredPosition = mp[i]; gl.rectTransform.anchoredPosition = mp[i];
                if (mv[i].sqrMagnitude > 1600) rotA[i] = Mathf.LerpAngle(rotA[i], Mathf.Atan2(mv[i].y, mv[i].x) * Mathf.Rad2Deg - 90, 1 - Mathf.Exp(-dt * 18));
                rt.localRotation = Quaternion.Euler(0, 0, rotA[i]);
                float flap = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * (38 - 20 * stun) + phase[i]));
                float grow = 1 + tk.knotMothGrow * leanW;   // the gathered moths swell so the knot reads at a glance
                if (mothArt)
                {
                    // the painted moth (as in travel) instead of the code shape, which read as lemon blocks in the knot; its
                    // cells already flap, so no x squash, and it is sized like the travelling moths
                    m.sprite = MothFrame(t, phase[i]); if (!Outlined) mothLit[i].sprite = m.sprite;
                    float ps = grow * tk.paintedMothScale;
                    rt.localScale = new Vector3(ps, ps, 1);
                }
                else rt.localScale = new Vector3(flap * grow, grow, 1);
                var lt = mothLit[i].rectTransform;
                lt.anchoredPosition = mp[i]; lt.localRotation = rt.localRotation; lt.localScale = rt.localScale;
                float fade = dying ? Mathf.Clamp01(1 - dieT / 0.9f) : 1;
                // painted: the painting already has the resting moths, so code moths only show as the swarm crushes into the sun
                // or gathers into a wind-up shape (the strike knot, the sweep sheet)
                float paintA = painted ? Mathf.Clamp01(tight + scatter + leanW + sheetW + peel * 2) : 1;
                // under Wildfire's painted vortex the crushed moths would pile up as dark shapes on the sun: the plate is the swarm there
                paintA *= 1 - underPlate;
                m.color = new Color(1, 1, 1, fade * paintA);
                // no flat colour layer over a painted moth (art list): it read as lemon blocks in the knot
                if (mothArt && Outlined)
                {
                    // the moths about to strike catch fire at the edges as they gather: every second one, so the knot does not burn white
                    LayGlow(lt, mp[i], rt.localRotation, size[i] * rt.localScale.x, WingShare[MothCell(t, phase[i])]);
                    mothLit[i].color = new Color(1, 1, 1, (i & 1) == 0 ? tk.outlineAlpha * leanW * fade * paintA : 0);
                }
                else mothLit[i].color = Fx.Hdr(tk.mothGlow, mothArt ? 0 : tk.knotMothLight * leanW * fade * paintA);
                float flick = 0.75f + 0.25f * Mathf.PerlinNoise(t * 6 + phase[i], 0.5f);
                // moths bunch at the core when hot: keep their glow flat so the charge does not blow out; under the vortex
                // plate the glow goes too, or 34 glows stack the sun to white
                float glA = (0.75f + 0.12f * heat + 0.5f * flash) * flick * fade * (painted ? 0.35f * (1 - underPlate) + 0.65f * paintA : 1);
                var glC = Color.Lerp(pal.accent, pal.second, heat * 0.7f);
                // gathered in the knot: the travelling moths' glow (mothGlow at knotMothGlow), scaled from their material
                // strength to this one's 2.4 so it reads the same
                float knotA = tk.knotMothGlow * tk.mothGlowBright / 2.4f * flick * fade;
                gl.color = Fx.Hdr(Color.Lerp(glC, tk.mothGlow, leanW), Mathf.Lerp(glA, knotA, leanW));
                gl.rectTransform.localScale = Vector3.one * (1 + 0.15f * heat) * grow;
            }

            awayFrac = Mathf.Lerp(awayFrac, (float)awayN / N, 1 - Mathf.Exp(-dt * 12));
            if (Posed && CoreAt != coreWas)
            {
                // the pose has its core elsewhere: the lights and the sparks go there with it, at once, as the picture does
                var to = CoreAt + new Vector2(0, Size / 2);
                coreHalo.rectTransform.anchoredPosition = aura.rectTransform.anchoredPosition = to;
                coreHeat.rectTransform.anchoredPosition = coreSpark.rectTransform.anchoredPosition = to + new Vector2(0, -10);
                if (stream != null) stream.transform.localPosition += (Vector3)(CoreAt - coreWas);
                coreWas = CoreAt;
            }
            // core: fast flicker, heats and swells with the mega charge and attack flares
            float fl = 0.8f + 0.2f * Mathf.PerlinNoise(t * 7, 0.3f);
            float hot = Mathf.Clamp01(heat + flare);
            float dieFade = dying ? Mathf.Clamp01(1 - dieT / 1.0f) : 1;
            float bk = showBroken ? tk.brokenGlow : 1f;   // the break pose is a guttering ember: the code core glow drops with it
            // painted, the Wildfire sun glow is the sun: the code core glows fade as the swarm heats, or they stack it to a white disc
            float hush = painted ? 1 - tk.coreHushOnHeat * heat : 1;
            coreHalo.color = Fx.Hdr(Color.Lerp(pal.accent, pal.second, hot * 0.6f), (0.6f + 0.5f * hot) * fl * dieFade * bk * hush);
            coreHalo.rectTransform.localScale = Vector3.one * (1 + 0.45f * heat + 0.25f * flare);
            coreHeat.color = Fx.Hdr(pal.second, (0.3f + 0.6f * hot) * fl * dieFade * bk * hush * LifeGlow);   // LifeGlow: the slow pulse of fight screen B
            coreHeat.rectTransform.localScale = Vector3.one * (1 + 0.6f * hot);
            coreSpark.color = Fx.Hdr(Color.Lerp(pal.second, Color.white, 0.5f + 0.5f * hot), (0.7f + 0.3f * fl) * dieFade * bk * hush);
            coreSpark.rectTransform.localScale = Vector3.one * (1 + 0.6f * hot + 0.15f * Mathf.Sin(t * 23));
            core.rectTransform.localScale = Vector3.one * (1 + 0.03f * Mathf.Sin(t * 9) - 0.08f * tight + 0.05f * flare);
            coreFlash.rectTransform.localScale = core.rectTransform.localScale;
            coreFlash.color = new Color(1, 1, 1, flash * 0.8f);
            aura.color = Fx.Hdr(pal.accent, ((painted ? 0.28f : 0.4f) + 0.3f * heat) * dieFade);
            if (painted)
            {
                // the cloud sways and swells about the core; it thins while the moths are out on an attack or crushed into the sun
                holder.localRotation = Quaternion.Euler(0, 0, 2.5f * Mathf.Sin(t * 0.9f));
                float sw = 1 + 0.02f * Mathf.Sin(t * 3.1f) + 0.04f * flare - 0.1f * tight;
                holder.localScale = new Vector3(sw, sw, 1);
                float figA = (1 - 0.5f * tight) * (1 - 0.45f * awayFrac) * (1 - tk.figureDimOnWindup * Mathf.Max(leanW, sheetW)) * dieFade;
                if (PoseMoved) figA = 1;   // a pose is the swarm itself: it never thins while the loose moths are out, or on the floor
                figure.color = new Color(1, 1, 1, figA);
                if (brokenImg != null) brokenImg.color = new Color(1, 1, 1, dieFade);
                artFlash.color = new Color(1, 1, 1, flash * 0.8f);
                SetBroken(dead || time < brokenUntil);
                // the break painting is sparse: code embers keep it alive
                if (showBroken && !dead && time >= nextBrokenEmber)
                {
                    nextBrokenEmber = time + tk.brokenEmberGap;
                    var be = Fx.Embers(pal.second, pal.accent).Count(6); be.radius = 150; be.speedMax = 200; be.gravity = -90;
                    Fx.Emit(FxLayer.Impact, BodyToPlay(CoreAt + new Vector2(R(-40, 40), R(-30, 50))), be);
                }
            }
            TickWindup(tk, dieFade);
            TickTele(dt);
        }

        /// <summary>
        /// The wind-up on the figure while an attack is locked: a hot knot where the moths bunch toward the target card
        /// (strike) or a long ember glow under the flat sheet (sweep), both pulsing, with motes pulled into them.
        /// </summary>
        void TickWindup(CinderSwarmTuning k, float fade)
        {
            float pul = 0.7f + 0.3f * Mathf.Sin(time * k.windupPulse);
            var knotAt = knotLocal;
            knotGlow.rectTransform.anchoredPosition = knotAt + new Vector2(0, Size / 2);
            knotGlow.rectTransform.sizeDelta = Vector2.one * k.knotGlowSize * (0.8f + 0.25f * pul);
            // ember orange, a little hotter on the pulse; the spark yellow it used washed the knot lemon
            var knotCol = MothArt ? Color.Lerp(k.emberOrange, pal.accent, 0.3f + 0.2f * pul) : Color.Lerp(pal.accent, pal.second, 0.5f + 0.5f * pul);
            knotGlow.color = Fx.Hdr(knotCol, k.knotGlowAlpha * leanW * pul * fade);
            var sheetAt = CoreAt + new Vector2(0, -k.sheetBelow);
            sheetGlow.rectTransform.anchoredPosition = sheetAt + new Vector2(0, Size / 2);
            sheetGlow.rectTransform.sizeDelta = new Vector2(k.sheetGlowSize.x * (0.4f + 0.6f * sheetW), k.sheetGlowSize.y * (0.85f + 0.2f * pul));
            sheetGlow.color = Fx.Hdr(Color.Lerp(pal.accent, pal.second, 0.3f * pul), k.sheetGlowAlpha * sheetW * pul * fade);
            // only while the telegraph holds the shape (goal at 1), not while an attack is easing it back
            float hold = Mathf.Max(leanGoal * leanW, sheetGoal * sheetW);
            if (hold > 0.6f && !dying && time >= nextWindMote)
            {
                nextWindMote = time + k.windupMoteEvery;
                var mo = Fx.Motes(pal.second, pal.accent).Count(k.windupMotes); mo.inward = 150; mo.lifeMin = 0.22f; mo.lifeMax = 0.32f; mo.orbit = 300;
                Fx.Emit(FxLayer.Impact, BodyToPlay(leanGoal > 0 ? knotAt : sheetAt), mo);
            }
        }

        /// <summary>The strike knot for hero <paramref name="slot"/> in body px: knotAbove over its head point, knotReach of
        /// the way from the hive core's x to its column (FightLayout through HeroesFx.CardHead). The bubble over the head
        /// stays clear under it.</summary>
        Vector2 KnotLocal(int slot)
        {
            var k = Tuning<CinderSwarmTuning>.I;
            if (slot < 0 || slot >= 5 || body == null) return CoreAt + leanDir * k.knotDistance;
            var head = HeroesFx.CardHead(slot); var core = BodyToPlay(CoreAt);
            var play = new Vector2(Mathf.Lerp(core.x, head.x, k.knotReach), head.y + k.knotAbove);
            return PlayToBody(play);
        }

        /// <summary>The inverse of BodyToPlay: a play pixel (impact layer) as body px from the body centre.</summary>
        Vector2 PlayToBody(Vector2 play) => (Vector2)body.InverseTransformPoint(S.Layer(FxLayer.Impact).TransformPoint(play)) - new Vector2(0, Size / 2);

        /// <summary>True while hero <paramref name="s"/> stands on the shown bars (the held, pre-hit value, so a hero this
        /// attack drops still counts as hit). With no fight bars (a preview) every slot counts.</summary>
        /// <summary>A standing hero this attack hits (Lab 'lure' spares the ones over no fire).</summary>
        bool Struck(int s) => Standing(s) && (AtkCols >> s & 1) == 1;
        /// <summary>This place in the row, in slots, stands on a hero that is hit, or between two of them.</summary>
        bool Burns(float slot) => (AtkCols >> Mathf.FloorToInt(slot + 0.01f) & 1) == 1 && (AtkCols >> Mathf.CeilToInt(slot - 0.01f) & 1) == 1;
        bool Standing(int s) => s >= 0 && s < 5 && (fx == null || fx.shown == null || !fx.shown.ready || fx.shown.hp[s] > 0);

        /// <summary>An ember scorch rim behind hero <paramref name="s"/>'s figure (HeroesFx.FigureGlow, behind, additive), flickering
        /// as it fades over figureScorchLife; it rides the figure's shove and lean. Over the figure it washed the struck heroes
        /// to pale peach (polish judge 3), so it is a rim now, by the round 5 rule in HeroesFx.</summary>
        void FigureScorch(int s, float delay = 0)
        {
            var k = Tuning<CinderSwarmTuning>.I;
            if (fx == null || s < 0 || s >= 5 || k.figureScorchLife <= 0) return;
            var col = k.emberOrange; col.a = 1; float a0 = k.figureScorchAlpha, ph = Fx.Rand(0, 10);
            fx.FigureGlow(s, col, k.figureScorchLife, p => a0 * (0.8f + 0.2f * Mathf.PerlinNoise(p * 9 + ph, 0.3f)) * Mathf.Clamp01(p * 12) * (1 - Ease.InQuad(p)), 1.03f, true, true, 1.2f, delay, true);
        }

        /// <summary>A burst of fire on <paramref name="at"/>: the moving sheet (flip-fire-burst) behind the hero figures, the
        /// painted ember-burst without it; false when both are missing.</summary>
        bool EmberBurst(Vector2 at, float size, float delay = 0)
        {
            var k = Tuning<CinderSwarmTuning>.I; float fast = CutsceneDirector.FastMode ? k.flipFast : 1;
            if (Behind(Fx.Flip(FxLayer.Impact, "flip-fire-burst", at, size * k.burstFlip.x, k.burstFlip.y * fast, null, Fx.Rand(-50, 50), k.burstFlip.z, delay, true)) != null) return true;
            var sp = FxArt.Get("ember-burst");
            if (sp == null) return false;
            float a0 = k.burstAlpha, rot0 = Fx.Rand(0, 360);
            // behind the hero figures (Back layer), by the round 5 rule: on the chest at 0.8 additive it washed the figure out
            S.Sprite(FxLayer.Back, sp, at, Vector2.one * size * 0.4f, new Color(1, 1, 1, 0), FxMat.Add(1.2f), Mathf.Max(0.05f, k.burstLife), (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * size * (0.4f + 0.6f * Ease.OutCubic(p));
                it.rt.localRotation = Quaternion.Euler(0, 0, rot0 + 20 * p);
                it.img.color = new Color(1, 1, 1, a0 * Mathf.Clamp01(p * 8) * (1 - Ease.InQuad(p)));
            }, delay, true);
            return true;
        }

        // ------------------------------------------------------------------ painted parts

        /// <summary>The -bg painting behind the boss, cropped to the boss panel (1000x700 play px centred 65 px above the boss
        /// centre) by uvRect, with the cracked ground and horizon low in the crop, and tinted darker.</summary>
        void BuildBg(CinderSwarmTuning k)
        {
            var go = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rt = (RectTransform)go.transform; rt.SetParent(root, false); rt.SetAsFirstSibling();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = k.bgSize; rt.anchoredPosition = k.bgOffset;
            bgImg = go.GetComponent<RawImage>(); bgImg.raycastTarget = false;
            var tex = art.bg.texture; var tr = art.bg.textureRect;
            bgImg.texture = tex;
            // 1000 px wide shows the whole width; 700 px tall is 717 of 1536 rows. Rows 380..1097 from the top: the smoke beams
            // above, the burning horizon (row 905) and the cracked ground below it.
            float h = k.bgSize.y / (k.bgSize.x * tr.height / tr.width);
            float y0 = 1f - k.bgCropRow / k.bgImageRows;
            bgImg.uvRect = new Rect(tr.x / tex.width, tr.y / tex.height + y0 * tr.height / tex.height, tr.width / tex.width, h * tr.height / tex.height);
            bgImg.color = k.bgTint;
            AddBackdropShade(rt);
        }

        /// <summary>Shows the break pose (or the standing cloud) at once. Instant, so an impact frame taken on the same frame
        /// silhouettes the right pose.</summary>
        void SetBroken(bool on)
        {
            if (!painted || brokenImg == null || showBroken == on) return;
            var k = Tuning<CinderSwarmTuning>.I;
            showBroken = on;
            figure.enabled = !on; brokenImg.enabled = on;
            artFlash.sprite = on ? art.broken : art.figure;
            artFlash.rectTransform.pivot = on ? k.brkCoreUV : k.figCoreUV;
            Targets = new[] { (on ? brokenImg : figure).rectTransform, swarmRt };
            flash = Mathf.Max(flash, 0.7f);   // a white pop hides the swap
        }

        /// <summary>The -cutin painting as a 0.6 s letterbox band over the boss panel when a mega starts charging: it snaps open,
        /// pans a little, and closes, cropped (not squashed) by uvRect around the big moth's head. The mega name stamp draws over it.</summary>
        List<RectTransform> hiddenRing; float cutinEnd = -9;

        void PlayCutin()
        {
            // the band reaches above the top of BossStage's mega charge ring (an ellipse 430 px tall around the boss) while it is
            // up: at 300 px the ring's lit top segment poked out above the band as a stray white arc (cutinHeight default is 420)
            var k = Tuning<CinderSwarmTuning>.I;
            float life = k.cutinLife, full = k.cutinHeight; const float w = 1080f;
            float openT = k.cutinOpen, closeT = k.cutinClose, headV = k.cutinHeadV;
            var sp = art.cutin; var tex = sp.texture; var tr = sp.textureRect;
            float imgH = w * tr.height / tr.width;                 // 720 px tall at full width
            var grp = S.Group(FxLayer.CineFront, new Vector2(540, Centre.y + k.cutinAbove), life, null, 0, true);
            var go = new GameObject("CinderCutin", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rt = (RectTransform)go.transform; rt.SetParent(grp.rt, false); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;
            var ri = go.GetComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false;
            Image Edge()
            {
                var e = new GameObject("edge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var ert = (RectTransform)e.transform; ert.SetParent(grp.rt, false); ert.anchorMin = ert.anchorMax = new Vector2(0.5f, 0.5f);
                ert.sizeDelta = Vector2.zero;
                var im = e.GetComponent<Image>(); im.sprite = FxTex.Get(FxShape.Square); im.material = FxMat.Add(3f); im.raycastTarget = false; im.color = new Color(1, 1, 1, 0);
                return im;
            }
            var top = Edge(); var bot = Edge();
            var pop = new GameObject("pop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var prt = (RectTransform)pop.transform; prt.SetParent(grp.rt, false); prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f); prt.sizeDelta = Vector2.zero;
            var pim = pop.GetComponent<Image>(); pim.sprite = FxTex.Get(FxShape.Square); pim.material = FxMat.Add(2f); pim.raycastTarget = false;
            // BossStage's mega charge ring (ring, cracks, segment stars, glow) pokes out below the band as a white fragment:
            // shrink those parts to nothing while the band is up and give them back when it closes. The name line stays.
            var ringParts = ChargeRingParts();
            void ShowRing(bool on)
            {
                if (!on && ringParts.Count == 0) ringParts = ChargeRingParts();
                foreach (var r in ringParts) if (r != null) r.localScale = on ? Vector3.one : Vector3.zero;
                hiddenRing = on ? null : ringParts;
            }
            cutinEnd = HeroesFx.Now + life;
            ShowRing(false);
            // if the band is torn down early (the fx stage cleared, a new fight) the ring still comes back
            grp.rt.gameObject.AddComponent<RingKeeper>().parts = () => ringParts;
            grp.done = _ => ShowRing(true);
            grp.tick = (it, p) =>
            {
                ShowRing(false);
                float t = p * life;
                float open = t < openT ? Ease.OutCubic(t / openT) : t > life - closeT ? 1 - Ease.InQuad((t - (life - closeT)) / closeT) : 1;
                float h = full * open;
                rt.sizeDelta = new Vector2(w, h);
                float uw = k.cutinCropW, uh = h / imgH * uw, ux = k.cutinPanStart + k.cutinPanDist * p;   // slow pan to the right
                float uy = Mathf.Clamp(headV - uh / 2, 0, 1 - uh);
                ri.uvRect = new Rect((tr.x + ux * tr.width) / tex.width, (tr.y + uy * tr.height) / tex.height, uw * tr.width / tex.width, uh * tr.height / tex.height);
                var edgeCol = Fx.Hdr(Color.Lerp(pal.second, Color.white, 0.3f), open > 0.02f ? 0.9f : 0);
                top.rectTransform.sizeDelta = bot.rectTransform.sizeDelta = new Vector2(w, 6);
                top.rectTransform.anchoredPosition = new Vector2(0, h / 2 + 3); bot.rectTransform.anchoredPosition = new Vector2(0, -h / 2 - 3);
                top.color = bot.color = edgeCol;
                prt.sizeDelta = new Vector2(w, h);
                pim.color = Fx.Hdr(new Color(1f, 0.9f, 0.7f), 0.7f * (1 - Mathf.Clamp01(t / 0.12f)));
            };
        }

        /// <summary>Gives the charge ring parts back their size when the cutin band is destroyed, however that happens.</summary>
        sealed class RingKeeper : MonoBehaviour
        {
            public Func<List<RectTransform>> parts;
            void OnDestroy() { var l = parts?.Invoke(); if (l != null) foreach (var r in l) if (r != null) r.localScale = Vector3.one; }
        }

        /// <summary>The parts of BossStage's mega charge ring under the board fx layer, found by name (MegaRing: ring, cracks,
        /// dot, chargeGlow); the mega name line is left out. Empty when the ring is not built.</summary>
        List<RectTransform> ChargeRingParts()
        {
            var list = new List<RectTransform>();
            var mr = S.Layer(FxLayer.BoardFx).Find("MegaRing");
            if (mr == null) return list;
            foreach (Transform c in mr)
                if (c.name == "ring" || c.name == "cracks" || c.name == "dot" || c.name == "chargeGlow") list.Add((RectTransform)c);
            return list;
        }

        // ------------------------------------------------------------------ telegraph markers

        sealed class TeleOwner : MonoBehaviour { public GameObject owned; void OnDestroy() { if (owned != null) Destroy(owned); } }

        void BuildTele()
        {
            var go = new GameObject("CinderTele", typeof(RectTransform));
            tele = (RectTransform)go.transform; tele.SetParent(S.Layer(FxLayer.BoardFx), false);
            tele.anchorMin = tele.anchorMax = Vector2.zero; tele.pivot = new Vector2(0.5f, 0.5f); tele.anchoredPosition = Vector2.zero;
            root.gameObject.AddComponent<TeleOwner>().owned = go;   // dies with the boss view
            tether = TeleImg("tether", FxShape.Square, 2.6f); cardGlow = TeleImg("cardGlow", FxShape.Glow, 2.5f);
            cardRing = TeleImg("cardRing", FxShape.RingThin, 3f); coreMark = TeleImg("coreMark", FxShape.Glow, 3f);
            sweepLine = TeleImg("sweepLine", FxShape.Square, 3f); sweepGlow = TeleImg("sweepGlow", FxShape.Glow, 2.5f);
        }

        Image TeleImg(string name, FxShape sh, float intensity)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(tele, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
            var im = go.GetComponent<Image>(); im.sprite = FxTex.Get(sh); im.material = FxMat.Add(intensity); im.raycastTarget = false; im.color = new Color(1, 1, 1, 0);
            return im;
        }

        /// <summary>The target and warning beats: an ember tether from the hive core to the locked card with a closing ring on it
        /// (strike), a hot line along the hero row (sweep), a pulse on the core (all, strongest for the mega). Unlocked, they
        /// show faintly so the glance reads before the lock. Goals come from Telegraph; a gap in calls fades them out.</summary>
        void TickTele(float dt)
        {
            bool seen = time - teleSeen < 0.12f;
            bool tgt = teleTarget >= 0 && teleTarget < 5;
            bool strike = seen && teleKind == "strike" && tgt, sweep = seen && teleKind == "sweep", mega = seen && teleKind == "mega";
            strikeP = Mathf.MoveTowards(strikeP, strike ? (teleLocked ? 1 : 0.3f) : 0, dt * (strike && teleLocked ? 3.5f : 6f));
            sweepP = Mathf.MoveTowards(sweepP, sweep ? (teleLocked ? 1 : 0.25f) : 0, dt * (sweep && teleLocked ? 4f : 6f));
            megaP = Mathf.MoveTowards(megaP, mega ? 1 : 0, dt * 4f);
            float pul = 0.65f + 0.35f * Mathf.Sin(HeroesFx.Now * 14);
            var c0 = BodyToPlay(CoreAt);
            var hot = Color.Lerp(pal.accent, pal.second, 0.5f);

            Vector2 at = tgt ? HeroesFx.CardTop(teleTarget) : c0;
            var d = at - c0; float len = d.magnitude;
            tether.rectTransform.anchoredPosition = (c0 + at) / 2;
            // no tether line: BossStage's aim line (shown at Lock only) is the one line, as in the HTML game
            tether.rectTransform.sizeDelta = new Vector2(0, 0);
            tether.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            tether.color = Fx.Hdr(hot, 0);
            // a faint ember glow on the chest (BossStage's red rim is the lock mark), and the closing ring on the knot the moths
            // gather into over the hero, not round its head where the Strike bubble sits
            var tk = Tuning<CinderSwarmTuning>.I;
            var chest = tgt ? HeroesFx.Card(teleTarget) : c0;
            cardGlow.rectTransform.anchoredPosition = chest;
            cardGlow.rectTransform.sizeDelta = new Vector2(220, 260) * (1 + 0.1f * Mathf.Sin(HeroesFx.Now * 14));
            cardGlow.color = Fx.Hdr(tk.emberOrange, 0.3f * strikeP * pul);
            cardRing.rectTransform.anchoredPosition = tgt ? BodyToPlay(knotLocal) : at;
            cardRing.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(360, 2 * tk.knotRadius + 60, strikeP);
            cardRing.color = Fx.Hdr(tk.emberOrange, strikeP * strikeP * 0.6f * leanW);
            coreMark.rectTransform.anchoredPosition = c0;
            coreMark.rectTransform.sizeDelta = Vector2.one * (230 + 60 * megaP) * (1 + 0.2f * Mathf.Sin(HeroesFx.Now * 16));
            coreMark.color = Fx.Hdr(Color.Lerp(pal.accent, pal.second, 0.6f), (0.35f * strikeP + 0.3f * sweepP + Tuning<CinderSwarmTuning>.I.megaMarkAlpha * megaP) * pul);

            // no hot line: a 4 px straight line at the head line was a hard cut across the heads. BossStage rims every hero a
            // locked sweep will hit; here only a soft ember haze on the chests, no edge anywhere
            float y = HeroesFx.Card(2).y, w = 1000 * Ease.OutCubic(sweepP);
            sweepLine.rectTransform.sizeDelta = Vector2.zero;
            sweepLine.color = Fx.Hdr(pal.second, 0);
            sweepGlow.rectTransform.anchoredPosition = new Vector2(540, y);
            sweepGlow.rectTransform.sizeDelta = new Vector2(w * 1.15f, 300);
            sweepGlow.color = Fx.Hdr(tk.emberOrange, sweepP * 0.25f * pul);
        }

        public override void Telegraph(string kind, int target, bool locked)
        {
            teleSeen = time; teleKind = kind ?? ""; teleTarget = target; teleLocked = locked;
            leanGoal = 0; sheetGoal = 0; buzz = locked ? 1 : 0;
            if (!locked || kind == "mega") return;   // the mega shape comes from MegaCharge
            if (kind == "sweep") sheetGoal = 1;
            else if (target >= 0 && target < 5) { leanGoal = 1; knotSlot = target; }   // TickParts moves the knot over this hero
        }

        public override void MegaCharge(float charge, float cracks)
        {
            // BossStage calls this every frame while a mega is planned; a gap means a new mega just started (the same frame
            // BossStage stamps its name)
            if (time - megaSeen > 0.5f && painted && art.cutin != null) PlayCutin();
            megaSeen = time;
            // safety: if the band was cleared before its end ran, give the charge ring back
            if (hiddenRing != null && HeroesFx.Now > cutinEnd + 0.1f) { foreach (var r in hiddenRing) if (r != null) r.localScale = Vector3.one; hiddenRing = null; }
            tightGoal = Mathf.Max(tightGoal, 0.35f + 0.65f * charge);
            heatGoal = Mathf.Max(heatGoal, 0.3f + 0.7f * charge);
            buzz = Mathf.Max(buzz, cracks);   // damage shakes moths loose from the sun
        }

        // ------------------------------------------------------------------ reactions

        /// <summary>The cloud opens as the moths leave and draws together as they come back.</summary>
        protected override BossPose PlainPose(PlainHitTuning k, float t, float side)
        {
            float s = Mathf.Clamp01(t / 0.05f) * Mathf.Cos(t * 1.8f * 2 * Mathf.PI) * Mathf.Exp(-t * 5);
            return new BossPose { sx = s * k.cloudOpen, sy = s * k.cloudOpen, dx = side * 10 * Mathf.Max(0, s) };
        }

        /// <summary>Its moths are bunched to strike or crushed into the sun, so none can leave the cloud.</summary>
        bool Bunched => tight > 0.1f || leanW > 0.1f || sheetW > 0.1f;
        /// <summary>The moths are loose over the board (Lab 'lure').</summary>
        bool Loose => G != null && G.boss != null && G.boss.Swarm >= 0 || fx.Lure != null && fx.Lure.Out;

        /// <summary>Bunched, or in a painted pose, its own moths are busy: painted ones fly off the cloud and back in their place.</summary>
        protected override void PlainChips(PlainHitTuning k, Vector2 at, float share)
        {
            if (!Bunched && !PoseMoved || dying || Loose || !FxArt.Usable("cinder-moth")) return;
            int n = Mathf.Max(1, Mathf.RoundToInt(PlainHitTuning.Of(k.moths, PlainSize) * 0.6f * share)); float reach = PlainHitTuning.Of(k.mothReach, PlainSize) * share, turn = R(0, 360);
            for (int i = 0; i < n; i++)
            {
                var dir = BossPaint.Rot(Vector2.up, turn + i * 137.5f); float size = R(46, 64), far = reach * R(0.7f, 1f); int cell = i & 3;
                S.Sprite(FxLayer.Impact, FxArt.Get("cinder-moth", cell), BodyToPlay(CoreAt), new Vector2(size, size / FxArt.Aspect("cinder-moth", 4)), Color.clear, FxMat.Alpha(1.3f), k.mothTime.y, (it, p) =>
                {
                    float t = p * k.mothTime.y; bool back = t > k.mothTime.x; if (body == null) return;
                    float o = back ? 1 - Ease.InOutSine((t - k.mothTime.x) / (k.mothTime.y - k.mothTime.x)) : Ease.OutCubic(t / k.mothTime.x);
                    it.rt.anchoredPosition = BodyToPlay(CoreAt + dir * (120 + far * o)); it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - (back ? -90 : 90));
                    it.img.sprite = FxArt.Get("cinder-moth", (cell + (Calm ? 0 : (int)(t * 18))) & 3); it.img.color = new Color(1, 1, 1, Mathf.Clamp01(o * 3));
                });
            }
        }

        /// <summary>Moths out after a plain match, this frame.</summary>
        public int MothsOut { get; private set; }
        /// <summary>
        /// How far moth <paramref name="i"/> is out after a plain match: 0 in the cloud, 1 where it turns. Every fifth or so goes for a
        /// three, half of them for a five. None while the swarm is needed elsewhere: gathered to strike, in its sun, loose over
        /// the board, dazed.
        /// </summary>
        float Peel(PlainHitTuning k, int i)
        {
            float t = PlainAge - 0.004f * (i % 7); if (t <= 0 || t >= k.mothTime.y || i * 13 % N >= Mathf.RoundToInt(PlainHitTuning.Of(k.moths, PlainSize))) return 0;
            if (PoseMoved || dying || Bunched || Loose) return 0;
            return t < k.mothTime.x ? Ease.OutCubic(t / k.mothTime.x) : 1 - Ease.InOutSine((t - k.mothTime.x) / (k.mothTime.y - k.mothTime.x));
        }

        public override void Hit(double d, bool big, int c)
        {
            base.Hit(d, big, c);
            scatter = Mathf.Min(1, scatter + (big ? 0.7f : 0.25f));
            Kick(big ? 520 : 180);
            if (big)
            {
                var sp = Fx.Sparks(pal.second, pal.accent).Count(12); sp.speedMin = 300; sp.speedMax = 800; sp.radius = 60;
                Fx.Emit(FxLayer.Impact, BodyToPlay(CoreAt), sp);
            }
        }

        protected override void BrokenPose(float hold) { brokenUntil = time + hold; SetBroken(true); }
        public override void OnMegaBreak()
        {
            brokenUntil = time + Tuning<CinderSwarmTuning>.I.breakHold; SetBroken(true);   // before the impact frame BossStage takes next
            base.OnMegaBreak();
            if (EndingsEnabled) { SplitSwarm(); return; }
            tight = tightGoal = 0; heat = heatGoal = 0; scatter = 1; Kick(900);
            var sp = Fx.Sparks(pal.accent, pal.outline).Count(18); sp.radius = 80;
            Fx.Emit(FxLayer.Impact, BodyToPlay(CoreAt), sp);
            // the break painting is sparse, so a burst of code embers fills it
            var em = Fx.Embers(pal.second, pal.accent).Count(36); em.radius = 170; em.speedMax = 300; em.gravity = -60;
            Fx.Emit(FxLayer.Impact, BodyToPlay(CoreAt), em);
        }

        public override void OnFizz() { base.OnFizz(); heatGoal = 0; scatter = Mathf.Max(scatter, 0.4f); }

        void SplitSwarm()
        {
            var k = Tuning<HitFeelTuning>.I;
            float life = k.Duration(k.cancelSeconds);
            Vector2 at = BodyToPlay(CoreAt);
            tight = tightGoal = heat = heatGoal = 0;
            if (Calm)
            {
                EndingRim("Split swarm left", at + Vector2.left * k.mothGap, pal.accent, k.cancelRimSize, life);
                EndingRim("Split swarm right", at + Vector2.right * k.mothGap, pal.accent, k.cancelRimSize, life);
                return;
            }
            for (int side = -1; side <= 1; side += 2)
            {
                var b = CancelDebris(pal.second, pal.accent, k.mothCountPerSide, life);
                b.shape = FxShape.Moth; b.angle = side < 0 ? 180f : 0f; b.arc = k.mothArc;
                b.sizeMax = k.mothSize; b.speedMin = k.mothSpeed.x; b.speedMax = k.mothSpeed.y;
                b.gravity = 0;
                Fx.Emit(FxLayer.Impact, at + Vector2.right * (side * k.mothGap), b.Art("cinder-moth", k.endingRimBright));
            }
        }

        public override void OnBreak() { base.OnBreak(); if (!EndingsEnabled) { scatter = 1; stun = 1.2f; Kick(600); } }

        public override float Die()
        {
            dead = true; SetBroken(true);   // before base.Die takes its impact frame
            dying = true; dieT = 0; Kick(700);
            if (stream != null) stream.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (EndingsEnabled) return base.Die();
            var em = Fx.Embers(pal.second, pal.accent).Count(40); em.radius = 120; em.speedMax = 420;
            Fx.Emit(FxLayer.Impact, BodyToPlay(CoreAt), em);
            return base.Die();
        }

        public override void Enter()
        {
            base.Enter();
            // the moths stream in from every side and settle into the ring
            for (int i = 0; i < N; i++) { float a = R(0, Mathf.PI * 2); mp[i] = CoreAt + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R(700, 1000); mv[i] = Vector2.zero; away[i] = 0; }
            flare = 1;
        }

        void Kick(float speed)
        {
            for (int i = 0; i < N; i++) { float a = R(0, Mathf.PI * 2); mv[i] += new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed * R(0.5f, 1f); }
        }

        // ------------------------------------------------------------------ attacks

        public override float Attack(string kind, int target, bool sweep, bool mega)
        {
            // Rules emits Wildfire as kind "mega" (sweep true). The director's mega flag also reads the boss state after
            // the next attack is planned, so a strike or sweep right before a mega arrives with mega true: play it plain.
            if (kind == "mega") return Wildfire();
            if (sweep || kind == "sweep") return Sweep();
            return Strike(target);
        }

        // Every attack has four steps the eye can follow. Wind-up: the moths gather on the figure while the attack is locked
        // (TickWindup), and the knot or sheet flares as it is thrown. Travel: streams of coal moths, each dragging a burning
        // ribbon that stays lit behind them. Impact: sized by weight (strike: one card, flare, star, shards; sweep: a band
        // across the row; Wildfire: the -fx plate as a wall of moths, the row on fire). Aftermath: cinders, burn glow and
        // smoke on what was hit. The hit times are the same as before part 9; only the picture inside them changed.

        float Strike(int target)
        {
            var k = Tuning<CinderSwarmTuning>.I;
            if (target < 0 || target > 4) target = 2;
            float rear = 0.09f, travel = 0.15f, gap = 0.05f, land = rear + travel;
            int hit = HitSlot(target);
            var chest = HeroesFx.Card(hit);   // moths, burst and scorch go where the hit goes (the guard's chest)
            // the knot the moths gathered into over the marked hero (it still sits over the hero that was marked)
            knotSlot = target; knotLocal = KnotLocal(target);
            var kd = knotLocal - CoreAt; leanDir = kd.sqrMagnitude > 1 ? kd.normalized : Vector2.down;
            leanW = 1; flare = Mathf.Max(flare, 0.6f);
            var dir = (HeroesFx.Card(target) - Centre).normalized;
            Key(new BossPose { dx = dir.x * 20, dy = -8, sy = -0.06f, rot = -dir.x * 4 }, rear * 0.8f, 0.05f, 0.25f);
            // the hp bar waits a moment after the burst, so the hit reads before the number drops
            if (fx != null) fx.HoldHero(hit, land + k.strikeHold);
            var knotPlay = BodyToPlay(knotLocal);
            // ember gold at a capped strength, so the knot reads as a hot clump of moths, not a white disc
            Fx.Glow(FxLayer.Impact, knotPlay, Fx.Hdr(Color.Lerp(pal.second, k.emberOrange, 0.6f), k.strikeReleaseAlpha), k.strikeReleaseGlow, rear + 0.1f, k.strikeReleaseBright, 0, 0.6f);
            var down = chest - knotPlay; var side = down.sqrMagnitude > 1 ? new Vector2(-down.y, down.x).normalized : Vector2.right;
            // every stream bows the same way, out from the screen middle, so the swarm pours down a curve into the chest
            float outward = chest.x < 540 ? -1 : 1;
            var curve = new Vector2(outward * k.strikeCurve, k.strikeCurve * 0.25f);
            int per = 1 + Mathf.Max(0, k.strikeStream.followers);
            for (int j = 0; j < 3; j++)
            {
                int jj = j;
                S.After(rear + gap * j, () =>
                {
                    // the moths of this stream leave the knot, so it thins as each stream goes
                    var picks = Nearest(knotLocal, Mathf.Min(per, 8));
                    foreach (var m in picks) away[m] = travel + 0.3f;
                    float o = jj - 1;
                    var from = BodyToPlay(picks.Count > 0 ? mp[picks[0]] : knotLocal) + side * o * k.strikeSpacing * 0.35f;
                    var to = chest + new Vector2(o * k.strikeSpacing * 0.25f, 0);
                    Stream(from, to, curve + side * o * k.strikeSpacing * 0.6f, travel, k.strikeStream, jj == 0 ? (Action)null : () =>
                    {
                        HeroGlow(to, Fx.Hdr(k.emberOrange, k.impactAlphaCap), 200, 0.16f, k.impactBright);
                        var sp = Fx.Sparks(pal.second, pal.accent).Count(6); sp.angle = 90; sp.arc = 140; sp.speedMax = 800;
                        Fx.Emit(FxLayer.Impact, to, sp);
                        Fx.Emit(FxLayer.Impact, to, MothBits(3));
                    });
                }, true);
            }
            if (Posed) Streak(chest, land, 1.2f);   // the dive's point, on to the chest
            // first contact on its own timer so it lands exactly when the director expects
            S.After(land, () =>
            {
                LandCapped(chest);
                // the painted ember-burst on the chest; the code flash and star only without it
                bool art = EmberBurst(chest, k.burstSize);
                float flareA = Mathf.Min(k.strikeFlareAlpha, k.impactAlphaCap);
                if (!art) Fx.Ring(FxLayer.Impact, chest, Fx.Hdr(k.emberOrange, k.impactAlphaCap), 30, 220, 0.3f, k.impactBright);
                if (!art)
                {
                    HeroGlow(chest, Fx.Hdr(Color.Lerp(pal.second, k.emberOrange, 0.4f), flareA), k.strikeFlare, 0.22f, k.impactBright, 0, 0.1f);
                    Star(chest, k.strikeStar, 0.2f, flareA);
                }
                var sp = Fx.Sparks(pal.second, pal.accent).Count(14); sp.angle = 90; sp.arc = 160; sp.speedMax = 1000;
                Fx.Emit(FxLayer.Impact, chest, sp);
                var sh = Fx.Shards(pal.accent, pal.second).Count(Mathf.Max(1, k.strikeShards)); sh.angle = 90; sh.arc = 170; sh.speedMin = 380; sh.speedMax = 900; sh.sizeMin = 14; sh.sizeMax = 30;
                Fx.Emit(FxLayer.Impact, chest, sh.Art("ember-coal", 1.3f, 1.6f));   // glowing coals where they bit
                Fx.Emit(FxLayer.Impact, chest, MothBits(k.strikeMothBits));
                // aftermath: the figure smoulders (a scorch glow on its silhouette), cinders rise off it, a little smoke
                FigureScorch(hit);
                Cinders(chest, k.emberRate, k.emberTime);
                if (k.smokeCount > 0)
                {
                    var sm = Fx.Smoke(new Color(0.16f, 0.1f, 0.08f, 0.4f)).Count(k.smokeCount); sm.radius = 60; sm.sizeMin = 70; sm.sizeMax = 120; sm.speedMax = 90;
                    Fx.Emit(FxLayer.Impact, chest + new Vector2(0, 60), sm);
                }
            }, true);
            return land;
        }

        float Sweep()
        {
            var k = Tuning<CinderSwarmTuning>.I;
            float step = RowStep, pace = 200f / step;
            float rear = 0.2f, land = 0.38f, enter = -150f, t0 = land - (140 - enter) / pace;
            sheetW = Mathf.Max(sheetW, 0.6f); flare = Mathf.Max(flare, 0.5f);
            Key(new BossPose { dy = 28, sy = 0.05f, rot = 3 }, rear, 0.04f, 0.3f);
            // the sheet the moths spread into glows hot as the boss rears
            Fx.Glow(FxLayer.Impact, BodyToPlay(CoreAt + new Vector2(0, -k.sheetBelow)), Fx.Hdr(k.emberOrange, 0.8f), 420, rear, 1.6f, 0, 0.8f);
            // the swarm pours off toward the left edge: most moths leave, a fan of burning streams leads the band in
            float diveT = 0.17f, diveAt = Mathf.Max(0, t0 - diveT);
            S.After(diveAt, () =>
            {
                var picks = Nearest(CoreAt + new Vector2(-200, -120), Mathf.Max(1, k.pourCount));
                for (int i = 0; i < N; i++) if (i % 4 != 0) away[i] = Mathf.Max(away[i], 0.75f);
                foreach (var m in picks) away[m] = Mathf.Max(away[m], 0.75f);
                for (int j = 0; j < picks.Count; j++)
                {
                    float v = picks.Count > 1 ? (float)j / (picks.Count - 1) * 2 - 1 : 0;
                    var from = BodyToPlay(mp[picks[j]]);
                    var to = new Vector2(enter + Fx.Rand(0, 60), k.bandY + v * k.bandSpread * 0.9f);
                    Stream(from, to, new Vector2(-120 - 30 * (j % 3), 60 + j * 16), diveT, k.pourStream, null);
                }
            }, true);
            // the band of moths at chest height (bandY): random rows inside bandSpread, so it has no top or bottom edge
            Band(t0, enter, k.bandY, k.bandSpread, k.bandCount, (1250 - enter) / pace, k.bandMothMin, k.bandMothMax, pace);
            // the front: one tall painted crescent of flame rolls over the figures, a wider one behind them
            var arc = FxArt.Pick("ember-arc"); var fs = k.sweepArc; float fy = HeroesFx.CardFeet(0).y + fs.y * 0.46f;
            RowFront(arc, fs * 1.15f, 0, fs.x * 0.42f, fy + 14, new Color(1, 1, 1, 1), FxMat.Add(1.1f), land, step, true);
            RowFront(arc, fs, 0, fs.x * 0.36f, fy, new Color(1, 1, 1, k.sweepArcAlpha), FxMat.Add(1.1f), land, step, false, 8);
            bool first = true;
            for (int s = 0; s < 5; s++)
            {
                if (!Standing(s)) continue;
                int c = s; bool lead = first; first = false;
                S.After(land + step * s, () =>
                {
                    // each hero is hit on its chest as the band's front passes it
                    var at = HeroesFx.Card(c); RowPush(c);
                    HeroGlow(at, Fx.Hdr(k.emberOrange, k.impactAlphaCap), 250, 0.18f, k.impactBright);
                    EmberBurst(at, k.burstSize * 0.7f);
                    var sp = Fx.Sparks(pal.second, pal.accent).Count(8); sp.angle = 20; sp.arc = 110; sp.speedMin = 300; sp.speedMax = 900;
                    Fx.Emit(FxLayer.Impact, at, sp);
                    Fx.Emit(FxLayer.Impact, at, MothBits(k.sweepMothBits));
                    FigureScorch(c);
                    Cinders(at, k.sweepEmberRate, k.sweepEmberTime);
                    if (lead) { S.HitStop(1); S.Shake(3, Vector2.right); }
                }, true);
            }
            return land;
        }

        float Wildfire()
        {
            var k = Tuning<CinderSwarmTuning>.I;
            // two beats of wind-up (the vortex gathers, then crushes into the sun), the dive, then the wall: 0.75 s at the
            // defaults (was 0.5 with one beat). The director takes this land for its holds and numbers.
            float beat = Mathf.Max(0.1f, k.wildBeat), rear = beat * 2, land = rear + 0.15f, enter = -220f, t0 = land - (140 - enter) / CardStep;
            var corePlay = BodyToPlay(CoreAt);
            bool plate = painted && art.fx != null;
            bool wallArt = FxArt.Has("ember-wall");
            // beat 1: the sky darkens, the swarm pulls in, every hero it will hit gets an ember rim and a ring on the ledge
            tightGoal = Mathf.Max(tightGoal, 0.55f); heatGoal = Mathf.Max(heatGoal, 0.6f); flare = 0.6f;
            Key(new BossPose { dy = 24, sy = 0.03f }, beat, 0.06f, 0.3f);
            Fx.Dim(FxLayer.Back, Color.black, 0.6f, land + 0.8f, 0.3f, 0.3f, true);
            if (plate) Vortex(rear, k);
            var mo = Fx.Motes(pal.second, pal.accent).Count(16); mo.lifeMin = 0.25f; mo.lifeMax = 0.33f; mo.inward = 260;
            Fx.Emit(FxLayer.Impact, corePlay, mo);
            WildMarks(beat, land, k);
            // beat 2: it crushes into the white-hot sun
            S.After(beat, () =>
            {
                tight = tightGoal = 1; heat = heatGoal = 1; flare = 1;
                Key(new BossPose { dy = 46, sy = 0.06f }, beat, 0.06f, 0.45f);
                var mo2 = Fx.Motes(pal.second, pal.accent).Count(30); mo2.lifeMin = 0.25f; mo2.lifeMax = 0.33f; mo2.inward = 320;
                Fx.Emit(FxLayer.Impact, corePlay, mo2);
            }, true);
            // the inward ring closes on the sun over both beats: painted, it is the sun's gold at the sun's capped strength
            if (painted) Fx.Ring(FxLayer.Impact, corePlay, Fx.Hdr(k.sunColour, k.sunAlpha), 280, 50, rear, k.sunBright, true);
            else Fx.Ring(FxLayer.Impact, corePlay, pal.second, 280, 50, rear, 3f, true);
            // painted: the sun is #FFB040 at a capped strength with a white core sunCoreShare of its size, so it stays a gold
            // sun instead of a white disc; it comes up on the second beat
            if (painted)
            {
                Fx.Glow(FxLayer.Impact, corePlay, Fx.Hdr(k.sunColour, k.sunAlpha), k.sunSize, beat + 0.12f, k.sunBright, beat, 0.75f);
                Fx.Glow(FxLayer.Impact, corePlay, Fx.Hdr(Color.white, k.sunCoreAlpha), k.sunSize * k.sunCoreShare, beat + 0.12f, k.sunBright, beat, 0.75f);
            }
            else Fx.Glow(FxLayer.Impact, corePlay, pal.second, 760, beat + 0.12f, 3.5f, beat, 0.75f);
            // release: every moth dives at once, two or three at each hero, in slot order with the wall
            S.After(rear, () =>
            {
                for (int i = 0; i < N; i++) away[i] = 1.1f;
                if (painted)
                {
                    Fx.Glow(FxLayer.Impact, corePlay, Fx.Hdr(k.sunColour, k.sunAlpha), 520, 0.18f, k.sunBright);
                    Fx.Glow(FxLayer.Impact, corePlay, Fx.Hdr(Color.white, k.sunCoreAlpha), 520 * k.sunCoreShare, 0.18f, k.sunBright);
                }
                else Fx.Glow(FxLayer.Impact, corePlay, Color.white, 520, 0.18f, 4f);
            }, true);
            float travel = 0.15f;
            int dives = Mathf.Max(0, k.wildDives);
            for (int j = 0; j < dives; j++)
            {
                int card = j % 5, jj = j; if ((AtkCols >> card & 1) == 0) continue;
                float arrive = land + 0.045f * card + (j / 5) * 0.02f;
                S.After(arrive - travel, () =>
                {
                    var from = corePlay + new Vector2(Fx.Rand(-60, 60), Fx.Rand(-40, 40));
                    // into the chest (Card is the body middle, 1562): up to +120 ended the dives on the faces
                    var to = HeroesFx.Card(card) + new Vector2(Fx.Rand(-60, 60), Fx.Rand(-80, 20));
                    // the dives come down behind the hero figures. In front, two or three gold ribbons and their trails burned
                    // out on each chest and left the heroes as pale shapes (polish judge 4).
                    Stream(from, to, new Vector2((jj % 2 == 0 ? -1 : 1) * Fx.Rand(60, 160), 0), travel, k.wildStream, null, true);
                }, true);
            }
            // the wall: painted ember-wall pieces rising from the ledge hero by hero; the code columns and the -fx plate
            // crossing the row only without that painting
            if (AtkCols == 31) S.After(land, () => Behind(BossSheets.Wildfire(pal.accent)), true);
            if (wallArt) RisingWall(land, k);
            else
            {
                Wall(t0, enter, plate ? k.codeWallUnderPlate : 1f);
                if (plate) PlateWall(t0, enter, 0.45f, k);
            }
            if (AtkCols == 31) Band(t0, enter, k.bandY, k.bandSpread, 26, 0.55f, 50, 76);
            S.After(land, () =>
            {
                // the impact frame shows every hero it hits as the silhouette on the dark fill
                var figs = new List<RectTransform>();
                for (int s = 0; s < 5; s++) if (Struck(s)) { var f = fx != null ? fx.HeroFigure(s) : null; if (f != null) figs.Add(f.rectTransform); }
                HeroFrame(pal.outline, HeroesFx.Card(2), pal.accent, figs.Count > 0 ? figs.ToArray() : null, 3, true);
                S.Shake(5, Vector2.right); S.HitStop(4); S.PostPulse(1f);
            }, true);
            for (int s = 0; s < 5; s++)
            {
                if (!Struck(s)) continue;
                int c = s;
                S.After(land + 0.045f * s, () =>
                {
                    // per hero, in slot order as the wall reaches it: flash, ember burst on the chest, ring, embers, flames
                    if (fx != null) fx.FlashHero(c);
                    var at = HeroesFx.Card(c);
                    HeroGlow(at, Fx.Hdr(k.emberOrange, Mathf.Min(k.burnGlowAlpha, k.impactAlphaCap)), 400, 0.25f, k.impactBright);
                    if (!EmberBurst(at, k.burstSize)) Fx.Ring(FxLayer.Impact, at, Fx.Hdr(k.emberOrange, k.impactAlphaCap), 40, k.burnRing, 0.35f, k.impactBright);
                    var em = Fx.Embers(pal.second, pal.accent).Count(18); em.radius = 90; em.speedMin = 120; em.speedMax = 420; em.angle = 90; em.arc = 120;
                    Fx.Emit(FxLayer.Impact, at, em);
                    Fx.Emit(FxLayer.Impact, at + new Vector2(0, 60), MothBits(k.burnMothBits));
                    FigureScorch(c);
                    // aftermath: the hero burns for a moment, flames licking up from the ledge
                    Burn(c, k);
                }, true);
            }
            S.After(land + 0.32f, () => { var sm = Fx.Smoke(new Color(0.16f, 0.1f, 0.08f, 0.6f)).Count(10); sm.radius = 420; Fx.Emit(FxLayer.Impact, new Vector2(540, HeroesFx.CardHead(2).y + 80), sm); }, true);
            return land;
        }

        /// <summary>
        /// Wildfire's telegraph through the wind-up: an ember rim behind every hero it will hit (HeroesFx.FigureGlow), up to
        /// half on the first beat and full on the second, pulsing, gone just after the hit; and a pool of ember light on the
        /// ledge under each of them on each beat (HeroesFx.CardFeet).
        /// </summary>
        void WildMarks(float beat, float land, CinderSwarmTuning k)
        {
            if (fx == null) return;
            var col = k.emberOrange; col.a = 1; float peak = k.wildMarkAlpha, life = land + 0.15f, t0 = HeroesFx.Now;
            for (int s = 0; s < 5; s++)
            {
                if (!Struck(s)) continue;
                // a thin rim of added light and a fainter, wider one behind it: one flat orange copy at 1.07 was a paper cut-out
                System.Func<float, float> burn = _ =>
                {
                    float t = HeroesFx.Now - t0;
                    float up = t < beat ? 0.5f * Ease.OutCubic(t / beat) : 0.5f + 0.5f * Ease.OutCubic((t - beat) / beat);
                    float pulse = 0.8f + 0.2f * Mathf.Sin(t * Mathf.PI * 2 * (t < beat ? 3 : 6));
                    float end = 1 - Mathf.Clamp01((t - land) / 0.15f);
                    return peak * up * pulse * end;
                };
                fx.FigureGlow(s, col, life, p => 0.3f * burn(p), 1 + (k.wildMarkScale - 1) * 2f, true, true, 1f, 0, true);
                fx.FigureGlow(s, col, life, burn, k.wildMarkScale, true, true, 1.1f, 0, true);
                var feet = HeroesFx.CardFeet(s) + new Vector2(0, 16);
                // a pool of ember light on the ledge on each beat, where two thin drawn ellipses popped
                for (int b = 0; b < 2; b++)
                    S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), feet, k.wildMarkRing * 1.5f, Fx.Hdr(k.emberOrange, 0), FxMat.Add(k.impactBright), beat, (it, p) =>
                    {
                        it.rt.sizeDelta = k.wildMarkRing * Mathf.Lerp(1f, 1.7f, Ease.OutCubic(p));
                        it.img.color = Fx.Hdr(k.emberOrange, k.impactAlphaCap * Ease.Bump(p, 0.2f));
                    }, beat * b, true);
            }
        }

        /// <summary>
        /// Wildfire's wall on the painted path: ember-wall pieces (a low wall of fire, base at the bottom, additive and white
        /// tinted), one over each hero and one between each pair so they overlap, each rising from the ledge top
        /// (HeroesFx.CardFeet) just before the hit on its hero and sinking after. Feathered on every side, so its top is
        /// flame tips and it leaves no line on the ledge or over the top gem row.
        /// The wall is two layers, so the heroes stand in the fire and keep their own colours: the full wall burns behind
        /// the figures (HeroesFx.BehindFigures, wallBackTall times as high, its tips showing between the heads and shoulders), and a
        /// low front of flames (wallFrontTall of the height) licks over their hips at no more than HeroesFx.FigureCoverMax.
        /// </summary>
        void RisingWall(float land, CinderSwarmTuning k)
        {
            var sp = FxArt.Get("ember-wall"); if (sp == null) return;
            float bright = Mathf.Max(0.01f, k.wallArtBright);
            if (!FlameRow(land, k)) WallLayer(sp, land, k, true, k.wallBackTall, k.wallArtAlpha);
            WallLayer(sp, land, k, false, k.wallFrontTall, Mathf.Min(k.wallArtAlpha, HeroesFx.FigureCoverMax / Mathf.Max(1f, bright)));
        }

        /// <summary>
        /// The wall behind the figures as live fire: a row of flip-fire-stream that leaps up from the ledge as the front
        /// reaches it and sinks after. Every flame has its own life, width and start, and every second one is mirrored, so
        /// the row does not burn in step. False without the sheet.
        /// </summary>
        bool FlameRow(float land, CinderSwarmTuning k)
        {
            int n = Mathf.Max(1, k.wallFlames); if (!FxArt.Usable("flip-fire-stream")) return false;
            float fast = CutsceneDirector.FastMode ? k.flipFast : 1, riseT = Mathf.Max(0.02f, k.wallRiseTime) * 1.4f;
            for (int i = 0; i < n; i++)
            {
                float slot = n > 1 ? 4f * i / (n - 1) : 2; int near = Mathf.Clamp(Mathf.RoundToInt(slot), 0, 4); bool odd = (i & 1) == 1; if (AtkCols != 31 && !Burns(Mathf.Abs(slot - near) < 0.3f ? near : slot)) continue;
                // the flame fills about 85 percent of its square cell
                float tall = k.wallRise * k.wallBackTall * (odd ? 0.8f : 1f) * Fx.Rand(0.94f, 1.06f), life = Mathf.Max(0.2f, k.wallLife) * fast * (1 - 0.06f * (i % 3));
                var at = new Vector2(Mathf.Lerp(FightLayout.Col(0), FightLayout.Col(4), slot / 4), HeroesFx.CardFeet(near).y - 10);
                var it0 = Behind(Fx.Flip(FxLayer.Impact, "flip-fire-stream", at, tall / 0.85f, life, new Color(1, 1, 1, k.wallFlameAlpha), 0, k.wallFlameBright, Mathf.Max(0, land + 0.045f * slot - k.wallRiseLead), true, (it, g, p) =>
                {
                    float up = Ease.OutBack(Mathf.Clamp01(it.age / riseT), 1.4f), sink = Ease.InQuad(Ease.Win(p, 0.62f, 1));
                    it.rt.localScale = new Vector3((odd ? -1 : 1) * (1 - 0.25f * sink), Mathf.Max(0.02f, g.Still ? 1 : up * (1 - 0.6f * sink)), 1);
                }));
                it0.rt.pivot = new Vector2(0.5f, 0.05f);
            }
            return true;
        }

        void WallLayer(Sprite sp, float land, CinderSwarmTuning k, bool behind, float tall, float a0)
        {
            if (tall <= 0 || a0 <= 0) return;
            float life = Mathf.Max(0.2f, k.wallLife), riseT = Mathf.Max(0.02f, k.wallRiseTime);
            for (int i = 0; i < 9; i++)
            {
                // pieces 0, 2, 4, 6, 8 sit on the heroes; the odd ones between, a little lower, to break the line
                float slot = i * 0.5f; if (!Burns(slot)) continue; int near = Mathf.Clamp(Mathf.RoundToInt(slot), 0, 4);
                bool between = (i & 1) == 1;
                float x = FightLayout.Col(0) + slot * (FightLayout.Col(1) - FightLayout.Col(0));
                float baseY = HeroesFx.CardFeet(near).y - 10;
                float h = k.wallRise * tall * (between ? 0.78f : 1f), delay = Mathf.Max(0, land + 0.045f * slot - k.wallRiseLead);
                float ph = Fx.Rand(0, 10);
                var it = S.Sprite(FxLayer.Impact, sp, new Vector2(x, baseY), new Vector2(k.wallSegWidth, 1), new Color(1, 1, 1, 0), FxMat.Add(k.wallArtBright), life, (item, p) =>
                {
                    float t = item.age, rise = Ease.OutCubic(t / riseT), sink = Ease.InQuad(Mathf.Clamp01((t - (life - 0.25f)) / 0.25f));
                    float fl = 0.9f + 0.1f * Mathf.PerlinNoise(t * 10 + ph, 0.5f);
                    item.rt.sizeDelta = new Vector2(k.wallSegWidth, Mathf.Max(1, h * rise * fl * (1 - 0.5f * sink)));
                    item.img.color = new Color(1, 1, 1, a0 * Mathf.Clamp01(t / 0.05f) * (1 - sink));
                }, delay, true);
                it.rt.pivot = new Vector2(0.5f, 0f);
                if (behind) Behind(it);
                it.img.gameObject.AddComponent<RimeWarden.Feather>().edge = k.wallFeather;
            }
        }

        // ------------------------------------------------------------------ attack pieces (all on the real clock, like the director)

        List<int> Nearest(Vector2 point, int n)
        {
            var list = new List<int>();
            for (int k = 0; k < n; k++)
            {
                int best = -1; float bd = float.MaxValue;
                for (int i = 0; i < N; i++) { if (away[i] > 0 || list.Contains(i)) continue; float d = (mp[i] - point).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
                if (best < 0) break; list.Add(best);
            }
            return list;   // may be empty when every moth is out already; a moth that is away is drawn by its own stream, so never reuse one
        }

        /// <summary>
        /// One stream of coal moths from a to b (play px) on a bent arc: a lead moth with a hot glow, followers a few
        /// hundredths of a second behind it weaving about the same path, and a burning ribbon from the tail to the lead
        /// that stays lit while it flies and burns down toward the target after it lands. <paramref name="arrive"/> runs
        /// when the lead lands.
        /// </summary>
        void Stream(Vector2 a, Vector2 b, Vector2 bend, float travel, CinderSwarmTuning.StreamLook look, Action arrive, bool behind = false)
        {
            var k = Tuning<CinderSwarmTuning>.I;
            // the drawn ribbon only stands in when the painted cinder-trail is missing: under it, it read as a flat yellow band
            var trailSp = FxArt.Pick("cinder-trail");
            int nf = Mathf.Max(0, look.followers), ns = trailSp != null ? 0 : Mathf.Max(2, look.segments);
            // many followers fly as one pack: the lag between them shrinks so the whole pack trails the lead by at most
            // followerTrail (strike: 15 followers in 0.1 s, so about 10 of the 16 moths are in the air at once mid path)
            float lag = nf > 0 ? Mathf.Min(look.followerLag, Mathf.Max(0.001f, look.followerTrail) / nf) : look.followerLag;
            float linger = Mathf.Max(0.01f, look.trailLinger), life = travel + Mathf.Max(linger, lag * nf + 0.04f);
            var g = S.Group(FxLayer.Travel, Vector2.zero, life, null, 0, true);
            if (behind) Behind(g);
            var glowSp = FxTex.Get(FxShape.Glow); var dotSp = FxTex.Get(FxShape.Dot);
            // the ribbon: a solid ember band (alpha blend, so the overlapping pieces do not stack into white) with a thin
            // white core down its middle, drawn under the moths
            var outer = new Image[ns]; var inner = new Image[ns];
            var ribbonMat = FxMat.Alpha(Mathf.Max(1f, k.trailBright));
            for (int i = 0; i < ns; i++) outer[i] = Img(g.rt, dotSp, ribbonMat, Vector2.zero, Fx.Hdr(look.trailTail, 0));
            for (int i = 0; i < ns; i++) inner[i] = Img(g.rt, dotSp, ribbonMat, Vector2.zero, Fx.Hdr(Color.white, 0));
            // the painted cinder-trail (head at the right, additive, white tint) behind the lead moth, over the ribbon
            // as long as the stretch the ribbon covered, inside trailArtSpan, and never squashed: its own shape gives its height
            float trailLen = Mathf.Clamp((b - a).magnitude * look.trailLength, k.trailArtSpan.x, k.trailArtSpan.y) * Mathf.Clamp(look.leadSize / 112f, 0.6f, 1.2f);
            // moths are sized by wingspan; the sprite is a little larger than the wings. Each gets a soft ember glow under it.
            // over each moth a flat ember colour layer (alpha blended) so the dark painted wings read #FFB040 on the board
            bool art = MothArt; float artK = art ? MothSpan * k.paintedMothScale : 1f;
            // these moths strike: each wears the painted outline of fire where the soft round glow was
            var outline = art ? FxArt.Pick("cinder-moth-glow") : null; if (outline != null) glowSp = outline;
            var glowMat = FxMat.Add(outline != null ? 1.2f : k.mothGlowBright); var mothMat = art ? FxMat.Alpha() : MothMat(k); var litMat = LitMat(k);
            var fGlow = new Image[nf]; var fol = new Image[nf]; var fLit = new Image[nf]; var fOff = new float[nf];
            for (int i = 0; i < nf; i++)
            {
                float fs = Fx.Rand(look.followerSize, Mathf.Max(look.followerSize, look.followerSizeMax));
                fGlow[i] = Img(g.rt, glowSp, glowMat, Vector2.one * fs * k.mothGlowScale, Fx.Hdr(k.mothGlow, 0));
                fol[i] = Img(g.rt, mothSp, mothMat, Vector2.one * fs * artK / MothSpan, new Color(1, 1, 1, 0));
                fLit[i] = Img(g.rt, mothSp, litMat, Vector2.one * fs / MothSpan, Fx.Hdr(k.mothGlow, 0));
                fOff[i] = Fx.Rand(-1f, 1f);   // each follower keeps its own lane in the pack
            }
            var hGlow = Img(g.rt, glowSp, glowMat, Vector2.one * look.leadSize * k.mothGlowScale, Fx.Hdr(k.mothGlow, 0));
            var head = Img(g.rt, mothSp, mothMat, Vector2.one * look.leadSize * artK / MothSpan, new Color(1, 1, 1, 0));
            var hLit = Img(g.rt, mothSp, litMat, Vector2.one * look.leadSize / MothSpan, Fx.Hdr(k.mothGlow, 0));
            var ctrl = (a + b) / 2 + bend;
            var ab = b - a; var side = ab.sqrMagnitude > 1 ? new Vector2(-ab.y, ab.x).normalized : Vector2.right;
            float ph = Fx.Rand(0, 10); bool landed = false;
            float flapMin = Mathf.Clamp01(k.flapMin), glowA = k.mothGlowAlpha, litA = k.mothLight;
            Vector2 P(float u) { float v = 1 - u; return v * v * a + 2 * v * u * ctrl + u * u * b; }
            Vector2 T(float u) => 2 * (1 - u) * (ctrl - a) + 2 * u * (b - ctrl);
            float E(float t) { t = Mathf.Clamp01(t); return Ease.InQuad(t) * 0.55f + t * 0.45f; }
            void Place(Image m, Image gl, Image lit, Vector2 pos, Vector2 tan, float age, float phase)
            {
                m.rectTransform.anchoredPosition = pos; gl.rectTransform.anchoredPosition = pos; lit.rectTransform.anchoredPosition = pos;
                m.rectTransform.localRotation = lit.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(tan.y, tan.x) * Mathf.Rad2Deg - 90);
                if (art)
                {
                    // the painted moth flaps by stepping its cells 1, 2, 3, 2; a small orange glow behind, no flat colour layer over it
                    m.sprite = MothFrame(age, phase); m.rectTransform.localScale = Vector3.one;
                    m.color = Color.white; lit.color = Fx.Hdr(k.mothGlow, 0);
                    if (outline != null)
                    {
                        LayGlow(gl.rectTransform, pos, m.rectTransform.localRotation, m.rectTransform.sizeDelta.x, WingShare[MothCell(age, phase)]);
                        gl.color = new Color(1, 1, 1, k.outlineAlpha);
                    }
                    else gl.color = Fx.Hdr(k.mothGlow, glowA * 0.7f);
                    return;
                }
                m.rectTransform.localScale = lit.rectTransform.localScale = new Vector3(flapMin + (1 - flapMin) * Mathf.Abs(Mathf.Sin(age * 40 + phase)), 1, 1);
                m.color = Color.white;
                gl.color = Fx.Hdr(k.mothGlow, glowA);
                lit.color = Fx.Hdr(k.mothGlow, litA);
            }
            if (trailSp != null)
            {
                // the painted fire bends along the way the lead flew and burns out into the target over trailLinger. It has its
                // own clock, started with the group's, and lies under the moths
                float began = -1;
                var trail = Fx.Trail(FxLayer.Travel, () => { if (began < 0) began = FxClock.RealT; return P(E((FxClock.RealT - began) / travel)); },
                    new TrailLook { art = "cinder-trail", col = new Color(1, 1, 1, k.trailArtAlpha), intensity = 1.2f, width = trailLen / FxArt.Aspect("cinder-trail"), end = 0.7f, tail = linger, longest = trailLen, soft = 4, samples = 18 }, travel, 0, true);
                if (behind) Behind(trail);
                if (trail != null) trail.rt.SetSiblingIndex(g.rt.GetSiblingIndex());
            }
            g.tick = (it, p) =>
            {
                float age = it.age, e = E(age / travel);
                if (!landed && age >= travel) { landed = true; arrive?.Invoke(); }
                if (age < travel) Place(head, hGlow, hLit, P(e), T(e), age, ph);
                else { head.color = new Color(1, 1, 1, 0); hGlow.color = hLit.color = Fx.Hdr(k.mothGlow, 0); }
                for (int f = 0; f < nf; f++)
                {
                    float tf = (age - lag * (f + 1)) / travel;
                    if (tf <= 0 || tf >= 1) { fol[f].color = new Color(1, 1, 1, 0); fGlow[f].color = fLit[f].color = Fx.Hdr(k.mothGlow, 0); continue; }
                    float u = E(tf);
                    // a lane of its own plus a weave, narrowing as the pack closes on the target
                    float sway = 0.6f * fOff[f] + 0.4f * Mathf.Sin(age * 24 + f * 2.1f + ph);
                    var pos = P(u) + side * sway * look.followerSpread * (1 - 0.6f * u);
                    Place(fol[f], fGlow[f], fLit[f], pos, T(u), age, ph + f * 1.3f);
                }
                // the ribbon: tail to lead while flying; after landing the tail runs down to the target and it fades
                float burn = age > travel ? Mathf.Clamp01((age - travel) / linger) : 0;
                float headU = e, tailU = Mathf.Lerp(Mathf.Max(0, e - look.trailLength), headU, Ease.OutQuad(burn)), fade = 1 - burn;
                for (int i = 0; i < ns; i++)
                {
                    float k0 = (float)i / ns, k1 = (i + 1f) / ns;
                    var p0 = P(Mathf.Lerp(tailU, headU, k0)); var p1 = P(Mathf.Lerp(tailU, headU, k1));
                    var d = p1 - p0; float len = d.magnitude;
                    if (len < 0.5f) { outer[i].color = Fx.Hdr(look.trailTail, 0); inner[i].color = Fx.Hdr(Color.white, 0); continue; }
                    // full width at the lead, a third at the tail; the Dot quad is sized up so its solid part is that wide,
                    // and each piece reaches a little past its ends so the pieces join
                    float taper = 0.33f + 0.67f * k1, wid = look.trailWidth * taper, core = look.trailCore * taper;
                    var rot = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); var mid = (p0 + p1) * 0.5f;
                    var o = outer[i].rectTransform; o.anchoredPosition = mid; o.localRotation = rot; o.sizeDelta = new Vector2(len / DotSolid + wid * 0.5f, wid / DotSolid);
                    outer[i].color = Fx.Hdr(Color.Lerp(look.trailTail, look.trailHead, k1), look.trailAlpha * (0.35f + 0.65f * k1) * fade);
                    var n = inner[i].rectTransform; n.anchoredPosition = mid; n.localRotation = rot; n.sizeDelta = new Vector2(len / DotSolid + core * 0.5f, core / DotSolid);
                    inner[i].color = Fx.Hdr(Color.white, look.trailAlpha * k1 * fade);
                }
            };
        }

        /// <summary>
        /// A band of moths sheeting left to right across the hero row, its front at x = enter when it starts (after
        /// <paramref name="delay"/>) and moving at <paramref name="pace"/> px a second, dragging an ember glow behind the front, then thinning
        /// out past the right edge. Its light (the underglow and each moth's glow) is drawn behind the hero figures
        /// (HeroesFx.BehindFigures), so it lights round them; in front of the figures fly only the painted moths and a hot front capped
        /// at HeroesFx.FigureCoverMax. Laid over the row, the added light turned Thorne flat gold and Mirel pale.
        /// </summary>
        void Band(float delay, float enter, float y, float spread, int count, float life, float szMin, float szMax, float pace = CardStep)
        {
            var k = Tuning<CinderSwarmTuning>.I;
            count = Mathf.Max(1, count);
            var g = S.Group(FxLayer.Travel, Vector2.zero, life, null, delay, true);
            // the light behind the figures; it outlives the band by a moment, so the band's tick never finds it gone
            var gb = Behind(S.Group(FxLayer.Travel, Vector2.zero, life + 0.1f, null, delay, true));
            // strength 1, not 2.2: the shader multiplies colour by strength and alpha, so 2.2 x 0.6 blew the chests to flat gold
            var under = Img(gb.rt, FxTex.Get(FxShape.Glow), FxMat.Add(1f), new Vector2(k.bandUnderglowWidth, k.bandUnderglowHeight), Fx.Hdr(pal.accent, 0));
            bool art = MothArt; float artK = art ? MothSpan * k.paintedMothScale : 1f;
            var glowMat = FxMat.Add(k.mothGlowBright); var mothMat = art ? FxMat.Alpha() : MothMat(k);
            float flapMin = Mathf.Clamp01(k.flapMin);
            var glows = new Image[count]; var ms = new Image[count];
            var back = new float[count]; var dy = new float[count]; var ph = new float[count]; var sz = new float[count];
            for (int i = 0; i < count; i++)
            {
                back[i] = Fx.Rand(0, 420); dy[i] = Fx.Rand(-spread, spread); ph[i] = Fx.Rand(0, 10); sz[i] = Fx.Rand(szMin, szMax);
                glows[i] = Img(gb.rt, FxTex.Get(FxShape.Glow), glowMat, Vector2.one * sz[i] * k.mothGlowScale, Fx.Hdr(k.mothGlow, 0));
            }
            var lits = new Image[count]; var litMat = LitMat(k); float litA = k.mothLight;
            for (int i = 0; i < count; i++)
            {
                ms[i] = Img(g.rt, mothSp, mothMat, Vector2.one * sz[i] * artK / MothSpan, new Color(1, 1, 1, 0));
                lits[i] = Img(g.rt, mothSp, litMat, Vector2.one * sz[i] / MothSpan, Fx.Hdr(k.mothGlow, 0));
            }
            // the hot front: ember orange and capped, so it never blows out to a white blob over the names and hp bars
            float frontBright = Mathf.Min(k.impactBright, 1.2f);
            var front = Img(g.rt, FxTex.Get(FxShape.Slash), FxMat.Add(frontBright), new Vector2(k.bandFrontWidth, spread * k.bandFrontTall), Fx.Hdr(k.emberOrange, 0));
            // the front is the one piece of light that crosses the figures: alpha times strength stays at the figure cover cap.
            // The band's own moth glow is far below the stream one: dozens overlap on each hero.
            float frontA = Mathf.Min(k.impactAlphaCap, HeroesFx.FigureCoverMax / Mathf.Max(1f, frontBright)), glowA = k.bandMothGlowAlpha;
            float underW = k.bandUnderglowWidth, underA = k.bandUnderglowAlpha;
            g.tick = (it, p) =>
            {
                float fx0 = enter + it.age * pace;
                float fade = 1 - Ease.InQuad(Mathf.Clamp01((it.age - (life - 0.15f)) / 0.15f));
                under.rectTransform.anchoredPosition = new Vector2(fx0 - underW * 0.4f, y);
                under.color = Fx.Hdr(Color.Lerp(pal.accent, pal.second, 0.25f), underA * fade * Mathf.Clamp01(it.age / 0.05f));
                for (int i = 0; i < count; i++)
                {
                    float x = fx0 - back[i] * (0.6f + 0.4f * Mathf.Clamp01(it.age / 0.1f)) + 14 * Mathf.Sin(it.age * 30 + ph[i]);
                    var pos = new Vector2(x, y + dy[i] + 18 * Mathf.Sin(it.age * 22 + ph[i] * 2));
                    float a = (1 - back[i] / 520f) * fade;
                    ms[i].rectTransform.anchoredPosition = pos; glows[i].rectTransform.anchoredPosition = pos; lits[i].rectTransform.anchoredPosition = pos;
                    ms[i].rectTransform.localRotation = lits[i].rectTransform.localRotation = Quaternion.Euler(0, 0, -90 + 10 * Mathf.Sin(it.age * 17 + ph[i]));
                    if (art) { ms[i].sprite = MothFrame(it.age, ph[i]); ms[i].rectTransform.localScale = Vector3.one; lits[i].color = Fx.Hdr(k.mothGlow, 0); }
                    else
                    {
                        ms[i].rectTransform.localScale = lits[i].rectTransform.localScale = new Vector3(flapMin + (1 - flapMin) * Mathf.Abs(Mathf.Sin(it.age * 42 + ph[i])), 1, 1);
                        lits[i].color = Fx.Hdr(k.mothGlow, litA * a);
                    }
                    ms[i].color = new Color(1, 1, 1, a);
                    glows[i].color = Fx.Hdr(k.mothGlow, glowA * a);
                }
                front.rectTransform.anchoredPosition = new Vector2(fx0 - 60, y);
                front.color = Fx.Hdr(k.emberOrange, frontA * fade);
            };
        }

        /// <summary>Wildfire's wall of flame: tall flickering fire columns trailing a white-hot front across the row.
        /// <paramref name="mul"/> dims it when the painted wall runs in front.</summary>
        void Wall(float delay, float enter, float mul)
        {
            var k = Tuning<CinderSwarmTuning>.I;
            // on the hero row (the old card layout had it at y 360, which is the bottom gem rows now)
            const int cols = 8; float life = 0.62f, y = HeroesFx.Card(0).y, h = 420;
            var g = S.Group(FxLayer.Travel, Vector2.zero, life, null, delay, true);
            var fire = new Image[cols]; var back = new float[cols]; var ph = new float[cols];
            for (int i = 0; i < cols; i++)
            {
                back[i] = i * 70 + Fx.Rand(0, 30); ph[i] = Fx.Rand(0, 10);
                fire[i] = Img(g.rt, FxTex.Get(FxShape.Glow), FxMat.Add(k.wallColumnBright), new Vector2(240, h), Fx.Hdr(pal.accent, 0));
            }
            // the front glow runs over the card being hit: ember orange and capped, so the card under it stays readable
            var hotFront = Img(g.rt, FxTex.Get(FxShape.Glow), FxMat.Add(k.impactBright), new Vector2(200, h * 0.9f), Fx.Hdr(k.emberOrange, 0));
            float frontA = k.impactAlphaCap, colA = k.wallColumnAlpha;
            g.tick = (it, p) =>
            {
                float fx0 = enter + it.age * CardStep;
                float fade = mul * (1 - Ease.InQuad(Mathf.Clamp01((it.age - (life - 0.22f)) / 0.22f)));
                for (int i = 0; i < cols; i++)
                {
                    float fl = 0.8f + 0.2f * Mathf.PerlinNoise(it.age * 14 + ph[i], 0.7f);
                    var rt = fire[i].rectTransform;
                    rt.anchoredPosition = new Vector2(fx0 - back[i], y + 30 * Mathf.Sin(it.age * 18 + ph[i]));
                    rt.localScale = new Vector3(1, fl * (1 - 0.06f * i), 1);
                    // the columns are 240 px wide and 70 px apart, so about three overlap on a card: at wallColumnAlpha 0.25 their
                    // sum stays near a 0.35 tint (x 0.55 more under the painted wall) and the names read through
                    fire[i].color = Fx.Hdr(Color.Lerp(pal.second, pal.accent, (float)i / cols), colA * (1 - 0.09f * i) * fl * fade);
                }
                hotFront.rectTransform.anchoredPosition = new Vector2(fx0 + 20, y);
                hotFront.color = Fx.Hdr(k.emberOrange, frontA * fade);
            };
        }

        /// <summary>
        /// Wildfire wind-up on the painted path: the -fx painting (a crescent of burning moths around a dark eye) turns
        /// about the hive core, tightening from a wide swirl to the sun, then bursts outward and vanishes as the moths dive.
        /// Clipped to the boss panel by a stencil mask so it never spills onto the board; <see cref="ClipFade"/> fades it out
        /// over the last 180 px inside the panel's top and bottom, so the stencil edge never shows as a cut across the heads.
        /// (A RectMask2D with softness would not clip here: the Heroes/Fx shader has no clip-rect path.)
        /// </summary>
        void Vortex(float rear, CinderSwarmTuning k)
        {
            var sp = art.fx; float burst = Mathf.Max(0.01f, k.vortexBurst), life = rear + burst;
            var panelC = Centre + new Vector2(0, k.panelAbove);
            var g = S.Group(FxLayer.Travel, panelC, life, null, 0, true);
            var clipGo = new GameObject("VortexClip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
            var clip = (RectTransform)clipGo.transform; clip.SetParent(g.rt, false);
            clip.anchorMin = clip.anchorMax = new Vector2(0.5f, 0.5f); clip.pivot = new Vector2(0.5f, 0.5f); clip.sizeDelta = k.panelSize; clip.anchoredPosition = Vector2.zero;
            clipGo.GetComponent<Image>().raycastTarget = false; clipGo.GetComponent<Mask>().showMaskGraphic = false;
            float h = k.vortexHeight, w = h * sp.rect.width / sp.rect.height;
            var glow = Img(clip, sp, FxMat.Add(1.6f), new Vector2(w, h) * 1.06f, Fx.Hdr(pal.second, 0));
            var body = Img(clip, sp, FxMat.Alpha(1.3f), new Vector2(w, h), new Color(1, 1, 1, 0));
            glow.rectTransform.pivot = body.rectTransform.pivot = k.vortexEyeUV;
            glow.gameObject.AddComponent<ClipFade>().clip = clip; body.gameObject.AddComponent<ClipFade>().clip = clip;
            float from = k.vortexScaleFrom, to = k.vortexScaleTo, spin = k.vortexSpin, alpha = k.vortexAlpha, glowA = k.vortexGlowAlpha;
            g.tick = (it, p) =>
            {
                float t = it.age, s, a;
                // two beats: a wide swirl that gathers to the middle size on the first, then crushes to the sun on the second
                float mid = Mathf.Lerp(from, to, 0.45f);
                if (t < rear) { float q = t / rear; s = q < 0.5f ? Mathf.Lerp(from, mid, Ease.OutCubic(q * 2)) : Mathf.Lerp(mid, to, Ease.InQuad(q * 2 - 1)); a = Mathf.Clamp01(t / 0.1f); }
                else { float q = Mathf.Clamp01((t - rear) / burst); s = to * (1 + 1.4f * Ease.OutCubic(q)); a = 1 - q; }
                float q2 = Mathf.Clamp01(t / rear);
                float rot = spin * (0.4f * q2 + 0.6f * q2 * q2) + (t > rear ? spin * 0.8f * (t - rear) / rear : 0);
                var eye = BodyToPlay(CoreAt) - panelC;   // follows the boss as it rises
                var r = Quaternion.Euler(0, 0, rot); var sc = new Vector3(s, s, 1);
                body.rectTransform.anchoredPosition = glow.rectTransform.anchoredPosition = eye;
                body.rectTransform.localRotation = glow.rectTransform.localRotation = r;
                body.rectTransform.localScale = glow.rectTransform.localScale = sc;
                body.color = new Color(1, 1, 1, alpha * a);
                glow.color = Fx.Hdr(Color.Lerp(pal.accent, pal.second, q2), glowA * a);
                // turning and scaling do not rebuild the mesh, and the fade depends on where each vertex sits in the panel
                body.SetVerticesDirty(); glow.SetVerticesDirty();
                vortexA = a; vortexAt = HeroesFx.Now;
            };
        }

        /// <summary>
        /// Wildfire travel on the painted path: the -fx painting as a wall of burning moths running with the hit front across
        /// the hero row, an additive copy behind it for the glow. The painting's right and bottom borders are hard cuts
        /// through the moths, so it is turned a quarter clockwise: its soft top edge (moth tips) leads, its soft left edge
        /// (the dark eye, clear) is on top so the card names and hp bars stay readable, its right border sits below the
        /// screen, and the wall fades before its trailing border (the painting's bottom) reaches the left screen edge.
        /// </summary>
        void PlateWall(float delay, float enter, float life, CinderSwarmTuning k)
        {
            var sp = art.fx; float h = k.wallHeight, len = h * sp.rect.height / sp.rect.width;   // on screen: h tall, len long
            var g = S.Group(FxLayer.Travel, Vector2.zero, life, null, delay, true);
            var glow = Img(g.rt, sp, FxMat.Add(1.6f), new Vector2(h, len) * 1.06f, Fx.Hdr(pal.accent, 0));
            var body = Img(g.rt, sp, FxMat.Alpha(1.4f), new Vector2(h, len), new Color(1, 1, 1, 0));
            glow.rectTransform.localRotation = body.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
            // soft top and bottom on screen: the feather's x is the painting's width, which the -90 turn makes the vertical
            body.gameObject.AddComponent<RimeWarden.Feather>().edge = new Vector2(120, 0);
            glow.gameObject.AddComponent<RimeWarden.Feather>().edge = new Vector2(120, 0);
            float lead = k.wallLead, y = k.wallY, alpha = k.wallAlpha, glowA = k.wallGlowAlpha, trailFade = Mathf.Max(1f, k.wallTrailFade);
            g.tick = (it, p) =>
            {
                float fx0 = enter + it.age * CardStep, tail = fx0 + lead - len;
                float a = Mathf.Clamp01(it.age / 0.05f) * Mathf.Clamp01(-tail / trailFade) * (1 - Ease.InQuad(Mathf.Clamp01((it.age - (life - 0.1f)) / 0.1f)));
                var pos = new Vector2(fx0 + lead - len / 2, y + 12 * Mathf.Sin(it.age * 20));
                body.rectTransform.anchoredPosition = pos; glow.rectTransform.anchoredPosition = pos + new Vector2(-20, 0);
                body.color = new Color(1, 1, 1, alpha * a);
                glow.color = Fx.Hdr(Color.Lerp(pal.accent, pal.second, 0.4f), glowA * a);
            };
        }

        /// <summary>Wildfire aftermath on one card: a few flame tongues licking up from behind its name, and cinders. The
        /// flames burn at full strength behind the figure (HeroesFx.BehindFigures); half as many lick in front of it, capped at
        /// HeroesFx.FigureCoverMax, so the hero keeps its colours.</summary>
        void Burn(int s, CinderSwarmTuning k)
        {
            var baseAt = new Vector2(HeroesFx.Card(s).x, k.flameBaseY);
            float life = Mathf.Max(0.05f, k.burnLife); int n = Mathf.Max(0, k.flamesPerCard);
            if (BurnFlames(s, baseAt, life * (CutsceneDirector.FastMode ? k.flipFast : 1), k)) { Cinders(baseAt + new Vector2(0, 80), k.burnEmberRate, life * 0.7f); return; }
            BurnTongues(baseAt, life, n, k.flameAlpha, true, k);
            BurnTongues(baseAt, life, (n + 1) / 2, Mathf.Min(k.flameAlpha, HeroesFx.FigureCoverMax / Mathf.Max(1f, k.flameBright)), false, k);
            Cinders(baseAt + new Vector2(0, 80), k.burnEmberRate, life * 0.7f);
        }

        /// <summary>The burning hero as live fire (flip-fire-stream): burnBack flames at full strength behind the figure and
        /// burnFront small ones over the hips, capped at the figure cover strength. False without the sheet.</summary>
        bool BurnFlames(int s, Vector2 baseAt, float life, CinderSwarmTuning k)
        {
            if (!FxArt.Usable("flip-fire-stream")) return false;
            int back = Mathf.Max(0, k.burnBack), n = back + Mathf.Max(0, k.burnFront);
            for (int i = 0; i < n; i++)
            {
                bool behind = i < back; int j = behind ? i : i - back, of = behind ? back : n - back;
                float x = of > 1 ? (j / (of - 1f) - 0.5f) * k.burnSpread : (s % 2 == 0 ? -1 : 1) * k.burnSpread * 0.18f;
                float size = k.burnFlame * (behind ? 1 : 0.7f) * Fx.Rand(0.88f, 1.12f), a = behind ? k.burnAlpha : Mathf.Min(k.burnAlpha, HeroesFx.FigureCoverMax / Mathf.Max(1f, k.flameBright));
                int side = (i + s) % 2 == 0 ? 1 : -1;
                var it0 = Fx.Flip(FxLayer.Impact, "flip-fire-stream", baseAt + new Vector2(x, 0), size, life * Fx.Rand(0.8f, 1.05f), new Color(1, 1, 1, a), 0, k.flameBright, 0.04f * j, true, (it, g, p) =>
                    it.rt.localScale = new Vector3(side, g.Still ? 1 : (0.35f + 0.65f * Ease.OutCubic(p * 5)) * (1 - 0.45f * Ease.InQuad(Ease.Win(p, 0.5f, 1))), 1));
                it0.rt.pivot = new Vector2(0.5f, 0.05f);
                if (behind) Behind(it0);
            }
            return true;
        }

        void BurnTongues(Vector2 baseAt, float life, int n, float alpha, bool behind, CinderSwarmTuning k)
        {
            if (n <= 0 || alpha <= 0) return;
            var g = S.Group(FxLayer.Impact, baseAt, life, null, 0, true);
            if (behind) Behind(g);
            var fl = new Image[n]; var ph = new float[n];
            for (int i = 0; i < n; i++)
            {
                ph[i] = Fx.Rand(0, 10);
                // the painted ember-tongue (a different cell per flame, white tinted) when it loads, the code leaf otherwise
                var tongue = FxArt.Get("ember-tongue", i);
                fl[i] = Img(g.rt, tongue != null ? tongue : FxTex.Get(FxShape.Leaf), FxMat.Add(k.flameBright), k.flameSize * Fx.Rand(0.8f, 1.15f), Fx.Hdr(k.flameRoot, 0));
                if (tongue != null) fl[i].name = "tongue";
                fl[i].rectTransform.pivot = new Vector2(0.5f, 0.08f);
                fl[i].rectTransform.anchoredPosition = new Vector2((i - (n - 1) * 0.5f) * k.flameGap + Fx.Rand(-8, 8), 0);
            }
            Color root0 = k.flameRoot, tip = k.flameTip;
            g.tick = (it, p) =>
            {
                float a = Mathf.Clamp01(it.age / 0.06f) * (1 - Ease.InQuad(Mathf.Clamp01((p - 0.45f) / 0.55f)));
                for (int i = 0; i < n; i++)
                {
                    float f = Mathf.PerlinNoise(it.age * 11 + ph[i], 0.4f);
                    var rt = fl[i].rectTransform;
                    rt.localScale = new Vector3(0.85f + 0.3f * f, (0.6f + 0.6f * f) * (1 - 0.35f * p), 1);
                    rt.localRotation = Quaternion.Euler(0, 0, 7 * Mathf.Sin(it.age * 13 + ph[i]));
                    fl[i].color = fl[i].name == "tongue" ? new Color(1, 1, 1, alpha * a) : Fx.Hdr(Color.Lerp(root0, tip, f), alpha * a);
                }
            };
        }

        /// <summary>Small moth shapes that scatter up and off whatever the swarm hit.</summary>
        FxBurst MothBits(int n)
        {
            var b = new FxBurst { count = Mathf.Max(1, n), lifeMin = 0.45f, lifeMax = 0.8f, speedMin = 220, speedMax = 620, sizeMin = 26, sizeMax = 46, gravity = -200, drag = 0.06f, spin = 400, shape = FxShape.Moth, intensity = 2.2f, angle = 90, arc = 200, radius = 30 };
            // painted flying embers (ember-coal, white tinted) instead of the code moth shapes, which read as yellow blocks
            if (FxArt.Has("ember-coal")) { b.art = "ember-coal"; b.intensity = 1.3f; return b.Cols(Color.white, new Color(1f, 0.85f, 0.7f)); }
            return b.Cols(pal.second, pal.accent);
        }

        /// <summary>A flickering ember glow left on a struck card that fades over <paramref name="life"/> seconds.</summary>
        void Scorch(Vector2 at, Vector2 size, float life)
        {
            if (life <= 0) return;
            var col = Color.Lerp(pal.accent, pal.outline, 0.25f);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, size, Fx.Hdr(col, 0), FxMat.Add(2f), life, (it, p) =>
            {
                float fl = 0.8f + 0.2f * Mathf.PerlinNoise(it.age * 9, 1.7f);
                it.img.color = Fx.Hdr(col, 0.75f * fl * Mathf.Clamp01(it.age / 0.05f) * (1 - Ease.InQuad(p)));
            }, 0, true);
        }

        /// <summary>Cinders rising off a spot for <paramref name="time"/> seconds.</summary>
        void Cinders(Vector2 at, float rate, float time)
        {
            if (rate <= 0 || time <= 0) return;
            var em = Fx.Embers(pal.second, pal.accent); em.rate = rate; em.duration = time; em.radius = 70; em.gravity = -240; em.speedMin = 40; em.speedMax = 160;
            em.lifeMin = 0.5f; em.lifeMax = 0.9f; em.sizeMin = 6; em.sizeMax = 13; em.angle = 90; em.arc = 160;
            Fx.Emit(FxLayer.Impact, at, em);
        }

        /// <summary>BossView.Land for the strike, with its contact glow capped: the shared one is a 320 px glow at strength 3,
        /// accent lerped to white, which left a 120 px white core over the hit card's name. Here it is the boss accent mixed
        /// with ember orange at impactAlphaCap (0.5) and impactBright (1). Shake, hit stop and the 2 frame impact frame are
        /// the same as Land's, so the hit reads and times as before.</summary>
        void LandCapped(Vector2 at)
        {
            var k = Tuning<CinderSwarmTuning>.I;
            HeroGlow(at, Fx.Hdr(Color.Lerp(pal.accent, k.emberOrange, 0.5f), k.impactAlphaCap), 320, 0.2f, k.impactBright);
            S.Shake(2, Vector2.down); S.HitStop(2);
            if (AtkKind != "strike" || AtkMega) return;
            int slot = AtkGuard >= 0 && AtkGuard < 5 ? AtkGuard : AtkTarget;   // a guarded strike lands on the guard's card
            HeroFrame(pal.outline, at, pal.accent, HeroTargets(slot), 2);
            if (slot >= 0 && slot < 5 && fx != null) fx.FlashHero(slot);
        }

        /// <summary>A four-point star that pops open and fades at a contact point.</summary>
        void Star(Vector2 at, float size, float life, float alpha)
        {
            // ember tinted at the impact cap, so the star never adds a white core over the card name
            var k = Tuning<CinderSwarmTuning>.I;
            var col = Color.Lerp(pal.second, k.emberOrange, 0.5f); float rot0 = Fx.Rand(0, 45);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Star), at, Vector2.one * size * 0.5f, Fx.Hdr(col, alpha), FxMat.Add(k.impactBright), life, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * size * (0.5f + 0.7f * Ease.OutCubic(p));
                it.rt.localRotation = Quaternion.Euler(0, 0, rot0 + 30 * p);
                it.img.color = Fx.Hdr(col, alpha * (1 - Ease.InQuad(p)));
            }, 0, true);
        }

        /// <summary>The painted moth with a small brightness boost, so its ember edges read over the board.</summary>
        static Material MothMat(CinderSwarmTuning k) => FxMat.Alpha(Mathf.Max(1f, k.mothBright));

        /// <summary>The flat ember colour layer laid over a moth: its silhouette, alpha blended. At mothLight 0.55 and strength
        /// 1.5 over a dark wing (about 0.35, 0.21, 0.14) it lands near (0.98, 0.66, 0.27), the #FFB040 of mothGlow.</summary>
        static readonly int[] MothSteps = { 1, 2, 3, 2 };
        /// <summary>True when the painted cinder-moth sheet loads (4 cells, wings open to folded, head up).</summary>
        static bool MothArt => FxArt.Has("cinder-moth");
        /// <summary>The painted moth cell for this moment of a flap: cells 1, 2, 3, 2 at about 16 steps a second.</summary>
        static bool Outlined => MothArt && FxArt.Usable("cinder-moth-glow");
        static int MothCell(float age, float phase) => MothSteps[Mathf.Abs((int)(age * 16f + phase * 3f)) % 4];
        static Sprite MothFrame(float age, float phase) => FxArt.Get("cinder-moth", MothCell(age, phase));

        // The painted cinder-moth-glow is an outline of fire round open wings. The moth stands in the upper half of its cell, so
        // the outline sits MothUp cells toward the head, and it narrows with the wings (their width per cell of the moth sheet).
        const float MothUp = 0.23f, MothGlowWide = 1.12f;
        static readonly float[] WingShare = { 1f, 0.74f, 0.59f, 0.3f };
        /// <summary>Lays the fire outline round a painted moth whose cell is <paramref name="cell"/> px at pos, head along rot.</summary>
        static void LayGlow(RectTransform gl, Vector2 pos, Quaternion rot, float cell, float wing)
        {
            gl.anchoredPosition = pos + (Vector2)(rot * new Vector3(0, MothUp * cell, 0)); gl.localRotation = rot; gl.localScale = new Vector3(wing, 1, 1);
            gl.sizeDelta = new Vector2(cell * MothGlowWide, cell * MothGlowWide / FxArt.Aspect("cinder-moth-glow"));
        }

        static Material LitMat(CinderSwarmTuning k) => FxMat.Silhouette(Mathf.Max(1f, k.mothLightBright));

        /// <summary>
        /// Rebuilds an Image's quad as a grid and fades each vertex by its distance from the top and bottom of
        /// <see cref="clip"/> (in the clip's own space, so it holds while the image turns and scales): clear at the edge, full
        /// <see cref="soft"/> px inside. Call SetVerticesDirty each frame the image moves.
        /// </summary>
        sealed class ClipFade : BaseMeshEffect
        {
            public RectTransform clip; public float soft = 180;
            const int N = 24;   // the vortex is up to 820 x 2.2 px tall: about 75 px a cell, fine enough for a 180 px fade

            public override void ModifyMesh(VertexHelper vh)
            {
                if (!IsActive() || clip == null) return;
                var g = graphic; var rt = g.rectTransform; var r = rt.rect;
                if (r.width <= 0 || r.height <= 0) return;
                var img = g as Image;
                var uv = img != null && img.sprite != null ? UnityEngine.Sprites.DataUtility.GetOuterUV(img.sprite) : new Vector4(0, 0, 1, 1);
                var cr = clip.rect; var c = g.color;
                vh.Clear();
                for (int j = 0; j <= N; j++)
                    for (int i = 0; i <= N; i++)
                    {
                        float u = i / (float)N, v = j / (float)N;
                        var p = new Vector3(Mathf.Lerp(r.xMin, r.xMax, u), Mathf.Lerp(r.yMin, r.yMax, v), 0);
                        var cp = clip.InverseTransformPoint(rt.TransformPoint(p));
                        float d = Mathf.Min(cp.y - cr.yMin, cr.yMax - cp.y);
                        float f = soft > 0 ? Mathf.Clamp01(d / soft) : 1;
                        vh.AddVert(p, new Color(c.r, c.g, c.b, c.a * f), new Vector2(Mathf.Lerp(uv.x, uv.z, u), Mathf.Lerp(uv.y, uv.w, v)));
                    }
                for (int j = 0; j < N; j++)
                    for (int i = 0; i < N; i++)
                    {
                        int q = j * (N + 1) + i;
                        vh.AddTriangle(q, q + N + 1, q + N + 2);
                        vh.AddTriangle(q, q + N + 2, q + 1);
                    }
            }
        }

        static Image Img(RectTransform parent, Sprite sp, Material mat, Vector2 size, Color col)
        {
            var go = new GameObject(sp != null ? sp.name : "c", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size;
            var im = go.GetComponent<Image>(); im.sprite = sp; im.material = mat; im.color = col; im.raycastTarget = false;
            return im;
        }
    }
}
