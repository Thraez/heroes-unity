// Heroes data: colours, rarities, the hero roster, the bosses, boosts, spell shapes, Lab switches and contracts.
// Began as a port of the <script id="logic"> block of heroes.html (lane-game-vfx, branch heroes-vfx). Unity leads the
// rules since 15 Dec, so these numbers may differ from the JS; ParityTests.cs holds fingerprint hashes recorded from Unity.
using System.Collections.Generic;

namespace Heroes.Logic
{
    public sealed class ColourDef { public string Name, Col; public ColourDef(string n, string c) { Name = n; Col = c; } }
    public sealed class RarityDef { public string Name, Col; public int Cost; public RarityDef(string n, string c, int cost) { Name = n; Col = c; Cost = cost; } }

    public sealed class SpDef
    {
        public string Name, Kind, Text;
        public double Pow, Hit, Rest, Heal;
        // Ramp kinds (surge, swell, stoke): Moves is how many player moves the effect lasts (stoke: burn ticks), Cap the most
        // it can grow (gems counted; stoke: extra ticks).
        public double Moves, Cap;
        public SpDef Clone() => (SpDef)MemberwiseClone();
    }

    public sealed class HeroDef
    {
        public string Name, Passive, Want;
        public int R;
        public double Hp, Atk, Need;
        public SpDef Sp;
        public HeroDef Clone() { var h = (HeroDef)MemberwiseClone(); h.Sp = Sp.Clone(); return h; }
    }

    public sealed class SoloDef { public double Hp, Dmg; public int Par; }
    public sealed class MegaDef { public string Name, Kind; public double Mul; public int T, Ice; public bool Hush; }

    public sealed class BossDef
    {
        public string Name, Line, Rule, Body, Rim, Eye;
        public int El, First, Turns, Par, PieceAt, Ice, Thaw, SlashThaw, HushMoves;
        // Board actions (15 Dec), each off at 0 and switched on per boss below. RootShells: with Boss pieces on, each strike,
        // strike mega and slash puts this many shells on gems in the struck hero's column.
        public int RootShells;
        // ChillThaw: on every move the boss does not attack, one random gem ices for this many moves.
        public int ChillThaw;
        // VeilSwaps: the "veil" attack in the pattern stops the colour of the hero with the fullest bar falling for this many swaps.
        public int VeilSwaps;
        // Embers: with Boss pieces on, each sweep lights this many gems; an ember not put out within EmberFuse moves burns the
        // hero in its column for EmberBurn x strike.
        public int Embers;
        public string[] Traits, Pat, Pieces;
        public SoloDef Solo;
        public MegaDef Mega;
        public double MegaBreak, Hp, Strike, Sweep, Frost, Slash, Grow, Drain, DrainAll, Spike, EmberBurn;
    }

    public sealed class BoostDef { public string Key, Name, Text; public BoostDef(string k, string n, string t) { Key = k; Name = n; Text = t; } }
    public sealed class ShapeDef { public string Key, Name, Short, Text; public double Heal, Hit, Shield; public int Wait; public int[][] Cells; }
    public sealed class SwitchDef { public string Key, Name, Text; public SwitchDef(string k, string n, string t) { Key = k; Name = n; Text = t; } }
    public sealed class WantDef { public string Short, Text; public WantDef(string s, string t) { Short = s; Text = t; } }

    public sealed class PiecePowerDef { public string Key, Name, Text; public bool Passive; public PiecePowerDef(string k, string n, bool passive, string t) { Key = k; Name = n; Passive = passive; Text = t; } }

    public static class Data
    {
        public static readonly ColourDef[] Cols = {
            new ColourDef("Ember", "#ff6a4a"), new ColourDef("Tide", "#4aa8ff"), new ColourDef("Grove", "#5ad36c"),
            new ColourDef("Sun", "#ffd24a"), new ColourDef("Dusk", "#b67bff"),
        };
        public static readonly RarityDef[] Rar = {
            new RarityDef("Common", "#a7b0c2", 1), new RarityDef("Rare", "#5fb4ff", 2), new RarityDef("Epic", "#c07bff", 3), new RarityDef("Legendary", "#ffb02e", 4),
        };
        public const int Budget = 12;

        static HeroDef H(string name, int r, double hp, double atk, double need, SpDef sp, string passive = null) =>
            new HeroDef { Name = name, R = r, Hp = hp, Atk = atk, Need = need, Sp = sp, Passive = passive };
        static SpDef S(string name, string kind, double hit, string text, double pow = 0, double rest = 0, double heal = 0, double moves = 0, double cap = 0) =>
            new SpDef { Name = name, Kind = kind, Hit = hit, Pow = pow, Rest = rest, Heal = heal, Moves = moves, Cap = cap, Text = text };

