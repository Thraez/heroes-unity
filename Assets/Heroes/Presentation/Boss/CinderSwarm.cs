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
        static readonly Vector2 CoreAt = new Vector2(0, 40);
        static Sprite coreSp, mothSp;

        Image aura, coreHalo, core, coreFlash, coreHeat, coreSpark;
        RectTransform glowRt, swarmRt;
        Image[] moth, mothGlow;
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
        const float ArtW = 460, ArtH = 690;
        static readonly Vector2 FigCoreUV = new Vector2(0.497f, 0.505f);   // hive core, px (509, 760)
        static readonly Vector2 BrkCoreUV = new Vector2(0.490f, 0.590f);   // the last ember, px (502, 630)
        const float CutinHeadV = 1f - 465f / 1024f;                         // the big moth's head in the -cutin, from the bottom
        /// <summary>Multiply tint for the -bg backdrop: the painting is brighter than the fight wants, and a little warm.</summary>
        static readonly Color BgTint = new Color(0.5f, 0.4f, 0.38f, 1f);
        /// <summary>Seconds the -break pose stays after a mega break.</summary>
        const float BreakHold = 1.6f;

        HeroArtLibrary.Entry art; bool painted, showBroken, dead; float brokenUntil = -1, megaSeen = -9, nextBrokenEmber, awayFrac;
        RectTransform holder; Image figure, brokenImg, artFlash; RawImage bgImg;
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
        float leanW, leanGoal, sheetW, sheetGoal, tight, tightGoal, heat, heatGoal, flare, scatter, stun, buzz;
        bool dying; float dieT;

        protected override void Build()
        {
            if (coreSp == null) Paint(pal);
            rnd = new System.Random(3171);
            art = UseArt ? HeroArtLibrary.BossArt(BossName) : null;
            painted = art != null && art.figure != null;
            if (painted && art.bg != null) BuildBg();
            aura = Part("Aura", FxTex.Get(FxShape.Glow), CoreAt, new Vector2(720, 600), null, FxMat.Add(1.3f), null, Fx.Hdr(pal.accent, painted ? 0.3f : 0.45f));
            if (painted)
            {
                // one holder on the core so the painted cloud sways and swells about it; made right after the aura so the halo,
                // moths and sparks draw over the painting
                var hg = new GameObject("Painted", typeof(RectTransform));
                holder = (RectTransform)hg.transform; holder.SetParent(body, false);
                holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0f); holder.pivot = new Vector2(0.5f, 0.5f);
                holder.sizeDelta = Vector2.zero; holder.anchoredPosition = CoreAt + new Vector2(0, Size / 2);
                figure = Part("Figure", art.figure, Vector2.zero, new Vector2(ArtW, ArtH), FigCoreUV, null, holder);
                if (art.broken != null)
                {
                    brokenImg = Part("Broken", art.broken, Vector2.zero, new Vector2(ArtW, ArtH), BrkCoreUV, null, holder);
                    brokenImg.enabled = false;
                }
                artFlash = Part("FigureFlash", art.figure, Vector2.zero, new Vector2(ArtW, ArtH), FigCoreUV, FxMat.Silhouette(2f), holder, new Color(1, 1, 1, 0));
            }
            coreHalo = Part("CoreHalo", FxTex.Get(FxShape.Glow), CoreAt, new Vector2(380, 380), null, FxMat.Add(2.4f), null, Fx.Hdr(pal.accent, 0.8f));
            glowRt = Container("MothGlows");
            core = Part("Core", coreSp, CoreAt, new Vector2(200, 220));
            coreFlash = Part("CoreFlash", coreSp, CoreAt, new Vector2(200, 220), null, FxMat.Silhouette(2f), null, new Color(1, 1, 1, 0));
            coreHeat = Part("CoreHeat", FxTex.Get(FxShape.Glow), CoreAt + new Vector2(0, -10), new Vector2(170, 170), null, FxMat.Add(3f), null, Fx.Hdr(pal.second, 0.35f));
            coreSpark = Part("CoreSpark", FxTex.Get(FxShape.Dot), CoreAt + new Vector2(0, -10), new Vector2(38, 38), null, FxMat.Add(4f), null, Fx.Hdr(Color.Lerp(pal.second, Color.white, 0.5f), 1));
            swarmRt = Container("Swarm");

            moth = new Image[N]; mothGlow = new Image[N];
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
                mothGlow[i] = Part("Glow" + i, FxTex.Get(FxShape.Glow), mp[i], Vector2.one * size[i] * 1.7f, null, FxMat.Add(2.4f), glowRt, Fx.Hdr(pal.accent, 0.8f));
                moth[i] = Part("Moth" + i, mothSp, mp[i], Vector2.one * size[i], null, null, swarmRt);
            }
            if (painted) { core.enabled = false; coreFlash.enabled = false; }   // the painting has its own hive core
            Targets = painted ? new[] { figure.rectTransform, swarmRt } : new[] { core.rectTransform, swarmRt };
            BuildTele();

            // rising sparks off the core
            var em = Fx.Embers(pal.second, pal.accent); em.rate = 16; em.radius = 70; em.gravity = -140; em.speedMin = 20; em.speedMax = 90;
            em.sizeMin = 5; em.sizeMax = 11; em.lifeMin = 0.7f; em.lifeMax = 1.3f; em.noise = 50; em.intensity = 2.2f;
            stream = Fx.Attach(body, CoreAt + new Vector2(Size / 2, Size / 2), em, 2);   // Attach anchors at the body's bottom-left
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
                // a fist: a tight knot pushed out toward the locked card, stretched along the line to it
                float fa = ang[i] * 1.7f + t * 9f;
                var fist = CoreAt + leanDir * (150 + 70 * u) + new Vector2(Mathf.Cos(fa), Mathf.Sin(fa)) * (40 + 20 * Mathf.Abs(Mathf.Sin(phase[i])));
                p = Vector2.Lerp(p, fist, leanW);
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
            float t = time, e = 1 - Mathf.Exp(-dt * 14);
            leanW = Mathf.Lerp(leanW, leanGoal, e); sheetW = Mathf.Lerp(sheetW, sheetGoal, e);
            tight = Mathf.Lerp(tight, tightGoal, 1 - Mathf.Exp(-dt * 10)); heat = Mathf.Lerp(heat, heatGoal, e);
            tightGoal = Mathf.MoveTowards(tightGoal, 0, dt * 0.8f); heatGoal = Mathf.MoveTowards(heatGoal, 0, dt * 0.8f);
            flare = Mathf.MoveTowards(flare, 0, dt * 1.6f); scatter = Mathf.MoveTowards(scatter, 0, dt * 1.4f); stun = Mathf.MoveTowards(stun, 0, dt * 0.8f);
            if (dying) dieT += dt;

            lastDt = dt;
            int awayN = 0;
            float jitAmp = (1 - 0.6f * tight) * (1 + stun + 0.6f * buzz), k = 320f, damp = 22f;
            float sdt = Mathf.Min(dt, 1f / 30f);   // explicit spring: a long frame would fling the moths
            for (int i = 0; i < N; i++)
            {
                var m = moth[i]; var gl = mothGlow[i];
                if (away[i] > 0)
                {
                    // out on an attack: hidden, parked on the core so it bursts back out of it
                    away[i] -= dt; awayN++;
                    m.enabled = gl.enabled = false;
                    mp[i] = CoreAt; float a0 = R(0, Mathf.PI * 2); mv[i] = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 500;
                    continue;
                }
                m.enabled = gl.enabled = true;
                // twitch: every 0.08 to 0.35 s each moth darts to a new offset
                jitT[i] -= dt;
                if (jitT[i] <= 0) { jitT[i] = R(0.08f, 0.35f); float ja = R(0, Mathf.PI * 2), jr = R(6, 28); jitGoal[i] = new Vector2(Mathf.Cos(ja), Mathf.Sin(ja)) * jr; }
                jit[i] = Vector2.Lerp(jit[i], jitGoal[i], 1 - Mathf.Exp(-dt * 25));
                var goal = Form(i, t) + jit[i] * jitAmp;
                var outward = (goal - CoreAt).sqrMagnitude > 1 ? (goal - CoreAt).normalized : Vector2.up;
                goal += outward * scatter * 220 + Vector2.down * 90 * stun;
                if (dying) goal = CoreAt + outward * (300 + 900 * dieT);
                mv[i] += (goal - mp[i]) * k * sdt - mv[i] * damp * sdt;
                mp[i] += mv[i] * sdt;

                var rt = m.rectTransform;
                rt.anchoredPosition = mp[i]; gl.rectTransform.anchoredPosition = mp[i];
                if (mv[i].sqrMagnitude > 1600) rotA[i] = Mathf.LerpAngle(rotA[i], Mathf.Atan2(mv[i].y, mv[i].x) * Mathf.Rad2Deg - 90, 1 - Mathf.Exp(-dt * 18));
                rt.localRotation = Quaternion.Euler(0, 0, rotA[i]);
                float flap = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * (38 - 20 * stun) + phase[i]));
                rt.localScale = new Vector3(flap, 1, 1);
                float fade = dying ? Mathf.Clamp01(1 - dieT / 0.9f) : 1;
                // painted: the painting already has the resting moths, so code moths only show as the swarm crushes into the sun
                float paintA = painted ? Mathf.Clamp01(tight + scatter) : 1;
                m.color = new Color(1, 1, 1, fade * paintA);
                float flick = 0.75f + 0.25f * Mathf.PerlinNoise(t * 6 + phase[i], 0.5f);
                gl.color = Fx.Hdr(Color.Lerp(pal.accent, pal.second, heat * 0.7f), (0.75f + 0.12f * heat + 0.5f * flash) * flick * fade * (painted ? 0.35f + 0.65f * paintA : 1));   // moths bunch at the core when hot: keep their glow flat so the charge does not blow out
                gl.rectTransform.localScale = Vector3.one * (1 + 0.15f * heat);
            }

            awayFrac = Mathf.Lerp(awayFrac, (float)awayN / N, 1 - Mathf.Exp(-dt * 12));
            // core: fast flicker, heats and swells with the mega charge and attack flares
            float fl = 0.8f + 0.2f * Mathf.PerlinNoise(t * 7, 0.3f);
            float hot = Mathf.Clamp01(heat + flare);
            float dieFade = dying ? Mathf.Clamp01(1 - dieT / 1.0f) : 1;
            float bk = showBroken ? 0.45f : 1f;   // the break pose is a guttering ember: the code core glow drops with it
            coreHalo.color = Fx.Hdr(Color.Lerp(pal.accent, pal.second, hot * 0.6f), (0.6f + 0.5f * hot) * fl * dieFade * bk);
            coreHalo.rectTransform.localScale = Vector3.one * (1 + 0.45f * heat + 0.25f * flare);
            coreHeat.color = Fx.Hdr(pal.second, (0.3f + 0.6f * hot) * fl * dieFade * bk);
            coreHeat.rectTransform.localScale = Vector3.one * (1 + 0.6f * hot);
            coreSpark.color = Fx.Hdr(Color.Lerp(pal.second, Color.white, 0.5f + 0.5f * hot), (0.7f + 0.3f * fl) * dieFade * bk);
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
                float figA = (1 - 0.5f * tight) * (1 - 0.45f * awayFrac) * dieFade;
                figure.color = new Color(1, 1, 1, figA);
                if (brokenImg != null) brokenImg.color = new Color(1, 1, 1, dieFade);
                artFlash.color = new Color(1, 1, 1, flash * 0.8f);
                SetBroken(dead || time < brokenUntil);
                // the break painting is sparse: code embers keep it alive
                if (showBroken && !dead && time >= nextBrokenEmber)
                {
                    nextBrokenEmber = time + 0.12f;
                    var be = Fx.Embers(pal.second, pal.accent).Count(6); be.radius = 150; be.speedMax = 200; be.gravity = -90;
                    Fx.Emit(FxLayer.Impact, BodyToPlay(CoreAt + new Vector2(R(-40, 40), R(-30, 50))), be);
                }
            }
            TickTele(dt);
        }

        // ------------------------------------------------------------------ painted parts

        /// <summary>The -bg painting behind the boss, cropped to the boss panel (1000x700 play px centred 65 px above the boss
        /// centre) by uvRect, with the cracked ground and horizon low in the crop, and tinted darker.</summary>
        void BuildBg()
        {
            var go = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rt = (RectTransform)go.transform; rt.SetParent(root, false); rt.SetAsFirstSibling();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1000, 700); rt.anchoredPosition = new Vector2(0, 65);
            bgImg = go.GetComponent<RawImage>(); bgImg.raycastTarget = false;
            var tex = art.bg.texture; var tr = art.bg.textureRect;
            bgImg.texture = tex;
            // 1000 px wide shows the whole width; 700 px tall is 717 of 1536 rows. Rows 380..1097 from the top: the smoke beams
            // above, the burning horizon (row 905) and the cracked ground below it.
            float h = 700f / (1000f * tr.height / tr.width);
            float y0 = 1f - 1097f / 1536f;
            bgImg.uvRect = new Rect(tr.x / tex.width, tr.y / tex.height + y0 * tr.height / tex.height, tr.width / tex.width, h * tr.height / tex.height);
            bgImg.color = BgTint;
        }

        /// <summary>Shows the break pose (or the standing cloud) at once. Instant, so an impact frame taken on the same frame
        /// silhouettes the right pose.</summary>
        void SetBroken(bool on)
        {
            if (!painted || brokenImg == null || showBroken == on) return;
            showBroken = on;
            figure.enabled = !on; brokenImg.enabled = on;
            artFlash.sprite = on ? art.broken : art.figure;
            artFlash.rectTransform.pivot = on ? BrkCoreUV : FigCoreUV;
            Targets = new[] { (on ? brokenImg : figure).rectTransform, swarmRt };
            flash = Mathf.Max(flash, 0.7f);   // a white pop hides the swap
        }

        /// <summary>The -cutin painting as a 0.6 s letterbox band over the boss panel when a mega starts charging: it snaps open,
        /// pans a little, and closes, cropped (not squashed) by uvRect around the big moth's head. The mega name stamp draws over it.</summary>
        void PlayCutin()
        {
            const float life = 0.6f, full = 300f, w = 1080f;
            var sp = art.cutin; var tex = sp.texture; var tr = sp.textureRect;
            float imgH = w * tr.height / tr.width;                 // 720 px tall at full width
            var grp = S.Group(FxLayer.CineFront, new Vector2(540, Centre.y + 20), life, null, 0, true);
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
            grp.tick = (it, p) =>
            {
                float t = p * life;
                float open = t < 0.08f ? Ease.OutCubic(t / 0.08f) : t > life - 0.12f ? 1 - Ease.InQuad((t - (life - 0.12f)) / 0.12f) : 1;
                float h = full * open;
                rt.sizeDelta = new Vector2(w, h);
                float uw = 0.92f, uh = h / imgH * uw, ux = 0.02f + 0.06f * p;   // slow pan to the right
                float uy = Mathf.Clamp(CutinHeadV - uh / 2, 0, 1 - uh);
                ri.uvRect = new Rect((tr.x + ux * tr.width) / tex.width, (tr.y + uy * tr.height) / tex.height, uw * tr.width / tex.width, uh * tr.height / tex.height);
                var edgeCol = Fx.Hdr(Color.Lerp(pal.second, Color.white, 0.3f), open > 0.02f ? 0.9f : 0);
                top.rectTransform.sizeDelta = bot.rectTransform.sizeDelta = new Vector2(w, 6);
                top.rectTransform.anchoredPosition = new Vector2(0, h / 2 + 3); bot.rectTransform.anchoredPosition = new Vector2(0, -h / 2 - 3);
                top.color = bot.color = edgeCol;
                prt.sizeDelta = new Vector2(w, h);
                pim.color = Fx.Hdr(new Color(1f, 0.9f, 0.7f), 0.7f * (1 - Mathf.Clamp01(t / 0.12f)));
            };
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
            cardGlow.rectTransform.anchoredPosition = at + new Vector2(0, -12);
            cardGlow.rectTransform.sizeDelta = new Vector2(240, 100) * (1 + 0.15f * Mathf.Sin(HeroesFx.Now * 14));
            cardGlow.color = Fx.Hdr(pal.second, 0.7f * strikeP * pul);
            cardRing.rectTransform.anchoredPosition = at;
            cardRing.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(320, 170, strikeP);
            cardRing.color = Fx.Hdr(pal.second, strikeP * strikeP * 0.9f);
            coreMark.rectTransform.anchoredPosition = c0;
            coreMark.rectTransform.sizeDelta = Vector2.one * (230 + 60 * megaP) * (1 + 0.2f * Mathf.Sin(HeroesFx.Now * 16));
            coreMark.color = Fx.Hdr(Color.Lerp(pal.accent, pal.second, 0.6f), (0.35f * strikeP + 0.3f * sweepP + 0.6f * megaP) * pul);

            float y = HeroesFx.CardTop(2).y, w = 1000 * Ease.OutCubic(sweepP);
            sweepLine.rectTransform.anchoredPosition = new Vector2(540, y);
            sweepLine.rectTransform.sizeDelta = new Vector2(w, 4);
            sweepLine.color = Fx.Hdr(pal.second, sweepP > 0.001f ? 0.9f * pul : 0);
            sweepGlow.rectTransform.anchoredPosition = new Vector2(540, y);
            sweepGlow.rectTransform.sizeDelta = new Vector2(w * 1.1f, 70);
            sweepGlow.color = Fx.Hdr(pal.accent, sweepP * 0.5f * pul);
        }

        public override void Telegraph(string kind, int target, bool locked)
        {
            teleSeen = time; teleKind = kind ?? ""; teleTarget = target; teleLocked = locked;
            leanGoal = 0; sheetGoal = 0; buzz = locked ? 1 : 0;
            if (!locked || kind == "mega") return;   // the mega shape comes from MegaCharge
            if (kind == "sweep") sheetGoal = 1;
            else if (target >= 0 && target < 5) { leanGoal = 1; leanDir = (HeroesFx.Card(target) - Centre).normalized; }
        }

        public override void MegaCharge(float charge, float cracks)
        {
            // BossStage calls this every frame while a mega is planned; a gap means a new mega just started (the same frame
            // BossStage stamps its name)
            if (time - megaSeen > 0.5f && painted && art.cutin != null) PlayCutin();
            megaSeen = time;
            tightGoal = Mathf.Max(tightGoal, 0.35f + 0.65f * charge);
            heatGoal = Mathf.Max(heatGoal, 0.3f + 0.7f * charge);
            buzz = Mathf.Max(buzz, cracks);   // damage shakes moths loose from the sun
        }

        // ------------------------------------------------------------------ reactions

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

        public override void OnMegaBreak()
        {
            brokenUntil = time + BreakHold; SetBroken(true);   // before the impact frame BossStage takes next
            base.OnMegaBreak();
            tight = tightGoal = 0; heat = heatGoal = 0; scatter = 1; Kick(900);
            var sp = Fx.Sparks(pal.accent, pal.outline).Count(18); sp.radius = 80;
            Fx.Emit(FxLayer.Impact, BodyToPlay(CoreAt), sp);
            // the break painting is sparse, so a burst of code embers fills it
            var em = Fx.Embers(pal.second, pal.accent).Count(36); em.radius = 170; em.speedMax = 300; em.gravity = -60;
            Fx.Emit(FxLayer.Impact, BodyToPlay(CoreAt), em);
        }

        public override void OnFizz() { base.OnFizz(); heatGoal = 0; scatter = Mathf.Max(scatter, 0.4f); }

        public override void OnBreak() { base.OnBreak(); scatter = 1; stun = 1.2f; Kick(600); }

        public override float Die()
        {
            dead = true; SetBroken(true);   // before base.Die takes its impact frame
            dying = true; dieT = 0; Kick(700);
            if (stream != null) stream.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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

        float Strike(int target)
        {
            if (target < 0 || target > 4) target = 2;
            float rear = 0.09f, travel = 0.15f, gap = 0.05f, land = rear + travel;
            var at = HeroesFx.CardTop(target);
            var dir = (HeroesFx.Card(target) - Centre).normalized;
            leanDir = dir; leanW = 1; flare = Mathf.Max(flare, 0.6f);
            Key(new BossPose { dx = dir.x * 20, dy = -8, sy = -0.06f, rot = -dir.x * 4 }, rear * 0.8f, 0.05f, 0.25f);
            var picks = Nearest(CoreAt + dir * 150, 3);
            var side = new Vector2(-dir.y, dir.x);
            for (int j = 0; j < picks.Count; j++)
            {
                int m = picks[j], jj = j;
                S.After(rear + gap * j, () =>
                {
                    var from = BodyToPlay(mp[m]);
                    away[m] = travel + 0.3f;
                    var to = at + new Vector2((jj - 1) * 26, 0);
                    Dart(from, to, side * (jj - 1) * 120, travel, 78, jj == 0 ? (Action)null : () =>
                    {
                        Fx.Glow(FxLayer.Impact, to, pal.second, 200, 0.16f, 2.5f);
                        var sp = Fx.Sparks(pal.second, pal.accent).Count(6); sp.angle = 90; sp.arc = 140; sp.speedMax = 800;
                        Fx.Emit(FxLayer.Impact, to, sp);
                    });
                }, true);
            }
            // first contact on its own timer so it lands exactly when the director expects
            S.After(land, () =>
            {
                Land(at, 1);
                Fx.Ring(FxLayer.Impact, at, pal.accent, 30, 200, 0.3f, 2.5f);
                var sp = Fx.Sparks(pal.second, pal.accent).Count(14); sp.angle = 90; sp.arc = 160; sp.speedMax = 1000;
                Fx.Emit(FxLayer.Impact, at, sp);
            }, true);
            return land;
        }

        float Sweep()
        {
            float rear = 0.2f, land = 0.38f, enter = -150f, t0 = land - (140 - enter) / CardStep;
            sheetW = Mathf.Max(sheetW, 0.6f); flare = Mathf.Max(flare, 0.5f);
            Key(new BossPose { dy = 28, sy = 0.05f, rot = 3 }, rear, 0.04f, 0.3f);
            // the swarm pours off the left edge: most moths leave, six visible streaks lead the band in
            float diveT = 0.17f, diveAt = t0 - diveT;
            S.After(diveAt, () =>
            {
                var picks = Nearest(CoreAt + new Vector2(-200, -120), 6);
                for (int i = 0; i < N; i++) if (i % 4 != 0) away[i] = Mathf.Max(away[i], 0.75f);
                for (int j = 0; j < picks.Count; j++)
                {
                    var from = BodyToPlay(mp[picks[j]]);
                    Dart(from, new Vector2(enter, 500 + (j - 2.5f) * 40), new Vector2(-120, 60 + j * 20), diveT, 66, null);
                }
            }, true);
            Band(t0, enter, 500, 110, 20, 0.42f);
            for (int s = 0; s < 5; s++)
            {
                int k = s;
                S.After(land + 0.045f * s, () =>
                {
                    var at = HeroesFx.CardTop(k);
                    Fx.Glow(FxLayer.Impact, at, Color.Lerp(pal.accent, pal.second, 0.4f), 250, 0.18f, 2.5f);
                    var sp = Fx.Sparks(pal.second, pal.accent).Count(8); sp.angle = 20; sp.arc = 110; sp.speedMin = 300; sp.speedMax = 900;
                    Fx.Emit(FxLayer.Impact, at, sp);
                    if (k == 0) { S.HitStop(1); S.Shake(3, Vector2.right); }
                }, true);
            }
            return land;
        }

        float Wildfire()
        {
            float rear = 0.35f, land = 0.5f, enter = -220f, t0 = land - (140 - enter) / CardStep;
            var corePlay = BodyToPlay(CoreAt);
            // wind-up: the sky darkens, the swarm crushes into a white-hot sun, every mote snaps inward
            tight = tightGoal = 1; heat = heatGoal = 1; flare = 1;
            Key(new BossPose { dy = 46, sy = 0.06f }, rear, 0.06f, 0.45f);
            Fx.Dim(FxLayer.Back, Color.black, 0.6f, 1.3f, 0.3f, 0.3f, true);
            var mo = Fx.Motes(pal.second, pal.accent).Count(30); mo.lifeMin = 0.25f; mo.lifeMax = 0.33f; mo.inward = 320;
            Fx.Emit(FxLayer.Impact, corePlay, mo);
            Fx.Ring(FxLayer.Impact, corePlay, pal.second, 280, 50, rear, 3f, true);
            // painted: a smaller, dimmer sun so the moth ring and the mega stamp stay readable around the white-hot core
            Fx.Glow(FxLayer.Impact, corePlay, pal.second, painted ? 480 : 760, rear + 0.12f, painted ? 2.2f : 3.5f, 0, 0.75f);
            // release: every moth dives at once, two or three at each card, in card order with the wall
            S.After(rear, () =>
            {
                for (int i = 0; i < N; i++) away[i] = 1.1f;
                Fx.Glow(FxLayer.Impact, corePlay, Color.white, 520, 0.18f, 4f);
            }, true);
            float travel = 0.15f;
            for (int j = 0; j < 13; j++)
            {
                int card = j % 5, jj = j;
                float arrive = land + 0.045f * card + (j / 5) * 0.02f;
                S.After(arrive - travel, () =>
                {
                    var from = corePlay + new Vector2(Fx.Rand(-60, 60), Fx.Rand(-40, 40));
                    var to = HeroesFx.CardTop(card) + new Vector2(Fx.Rand(-60, 60), Fx.Rand(-140, 0));
                    Dart(from, to, new Vector2((jj % 2 == 0 ? -1 : 1) * Fx.Rand(60, 160), 0), travel, 84, null);
                }, true);
            }
            Wall(t0, enter);
            Band(t0, enter, 420, 150, 26, 0.55f);
            S.After(land, () =>
            {
                var rects = new RectTransform[5]; for (int s = 0; s < 5; s++) rects[s] = fx.CardRect(s);
                Fx.ImpactFrame(pal.outline, HeroesFx.CardTop(0), pal.accent, rects, 3, true);
                S.Shake(5, Vector2.right); S.HitStop(4); S.PostPulse(1f);
            }, true);
            for (int s = 0; s < 5; s++)
            {
                int k = s;
                S.After(land + 0.045f * s, () =>
                {
                    var at = HeroesFx.Card(k) + new Vector2(0, 80);
                    Fx.Glow(FxLayer.Impact, at, pal.second, 400, 0.25f, 3f);
                    var em = Fx.Embers(pal.second, pal.accent).Count(18); em.radius = 90; em.speedMin = 120; em.speedMax = 420; em.angle = 90; em.arc = 120;
                    Fx.Emit(FxLayer.Impact, at, em);
                }, true);
            }
            S.After(land + 0.32f, () => { var sm = Fx.Smoke(new Color(0.16f, 0.1f, 0.08f, 0.6f)).Count(10); sm.radius = 420; Fx.Emit(FxLayer.Impact, new Vector2(540, 380), sm); }, true);
            return land;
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
            if (list.Count == 0) list.Add(0);
            return list;
        }

        /// <summary>One moth diving from a to b (play px) on a bent arc, with a hot head glow and a six-copy ember tail.</summary>
        void Dart(Vector2 a, Vector2 b, Vector2 bend, float travel, float sz, Action arrive)
        {
            var g = S.Group(FxLayer.Travel, a, travel, null, 0, true);
            var tail = new Image[7];
            for (int i = tail.Length - 1; i >= 0; i--)
                tail[i] = Img(g.rt, FxTex.Get(FxShape.Glow), FxMat.Add(i == 0 ? 3.2f : 2.2f), Vector2.one * sz, Fx.Hdr(pal.accent, 0));
            var head = Img(g.rt, mothSp, null, Vector2.one * sz, Color.white);
            var ctrl = (a + b) / 2 + bend;
            var hist = new List<Vector2>();
            float ph = Fx.Rand(0, 10);
            g.tick = (it, p) =>
            {
                float e = Ease.InQuad(p) * 0.55f + p * 0.45f, u = 1 - e;
                var pos = u * u * a + 2 * u * e * ctrl + e * e * b - a;
                var tan = 2 * u * (ctrl - a) + 2 * e * (b - ctrl);
                hist.Insert(0, pos); if (hist.Count > tail.Length) hist.RemoveAt(hist.Count - 1);
                head.rectTransform.anchoredPosition = pos;
                head.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(tan.y, tan.x) * Mathf.Rad2Deg - 90);
                head.rectTransform.localScale = new Vector3(0.5f + 0.5f * Mathf.Abs(Mathf.Sin(it.age * 40 + ph)), 1, 1);
                for (int i = 0; i < tail.Length; i++)
                {
                    if (i >= hist.Count) { tail[i].color = Fx.Hdr(pal.accent, 0); continue; }
                    float k = 1 - (float)i / tail.Length;
                    tail[i].rectTransform.anchoredPosition = hist[i];
                    tail[i].rectTransform.sizeDelta = Vector2.one * sz * (i == 0 ? 1.5f : 0.4f + 0.8f * k);
                    tail[i].color = i == 0 ? Fx.Hdr(pal.second, 1) : Fx.Hdr(pal.accent, 0.8f * k * k);
                }
            };
            g.done = _ => arrive?.Invoke();
        }

        /// <summary>
        /// A band of moths sheeting left to right across the hero row, its front at x = enter when it starts (after
        /// <paramref name="delay"/>) and moving one card per 45 ms, then thinning out past the right edge.
        /// </summary>
        void Band(float delay, float enter, float y, float spread, int count, float life)
        {
            var g = S.Group(FxLayer.Travel, Vector2.zero, life, null, delay, true);
            var glows = new Image[count]; var ms = new Image[count];
            var back = new float[count]; var dy = new float[count]; var ph = new float[count]; var sz = new float[count];
            for (int i = 0; i < count; i++)
            {
                back[i] = Fx.Rand(0, 420); dy[i] = Fx.Rand(-spread, spread); ph[i] = Fx.Rand(0, 10); sz[i] = Fx.Rand(50, 76);
                glows[i] = Img(g.rt, FxTex.Get(FxShape.Glow), FxMat.Add(2.4f), Vector2.one * sz[i] * 1.8f, Fx.Hdr(pal.accent, 0));
            }
            for (int i = 0; i < count; i++) ms[i] = Img(g.rt, mothSp, null, Vector2.one * sz[i], new Color(1, 1, 1, 0));
            var front = Img(g.rt, FxTex.Get(FxShape.Slash), FxMat.Add(2.6f), new Vector2(260, spread * 2.6f), Fx.Hdr(pal.second, 0));
            g.tick = (it, p) =>
            {
                float fx0 = enter + it.age * CardStep;
                float fade = 1 - Ease.InQuad(Mathf.Clamp01((it.age - (life - 0.15f)) / 0.15f));
                for (int i = 0; i < count; i++)
                {
                    float x = fx0 - back[i] * (0.6f + 0.4f * Mathf.Clamp01(it.age / 0.1f)) + 14 * Mathf.Sin(it.age * 30 + ph[i]);
                    var pos = new Vector2(x, y + dy[i] + 18 * Mathf.Sin(it.age * 22 + ph[i] * 2));
                    float a = (1 - back[i] / 520f) * fade;
                    ms[i].rectTransform.anchoredPosition = pos; glows[i].rectTransform.anchoredPosition = pos;
                    ms[i].rectTransform.localRotation = Quaternion.Euler(0, 0, -90 + 10 * Mathf.Sin(it.age * 17 + ph[i]));
                    ms[i].rectTransform.localScale = new Vector3(0.5f + 0.5f * Mathf.Abs(Mathf.Sin(it.age * 42 + ph[i])), 1, 1);
                    ms[i].color = new Color(1, 1, 1, a);
                    glows[i].color = Fx.Hdr(Color.Lerp(pal.accent, pal.second, 1 - back[i] / 420f), 0.7f * a);
                }
                front.rectTransform.anchoredPosition = new Vector2(fx0 - 60, y);
                front.color = Fx.Hdr(pal.second, 0.9f * fade);
            };
        }

        /// <summary>Wildfire's wall of flame: tall flickering fire columns trailing a white-hot front across the row.</summary>
        void Wall(float delay, float enter)
        {
            const int cols = 8; float life = 0.62f, y = 360, h = 560;
            var g = S.Group(FxLayer.Travel, Vector2.zero, life, null, delay, true);
            var fire = new Image[cols]; var back = new float[cols]; var ph = new float[cols];
            for (int i = 0; i < cols; i++)
            {
                back[i] = i * 70 + Fx.Rand(0, 30); ph[i] = Fx.Rand(0, 10);
                fire[i] = Img(g.rt, FxTex.Get(FxShape.Glow), FxMat.Add(2.5f), new Vector2(240, h), Fx.Hdr(pal.accent, 0));
            }
            var hotFront = Img(g.rt, FxTex.Get(FxShape.Glow), FxMat.Add(3.6f), new Vector2(200, h * 0.9f), Fx.Hdr(pal.second, 0));
            g.tick = (it, p) =>
            {
                float fx0 = enter + it.age * CardStep;
                float fade = 1 - Ease.InQuad(Mathf.Clamp01((it.age - (life - 0.22f)) / 0.22f));
                for (int i = 0; i < cols; i++)
                {
                    float fl = 0.8f + 0.2f * Mathf.PerlinNoise(it.age * 14 + ph[i], 0.7f);
                    var rt = fire[i].rectTransform;
                    rt.anchoredPosition = new Vector2(fx0 - back[i], y + 30 * Mathf.Sin(it.age * 18 + ph[i]));
                    rt.localScale = new Vector3(1, fl * (1 - 0.06f * i), 1);
                    fire[i].color = Fx.Hdr(Color.Lerp(pal.second, pal.accent, (float)i / cols), (0.9f - 0.08f * i) * fl * fade);
                }
                hotFront.rectTransform.anchoredPosition = new Vector2(fx0 + 20, y);
                hotFront.color = Fx.Hdr(Color.Lerp(pal.second, Color.white, 0.4f), fade);
            };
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
