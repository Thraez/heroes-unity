# Hero pieces: a spec for an optional mode (15 Dec)

The owner: "another mode I want to try that should be toggleable off. each hero will be in one of the elements on the
board. the piece they are have special effects, either when matched, or passive, like passive 'the cube on my right is
always water element' etc so you can do cool combos, or 'when i match turn the adjacent ones into element x' etc."

His decisions later the same night: "the hero pieces would always be on board, and when matched they would be queued to
spawn in again. i would go for falling pieces frist but also cast by matching is cool, or cast by matching but their piece
spawns after they use the ability or something. hero side by side could do teamup".

So this spec has two switches:

- **Hero pieces** (`heropieces`), built first. Each of the five team heroes is also a gem on the board: a gem of their
  colour with their face. It falls and matches like any gem. Each has one **piece power**, passive (on while the piece
  sits there) or on-match (fires when the piece is cleared). A cleared piece is queued and drops back in.
- **Hero pieces cast** (`piececast`), the second variant. The same pieces, but matching a piece casts that hero's real
  ability instead of a piece power.

In both, two hero pieces side by side go off together (the team-up).

Both switches are Lab switches, off by default and not favourites. Everything below is gated on them, so with both off the
fight is bit-for-bit what it is today.

## 1. Core rules (falling pieces)

Each rule lists the choice and the alternatives rejected.

### 1.1 Where hero pieces start

**Decided:** each hero piece starts in the top row, in its own hero's column (slot 0 in column 0, and so on). The fight
opens with each face dropping from the hero standing above into the board. The rest of the board fills as today (no match,
at least one move), with the hero cells fixed first.

| Rejected | Why |
|---|---|
| Middle row | Five faces in a belt across the middle look like a wall and split the board in two. The top row matches where pieces come back (1.3), so the player learns one place. |
| Random cells | Unreadable at a glance; the column link to the hero above is lost. |
| Player places them | An extra screen before every fight, slow on a phone. |

Between bosses in a run of three, pieces go back to their start cells.

### 1.2 What happens when a hero piece is matched

**Decided (owner):** the piece is cleared with the match like any gem. It pays like a gem of its colour (damage and charge
for that hero). Its on-match power fires. Then it is queued to come back.

Anything that clears a hero piece counts: a match, a blast, a prism, a fusion, an ability that clears cells. A resting
piece does not exist in this design, because a cleared piece is off the board until the board settles (1.3). So each piece
fires **at most once per move**, with no timer to show. That is the main cascade cap.

| Rejected | Why |
|---|---|
| Piece survives its match and stays put (my first reading) | A piece that never leaves is a permanent anchor. Pyra's "turn neighbours Ember" would make an instant three with herself every time, and pieces sink to the bottom row over a fight because gravity only moves them down. The owner chose clearing. |
| Piece survives and floats to the top of its column | Fixes sinking, but it is a second movement rule to learn. Clearing and coming back gives the same result with the gem rules the player already knows. |

### 1.3 The respawn queue

**Decided:** cleared pieces join a queue in the order they were cleared. When the board comes to rest (the cascade ends:
`ResolveStep` finds no group), each queued piece comes back:

1. It drops into the **top cell of its own hero's column**, replacing the gem there. That gem pops with no payout.
2. If that cell holds another hero piece, ice, a boss piece or a special gem, or if placing the piece there would make a
   match, or would leave fewer than `MinPlays` (3) plays, try the top cell of the next column outwards (c+1, c-1, c+2,
   c-2).
3. If no top cell works, the piece stays queued and tries again at the next rest. The queued faces show above their
   columns so the player sees them waiting.

Placing at rest, and never into a match, is what stops a piece "landing straight into another match forever". There is no
cascade for it to join. With Next-gem preview on, the preview cell above a column shows the queued face instead of a gem.

| Rejected | Why |
|---|---|
| Comes back as the next fresh gem in its column during the cascade | It can fall straight into a match, clear again, and loop inside one move. It needs a rest timer and a cap to stop that. |
| Comes back after N moves | A number to track, and the hero feels missing. |
| Comes back where it was cleared | That cell is usually empty after gravity; and it makes a cleared piece never move, which is the anchor problem again. |

### 1.4 Swapping