        // atk = the hit of a plain 3-match. need = bar size; a plain 3-match adds 1. sp.hit = the ability's hit, in ATKs.
        // 15 Dec balance (docs/balance-proposal.md section 1): match attack sits in a band of 26 to 36 so every match lands a
        // visible number, every ability hits for at least 10x attack (pure utility 12x), tanks pay with some health, and
        // the outliers (Pyra's burn, Ione) come down a little. Lio is a damage hero (option A).
        // 15 Dec abilities, first batch (docs/abilities-new.md): Lio feed, Wren shatter, Mirel wash, Garro temper, Brann
        // rekindle, Oska without her heal. The old kinds stay in the rules; their numbers are in Presentation/Data/AbilitySets.cs
        // and Heroes > Data > Abilities switches the hero assets between the two sets.
        // 15 Dec ramp round (docs/abilities-new.md "Ramp round"): Oska surge, Pyra stoke, Mirel swell, Lio bloom. The kinds
        // they had before (nukex, burn, wash, feed) stay in the rules and in AbilitySets, and the Lab can pick any of them.
        // 15 Dec, owner's pick: Wren banishes her own colour (Eclipse, kind banish); her shatter is a Lab variant now.
        // 15 Dec, second balance round (docs/balance-report-15dec-2.md): bars are about 60% of what they were, so a hero casts
        // about twice a fight, and each cast gives about half. Change the two together.
        public static readonly HeroDef[][] Heroes = {
            new[] {
                H("Pyra Flint", 0, 100, 28, 9, S("Stoke", "stoke", 2, "Hits for #hitx, then the boss burns for #powx more over your next #moves moves. Every #rest Ember gems you match while it burns add a move of burning, up to #cap.", pow: 12, rest: 4, moves: 4, cap: 2)),
                H("Vessa Coalheart", 1, 115, 32, 10, S("Kiln Burst", "nuke", 10, "One huge hit: #hitx attack.")),
                H("Brann Ashward", 3, 170, 32, 11, S("Rekindle", "rekindle", 7, "Raises the fallen and heals the rest; spare healing becomes a shield.", pow: 0.45, rest: 0.2, heal: 0.5)),
            },
            new[] {
                H("Pell Shoreling", 0, 120, 28, 9, S("Siphon", "siphon", 8, "Hits for #hitx; every hero heals #pow% of the damage.", pow: 0.1)),
                H("Mirel Tidecall", 1, 135, 28, 10, S("Undertow", "swell", 4, "Heals the team #rest%, then #pow% more for every Tide gem you match in that move and your next #moves, up to #cap gems.", pow: 0.02, rest: 0.05, moves: 3, cap: 8)),
                H("Oska Deepfang", 2, 120, 32, 10, S("Riptide", "surge", 2, "Counts every Tide gem you match in the move that fires it and your next #moves moves, up to #cap, then hits for #powx attack for each.", pow: 2, moves: 3, cap: 10)),
            },
            new[] {
                H("Moss Tender", 0, 160, 26, 9, S("Rally", "rally", 5, "Fills every other hero's bar by #pow%. Hits for #hitx.", pow: 0.3)),
                H("Thorne Mossback", 1, 185, 26, 10, S("Bark Ward", "shield", 6, "Every hero gets a #pow point shield. Hits for #hitx.", pow: 32)),
                H("Lio Briarshot", 2, 115, 34, 11, S("Overgrowth", "bloom", 2, "Turns up to #pow gems of the most common colour into another hero's colour, picked at random.", pow: 5)),
            },
            new[] {
                H("Dawn Kestrel", 0, 115, 28, 9, S("Glare", "stun", 6, "The boss's next attack waits #pow{ more move| more moves}. Hits for #hitx.", pow: 1)),
                H("Sola Brightstep", 1, 120, 28, 10, S("Quickstep", "frenzy", 6, "Rush: #pow seconds of free swaps: the boss cannot attack, but each swap still counts toward your score. The clock waits while gems fall, and this bar does not fill until it ends. Hits for #hitx.", pow: 6, rest: 0.4)),
                H("Garro Sunhammer", 3, 160, 32, 11, S("Sunforge", "temper", 3, "Turns up to #pow Sun gems into blasts.", pow: 2)),
                H("Orrin Stonevow", 1, 195, 26, 10, S("Bulwark", "selfshield", 6, "Puts an #pow shield on itself. Hits for #hitx. Passive: takes strikes aimed at a neighbour for half damage while above 30% health.", pow: 40), passive: "guard"),
            },
            new[] {
                H("Vey Duskling", 0, 115, 30, 9, S("Shade Mark", "hex", 5, "The boss takes 50% more damage for #pow{ move| moves}. Hits for #hitx.", pow: 2)),
                H("Wren Gloamweaver", 1, 125, 28, 10, S("Eclipse", "banish", 4, "Shatters every Dusk gem, and Dusk stops falling for your next #pow{ swap| swaps}.", pow: 2)),
                H("Ione Duskward", 3, 110, 36, 11, S("Night Cut", "lastx", 9, "Hits for #hitx, plus up to #powx more as your team loses health.", pow: 22)),
                H("Quill Marrow", 2, 120, 28, 9.5, S("Stash", "stash", 6, "Lifts one Dusk gem off the board into a stash slot. Tap any gem to drop it there; that counts as your move. Hits for #hitx.")),
            },
        };

