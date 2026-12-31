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
    /// Strike: the hammer he threw lands on the middle of the board's top edge; a painted fan of sunlight opens behind the
    /// heroes and a painted flare on the point itself.
    /// Rush: the board frame becomes a bar of hot metal. The heat runs from the strike round both sides to the top, each
    /// stretch flashing white-gold as the heat reaches it and settling to gold, then cooling to orange as Rush runs down
    /// and to a flickering deep red in its last seconds. The bar throws small sparks, every match throws forge sparks from
    /// the cells it cleared and makes the whole rim flare, and when Rush ends the rim is quenched in a puff of steam.
    /// Every big shape is alpha blended at a brightness near 1 so gold stays gold; only the small sparks
    /// and the thin heat band round the rim are additive, all at brightness 1.
    /// The bar and the plate are private mesh graphics, since the kit has no strip or masked sprite.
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

        // ------------------------------------------------------------------ the throw

        /// <summary>
        /// The hammer in the air: a copy, made of light, of the round one on his shoulder. His picture in the row cannot let go
        /// of the hammer, so what flies has to read as its light and not as a second hammer. The face is cut from his own
        /// picture and the haft from the painted hammer, both additive gold. Without his picture the painted hammer flies.
        /// </summary>
        public static void Throw(CineShot s, Vector2 to, ForgeTuning u)
        {
            var it = BandShot.Throw(s, Tuning<BandShotTuning>.I.garro, s.Launch, to, BandShot.Release, BandShot.Hit);
            var pic = s.art != null ? s.art.figure : null;
            if (s.Calm || it == null || pic == null) return;
            float r = u.lightFace / 2, head = u.lightHaft.y / 2; var gold = u.gold;
            Vector2 sheet = new Vector2(pic.texture.width, pic.texture.height), size = pic.rect.size, low = pic.rect.min;
            Vector2 mid = (low + new Vector2(u.faceAt.x, 1 - u.faceAt.y) * size) / sheet, half = u.faceHalf * size / sheet;
            var face = ShieldMesh.Make(it.rt, FxMat.Add(u.lightBright), pic.texture);
            face.build = vh =>
            {
                const int N = 36; var v = UIVertex.simpleVert;
                v.color = Color.white; v.position = new Vector2(0, head); v.uv0 = mid; vh.AddVert(v);
                // solid to 0.88 of the way out, then feathered, so no edge of his picture shows
                for (int ring = 0; ring < 2; ring++)
                    for (int i = 0; i < N; i++)
                    {
                        float g = 2 * Mathf.PI * i / N; var d = new Vector2(Mathf.Cos(g), Mathf.Sin(g)) * (ring == 0 ? 0.88f : 1);
                        v.color = new Color(1, 1, 1, 1 - ring); v.position = new Vector2(0, head) + d * r; v.uv0 = mid + d * half; vh.AddVert(v);
                    }
                for (int i = 0; i < N; i++)
                {
                    int a = 1 + i, b = 1 + (i + 1) % N;
                    vh.AddTriangle(0, b, a); vh.AddTriangle(a, b, b + N); vh.AddTriangle(a, b + N, a + N);
                }
            };
            ShieldMesh haft = null; var hammer = it.img.sprite;
            if (hammer != null)
            {
                haft = ShieldMesh.Make(it.rt, FxMat.Add(u.lightBright), hammer.texture);
                haft.build = vh =>
                {
                    // the part of the painted hammer under its head
                    Rect c = hammer.rect; var t = new Vector2(hammer.texture.width, hammer.texture.height); var v = UIVertex.simpleVert;
                    float top = head - r * 0.95f;
                    for (int i = 0; i < 4; i++)
                    {
                        float x = i == 1 || i == 2 ? 1 : 0, y = i >= 2 ? 1 : 0;
                        v.color = Color.white; v.position = new Vector2((x - 0.5f) * u.lightHaft.x, top - (1 - y) * u.lightHaft.y);
                        v.uv0 = (c.min + new Vector2(Mathf.Lerp(u.haftCut.xMin, u.haftCut.xMax, x), 1 - Mathf.Lerp(u.haftCut.yMax, u.haftCut.yMin, y)) * c.size) / t;
                        vh.AddVert(v);
                    }
                    vh.AddTriangle(0, 2, 1); vh.AddTriangle(0, 3, 2);
                };
            }
            var fly = it.tick;
            it.tick = (x, p) =>
            {
                fly(x, p);
                float a = x.img.color.a; x.img.color = new Color(1, 1, 1, 0);
                face.color = new Color(gold.r, gold.g, gold.b, a); if (haft != null) haft.color = face.color;
            };
        }

        // ------------------------------------------------------------------ the strike

        /// <summary>
        /// The strike on the board's edge: a painted fan of sunlight (sun-dome) rising behind the heroes, and a
        /// small painted flare on the point itself. Real time.
        /// </summary>
        public static void Strike(CineShot s, Vector2 at)
        {
            var k = Tuning<BandShotTuning>.I;
            float w = k.strikeDome, h = w / Mathf.Max(0.05f, FxArt.Aspect("sun-dome"));
            // its foot is the ledge the heroes stand behind, so the ledge does not hide it
            var dome = BandShot.Burst(FxLayer.Impact, new Vector2(at.x, HeroesFx.CardFeet(2).y + h * 0.45f), "sun-dome", 0, w, 0.6f);
            if (s.fx != null) s.fx.BehindFigures(dome);
            BandShot.Burst(FxLayer.Impact, at, "sun-flare", 0, k.strikeFlare, 0.4f, 20);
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
            var at = u.Board;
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
            var sp = Fx.Sparks(a, b); sp.intensity = u.sparkBright; return sp.Settle(5);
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
            readonly EdgeStrip[] glow = new EdgeStrip[4], band = new EdgeStrip[4], body = new EdgeStrip[4], core = new EdgeStrip[4], line = new EdgeStrip[4];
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
                // back to front: soft glow, the additive heat band outside it, the bar, its hot core, the pale inner line
                for (int i = 0; i < 4; i++) glow[i] = NewStrip(item.rt, FxMat.Alpha(1f), n);
                for (int i = 0; i < 4; i++) band[i] = NewStrip(item.rt, FxMat.Add(1f), n);
                for (int i = 0; i < 4; i++) body[i] = NewStrip(item.rt, FxMat.Alpha(1f), n);
                for (int i = 0; i < 4; i++) core[i] = NewStrip(item.rt, FxMat.Alpha(1f), n);
                for (int i = 0; i < 4; i++) line[i] = NewStrip(item.rt, FxMat.Alpha(1f), n);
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
                float h = u.rimHalf; var hv = new Vector2(h, u.RimTall); var c = u.Board; int n = Mathf.Max(4, u.rimSamples);
                float bar = u.rimBar, coreW = u.rimCore, gw = u.rimGlowWidth, gOut = u.rimGlowOut, coreA = u.rimCoreAlpha;
                // the glow breathes between rimBreathLow and 1 of its alpha
                float glowA = u.rimGlowAlpha * Mathf.Lerp(u.rimBreathLow, 1f, 0.5f + 0.5f * Mathf.Sin(age * u.rimBreathHz * 2 * Mathf.PI));
                float bOut = u.rimBandOut, bW = u.rimBand, bA = u.rimBandAlpha, lineW = u.rimLine, lineA = u.rimLineAlpha;
                // the band runs further past each corner than the bar, by its outward offset, so the corners do not notch
                float bExt = bar * 0.5f + bOut;
                for (int e = 0; e < 4; e++)
                {
                    Vector2 A = c + EdgeA[e] * hv, B = c + EdgeB[e] * hv, nrm = EdgeN[e], dir = (B - A).normalized;
                    float ext = bar * 0.5f;
                    for (int i = 0; i < n; i++)
                    {
                        float k = (float)i / (n - 1);
                        // the bar runs past each corner by half its width, so the corners close
                        var pos = Vector2.Lerp(A - dir * ext, B + dir * ext, k);
                        var bPos = Vector2.Lerp(A - dir * bExt, B + dir * bExt, k) + nrm * bOut;
                        float kc = Mathf.Clamp01(Vector2.Dot(pos - A, dir) / (B - A).magnitude);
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
                        band[e].Set(i, bPos, bW, Fx.Hdr(u.rimBandColour, fade * bA * Mathf.Clamp01(heat * 1.4f)));
                        // the pale line shows while the metal is gold or orange and goes as it cools to red
                        line[e].Set(i, pos, lineW, Fx.Hdr(u.rimLineColour, a * lineA * Mathf.Clamp01((heat - 0.45f) / 0.3f)));
                    }
                    body[e].count = core[e].count = glow[e].count = band[e].count = line[e].count = n;
                    body[e].SetVerticesDirty(); core[e].SetVerticesDirty(); glow[e].SetVerticesDirty(); band[e].SetVerticesDirty(); line[e].SetVerticesDirty();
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
            /// A match step happened when the rules' resolve chain counted up. The rules clear and refill in the same step, so
            /// the cleared cells are found on last frame's board: every run of three or more of one colour in a row or a
            /// column. When that finds none (a shape or a fusion), the lowest changed cell of each column stands in.
            /// Hook wanted in HeroesFx or BoardLook (tracks J1, J2): a public match callback with the cells.
            /// </summary>
            void WatchMatches(ForgeTuning u)
            {
                var gems = game.gems; if (gems == null) return;
                var res = game.res;
                bool step = res != null && (res != lastRes ? res.Chain > 0 : res.Chain > lastChain);
                lastRes = res; lastChain = res != null ? res.Chain : 0;
                if (step && prevGems != null && prevGems.Length == gems.Length)
                {
                    int cols = 5, rows = gems.Length / cols, shown = 0, max = Mathf.Max(1, u.matchMaxCells);
                    var hit = RunCells(prevGems, cols, rows);
                    // the first step can come in the same frame as the swap, so last frame's board is still the one before
                    // it: try again with the two swapped cells traded
                    if (System.Array.IndexOf(hit, true) < 0 && res.A >= 0 && res.B >= 0 && res.A != res.B && res.A < prevGems.Length && res.B < prevGems.Length)
                    {
                        var sw = (int[])prevGems.Clone(); int t = sw[res.A]; sw[res.A] = sw[res.B]; sw[res.B] = t;
                        hit = RunCells(sw, cols, rows);
                    }
                    for (int j = 0; j < hit.Length && shown < max; j++)
                        if (hit[j]) { MatchSpark(u, HeroesFx.Cell(j)); shown++; }
                    if (shown == 0)
                        for (int x = 0; x < cols && shown < max; x++)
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
                var c = u.Board; float h = u.rimHalf, v = u.RimTall;
                // the quench: steam puffs rise off every edge while the bar goes dark, and the corners spit a last few sparks
                int n = Mathf.Max(1, u.steamPerSide);
                for (int e = 0; e < 4; e++)
                    for (int i = 0; i < n; i++)
                    {
                        // e: 0 top, 1 right, 2 bottom, 3 left; the puffs sit a little inside the board so the bottom ones
                        // stay off the card names and the side ones off the screen edge
                        float k = (i + 0.5f + Fx.Rand(-0.25f, 0.25f)) / n * 2 - 1, vis = Fx.Rand(u.steamVisible.x, u.steamVisible.y);
                        float inset = e == 2 ? vis * 0.5f : e == 0 ? vis * 0.3f : vis * 0.4f;
                        var pos = e == 0 ? c + new Vector2(k * h, v - inset) : e == 1 ? c + new Vector2(h - inset, k * v)
                                : e == 2 ? c + new Vector2(k * h, -v + inset) : c + new Vector2(-h + inset, k * v);
                        Steam(u, pos, vis, Fx.Rand(0, 0.08f));
                    }
                foreach (var d in new[] { new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, -1), new Vector2(-1, 1) })
                {
                    var sp = Sparks(u, u.heatOrange, u.heatRed); sp.count = 8; sp.speedMin = 300; sp.speedMax = 700; sp.sizeMin = 8; sp.sizeMax = 16;
                    sp.angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; sp.arc = 70; sp.lifeMin = 0.3f; sp.lifeMax = 0.5f;
                    Fx.Emit(FxLayer.BoardFx, c + d * new Vector2(h, v), sp);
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

        /// <summary>
        /// Forge sparks from a matched cell: a #FF8A2A glow, a gold star and 10 to 14 chunky sparks. On the Travel layer, so
        /// they sit over the shared white match rings (BoardFx) and under the numbers.
        /// </summary>
        static void MatchSpark(ForgeTuning u, Vector2 at)
        {
            var S = FxStage.I; if (S == null) return;
            float gs = u.cellGlowSize, ga = u.cellGlowAlpha, ss = u.matchStarSize, life = Mathf.Max(0.05f, u.matchLife);
            Color glow = u.cellGlowColour, gold = u.heatGold;
            S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Glow), at, Vector2.one * gs, Fx.Hdr(glow, 0), FxMat.Alpha(1f), life * 1.4f, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * gs * (0.75f + 0.25f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(glow, ga * Ease.Bump(p, 0.15f));
            }, 0, true);
            float spin = Fx.Rand(-20, 20);
            S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Star), at, Vector2.zero, Fx.Hdr(gold, 0), FxMat.Alpha(1f), life, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * ss * (0.4f + 0.6f * Ease.OutBack(Ease.Win(p, 0, 0.3f)));
                it.rt.localRotation = Quaternion.Euler(0, 0, spin + 30 * p);
                it.img.color = Fx.Hdr(gold, 1 - Ease.InQuad(Ease.Win(p, 0.3f, 1)));
            }, 0, true);
            // round dots, a little stretched along the flight, so 8 to 14 px reads as a real spark and not a hairline
            var b = Fx.Sparks(u.cellSparkHot, u.cellSparkCold);
            b.shape = FxShape.Dot; b.stretchScale = 0.03f; b.intensity = u.cellSparkBright; b.drag = 0; b.shrink = false;   // the colour gradient fades them; shrinking lost the size
            b.count = Random.Range(u.cellSparks.x, u.cellSparks.y + 1); b.angle = 90; b.arc = 150; b.radius = 20;
            b.speedMin = u.cellSparkSpeed.x; b.speedMax = u.cellSparkSpeed.y; b.sizeMin = u.cellSparkSize.x; b.sizeMax = u.cellSparkSize.y;
            b.gravity = u.cellSparkGravity; b.lifeMin = b.lifeMax = u.cellSparkLife;
            Fx.Emit(FxLayer.Travel, at, b);
        }

        /// <summary>The cells in a run of three or more of one colour, in a row or a column, on a board <paramref name="g"/>.</summary>
        static bool[] RunCells(int[] g, int cols, int rows)
        {
            var hit = new bool[g.Length];
            for (int r = 0; r < rows; r++)
                for (int x = 0; x < cols;)
                {
                    int k = g[r * cols + x], e = x + 1;
                    while (e < cols && g[r * cols + e] == k) e++;
                    if (k >= 0 && e - x >= 3) for (int q = x; q < e; q++) hit[r * cols + q] = true;
                    x = e;
                }
            for (int x = 0; x < cols; x++)
                for (int r = 0; r < rows;)
                {
                    int k = g[r * cols + x], e = r + 1;
                    while (e < rows && g[e * cols + x] == k) e++;
                    if (k >= 0 && e - r >= 3) for (int q = r; q < e; q++) hit[q * cols + x] = true;
                    r = e;
                }
            return hit;
        }

        /// <summary>One steam puff of visible size <paramref name="vis"/>: pale #E8EEF5 at steamAlpha, rising steamRise px over steamLife.</summary>
        static void Steam(ForgeTuning u, Vector2 at, float vis, float delay)
        {
            var S = FxStage.I; if (S == null) return;
            float q = vis * Mathf.Max(1, u.steamTexScale), rise = u.steamRise, a0 = u.steamAlpha, spin = Fx.Rand(-40, 40), rot = Fx.Rand(0, 360);
            Color c = u.steamTint;
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Smoke), at, Vector2.one * q, Fx.Hdr(c, 0), FxMat.Alpha(1f), Mathf.Max(0.1f, u.steamLife), (it, p) =>
            {
                it.rt.anchoredPosition = at + Vector2.up * rise * Ease.OutCubic(p);
                it.rt.sizeDelta = Vector2.one * q * (0.85f + 0.35f * Ease.OutCubic(p));
                it.rt.localRotation = Quaternion.Euler(0, 0, rot + spin * p);
                it.img.color = Fx.Hdr(c, a0 * Ease.Win(p, 0, 0.2f) * (1 - Ease.InQuad(Ease.Win(p, 0.4f, 1))));
            }, delay, true);
        }

        // ------------------------------------------------------------------ private mesh graphics (no kit primitive for these)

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
