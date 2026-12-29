using System;
using System.Collections.Generic;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// One ability's storyboard. Subclass it in Presentation/Abilities, one class per <c>Sp.Kind</c>; the director finds
    /// every subclass by reflection, so adding a file is enough. Times are in the cutscene timeline <see cref="CineShot.t"/>
    /// (0 at the <c>cine</c> event, 0.9 at the <c>special</c> event, 1.2 at the end), which follows the rules' own
    /// countdown, so effects stay in step with the impact whatever the frame rate or hit-stop does. In full mode the
    /// director stretches the same timeline over 2.4 s (see <see cref="CutsceneDirector.ToStory"/>), so storyboards are
    /// written once; a real-time lifetime that must cover a stretch of timeline uses <see cref="CineShot.Real"/>.
    /// </summary>
    public abstract class AbilityFx
    {
        /// <summary>The <c>Sp.Kind</c> this storyboard plays (for example "nuke").</summary>
        public abstract string Kind { get; }
        /// <summary>False to skip the shared portrait band (kinds whose wind-up happens on the board).</summary>
        public virtual bool ShowsBand => true;
        /// <summary>True: the attack leaves the caster's own figure in the row, with a painted flare there (<see cref="CineShot.Launch"/>).
        /// False for a storyboard that ties its effect to the prop in the band and carries it on itself (Wren's thread, Sola's ribbons).</summary>
        public virtual bool LeavesFromRow => true;
        /// <summary>Called once on the <c>cine</c> event, after the shared layers are built.</summary>
        public virtual void Begin(CineShot s) { }
        /// <summary>Called every frame while the shot runs. Use <see cref="CineShot.At"/> for one-off beats.</summary>
        public virtual void Tick(CineShot s) { }
        /// <summary>
        /// Called on the <c>special</c> event (t = 0.9): the rules have just applied the ability. <paramref name="special"/>
        /// carries the kind's extras (n, cells, from, miss, ban, cell). The boss number and bar are shown by the director.
        /// </summary>
        public abstract void Impact(CineShot s, GameEvent special);
        /// <summary>A hook for Showcase tests: seconds after the impact worth capturing for this kind's result.</summary>
        public virtual float ResultShotDelay => 0.12f;
    }

    /// <summary>The state of one running cutscene, handed to its <see cref="AbilityFx"/>.</summary>
    public sealed class CineShot
    {
        public HeroesFx fx; public FxStage S;
        public int slot, id, c; public Hero hero; public SpDef sp; public string kind;
        public Color core, glow, shadow, rarity;
        public HeroArtLibrary.Entry art;
        /// <summary>Timeline seconds: 0 at cine, 0.9 at impact, 1.2 at end (past 1.2 while the aftermath fades).</summary>
        public float t;
        public bool impacted; public GameEvent special; public float impactAt;
        /// <summary>A Lab preview: no rules cine behind it, the director fires the impact itself.</summary>
        public bool preview;
        /// <summary>A Lab finisher preview: the nuke shot with the team-up finisher stamp at the hit (HTML cdStartTest 'finisher').</summary>
        public bool finisher;
        /// <summary>Full mode: the timeline is stretched over the 2.4 s cutscene clock (fast effects off).</summary>
        public bool full;
        /// <summary>The cutscene clock in real seconds (HTML cdTime): equals <see cref="t"/> in fast mode.</summary>
        public float clock;
        /// <summary>The portrait band (masked) and its art layers; null when the kind skips the band or has no art.</summary>
        public RectTransform band, bandContent, bgImg, charImg, fxImg;
        public Vector2 bandHome;
        /// <summary>The hero's numbers for the band (place, prop points, motion); null when the kind skips the band.</summary>
        public HeroBandTuning.Look look;
        /// <summary>The figure picture itself (charImg is its transform); null when the hero has no picture at all.</summary>
        public LivingFigure figure;
        /// <summary>True for slots 0 to 2, whose band slides in from the left.</summary>
        public bool figureRight;
        readonly List<GameObject> owned = new List<GameObject>();
        readonly HashSet<string> once = new HashSet<string>();

        public Game G => fx.G;
        public Vector2 Card => HeroesFx.Card(slot);
        public Vector2 CardTop => HeroesFx.CardTop(slot);
        public Vector2 Boss => fx.BossCentre;
        public float SinceImpact => impacted ? t - impactAt : -1;

        /// <summary>Ties an effect's lifetime to the shot: it is destroyed when the shot ends or is cut.</summary>
        public FxItem Own(FxItem it) { if (it != null) owned.Add(it.go); return it; }
        public GameObject Own(GameObject go) { if (go != null) owned.Add(go); return go; }
        public ParticleSystem Own(ParticleSystem ps) { if (ps != null) owned.Add(ps.gameObject); return ps; }
        /// <summary>True the first time it is called with this key.</summary>
        public bool Once(string key) => once.Add(key);
        /// <summary>True on the first frame at or after <paramref name="time"/> (timeline seconds).</summary>
        public bool At(float time, string key) => t >= time && once.Add(key);
        /// <summary>0..1 progress through [a, b] of the timeline.</summary>
        public float Win(float a, float b) => Ease.Win(t, a, b);
        /// <summary>Real seconds the shot takes to go from timeline <paramref name="a"/> to <paramref name="b"/>: b - a in
        /// fast mode, longer in full mode. Use it for real-time lifetimes that must last a stretch of the timeline.</summary>
        public float Real(float a, float b) => full ? CutsceneDirector.ToClock(b, posed) - CutsceneDirector.ToClock(a, posed) : b - a;
        /// <summary>The timeline moment that lies <paramref name="seconds"/> real seconds before <paramref name="time"/>.</summary>
        public float Before(float time, float seconds) => full ? CutsceneDirector.ToStory(CutsceneDirector.ToClock(time, posed) - seconds, posed) : time - seconds;

        /// <summary>
        /// True when the caster's figure in the row has painted poses. The band then shuts early and time slows just before
        /// the release, so the row shows a few frames of the windup before the strike. The release, the hit and the end
        /// stay where they are.
        /// </summary>
        public bool posed;
        /// <summary>Story seconds the band wipes shut between. Anything tied to the figure in the band has to be gone by the second one.</summary>
        public Vector2 BandShut
        {
            get
            {
                if (posed) { var p = Tuning<HeroPoseTuning>.I; return full ? p.bandShut : p.bandShutFast; }
                var k = Tuning<HeroBandTuning>.I; return fromRow ? k.bandShut : k.bandShutOwn;
            }
        }

        /// <summary>Converts a point local to <paramref name="rt"/> into play px (effect layer space).</summary>
        public Vector2 ToPlay(RectTransform rt, Vector2 local)
        {
            if (rt == null) return S.size / 2;
            var w = rt.TransformPoint(local);
            return S.Layer(FxLayer.Impact).InverseTransformPoint(w);
        }

        // ------------------------------------------------------------------ the prop, and particles that keep the settings' rules

        /// <summary>Fast effects is on: the same story in 1.2 s, fewer particles, no drift over the eyes, no break-out.</summary>
        public bool Fast => !full;
        /// <summary>Reduced motion is on: nothing sways, flies or zooms; fade things in where they stand.</summary>
        public bool Calm => S != null && S.feel != null && S.feel.reducedMotion;
        /// <summary>The layer for anything that has to stay in front of the figure in the band. The break-out is a copy of the
        /// figure over the band, so with one the particles on the prop go over it too; without one they stay with the band.</summary>
        public FxLayer PropLayer => full && !Calm && figure != null ? FxLayer.CineFront : FxLayer.CineMid;
        /// <summary>Share of the particles to show under the current settings (1 with full effects).</summary>
        public float Amount { get { var k = Tuning<HeroBandTuning>.I; return Calm ? k.calmAmount : Fast ? k.fastAmount : 1f; } }

        /// <summary>
        /// Where a prop of the figure in the band is now, play px: the name from HeroBandTuning ("tongs", "conch", "acorn"),
        /// or none for the first one, where the attack starts. It follows the lean, the throw and the break-out. Without a
        /// figure it is the middle of the band's sigil, and without a band the hero's head in the row. A caster with painted
        /// poses takes it over as the band shuts: the point goes to the prop of its coiled figure in the row.
        /// </summary>
        public Vector2 Prop(string name = null)
        {
            var at = BandProp(name); if (!posed) return at;
            var shut = BandShut; float k = Ease.InOutSine(Win(shut.x, shut.y));
            return k > 0 && fx.game != null && fx.game.HeroTip(slot, HeroPose.Windup, out var tip) ? Vector2.Lerp(at, tip, k) : at;
        }

        /// <summary><see cref="Prop"/> on the figure in the band, also after the band has shut.</summary>
        public Vector2 BandProp(string name = null)
        {
            if (charImg == null) return HeroesFx.CardHead(slot);
            if (figure == null || look == null || look.props.Length == 0) return ToPlay(charImg, Vector2.zero);
            var p = look.props[0];
            if (!string.IsNullOrEmpty(name))
            {
                bool found = false;
                foreach (var x in look.props) if (x.name == name) { p = x; found = true; break; }
                if (!found && Once("noprop." + name)) Debug.LogWarning("[HeroBand] " + look.slug + " has no prop called " + name);
            }
            return ToPlay(charImg, OnPicture(p.at));
        }

        /// <summary>A point given as shares of the picture (x from the left, y from the top) in charImg's local pixels.</summary>
        public static Vector2 OnPicture(Vector2 share) { var size = Tuning<CutsceneTuning>.I.charSize; return new Vector2((share.x - 0.5f) * size.x, (0.5f - share.y) * size.y); }

        /// <summary>Puts the lit copy of the caster on its figure in the row. The row calls it once the figure has its pose for the frame.</summary>
        public Action followRow;
        Vector2? launch, bandLaunch;
        /// <summary>The storyboard's <see cref="AbilityFx.LeavesFromRow"/>.</summary>
        public bool fromRow = true;
        /// <summary>The prop in the band the power is let go at: the first one, or the hero's launchInBand when there is no break-out to show it.</summary>
        public string LaunchProp => look != null && (Fast || Calm) ? look.launchInBand : null;
        /// <summary>That prop in the band, where it was the first time this was asked (ask at the release). Only for what ends in the band, as Vessa's swing does.</summary>
        public Vector2 BandLaunch { get { if (bandLaunch == null) bandLaunch = Prop(LaunchProp); return bandLaunch.Value; } }
        /// <summary>
        /// Where the attack starts, frozen the first time it is asked (ask at the release, so every part keeps one start point):
        /// the prop of the caster's own figure in the hero row, which is lit and flares as the band shuts. The flight then has
        /// its caster behind it in every frame; the big figure in the band is gone a moment after the release.
        /// </summary>
        public Vector2 Launch { get { if (!fromRow) return BandLaunch; if (launch == null) launch = RowPoint(); return launch.Value; } }

        /// <summary>Where something stays tied to the caster in the row after the release (Wren's thread): the strike pose's tip, else the middle of the figure.</summary>
        public Vector2 RowHold => fx.HasStrike(slot) ? Launch : HeroesFx.Card(slot);

        /// <summary>The start point on the caster's figure in the row (HeroBandTuning.rowProps), play px, clear of the ledge and of the screen's sides.</summary>
        public Vector2 RowPoint()
        {
            var k = Tuning<HeroBandTuning>.I; var img = fx.HeroFigure(slot); Vector2 at = HeroesFx.CardHead(slot);
            // a hero with painted poses starts it at the tip of its strike pose, which shows on this same frame
            if (fx.game != null && fx.game.HeroStrikeTip(slot, out var tip)) return new Vector2(tip.x, Mathf.Max(tip.y, HeroesFx.CardFeet(slot).y + k.rowAboveLedge));
            // a Lab preview plays a stand-in on this slot, so ask for the hero who really stands there
            var who = G != null && slot < G.team.Length ? G.team[slot] : hero;
            if (img != null && k.RowProp(HeroArtLibrary.Slug(who.Name), out var share))
            {
                var r = img.rectTransform.rect;
                at = ToPlay(img.rectTransform, new Vector2(r.xMin + share.x * r.width, r.yMax - share.y * r.height));
            }
            return new Vector2(Mathf.Clamp(at.x, k.rowFromSide, HeroesFx.W - k.rowFromSide), Mathf.Max(at.y, HeroesFx.CardFeet(slot).y + k.rowAboveLedge));
        }

        /// <summary>A copy of the recipe with the settings applied: fewer particles with Fast effects or Reduced motion, and at half speed and with no streaks under Reduced motion.</summary>
        public FxBurst Ruled(FxBurst b)
        {
            b = b.Clone(); float a = Amount;
            if (a < 1) { if (b.count > 0) b.count = Mathf.Max(1, Mathf.RoundToInt(b.count * a)); b.rate *= a; b.start = Mathf.RoundToInt(b.start * a); }
            if (Calm) { float v = Tuning<HeroBandTuning>.I.calmSpeed; b.speedMin *= v; b.speedMax *= v; b.gravity *= v; b.orbit *= v; b.spin *= v; b.noise *= v; b.stretch = false; }
            return b;
        }

        /// <summary>Emits a recipe by the settings' rules; it goes when the shot ends. For leftovers that outlive the shot use Fx.Emit with <see cref="Ruled"/>.</summary>
        public ParticleSystem Emit(FxLayer layer, Vector2 pos, FxBurst b) => Own(Fx.Emit(layer, pos, Ruled(b)));
        /// <summary>One system for many places (gems, heroes), by the settings' rules; <paramref name="most"/> caps the total.</summary>
        public ParticleSystem EmitAt(FxLayer layer, IList<Vector2> points, FxBurst b, int most = 0) => Own(Fx.EmitAt(layer, points, Ruled(b), most));
        /// <summary>Moves an emitter with a point (play px) for as long as it lives. Set <see cref="FxBurst.trail"/> for a trail that stays in the air.</summary>
        public ParticleSystem Follow(ParticleSystem ps, Func<Vector2> point) => Fx.Follow(ps, point);

        /// <summary>A trail behind a moving point (play px) from now until story time <paramref name="until"/>, at the recipe's
        /// rate. It runs on real time, so the half-speed wind-up and hit-stop do not stretch it.</summary>
        public ParticleSystem Trail(FxLayer layer, Func<Vector2> point, FxBurst b, float until)
        {
            b = Ruled(b); b.trail = true; b.real = true; b.duration = Mathf.Max(0.05f, Real(t, until));
            if (b.rate <= 0) b.rate = b.count / b.duration;
            return Own(Fx.Follow(Fx.Emit(layer, point(), b), point));
        }

        /// <summary>Particles pulled into a prop from <paramref name="radius"/> px around until story time <paramref name="until"/>: the recipe's count, spread over that time.</summary>
        public ParticleSystem Gather(FxLayer layer, string prop, FxBurst b, float radius, float until)
        {
            b = b.Clone(); b.inward = radius; b.rate = 0; b.start = 0;
            return Trail(layer, () => Prop(prop), b, until);
        }

        /// <summary>Particles that drift over the eyes and on over the hero band in one stream, from now until story time <paramref name="until"/>.</summary>
        /// <param name="box">The area they fill, canvas px; null: the whole band (HeroBandTuning.driftBox).</param>
        /// <param name="shift">How far that area lies from the middle, along the band, canvas px.</param>
        public ParticleSystem Drift(FxBurst b, float until, Vector2? box = null, float shift = 0)
        {
            var k = Tuning<HeroBandTuning>.I; var c = Tuning<CutsceneTuning>.I; var e = Tuning<CutinBeatTuning>.I;
            b = b.Clone(); b.box = box ?? k.driftBox; b.boxAngle = c.bandRot;
            bool eyes = CutinBeat.Has(this); var aside = (Vector2)(Quaternion.Euler(0, 0, c.bandRot) * Vector2.right) * shift;
            return Trail(FxLayer.CineMid, () => aside + (eyes ? Vector2.Lerp(CutinBeat.Centre, c.bandCentre, Ease.InOutSine(Win(e.shotStart, e.slideEnd))) : c.bandCentre), b, until);
        }

        /// <summary>Boss parts for impact-frame silhouettes.</summary>
        public RectTransform[] BossTargets => fx.Boss.View != null ? fx.Boss.View.Targets : null;

        /// <summary>Takes everything the shot owns off the screen. Destroy only works later in the frame, and a picture that had lost its
        /// mask was drawn whole over the fight until then, so each object is switched off first.</summary>
        public void Kill()
        {
            foreach (var go in owned) if (go != null) { go.SetActive(false); UnityEngine.Object.Destroy(go); }
            owned.Clear();
        }
    }

    /// <summary>Plays the bolt-and-ring fallback for kinds that have no storyboard yet.</summary>
    public sealed class GenericAbility : AbilityFx
    {
        public override string Kind => "*";
        FxItem bolt;
        public override void Tick(CineShot s)
        {
            if (s.At(0.62f, "rel")) bolt = s.Own(Fx.Bolt(FxLayer.Impact, s.CardTop, s.Boss, s.glow, 0.27f, 110, 120, null, FxShape.Glow, 4f, 12, 0, true, true));
        }
        public override void Impact(CineShot s, GameEvent sp)
        {
            if (bolt != null && bolt.Alive) UnityEngine.Object.Destroy(bolt.go);
            Fx.ImpactFrame(s.shadow, s.Boss, s.glow, s.BossTargets, 2, kit: true);
            Fx.Ring(FxLayer.Impact, s.Boss, s.glow, 40, 360, 0.35f, 3f);
            Fx.Emit(FxLayer.Impact, s.Boss, Fx.Sparks(s.core, s.glow));
            s.S.Shake(4, Vector2.up); s.S.HitStop(2); s.S.PostPulse(0.7f);
        }
    }

    /// <summary>
    /// Runs ability cutscenes. On <c>cine</c> it builds the shared layers (dim, letterbox, slanted portrait band with
    /// parallax art, name card, speed lines, vignette, camera push) and hands the shot to the kind's storyboard; on
    /// <c>special</c> it plays the impact. It never touches Time.timeScale. In full mode (fast effects off) it holds the
    /// rules' steps for a lead-in before the cine runs and a beat after the hit, through <see cref="HoldRules"/> only,
    /// like the HTML cutscene director (cdSync, cdHold, cdTick, cdTime).
    /// </summary>
    public sealed class CutsceneDirector
    {
        readonly HeroesFx fx;
        CineShot shot; AbilityFx ability; HeroBand heroBand;
        bool awaitingHit;
        int pendingSlot = -1;   // full mode: a cine event that arrived while the hold waits for a boss beat; built once it starts
        static Dictionary<string, Type> registry;

        public CutsceneDirector(HeroesFx fx) { this.fx = fx; }
        FxStage S => fx.S;
        public CineShot Shot => shot;
        /// <summary>True while a cutscene is on screen (its rules window has not ended).</summary>
        public bool Active => (shot != null && shot.t < Data.Cine) || (hold != null && hold.preview) || queue.Count > 0;

        // preview queue (HTML CDQ): kinds waiting to play one after another
        readonly Queue<string> queue = new Queue<string>();
        /// <summary>Kinds PreviewAll plays: every hero kind in the HTML's order, the boss-only kinds, then the finisher.</summary>
        public static readonly string[] AllKinds = { "strike", "sweep", "nuke", "nukex", "lastx", "burn", "hex", "stun", "ban", "convert", "open", "piece", "siphon", "shield", "selfshield", "healx", "rally", "revive", "frenzy", "forge", "stash", "feed", "shatter", "wash", "temper", "rekindle", "surge", "stoke", "swell", "bloom", "banish", "riposte", "countdown", "fathom", "blossom", "bash", "sunspot", "castnet", "wall", "gate", "kiln", "longshot", "reread", "hightide", "doublestep", "finisher" };

        // ------------------------------------------------------------------ rules hold (HTML cdSync, cdHold, cdTick, cdTime)

        /// <summary>Tests force a mode here (true fast, false full); null reads the Fast effects setting.</summary>
        public static bool? FastOverride;
        static bool ShortCutscenes => FastOverride ?? HeroesGame.FastFx;
        // Shared particles and poses also use fast tuning during an abbreviated cast. A previous shot's
        // visual tail cannot choose the pace of the next cast, which uses ShortCutscenes directly.
        public static bool FastMode => ShortCutscenes || (HeroesFx.I != null && HeroesFx.I.Cine?.ShowingShortCast == true);
        bool ShowingShortCast => shot != null && !shot.preview && !shot.full && shot.t < Data.Cine;

        /// <summary>Full mode, as CD_MODE.full: hold A before the cine runs, hold B after the hit.</summary>
        public const float HoldA = 0.9f, HoldB = 0.3f;
        /// <summary>Logic seconds from the cast to the hit (0.9).</summary>
        public static readonly float Run = (float)(Data.Cine - Data.CineHit);
        const float WaitMax = 2.5f, LifeMax = 12f;   // wait for a boss beat to land; failsafe: no cutscene holds longer than this

        sealed class Hold
        {
            public Cine k; public bool preview, full, started, hit, hitDone, fail, done;
            public float A, B, wait, life, ha, hb, lp;
        }
        Hold hold; Cine seenCine;

        /// <summary>True while a cutscene owns the rules clock (a full-mode cast or any preview).</summary>
        public bool Holding => hold != null;
        /// <summary>True while hold A or the boss-beat wait runs (the rules' cine has not started counting).</summary>
        public bool InLeadIn => hold != null && !hold.hit && (!hold.started || hold.ha < hold.A);

        /// <summary>Start, hit and end of the hold, from the rules' g.cine (never from the cine event, which drains after the steps).</summary>
        void Sync()
        {
            var g = fx.G; if (g == null) return;
            if (hold != null && (hold.preview ? hold.done : hold.k != g.cine)) hold = null;
            if (hold == null && g.cine != null && g.cine != seenCine)
            {
                seenCine = g.cine;
                // Fires is the actual hero's count and advances at contact, so this works for both tapped and queued casts.
                // Choose once per cast. An explicit Short cutscenes preference still takes precedence.
                bool repeat = SettingsStore.I.GetBool(HeroesSettings.BriskCasts) && g.team[g.cine.Slot].Fires > 0;
                if (!ShortCutscenes && !repeat) hold = new Hold { k = g.cine, full = true, A = HoldA, B = HoldB };
            }
            if (hold != null && !hold.hit && (hold.preview ? hold.lp >= Run : hold.k.Hit)) hold.hit = true;
        }

        /// <summary>HeroesGame asks before every fixed rules step: true means do not step this frame (cdHold).</summary>
        public bool HoldRules()
        {
            Sync(); var g = fx.G;
            if (hold == null || g == null || g.offer != null) return false;   // an open boost offer stops Step on its own
            if (hold.preview || !hold.started) return true;                    // a preview holds the whole way; a cast waits for a boss beat
            if (!hold.hit)
            {
                if (g.over) hold.A = Mathf.Min(hold.A, hold.ha);              // never hold a fight that is over
                return hold.ha < hold.A;
            }
            return !hold.hitDone || hold.hb < hold.B;                          // also hold until the impact frame has been drawn
        }

        /// <summary>Once per unpaused frame with real seconds: advances the hold clocks (cdTick).</summary>
        public void HoldTick(float dt)
        {
            Sync(); var g = fx.G;
            if (hold == null || g == null || g.offer != null) return;
            var h = hold; h.life += dt;
            if (h.life > LifeMax && !h.fail) { h.fail = true; h.started = true; h.A = h.ha; h.B = 0; h.hb = 0; if (h.preview) h.done = true; return; }
            if (!h.started) { h.wait += dt; if (!g.over && fx.BeatBusy && h.wait < WaitMax) return; h.started = true; return; }
            if (h.ha < h.A) { h.ha = Mathf.Min(h.A, h.ha + dt); return; }
            if (!h.hit) { if (h.preview) h.lp = Mathf.Min(Run, h.lp + dt); return; }
            h.hitDone = true;   // a frame has been drawn since the hit, so the impact frame is on screen
            if (h.hb < h.B) { h.hb = Mathf.Min(h.B, h.hb + dt); return; }
            if (h.preview) { h.lp = Mathf.Min((float)Data.Cine, h.lp + dt); if (h.lp >= Data.Cine) h.done = true; }
        }

        /// <summary>The cutscene clock T in real seconds (cdTime): hold A, then the cine's own progress, then hold B after the hit.</summary>
        public float Clock
        {
            get
            {
                if (hold == null || !hold.started) return 0;
                var g = fx.G;
                float lp = hold.preview ? hold.lp : g != null && hold.k == g.cine ? (float)(Data.Cine - hold.k.T) : (float)Data.Cine;
                return !hold.hit ? Mathf.Min(hold.ha, hold.A) + Mathf.Min(lp, Run) : hold.A + lp + hold.hb;
            }
        }

        // Full-mode clock T to storyboard timeline t (written for the fast 1.2 s timeline). The intro (eyes close-up, band,
        // name card) stretches across hold A, as CD_MODE.full.win.intro [0, 0.95]; the last 0.28 s before the impact run
        // at 1:1 so release bolts timed in real seconds still land on the impact at T 1.8 (= A + Run, the rules' hit);
        // impact and result follow the full windows (impact [1.8, 2.15], outro to 2.4). Past 2.4 time runs 1:1.
        static readonly float[] KnotT = { 0f, 0.95f, 1.52f, 1.8f, 2.15f, 2.4f };
        static readonly float[] KnotS = { 0f, 0.3f, 0.62f, 0.9f, 1.05f, 1.2f };
        // A caster with painted poses: the band part runs a little quicker and shuts at story 0.605, and the 0.16 s saved show
        // the coiled figure in the row (about 5 frames at 30 a second). The release, the hit and the end keep their clock times.
        static readonly float[] PosedT = { 0f, 0.95f, 1.36f, 1.52f, 1.8f, 2.15f, 2.4f };
        static readonly float[] PosedS = { 0f, 0.3f, 0.605f, 0.62f, 0.9f, 1.05f, 1.2f };

        /// <summary>Full-mode cutscene clock (real seconds) to storyboard timeline seconds.</summary>
        /// <param name="posed">The caster has painted poses (<see cref="CineShot.posed"/>).</param>
        public static float ToStory(float T, bool posed = false) => Remap(T, posed ? PosedT : KnotT, posed ? PosedS : KnotS);
        /// <summary>Storyboard timeline seconds to the full-mode cutscene clock (inverse of <see cref="ToStory"/>).</summary>
        public static float ToClock(float t, bool posed = false) => Remap(t, posed ? PosedS : KnotS, posed ? PosedT : KnotT);

        static float Remap(float x, float[] from, float[] to)
        {
            if (x <= from[0]) return to[0] + (x - from[0]);
            for (int i = 1; i < from.Length; i++)
                if (x <= from[i]) return Mathf.Lerp(to[i - 1], to[i], (x - from[i - 1]) / (from[i] - from[i - 1]));
            return to[to.Length - 1] + (x - from[from.Length - 1]);
        }

        /// <summary>A new fight: forget the hold (the rules' cine objects are new).</summary>
        public void ResetHold() { hold = null; seenCine = null; pendingSlot = -1; queue.Clear(); }

        // ------------------------------------------------------------------ registry

        static void BuildRegistry()
        {
            registry = new Dictionary<string, Type>();
            foreach (var t in typeof(AbilityFx).Assembly.GetTypes())
            {
                if (t.IsAbstract || !typeof(AbilityFx).IsAssignableFrom(t) || t == typeof(GenericAbility)) continue;
                try { var a = (AbilityFx)Activator.CreateInstance(t); registry[a.Kind] = t; }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        /// <summary>A fresh storyboard for a kind (the generic one when none is registered).</summary>
        public static AbilityFx Make(string kind)
        {
            if (registry == null) BuildRegistry();
            return kind != null && registry.TryGetValue(kind, out var t) ? (AbilityFx)Activator.CreateInstance(t) : new GenericAbility();
        }

        public static bool Has(string kind) { if (registry == null) BuildRegistry(); return kind != null && registry.ContainsKey(kind); }

        /// <summary>Every hero ability kind in Data.Heroes that has no storyboard (for the coverage test).</summary>
        public static List<string> MissingKinds()
        {
            var kinds = new HashSet<string>();
            foreach (var col in Data.Heroes) foreach (var h in col) kinds.Add(h.Sp.Kind);
            return kinds.Where(k => !Has(k)).OrderBy(k => k).ToList();
        }

        // ------------------------------------------------------------------ lifecycle

        public void Begin(int slot)
        {
            var g = fx.G;
            if (slot < 0 || slot >= g.team.Length) return;
            Sync();
            // full mode waiting for a boss beat: build the shot when the hold starts, so its real-time intro is not spent at T 0
            if (hold != null && !hold.preview && !hold.started && hold.k == g.cine) { Abort(); pendingSlot = slot; return; }
            Start(slot, g.team[slot], g.cine != null ? g.cine.Id : -1);
        }

        /// <summary>
        /// Plays the shot for an ability kind on a stand-in hero (the first hero in Data.Heroes with that kind), on the card
        /// of the team hero of the same colour. The rules are not touched: the impact fires from a made-up special event at
        /// 0.9 s, and no boss hit follows. For the Lab panel. Returns false for an unknown kind.
        /// </summary>
        public bool Preview(string kind)
        {
            bool finisher = kind == "finisher";
            if (finisher) kind = "nuke";   // the finisher preview is the nuke shot plus the finisher stamp
            HeroDef def = null; int c = -1;
            for (int i = 0; i < Data.Heroes.Length && def == null; i++)
                foreach (var hd in Data.Heroes[i]) if (hd.Sp.Kind == kind) { def = hd; c = i; break; }
            // a kind of the old ability set (no code-default hero has it since the 15 Dec switch): the hero that had it
            if (def == null && AbilitySets.FindOld(kind, out var oldHero, out var oldSp))
                for (int i = 0; i < Data.Heroes.Length && def == null; i++)
                    foreach (var hd in Data.Heroes[i]) if (hd.Name == oldHero) { def = hd.Clone(); def.Sp = oldSp; c = i; break; }
            var g = fx.G;
            if (kind == null || g == null || g.team.Length == 0) return false;
            int slot = 0;
            Hero stand;
            if (def == null)
            {
                // strike, sweep, open, piece: no hero has them, so a stand-in plays the generic shot (HTML cdTestHero)
                c = 2;
                for (int s = 0; s < g.team.Length; s++) if (g.team[s].C == c) { slot = s; break; }
                string nm = char.ToUpperInvariant(kind[0]) + kind.Substring(1);
                stand = new Hero { C = c, Slot = slot, R = 0, Name = "Stand-in", Passive = "", Want = "", Hp = 100, Max = 100, Atk = 25, Need = 1, Sp = new SpDef { Name = nm, Kind = kind, Hit = 10, Pow = 1 } };
            }
            else
            {
                for (int s = 0; s < g.team.Length; s++) if (g.team[s].C == c) { slot = s; break; }
                stand = new Hero { C = c, Slot = slot, R = def.R, Name = def.Name, Passive = def.Passive, Want = def.Want, Hp = def.Hp, Max = def.Hp, Atk = def.Atk, Need = def.Need, Sp = def.Sp.Clone() };
            }
            // a preview holds the rules the whole way (HTML CD.test), on the full or fast clock
            bool full = !ShortCutscenes;
            hold = new Hold { preview = true, full = full, A = full ? HoldA : 0, B = full ? HoldB : 0 };
            if (g.cine != null) seenCine = g.cine;
            Start(slot, stand, int.MinValue);
            if (shot != null) { shot.preview = true; shot.finisher = finisher; }
            return shot != null;
        }

        /// <summary>
        /// Queues a preview of every kind (the 17 hero kinds, strike, sweep, open, piece and the finisher), one after
        /// another on the current fight (HTML cdTest). Returns false when there is no fight or a cutscene is already on.
        /// </summary>
        public bool PreviewAll()
        {
            var g = fx.G;
            if (g == null || g.team.Length == 0 || Active) return false;
            queue.Clear();
            foreach (var k in AllKinds) queue.Enqueue(k);
            return true;
        }

        /// <summary>Starts the next queued preview once the last one has finished and gone.</summary>
        void NextQueued()
        {
            if (queue.Count == 0 || shot != null || hold != null) return;
            while (queue.Count > 0) if (Preview(queue.Dequeue())) return;
        }

        static GameEvent PreviewSpecial(CineShot s)
        {
            var cells = new List<int> { 6, 7, 8, 11, 12, 13, 16, 17, 18 };
            return new GameEvent("special").Add("slot", s.slot).Add("kind", s.kind).Add("n", 3).Add("cells", cells).Add("from", (s.slot + 1) % 5).Add("cell", 12);
        }

        void Start(int slot, Hero h, int id)
        {
            Abort();
            shot = new CineShot
            {
                fx = fx, S = S, slot = slot, id = id, c = h.C, hero = h, sp = h.Sp, kind = h.Sp.Kind,
                core = HeroesPalette.Core(h.C), glow = HeroesPalette.Glow(h.C), shadow = HeroesPalette.Shadow(h.C), rarity = HeroesPalette.Rarity(h.R),
                art = HeroArtLibrary.HeroArt(h.Name),
            };
            shot.full = hold != null && hold.full && (id == int.MinValue ? hold.preview : !hold.preview && hold.k != null && hold.k.Id == id);
            ability = Make(shot.kind); heroBand = null; // Sola's ribbons and Wren's thread leave the band on their own, unless the figure in the row has a strike pose to send them from
            shot.posed = fx.HasStrike(slot); shot.fromRow = ability.LeavesFromRow || shot.posed;
            awaitingHit = false;
            try
            {
                BuildShared(shot, ability.ShowsBand);
                BuildHandOver(shot);
                if (shot.band != null) { heroBand = HeroBand.Make(HeroArtLibrary.Slug(shot.hero.Name)); heroBand.Begin(shot); }
                ability.Begin(shot);
                HeroesAudio.Cast(h.C, HeroesAudio.PanFor(slot / 4f));   // the cut-in starts
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Cuts the running shot at once (new fight, or a new cine arriving early).</summary>
        public void Abort()
        {
            if (shot != null) shot.Kill();
            shot = null; ability = null; heroBand = null; awaitingHit = false; pendingSlot = -1;
            if (S != null) { S.holdZoom = 0; S.vignetteHold = 0; S.saturationHold = 0; }
            FxClock.Slow = 1f;
        }

        public void Special(GameEvent e)
        {
            int slot = e.Int("slot");
            if (shot == null || shot.slot != slot || shot.impacted) { Begin(slot); if (shot == null) return; shot.t = 0.9f; }
            shot.impacted = true; shot.special = e; shot.impactAt = shot.t;
            FxClock.Slow = 1f;
            awaitingHit = true;
            try { ability.Impact(shot, e); }
            catch (Exception ex) { Debug.LogException(ex); }
            HeroesAudio.Cast(shot.c); Haptics.Hit(5);   // and again as it hits
            if (shot.finisher) Teamup(new GameEvent("teamup").Add("n", 5).Add("finisher", true));
        }

        /// <summary>
        /// The ability's own boss hit (the first bosshit after the special, same slot): shows a big number and the boss
        /// reaction and returns true so the director does not fly an orb for it. A hit of 0 or less (the Lab switch
        /// boardonly sends one so the cast still lands) shows no number. A surge recast's old wave hit arrives before the
        /// new special, while awaitingHit is still false (set only in Special, cleared in Start), so it takes the plain path.
        /// </summary>
        public bool TakesHit(GameEvent e)
        {
            if (!awaitingHit || shot == null || e.Int("slot") != shot.slot) return false;
            awaitingHit = false; if (shot.kind == "fathom" && Abilities.FathomDrop.Late(shot, e)) return true;   // Halda: the deep has to come up first
            double d = e.Num("d");
            double hpBefore = fx.shown.bossHp;
            if (d > 0) fx.Numbers.BossHit(d, shot.c, true, fx.BossCentre);
            if (fx.Boss.View != null && (d > 0 || (shot.kind != "kiln" && shot.kind != "countdown"))) fx.Boss.View.Hit(d, true, shot.c);   // Vessa only sets her kiln down: nothing reaches the boss yet
            if (d > 0) fx.Boss.Flinch();
            // a killing hit swaps g.boss in the same frame: drop the old boss's bar to zero now, the death plays after
            if (fx.G.boss.D != fx.shown.bossDef) fx.shown.SetBoss(0, fx.shown.bossMax);
            else fx.shown.SetBoss(fx.G.boss.Hp, fx.G.boss.Max);
            fx.shown.bossHold = 0;
            double hpAfter = fx.G.boss.D != fx.shown.bossDef ? 0 : fx.G.boss.Hp;
            // the boss plate reads fx.shown and drains by itself; the flat letterbox bar is only for a hidden plate
            if (Tuning<CutsceneTuning>.I.hitBar) BuildHitBar(shot, hpBefore, hpAfter, fx.shown.bossMax, fx.shown.bossDef != null ? fx.shown.bossDef.Name : "");
            // the nuke caption (its name under the burst) is drawn by Abilities/Nuke.cs with NukeTuning
            return true;
        }

        /// <summary>
        /// A boss bar inside the top letterbox (HTML fin_nkHud): drains from the old to the new HP with a white ghost
        /// segment, because the HUD bar sits under the letterbox for the whole result.
        /// </summary>
        void BuildHitBar(CineShot s, double before, double after, double max, string name)
        {
            if (max <= 0) return;
            var k = Tuning<CutsceneTuning>.I;
            float W = k.hitBarW, H = k.hitBarH; float X = k.hitBarX;
            float y = S.size.y - k.hitBarBelowTop;   // inside the visible part of the top letterbox, which can run past the screen top on tall views
            float dur = s.full ? k.hitBarDurFull : k.hitBarDurFast;
            float elapsed = 0;
            float Frac(double v) => (float)Math.Max(0, Math.Min(1, v / max));
            FxItem Bar(Color col, Action<FxItem> each)
            {
                var it = s.Own(S.Sprite(FxLayer.Screen, null, new Vector2(X, y), new Vector2(W, H), col, null, 9f, (i, p) =>
                {
                    float fade = 1 - Ease.InOutSine(s.Win(1.05f, 1.2f));
                    each(i);
                    var c = i.img.color; c.a *= fade; i.img.color = c;
                }, 0, true));
                it.rt.pivot = new Vector2(0, 0.5f); it.rt.anchoredPosition = new Vector2(X, y);
                return it;
            }
            float Shown() => Mathf.Lerp(Frac(before), Frac(after), Ease.OutCubic(Mathf.Clamp01(elapsed / dur)));
            Bar(k.hitBarBack, i => { });   // back plate
            var ghost = Bar(Color.white, i =>
            {
                float hold = Mathf.Clamp01((elapsed - dur) / k.hitBarGhostDelay);
                i.rt.sizeDelta = new Vector2(W * Mathf.Lerp(Frac(before), Frac(after), Ease.OutQuad(hold)), H);
                i.img.color = new Color(1, 1, 1, k.hitBarGhostAlpha);
            });
            var fill = Bar(k.hitBarFill, i => { elapsed += FxClock.RealDt; i.rt.sizeDelta = new Vector2(W * Shown(), H); });
            var go = new GameObject("hitBarText", typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(fill.rt.parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0, 0.5f); rt.anchoredPosition = new Vector2(X, y); rt.sizeDelta = new Vector2(W, H);
            var tm = go.AddComponent<TextMeshProUGUI>();
            tm.fontSize = k.hitBarFont; tm.fontStyle = FontStyles.Bold; tm.alignment = TextAlignmentOptions.Center; tm.raycastTarget = false;
            tm.textWrappingMode = TextWrappingModes.NoWrap; tm.color = Color.white; DamageNumbers.Outline(tm, k.outlineWidth, k.outlineColour);
            s.Own(go);
            var drv = s.Own(S.Sprite(FxLayer.Screen, null, new Vector2(-500, -500), Vector2.one, new Color(0, 0, 0, 0), null, 9f, (i, p) =>
            {
                double now = before + (after - before) * Ease.OutCubic(Mathf.Clamp01(elapsed / dur));
                tm.text = Mathf.CeilToInt((float)Math.Max(0, now)) + " / " + Mathf.RoundToInt((float)max);
                tm.alpha = 1 - Ease.InOutSine(s.Win(1.05f, 1.2f));
            }, 0, true));
        }

        public void Teamup(GameEvent e)
        {
            var k = Tuning<CutsceneTuning>.I;
            int n = e.Int("n"); bool fin = e.Bool("finisher");
            // just under the boss (about y 1640), so the stamp stays off the board; HeroesFx adds the flash and member rings
            fx.Numbers.Stamp(fin ? "TEAM-UP FINISHER" : "TEAM-UP x" + n, new Vector2(k.teamupX, fx.BossCentre.y - k.teamupBelow), k.teamupColour, fin ? k.teamupSizeFinisher : k.teamupSize, k.teamupLife);
            if (fin) { Fx.Ring(FxLayer.Impact, fx.BossCentre, Color.white, k.finisherRingFrom, k.finisherRingTo, k.finisherRingLife, 3f); S.Shake(4); S.PostPulse(0.8f); }
        }

        public void Tick()
        {
            Sync();
            var g = fx.G;
            NextQueued();
            if (pendingSlot >= 0)
            {
                if (hold == null || hold.preview) pendingSlot = -1;
                else if (hold.started) { int ps = pendingSlot; pendingSlot = -1; if (ps < g.team.Length) Start(ps, g.team[ps], hold.k.Id); }
            }
            if (shot == null) return;
            bool driven = hold != null && (shot.preview ? hold.preview : !hold.preview && hold.k != null && hold.k.Id == shot.id);
            if (driven) { shot.clock = Clock; shot.t = shot.full ? ToStory(shot.clock, shot.posed) : shot.clock; }
            else if (g.cine != null && g.cine.Id == shot.id) shot.clock = shot.t = (float)(Data.Cine - g.cine.T);
            else { shot.t += FxClock.RealDt; shot.clock += FxClock.RealDt; }
            if (shot.preview && !shot.impacted && shot.t >= 0.9f) { Special(PreviewSpecial(shot)); awaitingHit = false; }
            try
            {
                TickShared(shot);
                TickHandOver(shot);
                // a fault in a hero's own band costs the band its particles, not the whole cutscene
                if (heroBand != null) try { heroBand.Tick(shot); } catch (Exception e) { Debug.LogException(e); heroBand = null; }
                ability.Tick(shot);
            }
            catch (Exception e) { Debug.LogException(e); shot.t = 99; }
            if (shot.t >= Data.Cine + 0.15f || shot.t > 4f) { var s = shot; shot = null; s.Kill(); S.holdZoom = 0; S.vignetteHold = 0; S.saturationHold = 0; FxClock.Slow = 1; awaitingHit = false; }
        }

        // ------------------------------------------------------------------ shared layers

        void BuildShared(CineShot s, bool band)
        {
            var k = Tuning<CutsceneTuning>.I;
            var BandCentre = k.bandCentre;
            // dim: board and cards fall to about 40%; lifts a little at the cut to the boss
            s.Own(S.Sprite(FxLayer.CineBack, null, S.size / 2, S.size * k.dimScale, new Color(0, 0, 0, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float a = k.dimAlpha * Ease.OutQuad(s.Win(0, 0.3f));
                if (s.t > 0.62f) a = Mathf.Lerp(a, k.dimAlphaBoss, s.Win(0.62f, 0.72f));
                a *= 1 - s.Win(1.05f, 1.2f);
                { var dc = k.dimColour; dc.a = a; it.img.color = dc; }
            }, 0, true));
            // a faint element wash behind the band
            s.Own(S.Sprite(FxLayer.CineBack, FxTex.Get(FxShape.Glow), BandCentre, k.washSize, Fx.Hdr(s.core, 0), FxMat.Add(k.washMat), 9f, (it, p) =>
                it.img.color = Fx.Hdr(s.core, k.washAlpha * s.Win(0.03f, 0.3f) * (1 - s.Win(0.6f, 0.75f))), 0, true));

            // letterbox
            for (int i = 0; i < 2; i++)
            {
                bool top = i == 0;
                // the top bar is letterTopH tall (0 on the hero stage, so the boss plate never goes under it)
                if (top && k.letterTopH <= 0) continue;
                s.Own(S.Sprite(FxLayer.Screen, null, Vector2.zero, new Vector2(k.letterW, k.letterH), Color.black, null, 9f, (it, p) =>
                {
                    float kk = Ease.OutCubic(s.Win(0, 0.3f)) * (1 - Ease.InOutSine(s.Win(1.05f, 1.2f))); if (s.kind == "fathom") kk *= 1 - Ease.InOutSine(s.Win(0.62f, 0.8f));   // Halda: the bottom row is where it happens
                    // the bottom bar eases down to 120 px for kinds whose result lands on the cards, so the card row stays in view
                    float h = top ? Mathf.Min(k.letterTopH, k.letterH) : !LandsOnCards(s.kind) ? k.letterH : Mathf.Lerp(k.letterH, k.letterBottomCards, Ease.InOutSine(s.Win(0.9f, 1.0f)));
                    float y = top ? S.size.y + k.letterH / 2 - h * kk : -k.letterH / 2 + h * kk;
                    it.rt.anchoredPosition = new Vector2(540, y);
                }, 0, true));
            }

            // speed lines along the band's slant, in element colour; after the eyes close-up, which has its own
            if (!s.Calm && band)
            {
                float from = CutinBeat.BandStart(s);
                s.Own(Fx.BandLines(FxLayer.CineBack, BandCentre, k.bandRot, k.bandH * 0.5f, k.bandLineReach, Fx.Hdr(s.core, k.bandLineAlpha), k.bandLines, s.Real(from, 0.6f), k.bandLineLength, k.bandLineThick, k.bandLineSlide, k.bandLineBright, s.Real(0, from)));
            }

            if (band) { BuildBand(s); CutinBeat.Build(s); }
            BuildNameCard(s);
        }

        void BuildBand(CineShot s)
        {
            var k = Tuning<CutsceneTuning>.I;
            float BandW = k.bandW, BandH = k.bandH, BandRot = k.bandRot; var BandCentre = k.bandCentre;
            var hk = Tuning<HeroBandTuning>.I;
            float slideFrom = CutinBeat.BandStart(s), slideTo = Tuning<CutinBeatTuning>.I.slideEnd;   // the eyes close-up plays first, then this band slides in
            bool fromLeft = s.slot <= 2, calm = s.Calm;
            string slug = HeroArtLibrary.Slug(s.hero.Name);
            var look = hk.Find(slug); var place = look != null ? look.pos : new Vector2(fromLeft ? k.charX : -k.charX, k.charY);
            if (look == null) look = hk.other;
            s.look = look; s.figureRight = fromLeft;
            var go = new GameObject("CineBand", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
            var rt = (RectTransform)go.transform; rt.SetParent(S.Layer(FxLayer.CineMid), false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = BandCentre; rt.sizeDelta = new Vector2(BandW, BandH); rt.localRotation = Quaternion.Euler(0, 0, BandRot);
            var img = go.GetComponent<Image>(); img.color = Color.white; img.raycastTarget = false;
            go.GetComponent<Mask>().showMaskGraphic = false;
            s.Own(go); s.band = rt; s.bandHome = BandCentre;
            var veil = go.AddComponent<CanvasGroup>(); veil.blocksRaycasts = false;
            var fade = calm ? veil : null;   // Reduced motion: the band fades in where it stands

            // content counter-rotated so the art stands upright inside the slanted band
            var cg = new GameObject("Content", typeof(RectTransform));
            var crt = (RectTransform)cg.transform; crt.SetParent(rt, false); crt.localRotation = Quaternion.Euler(0, 0, -BandRot); crt.sizeDelta = Vector2.zero;
            s.bandContent = crt;

            Image Add(string name, Sprite sp, Vector2 size, Vector2 pos, Color col, Material mat)
            {
                var o = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var r = (RectTransform)o.transform; r.SetParent(crt, false); r.sizeDelta = size; r.anchoredPosition = pos;
                var im = o.GetComponent<Image>(); im.sprite = sp; im.color = col; im.material = mat; im.raycastTarget = false; im.preserveAspect = sp != null;
                return im;
            }

            Add("Plate", null, new Vector2(BandW * k.plateScale.x, BandH * k.plateScale.y), Vector2.zero, Color.Lerp(s.shadow, Color.black, k.plateDark), null);
            var art = s.art;
            float bgY = k.bgY;
            if (art != null && art.bg != null) s.bgImg = Add("Bg", art.bg, k.bgSize, new Vector2(0, k.bgY), k.bgColour, null).rectTransform;
            else if (art != null && art.splash != null) { bgY = hk.splashY; s.bgImg = Add("Bg", art.splash, hk.splashSize, new Vector2(0, bgY), hk.splashColour, null).rectTransform; }
            Add("Back glow", FxTex.Get(FxShape.Glow), new Vector2(k.backGlowSize, k.backGlowSize), new Vector2(fromLeft ? k.backGlowX : -k.backGlowX, 0), Fx.Hdr(s.core, k.backGlowHdr), FxMat.Add(k.backGlowMat));
            void FxPlate()
            {
                if (art == null || art.fx == null) return;
                // on a grid, not an Image, so its sides can fade: some plates are painted right up to their edge
                var f = new GameObject("Fx", typeof(RectTransform), typeof(CanvasRenderer), typeof(LivingFigure)).GetComponent<LivingFigure>();
                f.rectTransform.SetParent(crt, false);
                var px = art.fx.rect.size; float fit = Mathf.Min(k.fxSize.x / px.x, k.fxSize.y / px.y);
                f.rectTransform.sizeDelta = px * fit; f.rectTransform.anchoredPosition = new Vector2(fromLeft ? k.fxX : -k.fxX, k.fxY);
                f.sprite = art.fx; f.raycastTarget = false; f.fadeSides = k.fxFadeSides;
                f.color = new Color(1, 1, 1, look.fxAlpha); f.material = FxMat.Alpha(k.fxMat);
                s.fxImg = f.rectTransform;
            }
            if (look.fxBehind) FxPlate();
            var body = art == null ? null : art.@char != null ? art.@char : art.figure;
            if (body != null)
            {
                s.figure = Figure(crt, "Char", body, look, calm);
                s.charImg = s.figure.rectTransform; s.charImg.anchoredPosition = place;
            }
            else
            {
                // no art yet: a bold element sigil and the hero's initial
                var sig = Add("Sigil", FxTex.Get(FxShape.Star), new Vector2(k.sigilSize, k.sigilSize), new Vector2(fromLeft ? k.charX : -k.charX, 0), Fx.Hdr(s.glow, k.sigilHdr), FxMat.Add(k.sigilMat));
                s.charImg = sig.rectTransform;
                var t = new GameObject("Initial", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                t.rectTransform.SetParent(sig.rectTransform, false); t.rectTransform.sizeDelta = new Vector2(k.initialBox, k.initialBox);
                t.text = s.hero.Name.Substring(0, 1); t.fontSize = k.initialFont; t.alignment = TextAlignmentOptions.Center; t.color = k.initialColour; t.fontStyle = FontStyles.Bold | FontStyles.Italic;
            }
            if (!look.fxBehind) FxPlate();

            // edge light along the band's long sides (outside the mask, same transform)
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1 : -1;
                var e = S.Sprite(FxLayer.CineFront, null, BandCentre, new Vector2(BandW, k.edgeThick), Fx.Hdr(s.glow, 0), FxMat.Add(k.edgeMat), 9f, null, 0, true);
                e.rt.localRotation = Quaternion.Euler(0, 0, BandRot);
                s.Own(e);
                var bandRt = rt;
                e.tick = (it, p) =>
                {
                    if (bandRt == null) return;
                    var up = (Vector2)(Quaternion.Euler(0, 0, BandRot) * Vector2.up);
                    float h = bandRt.sizeDelta.y;
                    it.rt.anchoredPosition = bandRt.anchoredPosition + up * side * h / 2;
                    it.img.color = Fx.Hdr(s.glow, h <= 4 ? 0 : fade != null ? fade.alpha : 1);
                };
            }

            float dir = fromLeft ? -1 : 1; bool cleared = false;
            s.Own(S.Group(FxLayer.CineMid, Vector2.zero, 9f, (it, p) =>
            {
                if (rt == null) return;
                // slide in with a little overshoot, drift, then wipe shut as the attack leaves (Reduced motion fades it in and out instead)
                float shown = s.Win(slideFrom, slideTo), kk = calm ? 1 : Ease.OutBack(shown, k.slideBack);
                float drift = calm ? 0 : s.t * k.drift;
                float x = Mathf.LerpUnclamped(BandCentre.x + dir * k.slideDist, BandCentre.x, kk) - dir * drift;
                rt.anchoredPosition = new Vector2(x, BandCentre.y);
                var shutAt = s.BandShut; float shut = Ease.InCubic(s.Win(shutAt.x, shutAt.y));
                if (calm) { fade.alpha = Mathf.Max(0.002f, shown * (1 - shut)); shut = 0; }
                rt.sizeDelta = new Vector2(BandW, BandH * (1 - shut));
                // shut: nothing of the band may show again, whatever happens to its mask. Clear for one frame, then off, so the
                // phone stops carrying three big pictures. The transforms below still move, since the break-out reads them.
                if (s.t >= shutAt.y) { veil.alpha = 0; if (cleared && go.activeSelf) go.SetActive(false); cleared = true; }
                float off = (x - BandCentre.x);
                if (s.bgImg != null) s.bgImg.anchoredPosition = new Vector2(-off * k.parallax, bgY);       // parallax 0.4x
                if (s.fxImg != null) s.fxImg.anchoredPosition = new Vector2((fromLeft ? k.fxX : -k.fxX) + off * k.parallax + (calm ? 0 : dir * s.t * k.fxDrift), k.fxY); // parallax 1.6x
                if (s.charImg == null) return;
                float grow = calm ? 1 : 1 + k.charGrow * s.Win(0.1f, 0.6f);
                if (s.figure == null) { s.charImg.localScale = Vector3.one * grow; return; }
                var pose = calm || heroBand == null ? BandPose.Rest : heroBand.Pose(s);
                float size = look.scale * grow * pose.scale;
                // it leans about the hips: the turn is made up for in the position, so the transform keeps its centre origin
                var hips = new Vector2(0, -k.charSize.y * 0.2f) * size; var turn = Quaternion.Euler(0, 0, pose.lean);
                s.charImg.localRotation = turn; s.charImg.localScale = Vector3.one * size;
                s.charImg.anchoredPosition = place + pose.move + hips - (Vector2)(turn * hips);
                if (!calm) { s.figure.time = s.clock * look.swaySpeed; s.figure.SetVerticesDirty(); }
            }, 0, true));
            if (s.figure != null && s.full && !calm) BuildBreakout(s, body);
        }

        /// <summary>The hero's picture as a swaying grid (the pins are the face and the props).</summary>
        static LivingFigure Figure(Transform parent, string name, Sprite sprite, HeroBandTuning.Look look, bool calm)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(LivingFigure));
            var f = go.GetComponent<LivingFigure>(); f.rectTransform.SetParent(parent, false); f.rectTransform.sizeDelta = Tuning<CutsceneTuning>.I.charSize;
            f.sprite = sprite; f.raycastTarget = false; f.sway = calm ? 0 : look.sway;
            f.pins = new Vector2[look.props.Length + 1]; f.pins[0] = look.face;
            for (int i = 0; i < look.props.Length; i++) f.pins[i + 1] = look.props[i].at;
            return f;
        }

        /// <summary>
        /// The break-out: for the last part of the band a copy of the figure with no mask shows over it, so the hero leans out of the picture. It grows a little about the prop,
        /// then drops onto the hero's own figure in the row, face to face, shrinking and fading, so the eye lands on the figure
        /// the attack leaves from (<see cref="BuildHandOver"/>). Full effects only.
        /// </summary>
        void BuildBreakout(CineShot s, Sprite body)
        {
            var k = Tuning<HeroBandTuning>.I; var w = s.posed ? Tuning<HeroPoseTuning>.I.breakout : s.look.breakout.w > 0 ? s.look.breakout : s.fromRow ? k.breakout : k.breakoutOwn; LivingFigure copy = null;
            s.Own(S.Group(FxLayer.CineFront, Vector2.zero, 9f, (it, p) =>
            {
                if (copy != null && s.t >= w.w) { copy.gameObject.SetActive(false); UnityEngine.Object.Destroy(copy.gameObject); copy = null; it.age = it.life; return; }
                if (s.t < w.x || s.t >= w.w || s.charImg == null) return;
                if (copy == null)
                {
                    copy = Figure(it.rt, "Break-out", body, s.look, false); copy.fadeBottom = s.look.fadeBottom;
                    it.rt.SetAsFirstSibling();   // under the prop glows and the name
                }
                float grow = Mathf.Lerp(1, k.breakoutGrow, Ease.OutCubic(s.Win(w.x, w.w)));
                Vector2 pin = s.BandProp(), centre = s.ToPlay(s.charImg, Vector2.zero);
                var rt = copy.rectTransform;
                Vector2 at = pin + (centre - pin) * grow; float size = s.charImg.localScale.x * grow; var turn = s.charImg.localRotation;
                var row = fx.HeroFigure(s.slot); float drop = Ease.InOutSine(s.Win(k.breakoutDrop.x, k.breakoutDrop.y));
                if (s.fromRow && !s.posed && row != null && drop > 0)   // a painted pose shows there already, so nothing big falls on it
                {
                    float tall = fx.game != null ? fx.game.HeroFigureHeight(s.slot) : 0;   // not the picture's height: a pose has room for the raised prop
                    float small = (tall > 0 ? tall : row.rectTransform.rect.height) / rt.rect.height * (s.look.fadeBottom > 0 ? 1 : k.breakoutWhole);
                    size = Mathf.Lerp(size, small, drop); turn = Quaternion.Slerp(turn, Quaternion.identity, drop);
                    at = Vector2.Lerp(at, HeroesFx.CardHead(s.slot) - CineShot.OnPicture(s.look.face) * small, drop);
                }
                rt.anchoredPosition = at; rt.localRotation = turn; rt.localScale = Vector3.one * size;
                copy.time = s.figure.time; copy.color = new Color(1, 1, 1, s.Win(w.x, w.y) * (1 - s.Win(w.z, w.w)));
                copy.SetVerticesDirty();
            }, 0, true));
        }

        /// <summary>
        /// The hand-over, the same for every hero whose attack leaves the row (not Wren and Sola): as the band shuts, the caster's own figure in the row stands lit over the dim
        /// with a soft light in its colour behind it, throws itself a little toward the boss, and a painted flare of its element
        /// opens on the point the attack leaves (<see cref="CineShot.Launch"/>). The lit figure is a copy that follows the real
        /// one, cut off where the ledge hides it, and it is gone before the hit (a caster with painted poses stays lit until just after it). Reduced motion: it fades in and out, nothing moves.
        /// </summary>
        void BuildHandOver(CineShot s)
        {
            if (!s.fromRow) return;   // Wren's thread and Sola's ribbons leave the band on their own
            var k = Tuning<HeroBandTuning>.I; var pk = Tuning<HeroPoseTuning>.I; var u = !s.posed ? k.rowLit : s.full ? pk.rowLit : pk.rowLitFast; LivingFigure copy = null; Image light = null;
            s.Own(S.Group(FxLayer.CineFront, Vector2.zero, 9f, (it, p) =>
            {
                if (s.t < u.x) return;
                var fig = fx.HeroFigure(s.slot);
                if (s.t >= u.w || fig == null || (s.impacted && !s.posed)) { s.followRow = null; if (copy != null) { copy.enabled = false; light.enabled = false; } it.age = it.life; return; }
                if (copy == null)
                {
                    var glow = FxArt.Pick("fx-glow");
                    light = new GameObject("Light", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
                    light.rectTransform.SetParent(it.rt, false); light.rectTransform.sizeDelta = Vector2.one * k.rowGlowSize;
                    light.sprite = glow != null ? glow : FxTex.Get(FxShape.Glow); light.material = FxMat.Add(1.2f); light.raycastTarget = false;
                    copy = new GameObject("Caster", typeof(RectTransform), typeof(CanvasRenderer), typeof(LivingFigure)).GetComponent<LivingFigure>();
                    copy.rectTransform.SetParent(it.rt, false); copy.raycastTarget = false; copy.fadeBottom = 0.06f; copy.keepBorder = true;
                    it.rt.SetAsFirstSibling();   // under the break-out and the name
                    if (s.posed) s.followRow = () => Follow(it.rt);   // the row sets the pose later in the frame
                }
                Follow(it.rt);
            }, 0, true));

            void Follow(RectTransform box)
            {
                var fig = fx.HeroFigure(s.slot); if (copy == null || fig == null || box == null) return;
                RectTransform from = fig.rectTransform, rt = copy.rectTransform; var r = from.rect;
                rt.pivot = from.pivot; rt.sizeDelta = r.size; rt.anchoredPosition = s.ToPlay(from, Vector2.zero);
                rt.rotation = from.rotation; Vector3 a = from.lossyScale, b = box.lossyScale;
                rt.localScale = new Vector3(a.x / Mathf.Max(1e-5f, b.x), a.y / Mathf.Max(1e-5f, b.y), 1);
                float foot = s.ToPlay(from, new Vector2(0, r.yMin)).y, head = s.ToPlay(from, new Vector2(0, r.yMax)).y;
                copy.cutBottom = Mathf.Clamp(Ease.Win(HeroesFx.CardFeet(s.slot).y, foot, head), 0, 0.9f);
                copy.sprite = fig.sprite;
                float on = s.Win(u.x, u.y) * (1 - s.Win(u.z, u.w));
                copy.color = new Color(1, 1, 1, k.rowLitAlpha * on); copy.SetAllDirty();
                light.rectTransform.anchoredPosition = new Vector2(s.posed ? rt.anchoredPosition.x : HeroesFx.Card(s.slot).x, HeroesFx.Card(s.slot).y); light.color = Fx.Hdr(s.core, k.rowGlowAlpha * on);
            }
        }

        /// <summary>The beats of the hand-over: the figure's throw and the flare on its prop, just before the attack leaves.</summary>
        void TickHandOver(CineShot s)
        {
            var k = Tuning<HeroBandTuning>.I;
            // the power runs into the prop of the coiled figure until the attack leaves
            if (s.posed && !s.Calm && !s.impacted && s.t < 0.62f && s.At(s.BandShut.y, "row.gather"))
            {
                var pk = Tuning<HeroPoseTuning>.I; var g = HeroBand.Recipe(HeroBandTuning.Of(k.trail, s.c));
                g.count = pk.gather; g.inward = pk.gatherFrom; g.rate = 0; g.start = pk.gather / 3; g.lifeMin = 0.1f; g.lifeMax = 0.15f;
                s.Trail(FxLayer.CineFront, () => s.Prop(), g, 0.6195f);
            }
            // a strike pose flares as it strikes, not while it coils
            float from = s.posed ? 0.62f : k.rowFlareTime.x;
            if (!s.fromRow || s.impacted || !s.At(from, "row.flare")) return;
            var at = s.RowPoint();
            if (!s.Calm && !fx.HasStrike(s.slot)) fx.Nudge(s.slot, (s.Boss - at).normalized * k.rowLean, k.rowLeanTime);
            var f = k.rowFlare[Mathf.Clamp(s.c, 0, k.rowFlare.Length - 1)]; var sp = FxArt.Pick(f.art, f.cell); if (sp == null) return;
            bool calm = s.Calm;
            s.Own(S.Sprite(FxLayer.Impact, sp, at, new Vector2(f.width, f.width / Mathf.Max(0.05f, FxArt.Aspect(f.art))), new Color(1, 1, 1, 0), FxArt.Additive(f.art) ? FxMat.Add(1.2f) : FxMat.Alpha(), 9f, (it, p) =>
            {
                float q = s.Win(from, k.rowFlareTime.y);
                it.rt.anchoredPosition = s.RowPoint();
                it.rt.localScale = Vector3.one * (calm ? 1 : 0.4f + 0.6f * Ease.OutCubic(q * 1.6f));
                it.img.color = new Color(1, 1, 1, q >= 1 ? 0 : Ease.Win(q, 0, 0.15f) * (1 - Ease.InQuad(Ease.Win(q, 0.4f, 1))));
            }, 0, true));
        }

        static Sprite plateFade;
        /// <summary>White, solid on the left and fading out over the right half: the drawn name plate.</summary>
        static Sprite PlateFade()
        {
            if (plateFade != null) return plateFade;
            var tex = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "card_plate" };
            for (int x = 0; x < 64; x++) tex.SetPixel(x, 0, new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, (x / 63f - 0.45f) / 0.55f)));
            tex.Apply();
            plateFade = Sprite.Create(tex, new Rect(0, 0, 64, 1), new Vector2(0.5f, 0.5f), 1f);
            return plateFade;
        }

        void BuildNameCard(CineShot s)
        {
            var k = Tuning<CutsceneTuning>.I;
            var root = S.Group(FxLayer.CineFront, k.cardPos, 9f, null, 0, true);
            s.Own(root);
            root.rt.localRotation = Quaternion.Euler(0, 0, k.bandRot);
            TextMeshProUGUI T(string text, Vector2 pos, float size, Color col, FontStyles st)
            {
                var go = new GameObject("t", typeof(RectTransform));
                var r = (RectTransform)go.transform; r.SetParent(root.rt, false); r.anchoredPosition = pos; r.sizeDelta = new Vector2(900, size * 1.3f); r.pivot = new Vector2(0, 0.5f);
                var t = go.AddComponent<TextMeshProUGUI>(); t.text = text; t.fontSize = size; t.color = col; t.fontStyle = st; t.alignment = TextAlignmentOptions.Left;
                t.textWrappingMode = TextWrappingModes.NoWrap; t.raycastTarget = false; DamageNumbers.Outline(t, k.outlineWidth, k.outlineColour);
                return t;
            }
            // a dark plate under the three lines, so they read over the board's gems
            var brush = UiArt.Get("ui-name-brush"); var plateCol = brush != null ? Color.white : k.plateColour;
            var plo = new GameObject("plate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var plr = (RectTransform)plo.transform; plr.SetParent(root.rt, false); plr.pivot = new Vector2(0, 0.5f); plr.anchoredPosition = k.platePos; plr.sizeDelta = k.plateSize;
            var plate = plo.GetComponent<Image>(); plate.sprite = brush != null ? brush : PlateFade(); plate.color = plateCol; plate.raycastTarget = false;
            var edge = new GameObject("edge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var ert = (RectTransform)edge.transform; ert.SetParent(root.rt, false); ert.pivot = new Vector2(0, 0.5f); ert.anchoredPosition = k.cardEdgePos; ert.sizeDelta = k.cardEdgeSize;
            var eim = edge.GetComponent<Image>(); eim.color = Fx.Hdr(s.rarity, 1); eim.material = FxMat.Add(k.cardEdgeMat); eim.raycastTarget = false;
            var ab = T(s.sp.Name, k.abilityPos, k.abilitySize, Color.white, FontStyles.Bold | FontStyles.Italic);
            var hn = T(s.hero.Name, k.heroPos, k.heroSize, Color.Lerp(s.glow, Color.white, k.heroWhite), FontStyles.Bold);
            var rar = T(Data.Rar[Mathf.Clamp(s.hero.R, 0, 3)].Name.ToUpperInvariant(), k.heroPos, k.raritySize, s.rarity, FontStyles.Bold);
            hn.ForceMeshUpdate(); rar.rectTransform.anchoredPosition = k.heroPos + new Vector2(hn.preferredWidth + k.rarityAfter.x, k.rarityAfter.y);
            // the effect line: a pill under the name, in what the ability does (HTML CINE_CAP)
            string cap = CapFor(s);
            Image pill = null, rim = null; TextMeshProUGUI capT = null;
            if (!string.IsNullOrEmpty(cap))
            {
                capT = T(cap, k.capPos, k.capSize, Color.white, FontStyles.Bold);
                capT.rectTransform.sizeDelta = k.capBox; capT.fontStyle = FontStyles.Bold;
                capT.ForceMeshUpdate();
                float w = Mathf.Min(1000, capT.preferredWidth) + k.capPad;
                var po = new GameObject("pill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var prt = (RectTransform)po.transform; prt.SetParent(root.rt, false); prt.SetSiblingIndex(0);
                prt.pivot = new Vector2(0, 0.5f); prt.anchoredPosition = k.pillPos; prt.sizeDelta = new Vector2(w, k.pillH);
                pill = po.GetComponent<Image>(); pill.color = k.pillColour; pill.raycastTarget = false;
                var ring = new GameObject("pillEdge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rrt = (RectTransform)ring.transform; rrt.SetParent(prt, false); rrt.anchorMin = Vector2.zero; rrt.anchorMax = new Vector2(1, 0); rrt.pivot = new Vector2(0.5f, 0);
                rrt.sizeDelta = new Vector2(0, k.pillEdge);
                rim = ring.GetComponent<Image>(); rim.color = Fx.Hdr(s.glow, 1); rim.material = FxMat.Add(k.pillEdgeMat); rim.raycastTarget = false;
                s.Own(po);
            }
            root.tick = (it, p) =>
            {
                bool calm = s.Calm;   // Reduced motion: the card fades in and out where it stands
                float kk = calm ? 1 : Ease.OutBack(s.Win(0.03f, 0.3f), 1.4f);
                float outK = Ease.InCubic(s.Win(0.58f, 0.68f));
                // the camera push moves the left edge of the view in: the card gives way so no letter is cut off
                float edge = S.Focus.x * (1 - 1 / Mathf.Max(1, S.Zoom)), keep = Mathf.Max(0, edge + k.cardKeep - (k.cardPos.x + k.abilityPos.x));
                it.rt.anchoredPosition = new Vector2(Mathf.LerpUnclamped(k.cardStartX, k.cardPos.x, kk) + keep - (calm ? 0 : k.cardOutDist * outK), k.cardPos.y);
                float a = (1 - outK) * s.Win(0.03f, calm ? 0.15f : 0.09f);
                plate.color = new Color(plateCol.r, plateCol.g, plateCol.b, plateCol.a * a);
                ab.alpha = hn.alpha = rar.alpha = a; eim.color = Fx.Hdr(s.rarity, a);
                if (capT != null) { capT.alpha = a; pill.color = new Color(k.pillColour.r, k.pillColour.g, k.pillColour.b, k.pillColour.a * a); rim.color = Fx.Hdr(s.glow, a); }
            };
        }

        // the name card's effect line, by ability kind (HTML CINE_CAP); the ability's own text wins when the kind has none here
        static readonly Dictionary<string, string> Caps = new Dictionary<string, string>
        {
            { "strike", "A sharp single hit" }, { "sweep", "Hits in a wide arc" }, { "nuke", "One huge hit" },
            { "nukex", "Harder for every Tide gem, heals the team" }, { "lastx", "Harder the more health the team has lost" },
            { "burn", "Hit, then the boss burns for 4 moves" }, { "hex", "The boss takes 50% more damage" },
            { "stun", "The boss attack waits" }, { "ban", "One colour stops falling" }, { "convert", "Turns a colour into Grove" },
            { "open", "Opens the boss to more damage" }, { "piece", "Works a piece on the board" }, { "siphon", "A hit that heals the team" },
            { "shield", "A shield on every hero" }, { "selfshield", "A shield on the caster" }, { "healx", "Heals the team for every Tide gem" },
            { "rally", "Fills every other hero's bar" }, { "revive", "Raises the fallen, heals the rest" }, { "frenzy", "Rush: the boss waits" },
            { "forge", "Rush: the boss waits, gem hits +50%" }, { "stash", "Lifts a gem into the stash" },
            // the second set of kinds (docs/abilities-new.md); the old kinds above stay playable
            { "feed", "Turns a colour into an ally's colour" }, { "shatter", "Shatters the most common colour" },
            { "wash", "A wave washes away the bottom rows" }, { "temper", "Forges Sun gems into blasts" },
            { "rekindle", "Raises the fallen, spare healing becomes a shield" },
            // the ramp round (15 Dec)
            { "surge", "Builds with every Tide gem you match" }, { "stoke", "Burns longer as you match Ember" },
            { "swell", "Heals more with every Tide gem" }, { "bloom", "Turns a colour into an ally's colour" },
            { "banish", "Shatters her own colour and stops it falling" }, { "riposte", "Gives back what he blocked" }, { "countdown", "The hardest hit lands again" }, { "fathom", "Drags the bottom rows into the deep" }, { "blossom", "Matches of three leave blasts" }, { "bash", "Hits with the shield he kept" }, { "sunspot", "Lights the middle gem" },
            { "castnet", "Sinks the Tide gems and heals" }, { "wall", "Matches shield the hero above" }, { "gate", "Breaks his column, shields the hero above" }, { "kiln", "Gathers heat, then one huge hit" },
            { "longshot", "Your next matches grow by one" }, { "reread", "Repeats an ally's ability" }, { "hightide", "The bottom row comes round to the top" },
            { "doublestep", "An extra swap in each move" },
        };

        static string Fmt(double v) => Math.Abs(v - Math.Round(v)) < 0.005 ? ((long)Math.Round(v)).ToString() : v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Kinds whose result plays on the hero cards, so the camera and the bottom bar leave the card row clear.</summary>
        static bool LandsOnCards(string kind) => kind == "shield" || kind == "selfshield" || kind == "healx" || kind == "rally" || kind == "revive" || kind == "rekindle" || kind == "swell" || kind == "hightide";

        static string CapFor(CineShot s)
        {
            if (s.sp != null && s.kind == "nuke") return "One huge hit: " + Fmt(s.sp.Hit) + "x attack";
            if (s.sp != null && s.kind == "nukex" && s.sp.Heal <= 0) return "Harder for every Tide gem";
            if (s.sp != null && s.kind == "shield") return "A " + Mathf.RoundToInt((float)s.sp.Pow) + " point shield on every hero";
            if (s.sp != null && s.kind == "countdown" && s.sp.Pow > 0) return "A third of your best swap lands again";   // Lab 'countswap'
            if (s.kind != null && Caps.TryGetValue(s.kind, out var c)) return c;
            return s.sp != null && !string.IsNullOrEmpty(s.sp.Text) ? s.sp.Text : "";
        }

        void TickShared(CineShot s)
        {
            var k = Tuning<CutsceneTuning>.I;
            var BandCentre = k.bandCentre;
            float t = s.t;
            // camera: push on the card side through the wind-up, cut to the boss at release, settle at the end
            float push = (s.full ? k.pushFull : k.pushFast) * Ease.OutCubic(Ease.Win(t, 0, 0.9f)) * (1 - Ease.InOutSine(Ease.Win(t, 1.0f, 1.2f)));
            S.holdZoom = push;
            Vector2 after = fx.BossCentre;
            // results that land on the cards keep the camera on the card row (HTML focus), 15% toward the boss
            if (LandsOnCards(s.kind)) after = Vector2.Lerp(new Vector2(540, HeroesFx.Card(s.slot).y), fx.BossCentre, k.cardsFocusBoss);
            var wind = Vector2.Lerp(S.size / 2, BandCentre, k.focusBand);
            if (t < 0.62f && s.figure != null) wind = Vector2.Lerp(wind, s.BandProp(s.look.launchInBand), k.focusProp * s.Win(0.5f, 0.6f));   // the eye goes to where the attack starts
            S.holdFocus = t < 0.62f ? wind : after;
            S.vignetteHold = S.feel.cineVignette * Ease.Win(t, 0, 0.3f) * (1 - Ease.Win(t, 1.05f, 1.2f));
            if (t < 0.62f) S.vignetteColor = Color.Lerp(Color.black, s.shadow, k.vignetteTint); else S.vignetteColor = Color.black;
            // slow-motion on the effect clock only (cosmetic particles and items), last part of the wind-up
            // Reduced motion promises no slow-mo (FxFeel.reducedMotion)
            FxClock.Slow = !s.impacted && t >= 0.45f && t < 0.9f && !S.feel.reducedMotion ? k.windupSlow : 1f;
        }
    }
}