        public const double WantHurt = 0.6, WantAbility = 0.9;   // charge the 'hurt' and 'ability' wants give
        static string Plain(double v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        // Step 5 wants (switch 'wants'): each hero has one trigger that charges its bar more.
        public static readonly Dictionary<string, WantDef> Wants = new Dictionary<string, WantDef> {
            { "big", new WantDef("matches of 4 or more (+50%)", "a match of 4 or more") }, { "hurt", new WantDef("allies getting hurt (+" + Plain(WantHurt) + ")", "an ally taking damage") },
            { "column", new WantDef("matches in its own column (+50%)", "a match in its own column") }, { "chain", new WantDef("chains, step 2 and up (+50%)", "a chain of 2 or more") },
            { "special", new WantDef("blasts and prisms (+50%)", "a blast or prism shatter") }, { "ability", new WantDef("other abilities firing (+" + Plain(WantAbility) + ")", "another hero firing") },
        };
        static readonly Dictionary<string, string> WantOf = new Dictionary<string, string> {
            { "Pyra Flint", "chain" }, { "Vessa Coalheart", "big" }, { "Brann Ashward", "hurt" }, { "Pell Shoreling", "hurt" }, { "Mirel Tidecall", "column" },
            { "Oska Deepfang", "big" }, { "Moss Tender", "ability" }, { "Thorne Mossback", "hurt" }, { "Lio Briarshot", "chain" }, { "Dawn Kestrel", "special" },
            { "Sola Brightstep", "chain" }, { "Garro Sunhammer", "big" }, { "Vey Duskling", "ability" }, { "Wren Gloamweaver", "column" }, { "Ione Duskward", "hurt" },
        };

        // Wren's first piece power (the hero pieces in her row count as side by side). The owner swapped it for Moth on 16 Dec
        // as too complicated; the rules still know the key "thread".
        public static readonly PiecePowerDef ThreadPower = new PiecePowerDef("thread", "Thread", true, "The hero pieces in my row count as side by side.");
        // Hero pieces (switch 'heropieces'): what a hero's gem on the board does, by hero name. Passive: works while the piece
        // sits there. Otherwise it fires when the piece is cleared. A hero without an entry has a piece with no power.
        public static readonly Dictionary<string, PiecePowerDef> PiecePowers = new Dictionary<string, PiecePowerDef> {
            { "Pyra Flint", new PiecePowerDef("flare", "Flare", false, "When I am cleared, the gems touching me turn Ember.") },
            { "Moss Tender", new PiecePowerDef("watering", "Watering", false, "When I am cleared, the hero over my column gains charge.") },
            { "Dawn Kestrel", new PiecePowerDef("glint", "Glint", false, "When I am cleared, the boss's next attack waits one more move, once per boss attack.") },
            { "Vey Duskling", new PiecePowerDef("shade", "Shade", true, "Matches touching me hit harder.") },
            { "Pell Shoreling", new PiecePowerDef("tidepool", "Tide Pool", true, "The gem on my right is always Tide.") },
            { "Vessa Coalheart", new PiecePowerDef("anvil", "Anvil", false, "When I am cleared, I leave a blast where I was, once per boss attack.") },
            { "Mirel Tidecall", new PiecePowerDef("spring", "Spring", true, "Any match touching me heals the team a little.") },
            { "Thorne Mossback", new PiecePowerDef("bark", "Bark", true, "The hero over my column takes half damage from the boss, but a mega lands in full.") },
            { "Sola Brightstep", new PiecePowerDef("lightfeet", "Light Feet", true, "Once a move, I can swap without a match, and it costs no move.") },
            { "Wren Gloamweaver", new PiecePowerDef("moth", "Moth", false, "When I am cleared, I set off the nearest blast gem.") },
            { "Brann Ashward", new PiecePowerDef("hearth", "Hearth", true, "Ice beside me melts, and after each move every Ember gem touching me burns the boss.") },
            { "Oska Deepfang", new PiecePowerDef("hook", "Hook", false, "When I am cleared, the two nearest Tide gems are pulled next to where I was.") },
            { "Lio Briarshot", new PiecePowerDef("graft", "Graft", false, "When I am cleared, the gems touching me turn the colour of the hero over my column.") },
            { "Garro Sunhammer", new PiecePowerDef("temper", "Temper", true, "A blast that goes off in my row or column goes off three wide.") },
            { "Orrin Stonevow", new PiecePowerDef("stonefall", "Stonefall", true, "When I fall, I hit the boss, harder for each row I fell.") },
            { "Ione Duskward", new PiecePowerDef("scythe", "Scythe", false, "When I am cleared, I cut an X across the board, and every gem in it breaks.") },
            { "Quill Marrow", new PiecePowerDef("ditto", "Ditto", false, "When I am cleared, the biggest match of this move hits the boss again, and harder.") },
        };
        // Other powers a hero's piece can be given for one fight (GameOptions.Pieces, the Lab's ability switch).
        public static readonly Dictionary<string, PiecePowerDef[]> PieceOptions = new Dictionary<string, PiecePowerDef[]> {
            { "Wren Gloamweaver", new[] { new PiecePowerDef("afterimage", "Afterimage", false, "When I am cleared, I break the gems that land where my match was. If a blast cleared me, only the one that lands where I was."), ThreadPower } },
            { "Oska Deepfang", new[] { new PiecePowerDef("dive", "Dive", true, "When I fall two rows or more in one move, I break the two gems under me, once a move.") } },
        };
        public static PiecePowerDef PieceOption(string hero, string key)
        {
            if (hero != null && PieceOptions.TryGetValue(hero, out var l)) foreach (var p in l) if (p.Key == key) return p;
            return null;
        }
        public static int DiveRows = 2, DiveGems = 2;   // Dive: the rows he has to fall in one move, and the gems he breaks
        // Longshot: whether one cast may grow more than one match of four into a five, which leaves a prism.
        public static bool LongshotPrisms = true;
        // Not const, so RulesTuning (presentation) can tune them.
        public static double SpringHeal = 0.02;   // share of each standing hero's health, at most once per resolve step
        public static double BarkTake = 0.5, BarkMegaTake = 1;   // share of a plain boss hit (spikes and embers too), and of a mega, that gets through
        public static double WaterCharge = 1;   // Watering: the same as a cracked shell
        public static int GlintWait = 1;   // Glint: moves
        // Riptide (nukex) counts at most this many gems of the hero's colour (0 = no cap), so hoarding Tide cannot make the
        // biggest hit in the game (docs/abilities-new.md: 10 gems x 6 = 60x; capped, 48x).
        public static int RiptideCap = 8;
        public static double ShadeMul = 1.25;   // Shade: damage of a match touching the piece
        public static double StoneHit = 2.5;   // Stonefall: the hit for each row the piece falls, in attacks
        public static double DittoMul = 2;   // Ditto: how many times as hard as the first time the copied match lands
        public static int HookPull = 2;   // Hook: gems pulled
        public static double HearthBurn = 3.5;   // Hearth: the hit for each Ember gem touching the piece after a move, in attacks
        // Lab 'hpcharge': the share of its bar a hero gains from a match through its own piece.
        public static double PieceMatchCharge = 0.2;
        public static int PieceWithin = 5;   // with no gem of its colour to take over, a piece is one of this many next new gems
        public static double PieceTeamCharge = 0.5;   // side by side: charge for each hero in the group, once per hero per move
        public static PiecePowerDef PiecePowerOf(HeroDef h) => h != null ? PiecePowerOf(h.Name) : null;
        public static PiecePowerDef PiecePowerOf(string hero) => hero != null && PiecePowers.TryGetValue(hero, out var p) ? p : null;

        static Data()
        {
            foreach (var col in Heroes) foreach (var h in col) h.Want = WantOf.TryGetValue(h.Name, out var w) ? w : null;
        }

        public static string SpText(HeroDef h) => Words(h.Sp.Text, h.Sp);

        static readonly System.Text.RegularExpressions.Regex WordNum = new System.Text.RegularExpressions.Regex(@"#(hit|pow|rest|heal|moves|cap)(%?)(?:\{([^|{}]*)\|([^|{}]*)\})?");
        /// <summary>
        /// Fills an ability's numbers into a text, so no text holds a number typed by hand. #hit #pow #rest #heal #moves #cap:
        /// the number. With % after it: the share as a percent. With {one|many} after it: also the words for 1 or for more,
        /// as in "#pow{ move| moves}". #ripcap: " (up to N)" for Riptide's cap on the gems it counts (RiptideCap), or
        /// nothing with no cap.
        /// </summary>
        public static string Words(string text, SpDef sp) => text == null ? "" : WordNum.Replace(text.Replace("#ripcap", RiptideCap > 0 ? " (up to " + RiptideCap + ")" : ""), m =>
        {
            double v; switch (m.Groups[1].Value) { case "hit": v = sp.Hit; break; case "pow": v = sp.Pow; break; case "rest": v = sp.Rest; break; case "heal": v = sp.Heal; break; case "moves": v = sp.Moves; break; default: v = sp.Cap; break; }
            string n = m.Groups[2].Length > 0 ? (v * 100).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%" : v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            return m.Groups[3].Success ? n + (v == 1 ? m.Groups[3].Value : m.Groups[4].Value) : n;
        });

        // A team is one pick per colour, or (colour, pick) pairs with freepick.
        public static int TeamCost(TeamPick[] team)
        {
            int s = 0;
            for (int c = 0; c < team.Length; c++) { var p = team[c]; s += p.IsPair ? Rar[Heroes[p.C][p.Pick].R].Cost : Rar[Heroes[c][p.Pick].R].Cost; }
            return s;
        }

        // What every boss hit is multiplied by when several bosses are fought in a row (a single fight uses the boss's own Solo.Dmg).
        public static double RunDmg = 5;
        public const int Run = 3;   // the usual run is the first three bosses; GameOptions.Bosses picks any other set

        // 15 Dec balance (docs/balance-proposal.md section 4, the Medium row for every boss): bosses act more often and the
        // board piece no longer replaces each boss's main board attack. Where the wait drops to 2 or the mega charges in 4,
        // grow and megaBreak come down with it so the hidden rises stay level. The traits text says the same numbers.
        // 15 Dec, second balance round (docs/balance-report-15dec-2.md): hits start lower and grow 3% an attack, so a fight that
        // drags on gets dangerous while a quick one stays safe.
        public static readonly BossDef[] Bosses = {
            new BossDef { Name = "The Hollow Colossus", El = 2, Line = "Heavy strikes on whoever hurts it most.", Rule = "topdmg",
                Traits = new[] { "Heavy: attacks every 3 moves. Its strike lands on whoever dealt the most damage over the last 5 moves, its root slam hits one hero and locks that hero's column for 2 moves, and its sweep hits everyone.", "Every 4th attack is the Hollow Crush, a mega worth 3 strikes. Deal enough damage while it charges to break it.", "Shells: with Boss pieces on, each strike and root slam grows a shell over a gem in the struck hero's column. Two matches beside a shell crack it for charge." },
                Solo = new SoloDef { Hp = 12800, Dmg = 7, Par = 40 }, MegaBreak = 0.06, Mega = new MegaDef { Name = "Hollow Crush", Kind = "strike", Mul = 3, T = 5 },
                Hp = 11000, First = 4, Turns = 3, Strike = 12, Sweep = 7, Slash = 10, SlashThaw = 2, Grow = 1.03, Drain = 0.15, Par = 45, Pat = new[] { "strike", "slash", "sweep" },
                PieceAt = 0, RootShells = 1, Pieces = new[] { "spike", "shell" }, Spike = 1.5, Body = "#2b2338", Rim = "#5b4a78", Eye = "#c25bff" },
            new BossDef { Name = "The Rime Warden", El = 1, Line = "Freezes gems and whole columns so they cannot be swapped.",
                Traits = new[] { "Freezes the board, attacking every 2 moves: frost ices five gems for 3 moves, and its slash freezes a whole column for 3 moves and hits the hero standing in it.", "Every 4th attack is Whiteout, a mega strike that also ices gems. Deal enough damage while it charges to break it.", "Chill: on every move it does not attack, one gem frosts over for 2 moves." },
                Solo = new SoloDef { Hp = 10800, Dmg = 8.5, Par = 38 }, MegaBreak = 0.05, Mega = new MegaDef { Name = "Whiteout", Kind = "strike", Mul = 3, T = 4, Ice = 4 },
                Hp = 14500, First = 4, Turns = 2, Strike = 9, Sweep = 5, Frost = 2, Ice = 5, Thaw = 3, Slash = 7, SlashThaw = 3, Grow = 1.03, Drain = 0.15, Par = 52,
                Pat = new[] { "strike", "frost", "slash", "sweep" }, PieceAt = 0, ChillThaw = 2, Pieces = new[] { "lock", "shell", "spike" }, Spike = 1.5, Body = "#1f3040", Rim = "#5aa7d6", Eye = "#bfe6ff" },
            new BossDef { Name = "The Veil Tyrant", El = 3, Line = "Silences a hero and drains every bar.",
                Traits = new[] { "Attacks every 2 moves. It silences one hero for 3 moves, and its drain takes 20% of every hero's bar.", "Every 4th attack is Void Verdict, a mega strike that also silences its target. Deal enough damage while it charges to break it.", "Veil: once a cycle, the colour of the hero with the fullest bar stops falling for 3 swaps." },
                Solo = new SoloDef { Hp = 11600, Dmg = 7.7, Par = 40 }, MegaBreak = 0.05, Mega = new MegaDef { Name = "Void Verdict", Kind = "strike", Mul = 3, T = 4, Hush = true },
                Hp = 16000, First = 4, Turns = 2, Strike = 10, Sweep = 7, Grow = 1.03, Drain = 0.2, DrainAll = 0.2, HushMoves = 3, Par = 58,
                Pat = new[] { "strike", "silence", "drain", "strike", "veil" }, PieceAt = 3, VeilSwaps = 3, Pieces = new[] { "eye", "lock", "spike" }, Spike = 1, Body = "#331d2a", Rim = "#d0577f", Eye = "#ff9ac0" },
            new BossDef { Name = "The Cinder Swarm", El = 0, Line = "Fast, light strikes and sweeps every 2 moves.",
                Traits = new[] { "Fast and light: attacks every 2 moves with small strikes and sweeps.", "Every 4th attack is Wildfire, a mega sweep on the whole team. Deal enough damage while it charges to break it.", "Embers: with Boss pieces on, each sweep lights 2 gems. Match next to an ember within 2 moves to put it out, or it burns the hero in its column." },
                Solo = new SoloDef { Hp = 12400, Dmg = 4.8, Par = 39 }, MegaBreak = 0.06, Mega = new MegaDef { Name = "Wildfire", Kind = "sweep", Mul = 3, T = 4 },
                Hp = 14000, First = 2, Turns = 2, Strike = 8, Sweep = 5, Grow = 1.03, Drain = 0.1, Par = 90, Pat = new[] { "strike", "sweep", "strike", "strike" },
                PieceAt = 3, Pieces = new[] { "spike", "eye", "shell" }, Embers = 2, EmberBurn = 0.5, Spike = 1.5, Body = "#3a2118", Rim = "#e0703a", Eye = "#ffc46b" },
        };

        // Anger (17 Dec, the owner: "bosses should slowly ramp up their power so the game is an inevitable defeat if you
        // stall"): after RageAfter moves on one boss its hits grow by RageGrow for every move on top of Grow.
        public static int RageAfter = 35;
        // Lab 'wounded': what a hero at 0 health still hits for, and the matches of its colour (bigger ones count for more)
        // that bring it back.
        public static double WoundHit = 0.5, WoundNeed = 6;
        // Lab 'counter': the sides of the patch a mega marks, and what it takes with no square cleared, as a share of full
        // health: of its one target (2 is twice its health, so half the squares left still fell it), or of every hero for a
        // mega that sweeps. A patch and not a colour: bots that went all out for one colour stopped hardly more megas than
        // bots that ignored it (58% against 53%), since the colour on offer is luck. With a patch it is 75% against 51%.
        public const int MarkLong = 3, MarkWide = 2;
        public static double CounterHit = 2, CounterSweep = 1;
        public static double RageGrow = 1.05;
        // Lab 'roots': the Colossus's mega starts with RootStart roots (two by two) and holds at most RootMost. Each one left
        // costs a sixth of CounterHit, the same price as a marked square.
        public const int RootStart = 2, RootMost = 6;
        // Lab 'spread' (spreading embers, 18 Dec): the Cinder Swarm lights SpreadSeed embers on the first attack of every Wildfire
        // cycle. Every move SpreadMoves of them spread to a gem next door, up to SpreadCap on the board. Wildfire takes SpreadHit
        // of every hero's full health for each ember left. Two arms were tried (docs/spreading-embers.md): A spreads 1 a move at
        // 10% each up to 6, B (the owner's idea) spreads 2 a move at 5% each up to 12. Both top out at 60%.
        public static int SpreadSeed = 2, SpreadMoves = 1, SpreadCap = 6;
        public static double SpreadHit = 0.1;
        // Lab 'specialcombo': what a piece adds when a blast or a prism catches it, by its piece power. Mirel heals ComboHeal of full
        // health and Thorne shields the hero above ComboShield for each gem broken, Sola fills ComboCharge of every bar, and
        // a hero with nothing of its own hits for ComboHit attacks.
        public static double ComboHeal = 0.003, ComboShield = 5, ComboCharge = 0.04, ComboHit = 1.5;
        // Lab 'boardcast': Vessa's hit grows CastBlast per blast waiting on the board (CastBlasts at most), Thorne's shield
        // grows CastRow per row his piece sits down from the top row. Mirel stays out: her heal already counts Tide gems.
        public static double CastBlast = 0.2, CastRow = 0.15;
        public static int CastBlasts = 4;
        // Whether a hero who casts a Rush charges while it runs. Off since 17 Dec: with it, Sola's next Rush was ready as the
        // last one ended, and a boss made 9 attacks in 160 moves.
        public static bool RushCharges = false;
        public const int MegaEvery = 4;
        public const double BrkFrac = 0.15, BrkVuln = 1.5;
        public static double BrkAb = 0.05;   // the share of the Daze meter one ability fills
        public const int BrkMoves = 2;

        // Object.keys(BOOSTS) order matters: offers draw from it.
        public static readonly BoostDef[] Boosts = {
            new BoostDef("atk", "Sharpen", "All heroes hit 20% harder."), new BoostDef("heal", "Second wind", "Heal the team 40%."),
            new BoostDef("moves", "Breather", "The boss's next attack waits 3 more moves."), new BoostDef("charge", "Overflow", "Every bar fills by half."),
            new BoostDef("ward", "Ward", "Every hero gets a 60 point shield."), new BoostDef("chain", "Echo", "Chain damage grows twice as fast."),
        };

        public static readonly Dictionary<string, ShapeDef> Shapes = new Dictionary<string, ShapeDef> {
            { "square", new ShapeDef { Key = "square", Name = "Mend", Short = "heal 10%", Text = "A square of 4: heals that colour's hero 10% of its health.", Heal = 0.1, Cells = new[] { new[] { 0, 0 }, new[] { 1, 0 }, new[] { 0, 1 }, new[] { 1, 1 } } } },
            { "L", new ShapeDef { Key = "L", Name = "Bolt", Short = "2x, wait 1", Text = "An L of 5: an extra 2x hit, and the boss waits one more move.", Hit = 2, Wait = 1, Cells = new[] { new[] { 0, 0 }, new[] { 0, 1 }, new[] { 0, 2 }, new[] { 1, 2 }, new[] { 2, 2 } } } },
            { "T", new ShapeDef { Key = "T", Name = "Ward", Short = "shield 15", Text = "A T of 5 (or a plus): every hero gets a 15 point shield.", Shield = 15, Cells = new[] { new[] { 0, 0 }, new[] { 1, 0 }, new[] { 2, 0 }, new[] { 1, 1 }, new[] { 1, 2 } } } },
        };

        public static readonly SwitchDef[] LabSwitches = {
            new SwitchDef("shapes", "Spell shapes", "Spell shapes: square heals, L hits, T shields"),
            new SwitchDef("boosts", "Boosts", "Boost picks at half health and between bosses"),
            new SwitchDef("revive", "Revive meter", "Revive meter: matches of a downed hero's colour revive it (6 fills it up)"),
            new SwitchDef("wounded", "Wounded heroes", "Wounded heroes: a hero at 0 health stays on the field. Matches of its colour still hit, at half strength, but its ability waits until a heal ability or 6 matches of its colour bring it back. Once the boss is angry those stop working, but a revive ability (Brann's Rekindle) and the Revive meter still bring heroes back. You lose when all five are wounded"),
            new SwitchDef("counter", "Boss counter", "Boss counter: the boss's mega marks six squares of the board, two by three. Clear the gem on each one before the mega lands and the mega is stopped and the boss dazed. Each square left costs the target a third of its health, or every hero a sixth when the mega hits the whole team. Damage no longer stops a mega, and a full Daze meter only holds it back"),
            new SwitchDef("combo", "Combo meter", "Combo meter: a move's plain damage adds up beside the boss and every link of a chain raises one multiplier. When the chain ends the last multiplier counts for the whole move, and what it adds lands as one last hit. Abilities are not part of it"),
            new SwitchDef("boardcast", "Casts read the board", "Casts read the board: an ability grows with what is on the board when it goes off. Vessa hits 20% harder for each blast waiting on the board, up to 4. Thorne's shield is 15% bigger for each row his own piece sits down from the top. The bonus shows on the hero's card before the cast"),
            new SwitchDef("specialcombo", "Hero and blast combos", "Hero and blast combos: a hero piece caught by a blast or a prism does something extra, set by its piece power. Anvil (Vessa's) breaks the gems around it. Spring (Mirel's) heals the team for each gem broken. Bark (Thorne's) shields the hero over each gem broken. Light Feet (Sola's) fills every bar a little. Moth (Wren's) sends a second moth. Temper adds nothing, since it already widens the blast. Any other power hits the boss once. Needs Hero pieces"),
            new SwitchDef("roots", "Colossus roots", "Colossus roots: while its arm is raised for the Hollow Crush, roots grow on the board, four squares at first and up to six. Clear the gem on each one and the arm drops and the boss is dazed. A shoot shows where the next root will grow; clear the root it comes from and it withers. Each root left costs the target a third of its health. It also leaves its spikes out and places only shells"),
            new SwitchDef("spread", "Spreading embers", "Spreading embers: the Cinder Swarm lights 2 embers on the first attack of every Wildfire cycle, and every move the fire spreads to a gem next to an ember; a spark shows where it goes next. A match next to an ember puts it out, and so does clearing its gem. When Wildfire lands it takes a share of every hero's health for each ember left, shown on its intent. With no ember left it fizzles and the swarm is dazed. Damage no longer stops Wildfire, and a full Daze meter only holds it back. Only the Cinder Swarm; works without Boss pieces"),
            new SwitchDef("swapcredit", "Swap credit", "Swap credit: only matches with the swapped gem charge bars (every bar is 40% smaller to pay for it)"),
            new SwitchDef("freepick", "Free picks", "Free picks: any 5 of the 15 heroes, colours may repeat; heroes of one colour share its matches, and a colour nobody has makes a random hero attack"),
            new SwitchDef("elements", "Elements", "Elements: Tide > Ember > Grove > Tide, Sun and Dusk beat each other; x1.5 on a boss you beat, x0.75 on one that beats you"),
            new SwitchDef("wants", "Wants", "Wants: each hero has one trigger that charges its bar more (shown on the pick cards)"),
            new SwitchDef("tapfire", "Tap to fire", "Tap to fire: a full bar waits, glowing, until you tap the hero (no move spent); drains and silences still wipe a held bar"),
            new SwitchDef("teamup", "Team-up", "Team-up: abilities fired on the same move hit 25% harder per extra hero (15% with tap to fire); three or more add a joint finisher"),
            new SwitchDef("break", "Break meter", "Break meter: strong-element damage and every ability fill it (with Elements off, ability damage only); full, the boss skips its next attack, takes +50% for 2 moves and a mega in progress is cancelled"),
            new SwitchDef("pieces", "Boss pieces", "Boss pieces: the boss puts spikes (3-move fuse, then a heavy hit on the hero in that column), shells (two matches next to one crack it), eyes (the mega charges twice as fast) and locks on the board"),
            new SwitchDef("fusion", "Special fusion", "Special fusion: swapping two special gems always works. Blast + blast clears a 3-wide cross, blast + prism turns every gem of the blast's colour into blasts, prism + prism clears the board"),
            new SwitchDef("swapplaces", "Swap places", "Swap places: drag a hero card onto its neighbour to swap their slots and columns; it costs a move and works once for each boss attack"),
            new SwitchDef("bonds", "Hero bonds", "Hero bonds: each hero names a partner; seated next to each other, both abilities are 10% stronger (shown on the pick cards)"),
            new SwitchDef("heropieces", "Hero pieces", "Hero pieces: each hero is also a gem with their face on the board, from its first ability on. Its piece power works where it sits, or when it is cleared; a cleared hero piece comes back by turning a random gem of its colour into itself, or falls in among the next 5 new gems if there is none, and hero pieces side by side team up"),
            new SwitchDef("hpstart", "Pieces start on the board", "Pieces start on the board: with Hero pieces on, all five hero pieces take over random gems of their colours before the first move instead of coming after each hero's first ability"),
            new SwitchDef("hpcharge", "Pieces charge only when matched", "Pieces charge only when matched: with Hero pieces on, a hero's bar fills by a fifth for each match through its own piece and no longer from plain gems of its colour"),
            new SwitchDef("boardonly", "Board-only abilities", "Board-only abilities: the new abilities that change the board (Lio, Wren, Mirel's wash, Garro) skip their own hit on the boss, to compare with doing both"),
            new SwitchDef("chaintaper", "Long chains charge less", "Long chains charge less: from the fourth link of a chain on, each link fills ability bars 70% as much as the one before, never under a quarter of a plain match. Damage stays the same"),
            new SwitchDef("noblastchain", "Blasts do not chain", "Blasts do not chain: a blast or prism caught in another one's blast is cleared like a plain gem and does not go off"),
            new SwitchDef("banishkeep", "Banish only blocks new gems", "Banish only blocks new gems: Wren's Eclipse stops her colour falling but breaks nothing, so the gems of that colour already on the board stay until you match them"),
            new SwitchDef("preview", "Next-gem preview", "Next-gem preview: a thin row above the board shows the next gem to fall in each column, so cascades can be planned"),
        };

        public static readonly SwitchDef[] Contracts = {
            new SwitchDef("sooner", "Boss acts sooner", "The boss acts one move sooner: every wait is one move shorter, never below 1"),
            new SwitchDef("halfheal", "Heals do half", "Heals, revives and the heal boost do half"),
            new SwitchDef("bench", "Bench your first hero", "The hero in the first slot sits out: you fight with four"),
            new SwitchDef("bosshp", "Boss +30% health", "The boss has 30% more health"),
        };
        public const int ConMax = 2;
        public const double ScoreBase = 100000;

        // Elements: ElBeats[a] = the colour a beats. Sun and Dusk beat each other, so both ways are x1.5.
        public static readonly int[] ElBeats = { 2, 0, 1, 4, 3 };
        public static double ElMul(int hc, int bc) => ElBeats[hc] == bc ? 1.5 : ElBeats[bc] == hc ? 0.75 : 1;
        static readonly HashSet<string> AmtPow = new HashSet<string> { "selfshield", "bash", "shield", "burn", "nukex", "lastx", "healx", "siphon", "surge", "stoke", "swell", "castnet", "wall" };
        public static bool IsAmtPow(string kind) => AmtPow.Contains(kind);
        // The new abilities that change the board. With the Lab switch 'boardonly' they skip their own boss hit.
        public static bool IsBoardKind(string kind) => kind == "feed" || kind == "bloom" || kind == "shatter" || kind == "banish" || kind == "wash" || kind == "temper";

        // A hero at a level and rank: base numbers are never changed.
        public static HeroDef Scaled(HeroDef h, double stat, double ab, double need)
        {
            if (stat == 1 && ab == 1 && need == 1) return h;
            var sp = h.Sp.Clone(); sp.Hit = JsMath.Round(sp.Hit * ab * 100) / 100; if (IsAmtPow(sp.Kind)) sp.Pow = JsMath.Round(sp.Pow * ab * 1000) / 1000;
            var o = h.Clone(); o.Hp = JsMath.Round(h.Hp * stat); o.Atk = h.Atk * stat; o.Need = h.Need * need; o.Sp = sp;
            return o;
        }

        // Step 6 team-up: abilities fired on the same move combine.
        public static double TeamupAuto = 0.25, TeamupTap = 0.15, TeamupFinisher = 2;
        public static readonly double[] BoostAt = { 0.5 };
        /// <summary>Lab 'revive': matches of its colour that bring a fallen hero back. Was 12 until 17 Dec.</summary>
        public static double RevNeed = 6;
        public const int Gemc = 5;
        public const double Cine = 1.2, CineHit = 0.3;
        // Seconds between resolve steps, and between steps while primed specials wait to fire one at a time. Not const, so
        // RulesTuning (presentation) can tune the special step.
        public static double StepT = 0.33, SpecialStepT = 0.33;
        // The grace after each resolve in a rush adds at most this share of the rush's length in all, so a player who swaps
        // as soon as the gems land still sees the rush end.
        public const double RushGraceShare = 0.5;
        public const int MinPlays = 3;
        // One move can resolve for at most this many steps, the cascades its casts start included; then the board is put to
        // rest (Rules.StopMove). A guard against a fight that never ends, far above what play reaches, not a balance number.
        public const int MoveLinkMax = 80;
        // Chain damage grows 15% a link up to link ChainGrowTo and by ChainLateGain for each link after it.
        public static int ChainGrowTo = 5;
        public static double ChainLateGain = 0.05;
        // The most a chain link multiplies the charge it gives by. 1: a match fills a bar the same wherever it falls in a chain,
        // so a long chain pays in damage and does not hand out a round of casts on top.
        public static double ChainChargeMax = 1;
        // Lab 'chaintaper': the last chain link that charges in full, what each later link keeps of the one before, and the
        // least a link is worth. Not const, so they can be tuned.
        public static int ChainTaperFrom = 3;
        public static double ChainTaperStep = 0.7, ChainTaperFloor = 0.25;
        public const double TickS = 1.6;
        public const int PieceMax = 3, PieceFuse = 3, ShellHits = 2, EmberFuse = 2;
        public static double ShellCharge = 1;

        // Bonds: each hero names the same-rank hero of the next colour as its partner.
        public static HeroDef PartnerOf(int c, int p) { var row = Heroes[(c + 1) % 5]; return p < row.Length ? row[p] : row[p % 3]; }

        public static readonly string[] FeatTxt = { "Win without this hero falling", "Fire this ability 3 times in a win", "Land the killing blow with this ability" };
    }
}
