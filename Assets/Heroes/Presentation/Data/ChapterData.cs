using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>One boss of a chapter fight in the chapter's own numbers. The boss's data is not touched.</summary>
    [Serializable]
    public sealed class ChapterBoss
    {
        [Range(0, 3), Tooltip("0 Colossus, 1 Rime Warden, 2 Veil Tyrant, 3 Cinder Swarm.")] public int boss;
        [Min(1), Tooltip("Its health in this fight.")] public double hp = 3000;
        [Min(0), Tooltip("How hard it hits: the damage multiplier of a single fight (the Colossus's own is 7).")] public double dmg = 3;
        [RuleWord(RuleWords.Pattern), Tooltip("Its attacks in turn. Use only what the chapter has shown: strike hits one hero, sweep hits all five.")] public string[] pattern = { "strike", "sweep" };
        [Tooltip("Key of the Lab switch with this boss's own board rule (roots, icewall, spread), on in this fight. Empty: none of its own.")] public string rule = "";
    }

    /// <summary>One way at a fork: one boss, the question it asks and what is different. Stars and the rest stand on the step, the same for both ways.</summary>
    [Serializable]
    public sealed class ForkSide
    {
        [Tooltip("Key of what is saved of this side. Do not change it once the chapter is out.")] public string id;
        [Tooltip("The boss, with its own numbers.")] public ChapterBoss boss = new ChapterBoss();
        [TextArea(1, 2), Tooltip("The question this boss asks, in one short sentence.")] public string ask;
        [Tooltip("What makes this fight different, in about 20 letters.")] public string twist;
        [Tooltip("Key of one contract (sooner, halfheal, bench, bosshp), or empty.")] public string contract = "";
    }

    /// <summary>One fight of the chapter.</summary>
    [Serializable]
    public sealed class ChapterFight
    {
        [Tooltip("Key of the saved stars. Do not change it once the chapter is out.")] public string id;
        [Tooltip("The name on the path and over the results. Keep it to about 16 letters.")] public string name;
        [TextArea(1, 2), Tooltip("The one line on the path that says what is new.")] public string news;
        [TextArea(1, 2), Tooltip("The one line shown in the fight when the new thing first appears. Empty: nothing is shown.")] public string teach;
        [Tooltip("What that line points at, and when it comes: swap, blast, prism, fuse, piece, cast, marks, wall, weak, daze, iced, bars, bosspiece, cage, hurt, next, silenced, veil. Empty: nothing.")] public string point;
        [Tooltip("The bosses, fought in a row. Keep them in the order of the boss list.")] public ChapterBoss[] bosses = { new ChapterBoss() };
        [Tooltip("The player picks the team. Off: the team below is used.")] public bool freeTeam;
        [Tooltip("Hero pick (0 to 3) per colour when the team is fixed.")] public int[] team = { 0, 0, 0, 0, 0 };
        [Tooltip("Rules switches that are on (keys of the Lab). Every other switch is off, whatever the player has set.")] public string[] on = new string[0];
        [Tooltip("What is held back because the chapter has not shown it yet: noblasts, noprisms, nocasts, nomega, nochill.")] public string[] held = new string[0];
        [Tooltip("Key of one contract (sooner, halfheal, bench, bosshp), or empty.")] public string contract = "";
        [Tooltip("The board of the first try, so the new thing can be made at once. 0: a board from the range.")] public int firstSeed;
        [Min(1), Tooltip("Boards of the other tries are drawn from this range.")] public int seedFrom = 1;
        [Min(1)] public int seedTo = 999999999;
        [Min(1), Tooltip("The moves the third star allows.")] public int starMoves = 20;
        [Tooltip("Leaves out the box left of the boss that tells its trait, so an early fight shows one new thing at a time. The next-attack box stays.")] public bool hideTrait;
        [Tooltip("Marked hard on the path before you enter.")] public bool hard;
        [Tooltip("Slugs of the heroes this fight can bring. Of those the player does not have yet, one left joins and several left are a choice of one. Not on a special level: it brings heroes with its stars only.")] public string[] joins = new string[0];
        [Tooltip("The two ways of a fork. Empty: a plain fight. A fork's own list of bosses is not used.")] public List<ForkSide> sides = new List<ForkSide>();

        [Tooltip("The bosses above come in the order the player chose them at the forks of this chapter; those never chosen come last.")] public bool wayOrder;

        [Range(0, 7), Tooltip("Rows of gems on the board, 4 to 7. 0: five, as always (docs/board-sizes.md).")] public int rows;

        [Tooltip("The place of a special level: pass, flood or prison. Its painting stands behind the boss (UI/ui-place-...) and its badge on the path (UI/ui-badge-...). Empty: the boss's own.")] public string place = "";

        [Tooltip("A level without a boss: The Sealed Vault. No locks: a fight.")] public ChapterVault vault = new ChapterVault();
        public bool IsVault => vault != null && vault.locks > 0;

        public bool IsFork => sides != null && sides.Count > 1;
        /// <summary>One way of a fork as a plain fight: the step's stars and switches, this side's boss. It is saved under the side's own key.</summary>
        public ChapterFight Side(int n)
        {
            var s = sides[n];
            return new ChapterFight { id = s.id, name = name, news = s.ask, teach = teach, point = point, bosses = new[] { s.boss }, freeTeam = freeTeam, team = team, on = on, held = held, contract = s.contract,
                firstSeed = firstSeed, seedFrom = seedFrom, seedTo = seedTo, starMoves = starMoves, hideTrait = hideTrait, hard = hard, rows = rows, place = place, vault = vault };
        }
        /// <summary>Whether a rules switch is on in this fight, for the whole fight or as a boss's own rule.</summary>
        public bool Has(string key) => Array.IndexOf(on, key) >= 0 || Array.Exists(bosses, b => b.rule == key);
    }

    /// <summary>The numbers of a vault level (Rules.StartVault).</summary>
    [Serializable]
    public sealed class ChapterVault
    {
        [Range(0, 5), Tooltip("Locks to open. 0: a fight, no vault.")] public int locks;
        [Min(1), Tooltip("Moves before the door shuts, at the start.")] public int moves = 6;
        [Min(0), Tooltip("Moves an open lock adds.")] public int perLock = 2;
        [Min(0), Tooltip("Moves an hourglass adds. 0: no hourglass.")] public int perGlass = 3;
        [Min(1), Tooltip("Hourglasses to turn for the second star.")] public int glasses = 3;
        [Min(0), Tooltip("Moves the Easier button adds at the start.")] public int easier = 3;
    }

    /// <summary>
    /// A chapter: ten short fights, each with one new thing. Built by Heroes, Data, Build assets from code defaults
    /// (Resources/Chapter1.asset and Chapter2.asset); change the asset to tune it. JourneyData puts the chapters in order.
    /// </summary>
    [CreateAssetMenu(menuName = "Heroes/Chapter", fileName = "Chapter")]
    public sealed class ChapterData : ScriptableObject
    {
        public string title = "Chapter 1";
        [Tooltip("The line under the title.")] public string subtitle = "Ten fights. Each one shows you something new.";
        public List<ChapterFight> fights = new List<ChapterFight>();
        [Min(1), Tooltip("Losses on one fight before the Easier button shows.")] public int easierAfter = 2;
        [Range(0, 0.5f), Tooltip("How much boss health the Easier button takes off. The same for everyone.")] public float easierHealth = 0.15f;

        [Tooltip("The special level beside the path: a fight with a board of its own. The way on never needs it, and its three stars count like any others. An empty id: none.")] public ChapterFight special = new ChapterFight();
        [Min(1), Tooltip("The fight of this chapter (1 the first) that opens the special level when it is won. It stands beside that fight.")] public int specialAfter = 6;
        [Tooltip("A second special level beside the same path. An empty id: none.")] public ChapterFight special2 = new ChapterFight();
        [Min(1), Tooltip("The fight of this chapter that opens the second special level.")] public int special2After = 3;
        /// <summary>The special levels a chapter can have.</summary>
        public const int MostSpecials = 2;
        public ChapterFight SpecialAt(int k) { var f = k == 0 ? special : k == 1 ? special2 : null; return f != null && !string.IsNullOrEmpty(f.id) ? f : null; }
        public int AfterAt(int k) => k == 1 ? special2After : specialAfter;

        static ChapterData cached;
        /// <summary>The asset, or the code defaults while there is none.</summary>
        public static ChapterData I
        {
            get
            {
                if (cached == null) cached = Resources.Load<ChapterData>("Chapter1");
                if (cached == null) cached = CreateWithCodeDefaults();
                return cached;
            }
            set => cached = value;
        }
        public static void ClearCache() { cached = null; }
        public static ChapterData CreateWithCodeDefaults(int number = 0) { var c = CreateInstance<ChapterData>(); c.hideFlags = HideFlags.DontSave; c.FillFromCode(number); return c; }

        public int IndexOf(string id) => fights.FindIndex(f => f.id == id);

        /// <summary>The seed of a try: the fight's own first board, then boards from its range.</summary>
        public static int SeedOf(ChapterFight f, bool firstTry) =>
            firstTry && f.firstSeed > 0 ? f.firstSeed : UnityEngine.Random.Range(Mathf.Max(1, f.seedFrom), Mathf.Max(f.seedFrom, f.seedTo) + 1);

        /// <summary>
        /// A fight's options. Nothing comes from the player's settings, so the chapter is the same for everyone. team is used
        /// only where the fight lets the player pick; easier takes easierHealth off every boss.
        /// </summary>
        public GameOptions Options(ChapterFight f, TeamPick[] team, bool easier, int seed)
        {
            var bosses = f.wayOrder ? f.bosses : f.bosses.OrderBy(b => b.boss).ToArray();
            double cut = easier ? 1 - Math.Round(easierHealth, 4) : 1;
            return new GameOptions
            {
                Seed = seed, Mode = "moves", Level = 1, Rank = 0, Rows = f.rows,
                Team = f.freeTeam && team != null ? team : TeamPick.Picks(f.team),
                Lab = Lab.Parse(string.Join(",", f.on.Concat(f.held).Concat(f.bosses.Select(b => b.rule).Where(r => !string.IsNullOrEmpty(r))).Distinct())),
                Contracts = string.IsNullOrEmpty(f.contract) ? new string[0] : new[] { f.contract },
                Boss = bosses.Length == 1 ? bosses[0].boss : (int?)null, Bosses = bosses.Length == 1 ? null : bosses.Select(b => b.boss).ToArray(), InOrder = f.wayOrder,
                // the whole third star sits on the first boss: the rules add the parts up
                Vault = !f.IsVault ? null : new VaultOpt { Keys = f.vault.locks, Moves = f.vault.moves + (easier ? f.vault.easier : 0), Key = f.vault.perLock, Extra = f.vault.perGlass, Glasses = f.vault.glasses, Par = f.starMoves },
                Tweaks = bosses.Select((b, i) => new BossTweak { Hp = Math.Round(b.hp * cut), Dmg = b.dmg, Par = i == 0 ? f.starMoves : 0, Pat = b.pattern }).ToArray(),
            };
        }

        // ---------------------------------------------------------------- the code defaults

        /// <summary>How many chapters the code has.</summary>
        public const int CodeChapters = 3;

        /// <param name="number">0 for the first chapter.</param>
        public void FillFromCode(int number = 0)
        {
            title = "Chapter " + (number + 1); fights = number == 0 ? CodeFights() : number == 1 ? SecondFights() : ThirdFights();
            subtitle = number == 0 ? "Ten fights. Each one shows you something new." : number == 1 ? "Ten harder fights. The bosses have new tricks." : "The path forks. Choose who you face.";
            special = CodeSpecial(number); specialAfter = number == 2 ? 5 : 6; special2 = number == 1 ? CodeVault() : new ChapterFight(); special2After = 3;
        }

        /// <summary>
        /// The ten fights. Each entry adds one thing to the one before; nothing is ever taken away again. Wounded heroes is
        /// on from the first fight, so a hero at 0 health always behaves the same (the owner, 30 Dec). The health and damage
        /// were set with the bots (Tests/EditMode/ChapterTests.cs, the report), about 3.5 seconds a move for a person.
        /// </summary>
        public static List<ChapterFight> CodeFights()
        {
            const int Colossus = 0, Warden = 1, Tyrant = 2, Swarm = 3;
            var on = new List<string> { "combo", "wounded", "quickchain" }; var held = new List<string> { "noblasts", "noprisms", "nocasts", "nomega", "nochill" };
            var l = new List<ChapterFight>();
            ChapterFight Add(string id, string name, int stars, string news, string point, string teach, params ChapterBoss[] bosses)
            {
                var f = new ChapterFight { id = id, name = name, news = news, point = point, teach = teach, starMoves = stars, bosses = bosses, on = on.ToArray(), held = held.ToArray() };
                l.Add(f); return f;
            }
            ChapterBoss B(int boss, double hp, double dmg, params string[] pat) => new ChapterBoss { boss = boss, hp = hp, dmg = dmg, pattern = pat.Length > 0 ? pat : new[] { "strike", "sweep" } };

            Add("matches", "First Light", 17, "Line up three gems of one colour to hit the boss.", "swap", "Swipe a gem to line up three of one colour.", B(Colossus, 1100, 0.8));
            held.Remove("noblasts");
            Add("blasts", "Loose Sparks", 18, "Line up four gems to make a blast.", "blast", "A blast! Match it to clear its row and column.", B(Swarm, 2200, 1));
            held.Remove("noprisms");
            Add("prisms", "Glass and Veil", 20, "Line up five gems to make a prism.", "prism", "A prism! Match it to clear every gem of its colour.", B(Tyrant, 2500, 1));
            on.Add("fusion"); on.Add("fuselink");
            Add("fusion", "Better Together", 22, "Swap two special gems together to fuse them.", "fuse", "Two special gems side by side: swap them to fuse.", B(Colossus, 3300, 1.3));
            on.Add("heropieces"); on.Add("hpstart");
            Add("pieces", "Faces in the Fire", 20, "Your heroes join the board. Match a face to use its power.", "piece", "A hero's face counts as a gem of their colour.", B(Swarm, 4300, 1.9));
            held.Remove("nocasts"); on.Add("chaintaper");
            Add("casts", "Your Five", 16, "Pick your team. Matches charge each hero's big attack.", "cast", "A full bar makes its hero attack. Matches fill it.", B(Tyrant, 6400, 4)).freeTeam = true;
            held.Remove("nomega"); on.Add("counter");
            Add("counter", "Brace", 18, "The boss charges one huge attack. The board shows how to stop it.", "marks", "Break the gem on every marked square to stop it.", B(Swarm, 7800, 5.9)).freeTeam = true;
            on.Add("roots");
            Add("roots", "Deep Roots", 20, "The Colossus grows roots. Clear them all to stop its huge attack.", "marks", "Break the gem on every root to stop the Crush.", B(Colossus, 7600, 6)).freeTeam = true;
            on.Add("icewall");
            Add("icewall", "The Long Winter", 19, "The Warden raises a wall of ice. Swap gems across it to break it.", "wall", "Swap two gems across the ice to crack it.", B(Warden, 7600, 6.8)).freeTeam = true;
            var last = Add("last", "Stone and Snow", 22, "Nothing new. Two bosses in a row, and all you have learned.", "", "", B(Colossus, 3200, 12), B(Warden, 3400, 12));
            last.freeTeam = true; last.hard = true;
            // who joins: one of three Rares, then the two whose colours are still missing one (docs/journey.md)
            void Joins(string id, params string[] who) => l.Find(f => f.id == id).joins = who;
            Joins("pieces", "vessa-coalheart", "thorne-mossback", "wren-gloamweaver"); Joins("roots", "sola-brightstep"); Joins("last", "mirel-tidecall");
            // the boss's trait box comes in once the player has met casts
            for (int i = 0; i < 5; i++) l[i].hideTrait = true;
            // the first board of the early fights can make the new thing at once (Tests/EditMode/ChapterReport.cs, FirstBoards)
            foreach (var (id, seed) in new[] { ("matches", 5), ("blasts", 22), ("prisms", 101), ("fusion", 25), ("pieces", 16) }) l.Find(f => f.id == id).firstSeed = seed;
            return l;
        }

        /// <summary>
        /// Chapter 2: the rest of the normal game, one thing at a time, on top of all that chapter 1 has shown. The player picks
        /// the team in every fight. Bosses still only strike and sweep, but over four attacks, because a boss piece takes the
        /// place of one of them. Numbers from the bots (docs/journey.md has the table).
        /// </summary>
        public static List<ChapterFight> SecondFights()
        {
            const int Colossus = 0, Warden = 1, Tyrant = 2, Swarm = 3;
            var on = new List<string> { "combo", "wounded", "quickchain", "fusion", "fuselink", "heropieces", "hpstart", "chaintaper", "counter", "roots", "icewall" }; var held = new List<string> { "nochill" };
            var l = new List<ChapterFight>();
            ChapterFight Add(string id, string name, int stars, string news, string point, string teach, params ChapterBoss[] bosses)
            {
                var f = new ChapterFight { id = id, name = name, news = news, point = point, teach = teach, starMoves = stars, bosses = bosses, on = on.ToArray(), held = held.ToArray(), freeTeam = true };
                l.Add(f); return f;
            }
            ChapterBoss B(int boss, double hp, double dmg) => new ChapterBoss { boss = boss, hp = hp, dmg = dmg, pattern = new[] { "strike", "sweep", "strike", "sweep" } };

            on.Add("elements");
            Add("elements", "The Weak Spot", 20, "Every boss is weak to one colour. That colour hits it 50% harder.", "weak", "This boss is weak to Ember. Ember hits it 50% harder.", B(Colossus, 8000, 6));
            on.Add("break");
            Add("daze", "Seeing Stars", 19, "Fill the daze meter and the boss stops to reel, open to harder hits.", "daze", "Weak colour and abilities fill this. Full, it is dazed.", B(Swarm, 9000, 6.6));
            held.Remove("nochill");
            Add("chill", "First Frost", 21, "The Warden's chill freezes gems between its attacks.", "iced", "An iced gem cannot be swapped. It thaws in two moves.", B(Warden, 8000, 7.8));
            on.Add("teamup");
            Add("teamup", "All Together", 19, "Heroes who attack on the same move hit harder together.", "bars", "Fill two bars on one move: both heroes hit harder.", B(Tyrant, 9500, 6.4));
            on.Add("pieces");
            Add("bosspieces", "Hot Coals", 21, "Bosses put their own pieces on the board. Match beside them.", "bosspiece", "The boss left this here. Match beside it to clear it.", B(Swarm, 9500, 8.5));
            Add("halfheal", "Slow to Heal", 20, "Heals do half here. Stop the big hits instead of healing them.", "hurt", "Heals only do half here, so stop the big hits.", B(Tyrant, 9500, 6.9)).contract = "halfheal";
            Add("twocolours", "Fire and Stone", 23, "Two bosses in a row. What hurts one may do little to the other.", "", "", B(Colossus, 6000, 13), B(Swarm, 6000, 13));
            var hurry = Add("sooner", "No Time to Lose", 18, "The Warden acts one move sooner, every time.", "next", "The boss acts one move sooner here. Plan for it.", B(Warden, 9500, 5.8)); hurry.contract = "sooner"; hurry.hard = true;
            Add("three", "Three in a Row", 28, "Nothing new. Three bosses, one after another.", "", "", B(Warden, 4500, 11), B(Tyrant, 4500, 11), B(Swarm, 4500, 11));
            Add("four", "The Whole Court", 36, "All four bosses, one after another. Bring your best five.", "", "", B(Colossus, 5000, 14), B(Warden, 5000, 14), B(Tyrant, 5000, 14), B(Swarm, 5000, 14)).hard = true;
            // the Rares still missing first, then the Epics (docs/journey.md)
            void Joins(string id, params string[] who) => l.Find(f => f.id == id).joins = who;
            Joins("elements", "vessa-coalheart", "thorne-mossback", "wren-gloamweaver"); Joins("daze", "vessa-coalheart", "thorne-mossback", "wren-gloamweaver");
            Joins("chill", "tamsin-slowfuse"); Joins("bosspieces", "oska-deepfang"); Joins("halfheal", "lio-briarshot"); Joins("sooner", "quill-marrow"); Joins("four", "orrin-stonevow");
            return l;
        }

        /// <summary>
        /// The special level of a chapter (docs/board-sizes.md): it asks for another plan and says so in its one line. It has the
        /// switches of the fight that opens it, so it shows nothing the path has not shown.
        /// </summary>
        public static ChapterFight CodeSpecial(int number)
        {
            ChapterFight Make(List<ChapterFight> path, string id, string name, string place, int rows, int stars, string news, ChapterBoss boss) =>
                new ChapterFight { id = id, name = name, place = place, rows = rows, starMoves = stars, news = news, teach = "", point = "", bosses = new[] { boss }, freeTeam = true, on = path[5].on, held = path[5].held };
            if (number == 0) return Make(CodeFights(), "narrowpass", "The Narrow Pass", "pass", 4, 14, "Only four rows of gems. Every swap counts, so look before you move.", new ChapterBoss { boss = 0, hp = 3400, dmg = 6, pattern = new[] { "strike", "sweep" } });
            if (number == 1) return Make(SecondFights(), "flood", "The Flood", "flood", 6, 11, "Six rows of gems and a boss who hits very hard. Win fast with long chains.", new ChapterBoss { boss = 1, hp = 7000, dmg = 14, pattern = new[] { "strike", "sweep", "strike", "sweep" } });
            var cage = Make(ThirdFights(), "friend", "The Missing Friend", "prison", 0, 26, "One of your five is locked in a cage on the board. Set them free and they attack at once.", new ChapterBoss { boss = 2, hp = 12000, dmg = 7, pattern = new[] { "strike", "silence", "sweep", "strike" }, rule = Asks[2].rule });
            cage.on = cage.on.Append("friend").ToArray(); cage.point = "cage"; cage.teach = "Match beside the cage. " + Data.CageHits + " hits open it."; return cage;
        }

        /// <summary>The Sealed Vault (docs/bosses-and-levels.md): no boss. It asks for squares, not damage, so its switches are those of the path without what only a boss does.</summary>
        public static ChapterFight CodeVault()
        {
            var path = SecondFights()[2];
            return new ChapterFight { id = "vault", name = Rules.VaultName, place = "vault", starMoves = 14, freeTeam = true, on = path.on, held = path.held, bosses = new[] { new ChapterBoss { boss = 0, hp = 1000, dmg = 1 } }, vault = new ChapterVault { locks = 5 },
                news = "No boss, just a door with five locks. Open them before it shuts.", point = "vault", teach = "Clear the nine gold squares to open a lock. The three blue ones give more moves." };
        }

        /// <summary>
        /// The board rule of each boss in chapter 3, by its place in the boss list, and what its card says of it. A boss with no rule of its
        /// own would have the marked squares of the counter. This is the one place to give a boss its rule: name its Lab key and put
        /// the words of its card beside it, then run Heroes, Data, Reset journey to code values.
        /// </summary>
        public static readonly (string rule, string ask)[] Asks =
        {
            ("roots", "Can you cut its roots before the arm comes down?"),
            ("icewall", "Can you break its wall of ice in time?"),
            ("curtain", "The Tyrant hides your heroes in the dark. Pull them out to stop Void Verdict."),
            ("lure", "The swarm follows your swaps. Lead it into the water."),
        };

        /// <summary>
        /// Chapter 3: the path forks (docs/journey.md). Every boss uses all its attacks and brings its own rule (Asks). At a fork both ways
        /// have the same star rules, and the bots win both about equally often. The health is near a boss's own in Free play,
        /// for length; what makes a fight hard is its attacks and hits.
        /// </summary>
        public static List<ChapterFight> ThirdFights()
        {
            const int Colossus = 0, Warden = 1, Tyrant = 2, Swarm = 3;
            var on = new[] { "combo", "wounded", "quickchain", "fusion", "fuselink", "heropieces", "hpstart", "chaintaper", "counter", "elements", "break", "teamup", "pieces" };
            var l = new List<ChapterFight>();
            ChapterFight Add(string id, string name, int stars, string news, string point, string teach, params ChapterBoss[] bosses)
            {
                var f = new ChapterFight { id = id, name = name, news = news, point = point, teach = teach, starMoves = stars, bosses = bosses, on = (string[])on.Clone(), freeTeam = true };
                l.Add(f); return f;
            }
            ChapterBoss B(int boss, double hp, double dmg, params string[] pat) => new ChapterBoss { boss = boss, hp = hp, dmg = dmg, pattern = pat, rule = Asks[boss].rule };
            ForkSide S(string id, string twist, string contract, ChapterBoss b) => new ForkSide { id = id, twist = twist, contract = contract, boss = b, ask = Asks[b.boss].ask };
            void Fork(string id, string name, int stars, ForkSide a, ForkSide b) => Add(id, name, stars, "The path forks. Face one of the two.", "", "").sides = new List<ForkSide> { a, b };

            Add("slam", "Full Strength", 34, "From here on the bosses use every attack they have.", "iced", "Its slam froze a column. It thaws in two moves.", B(Colossus, 17000, 7, "strike", "slash", "sweep"));
            Fork("fork1", "Ice or Fire", 34, S("fork1ice", "Freezes many gems", "", B(Warden, 15500, 9.6, "strike", "frost", "slash", "frost")), S("fork1fire", "Hits the whole team", "", B(Swarm, 17000, 2.6, "sweep", "strike", "sweep", "sweep")));
            Add("quiet", "The Quiet", 34, "The Tyrant silences a hero and empties their bar.", "silenced", "A silenced hero's bar cannot fill for a while.", B(Tyrant, 17500, 6, "strike", "silence", "sweep", "strike"));
            Fork("fork2", "Stone or Shadow", 34, S("fork2stone", "Freezes columns", "", B(Colossus, 17500, 7.4, "strike", "slash", "sweep", "slash")), S("fork2shadow", "Drains every bar", "", B(Tyrant, 18000, 9.8, "strike", "drain", "silence", "drain")));
            Add("frostflame", "Frost and Flame", 44, "Two bosses in a row, and each brings its own trouble.", "", "", B(Warden, 10500, 8.2, "strike", "frost", "slash", "sweep"), B(Swarm, 10500, 8.2, "strike", "sweep", "strike", "sweep"));
            Fork("fork3", "Flame or Dark", 34, S("fork3embers", "Heals do half", "halfheal", B(Swarm, 20000, 3.5, "strike", "sweep", "strike", "sweep")), S("fork3eyes", "Acts a move sooner", "sooner", B(Tyrant, 19000, 3.5, "strike", "silence", "drain", "strike")));
            Add("veil", "Behind the Veil", 34, "The Tyrant's veil stops one colour from falling.", "veil", "Soon one colour stops falling. Save gems of it now.", B(Tyrant, 21000, 9, "strike", "veil", "drain", "strike", "silence"));
            Fork("fork4", "Root or Frost", 34, S("fork4root", "Hits the whole team", "", B(Colossus, 20000, 7, "strike", "sweep", "slash", "sweep")), S("fork4frost", "Freezes whole columns", "", B(Warden, 17500, 8.2, "strike", "slash", "sweep", "slash")));
            Add("stonesilence", "Stone and Silence", 44, "The Colossus, then the Tyrant, and both hit hard.", "", "", B(Colossus, 12500, 16, "strike", "slash", "sweep"), B(Tyrant, 12500, 16, "strike", "silence", "drain", "strike", "veil")).hard = true;
            Add("ownway", "The Way You Came", 54, "All four bosses, in the order you chose them at the forks.", "", "", B(Colossus, 7500, 13.5, "strike", "slash", "sweep"), B(Warden, 7500, 13.5, "strike", "frost", "slash", "sweep"), B(Tyrant, 7500, 13.5, "strike", "silence", "drain", "strike", "veil"), B(Swarm, 7500, 13.5, "strike", "sweep", "strike", "sweep")).wayOrder = true;
            return l;
        }
    }
}
