using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// stoke (Pyra Flint, Stoke). Kindle's burn that grows: every few Ember gems matched while it burns add a move of
    /// burning, up to a cap.
    /// Wind-up, hit and the lasting flames: burn's, played by a <see cref="Burn"/> storyboard inside this one (the flint
    /// strikes and the coal off the gauntlet she wears, the catch on the boss's chest, the flames that keep licking the boss for as long
    /// as the rules say it burns, and the small pinned mark with one notch per move left, up to six). The flames read the
    /// rules' count each frame, so a burn past four moves ticks and flares like any other (BurnSig).
    /// Each <c>ramp grow</c> (from <see cref="Ramps"/>), and once after the catch when the trigger match already earned a
    /// move: the flame jumps. The lasting flames flare, a fan of flame tongues leaps from the chest (burn's catch), an ember
    /// glow swells behind it and painted coals fly up. The cast note says how many moves it burns. No text is covered: the
    /// jump stays inside burn's catch radius on the chest. While the stoked burn lasts, the Ember gems matched on the
    /// board wear the fire too (BoardLook.Dress): a painted burst, a flame tongue and coals on each cell in place of the
    /// drawn rings, and coals as the orbs that fly to Pyra.
    /// </summary>
    public sealed class Stoke : AbilityFx
    {
        public override string Kind => "stoke";
        readonly Burn wind = new Burn();

        public override void Begin(CineShot s) => wind.Begin(s);
        public override void Tick(CineShot s) => wind.Tick(s);

        public override void Impact(CineShot s, GameEvent sp)
        {
            wind.Impact(s, sp);
            AbilityNotes.Show(s, sp);
            // the trigger match already fed the fire: it jumps once the coal has caught
            if (!s.preview && sp != null && sp.Int("n") > 0 && s.S != null)
            {
                var fx = s.fx;
                s.S.After(Tuning<BurnTuning>.I.catchHold + Tuning<StokeTuning>.I.castJumpDelay, () => Jump(fx), true);
            }
        }

        static FxStage S => FxStage.I;

        /// <summary>The burn gained a move: the flame jumps.</summary>
        internal static void Grow(HeroesFx fx, GameEvent e) => Jump(fx);

        static void Jump(HeroesFx fx)
        {
            if (S == null || fx == null) return;
            var u = Tuning<BurnTuning>.I; var k = Tuning<StokeTuning>.I;
            var land = fx.BossCentre + u.landOffset;
            BurnSig.Stoked();
            BurnSig.Catch(land, u);
            Fx.Glow(FxLayer.Impact, land + u.catchGlowOffset, Fx.Hdr(u.ember, k.jumpGlowAlpha), k.jumpGlowSize, Mathf.Max(0.05f, k.jumpGlowLife), 0.9f);
            int n = S.feel != null ? Mathf.Max(1, Mathf.RoundToInt(k.jumpSparks * S.feel.particleScale)) : k.jumpSparks;
            var b = Fx.Sparks(u.flameTip, u.ember); b.count = n; b.angle = 90; b.arc = 70; b.speedMin = k.jumpSparkSpeed.x; b.speedMax = k.jumpSparkSpeed.y; b.gravity = 700; b.intensity = 1f; b.lifeMin = 0.3f; b.lifeMax = 0.5f; b.Settle(3);
            b.Art("ember-coal", 1.2f, 3f);   // painted coals fly up; the drawn sparks stay when the painting is missing
            Fx.Emit(FxLayer.Impact, land, b);
            S.Shake(k.jumpShake, Vector2.up);
        }
    }
}
