using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Garro Sunhammer's signature payoff for Sunforge (forge), part 10. Built from code shapes so it stands on its own;
    /// a painted -fx plate is an extra layer when the hero has one.
    /// Strike: the sun-disc hammer lands on the middle of the board frame's bottom edge. A white-gold to gold clang and
    /// star sit on the strike, a shock dome (the upper half of a ring, white-gold at its leading edge, gold and forge
    /// orange behind) opens over the board, and sun rays fan up from the strike, cut at the board edge. Nothing goes below
    /// the frame, where the card names are.
    /// Rush: the board frame becomes a bar of hot metal. The heat runs from the strike round both sides to the top, each
    /// stretch flashing white-gold as the heat reaches it and settling to gold, then cooling to orange as Rush runs down
    /// and to a flickering deep red in its last seconds. The bar throws small sparks, every match throws forge sparks from
    /// the cells it cleared and makes the whole rim flare, and when Rush ends the rim is quenched in a puff of steam.
    /// Every big shape is alpha blended at a brightness near 1 so gold stays gold; only the small sparks are additive.
    /// The dome, the bar and the plate are private mesh graphics, since the kit has no arc, strip or masked sprite.
    /// </summary>
    public static class ForgeSig
    {
        // ------------------------------------------------------------------ colour

        /// <summary>The heat ramp: 0 dull iron red, 0.3 deep red, 0.55 orange, 0.8 sun gold, 1 white-gold.</summary>
        public static Color Heat(ForgeTuning u, float h)
        {
            h = Mathf.Clamp01(h);
            if (h < 0.3f) return Color.Lerp(u.heatDark, u.heatRed, h / 0.3f);
            if (h < 0.55f) return Color.Lerp(u.heatRed, u.heatOrange, (h - 0.3f) / 0.25f);
            if (h < 0.8f) return Color.Lerp(u.heatOrange, u.heatGold, (h - 0.55f) / 0.25f);
            return Color.Lerp(u.heatGold, u.heatWhite, (h - 0.8f) / 0.2f);
        }

        // ------------------------------------------------------------------ the strike

        /// <summary>
        /// The clang at the strike point: a soft white-gold glow cooling to gold and a gold star, both alpha blended so the
        /// colour holds. Real time, so it is the same in fast and full mode.
        /// </summary>
        public static void Clang(CineShot s, Vector2 at)
        {
            var u = Tuning<ForgeTuning>.I;
            float size = u.strikeGlowSize, star = u.strikeStarSize, a0 = u.strikeGlowAlpha, life = u.strikeLife;
            at += new Vector2(0, u.strikeLift);
            Color wg = u.heatWhite, gold = u.heatGold, orange = u.heatOrange;
            s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), at, Vector2.one * size, Fx.Hdr(wg, 0), FxMat.Alpha(1f), life * 1.6f, (it, p) =>
            {
                float k = Ease.Bump(p, 0.1f);
                // squashed to half height, so its soft lower edge ends above the card names
                it.rt.sizeDelta = new Vector2(size, size * 0.5f) * (0.7f + 0.5f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(Color.Lerp(wg, orange, Ease.OutCubic(p)), a0 * k);
            }, 0, true);
            s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Star), at, Vector2.zero, Fx.Hdr(gold, 0), FxMat.Alpha(1f), life, (it, p) =>
            {
                it.rt.sizeDelta = new Vector2(star * 1.5f, star) * (0.4f + 0.6f * Ease.OutBack(Ease.Win(p, 0, 0.25f)));
                it.rt.localRotation = Quaternion.Euler(0, 0, 20 * p);
                it.img.color = Fx.Hdr(Color.Lerp(wg, gold, p), 1 - Ease.InQuad(Ease.Win(p, 0.35f, 1)));
            }, 0, true);
        }

        /// <summary>
        /// The shock dome and the sun rays from the strike point <paramref name="at"/>. The dome is the upper half of a ring:
        /// a thick band, white-gold at the leading edge running back through gold to orange, feathered on both sides and
        /// at its two ends on the frame line. Real time.
        /// </summary>
        public static void Dome(CineShot s, Vector2 at)
        {
            var u = Tuning<ForgeTuning>.I; var S = s.S;
            float r0 = u.domeFrom, r1 = u.domeTo, life = Mathf.Max(0.05f, u.domeLife), asp = u.domeAspect, a0 = u.domeAlpha, hot = u.domeHot;
            Vector2 th = u.domeThick;
            var g = S.Group(FxLayer.Impact, Vector2.zero, life, null, 0, true);
            Anchor(g.rt);
            var arc = NewGfx<ArcGfx>(g.rt, FxMat.Alpha(1f));
            arc.centre = at; arc.aspect = asp; arc.hot = hot;
            arc.cIn = u.heatOrange; arc.cMid = u.heatGold; arc.cHot = u.heatWhite;
            g.tick = (it, p) =>
            {
                float k = Ease.OutCubic(p);
                arc.radius = Mathf.Lerp(r0, r1, k);
                arc.thick = Mathf.Lerp(th.x, th.y, k);
                arc.alpha = a0 * (1 - Ease.InQuad(Ease.Win(p, 0.35f, 1)));
                arc.SetVerticesDirty();
            };

            // sun rays fanning up from the strike, each cut where it would leave the board, gold and amber in turn
            int n = Mathf.Max(1, u.domeRays);
            float w = u.domeRayWidth, len = u.domeRayLength, grow = Mathf.Max(0.01f, u.domeRayGrow), alpha = u.domeRayAlpha, top = u.domeRayTop;
            float halfW = u.rimHalf - 20;
            for (int i = 0; i < n; i++)
            {
                float ang = 12 + (180 - 24) * (n == 1 ? 0.5f : (float)i / (n - 1)) + Fx.Rand(-3, 3);
                float rad = ang * Mathf.Deg2Rad, sin = Mathf.Sin(rad), cos = Mathf.Abs(Mathf.Cos(rad));
                float lim = len * (i % 2 == 0 ? 1f : 0.78f);
                if (sin > 0.01f) lim = Mathf.Min(lim, (top - at.y) / sin);
                if (cos > 0.01f) lim = Mathf.Min(lim, halfW / cos);
                Color col = i % 2 == 0 ? u.heatGold : u.amber;
                float l = lim;
                S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Wedge), at, new Vector2(0, w), Fx.Hdr(col, 0), FxMat.Alpha(1f), u.domeRayLife, (it, p) =>
                {
                    it.rt.pivot = new Vector2(0, 0.5f);
                    it.rt.anchoredPosition = at;
                    it.rt.localRotation = Quaternion.Euler(0, 0, ang);
                    it.rt.sizeDelta = new Vector2(l * Ease.OutCubic(it.age / grow), w * (1 - 0.4f * p));
                    it.img.color = Fx.Hdr(col, alpha * (1 - Ease.InQuad(Ease.Win(p, 0.4f, 1))));
                }, 0, true);
            }
        }

        /// <summary>
        /// The painted -fx plate stamped over the board at the strike, feathered to a soft circle so no rectangle edge
        /// shows, alpha blended. Does nothing with no plate (Garro has none today).
        /// </summary>
        public static void Plate(CineShot s)
        {
            var sp = s.art != null ? s.art.fx : null;
            if (sp == null) return;
            var u = Tuning<ForgeTuning>.I;
            float w = u.plateWidth, hgt = w * sp.rect.height / Mathf.Max(1, sp.rect.width);
            var at = u.boardCentre;
            float feather = Mathf.Clamp(u.plateFeather, 0.05f, 0.95f), peak = u.plateAlpha, slam = u.plateSlam;
            var g = s.S.Group(FxLayer.Impact, Vector2.zero, u.plateLife, null, 0, true);
            Anchor(g.rt);
            var go = new GameObject("plate", typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(g.rt, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = at; rt.sizeDelta = new Vector2(w, hgt);
            var pl = go.AddComponent<PlateGfx>();
            pl.raycastTarget = false; pl.material = FxMat.Alpha(1f); pl.sp = sp;
            pl.radius = Mathf.Min(w, hgt) * 0.5f;
            pl.mask = r => r <= feather ? 1 : 1 - Ease.InOutSine((r - feather) / (1 - feather));
            pl.color = new Color(1, 1, 1, 0);
            g.tick = (it, p) =>
            {
                rt.localScale = Vector3.one * Mathf.Lerp(slam, 1f, Ease.OutCubic(it.age / 0.1f));
                pl.color = new Color(1, 1, 1, peak * Ease.Win(it.age, 0, 0.04f) * (1 - Ease.InQuad(Ease.Win(p, 0.4f, 1))));
            };
        }

        /// <summary>Forge sparks: a gold to orange burst at brightness near 1 (the kit's default 3 burns them white).</summary>
        public static FxBurst Sparks(ForgeTuning u, Color a, Color b)
        {
            var sp = Fx.Sparks(a, b); sp.intensity = u.sparkBright; return sp;
        }

        // ------------------------------------------------------------------ the hot metal rim

        static Rim current;

        /// <summary>
        /// True while the forge rim is on the board. Hook wanted in HeroesGame.Hud (track J3): hide the plain rush frame
        /// (hRushF) while this is true; the bar is wide enough to cover it, but its pulse can show at the corners.
        /// </summary>
        public static bool RimShowing => current != null && current.Alive;

        /// <summary>
        /// Starts the hot metal rim, or reheats the one already running (a second cast). It follows fx.G.rush and fx.G.forge
        /// on its own and is not tied to the cutscene, which ends long before Rush does. A preview runs a fake countdown.
        /// </summary>
        public static void StartRim(HeroesFx fx, int slot, bool preview)
        {
            if (fx == null || fx.G == null || FxStage.I == null) return;
            if (current != null && current.Alive && current.game == fx.G && !current.ending && current.preview == preview) { current.Reheat(); return; }
            if (current != null) current.Kill();
            current = new Rim(fx, slot, preview);
        }

        sealed class Rim
        {
            readonly HeroesFx fx; public readonly Game game; readonly int slot; public readonly bool preview;
            readonly FxItem item;
            readonly EdgeStrip[] glow = new EdgeStrip[4], body = new EdgeStrip[4], core = new EdgeStrip[4];
            float top, last = -1, fakeLeft, runAt, flareAt = -9, sparkAcc;
            public bool ending; float endAge;
            int[] prevGems; Res lastRes; int lastChain;
            public bool Alive => item != null && item.Alive;

            // the four edges clockwise from the top left: start corner and outward normal, in units of the half side
            static readonly Vector2[] EdgeA = { new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, -1) };
            static readonly Vector2[] EdgeB = { new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, -1), new Vector2(-1, 1) };
            static readonly Vector2[] EdgeN = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };

            public Rim(HeroesFx fx, int slot, bool preview)
            {
                this.fx = fx; game = fx.G; this.slot = slot; this.preview = preview;
                var u = Tuning<ForgeTuning>.I; var S = FxStage.I;
                fakeLeft = u.rimPreviewRush;
                item = S.Group(FxLayer.BoardFx, Vector2.zero, 1e6f, null, 0, true);
                Anchor(item.rt);
                int n = Mathf.Max(4, u.rimSamples);
                // back to front: soft glow, the bar, its hot core
                for (int i = 0; i < 4; i++) glow[i] = NewStrip(item.rt, FxMat.Alpha(1f), n);
                for (int i = 0; i < 4; i++) body[i] = NewStrip(item.rt, FxMat.Alpha(1f), n);
                for (int i = 0; i < 4; i++) core[i] = NewStrip(item.rt, FxMat.Alpha(1f), n);
                prevGems = game.gems != null ? (int[])game.gems.Clone() : null;
                item.tick = (it, p) => Tick(it);
                item.done = _ => current = current == this ? null : current;
            }

            public void Reheat() { runAt = item.age; flareAt = item.age; var g = fx.G; if (g != null) top = Mathf.Max(top, (float)g.rush); }

            public void Kill()
            {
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
                var u = Tuning<ForgeTuning>.I;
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
                        if (last > 0.25f) { Kill(); return; }
                        End(u);
                    }
                    else if (!preview && !game.forge) End(u);   // a plain Rush (Quickstep) took over: forge is off
                    last = left;
                    if (!ending && !preview) WatchMatches(u);
                }
                float age = it.age;
                float run = age - runAt;
                bool warn = !ending && left < u.rimWarnAt;
                // the settled heat: gold at the start, orange by the warning, then down to a flickering deep red
                float baseHeat = warn
                    ? Mathf.Lerp(u.rimWarnHeat, u.rimHeatEnd, left / Mathf.Max(0.01f, u.rimWarnAt)) + u.rimFlicker * Mathf.Sin(age * u.rimFlickerHz * 2 * Mathf.PI) * Mathf.Sin(age * u.rimFlickerHz * 1.3f * 2 * Mathf.PI)
                    : Mathf.Lerp(u.rimHeatEnd, u.rimHeatStart, Mathf.InverseLerp(u.rimWarnAt, top, left));
                float flare = u.rimMatchFlare * (1 - Ease.OutCubic((age - flareAt) / Mathf.Max(0.01f, u.rimFlareTime)));
                if (age - flareAt < 0) flare = 0;
                float fade = 1, cool = 0;
                if (ending)
                {
                    endAge += FxClock.RealDt;
                    float k = Mathf.Clamp01(endAge / Mathf.Max(0.01f, u.endLife));
                    cool = Ease.OutCubic(k); fade = 1 - Ease.InQuad(k);
                    if (k >= 1) { Kill(); return; }
                }
                float runT = Mathf.Max(0.01f, u.rimRunTime), flashT = Mathf.Max(0.01f, u.rimFlashTime);
                float head = 0.5f * Mathf.Clamp01(run / runT);
                float h = u.rimHalf; var c = u.boardCentre; int n = Mathf.Max(4, u.rimSamples);
                float bar = u.rimBar, coreW = u.rimCore, gw = u.rimGlowWidth, gOut = u.rimGlowOut, glowA = u.rimGlowAlpha, coreA = u.rimCoreAlpha;
                for (int e = 0; e < 4; e++)
                {
                    Vector2 A = c + EdgeA[e] * h, B = c + EdgeB[e] * h, nrm = EdgeN[e], dir = (B - A).normalized;
                    float ext = bar * 0.5f;
                    for (int i = 0; i < n; i++)
                    {
                        float k = (float)i / (n - 1);
                        // the bar runs past each corner by half its width, so the corners close
                        var pos = Vector2.Lerp(A - dir * ext, B + dir * ext, k);
                        float kc = Mathf.Clamp01(Vector2.Dot(pos - A, dir) / (2 * h));
                        float uu = Mathf.Repeat((e == 0 ? 7 : 1 + 2 * (e - 1)) / 8f + kc / 4f, 1f);
                        float sd = Mathf.Abs(uu - 0.5f);   // 0 at the strike, 0.5 at the top middle
                        float heat; float lit;
                        // ahead of the heat: dark iron at the first cast, the settled heat on a second cast (reheat)
                        if (sd > head && runAt > 0) { heat = baseHeat + flare; lit = 1; }
                        else if (sd > head) { heat = 0; lit = Mathf.Clamp01(age / 0.1f) * 0.85f; }
                        else
                        {
                            float since = run - sd / 0.5f * runT;
                            float flash = 1 - Ease.OutCubic(Mathf.Clamp01(since / flashT));
                            float shimmer = u.rimShimmer * Mathf.Sin(uu * 8 * h * 0.045f + age * 2.3f) * Mathf.Sin(uu * 8 * h * 0.017f - age * 1.3f);
                            heat = Mathf.Lerp(baseHeat + shimmer + flare, 1f, flash);
                            lit = 1;
                        }
                        heat *= 1 - cool;
                        var col = Heat(u, heat);
                        float a = lit * fade;
                        body[e].Set(i, pos, bar, Fx.Hdr(col, a));
                        core[e].Set(i, pos, coreW, Fx.Hdr(Heat(u, heat + u.rimCoreLift), a * coreA * Mathf.Clamp01(heat * 2.5f)));
                        glow[e].Set(i, pos + nrm * gOut, gw, Fx.Hdr(col, fade * glowA * Mathf.Clamp01(heat * 1.4f)));
                    }
                    body[e].count = core[e].count = glow[e].count = n;
                    body[e].SetVerticesDirty(); core[e].SetVerticesDirty(); glow[e].SetVerticesDirty();
                }
                if (ending) return;

                // the two heat heads throw sparks while they run round
                if (run < runT)
                    for (int side = -1; side <= 1; side += 2)
                        for (int q = 0; q < u.rimHeadSparks; q++) EdgeSpark(u, c, h, 0.5f + side * head, 1f);
                // the hot bar throws a spark now and then from its lit part
                sparkAcc += FxClock.RealDt * u.rimSparkRate * (warn ? 0.5f : 1f);
                while (sparkAcc >= 1)
                {
                    sparkAcc -= 1;
                    float uu = 0.5f + Fx.Rand(-head, head);
                    EdgeSpark(u, c, h, uu, warn ? 0.55f : 0.85f);
                }
            }

            /// <summary>
            /// A match step happened when the rules' resolve chain counted up. The cells it cleared are found by comparing
            /// the board with last frame: in each column the lowest cell that changed is where the match was.
            /// Hook wanted in HeroesFx or BoardLook (tracks J1, J2): a public match callback with the cells, which would
            /// make this exact for matches whose refill happens to repeat a colour.
            /// </summary>
            void WatchMatches(ForgeTuning u)
            {
                var gems = game.gems; if (gems == null) return;
                var res = game.res;
                bool step = res != null && (res != lastRes ? res.Chain > 0 : res.Chain > lastChain);
                lastRes = res; lastChain = res != null ? res.Chain : 0;
                if (step && prevGems != null && prevGems.Length == gems.Length)
                {
                    int cols = 5, rows = gems.Length / cols, shown = 0;
                    for (int x = 0; x < cols && shown < u.matchMaxPoints; x++)
                        for (int r = rows - 1; r >= 0; r--)
                        {
                            int j = r * cols + x;
                            if (gems[j] == prevGems[j]) continue;
                            MatchSpark(u, HeroesFx.Cell(j)); shown++;
                            break;
                        }
                    if (shown > 0) flareAt = item.age;
                }
                if (prevGems == null || prevGems.Length != gems.Length) prevGems = (int[])gems.Clone();
                else System.Array.Copy(gems, prevGems, gems.Length);
            }

            void End(ForgeTuning u)
            {
                ending = true; endAge = 0;
                var c = u.boardCentre; float h = u.rimHalf;
                // the quench: steam puffs off the edge while the bar goes dark, and the corners spit a last few sparks
                int n = Mathf.Max(1, u.steamPuffs);
                for (int i = 0; i < n; i++)
                {
                    var pos = Perim(c, h, (i + Fx.Rand(0.2f, 0.8f)) / n, out var dir);
                    var st = Fx.Smoke(u.steamColour); st.count = u.steamCount; st.sizeMin = u.steamSize * 0.6f; st.sizeMax = u.steamSize; st.radius = 30; st.gravity = -260;
                    st.lifeMin = 0.5f; st.lifeMax = 0.8f;
                    Fx.Emit(FxLayer.BoardFx, pos + new Vector2(-dir.y, dir.x) * 16, st);
                }
                foreach (var d in new[] { new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, -1), new Vector2(-1, 1) })
                {
                    var sp = Sparks(u, u.heatOrange, u.heatRed); sp.count = 8; sp.speedMin = 300; sp.speedMax = 700; sp.sizeMin = 8; sp.sizeMax = 16;
                    sp.angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; sp.arc = 70; sp.lifeMin = 0.3f; sp.lifeMax = 0.5f;
                    Fx.Emit(FxLayer.BoardFx, c + d * h, sp);
                }
                if (!preview && KindsBKit.Standing(game, slot)) KindsBKit.CardFrame(slot, u.heatOrange, 0.4f, u.frameBright, 6);
            }
        }

        /// <summary>One small spark thrown off the rim at fraction <paramref name="uu"/> (clockwise from the top middle).</summary>
        static void EdgeSpark(ForgeTuning u, Vector2 c, float h, float uu, float heat)
        {
            var S = FxStage.I; if (S == null) return;
            var pos = Perim(c, h, uu, out var dir);
            var nrm = new Vector2(-dir.y, dir.x);
            if (nrm.y < -0.5f) nrm = Vector2.zero;   // the bottom edge: sparks hop up over the board, not down onto the card names
            float sp = Fx.Rand(u.rimSparkSpeed.x, u.rimSparkSpeed.y);
            var v = nrm * sp * 0.8f + Vector2.up * sp * 0.45f + dir * Fx.Rand(-0.5f, 0.5f) * sp;
            float life = Fx.Rand(u.rimSparkLife.x, u.rimSparkLife.y), grav = u.rimSparkGravity;
            var size = u.rimSparkSize * Fx.Rand(0.7f, 1.2f);
            Color hot = Heat(u, heat + 0.1f), cold = Heat(u, heat - 0.35f);
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Streak), pos, size, Fx.Hdr(hot, 0), FxMat.Add(1f), life, (it, p) =>
            {
                float t = it.age;
                var vel = v + Vector2.down * grav * t;
                it.rt.anchoredPosition = pos + v * t + 0.5f * Vector2.down * grav * t * t;
                it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
                it.rt.sizeDelta = new Vector2(size.x * (1 - 0.5f * p), size.y);
                it.img.color = Fx.Hdr(Color.Lerp(hot, cold, p), 1 - Ease.InQuad(p));
            }, 0, true);
        }

        /// <summary>Forge sparks from a matched cell: a hot glow, a gold star and a fountain of sparks.</summary>
        static void MatchSpark(ForgeTuning u, Vector2 at)
        {
            var S = FxStage.I; if (S == null) return;
            float gs = u.matchGlowSize, ga = u.matchGlowAlpha, ss = u.matchStarSize, life = Mathf.Max(0.05f, u.matchLife);
            Color gold = u.heatGold, orange = u.heatOrange;
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), at, Vector2.one * gs, Fx.Hdr(orange, 0), FxMat.Alpha(1f), life * 1.4f, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * gs * (0.7f + 0.3f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(Color.Lerp(gold, orange, p), ga * Ease.Bump(p, 0.15f));
            }, 0, true);
            float spin = Fx.Rand(-20, 20);
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Star), at, Vector2.zero, Fx.Hdr(gold, 0), FxMat.Alpha(1f), life, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * ss * (0.4f + 0.6f * Ease.OutBack(Ease.Win(p, 0, 0.3f)));
                it.rt.localRotation = Quaternion.Euler(0, 0, spin + 30 * p);
                it.img.color = Fx.Hdr(gold, 1 - Ease.InQuad(Ease.Win(p, 0.3f, 1)));
            }, 0, true);
            var b = Sparks(u, gold, orange); b.count = u.matchSparkCount; b.angle = 90; b.arc = 150;
            b.speedMin = u.matchSparkSpeed.x; b.speedMax = u.matchSparkSpeed.y; b.sizeMin = u.matchSparkSize.x; b.sizeMax = u.matchSparkSize.y;
            b.gravity = u.matchSparkGravity; b.lifeMin = 0.3f; b.lifeMax = 0.55f;
            Fx.Emit(FxLayer.BoardFx, at, b);
        }

        // ------------------------------------------------------------------ private mesh graphics (no kit primitive for these)

        /// <summary>
        /// The upper half of a ring, squashed by <see cref="aspect"/>: five rows of vertices across the band (clear inner
        /// edge, orange, gold, white-gold, clear outer edge), and the two ends feathered over 10 degrees.
        /// </summary>
        sealed class ArcGfx : MaskableGraphic
        {
            const int Seg = 72;
            [System.NonSerialized] public Vector2 centre; [System.NonSerialized] public float radius, thick, aspect = 1, alpha, hot = 0.3f;
            [System.NonSerialized] public Color cIn, cMid, cHot;

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (alpha <= 0.001f || radius <= 0) return;
                float hw = Mathf.Clamp01(hot);
                float[] f = { 0, 0.35f, 1 - hw, 1 - hw * 0.4f, 1 };
                Color[] cs = { cIn, cIn, cMid, cHot, cHot };
                float[] fa = { 0, 0.7f, 1, 1, 0 };
                int rowN = f.Length;
                for (int s = 0; s <= Seg; s++)
                {
                    float t = (float)s / Seg, ang = Mathf.PI * t;
                    float endFade = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Min(t, 1 - t) * 18f));
                    var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * aspect);
                    for (int k = 0; k < rowN; k++)
                    {
                        float r = Mathf.Max(0, radius - thick * (1 - f[k]));
                        var c = cs[k]; c.a = alpha * fa[k] * endFade;
                        vh.AddVert(centre + d * r, c, Vector4.zero);
                    }
                    if (s > 0)
                        for (int k = 0; k < rowN - 1; k++)
                        {
                            int a = (s - 1) * rowN + k, b = s * rowN + k;
                            vh.AddTriangle(a, b, b + 1); vh.AddTriangle(a, b + 1, a + 1);
                        }
                }
            }
        }

        /// <summary>
        /// A strip in the parent's play px: two vertices per sample, offset along the normal from the neighbouring samples.
        /// Vertex colours carry the colour and alpha; the profile texture across the width gives soft edges.
        /// </summary>
        sealed class EdgeStrip : MaskableGraphic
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

        static EdgeStrip NewStrip(RectTransform parent, Material mat, int cap)
        {
            var st = NewGfx<EdgeStrip>(parent, mat);
            st.pos = new Vector2[cap]; st.wid = new float[cap]; st.col = new Color[cap]; st.count = 0;
            return st;
        }

        /// <summary>A mesh graphic covering the play area, so nothing culls it; its vertices are play px from the corner.</summary>
        static T NewGfx<T>(RectTransform parent, Material mat) where T : MaskableGraphic
        {
            var go = new GameObject(typeof(T).Name, typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero; rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(1080, 2400);
            var gfx = go.AddComponent<T>();
            gfx.raycastTarget = false; gfx.material = mat;
            return gfx;
        }

        /// <summary>The painted plate as a grid mesh whose vertex alpha follows a radial mask (see <see cref="Plate"/>).</summary>
        sealed class PlateGfx : MaskableGraphic
        {
            const int N = 24;
            [System.NonSerialized] public Sprite sp; [System.NonSerialized] public float radius = 1;
            [System.NonSerialized] public System.Func<float, float> mask;
            public override Texture mainTexture => sp != null ? sp.texture : s_WhiteTexture;

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (sp == null || mask == null) return;
                var o = DataUtility.GetOuterUV(sp); Vector2 lo = new Vector2(o.x, o.y), hi = new Vector2(o.z, o.w);
                var r = rectTransform.rect; var tint = color;
                for (int y = 0; y <= N; y++)
                    for (int x = 0; x <= N; x++)
                    {
                        float fx = (float)x / N, fy = (float)y / N;
                        var pos = new Vector2(Mathf.Lerp(r.xMin, r.xMax, fx), Mathf.Lerp(r.yMin, r.yMax, fy));
                        var uv = new Vector2(Mathf.Lerp(lo.x, hi.x, fx), Mathf.Lerp(lo.y, hi.y, fy));
                        var c = tint; c.a *= Mathf.Clamp01(mask(pos.magnitude / Mathf.Max(1, radius)));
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

        static Texture2D profileTex;

        /// <summary>A soft band across the height: full in the middle 40%, smooth falloff to clear at both edges.</summary>
        static Texture2D ProfileTex()
        {
            if (profileTex != null) return profileTex;
            const int H = 64;
            profileTex = new Texture2D(4, H, TextureFormat.RGBA32, false) { name = "forge_profile", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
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

        // ------------------------------------------------------------------ geometry

        /// <summary>A point on the rim square at fraction <paramref name="t"/> clockwise from the top middle, and the way round there.</summary>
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

        /// <summary>Makes a group's children use play px: anchored at the layer's bottom left.</summary>
        static void Anchor(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero; rt.anchoredPosition = Vector2.zero;
        }
    }
}
