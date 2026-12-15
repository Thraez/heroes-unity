using Heroes.Logic;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The one short line each first-batch ability shows when it fires, for the kinds the HUD's cast note
    /// (HeroesGame.CastNoteText) does not know yet: wash, temper, rekindle, and Riptide without its heal. The storyboard
    /// shows it through the HUD's own note line at its impact. The storyboard plays before the HUD hears the same event,
    /// so for a kind the HUD knows (nukex) the line is set a moment later to win. When the HUD learns these kinds, it can
    /// call <see cref="Text"/> and the storyboards can stop calling <see cref="Show"/>.
    /// </summary>
    public static class AbilityNotes
    {
        static string Col(int c) => Data.Cols[Mathf.Clamp(c, 0, 4)].Name;

        /// <summary>The line for a special event, or null when this class has none for its kind.</summary>
        public static string Text(GameEvent e, SpDef sp = null)
        {
            if (e == null) return null;
            switch (e.Str("kind"))
            {
                case "wash": { int r = e.Int("rows"); return r == 1 ? "Bottom row washed away" : "Bottom " + r + " rows washed away"; }
                case "temper": { int n = e.Ints("cells") != null ? e.Ints("cells").Count : 0; return n == 0 ? "No Sun gems to forge" : n == 1 ? "1 blast forged" : n + " blasts forged"; }
                case "rekindle":
                    {
                        int n = e.Ints("banked") != null ? e.Ints("banked").Count : 0;
                        return n == 0 ? "Team rekindled" : "Team rekindled, " + n + (n == 1 ? " shield" : " shields");
                    }
                case "nukex":
                    if (sp != null && sp.Heal <= 0) { int n = e.Int("n"); return n + " " + Col(e.Int("c")) + (n == 1 ? " gem" : " gems"); }
                    return null;
                default: return null;
            }
        }

        /// <summary>Shows the line for this cast on the HUD's note line in the caster's colour. Does nothing without a HUD.</summary>
        public static void Show(CineShot s, GameEvent e, bool late = false)
        {
            if (s == null || s.preview || s.fx == null || s.fx.game == null) return;
            string line = Text(e, s.sp); if (string.IsNullOrEmpty(line)) return;
            var hg = s.fx.game; var col = HeroesPalette.Core(s.c); float secs = Tuning<HeroesGameHudTuning>.I.noteSeconds;
            if (late && s.S != null) s.S.After(0.02f, () => { if (hg != null) hg.Note(line, col, secs); }, true);
            else hg.Note(line, col, secs);
        }
    }
}
