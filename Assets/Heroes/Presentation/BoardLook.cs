using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The board's look: match pops by size and chain, blast kinds, spell, frost crystals and the gem sprites. BoardFx
    /// and HeroesGame call these hooks; the Basic versions in BoardFx are the plain fallback.
    /// Match, clear and gravity happen in one rules step, so every pop is spawned at the event's cells in the event's
    /// colours, never read back from the board. Cell pops stay under about 0.18 s of stagger because new gems land
    /// 0.12 to 0.27 s after a clear.
    /// </summary>
    public static class BoardLook
    {
        // board edges in play px (cells 140..940 x 700..1500, 200 px each)
        const float BoardL = 40, BoardR = 1040, BoardB = 600, BoardT = 1600;

        // ================================================================== match

        public static void Match(BoardFx b, GameEvent e)
        {
            var fx = b.Host; var S = fx != null ? fx.S : null; var cells = e.Ints("cells");
            if (S == null || cells == null || cells.Count == 0) { b.MatchBasic(e); return; }
            int c = Mathf.Clamp(e.Int("c"), 0, 4), n = Mathf.Max(cells.Count, e.Int("n")), chain = Mathf.Max(1, e.Int("chain")), slot = e.Int("slot");
            bool alive = !e.Has("alive") || e.Bool("alive");
            var tk = Tuning<BoardLookTuning>.I;
            float heat = Mathf.Clamp01((chain - 1) / tk.heatChains);                 // chain 1 = 0, chain 5+ = 1
            var core = HeroesPalette.Core(c); var glow = HeroesPalette.Glow(c);
            var hot = Color.Lerp(glow, Color.white, 0.55f * heat);
            var mid = Centroid(cells);

            for (int i = 0; i < cells.Count; i++)
            {
                float d = Vector2.Distance(HeroesFx.Cell(cells[i]), mid) / 200f * tk.matchStagger;
                Pop(S, cells[i], c, d, heat, n >= 5 ? tk.sparksBig : tk.sparksSmall, tk.swellBase + tk.swellStep * Mathf.Min(n - 3, 3));
                if (n == 3) Fx.Ring(FxLayer.BoardFx, HeroesFx.Cell(cells[i]), hot, tk.threeRingFrom, tk.threeRingTo, tk.threeRingLife, tk.threeRingBright + heat, true, d);
            }

            if (n == 4)
            {
                Fx.Ring(FxLayer.BoardFx, mid, glow, tk.fourRingFrom, tk.fourRingTo, tk.fourRingLife, tk.fourRingBright + heat);
                Fx.Ring(FxLayer.BoardFx, mid, Color.white, tk.fourRing2From, tk.fourRing2To, tk.fourRing2Life, tk.fourRing2Bright, true);
                Fx.Glow(FxLayer.BoardFx, mid, core, tk.fourGlowSize, tk.fourGlowLife, tk.fourGlowBright);
                var burst = Fx.Sparks(glow, core).Count(tk.fourSparks); burst.radius = tk.fourRadius; burst.speedMin = tk.fourSpeedMin; burst.speedMax = tk.fourSpeedMax; burst.sizeMin = tk.fourSizeMin; burst.sizeMax = tk.fourSizeMax; burst.lifeMin = tk.fourLifeMin; burst.lifeMax = tk.fourLifeMax; burst.gravity = tk.fourGravity;
                Fx.Emit(FxLayer.BoardFx, mid, burst);
            }
            else if (n >= 5)
            {
                Fx.Glow(FxLayer.BoardFx, mid, Color.white, tk.fiveGlowSize, tk.fiveGlowLife, tk.fiveGlowBright, 0, tk.fiveGlowDelay);
                Fx.Glow(FxLayer.BoardFx, mid, glow, tk.fiveGlow2Size, tk.fiveGlow2Life, tk.fiveGlow2Bright, 0, tk.fiveGlow2Delay);
                Flare(S, mid, Color.Lerp(Color.white, glow, 0.25f), tk.fiveFlareSize, tk.fiveFlareLife, tk.fiveFlareBright);
                Fx.Ring(FxLayer.BoardFx, mid, glow, tk.fiveRingFrom, tk.fiveRingTo, tk.fiveRingLife, tk.fiveRingBright);
                Fx.Ring(FxLayer.BoardFx, mid, Color.white, tk.fiveRing2From, tk.fiveRing2To, tk.fiveRing2Life, tk.fiveRing2Bright, true);
                var burst = Fx.Sparks(Color.white, glow).Count(tk.fiveSparks); burst.radius = tk.fiveRadius; burst.speedMin = tk.fiveSpeedMin; burst.speedMax = tk.fiveSpeedMax; burst.lifeMin = tk.fiveLifeMin; burst.lifeMax = tk.fiveLifeMax;
                Fx.Emit(FxLayer.BoardFx, mid, burst);
                S.Shake(1); S.HitStop(1); S.PostPulse(tk.fivePulse);
            }

            if (chain >= 3) S.HitStop(1);
            if (chain >= 2)
            {
                // cascade: a ring per step and a streak toward the colour's hero; brighter and longer as the chain climbs
                int cc = Mathf.Min(chain, tk.chainCap);
                Fx.Ring(FxLayer.BoardFx, mid, hot, tk.chainRingFrom, tk.chainRingTo + tk.chainRingStep * cc, tk.chainRingLife, tk.chainRingBright + tk.chainRingHeat * heat, true, tk.chainRingDelay);
                if (alive && slot >= 0 && slot < 5)
                {
                    Streak(S, mid, HeroesFx.Card(slot), hot, cc, heat);
                    fx.CardGlow(slot, tk.chainGlowBase + tk.chainGlowStep * cc);
                }
            }
        }

        /// <summary>
        /// One cleared gem: a copy of its sprite swells and fades while a lit silhouette of it flashes over the top, a
        /// soft core glow and a few sparks. <paramref name="heat"/> 0..1 whitens the flash (chain escalation).
        /// </summary>
        static void Pop(FxStage S, int j, int c, float delay, float heat, int sparks, float swell = 0.35f, Color? tint = null)
        {
            if (j < 0 || j >= 25 || c < 0 || c > 4) return;
            var tk = Tuning<BoardLookTuning>.I;
            var GemSize = new Vector2(tk.gemSize, tk.gemSize);
            var at = HeroesFx.Cell(j); var sp = Gem(c, 0);
            // the board cleared the gem already: hold a still copy until the wave reaches it
            if (delay > tk.holdMin) S.Sprite(FxLayer.BoardFx, sp, at, GemSize, Color.white, FxMat.Alpha(1f), delay); var core = HeroesPalette.Core(c); var glow = HeroesPalette.Glow(c);
            var flash = tint ?? Color.Lerp(glow, Color.white, tk.flashWhite + tk.flashHeat * heat);
            float flashSwell = tk.flashSwell, flashAlpha = tk.flashAlpha, flashBump = tk.flashBump;
            S.Sprite(FxLayer.BoardFx, sp, at, GemSize, Color.white, FxMat.Alpha(1f), tk.ghostLife, (it, p) =>
            {
                it.rt.localScale = Vector3.one * (1 + swell * Ease.OutCubic(p));
                it.img.color = new Color(1, 1, 1, 1 - Ease.InQuad(p));
            }, delay);
            S.Sprite(FxLayer.BoardFx, sp, at, GemSize, Fx.Hdr(flash, 0), FxMat.Silhouette(tk.flashBright + heat, true), tk.flashLife, (it, p) =>
            {
                it.rt.localScale = Vector3.one * (1 + swell * flashSwell * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(flash, flashAlpha * Ease.Bump(p, flashBump));
            }, delay);
            Fx.Glow(FxLayer.BoardFx, at, glow, tk.popGlowSize + tk.popGlowHeat * heat, tk.popGlowLife, tk.popGlowBright + tk.popGlowBrightHeat * heat, delay);
            if (sparks > 0)
            {
                var bu = Fx.Sparks(glow, core).Count(sparks); bu.speedMin = tk.sparkSpeedMin; bu.speedMax = tk.sparkSpeedMax; bu.sizeMin = tk.sparkSizeMin; bu.sizeMax = tk.sparkSizeMax; bu.gravity = tk.sparkGravity; bu.lifeMin = tk.sparkLifeMin; bu.lifeMax = tk.sparkLifeMax;
                if (delay <= 0) Fx.Emit(FxLayer.BoardFx, at, bu); else S.After(delay, () => Fx.Emit(FxLayer.BoardFx, at, bu));
            }
        }

        /// <summary>A comet streak from <paramref name="from"/> heading toward <paramref name="target"/>; it travels a short way and fades.</summary>
        static void Streak(FxStage S, Vector2 from, Vector2 target, Color col, int chain, float heat)
        {
            var tk = Tuning<BoardLookTuning>.I;
            var dir = target - from; if (dir.sqrMagnitude < 1) return; dir.Normalize();
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 180;   // the texture's fat root leads
            float travel = Mathf.Min(tk.streakTravelMax, tk.streakTravelBase + tk.streakTravelStep * chain), len = tk.streakLenBase + tk.streakLenStep * chain;
            float thinFrom = tk.streakThinFrom, thinGain = tk.streakThinGain, bodyW = tk.streakBodyWidth, coreW = tk.streakCoreWidth;
            var tex = FxTex.Get(FxShape.Streak);
            for (int layer = 0; layer < 2; layer++)
            {
                bool coreLine = layer == 1;
                var it0 = S.Sprite(FxLayer.Travel, tex, from, new Vector2(len, tk.streakWidth), Fx.Hdr(col, 0), FxMat.Add(coreLine ? tk.streakCoreBright : tk.streakBright + heat), tk.streakLife, (it, p) =>
                {
                    it.rt.anchoredPosition = from + dir * travel * Ease.OutCubic(p);
                    it.rt.sizeDelta = new Vector2(len * (thinFrom + thinGain * Ease.Bump(p, 0.35f)), (coreLine ? coreW : bodyW) * (1 - 0.5f * p));
                    it.img.color = Fx.Hdr(coreLine ? Color.white : col, 1 - Ease.InQuad(p));
                }, tk.streakDelay);
                it0.rt.pivot = new Vector2(0, 0.5f); it0.rt.localRotation = Quaternion.Euler(0, 0, ang);
            }
        }

        /// <summary>A four-point star flare that turns a little and fades.</summary>
        static void Flare(FxStage S, Vector2 at, Color col, float size, float life, float intensity, float delay = 0, bool real = false)
        {
            var tk = Tuning<BoardLookTuning>.I;
            float turn = tk.flareTurn, startScale = tk.flareFrom, grow = tk.flareGrow, bump = tk.flareBump;
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Star), at, Vector2.one * size, Fx.Hdr(col, 0), FxMat.Add(intensity), life, (it, p) =>
            {
                it.rt.localRotation = Quaternion.Euler(0, 0, turn * p);
                it.rt.sizeDelta = Vector2.one * size * (startScale + grow * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(col, Ease.Bump(p, bump));
            }, delay, real);
        }

        // ================================================================== blast

        /// <summary>
        /// Rules kinds: 1 the row plus the column through <c>at</c> (blast gem), 2 every gem of colour <c>k</c> (prism),
        /// 3 a cross three rows and three columns wide (blast + blast), 4 the whole board (prism + prism). The origin gem
        /// is already gone, so it gets its own flash.
        /// </summary>
        public static void Blast(BoardFx b, GameEvent e)
        {
            var fx = b.Host; var S = fx != null ? fx.S : null;
            int at = e.Int("at"), kind = e.Int("kind"), k = Mathf.Clamp(e.Int("k"), 0, 4);
            if (S == null || at < 0 || at >= 25 || kind < 1 || kind > 4) { b.BlastBasic(e); return; }
            var cells = e.Ints("cells"); var ks = e.Ints("ks");
            var p = HeroesFx.Cell(at);
            var tk = Tuning<BoardLookTuning>.I;
            var fire = tk.fire; var kg = HeroesPalette.Glow(k);
            float Sweep = tk.sweep, MaxStagger = tk.maxStagger;
            int count = cells != null ? cells.Count : 0;

            switch (kind)
            {
                case 1:
                    {
                        var col = Color.Lerp(fire, kg, tk.b1Mix);
                        Fx.Glow(FxLayer.BoardFx, p, Color.white, tk.b1GlowSize, tk.b1GlowLife, tk.b1GlowBright, 0, tk.b1GlowDelay);
                        Fx.Ring(FxLayer.BoardFx, p, col, tk.b1RingFrom, tk.b1RingTo, tk.b1RingLife, tk.b1RingBright);
                        for (int a = 0; a < 4; a++) Beam(S, p, a * 90, EdgeDist(p, a), col, tk.b1Beam);
                        S.Shake(tk.b1Shake); S.HitStop(tk.b1Stop);
                        Stamp(fx, p, "Blast!", col);
                        break;
                    }
                case 3:
                    {
                        var col = Color.Lerp(fire, Color.white, tk.b3White);
                        Fx.Glow(FxLayer.BoardFx, p, Color.white, tk.b3GlowSize, tk.b3GlowLife, tk.b3GlowBright, 0, tk.b3GlowDelay);
                        Flare(S, p, tk.b3Flare, tk.b3FlareSize, tk.b3FlareLife, tk.b3FlareBright);
                        Fx.Ring(FxLayer.BoardFx, p, col, tk.b3RingFrom, tk.b3RingTo, tk.b3RingLife, tk.b3RingBright);
                        Band(S, new Vector2((BoardL + BoardR) / 2, p.y), new Vector2(BoardR - BoardL + tk.b3BandExtra, tk.b3BandWidth), true, col);
                        Band(S, new Vector2(p.x, (BoardB + BoardT) / 2), new Vector2(tk.b3BandWidth, BoardT - BoardB + tk.b3BandExtra), false, col);
                        for (int a = 0; a < 4; a++) Beam(S, p, a * 90, EdgeDist(p, a), Color.Lerp(col, Color.white, tk.b3BeamWhite), tk.b3Beam);
                        S.Shake(tk.b3Shake); S.HitStop(tk.b3Stop); S.PostPulse(tk.b3Pulse);
                        Frame(fx, p, col, 1);
                        Stamp(fx, p, "Wide blast!", col);
                        break;
                    }
                case 2:
                    {
                        // prism: a white-rainbow burst at the prism, then a quick ray to each gem of colour k
                        Fx.Glow(FxLayer.BoardFx, p, Color.white, tk.b2GlowSize, tk.b2GlowLife, tk.b2GlowBright, 0, tk.b2GlowDelay);
                        for (int r = 0; r < 3; r++) Fx.Ring(FxLayer.BoardFx, p, Color.HSVToRGB(r / 3f, tk.b2RingSat, 1f), tk.b2RingFrom, tk.b2RingTo + tk.b2RingStep * r, tk.b2RingLife, tk.b2RingBright, true, r * tk.b2RingGap);
                        Flare(S, p, Color.white, tk.b2FlareSize, tk.b2FlareLife, tk.b2FlareBright);
                        for (int i = 0; i < count; i++)
                        {
                            int j = cells[i]; var to = HeroesFx.Cell(j);
                            float t = Mathf.Min(MaxStagger, tk.b2RayBase + Vector2.Distance(to, p) / tk.prismRayDivisor);
                            var hue = Color.HSVToRGB(Mathf.Repeat(i / (float)Mathf.Max(1, count) + 0.05f, 1), tk.b2RaySat, 1f);
                            Fx.Bolt(FxLayer.Travel, p, to, Color.Lerp(hue, kg, tk.b2RayMix), t, tk.b2RayWidth, 0, null, FxShape.Star, tk.b2RayBright, 5, 0, false);
                        }
                        S.Shake(tk.b2Shake); S.HitStop(tk.b2Stop);
                        Stamp(fx, p, "Prism!", kg);
                        break;
                    }
                case 4:
                    {
                        // both prisms: the whole board goes white from the centre out in a rainbow wave
                        Fx.Glow(FxLayer.BoardFx, new Vector2((BoardL + BoardR) / 2, (BoardB + BoardT) / 2), Color.white, tk.b4WashSize, tk.b4WashLife, tk.b4WashBright, 0, tk.b4WashDelay);
                        Fx.Glow(FxLayer.BoardFx, p, Color.white, tk.b4GlowSize, tk.b4GlowLife, tk.b4GlowBright, 0, tk.b4GlowDelay);
                        Flare(S, p, Color.white, tk.b4FlareSize, tk.b4FlareLife, tk.b4FlareBright);
                        Fx.Ring(FxLayer.BoardFx, p, Color.white, tk.b4RingFrom, tk.b4RingTo, tk.b4RingLife, tk.b4RingBright);
                        for (int r = 0; r < 3; r++) Fx.Ring(FxLayer.BoardFx, p, Color.HSVToRGB(r / 3f + tk.b4Ring2Hue, tk.b4Ring2Sat, 1f), tk.b4Ring2From, tk.b4Ring2To + tk.b4Ring2Step * r, tk.b4Ring2Life, tk.b4Ring2Bright, true, tk.b4Ring2Delay + r * tk.b4Ring2Gap);
                        var burst = Fx.Glints(Color.white, tk.b4Glint).Count(tk.b4Glints); burst.radius = tk.b4GlintRadius; burst.speedMax = tk.b4GlintSpeed;
                        Fx.Emit(FxLayer.BoardFx, p, burst);
                        S.Shake(tk.b4Shake); S.HitStop(tk.b4Stop); S.PostPulse(tk.b4Pulse);
                        Frame(fx, p, Color.white, 2);
                        Stamp(fx, p, "Board clear!", Color.white);
                        break;
                    }
            }

            // cell pops, staggered by distance from the origin; sparks on every other cell to stay inside the system budget
            for (int i = 0; i < count; i++)
            {
                int j = cells[i]; int kc = ks != null && i < ks.Count ? ks[i] : k;
                var cp = HeroesFx.Cell(j); float dist = Vector2.Distance(cp, p);
                float delay = kind == 2 ? Mathf.Min(MaxStagger, tk.b2RayBase + dist / tk.prismRayDivisor) : Mathf.Min(MaxStagger, dist / Sweep);
                Color? tint = null;
                if (kind == 4) tint = Color.HSVToRGB(Mathf.Repeat(dist / tk.b4TintReach, 1), tk.b4TintSat, 1f);
                else if (kind == 2) tint = Color.white;
                int sparks = kind == 4 ? 0 : (i & 1) == 0 ? tk.blastPopSparks : 0;
                Pop(S, j, kc, delay, tk.blastPopHeat, sparks, tk.blastPopSwell, tint);
            }
        }

        /// <summary>An impact frame for a heavy blast (HTML fxImpactFrame n 1 or 2), stroked in the blast colour.</summary>
        static void Frame(HeroesFx fx, Vector2 p, Color stroke, int frames)
        {
            Fx.ImpactFrame(Tuning<BoardLookTuning>.I.frameDark, p, stroke, fx.Boss.View != null ? fx.Boss.View.Targets : null, frames);
        }

        /// <summary>The blast's name stamped over its origin (HTML text "Blast!", "Wide blast!", "Prism!", "Board clear!").</summary>
        static void Stamp(HeroesFx fx, Vector2 p, string text, Color edge)
        {
            var tk = Tuning<BoardLookTuning>.I;
            fx.Numbers.Stamp(text, p + new Vector2(0, tk.stampLift), Color.white, text == "Board clear!" ? tk.stampBigSize : tk.stampSize, tk.stampLife, Color.Lerp(edge, Color.black, tk.stampDark));
        }

        /// <summary>Distance from p to the board edge in direction a*90 degrees (0 right, 1 up, 2 left, 3 down).</summary>
        static float EdgeDist(Vector2 p, int a) => a == 0 ? BoardR - p.x : a == 1 ? BoardT - p.y : a == 2 ? p.x - BoardL : p.y - BoardB;

        /// <summary>A tapered beam from p out to the board edge: the tip runs out at the sweep speed with a glint on it, then the beam thins and fades.</summary>
        static void Beam(FxStage S, Vector2 p, float angDeg, float len, Color col, float width)
        {
            if (len < 20) return;
            var tk = Tuning<BoardLookTuning>.I;
            float Sweep = tk.sweep, beamLife = tk.beamLife, overshoot = tk.beamOvershoot, coreShare = tk.beamCoreShare, thin = tk.beamThin, fadeAt = tk.beamFade;
            var dir = new Vector2(Mathf.Cos(angDeg * Mathf.Deg2Rad), Mathf.Sin(angDeg * Mathf.Deg2Rad));
            float run = len / Sweep, life = run + beamLife;
            var tex = FxTex.Get(FxShape.Streak);
            for (int layer = 0; layer < 2; layer++)
            {
                bool coreLine = layer == 1;
                var b = S.Sprite(FxLayer.BoardFx, tex, p, new Vector2(1, width), Fx.Hdr(col, 0), FxMat.Add(coreLine ? tk.beamCoreBright : tk.beamBright), life, (it, t) =>
                {
                    float g = Mathf.Clamp01(it.age / run), fade = Ease.Win(it.age, run * fadeAt, life);
                    it.rt.sizeDelta = new Vector2(Mathf.Max(1, (len + overshoot) * g), (coreLine ? width * coreShare : width) * (1 - thin * fade));
                    it.img.color = Fx.Hdr(coreLine ? Color.white : col, 1 - fade);
                });
                b.rt.pivot = new Vector2(0, 0.5f); b.rt.localRotation = Quaternion.Euler(0, 0, angDeg);
            }
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Star), p, Vector2.one * tk.beamStarSize, Fx.Hdr(Color.white, 0), FxMat.Add(tk.beamStarBright), run + tk.beamStarExtra, (it, t) =>
            {
                float g = Mathf.Clamp01(it.age / run);
                it.rt.anchoredPosition = p + dir * len * g;
                it.img.color = Fx.Hdr(Color.Lerp(Color.white, col, 0.3f), 1 - Ease.Win(it.age, run, run + tk.beamStarExtra));
            });
        }

        /// <summary>A soft wide band across the board (the wide cross), opening along its long axis.</summary>
        static void Band(FxStage S, Vector2 centre, Vector2 size, bool horizontal, Color col)
        {
            var tk = Tuning<BoardLookTuning>.I;
            float open = tk.bandOpen, stretch = tk.bandStretch, narrow = tk.bandNarrow, alpha = tk.bandAlpha;
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), centre, size, Fx.Hdr(col, 0), FxMat.Add(tk.bandBright), tk.bandLife, (it, p) =>
            {
                float g = Ease.OutCubic(Mathf.Clamp01(p / open));
                it.rt.sizeDelta = horizontal ? new Vector2(size.x * g * stretch, size.y * (1 - narrow * p)) : new Vector2(size.x * (1 - narrow * p), size.y * g * stretch);
                it.img.color = Fx.Hdr(col, alpha * (1 - Ease.InQuad(p)));
            });
        }

        // ================================================================== spell

        /// <summary>
        /// Spell shapes (lab switch): square Mend heals its hero, L Bolt is an extra hit and the boss waits a move, T Ward
        /// shields every hero. It fires on the same cells in the same frame as its match, so it starts a beat later.
        /// </summary>
        public static void Spell(BoardFx b, GameEvent e)
        {
            var fx = b.Host; var S = fx != null ? fx.S : null; var cells = e.Ints("cells");
            string shape = e.Str("shape");
            if (S == null || cells == null || cells.Count == 0 || (shape != "square" && shape != "L" && shape != "T")) { b.SpellBasic(e); return; }
            int c = Mathf.Clamp(e.Int("c"), 0, 4), slot = Mathf.Clamp(e.Int("slot"), 0, 4);
            var glow = HeroesPalette.Glow(c); var core = HeroesPalette.Core(c);
            var tk = Tuning<BoardLookTuning>.I;
            var mid = Centroid(cells);
            // the shape's cells light in a quick trace so the player sees which shape cast
            var order = new List<int>(cells); order.Sort();   // reading order, top row first
            for (int i = 0; i < order.Count; i++)
            {
                var cp = HeroesFx.Cell(order[i]);
                S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Square), cp, new Vector2(tk.traceSize, tk.traceSize), Fx.Hdr(glow, 0), FxMat.Add(tk.traceBright), tk.traceLife, (it, p) =>
                    it.img.color = Fx.Hdr(glow, tk.traceAlpha * Ease.Bump(p, tk.traceBump)), tk.traceDelay + i * tk.traceStep);
            }

            if (shape == "square")
            {
                var heal = Color.Lerp(glow, tk.mendGreen, tk.mendMix);
                Fx.Glow(FxLayer.BoardFx, mid, heal, tk.mendGlowSize, tk.mendGlowLife, tk.mendGlowBright, tk.mendGlowDelay);
                var leaves = Fx.Embers(heal, Color.white).Count(tk.mendLeaves); leaves.shape = FxShape.Leaf; leaves.radius = tk.mendRadius; leaves.gravity = tk.mendGravity; leaves.sizeMin = tk.mendSizeMin; leaves.sizeMax = tk.mendSizeMax; leaves.spin = tk.mendSpin; leaves.lifeMin = tk.mendLifeMin; leaves.lifeMax = tk.mendLifeMax;
                S.After(tk.mendGlowDelay, () => Fx.Emit(FxLayer.BoardFx, mid, leaves));
                var to = HeroesFx.CardTop(slot);
                Fx.Bolt(FxLayer.Travel, mid, to, heal, tk.mendFly, tk.mendWidth, tk.mendArc, () =>
                {
                    Fx.Ring(FxLayer.Impact, HeroesFx.Card(slot), heal, tk.mendRingFrom, tk.mendRingTo, tk.mendRingLife, tk.mendRingBright);
                    Fx.Glow(FxLayer.Impact, to, heal, tk.mendHitGlowSize, tk.mendHitGlowLife, tk.mendHitGlowBright);
                    var up = Fx.Embers(heal, Color.white).Count(tk.mendHitEmbers); up.radius = tk.mendHitRadius;
                    Fx.Emit(FxLayer.Impact, HeroesFx.Card(slot), up);
                    if (fx != null) fx.CardGlow(slot, tk.mendCardGlow);
                }, FxShape.Glow, tk.mendBright, 8, tk.mendDelay);
            }
            else if (shape == "L")
            {
                // a near-instant jagged bolt to the boss (its extra hit number shows at once), then a slowing ring on the boss
                var to = fx.BossCentre;
                S.After(tk.boltDelay, () => Lightning(S, mid, to, Color.Lerp(glow, Color.white, tk.boltWhite)));
                Fx.Glow(FxLayer.Impact, to, Color.white, tk.boltGlowSize, tk.boltGlowLife, tk.boltGlowBright, tk.boltGlowDelay, 0.1f);
                Fx.Glow(FxLayer.Impact, to, glow, tk.boltGlow2Size, tk.boltGlow2Life, tk.boltGlow2Bright, tk.boltGlowDelay);
                S.After(tk.boltSparkDelay, () =>
                {
                    var sp = Fx.Sparks(Color.white, glow).Count(tk.boltSparks);
                    Fx.Emit(FxLayer.Impact, to, sp);
                });
                Fx.Ring(FxLayer.Impact, to, Color.Lerp(glow, Color.white, tk.boltRingWhite), tk.boltRingFrom, tk.boltRingTo, tk.boltRingLife, tk.boltRingBright, true, tk.boltRingDelay);
                Fx.Ring(FxLayer.Impact, to, Color.Lerp(glow, Color.white, tk.boltRingWhite), tk.boltRing2From, tk.boltRing2To, tk.boltRingLife, tk.boltRing2Bright, true, tk.boltRing2Delay);
            }
            else
            {
                // Ward: a shield pulse on the shape, then a ray to every standing hero that rings its card
                var gold = Color.Lerp(glow, HeroesPalette.Glow(3), tk.wardMix);
                Fx.Ring(FxLayer.BoardFx, mid, gold, tk.wardRingFrom, tk.wardRingTo, tk.wardRingLife, tk.wardRingBright, false, tk.wardDelay);
                Fx.Ring(FxLayer.BoardFx, mid, Color.white, tk.wardRing2From, tk.wardRing2To, tk.wardRing2Life, tk.wardRing2Bright, true, tk.wardDelay);
                Flare(S, mid, Color.Lerp(gold, Color.white, tk.wardFlareWhite), tk.wardFlareSize, tk.wardFlareLife, tk.wardFlareBright, tk.wardDelay);
                var g = fx.G;
                for (int s = 0; s < 5; s++)
                {
                    if (g == null || g.team == null || s >= g.team.Length || g.team[s].Hp <= 0) continue;
                    int si = s; var to = HeroesFx.CardTop(s);
                    Fx.Bolt(FxLayer.Travel, mid, to, gold, tk.wardFly + tk.wardFlyStep * s, tk.wardWidth, tk.wardArc * (s - 2), () =>
                    {
                        Fx.Ring(FxLayer.Impact, to, gold, tk.wardHitRingFrom, tk.wardHitRingTo, tk.wardHitRingLife, tk.wardHitRingBright);
                        Fx.Ring(FxLayer.Impact, to, Color.white, tk.wardHit2From, tk.wardHit2To, tk.wardHit2Life, tk.wardHit2Bright, true);
                        fx.CardGlow(si, tk.wardCardGlow);
                    }, FxShape.Star, tk.wardBright, 6, tk.wardBoltDelay);
                }
            }
        }

        /// <summary>A jagged lightning line from a to b made of short glowing segments that flicker out.</summary>
        static void Lightning(FxStage S, Vector2 a, Vector2 b, Color col)
        {
            var tk = Tuning<BoardLookTuning>.I;
            const int segs = 7;
            var pts = new Vector2[segs + 1]; var dir = b - a; var nrm = new Vector2(-dir.y, dir.x).normalized;
            for (int i = 0; i <= segs; i++) pts[i] = Vector2.Lerp(a, b, i / (float)segs) + (i == 0 || i == segs ? Vector2.zero : nrm * Fx.Rand(-tk.lightningJitter, tk.lightningJitter));
            var tex = FxTex.Get(FxShape.Dot);
            for (int i = 0; i < segs; i++)
            {
                var p0 = pts[i]; var p1 = pts[i + 1]; var d = p1 - p0; float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                for (int layer = 0; layer < 2; layer++)
                {
                    bool coreLine = layer == 1;
                    var it0 = S.Sprite(FxLayer.Travel, tex, (p0 + p1) / 2, new Vector2(d.magnitude + 20, coreLine ? tk.lightningCore : tk.lightningBody), Fx.Hdr(col, 0), FxMat.Add(coreLine ? tk.lightningCoreBright : tk.lightningBright), tk.lightningLife, (it, p) =>
                    {
                        float flick = p < 0.5f ? 1 : ((int)(p * 20) & 1) == 0 ? 0.8f : 0.3f;
                        it.img.color = Fx.Hdr(coreLine ? Color.white : col, flick * (1 - Ease.InQuad(p)));
                    });
                    it0.rt.localRotation = Quaternion.Euler(0, 0, ang);
                }
            }
        }

        // ================================================================== frost

        /// <summary>
        /// An ice crystal flies from the boss on an arc, spinning to face its flight, and lands on cell j exactly at
        /// <paramref name="delay"/> (real seconds, matching HideIce) with a frost ring, shards and glints.
        /// </summary>
        public static void Frost(BoardFx b, int j, float delay, HeroesPalette.BossCols pal)
        {
            var fx = b.Host; var S = fx != null ? fx.S : null;
            if (S == null || j < 0 || j >= 25) return;
            var tk = Tuning<BoardLookTuning>.I;
            var IceCol = tk.iceColour;
            var to = HeroesFx.Cell(j); var from = fx.BossCentre;
            var tint = pal != null ? Color.Lerp(pal.second, IceCol, tk.iceMix) : IceCol;
            if (delay < tk.frostInstant) { FrostLand(S, to, tint); return; }
            float travel = Mathf.Min(tk.frostTravelMax, delay), start = delay - travel;
            float arc = tk.frostArc, cFrom = tk.crystalFrom, cTo = tk.crystalTo;
            Vector2 Pos(float t) { float e = Ease.InQuad(t) * 0.6f + t * 0.4f; var q = Vector2.Lerp(from, to, e); q.y += arc * 4 * e * (1 - e); return q; }
            // trail (Bolt eases the same way, so the crystal rides its head); its arrival is the landing
            Fx.Bolt(FxLayer.Travel, from, to, tint, travel, tk.frostBoltWidth, arc, () => FrostLand(S, to, tint), FxShape.Flake, tk.frostBoltBright, 8, start, true, true);
            S.Sprite(FxLayer.Travel, BoardLookGems.Ice(), from, tk.crystalSize, Color.white, FxMat.Alpha(tk.crystalBright), travel, (it, p) =>
            {
                var at = Pos(p); var v = Pos(Mathf.Min(1, p + 0.02f)) - Pos(Mathf.Max(0, p - 0.02f));
                it.rt.anchoredPosition = at;
                if (v.sqrMagnitude > 0.01f) it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg + 90);
                it.rt.localScale = Vector3.one * Mathf.Lerp(cFrom, cTo, p);
            }, start, true);
        }

        static void FrostLand(FxStage S, Vector2 to, Color tint)
        {
            var tk = Tuning<BoardLookTuning>.I; var IceCol = tk.iceColour;
            float turn = tk.landFlakeTurn, flakeFrom = tk.landFlakeFrom, flakeGrow = tk.landFlakeGrow, flakeBump = tk.landFlakeBump;
            Fx.Glow(FxLayer.BoardFx, to, Color.white, tk.landGlowSize, tk.landGlowLife, tk.landGlowBright);
            Fx.Ring(FxLayer.BoardFx, to, tint, tk.landRingFrom, tk.landRingTo, tk.landRingLife, tk.landRingBright);
            Fx.Ring(FxLayer.BoardFx, to, Color.white, tk.landRing2From, tk.landRing2To, tk.landRing2Life, tk.landRing2Bright, true);
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Flake), to, Vector2.one * tk.landFlakeSize, Fx.Hdr(IceCol, 0), FxMat.Add(tk.landFlakeBright), tk.landFlakeLife, (it, p) =>
            {
                it.rt.localRotation = Quaternion.Euler(0, 0, turn * p);
                it.rt.sizeDelta = Vector2.one * (flakeFrom + flakeGrow * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(IceCol, Ease.Bump(p, flakeBump));
            }, 0, true);
            var sh = Fx.Shards(IceCol, Color.white).Count(tk.landShards); sh.sizeMin = tk.landShardMin; sh.sizeMax = tk.landShardMax; sh.angle = tk.landAngle; sh.arc = tk.landArc; sh.speedMin = tk.landSpeedMin; sh.speedMax = tk.landSpeedMax; sh.gravity = tk.landGravity;
            Fx.Emit(FxLayer.BoardFx, to, sh);
            var gl = Fx.Glints(Color.white, IceCol).Count(tk.landGlints); gl.radius = tk.landGlintRadius; gl.sizeMin = tk.landGlintMin; gl.sizeMax = tk.landGlintMax;
            Fx.Emit(FxLayer.BoardFx, to, gl);
        }

        // ================================================================== gems

        /// <summary>The gem sprite for colour c (0..4) and special sg (0 plain, 1 blast, 2 prism); null keeps the flat placeholder.</summary>
        public static Sprite Gem(int c, int sg) => BoardLookGems.Get(c, sg);

        // ================================================================== helpers

        static Vector2 Centroid(IReadOnlyList<int> cells)
        {
            var m = Vector2.zero; foreach (var j in cells) m += HeroesFx.Cell(j);
            return m / Mathf.Max(1, cells.Count);
        }
    }
}
