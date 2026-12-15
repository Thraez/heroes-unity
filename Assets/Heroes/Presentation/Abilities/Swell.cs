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
    /// gap so a cascade does not stack: a sea tint over the figure, a painted water crown (tide-splash) that opens at its
    /// feet on the ledge and a few painted drops (tide-drop) rising from there at the card's edges. Without the paintings
    /// the crown is a soft sea glow and the drops are soft dots. The matched Tide gems themselves wear the same water on the board
    /// while the tide is live (BoardLook.Dress).
    /// <c>ramp end</c>: the tide ebbs, a faint sea glow behind Mirel's figure. Nothing is drawn over a face and no text is
    /// covered: the crown stays at the hips and the ledge, the drops at the card's edges below the shoulders.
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
                Water(fx, i, k, sea, life, d);
                fx.CardGlow(i, 0.3f);
            }
        }

        /// <summary>The water of one pulse on card i: the crown at the feet and the drops rising at the card's edges.</summary>
        static void Water(HeroesFx fx, int i, SwellTuning k, Color sea, float life, float delay)
        {
            var at = HeroesFx.CardFeet(i) + k.crownOffset;
            float size = k.crown.x, a0 = k.crown.y;
            if (size > 0)
            {
                var sp = FxArt.Or("tide-splash", 0, FxShape.Glow, out bool painted);
                var col = painted ? Color.white : sea;
                S.Sprite(FxLayer.Impact, sp, at, Vector2.one * size * 0.6f, Fx.Hdr(col, 0), FxMat.Alpha(1f), life, (it, p) =>
                {
                    it.rt.sizeDelta = Vector2.one * size * (0.6f + 0.4f * Ease.OutCubic(p));
                    it.rt.anchoredPosition = at + Vector2.up * 24 * Ease.OutCubic(p);
                    it.img.color = Fx.Hdr(col, (painted ? a0 : a0 * 0.5f) * Ease.Bump(p, 0.25f));
                }, delay, true);
            }
            if (k.drops <= 0) return;
            // two thin columns at the card's edges, so no drop crosses the face or the heal number in the middle
            float half = FightLayout.BodySize.x * 0.5f - 26;
            for (int side = -1; side <= 1; side += 2)
            {
                var b = new FxBurst { count = Mathf.Max(1, (k.drops + (side > 0 ? 1 : 0)) / 2), lifeMin = life * 0.8f, lifeMax = life * 1.3f, speedMin = 90, speedMax = 220, sizeMin = k.dropSize.x * 0.5f, sizeMax = k.dropSize.y * 0.5f, radius = 18, angle = 90, arc = 16, gravity = -260, shape = FxShape.Glow, additive = false, intensity = 1f, shrink = false }.Cols(Color.Lerp(sea, Color.white, 0.4f), sea);
                b.Art("tide-drop", 1f, 2f);
                var from = at + new Vector2(side * half, 0);
                if (delay <= 0) Fx.Emit(FxLayer.Impact, from, b); else S.After(delay, () => Fx.Emit(FxLayer.Impact, from, b), true);
            }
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