**Decided:** a hero piece swaps like a gem. On top of that, a hero piece may swap with any neighbour **even when no match
results**, and that swap counts as a move (the boss clock ticks, as with any move). During Rush, a no-match hero swap is
refused, because Rush swaps are free and free repositioning would let the player rebuild the board at will.

This is what makes the player "want to move the hero piece to a particular spot": a positioning move costs a turn and deals
no damage, which is a real choice.

| Rejected | Why |
|---|---|
| Only swaps that make a match | Getting a piece into a chosen spot becomes luck, and the passive powers stop being a decision. |
| No-match hero swaps are free | Free swaps move the neighbour gem too, so any board could be rearranged at no cost. |

### 1.5 A downed hero's piece

**Decided:** the piece turns grey and its power is off. It is still a gem of its colour (matches of a downed colour do
nothing today, apart from the Revive meter). When it is next cleared, it does not come back until the hero is revived. When
the hero is revived, its piece joins the queue.

This frees board space when the team is short, which matters on a 5 x 5 board where five pieces are a fifth of the cells.

| Rejected | Why |
|---|---|
| Turns to stone (an unmatchable blocker) | Punishes the fall twice and can choke the board. |
| Removed at once | Abrupt, and the player loses track of where it went. |

### 1.6 Boss attacks and boss board pieces

| Boss effect | On a hero piece | Why |
|---|---|---|
| Spike, shell, lock, eye placement (`PlacePiece`) | Never placed on a hero cell. | One overlay per cell keeps the board readable; the boss pieces array stays the boss's (its `PieceMax` of 3 must not count hero pieces). |
| Ice (frost, slash, Whiteout) | Can freeze a hero piece. It cannot be swapped and its passive power is off until it thaws. It can still be matched, which clears the ice. | The boss visibly fights the pieces, which the owner asked for ("bosses should probably have more interactive stuff with the board"). |
| Spike explosion | Hits the hero standing over the spike's column, as today. | Unchanged. |
| Shell crack | Charges the hero over that column, as today. | Unchanged. |

### 1.7 Specials and blasts

- A blast, prism, fusion clear or ability clear that covers a hero piece clears it: power fires, piece queues.
- A special is never born on a hero cell. If the swapped cell (where a special is normally born) holds a hero piece, the
  special is born on the next cell of the group.
- Paint and convert powers, Lio's convert, Quill's stash pick and Wren's ban never change a hero piece's colour.
- With tonight's one-at-a-time specials, each queued special fires on its own resolve step. A piece cleared by the first
  is off the board for the rest; it cannot be hit twice.

### 1.8 The column rule

**Decided:** keep it unchanged. Column c belongs to the hero in slot c, as the stage shows (each hero stands over its own
column). Spikes, shells, the slash freeze, Wants "column" and Orrin's guard all keep using it. Several piece powers use it
too: "the hero over my column".

| Rejected | Why |
|---|---|
| A boss strike aims at the column where the target's piece is | Strikes aim at heroes, not columns, so there is nothing to redirect. Two meanings of "my column" (slot and piece) would confuse a phone player. |
| The slash freezes the target piece's column | Tempting, but the same two-meanings problem. Worth a later Lab try if the boss still feels passive. |

### 1.9 Charge, abilities and piece powers

A hero piece in a match is a gem of that hero's colour: the hero gets the normal damage and charge. The piece power is extra
and costs nothing. The hero's normal ability, bar and cast are unchanged in the falling variant.

### 1.10 Side by side: the team-up

**Decided:** when an on-match hero piece is cleared, every **on-match** hero piece touching it (up, down, left, right, at
that moment) is cleared too, and so on along a touching chain. Every piece in the chain fires its power and queues.

