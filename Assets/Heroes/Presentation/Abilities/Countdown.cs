using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// countdown (Tamsin). Wind-up: she lights the fuse of the charge in her hand, and it spits. Release: she lobs it end over
    /// end over the row. It claps onto the boss at the hit and sticks; no damage yet. While the count runs <see cref="BombProp"/>
    /// hangs there: the dial says the moves left, the fuse burns down a part with each, and a harder hit on the boss swells it.
    /// The end: the last of the fuse goes, the bomb holds its breath, and black powder goes off (flip-powder, a gas
    /// simulation). A hit of 9 is one blast on the body. Up to four more go off round it as the hit nears 20, with a
    /// shock ring and iron that rains on the ledge. The number and the health bar wait for it (<see cref="TakeHit"/>).
    /// Fast effects: the same in two thirds of the time, fewer bits. Reduced motion: the bomb fades in and stands still, one
    /// still blast, sized by the hit. Without the sheets: a thrown coal, a glow on her and the plain fire burst.
    /// </summary>
    public sealed class Countdown : AbilityFx
    {
        public override string Kind => "countdown";
        static Color Hot => BombProp.Hot; static Color Heat => BombProp.Heat;

        public override void Begin(CineShot s)
        {
            if (!BombProp.Usable) return;
            // the fuse in her hand: one spark that catches and spits harder until she throws
            bool calm = s.Calm; float from = 0.27f;
            s.Own(s.S.Sprite(s.PropLayer, FxArt.Get("flip-bomb", 9), s.Prop("charge"), new Vector2(250, 300), new Color(1, 1, 1, 0), FxMat.Add(1.15f), 9f, (it, p) =>
            {
                float up = Ease.OutBack(s.Win(from, from + 0.07f)), end = s.posed ? s.Win(s.BandShut.x, s.BandShut.y) : s.Win(0.59f, 0.63f); int f = calm ? 0 : Mathf.FloorToInt(it.age * 17);
                it.rt.anchoredPosition = s.Prop("charge"); it.img.sprite = FxArt.Get("flip-bomb", 9 + f % 3); it.rt.localRotation = Quaternion.Euler(0, 0, f * 67);
                it.rt.localScale = Vector3.one * (calm ? 1 : up * (0.7f + 0.45f * s.Win(from, 0.6f)) * (0.92f + 0.08f * Mathf.Sin(it.age * 43)));
                it.img.color = new Color(1, 1, 1, Mathf.Clamp01(s.Win(from, from + 0.03f)) * (1 - end));
            }, 0, true));
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;
            if (s.At(0.28f, "strike") && !s.Calm)
            {
                var b = Fx.Sparks(Color.white, Hot); b.count = 26; b.angle = 90; b.arc = 230; b.speedMin = 160; b.speedMax = 760; b.gravity = 1300; b.sizeMin = 9; b.sizeMax = 20; b.lifeMin = 0.3f; b.lifeMax = 0.7f; b.real = true; b.Settle(3); s.Emit(s.PropLayer, s.Prop("charge"), b);
                s.Trail(s.PropLayer, () => s.Prop("charge"), new FxBurst { rate = 70, lifeMin = 0.3f, lifeMax = 0.6f, speedMin = 120, speedMax = 420, sizeMin = 8, sizeMax = 18, angle = 90, arc = 240, gravity = 900, radius = 8 }.Cols(Color.white, Hot), 0.58f);
            }
            if (!s.At(0.62f, "throw")) return;
            var hand = s.Launch;
            if (BombProp.Throw(s.fx, s.slot, hand, s.Real(s.t, 0.9f)) == null) { s.Own(Fx.Bolt(FxLayer.Impact, hand, s.Boss, Hot, s.Real(s.t, 0.9f), 110, 160, null, FxShape.Glow, 2f, 12, 0, true, true)); return; }
            HeroesAudio.Play(SoundId.GemSwap, 0.6f, 0.9f); if (!s.Calm) { s.S.Shake(1, Vector2.up); s.fx.Nudge(s.slot, new Vector2(0, 22), 0.28f); }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var bomb = BombProp.Throw(s.fx, s.slot, HexSig.Spot(s.fx, Vector2.zero), 0.01f);
            if (bomb == null) Glow(s.fx, s.slot, 1);
            else
            {
                // it claps on: a ring of iron sparks, dust knocked off the boss, and the boss gives a little
                var at = HexSig.Spot(s.fx, new Vector2(0.02f, -0.17f));
                if (!s.Calm)
                {
                    var b = Fx.Sparks(Color.white, Hot); b.count = 30; b.speedMin = 260; b.speedMax = 980; b.gravity = 1500; b.sizeMin = 9; b.sizeMax = 20; b.lifeMin = 0.25f; b.lifeMax = 0.55f; b.real = true; b.Settle(3); Fx.Emit(FxLayer.Impact, at, s.Ruled(b));
                    var d = new FxBurst { count = 7, lifeMin = 0.4f, lifeMax = 0.7f, speedMin = 120, speedMax = 330, sizeMin = 60, sizeMax = 110, radius = 50, settle = 3, shrink = false, sizeGrow = 1.5f, additive = false, intensity = 1, real = true }.Cols(new Color(0.46f, 0.38f, 0.36f, 0.55f), new Color(0.32f, 0.26f, 0.26f, 0.5f));
                    Fx.Emit(FxLayer.Impact, at, s.Ruled(d.Art("fx-dust", 1f)));
                }
                var clap = Fx.Flip(FxLayer.Impact, "flip-fire-burst", at, 380, 0.4f, null, 20, 0.9f, 0, true); if (clap != null) s.fx.BehindFigures(clap);
                KindsBKit.PushBoss(s, new Vector2(s.Launch.x < at.x ? 1 : -1, 0.5f), 26, 0.35f);
                s.fx.FigureGlow(s.slot, Hot, 0.5f, p => 0.6f * Ease.Bump(p, 0.2f), 1f, false, true, 1.2f); s.S.Shake(3, Vector2.up); s.S.HitStop(2);
                HeroesAudio.Play(SoundId.IronClap);
            }
            if (!s.Calm) s.S.PostPulse(0.3f);
            AbilityNotes.Show(s, sp);
        }

        // ------------------------------------------------------------------ after the cast (Ramps routes the rules' ramp events here)

        /// <summary>Without the bomb: she lights up.</summary>
        static void Glow(HeroesFx fx, int slot, float size)
        {
            if (fx == null || slot < 0 || slot >= 5) return;
            fx.CardGlow(slot, 0.6f); fx.FigureGlow(slot, Hot, 0.8f, p => 0.8f * Ease.Bump(p, 0.25f), 1f, false, true, 1.2f);
            BandShot.Burst(FxLayer.Impact, HeroesFx.Card(slot), "ember-burst", 0, 230 * size, 0.5f);
        }

        /// <summary>The boss took a harder hit than any before it: that hit goes into the bomb, in the colour of the hero it came from.</summary>
        internal static void Grow(HeroesFx fx, GameEvent e)
        {
            int slot = e.Int("slot"), n = e.Int("n"), by = e.Has("from") ? e.Int("from") : -1; var g = fx.G; var bomb = BombProp.Of(slot);
            if (bomb == null) { Glow(fx, slot, 0.8f + 0.5f * BombProp.Share(n)); return; }
            bomb.Feed(n, e.Has("swap"), g != null && by >= 0 && by < g.team.Length ? HeroesPalette.Glow(g.team[by].C) : Hot);
        }

        /// <summary>She fell before it went off.</summary>
        internal static void Lost(HeroesFx fx, GameEvent e) { var bomb = BombProp.Of(e.Int("slot")); if (bomb != null) bomb.Drop(); }

        static int hitSlot = -1; static float hitAt, hitIn; static System.Action bend;

        /// <summary>Seconds the boss hit of a bomb whose count is over waits for the blast; 0 for any other hit. <paramref name="onStop"/> runs at the hit-stop.</summary>
        internal static float TakeHit(GameEvent e, System.Action onStop)
        {
            if (hitSlot < 0 || e == null) return 0;
            float since = HeroesFx.Now - hitAt; if (since < 0 || since > 0.3f) { hitSlot = -1; return 0; }
            if (!e.Bool("big") || e.Int("slot") != hitSlot) return 0;
            hitSlot = -1; bend = onStop; return hitIn;
        }

        internal static void End(HeroesFx fx, GameEvent e)
        {
            var S = FxStage.I; if (S == null || fx == null) return;
            int slot = e.Int("slot"), n = e.Int("n"); if (slot < 0 || slot >= 5) return;
            bool calm = ElementFx.Calm; float f = CutsceneDirector.FastMode ? 0.65f : 1, t = BombProp.Share(n), wind = (calm ? 0.16f : 0.34f + 0.12f * t) * f; bend = null;
            var bomb = BombProp.Of(slot); hitSlot = slot; hitAt = HeroesFx.Now;
            if (bomb == null) { Glow(fx, slot, 1.2f); wind = 0.05f; }
            else
            {
                bomb.Blow(n, wind); var at = bomb.At; HeroesAudio.Telegraph(2);
                if (!calm)
                {
                    // it draws its breath: the air round it runs in, and the harder the hit the wider
                    var m = Fx.Motes(Color.white, Heat); m.count = ElementFx.Bits(16 + Mathf.RoundToInt(26 * t)); m.inward = 200 + 160 * t; m.orbit = 60; m.lifeMin = wind * 0.6f; m.lifeMax = wind; m.sizeMin = 14; m.sizeMax = 30; m.real = true;
                    Fx.Emit(FxLayer.Impact, at, m.Art("ember-coal", 1.2f));
                }
            }
            hitIn = wind; var where = bomb;
            S.After(wind, () => Land(fx, where != null ? where.At : HexSig.Spot(fx, new Vector2(0.02f, -0.17f)), slot, n, f), true);
        }

        static readonly Vector2[] Round = { new Vector2(-0.62f, 0.34f), new Vector2(0.66f, 0.10f), new Vector2(-0.40f, -0.46f), new Vector2(0.42f, 0.62f) };

        /// <summary>It goes off, with the number.</summary>
        static void Land(HeroesFx fx, Vector2 bomb, int slot, int n, float f)
        {
            var S = FxStage.I; if (S == null) return;
            var u = Tuning<NukeTuning>.I; bool calm = ElementFx.Calm; float t = BombProp.Share(n); var at = Vector2.Lerp(bomb, fx.BossCentre, 0.25f + 0.35f * t); var view = fx.Boss != null ? fx.Boss.View : null;
            // the black of the powder first and the fire inside it, both behind the heroes
            float big = Mathf.Lerp(0.78f, 1.5f, t); var looks = HeroHits.Looks.tamsin;
            if (HeroHits.Has(looks)) foreach (var k in looks) { HeroHits.Sheet(k, at, default, fx, 0, big); HeroHits.Bits(k, at, 0.8f + 0.7f * t); }
            else BandShot.Burst(FxLayer.Impact, at, "ember-burst", 0, 520 * big, 0.6f);
            // more of it goes off round the first the harder the hit
            int more = calm ? 0 : Mathf.RoundToInt(4 * t);
            for (int i = 0; i < more; i++)
            {
                int k = i; float wide = Mathf.Lerp(250, 400, t) * (1 - 0.06f * k);
                S.After((0.07f + 0.075f * k) * f, () =>
                {
                    var p = at + Round[k] * (230 + 130 * t);
                    var a = Fx.Flip(FxLayer.Impact, "flip-powder", p, wide, 0.62f * f, null, 90 * k + 40, 1f, 0, true); if (a != null) fx.BehindFigures(a);
                    var b = Fx.Flip(FxLayer.Impact, "flip-fire-burst", p, wide * 0.8f, 0.4f * f, null, 70 * k, 0.8f, 0, true); if (b != null) fx.BehindFigures(b);
                    S.Shake(2, Round[k]); HeroesAudio.Play(SoundId.Blast, 0.8f + 0.08f * k, 0.45f);
                    if (view != null && fx.Boss.View == view) view.Key(new BossPose { dx = -18 * Mathf.Sign(Round[k].x), dy = 10, rot = 2.5f * Mathf.Sign(Round[k].x) }, 0.03f, 0.02f, 0.12f);
                }, true);
            }
            NukeSig.NumberBacking(fx.BossCentre, u);
            S.Shake(t < 0.3f ? 3 : t < 0.75f ? 4 : 5, Vector2.up); S.HitStop(t < 0.3f ? 2 : 3); bend?.Invoke(); bend = null;
            HeroesAudio.Play(SoundId.PowderBlast, 1.12f - 0.22f * t, 0.72f + 0.28f * t);
            fx.FigureGlow(slot, Hot, 0.7f, p => 0.7f * Ease.Bump(p, 0.15f), 1f, false, true, 1.2f);
            if (t > 0.3f && view != null) S.After(u.litDelay, () => NukeSig.BossLit(view.Targets, u));
            if (calm) return;
            S.PostPulse(0.26f + 0.1f * t); Fx.Flash(Hot, 0.04f + 0.07f * t);
            // a flat shock on the ledge and iron that rains down after it
            if (t > 0.2f) { var ring = Fx.Flip(FxLayer.Impact, "flip-ring", bomb + new Vector2(0, -40), 520 + 520 * t, 0, Heat, 0, 1.1f, 0, true); if (ring != null) fx.BehindFigures(ring); S.Punch(at, u.punch * (0.4f + 0.7f * t)); }
            var iron = new FxBurst { count = ElementFx.Bits(6 + Mathf.RoundToInt(16 * t)), lifeMin = 0.6f, lifeMax = 1.1f, speedMin = 420, speedMax = 900 + 700 * t, sizeMin = 26, sizeMax = 46 + 22 * t, angle = 90, arc = 220, gravity = 2100, spin = 540, radius = 40, real = true }.Cols(Color.white, Hot).Art("ember-coal-heavy", 1.1f);
            Fx.Emit(FxLayer.Impact, at, iron);
            if (view != null) view.Key(new BossPose { dx = u.bossPush * 0.3f, dy = u.bossPush * (0.3f + 0.5f * t), rot = -u.bossPushTurn * (0.3f + 0.7f * t) }, 0.05f, 0.08f, 0.45f);
            var smoke = Fx.Smoke(new Color(0.22f, 0.18f, 0.19f, 0.6f)); smoke.count = ElementFx.Bits(3 + Mathf.RoundToInt(4 * t)); smoke.radius = 90 + 70 * t; smoke.real = true;
            S.After(0.3f * f, () => Fx.Emit(FxLayer.BoardFx, at + new Vector2(0, 40), smoke.Art("fx-smoke", 1f)), true);
        }
    }

    /// <summary>The fire gathers in the charge she holds.</summary>
    public sealed class TamsinBand : PropBand { public override string Slug => "tamsin-slowfuse"; protected override string Hold => "charge"; }
}
