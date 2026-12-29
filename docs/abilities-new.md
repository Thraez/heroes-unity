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

## Two more ideas (15 Dec, after the balance check)

Priced the same way as "Balance check" above, which holds the numbers to ship. An earlier draft of this part priced
the first batch a second time with higher hits (10 to 18); those numbers are withdrawn in favour of the ones above.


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
  bigger shield than Bark Ward. See "Balance check".
- **Swapping back needs no code.** The menu below switches all six heroes at once. One hero can also go back by hand in
  the Inspector: copy its old numbers from `Presentation/Data/AbilitySets.cs` into the ability block and `need`.
- **Feed with nobody else standing grows Lio's own colour**, as convert did. Lio never feeds himself.
- **Feed's `pow` caps the gems turned, in cell order from the top.** It ships at 0 (all of them).
- **Shatter counts all five colours, ties to the lowest colour, and fixes the colour at the cast.** The gems go in the
  next resolve step.
- **Shatter and wash are blast kinds 5 and 6 in the rules**, paid like gems a blast takes. Shells stay. A special gem
  caught by them waits its turn like one a blast catches.
- **Temper picks its gems at random** when there are more plain Sun gems than `pow`, and skips iced gems, gems under a
  piece and gems that are already special. It gives no Rush.
- **Card texts are one sentence and no longer say "Hits for Nx".** The hit is still there and still on the asset.
- **Oska's Riptide without its heal** skips the water falling back on the team, and its cast line drops the heal words.
- **Oska's Riptide counts at most 8 gems** (`Data.RiptideCap`, tuned as `riptideCap` in RulesTuning; 0 counts them all). Built 15 Dec as a rules change of its own, with `Abilities2Tests.RiptideCountsAtMostEightGems`.

## What was built (15 Dec)

All five kinds and the Oska change are in, on top of tonight's rules round. Each old kind (`convert`, `ban`, `healx`,
`forge`, `revive`, Oska's heal) keeps its rules, its effect and its tests.

