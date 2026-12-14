using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The presentation director. HeroesGame forwards every rules event here (<see cref="Play"/>), then calls
    /// <see cref="LateTick"/> once a frame before it redraws. It owns the board tweens, the cutscenes, the boss stage, the
    /// damage numbers and the displayed state: hero and boss bars that hold their old value until an effect's impact
    /// lands, and ice that stays hidden until its crystal arrives. It reads the game and never writes to it.
    /// </summary>
    public sealed class HeroesFx : MonoBehaviour
    {
        public static HeroesFx I { get; private set; }
        public HeroesGame game;
        public FxStage S;
        public Game G => game.Game;

        public readonly Shown shown = new Shown();
        public DamageNumbers Numbers { get; private set; }
        public BoardFx Board { get; private set; }
        public CutsceneDirector Cine { get; private set; }
        public BossStage Boss { get; private set; }
        public RareKit Rares { get; private set; }

        // ------------------------------------------------------------------ layout (play px, origin bottom-left)

        public const float W = 1080, H = 2400;
        /// <summary>Centre of board cell j (row 0 is the top row).</summary>
        public static Vector2 Cell(int j) => new Vector2(140 + (j % 5) * 200, 1500 - (j / 5) * 200);
        /// <summary>Centre of hero card <paramref name="slot"/>.</summary>
        public static Vector2 Card(int slot) => new Vector2(140 + slot * 200, 325);
        /// <summary>Top edge centre of a hero card, where incoming hits land.</summary>
        public static Vector2 CardTop(int slot) => new Vector2(140 + slot * 200, 540);
        public static readonly Vector2 BossHome = new Vector2(540, 1935);
        public Vector2 BossCentre => Boss != null && Boss.View != null ? Boss.View.Centre : BossHome;
        public RectTransform CardRect(int slot) => game.HeroRect(slot);
        public RectTransform CellRect(int j) => game.CellRect(j);
        public RectTransform PlayRect => game.PlayRect;

        // ------------------------------------------------------------------ card reactions (read by HeroesGame)

        sealed class CardFx { public Vector2 shove; public float shoveT, flashT, tintT, tintLen = 0.2f, tilt, glowT; }
        readonly CardFx[] cards = { new CardFx(), new CardFx(), new CardFx(), new CardFx(), new CardFx() };

        /// <summary>Shove offset for a card this frame (play px).</summary>
        public Vector2 CardOffset(int s) { var c = cards[s]; float k = c.shoveT > 0 ? Ease.OutCubic(c.shoveT / Tuning<HeroesFxTuning>.I.shoveTime) : 0; return c.shove * k; }
        public float CardTilt(int s) { var c = cards[s]; return c.shoveT > 0 ? c.tilt * (c.shoveT / Tuning<HeroesFxTuning>.I.shoveTime) : 0; }
        /// <summary>0..1 white flash amount.</summary>
        public float CardFlash(int s) => cards[s].flashT > 0 ? 1 : 0;
        /// <summary>0..1 red hurt tint.</summary>
        public float CardTint(int s) { var c = cards[s]; return c.tintT > 0 ? c.tintT / c.tintLen : 0; }

        /// <summary>
        /// A hit on a card: weight 0 light, 1 normal, 2 heavy (spec section 5). <paramref name="from"/> is where the hit
        /// came from (play px), so the card shoves away from it.
        /// </summary>
        public void CardHit(int s, int weight, Vector2 from)
        {
            if (s < 0 || s >= 5) return;
            var tk = Tuning<HeroesFxTuning>.I;
            var c = cards[s]; var at = CardTop(s);
            var dir = (at - from); dir = dir.sqrMagnitude > 1 ? dir.normalized : Vector2.down;
            float px = weight == 0 ? tk.shovePx.x : weight == 1 ? tk.shovePx.y : tk.shovePx.z;
            c.shove = dir * px; c.shoveT = tk.shoveTime; c.tilt = weight >= 2 ? (dir.x >= 0 ? -tk.tiltDeg : tk.tiltDeg) : 0;
            c.flashT = weight == 0 ? 0 : weight == 1 ? tk.flashTime.x : tk.flashTime.y;
            c.tintLen = c.tintT = weight == 0 ? tk.tintTime.x : weight == 1 ? tk.tintTime.y : tk.tintTime.z;
            if (weight > 0)
            {
                var acc = Boss != null && Boss.View != null ? Boss.View.pal.accent : Color.white;
                var b = Fx.Shards(acc, Color.Lerp(acc, Color.white, tk.shardWhite)).Count(weight == 1 ? tk.shards.x : tk.shards.y);
                b.angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg; b.arc = tk.shardArc;
                Fx.Emit(FxLayer.Impact, at, b);
                Fx.Glow(FxLayer.Impact, at, Color.Lerp(acc, Color.white, tk.hitGlowWhite), weight == 1 ? tk.hitGlowSize.x : tk.hitGlowSize.y, tk.hitGlowLife, tk.hitGlowBright);
            }
        }

        /// <summary>Lights a card's border for a moment (ability ready, buffs landing).</summary>
        public void CardGlow(int s, float t = 0.5f) { if (s >= 0 && s < 5) cards[s].glowT = Mathf.Max(cards[s].glowT, t); }
        public float CardGlowAmt(int s) => Mathf.Clamp01(cards[s].glowT / Tuning<HeroesFxTuning>.I.borderGlowFull);

        // ------------------------------------------------------------------ setup

        public static HeroesFx Create(HeroesGame game, FxStage stage)
        {
            var go = new GameObject("HeroesFx");
            var d = go.AddComponent<HeroesFx>();
            d.game = game; d.S = stage; I = d;
            if (stage != null) stage.IsPaused = () => d.game != null && d.game.Paused;   // effects stop with the game
            d.Numbers = new DamageNumbers(d);
            d.Board = new BoardFx(d);
            d.Cine = new CutsceneDirector(d);
            d.Boss = new BossStage(d);
            d.Rares = new RareKit(d);
            return d;
        }

        void OnDestroy() { if (I == this) I = null; }

        /// <summary>A new fight: drop every running effect and snap the displayed state to the game.</summary>
        public void ResetFight()
        {
            Cine.Abort();
            Cine.ResetHold();
            Board.Reset();
            Numbers.Reset();
            Boss.Reset();
            foreach (var c in cards) { c.shoveT = c.flashT = c.tintT = c.glowT = 0; }
            shown.Snap(G);
            matchesThisFrame.Clear();
            lossStarted = false; lossSeenAt = -1; attackKind = null;
            if (S != null) S.ClearLoss();
        }

        // ------------------------------------------------------------------ holds

        public static float Now => FxClock.RealT;
        const float MaxHold = 3f;

        /// <summary>Keep the boss bar at its current shown value for <paramref name="sec"/> real seconds.</summary>
        public void HoldBoss(float sec) => shown.bossHold = Mathf.Max(shown.bossHold, Now + Mathf.Min(sec, MaxHold));
        public void HoldHero(int s, float sec) { if (s >= 0 && s < 5) shown.heroHold[s] = Mathf.Max(shown.heroHold[s], Now + Mathf.Min(sec, MaxHold)); }
        public void HoldTeam(float sec) { for (int s = 0; s < 5; s++) HoldHero(s, sec); }
        /// <summary>Hide ice on cell j until <paramref name="sec"/> from now (its crystal lands then).</summary>
        public void HideIce(int j, float sec) { if (j >= 0 && j < 25) shown.iceReveal[j] = Now + Mathf.Min(sec, MaxHold); }
        public bool IceShown(int j) => G.ice[j] > 0 && Now >= shown.iceReveal[j];
        /// <summary>Hold a newly placed boss piece off the board until the placement beat lands.</summary>
        public void HidePiece(int j, float sec) { if (j >= 0 && j < 25) shown.pieceReveal[j] = Now + Mathf.Min(sec, MaxHold); }
        /// <summary>True when cell j has a piece and its placement beat has landed (the HUD draws pieces through this).</summary>
        public bool PieceShown(int j) => G.piece != null && j >= 0 && j < G.piece.Length && G.piece[j] != null && Now >= shown.pieceReveal[j];

        // ------------------------------------------------------------------ events

        /// <summary>A match played this frame, so the boss hit it causes can fly from it.</summary>
        public struct MatchInfo { public int c, n, slot; public Vector2 at; }
        readonly List<MatchInfo> matchesThisFrame = new List<MatchInfo>();
        /// <summary>When the current boss attack lands (real time) and the per-card stagger for sweeps.</summary>
        string attackKind; bool lossStarted; float lossSeenAt = -1;
        float attackLand = -1, attackStagger; bool attackSweep; int attackTarget = -1, attackWeight = 1;

        public void Play(GameEvent e)
        {
            try { PlayInner(e); }
            catch (System.Exception ex) { Debug.LogException(ex); }
        }

        void PlayInner(GameEvent e)
        {
            var tk = Tuning<HeroesFxTuning>.I;
            switch (e.T)
            {
                case "match":
                    {
                        var cells = e.Ints("cells"); int c = e.Int("c");
                        Vector2 at = Vector2.zero; if (cells != null && cells.Count > 0) { foreach (var j in cells) at += Cell(j); at /= cells.Count; }
                        matchesThisFrame.Add(new MatchInfo { c = c, n = e.Int("n"), slot = e.Int("slot"), at = at });
                        Board.Match(e);
                        break;
                    }
                case "blast": Board.Blast(e); break;
                case "spell": Board.Spell(e); break;
                case "fall": Board.Fall(e.Ints("fall")); break;
                case "born": Board.Born(e.Int("j"), e.Int("kind")); break;
                case "swap": Board.Swap(e.Int("a"), e.Int("b")); break;
                case "shuffle": Board.Shuffle(); break;
                case "fusion": Board.Fusion(e.Int("a"), e.Int("b"), e.Str("what")); break;
                case "thaw": Board.Thaw(); break;
                case "chain": Numbers.Chain(e.Int("n")); break;
                case "bosshit": BossHit(e); break;
                case "hurt": Hurt(e); break;
                case "guard": { int s = e.Int("slot"); CardGlow(s, tk.guardGlow); Fx.Ring(FxLayer.Impact, CardTop(s), HeroesPalette.Glow(3), tk.guardRingFrom, tk.guardRingTo, tk.guardRingLife, tk.guardRingBright); break; }
                case "cine": Rares.Cast(e.Int("slot")); Cine.Begin(e.Int("slot")); break;
                case "special": Cine.Special(e); break;
                case "teamup":
                    {
                        Cine.Teamup(e);
                        Fx.Flash(tk.teamupColour, tk.teamupFlash, tk.teamupFlashLife);
                        var slots = e.Ints("slots");
                        if (slots != null) foreach (var s in slots) if (s >= 0 && s < 5) Fx.Ring(FxLayer.Impact, Card(s), tk.teamupColour, tk.teamupRingFrom, tk.teamupRingTo, tk.teamupRingLife, tk.teamupRingBright);
                        break;
                    }
                case "bossatk":
                    {
                        string kind = e.Str("kind"); int target = e.Int("target"); bool sweep = e.Bool("sweep");
                        bool mega = kind == "mega";   // g.boss.Kind is already the next planned attack here
                        float land = Boss.Attack(kind, target, sweep, mega);
                        attackKind = kind; attackLand = Now + land; attackSweep = sweep || kind == "sweep" || kind == "drain"; attackStagger = tk.sweepStagger; attackTarget = target;
                        attackWeight = mega || kind == "slash" ? 2 : 1;
                        HoldTeam(land + (attackSweep ? tk.holdAfter.x : tk.holdAfter.y));
                        break;
                    }
                case "frost":
                    {
                        var cells = e.Ints("cells"); if (cells == null) break;
                        float baseT = Mathf.Max(0, attackLand - Now) + tk.frostLead;
                        if (attackKind == "frost") S.After(Mathf.Max(0, attackLand - Now), () => S.HitStop(1), true);   // the cast lands as H1 (other kinds carry their own)
                        for (int i = 0; i < cells.Count; i++) { float t = baseT + i * tk.frostStep; HideIce(cells[i], t); Board.FrostCrystal(cells[i], t, Boss.View != null ? Boss.View.pal : null); }
                        break;
                    }
                case "hush": Boss.Hush(e.Int("slot"), Mathf.Max(0, attackLand - Now)); break;
                case "drainall": Boss.DrainAll(Mathf.Max(0, attackLand - Now)); break;
                case "megabreak": Boss.MegaBreak(); break;
                case "megafizz": Boss.Fizz(); break;
                case "break": Boss.Break(e.Bool("mega")); break;
                case "ready": { int s = e.Int("slot"); CardGlow(s, tk.readyGlow); Fx.Ring(FxLayer.BoardFx, Card(s), HeroesPalette.Glow(e.Int("c")), tk.readyRingFrom, tk.readyRingTo, tk.readyRingLife, tk.readyRingBright); Rares.Ready(s); break; }
                case "down":
                    {
                        int s = e.Int("slot"); float d = Mathf.Max(0, attackLand - Now) + tk.downDelay;
                        S.After(d, () =>
                        {
                            Fx.Emit(FxLayer.Impact, Card(s), Fx.Smoke(tk.downSmoke)); Fx.Ring(FxLayer.Impact, Card(s), tk.downRing, tk.downRingFrom, tk.downRingTo, tk.downRingLife, tk.downRingBright);
                            // heroes.html fxB_hit: a downed card is H4, S4 and a one-frame impact frame on that card
                            DownBeat(s);
                        }, true);
                        break;
                    }
                case "unhush":
                    {
                        int s = e.Int("slot"), c = e.Int("c");
                        Fx.Ring(FxLayer.Impact, Card(s), HeroesPalette.Glow(c), tk.unhushRingFrom, tk.unhushRingTo, tk.unhushRingLife, tk.unhushRingBright);
                        Fx.Emit(FxLayer.Impact, Card(s), Fx.Glints(HeroesPalette.Core(c), HeroesPalette.Glow(c)));
                        break;
                    }
                case "rushhit": RushHit(); break;
                case "unban":
                    {
                        var g = HeroesPalette.Glow(e.Int("c"));
                        Fx.Ring(FxLayer.BoardFx, tk.unbanAt, g, tk.unbanRingFrom, tk.unbanRingTo, tk.unbanRingLife, tk.unbanRingBright, true);
                        Fx.Glow(FxLayer.BoardFx, tk.unbanAt, g, tk.unbanGlowSize, tk.unbanGlowLife, tk.unbanGlowBright);
                        break;
                    }
                case "places":
                    {
                        foreach (var s in new[] { e.Int("a"), e.Int("b") }) if (s >= 0 && s < 5) Fx.Ring(FxLayer.Impact, Card(s), Color.white, tk.placesRingFrom, tk.placesRingTo, tk.placesRingLife, tk.placesRingBright);
                        break;
                    }
                case "revive":
                    {
                        int s = e.Int("slot"); var g = HeroesPalette.Glow(3);
                        Fx.Ring(FxLayer.Impact, Card(s), g, tk.reviveRingFrom, tk.reviveRingTo, tk.reviveRingLife, tk.reviveRingBright); Fx.Emit(FxLayer.Impact, Card(s), Fx.Embers(g, HeroesPalette.Core(3)).Count(tk.reviveEmbers));
                        break;
                    }
                case "piece":
                    {
                        // a placement arrives before its bossatk, whose beat lands 0.2 s later (BossStage.Attack "piece")
                        if (e.Str("op") == "place") { float beat = tk.placeBeat; HidePiece(e.Int("j"), beat); Board.PlaceFlight(e, beat); S.After(beat, () => Board.Piece(e), true); }
                        else Board.Piece(e);
                        break;
                    }
            }
        }

        /// <summary>A hero card goes down (HTML fxB_hit): hit-stop H4, shake S4 and a one-frame impact frame on the card.</summary>
        void DownBeat(int s)
        {
            var v = Boss != null ? Boss.View : null;
            var tk = Tuning<HeroesFxTuning>.I;
            var fill = v != null ? v.pal.outline : tk.downFrame;
            var stroke = v != null ? v.pal.accent : Color.white;
            S.HitStop(tk.downStop); S.Shake(tk.downShake, Vector2.down);
            Fx.ImpactFrame(fill, CardTop(s), stroke, new[] { CardRect(s) }, 1);
        }

        /// <summary>The boss's Rush tick hit the whole team (HTML 'sweep' fx plus S3): a band sweeps across the cards.</summary>
        void RushHit()
        {
            var tk = Tuning<HeroesFxTuning>.I;
            var acc = Boss != null && Boss.View != null ? Boss.View.pal.accent : tk.rushColour;
            S.Shake(tk.rushShake, Vector2.right);
            var y = Card(0).y + tk.rushLift;
            float fromX = tk.rushFromX, toX = tk.rushToX;
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), new Vector2(fromX, y), tk.rushSize, acc, FxMat.Add(tk.rushBright), tk.rushLife, (it, p) =>
            {
                it.rt.anchoredPosition = new Vector2(Mathf.Lerp(fromX, toX, Ease.OutQuad(p)), y);
                it.img.color = Fx.Hdr(acc, acc.a * (1 - Ease.InQuad(p)));
            }, 0, true);
        }

        void BossHit(GameEvent e)
        {
            double d = e.Num("d"); int c = e.Int("c"); bool big = e.Bool("big"); int slot = e.Int("slot");
            if (Cine.TakesHit(e)) return;    // the cutscene shows its own impact and number
            var tk = Tuning<HeroesFxTuning>.I;
            // a match hit flies from its match to the boss as an orb, and the bar waits for it
            int mi = -1; for (int i = 0; i < matchesThisFrame.Count; i++) if (matchesThisFrame[i].c == c && matchesThisFrame[i].slot == slot) { mi = i; break; }
            if (mi >= 0)
            {
                var m = matchesThisFrame[mi]; matchesThisFrame.RemoveAt(mi);
                float travel = tk.orbTravel;
                HoldBoss(travel);
                var core = HeroesPalette.Core(c); var glow = HeroesPalette.Glow(c);
                var to = BossCentre + new Vector2(Fx.Rand(tk.orbJitterX.x, tk.orbJitterX.y), Fx.Rand(tk.orbJitterY.x, tk.orbJitterY.y));
                Fx.Bolt(FxLayer.Travel, m.at, to, glow, travel, tk.orbWidth + tk.orbWidthStep * Mathf.Min(m.n, 6), tk.orbArc * (m.at.x < 540 ? 1 : -1) * 0.5f, () =>
                {
                    Numbers.BossHit(d, c, big, to);
                    if (Boss.View != null) Boss.View.Hit(d, big, c);
                    Fx.Glow(FxLayer.Impact, to, core, big ? tk.orbGlowBig : tk.orbGlowSmall, tk.orbGlowLife, tk.orbGlowBright);
                    Fx.Emit(FxLayer.Impact, to, Fx.Sparks(core, glow).Count(big ? tk.orbSparksBig : tk.orbSparksSmall));
                    if (big) { S.Shake(tk.bigShake, Vector2.up); S.HitStop(1); }
                }, FxShape.Glow, tk.orbBright, 8, 0, true, true);
            }
            else
            {
                var at = BossCentre + new Vector2(Fx.Rand(-tk.plainJitter, tk.plainJitter), 0);
                Numbers.BossHit(d, c, big, at);
                if (Boss.View != null) Boss.View.Hit(d, big, c);
            }
            Boss.OnHit(d);
        }

        void Hurt(GameEvent e)
        {
            int s = e.Int("slot"); double d = e.Num("d"), blocked = e.Num("blocked"); double lost = e.Num("lost");
            if (s < 0 || s >= 5) return;
            float delay = 0;
            if (attackLand > Now)
            {
                delay = attackLand - Now;
                if (attackSweep) delay += attackStagger * s;
                else if (s != attackTarget) delay += Tuning<HeroesFxTuning>.I.guardLag;   // guard: lands on the guard card a beat later
            }
            int w = attackWeight; var from = BossCentre;
            HoldHero(s, delay);
            S.After(delay, () =>
            {
                CardHit(s, w, from);
                Rares.Hurt(s, w);
                Numbers.HeroHit(s, d, blocked, lost, w);
            }, true);
        }

        // ------------------------------------------------------------------ frame

        /// <summary>
        /// Rules hold, as the HTML cutscene director's cdTick/cdHold (heroes.html, CUTSCENE DIRECTOR): HeroesGame calls
        /// HoldTick once per unpaused frame with real seconds, then asks HoldRules before every fixed 1/60 rules step.
        /// True skips the step (the frame's leftover time is dropped, like the HTML). Holding steps changes no rule and no
        /// random draw, so parity and seeds never see it. Full mode (fast effects off, the default): hold A 0.9 s before
        /// the cine runs and hold B 0.3 s after the hit; fast mode holds nothing.
        /// </summary>
        public void HoldTick(float dt) { try { Cine.HoldTick(dt); } catch (System.Exception ex) { Debug.LogException(ex); } }
        /// <summary>See HoldTick. True: do not step the rules this frame. The state machine is in CutsceneDirector.</summary>
        public bool HoldRules() { try { return Cine.HoldRules(); } catch (System.Exception ex) { Debug.LogException(ex); return false; } }

        /// <summary>
        /// A boss beat has not reached recovery (HTML fxBusy): its attack has not landed plus a short follow-through, or
        /// a boss swap is playing. A full-mode cutscene waits for this (at most 2.5 s) before its lead-in starts.
        /// </summary>
        public bool BeatBusy => Now < attackLand + Tuning<HeroesFxTuning>.I.beatFollow || (Boss != null && Boss.InTransition);

        /// <summary>Called by HeroesGame after the frame's events, before it redraws from state.</summary>
        public void LateTick(float dt)
        {
            float rdt = FxClock.RealDt;
            foreach (var c in cards)
            {
                if (c.shoveT > 0) c.shoveT = Mathf.Max(0, c.shoveT - rdt);
                if (c.flashT > 0) c.flashT = Mathf.Max(0, c.flashT - rdt);
                if (c.tintT > 0) c.tintT = Mathf.Max(0, c.tintT - rdt);
                if (c.glowT > 0) c.glowT = Mathf.Max(0, c.glowT - rdt);
            }
            matchesThisFrame.Clear();
            Cine.Tick();
            Board.Tick(rdt);
            Boss.Tick(rdt);
            Rares.Tick(rdt);
            UpdateShown(rdt);
            Numbers.Tick(rdt);
        }

        /// <summary>HTML nextboss: a flash and a green ring on every card, held until the cutscene ended (it runs when the swap starts).</summary>
        void NextBossLook()
        {
            var tk = Tuning<HeroesFxTuning>.I;
            Fx.Flash(Color.white, tk.nextFlash, tk.nextFlashLife);
            for (int s = 0; s < 5; s++) Fx.Ring(FxLayer.Impact, Card(s), tk.nextRing, tk.nextRingFrom, tk.nextRingTo, tk.nextRingLife, tk.nextRingBright);
        }

        void UpdateShown(float rdt)
        {
            var g = G; float now = Now;
            var tk = Tuning<HeroesFxTuning>.I;
            // loss: after the killing beat reaches recovery the screen drains to grey (HTML fxDrawLoss); 2.5 s failsafe
            if (g.over && !g.won && !lossStarted)
            {
                if (lossSeenAt < 0) lossSeenAt = now;
                bool held = false; for (int s = 0; s < 5; s++) if (now < shown.heroHold[s]) held = true;
                if ((!BeatBusy && !Cine.Active && !held) || now - lossSeenAt > tk.lossFailsafe) { lossStarted = true; S.LossDrain(tk.lossDrain); }
            }
            // boss: hold, then follow; a new boss waits for the old one's death
            if (Boss.InTransition) { }
            else if (g.boss.D != shown.bossDef)
            {
                if (now >= shown.bossHold && !Cine.Active) { Boss.BeginTransition(); NextBossLook(); }
            }
            else if (now >= shown.bossHold)
            {
                shown.SetBoss(g.boss.Hp, g.boss.Max);
                if (g.over && g.won && !Boss.Dead && !Cine.Active) Boss.Die();
            }
            shown.DrainGhosts(rdt);
            for (int s = 0; s < 5 && s < g.team.Length; s++)
            {
                if (now < shown.heroHold[s]) continue;
                var h = g.team[s];
                double before = shown.hp[s];
                shown.SetHero(s, h.Hp, h.Max, h.Shield);
                if (h.Hp - before > 0.5 && before > 0 && shown.ready) Numbers.Heal(s, h.Hp - before);
            }
            shown.ready = true;
        }
    }

    /// <summary>
    /// What the bars show. Values follow the game except while held; drops leave a ghost segment that holds 0.3 s and
    /// drains over 0.25 s (spec section 5).
    /// </summary>
    public sealed class Shown
    {
        public BossDef bossDef; public int stage;
        public double bossHp, bossMax, bossGhost; float bossGhostHold;
        public readonly double[] hp = new double[5], max = new double[5], shield = new double[5], ghost = new double[5];
        readonly float[] ghostHold = new float[5];
        public float bossHold; public readonly float[] heroHold = new float[5];
        public readonly float[] iceReveal = new float[25], pieceReveal = new float[25];
        public bool ready;

        public void Snap(Game g)
        {
            bossDef = g.boss.D; stage = g.stage; bossHp = bossGhost = g.boss.Hp; bossMax = g.boss.Max; bossHold = 0;
            for (int s = 0; s < 5 && s < g.team.Length; s++) { hp[s] = ghost[s] = g.team[s].Hp; max[s] = g.team[s].Max; shield[s] = g.team[s].Shield; heroHold[s] = 0; }
            for (int j = 0; j < 25; j++) { iceReveal[j] = 0; pieceReveal[j] = 0; }
            ready = false;
        }

        public void SetBoss(double v, double m)
        {
            if (v < bossHp) { bossGhost = System.Math.Max(bossGhost, bossHp); bossGhostHold = 0.3f; }
            bossHp = v; bossMax = m; if (bossGhost < v) bossGhost = v;
        }

        public void SetHero(int s, double v, double m, double sh)
        {
            if (v < hp[s]) { ghost[s] = System.Math.Max(ghost[s], hp[s]); ghostHold[s] = 0.3f; }
            hp[s] = v; max[s] = m; shield[s] = sh; if (ghost[s] < v) ghost[s] = v;
        }

        public void DrainGhosts(float dt)
        {
            if (bossGhostHold > 0) bossGhostHold -= dt; else bossGhost = System.Math.Max(bossHp, bossGhost - bossMax * dt / 0.25 * 0.25);
            for (int s = 0; s < 5; s++)
            {
                if (ghostHold[s] > 0) ghostHold[s] -= dt;
                else ghost[s] = System.Math.Max(hp[s], ghost[s] - System.Math.Max(1, max[s]) * dt);
            }
        }
    }
}
