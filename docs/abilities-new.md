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

## Decided without the owner

Filled in as the build goes. Each line is a default taken while the owner was away, and each can be switched back.

- **The owner's answer, 15 Dec, relayed by the master session** to "may heroes be switched to new abilities while you
  sleep": "switch whenever ready but keep the old ones in the game in case we wanna swap them, reuse them, etc". So each
  hero is switched as soon as its new ability is finished, and every old kind keeps its rules branch and its effect.
- **The first batch is my own pick.** The owner had not chosen between the five when he went to sleep.
- **Swapping back needs no code.** `kind`, `name` and `text` are fields of the ability on each hero asset
  (`Assets/Heroes/Data/Heroes/<slug>.asset`), so a hero goes back to its old ability in the Inspector. The old and new
  kind per hero are in the first batch table above.

## Folded in later

`docs/abilities-brainstorm.md` was not on `main` when this was written. When it lands, the differences go here.
