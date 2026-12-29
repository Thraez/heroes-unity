using Heroes.Logic;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The one short line each first-batch ability shows when it fires, for the kinds the HUD's cast note
    /// (HeroesGame.CastNoteText) does not know yet: wash, temper, rekindle, Riptide without its heal, and the ramp round
    /// (surge, stoke, swell, bloom). The storyboard shows it through the HUD's own note line at its impact. The storyboard
    /// plays before the HUD hears the same event, so for a kind the HUD knows (nukex) the line is set a moment later to
    /// win. When the HUD learns these kinds, it can call <see cref="Text"/> and the storyboards can stop calling
    /// <see cref="Show"/>.
    /// </summary>
    public static class AbilityNotes
    {
        static string Col(int c) => Data.Cols[Mathf.Clamp(c, 0, 4)].Name;
        static string Pct(double share) => JsMath.Round(share * 100) + "%";

        /// <summary>
        /// The line for a special event, or null when this class has none for its kind. <paramref name="g"/>, when given,
        /// lets a heal share follow the rules' bond bonus and the halfheal contract.
        /// </summary>
        public static string Text(GameEvent e, SpDef sp = null, Game g = null)
        {
            if (e == null) return null;
            switch (e.Str("kind"))
            {
                case "surge":
                    {
                        int n = e.Int("n"), cap = e.Int("cap");
                        string name = sp != null && !string.IsNullOrEmpty(sp.Name) ? sp.Name : "Riptide";
                        return name + " building: " + n + (cap > 0 ? " of " + cap : n == 1 ? " gem" : " gems");
                    }
                case "stoke": { int m = e.Int("moves"); return "Burning " + m + (m == 1 ? " move" : " moves"); }
                case "swell":
                    {
                        if (sp == null) return "Team healed, more with every " + Col(e.Int("c")) + " gem";
                        double pow = sp.Pow;
                        int slot = e.Int("slot");
                        if (g != null && g.lab != null && g.lab.bonds && slot >= 0 && slot < g.team.Length && Rules.BondedWith(g, g.team[slot])) pow *= 1.1;
                        double share = sp.Rest + pow * e.Int("n");
                        if (g != null && g.con != null && g.con.Contains("halfheal")) share *= 0.5;
                        return "Healed " + Pct(share) + ", more with every " + Col(e.Int("c")) + " gem";
                    }
                case "banish": { int n = e.Ints("cells") != null ? e.Ints("cells").Count : 0; string col = Col(e.Int("from")); return (n == 0 ? "No " + col + " gems fall for " : n + " " + col + (n == 1 ? " gem" : " gems") + " shattered, none fall for ") + e.Int("swaps") + " swaps"; }
                case "riposte": { int n = e.Int("n"); return n > 0 ? "Gave back " + n + (n == 1 ? " block" : " blocks") : "Shield raised"; }
                case "bash": { int b = (int)e.Num("bash"); return b > 0 ? "Shield bash +" + b : "Shield raised"; }
                case "castnet":
                    {
                        int n = e.Int("n"); if (!e.Bool("sort")) return "Team healed, the net is out until your next move";
                        return n == 0 ? Col(e.Int("c")) + " gems sunk" : Col(e.Int("c")) + " gems sunk into " + n + (n == 1 ? " match" : " matches");
                    }
                case "hightide" when e.Int("heals") > 0:   // Lab 'tideheal'
                    { int m = e.Int("heals"); double more = sp != null ? sp.Rest * m : 0; if (g != null && g.con != null && g.con.Contains("halfheal")) more *= 0.5; return "The bottom row is on top: " + m + (m == 1 ? " match" : " matches") + (more > 0 ? ", healed " + Pct(more) + " more" : ""); }
                case "hightide": { int n = e.Int("n"), cols = e.Ints("cols") != null ? e.Ints("cols").Count : 0; return cols == 0 ? "Team healed, no column could turn" : n == 0 ? "The bottom row is on top" : "The bottom row is on top: " + n + (n == 1 ? " match" : " matches"); }
                case "doublestep": return "An extra swap in each of your next " + e.Int("moves") + " moves";
                case "gate": { int n = e.Int("n"), to = e.Int("to"); string gems = n + (n == 1 ? " gem" : " gems") + " broken"; return to >= 0 && g != null && to < g.team.Length ? gems + ": " + g.team[to].Name.Split(' ')[0] + " gets " + JsMath.Round(e.Num("sh")) + " shield" : gems; }
                case "wall": return "Matches shield the hero above them";
                case "blossom": return (sp != null && sp.Rest > 0 ? "Your next " : "The next ") + e.Int("n") + " threes bloom";
                case "fathom": { int n = e.Int("n"); return n > 0 ? n + (n == 1 ? " Tide gem" : " Tide gems") + " dragged down" : "The floor gives way"; }
                case "countdown": return "The count is on: " + e.Int("moves") + (e.Int("moves") == 1 ? " move" : " moves");
                case "kiln": return "Gathering heat for " + e.Int("moves") + (e.Int("moves") == 1 ? " move" : " moves");
                case "longshot": { int n = e.Int("n"); return n == 1 ? "Your next match grows by one" : "Your next " + n + " matches grow by one"; }
                case "reread":
                    {
                        if (!e.Has("of")) return "Nothing to repeat yet";
                        int of = e.Int("of"); string who = g != null && of >= 0 && of < g.team.Length ? g.team[of].Name.Split(' ')[0] : "an ally";
                        string what = (e.Bool("heals") ? ", heals" : "") + (e.Bool("shields") ? ", shields" : "");
                        return "Repeats " + who + what;
                    }
                case "sunspot": return "Middle gem lit for " + e.Int("moves") + " moves";
                case "bloom": return e.Has("from") && e.Has("to") ? Col(e.Int("from")) + " turns " + Col(e.Int("to")) : "No colour to turn";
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
            string line = Text(e, s.sp, s.G); if (string.IsNullOrEmpty(line)) return;
            var hg = s.fx.game; var col = HeroesPalette.Core(s.c); float secs = Tuning<HeroesGameHudTuning>.I.noteSeconds;
            if (late && s.S != null) s.S.After(0.02f, () => { if (hg != null) hg.Note(line, col, secs); }, true);
            else hg.Note(line, col, secs);
        }
    }
}
