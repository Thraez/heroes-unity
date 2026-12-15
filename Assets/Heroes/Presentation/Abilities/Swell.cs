using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// swell (Mirel Tidecall, Undertow, swelling). Heals the team at the cast, then a little more for every Tide gem matched
    /// over the next moves.
    /// Wind-up, hit and the heal: healx's, played by a <see cref="HealX"/> storyboard inside this one (the Tide gems lift
    /// teardrops that stream to the cards, the crescent cuts the boss, the wave rolls along the card row and each card shows
    /// its heal as the wave reaches it). The cast note says how much it healed. The result lands on the cards, so the
    /// camera and the bottom bar keep the card row in view (Cutscene LandsOnCards).
    /// Each <c>ramp grow</c> (from <see cref="Ramps"/>): a small heal pulse on every standing card, a sea tint over the
    /// figure and healx's green plus glyph beside it, at most one pulse per short gap so a cascade does not stack.
    /// <c>ramp end</c>: the tide ebbs, a faint sea glow on Mirel's card. No text is covered: the tint is on the figure and
    /// the plus sits beside the heal number, as in healx.
    /// </summary>
    public sealed class Swell : AbilityFx
    {
        public override string Kind => "swell";
        readonly HealX wind = new HealX();

        public override void Begin(CineShot s) => wind.Begin(s);
        public override void Tick(CineShot s) => wind.Tick(s);

        public override void Impact(CineShot s, GameEvent sp)
        {
            wind.Impact(s, sp);
            AbilityNotes.Show(s, sp);
        }

        public override float ResultShotDelay => 0.1f;

        static FxStage S => FxStage.I;
        static float lastPulse = -9;

        /// <summary>Tide gems counted: the team heals a little, shown as a pulse on every standing card.</summary>
        internal static void Grow(HeroesFx fx, GameEvent e)
        {
            if (S == null || fx == null || fx.G == null) return;
            var k = Tuning<SwellTuning>.I; var h = Tuning<HealXTuning>.I;
            float since = HeroesFx.Now - lastPulse;
            if (since >= 0 && since < k.pulseGap) return;
            lastPulse = HeroesFx.Now;
            var g = fx.G; Color sea = h.sea; float tint = k.pulseTint, life = Mathf.Max(0.05f, k.pulseLife);
            for (int i = 0; i < g.team.Length && i < 5; i++)
            {
                if (!KindsBKit.Standing(g, i)) continue;
                float d = 0.03f * i;
                fx.FigureGlow(i, sea, life, p => tint * Ease.Bump(p, 0.25f), 1f, false, false, 1f, d);
                for (int q = 0; q < Mathf.Max(0, k.plusCount); q++)
                    HealX.Plus(h, HeroesFx.Card(i) + new Vector2((q % 2 == 0 ? 1 : -1) * k.plusOffset.x, k.plusOffset.y), d + q * 0.07f);
                fx.CardGlow(i, 0.3f);
            }
        }

        /// <summary>The tide ends: it ebbs on Mirel's card.</summary>
        internal static void End(HeroesFx fx, GameEvent e)
        {
            if (S == null || fx == null) return;
            int slot = e.Int("slot"); if (slot < 0 || slot >= 5) return;
            var k = Tuning<SwellTuning>.I; var h = Tuning<HealXTuning>.I;
            Fx.Glow(FxLayer.Impact, HeroesFx.Card(slot), Fx.Hdr(h.sea, k.ebbGlowAlpha), k.ebbGlowSize, Mathf.Max(0.05f, k.ebbLife), 0.8f, 0, 0.3f);
        }
    }
}