**Passive pieces never chain-clear.** A passive piece touching the chain stays where it is and keeps working, so its marks
still apply to the cascade the chain starts (Vey's Shade, Mirel's Spring, Garro's Temper). It still counts for the duo
charge and the chain size below. Clearing a passive piece needs a real match, blast or cut on it.

| Rejected | Why |
|---|---|
| Every touching piece clears, passive or not | A passive piece next to an on-match one would vanish the moment its partner fires, so the passive and on-match combos cancel each other. |
| Nothing chains, a duo only adds charge | Loses the owner's "hero side by side could do teamup" picture of pieces going off together. |

- **Two pieces (a duo):** each on-match power in it fires, and both heroes gain 1 charge (a plain three's worth).
- **Three or more:** also a joint hit on the boss equal to the summed attack of the heroes in the group.

This is the board version of the existing **Team-up** switch, which already rewards abilities fired on the same move (+25%
per extra hero, a finisher at three). The falling variant does not need Team-up on. In the cast variant (section 2), a
chain casts several abilities on the same move, so the existing Team-up rule applies exactly as written.

Each piece still fires once per move. A chain can never loop.

### 1.11 What the bot does

The bot is `Logic/Bots/HeroesBot.cs`, a port of `heroes-bot.cjs`, so the same port rule applies.

- **Slice bot:** the careful bot carries the hero marker through its stand-in boards (its swap test in `Swaps` already
  swaps `piece`; it swaps the hero marker the same way). It adds a bonus for a match that clears a ready on-match piece,
  more for a duo or chain, and a small minus for clearing a passive piece that sits in a useful spot. It never makes
  no-match hero swaps. The careless bot picks any legal match swap, as today.
- **Second bot:** positioning moves, one rule per power family. Move Thorne under the telegraphed strike target, park
  Vey beside Pell's painted gem, step Sola or Quill to set up a duo. Only when the boss timer is above 1.

## 2. Variant: cast by matching (`piececast`)

The owner: "cast by matching is cool, or cast by matching but their piece spawns after they use the ability".

With this switch on, hero pieces have **no piece power**. Instead:

- While the hero's piece is on the board, a full bar does not fire by itself. It waits, glowing, as with Tap to fire.
- Matching the piece while the bar is full casts the ability. The match also pays as normal.
- **The owner's version, the default here: the piece comes back only after the hero has used its ability.** A cleared
  piece (cast or not) is not queued at once. It is away until that hero's next cast, then joins the respawn queue.
  - Cleared with a full bar: the cast happens now, so the piece comes back at the next rest.
  - Cleared early, bar not full: the match is plain, and the piece stays away. While it is away, the bar fires on its own
    when full, as today, and after that cast the piece comes back.
  - So the choice is real: match the piece early and you lose control of when that hero fires; keep it and you pick the
    moment.
- **The other reading:** the piece is on the board only while the bar is full, a "ready" token that drops in when the bar
  fills and leaves when matched. Cleaner, but the board has fewer faces most of the time and positioning matters less.
  Build the owner's version first and try this one if the faces feel like clutter.
- A downed hero's piece leaves at its next clear and comes back when the hero is revived, as in 1.5.
- Side by side: a group of touching pieces clears together (every piece chains here, since none is passive). Each ready
  piece casts, all on the same move, and the existing Team-up rule (if on) adds +25% per extra hero and the finisher at
  three. Pieces in the group that are not ready are cleared early, with the cost above.
- With Tap to fire also on, both ways to cast work.

`piececast` implies hero pieces. If both switches are on, cast wins and piece powers are off: one thing per piece keeps
it readable.

## 3. The 17 piece powers (falling variant)

Each power is one verb, needs no number, and is drawn on the board. "Touching" means the four cells up, down, left and
right. Combos are with another element's hero, since a normal team has one hero per element.

Every piece shows the hero's face inside a gem of their colour, with a small corner badge for the power. Passive powers
draw their marks on the cells they affect for as long as they work. On-match pieces show a soft rim glow when they would
fire.

### Ember

| Hero | Power | Kind | Says | Combo | Drawn as |
|---|---|---|---|---|---|
| Pyra Flint | Flare | on-match | When I am cleared, the gems touching me turn Ember. | Pyra touching Vey: Vey stays (passive pieces do not chain-clear), the new Ember gems sit in his marked cells, and the cascade there hits harder. | Four small flame ticks on her edges; on clear, flames lick into the neighbours and they flip red. |
| Vessa Coalheart | Anvil | on-match | When I am cleared, I leave a blast where I was. | Vessa cleared beside Garro: her blast is left touching him (he is passive, so he stays), and when it is matched there it goes off three wide. | An anvil badge; on clear, a hammer spark and a blast gem appears in her cell. |
| Brann Ashward | Hearth | passive | The gems touching me can't be frozen, and ice there melts. | Brann beside Pell's painted gem on the Rime Warden keeps that Tide gem swappable. | A warm orange glow on the four touching cells; ice that lands there steams away. |

### Tide

| Hero | Power | Kind | Says | Combo | Drawn as |
|---|---|---|---|---|---|
| Pell Shoreling | Tide Pool | passive | The gem on my right is always Tide. (The owner's example.) | Vey touching that gem: every Tide match through it hits harder. | A blue water tab on his right edge and a droplet pip in the painted gem's corner. |
| Mirel Tidecall | Spring | passive | Any match touching me heals the team a little. | Mirel beside Pyra: Pyra's Flare cascades go off around Mirel and each one heals. | Faint ripple rings around her; a droplet rises to the cards when a match touches her. |
| Oska Deepfang | Hook | on-match | When I am cleared, the two nearest Tide gems are pulled next to where I was. | Oska's pull lands inside Vey's marks, or beside Pell's pool for a ready three. | On clear, two hook lines shoot out and drag the blue gems in. |

### Grove

| Hero | Power | Kind | Says | Combo | Drawn as |
|---|---|---|---|---|---|
| Moss Tender | Watering | on-match | When I am cleared, the hero over my column gains charge. | Moss in Vessa's column: Kiln Burst comes sooner. As a duo with Vessa's piece, both fire. | A thin green dotted line from her up the column to that hero; on clear, a droplet arcs up into the bar. |
| Thorne Mossback | Bark | passive | The hero over my column takes half damage from the boss. | Quill swaps Thorne under the hero marked "Strike in 2". | A bark shield badge, a faint green line up the column, and a small bark plate on that hero's card. |
| Lio Briarshot | Graft | on-match | When I am cleared, the gems touching me turn the colour of the hero over my column. | Lio in Pell's column next to Pell's pool: the grafted gems join the painted Tide gem in a line. | A vine badge tinted the colour of the hero over his column (it changes when he moves); on clear, vines sprout and the gems bloom into that colour. |

### Sun

| Hero | Power | Kind | Says | Combo | Drawn as |
|---|---|---|---|---|---|
| Dawn Kestrel | Glint | on-match | When I am cleared, the boss's next attack waits one more move. Once per boss attack. | Dawn as a duo with any on-match piece: one match buys time and fires a second power. | A sun badge, grey once used until the boss attacks; on clear, a flash and the boss timer ticks back. |
| Sola Brightstep | Light Feet | passive | Once a move, I can swap without a match, and it costs no move. | Sola steps beside another piece to set up a duo, or carries a Tide gem one step into Pell's line. | A footprint badge, lit while the free step is unused. |
| Garro Sunhammer | Temper | passive | A blast that goes off touching me goes off three wide. | Vessa's Anvil blast next to Garro. | A hammer badge and a gold edge on the touching cells; a blast there draws a thicker gold cross. |
| Orrin Stonevow | Stone Guard | passive | A boss piece touching me breaks at the end of each move (one a move). | Orrin beside the Colossus's spike saves the hero under it; with Brann, ice and pieces are both covered. | A stone badge and grey brackets on the touching cells; a piece there cracks and crumbles at move end. |

### Dusk

| Hero | Power | Kind | Says | Combo | Drawn as |
|---|---|---|---|---|---|
| Vey Duskling | Shade | passive | Matches touching me hit harder. | Beside Pell's pool, Pyra's Flare or Oska's Hook. | A violet crescent mark on the four touching cells. |
| Wren Gloamweaver | Thread | passive | The hero pieces in my row count as side by side. | A row with Wren, Vessa and Moss: clearing Vessa chains to Moss through the thread, both fire, and with Wren the group is three, so the joint hit lands. Wren stays. | Glowing violet threads from Wren to each hero piece in her row. |
| Ione Duskward | Scythe | on-match | When I am cleared, I cut an X through my cell; every cut gem pays. | The X passes through Vessa: Vessa clears too, so her Anvil blast follows. | A scythe badge; on clear, a silver X slashes corner to corner through her cell. |
| Quill Marrow | Ink Swap | passive | As your move, I can swap places with any other hero piece. | Swap Thorne under the strike target, or bring Wren into a row of pieces. | A quill badge; tapping Quill lights every other face, tap one to trade places with an ink splash. |

### Spread

| Family | Heroes |
|---|---|
| Neighbour colour (paint) | Pell |
| Convert on clear | Pyra, Lio |
| Protect from the boss | Brann (ice), Orrin (pieces), Thorne (strikes) |
| Pull gems | Oska |
| Make a special | Vessa, Garro (bigger blasts) |
| Charge the hero over my column | Moss |
| Link pieces | Wren, plus side-by-side for everyone |
| Move pieces | Sola, Quill |
| Damage aura | Vey, Ione (X cut) |
| Sustain and tempo | Mirel, Dawn |

## 4. Degenerate cases and the caps

| Case | What stops it |
|---|---|
| A piece clears, comes back into a match, clears again, forever | It comes back only at rest and never into a match (1.3). Each piece fires at most once a move. |
| Two convert powers next to each other set each other off | Converts fire only when the piece is cleared, and a cleared piece is gone until rest. A side-by-side chain clears each piece once. |
| Paint makes a match by itself, then the gem is repainted, and so on | Paint is applied only at rest (after respawn), and skips a cell if painting it would make a match or leave fewer than 3 plays. The player's swap uses the painted gem; painting never starts a cascade. |
| Two paints claim the same cell | The lower slot wins; the losing mark is drawn faded. (Only Pell paints in this set, so this only happens with Free picks, but the rule is there.) |
| Paint or convert on a special or a boss-piece cell | Skipped. Specials keep their colour; shells and locks stay as they are. |
| Board with no legal move | Hero pieces can always make a no-match swap, but that is not counted as a play. `EnsurePlay` works as today; its shuffle re-rolls only plain gems and keeps hero cells, then paint runs. Respawn and paint both refuse to drop plays below 3. |
| A line made only of hero pieces (Free picks, two of one colour) | Allowed: they all clear and queue. Nothing survives, so no anchor forms. |
| Free repositioning | No-match hero swaps cost a move and are refused during Rush. Sola's free step is once a move. Quill's swap costs a move. |
| Dawn keeps the boss from ever attacking | Glint works once per boss attack. |
| Thorne makes the boss trivial (parked under the Colossus's top dealer, who takes every strike) | Half damage for one hero only, and Thorne must stay in that column, which pins a piece. This is the likeliest trivial case, so the bot measures it by name (section 5); if damage taken drops by more than a third, Bark covers strikes only, not megas. |
| Orrin clears every boss piece | One piece a move, only on the four touching cells. |
| Moss fires bars every move | +2 charge a trigger (the same as a cracked shell, `ShellCharge`), once a move, and only when Moss is cleared. |
| Wren's row fires all five every move | Each piece fires once a move and needs a match to start the chain. The chain's joint hit is the summed attack (about 4 plain matches), not the team-up finisher's 4x. Measure it first (section 5). |

## 5. Balance, roughly, and how to measure it

Rough guess, before any bot run:

- **Damage up 10 to 20%.** Vey's Shade covers about a fifth of matches. Converts and pulls add about one extra cascade
  step every few moves (each step is +15% chain). Duos add a plain match's worth of charge each.
- **Pressure down a little.** Thorne, Brann, Orrin and Dawn each blunt one boss threat.
- **Space down.** Five of 25 cells hold faces, so plain matches of the colours get rarer. The paint and pulls make this
  back.

How to measure, as an editor or test tool (not Logic): run `HeroesBot` with the switch off and on, same seeds, the five
fingerprint teams plus the all-Commons team (Pyra, Pell, Moss, Dawn, Vey), every boss, Unity's default Lab, careful and
careless, at least 40 fights per cell. Log:

| Metric | Why |
|---|---|
| Win rate and moves to win | The headline. Target: moves within 10% of the switch-off figure. |
| Damage per hero, and from piece powers | Finds a power that carries the team. |
| Power fires per fight, by hero | Finds a power that never fires (dead) or fires every move (too easy). |
| Duos and chains per fight | Checks Wren and the joint hit. |
| Longest chain and average chain | The cascade cap holds. |
| Respawns that had to wait, and lowest play count | The board is not choking. |
| Boss attacks taken, and damage taken | Pressure. |
| Damage taken per boss with Thorne's Bark on and off | The likeliest power to make a boss trivial (section 4). |

If fights come out more than 10% shorter, add one Data constant, a boss health factor applied in `SetBoss` only when the
switch is on (say 1.1), rather than touching the 17 powers.

## 6. Build plan

Order of work, per AGENTS.md: change `heroes.html` (and `heroes-bot.cjs`) first, port line by line to `Logic/`, then add
tests. Every new line is gated on `g.lab.heropieces` or `g.lab.piececast`, with **no extra `g.rnd` draw when both are off**,
so the five parity hashes and the nine run-parity traces stay the same. Add two run-parity configs:
`labE LAB=heropieces,pieces,fusion,teamup` and `labF LAB=piececast,teamup,pieces`.

### 6.1 The switches

In `Logic/Game.cs`, `Lab`: add `heropieces, piececast`. In `Logic/Data.cs`, `LabSwitches`:

```
new SwitchDef("heropieces", "Hero pieces", "Hero pieces: each hero is also a gem with their face on the board. Its piece power works where it sits, or when it is matched; a matched hero piece drops back in at the top of its column, and pieces side by side go off together"),
new SwitchDef("piececast", "Hero pieces cast", "Hero pieces cast: each hero is also a gem on the board. A full bar waits until you match that hero's piece, which casts the ability; pieces side by side cast together"),
```

Nothing else is needed for the settings: `HeroesSettings.BuildCodeInfos` lists every `LabSwitches` entry in the Lab
group, and `SettingsStore` fills `Lab` by reflection. Keep both out of `Favourites`, so they start off. The Fight Launcher
lists them on its own too.

### 6.2 Logic changes

| Where | Change | About |
|---|---|---|
| `Data.cs` | `HeroDef.Pp` (power key); a `PiecePowers` table: key, name, passive or on-match, text; fill the 17 | 25 lines |
| `Game.cs` | `int[] hpc` (slot of the hero piece in each cell, or -1), `List<int> hpq` (respawn queue), per-hero `StepUsed` (Sola), `GlintUsed` (Dawn) | 6 |
| `InitGems` | place pieces in the top row first, then fill the rest; skip when off | 8 |
| `Gravity` | carry `hpc` in the column tuple | 3 |
| `SwapGems` | swap `hpc`; allow a no-match swap when a hero piece is involved (costs a move through the existing `Res.Swap` path, refused in Rush); Sola's free step | 12 |
| `SwapHeroPieces` (new, public) | Quill's swap: any two hero cells, costs a move | 10 |
| `ResolveStep` | collect cleared hero cells, follow the side-by-side chain (and Wren's row), fire powers, duo charge and chain hit, queue; move `born` off a hero cell; Vey's damage factor in the match payout; Garro's three-wide blast | 30 |
| `PiecePower` (new) | one branch per on-match power | 60 |
| `AtRest` (new) | respawn queue (1.3), then paint, called in the `ResolveStep` no-group branch before `EnsurePlay` | 35 |
| `PlacePiece`, `IceCells` | skip hero cells; skip Brann's touching cells for ice | 4 |
| `Tick` | Orrin's break, Brann's melt, reset Sola's step | 8 |
| `StrikeHero` and sweeps | Thorne's half damage | 4 |
| `EnsurePlay` | keep hero cells in the shuffle, repaint after | 4 |
| `DoSpecial` | convert and stash skip hero cells; the cast variant's hook | 4 |
| `AddCharge`, `ResolveStep` | cast variant: hold a full bar, cast on clearing the piece, delay its queue until the cine ends | 15 |
| `HeroesBot.cs` | carry `hpc` in stand-in boards, piece bonuses (1.11) | 40 |

About 270 lines in Logic and the bot, mirrored in the HTML game first.

### 6.3 Presentation

Ownership per AGENTS.md: `Board*.cs`, `BoardFx.cs` and `VFX/` are the effects side; HUD, screens, settings and the tutorial
are the game-flow side. Say before editing across the line.

- **Face on a gem** (`BoardLookGems.cs`): mask each portrait in `Art/Portraits/` into the gem silhouette of its colour,
  built once at load. Grey version for a downed hero. Corner badge per power.
- **Aura marks** (`BoardLook.cs`, `BoardFx.cs`): paint pip, warm glow, stone brackets, crescent marks, threads, the column
  line up to the hero, the faded mark for a lost paint conflict.
- **Power effects** (`BoardFx.cs`): flare, anvil spark, hook lines, X cut, vine bloom, droplet arc to a bar, respawn drop
  from above the column, duo spark between faces.
- **Queued faces**: a small face above the column while it waits.
- **Text**: the one-sentence power on the hero's card under the ability tag, on the pick cards when the switch is on, and on
  a long-press of a piece.
- **Tutorial** (`TutorialCoach.cs`): a `piece` hint the first time a fight starts with the switch on ("This is Pell on the
  board. Match him or move him: the gem on his right is always Tide."), and a `duo` hint at the first duo.
- `Tools/fxcheck/check.sh` after any `Presentation/` change, then the batchmode run, and screenshots from the `Showcase`
  PlayMode category.

### 6.4 Tests

New `Assets/Heroes/Tests/EditMode/HeroPieceTests.cs`:

- Switch off: the five parity hashes are unchanged (the existing `ParityTests` cover this; add a check that no `hpc` is
  allocated).
- Start: five pieces in the top row, own columns, no match on the board.
- Clearing a piece fires its power once and queues it; it comes back at rest, top of its column, never into a match.
- A blocked top row: the piece waits and comes back at a later rest.
- A cascade where a piece is hit twice fires it once.
- Paint never makes a match and never leaves fewer than 3 plays.
- Duo: both powers fire, both heroes gain 1 charge; a chain of three adds the joint hit.
- No-match hero swap costs a move and is refused in Rush; Sola's free step works once a move.
- Boss pieces are never placed on hero cells; ice on a piece turns its passive off.
- Shuffle keeps hero cells.
- Downed hero: grey piece, no power, not back after clearing until revived.
- Passive pieces touching a cleared on-match piece stay on the board and keep their marks.
- Cast variant: a full bar waits; clearing the piece casts; a piece cleared early stays away, the bar then fires on its own, and the piece comes back after that cast; a ready group fires on one move and the Team-up rule applies.
- Fuzz: 500 seeds, every hero, the switch on with pieces and fusion: every move ends, longest chain under 20.

### 6.5 First playable slice

Falling pieces only, five heroes, one per element, all Commons (the cheapest team, likely the first one a player builds):

| Hero | Power | Family it tests |
|---|---|---|
| Pyra | Flare | convert on clear (the owner's example) |
| Pell | Tide Pool | paint (the owner's example) |
| Moss | Watering | charge the hero over my column |
| Dawn | Glint | tempo |
| Vey | Shade | damage aura |

Plus the respawn queue, side-by-side duos, the no-match hero swap, the switch, the faces on gems, the marks for Pell and
Vey, and the slice bot. Heroes without a power yet still appear as faces with no badge. Then the rest in this order:
Vessa and Garro (specials), Thorne, Brann and Orrin (protection), Lio, Oska, Mirel, Wren, Sola, Quill, Ione. The cast
variant comes after the slice plays well.

## 7. Other switches

| Switch | With hero pieces |
|---|---|
| Free picks | Two pieces can share a colour; each comes back to its own hero's column. Lines of only hero pieces clear normally. |
| Swap places | Heroes trade columns, so "the hero over my column" changes; pieces do not move. |
| Fusion | Fusion clears count as clearing pieces. |
| Next-gem preview | The preview cell shows a queued face instead of a gem. |
| Swap credit | Only matches with the swapped gem charge bars; duo charge counts only if the swapped gem started the chain. |
| Revive meter | A downed hero's grey piece in a match adds to the meter like its colour does. |
| Tap to fire | Works alongside the cast variant: either casts. |
| Team-up | Not needed for falling duos; applies as written to the cast variant's chains. |
| Boss pieces | As in 1.6. |

## 8. Open questions for the owner

Work can go on with each default.

1. **No-match hero swaps.** Can a hero piece swap with a neighbour without making a match, for a move? Default: yes,
   refused during Rush.
2. **Where a piece comes back.** Top of its own hero's column, replacing the gem there, at the end of the cascade? Default:
   yes.
3. **Cast variant.** A matched piece stays away until that hero has cast (your version: match it early and the bar fires
   on its own), or the piece is on the board only while the bar is full? Default: your version.
4. **Downed hero's piece.** Grey with no power, and gone after its next clear until the hero is revived? Default: yes.
5. **Boss health in this mode.** Raise it if the bot finds fights more than 10% shorter? Default: no change until the bot
   numbers say so.
