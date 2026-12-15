# Hero abilities: a fresh brainstorm (15 Dec)

Answers the owner's "we should probably also re-brainstorm the effects and abilities the characters have", and the earlier
notes: "all hero abilities should be readable and understandable", "some heroes do almost no damage ... the ability are
the differentiators", "the name of the ability doesnt say much if it doesnt say what it does", and "Lio ... feels pretty
bad". The owner also asked for new cool ideas, not just tuning, so most heroes get at least one fresh ability with a
strong picture. Another session will take this file and develop the picks.

This builds on tonight's changes in `docs/balance-proposal.md`; it does not repeat them. Those are: every hero's match
attack in a 26 to 36 band, a 10x attack floor on every ability hit, Lio's numbers raised (option A), specials firing one at
a time, Rush made longer, and bosses acting more often with board pieces that really appear.

## How to read this

Each hero gets one line on who they are and what is wrong or fine today, then two or three options. Every option has:

- **Says**: the one sentence a player reads, no numbers.
- **Seen**: what is on screen in the first two seconds, the picture that makes it readable.
- **Board decision**: what the player now does differently on the board.
- **Build**: one of three tags.
  - **data**: the same ability kind with new numbers. Edit the hero asset. It still trips the shipped-catalog parity test
    (`ParityHoldsAfterCatalogApply`) for every hero except Garro, Orrin and Quill, until that test is re-scoped.
  - **rules+**: a small rules addition in `Logic/` (a new kind or a few lines in `DoSpecial`). Per AGENTS.md that means
    `heroes.html` changes first, then the port, then new parity hashes if the hero is in a fingerprint team. Garro, Orrin
    and Quill are in no fingerprint team, so their changes keep the five hashes.
  - **system**: a new rules system (a new board marker, a new input state).
  Every new kind also needs its cutscene and board effect in `Presentation/Abilities/`.