| Kind | Rules (`Logic/Rules.cs`) | Effect (`Presentation/Abilities/`) | Cast line |
|---|---|---|---|
| `feed` | Strongest living ally by attack, ties to the lowest slot. `pow` caps the gems turned (0: all) | `Feed.cs`, `FeedSig.cs` | "Tide turns Ember" |
| `shatter` | Most common colour cleared next step, blast kind 5 | `Shatter.cs`, `ShatterSig.cs` | "Dusk shattered" |
| `wash` | Bottom `pow` rows cleared next step, blast kind 6; ice and spikes go, shells stay | `Wash.cs`, `WashSig.cs`, `WashTuning` | "Bottom 2 rows washed away" |
| `temper` | Up to `pow` plain Sun gems become blasts, a born event each; no Rush | `Temper.cs` (forge's hammer inside), `TemperTuning` | "3 blasts forged" |
| `rekindle` | Revive's numbers; `heal` share of spare healing becomes a shield, one source per caster | `Rekindle.cs`, `RekindleTuning` | "Team rekindled, 3 shields" |

The ability clear (shatter, wash) is a small hook: `Rules.AddPop` puts a `Pop` on `Res.Pops`, and the next
`ResolveStep` clears those cells, pays them like blast gems and sends the blast event. The careful bot, with Tap to
fire on, fires feed, shatter, temper and rekindle when the board suits them and keeps them out of a volley when it does
not. Tests: `Tests/EditMode/Abilities2Tests.cs` (rules and bot) and `Tests/PlayMode/Abilities2Shots.cs` (category
`Abilities2`, shots `a2_<kind>_1..3` in `_run/fx/`).

The cast lines for wash, temper, rekindle and Oska come from `Abilities/AbilityNotes.cs`, shown by each storyboard on
the HUD's note line, because `HeroesGame.CastNoteText` was being edited by other work. Folding them into
`CastNoteText` (and dropping its hardcoded "healed 4n%" for Riptide when `heal` is 0) is a two-line change there.

## How to switch sets

The new set is the code default in `Logic/Data.cs`. The old set is in `Presentation/Data/AbilitySets.cs`.

- **Heroes > Data > Abilities: use the new set** (`Heroes.Editor.AbilitySetsMenu.UseNew`) writes the new ability and
  bar size into the six hero assets.
- **Heroes > Data > Abilities: use the old set** (`AbilitySetsMenu.UseOld`) writes the old ones back.
- **Heroes > Data > Abilities: show which set is on** (`AbilitySetsMenu.Report`) logs it per hero.

Both switches overwrite those two fields on purpose, even if they were tuned by hand. In Play mode the switch applies
at once. Both sets pass `ValidateCatalog`: the old kinds stay valid rule words. The fingerprint hashes are recorded on
the code defaults (the new set), so switching assets does not touch ParityTests. FlowTests does apply the assets on
disk, so its catalog check fails while the old set is on: switch back to the new set before a test run, or re-record.

## Ramp round (15 Dec)

The owner played the first batch and answered. His words are the spec for this round.

- Lio: "strongest ally is kinda ambigious". He wants the most common colour turned into another colour: "maybe into a
  random element is better".
- Wren's shatter stays as it is. Garro and Brann are unchanged.
- Mirel's wash "doesnt seem benefitial for the player... not something you can plan around", and "we should also have
  something to sustain them".
- Oska's Riptide is "a meh ability... to use the ability you need match her elements which will consume those elements
  and make her weaker".
- He likes Stoke: "do a buff or debuff and the more you match that element after triggering the effect the better it
  gets, it basically makes you do suboptimal plays better and changes the pace of the game", but "I really don't think
  every hero should have the same pattern".
- The count includes the match that triggered the cast: "let's say you merge 5 blue element and that triggers Riptide.
  Because you merged 5, then they should count ... and then also all future ones. And then afterwards the effect
  happens".
- Nothing is thrown away: "I don't want you to discard the old abilities either. I want you to keep them probably in
  the client so you can choose to like move back and forth and like test things."
- On whether abilities should hit the boss as well as change the board: "can we try instead and both?".

Three more answers came while the round was being built, relayed by the master session:

- Wren: "I liked wrens banish a color, like remove all pieces that is wrens element and do not spawn them for the next
  X amount of moves".
- Oska: "osaka count doesnt matter yeah".
- "add shield bash and sunspot to the next build round for testing purposes".

### What was built

Three ramp abilities, each with its own shape on purpose, and a new Overgrowth.

Numbers changed since: every bar is about 60% of what it was and every cast gives about half, for the new and the old
abilities. The current ones are in `docs/balance-report-15dec-2.md`. The text below still has the old ones.

| Hero | Was | Now | In one sentence |
|---|---|---|---|
| Oska Deepfang | Riptide, `nukex` | Riptide, `surge` | Counts every Tide gem you match in the move that fires it and your next 3 moves, up to 10, then hits for 4x attack for each. |
| Pyra Flint | Kindle, `burn` | Stoke, `stoke` | Hits, then the boss burns for 4 moves, and every 4 Ember gems you match while it burns add a move of burning, up to 2. |
| Mirel Tidecall | Undertow, `wash` | Undertow, `swell` | Heals the team 10%, then 3% more for every Tide gem you match in that move and your next 3, up to 10 gems. |
| Lio Briarshot | Overgrowth, `feed` | Overgrowth, `bloom` | Turns every gem of the most common colour into another hero's colour, picked at random. |
| Wren Gloamweaver | Eclipse, `shatter` | Eclipse, `banish` | Shatters every Dusk gem, and Dusk stops falling for your next 6 swaps. |

Two more are in for testing only, as choices in the Lab switch and nobody's default:

| Hero | Default | Lab variant | In one sentence |
|---|---|---|---|
| Orrin Stonevow | Bulwark, `selfshield` | Shield Bash, `bash` | Hits for 3x what is left of his own Bulwark shield, then puts the shield back up. |
| Dawn Kestrel | Glare, `stun` | Sunspot, `sunspot` | Lights the middle gem for 3 moves; each match through it makes the boss wait one more move, twice at most. |

Oska pays at the end, Mirel pays as each gem is matched, and Pyra's effect lasts longer. That is the owner's "not
every hero the same pattern".

### The match that triggered the cast

- **Bars fire by themselves (the default).** The cast lands in the same move that filled the bar. The count starts with
  every gem of the caster's colour matched in that move before the cast, and the rest of that cascade counts as it
  falls.
- **Tap to fire.** The bar waits for the tap, so the count starts with every gem of the caster's colour matched in the
  whole move that filled the bar (`Hero.Trig`). Matches of later moves made while the bar waits do not add to it.
- **The window** is the next `moves` player moves after the move of the cast: swaps, stash drops and swapping two
  heroes' places. Free hero-piece steps do not count. It counts moves, never seconds, so timed mode and Rush behave the
  same. Riptide lands when the last move's board has settled, before the boss's clock ticks for that move.
- Only matched gems count, not gems a blast takes.
- **Stoke is the exception to the window.** Its burn ticks on the boss's clock, as Kindle's does: once per move in
  moves mode, once per 1.6 seconds in timed mode, and not at all while a Rush freezes the boss. Its growth still counts
  matched gems only.

### Priced against the six rules

The yardstick and the six rules are in "Balance check" above. Numbers are estimates from the code, as there.

| Ability | Worth, in x own attack | Per own 3-match | Was | Rules it touches | Knobs |
|---|---|---|---|---|---|
| Riptide, `surge` | 4 at the cast, then 4 a gem: 3 gems of the trigger match and about 4 more in three moves is about 32x; 44x at the cap of 10 | about 96, 120 at the cap | 30x average, 48x capped (92 to 128) | 4: counts moves. 6: `hit`, `pow`, `moves`, `cap` on the asset. It no longer rewards hoarding Tide: you match it instead | `pow`, `moves`, `cap`, `hit` |
| Stoke, `stoke` | hit 6 and 24 over 4 moves is 30x; each extra move is 6x, so 42x at the cap of 2 | 88 to 112 | Kindle 40x, 108 | 4: counts moves. 6: `hit`, `pow`, `moves`, `rest` (gems per extra move), `cap`. At the cap it is 4 over the band top of 108 | `cap`, `rest`, `hit` (4 puts the cap at 108) |
| Undertow, `swell` | hit 12 (the same as the old heal), heal 10% plus 3% a gem: 19% with a plain trigger match, about 31% typical, 40% at the cap of 10 gems | about 49 | `healx`: 8% a gem on the board, 40% on average, no cap but the board. `wash`: about 51, no heal | 4: counts moves. 6: `rest` (the cast's heal), `pow` (per gem), `moves`, `cap`. The per-gem heal never raises the fallen | `rest`, `pow`, `cap`, `moves` |
| Overgrowth, `bloom` | about 7.7 gems turned, about 6 matches' worth to an average ally: about 14x. With `hit` 4: about 18x | about 68 | `feed`: about 76 | 2: Lio's own colour is never drawn while an ally stands, so he does not fill his own bar. 6: `hit`, `need`, `pow` (caps the gems turned, 0 is all) | `hit`, `need`, `pow` |
| Eclipse, `banish` | about 5 Dusk gems at the blast rate (2.5x in hits, one charge of her 16), and four denser colours for six swaps: about 4x. With `hit` 8: about 12x | about 49 | `shatter`: about 52. `ban`: 46 to 49 | 1: the clear pays the blast rate. 2: it gives her about one charge of 16. 4: the ban counts swaps. 6: `hit`, `pow` (swaps), `need` | `pow`, `hit` |
| Shield Bash, `bash` (variant) | hit 6, plus 3x the shield he kept as flat damage: at most 240, about 9x his attack | 36 to about 50 | Bulwark: about 42 | 5: only his own Bulwark source counts and it never stacks. 6: `pow` (shield), `rest` (the multiple), `hit` | `rest`, `hit` |
| Sunspot, `sunspot` (variant) | hit 12, and up to 2 moves of delay that have to be earned (Glare gives 2 for nothing) | about 52 | Glare: about 52 | 3: one lit cell. 4: counts moves. 6: `moves`, `cap`, `hit` | `cap`, `moves` |

Riptide, Stoke, Undertow and Overgrowth clear no gems, so rule 1 does not apply to them, and they put nothing on the
board (rule 3) and give no shield (rule 5).

### Decided without the owner (ramp round)

- **Stoke at its cap is 112 per own 3-match, 4 over the band.** I kept `hit` 6 so a stoked burn beats old Kindle;
  `hit` 4 brings the cap to 108.
- **Undertow hits for 12, not less.** Every non-board ability hits for at least 10x (`BalanceRulesTests`), and the old
  heal had 12.
- **Riptide's own hit is 4x at the cast**, so the cast lands something at once. The wave is a second hit.
- **A recast lands the wave already rolling, then starts a new one.** For Undertow a recast replaces the tide. For Stoke
  the older burn keeps burning and stops growing: only the newest fire is fed.
- **A caster that falls loses its wave or tide.** A Stoke burn keeps burning and stops growing. The next boss clears
  all of them, as it clears burns.
- **Undertow's cast heal raises the fallen when the Revive meter switch is on, like every heal. Its per-gem heal does
  not**, or one long cascade would be a run of free revives.
- **Bloom counts all five colours** (hero pieces left out, ties to the lowest colour), his own included: a board full of
  Grove turns into an ally's colour. The colour is drawn with the rules' seeded `Pick` from the colours living heroes
  other than Lio use, each colour once, never the colour being turned. A draw is made only when there are two or more
  to choose from.
- **Bloom with nobody to grow for** (alone, or the only ally's colour is the one being turned) grows Lio's own colour,
  as convert did. That one case can fill his own bar. If his colour is the one being turned as well, nothing turns.
- **Board only** (`boardonly` in the Lab's rules switches) makes feed, bloom, shatter, banish, wash and temper skip their own
  hit, to compare with "both". It is off by default, so today every board ability does both. The ability still adds its
  share to the break meter.
- **Wren's banish is a new kind, not the old `ban`.** The old one picked another hero's colour and removed nothing.
  The new one clears her own colour and bans it for `pow` swaps (6). The consequence, on purpose: **her own bar cannot
  fill from the board while the ban lasts**, so she casts less often; the clear itself gives her about one charge.
  With her alone left standing the ban lifts at once, as every ban does, so the board cannot lock.
- **Riptide's count.** The owner said the count does not matter, so the old 8-gem cap (`Data.RiptideCap`) plays no part
  in the Riptide that builds; it only applies to the two old `nukex` variants. The building Riptide keeps its own cap
  of 10 on balance: 44x at the cap, where no cap would let a 15-gem window reach 64x. The knob is `cap` on the asset
  (0 is no cap).
- **Shield Bash's order:** it hits with what is left of the shield, then renews it. The first cast is the plain hit;
  later casts reward a shield that was kept. Its plain hit is 6, below Bulwark's 10, so it is not Bulwark plus a bonus.
- **Sunspot** counts match groups only (not blasts), goes out after 3 moves or 2 delays, on the next boss or on a
  recast, and stays lit if Dawn falls. The lit gem wears a painted sun on the board (`BoardFx.SunMark`, drawn from `g.sun`: rays over the gem and a small
  sun on the cell's corner with the delays left to earn), and the boss plate's status row says
  "Sunspot on the middle gem, 2 moves, 1 left".
- **Names.** Pyra's ability is now called Stoke, the owner's word for it. Riptide, Undertow and Overgrowth keep their
  names; the Lab switch tells the variants apart by what they do.
- **Old and new in the asset menu.** Heroes > Data > Abilities: "use the old set" writes the abilities from before
  15 Dec (now with Pyra's Kindle), "use the new set" writes the code defaults. The first-batch abilities of Lio, Mirel
  and Oska (feed, wash, Riptide without its heal) are reached through the Lab switch below.

### Defaults after this round

Oska `surge`, Pyra `stoke`, Mirel `swell`, Lio `bloom`, Wren `banish`. Garro `temper` and Brann `rekindle` are
unchanged. The five recordings in `Tests/EditMode/ParityTests.cs` were re-recorded with these defaults; the old hashes
are listed there as retired. Every earlier kind keeps its rules branch, its effect and its tests.

### The ability switch in the Lab

Open the Lab, show the advanced part and tap the **Abilities** chip. Each hero with more than one ability has a row:
its own ability (marked "(new)") and every earlier one. Tap a choice; the sentence under the row says what it does.
The choice is saved and used in the next fight you start, and stays until you change it back. Daily fights, the
tutorial and the Fight Launcher always use the abilities in the data.

| Hero | Default | Other choices |
|---|---|---|
| Lio Briarshot | bloom | feed (strongest ally), convert (into Grove) |
| Wren Gloamweaver | banish | shatter (most common colour), ban (another colour stops falling) |
| Mirel Tidecall | swell | wash (bottom rows), healx (heal per Tide gem on the board) |
| Oska Deepfang | surge | nukex (Tide gems on the board), nukex with its heal |
| Pyra Flint | stoke | burn (Kindle) |
| Garro Sunhammer | temper | forge (Rush) |
| Brann Ashward | rekindle | revive (no shield) |
| Orrin Stonevow | selfshield | bash (Shield Bash) |
| Dawn Kestrel | stun | sunspot |

How it works: the choices are Lab settings (`ability.<hero-slug>`, in `HeroesSettings`, saved by `SettingsStore`).
`Screens/AbilityChoices.cs` turns them into `GameOptions.Abilities`, which `HeroesApp` hands to the fight through
`IFightHost.StartFight`; `Rules.NewGame` gives the hero its own copy. No hero asset and no `Data.Heroes` entry is
written. The table of choices is `Presentation/Data/AbilitySets.cs` (`Old`, `Batch1`, `Batch2`, `variants`).

**Board only or both.** In the Lab's rules switches, "Board-only abilities" makes the board-changing abilities (feed,
bloom, shatter, banish, wash, temper) skip their own hit on the boss. Off, they do both.

### What was not checked

Everything in this round compiles (`Tools/fxcheck/check.sh`) and the rules tests pass outside Unity. Unity ran the
EditMode tests once, after the first defaults commit (173 of 174; the one failure was a test line of mine, fixed
since). The effects, the running count, the Lab rows and the PlayMode shots of category `Abilities2` have not been seen
on screen. Wren's hero asset still says shatter until Unity runs `AbilitySetsMenu.UseNew`.

## Folded in later

`docs/abilities-brainstorm.md` was not on `main` when this was written. When it lands, the differences go here.

## Third batch (16 Dec): seven Lab choices

Built from `docs/hero-swaps-brief.md`. The current abilities stay the default; these are picked in the Lab, Abilities.

| Hero | Where | Name | Kind |
|---|---|---|---|
| Pell | main | Cast Net | `castnet` |
| Thorne | main | Living Wall (Lab since 29 Dec, his default is Gate Slam, `gate`) | `wall` |
| Vessa | main | Kiln Pressure | `kiln` |
| Lio | main | Longshot | `longshot` |
| Quill | main | Reread | `reread` |
| Wren | piece | Afterimage (Thread is offered too) | `afterimage` |
| Oska | piece | Dive | `dive` |

Main abilities are `AbilitySets.Batch3`; piece powers are `Data.PieceOptions`, handed over in `GameOptions.Pieces` from the
settings `ability.piece.<hero-slug>`. Tests: `Abilities3Tests` (rules) and `Abilities3Shots` (pictures). The effects are
borrowed from what the heroes already had (`Abilities/LabKinds.cs`).

Bot check, 400 fights a row with `PlayerBot`, hero pieces on, average moves to win (current ability, then the new one):
Vessa 34.5, 33.7. Thorne 34.5, 34.6. Wren 34.5, 34.0. Pell 32.9, 30.2. Lio 31.4, 28.4. Quill 36.6, 36.7. Oska 30.4, 31.0.
Every row won 99.5% or more. Allowing Longshot only one prism a cast (`Data.LongshotPrisms` off) changed nothing, so it is on.
