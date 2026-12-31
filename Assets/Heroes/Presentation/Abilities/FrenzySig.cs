using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Sola Brightstep's signature payoff for Quickstep (frenzy), part 9 H4. Built from code shapes so it stands on its own;
    /// the painted -fx clock plate is an extra layer when the hero has one.
    /// Release: three ribbons (gold, coral, amber) that run from her wrist across the board and wrap the board edge between
    /// them, each head trailing glints. Impact: the painted clock slams over the board and stops, and glints hang over the
    /// gems, then fall. Rush: a gold rim round the board carries the countdown (it unwinds with g.rush, so it pauses with
    /// the rules while a cascade resolves), hour marks go out one by one, one glint trail follows the leading end, and
    /// when Rush runs out the rim flares, opens out and fades in 0.35 s while gold rays fan out of the board corners.
    /// Colours: sun gold #FFC23A, coral #FF7A59 and amber #FF9F1C at a brightness near 1, so they do not clip to lemon or
    /// white. The ribbons and the plate are private mesh graphics (Strip, PlateGfx) since the kit has no strip or masked
    /// sprite.
    /// </summary>
    public static class FrenzySig
    {
        // ------------------------------------------------------------------ release: ribbons across the board

        /// <summary>
        /// Three ribbons from <paramref name="from"/> (her wrist) that sweep across the board in S curves and wrap the
        /// board edge, a third of the rim each, all on it by story time 0.88, just before the impact. Real time.
        /// </summary>
        public static void Ribbons(CineShot s, Vector2 from)
        {
            var u = Tuning<FrenzyTuning>.I;
            Vector2 c = u.Board; float h = u.rimHalf, tall = u.RimTall / h;
            // board-relative waypoints (-1..1 of half the board) for each ribbon, then the rim point it enters at
            var ways = new[]
            {
                new[] { new Vector2(0.55f, -0.6f), new Vector2(-0.45f, -0.05f), new Vector2(0.3f, 0.55f) },
                new[] { new Vector2(-0.15f, -0.75f), new Vector2(-0.6f, 0.15f), new Vector2(0.45f, 0.2f) },
                new[] { new Vector2(0.85f, -0.25f), new Vector2(0.15f, 0.4f), new Vector2(-0.55f, 0.05f) },
            };
            var cols = new[] { u.sunGold, u.ribbonCoral, u.sunAmber };
            float share = u.sweepRimShare;
            for (int r = 0; r < 3; r++)
            {
                float enter = r / 3f;
                var pts = new List<Vector2> { from };
                foreach (var w in ways[r]) pts.Add(c + new Vector2(w.x, w.y * tall) * h * 0.95f);
                int steps = 14;
                for (int i = 0; i <= steps; i++) pts.Add(Perim(c, h, tall, enter + share * i / steps, out _));
                Ribbon(s, new Path(Smooth(pts, 6)), cols[r], r * u.ribbonGap, r * 1.7f);
            }
        }

        /// <summary>
        /// One ribbon: a continuous strip mesh (two vertices per sample, sweepSegments samples) whose head runs along
        /// <paramref name="path"/>. The width tapers to nothing at the tail, rounds in over the first three samples at the
        /// head and twists along its length; a lighter core strip runs down the middle. Soft edges come from the profile
        /// texture across the width, so there are no stepped pieces and no sawtooth.
        /// </summary>
        static void Ribbon(CineShot s, Path path, Color col, float delay, float phase)
        {
            var S = s.S; var u = Tuning<FrenzyTuning>.I;
            int n = Mathf.Max(2, u.sweepSegments);
            float travel = Mathf.Max(0.05f, s.Real(0.62f, 0.88f) - 2 * u.ribbonGap), fadeT = Mathf.Max(0.01f, u.sweepFade), trail = u.sweepTrail, width = u.sweepWidth, coreK = u.sweepCore, twist = u.sweepTwist;
            float coreA = u.sweepCoreAlpha;
            Color coreCol = Color.Lerp(col, Color.white, u.sweepCoreLight);
            float seg = trail / (n - 1);
            var g = s.Own(S.Group(FxLayer.Impact, Vector2.zero, travel + fadeT, null, delay, true));
            Anchor(g.rt);
            var body = NewStrip(g.rt, FxMat.Alpha(u.sweepBright), n);
            // the core is alpha blended too: added over a body whose red is already full it only adds green and blue,
            // which drew a pale lemon stripe
            var core = NewStrip(g.rt, FxMat.Alpha(u.sweepCoreBright), n);
            // the leading end: a trail of glints, and the painted knot and bell when that file is there
            path.Sample(0, out var lead, out _);
            s.Trail(FxLayer.Impact, () => lead, HeroBand.Recipe(u.headTrail), 0.88f);
            var tipArt = FxArt.Pick("sun-ribbon-tip"); Image tip = null;
            if (tipArt != null)
            {
                float tw = u.ribbonTip;
                tip = Part(g.rt, null, lead, new Vector2(tw, tw * tipArt.rect.height / Mathf.Max(1, tipArt.rect.width)), new Color(1, 1, 1, 0), FxMat.Alpha());
                tip.sprite = tipArt;
            }
            float back = tip != null ? u.ribbonTip * u.ribbonTipBack : 0;   // the drawn ribbon starts under the painted tails
            g.tick = (it, p) =>
            {
                float a = it.age;
                float head = path.Length * Ease.OutQuad(a / travel);
                float fade = 1 - Ease.InQuad(Mathf.Clamp01((a - travel) / fadeT));
                path.Sample(head, out lead, out var way);
                if (tip != null)
                {
                    tip.rectTransform.anchoredPosition = lead;
                    tip.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);   // painted flying to the right
                    tip.color = new Color(1, 1, 1, fade);
                }
                int m = 0;
                for (int i = 0; i < n; i++)
                {
                    // samples behind the start of the path sit on it, so the tail ends at her wrist while the ribbon grows
                    float d = Mathf.Max(0, head - back - i * seg);
                    path.Sample(d, out var pos, out _);
                    float k = 1 - (float)i / (n - 1);
                    float cap = Mathf.Sin(Mathf.Clamp01((i + 0.5f) / 3f) * Mathf.PI * 0.5f);   // round head
                    float twistK = 0.4f + 0.6f * Mathf.Abs(Mathf.Cos(d * twist + phase));
                    float wd = width * Mathf.Pow(k, 0.6f) * twistK * cap;
                    float al = fade * (0.35f + 0.65f * k);
                    body.Set(m, pos, wd, Fx.Hdr(col, al));
                    core.Set(m, pos, wd * coreK, Fx.Hdr(coreCol, al * coreA));
                    m++;
                    if (d <= 0) break;
                }
                body.count = core.count = m;
                body.SetVerticesDirty(); core.SetVerticesDirty();
            };
        }

        // ------------------------------------------------------------------ impact: painted plate and glints

        /// <summary>
        /// The painted -fx clock plate slammed over the board, turning to a stop. Does nothing with no plate. Drawn as a grid
        /// mesh with a radial alpha mask so the middle stays see through: plateCentreAlpha at the centre rising to
        /// plateMidAlpha at plateMid of the half width (the gems under it keep their colour), back to plateAlpha on the
        /// painted ring by plateRing, and fading out over plateFade past plateOuter (the art background over the card row).
        /// Alpha blended: drawn additive, the bright ring band added onto the gems under it and blew them out to white.
        /// </summary>
        public static void Plate(CineShot s)
        {
            var sp = s.art != null ? s.art.fx : null;
            if (sp == null) return;
            var u = Tuning<FrenzyTuning>.I;
            float w = u.plateWidth, hgt = w * sp.rect.height / Mathf.Max(1, sp.rect.width);
            var at = u.Board + u.plateOffset;
            float slam = u.plateSlam, spin = u.plateSpin, slamT = Mathf.Max(0.01f, u.plateSlamTime);
            float life = s.full ? u.plateLifeFull : u.plateLifeFast;
            float aC = u.plateCentreAlpha, aM = u.plateMidAlpha, aR = u.plateAlpha;
            float rM = Mathf.Max(0.01f, u.plateMid), rR = Mathf.Max(rM + 0.01f, u.plateRing), rO = Mathf.Max(rR, u.plateOuter), rF = Mathf.Max(0.01f, u.plateFade);
            // not owned: in fast mode the shot is cut 0.45 s after the hit and the plate should finish its own fade
            var g = s.S.Group(FxLayer.Impact, Vector2.zero, life, null, 0, true);
            Anchor(g.rt);
            var go = new GameObject("plate", typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(g.rt, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = at; rt.sizeDelta = new Vector2(w, hgt);
            var pl = go.AddComponent<PlateGfx>();
            pl.raycastTarget = false; pl.material = FxMat.Alpha(u.plateBright); pl.sp = sp;
            pl.centre = -u.plateOffset;   // the mask centres on the board, where the painted ring is
            pl.radius = w * 0.5f;
            pl.mask = r =>
            {
                if (r <= rM) return Mathf.Lerp(aC, aM, Ease.InOutSine(r / rM));
                if (r <= rR) return Mathf.Lerp(aM, aR, Ease.InOutSine((r - rM) / (rR - rM)));
                if (r <= rO) return aR;
                return aR * (1 - Mathf.Clamp01((r - rO) / rF));
            };
            pl.color = new Color(1, 1, 1, 0);
            bool calm = s.Calm;
            g.tick = (it, p) =>
            {
                float k = calm ? 1 : Ease.OutCubic(it.age / slamT);
                rt.localScale = Vector3.one * Mathf.Lerp(slam, 1f, k);
                rt.localRotation = Quaternion.Euler(0, 0, spin * (1 - k));
                float a = Ease.Win(it.age, 0, calm ? 0.15f : 0.04f) * (1 - Ease.InQuad(Ease.Win(p, 0.45f, 1)));
                pl.color = new Color(1, 1, 1, a);
            };
        }

        /// <summary>Glints that hang still over the board for a moment, as time does, then fall: one system. With Reduced
        /// motion they only fade where they hang. Real time, and they outlive the shot.</summary>
        public static void Glints(CineShot s)
        {
            var u = Tuning<FrenzyTuning>.I;
            var b = KindsBKit.Burst(u.hangGlints); b.box = new Vector2(u.rimHalf, u.RimTall) * 1.8f; b.speedMin = b.speedMax = 0; b.shrink = false;
            var ps = Fx.Emit(FxLayer.Impact, u.Board, s.Ruled(b));
            if (ps == null || s.Calm) return;
            // the fall starts a set time in, so it is a curve over each glint's life, which is the same for all of them
            float q = Mathf.Clamp(u.hangTime / Mathf.Max(0.05f, b.lifeMax), 0.02f, 0.9f);
            var none = AnimationCurve.Constant(0, 1, 0);
            var f = ps.forceOverLifetime; f.space = ParticleSystemSimulationSpace.Local;
            f.x = new ParticleSystem.MinMaxCurve(1, none); f.z = new ParticleSystem.MinMaxCurve(1, none);
            f.y = new ParticleSystem.MinMaxCurve(u.hangFall, new AnimationCurve(new Keyframe(0, 0, 0, 0), new Keyframe(q, 0, 0, 0), new Keyframe(q + 0.01f, -1, 0, 0), new Keyframe(1, -1, 0, 0)));
            f.enabled = true;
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
            readonly FxItem item; readonly bool calm; ParticleSystem trail; Vector2 headAt; float movedAt;
            readonly Image[] track = new Image[5], glow = new Image[5], lit = new Image[5], halo, ticks; readonly bool[] tickOn;
            readonly Image head, headGlow;
            float top, last = -1, flareAt, fakeLeft;
            public bool ending; float endAge;
            public bool Alive => item != null && item.Alive;

            public Rim(HeroesFx fx, int slot, bool preview)
            {
                this.fx = fx; game = fx.G; this.slot = slot; this.preview = preview;
                var u = Tuning<FrenzyTuning>.I; var S = FxStage.I;
                fakeLeft = u.rimPreviewRush; calm = S.feel != null && S.feel.reducedMotion; headAt = u.Board + new Vector2(0, u.RimTall);
                item = S.Group(FxLayer.BoardFx, Vector2.zero, 1e6f, null, 0, true);
                Anchor(item.rt);
                // back to front: dark track, soft glow strip, (optional glow dots), lit line, hour marks, head
                for (int i = 0; i < 5; i++) { track[i] = Part(item.rt, null, Vector2.zero, Vector2.zero, u.rimTrackColour, null); track[i].rectTransform.pivot = new Vector2(0, 0.5f); }
                for (int i = 0; i < 5; i++)
                {
                    glow[i] = Part(item.rt, null, Vector2.zero, Vector2.zero, Fx.Hdr(u.sunGold, 0), FxMat.Add(1f));
                    glow[i].sprite = ProfileSprite(); glow[i].rectTransform.pivot = new Vector2(0, 0.5f);
                }
                halo = new Image[u.rimHaloAlpha > 0 ? Mathf.Max(4, u.rimHaloDots) : 0];
                for (int i = 0; i < halo.Length; i++) halo[i] = Part(item.rt, FxShape.Glow, Vector2.zero, Vector2.one * u.rimHaloSize, Fx.Hdr(u.sunGold, 0), FxMat.Add(1f));
                // the lit line is alpha blended at a brightness near 1, so #FFC23A and #FF6A3D land as themselves
                for (int i = 0; i < 5; i++) { lit[i] = Part(item.rt, null, Vector2.zero, Vector2.zero, Fx.Hdr(u.sunGold, 0), FxMat.Alpha(u.rimBright)); lit[i].rectTransform.pivot = new Vector2(0, 0.5f); }
                ticks = new Image[Mathf.Max(1, u.rimTicks)]; tickOn = new bool[ticks.Length];
                for (int i = 0; i < ticks.Length; i++) { ticks[i] = Part(item.rt, FxShape.Star, Vector2.zero, Vector2.zero, Fx.Hdr(u.softGold, 0), FxMat.Add(2f)); tickOn[i] = true; }
                headGlow = Part(item.rt, FxShape.Glow, Vector2.zero, Vector2.one * u.rimHeadSize * 1.8f, Fx.Hdr(u.amber, 0), FxMat.Add(1.8f));
                head = Part(item.rt, FxShape.Star, Vector2.zero, Vector2.one * u.rimHeadSize, Fx.Hdr(u.softGold, 0), FxMat.Add(2.4f));
                // one glint trail at the leading end. It lives under the rim, so it goes when the rim does; none with Reduced motion
                if (!calm)
                {
                    var b = HeroBand.Recipe(u.rimTrail); b.trail = true; b.real = true; b.start = 0; b.duration = 0;
                    trail = Fx.Emit(FxLayer.BoardFx, headAt, b);
                    if (trail != null) { trail.transform.SetParent(item.rt, false); Fx.Follow(trail, () => headAt); Feed(false); }
                }
                item.tick = (it, p) => Tick(it);
                item.done = _ => current = current == this ? null : current;
            }

            void Feed(bool on) { if (trail == null) return; var em = trail.emission; if (em.enabled != on) em.enabled = on; }

            public void Flare() { flareAt = item.age; var g = fx.G; if (g != null) top = Mathf.Max(top, (float)g.rush); }

            public void Kill()
            {
                if (trail != null) Object.Destroy(trail.gameObject);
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
                float left = Left(FxClock.RealDt), age0 = it.age;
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
                    else if (!preview && game.forge) End(u);   // a forge Rush took over: its own rim (ForgeSig) carries the countdown now
                    if (Mathf.Abs(left - last) > 1e-4f) movedAt = age0;   // the clock is running, not held by a cascade
                    last = left;
                }
                float age = it.age;
                float f = ending ? 1 : Mathf.Clamp01(left / Mathf.Max(0.01f, top));
                float draw = Ease.OutCubic(age / Mathf.Max(0.01f, u.rimDrawIn));
                float litF = Mathf.Min(f, draw);
                float flare = calm ? 0 : 1 - Ease.OutCubic((age - flareAt) / Mathf.Max(0.01f, u.rimFlareTime));
                // the warning switches hard at rimWarnAt: the whole edge goes coral at full alpha and the line width pulses
                // rimWarnHz times per Rush second (driven by the countdown, so it holds while a cascade holds the rules)
                bool warn = !ending && left < u.rimWarnAt;
                float phase = (warn ? left * 2 : left) % 1f;
                float tick = calm ? 0 : Mathf.Pow(phase, 4);
                float pulse = warn && !calm ? 0.5f + 0.5f * Mathf.Cos(2 * Mathf.PI * u.rimWarnHz * (u.rimWarnAt - left)) : 0;
                Color col = warn ? u.rimWarnColour : u.sunGold;
                Color trackCol = warn ? u.rimWarnTrack : u.rimTrackColour;
                float alpha = warn ? 1 : Mathf.Clamp01(0.75f + u.rimPulse * tick + 0.25f * flare);
                float half = u.rimHalf, tall = u.RimTall / half;
                float thick = warn ? Mathf.Lerp(u.rimWarnWidth.x, u.rimWarnWidth.y, pulse) : u.rimLine * (1 + 0.8f * flare + 0.3f * tick);
                if (ending)
                {
                    endAge += FxClock.RealDt;
                    float k = Mathf.Clamp01(endAge / Mathf.Max(0.01f, u.endLife));
                    if (!calm) half *= 1 + u.endGrow * Ease.OutCubic(k);
                    col = u.sunGold;
                    alpha = 1 - Ease.InQuad(k);
                    thick = u.rimLine * (calm ? 1 : 1.8f - 0.8f * k);
                    if (k >= 1) { Kill(); return; }
                }
                // the glow is wider than the line by rimGlowWidth, so its soft edges show past the opaque line
                float gw = thick + u.rimGlowWidth;
                float glowA = Mathf.Clamp01(u.rimGlowAlpha * (1 + 0.5f * flare)) * (ending ? alpha : 1);
                var c = u.Board;
                float P = 8 * half;
                // the five straight runs clockwise from twelve: top right half, right, bottom, left, top left half
                for (int i = 0; i < 5; i++)
                {
                    float u0 = Run0(i), u1 = Run1(i);
                    var a = Perim(c, half, tall, u0, out var dir); float run = P * (dir.y != 0 ? tall : 1);   // px for the whole way round at this side's pace
                    float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    var rot = Quaternion.Euler(0, 0, ang);
                    var tr = track[i].rectTransform;
                    tr.anchoredPosition = a - dir * u.rimTrack * 0.5f; tr.localRotation = rot;
                    tr.sizeDelta = new Vector2((u1 - u0) * run + u.rimTrack, u.rimTrack);
                    var tc = trackCol; tc.a *= ending ? alpha : Mathf.Clamp01(draw * 2); track[i].color = tc;
                    float len = Mathf.Clamp(litF, u0, u1) - u0;
                    // the glow follows the lit part; in the warning it runs round the whole edge, pulsing with the line
                    float glen = warn ? u1 - u0 : len;
                    float ga = warn ? Mathf.Max(len > 0 ? glowA : 0, u.rimGlowAlpha * (0.5f + 0.5f * pulse)) : glowA;
                    var gr = glow[i].rectTransform;
                    gr.anchoredPosition = a - dir * gw * 0.5f; gr.localRotation = rot;
                    gr.sizeDelta = new Vector2(glen > 0 ? glen * run + gw : 0, gw);
                    glow[i].color = Fx.Hdr(col, glen > 0 ? ga : 0);
                    var lr = lit[i].rectTransform;
                    lr.anchoredPosition = a - dir * thick * 0.5f; lr.localRotation = rot;
                    lr.sizeDelta = new Vector2(len > 0 ? len * run + thick : 0, thick);
                    lit[i].color = Fx.Hdr(col, len > 0 ? alpha : 0);
                }
                for (int i = 0; i < halo.Length; i++)
                {
                    float uu = (i + 0.5f) / halo.Length;
                    halo[i].rectTransform.anchoredPosition = Perim(c, half, tall, uu, out _);
                    halo[i].color = Fx.Hdr(col, uu < litF ? u.rimHaloAlpha * alpha * (1 + flare) : 0);
                }
                for (int i = 0; i < ticks.Length; i++)
                {
                    float uu = (float)i / ticks.Length;
                    var pos = Perim(c, half, tall, uu, out _);
                    bool on = uu < litF || ending;
                    if (tickOn[i] && !on && !calm && age > u.rimDrawIn && !ending)
                    {
                        // the hour mark goes out with a small pop: the clock ticking off
                        Fx.Glow(FxLayer.BoardFx, pos, col, u.rimTickSize * 2.4f, 0.3f, 1f);
                        Fx.Ring(FxLayer.BoardFx, pos, col, 8, u.rimTickSize, 0.3f, 1f);
                    }
                    tickOn[i] = on;
                    var tr = ticks[i].rectTransform; tr.anchoredPosition = pos;
                    tr.sizeDelta = Vector2.one * (on ? u.rimTickSize * (1 + 0.3f * tick + 0.5f * flare) : u.rimTickOffSize);
                    tr.localRotation = Quaternion.Euler(0, 0, on ? 45 * tick : 45);
                    ticks[i].color = on ? Fx.Hdr(Color.Lerp(u.softGold, col, 0.5f), alpha) : Fx.Hdr(warn ? col : u.amber, warn ? 0.7f : 0.45f);
                }
                bool showHead = !calm && !ending && litF > 0 && draw >= 1;
                var hp = headAt = Perim(c, half, tall, litF, out _);
                Feed(showHead && age - movedAt < 0.1f);
                head.rectTransform.anchoredPosition = headGlow.rectTransform.anchoredPosition = hp;
                head.rectTransform.localRotation = Quaternion.Euler(0, 0, -age * 90);
                head.rectTransform.sizeDelta = Vector2.one * u.rimHeadSize * (1 + 0.25f * tick);
                head.color = Fx.Hdr(Color.Lerp(u.softGold, col, 0.3f), showHead ? 1 : 0);
                headGlow.color = Fx.Hdr(warn ? col : u.amber, showHead ? 0.7f + 0.3f * tick : 0);
            }

            void End(FrenzyTuning u)
            {
                ending = true; endAge = 0;
                var c = u.Board;
                // the end beat: the whole rim flares gold, opens out and fades; a gold ring and a soft glow leave the
                // board; each corner throws a fan of gold rays and a few glints, and her card gets a gold frame
                if (!calm) Fx.Ring(FxLayer.BoardFx, c, Fx.Hdr(u.sunGold, u.endRingAlpha), u.endRingFrom, u.endRingTo, 0.45f, u.endRingBright, true);
                Fx.Glow(FxLayer.BoardFx, c, Fx.Hdr(u.amber, 0.35f), u.endGlowSize, 0.35f, 1f, 0, 0.1f);
                var h = new Vector2(u.rimHalf, u.RimTall);
                if (!calm) foreach (var d in new[] { new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, -1), new Vector2(-1, 1) })
                {
                    var gl = Fx.Glints(u.softGold, u.sunGold); gl.count = 6; gl.intensity = 1.8f;
                    Fx.Emit(FxLayer.BoardFx, c + d * h, gl);
                    CornerRays(u, c + d * h, d);
                }
                if (!preview && KindsBKit.Standing(game, slot)) KindsBKit.CardFrame(slot, u.sunGold, 0.4f, u.endRayBright, 8);
                if (trail != null)
                {
                    // the last glints finish their fall after the rim is gone; Kill must not cut them
                    trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    trail.transform.SetParent(FxStage.I.Layer(FxLayer.BoardFx), true);
                    Object.Destroy(trail.gameObject, u.rimTrail.life.y + 0.2f);
                    trail = null;
                }
            }
        }

        /// <summary>
        /// A fan of gold rays from one board corner, outward. The fan leans toward the vertical (endRayLean), since the
        /// board reaches almost to the screen sides and a straight diagonal would leave the frame. Full length by
        /// endRayGrow (0.07 s), then a fade.
        /// </summary>
        static void CornerRays(FrenzyTuning u, Vector2 at, Vector2 d)
        {
            var S = FxStage.I; if (S == null) return;
            int per = Mathf.Max(1, u.endRays / 4);
            float baseAng = Mathf.Atan2(d.y, d.x * u.endRayLean) * Mathf.Rad2Deg;
            float len = u.endRayLength, w = u.endRayWidth, growT = Mathf.Max(0.01f, u.endRayGrow), spread = u.endRaySpread, alpha = u.endRayAlpha;
            for (int j = 0; j < per; j++)
            {
                float ang = baseAng + (per == 1 ? 0 : -spread * 0.5f + spread * j / (per - 1));
                float l = len * (j == per / 2 ? 1f : 0.85f);
                // sun gold to amber across the fan, alpha blended at endRayAlpha: thin additive spikes read as sparkles
                Color rc = Color.Lerp(u.sunGold, u.sunAmber, per == 1 ? 0 : (float)j / (per - 1));
                S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Wedge), at, new Vector2(0, w), Fx.Hdr(rc, 0), FxMat.Alpha(u.endRayBright), u.endRayLife, (it, p) =>
                {
                    it.rt.pivot = new Vector2(0, 0.5f);
                    it.rt.anchoredPosition = at;
                    it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                    float grow = Ease.OutCubic(Mathf.Clamp01(it.age / growT));
                    it.rt.sizeDelta = new Vector2(l * grow, w * (1 - 0.4f * p));
                    it.img.color = Fx.Hdr(rc, alpha * (1 - Ease.InQuad(Ease.Win(p, 0.4f, 1))));
                }, 0, true);
            }
        }

        // ------------------------------------------------------------------ private mesh helpers (no kit primitive for these)

        /// <summary>
        /// A continuous ribbon strip in the parent's play px: two vertices per sample, offset along the normal taken from
        /// the neighbouring samples, so the edge is one smooth line. Vertex colours carry the alpha; the profile texture runs
        /// across the width for soft edges.
        /// </summary>
        sealed class Strip : MaskableGraphic
        {
            [System.NonSerialized] public Vector2[] pos; [System.NonSerialized] public float[] wid; [System.NonSerialized] public Color[] col;
            [System.NonSerialized] public int count;
            public override Texture mainTexture => ProfileTex();
            public void Set(int i, Vector2 p, float w, Color c) { pos[i] = p; wid[i] = w; col[i] = c; }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (pos == null || count < 2) return;
                for (int i = 0; i < count; i++)
                {
                    Vector2 a = pos[Mathf.Max(0, i - 1)], b = pos[Mathf.Min(count - 1, i + 1)];
                    var t = b - a;
                    if (t.sqrMagnitude < 1e-6f) t = i > 0 ? pos[i] - pos[i - 1] : Vector2.right;
                    if (t.sqrMagnitude < 1e-6f) t = Vector2.right;
                    t.Normalize();
                    var n = new Vector2(-t.y, t.x) * (wid[i] * 0.5f);
                    float uu = (float)i / (count - 1);
                    Color32 c = col[i];
                    vh.AddVert(pos[i] - n, c, new Vector4(uu, 0, 0, 0));
                    vh.AddVert(pos[i] + n, c, new Vector4(uu, 1, 0, 0));
                    if (i > 0) { int k = i * 2; vh.AddTriangle(k - 2, k - 1, k + 1); vh.AddTriangle(k - 2, k + 1, k); }
                }
            }
        }

        static Strip NewStrip(RectTransform parent, Material mat, int cap)
        {
            var go = new GameObject("strip", typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero; rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(1080, 2400);   // the play area, so nothing culls it; vertices are play px from its corner
            var st = go.AddComponent<Strip>();
            st.raycastTarget = false; st.material = mat;
            st.pos = new Vector2[cap]; st.wid = new float[cap]; st.col = new Color[cap]; st.count = 0;
            return st;
        }

        /// <summary>The painted plate as a grid mesh whose vertex alpha follows a radial mask (see <see cref="Plate"/>).</summary>
        sealed class PlateGfx : MaskableGraphic
        {
            const int N = 24;
            [System.NonSerialized] public Sprite sp; [System.NonSerialized] public Vector2 centre; [System.NonSerialized] public float radius = 1;
            [System.NonSerialized] public System.Func<float, float> mask;
            public override Texture mainTexture => sp != null ? sp.texture : s_WhiteTexture;

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (sp == null || mask == null) return;
                // the sprite's outer UV rect (what Image uses), not its mesh bounds, so a tight mesh does not stretch the art
                var o = DataUtility.GetOuterUV(sp); Vector2 lo = new Vector2(o.x, o.y), hi = new Vector2(o.z, o.w);
                var r = rectTransform.rect; var tint = color;
                for (int y = 0; y <= N; y++)
                    for (int x = 0; x <= N; x++)
                    {
                        float fx = (float)x / N, fy = (float)y / N;
                        var pos = new Vector2(Mathf.Lerp(r.xMin, r.xMax, fx), Mathf.Lerp(r.yMin, r.yMax, fy));
                        var uv = new Vector2(Mathf.Lerp(lo.x, hi.x, fx), Mathf.Lerp(lo.y, hi.y, fy));
                        var c = tint; c.a *= Mathf.Clamp01(mask(Vector2.Distance(pos, centre) / Mathf.Max(1, radius)));
                        vh.AddVert(pos, c, new Vector4(uv.x, uv.y, 0, 0));
                    }
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        int i = y * (N + 1) + x;
                        vh.AddTriangle(i, i + N + 1, i + N + 2); vh.AddTriangle(i, i + N + 2, i + 1);
                    }
            }
        }

        static Texture2D profileTex; static Sprite profileSprite;

        /// <summary>A soft band across the height: full in the middle 40%, smooth falloff to clear at both edges.</summary>
        static Texture2D ProfileTex()
        {
            if (profileTex != null) return profileTex;
            const int H = 64;
            profileTex = new Texture2D(4, H, TextureFormat.RGBA32, false) { name = "frenzy_profile", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[4 * H];
            for (int y = 0; y < H; y++)
            {
                float v = Mathf.Abs((y + 0.5f) / H * 2 - 1);
                byte a = (byte)Mathf.RoundToInt(255 * Mathf.SmoothStep(1, 0, Mathf.Clamp01((v - 0.4f) / 0.6f)));
                for (int x = 0; x < 4; x++) px[y * 4 + x] = new Color32(255, 255, 255, a);
            }
            profileTex.SetPixels32(px); profileTex.Apply(false, true);
            return profileTex;
        }

        static Sprite ProfileSprite()
        {
            if (profileSprite != null) return profileSprite;
            var t = ProfileTex();
            profileSprite = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            return profileSprite;
        }

        // ------------------------------------------------------------------ geometry

        // fractions of the rim where each straight run starts and ends (clockwise from twelve, a square of side 2h)
        static float Run0(int i) => i == 0 ? 0 : (1 + 2 * (i - 1)) / 8f;
        static float Run1(int i) => i == 4 ? 1 : (1 + 2 * i) / 8f;

        /// <summary>A point on the rim at fraction <paramref name="t"/> clockwise from twelve, and the way round there. Each side is as long in time as on a square; <paramref name="tall"/> stretches it up and down for a board of another height.</summary>
        static Vector2 Perim(Vector2 c, float h, float tall, float t, out Vector2 dir) { var p = Perim(h, t, out dir); return c + new Vector2(p.x, p.y * tall); }
        static Vector2 Perim(float h, float t, out Vector2 dir)
        {
            t -= Mathf.Floor(t);
            float d = t * 8 * h;
            if (d < h) { dir = Vector2.right; return new Vector2(d, h); }
            d -= h;
            if (d < 2 * h) { dir = Vector2.down; return new Vector2(h, h - d); }
            d -= 2 * h;
            if (d < 2 * h) { dir = Vector2.left; return new Vector2(h - d, -h); }
            d -= 2 * h;
            if (d < 2 * h) { dir = Vector2.up; return new Vector2(-h, -h + d); }
            d -= 2 * h;
            dir = Vector2.right; return new Vector2(-h + d, h);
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
