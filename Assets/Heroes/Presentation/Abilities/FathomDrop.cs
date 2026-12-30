using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// fathom (Halda Fathombell, Fathom Drop), a Legendary: the floor of the board gives way into black deep water.
    /// Wind-up: the lamp in Fang's jaw warms up on her shoulders and bubbles are drawn into it.
    /// Release (0.62): the spirit of the eel (<see cref="FangEel"/>) leaves the painted one and dives over the ledge into the middle of the bottom rows; the floor cracks
    /// where it goes under, just before the hit.
    /// Hit (0.9): the whole floor sags for a breath, then slams through into a slow maelstrom (<see cref="FathomPit"/>) and a crown of
    /// water stands up out of the hole (flip-fathom-crown). Each Tide gem lights up and is dragged round and down on its own light; the others go dark and sink.
    /// Payoff, a moment later: one light for each Tide gem shoots from the hole to the boss, and the deep comes up under it as one column (flip-fathom-rise, a liquid
    /// simulation), taller and wider with every Tide gem (0 to 10). It sets off early (<see cref="Lead"/>), so its foam is on the boss when the number, the bar and
    /// the boss's reaction come (<see cref="Late"/>). Fang's spirit breaches out of it and goes home to her shoulder.
    /// End: when the rules take the rows (blast, kind 6) the stones come back up under the falling gems and lock.
    /// Fast effects: the same, shorter. Reduced motion: the hole fades in and out where it is, the gems fade in it, the column
    /// stands still. Without the sheets: the bottom rows wash away as Undertow's do.
    /// </summary>
    public sealed class FathomDrop : AbilityFx
    {
        public override string Kind => "fathom";
        internal const string Deep = "flip-fathom-deep", Crown = "flip-fathom-crown";
        internal static readonly Color Lamp = new Color(1f, 0.68f, 0.3f), Cold = new Color(0.35f, 0.82f, 0.95f);
        const float Release = 0.62f, Under = 0.83f;
        readonly Wash plain = new Wash(); bool own;
        static FathomPit pit; static System.Action land; static float landAt; static bool risen;

        /// <summary>Seconds from the ability's event until the deep reaches the boss.</summary>
        static float RiseIn(CineShot s) => s.Calm ? 0.2f : s.full ? 0.44f : 0.3f;
        /// <summary>Seconds before the hit that the column sets off, so that it stands against the boss on the hit.</summary>
        static float Lead(bool full) => full ? 0.2f : 0.16f;
        /// <summary>How big the column is for this many Tide gems: every one is seen, none is a low swell.</summary>
        static float Big(int n) => Mathf.Lerp(0.62f, 1.12f, Mathf.Clamp01(n / 10f));

        public override void Begin(CineShot s)
        {
            land = null; pit?.End(); pit = null; own = FxArt.Usable(Deep) && HeroHits.Has(HeroHits.Looks.halda);
            if (!own) { plain.Begin(s); return; }
            if (s.figure != null) KindsBKit.PropGlow(s, "eel", Lamp, 300, 0.24f, 0.55f);
        }

        public override void Tick(CineShot s)
        {
            if (!own) { plain.Tick(s); return; }
            // the camera steps back and the edges clear, so the bottom row is in the picture when it goes (the bar under it leaves too)
            float back = 1 - s.Win(Release, Under); s.S.holdZoom *= back; s.S.vignetteHold *= 0.25f + 0.75f * back;
            if (s.impacted) return;
            if (s.At(0.28f, "gather") && s.figure != null && !s.Calm)
            {
                var b = new FxBurst { count = 26, lifeMin = 0.35f, lifeMax = 0.6f, sizeMin = 16, sizeMax = 42, upright = true, additive = true, intensity = 1 }.Cols(new Color(0.7f, 0.95f, 1f), Cold).Art("tide-bubble", 1f);
                s.Gather(s.PropLayer, "eel", b, 300, 0.52f);
            }
            if (s.At(Release, "release")) Dive(s);
            if (s.At(Under - 0.05f, "floor")) pit = FathomPit.Open(s, Cells(s.G, s.sp));
            if (s.At(Under, "crack") && pit != null) pit.Crack(s);
        }

        static List<int> Cells(Game g, SpDef sp) => WashSig.Rows(sp != null ? Mathf.Max(1, (int)sp.Pow) : 2, g != null ? g.GR : 5);
        static Vector2 Mouth => new Vector2(FightLayout.Col(2), HeroesFx.Cell(FightLayout.LowRow).y + FightLayout.RowStep * 0.5f);

        /// <summary>The eel's spirit goes from her shoulders over the ledge and into the floor.</summary>
        static void Dive(CineShot s)
        {
            var from = s.Launch; var to = Mouth; float reach = s.Real(Release, Under);
            s.fx.FigureGlow(s.slot, Cold, 0.45f, p => 0.6f * Ease.Bump(p, 0.2f), 1f, false, true, 1.1f);
            if (s.Calm) { KindsBKit.PathLine(s, from, to, Lamp, Release, Under, 16); return; }
            int side = from.x <= to.x ? 1 : -1; s.S.Shake(1, Vector2.up); FangEel.Shoulder(s.fx, s.slot, 0.5f, 0.8f, 360); var fx = s.fx; int slot = s.slot;
            var eel = FangEel.Swim(FxLayer.Impact, 1.2f, 640, (x, it) =>
            {
                float t = it.age / reach; x.head = x.Length * (t < 1 ? Mathf.Lerp(t, Ease.InQuad(t), 0.45f) : 1 + (t - 1) * 1.05f); x.alpha = Mathf.Clamp01(it.age / 0.03f);
                if (x.head - x.size > x.Length) it.age = it.life;
            }, from, from + new Vector2(120 * side, 130), new Vector2(Mathf.Lerp(from.x, to.x, 0.72f) + 60 * side, Mathf.Lerp(from.y, to.y, 0.45f)), to + new Vector2(0, 120), to);
            if (eel != null) { eel.leaves = () => FangEel.Painted(fx, slot); eel.Wake(from, reach); }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            if (!own) { plain.Impact(s, sp); return; }
            AbilityNotes.Show(s, sp);
            var cells = sp != null && !s.preview ? sp.Ints("cells") : null; if (cells == null || cells.Count == 0) cells = Cells(s.G, s.sp);
            if (pit == null || !pit.Alive) { pit = FathomPit.Open(s, cells); pit.Crack(s); }
            float wait = RiseIn(s); int n = pit.Give(wait); if (sp != null && !s.preview && sp.Has("n")) n = sp.Int("n");
            if (!s.Calm) s.S.Shake(3, Vector2.down);
            var fx = s.fx; bool calm = s.Calm, full = s.full; int slot = s.slot; landAt = HeroesFx.Now + wait; risen = false; float mine = landAt;
            HeroesAudio.Play(SoundId.FathomBreak, 1, calm ? 0.7f : 1);
            if (!calm) s.S.After(wait - Lead(full), () => { if (land != null && landAt == mine) Rise(fx, n, full, 0, true); }, true);
            Later(s.S, wait, () => Burst(fx, slot, n, calm, full));
            if (s.preview) { var p = pit; s.S.After(wait + 0.5f, () => p.Shut(fx.Board), true); }
        }

        // runs once, at its time or as soon as something calls land; a newer one takes its place
        static void Later(FxStage S, float wait, System.Action what)
        {
            System.Action once = null; once = () => { if (land != once) return; land = null; what(); };
            land = once; S.After(wait, () => once(), true);
        }

        /// <summary>
        /// The director's own boss hit (CutsceneDirector.TakesHit): true when the number, the bar and the boss's reaction wait for the
        /// deep to come up. A blow that ends the boss does not wait, since the next one may stand there in the same frame.
        /// </summary>
        internal static bool Late(CineShot s, GameEvent e)
        {
            if (land == null || s.preview) return false;
            var fx = s.fx; double d = e.Num("d"); float wait = landAt - HeroesFx.Now;
            if (d <= 0 || wait <= 0.01f || fx.G.boss.D != fx.shown.bossDef || fx.G.boss.Hp <= 0) { land(); return false; }
            var view = fx.Boss.View; int c = s.c, slot = s.slot; var special = s.special; bool calm = s.Calm, full = s.full; int n = special != null ? special.Int("n") : 0;
            fx.HoldBoss(wait); fx.Boss.OnHit(d);
            Later(s.S, wait, () =>
            {
                Burst(fx, slot, n, calm, full); fx.Numbers.BossHit(d, c, true, fx.BossCentre);
                if (view == null || fx.Boss.View != view) return;
                if (SettingsStore.I.GetBool(HeroesSettings.HitBend)) view.BendOnHit(d, c, HeroesFx.CardTop(slot), fx.BossCentre);
                view.Hit(d, true, c); fx.Boss.Flinch();
            });
            return true;
        }

        /// <summary>The column itself, <paramref name="n"/> says how much of it. <paramref name="at"/>: seconds into it already, for a hit that did not wait.</summary>
        static void Rise(HeroesFx fx, int n, bool full, float at, bool lights)
        {
            var S = FxStage.I; if (S == null || risen) return;
            risen = true; float k = Mathf.Clamp01(n / 10f), big = Big(n); bool calm = ElementFx.Calm; Vector2 boss = fx.BossCentre, foot = new Vector2(boss.x, HeroesFx.CardFeet(0).y + 150); var look = HeroHits.Looks.halda[0];
            // the light far down first, then the water in front of it
            var under = S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), foot + new Vector2(0, 240), new Vector2(700, 600) * big, Fx.Hdr(Cold, 0), FxMat.Add(0.9f), 0.9f, (it, p) => it.img.color = Fx.Hdr(Color.Lerp(Lamp, Cold, Ease.Win(p, 0, 0.3f)), (0.25f + 0.5f * k) * Ease.Bump(p, 0.24f)), 0, true);
            fx.BehindFigures(under);
            var water = HeroHits.Sheet(look, foot, default, fx, 0, big);
            if (water != null) { water.age = at; if (!calm) { var play = water.tick; water.tick = (it, p) => { play(it, p); it.rt.localScale = new Vector3(1, Mathf.Lerp(0.8f, 1.06f, Ease.OutCubic(Mathf.Clamp01(p * 5))), 1); }; } }
            if (calm || !lights) return;
            // what went down in the hole comes up here: one light for each Tide gem
            var hole = Mouth; float fly = Lead(full);
            for (int i = 0; i < n; i++) BoardLook.Mote(S, FxLayer.Impact, hole + new Vector2((i - (n - 1) / 2f) * 46, 0), foot + new Vector2((i - (n - 1) / 2f) * 34 * big, 150 + 60 * (i % 2)), 1, i % 3 == 0 ? Lamp : Cold, fly * (0.8f + 0.2f * (i % 3) / 2f), 74);
        }

        /// <summary>The hit: the column is up and everything answers it.</summary>
        static void Burst(HeroesFx fx, int slot, int n, bool calm, bool full)
        {
            var S = FxStage.I; if (S == null) return;
            Rise(fx, n, full, calm ? 0 : Lead(full), false); HeroesAudio.Play(SoundId.FathomRise, 1.08f - 0.016f * n, (calm ? 0.7f : 1) * (0.72f + 0.028f * n));
            float k = Mathf.Clamp01(n / 10f), big = Big(n); Vector2 at = fx.BossCentre, foot = new Vector2(at.x, HeroesFx.CardFeet(0).y + 150);
            var look = HeroHits.Looks.halda[0];
            if (calm) return;
            S.Shake(n >= 6 ? 4 : 3, Vector2.up); S.HitStop(n >= 6 ? 3 : 2); S.PostPulse(0.35f + 0.3f * k); if (n >= 5) S.Punch(at, 0.3f + 0.4f * k);
            var v = fx.Boss != null ? fx.Boss.View : null; if (v != null) v.Key(new BossPose { dy = 26 + 34 * k, rot = 2 + 2 * k }, 0.06f, 0.1f, 0.5f);
            HeroHits.Bits(look, foot + new Vector2(0, 260), 0.8f + 0.5f * k);
            var d = new FxBurst { count = ElementFx.Bits(10 + 2 * n), lifeMin = 0.6f, lifeMax = 1.1f, speedMin = 500, speedMax = 1000 + 60 * n, sizeMin = 18, sizeMax = 46, angle = 90, arc = 80, radius = 120, gravity = 1900, upright = true, additive = false, real = true }.Cols(new Color(0.8f, 0.97f, 1f), new Color(0.25f, 0.55f, 0.66f)).Art("tide-drop", 1f);
            Fx.Emit(FxLayer.Impact, foot + new Vector2(0, 380 * big), d);
            // one light for each Tide gem that went down, back up through the water round the boss
            for (int i = 0; i < n; i++)
            {
                int me = i; float x = n > 1 ? i / (n - 1f) * 2 - 1 : 0, high = 520 + 330 * big - 170 * Mathf.Abs(x) + (i % 2) * 90, wide = 250 * big;
                S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), foot, Vector2.one * 74, Fx.Hdr(Cold, 0), FxMat.Add(1.15f), full ? 0.95f : 0.7f, (it, p) =>
                {
                    float up = Ease.OutCubic(p); it.rt.anchoredPosition = foot + new Vector2(x * wide * (0.35f + 0.65f * up) + 26 * Mathf.Sin(me * 2.1f + it.age * 7), 60 + high * up); it.rt.sizeDelta = Vector2.one * (78 - 34 * p);
                    it.img.color = Fx.Hdr(Color.Lerp(Color.white, me % 3 == 0 ? Lamp : Cold, 0.35f + 0.4f * p), Ease.Win(p, 0, 0.08f) * (1 - Ease.InQuad(Ease.Win(p, 0.5f, 1))));
                }, 0.03f * (i % 4), true);
            }
            // the spirit breaches on the far side of the boss, goes over it and comes down into the painted eel, behind the heroes
            float top = Mathf.Min(at.y + 215, foot.y + 460 + 330 * big); var shoulder = FangEel.Painted(fx, slot); int d_ = shoulder.x < at.x ? -1 : 1; bool home = false;
            var eel = FangEel.Swim(FxLayer.Impact, full ? 0.85f : 0.62f, 700, (x, it) =>
            {
                float t = it.age / it.life; x.head = (x.Length + x.size * 0.9f) * Mathf.Lerp(t, Ease.OutCubic(t), 0.45f); x.jaw = t > 0.06f && t < 0.3f ? 1 : 0; x.alpha = Mathf.Clamp01(it.age / 0.03f);
                if (!home && x.head >= x.Length) { home = true; FangEel.Shoulder(fx, slot, 0.5f, 0.7f); }
            }, foot + new Vector2(-60 * d_, 40), foot + new Vector2(-290 * d_, 430), new Vector2(at.x - 250 * d_, top - 90), new Vector2(at.x - 40 * d_, top), new Vector2(at.x + 260 * d_, top - 150), shoulder + new Vector2(60 * d_, 240), shoulder);
            if (eel != null) { eel.home = () => FangEel.Painted(fx, slot); fx.BehindFigures(eel.Item); }
        }

        /// <summary>The rules took the rows (blast, kind 6): the floor comes back up. False when no hole is open, so Undertow draws its wave.</summary>
        internal static bool Take(BoardFx b) { if (pit == null || !pit.Alive) return false; pit.Shut(b); return true; }

        public override float ResultShotDelay => 0.6f;
    }
}
