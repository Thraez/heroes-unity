using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    // The five abilities of 16 Dec (AbilitySets.Batch3), which only the Lab's ability switch hands out. Their storyboards
    // reuse what their heroes already had; new art comes once the owner has picked the ones that stay.

    /// <summary>castnet (Pell, Cast Net): Siphon's water and healing. The sinking gems come from the rules' fall event.</summary>
    public sealed class CastNet : AbilityFx
    {
        public override string Kind => "castnet";
        readonly Siphon water = new Siphon();
        public override void Begin(CineShot s) => water.Begin(s);
        public override void Tick(CineShot s) => water.Tick(s);
        public override void Impact(CineShot s, GameEvent sp) { water.Impact(s, sp); AbilityNotes.Show(s, sp); }
        public override float ResultShotDelay => water.ResultShotDelay;
    }

    /// <summary>
    /// longshot (Lio, Longshot): his thorn at the boss. Later each grown match gets a thorn that flies from him to the gem it
    /// turns, as it turns.
    /// </summary>
    public sealed class Longshot : AbilityFx
    {
        public override string Kind => "longshot";
        public override void Tick(CineShot s)
        {
            if (s.impacted || !s.At(0.62f, "release")) return;
            BandShot.ToBoss(s, Tuning<BandShotTuning>.I.lio); s.S.Shake(1, Vector2.up);
        }
        public override void Impact(CineShot s, GameEvent sp)
        {
            BandShot.Mark(s, Tuning<BandShotTuning>.I.lio, HeroHits.Looks.lio); s.S.Shake(3, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.5f); AbilityNotes.Show(s, sp);
        }

        internal static void Grow(HeroesFx fx, GameEvent e)
        {
            int j = e.Int("cell"), slot = e.Int("slot"); if (FxStage.I == null || fx == null || j < 0 || j >= 25 || slot < 0 || slot >= 5) return;
            var at = HeroesFx.Cell(j); int c = e.Int("c");
            fx.CardGlow(slot, 0.4f);
            BandShot.Dart(FxLayer.Travel, HeroesFx.Card(slot), at, 40, 0, 0.16f, "grove-thorn", 0, 90, () => BandShot.Burst(FxLayer.BoardFx, at, "grove-bloom", 0, 190, 0.45f));
            Fx.Glow(FxLayer.BoardFx, at, HeroesPalette.Glow(Mathf.Clamp(c, 0, 4)), 230, 0.45f, 1.8f);
        }
    }

    /// <summary>reread (Quill, Reread): the throw of Stash without the gem, and a glow on every hero the copy heals or shields.</summary>
    public sealed class Reread : AbilityFx
    {
        public override string Kind => "reread";
        public override void Tick(CineShot s)
        {
            if (s.impacted || !s.At(0.62f, "release")) return;
            BandShot.ToBoss(s, Tuning<BandShotTuning>.I.quill); s.S.Shake(1, Vector2.up);
        }
        public override void Impact(CineShot s, GameEvent sp)
        {
            BandShot.Mark(s, Tuning<BandShotTuning>.I.quill, HeroHits.Looks.quill); s.S.Shake(3, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.5f);
            AbilityNotes.Show(s, sp);
            if (sp == null || s.G == null || !(sp.Bool("heals") || sp.Bool("shields"))) return;
            for (int i = 0; i < s.G.team.Length && i < 5; i++) if (KindsBKit.Standing(s.G, i)) { s.fx.CardGlow(i, 0.6f); BandShot.Open(s.fx, i, "dusk-sigil", 0, 170, 0.05f * Mathf.Abs(i - s.slot), s.Calm); }
        }
    }
}