Every option is written to one verb, so the card can show it as a two-word tag under the name (the owner's "the name
doesnt say much"). The tag is listed with each pick in the roster table at the end.

Recommendation per hero is one of **keep**, **tune** or **replace (option N)**.

## Ember

### Pyra Flint (Ember, Common)

Red-haired, grinning, a flaming gauntlet raised. Today: **Kindle**, a small hit and then the boss burns over four moves.
The burn is readable as a picture (the boss smoulders), but it changes nothing on the board, and it makes her a second
pure hitter beside Vessa. Her burn is also the biggest outlier in the numbers (40x attack on a Common).

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Firestarter** | Sets three gems alight; each one blasts when matched. | Her fist punches the board, three gems catch fire and become blast gems with a flame lick. | Where to match the burning gems, and whether to line two up for a chain now that specials fire one at a time. | rules+ (pick 3 plain gems, set `sg` to 1; about 5 lines, like the convert branch) |
| 2. **Wildfire Row** | Burns away the bottom row. | A wall of fire runs left to right along the bottom row, every gem in it pops and pays. | None before the cast; after it, the five falling columns start cascades. | rules+ (reuse the row half of a blast) |
| 3. **Kindle, fed** | The boss burns, and every Ember match feeds the fire. | The burn flame on the boss grows a size each time an Ember match lands. | Chase Ember matches while the burn runs. | rules+ (burn `Per` grows on Ember matches) |

**Recommendation: replace (option 1).** It gives Ember a board job, it feeds the new one-at-a-time specials, and it ends
the burn outlier. The fire art from Kindle carries over.

### Vessa Coalheart (Ember, Rare)

A smith in armour with a long red braid and huge tongs. Today: **Kiln Burst**, one huge hit. Readable in one glance and it
is the right job (the Ember hitter). It changes nothing on the board.

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Kiln Burst** as is | One huge hit. | The tongs pull a white-hot ingot from the forge and hurl it. | None. | data (already tuned tonight) |
| 2. **Stoke the Kiln** | Swallows every special gem on the board, and hits harder for each. | Every blast and prism on the board lifts out and flies into her forge, which flares brighter per gem, then the hit lands. | Save blasts instead of firing them when her bar is nearly full. | rules+ (count and clear `sg` cells, scale hit; about 6 lines) |
| 3. **Hammer Down** | Smashes the column below her. | A giant hammer slams straight down her column, every gem in it bursts. | With Swap places on, move her over a crowded column. | rules+ (reuse the column half of a blast) |

**Recommendation: keep, with option 2 as the cool version** once Firestarter lands. Firestarter makes blasts and Stoke the
Kiln eats them, which is a real Ember pairing without the two doing the same thing.

### Brann Ashward (Ember, Legendary)

An old grey-bearded sage in a hood, a lantern staff glowing. Today: **Rekindle**, raises the fallen at 70% and heals the
rest. Readable ("brings them back") and unique. The fault: with nobody down, the cast is only a heal and a small hit.

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Rekindle** as is | Brings fallen heroes back. | The lantern swings, embers drift onto the fallen card and it stands up. | None. | none |
| 2. **Last Light** | The next hero who would fall stays up. | A small lantern hangs over the team; when it saves someone it shatters with a gold flash. | Lets the player take a risky line instead of healing. | rules+ (a flag checked in `HurtHero`, about 4 lines) |
| 3. **Rekindle, or Warmth** | Brings fallen heroes back; if nobody is down, fills every bar a little. | Same lantern; with nobody down the embers fly into the bars instead. | None, but the cast is never wasted. | rules+ (one branch in the revive kind) |

**Recommendation: tune (option 3).** Revive is his identity and nobody else has it; the fix is the empty cast.

## Tide

### Pell Shoreling (Tide, Common)

A laughing blond fisher boy with a spear and a net over his shoulder. Today: **Siphon**, a hit and every hero heals a tenth
of the damage. Readable, but it overlaps Mirel (team heal) and Oska (heal per Tide gem): three Tide heroes, three heals.

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Big Catch** | Turns the row with the most Tide gems all Tide. | His net flies over one row, the gems flip blue under it with a splash, and the row goes off as a five. | Before his bar fills, put Tide gems into one row to choose where the catch lands. | rules+ (convert one row; about 5 lines) |
| 2. **Cast Net** | Drags every Tide gem to the bottom of its column. | The net sweeps down the board and blue gems slide to the bottom. | Sets up Tide lines along the bottom and cascades above. | rules+ (re-sort each column; about 10 lines) |
| 3. **Siphon** as is | Hits, and the team heals. | Blue threads run from the boss back into every card. | None. | data (tuned tonight) |

**Recommendation: replace (option 1).** A five-match from one cast is a clear picture and a real hit, and it ends the
triple heal.

### Mirel Tidecall (Tide, Rare)

A veiled sea priestess holding a conch. Today: **Undertow**, heals the team 8% for every Tide gem on the board. The heal
depends on a count the player never sees, and it is the second heal in Tide.

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Clear Water** | Washes the board clean of ice and boss pieces, and heals the team for each. | A wave sweeps across the board from her side; ice, locks, shells and spikes dissolve in it, and a droplet flies to the cards for each. | Let boss pieces pile up and cast at the right time; the answer hero for the busier bosses. | rules+ (clear `ice` and `piece`, count them; about 6 lines) |
| 2. **Undertow, shown** | Heals the team for every Tide gem. | Every Tide gem sends a droplet up to the cards, so the count is visible. | Keep Tide gems on the board before she fires. | presentation only |
| 3. **Conch Call** | The next gems to fall are all Tide. | She blows the conch; the next-gem row (or a blue shimmer over each column) shows Tide. | Make a big clear right after, to pour Tide in. | rules+ (force `NextGem` for a few draws) |

**Recommendation: replace (option 1).** Bosses are getting more board pieces tonight. A hero who answers them gives Tide a
job nobody else has, and the picture is one wave.

### Oska Deepfang (Tide, Epic)

A dark blue-skinned hunter with fangs, long black hair and a hook. Today: **Riptide**, hits for every Tide gem and heals for
each. A good hitter, readable if the count is shown, but the heal is Tide's third.

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Riptide, hitter** | Hits once for every Tide gem. | Each Tide gem fires a fang of water at the boss, one after another. | Keep Tide gems on the board (Big Catch and Conch Call feed this). | data (drop `heal`, raise `pow`) |
| 2. **Maelstrom** | Swirls every Tide gem to the middle, then hits for each. | A whirlpool spins in the centre and pulls the blue gems in. | The pull usually makes a Tide match in the middle. | rules+ (move gems; about 12 lines) |
| 3. **Deep Hook** | Hooks the boss and drags its next attack back a move for each Tide gem matched next. | A chain hook sinks into the boss; it shakes and the attack timer drops back. | Chase Tide matches after the cast. | rules+ |

**Recommendation: tune (option 1).** Drop the heal so Tide's jobs split cleanly: Oska hits, Mirel heals and cleans,
Pell moves the board.

## Grove

### Moss Tender (Grove, Common)

A cheerful gardener in a straw hat, hugging a watering can. Today: **Rally**, fills every other hero's bar by 30%.
Readable and a clear tempo job. It does nothing on the board.

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Seedlings** | Plants three seeds; matching a seed fills that colour's hero's bar. | She waters the board and three gems sprout a small green shoot. | Match the seeds of the hero you want to fire next. | system (a friendly board marker, matched like a gem; the boss-piece array could host it, but needs a "friendly" flag) |
| 2. **Rally** as is | Fills every ally's bar. | Water arcs from the can into each card's bar. | None. | none |
| 3. **Big Pour** | Fills the fullest ally's bar to the top. | One heavy stream pours on a single hero, whose card lights up. | Pick who fires next by who is closest. | rules+ (one target; about 3 lines) |

**Recommendation: replace (option 1).** It keeps her tempo job and adds the board decision, and seeds on gems are an easy
picture. Rally stays as the fallback if seeds prove too much.

### Thorne Mossback (Grove, Rare)

A huge moss-covered warrior with a braided beard, arms crossed. Today: **Bark Ward**, every hero gets a shield. Readable,
a clear sustain job. It overlaps Orrin's shield a little.

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Bark Ward** as is | Shields every hero. | Bark plates grow over every card. | None. | data (tuned tonight) |
| 2. **Thornskin** | Shields every hero; the boss is hurt when it hits a shield. | Bark plates with thorns; the boss flinches when it strikes one. | None, but it turns defence into damage. | rules+ (reflect in `HurtHero` when a shield blocks) |
| 3. **Bark Gems** | Turns four gems into bark; matching one shields the team. | Four gems get a wood grain. | Choose when to cash in the shield. | system (marker like Seedlings) |

**Recommendation: keep.** Shields are the clearest sustain on the roster. The overlap goes away when Orrin moves to a
taunt (below).

### Lio Briarshot (Grove, Epic)

A blond woodsman in a green coat with a carved staff, a yellow-green glow around him. Today: **Overgrowth**, turns the most
common other colour into Grove. The owner: "feels pretty bad". It only pays Lio, it takes a colour away from a teammate,
and a second Grove hero shares the same damage. Tonight's numbers (option A) make it hit, but the board part is still dead.

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Graft** | Turns the most common colour into the colour of your ally with the fullest bar. | Vines wrap a colour's gems and they bloom into the ally's colour, while that ally's card glows. | Plan who fires next: the cascade fills that ally's bar too. | rules+ (pick target colour in the convert branch; about 3 lines) |
| 2. **Bramble Volley** | Every Grove gem shoots a thorn at the boss and becomes a blast. | Thorns streak up from each green gem, which then shows a blast mark. | Keep Grove gems on the board before he fires. | rules+ (hit per Grove gem, set `sg`) |
| 3. **Seed Bomb** | Turns the most common colour into blasts. | The gems of one colour all crack open into blasts. | Pick which blast to fire first. | rules+ (balance proposal option D) |

**Recommendation: replace (option 1).** It turns Lio into a team ability, the owner's actual complaint, at three lines.
"Fullest bar" beats "highest attack": it is visible on the cards and it sets up a cast.

## Sun

### Dawn Kestrel (Sun, Common)

A white-hooded woman in feathers, a blazing sun shield on her arm. Today: **Glare**, the boss's next attack waits two
more moves. Readable, a clean tempo job, close to Sola's Rush in effect (both keep the boss off).

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Sun Mirror** | Turns the boss's next attack back on itself. | Her shield flares into a mirror in front of the team; when the attack comes, it bounces back into the boss. | Hold her cast for a mega, which then hurts the boss three times as hard. | rules+ (a flag read in `BossAttack`, damage goes to the boss; about 6 lines) |
| 2. **Glare** as is | The boss waits longer. | A flash in the boss's eyes; its attack timer jumps back. | None. | data |
| 3. **Blind** | The boss's next attack misses. | The boss is dazzled, rubbing its eyes; the attack whiffs. | Time it before a big hit. | rules+ |

**Recommendation: replace (option 1).** It is the strongest picture on this list, it stays a defence-and-tempo job, and it
is clearly different from Rush.

### Sola Brightstep (Sun, Rare)

A laughing dancer in ribbons and gold. Today: **Quickstep**, a Rush of free swaps. Longer tonight. Readable once the timer
is clear; the owner wants it clearer.

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Quickstep in steps** | Your next five swaps are free. | Five glowing footprints under the board; one fades with each swap. | Plan five swaps without the clock. | rules+ (balance proposal 5D; all five hashes move) |
| 2. **Quickstep** as is | Free swaps for a few seconds. | The gold Rush strip with a clock that pauses during cascades. | Swap fast. | data (tonight) |
| 3. **Encore** | Your next match happens twice. | Ribbons wrap the next match; it echoes once more after landing. | Make that next match a big one. | rules+ |

**Recommendation: tune (option 1).** Counting steps answers "how long it lasts" for good. It is the one Rush hero once
Garro moves to hitting.

### Garro Sunhammer (Sun, Legendary)

A bald dwarf with a red braided beard and a golden sun hammer. Today: **Sunforge**, a Rush that also makes matches hit 50%
harder. It is Sola's ability with a bonus: two Sun heroes doing one thing.

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Hammerfall** | Slams the middle of the board: the middle row and column explode. | He leaps, the hammer comes down at the centre gem, and a gold cross bursts outwards. | Keep valuable gems out of the cross, or stack specials in it to set them off. | rules+ (reuse the blast kind at the centre cell; about 4 lines) |
| 2. **Forge Specials** | Turns every blast on the board into a bigger blast. | He taps each special with the hammer and it glows gold. | Collect blasts before his bar fills. | rules+ (`sg` 1 becomes the 3-wide cross, kind 3) |
| 3. **Sunforge, no Rush** | Matches hit harder for a few moves. | A gold glow on the board edge with move pips. | Make big matches in the window. | rules+ (overlaps Vey's Shade Mark) |

**Recommendation: replace (option 1).** It gives Sun a hitter, ends the Rush duplicate, and since Garro is in no
fingerprint team it keeps the five parity hashes.

### Orrin Stonevow (Sun, Rare)

A stone-masked guardian behind a huge stone door carved with a sun. Today: **Bulwark**, a shield on himself, plus the guard
passive (takes strikes aimed at a neighbour for half damage). The card text is three ideas long and fails the one-verb
test.

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Stone Door** | Takes every boss attack for a while. | His great door slams down in front of the team; each strike rings off it while it stands. | Free turns for a hurt team, and it pairs with Thorne's shields. | rules+ (a taunt counter read where the target is chosen; about 6 lines) |
| 2. **Bulwark for three** | Shields himself and his neighbours. | Three stone plates rise over him and the cards beside him. | With Swap places, seat him by the weakest heroes. | rules+ (small change to `selfshield`) |
| 3. **Bulwark** as is, shorter text | Shields himself. | One stone plate on his card. | None. | data |

**Recommendation: replace (option 1), keep the guard passive.** "Takes every attack" is one verb and a big picture. It is
cheap on parity (no fingerprint team).

## Dusk

### Vey Duskling (Dusk, Common)

Hooded and masked, a glowing crescent charm in a gloved hand. Today: **Shade Mark**, the boss takes 50% more damage for four
moves. Readable, a clear team boost.

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Shade Mark** as is | The boss takes more damage for a while. | A violet crescent brands the boss, with move pips under it. | Save big matches and casts for the window. | none |
| 2. **Marked Gems** | Marks four gems; matches with them hit double. | Four gems get a violet crescent. | Build matches through the marks. | system (marker) |
| 3. **Shadow Echo** | The next ally ability goes off twice. | A shadow copy of the next hero to fire steps out and repeats it. | Fire Vey just before a big cast. | rules+ |

**Recommendation: keep.** It is readable and different from every other hero.

### Wren Gloamweaver (Dusk, Rare)

Hooded, in a moth-wing cloak, a long needle in hand. Today: **Eclipse**, one colour stops falling for eight swaps. The
choice of colour is the least readable text in the game ("a fallen hero's, else the lowest-rarity hero's (ties: lowest
level, then lowest attack)"). The effect itself is good: four colours match more often.

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Weave** | You pick a colour; it stops falling for a while. | Moths settle on every gem of the colour you tap and the gems go dark. | A real choice: drop a downed hero's colour, or the colour weak to this boss. | rules+ (a pending choice like the stash; about 8 lines plus input) |
| 2. **Moth Veil** | Your weakest colour against this boss stops falling. | Same moths, picked for you, with the boss's element icon. | None before the cast. | rules+ (one-line target rule) |
| 3. **Moth Swarm** | Moths carry off every gem of one colour. | A cloud of moths lifts a whole colour off the board and new gems fall. | Refreshes a stuck board. | rules+ |

**Recommendation: replace (option 1).** Letting the player choose removes the hidden rule entirely, and moths on the chosen
gems are the picture.

### Ione Duskward (Dusk, Legendary)

Pale, black-cloaked, with a crescent scythe. Today: **Night Cut**, a big hit that grows as the team loses health. Readable
("hits harder when we are hurt"), the Dusk hitter. Tonight's numbers and the bench fix cover the faults.

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Night Cut** as is | Hits harder the more the team is hurt. | The scythe glows brighter with each missing health segment, then cuts. | Hold the cast when the team is low. | data (tonight) |
| 2. **Reaper's Due** | Hits harder the lower the boss is. | The scythe cuts across the boss's health bar. | Save it for the finish. | rules+ |
| 3. **Crescent** | Cuts an X across the board; every gem cut hits. | A silver X slashes the board corner to corner and the cut gems shatter. | Where the X lands depends on nothing; the cascade does. | rules+ |

**Recommendation: keep.**

### Quill Marrow (Dusk, Epic)

A spectacled scribe with lavender hair, a quill and a locked ledger. Today: **Stash**, lifts a Dusk gem into a pocket; tap
any gem to drop it there as your move. Clever, but two steps, and it is the second Dusk board hero beside Wren.

| Option | Says | Seen | Board decision | Build |
|---|---|---|---|---|
| 1. **Rewrite** | Copies the last ability an ally fired. | The quill writes the ally's ability name in violet ink, and it fires again in Dusk colours. | Fire Quill right after your best ability; a strong team-up. | rules+ (call `DoSpecial` with the last caster's ability at Quill's attack; about 6 lines) |
| 2. **Stash** as is, shorter text | Lifts a gem; tap a cell to put it there. | The pocket by his card, glowing until placed. | Where to place it. | none |
| 3. **Ink Swap** | Swap any two gems on the board. | Two drops of ink, one on each gem, then they trade places. | A free long-range swap. | rules+ and input |

**Recommendation: replace (option 1).** Rewrite is the freshest idea here, it makes Quill tempo and team support instead of
a second board hero, and he is in no fingerprint team. Stash's art can move to Weave's choice step, which has the same
"pick a gem" input.

## The roster as a whole

### Jobs

- **Hitter**: the ability's value is mostly its own damage.
- **Sustain**: heals, shields, revives, taunts.
- **Board**: changes the gems.
- **Tempo**: changes when things happen (boss clock, bars, free swaps).
- **Boost**: makes everyone else hit harder.

### Today

| Element | Hitter | Sustain | Board | Tempo | Boost |
|---|---|---|---|---|---|
| Ember | Pyra, Vessa | Brann | | | |
| Tide | Oska | Pell, Mirel (both heal, as does Oska) | | | |
| Grove | | Thorne | Lio (pays only Lio) | Moss | |
| Sun | | Orrin | | Dawn, Sola, Garro (two are the same Rush) | Garro |
| Dusk | Ione | | Wren, Quill | | Vey |

Overlaps by kind: three Tide heals; two Rush heroes; two shield heroes; two Ember hitters; two Dusk board heroes. No
element has a board job that works.

### Proposed

| Element | Hitter | Sustain | Board | Tempo | Boost |
|---|---|---|---|---|---|
| Ember | Vessa (Kiln Burst) | Brann (Rekindle) | Pyra (Firestarter) | | |
| Tide | Oska (Riptide) | Mirel (Clear Water) | Pell (Big Catch) | | |
| Grove | | Thorne (Bark Ward) | Lio (Graft) | Moss (Seedlings) | |
| Sun | Garro (Hammerfall) | Orrin (Stone Door) | | Sola (Quickstep in steps), Dawn (Sun Mirror) | |
| Dusk | Ione (Night Cut) | | Wren (Weave) | Quill (Rewrite) | Vey (Shade Mark) |

Sun keeps two tempo heroes on purpose, since tempo is its identity, but they use different verbs: Sola gives the player
free steps, Dawn turns one boss attack back on the boss. Every other element has one hero per job, and no two heroes
share an ability kind.

### Element identities

| Element | Identity | Who carries it |
|---|---|---|
| Ember | Things explode: blasts and one huge hit. | Pyra makes blasts, Vessa hits (and later eats blasts), Brann brings the fallen back. |
| Tide | The sea moves gems and washes the board clean. | Pell pulls a row together, Mirel washes away boss pieces, Oska hits per Tide gem. |
| Grove | Growing the team: bars, shields, colours for allies. No hitter by design; tonight's attack floor keeps their matches visible. | Moss seeds bars, Thorne shields, Lio grafts colours for an ally. |
| Sun | Owning the boss's clock and its attacks. | Dawn mirrors, Sola gives free steps, Orrin takes the hits, Garro smashes. |
| Dusk | Tricks and curses. | Vey marks the boss, Wren picks a colour to hide, Quill copies, Ione cuts. |

### Card tags (name plus what it does)

| Hero | Card | Hero | Card |
|---|---|---|---|
| Pyra | Firestarter: makes blasts | Dawn | Sun Mirror: returns an attack |
| Vessa | Kiln Burst: huge hit | Sola | Quickstep: free steps |
| Brann | Rekindle: revives | Garro | Hammerfall: cross blast |
| Pell | Big Catch: fills a row | Orrin | Stone Door: takes the hits |
| Mirel | Clear Water: cleans and heals | Vey | Shade Mark: boss takes more |
| Oska | Riptide: hit per Tide gem | Wren | Weave: hide a colour |
| Moss | Seedlings: plant bar seeds | Ione | Night Cut: hits harder when hurt |
| Thorne | Bark Ward: shields all | Quill | Rewrite: copy an ability |
| Lio | Graft: colour for an ally | | |

## The five changes I would make first

1. **Lio: Graft.** It answers the owner's sharpest complaint. Three lines in the convert branch, and tonight's numbers
   already make the hit count.
2. **Wren: Weave.** The worst-reading text in the game becomes a tap on a colour. The effect stays, the hidden rule goes.
3. **Mirel: Clear Water.** The bosses get busier on the board tonight, and nobody answers that yet. It also ends the triple
   Tide heal.
4. **Garro: Hammerfall.** It ends the two-Rush overlap, gives Sun a hitter, and is the cheapest Logic change on the list,
   since Garro is in no fingerprint team.
5. **Pyra: Firestarter.** It splits Ember into a board hero and a hitter, removes the biggest damage outlier, and gives the
   one-at-a-time specials something to chain.

Next in line: Dawn's Sun Mirror and Quill's Rewrite (the two strongest pictures), then Moss's Seedlings, which needs the
friendly-marker system that the hero-piece mode (`docs/hero-piece-mode.md`) builds anyway.

The card tags above are presentation only and can ship tonight with the abilities as they are.
