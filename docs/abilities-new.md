# New hero abilities: brainstorm and first batch

Written 15 Dec for the owner's note "for hero abilities we might wanna make new cool ideas". It starts from the code as
it is on `main` before the rules round (`Logic/Data.cs`, `DoSpecial` in `Logic/Rules.cs`), the portraits and the part 10
ability shots. `docs/abilities-brainstorm.md` was not on `main` when this was written; see "Folded in later" at the end.

## The three tests

Every idea below had to pass all three, or it is marked as failing one.

1. **One verb.** A player can say what it does in one word: burns, washes, feeds, forges, shatters.
2. **A picture in two seconds.** The effect shows the verb on the board or on the boss without reading text.
3. **A board decision.** Abilities fire on their own when the bar fills (Tap to fire is off by default), so the decision
   has to come from the board at the moment of the cast, or from what the cast leaves behind. "Is my bar nearly full, and
   what will the board look like when it fires?" is the question each ability should make you ask.

Build cost uses three sizes: **numbers** (new numbers on an existing kind, data only), **small** (a new kind of a few
lines in `DoSpecial` that reuses gems, blasts, shields or bars), **system** (new lasting state that the rules, the bot
and the HUD all have to learn).

## What each element is for

| Element | Identity | The jobs inside it |
|---|---|---|
| Ember | Burns. The biggest numbers on the boss, and fire that keeps going. | Pyra burns over time, Vessa lands one hit, Brann brings the team back |
| Tide | Flows. Mends the team and moves the board. | Pell heals, Mirel washes the board, Oska strikes harder the more Tide there is |
| Grove | Grows. Gives to the others: bars, shields, gems. | Moss fills bars, Thorne shields, Lio feeds an ally's colour |
| Sun | Commands. Time, tempo and the forge. | Dawn stops the boss clock, Sola gets free moves, Garro forges blasts, Orrin stands in the way |
| Dusk | Tricks. Marks, erases, pockets and finishes. | Vey marks the boss, Wren erases a colour, Quill plants a trick gem, Ione finishes |

The rule inside an element: no two heroes share a verb. Today Sola and Garro share Rush, and all three Tide heroes heal.

## Ember

### Pyra Flint (Common, today: Kindle, `burn`)

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| Kindle (keep) | Hits, then the boss burns over your next 4 moves. | The boss catches fire and a flame ticks on it each move. | Weak, but it is the clearest ability in the game. | none |
| Stoke | Each Ember match while the boss burns adds one more burn tick. | The flame on the boss jumps higher with each red match. | Save red matches for after Kindle. | small |
| Spark | Sets one gem alight; matching it sets the whole row off. | A gem with a flame on it. | Where and when to use the lit gem. | small (it is a blast gem) |

**Pick: keep Kindle, add Stoke later.** Kindle already passes tests 1 and 2. Stoke gives it the missing decision.

### Vessa Coalheart (Rare, today: Kiln Burst, `nuke`)

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| Kiln Burst (keep) | One huge hit. | The burst that is there now. | None, and one hero is allowed to have none. | none |
| Slag Column | Melts her whole column; every melted gem's hero attacks, then she hits. | Her column glows and pours away. | What you stack in her column before she fires. | small |
| Pressure | The hit grows 10% for each move since her last cast that had no Ember match. | A gauge on her gauntlet. | Starve her on purpose for a bigger hit. | system |

**Pick: keep Kiln Burst.** A roster needs one plain "big number" hero and it is the right job for the Ember Rare.
Slag Column is the one to build if she feels flat next to the new ones.

### Brann Ashward (Legendary, today: Rekindle, `revive`)

Weak spot: Rekindle only matters when someone is down. With everyone standing it is a 40% heal that is often wasted.

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| **Rekindle, banked** | Raises the fallen and heals the rest; healing a hero cannot use becomes a shield. | The lantern light that is there now, and what spills over hardens into an amber shell on the card. | Indirect: it is never wasted, so you stop holding matches back to time it. | small |
| Last Light | The next hero that would fall stays at 1 health instead. | A small lantern hangs on every card until it is used. | Lets you ignore one telegraphed strike and keep matching for damage. | system (a flag per hero the HUD must draw) |
| Ash Tithe | Hits for 2x attack for every time a hero has fallen this fight. | Ash rises from the fallen cards into the boss. | None on the board. | small |

