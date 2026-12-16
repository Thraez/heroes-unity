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
    /// Each <c>ramp grow</c> (from <see cref="Ramps"/>): a small heal pulse on every standing card, at most one per short
    /// gap so a cascade does not stack: a sea tint over the figure, and water that breaks at its feet (ElementFx.WaterAt): the
    /// painted crown for its first moment, then real drops that arc up and fall, and a ring that runs out on the ledge. The
    /// first pulse of a cascade is full size, the ones right after it smaller. The matched Tide gems themselves wear the same water on the board
    /// while the tide is live (BoardLook.Dress).
    /// <c>ramp end</c>: the tide ebbs, a faint sea glow behind Mirel's figure. Nothing is drawn over a face and no text is
    /// covered: the crown stays at the hips and the ledge, and the drops turn back below the shoulders.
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
            float size = k.crown.x * (since >= 0 && since < k.cascadeGap ? k.cascadeCrown : 1);
            var feet = new System.Collections.Generic.List<Vector2>();
            var g = fx.G; Color sea = h.sea; float tint = k.pulseTint, life = Mathf.Max(0.05f, k.pulseLife);
            for (int i = 0; i < g.team.Length && i < 5; i++)
            {
                if (!KindsBKit.Standing(g, i)) continue;
                float d = 0.03f * i;
                fx.FigureGlow(i, sea, life, p => tint * Ease.Bump(p, 0.25f), 1f, false, false, 1f, d);
                for (int q = 0; q < Mathf.Max(0, k.plusCount); q++)
                    HealX.Plus(h, HeroesFx.Card(i) + new Vector2((q % 2 == 0 ? 1 : -1) * k.plusOffset.x, k.plusOffset.y), d + q * 0.07f);
                feet.Add(HeroesFx.CardFeet(i) + k.crownFoot);
                fx.CardGlow(i, 0.3f);
            }
            ElementFx.WaterAt(feet, size, null, true);   // one system for all five cards
        }

        /// <summary>The tide ends: it ebbs behind Mirel's figure.</summary>
        internal static void End(HeroesFx fx, GameEvent e)
        {
            if (S == null || fx == null) return;
            int slot = e.Int("slot"); if (slot < 0 || slot >= 5) return;
            var k = Tuning<SwellTuning>.I; var h = Tuning<HealXTuning>.I;
            fx.BehindFigures(Fx.Glow(FxLayer.Impact, HeroesFx.Card(slot), Fx.Hdr(h.sea, k.ebbGlowAlpha), k.ebbGlowSize, Mathf.Max(0.05f, k.ebbLife), 0.8f, 0, 0.3f));
        }
    }
}
