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
        const float BoardL = 40, BoardR = 1040;
        // where the board is now: fixed numbers here sent every upright beam and band over the heroes after the board moved down
        static float BoardT => HeroesFx.Cell(0).y + 100;
        static float BoardB => HeroesFx.Cell(24).y - 100;

        static Vector2 Centre => new Vector2((BoardL + BoardR) / 2, (BoardB + BoardT) / 2);
        /// <summary>The board's square in play px.</summary>
        internal static Rect Square => Rect.MinMaxRect(BoardL, BoardB, BoardR, BoardT);

        // ================================================================== match

        public static void Match(BoardFx b, GameEvent e)
        {
            var fx = b.Host; var S = fx != null ? fx.S : null; var cells = e.Ints("cells");
            if (S == null || cells == null || cells.Count == 0) { b.MatchBasic(e); return; }
            int c = Mathf.Clamp(e.Int("c"), 0, 4), n = Mathf.Max(cells.Count, e.Int("n")), chain = Mathf.Max(1, e.Int("chain")), slot = e.Int("slot");
            bool wounded = e.Bool("wounded"), alive = !e.Has("alive") || e.Bool("alive") || wounded;
            var tk = Tuning<BoardLookTuning>.I;
            float heat = Mathf.Clamp01((chain - 1) / tk.heatChains);                 // chain 1 = 0, chain 5+ = 1
            var core = HeroesPalette.Core(c); var glow = HeroesPalette.Glow(c);
            var hot = Color.Lerp(glow, Color.white, tk.chainWhite * heat);   // a long chain glows brighter, never white: its colour is what it says
            var mid = Centroid(cells);
            // a match that feeds a live ramp wears that ability's painted look in place of the drawn rings
            int dress = alive ? Dress(fx.G, c) : 0;

            // shards per cell grow with the match size and the chain (HTML 4, 6, 10, plus 2 from chain 3)
            int size = Mathf.Clamp(n - 3, 0, 2), steps = Mathf.Clamp(chain - 1, 0, 4);
            int shards = (n >= 5 ? tk.shards5 : n == 4 ? tk.shards4 : tk.shards3) + (chain >= 3 ? tk.shardsChain + tk.shardsChainStep * (chain - 3) : 0);
            shards = Mathf.Min(shards, tk.shardsCap);
            float swell = tk.swellBase + tk.swellStep * Mathf.Min(n - 3, 3) + tk.chainSwell * steps;
            var ladder = LadderTuning.On; float loud = ladder != null ? ladder.Match(n, chain) : 1;
            if (ladder != null) { shards = Mathf.Max(1, Mathf.RoundToInt(shards * loud)); swell *= loud; }
            for (int i = 0; i < cells.Count; i++)
            {
                float d = Vector2.Distance(HeroesFx.Cell(cells[i]), mid) / 200f * tk.matchStagger;
                // a match of 4 and up breaks in painted shards, a plain 3 keeps its small drawn chips
                bool broken = n >= 4 && GemBurst(S, HeroesFx.Cell(cells[i]), glow, tk.gemBurstCell + (n >= 5 ? tk.gemBurstStep : 0), d, i + c, tk);
                var chips = broken ? null : ShardBurst(c, shards, size, size + steps, tk);
                // dressed: the flat flash over the gem is cut right down, so the painting carries the cell
                Pop(b, S, cells[i], c, d, heat, 0, swell, null, chips, dress != 0 ? tk.dressFlash : 1f);
                PaintedSparks(S, cells[i], c, d, tk);
                if (dress != 0) DressCell(S, dress, cells[i], c, d, tk);
            }
            if (n == 3 && tk.threeSparks > 0 && loud >= 1)
            {
                var sp3 = Fx.Sparks(glow, core).Count(tk.threeSparks); sp3.radius = tk.threeSparkRadius; sp3.speedMin = tk.sparkSpeedMin; sp3.speedMax = tk.sparkSpeedMax * 1.2f; sp3.sizeMin = tk.sparkSizeMin; sp3.sizeMax = tk.sparkSizeMax; sp3.gravity = tk.sparkGravity; sp3.lifeMin = tk.sparkLifeMin; sp3.lifeMax = tk.sparkLifeMax;
                Fx.Emit(FxLayer.BoardFx, mid, sp3);
            }
            // a big group flashes as one soft glow in its gem colour over the cells it covers (an outline drew a plain box
            // round the row)
            if (n >= tk.outlineAt) GroupGlow(S, cells, glow, tk);
            // size and chain tags (HTML "x2 +15%"), and a dead colour's "down" or "revive"
            // the chain's share (+15% a step) has no tag of its own: it sat on the gems, and the chain counter says it
            int sm = e.Int("sm");
            if (sm > 1 || !alive || wounded)
            {
                string tag = !alive ? (e.Bool("rev") ? "revive" : "down") : wounded ? "half" : "x" + sm;
                // alive tags in gold with a dark edge so they read over a white ghost; a dead colour's tag stays grey
                var tagCol = alive ? tk.tagColour : new Color(0.53f, 0.58f, 0.67f);
                if (fx.Numbers != null)
                {
                    var at = HeroesFx.Cell(cells[0]) + new Vector2(0, tk.tagLift);
                    at.y = Mathf.Min(at.y, tk.tagTopY);   // a top row match: keep the tag on the board, off the hero strips
                    b.Tag(BoardFx.TagSize, () =>
                    {
                        if (alive) DamageNumbers.LabelPlate(S, at, DamageNumbers.LabelWidth(tag, tk.tagSize), tk.tagSize, glow, tk.tagLife, tk.tagRise);
                        if (alive) EdgedLabel(fx, tag, at, tagCol, tk.tagSize, tk.tagLife, tk.tagRise, tk.tagPop, tk.labelEdge, tk.tagEdgePx, tk.tagOutline);
                        else fx.Numbers.Pop(tag, at, tagCol, tk.tagSize, tk.tagLife, tk.tagRise, tk.tagPop, FxLayer.Numbers, 0, HeroesPalette.Shadow(c));
                    });
                }
            }

            if (n == 4)
            {
                Fx.ArtRing(FxLayer.BoardFx, mid, glow, tk.fourRingFrom, Mathf.Min(PaintRingMax, tk.fourRingTo), tk.fourRingLife, tk.fourRingBright + heat, false, 0, tk.artRingBright);
                if (dress != 0) DressGroup(S, dress, mid, c, tk);
                else Fx.ArtImpact(FxLayer.BoardFx, mid, core, tk.fourRing2To * 2, tk.fourRing2Life, tk.groupImpactBright);
                Fx.Glow(FxLayer.BoardFx, mid, core, tk.fourGlowSize, tk.fourGlowLife, tk.fourGlowBright);
                var burst = Fx.Sparks(glow, core).Count(tk.fourSparks); burst.radius = tk.fourRadius; burst.speedMin = tk.fourSpeedMin; burst.speedMax = tk.fourSpeedMax; burst.sizeMin = tk.fourSizeMin; burst.sizeMax = tk.fourSizeMax; burst.lifeMin = tk.fourLifeMin; burst.lifeMax = tk.fourLifeMax; burst.gravity = tk.fourGravity;
                Fx.Emit(FxLayer.BoardFx, mid, burst);
                fx.HoldFx(tk.fourHold);
            }
            else if (n >= 5)
            {
                // one soft glow in the gem's colour and one painted burst. Two glows, a flare and a burst on top of each other were a
                // white blob over four cells, just where the prism forms
                float less = Tuning<ElementFxTuning>.I.primeSize; bool burstArt = FxArt.Usable("fx-impact");
                Fx.Glow(FxLayer.BoardFx, mid, core, tk.fiveGlow2Size * less, tk.fiveGlow2Life, tk.fiveGlow2Bright, 0, tk.fiveGlow2Delay);
                if (!burstArt) Flare(S, mid, glow, tk.fiveFlareSize * less, tk.fiveFlareLife, tk.fiveFlareBright);
                Fx.ArtRing(FxLayer.BoardFx, mid, glow, tk.fiveRingFrom, tk.fiveRingTo, tk.fiveRingLife, tk.fiveRingBright, false, 0, tk.artRingBright);
                if (dress != 0) DressGroup(S, dress, mid, c, tk);
                else Fx.ArtImpact(FxLayer.BoardFx, mid, glow, tk.fiveRing2To * 3 * less, tk.fiveRing2Life, tk.groupImpactBright);
                var burst = Fx.Sparks(Color.Lerp(glow, Color.white, tk.fiveRing2White), glow).Count(tk.fiveSparks); burst.sizeMin = tk.fiveSizeMin; burst.sizeMax = tk.fiveSizeMax; burst.radius = tk.fiveRadius; burst.speedMin = tk.fiveSpeedMin; burst.speedMax = tk.fiveSpeedMax; burst.lifeMin = tk.fiveLifeMin; burst.lifeMax = tk.fiveLifeMax;
                Fx.Emit(FxLayer.BoardFx, mid, burst);
                if (ladder != null) { S.Shake(ladder.five.x); S.HitStop(ladder.five.y); } else S.Shake(1);
                fx.HoldFx(tk.fiveHold); S.PostPulse(tk.fivePulse);
            }

            if (chain >= 3) S.HitStop(1);
            if (chain >= 2)
            {
                // each further step glows brighter over its match, in its own colour (the counter beside the boss grows with
                // it, DamageNumbers.Chain). One ring a link, on a plain 3 only: a bigger match has its own. The match's shot
                // carries the light to the hero, so no second streak flies ahead of it
                int cc = Mathf.Min(chain, tk.chainCap);
                Fx.Glow(FxLayer.BoardFx, mid, hot, tk.chainBloomSize + tk.chainBloomStep * (cc - 2), tk.chainBloomLife, tk.chainBloomBright + tk.chainBloomBrightStep * (cc - 2));
                // and a moving link of light where it lands, bigger as the chain grows; the largest only on long chains, so it stays
                // rare. It shares the board's cap of two sheets (ElementFx.Gem): when the cap is full the glow above carries it alone
                string link = chain >= tk.chainSheet3At ? "flip-chain-3" : chain >= tk.chainSheet2At ? "flip-chain-2" : "flip-chain-1";
                Abilities.ElementFx.Gem(link, mid, (tk.chainSheetWidth + tk.chainSheetStep * (cc - 2)) * (ladder != null ? Mathf.Sqrt(loud) : 1), hot, Fx.Rand(0f, 360f));
                if (b.LinkFirst && n == 3 && chain >= tk.chainRingAt)
                    Fx.ArtRing(FxLayer.BoardFx, mid, hot, tk.chainRingFrom, Mathf.Min(PaintRingMax, tk.chainRingTo + tk.chainRingStep * cc), tk.chainRingLife, tk.chainRingBright + tk.chainRingHeat * heat, false, tk.chainRingDelay, tk.artRingBright);
                if (alive && slot >= 0 && slot < 5) fx.CardGlow(slot, tk.chainGlowBase + tk.chainGlowStep * cc);
            }
        }

        // ================================================================== ramp dress

        /// <summary>
        /// What a match of colour <paramref name="c"/> wears while it feeds a live ramp ability: 1 water, when Mirel's
        /// Undertow (swell) or Oska's Riptide (surge) is counting that colour, 2 ember, when a stoked burn of that colour (Pyra's Stoke) is on the
        /// boss, else 0. Read from the rules' state at the match, so it ends with the ramp or the burn. The dress swaps the drawn rings of the plain match for painted pieces (FxArt), with the soft painted ring
        /// as the fallback when a file is missing; nothing in it is a white line.
        /// </summary>
        internal static int Dress(Game g, int c)
        {
            if (g == null || c < 0 || c > 4) return 0;
            if (g.ramps != null) foreach (var r in g.ramps) if (r != null && r.C == c && (r.Kind == "swell" || r.Kind == "surge")) return 1;
            if (g.burns != null) foreach (var u in g.burns) if (u != null && u.C == c && u.Cap > 0 && u.Left > 0) return 2;
            return 0;
        }

        /// <summary>A painted picture that opens from half size and fades: white tint for a cut-out, the piece's own blend.</summary>
        static FxItem DressArt(FxStage S, Sprite sp, bool additive, Vector2 at, Vector3 sizeLifeAlpha, float delay, float turn = 0)
        {
            float size = sizeLifeAlpha.x, life = Mathf.Max(0.05f, sizeLifeAlpha.y), a0 = sizeLifeAlpha.z;
            var it0 = S.Sprite(FxLayer.BoardFx, sp, at, Vector2.one * size * 0.5f, new Color(1, 1, 1, 0), additive ? FxMat.Add(1.2f) : FxMat.Alpha(1f), life, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * size * (0.5f + 0.5f * Ease.OutCubic(p));
                it.img.color = new Color(1, 1, 1, a0 * Ease.Win(p, 0, 0.12f) * (1 - Ease.InQuad(Ease.Win(p, 0.4f, 1))));
            }, delay);
            if (it0 != null && turn != 0) it0.rt.localRotation = Quaternion.Euler(0, 0, turn);
            return it0;
        }

        /// <summary>
        /// One matched cell in the dress. Water throws up a painted crown and a few painted drops that fall back. Ember
        /// flares a painted burst, a flame tongue licks up from the cell and a few painted coals rise.
        /// </summary>
        static void DressCell(FxStage S, int dress, int j, int c, float delay, BoardLookTuning tk)
        {
            if (j < 0 || j >= 25) return;
            var at = HeroesFx.Cell(j); var glow = HeroesPalette.Glow(c); var core = HeroesPalette.Core(c);
            if (dress == 2)
            {
                var burst = FxArt.Pick("ember-burst");
                if (burst != null) DressArt(S, burst, true, at, tk.dressBurst, delay, Fx.Rand(0, 360));
                else Fx.ArtRing(FxLayer.BoardFx, at, glow, tk.threeRingFrom, tk.threeRingTo, tk.dressBurst.y, 1f, false, delay, 1f);
                var tongue = FxArt.Pick("ember-tongue", j);
                if (tongue != null)
                {
                    float w = tk.dressTongue.x, h = tk.dressTongue.y, life = Mathf.Max(0.05f, tk.dressTongue.z);
                    var it0 = S.Sprite(FxLayer.BoardFx, tongue, at + Vector2.down * 50, new Vector2(w, h * 0.4f), new Color(1, 1, 1, 0), FxMat.Add(1.2f), life, (it, p) =>
                    {
                        it.rt.sizeDelta = new Vector2(w * (1 - 0.25f * p), h * (0.4f + 0.6f * Ease.OutCubic(p)));
                        it.img.color = new Color(1, 1, 1, Ease.Bump(p, 0.25f));
                    }, delay);
                    if (it0 != null) it0.rt.pivot = new Vector2(0.5f, 0.08f);   // it grows up from its root
                }
                if (tk.dressCoals <= 0) return;
                var coals = new FxBurst { count = tk.dressCoals, lifeMin = 0.45f, lifeMax = 0.75f, speedMin = 120, speedMax = 320, sizeMin = tk.dressCoalSize.x * 0.5f, sizeMax = tk.dressCoalSize.y * 0.5f, radius = 40, angle = 90, arc = 80, gravity = -300, shape = FxShape.Glow, additive = true, intensity = 1.2f, sortOffset = tk.shardSort + 1 }.Cols(Color.Lerp(glow, Color.white, 0.3f), core);
                coals.Art("ember-coal", 1.2f, 2f);
                if (delay <= 0) Fx.Emit(FxLayer.BoardFx, at, coals); else S.After(delay, () => Fx.Emit(FxLayer.BoardFx, at, coals));
                return;
            }
            var crown = FxArt.Pick("tide-splash", 0);
            if (crown != null) DressArt(S, crown, false, at, tk.dressCrown, delay);
            else Fx.ArtRing(FxLayer.BoardFx, at, glow, tk.threeRingFrom, tk.threeRingTo, tk.dressCrown.y, 1f, false, delay, 1f);
            if (tk.dressDrops <= 0) return;
            var drops = new FxBurst { count = tk.dressDrops, lifeMin = 0.4f, lifeMax = 0.65f, speedMin = 260, speedMax = 560, sizeMin = tk.dressDropSize.x * 0.5f, sizeMax = tk.dressDropSize.y * 0.5f, radius = 40, angle = 90, arc = 110, gravity = 1500, shape = FxShape.Glow, additive = false, intensity = 1f, shrink = false, sortOffset = tk.shardSort + 1 }.Cols(Color.Lerp(glow, Color.white, 0.4f), core);
            drops.Art("tide-drop", 1f, 2f);
            if (delay <= 0) Fx.Emit(FxLayer.BoardFx, at, drops); else S.After(delay, () => Fx.Emit(FxLayer.BoardFx, at, drops));
        }

        /// <summary>A group of four or more (and a new special's slam) in the dress: one painted splash over its middle.</summary>
        internal static void DressGroup(FxStage S, int dress, Vector2 mid, int c, BoardLookTuning tk)
        {
            if (S == null) return;
            if (dress == 2)
            {
                if (Abilities.ElementFx.Blaze(FxLayer.BoardFx, mid, tk.dressBigBurst.x, tk.dressBigBurst.y, Fx.Rand(0, 360)) != null) return;
                var burst = FxArt.Pick("ember-burst");
                if (burst != null) DressArt(S, burst, true, mid, tk.dressBigBurst, 0, Fx.Rand(0, 360));
                else Fx.ArtRing(FxLayer.BoardFx, mid, HeroesPalette.Glow(c), tk.fourRing2From * 0.5f, Mathf.Min(240, tk.dressBigBurst.x * 0.5f), tk.dressBigBurst.y, 1f, false, 0, 1f);
                return;
            }
            var splash = FxArt.Pick("tide-splash", 3);
            if (splash != null) DressArt(S, splash, false, mid, tk.dressSplash, 0, Fx.Rand(0, 360));
            else Fx.ArtRing(FxLayer.BoardFx, mid, HeroesPalette.Glow(c), tk.fourRing2From * 0.5f, Mathf.Min(240, tk.dressSplash.x * 0.5f), tk.dressSplash.y, 1f, false, 0, 1f);
        }

        /// <summary>
        /// The largest radius the painted shockwave ring is drawn at: past 250 px Fx.ArtRing falls back to the drawn white
        /// line, which is what the board's effects should never show.
        /// </summary>
        internal const float PaintRingMax = 240f;

        // one small painted piece per gem colour, on square cells: coal, drop, leaf, glint, dusk shard
        static readonly string[] bits = { "ember-coal", "tide-drop", "grove-leaf", "sun-glint", "dusk-shard" };

        /// <summary>The small painted piece of gem colour <paramref name="c"/> (a coal, a drop, a leaf, a glint, a shard).</summary>
        internal static string Bit(int c) => bits[Mathf.Clamp(c, 0, 4)];

        /// <summary>
        /// The painted head of the orbs a match sends to its hero, or null for the drawn orb: the gem colour's own small piece
        /// (<see cref="Bit"/>), or a water drop or a coal while the match feeds a live ramp.
        /// <paramref name="additive"/> says which blend the picture wants; <paramref name="trails"/> is true when its
        /// top points away from the flight (a drop's tip), so the orb turns it to trail.
        /// </summary>
        public static Sprite OrbHead(Game g, int c, int i, out bool additive, out bool trails)
        {
            int dress = Dress(g, c);
            string name = dress == 1 ? "tide-drop" : dress == 2 ? "ember-coal" : Bit(c);
            additive = FxArt.Additive(name); trails = name == "tide-drop";
            return FxArt.Pick(name, i);
        }

        /// <summary>
        /// A gem's light on its way into another cell, painted: the colour's own small piece (<see cref="Bit"/>) shrinking
        /// as it goes, with a painted streak (fx-spark) behind it. The drawn comet stands in when a picture is missing.
        /// </summary>
        internal static void Mote(FxStage S, FxLayer layer, Vector2 from, Vector2 to, int c, Color col, float time, float size, float delay = 0)
        {
            if (S == null) return;
            var head = FxArt.Pick(Bit(c), Random.Range(0, 4)); var tail = FxArt.Pick("fx-spark", Random.Range(0, 4));
            if (head == null || tail == null) { Fx.Bolt(layer, from, to, col, time, size, 0, null, FxShape.Star, 2f, 3, delay, true, true); return; }
            var d = to - from; float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; bool drop = Bit(c) == "tide-drop";
            float At(float p) => Ease.InQuad(p) * 0.6f + p * 0.4f;
            var tl = S.Sprite(layer, tail, from, Vector2.zero, Fx.Hdr(col, 0), FxMat.Add(1.4f), time, (it, p) =>
            {
                float gone = d.magnitude * At(p), len = Mathf.Min(gone, size * 2.2f);
                it.rt.anchoredPosition = from + d * At(p);
                it.rt.sizeDelta = new Vector2(len, size * 0.5f);
                it.img.color = Fx.Hdr(col, 0.85f);
            }, delay, true);
            tl.rt.pivot = new Vector2(0, 0.5f); tl.rt.localRotation = Quaternion.Euler(0, 0, ang + 180);   // the painting's fat head leads
            var hd = S.Sprite(layer, head, from, Vector2.one * size, new Color(1, 1, 1, 0), FxArt.Additive(Bit(c)) ? FxMat.Add(1.3f) : FxMat.Alpha(1f), time, (it, p) =>
            {
                it.rt.anchoredPosition = from + d * At(p);
                it.rt.sizeDelta = Vector2.one * size * Mathf.Lerp(1f, 0.6f, p);
                it.img.color = new Color(1, 1, 1, Ease.Win(p, 0, 0.1f));
            }, delay, true);
            hd.rt.localRotation = Quaternion.Euler(0, 0, drop ? ang + 90 : Fx.Rand(0, 360));
        }

        /// <summary>
        /// One cleared gem: a copy of its sprite swells and fades while a lit silhouette of it flashes over the top, a
        /// soft core glow and a few sparks. The flash is white for flashWhiteTime (one or two frames), then the gem's own
        /// colour. <paramref name="heat"/> 0..1 makes it stronger (chain escalation), never whiter.
        /// </summary>
        internal static void Pop(BoardFx b, FxStage S, int j, int c, float delay, float heat, int sparks, float swell = 0.35f, Color? tint = null, FxBurst chips = null, float flashMul = 1f)
        {
            if (j < 0 || j >= 25 || c < 0 || c > 4) return;
            var tk = Tuning<BoardLookTuning>.I;
            var GemSize = new Vector2(tk.gemSize, tk.gemSize);
            var at = HeroesFx.Cell(j); var sp = Gem(c, 0);
            // the board cleared the gem already: hold a still copy until the wave reaches it
            if (delay > tk.holdMin) b.NotePop(j, S.Sprite(FxLayer.BoardFx, sp, at, GemSize, Color.white, FxMat.Alpha(1f), delay)); var core = HeroesPalette.Core(c); var glow = HeroesPalette.Glow(c);
            // the flash: a silhouette of the gem drawn over it in its own colour (or the tint), so the player sees which
            // colour broke. White only for the first frame or two: a chain used to flash every gem plain white from step 4
            bool calm = S.feel != null && S.feel.reducedMotion;
            var flash = tint ?? glow; float white = calm ? 0 : tk.flashWhite, whiteFor = Mathf.Max(0.001f, tk.flashWhiteTime);
            float flashSwell = tk.flashSwell, flashAlpha = Mathf.Min(0.9f, tk.flashSoftAlpha + tk.chainFlashGain * heat), flashBump = tk.flashBump, ghostA = tk.ghostAlpha;
            // squash then pop: the gem flattens and widens for the first part of its life, then swells out and fades
            float sq = calm ? 0 : tk.popSquash, sqPeak = Mathf.Clamp(tk.popSquashPeak, 0.05f, 0.9f);
            Vector3 Squash(float p, float sw)
            {
                float k = p < sqPeak ? Ease.OutQuad(p / sqPeak) : 1 - Ease.OutQuad((p - sqPeak) / (1 - sqPeak) * 2f);
                k = Mathf.Max(0, k) * sq;
                float grow = 1 + sw * Ease.OutCubic(Mathf.Clamp01((p - sqPeak * 0.5f) / (1 - sqPeak * 0.5f)));
                return new Vector3(grow * (1 + k), grow * (1 - k), 1);
            }
            b.NotePop(j, S.Sprite(FxLayer.BoardFx, sp, at, GemSize, Color.white, FxMat.Alpha(1f), tk.ghostLife, (it, p) =>
            {
                it.rt.localScale = Squash(p, swell);
                it.img.color = new Color(1, 1, 1, ghostA * (1 - Ease.InQuad(p)));
            }, delay));
            var flashMat = FxMat.Silhouette(tk.flashSoftBright, false);
            b.NotePop(j, S.Sprite(FxLayer.BoardFx, sp, at, GemSize, Fx.Hdr(flash, 0), flashMat, tk.flashLife, (it, p) =>
            {
                it.rt.localScale = Squash(p, swell * flashSwell);
                it.img.color = Fx.Hdr(it.age < whiteFor ? Color.Lerp(flash, Color.white, white) : flash, flashAlpha * flashMul * Ease.Bump(p, flashBump));
            }, delay));
            // under the pop: a painted burst in the gem colour (fx-impact, one of four drawings by cell), or the soft glow
            // when the painting is missing or popImpactSize is 0
            var under = tk.popImpactSize > 0 ? Fx.ArtImpact(FxLayer.BoardFx, at, glow, tk.popImpactSize + tk.popGlowHeat * heat, tk.popImpactLife, tk.popImpactBright, delay, j % 4, tk.popImpactAlpha) : null;
            b.NotePop(j, under ?? Fx.Glow(FxLayer.BoardFx, at, glow, tk.popGlowSize + tk.popGlowHeat * heat, tk.popGlowLife, tk.popGlowBright + tk.popGlowBrightHeat * heat, delay));
            if (chips != null)
            {
                // one particle system per cell: the gem chips take the place of the sparks
                if (delay <= 0) Fx.Emit(FxLayer.BoardFx, at, chips); else S.After(delay, () => Fx.Emit(FxLayer.BoardFx, at, chips));
            }
            else if (sparks > 0)
            {
                var bu = Fx.Sparks(glow, core).Count(sparks); bu.speedMin = tk.sparkSpeedMin; bu.speedMax = tk.sparkSpeedMax; bu.sizeMin = tk.sparkSizeMin; bu.sizeMax = tk.sparkSizeMax; bu.gravity = tk.sparkGravity; bu.lifeMin = tk.sparkLifeMin; bu.lifeMax = tk.sparkLifeMax;
                if (delay <= 0) Fx.Emit(FxLayer.BoardFx, at, bu); else S.After(delay, () => Fx.Emit(FxLayer.BoardFx, at, bu));
            }
        }

        /// <summary>
        /// A few long sparks in the gem's colour on one matched cell; none with paintedSparks 0. They are the painted
        /// fx-spark (four chunky streaks, redone 15 Dec); with the file missing they fall back to the drawn Spark shape.
        /// Matches only: blasts and board clears keep one system per cell.
        /// </summary>
        static void PaintedSparks(FxStage S, int j, int c, float delay, BoardLookTuning tk)
        {
            if (tk.paintedSparks <= 0 || j < 0 || j >= 25 || c < 0 || c > 4) return;
            var glow = HeroesPalette.Glow(c); var at = HeroesFx.Cell(j);
            var ps = Fx.Sparks(Color.Lerp(glow, Color.white, 0.35f), glow).Count(tk.paintedSparks);
            ps.additive = true; ps.intensity = tk.paintedSparkBright; ps.gravity = 0; ps.drag = 0.1f;
            ps.sizeMin = tk.paintedSparkSize.x; ps.sizeMax = tk.paintedSparkSize.y; ps.speedMin = tk.paintedSparkSpeed.x; ps.speedMax = tk.paintedSparkSpeed.y;
            ps.lifeMin = tk.paintedSparkLife.x; ps.lifeMax = tk.paintedSparkLife.y; ps.radius = 30; ps.sortOffset = tk.shardSort + 1;
            ps.Art("fx-spark", tk.paintedSparkBright);
            // the size range was set for the painting, a thin streak in a mostly empty cell; the drawn spark fills its quad
            if (ps.art == null) { ps.sizeMin *= tk.drawnSparkScale; ps.sizeMax *= tk.drawnSparkScale; }
            if (delay <= 0) Fx.Emit(FxLayer.BoardFx, at, ps); else S.After(delay, () => Fx.Emit(FxLayer.BoardFx, at, ps));
        }

        /// <summary>
        /// Gem chips for one popped cell: lit chunks in the gem's colours that fly out and fall. <paramref name="sizeStep"/>
        /// and <paramref name="speedStep"/> (match size and chain steps) make them bigger and faster.
        /// </summary>
        static FxBurst ShardBurst(int c, int count, int sizeStep, int speedStep, BoardLookTuning tk)
        {
            c = Mathf.Clamp(c, 0, 4);
            var glow = HeroesPalette.Glow(c); var core = HeroesPalette.Core(c);
            // the gem's own colours, drawn over (not added to) what is behind, one sort step above the pop ghost
            var b = Fx.Shards(glow, core).Count(count);
            float sp = 1 + tk.shardSpeedStep * speedStep, sz = tk.shardSizeStep * sizeStep;
            b.additive = tk.shardAdditive; b.sortOffset = tk.shardSort; b.intensity = tk.shardBright; b.radius = tk.shardRadius;
            b.sizeMin = tk.shardSizeMin + sz; b.sizeMax = tk.shardSizeMax + sz;
            b.speedMin = tk.shardSpeedMin * sp; b.speedMax = tk.shardSpeedMax * sp;
            b.gravity = tk.shardGravity; b.lifeMin = tk.shardLifeMin; b.lifeMax = tk.shardLifeMax;
            return b.Art(Bit(c), 1.1f, tk.bitScale);   // the colour's painted bits; the drawn triangles only without them
        }

        /// <summary>
        /// An outline round a group of cells, only its outer edges (HTML fxC_outline): a hard line over a soft wide one,
        /// full for half its life, then fading.
        /// </summary>
        /// <summary>
        /// One soft glow in the gem colour over a big group: a glow box over the cells' bounds plus groupGlowPad each side,
        /// added light at groupGlowAlpha that swells in and fades over groupGlowLife. No lines, so it never reads as a box.
        /// </summary>
        static void GroupGlow(FxStage S, IReadOnlyList<int> cells, Color col, BoardLookTuning tk)
        {
            if (S == null || cells == null || cells.Count == 0) return;
            Vector2 lo = new Vector2(1e5f, 1e5f), hi = new Vector2(-1e5f, -1e5f);
            foreach (int j in cells) { if (j < 0 || j >= 25) continue; var p = HeroesFx.Cell(j); lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
            if (hi.x < lo.x) return;
            var size = hi - lo + Vector2.one * (2 * tk.groupGlowPad);
            float a0 = tk.groupGlowAlpha;
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), (lo + hi) * 0.5f, size, Fx.Hdr(col, 0), FxMat.Add(tk.groupGlowBright), tk.groupGlowLife, (it, p) =>
            {
                it.rt.localScale = Vector3.one * (0.9f + 0.15f * Ease.OutCubic(p));
                it.img.color = Fx.Hdr(col, a0 * Ease.Bump(p, 0.2f));
            });
        }

        static void Outline(FxStage S, IReadOnlyList<int> cells, Color col, float delay, float alpha = 1f)
        {
            var tk = Tuning<BoardLookTuning>.I;
            var set = new HashSet<int>(cells);
            float life = tk.outlineLife, ga = tk.outlineGlowAlpha * alpha;
            var tex = FxTex.Get(FxShape.Square);
            foreach (int j in cells)
            {
                if (j < 0 || j >= 25) continue;
                int r = j / 5, c = j % 5; var p = HeroesFx.Cell(j);
                // row 0 is the top row: its top edge is +y
                if (r == 0 || !set.Contains(j - 5)) Edge(p + new Vector2(0, 100), true);
                if (r == 4 || !set.Contains(j + 5)) Edge(p + new Vector2(0, -100), true);
                if (c == 0 || !set.Contains(j - 1)) Edge(p + new Vector2(-100, 0), false);
                if (c == 4 || !set.Contains(j + 1)) Edge(p + new Vector2(100, 0), false);
            }
            void Edge(Vector2 at, bool horizontal)
            {
                for (int layer = 0; layer < 2; layer++)
                {
                    bool soft = layer == 0; float w = soft ? tk.outlineGlowWidth : tk.outlineWidth;
                    float a = soft ? ga : alpha;
                    var size = horizontal ? new Vector2(200 + w, w) : new Vector2(w, 200 + w);
                    S.Sprite(FxLayer.BoardFx, soft ? FxTex.Get(FxShape.Glow) : tex, at, size, Fx.Hdr(col, 0), FxMat.Add(tk.outlineBright), life, (it, p) =>
                        it.img.color = Fx.Hdr(col, a * (p < 0.5f ? 1 : 1 - (p - 0.5f) * 2)), delay);
                }
            }
        }

        /// <summary>A four-point star flare that turns a little and fades.</summary>
        static void Flare(FxStage S, Vector2 at, Color col, float size, float life, float intensity, float delay = 0, bool real = false)
        {
            var tk = Tuning<BoardLookTuning>.I;
            float turn = tk.flareTurn, startScale = tk.flareFrom, grow = tk.flareGrow, bump = tk.flareBump;
            // a painted burst (fx-impact, grey, takes the tint); the drawn star only without it
            var sp = FxArt.Or("fx-impact", Random.Range(0, 4), FxShape.Star, out bool painted);
            if (painted) { intensity = Mathf.Min(intensity, tk.flarePaintBright); size = Mathf.Min(size, tk.flarePaintMax); }
            S.Sprite(FxLayer.BoardFx, sp, at, Vector2.one * size, Fx.Hdr(col, 0), FxMat.Add(intensity), life, (it, p) =>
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
        public static void Blast(BoardFx b, GameEvent e, bool singleCentre = false)
        {
            var fx = b.Host; var S = fx != null ? fx.S : null;
            int at = e.Int("at"), kind = e.Int("kind"), k = Mathf.Clamp(e.Int("k"), 0, 4);
            // kind 5 is not a special gem going off: an ability cleared these cells (shatter), and it draws its own break
            if (kind == 5) { Abilities.ShatterSig.Break(b, e); return; }
            if (kind == 6 && Abilities.FathomDrop.Take(b) || kind == 7 && Abilities.FangEel.Snap(b, e)) return;   // Halda: her floor comes back up, her eel takes its gem
            if (kind == 6 && Abilities.FathomDrop.Take(b) || kind == 7 && Abilities.FangEel.Snap(b, e)) return;   // Halda: her floor comes back up, her eel takes its gem
            if (kind == 6) { Abilities.WashSig.Wave(b, e); return; }   // wash: the bottom rows, its own wave
            if (kind == 7 && Abilities.DiveShark.Break(b, e)) return;   // Dive: the gems her shark has bitten through
            if (kind == 7 && Abilities.ShadeCut.Break(b, e)) return;   // Afterimage: the gems in her shadows fall in two
            if (S == null || at < 0 || at >= 25 || kind < 1 || kind > 4) { b.BlastBasic(e); return; }
            var cells = e.Ints("cells"); var ks = e.Ints("ks");
            var p = HeroesFx.Cell(at);
            var tk = Tuning<BoardLookTuning>.I;
            var fire = tk.fire; var kg = HeroesPalette.Glow(k);
            float Sweep = tk.sweep, MaxStagger = tk.maxStagger;
            int count = cells != null ? cells.Count : 0;
            // a light sheet of the gem's own colour, at gem size, in place of the soft glow and the painted burst that stood there:
            // fire, a flat blue sweep, an upright green one, a flash, wisps. One for a blast gem, two that cross for a wide one, a
            // flash for the whole board. A prism's are bolts on the gems it takes, below. Light only, so no gem is ever covered,
            // and two at most at any moment (ElementFx.Gem); a blast past that has its beams and bits, not the old glow
            var ek = Tuning<ElementFxTuning>.I; float tilt = Fx.Rand(-15, 15); var kc0 = HeroesPalette.Core(k);
            string sheet = kind == 4 ? "flip-light-flash" : kind == 2 ? "flip-lightning-strike" : ek.blastSheet[k];
            bool live = FxArt.Usable(sheet); var sheetTint = FxArt.Tintable(sheet) ? kg : Color.white;
            if (kind == 4) Abilities.ElementFx.Gem(sheet, p, ek.clearFlash, Color.white, tilt);
            else if (kind != 2)
            {
                float turn = ek.blastTurn[k] + tilt, wide = kind == 3 ? ek.blastSweep.y : ek.blastSweep.x, foot = k == Abilities.ElementFx.Shadow ? 0.3f : 0.5f;
                Abilities.ElementFx.Gem(sheet, p, wide, sheetTint, turn, kind == 1 && at % 2 == 1, foot);
                if (kind == 3) Abilities.ElementFx.Gem(sheet, p, wide, sheetTint, turn + 180, false, foot);
            }
            // and the colour's own bits fly off every cell it takes, in one system, in place of the glass chips and the sparks
            bool bitsFly = kind != 4 && count > 0 && FxArt.Usable(Bit(k));
            if (bitsFly && !Abilities.ElementFx.Calm)
            {
                var from = new List<Vector2>(); foreach (int j in cells) if (j >= 0 && j < 25) from.Add(HeroesFx.Cell(j));
                Fx.EmitAt(FxLayer.BoardFx, from, ShardBurst(k, ek.blastBits.x, 2, 2, tk), ek.blastBits.y);
            }

            switch (kind)
            {
                case 1:
                    {
                        var col = kg;
                        if (!live) Fx.Glow(FxLayer.BoardFx, p, col, tk.b1GlowSize, tk.b1GlowLife, tk.b1GlowBright, 0, tk.b1GlowDelay);
                        for (int a = 0; a < 4; a++) Beam(S, p, a * 90, EdgeDist(p, a), col, tk.b1Beam);
                        // weight: a soft band of light along the row and column, chunks thrown from the origin. No ring (it stood over
                        // the gems as a clear bubble) and no afterglow (it lay under the next link)
                        // bands in the gem's own colour drawn over the board (not added), so they keep it instead of going white
                        Band(S, new Vector2((BoardL + BoardR) / 2, p.y), new Vector2((BoardR - BoardL) * 0.75f, tk.b1BandWidth), true, kc0, tk.b1BandAlpha, true);
                        Band(S, new Vector2(p.x, (BoardB + BoardT) / 2), new Vector2(tk.b1BandWidth, (BoardT - BoardB) * 0.75f), false, kc0, tk.b1BandAlpha, true);   // the band opens to 1.4 times this, about the board
                        if (!bitsFly) OriginShards(S, p, col, kg, tk.b1Shards, tk);
                        S.Shake(tk.b1Shake); S.HitStop(tk.b1Stop);
                        // the name in gold with a dark edge on the Numbers layer, clear of the origin's ghost
                        var dn1 = Tuning<DamageNumbersTuning>.I;
                        b.Tag(BoardFx.TagBlast, () => EdgedLabel(fx, "Blast!", p + new Vector2(0, tk.b1StampLift), tk.b1LabelColour, tk.b1LabelSize, tk.stampLife, dn1.stampRise, dn1.stampPopFrom, tk.labelEdge, tk.b1LabelEdgePx, tk.tagOutline));
                        break;
                    }
                case 3:
                    {
                        var col = Color.Lerp(kc0, Color.white, tk.b3White);
                        if (!live) Fx.Glow(FxLayer.BoardFx, p, Color.Lerp(fire, Color.white, 0.3f), tk.b3GlowSize, tk.b3GlowLife, tk.b3GlowBright, 0, tk.b3GlowDelay);
                        Flare(S, p, kg, tk.b3FlareSize, tk.b3FlareLife, tk.b3FlareBright);
                        // a painted fire burst over the crossing in place of the drawn white ring
                        var boom = live ? null : FxArt.Pick("ember-burst");
                        if (boom != null) DressArt(S, boom, true, p, tk.b3Burst, 0, Fx.Rand(0, 360));
                        Band(S, new Vector2((BoardL + BoardR) / 2, p.y), new Vector2(BoardR - BoardL + tk.b3BandExtra, tk.b3BandWidth), true, col);
                        Band(S, new Vector2(p.x, (BoardB + BoardT) / 2), new Vector2(tk.b3BandWidth, BoardT - BoardB + tk.b3BandExtra), false, col);
                        for (int a = 0; a < 4; a++) Beam(S, p, a * 90, EdgeDist(p, a), Color.Lerp(col, Color.white, tk.b3BeamWhite), tk.b3Beam);
                        // the side rows and columns it also clears get their own beams, from the cell beside the origin
                        foreach (int side in new[] { -1, 1 })
                        {
                            var ph = p + new Vector2(0, side * 200); var pv = p + new Vector2(side * 200, 0);
                            if (ph.y > BoardB && ph.y < BoardT) { Beam(S, ph, 0, EdgeDist(ph, 0), col, tk.b3SideBeam); Beam(S, ph, 180, EdgeDist(ph, 2), col, tk.b3SideBeam); }
                            if (pv.x > BoardL && pv.x < BoardR) { Beam(S, pv, 90, EdgeDist(pv, 1), col, tk.b3SideBeam); Beam(S, pv, 270, EdgeDist(pv, 3), col, tk.b3SideBeam); }
                        }
                        if (!bitsFly) OriginShards(S, p, col, kg, tk.b3Shards, tk);
                        S.Shake(tk.b3Shake); S.HitStop(tk.b3Stop); S.PostPulse(tk.b3Pulse);
                        if (!singleCentre) Frame(fx, p, col, 1);
                        b.Tag(BoardFx.TagWide, () => Stamp(fx, p, "Wide blast!", col));
                        break;
                    }
                case 2:
                    {
                        // prism: a white-rainbow burst at the prism, then a quick ray to each gem of colour k
                        // the centre glow and flare in the colour the prism eats, kept low so they do not clip to white
                        if (!live) Fx.Glow(FxLayer.BoardFx, p, kg, tk.b2GlowSize, tk.b2GlowLife, tk.b2GlowBright, 0, tk.b2GlowDelay);
                        Flare(S, p, kg, tk.b2FlareSize, tk.b2FlareLife, tk.b2FlareBright);
                        int bolt0 = count > 0 && cells[0] == at ? 1 : 0, bolt1 = Mathf.Max(bolt0 + 1, count / 2);   // not on the prism itself
                        for (int i = 0; i < count; i++)
                        {
                            int j = cells[i]; var to = HeroesFx.Cell(j);
                            float t = Mathf.Min(MaxStagger, tk.b2RayBase + Vector2.Distance(to, p) / tk.prismRayDivisor);
                            // each ray in the colour of the gem it takes (b2RayMix below 1 leans it to a pastel rainbow)
                            int gk = Mathf.Clamp(ks != null && i < ks.Count ? ks[i] : k, 0, 4);
                            var gc = HeroesPalette.Glow(gk);
                            var hue = Color.HSVToRGB(Mathf.Repeat(i / (float)Mathf.Max(1, count) + 0.05f, 1), tk.b2RaySat, 1f);
                            var rc = Color.Lerp(hue, gc, tk.b2RayMix);
                            var body = Color.Lerp(hue, HeroesPalette.Core(gk), tk.b2RayMix);
                            // the gem colour's painted bit flies out, and a painted streak stays along its path for a moment
                            // (the pop's own painted burst marks the landing, so no ring there)
                            Mote(S, FxLayer.Travel, p, to, gk, rc, t, tk.b2RayWidth * 2);
                            Ray(S, p, to, rc, body, t);
                            // a small bolt strikes the first and the middle gem as the ray gets there; the others keep their pop
                            if (i == bolt0 || i == bolt1) Abilities.ElementFx.Gem("flip-lightning-strike", to, ek.prismBolt, gc, 0, i == bolt1, 0.16f, t);
                        }
                        if (!bitsFly) OriginShards(S, p, kg, HeroesPalette.Core(k), tk.prismShards, tk);
                        S.Shake(tk.b2Shake); S.HitStop(tk.b2Stop);
                        b.Tag(BoardFx.TagPrism, () => Stamp(fx, p, "Prism!", kg));
                        break;
                    }
                case 4:
                    {
                        // both prisms: the whole board goes white from the centre out in a rainbow wave
                        Fx.Glow(FxLayer.BoardFx, new Vector2((BoardL + BoardR) / 2, (BoardB + BoardT) / 2), Color.white, tk.b4WashSize, tk.b4WashLife, tk.b4WashBright, 0, tk.b4WashDelay);
                        if (!live) Fx.Glow(FxLayer.BoardFx, p, Color.white, tk.b4GlowSize, tk.b4GlowLife, tk.b4GlowBright, 0, tk.b4GlowDelay);
                        Flare(S, p, Color.white, tk.b4FlareSize, tk.b4FlareLife, tk.b4FlareBright);
                        // gold line rings drawn over the board (not added, so they stay gold), from the board centre so a
                        // 560 px ring stays between the boss panel and the hero names
                        var mid4 = new Vector2((BoardL + BoardR) / 2, (BoardB + BoardT) / 2);
                        LineRing(S, FxLayer.BoardFx, mid4, tk.b4RingColour, tk.b4RingFrom, Mathf.Min(tk.b4RingTo, tk.b4RingMax), tk.b4RingWidth, tk.b4RingLife, tk.b4RingAlpha, 0, false, FxMat.Alpha(tk.b4RingBright));
                        for (int r = 0; r < 3; r++) LineRing(S, FxLayer.BoardFx, mid4, tk.b4RingColour, tk.b4Ring2From, Mathf.Min(tk.b4Ring2To + tk.b4Ring2Step * r, tk.b4RingMax), tk.b4RingWidth, tk.b4Ring2Life, tk.b4RingAlpha, tk.b4Ring2Delay + r * tk.b4Ring2Gap, false, FxMat.Alpha(tk.b4Ring2Bright));
                        var burst = Fx.Glints(Color.white, tk.b4Glint).Count(tk.b4Glints); burst.radius = tk.b4GlintRadius; burst.speedMax = tk.b4GlintSpeed;
                        Fx.Emit(FxLayer.BoardFx, p, burst);
                        // top tier: spokes rush in to the origin, then every cell lights in a rainbow wave and the board throws chunks
                        Spokes(S, p);
                        var centre = new Vector2((BoardL + BoardR) / 2, (BoardB + BoardT) / 2);
                        for (int j = 0; j < 25; j++)
                        {
                            var cp = HeroesFx.Cell(j); float dist = Vector2.Distance(cp, p);
                            CellFlash(S, cp, Color.HSVToRGB(Mathf.Repeat(dist / tk.b4TintReach, 1), tk.b4TintSat + tk.b4CellSat, 1f), tk.b4SpokeLife + dist / tk.b4CellSweep);
                        }
                        var chunks = Fx.Shards(Color.white, tk.b4Glint).Count(tk.b4Shards); chunks.radius = tk.b4ShardRadius; chunks.additive = tk.shardAdditive; chunks.sortOffset = tk.shardSort; chunks.intensity = tk.shardBright;
                        chunks.sizeMin = tk.blastShardSizeMin; chunks.sizeMax = tk.blastShardSizeMax; chunks.speedMax = tk.blastShardSpeed;
                        // painted bursts as particles over the board, not one picture as large as it
                        if (FxArt.Usable("fx-gemshard")) { chunks.Count(tk.gemBurstBoard); chunks.sizeMin = tk.gemBurstCell * 0.5f; chunks.sizeMax = tk.gemBurstCell; chunks.speedMax = tk.blastShardSpeed * 0.5f; chunks.gravity = 0; chunks.Art("fx-gemshard", tk.gemBurstBright); }
                        // with the tumbling shard the chunks are solid bits of gem that turn as they fly, in the glint's colour
                        if (FxArt.Usable("flip-tumble-shard")) { chunks.Count(tk.b4Shards); chunks.sizeMin = tk.blastShardSizeMin * 1.6f; chunks.sizeMax = tk.blastShardSizeMax * 1.6f; chunks.speedMax = tk.blastShardSpeed; chunks.gravity = 1400; chunks.Cols(tk.b4Glint, tk.b4Glint); chunks.Flip("flip-tumble-shard", 1f); }
                        S.After(tk.b4SpokeLife, () => Fx.Emit(FxLayer.BoardFx, centre, chunks));
                        S.Shake(tk.b4Shake); S.HitStop(tk.b4Stop); S.PostPulse(tk.b4Pulse);
                        if (!singleCentre) Frame(fx, p, Color.white, 2);
                        // one name for the whole move, gold at the board centre (the fusion skips its own name for prism + prism):
                        // a dark plate behind it and a solid dark edge, so it holds over the white of the board
                        ClearName(b);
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
                if (kind == 4) tint = Color.HSVToRGB(Mathf.Repeat(dist / tk.b4TintReach, 1), tk.b4TintSat + tk.b4CellSat, 1f);   // the same rainbow as the cell wave
                int sparks = kind == 4 || bitsFly ? 0 : (i & 1) == 0 ? tk.blastPopSparks : 0;
                // the other cells throw gem chips instead, so it stays one particle system per cell
                var chips = kind == 4 || bitsFly || (i & 1) == 0 || count > tk.chipCellsMax || GemBurst(S, cp, HeroesPalette.Glow(Mathf.Clamp(kc, 0, 4)), tk.gemBurstCell, delay, i, tk) ? null : ShardBurst(kc, kind == 1 ? tk.shards3 : tk.shards4, 1, 2, tk);
                Pop(b, S, j, kc, delay, tk.blastPopHeat, sparks, tk.blastPopSwell, tint, chips);
            }
        }

        /// <summary>BOARD CLEAR over the middle of the board.</summary>
        internal static void ClearName(BoardFx b)
        {
            var fx = b.Host; if (fx.Numbers == null) return;
            var tk = Tuning<BoardLookTuning>.I; var dn = Tuning<DamageNumbersTuning>.I; var centre = Centre;
            b.Tag(BoardFx.TagClear, () =>
            {
                Plate(fx.S, centre, tk.b4PlateSize, tk.b4PlateColour, tk.b4LabelLife, dn.stampRise, dn);
                EdgedLabel(fx, "BOARD CLEAR", centre, tk.b4LabelColour, tk.b4LabelSize, tk.b4LabelLife, dn.stampRise, dn.stampPopFrom, tk.b4LabelEdge, tk.b4LabelEdgePx, tk.b4LabelOutline);
            });
        }

        internal static void SecondaryBlast(BoardFx b, GameEvent e)
        {
            var s = b.Host.S;
            int at = e.Int("at"), c = Mathf.Clamp(e.Int("k"), 0, 4);
            var cells = e.Ints("cells");
            if (at < 0 || at >= 25 || cells == null) return;
            var k = Tuning<HitFeelTuning>.I;
            var atPx = HeroesFx.Cell(at);
            var colour = HeroesPalette.Glow(c);
            float life = k.Duration(k.starLife);
            float radius = k.starRingTo * k.starSmallRing;
            if (s.feel.reducedMotion)
            {
                s.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.RingThin), atPx, Vector2.one * (radius * 2),
                    Fx.Hdr(colour, k.starSmallAlpha), FxMat.Add(k.starRingBright), life);
                return;
            }
            Fx.Ring(FxLayer.BoardFx, atPx, colour, k.starRingFrom, radius, life, k.starSmallAlpha);
            var tk = Tuning<BoardLookTuning>.I;
            var points = new List<Vector2>();
            foreach (int j in cells) if (j >= 0 && j < 25) points.Add(HeroesFx.Cell(j));
            var dust = ShardBurst(c, Mathf.Max(1, Mathf.RoundToInt(tk.shards3 * k.starSmallBits)), 1, 2, tk);
            Fx.EmitAt(FxLayer.BoardFx, points, dust, k.starSmallParticleCap);
        }

        /// <summary>An impact frame for a heavy blast (HTML fxImpactFrame n 1 or 2), stroked in the blast colour.</summary>
        static void Frame(HeroesFx fx, Vector2 p, Color stroke, int frames)
        {
            // a light fill and no white boss cut-out: a wide blast or a board clear never hides the board or the heroes
            var tk = Tuning<BoardLookTuning>.I;
            Fx.ImpactFrame(tk.frameDark, p, stroke, null, frames, false, tk.frameFill);
        }

        /// <summary>The blast's name stamped over its origin (HTML text "Blast!", "Wide blast!", "Prism!", "Board clear!").</summary>
        internal static void Stamp(HeroesFx fx, Vector2 p, string text, Color edge, float lift = -1)
        {
            if (fx.Numbers == null) return;
            var tk = Tuning<BoardLookTuning>.I; var dn = Tuning<DamageNumbersTuning>.I;
            // gold with a solid dark edge, as "Blast!": white on the white of the burst could not be read
            float size = text == "Board clear!" ? tk.stampBigSize : tk.stampSize;
            var at = p + new Vector2(0, lift >= 0 ? lift : tk.stampLift); at.y = Mathf.Min(at.y, tk.tagTopY - 20);   // on the board, off the ability names
            EdgedLabel(fx, text, at, tk.b1LabelColour, size, tk.stampLife, dn.stampRise, dn.stampPopFrom, Color.Lerp(edge, Color.black, Mathf.Max(tk.stampDark, 0.9f)), tk.b1LabelEdgePx, tk.tagOutline);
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
            // painted: one streak (fx-spark) in the blast's colour, its head at the tip; the drawn white bar and the star on
            // its end only stand in without the picture
            var tex = FxArt.Or("fx-spark", Mathf.RoundToInt(angDeg / 90f) & 3, FxShape.Streak, out bool painted);
            for (int layer = 0; layer < (painted ? 1 : 2); layer++)
            {
                bool coreLine = layer == 1;
                var b = S.Sprite(FxLayer.BoardFx, tex, p, new Vector2(1, width), Fx.Hdr(col, 0), FxMat.Add(painted ? tk.beamPaintBright : coreLine ? tk.beamCoreBright : tk.beamBright), life, (it, t) =>
                {
                    float g = Mathf.Clamp01(it.age / run), fade = Ease.Win(it.age, run * fadeAt, life);
                    it.rt.sizeDelta = new Vector2(Mathf.Max(1, (len + overshoot) * g), (coreLine ? width * coreShare : width) * (1 - thin * fade));
                    it.img.color = Fx.Hdr(coreLine ? Color.white : col, 1 - fade);
                });
                b.rt.pivot = new Vector2(painted ? 1 : 0, 0.5f); b.rt.localRotation = Quaternion.Euler(0, 0, painted ? angDeg + 180 : angDeg);
            }
            if (painted) return;
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Star), p, Vector2.one * tk.beamStarSize, Fx.Hdr(Color.white, 0), FxMat.Add(tk.beamStarBright), run + tk.beamStarExtra, (it, t) =>
            {
                float g = Mathf.Clamp01(it.age / run);
                it.rt.anchoredPosition = p + dir * len * g;
                it.img.color = Fx.Hdr(Color.Lerp(Color.white, col, 0.3f), 1 - Ease.Win(it.age, run, run + tk.beamStarExtra));
            });
        }

        /// <summary>
        /// A band across the board, opening along its long axis: a soft added glow (the wide cross), or with
        /// <paramref name="solid"/> a flat band drawn over the board at its full width in pixels (the blast gem), so its colour holds.
        /// </summary>
        static void Band(FxStage S, Vector2 centre, Vector2 size, bool horizontal, Color col, float alphaOverride = -1, bool solid = false)
        {
            var tk = Tuning<BoardLookTuning>.I;
            float open = tk.bandOpen, stretch = tk.bandStretch, narrow = tk.bandNarrow, alpha = alphaOverride >= 0 ? alphaOverride : tk.bandAlpha;
            // the square texture fills 0.9 of its quad, so the cross axis is grown to show the asked width
            if (solid) size = horizontal ? new Vector2(size.x, size.y / 0.9f) : new Vector2(size.x / 0.9f, size.y);
            S.Sprite(FxLayer.BoardFx, FxTex.Get(solid ? FxShape.Square : FxShape.Glow), centre, size, Fx.Hdr(col, 0), solid ? FxMat.Alpha(1f) : FxMat.Add(tk.bandBright), tk.bandLife, (it, p) =>
            {
                float g = Ease.OutCubic(Mathf.Clamp01(p / open));
                it.rt.sizeDelta = horizontal ? new Vector2(size.x * g * stretch, size.y * (1 - narrow * p)) : new Vector2(size.x * (1 - narrow * p), size.y * g * stretch);
                it.img.color = Fx.Hdr(col, alpha * (1 - Ease.InQuad(p)));
            });
        }

        /// <summary>
        /// The painted gem burst (fx-gemshard) in a gem colour: one picture that snaps open and fades, in place of a system of
        /// drawn shards. <paramref name="size"/> is its width in canvas px. False when the painting is missing.
        /// </summary>
        static bool GemBurst(FxStage S, Vector2 at, Color col, float size, float delay, int cell, BoardLookTuning tk)
        {
            var sp = size > 0 ? FxArt.Pick("fx-gemshard", cell) : null; if (sp == null || S == null) return false;
            float turn = Fx.Rand(-35f, 35f), aspect = FxArt.Aspect("fx-gemshard"); bool calm = S.feel != null && S.feel.reducedMotion;
            S.Sprite(FxLayer.BoardFx, sp, at, Vector2.zero, Fx.Hdr(col, 0), FxMat.Add(tk.gemBurstBright), tk.gemBurstLife, (it, p) =>
            {
                float s = size * (calm ? 1 : Mathf.Lerp(0.4f, 1.1f, Ease.OutCubic(p)));
                it.rt.sizeDelta = new Vector2(s, s / aspect);
                it.rt.localRotation = Quaternion.Euler(0, 0, calm ? turn : turn + 14 * p);
                it.img.color = Fx.Hdr(col, 1 - Ease.InQuad(p));
            }, delay);
            return true;
        }

        /// <summary>Big chunks thrown from a blast origin: one particle system.</summary>
        static void OriginShards(FxStage S, Vector2 p, Color a, Color b, int count, BoardLookTuning tk)
        {
            if (count <= 0) return;
            if (GemBurst(S, p, b, tk.gemBurstBlast, 0, Random.Range(0, 4), tk)) return;
            var sh = Fx.Shards(a, b).Count(count); sh.additive = tk.shardAdditive; sh.sortOffset = tk.shardSort; sh.intensity = tk.shardBright; sh.radius = tk.blastShardRadius;
            sh.sizeMin = tk.blastShardSizeMin; sh.sizeMax = tk.blastShardSizeMax; sh.speedMin = tk.blastShardSpeed * 0.45f; sh.speedMax = tk.blastShardSpeed;
            Fx.Emit(FxLayer.BoardFx, p, sh);
        }

        /// <summary>
        /// A prism ray drawn as a straight line from the prism to a gem, appearing as its bolt lands, holding, then fading:
        /// a body in the gem's core colour drawn over the board (not added, so it keeps its colour) and a thin added core.
        /// </summary>
        static void Ray(FxStage S, Vector2 from, Vector2 to, Color col, Color bodyCol, float delay)
        {
            var tk = Tuning<BoardLookTuning>.I;
            var d = to - from; float len = d.magnitude; if (len < 1) return;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, life = tk.rayLife, hold = tk.rayHold / Mathf.Max(0.01f, life), bodyA = tk.rayBodyAlpha;
            var spark = FxArt.Pick("fx-spark", Random.Range(0, 4));
            if (spark != null)
            {
                // one painted streak in the gem colour, its head on the gem
                var sr = S.Sprite(FxLayer.Travel, spark, (from + to) / 2, new Vector2(len, tk.rayPaintWidth), Fx.Hdr(col, 0), FxMat.Add(tk.beamPaintBright), life, (it, p) =>
                {
                    float k = p < hold ? 1 : 1 - Ease.InQuad((p - hold) / (1 - hold));
                    it.img.color = Fx.Hdr(col, k); it.rt.sizeDelta = new Vector2(len, tk.rayPaintWidth * (0.6f + 0.4f * k));
                }, delay);
                sr.rt.localRotation = Quaternion.Euler(0, 0, ang + 180);
                return;
            }
            var tex = FxTex.Get(FxShape.Dot); var coreCol = Color.Lerp(col, Color.white, tk.rayCoreWhite);
            for (int layer = 0; layer < 2; layer++)
            {
                bool core = layer == 1; float w = core ? tk.rayCore : tk.rayWidth;
                var it0 = S.Sprite(FxLayer.Travel, tex, (from + to) / 2, new Vector2(len + 20, w), Fx.Hdr(core ? coreCol : bodyCol, 0), core ? FxMat.Add(tk.rayCoreBright) : FxMat.Alpha(tk.rayBright), life, (it, p) =>
                {
                    float k = p < hold ? 1 : 1 - Ease.InQuad((p - hold) / (1 - hold));
                    it.img.color = core ? Fx.Hdr(coreCol, k) : Fx.Hdr(bodyCol, bodyA * k);
                    it.rt.sizeDelta = new Vector2(len + 20, w * (0.6f + 0.4f * k));
                }, delay);
                it0.rt.localRotation = Quaternion.Euler(0, 0, ang);
            }
        }

        /// <summary>Board clear lead-in (HTML 80 ms): white spokes rush in from a ring to the origin.</summary>
        static void Spokes(FxStage S, Vector2 p)
        {
            var tk = Tuning<BoardLookTuning>.I;
            int n = Mathf.Max(1, tk.b4Spokes); float r0 = tk.b4SpokeFrom, len = tk.b4SpokeLen, life = tk.b4SpokeLife;
            var tex = FxTex.Get(FxShape.Streak);
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n; var dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                var it0 = S.Sprite(FxLayer.BoardFx, tex, p + dir * r0, new Vector2(len, tk.b4SpokeWidth), Fx.Hdr(Color.white, 0), FxMat.Add(tk.b4SpokeBright), life, (it, q) =>
                {
                    it.rt.anchoredPosition = p + dir * (r0 * (1 - Ease.InQuad(q)) + 20);
                    it.img.color = Fx.Hdr(Color.white, 0.9f);
                });
                // the fat root leads inward
                it0.rt.pivot = new Vector2(0, 0.5f); it0.rt.localRotation = Quaternion.Euler(0, 0, a + 180);
            }
        }

        /// <summary>One cell of the board clear wave: a rounded square of light that flashes in and fades.</summary>
        static void CellFlash(FxStage S, Vector2 at, Color col, float delay)
        {
            var tk = Tuning<BoardLookTuning>.I;
            float a = tk.b4CellAlpha, size = tk.b4CellSize, white = tk.b4CellWhite;
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Square), at, Vector2.one * size, Fx.Hdr(col, 0), FxMat.Add(tk.b4CellBright), tk.b4CellLife, (it, p) =>
            {
                // the rainbow colour from the start, only a touch of white at the front of the wave
                it.img.color = Fx.Hdr(Color.Lerp(col, Color.white, white * (1 - p)), a * Ease.Bump(p, 0.15f));
                it.rt.sizeDelta = Vector2.one * size * (1.08f - 0.12f * p);
            }, delay);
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
            var ice = FxArt.Pick("rime-lance"); bool lance = ice != null;
            var body = lance ? new Vector2(tk.frostLanceLen * FxArt.Aspect("rime-lance"), tk.frostLanceLen) : tk.crystalSize;
            // the painted lance leaves a few frost puffs on its path: the straight trail read as a white rod over the gems.
            // Without the picture the drawn bolt carries it. Either way the arrival is the landing
            var puff = lance ? FxArt.Pick("fx-smoke", j) : null;
            if (puff == null) Fx.Bolt(FxLayer.Travel, from, to, tint, travel, tk.frostBoltWidth, arc, null, FxShape.Flake, tk.frostBoltBright, 8, start, true, true);
            else
                for (int i = 0; i < tk.frostPuffs; i++)
                {
                    // the puffs sit on the last stretch of the flight, over the board only
                    float f = Mathf.Lerp(0.45f, 0.92f, tk.frostPuffs < 2 ? 1 : i / (float)(tk.frostPuffs - 1)); var q = Pos(f);
                    float clear = StripClear(q.y, 0, tk); if (clear < 0.05f) continue;
                    float w = tk.frostPuffSize * (0.7f + 0.3f * f), turn = Fx.Rand(0, 360);
                    S.Sprite(FxLayer.Travel, FxArt.Pick("fx-smoke", i), q, Vector2.one * w, Fx.Hdr(tint, 0), FxMat.Alpha(1f), tk.frostPuffLife, (it, p) =>
                    {
                        it.rt.sizeDelta = Vector2.one * w * (0.7f + 0.7f * Ease.OutCubic(p)); it.rt.localRotation = Quaternion.Euler(0, 0, turn + 30 * p);
                        it.img.color = Fx.Hdr(tint, 0.5f * clear * Ease.Bump(p, 0.15f));
                    }, start + travel * f, true);
                }
            S.After(delay, () => FrostLand(S, to, tint), true);
            S.Sprite(FxLayer.Travel, lance ? ice : BoardLookGems.Ice(), from, body, Color.white, FxMat.Alpha(lance ? 1f : tk.crystalBright), travel, (it, p) =>
            {
                var at = Pos(p); var v = Pos(Mathf.Min(1, p + 0.02f)) - Pos(Mathf.Max(0, p - 0.02f));
                it.rt.anchoredPosition = at;
                it.img.color = new Color(1, 1, 1, StripClear(at.y, body.y * 0.35f, tk));   // gone while it crosses the names and health bars
                if (v.sqrMagnitude > 0.01f) it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg + 90);
                it.rt.localScale = Vector3.one * Mathf.Lerp(cFrom, cTo, p);
            }, start, true);
        }

        /// <summary>
        /// How much of a thing flying down to the board shows at height <paramref name="y"/>: nothing while it is over the
        /// strip of names, health and charge bars (so the numbers stay readable), all of it above and below. <paramref name="half"/>
        /// is the part of its length that must be clear of the strip.
        /// </summary>
        static float StripClear(float y, float half, BoardLookTuning tk)
        {
            float lo = tk.stripBand.x - half * 0.3f, hi = tk.stripBand.y + half, fade = Mathf.Max(1, tk.stripBand.z);
            return y >= hi ? Mathf.Clamp01((y - hi) / fade) : y <= lo ? Mathf.Clamp01((lo - y) / fade) : 0;
        }

        /// <summary>The landing: one ring that opens from the cell's rim, ice chips and glints, all gone inside 0.4 s. Nothing
        /// is drawn over the gem, because its colour is what the player needs to break the ice.</summary>
        static void FrostLand(FxStage S, Vector2 to, Color tint)
        {
            var tk = Tuning<BoardLookTuning>.I; var IceCol = tk.iceColour;
            Fx.ArtRing(FxLayer.BoardFx, to, tint, tk.landRimFrom, tk.landRimTo, tk.landRingLife, tk.landRingBright, false, 0, tk.artRingBright);
            var sh = Fx.Shards(IceCol, Color.white).Count(tk.landShards); sh.sizeMin = tk.landShardMin; sh.sizeMax = tk.landShardMax; sh.angle = tk.landAngle; sh.arc = tk.landArc; sh.speedMin = tk.landSpeedMin; sh.speedMax = tk.landSpeedMax; sh.gravity = tk.landGravity;
            sh.radius = tk.landChipRadius; sh.lifeMin = tk.landChipLife.x; sh.lifeMax = tk.landChipLife.y;
            sh.Art("rime-shard", 1f, tk.artShardScale);
            Fx.Emit(FxLayer.BoardFx, to, sh);
            var gl = Fx.Glints(Color.white, IceCol).Count(tk.landGlints); gl.radius = tk.landGlintRadius; gl.sizeMin = tk.landGlintMin; gl.sizeMax = tk.landGlintMax; gl.lifeMin = tk.landChipLife.x; gl.lifeMax = tk.landChipLife.y;
            Fx.Emit(FxLayer.BoardFx, to, gl);
        }

        // ================================================================== gems

        /// <summary>The gem sprite for colour c (0..4) and special sg (0 plain, 1 blast, 2 prism); null keeps the flat placeholder.</summary>
        public static Sprite Gem(int c, int sg) => BoardLookGems.Get(c, sg);

        // ================================================================== helpers

        /// <summary>
        /// A label with a solid dark edge: eight copies in <paramref name="edge"/> offset <paramref name="edgePx"/> canvas
        /// pixels round it, then the label on top, all on the Numbers layer so no board effect covers them.
        /// </summary>
        static void EdgedLabel(HeroesFx fx, string text, Vector2 at, Color col, float size, float life, float rise, float popFrom, Color edge, float edgePx, float outlineW)
        {
            if (fx == null || fx.Numbers == null) return;
            if (edgePx > 0)
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4;
                    fx.Numbers.Pop(text, at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * edgePx, edge, size, life, rise, popFrom, FxLayer.Numbers, 0, edge, outlineW);
                }
            fx.Numbers.Pop(text, at, col, size, life, rise, popFrom, FxLayer.Numbers, 0, edge, outlineW);
        }

        /// <summary>A dark plate on the Numbers layer behind a label, rising and fading with it (DamageNumbers.Pop timing).</summary>
        static void Plate(FxStage S, Vector2 at, Vector2 size, Color col, float life, float rise, DamageNumbersTuning dn)
        {
            if (S == null) return;
            float hold = Mathf.Max(dn.minHold, life - dn.fadeTime), a0 = col.a;
            // the square texture fills 0.9 of its quad
            S.Sprite(FxLayer.Numbers, FxTex.Get(FxShape.Square), at, size / 0.9f, col, FxMat.Alpha(1f), life, (it, p) =>
            {
                float out01 = Mathf.Clamp01((it.age - hold) / Mathf.Max(0.01f, life - hold));
                it.rt.anchoredPosition = at + new Vector2(0, rise * Ease.OutQuad(out01));
                it.img.color = Fx.Hdr(col, a0 * (1 - out01));
            }, 0, true);
        }

        /// <summary>
        /// A ring drawn as a line of short straight pieces, <paramref name="width"/> canvas pixels wide whatever its radius,
        /// growing from r0 to r1 and fading from <paramref name="alpha"/>. Alpha blended unless <paramref name="mat"/> says otherwise.
        /// </summary>
        internal static FxItem LineRing(FxStage S, FxLayer layer, Vector2 at, Color col, float r0, float r1, float width, float life, float alpha, float delay = 0, bool real = false, Material mat = null)
        {
            if (S == null) return null;
            int n = Mathf.Clamp(Mathf.CeilToInt(2 * Mathf.PI * Mathf.Max(r0, r1) / 40f), 16, 96);
            var g = S.Group(layer, at, life, null, delay, real);
            var segs = new UnityEngine.UI.Image[n]; var tex = FxTex.Get(FxShape.Square); var m = mat != null ? mat : FxMat.Alpha(1f);
            for (int i = 0; i < n; i++)
            {
                var o = new GameObject("ring", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
                var r = (RectTransform)o.transform; r.SetParent(g.rt, false);
                var im = o.GetComponent<UnityEngine.UI.Image>(); im.sprite = tex; im.material = m; im.raycastTarget = false; im.color = Fx.Hdr(col, 0);
                r.localRotation = Quaternion.Euler(0, 0, i * 360f / n + 90);
                segs[i] = im;
            }
            g.tick = (it, p) =>
            {
                float rad = Mathf.Lerp(r0, r1, Ease.OutCubic(p)), a = alpha * (1 - Ease.InQuad(p));
                // each piece is one chord of the circle plus a pixel; the square texture fills 0.9 of its quad
                float chord = 2 * rad * Mathf.Sin(Mathf.PI / n) + 1;
                for (int i = 0; i < n; i++)
                {
                    float ang = i * 2 * Mathf.PI / n;
                    var r = segs[i].rectTransform;
                    r.anchoredPosition = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rad;
                    r.sizeDelta = new Vector2(chord / 0.9f, width / 0.9f);
                    segs[i].color = Fx.Hdr(col, a);
                }
            };
            return g;
        }

        static Vector2 Centroid(IReadOnlyList<int> cells)
        {
            var m = Vector2.zero; foreach (var j in cells) m += HeroesFx.Cell(j);
            return m / Mathf.Max(1, cells.Count);
        }
    }
}
