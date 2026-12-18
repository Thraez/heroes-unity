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
            { "Riptide", "Hits #powx per #colour gem on the board#ripcap; the team heals #heal% per gem." },
            { "Rally", "Fills every other hero's charge by #pow%." },
            { "Bark Ward", "Gives every hero a shield worth #pow." },
            { "Overgrowth", "Turns the most common other colour into #colour gems." },
            { "Glare", "The boss waits #pow{ more move| more moves} before its next attack." },
            { "Quickstep", "#pow seconds of free swaps. The boss can't attack meanwhile." },
            { "Sunforge", "#pow seconds of free swaps, and matches hit 50% harder." },
            { "Bulwark", "Puts a shield worth #pow on this hero." },
            { "Shade Mark", "The boss takes 50% more damage for #pow{ move| moves}." },
            { "Eclipse", "One colour stops falling for #pow{ swap| swaps}." },
            { "Night Cut", "Hits harder the more health your team has lost, up to #powx more." },
            { "Stash", "Lifts a #colour gem into a slot. Drop it on any gem later as your move." },
        };

        // The two ability sets (AbilitySets) share names: "Undertow" heals in one and washes the board in the other. So the
        // kinds of the newer set have their own lines, and those are looked up before the names.
        static readonly Dictionary<string, string> byKind = new Dictionary<string, string>
        {
            { "feed", "Turns up to #pow gems of the most common colour into your strongest ally's colour." },
            { "bloom", "Turns up to #pow gems of the most common colour into another hero's colour, picked at random." },
            { "surge", "Counts the #colour gems you match for #moves moves, then hits #powx for each (up to #cap)." },
            { "stoke", "Hits, then burns the boss for #powx more over #moves moves. Matching #colour makes it burn longer." },
            { "swell", "Heals the team #rest%, then #pow% more for each #colour gem you match for #moves moves." },
            { "shatter", "Shatters every gem of the most common colour." },
            { "banish", "Shatters every #colour gem, and #colour stops falling for #pow{ swap| swaps}." },
            { "wash", "Washes away the bottom #pow{ row| rows} of gems." },
            { "temper", "Turns up to #pow #colour gems into blasts." },
            { "rekindle", "Brings fallen heroes back at #pow% health and heals the rest #rest%. Spare healing becomes a shield." },
            { "castnet", "Heals the team #pow% and sinks every #colour gem to the bottom. Each match that makes heals #rest% more." },
            { "wall", "For #moves{ move| moves}, every gem you match shields the hero above it." },
            { "kiln", "Gathers for #moves{ move| moves}, then hits for #hitx, and #restx more for each blast that goes off (up to #cap)." },
            { "longshot", "Your next #pow{ match| matches} of three or four in a line each grow by one gem." },
            { "reread", "Repeats the damage, healing and shields of the last ability an ally used." },
        };
        const string NukexNoHeal = "Hits #powx for every #colour gem on the board#ripcap.";

        static string LineOf(SpDef sp)
        {
            if (sp.Kind != null && byKind.TryGetValue(sp.Kind, out var s)) return s;
            if (sp.Kind == "nukex" && sp.Heal <= 0) return NukexNoHeal;
            return sp.Name != null && abilities.TryGetValue(sp.Name, out s) ? s : null;
        }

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
            if (!string.IsNullOrWhiteSpace(own) && ownFor == h.Sp.Name) return Fill(own, h);
            string s = LineOf(h.Sp); if (s == null) return TeamPickScreen.AbilityText(h);
            return Fill(s, h) + (h.Passive == "guard" ? GuardLine : "");
        }

        static string Fill(string s, HeroDef h)
        {
            s = Data.Words(s, h.Sp);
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

        // ---- boss info ----

        /// <summary>The attacks of a boss in order. With boss board pieces on, one of them is a placed piece ("piece").</summary>
        public static List<string> Attacks(BossDef d, bool pieces)
        {
            var l = new List<string>(d.Pat ?? new string[0]);
            if (pieces && d.Pieces != null && d.Pieces.Length > 0 && d.PieceAt >= 0 && d.PieceAt < l.Count) l[d.PieceAt] = "piece";
            return l;
        }

        /// <summary>"strike" as "Strike".</summary>
        public static string KindName(string kind) => string.IsNullOrEmpty(kind) ? "" : char.ToUpperInvariant(kind[0]) + kind.Substring(1);

        static string Moves(double n) => Number(n) + (n == 1 ? " move" : " moves");
        // How long the boss waits. sooner: moves a contract takes off. In timed mode its clock ticks by itself.
        static string Wait(int turns, int sooner, bool timed) { int n = Math.Max(1, turns - sooner); return timed ? Number(n * Data.TickS) + " seconds" : Moves(n); }

        /// <summary>How often the boss attacks, then one line for each kind of attack it has. The veil is left to BoardLines.</summary>
        public static List<string> AttackLines(BossDef d, bool pieces, int sooner, bool timed)
        {
            string wait = Wait(d.Turns, sooner, timed); if (wait.StartsWith("1 ")) wait = wait.Substring(2);
            var l = new List<string> { "It attacks every " + wait + "." };
            var seen = new HashSet<string>();
            foreach (var kind in Attacks(d, pieces))
            {
                if (!seen.Add(kind)) continue;
                string s;
                switch (kind)
                {
                    case "strike": s = d.Rule == "topdmg" ? "lands on whoever dealt the most damage over the last 5 moves." : "hits one random hero."; break;
                    case "sweep": s = "hits the whole team."; break;
                    case "frost": s = "freezes " + Number(d.Ice) + " gems for " + Moves(d.Thaw) + " and nicks the whole team."; break;
                    case "slash": s = "hits one hero and freezes that hero's column for " + Moves(d.SlashThaw) + "."; break;
                    case "silence": s = "hits one hero, empties its charge and stops it charging for " + Moves(d.HushMoves) + "."; break;
                    case "drain": s = "takes " + Percent(d.DrainAll) + " of every hero's charge."; break;
                    case "piece": s = "puts one of its pieces on the board."; break;
                    default: continue;
                }
                l.Add("<b>" + KindName(kind) + "</b>: " + s);
            }
            return l;
        }

        /// <summary>When the mega comes, what it does and how to stop it. need: the damage that breaks it; 0 when no fight is on yet, then it is told as a share of the boss's health.</summary>
        public static string MegaLine(BossDef d, int need, int sooner, bool timed, bool counter = false, bool roots = false, bool spread = false)
        {
            var m = d.Mega; bool sweep = m.Kind == "sweep"; int marks = Data.MarkLong * Data.MarkWide;
            if (spread)
                return "Every " + Data.MegaEvery + "th attack. The first attack of every cycle lights <b>" + Number(Data.SpreadSeed) + " embers</b>, and every move the fire spreads to " + (Data.SpreadMoves == 1 ? "a gem" : Number(Data.SpreadMoves) + " gems") + " next to an ember, up to " + Number(Data.SpreadCap) + "; a spark shows where it goes next. A match next to an ember puts it out. "
                    + "When it lands after " + Wait(m.T, sooner, timed) + " of charging, each ember left takes <b>" + (int)JsMath.Round(100 * Data.SpreadHit) + "% of every hero's health</b>. With none left it fizzles and the swarm is dazed.";
            if (roots)
                return "Every " + Data.MegaEvery + "th attack. It raises its arm for " + Wait(m.T, sooner, timed) + " and grows <b>" + Number(Data.RootStart * Data.RootStart) + " roots</b> on the board, one more each move, up to " + Number(Data.RootMost) + ". A shoot shows where the next one goes: clear the root it comes from and it withers. "
                    + "Clear every root and the arm drops and the boss is dazed. Each root left costs its target <b>" + (int)JsMath.Round(100 * Data.CounterHit / Data.RootMost) + "% of full health</b>.";
            if (counter)
                return "Every " + Data.MegaEvery + "th attack. It charges for " + Wait(m.T, sooner, timed) + " and marks <b>" + Number(marks) + " squares</b> of the board. Clear the gem on each one and the mega is stopped and the boss dazed. "
                    + "Each square left costs " + (sweep ? "<b>every hero " : "<b>its target ") + (int)JsMath.Round(100 * (sweep ? Data.CounterSweep : Data.CounterHit) / marks) + "% of full health</b>.";
            string s = "Every " + Data.MegaEvery + "th attack. It charges for " + Wait(m.T, sooner, timed) + ", then lands on " + (sweep ? "the whole team" : "one hero") + " for <b>" + Number(m.Mul) + (sweep ? " sweeps" : " strikes") + " at once</b>";
            if (m.Ice > 0) s += " and freezes " + Number(m.Ice) + " gems";
            if (m.Hush) s += " and silences that hero";
            return s + ". Deal <b>" + (need > 0 ? Count(need) + " damage" : Percent(d.MegaBreak) + " of its health") + "</b> while it charges and it fizzles.";
        }

        /// <summary>How the daze meter fills and what a full one does.</summary>
        public static string DazeLine(BossDef d, bool elements)
        {
            return (elements ? Weak(d) + " hits and every ability fill it." : "Every ability fills it.") + " Full, the boss skips its next attack and takes <b>"
                + Percent(Data.BrkVuln - 1) + " more damage for " + Moves(Data.BrkMoves) + "</b>. A charging mega is cancelled.";
        }

        /// <summary>The veil has no painted icon of its own; the crossed-out bubble says "shut off" best.</summary>
        public const string VeilIcon = "silence";

        /// <summary>One thing a boss does to the board: its icon, name and line.</summary>
        public struct BoardLine { public string Icon, Name, Text; }

        /// <summary>
        /// The hero pieces of a team, for the Hero pieces switch: how they work, then one line per hero with a piece power, as
        /// "Vessa, Anvil: ...". Heroes without a power are left out; their piece is only a gem with a face.
        /// </summary>
        public static List<string> PieceLines(IEnumerable<string> heroes, System.Func<string, PiecePowerDef> powerOf = null, bool combos = false)
        {
            var l = new List<string> { "Each hero is also a gem on the board. Match it and another gem of that colour takes its place. Pieces side by side team up when one is cleared." };
            foreach (var name in heroes)
            {
                var p = powerOf != null ? powerOf(name) : Data.PiecePowerOf(name); if (p == null) continue;
                int cut = name.IndexOf(' ');
                l.Add((cut > 0 ? name.Substring(0, cut) : name) + ", " + p.Name + ": " + p.Text + (combos ? " Caught by a blast or prism, it also " + Rules.ComboText(p) + "." : ""));
            }
            return l;
        }

        /// <summary>
        /// The words of this boss's page that the page itself does not explain, one line each: what frozen means, what a strike
        /// is when the boss has none in its order, and what charge is. Only the words that this boss uses.
        /// </summary>
        public static List<BoardLine> Words(BossDef d, bool pieces)
        {
            var l = new List<BoardLine>(); var kinds = Attacks(d, pieces); bool mega = d.Mega != null;
            if (kinds.Contains("frost") || kinds.Contains("slash") || d.ChillThaw > 0 || (mega && d.Mega.Ice > 0))
                l.Add(new BoardLine { Icon = "frost", Name = "Frozen", Text = "You can't swap that gem. Matching it still works and breaks the ice." });
            if (!kinds.Contains("strike") && ((mega && d.Mega.Kind != "sweep") || pieces))
                l.Add(new BoardLine { Icon = "strike", Name = "Strike", Text = "The boss's normal hit on one hero." });
            if (kinds.Contains("silence") || kinds.Contains("drain") || (mega && d.Mega.Hush))
                l.Add(new BoardLine { Icon = "drain", Name = "Charge", Text = "Fills a hero's ability. You get it by matching gems of that hero's colour." });
            return l;
        }

        /// <summary>
        /// What the boss does to the board: its own board action first, then its pieces. pieces: boss board pieces are on.
        /// The chill and the veil happen either way; the roots and embers are pieces, so they need the switch.
        /// </summary>
        public static List<BoardLine> BoardLines(BossDef d, bool pieces)
        {
            var l = new List<BoardLine>();
            void Add(string icon, string name, string text) => l.Add(new BoardLine { Icon = icon, Name = name, Text = text });
            if (d.ChillThaw > 0) Add("frost", "Chill", "On every move it doesn't attack, one gem freezes for " + Moves(d.ChillThaw) + ".");
            if (d.VeilSwaps > 0 && Does(d, "veil")) Add(VeilIcon, "Veil", "The colour of the hero with the fullest charge stops falling for " + Number(d.VeilSwaps) + (d.VeilSwaps == 1 ? " swap." : " swaps."));
            if (!pieces) return l;
            if (d.RootShells > 0) Add("slash", "Roots", "Its strikes and slashes grow " + (d.RootShells == 1 ? "a shell" : Number(d.RootShells) + " shells") + " in the struck hero's column.");
            if (d.Embers > 0) Add("ember", "Embers", "Each sweep lights " + Number(d.Embers) + (d.Embers == 1 ? " gem" : " gems") + ". Match next to one within " + Moves(Data.EmberFuse) + ", or the hero in its column takes a " + Number(d.EmberBurn) + "x strike.");
            if (d.Pieces != null) foreach (var p in d.Pieces) Add(p, PieceName(p, d), PieceLine(p, d));
            return l;
        }

        /// <summary>A whole number with thousands separators, the same in every language setting: 1851 is "1,851".</summary>
        public static string Count(double v) => Math.Round(v, MidpointRounding.AwayFromZero).ToString("#,0", CultureInfo.InvariantCulture);

        static string Number(double v) => v.ToString("#,0.##", CultureInfo.InvariantCulture);
        static string Percent(double v) => (v * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";
    }
}
