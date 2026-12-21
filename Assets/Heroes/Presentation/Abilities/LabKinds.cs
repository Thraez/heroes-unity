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

    /// <summary>hightide (Mirel, High Tide): Undertow's water and healing. The turning columns come from the rules' fall event.</summary>
    public sealed class HighTide : AbilityFx
    {
        public override string Kind => "hightide";
        readonly HealX water = new HealX();
        public override void Begin(CineShot s) => water.Begin(s);
        public override void Tick(CineShot s) => water.Tick(s);
        public override void Impact(CineShot s, GameEvent sp) { water.Impact(s, sp); AbilityNotes.Show(s, sp); }
        public override float ResultShotDelay => 0.1f;
    }

    /// <summary>doublestep (Sola, Double Step): a flash of sun at the boss. The strip says which swap is free.</summary>
    public sealed class DoubleStep : AbilityFx
    {
        public override string Kind => "doublestep";
        public override void Tick(CineShot s) { if (!s.impacted && s.At(0.62f, "release")) s.S.Shake(1, Vector2.up); }
        public override void Impact(CineShot s, GameEvent sp) { s.fx.CardGlow(s.slot, 0.6f); s.S.PostPulse(0.4f); AbilityNotes.Show(s, sp); }
        internal static void Step(HeroesFx fx, GameEvent e) { int slot = e.Int("slot"); if (fx != null && slot >= 0 && slot < 5) fx.CardGlow(slot, e.Bool("ready") ? 0.6f : 0.3f); }
    }

    /// <summary>
    /// wall (Thorne, Living Wall): he throws a chip of bark for the hit. Each match while it stands sets bark plates over the
    /// heroes it shields: one for each 12 shield they got in this move, three at most.
    /// </summary>
    public sealed class LivingWall : AbilityFx
    {
        public override string Kind => "wall";
        static BandShotTuning.Shot Chip()
        {
            var t = Tuning<BandShotTuning>.I.moss; return new BandShotTuning.Shot { art = "grove-ward-chip", width = 190, spin = 160, bow = 60, wake = 90, mark = t.mark, markTint = t.markTint, markWidth = t.markWidth };
        }
        public override void Tick(CineShot s)
        {
            if (s.impacted || !s.At(0.62f, "release")) return;
            BandShot.ToBoss(s, Chip()); s.S.Shake(1, Vector2.up);
        }
        public override void Impact(CineShot s, GameEvent sp)
        {
            BandShot.Mark(s, Chip(), HeroHits.Looks.thorne); s.S.Shake(3, Vector2.up); s.S.HitStop(1); s.S.PostPulse(0.5f); AbilityNotes.Show(s, sp);
        }

        internal static void Grow(HeroesFx fx, GameEvent e)
        {
            var S = FxStage.I; var to = e.Ints("to"); if (S == null || fx == null || fx.G == null || to == null) return;
            double[] got = null; double per = 12; foreach (var r in fx.G.ramps) if (r.Kind == "wall") { got = r.Got; per = r.Per; }
            foreach (int slot in to)
            {
                if (slot < 0 || slot >= 5) continue;
                fx.CardGlow(slot, 0.5f);
                int n = got != null && per > 0 ? Mathf.Clamp(Mathf.RoundToInt((float)(got[slot] / per)), 1, 3) : 1;
                for (int i = 0; i < n; i++) BandShot.Burst(FxLayer.Impact, HeroesFx.Card(slot) + new Vector2(0, -50 + 45 * i), "grove-bark-ridge", 0, 190 - 20 * i, 0.9f, 0, 1f);
            }
        }
    }

    /// <summary>
    /// kiln (Vessa, Kiln Pressure): nothing leaves her hand at the cast, she only lights up. Each blast throws a coal from the
    /// board to her, and the hit itself comes with the ramp's end, in her own hit art.
    /// </summary>
    public sealed class KilnPressure : AbilityFx
    {
        public override string Kind => "kiln";
        static readonly Color hot = new Color(1f, 0.55f, 0.2f);
        public override void Tick(CineShot s)
        {
            if (!s.impacted && s.At(0.62f, "release")) s.S.Shake(1, Vector2.up);
        }
        public override void Impact(CineShot s, GameEvent sp) { Heat(s.fx, s.slot, 1f); s.S.PostPulse(0.4f); AbilityNotes.Show(s, sp); }

        static void Heat(HeroesFx fx, int slot, float size)
        {
            if (fx == null || slot < 0 || slot >= 5) return;
            fx.CardGlow(slot, 0.6f);
            fx.FigureGlow(slot, hot, 0.8f, p => 0.8f * Ease.Bump(p, 0.25f), 1f, false, true, 1.3f);
            BandShot.Burst(FxLayer.Impact, HeroesFx.Card(slot), "ember-burst", 0, 230 * size, 0.5f);
        }
        internal static void Grow(HeroesFx fx, GameEvent e) => Heat(fx, e.Int("slot"), 0.8f + 0.2f * e.Int("n"));

        internal static void End(HeroesFx fx, GameEvent e)
        {
            var S = FxStage.I; if (S == null || fx == null) return;
            int slot = e.Int("slot"); if (slot < 0 || slot >= 5) return;
            var at = fx.BossCentre; var way = (at - HeroesFx.Card(slot)).normalized; float big = 1 + 0.15f * Mathf.Clamp(e.Int("n"), 0, 3);
            Heat(fx, slot, 1.2f);
            if (!HeroHits.Play(HeroHits.Looks.vessa, at, way, big)) BandShot.Burst(FxLayer.Impact, at, "ember-burst", 0, 520 * big, 0.6f);
            Fx.Emit(FxLayer.Impact, at, Fx.Embers(hot, Color.white));
            S.Shake(6, way); S.HitStop(3); S.PostPulse(0.8f);
        }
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
