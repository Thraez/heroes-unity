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
            { "Kiln Burst", "One big hit for #hitx attack." },
            { "Rekindle", "Brings fallen heroes back at #pow% health and heals the rest #rest%." },
            { "Siphon", "A heavy hit, and every hero heals #pow% of its damage." },
            { "Undertow", "Heals the team #pow% for every #colour gem on the board." },
            { "Riptide", "Hits #powx per #colour gem on the board#ripcap; the team heals #heal% per gem." },
            { "Rally", "Adds #pow% of a full bar to every other standing hero." },
            { "Bark Ward", "Gives every standing hero a #pow point shield." },
            { "Overgrowth", "Turns the most common other colour into #colour gems. Hero pieces keep their colour." },
            { "Glare", "The boss waits #pow{ more move| more moves} before its next attack." },
            { "Quickstep", "For #pow seconds the boss can't attack. Swaps still count for score." },
            { "Sunforge", "For #pow seconds the boss can't attack, and gem hits deal 50% more. Swaps still count for score." },
            { "Bulwark", "Puts a shield worth #pow on this hero." },
            { "Shade Mark", "The boss takes 50% more damage for #pow{ move| moves}." },
            { "Eclipse", "For #pow{ swap| swaps}, no new gems fall of a fallen ally's colour, or else of the lowest-rarity ally's." },
            { "Night Cut", "Hits harder the more health your team has lost, up to #powx more." },
            { "Stash", "Saves a plain #colour gem. Later, drop it on a plain gem; that costs a move." },
        };

        // The two ability sets (AbilitySets) share names: "Undertow" heals in one and washes the board in the other. So the
        // kinds of the newer set have their own lines, and those are looked up before the names.
        static readonly Dictionary<string, string> byKind = new Dictionary<string, string>
        {
            { "feed", "Turns up to #pow gems of the most common other colour into the colour of the standing ally with the highest attack." },
            { "bloom", "Turns up to #pow gems of the most common colour into another standing hero's colour, picked at random." },
            { "surge", "Counts #colour gems you match on the move that filled the bar and your next #moves, then hits #powx for each, up to #cap gems." },
            { "stoke", "Hits, then burns the boss for #powx more over #moves moves. Every #rest #colour gems you match add a move, up to #cap more." },
            { "swell", "Heals the team #rest%, then standing heroes #pow% more for each #colour gem you match on the move that filled the bar and your next #moves, up to #cap gems." },
            { "shatter", "Breaks every gem of the most common colour, except gems in shells." },
            { "banish", "Breaks every #colour gem not in a shell, and no new #colour gems fall for #pow{ swap| swaps}." },
            { "wash", "Clears the bottom #pow{ row| rows} of gems, except gems in shells." },
            { "temper", "Turns up to #pow random plain #colour gems into blasts." },
            { "rekindle", "Brings fallen heroes back at #pow% health and heals the rest #rest%. Half of any unused healing becomes a shield." },
            { "castnet", "Heals the team #pow% and sinks the #colour gems that can move to the bottom of their columns. Each match a sunk gem makes right away heals #rest% more." },
            { "hightide", "Heals standing heroes #pow% and moves the bottom row to the top. A column with a frozen gem, a shell or a lock stays still." },
            { "doublestep", "For your next #moves moves you get an extra swap first. It needs a match and costs no move." },
            { "wall", "For the rest of this move and your next #moves, every gem you match gives the hero above it #pow shield, up to #cap per move." },
            { "gate", "Breaks the column his gem stands in. The hero above gets #pow shield for each gem." },
            { "kiln", "After #moves{ move| moves}, hits for #hitx plus #restx for each blast that goes off meanwhile, up to #cap blasts. Fires early if that would finish the boss." },
            { "fathom", "Hits for #hitx, plus #restx for each Tide gem in the bottom #pow rows, then breaks those rows." },
            { "blossom", "Hits for #hitx. Your next #pow{ match| matches} of three each leave a blast." },
            { "countdown", "Marks the boss for #moves{ move| moves}, then the hardest hit it took meanwhile lands again, between #hitx and #capx. Goes off early if that would finish the boss." },
            { "riposte", "Hits harder for each attack he blocked since his last cast, up to #cap, then puts a #pow shield on himself." },
            { "longshot", "Your next #pow{ line| lines} of three or four made by your swap each grow by one gem, if a plain gem sits at an end." },
            { "reread", "Copies the damage, healing and shields of the last ability an ally used. Hits for at least #hitx." },
        };
        const string NetNoMore = "Heals the team #pow% and sinks the #colour gems that can move to the bottom of their columns.";
        const string TideMore = "Heals standing heroes #pow% and moves the bottom row to the top. Each match that makes right away heals #rest% more. A column with a frozen gem, a shell or a lock stays still.";
        const string CountSwap = "Marks the boss for #moves{ move| moves}, then a third of your best swap lands again, chain and combo bonus included, between #hitx and #capx. Goes off early if that would finish the boss.";
        const string BloomOwn = "Hits for #hitx. The next #pow{ match| matches} of three your own swaps make each leave a blast.";
        const string NukexNoHeal = "Hits #powx for every #colour gem on the board#ripcap.";

        static string LineOf(SpDef sp)
        {
            if (sp.Kind == "castnet" && sp.Rest <= 0) return NetNoMore;   // Lab 'tideheal' moves the healing for each match to High Tide
            if (sp.Kind == "hightide" && sp.Rest > 0) return TideMore;
            if (sp.Kind == "countdown" && sp.Pow > 0) return CountSwap;   // Lab 'countswap'
            if (sp.Kind == "blossom" && sp.Rest > 0) return BloomOwn;   // Lab 'bloomown'
            if (sp.Kind != null && byKind.TryGetValue(sp.Kind, out var s)) return s;
            if (sp.Kind == "nukex" && sp.Heal <= 0) return NukexNoHeal;
            return sp.Name != null && abilities.TryGetValue(sp.Name, out s) ? s : null;
        }

        // The guard passive belongs to the hero, not to the ability, so it is said for whoever has it.
        const string GuardLine = " Above 30% health, takes strikes aimed at a hero beside him, at half damage.";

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
            { "The Veil Tyrant", new HardLine { Text = "Silences a hero and drains #drainall% of each standing hero's charge.", True = d => Does(d, "silence") && Does(d, "drain") && d.DrainAll > 0 } },
            { "The Last Folio", new HardLine { Text = "Its pages take your heroes' names. Swap the right gem onto each page.", True = d => d.Pages > 0 } },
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

        /// <summary>
        /// The boss's trait lines with their numbers filled in from the rules data, so a tuned boss is never misdescribed.
        /// The mega line is left out when Boss counter or Colossus roots change how the mega is stopped (the mega section
        /// says that instead). sooner: moves a contract takes off the waits.
        /// </summary>
        public static List<string> Traits(BossDef d, int sooner = 0, bool counter = false, bool roots = false, bool pieces = true)
        {
            var l = new List<string>(); if (d == null || d.Traits == null) return l;
            var m = d.Mega;
            foreach (var t in d.Traits)
            {
                if (string.IsNullOrWhiteSpace(t)) continue;
                if (t.Contains("#megabreak") && (counter || roots)) continue;
                if (!pieces && t.Contains("with Boss pieces on")) continue;
                string s = t.Replace("#turns", Number(Math.Max(1, d.Turns - sooner))).Replace("#first", Number(Math.Max(1, d.First - sooner)))
                    .Replace("#window", Number(Rules.HistLen)).Replace("#slashthaw", Number(d.SlashThaw)).Replace("#nth", Number(Data.MegaEvery) + "th")
                    .Replace("#megat", Number(m != null ? m.T : 0)).Replace("#megamul", Number(m != null ? m.Mul : 0)).Replace("#megaice", Number(m != null ? m.Ice : 0))
                    .Replace("#megabreak%", Percent(d.MegaBreak)).Replace("#shellhits", Number(Data.ShellHits)).Replace("#shellcharge", Number(Data.ShellCharge))
                    .Replace("#ice", Number(d.Ice)).Replace("#thaw", Number(d.Thaw)).Replace("#chill", Number(d.ChillThaw)).Replace("#hush", Number(d.HushMoves))
                    .Replace("#drainall%", Percent(d.DrainAll)).Replace("#veil", Number(d.VeilSwaps)).Replace("#embers", Number(d.Embers)).Replace("#emberfuse", Number(Data.EmberFuse));
                s = s.Replace("every 1 moves", "every move").Replace(" 1 moves", " 1 move").Replace(" 1 swaps", " 1 swap").Replace(" 1 times", " once");
                l.Add(s);
            }
            return l;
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
                    case "strike": s = d.Rule == "topdmg" ? "lands on the hero who dealt the most damage in the last " + Number(Rules.HistLen) + " moves." : "hits one random hero."; break;
                    case "sweep": s = "hits the whole team."; break;
                    case "frost": s = "freezes up to " + Number(d.Ice) + " gems for " + Moves(d.Thaw) + " and nicks the whole team."; break;
                    case "slash": s = "hits one hero and freezes that hero's column for " + Moves(d.SlashThaw) + "."; break;
                    case "silence": s = "hits one hero, empties their bar and stops it filling for " + Moves(d.HushMoves) + "."; break;
                    case "drain": s = "takes " + Percent(d.DrainAll) + " of each standing hero's charge."; break;
                    case "piece": s = "puts one of its pieces on the board."; break;
                    default: continue;
                }
                l.Add("<b>" + KindName(kind) + "</b>: " + s);
            }
            return l;
        }

        /// <summary>When the mega comes, what it does and how to stop it. need: the damage that breaks it; 0 when no fight is on yet, then it is told as a share of the boss's health.</summary>
        public static string MegaLine(BossDef d, int need, int sooner, bool timed, bool counter = false, bool roots = false, bool spread = false, bool wall = false, bool lure = false, bool curtain = false, bool names = false)
        {
            var m = d.Mega; bool sweep = m.Kind == "sweep"; int marks = Data.MarkLong * Data.MarkWide;
            if (names)
                return "Every " + Data.MegaEvery + "th attack. It charges for " + Wait(Data.NameMoves, sooner, timed) + " and lays <b>" + Number(d.Pages) + " torn pages</b> on the board, each in the colour of one of your heroes. Swap a gem of that colour onto its page, with or without a match: the page folds up and takes the gem with it. A gem that falls onto a page doesn't count. "
                    + "With every page gone the mega is stopped and the boss dazed. Each hero whose page is still open when it lands loses <b>" + Percent(Data.NameHit) + " of full health</b> and is silenced.";
            if (curtain)
                return "Every " + Data.MegaEvery + "th attack. He hides for " + Wait(m.T, sooner, timed) + ", and two <b>dark curtains</b> fall over two columns with up to " + Number(Data.CurtainMost) + " of your hero pieces behind them. Swap a hero sideways out of the curtain, with or without a match, and that hero is out and gets <b>" + Percent(Data.CurtainCharge) + " of a full bar</b>. Matching a hero in the dark doesn't free them. "
                    + "Bring everyone out and the mega is stopped and the boss dazed. Each hero still in the dark when it lands loses <b>" + Percent(Data.CurtainHit) + " of full health</b> and is silenced. With no hero he can hide he strikes one hero as hard as <b>" + Number(m.Mul) + " strikes</b> instead, and enough damage stops that.";
            if (spread)
                return "Every " + Data.MegaEvery + "th attack. The first attack of every cycle lights <b>" + Number(Data.SpreadSeed) + " embers</b>, and every move the fire spreads to " + (Data.SpreadMoves == 1 ? "a gem" : Number(Data.SpreadMoves) + " gems") + " next to an ember, up to " + Number(Data.SpreadCap) + "; a spark shows where it goes next. A match next to an ember puts it out. "
                    + "When it lands after " + Wait(m.T, sooner, timed) + " of charging, each ember left takes <b>" + (int)JsMath.Round(100 * Data.SpreadHit) + "% of every hero's health</b>. With none left it fizzles and the swarm is dazed.";
            if (lure)
                return "Every " + Data.MegaEvery + "th attack. It charges for " + Wait(m.T, sooner, timed) + ". The swarm flies over the board and one square holds water. After every swap it flies <b>one square toward the gems you swapped</b>, slanting too, and leaves fire on the square it was over. "
                    + "Lead it into the water and it drowns: every fire goes out, the mega is stopped and the boss dazed. If it still flies when Wildfire lands, each hero over a column with fire loses <b>" + (int)JsMath.Round(100 * Data.FireHit) + "% of full health</b>.";
            if (wall)
                return "Every " + Data.MegaEvery + "th attack. It charges for " + Wait(m.T, sooner, timed) + " and raises an <b>ice wall</b> between two rows or two columns. Swap two gems across the ice and every link of that chain breaks one of its <b>" + Number(Data.WallLayers) + " layers</b>, even the links an ability adds. A chain from any other swap leaves it whole. "
                    + "Break the last layer and the mega is stopped and the boss dazed. Each layer left when it lands costs its target <b>" + (int)JsMath.Round(100 * Data.CounterHit / Data.WallLayers) + "% of full health</b>.";
            if (roots)
                return "Every " + Data.MegaEvery + "th attack. It raises its arm for " + Wait(m.T, sooner, timed) + " and grows <b>" + Number(Data.RootStart * Data.RootStart) + " roots</b> on the board, one more each move, up to " + Number(Data.RootMost) + ". A shoot shows where the next one goes: clear the root it comes from and it withers. "
                    + "Clear every root and the arm drops and the boss is dazed. Each root left costs its target <b>" + (int)JsMath.Round(100 * Data.CounterHit / Data.RootMost) + "% of full health</b>.";
            if (counter)
                return "Every " + Data.MegaEvery + "th attack. It charges for " + Wait(m.T, sooner, timed) + " and marks <b>" + Number(marks) + " squares</b> of the board. Clear the gem on each one and the mega is stopped and the boss dazed. "
                    + "Each square left costs " + (sweep ? "<b>every hero " : "<b>its target ") + (int)JsMath.Round(100 * (sweep ? Data.CounterSweep : Data.CounterHit) / marks) + "% of full health</b>.";
            string s = "Every " + Data.MegaEvery + "th attack. It charges for " + Wait(m.T, sooner, timed) + ", then lands on " + (sweep ? "the whole team" : "one hero") + " for <b>" + Number(m.Mul) + (sweep ? " sweeps" : " strikes") + " at once</b>";
            if (m.Ice > 0) s += " and freezes " + Number(m.Ice) + " gems";
            if (m.Hush) s += " and silences that hero";
            return s + ". Deal <b>" + (need > 0 ? Count(need) + " damage" : Percent(d.MegaBreak) + " of its health") + "</b> while it charges to stop it.";
        }

        /// <summary>How the daze meter fills and what a full one does.</summary>
        public static string DazeLine(BossDef d, bool elements, bool wall = false, bool lure = false, bool curtain = false, bool names = false)
        {
            return (elements ? Weak(d) + " hits and every ability fill it." : "Every ability fills it.") + " When it is full, the boss's next attack is delayed and it takes <b>"
                + Percent(Data.BrkVuln - 1) + " more damage for " + Moves(Data.BrkMoves) + "</b>. " + (names ? "It holds a charging mega back, but only giving back every page stops it." : lure ? "It holds a charging mega back, but only the water stops the swarm." : curtain ? "It holds a charging mega back, but only bringing every hero out of the dark stops it." : wall ? "It holds a charging mega back, but only breaking the ice wall stops it." : "A charging mega stops, unless marks or roots are left to clear.");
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
            var l = new List<string> { "Each hero is also a gem on the board. Match it and another gem of that colour takes its place. Clearing a hero piece next to another gives both extra charge." };
            foreach (var name in heroes)
            {
                var p = powerOf != null ? powerOf(name) : Data.PiecePowerOf(name); if (p == null) continue;
                int cut = name.IndexOf(' ');
                l.Add((cut > 0 ? name.Substring(0, cut) : name) + ", " + p.Name + ": " + p.Text + (combos && Rules.ComboText(p).Length > 0 ? " Caught by a blast or prism, it " + Rules.ComboText(p) + "." : ""));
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
        public static List<BoardLine> BoardLines(BossDef d, bool pieces, bool wall = false)
        {
            var l = new List<BoardLine>();
            void Add(string icon, string name, string text) => l.Add(new BoardLine { Icon = icon, Name = name, Text = text });
            if (d.ChillThaw > 0) Add("frost", "Chill", "On a move it doesn't attack, it can freeze one gem for " + Moves(d.ChillThaw) + "." + (wall ? " Not while its ice wall stands, nor on the move you break it." : ""));
            if (d.VeilSwaps > 0 && Does(d, "veil")) Add(VeilIcon, "Veil", "No new gems fall of the colour of the hero with the fullest bar, for " + Number(d.VeilSwaps) + (d.VeilSwaps == 1 ? " swap." : " swaps."));
            if (!pieces) return l;
            if (d.RootShells > 0) Add("slash", "Roots", "Its strikes and slams can grow " + (d.RootShells == 1 ? "a shell" : Number(d.RootShells) + " shells") + " in the struck hero's column.");
            if (d.Embers > 0) Add("ember", "Embers", "A sweep can light up to " + Number(d.Embers) + (d.Embers == 1 ? " ember" : " embers") + ". Clear one or match beside it within " + Moves(Data.EmberFuse) + ", or the hero above it takes a " + Number(d.EmberBurn) + "x strike.");
            if (d.Pieces != null) foreach (var p in d.Pieces) Add(p, PieceName(p, d), PieceLine(p, d));
            return l;
        }

        /// <summary>A whole number with thousands separators, the same in every language setting: 1851 is "1,851".</summary>
        public static string Count(double v) => Math.Round(v, MidpointRounding.AwayFromZero).ToString("#,0", CultureInfo.InvariantCulture);

        static string Number(double v) => v.ToString("#,0.##", CultureInfo.InvariantCulture);
        static string Percent(double v) => (v * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";
    }
}
