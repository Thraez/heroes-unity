// Fight state. Field names follow the JS object `g` in heroes.html so the two stay easy to compare side by side.
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Heroes.Logic
{
    // One team slot: a pick in that slot's colour, or a (colour, pick) pair with the freepick switch.
    public struct TeamPick
    {
        public int C, Pick; public bool IsPair;
        public static TeamPick Of(int pick) => new TeamPick { Pick = pick, C = -1 };
        public static TeamPick Pair(int c, int pick) => new TeamPick { C = c, Pick = pick, IsPair = true };
        public static TeamPick[] Picks(params int[] p) { var t = new TeamPick[p.Length]; for (int i = 0; i < p.Length; i++) t[i] = Of(p[i]); return t; }
    }

    // Lab switches: features under test, off by default.
    public sealed class Lab
    {
        public bool shapes, boosts, revive, swapcredit, elements, freepick, @break, wants, tapfire, teamup, pieces, fusion, preview, swapplaces, bonds, heropieces;
        // Board only (15 Dec): the new board-changing abilities (Data.IsBoardKind) skip their own boss hit, so "board only"
        // can be compared with "both".
        public bool boardonly;
        // Variants to try against runaway chains (15 Dec, docs/variants-15dec.md). All off by default.
        public bool chaintaper, noblastchain, banishkeep;
        // Hero piece variants: they do nothing unless 'heropieces' is on too.
        // hpstart: the five pieces are on the board from the first move, instead of arriving after their hero's first cast.
        public bool hpstart, hpcharge;
        // Wounded heroes (17 Dec, the owner's question): a hero at 0 health stays and fights at half strength without its
        // ability, until a heal or Data.WoundNeed matches of its colour bring it back. Five wounded heroes is still a loss.
        public bool wounded;
        // fuseleft (22 Dec, round 4 item 2): a blast + blast fusion leaves one blast where the two met.
        public bool fuseleft;
        // Boss counter (17 Dec, the owner: "this thing will kill you in X amount of moves unless you do this action"): a mega
        // marks squares to clear before it lands, in place of damage to deal. See Rules.CounterClear.
        public bool counter;
        // Combo finish (17 Dec, the owner: "total damage unmultiplied and a growing multiplier"): everything the board hits for in
        // a move goes in one pot at plain strength, and the multiplier of the last link counts for all of it. See Rules.ComboEnd.
        public bool combo;
        // Three ideas being tried (17 Dec, the owner: "build all of the 6 ideas ... but make it toggleable to begin with").
        // boardcast: Vessa and Thorne cast stronger for what is on the board. See Rules.CastBonus.
        // specialcombo: a hero piece caught by a blast or a prism does something extra. See Rules.PieceCombos.
        // roots: the Colossus's mega grows roots to clear, in place of damage to deal. See Rules.MarkCounter.
        public bool boardcast, specialcombo, roots;
        // spread (18 Dec, the owner: "Drop it, try spreading embers"): the Cinder Swarm's embers spread every move, and Wildfire
        // takes a share for each one left. See Rules.SpreadOn.
        public bool spread;
        // icewall (22 Dec): Whiteout is an ice wall on the line between two columns or two rows. Only a swap across that line
        // cracks it, once for each link of its chain. See Rules.WallOn.
        public bool icewall;
        // lure (29 Dec, round 6): while Wildfire charges, the Cinder Swarm flies over the board and follows the player's swaps. Lead it
        // into the water. See Rules.LureOn.
        public bool lure;
        // curtain (29 Dec, round 6): while Void Verdict charges, the Veil Tyrant hides hero pieces behind two dark curtains, each over a
        // column. Bring them all out. See Rules.CurtainOn.
        public bool curtain;
        // names (30 Dec, docs/dusk-boss.md): Free play shows a fifth boss, The Last Folio. The rules never read it: his own rule comes with
        // BossDef.Pages. While his big attack charges, pages lie on the board, each wanting a gem of one hero's colour. See Rules.NamesOn.
        public bool names;
        // sixrows, fourrows (31 Dec): the height of the board (docs/board-sizes.md), to try in Free play. A level says it itself, with GameOptions.Rows.
        public bool sixrows, fourrows;
        // friend (31 Dec, The Missing Friend): one hero starts shut in a cage on the board. No gem of its colour falls until the cage is broken. See Rules.CageHero.
        public bool friend;
        // vault (31 Dec, The Sealed Vault): Free play is a door to open in place of the boss. See Rules.StartVault.
        public bool vault;
        // quickchain (22 Dec, round 1 bet 4): from the fourth link the steps of a chain get shorter. Only the pace; every result is the same.
        public bool quickchain;
        // fuselink (round 1 bets 1 and 2): touching specials reach for each other and a fusion is an event. The rules only give the fusion's own link time to play.
        public bool fuselink;
        // Chapter holds (22 Dec, Presentation/Data/ChapterData.cs): a chapter fight keeps back what it has not shown yet.
        // noblasts: matches of 4 and 5 leave nothing. noprisms: a match of 5 leaves a blast. nocasts: bars never fill.
        // nomega: the boss never charges a mega. nochill: the Rime Warden's chill between its attacks is off.
        public bool noblasts, noprisms, nocasts, nomega, nochill;
        // Kit changes to try (28 Dec, docs/hero-roster.md). See KitTrials.cs.
        // rallyless: Moss's Rally fills 20% of the other bars, not 30%.
        // tideheal: Cast Net's extra healing for each match goes to High Tide, for the matches the rising row makes.
        // twocolour: the gem under Pell's Tide Pool counts as Tide and as its own colour.
        // bombonce: Tamsin's Short Fuse leaves a bomb once per boss attack, as Vessa's Anvil leaves her blast.
        // bloomown: only the matches the player's own swap makes get Linnea's Full Bloom and use it up.
        // countswap: Tamsin's Countdown repeats a third of the best whole swap, not the hardest hit.
        // oskabite: Oska's two Ambush bites do 3 and 9 attacks, not 1 and 3, and he has 150 health, not 120.
        // mirelbuoy: Mirel's Buoy heals 20%, not 10%, and High Tide hits for 10 attacks, not 5.
        public bool rallyless, tideheal, twocolour, bombonce, bloomown, countswap, oskabite, mirelbuoy;
        public static Lab Parse(string list)
        {
            var l = new Lab();
            foreach (var k in (list ?? "").Split(','))
            {
                var f = typeof(Lab).GetField(k.Trim());
                if (f != null && f.FieldType == typeof(bool)) f.SetValue(l, true);
            }
            return l;
        }
        public Lab Clone() => (Lab)MemberwiseClone();
    }

    public sealed class GameOptions
    {
        public int Seed;
        public TeamPick[] Team;
        public string Mode;            // "moves" (default) or "timed"
        public Lab Lab;
        public string[] Contracts;
        public int? Boss;              // null: the run of three; else one boss fight
        // A set of bosses fought one after another in their fixed order. Null or empty: Boss decides. One entry is the same
        // as Boss with that number.
        public int[] Bosses;
        // Bosses are fought in the order they are given in. Off: always in the order of Data.Bosses.
        public bool InOrder;
        public int Level = 1, Rank;
        // Per-hero ability variants for this fight (the Lab's ability switch), matched by hero name. Null or empty: every
        // hero uses its data. The rules data is never written; the hero gets its own copy.
        public AbilityPick[] Abilities;
        // The same for piece powers: the key of one of Data.PieceOptions, by hero name. Null or empty: every hero has the
        // power in Data.PiecePowers.
        public PiecePick[] Pieces;
        // Each boss of this fight in its own numbers, in fight order (the chapter's shorter fights). Null: the boss's data.
        public BossTweak[] Tweaks;
        // Rows of the board, Data.RowsLeast to Data.RowsMost; 0: five. It is always five columns wide, one under each hero.
        public int Rows;
        // A level without a boss: a door to open before it shuts for good. Null: a fight. See Rules.StartVault.
        public VaultOpt Vault;
    }

    /// <summary>The Sealed Vault. Keys marked 3x3 areas, one after another: every square of one has to be cleared once, in any order. The
    /// door has one clock: Moves at the start, and a lock adds Key moves to it. Each area brings an hourglass, three squares outside it:
    /// clear all three and the clock gets Extra moves (0: no hourglass). Glasses turned are the second star. Par is what the third star allows (0: Keys times three).</summary>
    public sealed class VaultOpt { public int Moves = 6, Keys = 5, Key = 2, Extra = 3, Glasses = 3, Par; }

    public sealed class VaultState
    {
        public int Moves, Keys, Got, Key, Extra, Glasses;
        public int Turned;        // hourglasses turned so far
        public List<int> Area;    // the squares still to clear
        public List<int> Glass = new List<int>();   // what is left of the hourglass. Empty: turned
        public int At = -1;       // the top left square of the marked area
        public Rng Rnd;
    }

    /// <summary>One boss's numbers for one fight, in place of its data. 0 and null keep the data's. Par is the moves its part of the third star allows.</summary>
    public sealed class BossTweak { public double Hp, Dmg; public int Par; public string[] Pat; }

    /// <summary>One hero's ability for one fight, in place of its data. Need 0 keeps the hero's own bar size.</summary>
    public sealed class AbilityPick { public string Hero; public SpDef Sp; public double Need; }

    /// <summary>One hero's piece power for one fight, by key (Data.PieceOptions).</summary>
    public sealed class PiecePick { public string Hero, Key; }

    public sealed class ShieldSrc { public string Key; public double Val; }

    public sealed class Hero
    {
        public int C, Slot, Pick, R;
        public int Start;             // the slot it started the fight in: Swap places moves Slot, never this
        public string Name, Passive, Want;
        public double Hp, Max, Atk, Need, Charge, Shield, Rev;
        public SpDef Sp;
        public PiecePowerDef Power;   // the piece power picked for this fight, or null for the one in Data.PiecePowers (Rules.PowerOf)
        public int Shots;             // Longshot (Lio): matches that will still grow by a gem
        public int Blooms;            // Full Bloom (Linnea): matches of three that will still leave a blast
        public bool ShotPrism;        // this cast has already grown a four into a five
        public int Blocks;            // Shield Bash (Orrin): attacks he blocked since his last cast
        public bool CoverUsed;        // Cover, his piece: spent until his next cast
        public bool Queued, Bench;
        public int Hush, Downs, Fires, HeldAt;
        // Tap to fire: gems of this hero's colour matched in the move that filled its held bar (Rules.Matched, AddCharge).
        public int Trig;
        public List<ShieldSrc> ShSrc = new List<ShieldSrc>();   // insertion order, like JS object keys
        public HeroDef Base => Data.Heroes[C][Pick];
    }

    public sealed class BossState
    {
        public BossDef D;
        public double Hp, Max, Brk, BrkMax, Mdmg;
        public int Timer, N, NN, Target, MegaNeed, Pn;
        public int From;   // g.made when this boss came, so its anger counts the moves made on it
        public string Kind, Alt, Pk;
        public bool Broken;
        // The cells a planned frost attack will ice, picked when the attack is planned (Rules.PlanAttack) so the view can
        // mark them before the hit; null when the planned attack is not frost. The hit ices these cells, skipping any that
        // are already iced by then, and still keeps MinPlays plays open.
        public List<int> Frost;
        // Lab 'roots': where the next root grows, and the root it grows from; -1 when nothing can.
        public int RootTo = -1, RootFrom = -1;
        // Lab 'counter': the marked squares the charging mega still has, or null. MegaNeed and Mdmg then count squares, not damage.
        public List<int> Marks;
        // Lab 'icewall': the line the ice wall stands on while the mega charges, or -1. 0 to 3: right of that column. 4 to 7: under
        // row 0 to 3. MegaNeed and Mdmg then count its layers, not damage.
        public int Wall = -1;
        // The wall came down in the move being played: the Warden chills no gem at its end.
        public bool WallFell;
        // Lab 'lure': the square the swarm is over and the square with the water while the mega charges, else -1; and the squares it has set on fire.
        public int Swarm = -1, Well = -1;
        public List<int> Fires;
        // Lab 'curtain': the columns behind a curtain while the mega charges (a bit each), the heroes whose piece is behind one, and
        // the heroes who already got their charge for coming out this time.
        public int Curtain, Behind, Freed;
        // Lab 'names': the squares the open pages lie on, and beside each the slot of the hero whose name it took. null: none came down.
        public List<int> Pages, PageOf;
    }

    // A clear an ability asked for, done by the next resolve step and paid like gems a blast takes. Kind 5: every gem of
    // colour K (shatter). Kind 6: the bottom N rows (wash). Kind 1: the row and column of At, as a blast (Short Fuse). Kind 7: the gems in Cells (Afterimage, Dive); with Plain set, only
    // those that are plain when it happens. Fang: it is the bite of Halda's eel, and its blast event says so. At is the cell the effect starts from. Cells is never changed once it is set.
    public sealed class Pop { public int At, Kind, K, N; public List<int> Cells; public bool Plain, Fang; }
    public sealed class Res { public double T; public int Chain; public int A = -1, B = -1; public double Raw; public int RawBy = -1; public bool Swap, Fuse, Cross; public List<Pop> Pops; public List<int> Cut; public List<(int j, int slot)> Fangs, Moths, Bursts; public List<(int j, int slot, List<int> cells)> Afters; }
    public sealed class Cine { public int C, Slot, Id; public double T; public bool Hit; }
    // Cap, Need, Got and Extra are Stoke's (kind "stoke"): every Need gems of colour C matched while it burns add one
    // tick, at most Cap extra ticks. Cap 0 is a plain Kindle burn.
    public sealed class Burn { public double Per; public int Left, C, Slot, Cap, Need, Got, Extra; }
    // A ramp ability in flight (docs/abilities-new.md, 15 Dec): cast by H, it counts gems of colour C matched (N, at most
    // Cap) until Left more player moves have ended. Kind "surge" pays Per x attack x N to the boss when it ends; kind
    // "swell" heals the team Per of its health for each gem as it is counted. Born is g.made at the cast: the move in
    // play then is not one of the window's moves.
    // Kind "wall" (Thorne) shields the hero over each matched gem for Per, at most Cap per hero per move: Got is what each slot
    // got in move GotMade. Kind "kiln" (Vessa) counts the blasts that go off (N, at most Cap) and ends in one hit of Base plus
    // Per for each, in attacks.
    // Kind "countdown" (Tamsin): Top is the hardest hit the boss took while it runs, before the boss's own multipliers; it
    // lands again when the window ends, at least Base and at most Cap attacks of hers. N is that hit in whole attacks, for show.
    // With Lab 'countswap' Per is the share it repeats and Top that share of the best whole swap; Swaps counts the player's swaps
    // since the cast, Kept is the one it holds (0: none yet), Late says the swap it was cast in has not settled.
    // Kind "doublestep" (Sola): N is 1 while this move's free swap is ready and 0 once it is used (Rules.FreeSwapReady).
    public sealed class Ramp { public string Kind; public Hero H; public int C, N, Cap, Left, Moves, Born; public double Per, Base, Top; public double[] Got; public int GotMade = -1; public int Swaps, Kept; public bool Late; }
    // What the last main ability did, for Quill's Reread: who cast it, and the damage (before the boss's own multipliers),
    // healing (a share of health, and a flat part) and shields (by slot) it has given so far. An ability that pays later (a
    // burn, a wave) adds to it as it pays, for as long as it is the last one.
    public sealed class CastLog { public string By, Kind; public int Slot; public double Hit, Heal, Flat; public double[] Sh = new double[5]; }
    public sealed class Ban { public int C, Left; }
    // Sunspot (Dawn, docs/abilities-new.md "Two more ideas"): Cell is lit for Left more player moves; each match group
    // through it makes the boss wait one more move, Uses more times at most. Slot is the caster's, Born is g.made at the
    // cast (the move in play then is not one of the lit moves, as for a ramp).
    public sealed class SunMark { public int Cell, Left, Uses, Slot, Born; }
    // Spark (Lab 'spread', embers only): the side this ember spreads to after this move (0 up, 1 right, 2 down, 3 left), or -1.
    // It rides on the piece, so it falls with the gem and goes out with the ember.
    public sealed class Piece { public string K; public int N; public int Spark = -1; }
    public sealed class TeamupMember { public Hero H; public double Base; }
    public sealed class Teamup { public int Made; public List<TeamupMember> M = new List<TeamupMember>(); }

    public sealed class Group { public int K; public List<int> Cells; public string Shape; }

    public sealed class Game
    {
        public bool single;
        public BossTweak[] tweaks;     // GameOptions.Tweaks, or null
        public int[] fights;           // the bosses of this fight, as places in Data.Bosses, in order; stage counts through it in a run
        public int seed;
        public int level = 1, rank;    // what the team was raised to for this fight (GameOptions, clamped); saved results go under them
        public double t;
        public bool over, won;
        public List<GameEvent> ev = new List<GameEvent>();
        public Res res;
        public Cine cine;
        public int cineN;
        public List<int> queue = new List<int>();
        public int GR = 5;
        public int friend = -1, freed = -1;   // Lab 'friend': the slot still in the cage, and the move that let it out (-1: none)
        public VaultState vault;               // a level without a boss
        public double freeT;                   // the beat after the cage breaks: nothing moves on while the hero steps out
        public int[] gems, sg, ice;
        public bool[] prime;    // specials set off but waiting their turn: one fires per resolve step
        public Piece[] piece;
        public Hero[] team;
        public int stage;
        public BossState boss;
        public List<Burn> burns = new List<Burn>();
        public List<Ramp> ramps = new List<Ramp>();
        public CastLog last;             // the last main ability used, Reread itself left out
        public int netMove = -1;         // the move (turn) Pell's Cast Net last sorted the board in
        public SunMark sun;              // Dawn's Sunspot while it is lit, else null
        public int[] own = new int[5];   // gems matched per colour in the move in play (cleared when the next move starts)
        public int links;                // resolve steps since the last swap, the cascades of its casts included (Data.MoveLinkMax)
        public bool moveOpen;            // a player move is resolving: when the board settles, the ramps count it
        public int hex;
        public double dealt;
        public int specials;
        public string offerWhy = "";
        public string mode;
        public int made, ticks, pendTick;
        public int turn;            // made, but a Double Step's free swap and the paid one after it are one turn: the once a move limits read this
        public bool pair;           // a free swap has opened a turn, and its paid move has not come yet
        public double tickT, rush;
        public double rushMax;      // the rush's length when it started (or was topped up), for a countdown bar
        public double rushRest;     // grace after each resolve, from the rush ability's Rest
        public double rushWait;     // grace left before the rush clock runs again
        public double rushGrace;    // grace the whole rush may still use (RushGraceShare of its length), so it always ends
        public bool frozen, forge;  // frozen: the boss is frozen for the whole rush (true from the cast until the rush ends)
        public Ban ban;
        public double atkMul = 1;
        public bool chainB;
        public string[] offer;
        public int offers, pendingOffers;
        public List<string> boosts = new List<string>();
        public int vuln;
        public double[] mv = new double[5];
        public List<double[]> hist = new List<double[]>();
        public int breaks, megaLanded, megaFizz, maxChain;
        // Lab 'combo': the plain damage of the move so far, what of it has already landed, its multiplier, its links, and
        // the hero and colour that hit last.
        public double potBase, potDealt, potMul = 1; public int potLinks, potSlot = -1, potC;
        public double bestHit;
        public bool fell;
        public int stars, par;
        public Lab lab;
        public int revives;
        public List<int> hurtNow = new List<int>();
        public Teamup tu;
        public int teamups, finishers, fusions, spells;
        public Dictionary<string, int> byShape = new Dictionary<string, int>();
        public Dictionary<string, int> pst = new Dictionary<string, int> { { "placed", 0 }, { "exploded", 0 }, { "defused", 0 }, { "hits", 0 }, { "cracked", 0 }, { "eyes", 0 }, { "locks", 0 }, { "full", 0 } };
        public HashSet<string> con = new HashSet<string>();
        public int nCon;
        public double score;
        public bool spUsed;
        public int moveStage;   // the boss the player's move in play started against (Rules.StartMove)
        public double dmgMul = 1;
        public Rng rnd;
        public int[] next;
        public int? stash;     // the stashed gem's colour, or null
        public int killer = -1;
        // Hero pieces (switch 'heropieces', HeroPieces.cs); the arrays and the list are null while the switch is off.
        public int[] hpc;           // the hero slot whose piece sits in each cell, or -1
        public List<int> hpq;       // slots whose piece is off the board, in the order they were cleared
        public int[] hpIn;          // for a queued slot: its piece is this many new gems away (1: the next one), or 0 while not on its way
        public int[] hpFires;       // how often each slot's piece power worked
        public int hpStepMade;      // the move (turn) Sola's free step was last used on
        public int hpGlint;         // the boss attack (GlintMark) Dawn's Glint last delayed
        public List<int> fuses = new List<int>();   // Short Fuse (Tamsin's piece): the spaces that blast with the next swap
        public List<int> seeds = new List<int>(), newSeeds = new List<int>();   // Seedpod (Linnea's piece): the spaces a match can open, and those left by the move in play, which wait for the next swap
        public int hpAnvil;         // the same mark for the last blast Vessa's Anvil left
        public int hpFuse;          // the same mark for the last bomb Tamsin's Short Fuse left, with Lab 'bombonce'
        public int[] hpDive;        // Dive: rows each slot's piece has fallen in move hpDiveMove, or -1 once it has dived
        public int hpDiveMove;
        public bool[] hpLow;        // Buoy: each slot's piece stood in the bottom row at the last look
        public int[] hpLowMove;     // and the move (turn) it last healed in
        public int hpAmbush;        // Ambush: bit s set while slot s's shark waits for the player's next swap
        public int hpMove;          // the move (turn) that hpPaid and hpJoint are about
        public bool[] hpPaid;       // slots that had their side by side charge this move
        public bool hpJoint;        // the joint hit landed this move
        public int hpTopMove;       // the move (turn) that the biggest match below is about
        public double hpTop, hpTopSeen;         // Ditto: that match's hit before the boss's own multipliers, and the damage it did
        public int hpTopC, hpTopSlot;           // and its colour and the hero who hit
        public int hpTeams, hpJoints;           // side by side groups paid, and joint hits
        public int hpRests, hpWaits;            // rests, and rests after which a living hero's piece still had to wait
        public double endT;

        public void Pst(string k, int add = 1) { pst.TryGetValue(k, out var v); pst[k] = v + add; }
    }

    // One thing that happened, for presentation to play back. Fields keep the order the JS rules wrote them in.
    public sealed class GameEvent
    {
        public readonly string T;
        public readonly List<KeyValuePair<string, object>> Fields = new List<KeyValuePair<string, object>>(6);
        public GameEvent(string t) { T = t; }
        public GameEvent Add(string k, object v) { Fields.Add(new KeyValuePair<string, object>(k, v)); return this; }
        public bool Has(string k) { foreach (var f in Fields) if (f.Key == k) return true; return false; }
        public object Get(string k) { foreach (var f in Fields) if (f.Key == k) return f.Value; return null; }
        public int Int(string k) { var v = Get(k); return v is int i ? i : v is double d ? (int)d : 0; }
        public double Num(string k) { var v = Get(k); return v is int i ? i : v is double d ? d : 0; }
        public bool Bool(string k) => Get(k) is bool b && b;
        public string Str(string k) => Get(k) as string;
        public IReadOnlyList<int> Ints(string k) => Get(k) as IReadOnlyList<int>;
        public override string ToString() { var sb = new StringBuilder(); Js.Write(sb, this); return sb.ToString(); }
    }

    // Text forms shared with the JS trace dumper (Tools/parity/trace.cjs): whole numbers print as decimals, any other
    // number as the hex of its 64 bits, so two logs are equal only if every value is bit-for-bit equal.
    public static class Js
    {
        public static string NumStr(double v)
        {
            if (v == System.Math.Floor(v) && System.Math.Abs(v) < 9007199254740992.0) return ((long)v).ToString(CultureInfo.InvariantCulture);
            return System.BitConverter.DoubleToInt64Bits(v).ToString("x");
        }
        public static void Write(StringBuilder sb, GameEvent e)
        {
            sb.Append("t=").Append(e.T);
            foreach (var f in e.Fields) { sb.Append(' ').Append(f.Key).Append('='); Val(sb, f.Value); }
        }
        public static void Val(StringBuilder sb, object v)
        {
            switch (v)
            {
                case null: sb.Append("null"); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case int i: sb.Append(i.ToString(CultureInfo.InvariantCulture)); break;
                case double d: sb.Append(NumStr(d)); break;
                case string s: sb.Append(s); break;
                case IReadOnlyList<int> li: sb.Append('['); for (int k = 0; k < li.Count; k++) { if (k > 0) sb.Append(','); sb.Append(li[k].ToString(CultureInfo.InvariantCulture)); } sb.Append(']'); break;
                default: sb.Append(v.ToString()); break;
            }
        }
    }

    // The seeded generator from heroes.html (mulberry32): 32-bit integer maths, Math.imul semantics.
    public sealed class Rng
    {
        int s;
        public Rng(int seed) { s = seed; }
        public double Next()
        {
            unchecked
            {
                s = s + 0x6D2B79F5;
                int t = (s ^ (int)((uint)s >> 15)) * (1 | s);
                t = (t + (t ^ (int)((uint)t >> 7)) * (61 | t)) ^ t;
                return (uint)(t ^ (int)((uint)t >> 14)) / 4294967296.0;
            }
        }
        public int State => s;
    }
}
