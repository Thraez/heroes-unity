# Brief: new board piece abilities for a match-3 boss game

You are helping design abilities for my own game. Read this, then propose ideas in the format at the end.
Plain words, no code.

## The game in one minute

- Portrait phone game. Five heroes fight one boss. The board is 5 wide and 5 tall.
- You swap two neighbouring gems to line up 3 or more of one colour. One swap is one move.
- Each colour is an element: Ember (red), Tide (blue), Grove (green), Sun (yellow), Dusk (purple).
- Matching a hero's colour makes that hero attack and fills their bar. A full bar fires their **main ability** by itself,
  about once every 5 to 10 moves.
- Match 4 leaves a **blast gem** (clears its row and column). Match 5 leaves a **prism** (clears a colour).
- Cleared gems fall and refill, which causes chains. Big chains are the best feeling in the game, so feed them.
- The boss shows its next attack and how many moves until it lands.
- A boss takes a good player about 35 to 50 moves.

## Hero pieces

Every hero also has one **piece** on the board: a round token with their face. It counts as a gem of their colour.

- It arrives after the hero's first main ability.
- When it is cleared, by a match or a blast, it leaves and later comes back: it takes over a gem of its colour, or
  falls in as one of the next 5 new gems. Nobody picks the place.
- It may be swapped with a neighbour without making a match, but that costs the move.
- Pieces that touch when one is cleared give each of those heroes a little charge. Three or more also make a joint attack.
- Each piece has one small **piece ability**. That is what I need ideas for. There are two kinds:
  - **On the board:** works while the piece sits there. Rewards keeping it safe or placing it well.
  - **When cleared:** goes off when the piece is matched or blasted. Rewards timing. It can go off in almost any chain.

## How we make an ability

1. **Start from who the hero is.** Each element has a job, and no two heroes should share a verb.
   - Ember burns: big numbers, lasting fire.
   - Tide flows: healing, moving the board.
   - Grove grows: gives bars, shields and gems to others.
   - Sun commands: time, tempo, forging.
   - Dusk tricks: marks, erases, hides, steals, finishes.
2. **One verb.** You can say what it does in one word: burns, forges, hooks, cuts.
3. **A picture in two seconds.** You see what happened on the board without reading.
4. **A board decision.** It changes which swap you want to make, or where you want the piece.
5. **Small.** A piece comes back again and again, so its ability is a nudge. The main ability is the big moment.
6. **Works alone.** It must be useful in any team and not need two other pieces in the right place.

## How we write it

- One sentence, about 15 words or fewer, in the piece's own voice. If it needs a second sentence, it is too complicated.
- Begin with "When I am cleared, ..." or say what is true while the piece sits there.
- Say what happens, not how it works inside. Use board words: row, column, touching, gem, blast, move.
- No percentages unless the number is the point. "Harder" or "a little" is fine.
- The name is one or two plain words that fit the hero.

Good: "When I am cleared, I leave a blast where I was."
Too complicated: "The hero pieces in my row count as side by side."

## What has gone wrong before

- **Needs setup you cannot plan.** It only works if several pieces line up by luck.
- **Invisible.** A number changes and nobody notices.
- **Too random to aim.** "Your next match hits twice as hard" could land on a 3 match or a 5 match.
- **Needs new controls.** Picking a faraway gem is awkward on a phone. Only suggest it with a simple way to do it.
- **Same as another hero's.** Check the list below.
- **Wild gems** (a gem that counts as every colour): tried as an idea and dropped.
- **Runs forever.** Anything that brings itself back, or gives free moves, needs a limit such as once a move or once per
  boss attack.

## Taken already

| Hero | Element | Main ability | Piece ability |
|---|---|---|---|
| Pyra | Ember | A hit, then a burn that Ember matches make longer | Flare: when cleared, the gems around it turn Ember |
| Vessa | Ember | One huge hit | Anvil: when cleared, leaves a blast |
| Brann | Ember | Raises the fallen and heals the rest | Hearth: melts ice beside it; Ember gems touching it burn the boss |
| Pell | Tide | A hit that heals the team | Tide Pool: the gem on its right is always Tide |
| Mirel | Tide | Heals, more for each Tide gem you match | Spring: matches touching it heal a little |
| Oska | Tide | Counts Tide matches, then hits for each | Hook: when cleared, pulls in the two nearest Tide gems |
| Moss | Grove | Fills the other heroes' bars | Watering: when cleared, charges the hero above its column |
| Thorne | Grove | Shields the team | Bark: the hero above its column takes half damage |
| Lio | Grove | Turns gems into an ally's colour | Graft: when cleared, gems touching it take the colour of the hero above its column |
| Dawn | Sun | Delays the boss's attack | Glint: when cleared, the boss waits one more move |
| Sola | Sun | 6 seconds of free swaps while the boss cannot attack | Light Feet: one free swap a move, no match needed |
| Garro | Sun | Turns Sun gems into blasts | Temper: blasts in its row or column go off three wide |
| Orrin | Sun | Shields himself and guards neighbours | Stonefall: hits the boss when it falls |
| Vey | Dusk | The boss takes more damage for a while | Shade: matches touching it hit harder |
| Ione | Dusk | A hit that grows as the team is hurt | Scythe: when cleared, cuts an X across the board |
| Quill | Dusk | Puts a Dusk gem in a pocket to drop later | Ditto: when cleared, repeats the move's biggest match hit |
| **Wren** | Dusk | Breaks every Dusk gem; none fall for 2 swaps | Moth (a trial): when cleared, sets off the nearest blast gem |

## The job now: Wren

Wren Gloamweaver is a Dusk hero of shadow, moths and thread. Her main ability is an eclipse. Her old piece ability,
Thread, linked the pieces in her row. It was hard to explain and rarely mattered.

Already considered for her:
- **Shadow Step**, swap with any gem on the board if it matches: liked, but hard to show and to pick the gem on a phone.
- **Nightfall**, her column breaks when she is cleared: clear, but the theme feels weak.
- **Vanish**, the gems around her vanish: too close to Vessa.
- **Dark Mark**, your next match hits twice as hard: too random.

Her main ability clears her own colour, her piece included, so say what your idea does then.

Give me **8 ideas**: 4 that use the game as it is, 2 better versions of the ideas above, and 2 that add one new mechanic.
For a new mechanic, explain it in two sentences and say which other heroes could use it later.

For each idea:

1. **Name**
2. **Text on the card** (one sentence, about 15 words or fewer)
3. **Kind:** on the board, or when cleared
4. **What you see** in two seconds
5. **The decision** it gives the player
6. **What could go wrong,** and the limit that stops it
7. **Closest existing ability,** and why it is different

Then rank your top 3 and say which idea you would not build and why. Be critical, not polite.
