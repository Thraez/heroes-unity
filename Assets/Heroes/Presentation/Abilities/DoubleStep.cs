using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// doublestep (Sola Brightstep, Double Step). Wind-up: she dances in the band (SolaBand) and coils in the row.
    /// Release (0.62): a copy of her in sunlight leaps out of her at the boss, gold and coral ribbons behind it.
    /// Impact (0.9): two ribbons of light open round the boss with her two crossing sweeps. The copy leaps back
    /// and lands behind her, ready: from then on <see cref="SolaTwin"/> shows whether the next swap is free.
    /// The ramp event "step" with ready false is the free swap itself: the copy goes down to the two gems and into her.
    /// Reduced motion: a line of light brightens from her to the boss, the burst holds its fullest frame, and the copy fades in.
    /// </summary>
    public sealed class DoubleStep : AbilityFx
    {
        public override string Kind => "doublestep";

        public override void Tick(CineShot s)
        {
            if (!s.impacted && s.At(0.62f, "release"))
            {
                var u = Tuning<DoubleStepTuning>.I;
                SolaTwin.Leap(s);   // Reduced motion: only makes the copy, which fades in once the free swap is open
                if (s.Calm) KindsBKit.PathLine(s, s.Launch, s.Boss, u.trailGold, 0.62f, 0.88f, 40);
                else
                {
                    s.Own(ElementFx.Flash(FxLayer.Impact, s.Launch, 220, 0.3f));
                    var g = HeroBand.Recipe(Tuning<FrenzyTuning>.I.headTrail);
                    s.Trail(FxLayer.Impact, () => Vector2.Lerp(s.Card, s.Boss, Ease.InQuad(s.Win(0.62f, 0.9f))), g, 0.88f);
                }
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<DoubleStepTuning>.I; var way = s.Boss - s.Card; way = way.sqrMagnitude < 1 ? Vector2.up : way.normalized;
            s.S.Shake(2, way); s.S.HitStop(1); s.S.PostPulse(0.4f);
            SolaTwin.Twirl(FxLayer.Impact, s.Boss + new Vector2(0, -70), u.burst);
            HeroHits.Struck(s, HeroHits.Looks.sola, s.Boss, way, "fx-contact-arc", 3, Tuning<FrenzyTuning>.I.contactBack, u.trailGold, Tuning<FrenzyTuning>.I.contact);
            s.fx.CardGlow(s.slot, 0.6f); AbilityNotes.Show(s, sp);
        }

        /// <summary>The ramp's "step": the free swap was used (ready false), or the next one is open.</summary>
        internal static void Step(HeroesFx fx, GameEvent e)
        {
            int slot = e.Int("slot"); if (fx == null || slot < 0 || slot >= 5) return;
            if (e.Bool("ready")) { SolaTwin.Ready(fx, slot); return; }
            var r = fx.G != null ? fx.G.res : null; SolaTwin.Use(fx, slot, r != null ? r.A : -1, r != null ? r.B : -1);
        }
    }
}
