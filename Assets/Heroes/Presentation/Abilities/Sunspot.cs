using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// sunspot (Dawn Kestrel, Sunspot, a Lab variant). Lights the middle cell for 3 moves; a match through it makes the boss
    /// wait one more move, twice at most.
    /// Wind-up: Glare's cast unchanged, played by a <see cref="Stun"/> storyboard inside this one (the flare on
    /// the shield she holds and the beam from it into the boss's eyes).
    /// Impact (0.9): a light gold hit on the boss, then a painted glint drops from the boss to the lit cell (the special
    /// event's cell, else the middle of the board) and lands with a gold glow, a painted burst of sunlight (sun-flare) and
    /// a few painted glints (sun-glint); the soft painted ring and drawn glints are the fallback. Glare's result (the
    /// dazed suns and the "+N MOVES" chip) is not played: nothing is gained at the cast, the moves are earned on the board.
    /// The mark that stays on the lit cell while it lasts is BoardFx.SunMark, drawn from g.sun every frame: painted rays
    /// over the gem and a small painted sun on the cell's corner with the delays left to earn.
    /// Numbers in <see cref="StunTuning"/>; the landing's own sizes are the constants below. No number pops here.
    /// </summary>
    public sealed class Sunspot : AbilityFx
    {
        public override string Kind => "sunspot";
        readonly Stun glare = new Stun();
        const float Flight = 0.25f, HeadSize = 150f, LandGlow = 240f, RingFrom = 70f, RingTo = 140f, Bright = 1f, FlareSize = 420f;

        /// <summary>True once this cast's sun bolt has landed on the cell: BoardFx holds the lasting mark back until then.</summary>
        public static bool Landed { get; private set; } = true;

        public override void Begin(CineShot s) { Landed = false; glare.Begin(s); }
        public override void Tick(CineShot s) => glare.Tick(s);

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<StunTuning>.I;
            var boss = s.Boss;
            BandShot.Mark(s, Tuning<BandShotTuning>.I.dawn, HeroHits.Looks.dawn);
            s.S.Shake(2, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.6f);
            if (!ElementFx.Live(ElementFx.Light)) Fx.Glow(FxLayer.Impact, boss, Fx.Hdr(u.sunGold, u.impactGlowAlpha), Mathf.Max(150f, u.impactGlowSize * 0.6f), u.impactGlowLife, Mathf.Min(Bright, u.impactGlowIntensity));

            int cell = sp != null && sp.Has("cell") ? sp.Int("cell") : Middle(s.G);
            var at = HeroesFx.Cell(cell);
            BandShot.Dart(FxLayer.BoardFx, boss, at, 60, 0.05f, Flight, "sun-glint", 1, HeadSize, () => Land(at, u));
            AbilityNotes.Show(s, sp);
        }

        static int Middle(Game g) => g != null && g.GR > 0 ? (g.GR / 2) * Data.Gemc + Data.Gemc / 2 : 12;

        static void Land(Vector2 at, StunTuning u)
        {
            Landed = true;
            Fx.Glow(FxLayer.BoardFx, at, u.sunGold, LandGlow, 0.5f, Bright);
            // the landing: a painted burst of sunlight that opens over the cell (sun-flare), or the soft painted ring
            var flare = FxArt.Pick("sun-flare");
            var S = FxStage.I;
            if (ElementFx.Flash(FxLayer.BoardFx, at, FlareSize, 0.45f, Fx.Rand(0, 360)) != null) { }
            else if (flare != null && S != null)
            {
                float turn = Fx.Rand(0, 360);
                var it0 = S.Sprite(FxLayer.BoardFx, flare, at, Vector2.one * FlareSize * 0.5f, new Color(1, 1, 1, 0), FxMat.Add(Bright), 0.45f, (it, p) =>
                {
                    it.rt.sizeDelta = Vector2.one * FlareSize * (0.5f + 0.5f * Ease.OutCubic(p));
                    it.img.color = new Color(1, 1, 1, Ease.Bump(p, 0.18f));
                }, 0, true);
                if (it0 != null) it0.rt.localRotation = Quaternion.Euler(0, 0, turn);
            }
            else Fx.ArtRing(FxLayer.BoardFx, at, u.sunAmber, RingFrom, RingTo, 0.35f, Bright, false, 0, Bright);
            var gl = Fx.Glints(u.sunCream, u.sunGold); gl.count = 5; gl.sizeMin = 24; gl.sizeMax = 44; gl.intensity = Bright;
            gl.Art("sun-glint", Bright, 1.6f);
            Fx.Emit(FxLayer.BoardFx, at, gl);
            if (FxStage.I != null) FxStage.I.Shake(1, Vector2.down);
        }

        public override float ResultShotDelay => 0.4f;
    }
}
