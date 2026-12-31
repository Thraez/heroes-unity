using System.Collections.Generic;
using System.Globalization;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// The words of every setting: one short label and one plain line of help, by setting key. HeroesSettings takes its code
    /// text from here. Each entry also keeps the words the game shipped with before 15 Dec, because Resources/HeroesSettings
    /// still holds those: <see cref="Refresh"/> swaps a label or a help line only where it still equals the old words, so
    /// anything typed in the Inspector stays.
    /// </summary>
    public static class SettingText
    {
        sealed class Line
        {
            public readonly string Label, Help, OldLabel, OldHelp, ShippedLabel, ShippedHelp;
            // shippedLabel, shippedHelp: the words the asset got from this table before the 18 Dec rewrite, so those are
            // replaced too. Null when that word did not change.
            public Line(string label, string help, string oldLabel, string oldHelp, string shippedHelp = null, string shippedLabel = null)
            { Label = label; Help = help; OldLabel = oldLabel; OldHelp = oldHelp; ShippedHelp = shippedHelp; ShippedLabel = shippedLabel; }
        }

        // key, new label, new help, then the old label and help exactly as the asset has them. The old Mode help really does
        // read "3ff999999999999a seconds": that was a number printed as hex, one more reason to replace it.
        static readonly Dictionary<string, Line> lines = new Dictionary<string, Line>
        {
            { "gate", new Line("Wait for boss hits", "In moves mode, your swaps wait while a boss hit plays.",
                "Wait for boss hits to land", "Input is held while a boss attack plays. In timed mode this stays off because the clock keeps running.", "Your moves wait while a boss attack plays.") },
            { "shapes", new Line("Spell shapes", "A square of 4 heals, an L of 5 hits and delays the boss, a T or plus of 5 shields.",
                "Spell shapes", "Spell shapes: square heals, L hits, T shields", "Square heals, L hits, T shields.") },
            { "boosts", new Line("Boosts", "Pick a boost when the boss drops below half health, and between bosses.",
                "Boosts", "Boost picks at half health and between bosses", "Pick a boost at half health and between bosses.") },
            { "revive", new Line("Revive meter", "Matching a fallen hero's colour fills a meter that brings them back.",
                "Revive meter", "Revive meter: matches of a downed hero's colour revive it (6 fills it up)", "6 matches of a fallen hero's colour bring it back.") },
            { "wounded", new Line("Wounded heroes", "At 0 health a hero can't cast but its colour still hits, at half strength. Heals and matches raise it until the boss is angry. In Free play, normal boss hits are 20% harder.",
                "Wounded heroes", "A hero at 0 health stays and hits at half strength. A heal or 6 matches bring it back, until the boss is angry.", "At 0 health a hero can't cast but its colour still hits, at half strength. Heals and matches raise it until the boss is angry. Bosses hit 20% harder.") },
            { "combo", new Line("Combo meter", "A chain's last damage boost also counts for its earlier gem hits.",
                "Combo meter", "Combo meter: a move's plain damage adds up beside the boss and every link of a chain raises one multiplier. When the chain ends the last multiplier counts for the whole move, and what it adds lands as one last hit. Abilities are not part of it", "A chain's last multiplier counts for the whole move.") },
            { "counter", new Line("Boss counter", "A mega marks " + N(Data.MarkLong * Data.MarkWide) + " squares. Break the gem on each to stop it. Each one left adds damage.",
                "Boss counter", "Boss counter: the boss's mega marks six squares of the board, two by three. Clear the gem on each one before the mega lands and the mega is stopped and the boss dazed. Each square left costs the target a third of its health, or every hero a sixth when the mega hits the whole team. Damage no longer stops a mega, and a full Daze meter only holds it back", "A mega marks six squares. Clear them all before it lands, or it can kill.") },
            { "boardcast", new Line("Casts read the board", "For the old Kiln Burst and Bark Ward: Vessa hits 20% harder per blast on the board, Thorne shields 15% more per row his piece sits down.",
                "Casts read the board", "Casts read the board: an ability grows with what is on the board when it goes off. Vessa hits 20% harder for each blast waiting on the board, up to 4. Thorne's shield is 15% bigger for each row his own piece sits down from the top. The bonus shows on the hero's card before the cast", "Vessa and Thorne cast stronger when the board is set up for them.") },
            { "specialcombo", new Line("Hero and blast combos", "A hero piece caught by a blast or prism adds a bonus. Each piece lists its own.",
                "Hero and blast combos", "Hero and blast combos: a hero piece caught by a blast or a prism does something extra. Vessa breaks the gems around her. Mirel heals the team for each gem broken. Thorne shields the hero over each gem broken. Sola fills every bar a little. Wren sends a second moth. Everyone else hits the boss once. Needs Hero pieces", "A hero piece caught by a blast or prism does something extra.") },
            { "roots", new Line("Colossus roots", "Its mega grows roots on the board. Break every rooted gem to stop it.",
                "Colossus roots", "Colossus roots: while its arm is raised for the Hollow Crush, roots grow on the board, four squares at first and up to six. Clear the gem on each one and the arm drops and the boss is dazed. A shoot shows where the next root will grow; clear the root it comes from and it withers. Each root left costs the target a third of its health. It also leaves its spikes out and places only shells", "Its big attack grows roots on the board. Clear them to make it drop its arm.") },
            { "spread", new Line("Spreading embers", "The Cinder Swarm's embers spread every move. Each one left makes Wildfire hit harder.",
                "Spreading embers", "Spreading embers: the Cinder Swarm lights 2 embers on the first attack of every Wildfire cycle, and every move the fire spreads to a gem next to an ember; a spark shows where it goes next. A match next to an ember puts it out, and so does clearing its gem. When Wildfire lands it takes a share of every hero's health for each ember left, shown on its intent. With no ember left it fizzles and the swarm is dazed. Damage no longer stops Wildfire, and a full Daze meter only holds it back. Only the Cinder Swarm; works without Boss pieces") },
            { "lure", new Line("Lure the swarm", "While Wildfire charges, the Cinder Swarm follows your swaps. Lead it into the water.",
                "Lure the swarm", "@LAB@", "The Cinder Swarm follows your swaps. Lead it into the water to stop Wildfire.") },
            { "curtain", new Line("Dark curtains", "While Void Verdict charges, the Veil Tyrant hides your heroes in the dark. Pull them out.",
                "Dark curtains", "@LAB@", "The Veil Tyrant hides your heroes in the dark. Pull them out to stop Void Verdict.") },
            { "names", new Line("The Last Folio", "A fifth boss in Free play: a bird of torn paper. Swap the right gem onto each page to stop its big attack.",
                "Give back the names", "@LAB@", "A new boss rule, tried on the Veil Tyrant: swap the right gem onto each page to stop his big attack.", "Give back the names") },
            { "vault", new Line("The Sealed Vault", "Free play: a door instead of a boss. Clear the gold squares to open its five locks before the moves run out. Blue squares give more moves.", null, null) },
            { "friend", new Line("The Missing Friend", "Free play: one hero starts in a cage on the board. Match beside it five times to set them free.", null, null) },
            { "sixrows", new Line("Six rows", "Free play: a board six gems high. More choices and longer chains. The gems are a little smaller.", null, null) },
            { "fourrows", new Line("Four rows", "Free play: a board four gems high. Fewer choices, so every swap counts more.", null, null) },
            { "icewall", new Line("Ice wall", "Whiteout becomes a wall of ice. Swap gems across it to break it.",
                "Ice wall", "Ice wall: while the Rime Warden charges Whiteout, a wall of ice stands on the line between two columns or two rows. Swap two gems across it to crack it: every link of that chain, the links an ability adds too, breaks one of its 3 layers. Chains from other swaps don't touch it. Break the last layer and the Warden is dazed. Damage no longer stops Whiteout", "Swap gems across the Rime Warden's wall of ice to stop Whiteout.") },
            { "rallyless", new Line("Moss: smaller Rally", "Rally fills " + Pct(KitTrials.RallyLess) + " of every other hero's bar, not 30%.",
                "Moss: smaller Rally", "Smaller Rally: Moss's Rally fills 20% of every other hero's bar, not 30%") },
            { "twocolour", new Line("Pell: two colours", "The gem on the right of Pell's gem counts as Tide and as its own colour. One gem can finish two matches.",
                "Pell: two colours", "Tide Pool keeps the gem's own colour") },
            { "tideheal", new Line("Mirel: matches heal", "High Tide heals " + Pct(KitTrials.TideHeal) + " more for each match its row makes. Pell's Cast Net stops doing that.",
                "Mirel: matches heal", "High Tide heals for its matches") },
            { "bombonce", new Line("Tamsin: one bomb per attack", "Short Fuse leaves a bomb once per boss attack, like Vessa's Anvil.",
                "Tamsin: one bomb per attack", "Short Fuse once per boss attack") },
            { "countswap", new Line("Tamsin: best whole swap", "Countdown repeats a third of your best whole swap, not the hardest hit.",
                "Tamsin: best whole swap", "Countdown keeps the best whole swap") },
            { "bloomown", new Line("Linnea: own swaps bloom", "Only threes your own swap makes use up Full Bloom. Falling gems and abilities don't.",
                "Linnea: own swaps bloom", "Own swaps use up Full Bloom") },
            { "mirelbuoy", new Line("Mirel: stronger Buoy", "Buoy heals " + Pct(KitTrials.BuoyMore) + ", not 10%, and High Tide hits twice as hard.",
                "Mirel: stronger Buoy", "Buoy and High Tide twice as strong") },
            { "oskabite", new Line("Oska: bigger bites", "Ambush bites three times as hard, and Oska has " + KitTrials.OskaHp + " health, not 120.",
                "Oska: bigger bites", "Ambush bites three times as hard") },
            { "swapcredit", new Line("Swap credit", "Only matches through the swapped gems charge bars. Bars need 40% less.",
                "Swap credit", "Swap credit: only matches with the swapped gem charge bars (every bar is 40% smaller to pay for it)", "Only the swapped gem charges bars. Bars are 40% smaller.") },
            { "freepick", new Line("Free picks", "Any 5 heroes. Heroes of the same colour share its matches.",
                "Free picks", "Free picks: any 5 of the 17 heroes, colours may repeat; heroes of one colour share its matches, and a colour nobody has makes a random hero attack", "Any 5 heroes. Colours may repeat.") },
            { "elements", new Line("Elements", "A colour the boss is weak to deals " + Pct(Data.ElMul(0, Data.ElBeats[0]) - 1) + " more. One it resists deals " + Pct(1 - Data.ElMul(Data.ElBeats[0], 0)) + " less.",
                "Elements", "Elements: Tide > Ember > Grove > Tide, Sun and Dusk beat each other; x1.5 on a boss you beat, x0.75 on one that beats you", "Hitting a boss's weak element does x1.5.") },
            { "wants", new Line("Hero wants", "Some heroes get extra charge from one trigger, shown on their card.",
                "Wants", "Wants: each hero has one trigger that charges its bar more (shown on the pick cards)", "Each hero charges faster from one kind of match.") },
            { "tapfire", new Line("Tap to fire", "A full bar waits until you tap the hero. The cast costs no move.",
                "Tap to fire", "Tap to fire: a full bar waits, glowing, until you tap the hero (no move spent); drains and silences still wipe a held bar", "A full bar waits for your tap instead of firing.") },
            { "teamup", new Line("Team-up", "Each extra hero casting on the same move adds " + Pct(Data.TeamupAuto) + " damage.",
                "Team-up", "Team-up: abilities fired on the same move hit 25% harder per extra hero (15% with tap to fire); three or more add a joint finisher", "Abilities fired on the same move hit harder.") },
            { "break", new Line("Daze meter", "Fill it to delay the boss's next attack and deal " + Pct(Data.BrkVuln - 1) + " more for " + N(Data.BrkMoves) + " moves.",
                "Break meter", "Break meter: strong-element damage and every ability fill it (with Elements off, ability damage only); full, the boss skips its next attack, takes +50% for 2 moves and a mega in progress is cancelled", "Fill it and the boss skips a hit, then takes 50% more.") },
            { "pieces", new Line("Boss board pieces", "Bosses put pieces on the board in place of some attacks. The boss page lists them.",
                "Boss pieces", "Boss pieces: the boss puts spikes (3-move fuse, then a heavy hit on the hero in that column), shells (two matches next to one crack it), eyes (the mega charges twice as fast) and locks on the board", "The boss puts spikes, shells, eyes and locks on the board.") },
            { "fusion", new Line("Combine special gems", "Swap two special gems to combine them into a bigger clear.",
                "Special fusion", "Special fusion: swapping two special gems always works. Blast + blast clears a 3-wide cross, blast + prism turns every gem of the blast's colour into blasts, prism + prism clears the board", "Swap two special gems together for a bigger blast.") },
            { "swapplaces", new Line("Swap places", "Drag a hero onto a neighbour to trade columns. Costs a move, once per boss attack.",
                "Swap places", "Swap places: drag a hero card onto its neighbour to swap their slots and columns; it costs a move and works once for each boss attack", "Drag a hero onto a neighbour to trade columns.") },
            { "bonds", new Line("Hero bonds", "Partners side by side get 10% stronger abilities.",
                "Hero bonds", "Hero bonds: each hero names a partner; seated next to each other, both abilities are 10% stronger (shown on the pick cards)") },
            { "heropieces", new Line("Hero pieces", "Each hero gets a gem on the board with its own power.",
                "Hero pieces", "Hero pieces: each hero is also a gem with their face on the board. Its piece power works where it sits, or when it is cleared; a cleared hero piece drops back in at the top of its column, and hero pieces side by side team up", "Each hero is also a gem on the board, with its own power.") },
            { "hpstart", new Line("Pieces start on the board", "With Hero pieces on, every hero's piece is on the board from the first move.",
                "Pieces start on the board", "Pieces start on the board: with Hero pieces on, all five hero pieces are there from the first move instead of dropping in after each hero's first ability", "Five random gems are hero pieces from the first move.") },
            { "hpcharge", new Line("Pieces charge only when matched", "Once a hero's piece is out, only matches through it charge that hero: " + Pct(Data.PieceMatchCharge) + " of the bar each.",
                "Pieces charge only when matched", "Pieces charge only when matched: with Hero pieces on, a hero's bar fills by a fifth for each match through its own piece and no longer from plain gems of its colour", "A match through a hero's piece fills a fifth of its bar. Plain gems fill none.") },
            { "chaintaper", new Line("Long chains charge less", "From link " + N(Data.ChainTaperFrom + 1) + ", each link gives " + Pct(Data.ChainTaperStep) + " of the charge of the one before. Damage is unchanged.",
                "Chain damage tapers", "Chain damage tapers: the first three links of a chain grow as usual, then each later link deals and charges 70% of the one before, never under a quarter of a plain match", "From the fourth link on, each link charges 70% of the one before. Damage stays.") },
            { "noblastchain", new Line("Blasts do not chain", "A blast or prism clears other specials it catches without setting them off.",
                "Blasts do not chain", "Blasts do not chain: a blast or prism caught in another one's blast is cleared like a plain gem and does not go off", "A special gem caught in a blast breaks like a plain gem.") },
            { "boardonly", new Line("Board-only abilities", "Abilities that only change the board skip their own hit. Cleared gems still deal damage.",
                "Board-only abilities", "Board-only abilities: the new abilities that change the board (Lio, Wren, Mirel's wash, Garro) skip their own hit on the boss, to compare with doing both") },
            { "banishkeep", new Line("Eclipse keeps Dusk gems", "Wren's Eclipse stops new Dusk gems falling but leaves the ones on the board.",
                "Banish only blocks new gems", "Banish only blocks new gems: Wren's Eclipse stops her colour falling but breaks nothing, so the gems of that colour already on the board stay until you match them") },
            { "preview", new Line("Next-gem preview", "Shows the next gem to fall in each column.",
                "Next-gem preview", "Next-gem preview: a thin row above the board shows the next gem to fall in each column, so cascades can be planned") },
            { "fastfx", new Line("Short cutscenes", "Ability cutscenes last 1.2 seconds.",
                "Fast effects", "Short ability cutscenes: 1.2 seconds instead of 2.4 or 3.2.") },
            { HeroesSettings.BriskCasts, new Line("Brisk hero casts", "Each hero's first cast plays in full and later ones take " + N(Data.Cine) + " seconds. Short cutscenes makes every cast short.",
                "Brisk hero casts", "Each hero's first cast in a fight plays in full. Later casts use the 1.2-second version.", "Each hero's first cast plays in full, and repeats take 1.2 seconds. Short cutscenes still shortens every cast.") },
            { HeroesSettings.SwapWorth, new Line("Show what a swap does", "Hold a drag to preview the damage and the specials it sets off. Let go to swap, pull back to cancel.",
                "Show what a swap does", "Drag a gem and hold: you see the damage and what it sets off. Let go to swap, pull back to cancel.", "Drag a gem and hold: you see the damage and what it sets off. Let go to swap, pull back to cancel.") },
            { HeroesSettings.Landing, new Line("Landing preview", "Hold a drag to see where the gems on the board land after the first clear.",
                "Landing preview", "Drag a gem and hold: faint gems show where the gems on the board will land after the first match. New gems and later matches stay a surprise. Let go to swap, pull back to cancel.", "Drag a gem and hold: faint gems show where the ones above will land, and a new blast pulses.") },
            { HeroesSettings.BossBreak, new Line("Boss breaks at half health", "The boss shows lasting cracks below half health. Only the look changes.",
                "Boss breaks at half health", "At half health the boss cracks open in one big moment, and the cracks stay until it falls. It changes how the fight looks, not how it plays.", "At half health the boss cracks open, and it stays that way.") },
            { HeroesSettings.Ladder, new Line("Loudness ladder", "A small match stays quiet, so a big moment sounds and shakes bigger.",
                "Loudness ladder", "Shake, freeze and flash follow a ladder: a match of 3 is nearly still, a match of 5, a late chain link, an ability, a broken mega and a kill each get more than the step below.") },
            { HeroesSettings.Leftovers, new Line("Leftover specials go off", "When you win, the blasts and prisms still on the board go off one by one. It is only for show: no damage and no score.", null, null) },
            { HeroesSettings.FuseLink, new Line("Special gems reach for each other", "Two special gems side by side lean together with an arc of light. Combining them is a bigger moment.", null, null) },
            { "fuseleft", new Line("Two blasts leave one behind", "Combine two blasts and one blast stays where they met. The chain can still set it off.", null, null) },
            { "quickchain", new Line("Long chains speed up", "From the fourth link of a chain the links come faster. The damage is the same.", null, null) },
            { HeroesSettings.Chapter, new Line("The journey", "The path of fights is the first page, and heroes are won on it. Off: the boss page comes first and everything is open.", "Chapter 1", "Ten short fights in the main menu, one new thing in each. New players start there.") },
            { HeroesSettings.AllOpen, new Line("Everything open", "Every hero and boss in Free play, won or not. The journey still uses only the heroes you won there.", null, null) },
            { HeroesSettings.Discoveries, new Line("Discoveries", "A page in the main menu with every combination you have found, and hints for the rest.", null, null) },
            { HeroesSettings.Vibration, new Line("Vibration", "Your phone gives a small buzz for swaps and a stronger one for big moments.", null, null) },
            { "hitbend", new Line("Boss bends on heavy hits", "The boss reels during the brief freeze on an ability hit.",
                "Boss bends on heavy hits", "The boss reels during the brief freeze on an ability hit.") },
            { "onestar", new Line("One bright blast at a time", "From link 3, the latest blast stays bright and older ones fade.",
                "One bright blast at a time", "From the third link, the newest blast takes the light and earlier blasts fade.", "From the third link, the newest blast takes the light and earlier blasts fade.") },
            { "lightnext", new Line("Light the next special", "The next blast or prism to fire lights up first.",
                "Light the next special", "The next waiting special lights up and squeezes just before it fires.", "The next waiting special lights up and squeezes just before it fires.") },
            { HeroesSettings.ReadableChains, new Line("Readable chains", "The latest blast stays bright, and sparks show which specials it sets off.",
                "Readable chains", "The newest blast gets the light, and a spark shows which special it primes.", "The newest blast gets the light, and a spark shows which special it primes.") },
            { "endings", new Line("Distinct boss endings", "A stun, a cancelled big attack and a defeat each have their own motion and effects.",
                "Distinct boss endings", "A stun, a cancelled big attack and a defeat each have their own motion and effects.") },
            { "reducedmotion", new Line("Reduced motion", "No screen shake, tilt or full-screen flashes.",
                "Reduced motion", "No screen shake or tilt.") },
            { "level", new Line("Hero level", "From 1 to 50. Each level above 1 adds 2% health and attack.",
                "Hero level", "Hero level, 1 to 50: +2% health and attack a level.", "From 1 to 50. Each level adds 2% health and attack.") },
            { "rank", new Line("Rank", "From 0 to 5. Each rank adds 10% health and attack, and makes abilities stronger.",
                "Rank", "Rank, 0 to 5: +10% health, attack and ability strength a rank.", "From 0 to 5. Each adds 10% health, attack and ability strength.") },
            { "sooner", new Line("Boss acts sooner", "Every boss countdown starts one move shorter, never below 1.",
                "Boss acts sooner", "The boss acts one move sooner: every wait is one move shorter, never below 1. Pick at most 2; each adds 25% to the score.", "Every wait is one move shorter.") },
            { "halfheal", new Line("Heals do half", "Heals and revives restore half as much health.",
                "Heals do half", "Heals, revives and the heal boost do half. Pick at most 2; each adds 25% to the score.", "Heals, revives and the heal boost.") },
            { "bench", new Line("Bench your first hero", "The hero in the first slot sits out. You fight with four.",
                "Bench your first hero", "The hero in the first slot sits out: you fight with four. Pick at most 2; each adds 25% to the score.", "You fight with four.") },
            { "bosshp", new Line("Boss +30% health", "The boss has 30% more health.",
                "Boss +30% health", "The boss has 30% more health. Pick at most 2; each adds 25% to the score.") },
            { "boss", new Line("Boss", "Which fight the Fight button starts.",
                "Boss", "The bosses you picked on the first screen, fought in a row.") },
            { "mode", new Line("Boss clock", "What moves the boss's countdown.",
                "Mode", "Moves: the boss acts after a number of your moves. Timed: the boss acts every 3ff999999999999a seconds.", "When the boss acts.", "Mode") },
            { "timedbutton", new Line("Show the timed mode button", "On the team screen.",
                "Show the timed mode button", "The timed button is hidden by default.") },
            { "playlogs", new Line("Save play logs", "Keeps a file of each fight on this device, so your play can be looked at later. Nothing leaves it unless you share it.",
                "Save play logs", "Keeps a file of each fight on this device, so your play can be looked at later. Nothing leaves it unless you share it.") },
            { "testbuttons", new Line("Show test buttons in fights", "Adds test buttons to the pause menu. A fight that uses one saves no record.",
                "Show test buttons in fights", "Adds them to the pause menu. A fight you use one in saves no best.", "Adds them to the pause menu. A fight you use one in saves no best.") },
            { "sound", new Line("Sound", "Gems, abilities, the boss and the menus.",
                "Sound", "Sound effects for gems, abilities, the boss and the menus.") },
            { "soundvolume", new Line("Sound volume", "From 0 to 10.",
                "Sound volume", "Loudness of the sound effects, 0 to 10.") },
            { "music", new Line("Music", "A quiet loop under the fight and the menus.",
                "Music", "A quiet music loop under the fight and the menus. Off by default.") },
            { "musicvolume", new Line("Music volume", "From 0 to 10.",
                "Music volume", "Loudness of the music, 0 to 10. Starts below the sound volume so it stays in the background.") },
        };

        static string N(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        static string Pct(double v) => (v * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";

        static readonly string[] OldBossNames = { "All three in a row", "The Hollow Colossus", "The Rime Warden", "The Veil Tyrant", "The Cinder Swarm" };
        static readonly string[] OldModeNames = { "Moves", "Timed" };
        static readonly string[] ShippedModeNames = { "After your moves", "Every " + Data.TickS.ToString("0.##", CultureInfo.InvariantCulture) + " s" };

        /// <summary>Short boss names for the five-way Boss choice, in the order of its values (run, 0, 1, 2, 3).</summary>
        public static string[] BossNames() => new[] { "All three", "Colossus", "Warden", "Tyrant", "Swarm" };
        /// <summary>Names of the two modes (moves, timed).</summary>
        public static string[] ModeNames() => new[] { "Your moves", "Time" };

        /// <summary>The label for a key, or the given text for a setting this table does not know yet.</summary>
        public static string Label(string key, string fallback = "") => lines.TryGetValue(key, out var l) ? l.Label : fallback;
        /// <summary>The help line for a key, or the given text for a setting this table does not know yet.</summary>
        public static string Help(string key, string fallback = "") => lines.TryGetValue(key, out var l) ? l.Help : fallback;

        /// <summary>
        /// Puts the new words into one entry where it still has the old ones. Touches only the label, the help and the names of
        /// the choices: never the key, the default, the group or the favourite tick. Returns true when something changed.
        /// </summary>
        public static bool Refresh(SettingInfo s)
        {
            if (s == null || s.key == null || !lines.TryGetValue(s.key, out var l)) return false;
            bool changed = false;
            if ((s.label == l.OldLabel || (l.ShippedLabel != null && s.label == l.ShippedLabel)) && s.label != l.Label) { s.label = l.Label; changed = true; }
            if ((s.help == l.OldHelp || (l.ShippedHelp != null && s.help == l.ShippedHelp)) && s.help != l.Help) { s.help = l.Help; changed = true; }
            if (s.key == HeroesSettings.Boss && SameWords(s.choiceLabels, OldBossNames)) { s.choiceLabels = BossNames(); changed = true; }
            if (s.key == HeroesSettings.Mode && (SameWords(s.choiceLabels, OldModeNames) || SameWords(s.choiceLabels, ShippedModeNames))) { s.choiceLabels = ModeNames(); changed = true; }
            return changed;
        }

        /// <summary>Refresh for every entry of a settings object. Returns how many entries changed.</summary>
        public static int Refresh(HeroesSettings settings)
        {
            int n = 0;
            if (settings != null && settings.settings != null) foreach (var s in settings.settings) if (Refresh(s)) n++;
            return n;
        }

        static bool SameWords(string[] a, string[] b)
        {
            if (a == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }
}
