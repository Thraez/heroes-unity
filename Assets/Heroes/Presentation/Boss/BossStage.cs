using System;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// Owns the boss view and everything around it that is the same for every boss: the target marker (watch and lock
    /// brackets, whole-row bracket for sweeps), the mega charge ring with its break meter, silence and drain fallbacks,
    /// and the death-then-entrance transition when g.boss changes.
    /// </summary>
    public sealed partial class BossStage
    {
        readonly HeroesFx fx;
        public BossView View { get; private set; }
        public bool InTransition { get; private set; }
        public bool Dead { get; private set; }
        float defeatUntil, megaCancelledAt = -1, megaBrokeAt = -1;   // megaBrokeAt: the last BROKEN, in both effects modes
        FxItem megaWarningStamp;
        internal bool ShowingDefeat => BossView.EndingsEnabled && (!Dead || HeroesFx.Now < defeatUntil);
        RectTransform parent;
        static Dictionary<string, Type> views;

        // marker
        RectTransform marker; Image[] corners, cores; TextMeshProUGUI chip; Image chipBack, chipIcon;
        // aim line from the boss to the marked card: a solid bar at Fire, crawling dashes at Lock
        RectTransform aimRoot; Image aimSolid; Image[] aimDashes;
        string markState = ""; float markStateAt;
        // the beat that is showing (HTML fxPinBeat): set by Attack and Fizz, read by the marker and InFlight
        struct Beat { public string kind; public int target, guard; public bool sweep, mega; public float t0, hit, end; }
        Beat beat; bool beatOn;
        static BossStage current;
        // mega ring
        FlipGraphic chargeSwirl; RectTransform megaRoot, ringRoot, crackRoot; Image[] dots; bool megaWas;
        LinePool ringTrack, ringFill, ringCore, crackDark, crackWhite;
        float ringShown, megaOnAt, tickDt;
        // the second bracket pass a mega draws 12 px outside the first, and the moves-left number on the chip star
        Image[] corners2; TextMeshProUGUI chipNum;
        Vector2 markerLast, markerHalf; float markerLastAt = -9;
        // part 9 urgency: a wash over the marked card, bracket pings while locked, a punch when the countdown drops, and a
        // glow and a running bead on the locked aim line
        Image wash; Image[] pings; Image aimGlow, aimBead;
        int lastTimer = -1; float punchAt = -9;
        // guard (Orrin): the prediction made from the plan each frame (the rules have already dealt the hit by the time the
        // bossatk event arrives, so Attack reads the frame before), the shield chip and its sprites
        int planGuard = -1, planGuardFrom = -1; float planGuardAt = -9;
        RectTransform guardRoot; Image guardHex, guardArrow;
        static Sprite hexFillSp, hexRingSp, arrowSp;
        // hex and vulnerable: cracked glass over the boss body, rebuilt for each new view
        BossView glassView; RectTransform glassRoot; LinePool glassDark, glassWhite; Image glassGlow;
        // mega charge: the accent glow that steps up per segment, inward motes, and the ring cracks thickening after a hit
        Image chargeGlow; float moteAcc, lastCracks = -1, crackFlashAt = -9;
        // the boss's dark edge colour for the mega name stamp (heroes.html FXA_DK)
        static readonly Dictionary<string, Color> StampEdge = new Dictionary<string, Color>
        {
            { "The Hollow Colossus", new Color32(0x17, 0x3a, 0x20, 255) }, { "The Rime Warden", new Color32(0x10, 0x26, 0x4a, 255) },
            { "The Veil Tyrant", new Color32(0x4a, 0x34, 0x10, 255) }, { "The Cinder Swarm", new Color32(0x5a, 0x1a, 0x14, 255) },
            { "The Last Folio", new Color32(0x1c, 0x10, 0x30, 255) },
        };

        public BossStage(HeroesFx fx) { this.fx = fx; current = this; }

        int frostCells, frostThaw;
        /// <summary>The frost attack's cells and thaw, so the flight label can say "Frost! 3 gems iced for 3 moves".</summary>
        public void FrostCount(int cells, int thaw) { frostCells = cells; frostThaw = thaw; }

        /// <summary>
        /// The label of the attack whose beat is showing ("Strike on Mira!", "Hollow Crush!", "The mega fizzles"), worded like
        /// heroes.html fxBossLine, or null when no beat is showing. Read only: the HUD decides whether to show it.
        /// </summary>
        public static string InFlight => current != null ? current.FlightLabel() : null;

        static readonly Dictionary<string, string> KindName = new Dictionary<string, string>
        { { "strike", "Strike" }, { "sweep", "Sweep" }, { "frost", "Frost" }, { "slash", "Slash" }, { "silence", "Silence" }, { "drain", "Drain" }, { "spike", "Spike" }, { "veil", "Veil" } };

        /// <summary>
        /// The kind of the attack whose beat is showing ("strike", "mega", "piece"...), or null. The HUD's intent title
        /// should read this (through <see cref="KindTitle"/>) during a flight, not the next planned attack, or the box says
        /// FROST over "Sweep!".
        /// </summary>
        public static string InFlightKind => current != null && current.beatOn && HeroesFx.Now < current.beat.end ? current.beat.kind : null;

        /// <summary>
        /// True from the start of the last boss attack's beat until <paramref name="grace"/> seconds after it ends. The HUD
        /// keeps every "X in N" next-plan bubble away while it is true: the rules plan the next attack at the hit, so the
        /// bubble came back while the hit was still on screen (polish judge 3, round 5).
        /// </summary>
        public static bool AttackShowing(float grace) => current != null && current.beat.end > 0 && HeroesFx.Now >= current.beat.t0 && HeroesFx.Now < current.beat.end + grace;

        /// <summary>The intent-box title for an attack kind: the mega's own name for "mega", else the kind's word.</summary>
        public static string KindTitle(string kind)
        {
            if (string.IsNullOrEmpty(kind)) return "";
            if (kind == "mega" && current != null && current.G != null) return current.G.boss.D.Mega.Name ?? "Mega";
            if (kind == "fizzle") return "Fizzle";
            if (kind == "piece") return "Piece";
            return KindName.TryGetValue(kind, out var n) ? n : char.ToUpperInvariant(kind[0]) + kind.Substring(1);
        }
        // seconds from the hit to the end of the beat (FX_T end minus hit)
        static float Tail(string kind)
        {
            var t = Tuning<BossStageTuning>.I;
            switch (kind) { case "strike": return t.tailStrike; case "sweep": return t.tailSweep; case "frost": return t.tailFrost; case "slash": return t.tailSlash; case "silence": return t.tailSilence; case "drain": return t.tailDrain; case "mega": return t.tailMega; case "fizzle": return t.tailFizzle; default: return t.tailOther; }
        }

        string FlightLabel()
        {
            if (!beatOn || HeroesFx.Now >= beat.end) return null;
            if (beat.kind == "fizzle") return "The mega fizzles";
            if (beat.kind == "piece") return "The boss places a piece";
            if (beat.kind == "mega") return (G.boss.D.Mega.Name ?? "Mega") + "!";
            if (beat.kind == "frost" && frostCells > 0)
                return "Frost! " + frostCells + (frostCells == 1 ? " gem" : " gems") + " iced" + (frostThaw > 0 ? " for " + frostThaw + (frostThaw == 1 ? " move" : " moves") : "");
            string nm = "";
            if (!beat.sweep && beat.target >= 0 && beat.target < G.team.Length) { nm = G.team[beat.target].Name ?? ""; int i = nm.IndexOf(' '); if (i > 0) nm = nm.Substring(0, i); }
            string k = KindName.TryGetValue(beat.kind, out var n) ? n : "Attack";
            return k + (beat.sweep || nm.Length == 0 ? "!" : " on " + nm + "!");
        }

        /// <summary>
        /// Lab preview: plays the beats of a boss attack on the current view without touching the rules. kind is strike,
        /// sweep, open (the mega opening) or piece. False when there is no fight or no view.
        /// </summary>
        public static bool PreviewAttack(string kind)
        {
            var st = current;
            if (st == null || st.View == null || st.fx == null || st.fx.G == null || st.InTransition) return false;
            switch (kind)
            {
                case "strike": st.Attack("strike", 2, false, false); return true;
                case "sweep": st.Attack("sweep", -1, true, false); return true;
                case "open": st.Attack("mega", 2, st.G.boss.D.Mega.Kind == "sweep", true); return true;
                case "piece": st.Attack("piece", -1, false, false); return true;
            }
            return false;
        }
        FxStage S => fx.S;
        Game G => fx.G;

        public static BossView Make(string bossName)
        {
            if (views == null)
            {
                views = new Dictionary<string, Type>();
                foreach (var t in typeof(BossView).Assembly.GetTypes())
                    if (!t.IsAbstract && typeof(BossView).IsAssignableFrom(t) && t != typeof(PlaceholderBoss))
                        try { views[((BossView)Activator.CreateInstance(t)).BossName] = t; } catch (Exception e) { Debug.LogException(e); }
            }
            return views.TryGetValue(bossName, out var ty) ? (BossView)Activator.CreateInstance(ty) : new PlaceholderBoss();
        }
        public static bool Has(string bossName) { Make(bossName); return views.ContainsKey(bossName); }

        public void Reset()
        {
            if (parent == null) parent = fx.game.BossLayer;
            Swap(G.boss.D);
            InTransition = false; Dead = false; defeatUntil = 0; megaCancelledAt = -1; megaBrokeAt = -1; megaWarningStamp = null;
            // whatever the old fight's attack left behind: the beat, the guard prediction, the marker state, the mega ring
            beat = default; beatOn = false;
            planGuard = -1; planGuardFrom = -1; planGuardAt = -9;
            markState = ""; markStateAt = 0; markerLastAt = -9;
            lastTimer = -1; punchAt = -9;
            megaWas = false; ringShown = 0; megaOnAt = 0; lastCracks = -1; crackFlashAt = -9; moteAcc = 0;
            if (guardRoot != null) guardRoot.gameObject.SetActive(false);
            if (marker == null) BuildMarker();
            if (megaRoot == null) BuildMega();
        }

        void Swap(BossDef d)
        {
            View?.Destroy(); halfAt = -1;
            View = Make(d.Name);
            View.Init(fx, parent, d, HeroesFx.BossHome, 560);
        }

        public void BeginTransition()
        {
            InTransition = true;
            fx.shown.SetBoss(0, fx.shown.bossMax);
            View?.StopLife(); Loud(LadderTuning.On?.kill);
            float len = View != null ? View.Die() : 0.5f; StateIcon("boss-down");
            HeroesAudio.Play(SoundId.BossDeath); Haptics.Hit(6);
            S.After(len, () =>
            {
                Swap(G.boss.D);
                fx.shown.bossDef = G.boss.D; fx.shown.stage = G.stage; fx.shown.bossHp = fx.shown.bossGhost = G.boss.Hp; fx.shown.bossMax = G.boss.Max;
                View.Enter();
                fx.Numbers.Stamp(G.boss.D.Name.ToUpperInvariant(), new Vector2(540, HeroesFx.Card(2).y - 62), Color.Lerp(View.pal.accent, Color.white, 0.4f), 70, 1.3f, View.pal.outline);
                InTransition = false;
            }, true);
        }

        public void Die()
        {
            if (Dead) return;
            Dead = true;
            View?.StopLife(); Loud(LadderTuning.On?.kill);
            defeatUntil = HeroesFx.Now + (View?.Die() ?? 0);
            if (G.vault != null) return;   // the door opens: nobody died
            if (View != null && !BossView.EndingsEnabled) BossSheets.Death(View, fx.BossCentre);   // the Lab endings play their own sheet
            StateIcon("boss-down");
            HeroesAudio.Play(SoundId.BossDeath); Haptics.Hit(6);
        }

        /// <param name="ruled">The guard slot the rules named on the bossatk event (-1: nobody guards), or -2 when there is
        /// none (a preview): then the marker's prediction or the team now decides.</param>
        public float Attack(string kind, int target, bool sweep, bool mega, int ruled = -2)
        {
            if (View == null) return 0.3f;
            int guard = ruled >= -1 ? ruled : GuardOf(kind, target, mega);
            View.AtkKind = kind; View.AtkTarget = target; View.AtkMega = mega; View.AtkGuard = guard;
            float land;
            View.PoseAim(kind, target, sweep, mega);
            if (kind == "piece") { View.Key(new BossPose { dy = 12 }, 0.1f, 0.05f, 0.2f); land = 0.2f; }
            else land = View.Attack(kind, target, sweep, mega);
            bool row = sweep || kind == "sweep" || kind == "frost" || kind == "drain";
            View.PoseAttack(row, land);
            float t0 = HeroesFx.Now;
            frostCells = 0;
            beat = new Beat { kind = mega ? "mega" : kind, target = target, guard = guard, sweep = row, mega = mega, t0 = t0, hit = t0 + land, end = t0 + land + Tail(mega ? "mega" : kind) };
            beatOn = true;
            if (guard >= 0) GuardFlare(guard, land);
            if (mega) Gather(land);
            return land;
        }

        /// <summary>The boss's power draws in and snaps on the release: the sheet is started so its snap frame lands on <paramref name="land"/>, and played faster when the wind-up is shorter than the draw.</summary>
        void Gather(float land)
        {
            var f = FxArt.Flip("flip-gather"); if (f == null || land <= 0) return;
            var g = Tuning<BossSheetsTuning>.I.gather; float snap = g.y / f.fps, life = f.Length;
            if (land < snap) { life *= land / snap; snap = land; }
            var it = Fx.Flip(FxLayer.BoardFx, "flip-gather", HeroesFx.BossHome, g.x, life, View.ChargeGlowColour, 0, g.z, land - snap, true);
            if (it != null) it.rt.SetAsFirstSibling();
        }

        /// <summary>
        /// The guard slot that takes this attack, or -1, when the rules did not name it. Only strikes and strike megas are
        /// guarded. The rules have already applied the hit by then (the guard's health is the hit-after value), so the
        /// prediction the marker made on the frame before wins; a direct call (lab preview, tests) with no fresh prediction
        /// checks the team now.
        /// </summary>
        int GuardOf(string kind, int target, bool mega)
        {
            if (G == null || target < 0 || target >= 5) return -1;
            bool strikeLike = kind == "strike" || (mega && G.boss.D.Mega.Kind == "strike");
            if (!strikeLike) return -1;
            if (planGuardFrom == target && HeroesFx.Now - planGuardAt < 0.5f) return planGuard;
            return GuardFor(target);
        }

        /// <summary>heroes.html guard rule as the marker reads it: a living guard hero next to the target, above 30% health.</summary>
        int GuardFor(int target)
        {
            var team = G.team; if (team == null) return -1;
            foreach (int dd in new[] { -1, 1 })
            {
                int s = target + dd; if (s < 0 || s >= team.Length) continue;
                var x = team[s];
                if (x != null && x.Passive == "guard" && x.Hp > 0 && x.Hp > x.Max * 0.3) return s;
            }
            return -1;
        }

        /// <summary>
        /// The guard card flares a small violet shield hex where the shot bends in, from just before the hit (heroes.html
        /// fxA_over). Part 9 fix: 140 px, #B060FF at alpha 0.5 and brightness 1 (it was a 330 px ring at 2.6 that clipped to
        /// a white hexagon over the next card), with a soft glow of the same size at half that alpha.
        /// </summary>
        void GuardFlare(int slot, float land)
        {
            var k = Tuning<BossStageTuning>.I; EnsureGuardSprites();
            var at = HeroesFx.Card(slot); var col = k.guardFlareColour; float size = k.guardFlareSize, al = k.guardFlareAlpha;
            float delay = Mathf.Max(0, land - k.guardFlareLead);
            S.Sprite(FxLayer.Impact, hexRingSp, at, Vector2.one * size, Fx.Hdr(col, 0), FxMat.Add(k.guardFlareIntensity), k.guardFlareLife, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * size * (0.85f + 0.15f * Ease.OutCubic(p));   // grows to guardFlareSize, no more
                it.img.color = Fx.Hdr(col, al * (1 - p));
            }, delay, true);
            Fx.Glow(FxLayer.Impact, at, Fx.Hdr(col, al * 0.5f), size, k.guardFlareLife, k.guardFlareIntensity, delay);
        }

        public void OnHit(double d) { }

        /// <summary>The boss flinches: the player's ability hit, or the last link of a chain of 4 or more. It does so once a second at most.</summary>
        public void Flinch() { if (!Dead && !InTransition) View?.Flinch(); }
        /// <summary>The painted pose the boss shows now.</summary>
        public BossPoseId PoseNow => View != null ? View.PoseNow : BossPoseId.Base;

        public void Hush(int slot, float delay)
        {
            var col = View != null ? View.pal.second : new Color(0.8f, 0.4f, 0.7f);
            S.After(delay + 0.05f, () =>
            {
                Fx.Ring(FxLayer.Impact, HeroesFx.Card(slot), col, 160, 60, 0.35f, 3f);
                // the word on a plate on the name strip: at the card centre it lay across the face (polish round 5)
                fx.StatusPlate(slot, "SILENCED", View != null ? View.HushColour : col, View != null ? View.HushLife : 1.1f);
            }, true);
        }

        public void DrainAll(float delay)
        {
            var col = View != null ? View.pal.accent : Color.yellow;
            S.After(delay, () => { for (int s = 0; s < 5; s++) Fx.Bolt(FxLayer.Travel, HeroesFx.Card(s) + new Vector2(0, -150), fx.BossCentre, col, 0.3f, 40, 80, null, FxShape.Glow, 2.5f, 8, s * 0.04f, false, true); }, true);
        }

        public void MegaBreak()
        {
            bool distinct = BossView.EndingsEnabled;
            if (distinct)
            {
                if (megaCancelledAt == HeroesFx.Now) return;
                megaCancelledAt = HeroesFx.Now;
                HideMegaWarning();
            }
            megaBrokeAt = HeroesFx.Now;
            View?.OnMegaBreak();
            HeroesAudio.Play(SoundId.BossBreak); Haptics.Hit(6); HeroesAudio.PlayMusic(MusicId.Fight);
            if (!distinct) Fx.ImpactFrame(View != null ? View.pal.outline : Color.black, fx.BossCentre, Color.white, View?.Targets, 2);
            S.HitStop(3); Loud(LadderTuning.On?.mega);
            if (!distinct)
            {
                S.Shake(4);
                BreakPieces();
                if (View != null) BossSheets.MegaBreak(View, fx.BossCentre);
            }
            // a dark plate under the word: the break's own burst is white behind its middle letters
            DamageNumbers.LabelPlate(S, fx.BossCentre, DamageNumbers.LabelWidth("BROKEN", 110), 110, Color.black, 1.0f, Tuning<DamageNumbersTuning>.I.stampRise, false, 1.05f);
            fx.Numbers.Stamp("BROKEN", fx.BossCentre, Color.white, 110, 1.0f);
            StateIcon("mega-broken");
            if (!distinct) DropBrackets();
        }

        // the top steps of the loudness ladder: shake and freeze strength
        void Loud(Vector2Int? step) { if (step == null) return; S.Shake(step.Value.x); S.HitStop(step.Value.y); S.PostPulse(1f); S.Punch(fx.BossCentre, 1f); }

        void HideMegaWarning()
        {
            if (beatOn && beat.mega) beatOn = false;
            marker.gameObject.SetActive(false);
            aimOn = false;
            aimRoot.gameObject.SetActive(false);
            megaRoot.gameObject.SetActive(false);
            if (!fx.Cine.Active) S.vignetteHold = 0;
            foreach (var rim in lockRims) if (rim != null && rim.Alive) rim.go.SetActive(false);
            foreach (var glow in lockGlows) if (glow != null && glow.Alive) glow.go.SetActive(false);
            LockRim(-1, 0);
            if (megaWarningStamp != null && megaWarningStamp.Alive)
            {
                megaWarningStamp.go.SetActive(false);
                megaWarningStamp.life = megaWarningStamp.age;
            }
        }

        /// <summary>What a mega break throws: the boss's own painted stuff (bark, ice), or one painted burst of gem shards in its
        /// accent. The plain drawn shards only stand in when the paintings are missing.</summary>
        void BreakPieces()
        {
            var acc = View != null ? View.pal.accent : Color.white; var at = fx.BossCentre;
            string own = View is Bosses.Colossus ? "colossus-debris" : View is Bosses.RimeWarden ? "rime-shard" : null;
            var b = Fx.Shards(Color.Lerp(acc, Color.white, 0.3f), acc).Count(16); b.radius = 200;
            if (own != null && FxArt.Usable(own)) { b.sizeMin = 60; b.sizeMax = 130; b.speedMin = 350; b.speedMax = 1200; Fx.Emit(FxLayer.Impact, at, b.Art(own, 1f)); return; }
            if (!FxArt.Usable("fx-gemshard")) { Fx.Emit(FxLayer.Impact, at, b); return; }
            for (int i = 0; i < 2; i++)
            {
                float w = i == 0 ? 760 : 560, turn = i == 0 ? -8 : 55; var col = i == 0 ? acc : Color.Lerp(acc, Color.white, 0.4f);
                S.Sprite(FxLayer.Impact, FxArt.Pick("fx-gemshard", i == 0 ? 3 : 0), at, Vector2.zero, Fx.Hdr(col, 1), FxMat.Add(1.3f), 0.5f, (it, p) =>
                {
                    float s = w * Mathf.Lerp(0.35f, 1.15f, Ease.OutCubic(p));
                    it.rt.sizeDelta = new Vector2(s, s / FxArt.Aspect("fx-gemshard")); it.rt.localRotation = Quaternion.Euler(0, 0, turn + 12 * p);
                    it.img.color = Fx.Hdr(col, 1 - Ease.InQuad(p));
                }, i * 0.04f, true);
            }
        }

        // the marker's four corner pairs fall off the card after a break: dy = 630 t^2 + 50 t, dx = +-100 t (HTML values x 2.1)
        const bool MarkerBrackets = false;
        void DropBrackets()
        {
            // layout B draws no brackets (UpdateMarker hides them), so none fall
            if (!MarkerBrackets || View == null || HeroesFx.Now - markerLastAt > 1f) return;
            Vector2 at = markerLast, half = markerHalf;
            var col = View.pal.accent;
            for (int k = 0; k < 4; k++)
            {
                float sx = (k & 1) == 0 ? -1 : 1, sy = (k & 2) == 0 ? -1 : 1;
                var corner = at + new Vector2(sx * half.x, sy * half.y);
                for (int j = 0; j < 2; j++)
                {
                    bool horiz = j == 0; float arm = 46, th = 8;
                    var off = horiz ? new Vector2(-sx * arm / 2, 0) : new Vector2(0, -sy * arm / 2);
                    var start = corner + off; float dir = sx;
                    S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Square), start, horiz ? new Vector2(arm, th) : new Vector2(th, arm), col, FxMat.Add(2f), 0.8f, (i, p) =>
                    {
                        float t = p * 0.8f;
                        i.rt.anchoredPosition = start + new Vector2(dir * 100f * t, -(630f * t * t + 50f * t));
                        i.img.color = Fx.Hdr(col, 1 - p);
                    }, 0, true);
                }
            }
        }

        public void Fizz()
        {
            float now = HeroesFx.Now;
            beat = new Beat { kind = "fizzle", target = -1, t0 = now, hit = now, end = now + Tail("fizzle") }; beatOn = true;
            View?.OnFizz();
            var b = Fx.Motes(new Color(0.5f, 0.5f, 0.5f), new Color(0.7f, 0.7f, 0.7f)).Count(12); b.inward = 0; b.speedMin = 40; b.speedMax = 120; b.intensity = 1f;
            Fx.Emit(FxLayer.Impact, fx.BossCentre, b);
            fx.Numbers.Pop("fizzle", fx.BossCentre + new Vector2(0, 120), new Color(0.7f, 0.7f, 0.75f), 40);
        }

        /// <summary>The break meter filled: the boss is dazed (fight screen B). The stars, tilt and grey come from the daze state.</summary>
        public void Break(bool mega)
        {
            // a big attack that damage already broke is not broken twice: a meter that fills later in it plays the daze
            if (mega && BossView.EndingsEnabled && (megaCancelledAt < 0 || megaCancelledAt == HeroesFx.Now)) { MegaBreak(); return; }
            // filled by a cast: the cast's own number shows first, then the boss reels
            if (fx.Cine.Active) { var view = View; float wait = CutsceneDirector.FastMode ? 0.55f : 0.8f; tagFrom = HeroesFx.Now + wait + 0.75f; S.After(wait, () => { if (View == view) Reel(); }, true); }
            else Reel();
        }

        float tagFrom = -9;
        /// <summary>The DAZED tag over the boss waits while the cast's number and then the DAZED stamp stand in its place.</summary>
        public bool TagWaits { get { float w = tagFrom - HeroesFx.Now; return w > 0 && w < 2; } }

        /// <summary>Lab 'lure': the DAZED tag waits until the swarm is seen to drown and BROKEN has been read.</summary>
        public void HoldTag(float seconds) { tagFrom = HeroesFx.Now + seconds; }

        void Reel()
        {
            View?.OnBreak(); HeroesAudio.Play(SoundId.BossBreak, 1.1f, 0.7f); Haptics.Hit(6);
            var k = Tuning<BossPlateTuning>.I;
            fx.Numbers.Stamp("DAZED", fx.BossCentre + new Vector2(0, 40), Color.Lerp(k.sun, Color.white, 0.35f), 72, 0.9f, new Color(0.3f, 0.2f, 0.02f));
            StateIcon("dazed");
            if (View != null && !BossView.EndingsEnabled) Fx.Emit(FxLayer.Impact, View.HeadPlay, Fx.Glints(k.sun, Color.white).Count(10));
        }

        /// <summary>
        /// The one picture that tells the three big boss moments apart, each with its own rhythm: the daze rocks from side to
        /// side, the mega break slams in and drops, the kill tips over and falls slowly. The figure moves the same way
        /// (BossView.OnBreak, OnMegaBreak, Die). Reduced motion shows the picture still. Painted icon or the drawn stand-in.
        /// </summary>
        void StateIcon(string key)
        {
            var k = Tuning<BossPlateTuning>.I;
            var art = UiArt.Get("icon-" + key); var sp = art != null ? art : HeroesGame.PlateIcon(key);
            bool daze = key == "dazed", kill = key == "boss-down", calm = S.feel != null && S.feel.reducedMotion;
            var col = daze ? k.sun : kill ? k.gold : Color.white;
            float life = daze ? k.stateIconLife.x : kill ? k.stateIconLife.z : k.stateIconLife.y, size = k.stateIconSize;
            var home = fx.BossCentre + new Vector2(0, k.stateIconLift);
            var g = S.Group(FxLayer.Numbers, home, life, null, 0, true);
            Image Part(Sprite s, float sz)
            {
                var o = new GameObject("state_icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var r = (RectTransform)o.transform; r.SetParent(g.rt, false); r.sizeDelta = Vector2.one * sz;
                var im = o.GetComponent<Image>(); im.sprite = s; im.raycastTarget = false; im.color = new Color(1, 1, 1, 0); return im;
            }
            var back = Part(FxTex.Get(FxShape.Dot), size * 1.4f); var icon = Part(sp, size);
            g.tick = (it, p) =>
            {
                float t = it.age, a = Mathf.Clamp01(t / 0.08f) * (1 - Mathf.Clamp01((p - 0.75f) / 0.25f)), rot = 0, sc = 1; var off = Vector2.zero;
                if (!calm)
                {
                    if (daze) rot = 16f * Mathf.Sin(t * Mathf.PI * 2 * 2.4f) * (1 - p);
                    else if (kill) { rot = -35f * Ease.InQuad(p); off.y = -k.stateIconFall * Ease.InQuad(p); }
                    else { sc = Mathf.Lerp(1.7f, 1f, Ease.OutCubic(Mathf.Clamp01(t / 0.1f))); off.y = -k.stateIconFall * Ease.InCubic(Mathf.Clamp01((p - 0.6f) / 0.4f)); }
                }
                it.rt.anchoredPosition = home + off; it.rt.localRotation = Quaternion.Euler(0, 0, rot); it.rt.localScale = Vector3.one * sc;
                icon.color = new Color(col.r, col.g, col.b, a); back.color = new Color(0.03f, 0.03f, 0.07f, 0.72f * a);
            };
        }

        // ------------------------------------------------------------------ per frame

        public void Tick(float dt)
        {
            if (View == null) return;
            var b = G.boss;
            bool live = !G.over && !InTransition && b.D == fx.shown.bossDef;
            // it stands coiled for the whole move before it acts; a broken mega fizzles, and a Rush holds its turn
            View.PoseArm(live && b.Timer <= 1 && G.rush <= 0 && !(b.Kind == "mega" && b.Broken));
            View.Tick(dt); tickDt = dt;
            if (beatOn && HeroesFx.Now >= beat.end) beatOn = false;
            int tg = Rules.BossTarget(G);
            bool sweepy = b.Kind == "sweep" || b.Kind == "frost" || b.Kind == "drain" || (b.Kind == "mega" && b.D.Mega.Kind == "sweep");
            bool locked = b.Timer <= 1;
            Life(live, b, tg, sweepy);
            View.Telegraph(b.Kind, tg, locked && live);
            PlanGuard(b, tg, locked);
            UpdateMarker(live && !(b.Kind == "mega" && b.Broken), tg, sweepy, locked, b);
            UpdateAim();
            UpdateGuardChip(live);
            UpdateGlass(live);
            UpdateAnger(live);
            // the warning waits for the previous attack's beat to finish; a charge that is already running stays on
            bool mega = live && b.Kind == "mega" && !b.Broken && (megaWas || !beatOn);
            float charge = mega ? Mathf.Clamp01(1f - (b.Timer - 1f) / Mathf.Max(1, b.D.Mega.T)) : 0;
            float cracks = !mega || b.MegaNeed <= 0 ? 0 : Rules.RootsOn(fx.G.lab, b.D) && b.Marks != null
                ? 1 - Mathf.Clamp01(b.Marks.Count / (float)(Data.RootStart * Data.RootStart))   // the roots it started with; more only undo the cracks
                : Mathf.Clamp01((float)(b.Mdmg / b.MegaNeed));
            if (mega) View.MegaCharge(charge, cracks);
            if (!mega) lastCracks = -1;
            else { if (lastCracks >= 0 && cracks > lastCracks + 0.001f) crackFlashAt = HeroesFx.Now; lastCracks = cracks; }
            UpdateMega(mega, charge, cracks, b);
            if (live && !Dead && b.Hp > 0) HalfBreak();
        }

        float halfAt = -1;
        /// <summary>
        /// Setting "Boss breaks at half health": the first time the bar the player sees is down to half, the boss cracks open in
        /// one big beat and the cracks stay. It waits for a cast, an attack or a broken mega to finish, so it is a beat of its
        /// own. The rules do not know about it.
        /// </summary>
        void HalfBreak()
        {
            if (View == null || View.Cracked || halfAt >= 0 || !SettingsStore.I.GetBool(HeroesSettings.BossBreak)) return;
            if (fx.shown.bossMax <= 0 || fx.shown.bossHp > fx.shown.bossMax * Tuning<BossBreakTuning>.I.at) return;
            if (fx.Cine.Active || beatOn || (megaBrokeAt > 0 && HeroesFx.Now - megaBrokeAt < 1.6f)) return;
            halfAt = HeroesFx.Now; View.CrackOpen(); HeroesAudio.Play(SoundId.BossBreak, 0.85f);
            var acc = View.pal.accent;
            Fx.ImpactFrame(View.pal.outline, fx.BossCentre, Color.Lerp(acc, Color.white, 0.5f), View.Targets, 2);
            S.HitStop(4); S.Shake(5); S.PostPulse(1f); S.Punch(fx.BossCentre, 1f); BreakPieces();
            var at = fx.BossCentre + new Vector2(0, 20);
            DamageNumbers.LabelPlate(S, at, DamageNumbers.LabelWidth("CRACKED OPEN", 92), 92, Color.black, 1.1f, Tuning<DamageNumbersTuning>.I.stampRise, false, 1.05f);
            fx.Numbers.Stamp("CRACKED OPEN", at, Color.Lerp(acc, Color.white, 0.6f), 92, 1.1f);
        }

        // ------------------------------------------------------------------ fight screen B: daze and lean

        RectTransform starsRoot; readonly Image[] stars = new Image[3]; FlipGraphic dazeSheet;

        /// <summary>
        /// Feeds the view its daze (g.vuln: a full Break meter or a Boss counter break) and its lean toward the hero it will hit
        /// (a share two moves out, full on the last move), and draws the three daze stars circling its head: the Blender sheet
        /// (flip-daze) when it is there, else three star pictures.
        /// </summary>
        void Life(bool live, BossState b, int tg, bool sweepy)
        {
            var k = Tuning<BossPlateTuning>.I;
            bool dazed = live && G.vuln > 0;   // a full Break meter or a Boss counter break
            View.DazeGoal = dazed ? 1 : 0;
            float lean = 0;
            bool aimed = !sweepy && b.Kind != "piece" && !(b.Kind == "mega" && b.Broken) && tg >= 0 && tg < 5;
            if (live && aimed && G.rush <= 0)
            {
                float side = HeroesFx.Card(tg).x - View.Centre.x;
                float dir = Mathf.Abs(side) < 40 ? 0 : Mathf.Sign(side);
                lean = dir * (b.Timer <= 1 ? 1f : b.Timer == 2 ? k.leanFar : 0f);
            }
            View.LeanGoal = lean;

            if (starsRoot == null)
            {
                var go = new GameObject("DazeStars", typeof(RectTransform));
                starsRoot = (RectTransform)go.transform; starsRoot.SetParent(parent, false);
                starsRoot.anchorMin = starsRoot.anchorMax = Vector2.zero; starsRoot.pivot = new Vector2(0.5f, 0.5f); starsRoot.sizeDelta = Vector2.zero;
                var art = UiArt.Get("ui-star-daze");
                for (int i = 0; i < stars.Length; i++)
                {
                    var s = new GameObject("star" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    var rt = (RectTransform)s.transform; rt.SetParent(starsRoot, false); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                    stars[i] = s.GetComponent<Image>(); stars[i].sprite = art != null ? art : HeroesGame.PlateIcon("star"); stars[i].raycastTarget = false;
                }
            }
            float d = View.Daze;
            starsRoot.gameObject.SetActive(d > 0.01f);
            if (d <= 0.01f) return;
            if (starsRoot.GetSiblingIndex() != parent.childCount - 1) starsRoot.SetAsLastSibling();
            var starAt = View.HeadPlay + new Vector2(0, k.starRise);
            starAt.y = Mathf.Min(starAt.y, k.starMaxY);   // keep the orbit clear of the daze bar
            starsRoot.anchoredPosition = starAt;
            if (dazeSheet == null && FxArt.Usable("flip-daze"))
                dazeSheet = Abilities.ElementFx.Part(starsRoot, "flip-daze", k.dazeSheet.x, k.dazeSheet.y);
            if (dazeSheet != null)
            {
                foreach (var st in stars) st.enabled = false;
                dazeSheet.Show(HeroesFx.Now);   // a loop on the clock; reduced motion holds a frame (ElementFx.Part)
                dazeSheet.rectTransform.localScale = Vector3.one * Ease.OutBack(Mathf.Clamp01(d));
                var tint = k.dazeTint; tint.a *= Mathf.Clamp01(d); dazeSheet.color = tint;
                return;
            }
            bool calm = S.feel != null && S.feel.reducedMotion;
            float spin = calm ? 0 : HeroesFx.Now * k.starSpin;
            for (int i = 0; i < stars.Length; i++)
            {
                float an = (spin + i * 120f) * Mathf.Deg2Rad;
                float depth = 0.5f + 0.5f * Mathf.Sin(an);   // 1 at the front of the orbit (lower on screen), 0 at the back
                var rt = stars[i].rectTransform;
                rt.anchoredPosition = new Vector2(Mathf.Cos(an) * k.starOrbit.x, -Mathf.Sin(an) * k.starOrbit.y);
                rt.sizeDelta = Vector2.one * k.starSize * Mathf.Lerp(0.72f, 1.08f, depth) * Ease.OutBack(Mathf.Clamp01(d));
                rt.localRotation = Quaternion.Euler(0, 0, calm ? 0 : -spin * 0.6f + i * 40);
                stars[i].color = new Color(1, 1, 1, Mathf.Clamp01(d) * Mathf.Lerp(0.65f, 1f, depth));
            }
        }

        /// <summary>Each frame while a strike or strike mega is locked: who would take it (see <see cref="GuardOf"/>).</summary>
        void PlanGuard(BossState b, int tg, bool locked)
        {
            bool strikeLike = b.Kind == "strike" || (b.Kind == "mega" && b.D.Mega.Kind == "strike" && !b.Broken);
            if (!strikeLike || !locked || tg < 0 || tg >= 5) { planGuard = -1; planGuardFrom = -1; return; }
            planGuardFrom = tg; planGuard = GuardFor(tg); planGuardAt = HeroesFx.Now;
        }

        void BuildMarker()
        {
            var go = new GameObject("Marker", typeof(RectTransform));
            marker = (RectTransform)go.transform; marker.SetParent(S.Layer(FxLayer.BoardFx), false);
            marker.anchorMin = marker.anchorMax = Vector2.zero; marker.pivot = new Vector2(0.5f, 0.5f);
            // the wash goes first so the brackets draw over it
            var wg = new GameObject("wash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            ((RectTransform)wg.transform).SetParent(marker, false);
            // a flat alpha fill the size of the card (part 9 fix: the soft additive glow hid its alpha, so the watch wash read as nothing)
            wash = wg.GetComponent<Image>(); wash.sprite = FxTex.Get(FxShape.Square); wash.material = FxMat.Alpha(); wash.raycastTarget = false; wash.color = new Color(1, 1, 1, 0);
            corners = new Image[8]; cores = new Image[8];
            for (int i = 0; i < 8; i++)
            {
                var c = new GameObject("c", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)c.transform; rt.SetParent(marker, false);
                corners[i] = c.GetComponent<Image>(); corners[i].material = FxMat.Add(2f); corners[i].raycastTarget = false;
            }
            // the white core line that shows at Lock and Fire, drawn over the coloured stroke
            for (int i = 0; i < 8; i++)
            {
                var c = new GameObject("core", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)c.transform; rt.SetParent(marker, false);
                cores[i] = c.GetComponent<Image>(); cores[i].material = FxMat.Add(2.5f); cores[i].raycastTarget = false;
            }
            corners2 = new Image[8];
            for (int i = 0; i < 8; i++)
            {
                var c = new GameObject("c2", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)c.transform; rt.SetParent(marker, false);
                corners2[i] = c.GetComponent<Image>(); corners2[i].material = FxMat.Add(2f); corners2[i].raycastTarget = false;
            }
            pings = new Image[8];
            for (int i = 0; i < 8; i++)
            {
                var c = new GameObject("ping", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                ((RectTransform)c.transform).SetParent(marker, false);
                pings[i] = c.GetComponent<Image>(); pings[i].material = FxMat.Add(2.2f); pings[i].raycastTarget = false; pings[i].color = new Color(1, 1, 1, 0);
            }
            var bk = new GameObject("chipBack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            ((RectTransform)bk.transform).SetParent(marker, false);
            chipBack = bk.GetComponent<Image>(); chipBack.sprite = FxTex.Get(FxShape.Square); chipBack.material = FxMat.Alpha(); chipBack.raycastTarget = false;
            var ic = new GameObject("chipIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            ((RectTransform)ic.transform).SetParent(marker, false); ((RectTransform)ic.transform).sizeDelta = Vector2.one * 34;
            chipIcon = ic.GetComponent<Image>(); chipIcon.material = FxMat.Alpha(); chipIcon.raycastTarget = false;
            var t = new GameObject("chip", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.rectTransform.SetParent(marker, false); t.rectTransform.sizeDelta = new Vector2(400, 50);
            t.fontSize = 30; t.alignment = TextAlignmentOptions.Center; t.fontStyle = FontStyles.Bold; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
            DamageNumbers.Outline(t, 0.2f, Color.black);
            chip = t;
            var nm = new GameObject("chipNum", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            nm.rectTransform.SetParent(marker, false); nm.rectTransform.sizeDelta = new Vector2(60, 40);
            nm.fontSize = 26; nm.alignment = TextAlignmentOptions.Center; nm.fontStyle = FontStyles.Bold; nm.raycastTarget = false; nm.textWrappingMode = TextWrappingModes.NoWrap;
            nm.color = new Color(0.08f, 0.05f, 0.1f, 1f);
            chipNum = nm;

            var ar = new GameObject("Aim", typeof(RectTransform));
            aimRoot = (RectTransform)ar.transform; aimRoot.SetParent(S.Layer(FxLayer.BoardFx), false);
            aimRoot.anchorMin = aimRoot.anchorMax = Vector2.zero; aimRoot.pivot = new Vector2(0, 0.5f);
            var gl = new GameObject("glow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var grt = (RectTransform)gl.transform; grt.SetParent(aimRoot, false); grt.anchorMin = grt.anchorMax = new Vector2(0, 0.5f); grt.pivot = new Vector2(0, 0.5f);
            aimGlow = gl.GetComponent<Image>(); aimGlow.sprite = FxTex.Get(FxShape.Square); aimGlow.material = FxMat.Add(1.6f); aimGlow.raycastTarget = false;
            var sol = new GameObject("solid", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var srt = (RectTransform)sol.transform; srt.SetParent(aimRoot, false); srt.anchorMin = srt.anchorMax = new Vector2(0, 0.5f); srt.pivot = new Vector2(0, 0.5f);
            aimSolid = sol.GetComponent<Image>(); aimSolid.sprite = FxTex.Get(FxShape.Square); aimSolid.material = FxMat.Add(3f); aimSolid.raycastTarget = false;
            aimDashes = new Image[120];
            for (int i = 0; i < aimDashes.Length; i++)
            {
                var d = new GameObject("dash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var drt = (RectTransform)d.transform; drt.SetParent(aimRoot, false); drt.anchorMin = drt.anchorMax = new Vector2(0, 0.5f); drt.pivot = new Vector2(0, 0.5f);
                aimDashes[i] = d.GetComponent<Image>(); aimDashes[i].sprite = FxTex.Get(FxShape.Square); aimDashes[i].material = FxMat.Add(2.5f); aimDashes[i].raycastTarget = false;
            }
            var bd = new GameObject("bead", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var brt = (RectTransform)bd.transform; brt.SetParent(aimRoot, false); brt.anchorMin = brt.anchorMax = new Vector2(0, 0.5f); brt.pivot = new Vector2(0.5f, 0.5f);
            aimBead = bd.GetComponent<Image>(); aimBead.sprite = FxTex.Get(FxShape.Glow); aimBead.material = FxMat.Add(3f); aimBead.raycastTarget = false;
            aimRoot.gameObject.SetActive(false);

            // the guard's shield chip: a dark hex with a pale rim and an arrow toward the card it covers
            EnsureGuardSprites();
            var gr = new GameObject("GuardChip", typeof(RectTransform));
            guardRoot = (RectTransform)gr.transform; guardRoot.SetParent(S.Layer(FxLayer.BoardFx), false);
            guardRoot.anchorMin = guardRoot.anchorMax = Vector2.zero; guardRoot.pivot = new Vector2(0.5f, 0.5f); guardRoot.sizeDelta = Vector2.zero;
            Image GuardImg(string n, Sprite sp)
            {
                var go = new GameObject(n, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var r = (RectTransform)go.transform; r.SetParent(guardRoot, false); r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                var im = go.GetComponent<Image>(); im.sprite = sp; im.material = FxMat.Alpha(); im.raycastTarget = false;
                return im;
            }
            guardHex = GuardImg("hex", hexFillSp); guardArrow = GuardImg("arrow", arrowSp);
            guardRoot.gameObject.SetActive(false);
        }

        // aim line request, filled by UpdateMarker and drawn by UpdateAim
        int aimTarget = -1; bool aimOn, aimFire; Vector2 aimTo; Color aimCol; float aimA;

        Sprite IconFor(string k, out float fill)
        {
            fill = 1;
            switch (k)
            {
                case "strike": return FxTex.Get(FxShape.Shard);
                case "sweep": fill = 0.3f; return FxTex.Get(FxShape.RingThin);
                case "frost": return FxTex.Get(FxShape.Flake);
                case "slash": return FxTex.Get(FxShape.Slash);
                case "silence": return FxTex.Get(FxShape.Ring);
                case "drain": return FxTex.Get(FxShape.Dot);
                case "mega": return FxTex.Get(FxShape.Star);
                default: return FxTex.Get(FxShape.Gem);   // piece and spike
            }
        }

        void UpdateMarker(bool planOn, int tg, bool sweepy, bool locked, BossState b)
        {
            aimOn = false;
            var tk = Tuning<BossStageTuning>.I;
            // while a beat shows, the marker stays on that attack in Fire; otherwise it shows the next plan
            bool fire = beatOn && HeroesFx.Now < beat.end && beat.kind != "fizzle" && beat.kind != "piece" && !InTransition;
            // a piece turn has no card chosen: only the kind chip shows, above the boss
            bool pieceTurn = !fire && planOn && b.Kind == "piece";
            bool on = fire || planOn;
            int target = fire ? beat.target : tg;
            bool row = fire ? beat.sweep : sweepy;
            // the countdown dropping a step punches the marker (read even while hidden so a punch is never stale)
            if (lastTimer >= 0 && b.Timer < lastTimer) punchAt = HeroesFx.Now;
            lastTimer = b.Timer;
            marker.gameObject.SetActive(on && (pieceTurn || row || (target >= 0 && target < 5)));
            // a locked single target gets a red pulsing rim on its figure and a red glow under its strip
            // a locked sweep (or row mega) rims every live hero, dimmer, since all of them take it; so does the Rime frost,
            // which hurts every live hero as it falls (Rules.BossAttack "frost"), so it no longer warns by text only
            bool rowHit = b.Kind == "sweep" || b.Kind == "frost" || (b.Kind == "mega" && b.D.Mega.Kind == "sweep");
            bool lockShow = !fire && planOn && locked && !pieceTurn && (fx.Cine == null || !fx.Cine.Active);
            LockRim(lockShow && !row && target >= 0 && target < 5 ? target : -1, lockShow && row && rowHit ? LiveMask() : 0);
            if (!marker.gameObject.activeSelf) return;
            bool isMega = fire ? beat.mega : b.Kind == "mega";
            string state = fire ? "fire" : locked ? "lock" : "watch";
            if (state != markState)
            {
                // Fire snapping in on a card pops a glow on it: the moment the plan becomes the attack
                if (state == "fire" && !row && target >= 0 && target < 5)
                    Fx.Glow(FxLayer.BoardFx, HeroesFx.Card(target), Color.Lerp(View.pal.accent, Color.white, 0.3f), tk.fireFlashSize, tk.fireFlashLife, 3f);
                markState = state; markStateAt = HeroesFx.Now;
                if (state == "lock" && !pieceTurn) HeroesAudio.Telegraph(isMega ? 3 : 2);
            }
            float el = HeroesFx.Now - markStateAt;
            Vector2 c = pieceTurn ? fx.BossCentre + new Vector2(0, tk.pieceChipRise) : row ? tk.rowCentre : HeroesFx.Card(target);
            Vector2 half = row ? tk.rowHalf : tk.cardHalf;
            markerLast = c; markerHalf = half; markerLastAt = HeroesFx.Now;
            // Lock closes 6 px over 120 ms and pulses at 3 Hz; Fire snaps in over 80 ms (HTML fxDrawMarker)
            float inset = state == "watch" ? 0 : state == "lock" ? -tk.lockInset * Mathf.Min(1, el / tk.lockClose) : -tk.lockInset - tk.fireExtraInset * Mathf.Min(1, el / tk.fireSnap);
            float pulse = state == "lock" ? 1 + tk.lockPulse * Mathf.Sin(HeroesFx.Now * Mathf.PI * 6) : 1;
            marker.anchoredPosition = pieceTurn ? c : Vector2.Lerp(marker.anchoredPosition == Vector2.zero ? c : marker.anchoredPosition, c, tk.follow);
            float since = HeroesFx.Now - punchAt;
            if (!fire && since >= 0 && since < tk.stepPunchTime) pulse *= 1 + tk.stepPunch * (1 - Ease.OutCubic(since / tk.stepPunchTime));
            marker.localScale = Vector3.one * pulse;
            // alpha: Watch is dim and breathes faster as the attack nears, Lock and Fire full, and a Fire fades out after the hit
            float a = state == "watch" && !pieceTurn ? tk.watchAlpha : 1f;
            float watchHz = b.Timer >= 3 ? tk.watchPulseFar : tk.watchPulseNear;
            if (state == "watch" && !pieceTurn) a *= 1 - tk.watchPulseDepth * 0.5f * (1 - Mathf.Sin(HeroesFx.Now * Mathf.PI * 2 * watchHz));
            if (fire && HeroesFx.Now > beat.hit) a *= Mathf.Clamp01(1 - (HeroesFx.Now - beat.hit) / Mathf.Max(tk.fireFadeMin, beat.end - beat.hit));
            var col = Fx.Hdr(View.pal.accent, pieceTurn ? 0 : a);
            bool lockOn = state == "lock" && !pieceTurn;
            float arm = lockOn ? tk.lockArmLength : tk.armLength, th = state == "watch" ? tk.armThickWatch : lockOn ? tk.lockArmThick : tk.armThick;
            // the wash: a flat tint over the marked card (or row) in the boss's wash colour. Two moves out it pulses from
            // watchWashMin to watchWashAlpha (0.18 to 0.32) with the watch pulse; locked it throbs at 3 Hz between
            // cardWashLow and 1 of cardWashAlpha (0.32 to 0.46), so Lock never dips below the watch peak.
            float lockBeat = 0.5f + 0.5f * Mathf.Sin(HeroesFx.Now * Mathf.PI * 6);
            float washA = pieceTurn ? 0 : lockOn ? (row ? tk.rowWashAlpha : tk.cardWashAlpha) * Mathf.Lerp(tk.cardWashLow, 1f, lockBeat)
                : state == "watch" && b.Timer == 2 ? Mathf.Lerp(tk.watchWashMin, tk.watchWashAlpha, 0.5f + 0.5f * Mathf.Sin(HeroesFx.Now * Mathf.PI * 2 * watchHz)) : 0;
            wash.rectTransform.anchoredPosition = Vector2.zero; wash.rectTransform.sizeDelta = row ? tk.rowWashSize : tk.cardWashSize;
            wash.color = Fx.Hdr(View.TelegraphWash, washA);
            // pings: bracket ghosts that ripple outward from a locked marker, one every pingPeriod
            float pp = Mathf.Repeat(HeroesFx.Now - markStateAt, Mathf.Max(0.05f, tk.pingPeriod)) / Mathf.Max(0.05f, tk.pingPeriod);
            var pingCol = lockOn ? Fx.Hdr(Color.Lerp(View.pal.accent, Color.white, 0.35f), tk.pingAlpha * (1 - pp) * (1 - pp)) : new Color(1, 1, 1, 0);
            for (int k = 0; k < 4; k++)
            {
                float sx = (k & 1) == 0 ? -1 : 1, sy = (k & 2) == 0 ? -1 : 1;
                var corner = new Vector2(sx * (half.x + inset), sy * (half.y + inset));
                var hr = new Vector2(-sx * arm / 2, 0); var vr = new Vector2(0, -sy * arm / 2);
                var h = corners[k * 2].rectTransform; var v = corners[k * 2 + 1].rectTransform;
                h.sizeDelta = new Vector2(arm, th); h.anchoredPosition = corner + hr;
                v.sizeDelta = new Vector2(th, arm); v.anchoredPosition = corner + vr;
                corners[k * 2].color = col; corners[k * 2 + 1].color = col;
                var ch = cores[k * 2].rectTransform; var cv = cores[k * 2 + 1].rectTransform;
                ch.sizeDelta = new Vector2(arm, tk.coreThick); ch.anchoredPosition = corner + hr;
                cv.sizeDelta = new Vector2(tk.coreThick, arm); cv.anchoredPosition = corner + vr;
                var wc = state == "watch" || pieceTurn ? new Color(1, 1, 1, 0) : Fx.Hdr(Color.white, a);
                cores[k * 2].color = wc; cores[k * 2 + 1].color = wc;
                // a mega doubles the brackets: a second pass 12 px out
                var corner2 = new Vector2(sx * (half.x + inset + tk.megaPassGap), sy * (half.y + inset + tk.megaPassGap));
                var h2 = corners2[k * 2].rectTransform; var v2 = corners2[k * 2 + 1].rectTransform;
                h2.sizeDelta = new Vector2(arm, th); h2.anchoredPosition = corner2 + hr;
                v2.sizeDelta = new Vector2(th, arm); v2.anchoredPosition = corner2 + vr;
                var c2 = isMega && !pieceTurn ? col : new Color(1, 1, 1, 0);
                corners2[k * 2].color = c2; corners2[k * 2 + 1].color = c2;
                float po = inset + tk.pingGrow * Ease.OutCubic(pp);
                var corner3 = new Vector2(sx * (half.x + po), sy * (half.y + po));
                var h3 = pings[k * 2].rectTransform; var v3 = pings[k * 2 + 1].rectTransform;
                h3.sizeDelta = new Vector2(arm, th * 0.6f); h3.anchoredPosition = corner3 + hr;
                v3.sizeDelta = new Vector2(th * 0.6f, arm); v3.anchoredPosition = corner3 + vr;
                pings[k * 2].color = pingCol; pings[k * 2 + 1].color = pingCol;
            }
            string kindKey = fire ? beat.kind : b.Kind == "mega" ? "mega" : b.Kind;
            string kind = pieceTurn ? PieceName(b.Pk) : fire ? (beat.mega ? b.D.Mega.Name : char.ToUpperInvariant(beat.kind[0]) + beat.kind.Substring(1))
                : b.Kind == "mega" ? b.D.Mega.Name : char.ToUpperInvariant(b.Kind[0]) + b.Kind.Substring(1);
            chip.text = (state == "lock" ? "NEXT  " : "") + kind.ToUpperInvariant();
            bool dim = state == "watch" && !pieceTurn;
            chip.color = dim ? new Color(1, 1, 1, tk.chipDimAlpha) : Color.Lerp(View.pal.accent, Color.white, 0.5f) * new Color(1, 1, 1, a);
            // locked: the chip is bigger and flashes between the accent and white at 3 Hz
            if (lockOn) chip.color = Color.Lerp(Color.Lerp(View.pal.accent, Color.white, 0.35f), Color.white, lockBeat);
            float cs = lockOn ? tk.chipLockScale : 1f;
            chip.rectTransform.localScale = Vector3.one * cs; chipIcon.rectTransform.localScale = Vector3.one * cs; chipNum.rectTransform.localScale = Vector3.one * cs;
            // under the card: above it sits the next-gem preview pill
            var chipAt = pieceTurn ? Vector2.zero : new Vector2(0, -(half.y + tk.chipBelow * cs));
            chip.rectTransform.anchoredPosition = chipAt + new Vector2(tk.chipTextShift * cs, 0);
            float pw = (Mathf.Min(tk.chipMaxWidth, chip.preferredWidth) + tk.chipPad) * cs;
            chipBack.rectTransform.sizeDelta = new Vector2(pw, tk.chipHeight * cs); chipBack.rectTransform.anchoredPosition = chipAt;
            chipBack.color = new Color(0.05f, 0.04f, 0.08f, tk.chipBackAlpha * a);
            chipIcon.sprite = IconFor(kindKey, out float fill);
            chipIcon.rectTransform.sizeDelta = Vector2.one * (isMega && !fire && !pieceTurn ? tk.iconSizeMega : tk.iconSize);
            chipIcon.type = fill < 1 ? Image.Type.Filled : Image.Type.Simple;
            if (fill < 1) { chipIcon.fillMethod = Image.FillMethod.Radial360; chipIcon.fillOrigin = 2; chipIcon.fillAmount = fill; }
            chipIcon.rectTransform.localRotation = Quaternion.Euler(0, 0, fill < 1 ? fill * 180f : 0);
            chipIcon.rectTransform.anchoredPosition = chipAt + new Vector2(-pw / 2 + tk.iconInset * cs, 0);
            chipIcon.color = Color.Lerp(View.pal.accent, Color.white, 0.3f) * new Color(1, 1, 1, dim ? tk.chipDimAlpha : a);
            // keep the whole pill on screen (part 9 fix: "NEXT  STRIKE" ran past x 1080 on the fifth card, and a mega name
            // past x 0 on the first): its canvas centre stays inside chipClampX and half a pill from each edge. The chip is a
            // child of the lerped, scaled marker, so the shift is worked out in canvas pixels and divided by the scale.
            if (!pieceTurn)
            {
                float mx = marker.anchoredPosition.x, scl = Mathf.Max(0.01f, marker.localScale.x), halfPill = pw * scl * 0.5f;
                float lo = Mathf.Max(tk.chipClampX.x, tk.chipEdgePad + halfPill), hi = Mathf.Min(tk.chipClampX.y, 1080f - tk.chipEdgePad - halfPill);
                float want = lo <= hi ? Mathf.Clamp(mx, lo, hi) : 540f;
                var shift = new Vector2((want - mx) / scl, 0);
                chip.rectTransform.anchoredPosition += shift; chipBack.rectTransform.anchoredPosition += shift; chipIcon.rectTransform.anchoredPosition += shift;
            }
            // the moves left before the mega, dark on the star
            bool num = isMega && !fire && !pieceTurn;
            chipNum.gameObject.SetActive(num);
            if (num) { chipNum.text = b.Timer.ToString(); chipNum.rectTransform.anchoredPosition = chipIcon.rectTransform.anchoredPosition; }

            // aim line: dashed at Lock, solid early in Fire; none for a row, a piece or a spike, and no solid one for the veil,
            // which is a cloth and not a shot (the line read as a white stick beside it)
            float fireAim = beatOn ? Mathf.Min(tk.fireAimMax, tk.fireAimShare * Mathf.Max(0, beat.hit - beat.t0)) : 0;
            bool lineFire = fire && !row && beat.kind != "veil" && HeroesFx.Now < beat.t0 + fireAim + 0.001f;
            bool lineLock = !fire && state == "lock" && !row && !pieceTurn;
            if (lineFire || lineLock)
            {
                aimOn = true; aimFire = lineFire; aimCol = lineFire ? Color.white : View.pal.accent;
                aimA = lineFire ? 1 : tk.lockLineAlpha;
                aimTo = target >= 0 && target < 5 ? HeroesFx.CardHead(target) : c + new Vector2(0, half.y + tk.aimEndRise);
                aimTarget = target >= 0 && target < 5 ? target : -1;
            }
            // layout B: the ring and bubble on the hero carry the warning, so the old corner brackets, wash, pill and sweep
            // bracket stay off. The aim line above is all that is left of the marker.
            marker.gameObject.SetActive(false);
        }

        readonly FxItem[] lockRims = new FxItem[5], lockGlows = new FxItem[5];
        int lockRimSlot = -1, lockRowMask;
        // the last hero a single-target lock was on, and the plan it was for (boss N and kind), for the jump line
        int jumpSlot = -1, jumpPlanN = -1; string jumpPlanKind; BossState jumpBoss;

        /// <summary>Bit per hero still standing (bit s set when team[s] has hp).</summary>
        int LiveMask()
        {
            int m = 0;
            bool lure = G != null && Rules.SwarmOut(G);   // Lab 'lure': only the heroes over a burning column are in danger
            if (G != null && G.team != null) for (int s = 0; s < 5 && s < G.team.Length; s++) if (G.team[s].Hp > 0 && (!lure || Rules.Burning(G, s))) m |= 1 << s;
            return m;
        }

        /// <summary>
        /// Shows the lock telegraph on hero <paramref name="slot"/> (-1 = none): starts it on a new target, ends it when the
        /// lock goes. Row mode: a non-zero <paramref name="rowMask"/> (a locked sweep) puts the same rim and strip glow on
        /// every hero in the mask, at 0.7 of lockRimAlpha so five rims do not shout.
        /// </summary>
        void LockRim(int slot, int rowMask = 0)
        {
            if (rowMask != 0) slot = -1;
            bool alive = false;
            for (int s = 0; s < 5; s++) if (lockRims[s] != null && lockRims[s].Alive) alive = true;
            if (slot == lockRimSlot && rowMask == lockRowMask && ((slot < 0 && rowMask == 0) || alive)) return;
            void End(FxItem it) { if (it != null && it.Alive) it.life = Mathf.Min(it.life, it.age); }
            for (int s = 0; s < 5; s++) { End(lockRims[s]); End(lockGlows[s]); lockRims[s] = lockGlows[s] = null; }
            lockRimSlot = slot; lockRowMask = rowMask;
            if (S == null) return;
            // the aim moved for the same planned attack (this move's damage changed who hurt the Colossus most): show the
            // jump. The last locked hero is kept while the lock hides (a hero's cutscene), so a target that moves during
            // the cutscene still jumps when the lock comes back.
            if (slot >= 0)
            {
                var b = G != null ? G.boss : null;
                int planN = b != null ? b.N : -1; string planKind = b != null ? b.Kind : null;
                if (jumpSlot >= 0 && jumpSlot < 5 && jumpSlot != slot && planN == jumpPlanN && planKind == jumpPlanKind && b == jumpBoss) TargetJump(jumpSlot, slot);
                jumpSlot = slot; jumpPlanN = planN; jumpPlanKind = planKind; jumpBoss = b;
            }
            if (slot >= 0) StartLockRim(slot, 1f);
            else for (int s = 0; s < 5; s++) if ((rowMask & (1 << s)) != 0) StartLockRim(s, 0.7f);
        }

        void StartLockRim(int slot, float share)
        {
            var tk = Tuning<BossStageTuning>.I;
            float t0 = HeroesFx.Now;
            float Pulse() => 0.5f + 0.5f * Mathf.Sin((HeroesFx.Now - t0) * Mathf.PI * 2 * tk.lockRimHz - Mathf.PI * 0.5f);
            float In() => Mathf.Clamp01((HeroesFx.Now - t0) / 0.15f);
            var rc = tk.lockRimColour; rc.a = 1;
            lockRims[slot] = fx.FigureGlow(slot, rc, 600f, _ => share * In() * Mathf.Lerp(tk.lockRimAlpha.x, tk.lockRimAlpha.y, Pulse()), tk.lockRimScale, true, true, 1f, 0, true);   // added light: painted flat, it was a pink paper cut-out
            var hs = Tuning<HeroStageTuning>.I;
            var at = new Vector2(FightLayout.Col(slot), (hs.ledgeY.x + hs.ledgeY.y) * 0.5f);
            lockGlows[slot] = S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), at, tk.lockStripGlow, Fx.Hdr(rc, 0), FxMat.Add(1.2f), 600f,
                (it, p) => it.img.color = Fx.Hdr(rc, share * tk.lockStripAlpha * In() * Mathf.Lerp(0.6f, 1f, Pulse())), 0, true);
        }

        /// <summary>
        /// The locked target moved from hero <paramref name="from"/> to <paramref name="to"/>: a red line runs from the old
        /// head to the new one over jumpDraw, a glow pops on the new hero as it arrives, and the line fades by jumpLife.
        /// The rim, bubble and aim line already follow Rules.BossTarget on the same frame; this makes the move visible.
        /// </summary>
        void TargetJump(int from, int to)
        {
            var tk = Tuning<BossStageTuning>.I;
            var a = HeroesFx.CardHead(from); var b = HeroesFx.CardHead(to);
            var d = b - a; float len = d.magnitude; if (len < 1) return;
            var col = tk.lockRimColour; col.a = 1;
            float draw = Mathf.Max(0.01f, tk.jumpDraw), life = Mathf.Max(draw + 0.05f, tk.jumpLife);
            var rot = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            FxItem Line(Sprite sp, float thick, float alpha, float bright) => S.Sprite(FxLayer.BoardFx, sp, a, Vector2.zero, Fx.Hdr(col, 0), FxMat.Add(bright), life, (it, p) =>
            {
                float t = it.age, grow = Ease.OutCubic(Mathf.Clamp01(t / draw)), fade = 1 - Mathf.Clamp01((t - draw) / (life - draw));
                // the line grows from the old head and its tail follows once it has arrived, so it reads as a move, not a link
                float tail = Mathf.Clamp01((t - draw) / (life - draw)) * 0.85f;
                float l = len * (grow - tail);
                it.rt.pivot = new Vector2(0.5f, 0.5f);
                it.rt.anchoredPosition = a + d * ((grow + tail) * 0.5f);
                it.rt.localRotation = rot;
                it.rt.sizeDelta = new Vector2(Mathf.Max(0, l), thick);
                it.img.color = Fx.Hdr(col, alpha * fade);
            }, 0, true);
            Line(FxTex.Get(FxShape.Glow), tk.jumpThick * 4f, 0.5f, 1.2f);
            Line(FxTex.Get(FxShape.Square), tk.jumpThick, 0.95f, 1.4f);
            Fx.Glow(FxLayer.BoardFx, b, col, tk.jumpPop, life - draw, 1.4f, draw);
        }

        static string PieceName(string pk)
        {
            switch (pk) { case "spike": return "Spike"; case "shell": return "Shell"; case "eye": return "Eye"; case "lock": return "Lock"; default: return "Piece"; }
        }

        void UpdateAim()
        {
            aimRoot.gameObject.SetActive(aimOn);
            if (!aimOn) return;
            var tk = Tuning<BossStageTuning>.I;
            var from = fx.BossCentre + new Vector2(0, -Mathf.Min(tk.aimStartMax, View.Size * tk.aimStartShare));
            var d = aimTo - from; float len = d.magnitude; if (len < 1) { aimRoot.gameObject.SetActive(false); return; }
            aimRoot.anchoredPosition = from;
            aimRoot.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            // full strength only between the board and the card: over the board cells and the warning label the line keeps
            // aimDimAlpha of its alpha. Dim(x) is that share at x pixels along the line from the boss.
            float dirY = d.y / len, soft = Mathf.Max(1, tk.aimDimSoft);
            float Dim(float x) => Mathf.Lerp(1f, tk.aimDimAlpha, Mathf.Clamp01((from.y + dirY * x - tk.aimFullBelowY) / soft));
            // the Fire line is drawn as short touching pieces from the dash pool so each piece can fade on its own
            aimSolid.gameObject.SetActive(false);
            float piece = Mathf.Max(24f, len / aimDashes.Length);
            // locked (the last move before the hit): longer, thicker dashes crawling fast over a soft glow, and a bright bead
            // running down the line to the card
            float pitch = aimFire ? piece : Mathf.Max(1, tk.dashPitch), dl = aimFire ? piece + 1 : tk.dashLength, dth = aimFire ? tk.fireAimThick : tk.aimThick;
            float beat3 = 0.5f + 0.5f * Mathf.Sin(HeroesFx.Now * Mathf.PI * 6);
            aimGlow.rectTransform.anchoredPosition = Vector2.zero; aimGlow.rectTransform.sizeDelta = new Vector2(len, tk.aimGlowThick);
            aimGlow.color = Fx.Hdr(aimCol, tk.aimDimAlpha * (aimFire ? tk.aimGlowAlpha * 1.6f : tk.aimGlowAlpha * (0.6f + 0.4f * beat3)));
            float crawl = aimFire ? 0 : Mathf.Repeat(HeroesFx.Now * tk.dashSpeed, pitch);   // crawling toward the card
            for (int i = 0; i < aimDashes.Length; i++)
            {
                float x = aimFire ? i * pitch : i * pitch + crawl - pitch;
                bool show = x >= 0 && x < len && (aimFire || x + dl <= len);
                // no dash inside the band of the Strike bubble over the target's head
                if (show && aimTarget >= 0) { float dy = from.y + dirY * (x + dl * 0.5f) - FightLayout.BodyTop(aimTarget).y; if (dy >= tk.aimSkipBand.x && dy <= tk.aimSkipBand.y) show = false; }
                aimDashes[i].gameObject.SetActive(show);
                if (!show) continue;
                float dlen = Mathf.Min(dl, len - x);
                aimDashes[i].rectTransform.anchoredPosition = new Vector2(x, 0); aimDashes[i].rectTransform.sizeDelta = new Vector2(dlen, dth);
                aimDashes[i].color = Fx.Hdr(aimCol, aimA * Dim(x + dlen * 0.5f));
            }
            aimBead.gameObject.SetActive(!aimFire);
            if (!aimFire)
            {
                float u = Mathf.Repeat(HeroesFx.Now / Mathf.Max(0.05f, tk.beadTime), 1f);
                float bx = len * Ease.InQuad(u);
                aimBead.rectTransform.anchoredPosition = new Vector2(bx, 0);
                aimBead.rectTransform.sizeDelta = Vector2.one * tk.beadSize * (0.7f + 0.5f * u);
                aimBead.color = Fx.Hdr(Color.Lerp(aimCol, Color.white, 0.5f), Ease.Bump(u, 0.15f) * Dim(bx));
            }
        }

        // ------------------------------------------------------------------ guard chip (Orrin)

        /// <summary>Paints the guard chip's hex, the flare's hex ring and the arrow once (white, tinted by the image colour).</summary>
        static void EnsureGuardSprites()
        {
            if (hexFillSp != null) return;
            var hex = new Vector2[6];
            for (int i = 0; i < 6; i++) { float an = (90 + 60 * i) * Mathf.Deg2Rad; hex[i] = new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * 0.9f; }
            var hp = new BossPaint(96, 96);
            hp.Fill(p => BossPaint.Poly(p, hex), (p, d, n) => d > -0.16f ? Color.white : new Color(0.05f, 0.04f, 0.08f, 0.92f), 0.03f);
            hexFillSp = hp.ToSprite("guard_hex", new Vector2(0.5f, 0.5f));
            var rp = new BossPaint(160, 160);
            rp.Fill(p => Mathf.Abs(BossPaint.Poly(p, hex)) - 0.045f, (p, d, n) => Color.white, 0.02f);
            hexRingSp = rp.ToSprite("guard_ring", new Vector2(0.5f, 0.5f));
            var ap = new BossPaint(64, 64);
            ap.Fill(p => BossPaint.Poly(p, new[] { new Vector2(-0.55f, -0.62f), new Vector2(0.7f, 0f), new Vector2(-0.55f, 0.62f) }), (p, d, n) => Color.white, 0.04f);
            arrowSp = ap.ToSprite("guard_arrow", new Vector2(0.5f, 0.5f));
        }

        /// <summary>
        /// The shield chip inside the marked card's top corner on the guard's side, arrow toward the guard who takes the hit
        /// (heroes.html fxA_marker): while a guarded strike is locked, and through the guarded beat until it fades after the
        /// hit. Part 9 fix: 56 px at canvas y 520 (screen row 1880), 62 px from the card centre, so it sits inside the card
        /// (inner edge of the lock bracket is 93 px out, top arm from y 558) instead of on the card border.
        /// </summary>
        void UpdateGuardChip(bool live)
        {
            if (guardRoot == null) return;
            var k = Tuning<BossStageTuning>.I;
            int gs = -1, ts = -1; float al = 0;
            bool fire = beatOn && HeroesFx.Now < beat.end;
            if (fire && beat.guard >= 0 && HeroesFx.Now < beat.hit + k.guardChipFade)
            {
                gs = beat.guard; ts = beat.target;
                al = HeroesFx.Now < beat.hit ? 1 : 1 - (HeroesFx.Now - beat.hit) / Mathf.Max(0.01f, k.guardChipFade);
            }
            else if (!fire && live && planGuard >= 0 && planGuardFrom >= 0) { gs = planGuard; ts = planGuardFrom; al = 1; }
            bool on = gs >= 0 && ts >= 0 && al > 0.001f;
            guardRoot.gameObject.SetActive(on);
            if (!on) return;
            float dir = gs > ts ? 1 : -1;
            guardRoot.anchoredPosition = new Vector2(HeroesFx.Card(ts).x + dir * k.guardChipFromCentre, k.guardChipY);
            float sz = k.guardChipSize * (1 + 0.06f * Mathf.Sin(HeroesFx.Now * Mathf.PI * 6));
            guardHex.rectTransform.sizeDelta = Vector2.one * sz; guardHex.color = new Color(k.guardColour.r, k.guardColour.g, k.guardColour.b, al);
            guardArrow.rectTransform.sizeDelta = Vector2.one * sz * 0.42f; guardArrow.rectTransform.anchoredPosition = new Vector2(dir * sz * 0.04f, 0);
            guardArrow.rectTransform.localScale = new Vector3(dir, 1, 1);
            guardArrow.color = new Color(k.guardColour.r, k.guardColour.g, k.guardColour.b, al);
        }

        // ------------------------------------------------------------------ hex and vulnerable: cracked glass

        // heroes.html fxC_bossFx crack lines, in units of the reach, y up (x, y pairs)
        static readonly float[][] GlassLines =
        {
            new[] { 0f, 0.2f, 0.3f, 0.5f, 0.35f, 0.9f }, new[] { 0f, 0.2f, -0.35f, 0.4f, -0.7f, 0.45f }, new[] { 0f, 0.2f, 0.1f, -0.2f, 0.5f, -0.55f },
            new[] { 0.1f, -0.2f, -0.25f, -0.5f, -0.3f, -0.9f }, new[] { 0.3f, 0.5f, 0.75f, 0.35f }, new[] { 0.1f, -0.2f, 0.62f, -0.12f },
        };

        void BuildGlass()
        {
            glassView = View; glassRoot = null;
            if (View == null || View.body == null) return;
            var go = new GameObject("HexGlass", typeof(RectTransform));
            glassRoot = (RectTransform)go.transform; glassRoot.SetParent(View.body, false);   // follows the body pose
            glassRoot.anchorMin = glassRoot.anchorMax = new Vector2(0.5f, 0.5f); glassRoot.pivot = new Vector2(0.5f, 0.5f);
            glassRoot.sizeDelta = Vector2.zero; glassRoot.anchoredPosition = Vector2.zero; glassRoot.SetAsLastSibling();
            var gg = new GameObject("glow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var grt = (RectTransform)gg.transform; grt.SetParent(glassRoot, false); grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0.5f);
            glassGlow = gg.GetComponent<Image>(); glassGlow.sprite = FxTex.Get(FxShape.Glow); glassGlow.material = FxMat.Add(2f); glassGlow.raycastTarget = false;
            glassDark = new LinePool(glassRoot, FxMat.Alpha()); glassWhite = new LinePool(glassRoot, FxMat.Add(2.2f));
            glassRoot.gameObject.SetActive(false);
        }

        /// <summary>
        /// While the boss is hexed or vulnerable: white cracks over a dark under-line across the body, glowing violet for a
        /// hex and amber for vulnerable, steady at glassSteady and flaring to full for glassFlash seconds on every hit.
        /// </summary>
        void UpdateGlass(bool live)
        {
            if (View == null) return;
            if (glassView != View) BuildGlass();
            if (glassRoot == null) return;
            var k = Tuning<BossStageTuning>.I;
            // hex only: the break's "open" state shows as the daze (stars, tilt, grey) since fight screen B, not as cracks
            bool on = live && G.hex > 0 && G.vuln <= 0;
            float since = HeroesFx.Now - View.LastHitAt;
            float fl = on && since >= 0 && since < k.glassFlash ? 1 - since / k.glassFlash : 0;
            float a = on ? Mathf.Max(k.glassSteady, fl) : 0;
            glassRoot.gameObject.SetActive(a > 0.001f);
            if (a <= 0.001f) return;
            glassRoot.SetAsLastSibling();
            float r = View.Size * k.glassReach;
            var tint = G.hex > 0 ? k.glassHex : k.glassVuln;
            glassGlow.rectTransform.anchoredPosition = new Vector2(0, 0.2f * r); glassGlow.rectTransform.sizeDelta = Vector2.one * r * (0.9f + 0.6f * fl);
            glassGlow.color = Fx.Hdr(tint, 0.25f * a + 0.5f * fl);
            glassDark.Begin(); glassWhite.Begin();
            float wd = k.glassShadow * (1 + 0.3f * fl), ww = k.glassWidth * (1 + 0.4f * fl);
            var dark = new Color(0.06f, 0.03f, 0.08f, 0.75f * a);
            var white = Fx.Hdr(Color.Lerp(tint, Color.white, 0.55f + 0.45f * fl), a);
            for (int pass = 0; pass < 2; pass++)   // all dark lines first so every white line draws over them
                foreach (var L in GlassLines)
                    for (int i = 2; i + 1 < L.Length; i += 2)
                    {
                        var p0 = new Vector2(L[i - 2], L[i - 1]) * r; var p1 = new Vector2(L[i], L[i + 1]) * r;
                        if (pass == 0) glassDark.Add(p0, p1, wd, dark); else glassWhite.Add(p0, p1, ww * (i == 2 ? 1f : 0.75f), white);
                    }
            glassDark.End(); glassWhite.End();
        }

        /// <summary>A pool of thin rotated bars used as line segments; lazily grown, the unused tail is hidden each frame.</summary>
        sealed class LinePool
        {
            readonly List<Image> items = new List<Image>(); readonly RectTransform parent; readonly Material mat; int n;
            public LinePool(RectTransform parent, Material mat) { this.parent = parent; this.mat = mat; }
            public void Begin() { n = 0; }
            public void Add(Vector2 p, Vector2 q, float w, Color col)
            {
                if (n == items.Count)
                {
                    var go = new GameObject("seg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    var rt = (RectTransform)go.transform; rt.SetParent(parent, false); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                    var im = go.GetComponent<Image>(); im.sprite = FxTex.Get(FxShape.Square); im.material = mat; im.raycastTarget = false;
                    items.Add(im);
                }
                var it = items[n++]; it.gameObject.SetActive(true);
                var d = q - p; float len = d.magnitude;
                it.rectTransform.anchoredPosition = (p + q) * 0.5f;
                it.rectTransform.sizeDelta = new Vector2(len + w * 0.5f, w);
                it.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                it.color = col;
            }
            public void End() { for (int i = n; i < items.Count; i++) if (items[i].gameObject.activeSelf) items[i].gameObject.SetActive(false); }
        }

        // the charge ring: an ellipse of 380 x 400 px round the boss, top first, clockwise. Narrower than heroes.html's
        // fxA_ring (610 x 430) so at the box row (canvas 2000) it runs between the trait and intent boxes, not over them.
        const float RingRx = 190, RingRy = 200, RingGap = 0.14f;
        static Vector2 RingPt(float a) => new Vector2(Mathf.Cos(a) * RingRx, -Mathf.Sin(a) * RingRy);

        void BuildMega()
        {
            var go = new GameObject("MegaRing", typeof(RectTransform));
            megaRoot = (RectTransform)go.transform; megaRoot.SetParent(S.Layer(FxLayer.BoardFx), false);
            megaRoot.anchorMin = megaRoot.anchorMax = Vector2.zero; megaRoot.anchoredPosition = HeroesFx.BossHome;
            var cg = new GameObject("chargeGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var cgr = (RectTransform)cg.transform; cgr.SetParent(megaRoot, false); cgr.anchorMin = cgr.anchorMax = new Vector2(0.5f, 0.5f);
            chargeGlow = cg.GetComponent<Image>(); chargeGlow.sprite = FxTex.Get(FxShape.Glow); chargeGlow.material = FxMat.Add(2f); chargeGlow.raycastTarget = false;
            chargeSwirl = Abilities.ElementFx.Part(megaRoot, "flip-portal-swirl", 100, Tuning<BossSheetsTuning>.I.charge.z);
            if (chargeSwirl != null) chargeSwirl.transform.SetAsFirstSibling();
            ringRoot = NewRoot("ring"); crackRoot = NewRoot("cracks");
            ringTrack = new LinePool(ringRoot, FxMat.Alpha()); ringFill = new LinePool(ringRoot, FxMat.Alpha()); ringCore = new LinePool(ringRoot, FxMat.Add(1.5f));   // plain blend so the ring reads in the boss accent, not washed to white
            crackDark = new LinePool(crackRoot, FxMat.Alpha()); crackWhite = new LinePool(crackRoot, FxMat.Alpha());
            dots = new Image[8];
            for (int i = 0; i < dots.Length; i++)
            {
                var d = new GameObject("dot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var drt = (RectTransform)d.transform; drt.SetParent(megaRoot, false); drt.sizeDelta = Vector2.one * 34;
                dots[i] = d.GetComponent<Image>(); dots[i].sprite = FxTex.Get(FxShape.Star); dots[i].material = FxMat.Add(3f); dots[i].raycastTarget = false;
            }
            // the mega's name and wait are in the boss plate's attack box, and how near it is to breaking is a status pill there
            megaRoot.gameObject.SetActive(false);
        }

        RectTransform NewRoot(string name)
        {
            var g = new GameObject(name, typeof(RectTransform)); var rt = (RectTransform)g.transform; rt.SetParent(megaRoot, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = Vector2.zero; return rt;
        }

        // The mega's name has its own row under the boss's middle: BROKEN (110 px) and DAZED stand on the middle with their icon
        // over them, so a break right after the warning reads as icon, word, name and nothing prints over anything.
        const float MegaNameRow = -115;

        /// <summary>The warning of a charging mega shows: the attack before it has played out.</summary>
        public bool MegaOn => megaWas;

        void UpdateMega(bool on, float charge, float cracks, BossState b)
        {
            if (on && !megaWas)
            {
                megaOnAt = HeroesFx.Now; ringShown = 0;
                HeroesAudio.Play(SoundId.MegaWarning); HeroesAudio.PlayMusic(MusicId.Mega);
                // the stamp lands 0.12 s after the band's white pop, in the accent with the boss's dark edge
                var name = b.D.Mega.Name.ToUpperInvariant(); var v = View;
                float startedAt = HeroesFx.Now; megaCancelledAt = -1;
                var edge = StampEdge.TryGetValue(b.D.Name, out var ec) ? ec : v.pal.outline;
                S.After(0.12f, () =>
                {
                    if (View != v || v == null || (BossView.EndingsEnabled && megaCancelledAt >= startedAt)) return;
                    var it = fx.Numbers.Stamp(name, fx.BossCentre + new Vector2(0, MegaNameRow), v.pal.accent, 84, 1.2f, edge);
                    megaWarningStamp = it;
                    if (it != null && it.data is TMP_Text tt) tt.outlineWidth = 0.3f;
                }, true);
            }
            if (!on && megaWas && !G.over) HeroesAudio.PlayMusic(MusicId.Fight);
            megaWas = on;
            megaRoot.gameObject.SetActive(on);
            if (!fx.Cine.Active) { bool warn = on && b.Timer <= 1; S.vignetteHold = warn ? 0.25f : 0; if (warn) S.vignetteColor = View.pal.accent * 0.5f; }
            if (!on) return;
            int total = Mathf.Max(1, b.D.Mega.T);
            float target = Mathf.Clamp(total - (b.Timer - 1), 0, total);
            ringShown += (target - ringShown) * Mathf.Clamp01(tickDt / 0.16f);
            if (Mathf.Abs(target - ringShown) < 0.01f) ringShown = target;
            float reveal = Mathf.Clamp01((HeroesFx.Now - megaOnAt) / 0.3f);
            var acc = View.pal.accent;
            DrawRing(total, ringShown, reveal, acc);
            DrawCracks(cracks);
            ChargeGlowAndMotes(ringShown / total, acc, View.pal.second);
            int n = Mathf.Clamp(total, 1, dots.Length), lit = Mathf.Clamp(total - b.Timer + 1, 0, n);
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i].gameObject.SetActive(i < n);
                // one dot at the middle of each segment, on the ellipse
                float a = -Mathf.PI / 2 + Mathf.PI * 2 * (i + 0.5f) / n;
                dots[i].rectTransform.anchoredPosition = RingPt(a);
                dots[i].color = i < lit ? Fx.Hdr(View.pal.second, 1) : new Color(1, 1, 1, 0.25f);
            }
        }

        /// <summary>
        /// heroes.html fxA_bossFx: the boss glows one step brighter per charged segment, and 6 to 20 motes per 0.7 s drift
        /// in from the ring toward it, more as it fills. Reduced motion keeps the glow and drops the motes.
        /// </summary>
        void ChargeGlowAndMotes(float sh, Color acc, Color sec)
        {
            var k = Tuning<BossStageTuning>.I;
            sh = Mathf.Clamp01(sh);
            chargeGlow.rectTransform.anchoredPosition = Vector2.zero; chargeGlow.rectTransform.sizeDelta = Vector2.one * k.chargeGlowSize;
            // a boss may tint and cap the glow so its painted figure stays readable (the Colossus: violet, half)
            chargeGlow.color = Fx.Hdr(View.ChargeGlowColour, Mathf.Min(0.9f, k.chargeGlowBase + k.chargeGlowStep * sh) * k.chargeGlowScale * Mathf.Clamp01(View.ChargeGlowShare));
            if (chargeSwirl != null)
            {
                // it turns and grows with the charge
                var sk = Tuning<BossSheetsTuning>.I; chargeSwirl.Show(HeroesFx.Now);
                chargeSwirl.rectTransform.localScale = Vector3.one * (Mathf.Lerp(sk.charge.x, sk.charge.y, sh) / 100f);
                var sc = View.ChargeGlowColour; sc.a = sh > 0 ? Mathf.Lerp(sk.chargeAlpha.x, sk.chargeAlpha.y, sh) : 0; chargeSwirl.color = sc;
            }
            bool still = S.feel != null && S.feel.reducedMotion;
            if (still || sh <= 0) { moteAcc = 0; return; }
            moteAcc += tickDt * (k.motesMin + (k.motesMax - k.motesMin) * sh) / Mathf.Max(0.05f, k.moteLife);
            int guard = 0;
            while (moteAcc >= 1 && guard++ < 8)
            {
                moteAcc -= 1;
                float an = Fx.Rand(0, Mathf.PI * 2);
                var home = HeroesFx.BossHome; var from = home + new Vector2(Mathf.Cos(an) * RingRx * 1.05f, Mathf.Sin(an) * RingRy * 1.05f);
                var col = Fx.Rand(0, 1) < 0.5f ? sec : acc; float size = k.moteSize * Fx.Rand(0.7f, 1.2f);
                S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Dot), from, Vector2.one * size, Fx.Hdr(col, 0), FxMat.Add(3f), k.moteLife, (it, p) =>
                {
                    it.rt.anchoredPosition = Vector2.Lerp(from, home, Ease.InQuad(p) * 0.85f);
                    it.img.color = Fx.Hdr(col, Ease.Bump(p, 0.2f));
                }, 0, true);
            }
        }

        // one arc segment per move: a dim track, then the filled part in the accent with a white core
        void DrawRing(int total, float fill, float reveal, Color acc)
        {
            ringTrack.Begin(); ringFill.Begin(); ringCore.Begin();
            float per = Mathf.PI * 2 / total;
            for (int i = 0; i < total; i++)
            {
                if (i * per / (Mathf.PI * 2) > reveal) continue;
                float a0 = -Mathf.PI / 2 + i * per + RingGap / 2, a1 = a0 + per - RingGap, f = Mathf.Clamp01(fill - i);
                Arc(ringTrack, a0, a1, 4, Fx.Hdr(acc, 0.4f));
                if (f > 0)
                {
                    float am = a0 + (a1 - a0) * f;
                    Arc(ringFill, a0, am, 10, Fx.Hdr(acc, 1f));
                    Arc(ringCore, a0, am, 4, Fx.Hdr(Color.white, 0.6f));
                }
            }
            ringTrack.End(); ringFill.End(); ringCore.End();
        }

        static void Arc(LinePool pool, float a0, float a1, float w, Color col)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt((a1 - a0) / 0.1f));
            var prev = RingPt(a0);
            for (int k = 1; k <= steps; k++) { var q = RingPt(Mathf.Lerp(a0, a1, (float)k / steps)); pool.Add(prev, q, w, col); prev = q; }
        }

        // five cracks run inward from the ring; their length is the break damage so far (heroes.html fxA_ring)
        static readonly float[] CrackAng = { -1.25f, 0.25f, 1.45f, 2.55f, 3.85f };
        void DrawCracks(float crack)
        {
            crackDark.Begin(); crackWhite.Begin();
            // a hit that grew the cracks thickens them for a moment (heroes.html crackT)
            bool hot = HeroesFx.Now - crackFlashAt < Tuning<BossStageTuning>.I.crackFlash;
            float wDark = hot ? 13 : 8, wWhite = hot ? 4 : 2;
            // the light edge in the boss accent half way to white, not pure white: white read as code "ZZ" marks over the ring
            var edge = Color.Lerp(View != null ? View.pal.accent : Color.white, Color.white, 0.5f); edge.a = 0.8f;
            if (crack > 0.02f)
            {
                for (int i = 0; i < CrackAng.Length; i++)
                {
                    float a = CrackAng[i], len = crack * 130f * (i % 2 == 1 ? 0.8f : 1f);
                    float nx = -Mathf.Cos(a), ny = -Mathf.Sin(a), tx = -ny, ty = nx;   // inward, in HTML screen axes (y down)
                    var start = new Vector2(Mathf.Cos(a) * RingRx, Mathf.Sin(a) * RingRy);
                    var prev = start;
                    for (int k = 1; k <= 5; k++)
                    {
                        float u = k / 5f, j = ((k * 7 + i * 3) % 5 - 2) * 2.5f;
                        var q = start + new Vector2(nx * len * u + tx * j, ny * len * u + ty * j);
                        crackDark.Add(new Vector2(prev.x, -prev.y), new Vector2(q.x, -q.y), wDark, new Color(0.1f, 0.07f, 0.13f, 1f));
                        crackWhite.Add(new Vector2(prev.x, -prev.y), new Vector2(q.x, -q.y), wWhite, edge);
                        prev = q;
                    }
                }
            }
            crackDark.End(); crackWhite.End();
        }
    }
}