**Pick: Rekindle, banked.** It keeps who he is and fixes the one complaint. It fails test 3 on its own, which I accept
for the Legendary safety net.

## Tide

Weak spot: all three heal. New split: Pell heals, Mirel moves the board, Oska strikes.

### Pell Shoreling (Common, today: Siphon, `siphon`)

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| Siphon (keep) | Hits; every hero heals a tenth of the damage. | Blue ribbons from the boss to every card. | None, but it reads at once. | none |
| Cast Net | Hauls every Tide gem into his column. | A net sweeps the board and drags the blue gems to one side. | The haul makes matches where the gems land. | small, but the gem moves need new board animation |
| Bait | Marks one gem; matching it heals the team 15%. | A hook in a gem. | When to bite. | system |

**Pick: keep Siphon** as the one plain healer. With Mirel and Oska changed it is no longer one of three.

### Mirel Tidecall (Rare, today: Undertow, `healx`)

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| **Undertow, washed** | A wave washes away the bottom two rows. | A wave runs across the bottom of the board, the gems go with it and the rest drop. | What sits in the bottom rows when her bar fills, and what the three rows above will line up as when they drop. | small |
| Cleanse | Washes ice and boss pieces off the board and heals 5% for each. | The same wave, but only the bad things go. | None, and it does nothing on a clean board (Brann's old problem). | small |
| High Tide | Turns the bottom row into Tide gems. | Water rises over the bottom row. | A free match of 5, but only she uses Tide (Lio's old problem). | small |

**Pick: Undertow, washed.** Each washed gem's hero attacks for half a match, the same pay as a blast, so the wash is a
team hit and the drop often chains. The number of rows is `pow` on the asset.

### Oska Deepfang (Epic, today: Riptide, `nukex`)

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| **Riptide, no heal** | Hits for 6x attack for every Tide gem on the board. | The gather and tear that is there now. | Leave Tide gems on the board for her, which fights with filling her bar. That tension is the ability. | numbers (`heal` 0.04 to 0, `pow` 5 to 6) |
| Feeding Frenzy | After Riptide, Tide matches hit double for 2 moves. | Her fins circle the board edge. | Hold Tide matches until after the cast. | system |

**Pick: Riptide with the heal taken off.** She is the Tide damage hero; the heal blurred that.

## Grove

### Moss Tender (Common, today: Rally, `rally`)

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| Rally (keep) | Fills every other hero's bar by 30%. | The watering can pours on the cards and the bars rise. | Fire her when the others are close, so several cast together (Team-up is on). | none |
| Sprout | Waters the gem under each neighbour hero; it grows into a blast. | Two gems sprout a leaf crown. | Where and when to set the two blasts off. | small |
| Hand Off | Gives her whole next bar to the hero with the emptiest bar. | One big pour on one card. | Which hero you starve on purpose. | small |

**Pick: keep Rally.** It is the best engine in the game with Team-up on. Her damage is a numbers question, which the
rules round answers. Sprout is my second choice if the owner wants every Grove hero to touch the board.

### Thorne Mossback (Rare, today: Bark Ward, `shield`)

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| Bark Ward (keep) | Every hero gets a shield. | Bark plates on every card. | None. | none |
| Thornmail | Every hero gets a shield, and the boss takes 2x Thorne's attack each time it hits one. | Thorns on the bark; they fire back at the boss when struck. | Makes boss attacks good for you, so you can spend moves on damage. | small (a check in `HurtHero`) |
| Root | The bottom row cannot be destroyed for 3 moves and shields the team each move. | Roots across the bottom row. | Fails test 1. | system |

**Pick: Thornmail, in the second batch.** It gives the tank damage that comes from doing his job.

### Lio Briarshot (Epic, today: Overgrowth, `convert`)

Weak spot, in the owner's words: it makes gems green and he is the only green hero.

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| **Overgrowth, fed** | Turns the most common colour into your strongest ally's colour. | The vines that are there now, but the flowers open in the ally's colour and a vine runs to that ally's card. | You know who he feeds. Before he fires, set that ally's gems up so the flood matches; after, that ally's bar fills fast. | small (three lines in the convert branch, same effect) |
| Briar Patch | Turns the most common colour into blasts of their own colour. | Thorns wrap each gem. | Which one to set off first. | small, but 6 to 9 blasts at once clears the board with no decision |
| Volley | Shoots one gem out of every column; each one's hero attacks. | Five arrows. | Low: the picks are random. | small |

**Pick: Overgrowth, fed.** "Strongest ally" is the ally with the highest attack (ties go to the left-most), so in a
given team he always feeds the same hero and the player learns it once. The caption reads "Tide turns Dusk".

## Sun

Weak spot: Sola and Garro both do Rush. Sola keeps it. She is the fast one, and the rules round makes Rush longer.

### Dawn Kestrel (Common, today: Glare, `stun`)

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| Glare (keep) | The boss's next attack waits 2 more moves. | The beam and the dazed boss that are there now. | Two free moves: spend them on setup. | none |
| Blind | The boss's next attack misses. | A flash, then the strike goes wide. | Same as Glare but all or nothing. | small |

**Pick: keep Glare.**

### Sola Brightstep (Rare, today: Quickstep, `frenzy`)

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| Quickstep (keep) | Rush: free swaps that do not count as moves. | The clock that is there now. | Speed against care. | none |
| Quickstep in swaps | Your next 5 swaps are free. | Five ribbon pips that tear off one per swap. | The same, without a clock running during animations. | small, but it touches the same lines as the rules round's Rush change, so it waits for that |

**Pick: keep Quickstep** as changed by the rules round. Counting in swaps is the better end state (it answers "how long
does it last" with five pips) and should be decided after the owner has played the longer Rush.

### Garro Sunhammer (Legendary, today: Sunforge, `forge`)

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| **Sunforge, struck** | Forges up to 3 Sun gems into blasts. | The hammer comes down, sparks fly to three yellow gems and each one is left glowing with a blast mark. | Keep Sun gems where you want blasts before he fires, then choose the order to set them off. | small (sets the special flag on gems) |
| Anvil | Your next 3 matches hit double. | Three hammer pips. | Save them for the biggest matches. | system |
| Sunder | Smashes the boss's shell: the break meter fills by half. | A crack across the boss. | When to break the boss. | small, but Break is a Lab switch |

**Pick: Sunforge, struck.** It is what a forge does: it makes things. It depends on how the rules round changed special
gems (one at a time), which makes three blasts worth three turns of play instead of one overlap. Provisional until that
merge is read.

### Orrin Stonevow (Rare, Free picks only, today: Bulwark, `selfshield`, passive guard)

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| Bulwark (keep) | A shield on himself; he takes strikes aimed at a neighbour. | The wall. | None. | none |
| Shield Bash | Hits for 4x his current shield, then raises a new one. | He slams the wall into the boss. | Keep his shield whole for a bigger hit. | small |
| Stand Fast | The boss's next 2 attacks land on Orrin. | The boss's target mark jumps to his card. | None on the board. | small, but it changes boss targeting and its telegraph |

**Pick: Shield Bash, in the second batch.** His damage then comes from the thing he is for.

## Dusk

### Vey Duskling (Common, today: Shade Mark, `hex`)

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| Shade Mark (keep) | The boss takes 50% more damage for 4 moves. | The brand on the boss. | Save big matches and blasts for the marked moves. | none |
| Marked Column | Gems matched in his column hit double for 4 moves. | His column glows. | Play in one column. | system |

**Pick: keep Shade Mark.** It already passes all three tests.

### Wren Gloamweaver (Rare, today: Eclipse, `ban`)

Weak spot: the text needs three clauses to say which colour stops falling, and nothing visible happens at the cast.

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| **Eclipse, shattered** | Shatters every gem of the most common colour. | A shadow crosses the board, every gem of one colour goes dark and breaks at once, and the board drops. | Count the colours before she fires: feed one colour to make it the target, or match down one you want to keep. | small (it is a prism fired by the ability) |
| Eclipse, simple | The colour of your weakest hero stops falling for 8 swaps. | Veiled gems, as now. | None at the cast. | numbers and text |
| Moonshade | The 4 corner gems turn Dusk. | Four moths land. | Low. | small |

**Pick: Eclipse, shattered.** Each shattered gem's hero attacks for half a match, the same pay as a prism. The board
already knows how to draw a prism going off.

### Ione Duskward (Legendary, today: Night Cut, `lastx`)

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| Night Cut (keep) | Hits harder the more health the team has lost. | The cut that opens wider when the team is hurt. | Risk: stay hurt for a bigger cut. | none (the bench fix is in the rules round) |
| Execute | Hits double if the boss is under 30% health. | The scythe turns red at 30%. | None on the board. | small |

**Pick: keep Night Cut.**

### Quill Marrow (Epic, Free picks only, today: Stash, `stash`)

Weak spot: hard to explain (lift, slot, tap, drop, counts as a move).

| Idea | One sentence | Picture | Board decision | Cost |
|---|---|---|---|---|
| Wild Ink | Turns one gem into a wild gem that matches any colour. | He draws a rune on a gem; it cycles through the five colours. | Which two pairs you join with it. | system (matching must learn wild gems, and so must the bot) |
| Forgery | Casts the ability of the hero on his left at half strength. | His quill sketches that hero's effect in purple. | Who stands next to him. | system (every effect needs a half-strength path) |
| Stash (keep) | Lifts a Dusk gem into a slot; tap a gem to drop it there. | The pocket. | Real, once understood. | none |

**Pick: Wild Ink, in the second batch.** It keeps the idea of Stash (one gem, placed with thought) and drops the slot,
the tap and the extra rule about moves. It is the largest build here, so it is not in the first batch.

## First batch

Five abilities, picked because each one fixes a weak spot the owner or the brief named, each shows its result in the
gems or on the cards (so it can be built before anyone sees it on screen), and together they touch four elements.

| # | Hero | Today | New | The one sentence | Kind | Cost |
|---|---|---|---|---|---|---|
| 1 | Lio Briarshot | Overgrowth (`convert`) | Overgrowth, fed | Turns the most common colour into your strongest ally's colour. | `feed` | small, reuses the Overgrowth effect |
| 2 | Wren Gloamweaver | Eclipse (`ban`) | Eclipse, shattered | Shatters every gem of the most common colour. | `shatter` | small, new effect on top of the prism pop |
| 3 | Mirel Tidecall | Undertow (`healx`) | Undertow, washed | A wave washes away the bottom two rows. | `wash` | small, new effect |
| 4 | Garro Sunhammer | Sunforge (`forge`) | Sunforge, struck | Forges up to 3 Sun gems into blasts. | `temper` | small, reuses the hammer strike |
| 5 | Brann Ashward | Rekindle (`revive`) | Rekindle, banked | Raises the fallen and heals the rest; spare healing becomes a shield. | `rekindle` | small, reuses the revive effect |

With these, a data-only change rides along: Oska's Riptide loses its heal (`heal` 0.04 to 0, `pow` 5 to 6).

Every old kind stays in `DoSpecial` and keeps its effect class, so any hero can be switched back by changing `kind`,
`name` and `text` on its asset.

### Second batch (what I would build next)

1. Thorne: Thornmail (shields that hit back).
2. Orrin: Shield Bash.
3. Quill: Wild Ink.
4. Sola: Quickstep counted in swaps, after the owner has played the longer Rush.
5. Pyra: Stoke. Moss: Sprout, only if Rally still feels thin after the rules round's numbers.

## Balance check

An idea is only good if it can be tuned. This section prices each picked ability, names how it could be abused, and
gives the guard and the knob. The numbers are estimates from the code, not measured fights; the bot run at the end is
what turns them into facts.

### The yardstick

`docs/balance-proposal.md` section 1 measures a hero as damage per own 3-match: `atk + ability worth / need`, with the
ability's worth counted in multiples of the hero's attack. Its proposed band is 42 to 108. A new ability should land
its hero inside that band, near where the old one sat for its rarity.

Board abilities are priced with these, all read from `ResolveStep`:

- A gem cleared by a blast pays half a match hit to its colour's hero and a fifth of a charge. At an average attack of
  29 and about 30 damage of ability worth per charge, one cleared gem is worth about 20 damage to the team.
- A blast clears 9 cells, so one blast is worth about 185, or 6x to 7x a hero's attack.
- On a random board the most common colour has 7.7 gems on average, and 7.4 when one colour is left out (200,000
  boards simulated). A given colour has fewer than 3 gems on about 1 board in 10.

### Rules every new ability keeps

1. **Board clears pay the blast rate, never the match rate.** Half a hit and a fifth of a charge per gem. This is why
   Shatter and Wash can clear 8 to 10 gems without being a nuke.
2. **No ability fills its own caster's bar by more than a quarter.** That is the loop guard. Today's Overgrowth breaks
   it: its cascade pays Lio about 7 charge of his 17.
3. **Things an ability puts on the board cap at 3.**
4. **Lasting effects count moves or swaps, not seconds,** so animations never eat them.
5. **Shields from one source never stack** (`AddShield` already keeps the larger one), so a shield ability cannot
   snowball across casts.
6. **Every amount is a field on the asset** (`hit`, `pow`, `rest`, `heal`, `need`), so tuning needs no code.

### First batch, priced

| Ability | Worth, in x own attack | Per own 3-match | Was | How it could be too strong | Guard | Knobs |
|---|---|---|---|---|---|---|
| Lio, Overgrowth fed | About 7 gems turned, so the ally gets about 6 matches' worth: 6 ally hits (about 7x Lio's attack) plus 6 charge on the ally's bar (about 10x). With `hit` 4: about 21x | about 76 | 48 to 66 | Feeding a top carry (Ione, Pyra) a third of a bar per cast, every cast | `hit` down from 10 to 4, `need` up from 17 to 18, and `pow` caps the gems turned (0 means all; 6 is the fallback if the bot shows a runaway). It also costs the team: the colour that is turned loses about two matches | `hit`, `need`, `pow` |
| Wren, Eclipse shattered | 7.7 gems at the blast rate: about 4x in hits, 1.5 charge on one hero (about 1.6x), a refill of 8 gems that often chains (about 2x). With `hit` 6: about 14x | about 52 | 46 to 49 | Hoarding one colour to 12 or more before she fires | None needed: the board holds 25 gems, so the ceiling is about 2x the average, and hoarding costs the matches not made. If the most common colour belongs to a fallen hero the gems pay nothing, which makes her a board cleaner, the job old Eclipse had | `hit`, `need` |
| Mirel, Undertow washed | 10 gems at the blast rate, spread over all colours: about 7x. Refill of 10 gems: about 2x. With `hit` 4: about 13x | about 51 | 42 to 49 | Three rows would be most of the board | `pow` (rows) stays at 2. It also melts ice and defuses spikes in those rows, which is a fair counter to boss board actions; shells stay, as with any blast. She loses her big heal (up to 40% of the team), so Tide teams heal less on purpose | `pow`, `hit` |
| Garro, Sunforge struck | 3 blasts fired on fresh boards: about 16x, plus chains about 3x. With `hit` 6: about 25x | about 79 | 66 to 70 | Fusion is on by default: two forged blasts side by side can be swapped into a 3-wide cross (21 cells). Four or more blasts would clear the board every cast | `pow` (count) stays at 3, and never forge a gem that is already special. About 1 cast in 10 finds fewer than 3 Sun gems and forges fewer; that is the price of matching Sun right before he fires, and it is the decision | `pow`, `hit` |
| Brann, Rekindle banked | Same hit (14x) and same revive; at full health the spare 40% heal would be a shield of 46 to 84 on every hero, which is Thorne's whole ability (65) on top | about 58, plus the shield | 57 to 58 | A free Bark Ward every cast | Only half of the spare healing becomes a shield (`heal` 0.5), so 23 to 42 a hero, and it does not stack with itself. Halved again by the Heals do half contract | `heal` (share banked), `rest`, `pow` |
| Oska, Riptide without the heal | 5 Tide gems x 6: 30x | about 92 | 82 to 87, plus a 20% team heal | Hoarding Tide to 10 gems is 60x, the biggest hit in the game. This risk is there today (50x and a 40% heal) | Count at most 8 gems (48x). That is one `Math.Min` in the nukex branch and a rules change of its own, so it is listed for the next rules round, not hidden in this one | `pow`, `need` |

Net for the batch: every hero stays inside the 42 to 108 band, two move up one step (Lio, Garro), and none becomes the
best in its rarity. Lio is the one I trust least, because charge given to an ally is worth more the stronger that ally
is. He is the first to check with the bot.

### Second batch, priced before it is built

| Idea | The risk found | The change that makes it safe |
|---|---|---|
| Thorne, Thornmail | "Each time the boss hits a shield" fires five times on a sweep. Against the Cinder Swarm (a sweep every few moves) that is about 10x a sweep | The thorns fire once per boss attack, for 3x his attack, while any of his shields still holds |
| Orrin, Shield Bash | "4x his current shield" counts every shield on him: Bark Ward, the Ward boost and the T shape together reach 220, so 880 damage | Count only what is left of his own Bulwark shield (at most 80), times 3: at most 240, about 9x his attack |
| Sola, Quickstep in swaps | 5 free swaps is Dawn's Glare (2 moves of delay) two and a half times over, with the damage of 5 matches on top | 4 swaps, and keep her `need` at 16 against Dawn's 14 |
| Pyra, Stoke | A burn tick is 8x her attack. One more per Ember match has no ceiling | Each Kindle can gain at most 2 extra ticks (plus 50%) |
| Moss, Sprout | Two blasts are about 14x her attack; Rally's four bars at 30% are worth more than that already | Safe as written; it is a sidegrade, weaker in a team built to cast together |
| Quill, Wild Ink | One wild gem is worth about a match and a half. A wild gem inside a line of 5 needs a rule for the prism's colour | Low power, so it keeps a 10x hit; the prism takes the colour of the other four gems |

### How to turn the estimates into facts

Run the bot on the switched catalog before and after (the balance proposal's "what I would do first", step 3): all
heroes, every boss, default Lab switches. A new ability passes when its hero's damage share stays within the range of
its rarity, the win rate of teams that hold it moves by less than about 5 points, and no fight shows the same hero
casting twice in three moves. If Lio fails, set `pow` to 6 first, then raise `need`.

## What each ability is worth (balance pass, 15 Dec)

A way to price an ability before anyone plays it, so "cool" does not turn into "overpowered".

**The unit is one ATK:** the damage of that hero's plain match of 3. Everything an ability does is turned into ATKs
with the rules' own numbers: a gem cleared by a blast pays half an ATK of its colour's hero, and five cleared gems
add 1 to that hero's bar. A bar is 14 to 17.

**The yardstick is Kiln Burst:** one hit of 31 ATK, nothing else, on a Rare with a bar of 16. A new ability should
land at or under about 30 ATK of total value for each cast, counting what it leaves on the board. Under is fine when
the ability gives the player a decision; over needs a reason.

| Ability | Direct hit | What the board part is worth | Total | Verdict |
|---|---|---|---|---|
| Lio, Overgrowth, fed | 10 | About 7 gems turn into the ally's colour: 1 or 2 matches of 4 for the ally (4 to 6 ATK) and 4 to 6 on the ally's bar, a third of a bar | about 16, plus a third of one bar | Under budget. Weaker than Rally (30% of four bars), and aimed, which is the point. |
| Wren, Eclipse, shattered | 10 | 7 or 8 gems at half an ATK (about 4), 1.5 on that hero's bar, and 7 or 8 fresh gems falling in | about 16 | Under budget. Raise her hit to 12 if she feels weak next to Kiln Burst; do not go past 14. |
| Mirel, Undertow, washed | 10 | 10 gems at half an ATK (5), 2 bar points spread over the team, 10 fresh gems (often one more match) | about 18 | Under budget, and she gives up a heal of about 40% of the team's health. The team has less healing now; watch Pell. |
| Garro, Sunforge, struck | 18 | 3 blasts, each clearing 8 more gems when set off (4 ATK each, 12 in all) and about 5 bar points spread, paid out over three of the player's moves | about 30 | On budget for a Legendary with a bar of 17. If it is too much, forge 2, not 3. |
| Brann, Rekindle, banked | 13 | Heals as before. Spare healing becomes a shield at half rate: a full team gets 20% of each hero's health, 24 to 40 points | 13 and a small shield | Changed in this pass, see below. |
| Oska, Riptide, no heal | 6 for each Tide gem | None, she now only hits | about 30 at 5 Tide gems, 42 at 7 | On budget at the usual 5. Her ceiling is high on purpose: the player pays for it by not matching Tide. |

**One fix from this pass.** Rekindle banked the spare healing one to one, so a full team got a shield of 40% of its
health (48 to 80 points) on top of the hit. Bark Ward, a Rare whose whole job is shields, gives 65. So the bank rate is
now a number on the asset (`heal`, set to 0.5): a full team gets about half a Bark Ward, and a hurt team gets healing
first and little or no shield. It stays the safety net and stops being the best shield in the game.

**Guard rails for every new kind.**
- An ability never fills its own bar. Feed cannot pick Lio, and gems an ability clears pay the bar a fifth each, the
  same as any blast, so no cast pays for the next one.
- An ability that clears gems pays like a blast (half an ATK a gem), never like a match. Otherwise the biggest clear
  is always the best ability.
- Anything that lasts has a count the player can see and that runs out: 3 blasts on the board, 4 marked moves.
- Each ability has one number to turn, on the asset: Lio `hit`, Wren `hit`, Mirel `pow` (rows), Garro `pow` (blasts),
  Brann `heal` (bank rate), Oska `pow` (ATK for each gem).
- A cast with no target still does its hit, and says so in the cast note, so it never feels like a wasted bar.

### The second batch, priced

| Idea | The number that keeps it fair | Worth |
|---|---|---|
| Thorne, Thornmail | The shield hits back once for each boss attack, not once for each hero struck: a sweep on five shielded heroes would otherwise be five hits. 4 ATK each time, while his shield lasts (about two attacks). | 10 + 8 and the shield |
| Orrin, Shield Bash | 4 times his current shield, capped at the shield's full size (80): at most 320 damage, about 18 of his ATKs, and nothing if the boss already broke the shield. | 8 to 26 |
| Quill, Wild Ink | One wild gem, and it is used up by the first match it joins. Two on the board at once would join any four gems. | 10 and one sure match of 4 or 5 |
| Pyra, Stoke | Kindle is already 8 + 40 ATK, the richest ability for its bar. Stoke may only add ticks at half strength, two at most, or the cheapest hero becomes the best damage dealer. | at most +10 |
| Sola, Quickstep in swaps | 5 free swaps. Price it against the rules round's longer Rush first. | 10 and 5 free moves |

### Two more ideas from this pass

| Hero | Idea | One sentence | Picture | Board decision | The fair number | Cost |
|---|---|---|---|---|---|---|
| Pell Shoreling | Low Tide | The top row drains away and the team heals 3% for each gem it took. | The water sinks off the top row and runs down the board edge to the cards. | Small: what the new top row lines up as. It ties the healer to the board without making him a second Mirel. | 5 gems: 15% heal, 2.5 ATK. Replaces Siphon's heal, never adds to it. | small (the wash hook with the top row) |
| Dawn Kestrel | Sunspot | Lights the middle cell for 3 moves; a match through it makes the boss wait one more move, twice at most. | A sun mark burns on the centre cell and dims each move. | Play through the centre or play for damage. Glare gives 2 moves for nothing; this gives up to 2 and makes you earn them. | At most 2 moves, the same as Glare today. | system (one cell flag the board and the bot must learn) |

My pick of these two is Low Tide: it is nearly free once wash is in, and it gives the last plain healer a picture on
the board. Sunspot is the better idea and the bigger build.

## Decided without the owner

Filled in as the build goes. Each line is a default taken while the owner was away, and each can be switched back.

- **The owner's answer, 15 Dec, relayed by the master session** to "may heroes be switched to new abilities while you
  sleep": "switch whenever ready but keep the old ones in the game in case we wanna swap them, reuse them, etc". So each
  hero is switched as soon as its new ability is finished, and every old kind keeps its rules branch and its effect.
- **The first batch is my own pick.** The owner had not chosen between the five when he went to sleep.
- **Rekindle banks spare healing at half rate** (`heal` 0.5 on the asset), not one to one. One to one gave a full team a
  bigger shield than Bark Ward. See "What each ability is worth".
- **Swapping back needs no code.** `kind`, `name` and `text` are fields of the ability on each hero asset
  (`Assets/Heroes/Data/Heroes/<slug>.asset`), so a hero goes back to its old ability in the Inspector. The old and new
  kind per hero are in the first batch table above.

## Folded in later

`docs/abilities-brainstorm.md` was not on `main` when this was written. When it lands, the differences go here.
