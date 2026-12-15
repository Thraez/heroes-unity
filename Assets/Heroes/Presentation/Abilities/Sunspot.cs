using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// sunspot (Dawn Kestrel, Sunspot, a Lab variant). Lights the middle cell for 3 moves; a match through it makes the boss
    /// wait one more move, twice at most.
    /// Wind-up: Glare's cast unchanged, played by a <see cref="Stun"/> storyboard inside this one (the brass mirror, the
    /// lens rays, the mirror shield over her card and the beam into the boss's eyes).
    /// Impact (0.9): a light gold hit on the boss, then a sun bolt drops from the boss to the lit cell (the special event's
    /// cell, else the middle of the board) and lands with a gold glow, an amber ring and a few glints. Glare's result (the
    /// dazed suns and the "+N MOVES" chip) is not played: nothing is gained at the cast, the moves are earned on the board.
    /// The mark that stays on the lit cell while it lasts belongs to the board view, which this class does not draw.
    /// Numbers in <see cref="StunTuning"/>; the landing's own sizes are the constants below. No number pops here.
    /// </summary>
    public sealed class Sunspot : AbilityFx
    {
        public override string Kind => "sunspot";
        readonly Stun glare = new Stun();
        const float Flight = 0.25f, HeadSize = 150f, LandGlow = 240f, RingFrom = 70f, RingTo = 140f, Bright = 1f;

        public override void Begin(CineShot s) => glare.Begin(s);
        public override void Tick(CineShot s) => glare.Tick(s);

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<StunTuning>.I;
            var boss = s.Boss;
            Fx.ImpactFrame(s.shadow, boss, u.sunGold, s.BossTargets, 1, kit: true);
            s.S.Shake(2, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.6f);
            Fx.Glow(FxLayer.Impact, boss, Fx.Hdr(u.sunGold, u.impactGlowAlpha), Mathf.Max(150f, u.impactGlowSize * 0.6f), u.impactGlowLife, Mathf.Min(Bright, u.impactGlowIntensity));

            int cell = sp != null && sp.Has("cell") ? sp.Int("cell") : Middle(s.G);
            var at = HeroesFx.Cell(cell);
            Fx.Bolt(FxLayer.BoardFx, boss, at, u.sunGold, Flight, HeadSize, (at.x < boss.x ? 1 : -1) * 60, () => Land(at, u), FxShape.Star, Bright, 10, 0.05f, false, true);
            AbilityNotes.Show(s, sp);
        }

        static int Middle(Game g) => g != null && g.GR > 0 ? (g.GR / 2) * Data.Gemc + Data.Gemc / 2 : 12;

        static void Land(Vector2 at, StunTuning u)
        {
            Fx.Glow(FxLayer.BoardFx, at, u.sunGold, LandGlow, 0.5f, Bright);
            Fx.Ring(FxLayer.BoardFx, at, u.sunAmber, RingFrom, RingTo, 0.35f, Bright, true);
            var gl = Fx.Glints(u.sunCream, u.sunGold); gl.count = 5; gl.sizeMin = 24; gl.sizeMax = 44; gl.intensity = Bright;
            Fx.Emit(FxLayer.BoardFx, at, gl);
            if (FxStage.I != null) FxStage.I.Shake(1, Vector2.down);
        }

        public override float ResultShotDelay => 0.4f;
    }
}
