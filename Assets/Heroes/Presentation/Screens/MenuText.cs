using System;
using System.Collections.Generic;
using System.Globalization;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// The short sentences the menus show: what an ability does, what makes a boss hard, what a board piece does. Words live
    /// here or on the assets; numbers always come from the rules data when the sentence is made, so a tuned number is never
    /// wrong on screen.
    /// </summary>
    public static class MenuText
    {
        // By ability name, because heroes trade abilities. #hit, #pow: the number. #pow%, #rest%, #heal%: as a percent.
        // #colour: the gem colour of the hero that has the ability.
        static readonly Dictionary<string, string> abilities = new Dictionary<string, string>
        {
            { "Kindle", "Hits, then burns the boss for #powx more over your next 4 moves." },
            { "Kiln Burst", "One huge hit, and nothing else." },
            { "Rekindle", "Brings fallen heroes back at #pow% health and heals the rest #rest%." },
            { "Siphon", "A heavy hit, and every hero heals #pow% of its damage." },
            { "Undertow", "Heals the team #pow% for every #colour gem on the board." },
            { "Riptide", "Hits #powx per #colour gem on the board; the team heals #heal% per gem." },
            { "Rally", "Fills every other hero's charge by #pow%." },
            { "Bark Ward", "Gives every hero a shield worth #pow." },
            { "Overgrowth", "Turns the most common other colour into #colour gems." },
            { "Glare", "The boss waits #pow more moves before its next attack." },
            { "Quickstep", "#pow seconds of free swaps. The boss can't attack meanwhile." },
            { "Sunforge", "#pow seconds of free swaps, and matches hit 50% harder." },
            { "Bulwark", "Puts a shield worth #pow on this hero." },
            { "Shade Mark", "The boss takes 50% more damage for #pow moves." },
            { "Eclipse", "One colour stops falling for #pow swaps." },
            { "Night Cut", "Hits harder the more health your team has lost, up to #powx more." },
            { "Stash", "Lifts a #colour gem into a slot. Drop it on any gem later as your move." },
        };

        // The guard passive belongs to the hero, not to the ability, so it is said for whoever has it.
        const string GuardLine = " Takes strikes aimed at a neighbour, at half damage.";

        /// <summary>One plain sentence on what this hero's ability does, numbers filled in. Pass a levelled hero to see levelled numbers.</summary>
        public static string Ability(HeroDef h)
        {
            var a = h != null && HeroesCatalog.I != null ? HeroesCatalog.I.Hero(h.Name) : null;
            return Ability(h, a != null ? a.abilityLine : null, a != null ? a.abilityLineFor : null);
        }

        /// <summary>
        /// The same with the asset's sentence given. It is used only when it was written for the ability the hero has now;
        /// else the table above; else the longer rules text.
        /// </summary>
        public static string Ability(HeroDef h, string own, string ownFor)
        {
            if (h == null || h.Sp == null) return "";
            string s;
            if (!string.IsNullOrWhiteSpace(own) && ownFor == h.Sp.Name) return Fill(own, h);
            if (h.Sp.Name == null || !abilities.TryGetValue(h.Sp.Name, out s)) return TeamPickScreen.AbilityText(h);
            return Fill(s, h) + (h.Passive == "guard" ? GuardLine : "");
        }

        static string Fill(string s, HeroDef h)
        {
            var sp = h.Sp;
            // the percent forms go first: "#pow" is the start of "#pow%"
            s = s.Replace("#hit%", Percent(sp.Hit)).Replace("#pow%", Percent(sp.Pow)).Replace("#rest%", Percent(sp.Rest)).Replace("#heal%", Percent(sp.Heal));
            s = s.Replace("#hit", Number(sp.Hit)).Replace("#pow", Number(sp.Pow)).Replace("#rest", Number(sp.Rest)).Replace("#heal", Number(sp.Heal));
            return s.Contains("#colour") ? s.Replace("#colour", ColourOf(h)) : s;
        }

        static string ColourOf(HeroDef h)
        {
            for (int c = 0; c < Data.Heroes.Length; c++) foreach (var x in Data.Heroes[c]) if (x.Name == h.Name) return Data.Cols[c].Name;
            return "own";
        }

        sealed class HardLine { public string Text; public Func<BossDef, bool> True; }

        // Each line is shown only while the boss still does what it says; a boss that changed falls back to its rules line.
        static readonly Dictionary<string, HardLine> hard = new Dictionary<string, HardLine>
        {
            { "The Hollow Colossus", new HardLine { Text = "Attacks every #turns moves. Its big strikes land on whoever hurt it most.", True = d => d.Rule == "topdmg" && Does(d, "strike") } },
            { "The Rime Warden", new HardLine { Text = "Freezes gems and whole columns so you can't swap them.", True = d => Does(d, "frost") && Does(d, "slash") } },
            { "The Veil Tyrant", new HardLine { Text = "Silences a hero and drains #drainall% of every charge bar.", True = d => Does(d, "silence") && Does(d, "drain") && d.DrainAll > 0 } },
            { "The Cinder Swarm", new HardLine { Text = "Attacks every #turns moves. Its mega hits the whole team at once.", True = d => d.Mega != null && d.Mega.Kind == "sweep" } },
        };

        static bool Does(BossDef d, string kind) => d.Pat != null && Array.IndexOf(d.Pat, kind) >= 0;

        /// <summary>What makes a boss hard, one sentence, numbers from the rules data.</summary>
        public static string BossHard(BossDef d)
        {
            var a = d != null && HeroesCatalog.I != null ? HeroesCatalog.I.Boss(d.Name) : null;
            return BossHard(d, a != null ? a.hard : null);
        }

        /// <summary>The same with the asset's sentence given; empty means the game's own.</summary>
        public static string BossHard(BossDef d, string own)
        {
            if (d == null) return "";
            string s = own;
            if (string.IsNullOrWhiteSpace(s)) s = d.Name != null && hard.TryGetValue(d.Name, out var h) && h.True(d) ? h.Text : d.Line ?? "";
            if (d.Turns == 1) s = s.Replace("every #turns moves", "every move");
            return s.Replace("#turns", Number(d.Turns)).Replace("#ice", Number(d.Ice)).Replace("#thaw", Number(d.Thaw)).Replace("#hush", Number(d.HushMoves))
                .Replace("#drainall%", Percent(d.DrainAll)).Replace("#drain%", Percent(d.Drain));
        }

        /// <summary>The colour that hits this boss for x1.5 ("Ember"). Only true with Elements on.</summary>
        public static string Weak(BossDef d) => ColoursAt(d, 1.5);
        /// <summary>The colour this boss shrugs off, x0.75, or empty: the Sun boss has none. Only true with Elements on.</summary>
        public static string Resists(BossDef d) => ColoursAt(d, 0.75);

        static string ColoursAt(BossDef d, double mul)
        {
            var l = new List<string>(); for (int c = 0; c < Data.Cols.Length; c++) if (Data.ElMul(c, d.El) == mul) l.Add(Data.Cols[c].Name);
            return string.Join(" and ", l);
        }

        /// <summary>The name of a boss board piece: "Spike", "Shell", "Eye", "Lock".</summary>
        public static string PieceName(string kind, BossDef d) => HeroesGame.PieceTrait(kind, d).Key;

        /// <summary>What a boss board piece does, one line. The fight screen's trait box has the same words, so this only adds the full stop.</summary>
        public static string PieceLine(string kind, BossDef d)
        {
            string s = HeroesGame.PieceTrait(kind, d).Value ?? "";
            return s.Length == 0 || s.EndsWith(".") ? s : s + ".";
        }

        /// <summary>A whole number with thousands separators, the same in every language setting: 1851 is "1,851".</summary>
        public static string Count(double v) => Math.Round(v, MidpointRounding.AwayFromZero).ToString("#,0", CultureInfo.InvariantCulture);

        static string Number(double v) => v.ToString("#,0.##", CultureInfo.InvariantCulture);
        static string Percent(double v) => (v * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";
    }
}
