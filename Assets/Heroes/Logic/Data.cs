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
        // Pages: while its mega charges it lays this many torn pages on the board (Rules.NamesOn); its own rule, whatever the switches say.
        public int Pages;
        // Embers: with Boss pieces on, each sweep lights this many gems; an ember not put out within EmberFuse moves burns the
        // hero in its column for EmberBurn x strike.
        public int Embers;
        public string[] Traits, Pat, Pieces;
        public SoloDef Solo;
        public MegaDef Mega;
        public double MegaBreak, Hp, Strike, Sweep, Frost, Slash, Grow, Drain, DrainAll, Spike, EmberBurn;
        public BossDef Clone() => (BossDef)MemberwiseClone();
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
        // 21 Dec, final kits (docs/hero-roster.md): Vessa kiln, Thorne wall (gate since 29 Dec), Pell castnet, Mirel hightide; 22 Dec, the Epics: Lio longshot, Quill reread, Orrin riposte. What they had before is in Former below.
        // 15 Dec ramp round (docs/abilities-new.md "Ramp round"): Oska surge, Pyra stoke, Mirel swell, Lio bloom. The kinds
        // they had before (nukex, burn, wash, feed) stay in the rules and in AbilitySets, and the Lab can pick any of them.
        // 15 Dec, owner's pick: Wren banishes her own colour (Eclipse, kind banish); her shatter is a Lab variant now.
        // 15 Dec, second balance round (docs/balance-report-15dec-2.md): bars are about 60% of what they were, so a hero casts
        // about twice a fight, and each cast gives about half. Change the two together.
        public static readonly HeroDef[][] Heroes = {
            new[] {
                H("Pyra Flint", 0, 100, 28, 9, S("Stoke", "stoke", 2, "Hits for #hitx, then the boss burns for #powx more over your next #moves moves. Every #rest Ember gems you match, counting the move that filled the bar, add a move of burning, up to #cap more.", pow: 12, rest: 4, moves: 4, cap: 2)),
                H("Vessa Coalheart", 1, 115, 32, 10, S("Kiln Pressure", "kiln", 9, "After #moves{ move| moves}, hits for #hitx plus #restx for each blast that went off meanwhile, up to #cap blasts. Fires early if that would finish the boss.", rest: 2, moves: 3, cap: 3)),
                H("Brann Ashward", 3, 170, 32, 11, S("Rekindle", "rekindle", 7, "Brings fallen heroes back at #pow% health and heals the rest #rest%. Half of any healing a hero can't use becomes a shield.", pow: 0.45, rest: 0.2, heal: 0.5)),
                H("Tamsin Slowfuse", 2, 120, 30, 10, S("Countdown", "countdown", 9, "Marks the boss for #moves{ move| moves}. Then the hardest hit it took meanwhile lands again, for at least #hitx and at most #capx. Goes off early if that would finish the boss.", moves: 3, cap: 20)),
            },
            new[] {
                H("Pell Shoreling", 0, 120, 28, 9, S("Cast Net", "castnet", 6, "Hits for #hitx, heals the team #pow% and sinks the Tide gems that can move to the bottom of their columns. Each match a sunk gem makes right away heals #rest% more.", pow: 0.12, rest: 0.03)),
                H("Mirel Tidecall", 1, 135, 28, 10, S("High Tide", "hightide", 5, "Hits for #hitx, heals standing heroes #pow% and moves the bottom row to the top. A column with a frozen gem, a shell or a lock stays still.", pow: 0.2)),
                H("Oska Deepfang", 2, 120, 32, 10, S("Riptide", "surge", 2, "Hits for #hitx. Counts the Tide gems you match on the move that filled the bar and your next #moves moves, up to #cap, then hits for #powx attack for each.", pow: 2, moves: 3, cap: 10)),
                H("Halda Fathombell", 3, 145, 32, 11, S("Fathom Drop", "fathom", 8, "Hits for #hitx, plus #restx for each Tide gem in the bottom #pow rows, then breaks those rows. Blasts and prisms there go off.", pow: 2, rest: 1)),
            },
            new[] {
                H("Moss Tender", 0, 160, 26, 9, S("Rally", "rally", 5, "Fills every other hero's bar by #pow%. Hits for #hitx.", pow: 0.3)),
                H("Thorne Mossback", 1, 185, 26, 10, S("Gate Slam", "gate", 6, "Hits for #hitx and breaks the column his gem stands in. The hero above it gets #pow shield for each gem. While his gem is off the board, it is the column under his card.", pow: 15)),
                H("Lio Briarshot", 2, 115, 34, 11, S("Longshot", "longshot", 6, "Hits for #hitx. Your next #pow{ line| lines} of three or four made by your swap each grow by one gem, if a plain gem sits at an end.", pow: 2)),
                H("Linnea Firstbloom", 3, 135, 32, 11, S("Full Bloom", "blossom", 8, "Hits for #hitx. Your next #pow{ match| matches} of three each leave a blast.", pow: 3)),
            },
            new[] {
                H("Dawn Kestrel", 0, 115, 28, 9, S("Glare", "stun", 6, "The boss's next attack waits #pow{ more move| more moves}. Hits for #hitx.", pow: 1)),
                H("Sola Brightstep", 1, 120, 28, 10, S("Double Step", "doublestep", 6, "Hits for #hitx. For your next #moves moves you get an extra swap first, and it costs no move.", moves: 3)),
                H("Garro Sunhammer", 3, 160, 32, 11, S("Sunforge", "temper", 3, "Turns up to #pow random plain Sun gems into blasts.", pow: 2)),
                H("Orrin Stonevow", 2, 195, 26, 10, S("Shield Bash", "riposte", 6, "Hits for #hitx, plus #restx for each attack he blocked since his last cast, up to #cap, then puts a #pow shield on himself. Passive: above 30% health, he takes strikes aimed at a hero beside him, at half damage.", pow: 40, rest: 2, cap: 3), passive: "guard"),
            },
            new[] {
                H("Vey Duskling", 0, 115, 30, 9, S("Shade Mark", "hex", 5, "The boss takes 50% more damage for #pow{ move| moves}. Hits for #hitx.", pow: 2)),
                H("Wren Gloamweaver", 1, 125, 28, 9, S("Eclipse", "banish", 4, "Breaks every Dusk gem not in a shell, and no new Dusk gems fall for your next #pow{ swap| swaps}.", pow: 2)),
                H("Ione Duskward", 3, 110, 36, 11, S("Night Cut", "lastx", 9, "Hits for #hitx, plus up to #powx more as your team loses health.", pow: 22)),
                H("Quill Marrow", 2, 120, 28, 7, S("Reread", "reread", 8, "Copies the damage, healing and shields of the last ability an ally used. Hits for at least #hitx. Copied healing does not raise the fallen.")),
            },
        };

        /// <summary>
        /// What a hero had by default before its default changed: the bar, the ability and the piece power (null: that part did
        /// not change). Two readers: play logs from before 21 Dec 2026, which name a default ability only by its kind
        /// (PlayReplay), and the Lab's ability switch, which still offers these (Presentation/Data/AbilitySets.cs).
        /// </summary>
        public sealed class FormerDef { public string Hero, Piece; public double Need; public SpDef Sp; }
        public static readonly FormerDef[] Former = {
            new FormerDef { Hero = "Vessa Coalheart", Need = 10, Sp = S("Kiln Burst", "nuke", 10, "One huge hit: #hitx attack.") },
            new FormerDef { Hero = "Thorne Mossback", Need = 10, Sp = S("Bark Ward", "shield", 6, "Every standing hero gets a #pow point shield. Hits for #hitx.", pow: 32) },
            new FormerDef { Hero = "Pell Shoreling", Need = 9, Sp = S("Siphon", "siphon", 8, "Hits for #hitx; every hero heals #pow% of the damage.", pow: 0.1) },
            new FormerDef { Hero = "Mirel Tidecall", Need = 10, Piece = "spring", Sp = S("Undertow", "swell", 4, "Heals the team #rest%, then #pow% more for every Tide gem you match on the move that filled the bar and your next #moves, up to #cap gems.", pow: 0.02, rest: 0.05, moves: 3, cap: 8) },
            new FormerDef { Hero = "Sola Brightstep", Need = 10, Sp = S("Quickstep", "frenzy", 6, "Rush: for #pow seconds the boss can't attack. Swaps still count for score. The clock waits while gems fall, and this bar stays empty until the rush ends. Hits for #hitx.", pow: 6, rest: 0.4) },
            new FormerDef { Hero = "Wren Gloamweaver", Need = 10, Piece = "moth", Sp = S("Eclipse", "banish", 4, "Breaks every Dusk gem not in a shell, and no new Dusk gems fall for your next #pow{ swap| swaps}.", pow: 2) },
            // 22 Dec, the Epics. Oska only changed his piece.
            new FormerDef { Hero = "Oska Deepfang", Need = 10, Piece = "hook", Sp = S("Riptide", "surge", 2, "Hits for #hitx. Counts the Tide gems you match on the move that filled the bar and your next #moves moves, up to #cap, then hits for #powx attack for each.", pow: 2, moves: 3, cap: 10) },
            new FormerDef { Hero = "Lio Briarshot", Need = 11, Sp = S("Overgrowth", "bloom", 2, "Turns up to #pow gems of the most common colour into the colour of another standing hero, picked at random. Hero pieces keep their colour.", pow: 5) },
            new FormerDef { Hero = "Orrin Stonevow", Need = 10, Piece = "stonefall", Sp = S("Bulwark", "selfshield", 6, "Puts a #pow shield on himself. Hits for #hitx. Passive: above 30% health, he takes strikes aimed at a hero beside him, at half damage.", pow: 40) },
            new FormerDef { Hero = "Quill Marrow", Need = 9.5, Sp = S("Stash", "stash", 6, "Lifts one plain Dusk gem into a stash slot, and a new gem takes its place. Tap a plain gem to drop it there. That costs a move. Hits for #hitx.") },
        };
        public static FormerDef FormerOf(string hero) { foreach (var f in Former) if (f.Hero == hero) return f; return null; }

        public const double WantHurt = 0.6, WantAbility = 0.9;   // charge the 'hurt' and 'ability' wants give
        static string Plain(double v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        // Step 5 wants (switch 'wants'): each hero has one trigger that charges its bar more.
        public static readonly Dictionary<string, WantDef> Wants = new Dictionary<string, WantDef> {
            { "big", new WantDef("matches of 4 or more (+50%)", "a match of 4 or more") }, { "hurt", new WantDef("allies getting hurt (+" + Plain(WantHurt) + ")", "an ally taking damage") },
            { "column", new WantDef("matches in its own column (+50%)", "a match in its own column") }, { "chain", new WantDef("chains, step 2 and up (+50%)", "a chain of 2 or more") },
            { "special", new WantDef("blasts and prisms (+50%)", "a blast or prism shatter") }, { "ability", new WantDef("other abilities firing (+" + Plain(WantAbility) + ")", "another hero firing") },
        };
        static readonly Dictionary<string, string> WantOf = new Dictionary<string, string> {
            { "Pyra Flint", "chain" }, { "Vessa Coalheart", "big" }, { "Brann Ashward", "hurt" }, { "Tamsin Slowfuse", "special" }, { "Halda Fathombell", "special" }, { "Linnea Firstbloom", "chain" }, { "Pell Shoreling", "hurt" }, { "Mirel Tidecall", "column" },
            { "Oska Deepfang", "big" }, { "Moss Tender", "ability" }, { "Thorne Mossback", "hurt" }, { "Lio Briarshot", "chain" }, { "Dawn Kestrel", "special" },
            { "Sola Brightstep", "chain" }, { "Garro Sunhammer", "big" }, { "Vey Duskling", "ability" }, { "Wren Gloamweaver", "column" }, { "Ione Duskward", "hurt" },
        };

        // Wren's first piece power (the hero pieces in her row count as side by side). The owner swapped it for Moth on 16 Dec
        // as too complicated, and Moth made way for Afterimage on 21 Dec. Both stay in the Lab.
        public static readonly PiecePowerDef ThreadPower = new PiecePowerDef("thread", "Thread", true, "The hero pieces in my row count as side by side.");
        // Hero pieces (switch 'heropieces'): what a hero's gem on the board does, by hero name. Passive: works while the piece
        // sits there. Otherwise it fires when the piece is cleared. A hero without an entry has a piece with no power.
        public static readonly Dictionary<string, PiecePowerDef> PiecePowers = new Dictionary<string, PiecePowerDef> {
            { "Pyra Flint", new PiecePowerDef("flare", "Flare", false, "When I am cleared, the plain gems beside me turn Ember.") },
            { "Moss Tender", new PiecePowerDef("watering", "Watering", false, "When I am cleared, the standing hero above my column gains 1 charge.") },
            { "Dawn Kestrel", new PiecePowerDef("glint", "Glint", false, "When I am cleared, the boss's next attack waits one more move, once per boss attack.") },
            { "Vey Duskling", new PiecePowerDef("shade", "Shade", true, "Matches through me or beside me hit 25% harder.") },
            { "Tamsin Slowfuse", new PiecePowerDef("shortfuse", "Short Fuse", false, "When I am cleared, I leave a fuse on my space that goes off as a blast with your next swap.") },
            { "Halda Fathombell", new PiecePowerDef("fang", "Fang", false, "When I am cleared, my eel bites the boss for 2x attack and breaks the lowest Tide gem.") },
            { "Linnea Firstbloom", new PiecePowerDef("seedpod", "Seedpod", false, "When I am cleared, I leave a seed; a match of any colour through it on a later move gives that colour's hero a 40 shield.") },
            { "Pell Shoreling", new PiecePowerDef("tidepool", "Tide Pool", true, "The gem on my right (there is none in the right-hand column) wears a Tide glow and counts as Tide, whatever gem lies under it.") },
            { "Vessa Coalheart", new PiecePowerDef("anvil", "Anvil", false, "When I am cleared, I leave a blast where I was, once per boss attack.") },
            { "Mirel Tidecall", new PiecePowerDef("buoy", "Buoy", true, "Once a move, when I reach the bottom row, I heal standing heroes 10% of their health.") },
            { "Thorne Mossback", new PiecePowerDef("bark", "Bark", true, "The hero above my column takes half damage from normal boss hits, spikes and embers, but not from megas.") },
            { "Sola Brightstep", new PiecePowerDef("lightfeet", "Light Feet", true, "Once a move outside a rush, I can swap with a gem beside me without making a match, and it costs no move.") },
            { "Wren Gloamweaver", new PiecePowerDef("afterimage", "Afterimage", false, "When I am cleared, I break the plain gems that land where my match was, or only the one that lands where I was if something else cleared me.") },
            { "Brann Ashward", new PiecePowerDef("hearth", "Hearth", true, "Gems beside me can't freeze, and after each move every Ember gem beside me hits the boss.") },
            { "Oska Deepfang", new PiecePowerDef("ambush", "Ambush", false, "When I am cleared, I bite the boss, and much harder again if your next swap makes a match of four or more.") },
            { "Lio Briarshot", new PiecePowerDef("graft", "Graft", false, "When I am cleared, the plain gems beside me turn the colour of the standing hero above my column.") },
            { "Garro Sunhammer", new PiecePowerDef("temper", "Temper", true, "A blast in my row or column clears a cross three rows and three columns wide.") },
            { "Orrin Stonevow", new PiecePowerDef("cover", "Cover", true, "Once until my hero casts again, I stop an attack aimed only at the hero above my column, but not a mega.") },
            { "Ione Duskward", new PiecePowerDef("scythe", "Scythe", false, "When I am cleared, I break the gems on both diagonals through my square, except gems in shells.") },
            { "Quill Marrow", new PiecePowerDef("ditto", "Ditto", false, "When I am cleared, the hardest-hitting match of this move hits the boss again, twice as hard.") },
        };
        // Other powers a hero's piece can be given for one fight (GameOptions.Pieces, the Lab's ability switch).
        public static readonly Dictionary<string, PiecePowerDef[]> PieceOptions = new Dictionary<string, PiecePowerDef[]> {
            { "Wren Gloamweaver", new[] { new PiecePowerDef("moth", "Moth", false, "When I am cleared, I wait for the gems to land, then set off the nearest free blast."), ThreadPower } },
            { "Mirel Tidecall", new[] { new PiecePowerDef("spring", "Spring", true, "A match through me or beside me heals standing heroes 2% of their health.") } },
            { "Orrin Stonevow", new[] { new PiecePowerDef("stonefall", "Stonefall", true, "When I fall, I hit the boss for each row I drop.") } },
            { "Oska Deepfang", new[] { new PiecePowerDef("hook", "Hook", false, "When I am cleared, up to two nearby plain Tide gems move next to where I was.") } },
        };
        public static PiecePowerDef PieceOption(string hero, string key)
        {
            if (hero != null && PieceOptions.TryGetValue(hero, out var l)) foreach (var p in l) if (p.Key == key) return p;
            return null;
        }
        // Powers no menu offers any more. A play log can still name them, and has to replay as it was played.
        static readonly Dictionary<string, PiecePowerDef> RetiredPieces = new Dictionary<string, PiecePowerDef> {
            { "Oska Deepfang", new PiecePowerDef("dive", "Dive", true, "Once a move, after I fall two rows in all, I break up to two gems below me.") },   // out on 28 Dec, the owner's word
        };
        /// <summary>The piece power a fight's options name: the hero's own, one the menus offer, or a retired one. Null for a key that is none of them.</summary>
        public static PiecePowerDef NamedPiece(string hero, string key)
        {
            if (hero == null) return null;
            if (PiecePowers.TryGetValue(hero, out var own) && own.Key == key) return own;
            return PieceOption(hero, key) ?? (RetiredPieces.TryGetValue(hero, out var old) && old.Key == key ? old : null);
        }
        public static int DiveRows = 2, DiveGems = 2;   // Dive: the rows he has to fall in one move, and the gems he breaks
        // Longshot: whether one cast may grow more than one match of four into a five, which leaves a prism.
        public static bool LongshotPrisms = true;
        // Not const, so RulesTuning (presentation) can tune them.
        public static double SpringHeal = 0.02;   // share of each standing hero's health, at most once per resolve step
        public static double BuoyHeal = 0.1;   // the same, when the piece reaches the bottom row, once a move
        public static double BarkTake = 0.5, BarkMegaTake = 1;   // share of a plain boss hit (spikes and embers too), and of a mega, that gets through
        public static double WaterCharge = 1;   // Watering: the same as a cracked shell
        public static int GlintWait = 1;   // Glint: moves
        // Riptide (nukex) counts at most this many gems of the hero's colour (0 = no cap), so hoarding Tide cannot make the
        // biggest hit in the game (docs/abilities-new.md: 10 gems x 6 = 60x; capped, 48x).
        public static int RiptideCap = 8;
        public static double ShadeMul = 1.25;   // Shade: damage of a match touching the piece
        public static double StoneHit = 2.5;   // Stonefall: the hit for each row the piece falls, in attacks
        public static double FangBite = 2;   // Fang: the eel's bite, in attacks
        public static double SeedShield = 40;   // Seedpod: the shield of the hero whose colour matches through the seed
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
        // 18 Dec, the owner: "yes we can try both". Bosses hit harder in the run, health unchanged: 5 became 6. The owner's own
        // swaps from that day, played again at 6, end one run at 14% team health with four heroes down.
        public static double RunDmg = 6;
        /// <summary>The first four bosses: the journey, today's fight and "every boss" are made of these. The later ones are only met where they are asked for.</summary>
        public const int MainBosses = 4;
        /// <summary>The Last Folio's place in the list: a fifth boss, in Free play only, behind the Lab switch 'names'.</summary>
        public const int Folio = 4;
        public const int Run = 3;   // the usual run is the first three bosses; GameOptions.Bosses picks any other set

        // 15 Dec balance (docs/balance-proposal.md section 4, the Medium row for every boss): bosses act more often and the
        // board piece no longer replaces each boss's main board attack. Where the wait drops to 2 or the mega charges in 4,
        // grow and megaBreak come down with it so the hidden rises stay level. The traits text says the same numbers.
        // 15 Dec, second balance round (docs/balance-report-15dec-2.md): hits start lower and grow 3% an attack, so a fight that
        // drags on gets dangerous while a quick one stays safe.
        public static readonly BossDef[] Bosses = {
            new BossDef { Name = "The Hollow Colossus", El = 2, Line = "Heavy strikes on whoever hurts it most.", Rule = "topdmg",
                Traits = new[] { "Heavy: attacks every #turns moves. Its strike lands on the hero who dealt the most damage in the last #window moves. Its root slam hits one hero and freezes that hero's column for #slashthaw moves. Its sweep hits everyone.", "Every #nth attack is the Hollow Crush. It charges for #megat moves, then hits one hero as hard as #megamul strikes. Deal #megabreak% of its health while it charges to stop it.", "Shells: with Boss pieces on, its strikes can leave a shell in the struck hero's column. Match beside a shell #shellhits times to crack it and give the hero above #shellcharge charge." },
                Solo = new SoloDef { Hp = 12800, Dmg = 7, Par = 40 }, MegaBreak = 0.06, Mega = new MegaDef { Name = "Hollow Crush", Kind = "strike", Mul = 3, T = 5 },
                Hp = 11000, First = 4, Turns = 3, Strike = 12, Sweep = 7, Slash = 10, SlashThaw = 2, Grow = 1.03, Drain = 0.15, Par = 45, Pat = new[] { "strike", "slash", "sweep" },
                PieceAt = 0, RootShells = 1, Pieces = new[] { "spike", "shell" }, Spike = 1.5, Body = "#2b2338", Rim = "#5b4a78", Eye = "#c25bff" },
            new BossDef { Name = "The Rime Warden", El = 1, Line = "Freezes gems and whole columns so they cannot be swapped.",
                Traits = new[] { "Attacks every #turns moves. Frost hits the team and freezes up to #ice gems for #thaw moves. Its slash hits one hero and freezes that hero's column for #slashthaw moves.", "Every #nth attack is Whiteout. It charges for #megat moves, then hits one hero as hard as #megamul strikes and freezes up to #megaice gems. Deal #megabreak% of its health while it charges to stop it.", "Chill: on a move it doesn't attack, it can freeze one gem for #chill moves." },
                Solo = new SoloDef { Hp = 10800, Dmg = 8.5, Par = 38 }, MegaBreak = 0.05, Mega = new MegaDef { Name = "Whiteout", Kind = "strike", Mul = 3, T = 4, Ice = 4 },
                Hp = 14500, First = 4, Turns = 2, Strike = 9, Sweep = 5, Frost = 2, Ice = 5, Thaw = 3, Slash = 7, SlashThaw = 3, Grow = 1.03, Drain = 0.15, Par = 52,
                Pat = new[] { "strike", "frost", "slash", "sweep" }, PieceAt = 0, ChillThaw = 2, Pieces = new[] { "lock", "shell", "spike" }, Spike = 1.5, Body = "#1f3040", Rim = "#5aa7d6", Eye = "#bfe6ff" },
            new BossDef { Name = "The Veil Tyrant", El = 3, Line = "Silences a hero and drains every charge bar.",
                Traits = new[] { "Attacks every #turns moves. Silence empties one hero's bar and stops it filling for #hush moves. Drain takes #drainall% of each standing hero's charge.", "Every #nth attack is Void Verdict. It charges for #megat moves, then hits one hero as hard as #megamul strikes and silences them. Deal #megabreak% of its health while it charges to stop it.", "Veil: no new gems of the colour of the hero with the fullest bar fall for #veil swaps. Gems already on the board still work." },
                Solo = new SoloDef { Hp = 11600, Dmg = 7.7, Par = 40 }, MegaBreak = 0.05, Mega = new MegaDef { Name = "Void Verdict", Kind = "strike", Mul = 3, T = 4, Hush = true },
                Hp = 16000, First = 4, Turns = 2, Strike = 10, Sweep = 7, Grow = 1.03, Drain = 0.2, DrainAll = 0.2, HushMoves = 3, Par = 58,
                Pat = new[] { "strike", "silence", "drain", "strike", "veil" }, PieceAt = 3, VeilSwaps = 3, Pieces = new[] { "eye", "lock", "spike" }, Spike = 1, Body = "#331d2a", Rim = "#d0577f", Eye = "#ff9ac0" },
            new BossDef { Name = "The Cinder Swarm", El = 0, Line = "Fast, light strikes and sweeps.",
                Traits = new[] { "Fast: its first hit comes after #first moves, then it attacks every #turns moves with small strikes and sweeps.", "Every #nth attack is Wildfire. It charges for #megat moves, then hits the whole team. Deal #megabreak% of its health while it charges to stop it.", "Embers: with Boss pieces on, a sweep can light up to #embers embers. Clear one or match beside it within #emberfuse moves, or it burns the hero above it." },
                Solo = new SoloDef { Hp = 12400, Dmg = 4.8, Par = 39 }, MegaBreak = 0.06, Mega = new MegaDef { Name = "Wildfire", Kind = "sweep", Mul = 3, T = 4 },
                Hp = 14000, First = 2, Turns = 2, Strike = 8, Sweep = 5, Grow = 1.03, Drain = 0.1, Par = 90, Pat = new[] { "strike", "sweep", "strike", "strike" },
                PieceAt = 3, Pieces = new[] { "spike", "eye", "shell" }, Embers = 2, EmberBurn = 0.5, Spike = 1.5, Body = "#3a2118", Rim = "#e0703a", Eye = "#ffc46b" },
            // 30 Dec (docs/dusk-boss.md): the paper bird. Health, damage and par start as the Veil Tyrant's.
            new BossDef { Name = "The Last Folio", El = 4, Line = "Takes your heroes' names. Give them back.",
                Traits = new[] { "Attacks every #turns moves, in turn a peck at one hero and a wing beat that hits everyone.", "Every #nth attack is Final Page. Torn pages take the names of your heroes. Swap a gem of the right colour onto each page before it lands. Every hero whose page is still open is hit hard and silenced for #hush moves." },
                Solo = new SoloDef { Hp = 11600, Dmg = 7.7, Par = 40 }, MegaBreak = 0.05, Mega = new MegaDef { Name = "Final Page", Kind = "strike", Mul = 3, T = 5, Hush = true },
                Hp = 16000, First = 4, Turns = 2, Strike = 10, Sweep = 7, Grow = 1.03, HushMoves = 3, Par = 58, Pat = new[] { "strike", "sweep" },
                PieceAt = 0, Pages = 3, Pieces = new string[0], Spike = 1, Body = "#20152e", Rim = "#8a5cd0", Eye = "#f3e6c8" },
        };

        // Anger (17 Dec, the owner: "bosses should slowly ramp up their power so the game is an inevitable defeat if you
        // stall"): after RageAfter moves on one boss its hits grow by RageGrow for every move on top of Grow.
        public static int RageAfter = 35;
        // Lab 'wounded': what a hero at 0 health still hits for, and the matches of its colour (bigger ones count for more)
        // that bring it back.
        // Since 30 Dec it is on by default and every boss without a number of its own for the fight (BossTweak.Dmg) hits WoundPay times as
        // hard with it: the net wins about as much as that costs (docs/wounded-heroes.md).
        public static double WoundHit = 0.5, WoundNeed = 6, WoundPay = 1.2;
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
        // Lab 'icewall': the layers of the Rime Warden's ice wall. Each link of a chain started by a swap across it breaks one, and
        // each one left when Whiteout lands costs the target its part of CounterHit.
        public static int WallLayers = 3;
        // Lab 'lure': how many steps from the water the swarm comes down (a step may be slanting), and what Wildfire takes of full health
        // from the hero over each column with fire in it.
        public static int LureSteps = 3;
        public static double FireHit = 0.6;
        // Lab 'curtain': the share of their bar a hero gets for coming out from behind the Veil Tyrant's curtain, and what Void Verdict
        // takes of full health from each hero still behind it.
        public static double CurtainCharge = 0.25, CurtainHit = 0.7;
        public static int CurtainMost = 3;   // heroes behind them at first, at most
        // The Last Folio: the moves until the big attack lands, how many steps away the nearest gem for a page may be, and
        // what it takes of full health from each hero whose page is still open.
        public static int NameMoves = 5, NameSteps = 1;
        public static double NameHit = 0.7;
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
            new SwitchDef("shapes", "Spell shapes", "Spell shapes: a square of 4 heals that colour's standing hero. An L of 5 hits harder and makes the boss wait a move. A T or plus of 5 shields the team"),
            new SwitchDef("boosts", "Boosts", "Boosts: pick a boost when the boss drops below half health, and before each new boss"),
            new SwitchDef("revive", "Revive meter", "Revive meter: matching a fallen hero's colour fills their meter, and bigger matches fill it faster. A full meter brings them back at 25% health"),
            new SwitchDef("wounded", "Wounded heroes", "Wounded heroes: a hero at 0 health stays on the field but can't cast. If no other hero of its colour is standing, its matches still hit, at half strength. A heal or matches of its colour bring it back until the boss is angry. After that, Brann's Rekindle and the Revive meter still bring heroes back, the meter only if it is on. You lose when all five are wounded. Bosses hit 20% harder with it"),
            new SwitchDef("counter", "Boss counter", "Boss counter: the boss's mega marks six squares of the board, two by three. Break the gem on each one before the mega lands to stop it and daze the boss. Each square left costs the target a third of its full health, or every hero a sixth when the mega hits the whole team. Damage no longer stops a mega, and a full Daze meter only holds it back. On the Colossus, Colossus roots take over when on"),
            new SwitchDef("combo", "Combo meter", "Combo meter: a move's gem damage adds up beside the boss, and every link of a chain raises one damage boost. When the chain ends, the last boost counts for every gem hit of the move, and the extra lands as one last hit. Ability hits are not part of it"),
            new SwitchDef("boardcast", "Casts read the board", "Casts read the board: an ability grows with what is on the board when it goes off. Vessa hits 20% harder for each blast on the board not in a shell, up to 4. Thorne's shield is 15% bigger for each row his own piece sits down from the top, so it needs his piece on the board. The bonus shows on the hero's card before the cast"),
            new SwitchDef("specialcombo", "Hero and blast combos", "Hero and blast combos: a hero piece caught by a blast or a prism does something extra, set by its piece power. Anvil (Vessa's) breaks the plain gems around it after the gems land. Buoy and Spring (Mirel's) heal standing heroes for each gem broken. Bark (Thorne's) shields the hero above each gem broken. Light Feet (Sola's) fills every bar a little. Moth (Wren's) sets off one more blast. Temper adds nothing, since it already widens the blast. Any other power hits the boss once. Needs Hero pieces"),
            new SwitchDef("roots", "Colossus roots", "Colossus roots: while its arm is raised for the Hollow Crush, roots grow on the board, four squares at first and up to six. Break the gem on each one and the arm drops and the boss is dazed. A shoot shows where the next root may grow. Clear the root it comes from and it withers. Each root left costs the target a third of its full health. It also leaves its spikes out and places only shells"),
            new SwitchDef("spread", "Spreading embers", "Spreading embers: the Cinder Swarm lights 2 embers on the first attack of every Wildfire cycle, and every move the fire spreads to a gem next to an ember; a spark shows where it goes next. A match next to an ember puts it out, and so does clearing its gem. When Wildfire lands it takes a share of every hero's health for each ember left, shown on its intent. With no ember left it fizzles and the swarm is dazed. Damage no longer stops Wildfire, and a full Daze meter only holds it back. Only the Cinder Swarm; works without Boss pieces"),
            new SwitchDef("icewall", "Ice wall", "Ice wall: while the Rime Warden charges Whiteout, a wall of ice stands on the line between two columns or two rows. Swap two gems across it to crack it: every link of that chain, the links an ability adds too, breaks one of its 3 layers. Chains from other swaps don't touch it. Break the last layer and the Warden is dazed. Each layer left costs the target two thirds of its full health. While the wall stands it chills no gems. Damage no longer stops Whiteout, and a full Daze meter only holds it back. Takes the place of Boss counter on this boss"),
            new SwitchDef("lure", "Lure the swarm", "Lure the swarm: while the Cinder Swarm charges Wildfire, the swarm flies over the board and one square holds water. After every swap it flies one step toward the gems you swapped, slanting steps too, and leaves fire on the square it was over. Lead it over the water and it drowns, every fire goes out and the boss is dazed. If it still flies when Wildfire lands, each hero over a column with fire in it loses 60% of full health. Damage no longer stops Wildfire, a full Daze meter only holds it back, and the Swarm places no embers or other pieces. Takes the place of Boss counter and Spreading embers on this boss"),
            new SwitchDef("curtain", "Dark curtains", "Dark curtains: while the Veil Tyrant charges Void Verdict, he hides and two dark curtains fall over two columns with two or three hero pieces behind them. Swap a hero's gem sideways out of the curtain, with or without a match, and that hero is out and gets 25% of a full bar. Matching a hero behind a curtain does not free it: it falls back in from the top. With every hero out the curtains tear and the boss is dazed. Each hero still behind them when Void Verdict lands loses 70% of full health and is silenced. Damage no longer stops Void Verdict, a full Daze meter only holds it back, and the Tyrant places no pieces. Takes the place of Boss counter on this boss. Needs Hero pieces"),
            new SwitchDef("names", "The Last Folio", "The Last Folio: a fifth boss in Free play, a huge bird of torn paper. While it charges Final Page, three torn pages lie on the board, each in the colour of one of your heroes. Swap a gem of that colour onto its page, with or without a match, and the page folds up. With every page gone the attack is stopped and the bird dazed. Each hero whose page is still open is hit hard and silenced."),
            new SwitchDef("sixrows", "Six rows", "Six rows: the board is six gems high, so there is more to choose from and chains run longer. The gems are a little smaller"),
            new SwitchDef("vault", "The Sealed Vault", "The Sealed Vault: a door stands in place of the boss. Clear the nine gold squares and a lock opens, and the next nine are marked. Clear the three blue squares and the door waits longer. Five locks before the moves are up"),
            new SwitchDef("friend", "The Missing Friend", "The Missing Friend: one hero starts shut in a cage on the board, and no gem of their colour falls. Every match beside the cage or blast through it cracks it, once a link. The fifth crack sets the hero free with a full bar"),
            new SwitchDef("fourrows", "Four rows", "Four rows: the board is four gems high. Fewer choices and shorter chains, so every swap counts more. Six rows wins if both are on"),
            new SwitchDef("rallyless", "Moss: smaller Rally", "Smaller Rally: Moss's Rally fills 20% of every other hero's bar, not 30%"),
            new SwitchDef("twocolour", "Pell: two colours", "Two colours: the gem on the right of Pell's gem counts as Tide and as its own colour, so it can finish a match of each at once. A ring of water marks it and its own gem stays clear. Needs Hero pieces"),
            new SwitchDef("tideheal", "Mirel: matches heal", "High Tide heals for its matches: Mirel's High Tide heals standing heroes 10% more for each match the rising row makes right away. Pell's Cast Net no longer does and keeps its flat heal"),
            new SwitchDef("bombonce", "Tamsin: one bomb per attack", "One bomb per attack: Tamsin's Short Fuse leaves a fuse once per boss attack, as Vessa's Anvil leaves a blast. Needs Hero pieces"),
            new SwitchDef("countswap", "Tamsin: best whole swap", "Best whole swap: Tamsin's Countdown remembers your best whole swap, its chain and combo bonus included, and repeats a third of it, at least 9 and at most 20 of her attacks. Off, it repeats the hardest single hit"),
            new SwitchDef("bloomown", "Linnea: own swaps bloom", "Own swaps bloom: only matches of three made by your own swap get Linnea's Full Bloom and use it up. Falling gems and abilities do neither"),
            new SwitchDef("oskabite", "Oska: bigger bites", "Bigger bites: both bites of Oska's Ambush are three times as hard, 3 and 9 attacks, and he has 150 health, not 120. Needs Hero pieces for the bites"),
            new SwitchDef("mirelbuoy", "Mirel: stronger Buoy", "Stronger Buoy: Mirel's Buoy heals standing heroes 20% of their health, not 10%, and High Tide hits for 10x, not 5x. Needs Hero pieces for the Buoy"),
            new SwitchDef("swapcredit", "Swap credit", "Swap credit: only the first matches through either swapped gem charge bars, and later chain links don't. To make up for it, every bar needs 40% less charge"),
            new SwitchDef("freepick", "Free picks", "Free picks: any 5 heroes, and colours may repeat. Standing heroes of one colour share its damage and charge. Matches of a colour nobody has make a random hero hit, with no charge"),
            new SwitchDef("elements", "Elements", "Elements: Tide beats Ember, Ember beats Grove, Grove beats Tide, and Sun and Dusk beat each other. Hits on a boss your colour beats do 50% more, and 25% less on one that beats you. The boss page shows both"),
            new SwitchDef("wants", "Wants", "Wants: some heroes get extra charge from one trigger, such as a big match, an ally losing health or another hero casting. It is shown on the pick cards"),
            new SwitchDef("tapfire", "Tap to fire", "Tap to fire: a full bar glows and waits until you tap the hero. The cast costs no move. A drain can lower a held bar, and silence empties it"),
            new SwitchDef("teamup", "Team-up", "Team-up: each extra hero casting on the same move adds 25% damage (15% with Tap to fire). Three or more add one shared hit"),
            new SwitchDef("break", "Break meter", "Daze meter: abilities fill it, and with Elements on so do hits the boss is weak to. When it is full the boss's next attack is delayed and it takes 50% more damage for 2 moves. A charging mega stops, unless marks or roots are left to clear"),
            new SwitchDef("pieces", "Boss pieces", "Boss pieces: in place of some attacks, the boss puts pieces on the board. Each boss has its own set of spikes, shells, eyes and locks. The boss page says what each does and how to clear it"),
            new SwitchDef("fusion", "Special fusion", "Special fusion: swap two special gems that can move to combine them. Two blasts clear a cross three wide. A blast and a prism turn every gem of the blast's colour into blasts and set them off. Two prisms clear every gem not in a shell"),
            new SwitchDef("swapplaces", "Swap places", "Swap places: drag a hero card onto its neighbour to swap their slots and columns. It costs a move and works once before each boss attack"),
            new SwitchDef("bonds", "Hero bonds", "Hero bonds: each hero has a partner. Seated next to each other, both abilities are 10% stronger. The pick cards show the partner"),
            new SwitchDef("heropieces", "Hero pieces", "Hero pieces: each hero is also a gem with their face on the board, from its first ability on. Its piece power works where it sits, or when it is cleared. A cleared piece comes back on a random gem of its colour, or among the next 5 new gems if there is none. Clearing a hero piece next to another gives both extra charge"),
            new SwitchDef("hpstart", "Pieces start on the board", "Pieces start on the board: with Hero pieces on, each hero in the fight has its piece on a gem of its colour before the first move, instead of after its first cast"),
            new SwitchDef("hpcharge", "Pieces charge only when matched", "Pieces charge only when matched: with Hero pieces on, once a hero's piece is on the board, only matches through it charge that hero, a fifth of the bar each. Plain gems of its colour no longer do"),
            new SwitchDef("boardonly", "Board-only abilities", "Board-only abilities: abilities that only change the board (Lio's Overgrowth, Wren's Eclipse, Mirel's wave and Garro's Sunforge) skip their own hit on the boss. The gems they clear still deal damage"),
            new SwitchDef("chaintaper", "Long chains charge less", "Long chains charge less: from the fourth link of a chain on, each link fills ability bars 70% as much as the one before, never under a quarter of normal. Damage grows as usual"),
            new SwitchDef("fuselink", "Special gems reach for each other", "Special gems reach for each other: two special gems side by side lean together with an arc of light, and combining them is a bigger moment. The damage is the same"),
            new SwitchDef("fuseleft", "Two blasts leave one behind", "Two blasts leave one behind: when you combine two blasts, one blast stays where they met. The chain that follows can still set it off"),
            new SwitchDef("quickchain", "Long chains speed up", "Long chains speed up: the first three links of a chain keep their pace, later ones come faster, down to 60% of the time, and the last one lands at full length. The damage is the same"),
            new SwitchDef("noblastchain", "Blasts do not chain", "Blasts do not chain: a blast or prism caught by another one is cleared like a plain gem and does not go off"),
            new SwitchDef("banishkeep", "Eclipse keeps Dusk gems", "Keep Dusk gems: Wren's Eclipse stops her colour falling but breaks nothing, so the Dusk gems already on the board stay until you match them"),
            new SwitchDef("preview", "Next-gem preview", "Next-gem preview: a thin row above the board shows the next gem to fall in each column"),
        };

        public static readonly SwitchDef[] Contracts = {
            new SwitchDef("sooner", "Boss acts sooner", "Every boss countdown starts one move shorter, never below 1"),
            new SwitchDef("halfheal", "Heals do half", "Heals and revives restore half as much health, and so does the heal boost"),
            new SwitchDef("bench", "Bench your first hero", "The hero in the first slot sits out: you fight with four"),
            new SwitchDef("bosshp", "Boss +30% health", "The boss has 30% more health"),
        };
        public const int ConMax = 2;
        public const double ScoreBase = 100000;

        // Elements: ElBeats[a] = the colour a beats. Sun and Dusk beat each other, so both ways are x1.5.
        public static readonly int[] ElBeats = { 2, 0, 1, 4, 3 };
        public static double ElMul(int hc, int bc) => ElBeats[hc] == bc ? 1.5 : ElBeats[bc] == hc ? 0.75 : 1;
        static readonly HashSet<string> AmtPow = new HashSet<string> { "selfshield", "riposte", "bash", "shield", "burn", "nukex", "lastx", "healx", "siphon", "surge", "stoke", "swell", "castnet", "wall", "gate", "hightide" };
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
        /// <summary>How low and how high a board may be. Below four a column match is barely possible.</summary>
        public const int RowsLeast = 4, RowsMost = 7;
        public const double Cine = 1.2, CineHit = 0.3;
        // Seconds between resolve steps, and between steps while primed specials wait to fire one at a time. Not const, so
        // RulesTuning (presentation) can tune the special step.
        public static double StepT = 0.33, SpecialStepT = 0.33;
        // Lab 'quickchain': each link after the third takes this much less of the step, never under the floor.
        public static double QuickStep = 0.1, QuickFloor = 0.6;
        // Lab 'fuselink': seconds from a fusion to the next link: the gems pull together, a short hush, the burst, then the fall.
        public static double FuseStepT = 1.0;
        public const int VaultSide = 3, VaultStrike = 2, VaultGlass = 3;   // The Sealed Vault: a marked area is this many squares wide and high, and an ability clears this many of them; squares of an hourglass
        public const double FreeBeat = 1.0;   // Lab 'friend': seconds between the cage breaking and the freed hero's attack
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
        public const int PieceMax = 3, PieceFuse = 3, ShellHits = 2, EmberFuse = 2, CageHits = 5;
        public static double ShellCharge = 1;

        // Heroes whose painted set (figure and poses) is not whole yet. Their rules, words and effects are in, and a test or the Lab can put them in a fight,
        // but no menu offers them. They stand last in their colour. Take a name out when the figure is in Art/Cutscenes and the poses in Resources/Poses (HeroKitTests checks both ways).
        public static readonly string[] NoFigureYet = { };
        /// <summary>How many heroes of a colour the menus offer: all but the last ones that still wait for their picture.</summary>
        public static int Offered(int c) { int n = Heroes[c].Length; while (n > 0 && System.Array.IndexOf(NoFigureYet, Heroes[c][n - 1].Name) >= 0) n--; return n; }

        // Bonds: each hero names the same-rank hero of the next colour as its partner, never one the menus don't offer.
        public static HeroDef PartnerOf(int c, int p) { var row = Heroes[(c + 1) % 5]; return p < Offered((c + 1) % 5) ? row[p] : row[p % 3]; }

        public static readonly string[] FeatTxt = { "Win without this hero falling", "Fire this ability 3 times in a win", "Land the killing blow with this ability" };
    }
}
