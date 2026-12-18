using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>The flipbook sheets of the bosses' attacks and deaths. They add to what was there, so a missing sheet only
    /// means the older picture plays alone. Numbers: <see cref="BossSheetsTuning"/>.</summary>
    static class BossSheets
    {
        static BossSheetsTuning K => Tuning<BossSheetsTuning>.I;

        static FxItem Play(string sheet, Vector2 at, Vector3 look, Color? tint = null, float turn = 0, float delay = 0, float scale = 1) =>
            Fx.Flip(FxLayer.Impact, sheet, at, look.x * scale, look.y * (CutsceneDirector.FastMode ? K.fast : 1), tint, turn, look.z, delay, true);

        public static void Death(BossView v, Vector2 at)
        {
            string own = Own(v); Play(own, at, K.death, own == "flip-finisher" ? v.pal.accent : (Color?)null, 0, K.deathDelay);
        }

        /// <summary>The shell over the boss cracks and bursts in its accent (flip-counter-break). Without that sheet, the boss's own burst.</summary>
        public static void MegaBreak(BossView v, Vector2 at)
        {
            if (FxArt.Usable("flip-counter-break")) { Play("flip-counter-break", at, K.counterBreak, v.pal.accent); return; }
            string own = Own(v); Play(own, at, K.megaBreak, own == "flip-finisher" ? v.pal.accent : (Color?)null);
        }

        /// <summary>Ice and roots burst out of the two bosses made of them. The finisher is fire, so it is for the other two.</summary>
        static string Own(BossView v) => v is Bosses.RimeWarden ? "flip-frost-burst" : v is Bosses.Colossus ? "flip-root-burst" : "flip-finisher";

        /// <summary>Colossus: roots out of the ledge at the feet of the hero it hits.</summary>
        public static FxItem Roots(Vector2 feet, bool mega)
        {
            float scale = mega ? K.rootsMega : 1;
            return Play("flip-root-burst", feet + new Vector2(0, K.roots.x * scale * K.rootsLift), K.roots, scale: scale);
        }

        public static FxItem FrostMega(Vector2 at) => Play("flip-frost-burst", at, K.frostMega);
        /// <summary>Rime Warden: the blade's arc behind the hero, along the cut.</summary>
        public static FxItem Slash(Vector2 at) => Play("flip-slash-arc", at, K.slash, K.slashTint, K.slashTurn, K.afterImpact);
        /// <summary>Veil Tyrant: the bolt that comes down with the verdict.</summary>
        public static FxItem Bolt(Vector2 feet) => Play("flip-lightning-strike", feet + new Vector2(0, K.bolt.x / Mathf.Max(0.1f, FxArt.Aspect("flip-lightning-strike")) * K.boltLift), K.bolt, K.boltTint, 0, K.afterImpact);
        /// <summary>Cinder Swarm: one big burst in the middle of the row as the fire lands.</summary>
        public static FxItem Wildfire(Color col) => Play("flip-finisher", HeroesFx.CardFeet(2) + new Vector2(0, K.wildfireLift), K.wildfire, col);
    }
}
