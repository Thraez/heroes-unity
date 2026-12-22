using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// kiln (Vessa, Kiln Pressure). Wind-up: the kiln on her shoulder fills with coals (Kiln Burst's, <see cref="Nuke"/> and
    /// VessaBand). Release: she swings, and a real kiln slams down on the ledge in front of her at the hit. Nothing reaches
    /// the boss yet. While she gathers, <see cref="KilnProp"/> stands there with three cold doors; each blast that goes off
    /// sends its heat into the next one, which roars and stays lit.
    /// The end: the crown swings open and a jet of fire leaves it for the boss (flip-kiln-jet, a gas simulation). Every
    /// blast kept in it goes off there one after the other, each bigger, and the big hit with the number comes last, so an
    /// empty kiln is one modest burst and a full one is four. The number and the health bar wait for it (<see cref="TakeHit"/>).
    /// Fast effects: the same in two thirds of the time, fewer coals. Reduced motion: the kiln fades in, doors light up where
    /// they are, one still burst on the boss, sized by the count. Without the sheets: a glow on her and her old hit.
    /// </summary>
    public sealed class KilnPressure : AbilityFx
    {
        public override string Kind => "kiln";
        static readonly Color hot = new Color(1f, 0.55f, 0.2f), heat = new Color(1f, 0.35f, 0.1f);
        const float Drop = 0.74f, Hit = 0.9f;
        readonly Nuke wind = new Nuke();

        public override void Begin(CineShot s) => wind.Begin(s);   // the light in the kiln on her shoulder

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;
            if (s.At(0.62f, "release")) s.S.Shake(1, Vector2.up);
            if (s.At(Drop, "kiln")) KilnProp.Stand(s.fx, s.slot, s.Real(s.t, Hit));
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var kiln = KilnProp.Stand(s.fx, s.slot, 0.01f);
            if (kiln == null) Glow(s.fx, s.slot, 1f);
            else
            {
                // the jolt throws its crown open and it breathes fire once, over the dimmed stage; the three doors stay cold
                kiln.Puff();
                Fx.Glow(FxLayer.Impact, kiln.Mouth, hot, 420, 0.45f, 0.7f);
                Fx.Flip(FxLayer.Impact, "flip-fire-burst", kiln.Mouth + new Vector2(0, 26), 250, 0.5f, null, 0, 1f, 0, true);
                // it lands: dust and grit off the ledge to both sides, and coals shaken out of it
                var at = HeroesFx.CardFeet(s.slot) + new Vector2(-24, -14);
                if (!s.Calm)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        var d = new FxBurst { count = 5, lifeMin = 0.35f, lifeMax = 0.65f, speedMin = 90, speedMax = 330, sizeMin = 40, sizeMax = 84, angle = side > 0 ? 14 : 166, arc = 30, radius = 26, drag = 0.12f, shrink = false, sizeGrow = 1.5f, additive = false, intensity = 1, real = true }.Cols(new Color(0.52f, 0.42f, 0.38f, 0.5f), new Color(0.36f, 0.28f, 0.27f, 0.5f));
                        Fx.Emit(FxLayer.BoardFx, at, s.Ruled(d.Art("fx-dust", 1f)));
                    }
                    var c = new FxBurst { count = 24, lifeMin = 0.4f, lifeMax = 0.9f, speedMin = 200, speedMax = 700, sizeMin = 14, sizeMax = 30, angle = 90, arc = 130, gravity = 1300, real = true }.Cols(Color.white, hot).Art("ember-coal", 1.2f);
                    Fx.Emit(FxLayer.Impact, kiln.Mouth, s.Ruled(c));
                }
                s.fx.FigureGlow(s.slot, hot, 0.5f, p => 0.7f * Ease.Bump(p, 0.2f), 1f, false, true, 1.2f);
                s.S.Shake(3, Vector2.down); s.S.HitStop(1);
            }
            if (!s.Calm) s.S.PostPulse(0.4f);
            AbilityNotes.Show(s, sp);
        }

        // ------------------------------------------------------------------ after the cast (Ramps routes the rules' ramp events here)

        /// <summary>Without the kiln: she lights up.</summary>
        static void Glow(HeroesFx fx, int slot, float size)
        {
            if (fx == null || slot < 0 || slot >= 5) return;
            fx.CardGlow(slot, 0.6f);
            fx.FigureGlow(slot, hot, 0.8f, p => 0.8f * Ease.Bump(p, 0.25f), 1f, false, true, 1.2f);
            BandShot.Burst(FxLayer.Impact, HeroesFx.Card(slot), "ember-burst", 0, 230 * size, 0.5f);
        }

        /// <summary>A blast went off: its heat flies to the kiln (<see cref="KilnProp.Coal"/>).</summary>
        internal static void Grow(HeroesFx fx, GameEvent e)
        {
            int slot = e.Int("slot"), n = e.Int("n"); var kiln = KilnProp.Stand(fx, slot, 0.01f);
            if (kiln != null) kiln.Coal(n); else Glow(fx, slot, 0.8f + 0.2f * n);
        }

        static int hitSlot = -1; static float hitAt, hitIn; static System.Action bend;

        /// <summary>Seconds the boss hit of a kiln that has just opened waits for its fire; 0 for any other hit. <paramref name="onStop"/> runs at the hit-stop.</summary>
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
            int slot = e.Int("slot"), n = Mathf.Clamp(e.Int("n"), 0, 3); if (slot < 0 || slot >= 5) return;
            bool calm = ElementFx.Calm; float f = CutsceneDirector.FastMode ? 0.65f : 1; bend = null;
            var kiln = KilnProp.Stand(fx, slot, 0.01f);
            float windUp = kiln == null ? 0 : (calm ? 0.12f : 0.2f) * f, fly = kiln == null || calm ? 0.05f : 0.2f * f, gap = calm || kiln == null ? 0 : 0.105f * f, total = windUp + fly + gap * n;
            hitSlot = slot; hitAt = HeroesFx.Now; hitIn = total;
            var from = kiln != null ? kiln.Mouth : HeroesFx.Card(slot);
            if (kiln != null)
            {
                kiln.Open(n, windUp, fly + gap * n + 0.3f * f);
                fx.FigureGlow(slot, hot, windUp + 0.5f, p => 0.8f * Ease.Bump(p, 0.35f), 1f, false, true, 1.2f);
                if (fx.game != null) fx.game.PulseCard(slot, 5);   // she swings with it
                if (!calm)
                {
                    var m = Fx.Motes(Color.white, heat); m.count = ElementFx.Bits(10 + 6 * n); m.inward = 170; m.lifeMin = windUp * 0.7f; m.lifeMax = windUp; m.sizeMin = 14; m.sizeMax = 28; m.real = true;
                    Fx.Emit(FxLayer.BoardFx, from, m.Art("ember-coal", 1.2f));
                }
                S.After(windUp, () => Pour(fx, from, n, fly, gap), true);
                // the blasts it kept go off on the boss one after the other
                for (int i = 0; i < n && !calm; i++) { int k = i; S.After(windUp + fly + gap * k, () => Kept(fx, from, k, f), true); }
            }
            else Glow(fx, slot, 1.2f);
            S.After(total, () => Land(fx, from, n, f), true);
        }

        /// <summary>The jet: one for the kiln and one more for each blast in it, so a fuller one pours longer. It passes behind the heroes, so no face is lost in it.</summary>
        static void Pour(HeroesFx fx, Vector2 from, int n, float fly, float gap)
        {
            var S = FxStage.I; if (S == null) return;
            var d = (fx.BossCentre - from).normalized; S.Shake(1 + n / 2, d);
            for (int i = 0; i <= (ElementFx.Calm ? 0 : n); i++)
            {
                int side = i % 2 == 0 ? 1 : -1; float wide = (250 + 85 * n) * (i == 0 ? 1 : 0.8f);
                // its head is at the top of the cell at frame 8 of 12, which has to be the moment it reaches the boss
                var jet = Fx.Flip(FxLayer.Impact, "flip-kiln-jet", from, wide, fly * 12 / 7f + 0.12f, null, 0, i == 0 ? 1f : 0.5f, i * gap, true, (it, g, p) =>
                {
                    var way = fx.BossCentre - from; it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg - 90);
                    it.rt.sizeDelta = new Vector2(wide, way.magnitude * 1.16f); it.rt.localScale = new Vector3(side, 1, 1);
                });
                if (jet == null) break;
                jet.rt.pivot = new Vector2(0.5f, 0.02f); fx.BehindFigures(jet);
            }
            if (ElementFx.Calm) return;
            var c = new FxBurst { count = ElementFx.Bits(12 + 10 * n), lifeMin = 0.35f, lifeMax = 0.7f, speedMin = 500, speedMax = 1300, sizeMin = 14, sizeMax = 34, angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, arc = 34, gravity = 700, drag = 0.03f, real = true }.Cols(Color.white, hot).Art("ember-coal", 1.2f);
            Fx.Emit(FxLayer.Impact, from, c);
        }

        static readonly Vector2[] spots = { new Vector2(-120, -120), new Vector2(125, 10), new Vector2(-70, 130) };

        /// <summary>One kept blast goes off on the boss: low left, right, high left, each bigger than the last.</summary>
        static void Kept(HeroesFx fx, Vector2 from, int k, float f)
        {
            var S = FxStage.I; if (S == null) return;
            var at = fx.BossCentre + spots[k]; var way = (at - from).normalized;
            Fx.Flip(FxLayer.Impact, "flip-fire-burst", at, 300 + 60 * k, (0.5f - 0.09f * k) * f, null, 40 * k, 0.85f, 0, true);
            Fx.Emit(FxLayer.Impact, at, Coals(6 + 3 * k, 300, 900, 1500));
            S.Shake(2 + k / 2, way);
            HeroesAudio.Play(SoundId.Blast, 0.85f + 0.12f * k, 0.8f);
            var view = fx.Boss != null ? fx.Boss.View : null; int side = k % 2 == 0 ? 1 : -1;
            if (view != null) view.Key(new BossPose { dx = 16 * side, dy = 14 + 6 * k, rot = 2.5f * side }, 0.03f, 0.02f, 0.12f);
        }

        static FxBurst Coals(int n, float slow, float quick, float fall) => new FxBurst { count = ElementFx.Bits(n), lifeMin = 0.45f, lifeMax = 0.9f, speedMin = slow, speedMax = quick, sizeMin = 18, sizeMax = 44, angle = 90, arc = 240, gravity = fall, spin = 200, radius = 40, real = true }.Cols(Color.white, hot).Art("ember-coal", 1.2f);

        /// <summary>The hit itself, with the number: from a modest burst for an empty kiln to a blast that swallows the boss for a full one.</summary>
        static void Land(HeroesFx fx, Vector2 from, int n, float f)
        {
            var S = FxStage.I; if (S == null) return;
            var u = Tuning<NukeTuning>.I; var at = fx.BossCentre; var way = (at - from).normalized; bool calm = ElementFx.Calm;
            var view = fx.Boss != null ? fx.Boss.View : null;
            float big = new[] { 0.62f, 0.85f, 1.08f, 1.36f }[n];
            if (n >= 3 && !calm)
            {
                // full: a second blast stands behind the first, turned across it, so it fills the stage
                var back = Fx.Flip(FxLayer.Impact, "flip-cast-fire", at, 940, 0.8f * f, null, 68, 0.45f, 0.06f, true); if (back != null) fx.BehindFigures(back);
            }
            if (!HeroHits.Play(HeroHits.Looks.vessa, at, way, big)) BandShot.Burst(FxLayer.Impact, at, "ember-burst", 0, 520 * big, 0.6f);
            if (n >= 2)
            {
                // the heart of so much fire is white: ember red laid under the number keeps the number readable and the fire orange
                float peak = n == 2 ? 0.4f : 0.62f; var pos = at + Tuning<DamageNumbersTuning>.I.bigNumber.offset + u.numberBackingOffset; var red = new Color(0.5f, 0.1f, 0.02f);
                S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), pos, new Vector2(760, 460), Fx.Hdr(red, peak), FxMat.Alpha(), 0.5f, (it, p) => { it.rt.SetAsLastSibling(); it.img.color = Fx.Hdr(red, peak * (1 - Ease.Win(p, 0.5f, 1))); }, 0, true);
            }
            NukeSig.NumberBacking(at, u);
            S.Shake(n == 0 ? 3 : n < 3 ? 4 : 5, way); S.HitStop(n == 0 ? 2 : 3); bend?.Invoke(); bend = null;
            if (!calm) S.PostPulse(0.35f + 0.06f * n);   // more bloom than this and the fire on the boss is one white patch
            if (n > 0 && view != null) S.After(u.litDelay, () => NukeSig.BossLit(view.Targets, u));
            if (calm) return;
            Fx.Emit(FxLayer.Impact, at, Coals(8 + 9 * n, 250 + 60 * n, 700 + 260 * n, 1700));
            var rise = Fx.Embers(hot, Color.white); rise.count = ElementFx.Bits(10 + 10 * n); rise.radius = 60 + 40 * n; rise.real = true; Fx.Emit(FxLayer.Impact, at, rise);
            if (n >= 1)
            {
                Fx.Flip(FxLayer.Impact, "flip-ring", at, u.slamRing.x * (0.7f + 0.22f * n), 0, u.heat, 0, u.slamRing.y, 0, true);
                S.Punch(at, u.punch * (0.4f + 0.25f * n));
                if (view != null) view.Key(new BossPose { dx = way.x * u.bossPush * (0.5f + 0.3f * n), dy = way.y * u.bossPush * 0.2f * n, rot = -Mathf.Sign(way.x) * u.bossPushTurn * (0.5f + 0.25f * n) }, 0.05f, 0.08f, 0.45f);
            }
            if (n >= 2) { NukeSig.FlameTongues(at, way, u); Fx.Flash(u.heat, u.flashAlpha * 0.2f * (n - 1)); }
            var smoke = Fx.Smoke(u.smokeColour); smoke.count = ElementFx.Bits(2 + 2 * n); smoke.radius = u.smokeRadius; smoke.gravity = u.smokeGravity; smoke.real = true;
            S.After(0.14f, () => Fx.Emit(FxLayer.Impact, at + u.smokeOffset, smoke.Art("fx-smoke", 1f)), true);
        }
    }
}
